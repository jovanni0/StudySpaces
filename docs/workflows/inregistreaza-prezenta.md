# Utilizare: workflow „Înregistrează prezența”

Studentul ajunge la spațiu și face check-in din interfață. Workflow-ul verifică dacă rezervarea e confirmată, dacă e a lui și dacă a ajuns la timp (cel târziu la 15 minute după început), apoi înregistrează prezența și publică `CheckedIn`.

## Event Storming

| Actor | Comandă / declanșator | Agregat | Eveniment | Pe happy path |
| --- | --- | --- | --- | --- |
| Politică: la `ReservationConfirmed` | `ExpectAttendance` | `Attendance` | `AttendanceExpected` | Da |
| Sistem automat, la `ReminderAt` | `SendReminder` | `Attendance` | `ReminderSent` | Da |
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
| Publică (în afara happy path) | `usage` | `reservations` | `StudentBlocked` |

Handler-ul pentru `ReservationConfirmed` salvează prezența așteptată și programează reminder-ul la `ReminderAt`. E o politică, nu unul dintre cele trei workflow-uri.

## Workflow

```
bounded context: Utilizare
workflow: "Înregistrează prezența"
  triggered by: comanda "CheckIn"
  primary input: UnvalidatedCheckIn
  other input: prezențele așteptate (din ReservationConfirmed),
               check-in-urile deja înregistrate,
               fereastra de check-in, ora curentă
  output events: "CheckedIn" OR "CheckInFailed"
  side-effects: prezența salvată,
                CheckedIn publicat pe topicul usage

// ---------- intrări ----------
data UnvalidatedCheckIn = ReservationId: string AND StudentId: string

// ---------- obiecte-valoare ----------
data ReservationId = același format ca în Rezervări, tip propriu
data StudentId = număr matricol, tip propriu
data SpaceId = string de forma S-000, tip propriu
data TimeSlot = StartsAt AND EndsAt
data ExpectedAttendance = ReservationId AND StudentId AND SpaceId AND TimeSlot
data CheckInWindow = EarlyMinutes AND LateMinutes     // 10 min înainte, 15 min după (inclusiv)
data MinutesLate = întreg ≥ 0
// check-in-ul se face din interfață, cu un buton; doar titularul rezervării îl poate face

// ---------- stări ----------
data ValidatedCheckIn = ExpectedAttendance             // rezervarea există, e a studentului, fără check-in
data TimelyCheckIn = ValidatedCheckIn AND MinutesLate
data RecordedCheckIn = TimelyCheckIn AND CheckedInAt

data CheckIn = UnvalidatedCheckIn OR ValidatedCheckIn OR TimelyCheckIn OR RecordedCheckIn

// ---------- ieșiri ----------
data CheckedIn = ReservationId AND StudentId AND SpaceId AND TimeSlot
             AND CheckedInAt AND MinutesLate
data CheckInFailed = ValidationFailed OR UnknownReservation OR NotYourReservation
                  OR AlreadyCheckedIn OR TooEarly OR TooLate
data ValidationFailed = list of ValidationError
data ValidationError = InvalidReservationId OR InvalidStudentId
data UnknownReservation = ReservationId          // nu există sau nu e confirmată
data NotYourReservation = ReservationId AND StudentId
data AlreadyCheckedIn = ReservationId AND CheckedInAt
data TooEarly = ReservationId AND OpensAt
data TooLate = ReservationId AND ClosedAt        // de aici se ocupă MarkNoShow

// ---------- pași ----------
substep "Validează check-in-ul" =
  input: UnvalidatedCheckIn
  output: ValidatedCheckIn OR CheckInFailed
  dependencies: findExpected, existingCheckIn
  parsează ReservationId și StudentId; dacă există erori → ValidationFailed
  dacă findExpected(ReservationId) nu găsește nimic → UnknownReservation
  dacă StudentId ≠ StudentId-ul rezervării → NotYourReservation
  dacă existingCheckIn(ReservationId) există → AlreadyCheckedIn
  altfel → ValidatedCheckIn

substep "Verifică fereastra de timp" =
  input: ValidatedCheckIn
  output: TimelyCheckIn OR TooEarly OR TooLate
  dependencies: checkInWindow, now
  OpensAt = StartsAt − EarlyMinutes
  ClosedAt = StartsAt + LateMinutes                  // 15 minute
  dacă now < OpensAt → TooEarly
  dacă now > ClosedAt → TooLate
  altfel → TimelyCheckIn cu MinutesLate = max(0, now − StartsAt)

substep "Înregistrează prezența" =
  input: TimelyCheckIn
  output: RecordedCheckIn
  dependencies: now
  atașează CheckedInAt = now
  // nu poate eșua
```

## Decizii de domeniu

| Întrebare | Decizie |
| --- | --- |
| Cum face studentul check-in: buton în interfață, cod QR la ușă? | Buton în interfață, cu `ReservationId` și `StudentId` |
| Cu cât timp înainte de început se poate face check-in? | 10 minute |
| Check-in-ul fix la 15 minute întârziere mai e acceptat? | Da: limita e inclusivă |
| Contează cine din grup face check-in la o sală de grup? | Doar titularul rezervării |
