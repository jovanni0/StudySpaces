# Utilizare: workflow „Înregistrează prezența”

Studentul ajunge la spațiu și face check-in din interfață. Workflow-ul verifică dacă rezervarea e confirmată, dacă e a lui și dacă a ajuns la timp (cel târziu la 15 minute după început), apoi înregistrează prezența și publică `CheckedIn`.

## Event Storming

| Actor | Comandă / declanșator | Agregat | Eveniment | Pe happy path |
| --- | --- | --- | --- | --- |
| Politică: la `ReservationConfirmed` | `ExpectAttendance` | `Attendance` | `AttendanceExpected` | Da |
| Sistem automat, la `ReminderAt` | `SendReminder` | `Attendance` | `ReminderSent` | Nu (neimplementat) |
| Student, din interfață | `CheckIn` | `Attendance` | `CheckedIn` | Da |
| Sistem automat, la StartsAt + 15 min fără check-in | `MarkNoShow` | `Attendance` | `NoShowRecorded` | Nu |
| Politică: la al 3-lea `NoShowRecorded` | `BlockStudent` | `StudentPenalty` | `StudentBlocked` | Nu |

Statisticile de utilizare se construiesc din evenimentele `CheckedIn` și `NoShowRecorded`. Sunt o interogare (`GET /statistics`), nu un workflow.

### Agregate

| Agregat | Identitate | Invarianți |
| --- | --- | --- |
| `Attendance` | `ReservationId` | Un singur check-in per rezervare; check-in doar pentru rezervări confirmate, doar de titularul rezervării, doar în fereastra de timp |
| `StudentPenalty` | `StudentId` | 3 no-show-uri duc la blocare 7 zile (în afara happy path-ului) |

### Modele de citire

- Prezențele așteptate: rezervările confirmate, salvate local din `ReservationConfirmed`. Utilizarea nu întreabă Rezervări; are propria copie a datelor de care are nevoie.
- Check-in-urile deja înregistrate
- Fereastra de check-in: cât de devreme se poate face și limita de 15 minute întârziere

### Comunicare (Lucrarea 8)

| Direcție | Topic | Subscripție | Eveniment |
| --- | --- | --- | --- |
| Consumă | `approvals` | `usage` | `ReservationConfirmed` |
| Publică | `usage` | `reservations` | `CheckedIn` (`study-spaces.checked-in.v1`) |
| Consumă (ignorat) | `approvals` | `usage` | `ApprovalRequested` |
| Publică (în afara happy path, neimplementat) | `usage` | `reservations` | `StudentBlocked` |

Handler-ul pentru `ReservationConfirmed` salvează prezența așteptată (un duplicat e ignorat). E o politică, nu unul dintre cele trei workflow-uri. Reminder-ul de la `ReminderAt` **nu e implementat**: evenimentul îl conține, dar Utilizare nu programează nimic.

Subscripția `usage` de pe topicul `approvals` primește și `ApprovalRequested`. Utilizare n-are ce face cu el, dar îl confirmă explicit (`ApprovalRequestedHandler`); altfel ar ajunge la mesaje moarte, ca eveniment fără handler.

## Workflow

Numele din notație corespund tipurilor din cod: `CheckIn.Unvalidated` / `.Validated` / `.Timely` / `.Recorded`.

