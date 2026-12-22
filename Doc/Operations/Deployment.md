# Deployment to Live (GitHub Actions to IIS)

Purpose: test, build and deploy the gateway, each backend API and each frontend app to the Live Windows Server (IIS under Plesk, `C:\Inetpub\vhosts\newoptionc`), **each one on its own**.
Workflows: [`.github/workflows/`](../../.github/workflows/). They never change the database, IIS sites, bindings, pools, `web.config` or `appsettings*.json` on the server.

## 1. Files

| File | Role |
|---|---|
| `shared-backend.yml` | Reusable pipeline for the gateway or one API: test, publish, deploy, health check (gateway) |
| `shared-frontend.yml` | Reusable pipeline for one frontend app: check, environment build (`build:pilot`, `build:staging` or `build:live`, chosen by the `mode` input at the top of the file), deploy |
| `backend-gateway.yml`, `backend-{service}.yml` | One per component (`aiassistant`, `congregation`, `diocese`, `donor`, `event`, `institution`, `jobportal`, `parish`, `parishacutis`, `seminary`): triggers, what to test and publish, the server folder |
| `frontend-{app}.yml` | One per app (`congregation`, `diocese`, `donor`, `event`, `institution`, `job-portal`, `parish`, `parish-acutis`, `seminary`): triggers and the server folder |

To change a step for everyone edit `shared-backend.yml` / `shared-frontend.yml`; to change one component edit its own file.

## 2. What runs (and in which order)

| Step | Backend (gateway or service) | Frontend (app) |
|---|---|---|
| 1. Gate | `dotnet test` of every test project under `tests/{Gateway or Services/{S}}` **and** `tests/Shared`, Release build, warnings are errors. **Nothing below runs when one test fails.** | `npm ci`, then `npm run check` (typecheck, ESLint with zero warnings, build). The frontend has no unit tests: this is its gate. |
| 2. Build | `dotnet publish -c Release`, then the package drops every `*.pdb`, `web.config` and `appsettings*.json` | `npm run build:{mode}` (`mode` = `pilot` by default, set at the top of `shared-frontend.yml`); fails if `api.example.org` or a localhost API URL is still in `dist` |
| 3. Deploy | Self-hosted Windows runner, environment `production` (push to `master` only): pre-checks, backup, `app_offline.htm`, mirror, rollback on failure | Same, without `app_offline.htm`; its environment is the `mode` (`pilot`, `staging` or `live`) |
| 4. Health check | Gateway only: when `LIVE_GATEWAY_URL` is set, a GET must answer 200 within about a minute | none |

A **pull request from `dev` into `master`** runs steps 1 and 2 only (never the deploy); a pull request from any other branch, or into another branch, runs no tests (the job is skipped or the workflow does not start). A **push to `master`** runs all steps, and `workflow_dispatch` (Actions tab, **Run workflow**, once the file is on `master`) does the same by hand.

The test and build job runs on **your own Windows runner**, like the deploy job (since 2026-12-21; the `runner` input at the top of `shared-backend.yml` and `shared-frontend.yml`, a JSON list of labels, default `["self-hosted","windows"]`), so GitHub bills no runner minutes. Before that it ran on a GitHub-hosted `windows-latest` machine, which a private repository pays for per minute, Windows at twice the Linux rate; `'["windows-latest"]'` or `'["ubuntu-latest"]'` in that input brings it back. Because the job runs pull-request code on your server, a pull request is built only when its `dev` branch belongs to this repository: one from a fork is skipped, whatever its branch is called.

Each workflow starts only when something it depends on changes: its own `src` and `tests` folder (or `Source/Frontend/{app}`), `Source/Backend/src/Shared`, `Source/Backend/tests/Shared`, `Directory.Build.props`, and its own workflow files. **A change in `Shared` therefore starts all eleven backend workflows**, and each one waits for its own approval.

Files never copied to or removed from a server folder (the server owns them): `web.config`, `appsettings*.json`, `app_offline.htm`, `*.pdb`, and the folders `logs`, `Logs`, `serilogs`.

## 3. One-time setup

