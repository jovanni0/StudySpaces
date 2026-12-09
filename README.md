# StudySpaces

Sistem pentru rezervarea sălilor de studiu individuale și de grup din bibliotecă și cămin, realizat pentru proiectul de la PSSC.

Studentul caută un spațiu liber și îl rezervă. Rezervarea se confirmă automat sau, pentru intervalele mai lungi de 2 ore, după aprobarea bibliotecarului. La sosire, studentul își face check-in.

## Contexte și workflow-uri

| Context | Workflow | Declanșat de | Rezultat |
| --- | --- | --- | --- |
| Rezervări | Creează rezervarea | Student (`POST /reservations`) | `ReservationCreated` |
| Aprobări | Confirmă rezervarea | `ReservationCreated` sau bibliotecarul, din interfață | `ReservationConfirmed` / `ApprovalRequested` |
| Utilizare | Înregistrează prezența | Student (`POST /check-ins`) | `CheckedIn` |

Fiecare workflow e o compunere de trei operații pure (validare, reguli de domeniu, finalizare), cu erorile reprezentate ca `Result`, nu ca excepții. Definițiile complete sunt în [`docs/workflows`](docs/workflows).

## Arhitectură

- Fiecare context are propriul domeniu, propria schemă în baza de date și propriul API.
- Contextele comunică **asincron**, prin evenimente de integrare publicate pe Azure Service Bus (topicuri `reservations`, `approvals`, `usage`), în format CloudEvents.
- Singurul cod comun între contexte e în `Shared/`: nucleul funcțional (`Result`, `Option`), abstracțiile de mesagerie și contractele evenimentelor.

```
Shared/         Functional, Events, Events.ServiceBus, Contracts
Reservations/   Domain, Domain.Tests, Data, Api
Approvals/      Domain, Domain.Tests, Data, Api
Usage/          Domain, Domain.Tests, Data, Api
SQL/            scriptul bazei de date (o bază, câte o schemă pe context)
infra/          configurația emulatorului Service Bus
docs/           Event Storming, workflow-uri, ADR-uri
```

## Tehnologii

.NET 10, C# 14, ASP.NET Core Minimal API, EF Core cu SQL Server, Azure Service Bus (emulator local), xUnit v3, Docker Compose.

## Rulare

```bash
cp .env.example .env
docker compose up -d     # SQL Server, scriptul bazei de date, emulatorul Service Bus
dotnet build
```

Configurează conexiunea la baza de date pentru ambele API-uri în User Secrets (înlocuiește `<parola din .env>` cu valoarea `MSSQL_SA_PASSWORD`):

```bash
dotnet user-secrets init --project Reservations/StudySpaces.Reservations.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=StudySpaces;User Id=sa;Password=<parola din .env>;TrustServerCertificate=True" --project Reservations/StudySpaces.Reservations.Api

dotnet user-secrets init --project Approvals/StudySpaces.Approvals.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=StudySpaces;User Id=sa;Password=<parola din .env>;TrustServerCertificate=True" --project Approvals/StudySpaces.Approvals.Api
```

Apoi pornește cele trei API-uri (`StudySpaces.Reservations.Api`, `StudySpaces.Approvals.Api`, `StudySpaces.Usage.Api`) din mediul `Development`. Rezervările publică `ReservationCreated`, iar API-ul de aprobări consumă evenimentul, salvează cererea și publică `ApprovalRequested` sau `ReservationConfirmed`. Pentru o cerere în așteptare, folosește `GET /approvals/pending` și `POST /approvals/{reservationId}/approve` cu un `LibrarianId` configurat (`B-01`, `B-02` sau `B-03`).

## Echipa

| Membru | Grupa | Responsabilitate |
| --- | --- | --- |
| … | … | Rezervări, partea comună |
| … | … | Aprobări |
| … | … | Utilizare |