# Deployment to Live (GitHub Actions to IIS)

Purpose: build, test and deploy the backend APIs, the gateway and the frontend apps to the Live Windows Server (IIS under Plesk, `C:\Inetpub\vhosts\newoptionc.com`).
Workflow: [`.github/workflows/deploy.yml`](../../.github/workflows/deploy.yml). It never changes the database, IIS sites, bindings, pools, `web.config` or `appsettings*.json` on the server.

## 1. What runs

| Job | Where | What it does |
|---|---|---|
| `backend` | GitHub-hosted Ubuntu | `dotnet restore`, `dotnet build -c Release` (warnings are errors), `dotnet test`, then `dotnet publish` of the gateway and every service in `SERVICES`. `web.config` and `appsettings*.json` are removed from the package. |
| `frontend` | GitHub-hosted Ubuntu, one job per app | `npm ci`, `npm run check`, `npm run build:live` with the real gateway URL; fails if `api.example.org` or a localhost API URL is still in `dist`. |
| `deploy` | Self-hosted Windows runner on the server, environment `production` | Checks every package and server folder, backs up what IIS serves, puts `app_offline.htm` in each API, mirrors the new files, removes `app_offline.htm` (services first, gateway last). On a copy failure it restores the backup of every component it touched and fails. |
| Health check | Same runner | When `LIVE_GATEWAY_URL` is set: GET must answer 200 within about a minute. |

Triggers: a push to `master`, or **Run workflow** on the Actions tab (`workflow_dispatch`).

## 2. One-time setup

1. **Runner.** On the server, register a self-hosted runner for this repository (Settings > Actions > Runners > New self-hosted runner, Windows). Run it as a service under an account that can write to the site folders. It gets the labels `self-hosted` and `windows` that the `deploy` job asks for.
2. **Approval.** Settings > Environments > `production`: add required reviewers and limit deployments to `master`. Without reviewers every push to `master` deploys straight away.
3. **Variables** (Settings > Secrets and variables > Actions > Variables):

   | Variable | Required | Value |
   |---|---|---|
   | `LIVE_VITE_API_BASE_URL` | yes | Public gateway origin the frontends call, e.g. `https://chms-api.newoptionc.com` |
   | `LIVE_VITE_DOC_BASE_URL` | no | Document base URL (`seminary`); defaults to `LIVE_VITE_API_BASE_URL` + `/` |
   | `LIVE_GATEWAY_URL` | no | URL checked after the deployment |

4. **Server configuration stays on the server.** Each API folder keeps its own `web.config`, `appsettings.json` (its `"Environment": "Live"` picks `appsettings.Live.json`) and `appsettings.Live.json` with the real connection strings, JWT key and SMTP values. The committed `appsettings.Live.json` files hold placeholders, so the pipeline never ships any `appsettings*.json`.

## 3. Component map (server folders)

Edit the `$apis` and `$webs` maps in the `Deploy to IIS` step. Everything is built and tested, but only what is mapped there gets deployed.

| Component | Server folder (under `C:\Inetpub\vhosts\newoptionc.com`) |
|---|---|
| CatholicConnect.Congregation.API | `dev_MicroService\dev_chms_congregation` |
| CatholicConnect.Diocese.API | `dev_MicroService\dev_chms_diocese` |
| CatholicConnect.Donor.API | `dev_MicroService\dev_donor` |
| CatholicConnect.Event.API | `dev_MicroService\dev_event` |
| CatholicConnect.Parish.API | `dev_MicroService\dev_chms_parish` |
| CatholicConnect.ParishAcutis.API | `dev_MicroService\dev_chms_acutis` |
| CatholicConnect.Gateway | `chms-api.newoptionc.com` |
| AIAssistant, Institution, JobPortal, Seminary APIs | **pending:** built, not deployed until their folders are added |
| All nine frontend apps | **pending:** built, not deployed until their folders are added |
| CatholicConnect.Report.API (`src/Report`) | **pending:** not built; it needs a DevExpress licence that includes Reporting on the build machine |

To add a component, create its IIS site and folder (with its own `web.config` and `appsettings*.json`), then add one line to the map and replace its `TODO` comment.

## 4. Deploying

1. Merge to `master` (or open Actions > **Build & Deploy (Live)** > **Run workflow**).
2. Wait for `backend` and the `frontend` jobs to finish green.
3. A reviewer approves the `deploy` job (environment `production`).
4. Check the log: every component shows `=== api|web {name} -> {folder} ===`, the last line says `Deployed: ...`, and the health check passes.

## 5. Rollback

- **Automatic:** if a copy fails, the step restores every component it already touched from the backup and fails the run.
- **Manual:** backups are in `C:\Inetpub\vhosts\newoptionc.com\_deploy_backups\{run number}\{api|web}\{component}`, and the 5 newest are kept. To restore one, put `app_offline.htm` in the API folder, then:

  ```powershell
  robocopy "C:\Inetpub\vhosts\newoptionc.com\_deploy_backups\<run>\api\<Component>" "<site folder>" /MIR /XF web.config appsettings*.json app_offline.htm /XD logs Logs serilogs
  ```

  Then remove `app_offline.htm`. Or re-run an older successful workflow run, if its artifacts have not expired yet (7 days).

## 6. Not covered

- Database scripts: run by hand, as `Source/Database/README.md` describes.
- Pilot and Staging: this workflow only deploys Live.
- The Report service (see section 3).
