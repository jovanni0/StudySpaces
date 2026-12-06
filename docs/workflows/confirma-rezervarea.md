# Aprobări: workflow „Confirmă rezervarea”

Workflow-ul decide dacă o rezervare se confirmă automat sau trebuie aprobată de bibliotecar. Are **două puncte de intrare** în aceeași pipeline: evenimentul `ReservationCreated` din coadă și comanda `ApproveReservation`, trimisă de bibliotecar din interfață pentru o cerere aflată în lista `PendingApproval`.

## Event Storming

| Actor | Comandă / declanșator | Agregat | Eveniment | Pe happy path |
| --- | --- | --- | --- | --- |
| Politică: la `ReservationCreated` | `ConfirmReservation` | `ApprovalRequest` | `ReservationConfirmed` (interval scurt) | Da |
| Politică: la `ReservationCreated` | `ConfirmReservation` | `ApprovalRequest` | `ApprovalRequested` (interval lung) | Da |
| Bibliotecar, din interfață | `ApproveReservation` | `ApprovalRequest` | `ReservationConfirmed` | Da |
| Bibliotecar, din interfață | `RejectReservation` | `ApprovalRequest` | `ReservationRejected` | Nu |

### Agregate

| Agregat | Identitate | Invarianți |
| --- | --- | --- |
| `ApprovalRequest` | `ReservationId` | O singură decizie per rezervare; se confirmă automat doar dacă durata e sub prag; aprobarea manuală poate veni doar de la un bibliotecar și doar pentru o cerere `Pending` |

### Integrarea cu interfața

Lista `PendingApproval` e tabela de cereri `ApprovalRequest` cu status `Pending`. Interfața bibliotecarului o folosește prin două endpoint-uri:

| Endpoint | Ce face |
| --- | --- |
| `GET /approvals/pending` | Listează cererile care așteaptă aprobare (model de citire, nu workflow) |
| `POST /approvals/{reservationId}/approve` | Trimite comanda `ApproveReservation` cu `LibrarianId`. API-ul încarcă cererea salvată și rulează **același** workflow, de data asta cu aprobarea manuală atașată |

Așa, aprobarea manuală nu e cod separat: trece prin aceeași validare, aceeași politică și același pas final, iar rezultatul e tot `ReservationConfirmed`, publicat pe aceeași coadă.

### Modele de citire

- Cererile de aprobare existente, cu statusul lor (pentru idempotență și pentru lista `PendingApproval`)
- Bibliotecarii (pentru comanda manuală)
- Pragul de durată peste care e nevoie de aprobare

### Comunicare (Lucrarea 8)

| Direcție | Topic | Subscripție | Eveniment |
| --- | --- | --- | --- |
| Consumă | `reservations` | `approvals` | `ReservationCreated` |
| Publică | `approvals` | `reservations`, `usage` | `ReservationConfirmed` (`study-spaces.approval.confirmed.v1`) |
| Publică | `approvals` | `reservations` | `ApprovalRequested` (`study-spaces.approval.requested.v1`) |

Mesajele pot sosi de mai multe ori (livrare at-least-once, Lucrarea 8). Dacă cererea are deja o decizie, workflow-ul întoarce `AlreadyDecided`, iar handler-ul confirmă mesajul fără să facă nimic altceva.

## Workflow