```
bounded context: Utilizare
workflow: "Înregistrează prezența"
  triggered by: comanda "CheckIn"   (POST /check-ins, din interfață)
  primary input: UnvalidatedCheckIn
  other input: prezența așteptată pentru rezervare (salvată din ReservationConfirmed),
               check-in-ul deja înregistrat (dacă există),
               fereastra de check-in (10 min înainte, 15 min după), ora curentă
  output events: "CheckedIn" OR "CheckInFailed"
  side-effects: check-in-ul salvat în usage.CheckIn,
                CheckedIn publicat pe topicul usage

// ---------- intrări ----------
data UnvalidatedCheckIn = ReservationId: string AND StudentId: string

// ---------- obiecte-valoare ----------
data ReservationId = GUID, tip propriu
data StudentId = "LM" + 5 cifre, tip propriu
data SpaceId = "S-" + 3 cifre, tip propriu
data TimeSlot = StartsAt AND EndsAt
data ExpectedAttendance = ReservationId AND StudentId AND SpaceId AND TimeSlot
data CheckInWindow = Early AND Late            // 10 min înainte, 15 min după (inclusiv)
data MinutesLate = întreg ≥ 0                  // max(0, CheckedInAt − StartsAt)

// ---------- stări ----------
data ValidatedCheckIn = ExpectedAttendance     // rezervarea e confirmată, e a studentului, fără check-in
data TimelyCheckIn = ExpectedAttendance AND MinutesLate
data RecordedCheckIn = ExpectedAttendance AND MinutesLate AND CheckedInAt

data CheckIn = UnvalidatedCheckIn OR ValidatedCheckIn OR TimelyCheckIn OR RecordedCheckIn

// ---------- ieșiri ----------
data CheckedIn = ReservationId AND StudentId AND SpaceId AND TimeSlot
             AND CheckedInAt AND MinutesLate
data CheckInFailed = ValidationFailed OR UnknownReservation OR NotYourReservation
                  OR AlreadyCheckedIn OR TooEarly OR TooLate
data ValidationFailed = list of ValidationError
data ValidationError = InvalidReservationId OR InvalidStudentId
data UnknownReservation = ReservationId          // nu există sau nu e (încă) confirmată
data NotYourReservation = ReservationId AND StudentId
data AlreadyCheckedIn = ReservationId AND CheckedInAt
data TooEarly = ReservationId AND OpensAt
data TooLate = ReservationId AND ClosesAt

// ---------- pași ----------
substep "Validează check-in-ul" =
  input: UnvalidatedCheckIn
  output: ValidatedCheckIn OR CheckInFailed
  dependencies: expectedAttendance, existingCheckIn
  parsează ReservationId și StudentId (Result.Combine); dacă există erori → ValidationFailed
  dacă nu există prezență așteptată pentru rezervare → UnknownReservation
  dacă StudentId nu e titularul rezervării → NotYourReservation
  dacă există deja un check-in → AlreadyCheckedIn
  altfel → ValidatedCheckIn

substep "Verifică fereastra de timp" =
  input: ValidatedCheckIn
  output: TimelyCheckIn OR CheckInFailed
  dependencies: checkInWindow, now
  OpensAt = StartsAt − Early
  ClosesAt = StartsAt + Late
  dacă now < OpensAt → TooEarly
  dacă now > ClosesAt → TooLate
  altfel → TimelyCheckIn cu MinutesLate = max(0, now − StartsAt)

substep "Înregistrează prezența" =
  input: TimelyCheckIn
  output: RecordedCheckIn
  dependencies: now
  atașează CheckedInAt = now
  // nu poate eșua
```

### Salvarea

Cheia primară a tabelului `usage.CheckIn` e `ReservationId`. Dacă două check-in-uri pentru aceeași rezervare ajung simultan, al doilea e respins de baza de date și se întoarce tot ca `AlreadyCheckedIn`.

| Eroare | Cod HTTP |
| --- | --- |
| `Validation` | 400 |
| `NotYourReservation` | 403 |
| `UnknownReservation` | 404 |
| `AlreadyCheckedIn` | 409 |
| `TooEarly`, `TooLate` | 422 |

## Decizii de domeniu

| Întrebare | Decizie |
| --- | --- |
| Cum face studentul check-in: buton în interfață, cod QR la ușă? | Buton în interfață, cu `ReservationId` și `StudentId` |
| Cu cât timp înainte de început se poate face check-in? | 10 minute |
| Check-in-ul fix la 15 minute întârziere mai e acceptat? | Da: limita e inclusivă |
| Contează cine din grup face check-in la o sală de grup? | Doar titularul rezervării |
