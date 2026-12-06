# Rezervări: workflow „Creează rezervarea”

Studentul cere un spațiu pentru un interval orar. Workflow-ul verifică datele, regulile de durată și disponibilitatea, apoi creează rezervarea și publică `ReservationCreated` în coadă, de unde o preia contextul Aprobări.

## Event Storming

| Actor | Comandă | Agregat | Eveniment | Pe happy path |
| --- | --- | --- | --- | --- |
| Student | `CreateReservation` | `Reservation`, `SpaceSchedule` | `ReservationCreated` | Da |
| Politică: la `ApprovalRequested` | `MarkPendingApproval` | `Reservation` | `ReservationAwaitingApproval` | Da (doar intervale lungi) |
| Politică: la `ReservationConfirmed` | `MarkConfirmed` | `Reservation` | `ReservationMarkedConfirmed` | Da |
| Politică: la `CheckedIn` | `MarkUsed` | `Reservation` | `ReservationUsed` | Da |
| Student | `CancelReservation` | `Reservation` | `ReservationCancelled` | Nu |
| Politică: la `StudentBlocked` | `BlockStudent` | `StudentBlock` (model de citire) | — | Nu |

Căutarea spațiilor libere (filtru după capacitate, echipament și interval) e o **interogare**, nu un workflow: `GET /spaces/available`, citită din catalogul de spații și din rezervările existente.

### Agregate

| Agregat | Identitate | Invarianți |
| --- | --- | --- |
| `Reservation` | `ReservationId` | StartsAt < EndsAt; statusul avansează doar înainte: `Requested → (PendingApproval) → Confirmed → Used` |
| `SpaceSchedule` | `SpaceId` + dată | Două rezervări active ale aceluiași spațiu nu se suprapun |

`SpaceSchedule` există pentru că o singură rezervare nu poate garanta că nu se suprapune cu altele, la fel ca seria de facturare din exemplul anterior. La salvare, verificarea suprapunerii se repetă în aceeași tranzacție, ca două cereri simultane să nu ia același interval.

### Modele de citire

- Catalogul de spații: tip, capacitate, echipamente
- Studenții blocați și data până la care sunt blocați (actualizată din `StudentBlocked`, venit din Utilizare)
- Rezervările unui spațiu într-o zi
- Minutele rezervate de un student într-o zi, pe tip de spațiu

### Comunicare (Lucrarea 8)

| Direcție | Topic | Subscripție | Eveniment |
| --- | --- | --- | --- |
| Publică | `reservations` | `approvals` | `ReservationCreated` (`study-spaces.reservation.created.v1`) |
| Consumă | `approvals` | `reservations` | `ApprovalRequested`, `ReservationConfirmed` |
| Consumă | `usage` | `reservations` | `CheckedIn`, `StudentBlocked` |

## Workflow

