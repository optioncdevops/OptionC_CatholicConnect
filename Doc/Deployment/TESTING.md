# Testing the pipeline

Three levels: what was tested before the pipeline was handed over (A), what must be proven on the real server and in
GitHub before production use (B), and what runs automatically from now on (C).

## A. Off-server test suite (done, 2026-11-16)

`deployment/tests/run-offserver-tests.sh` runs the real scripts of `deployment/powershell` (PowerShell 7.5 on Linux)
against a synthetic repository with the same project graph as `Source/Backend`, a fake `appcmd.exe`
(`fake-appcmd.ps1`, IIS configuration kept in JSON) and fake IIS sites (`fake-iis-http.py`, which serve whatever folder
the fake IIS points at and answer 502 when a release is marked broken). Result: **51 passed, 0 failed**.

| Area | Scenarios proven |
|---|---|
| Change detection | frontend only; gateway only; one API; `DPCommon` -> Diocese + Parish; `EDCommon` -> Event + Donor; `Persistence` -> six APIs (not the gateway); `Core` -> gateway + six APIs; `Directory.Build.props` -> every backend component; tests only (build, no deploy); database script (no deploy, flagged); documentation (nothing); unknown base (everything); `modules.json` dependencies out of step with the code (failure) |
| Packaging | valid frontend dist packaged; placeholder API URL in the bundle refused; `index.html` pointing at a missing asset refused; manifest and checksums written and validated |
| Deployment | first deployment of four components from the pre-pipeline folders; server `appsettings.Live.json` and frontend `web.config` kept; `serilogs` linked to the shared folder; only the deployed API pools recycled; an unrelated site untouched; no secret in logs, state or inventory; `auto` with an unchanged release deploys nothing; dry run changes nothing; `auto` deploys only the changed component |
| Failures and rollback | shared-library release where one API fails its health check -> both APIs switched back (group rollback, exit 1); frontend with a missing asset -> rolled back; tampered artifact, wrong commit, binding drift, pool shared with an unrelated site, concurrent deployment, unknown component -> refused before any change (exit 3); manual rollback to the previous and to a kept version |
| Health | gateway routing passes; gateway routing fails when a routed API is down; IIS configuration check passes |
| Inventory | the four components recognised from folder contents; no secret in the output |

Also checked: every script parses in PowerShell 7; the workflows pass `actionlint` 1.7.7; the pinned SHAs resolve to the
named tags of the official actions.

**Not covered off-server** (must be proven in part B): `dotnet publish` of the real projects (no .NET SDK was
available in the test environment), the GitHub workflows themselves, real `appcmd.exe` output, NTFS permissions
(`icacls`), directory junctions, the Windows event log check, Windows PowerShell differences, real IIS restart timing.

Run the suite: `bash deployment/tests/run-offserver-tests.sh` (needs pwsh 7, python3, git, zip, jq). CI runs it
whenever `deployment/` or `.github/` changes and on every master build.

## B. End-to-end checklist on GitHub and the production server

Record the run link and the result of each line. Do them in this order; stop at the first failure.

| # | Test | Expected |
|---|---|---|
| 1 | Pull request changing only a frontend app | CI builds that app only; backend job skipped; `CI result` green |
| 2 | Pull request changing only the gateway | Backend build and tests run; change detection lists `gateway` only |
| 3 | Pull request changing one API's Application project | Detection lists only that API |
| 4 | Pull request changing `CatholicConnect.Core` | Detection lists the gateway and all six APIs |
| 5 | Pull request with a compile error / failing test / lint error | CI red; nothing packaged |
| 6 | Merge to master | CI packages 13 artifacts; manifest and SHA256SUMS valid; Release `v{version}` created as pre-release with all assets |
| 7 | Re-run the Release workflow for the same CI run | "already exists; nothing to do" |
| 8 | Deploy production from a non-master branch | `validate` fails at "Only from master" |
| 9 | Deploy production with a tampered asset (upload a modified zip to a test release) | `validate` fails on the checksum |
| 10 | Deploy production, then reject in the environment | `deploy` never starts; nothing on the server changes |
| 11 | `Test-IISConfiguration.ps1 -CheckPrerequisites` on the server | Every confirmed component and the prerequisites pass |
| 12 | Dry run, `components` = one frontend, approve | Exit 0; IIS unchanged; log written in `logRoot` |
| 13 | Real run, one frontend | Site serves the new `index.html`; physical path under `Releases\{version}`; server `web.config` kept; other sites untouched |
| 14 | Real run, one API | API restarts once; `/swagger/docs.json` 200 locally and through the gateway; `serilogs` in `Shared\`; `web.config` and `appsettings*.json` identical to before (compare hashes); pool account has read access |
| 15 | Real run, the gateway | Start page 200; every API route 200 |
| 16 | Failed health check (deploy a release while temporarily pointing that component's `health.url` at a wrong port in a test branch configuration, or stop its pool during the warm-up) | Component and group rolled back; exit 1; site serves the previous folder |
| 17 | Manual `Rollback-IISModule.ps1 -ToPrevious` for one API | Previous folder active, health passes |
| 18 | Multi-module release (a `DPCommon` change) with `components` = `auto` | Exactly Diocese and Parish APIs deployed, in one group |
| 19 | `auto` again with the same release | "Nothing to deploy" |
| 20 | Check the audit | Log and JSON record contain id, version, commit, run, requester, approvers, identity, components, previous/new versions, sites, health, rollback status, final status, and no secret |
| 21 | Critical workflow by hand after the first real deployment | Sign in to each deployed portal and open one list page (the pipeline has no credentials, so this step is manual) |

## C. Continuous

- Every pull request: build, tests, lint, typecheck, change detection, and the off-server suite when the pipeline changes.
- Every master build: full build and tests, packaging, manifest validation, the off-server suite.
- Every deployment: release validation twice, IIS checks before any change, health and routing checks after.
