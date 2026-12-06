# Event Storming: Sistem de rezervare a spațiilor de studiu

Happy path: **studentul rezervă → rezervarea e confirmată → studentul face check-in**. Trei contexte, câte un workflow cu trei operații fiecare, legate prin evenimente pe Azure Service Bus (Lucrarea 8).

| Context | Workflow | Declanșat de | Fișier |
| --- | --- | --- | --- |
| Rezervări | Creează rezervarea | comanda `CreateReservation` (student) | [creeaza-rezervarea.md](workflows/creeaza-rezervarea.md) |
| Aprobări | Confirmă rezervarea | evenimentul `ReservationCreated` sau comanda `ApproveReservation` (bibliotecar, din interfață) | [confirma-rezervarea.md](workflows/confirma-rezervarea.md) |
| Utilizare | Înregistrează prezența | comanda `CheckIn` (student) | [inregistreaza-prezenta.md](workflows/inregistreaza-prezenta.md) |

## Cronologia evenimentelor

1. **Student → Rezervări:** `CreateReservation` → `ReservationCreated`
2. **Rezervări → Aprobări (coadă):** `ReservationCreated` → `ConfirmReservation`
    - interval scurt → `ReservationConfirmed`
    - interval lung → `ApprovalRequested`; cererea apare în lista `PendingApproval` din interfață
3. **Bibliotecar → Aprobări (doar pentru intervale lungi):** `ApproveReservation` → `ReservationConfirmed`
4. **Aprobări → Rezervări și Utilizare (coadă):** `ReservationConfirmed`
    - Rezervări marchează rezervarea `Confirmed`
    - Utilizare salvează prezența așteptată și programează reminder-ul de cu 30 de minute înainte
5. **Student → Utilizare:** `CheckIn` → `CheckedIn`
6. **Utilizare → Rezervări (coadă):** `CheckedIn` → rezervarea marcată `Used`

În afara happy path-ului: anularea de către student, respingerea de către bibliotecar, no-show-ul (`NoShowRecorded`) și blocarea după 3 no-show-uri (`StudentBlocked`, consumat de Rezervări).

## Agregate

| Context | Agregat | Ce păzește |
| --- | --- | --- |
| Rezervări | `Reservation` | Statusul rezervării, care avansează doar înainte |
| Rezervări | `SpaceSchedule` | Rezervările aceluiași spațiu nu se suprapun |
| Aprobări | `ApprovalRequest` | O singură decizie per rezervare; aprobare manuală doar de la bibliotecar |
| Utilizare | `Attendance` | Un singur check-in, doar în fereastra de timp, doar de titular |
| Utilizare | `StudentPenalty` | 3 no-show-uri = blocare 7 zile (în afara happy path-ului) |

## Cozi (`infra/servicebus/Config.json`)

| Topic | Publicat de | Subscripții | Evenimente |
| --- | --- | --- | --- |
| `reservations` | Rezervări | `approvals` | `ReservationCreated` |
| `approvals` | Aprobări | `reservations`, `usage` | `ApprovalRequested`, `ReservationConfirmed` |
| `usage` | Utilizare | `reservations` | `CheckedIn`, `StudentBlocked` |

Fiecare eveniment are un `EventType` stabil și versionat (ex. `study-spaces.reservation.created.v1`), folosit pentru rutare, ca în Lucrarea 8. Toți consumatorii sunt idempotenți, pentru că un mesaj poate fi livrat de mai multe ori.

## Interfața grafică (minimală)

| Ecran | Cine | Endpoint-uri |
| --- | --- | --- |
| Caută și rezervă | Student | `GET /spaces/available`, `POST /reservations` |
| Rezervările mele + check-in | Student | `GET /reservations?studentId=`, `POST /check-ins` |
| Cereri de aprobat | Bibliotecar | `GET /approvals/pending`, `POST /approvals/{reservationId}/approve` |
