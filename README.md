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
Shared/         Functional, Events, Events.ServiceBus, Contracts, Hosting (ceas, CORS)
Reservations/   Domain, Domain.Tests, Data, Api
Approvals/      Domain, Domain.Tests, Data, Api
Usage/          Domain, Domain.Tests, Data, Api
Web/            interfața de test (HTML + JS)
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

Fiecare API are nevoie de conexiunea la baza de date în User Secrets. ID-ul de User Secrets e definit în `Directory.Build.props`, deci **nu** rula `dotnet user-secrets init`. Înlocuiește `<parola din .env>` cu valoarea `MSSQL_SA_PASSWORD` și folosește ghilimele simple (parola poate conține `!`, pe care bash îl interpretează între ghilimele duble):

```bash
for api in Reservations/StudySpaces.Reservations.Api Approvals/StudySpaces.Approvals.Api Usage/StudySpaces.Usage.Api; do
  dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
    'Server=localhost,1433;Database=StudySpaces;User Id=sa;Password=<parola din .env>;TrustServerCertificate=True' \
    --project "$api"
done
```

Apoi pornește totul:

```bash
./run-all.sh    # docker compose, build și cele patru proiecte; Ctrl+C le oprește pe toate
```

| Proiect | Adresă |
| --- | --- |
| Interfața de test | http://localhost:5100 |
| Rezervări | http://localhost:5101 |
| Aprobări | http://localhost:5102 |
| Utilizare | http://localhost:5103 |

La pornire, listenerii Service Bus pot afișa câteva erori `Connection reset` cât timp emulatorul încă pornește. Se opresc singure.

## Testare din interfață

- **Student / Bibliotecar:** cereri manuale (caută o sală, rezervă, aprobă, check-in).
- **Scenarii:** zece scenarii care rulează automat și verifică răspunsurile: confirmare automată, aprobare de bibliotecar, check-in reușit și refuzat, rezervare respinsă, student blocat (`LM99999`), concurență pe același interval, idempotența evenimentelor. Variantele marcate „tu” sunt mixte: scenariul pregătește datele și așteaptă să faci tu pasul manual (aprobarea sau check-in-ul). Modul pas cu pas oprește după fiecare pas.
- **Ceas:** ora simulată se setează din interfață și se aplică pe toate API-urile.

Endpoint-uri disponibile doar în `Development`:

| Endpoint | Rol |
| --- | --- |
| `GET/PUT/DELETE /dev/clock` | Citește, setează sau resetează ora simulată (pe fiecare API) |
| `POST /dev/events/...` (Rezervări) | Publică manual evenimente, pentru testarea idempotenței |

## Limitări cunoscute

- Nu există outbox: salvarea în baza de date și publicarea evenimentului nu sunt o singură tranzacție. Aprobări acoperă cazul retrimițând decizia la o livrare repetată; Rezervări și Utilizare nu.
- Limita zilnică pe student nu e protejată pentru cereri simultane pe săli diferite (blocarea e pe sală).
- Reminder-ul de dinainte de rezervare, no-show-ul și blocarea automată (`StudentBlocked`) nu sunt implementate.
- Blocarea lui `LM99999` din scriptul SQL expiră după 7 zile de la crearea bazei; recreează volumul (`docker compose down -v`) pentru a o reface.
- Emulatorul Service Bus nu păstrează mesajele între reporniri.

## Echipa

| Membru | Grupa | Responsabilitate |
| --- | --- | --- |
| Cucea Ioan | … | Rezervări, partea comună |
| Mihoc Rares-Ionut | … | Aprobări |
| Goron Emanuel | … | Utilizare |