1. **Runner.** On the server, register a self-hosted runner for this repository (Settings > Actions > Runners > New self-hosted runner, Windows). Run it as a service under an account that can write to the site folders. It gets the labels `self-hosted` and `windows` that the build and deploy jobs ask for. The machine needs nothing else installed: the build steps run in Windows PowerShell 5.1 (part of Windows; they used Git Bash before 2026-12-21, which a server does not have), and the .NET 10 SDK and Node are downloaded into the runner's own tool folder (`_work\_tool`) by `setup-dotnet` and `setup-node` on the first run and reused after that. The .NET SDK goes there because `DOTNET_INSTALL_DIR` points there: its default, `C:\Program Files\dotnet`, is not writable by the runner service. Git for Windows is optional: without it `actions/checkout` downloads the code as an archive instead of cloning it. One runner takes one job at a time, so the eleven backend builds a `Shared` change starts run one after another; register two or three runners on the machine (each in its own folder, same labels) to run them side by side. Builds and tests then use the CPU and memory of the server that hosts the sites: a separate build machine with a runner of the same labels avoids that. On a public repository, also set Settings > Actions > General > "Require approval for all outside collaborators".
2. **Approval.** Settings > Environments > `production`: add required reviewers and limit deployments to `master`. Without reviewers every push to `master` deploys straight away.
3. **Variables** (Settings > Secrets and variables > Actions > Variables):

   | Variable | Required | Value |
   |---|---|---|
   | `LIVE_VITE_API_BASE_URL` | yes, when `mode` is `live` | Public gateway origin the Live frontends call, e.g. `https://chms-api.newoptionc.com` (`.env.live` holds placeholders) |
   | `LIVE_VITE_DOC_BASE_URL` | no | Live only: document base URL (`seminary`); defaults to `LIVE_VITE_API_BASE_URL` + `/` |
   | `PILOT_VITE_API_BASE_URL`, `PILOT_VITE_DOC_BASE_URL`, `STAGING_VITE_API_BASE_URL`, `STAGING_VITE_DOC_BASE_URL` | no | Override the URL of `.env.pilot` / `.env.staging`; unset = the file value is used |
   | `LIVE_GATEWAY_URL` | no | URL the gateway health check calls |

4. **Server configuration stays on the server.** Each API folder keeps its own `web.config`, `appsettings.json` (its `"Environment": "Live"` picks `appsettings.Live.json`) and `appsettings.Live.json` with the real connection strings, JWT key and SMTP values. The committed `appsettings.Live.json` files hold placeholders, so the pipeline never ships any `appsettings*.json`.

## 4. Component map (server folders)

The `target` line of each caller file (`with: target:`), relative to `C:\Inetpub\vhosts\newoptionc`. An empty `target` means: tested and built, **not** deployed.

| Component | `target` |
|---|---|
| Gateway | `chms-api.newoptionc.com` |
| AIAssistant | `dev_MicroService\dev_chms_ai_agent` |
| Congregation | `dev_MicroService\dev_chms_congregation` |
| Diocese | `dev_MicroService\dev_chms_diocese` |
| Donor | `dev_MicroService\dev_donor` |
| Event | `dev_MicroService\dev_event` |
| Institution | `dev_MicroService\dev_chms_institution` |
| JobPortal | `dev_MicroService\dev_chms_jobportal` |
| Parish | `dev_MicroService\dev_chms_parish` |
| ParishAcutis | `dev_MicroService\dev_chms_acutis` |
| Seminary | `dev_MicroService\dev_chms_seminary` |
| Frontend congregation | `chms-congregation.newoptionc.com` |
| Frontend diocese | `chms-diocese.newoptionc.com` |
| Frontend donor | `donor.newoptionc.com` |
| Frontend event | `event.newoptionc.com` |
| Frontend institution | `chms-institution.newoptionc.com` |
| Frontend parish | `chms.newoptionc.com` |
| Frontend parish-acutis | `chms-acutis.newoptionc.com` |
| Frontend seminary | `chms-seminary.newoptionc.com` |
| Frontend job-portal | `job.newoptionc.com` |
| Report API (`src/Report`) | **no workflow:** needs a DevExpress licence that includes Reporting on the build machine |

To add a component, create its IIS site and folder (with its own `web.config` and `appsettings*.json`), then set `target` in its caller file. The deploy job fails before changing anything if the folder does not exist.

## 5. Deploying

1. Open the pull request from `dev` into `master`: the affected workflows run the tests and the build. Fix any failing test before merging.
2. Merge to `master` (or **Run workflow** on one of them).
3. Wait for the test and build job to finish green.
4. A reviewer approves the deploy job (environment `production`).
5. Check the log: `=== {component} -> {folder} ===`, then `Deployed: {component}` (and the gateway health check).

## 6. Rollback

- **Automatic:** if the copy fails, the step restores the backup of that component and fails the run.
- **Manual:** backups are in `C:\Inetpub\vhosts\newoptionc\_deploy_backups\{backend|frontend}-{component}\{run number}`; only the 2 newest per component are kept (since 2026-12-21, `$keepBackups` in the deploy step of `shared-backend.yml` and `shared-frontend.yml`; it was 5): the version that was live before the last deployment and the one before it. A new deployment deletes the older ones once its own backup is taken. To restore an API, put `app_offline.htm` in its folder, then:

  ```powershell
  robocopy "C:\Inetpub\vhosts\newoptionc\_deploy_backups\backend-<Component>\<run>" "<site folder>" /MIR /XF web.config appsettings*.json app_offline.htm *.pdb /XD logs Logs serilogs
  ```

  Then remove `app_offline.htm`. Or re-run an older successful workflow run, if its artifacts have not expired yet (7 days).

## 7. Not covered

- Database scripts: run by hand, as `Source/Database/README.md` describes.
- Changing the environment: the frontend `mode` input (top of `shared-frontend.yml`) switches the build and the GitHub environment of every app; the backend deploy job still uses the environment `production`, and the `target` folders and the server `"Environment"` value must belong to the same environment.
- The Report service (see section 4).
- No ordering between components: a change that needs the gateway and a service deployed together is deployed as two approvals.
