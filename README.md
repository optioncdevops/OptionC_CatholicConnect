# OptionC_CatholicConnect

Catholic Connect: a .NET 10 microservice backend (YARP gateway + one service per domain area) on **SQL Server** with Dapper and stored procedures. Frontend setup is pending.

## Layout

```text
Source/
  Backend/
    CatholicConnect.slnx
    src/
      Gateway/CatholicConnect.Gateway           YARP gateway, start page, Swagger UI and Scalar (port 5080)
      Services/{ParishAcutis,Diocese,Parish,Event,Donor,Congregation,Seminary,AIAssistant,JobPortal,Institution}/
        CatholicConnect.{S}.API            host: controller, validator, appsettings
        CatholicConnect.{S}.Application    business layer: contract, service, message catalog
        CatholicConnect.{S}.Infrastructure data layer: repository, DTO/Result, QueryText.cs, Params.cs, StoredProcedure.cs
      Report/CatholicConnect.Report.{API,Application,Infrastructure}   the Report service (same layers plus DevExpress Reporting; outside Services/ by owner decision)
      Shared/
        CatholicConnect.Core                      controller base, ResultArgs handling, JWT/Swagger/FluentValidation, Serilog (SQL Server sink)
        CatholicConnect.Persistence               Handlers/DapperHandler only (SqlConnection, no Entity Framework)
        CatholicConnect.Unified                   constants, ResultArgs, helpers, mail, file handler
        Common/DPCommon                           Application + Infrastructure only, shared by Diocese, Parish and Congregation (no API, injected like their own services)
        Common/EDCommon                           Application + Infrastructure only, shared by Event and Donor (no API, injected like their own services)
    tests/                                      xUnit projects mirroring src/
  Database/{1.GoLiveScript,2.Script}            T-SQL scripts (SQL Server Management Studio)
  Frontend/                                     placeholder
Doc/                                            documents (index: Doc/README.md)
.claude/                                        architecture notes and skills (backend-api-standards, microservice-scaffold, frontend placeholder)
CLAUDE.md                                       working agreements and which standard to load for which task
```

| Host | Port | Gateway prefix |
|---|---|---|
| Gateway | 5080 | |
| ParishAcutis | 5081 | `/parish-acutis` |
| Diocese | 5083 | `/diocese` |
| Parish | 5084 | `/parish` |
| Event | 5085 | `/event` |
| Donor | 5086 | `/donor` |
| Congregation | 5087 | `/congregation` |
| Report | 5088 | `/report` (in `src/Report`; no frontend app of its own, its reports are shown in `parish-acutis`) |
| AIAssistant | 5082 | `/ai-assistant` (AI Integration module, 2026-12-07, with the token savings, any provider and models, and many keys per customer of 2026-12-08, and the token limit and models on the key of 2026-12-09 (the token budgets and model prices were removed): 70 endpoints (the AI Settings page of 2026-12-10 added 4: the AIChat and AIRetention tuning values stored in the database): the portal chat and status for Diocese and Parish users (the portal comes from the `Portal` token claim), and the Acutis staff management of customers (own keys and linked platform keys), usage, keys with their token limit and models, providers, knowledge and its freshness, rules, and the FAQ answer store with the top questions; no frontend app of its own: eight management modules in `parish-acutis`, the chat side panel in `diocese` and `parish`; scripts 001 to 058, 070, 071 and 072 in `Source/Database/AIAssistant/`, applied to the shared development database (001 to 052 on 2026-12-08, 053 to 058 and 070 to 072 on 2026-12-09), not to Pilot, Staging or Live; three provider adapters for the four kinds: Anthropic, OpenAI and OpenAI-compatible, Gemini, none tested against a real provider yet) |
| Seminary | 5089 | `/seminary` (the Seminary Portal; frontend app `seminary`, port 5189) |
| JobPortal | 5090 | `/job-portal` (skeleton; frontend app `job-portal`, 5190) |
| Institution | 5091 | `/institution` (Institutions IN2; on 5089 until 2026-12-07; app `institution`, dev port 5191) |

Next free port: 5092 (5089 was planned for the Institution service, phase IN2, but the Seminary service uses it; JobPortal took 5090 on 2026-12-02; the Institution service uses 5091 since 2026-12-08).

## Data access

Each service's Infrastructure project holds three files next to its repository:

- `QueryText.cs`: raw T-SQL text constants (when a statement is not a stored procedure).
- `StoredProcedure.cs`: stored procedure names.
- `Params.cs`: SQL parameter names in nested classes: `Params.Common` (ActionId, paging, parameters shared by controllers) and `Params.{Controller}` per API controller (`Params.Parish.Id`).

Repositories inject `IDapperHandler` (`CatholicConnect.Persistence.Handlers`) and pass `CommandType.StoredProcedure` for procedures. Connection strings are in each API project's `appsettings.{Environment}.json` (`ConnString`, `AuditLogDB`); Development uses Windows authentication on `localhost`, the other environments hold placeholders to be supplied from the environment or user secrets.

## Build and run

```powershell
cd Source/Backend
dotnet build CatholicConnect.slnx
dotnet test CatholicConnect.slnx
dotnet run --project src/Services/ParishAcutis/CatholicConnect.ParishAcutis.API --launch-profile http
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http   # http://localhost:5080/
```
