# OptionC_CatholicConnect

Catholic Connect: a .NET 10 microservice backend (YARP gateway + one service per domain area) on **SQL Server** with Dapper and stored procedures. Frontend setup is pending.

## Layout

```text
Source/
  Backend/
    CatholicConnect.slnx
    src/
      Gateway/CatholicConnect.Gateway           YARP gateway, start page, Swagger UI and Scalar (port 5100)
      Services/{Acutis,Diocese,Parish,Event,Donor}/
        CatholicConnect.{S}Service.API            host: controller, validator, appsettings
        CatholicConnect.{S}Service.Application    business layer: contract, service, message catalog
        CatholicConnect.{S}Service.Infrastructure data layer: repository, DTO/Result, QueryText.cs, Params.cs, StoredProcedure.cs
      Shared/
        CatholicConnect.Core                      controller base, ResultArgs handling, JWT/Swagger/FluentValidation, Serilog (SQL Server sink)
        CatholicConnect.Persistence               Handlers/DapperHandler only (SqlConnection, no Entity Framework)
        CatholicConnect.Unified                   constants, ResultArgs, helpers, mail, file handler
    tests/                                      xUnit projects mirroring src/
  Database/{1.GoLiveScript,2.Script}            T-SQL scripts (SQL Server Management Studio)
  Frontend/                                     placeholder
Doc/                                            documents (index: Doc/README.md)
.claude/                                        architecture notes and skills (backend-api-standards, microservice-scaffold, frontend placeholder)
CLAUDE.md                                       working agreements and which standard to load for which task
```

| Host | Port | Gateway prefix |
|---|---|---|
| Gateway | 5100 | |
| Acutis | 5101 | `/acutis` |
| Diocese | 5102 | `/diocese` |
| Parish | 5103 | `/parish` |
| Event | 5104 | `/event` |
| Donor | 5105 | `/donor` |

Next free port: 5106.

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
dotnet run --project src/Services/Acutis/CatholicConnect.AcutisService.API --launch-profile http
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile http   # http://localhost:5100/
```