```
bounded context: Aprobări
workflow: "Confirmă rezervarea"
  triggered by: evenimentul "ReservationCreated" | comanda "ApproveReservation"
  primary input: UnvalidatedApprovalRequest
  other input: cererea de aprobare existentă pentru rezervare, bibliotecarii,
               pragul de durată pentru aprobare, intervalul reminder-ului (30 min),
               ora curentă
  output events: "ReservationConfirmed" OR "ApprovalRequested" OR "ConfirmReservationFailed"
  side-effects: cererea de aprobare salvată (Pending sau Approved),
                evenimentul rezultat publicat pe topicul approvals

// ---------- intrări ----------
data UnvalidatedApprovalRequest = ReservationId: string AND StudentId: string
                              AND SpaceId: string AND SpaceType: string
                              AND StartsAt: string AND EndsAt: string
                              AND ApprovalSource
data ApprovalSource = FromReservationCreated
                   OR FromLibrarian(LibrarianId: string)
// FromReservationCreated: datele vin din eveniment
// FromLibrarian: API-ul încarcă datele din cererea Pending salvată

// ---------- obiecte-valoare ----------
data ReservationId = același format ca în Rezervări, tip propriu
data StudentId = număr matricol, tip propriu
data SpaceId = string de forma S-000, tip propriu
data SpaceType = Individual OR Group
data TimeSlot = StartsAt AND EndsAt
data Duration = minute, > 0
data LibrarianId = string de forma B-00, dintr-o listă fixă   // fără autentificare reală
data ApprovedBy = Automatic OR Librarian(LibrarianId)

// ---------- stări ----------
data ValidatedApprovalRequest = ReservationId AND StudentId AND SpaceId AND SpaceType
                            AND TimeSlot AND Duration
                            AND ManualApproval: LibrarianId opțional
data DecidedRequest = Approved(ValidatedApprovalRequest AND ApprovedBy)
                   OR AwaitingApproval(ValidatedApprovalRequest)
data ConfirmedReservation = ValidatedApprovalRequest AND ApprovedBy
                        AND ConfirmedAt AND ReminderAt
data PendingApproval = ValidatedApprovalRequest AND RequestedAt

data Approval = UnvalidatedApprovalRequest OR ValidatedApprovalRequest
             OR DecidedRequest OR ConfirmedReservation OR PendingApproval

// ---------- ieșiri ----------
data ReservationConfirmed = ReservationId AND StudentId AND SpaceId AND TimeSlot
                        AND ApprovedBy AND ConfirmedAt AND ReminderAt
data ApprovalRequested = ReservationId AND StudentId AND SpaceId AND TimeSlot
                     AND Duration AND RequestedAt
data ConfirmReservationFailed = ValidationFailed OR AlreadyDecided OR NotPending
                             OR UnknownLibrarian
data ValidationFailed = list of ValidationError
data ValidationError = InvalidReservationId OR InvalidStudentId OR InvalidSpaceId
                    OR InvalidSpaceType OR InvalidTimeSlot
data AlreadyDecided = ReservationId AND CurrentStatus
data NotPending = ReservationId AND CurrentStatus
data UnknownLibrarian = LibrarianId

// ---------- pași ----------
substep "Validează cererea" =
  input: UnvalidatedApprovalRequest
  output: ValidatedApprovalRequest OR ConfirmReservationFailed
  dependencies: existingApproval, isLibrarian
  parsează fiecare câmp; Duration = EndsAt − StartsAt
  combină toate rezultatele (Result.Combine); dacă există erori → ValidationFailed
  dacă ApprovalSource = FromReservationCreated:
      dacă existingApproval(ReservationId) există deja → AlreadyDecided
  dacă ApprovalSource = FromLibrarian(id):
      dacă existingApproval(ReservationId) nu e Pending → NotPending
      dacă isLibrarian(id) e fals → UnknownLibrarian
      altfel ManualApproval = id
  → ValidatedApprovalRequest

substep "Aplică politica de aprobare" =
  input: ValidatedApprovalRequest
  output: DecidedRequest
  dependencies: approvalThreshold
  dacă ManualApproval există → Approved, ApprovedBy = Librarian(ManualApproval)
  altfel dacă Duration ≤ approvalThreshold (2h) → Approved, ApprovedBy = Automatic
  altfel → AwaitingApproval
  // nu poate eșua

substep "Finalizează decizia" =
  input: DecidedRequest
  output: ConfirmedReservation OR PendingApproval
  dependencies: reminderLead, now
  dacă Approved → ConfirmedReservation cu ConfirmedAt = now
                  și ReminderAt = StartsAt − reminderLead
  dacă AwaitingApproval → PendingApproval cu RequestedAt = now
  // nu poate eșua; ambele ramuri sunt succes și produc câte un eveniment
```

## Decizii de domeniu

| Întrebare | Decizie |
| --- | --- |
| Ce înseamnă „interval lung”? | Peste 2 ore. Cum sălile individuale au maximum 2h, doar sălile de grup între 2 și 4 ore cer aprobare |
| Cum se autentifică bibliotecarul în interfață? | Fără autentificare reală: `LibrarianId` ales dintr-o listă fixă |
| Ce se întâmplă cu o cerere `Pending` neaprobată până la începerea intervalului? | Expiră automat (workflow separat, în afara happy path-ului) |
| Bibliotecarul poate respinge? | Da, dar respingerea rămâne în afara happy path-ului |
