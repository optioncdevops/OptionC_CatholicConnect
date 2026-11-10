# Phase 7 - test plan and results

Planned cases; every case is `Not Run` until the phase is built. `Required` = must pass before the phase closes. Add the concrete steps and the actual results when the case is run, and extend the list as the design settles. The coverage check (skill section 11) is filled at the end.

## 1. Scope and environment

Items 6.6, 6.7, 3.5, 4.5, 4.6, 7.4 of `Doc/Migration/ParishAcutis/MAPPING.md`. Environment: development database `optionccom_parish`, the ParishAcutis API (the `https` profile behind the gateway), the `parish-acutis` app. The secrets are read from the environment, never written here.

## 2. Automated tests

| Project | Command | Result |
|---|---|---|
| ParishAcutis Application and API tests | `dotnet test CatholicConnect.slnx` | not run |
| `parish-acutis` | `npm run check` | not run |
| Full solution | `dotnet build CatholicConnect.slnx --no-incremental` | not run |

## 3. Cases

| Id | Req | Case | Expected | Actual | Status |
|---|---|---|---|---|---|
| API-1 | Yes | Import: wrong header, missing required cell, bad date, duplicate in file, duplicate in table, 150+ rows, oversized file, renamed non-xlsx | each refused with the right row error; a good file commits atomically | not run | Not Run |
| API-2 | Yes | Reset: unknown e-mail and known e-mail answer the same; token single-use and expiring; link never in a response | as stated | not run | Not Run |
| API-3 | Yes | Mail is off by default | no mail sent when `SendMailFlag = 0` | not run | Not Run |
| UI-4 | Yes | Import stepper and reset pages in the browser | owner click-through | not run | Not Run |

Always also: the standard cases of the skill (anonymous refused, wrong right refused, no secret or password in any answer, messages in Title Case, every list server-paged, loaders and toasts as the frontend rules require).

## 4. Coverage check (skill section 11)

Not done yet.

## 5. Defects found

None yet.

## 6. Result

Not run.