```
bounded context: Rezervări
workflow: "Creează rezervarea"
  triggered by: comanda "CreateReservation"
  primary input: UnvalidatedReservationRequest
  other input: catalogul de spații, studenții blocați,
               rezervările spațiului în ziua respectivă,
               minutele deja rezervate de student în ziua respectivă,
               limitele zilnice pe tip de spațiu, numărul minim de participanți
               pentru sălile de grup, cu câte zile înainte se poate rezerva, ora curentă
  output events: "ReservationCreated" OR "CreateReservationFailed"
  side-effects: rezervarea salvată cu status Requested,
                ReservationCreated publicat pe topicul reservations

// ---------- intrări ----------
data UnvalidatedReservationRequest = StudentId: string AND SpaceId: string
                                 AND StartsAt: string AND EndsAt: string   // ISO 8601, cu fus orar
                                 AND Participants: string
                                 AND list of RequiredEquipment: string

// ---------- obiecte-valoare ----------
data StudentId = număr matricol, ex. LM12345
data SpaceId = string de forma S-000
data SpaceType = Individual OR Group
data Equipment = Projector OR Whiteboard OR Computer   // dotări ale sălilor, folosite doar ca filtru
data Space = SpaceId AND SpaceType AND Capacity AND list of Equipment
data TimeSlot = StartsAt AND EndsAt             // StartsAt < EndsAt, în aceeași zi,
                                                // ambele aliniate la 30 de minute
                                                // Date = ziua lui StartsAt
data TimeSlotError = InvalidStart OR InvalidEnd OR EndNotAfterStart
                  OR NotAligned OR SpansMultipleDays
data Duration = minute, ≥ 0, multiplu de 30    // durata unui TimeSlot = EndsAt − StartsAt
data Participants = întreg ≥ 1
data ReservationId = generat

// ---------- stări ----------
data ValidatedRequest = StudentId AND Space AND TimeSlot AND Participants
                    AND list of Equipment
data CheckedRequest = ValidatedRequest AND Duration      // regulile de durată sunt respectate
data CreatedReservation = ReservationId AND CheckedRequest AND CreatedAt

data ReservationRequest = UnvalidatedReservationRequest OR ValidatedRequest
                       OR CheckedRequest OR CreatedReservation

// ---------- ieșiri ----------
data ReservationCreated = ReservationId AND StudentId AND SpaceId AND SpaceType
                      AND TimeSlot AND Duration AND Participants AND CreatedAt
data CreateReservationFailed = ValidationFailed OR StudentBlocked OR RuleViolated
                            OR SlotUnavailable
data ValidationFailed = list of ValidationError
data ValidationError = InvalidStudentId OR InvalidSpaceId OR UnknownSpace
                    OR InvalidTimeSlot(TimeSlotError) OR SlotInPast OR TooFarAhead
                    OR InvalidParticipants OR UnknownEquipment
data StudentBlocked = StudentId AND BlockedUntil
data RuleViolated = DailyLimitExceeded OR CapacityExceeded OR TooFewParticipants
                 OR MissingEquipment
data TooFewParticipants = Participants AND Minimum
data DailyLimitExceeded = SpaceType AND AlreadyReserved: Duration AND Requested: Duration AND Limit: Duration
data CapacityExceeded = Participants AND Capacity
data MissingEquipment = list of Equipment
data SlotUnavailable = SpaceId AND TimeSlot AND list of ReservationId   // rezervările cu care se suprapune

// ---------- pași ----------
substep "Validează cererea" =
  input: UnvalidatedReservationRequest
  output: ValidatedRequest OR ValidationFailed OR StudentBlocked
  dependencies: findSpace, blockedUntil, maxDaysAhead, now
  parsează StudentId, TimeSlot (din StartsAt și EndsAt), Participants și echipamentele
  dacă findSpace(SpaceId) nu găsește nimic → UnknownSpace
  dacă TimeSlot nu e valid (ordine, aliniere la 30 min, aceeași zi) → InvalidTimeSlot
  dacă StartsAt < now → SlotInPast; dacă StartsAt > now + maxDaysAhead (7 zile) → TooFarAhead
  combină toate rezultatele (Result.Combine); dacă există erori → ValidationFailed
  dacă blockedUntil(StudentId) > now → StudentBlocked
  altfel → ValidatedRequest

substep "Verifică regulile" =
  input: ValidatedRequest
  output: CheckedRequest OR RuleViolated
  dependencies: reservedMinutes, dailyLimit, minGroupParticipants
  Duration = EndsAt − StartsAt
  limita = dailyLimit(SpaceType)                // 2h pentru Individual, 4h pentru Group
  dacă reservedMinutes(StudentId, TimeSlot.Date, SpaceType) + Duration > limita → DailyLimitExceeded
  dacă Participants > Capacity → CapacityExceeded
  dacă SpaceType = Group și Participants < minGroupParticipants (2) → TooFewParticipants
  dacă echipamentele cerute nu sunt toate în spațiu → MissingEquipment
  altfel → CheckedRequest

substep "Rezervă intervalul" =
  input: CheckedRequest
  output: CreatedReservation OR SlotUnavailable
  dependencies: reservationsOf, nextReservationId, now
  conflicte = rezervările active din reservationsOf(SpaceId, TimeSlot.Date)
              al căror interval se suprapune cu TimeSlot
              (existent.StartsAt < EndsAt ȘI StartsAt < existent.EndsAt)
  dacă există conflicte → SlotUnavailable cu lista lor
  altfel atașează ReservationId = nextReservationId și CreatedAt = now → CreatedReservation
```

## Decizii de domeniu

| Întrebare | Decizie |
| --- | --- |
| Limitele de 2h / 4h sunt pe zi și pe student, sau pe rezervare? | Pe zi și pe student, separat pe tip de spațiu |
| Ce echipamente există? Se rezervă separat? | Proiector, tablă, calculator; sunt dotări ale sălilor, folosite doar ca filtru |
| Intervalele încep la oră fixă, la 30 de minute sau oricând? | La 30 de minute (`:00` sau `:30`) |
| Cu cât timp înainte se poate rezerva? | Maximum 7 zile |
| O sală de grup poate fi rezervată pentru o singură persoană? | Nu: minimum 2 participanți |
