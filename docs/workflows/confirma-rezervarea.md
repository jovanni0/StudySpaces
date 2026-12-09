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

Mesajele pot sosi de mai multe ori (livrare at-least-once, Lucrarea 8). Dacă cererea are deja o decizie, workflow-ul întoarce `AlreadyDecided`, iar handler-ul **retrimite evenimentul deciziei salvate** și confirmă mesajul. Retrimiterea acoperă cazul în care decizia s-a salvat, dar publicarea evenimentului a eșuat; pentru consumatori un duplicat e inofensiv, pentru că și Rezervări, și Utilizare îl ignoră.

## Workflow

Numele din notație corespund tipurilor din cod: `ApprovalRequest.Unvalidated` / `.Validated` / `.Pending` / `.Approved` și `ApprovalDecision.Approved` / `.AwaitingApproval`.

```
bounded context: Aprobări
workflow: "Confirmă rezervarea"
  triggered by: evenimentul "ReservationCreated" | comanda "ApproveReservation"
  primary input: UnvalidatedApprovalRequest
  other input: cererea de aprobare deja salvată pentru rezervare (dacă există),
               bibliotecarii cunoscuți (din configurație),
               politica de aprobare (pragul de 2 h, reminder-ul cu 30 min înainte),
               ora curentă
  output events: "ReservationConfirmed" OR "ApprovalRequested" OR "ConfirmReservationFailed"
  side-effects: cererea salvată în approvals.ApprovalRequest (Pending sau Approved),
                evenimentul rezultat publicat pe topicul approvals

// ---------- intrări ----------
data UnvalidatedApprovalRequest = ReservationId: string AND StudentId: string
                              AND SpaceId: string AND SpaceType: string
                              AND StartsAt: string AND EndsAt: string
                              AND LibrarianId: string opțional
// din ReservationCreated: toate câmpurile, fără LibrarianId
// din ApproveReservation (interfață): doar ReservationId și LibrarianId;
//   restul datelor se iau din cererea Pending deja salvată

// ---------- obiecte-valoare ----------
data ReservationId = GUID, tip propriu
data StudentId = "LM" + 5 cifre, tip propriu
data SpaceId = "S-" + 3 cifre, tip propriu
data SpaceType = Individual OR Group
data TimeSlot = StartsAt AND EndsAt
data Duration = minute, > 0
data LibrarianId = "B-" + 2 cifre, dintr-o listă configurată (B-01, B-02, B-03)
data ApprovedBy = Automatic OR Librarian(LibrarianId)   // pe fir: "Automatic" sau "B-01"

// ---------- stări ----------
data ValidatedRequest = ReservationId AND StudentId AND SpaceId AND SpaceType
                    AND TimeSlot AND Duration
                    AND ManualApproval: LibrarianId opțional
data ApprovalDecision = Approved(ValidatedRequest AND ApprovedBy)
                     OR AwaitingApproval(ValidatedRequest)
data PendingRequest = ReservationId AND StudentId AND SpaceId AND SpaceType
                  AND TimeSlot AND Duration AND RequestedAt
data ApprovedRequest = ReservationId AND StudentId AND SpaceId AND SpaceType
                   AND TimeSlot AND Duration AND ApprovedBy AND ConfirmedAt AND ReminderAt

data ApprovalRequest = UnvalidatedApprovalRequest OR ValidatedRequest
                    OR PendingRequest OR ApprovedRequest

// ---------- ieșiri ----------
data ReservationConfirmed = ReservationId AND StudentId AND SpaceId AND TimeSlot
                        AND ApprovedBy AND ConfirmedAt AND ReminderAt
data ApprovalRequested = ReservationId AND StudentId AND SpaceId AND TimeSlot
                     AND Duration AND RequestedAt
data ConfirmReservationFailed = ValidationFailed OR AlreadyDecided OR NotPending
                             OR UnknownLibrarian
data ValidationFailed = list of ValidationError
data ValidationError = InvalidReservationId OR InvalidStudentId OR InvalidSpaceId
                    OR InvalidSpaceType OR InvalidTimeSlot(TimeSlotError)
data AlreadyDecided = ReservationId AND CurrentStatus   // ReservationCreated primit din nou
data NotPending = ReservationId AND CurrentStatus       // aprobare pentru o cerere care nu așteaptă
data UnknownLibrarian = LibrarianId

// ---------- pași ----------
substep "Validează cererea" =
  input: UnvalidatedApprovalRequest
  output: ValidatedRequest OR ConfirmReservationFailed
  dependencies: existingRequest, knownLibrarians
  dacă LibrarianId lipsește (cererea vine din ReservationCreated):
      parsează toate câmpurile (Result.Combine); dacă există erori → ValidationFailed
      dacă există deja o cerere salvată pentru rezervare → AlreadyDecided
  dacă LibrarianId există (aprobare din interfață):
      dacă ReservationId nu e valid → ValidationFailed
      dacă cererea salvată lipsește sau nu e Pending → NotPending
      dacă LibrarianId nu e valid sau nu e în knownLibrarians → UnknownLibrarian
      altfel datele vin din cererea Pending, cu ManualApproval = LibrarianId
  → ValidatedRequest

substep "Decide" =
  input: ValidatedRequest
  output: ApprovalDecision
  dependencies: policy.ApprovalThreshold
  dacă ManualApproval există → Approved, ApprovedBy = Librarian(ManualApproval)
  altfel dacă Duration ≤ ApprovalThreshold (2 h) → Approved, ApprovedBy = Automatic
  altfel → AwaitingApproval
  // nu poate eșua

substep "Finalizează" =
  input: ApprovalDecision
  output: ApprovedRequest OR PendingRequest
  dependencies: policy.ReminderLead, now
  Approved → ApprovedRequest cu ConfirmedAt = now
             și ReminderAt = StartsAt − ReminderLead (30 min)
  AwaitingApproval → PendingRequest cu RequestedAt = now
  // nu poate eșua; ambele ramuri sunt succes și produc câte un eveniment
```

### Salvarea

- O cerere nouă se inserează. Cheia primară e `ReservationId`, deci un al doilea `ReservationCreated` pentru aceeași rezervare nu poate crea o a doua cerere.
- O aprobare manuală trece cererea din `Pending` în `Approved` printr-un `UPDATE … WHERE Status = 'Pending'`. Dacă doi bibliotecari aprobă în același timp, doar unul reușește; celălalt primește `NotPending` (HTTP 409).

| Eroare | Cod HTTP (la aprobarea din interfață) |
| --- | --- |
| `Validation` | 400 |
| `UnknownLibrarian` | 403 |
| `AlreadyDecided`, `NotPending` | 409 |

## Decizii de domeniu

| Întrebare | Decizie |
| --- | --- |
| Ce înseamnă „interval lung”? | Peste 2 ore. Cum sălile individuale au maximum 2h, doar sălile de grup între 2 și 4 ore cer aprobare |
| Cum se autentifică bibliotecarul în interfață? | Fără autentificare reală: `LibrarianId` ales dintr-o listă fixă |
| Ce se întâmplă cu o cerere `Pending` neaprobată până la începerea intervalului? | Expiră automat (workflow separat, în afara happy path-ului) |
| Bibliotecarul poate respinge? | Da, dar respingerea rămâne în afara happy path-ului |
