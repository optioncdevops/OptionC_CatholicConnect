# Seminary Service - Tests

> **Scope:** section 6 of `backend.md` of the Seminary service, in its own file since module 3 (2026-11-30): the test projects, their layout and counts. Identity, features, settings and open items are in `backend.md`; the endpoints in `endpoints.md`.

## 6. Tests

**Counts (2026-12-01, after module 9, full solution run):** `CatholicConnect.Seminary.API.Tests` 282, `CatholicConnect.Seminary.Application.Tests` 500, all passing; build 0 errors, 0 warnings. The only failures of the solution run are the four pre-existing Core tests (`../Platform/backend.md` section 7 item 16). Earlier: 36 + 25 after module 1, 72 + 68 after module 2, 104 + 93 after module 3, 118 + 109 after module 4, 154 + 133 after module 5, 199 + 266 after module 6, 235 + 349 after module 7, 256 + 425 after module 8.

**Layout** (`Source/Backend/tests/Services/Seminary/`, folders that mirror the source, rule 0.23):

| Project | Files |
|---|---|
| `CatholicConnect.Seminary.API.Tests` | `Controllers/Seminary/SeminaryControllerSwaggerDocsTests.cs` (the Swagger text of every controller and action); `Controllers/{Authentication,SeminaryProfile,Staff,Settings,Application,Seminarian,Formation,Evaluation,Academics,Internship,Milestone}/*ControllerTests.cs` (`Authentication/AuthenticationFakes.cs`); `Validators/Authentication/{SignInDTOValidatorTests,ChooseSeminaryDTOValidatorTests}.cs`, `Validators/{SeminaryProfile,Staff,Settings,Application,Seminarian,Formation,Evaluation,Academics,Internship,Milestone}/*ValidatorTests.cs`; `Security/SeminarySecurityTests.cs`; shared fakes in `Fakes/` (`FakeSetupServices`, `FakeApplicationService`, `FakeSeminarianService`, `FakeFormationService`, `FakeEvaluationService`, `FakeAcademicsService`, `FakeInternshipService`, `FakeMilestoneService`, `ControllerAccess`) |
| `CatholicConnect.Seminary.Application.Tests` | `Services/{Authentication,SeminaryProfile,Staff,Settings,Application,Seminarian,Formation,Evaluation,Academics,Internship,Milestone}/*ServiceTests.cs`; fakes `Services/Authentication/AuthenticationFakes.cs`, `Services/Application/ApplicationFakes.cs` |

`FormationServiceTests` (since the module 5 review, 2026-12-01) , `AcademicsServiceTests`, `InternshipServiceTests` and `MilestoneServiceTests` (with a theory over every check label) are table-driven: every outcome of each method, plus 401 and 500 per method; the Formation validator tests were extended.

Dashboard (2026-12-02): `API.Tests/Controllers/Dashboard/DashboardControllerTests.cs` (class access feature 1, no group, one service call, status mapping; `Fakes/FakeDashboardService.cs`) and `Application.Tests/Services/Dashboard/DashboardServiceTests.cs` (401 without a seminary, 200 with the result, 500 on failure).

The module 2 API tests were moved on 2026-11-30 (module 3) from `Controllers/Setup/SetupControllerTests.cs` and `Validators/Setup/SetupValidatorTests.cs` into the per-controller folders above (the open item of module 2 is settled).

**Shared tests that came with this service:** `CatholicConnect.Unified.Tests`: `UserContextDataTests` (the seminary claims, +3, module 1), `FileSignatureTests` and a `ConversionHelper.ToDateOnly` test (module 3); `CatholicConnect.Gateway.Tests`: `EveryEnvironment_RoutesTheNineServices`, `EveryEnvironment_RoutesSeminaryToPort5089`.

A new controller, action, service or validator gets its tests in the same change (`API.Tests/Controllers/{Feature}`, `API.Tests/Validators/{Feature}`, `Application.Tests/Services/{Feature}`). No database or e2e test exists yet (the scripts are applied since 2026-12-01; only a sign-in smoke test was run, `backend.md` section 8).
