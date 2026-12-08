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
| AIAssistant | 5082 | `/ai-assistant` (AI Integration module, 2026-12-07: 7 endpoints, AI Customers for Acutis staff; no frontend app of its own: its pages go into `parish-acutis`, `diocese` and `parish`) |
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
