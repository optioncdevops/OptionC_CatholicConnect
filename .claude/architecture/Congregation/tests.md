# Congregation Service - Tests

> **Scope:** the test part of `backend.md` of the Congregation service: the test inventory (counts and files), how the tests are laid out, and the database and end-to-end scripts. Identity, rules, settings and run commands are in `backend.md`.

## 6. Tests

**Counts (RC10, 2026-11-23, full solution run):** `CatholicConnect.Congregation.API.Tests` 108, `CatholicConnect.Congregation.Application.Tests` 109 (new projects). Of these, 196 tests moved from the Diocese test projects (the RC6, RC7 and RC9 portal tests, renamed with the code) and 21 are new: `GetSession`, `CheckFeatureAccessAsync` by right, verb and the Provincial rule, `FeatureAccessFilter` (feature, verb, Provincial), the audience check at start-up, the refusal of a staff token and of a congregation token by the default schemes, the report validator registration and the Swagger documentation. Solution after RC10: 17,420 passed, 0 failed (17,391 before; Diocese API 2,850 -> 2,754, Diocese Application 1,204 -> 1,100, DPCommon 502 -> 506 with `CongregationReportParametersTests` moved there, Gateway 85 -> 93 with `GatewaySettingsFilesTests`: seven services, `/congregation` on 5087, four environments).

**2026-11-30 (the Seminaries page, Seminary Portal owner side):** `CatholicConnect.Congregation.API.Tests` 121: + `Controllers/Seminary/SeminaryControllerTests.cs`, and `Security/CongregationSecurityTests.Controllers_NoneNamesASecondScheme` now counts 13 controllers. The service and validator tests of the shared `OwnerSeminary` feature are in the DPCommon test project (`../Platform/backend.md` section 1.1). All pass; build 0 errors, 0 warnings.

**Counts (Institutions IN1, 2026-12-01, full solution run before the review fixes):** API 156, Application 110 (all pass). New: `API.Tests/Controllers/Institution/{InstitutionControllerTests,InstitutionParishControllerTests}.cs` with `Controllers/InstitutionFakes.cs`, `Security/InstitutionAccessTests.cs`, `Validators/Institution/InstitutionQueryDTOValidatorTests.cs`, `Validators/Assignment/AssignmentQueryDTOValidatorTests.cs`; the Work cases removed from the screen classes.

**Counts (Institutions IN2, 2026-12-02):** API 181 (Application not rerun). `API.Tests/Controllers/Institution/InstitutionControllerTests.cs` covers `RevokeInstitutionAdministrator` and `ReplaceInstitutionAdministrator` (with `Controllers/InstitutionFakes.cs`); the service and validators are tested in DPCommon (`../Platform/backend.md` section 1.1).

**Counts (Institutions IN4 / IN5, 2026-12-04, lead run):** API **197**, Application **110**. New `API.Tests/Controllers/InstitutionReport/InstitutionReportControllerTests.cs` (with `Controllers/InstitutionReportFakes.cs`) and `Controllers/InstitutionCompliance/InstitutionComplianceControllerTests.cs` (with `Controllers/InstitutionComplianceFakes.cs`): token, feature 8 Provincial only, GET only, no scope column in the query, service calls, status mapping; `CongregationSecurityTests.Controllers_NoneNamesASecondScheme` counts 15 controllers. The services, validators and repository scope are tested in DPCommon (1,092). `API.Tests/ServiceExtensionTests.cs` (2026-12-04, API 198) checks that every CatholicConnect interface a controller takes is registered by `AddDIServicesSetup` (it caught the missing DPCommon report and compliance registrations, now fixed). Results: `.claude/phases/Institution/phase-4-reports-and-dashboards/TEST.md`, `phase-5-staff-tracking/TEST.md`.

**After the merge of `dev` (Seminary) into `dev_institution` (2026-12-07):** `CongregationSecurityTests.Controllers_NoneNamesASecondScheme` counts 16 controllers (the 15 of Institutions IN4 / IN5 and Seminary).


**Layout** (`Source/Backend/tests/Services/Congregation/`):

| Project | Files |
|---|---|
| `CatholicConnect.Congregation.API.Tests` | `Controllers/CongregationControllerTests.cs` (Authentication, Dashboard, Presence, House options, User), `Controllers/ScreenControllerTests.cs` (House .. Parish), `Controllers/Report/ReportControllerTests.cs`, `Controllers/CongregationControllerSwaggerDocsTests.cs`; hand-written fakes `Controllers/{Fakes,CongregationFakes,ScreenFakes}.cs`; `Validators/CongregationValidatorTests.cs`, `Validators/Report/ReportValidatorTests.cs`; `Security/CongregationSecurityTests.cs` (token round trip, audience check, scheme refusals, `FeatureAccessFilter`) |
| `CatholicConnect.Congregation.Application.Tests` | `Services/Authentication/AuthenticationServiceTests.cs`, `Services/Report/ReportServiceTests.cs`, `Services/ScreenServicesTests.cs`, `Services/ReadAndUserServicesTests.cs`; fakes `Services/{Fakes,CongregationFakes,ScreenFakes}.cs` |

The table-driven multi-feature classes (`CongregationControllerTests`, `ScreenControllerTests`, `ScreenServicesTests`, `ReadAndUserServicesTests`) stay whole at the folder root; open item: split them per feature folder (rule 0.23, folders that mirror the source).

**Diocese side:** `tests/Services/Diocese/CatholicConnect.Diocese.API.Tests/Security/CongregationPortalMovedTests.cs` (new in RC10) checks that the Diocese API has no portal controller and one JWT scheme.

**Database tests** (`Source/Tests/Database/ReligiousCongregation/phase-10-congregation-service/`): `db-test-440-congregation-schema.sql` 24 / 26 (the 2 failing cases are "dbo copies dropped" and "no object references a dropped dbo name": script 454 is not applied); the RC6, RC7 and RC8 database tests re-run against the Congregation names (copies `db-test-350/390/370-on-congregation-schema.sql`): 67 / 67, 84 / 84, 45 / 45; rolled back, 0 rows left.

**Database tests of Institutions IN1** (not run, the scripts are not applied): `Source/Tests/Database/Institution/phase-1-switch-over/db-test-796-797-scope.sql`, `db-test-799-803-assignments.sql`, `db-test-804-813-procedures.sql`.

**End-to-end** (open since Institutions IN1: `e2e-rc4.ps1`, `e2e-rc5.ps1`, `e2e-rc7.ps1`, `e2e-rc9.ps1` still call the retired Work objects and are to be rewritten; no `e2e-in1.ps1` yet) (`Source/Tests/E2E/ReligiousCongregation/phase-6-*` to `phase-9-*`, this API on :5087, the Diocese API on :5083, the ParishAcutis API on :5081, Development settings, the database only through the environment; 2026-11-23): e2e-rc6 61 / 61 (58 + 3 new RC10 cases: T5m server menu of the Provincial, T5s GetSession, T14m Local Superior menu), e2e-rc7 41 / 41, e2e-rc8 17 / 17, e2e-rc9 24 / 24; 0 rows left each. Gateway: `http://localhost:5080/congregation/swagger/docs.json` = `["Congregation"]`, an anonymous `/congregation/api/v1/Dashboard/GetDashboard` = 401.
