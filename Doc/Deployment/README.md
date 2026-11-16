# CI/CD and production deployment

How Catholic Connect is built, released and deployed to the production Windows Server (IIS 10) with GitHub Actions.
The pipeline builds and tests every change, packages each release once into checksummed artifacts, and deploys
the exact artifacts that passed CI to IIS, after a manual approval. It never builds on the server, never changes the
database and never changes IIS sites, bindings, pools or configuration files.

| Document | Covers |
|---|---|
| [SETUP.md](SETUP.md) | Step-by-step production setup: GitHub environment, secrets and variables, the self-hosted runner, IIS server preparation, the first deployment |
| [CONFIGURATION.md](CONFIGURATION.md) | `deployment/config/modules.json` and `environment.json`, field by field, and how to fill them from the IIS inventory |
| [DEPLOYMENT.md](DEPLOYMENT.md) | Releasing, approving and deploying to production; what happens on the server; logs and audit |
| [ROLLBACK.md](ROLLBACK.md) | Automatic and manual rollback |
| [SECURITY.md](SECURITY.md) | GitHub, runner and server security configuration |
| [DATABASE-POLICY.md](DATABASE-POLICY.md) | Why and how database changes stay outside the pipeline |
| [TESTING.md](TESTING.md) | Test strategy, the off-server test suite and its results, the end-to-end checklist on the real server |
| [TROUBLESHOOTING.md](TROUBLESHOOTING.md) | Failures and what to do |
| [READINESS-CHECKLIST.md](READINESS-CHECKLIST.md) | Everything to confirm before production deployments are enabled |

## 1. What the repository contains (analysis of 2026-11-16)

| Part | Location | Facts used by the pipeline |
|---|---|---|
| Backend solution | `Source/Backend/CatholicConnect.slnx` | .NET 10 (`net10.0`), `Directory.Build.props` turns warnings into errors and enables analyzers; no `global.json`, no NuGet config (packages from nuget.org) |
| API gateway | `Source/Backend/src/Gateway/CatholicConnect.Gateway` | YARP; routes `/{prefix}/**` to `Gateway:Services:{key}:UpstreamOrigin`; `GET /` start page; references `CatholicConnect.Core` |
| Backend APIs (6) | `Source/Backend/src/Services/{S}/CatholicConnect.{S}.API` | ParishAcutis, EventAcutis, Diocese, Parish, Event, Donor; each API -> Application -> Infrastructure; all serve `GET /swagger/docs.json` anonymously in every environment |
| Shared libraries | `Source/Backend/src/Shared` | `Unified` (all), `Persistence` (every Infrastructure), `Core` (gateway and every API), `DPCommon` (Diocese and Parish), `EDCommon` (Event and Donor) |
| Backend tests | `Source/Backend/tests` | xUnit, no database needed |
| Frontend apps (6) | `Source/Frontend/{parish-acutis,event-acutis,diocese,parish,event,donor}` | Independent Vite + React 19 apps, Node 22 (`.nvmrc`), `npm run check` (tsc, eslint, vitest, build), `npm run build:live` (mode `live`); each app calls only its own API through the gateway; `public/web.config` (SPA rewrite and cache headers) is copied into `dist` |
| Database | `Source/Database` | Numbered T-SQL scripts, applied by hand (see DATABASE-POLICY.md) |

Production configuration is server-owned by design and stays on the server:

- each API and the gateway set `CopyToPublishDirectory=Never` for `web.config` and `appsettings.json`, and
  `Directory.Build.props` disables the generated `web.config`; the "Environment" key of the server's
  `appsettings.json` chooses `appsettings.{Environment}.json` (`AppEnvironment.CreateBuilder`)
- the committed `appsettings.Live.json` files hold placeholders (`<set-from-environment>`), so the server's own copies
  must never be replaced by the artifact's: the deployment carries `web.config` and `appsettings*.json` forward from
  the folder IIS serves today
- the frontends' `.env.live` holds a placeholder gateway URL (`https://api.example.org`); the production build takes
  the real one from the repository variable `PROD_VITE_API_BASE_URL`, and packaging fails if a placeholder or
  localhost URL is left in the bundle

Existing deployment configuration found: Visual Studio folder publish profiles (`Properties/PublishProfiles/FolderProfile.pubxml`,
target `C:\wwwroot\...`) used by hand; no CI/CD, no `.github` folder. The publish profiles are not used by the pipeline.

**Ports in the repository** (gateway `appsettings.Live.json`): ParishAcutis 5081, EventAcutis 5082, Diocese 5083,
Parish 5084, Event 5085, Donor 5086; the gateway itself listens on 5080 in Development only. IIS site names, pools,
bindings, folders and public URLs are **not** in the repository; they come from the server inventory
(`Export-IISInventory.ps1`) and stay `null` in `modules.json` until confirmed.

## 2. Architecture

```
 push / pull request                       push to master
        |                                         |
        v                                         v
  ci.yml (GitHub-hosted runners only) --------------------------------------------------------------+
    detect   Detect-ChangedModules.ps1: project graph -> changed components, fingerprints             |
    backend  dotnet restore / build -c Release / test   (+ publish and zip every backend component)   |
    frontend per app: npm ci, npm run check              (+ build:live, validate dist, zip)            |
    deployment-scripts  off-server test suite of the deployment scripts                               |
    package  release-manifest.json + SHA256SUMS.txt, Validate-Release.ps1, optional provenance        |
             -> artifact "release-{yyyyMMdd.N}" (90 days)                                             |
        |                                                                                             |
        v  (CI succeeded on master)                                                                   |
  release.yml: downloads that bundle, validates it against the commit, creates the GitHub Release   |
               v{yyyyMMdd.N} (pre-release, tagged on the built commit, assets = bundle)                |
        |                                                                                             |
        v  (a person runs it from master: release tag + components)                                   |
  deploy-production.yml                                                                              |
    validate (GitHub-hosted): tag on master, CI succeeded for the commit, checksums, provenance        |
    deploy   (self-hosted Windows runner on the IIS server, environment "production" = APPROVAL)      |
             Deploy-Release.ps1 -> Test-IISConfiguration -> Deploy-IISModule (per component)          |
             -> health checks -> Test-GatewayHealth -> rollback of the group on failure -> audit log   |
    record   marks the release as deployed                                                            |
                                                                                                      |
  Production server  D:\...\{Component}\Releases\{version}   <- IIS physical path switched here       |
                     D:\...\{Component}\Shared\serilogs       <- linked into every release             |
                     D:\...\_state\deployed.json              <- what runs, for "auto" and rollback    |
```

Key properties:

- **Immutable artifacts.** One build per commit on master; production downloads the release assets, verifies the
  SHA-256 of each against the manifest (and the manifest against the tag's commit) twice - on a GitHub-hosted runner
  and again on the server.
- **Selective deployment.** The manifest records a source fingerprint per component (git tree ids of every path it is
  built from, following `ProjectReference` transitively). `components: auto` deploys only the components whose
  fingerprint differs from what `deployed.json` says is running; a change in `Core` therefore deploys the gateway and
  all APIs, a change in `DPCommon` deploys Diocese and Parish, a frontend change deploys that app only.
- **Versioned release folders.** Each component gets `{deployment.directory}\Releases\{version}`; the existing IIS
  application's physical path is switched to it. The previous folder (including the original, pre-pipeline folder)
  is kept, so rollback is one switch back.
- **Ordered, grouped deployment.** APIs, then the gateway, then frontends. If any component fails its health check,
  every component switched in that run is switched back (rollback scope `Group`, the default).
- **Downtime.** Switching an application's physical path restarts that application in IIS; requests to it during the
  restart (normally seconds for an API, none noticeable for static frontends) may fail or wait. This is **not** a
  zero-downtime deployment. Other sites and pools are not restarted.

## 3. Files

| File | Purpose |
|---|---|
| `.github/workflows/ci.yml` | Build, test, detect changes, package and validate the release bundle (no deployment) |
| `.github/workflows/release.yml` | Turn a successful master CI run into a GitHub Release (candidate) |
| `.github/workflows/deploy-production.yml` | Manual, approved production deployment on the self-hosted runner |
| `.github/actionlint.yaml` | Declares the runner label for `actionlint` |
| `deployment/config/modules.json` | Component map: source project, build and publish commands, artifact, dependencies, IIS target, folders, health checks |
| `deployment/config/environment.json` | Server settings: deployment and log roots, gateway URL, health-check timing, prerequisites |
| `deployment/powershell/OptionC.Common.ps1` | Shared helpers (configuration, hashing, zip safety, IIS through `appcmd`, HTTP checks, state) |
| `deployment/powershell/Write-DeploymentLog.ps1` | Audit log and JSON deployment record, with secret masking |
| `deployment/powershell/Detect-ChangedModules.ps1` | Changed components and fingerprints from git and the project graph |
| `deployment/powershell/Build-Release.ps1` | CI packaging: publish and zip, dist validation, manifest and checksums |
| `deployment/powershell/Validate-Release.ps1` | Manifest, checksum, zip safety and content validation |
| `deployment/powershell/Export-IISInventory.ps1` | Read-only IIS inventory and proposed component map |
| `deployment/powershell/Test-IISConfiguration.ps1` | Read-only pre-deployment check of each IIS target and the server prerequisites |
| `deployment/powershell/Deploy-Release.ps1` | Orchestrates a production deployment (selection, order, group rollback, audit) |
| `deployment/powershell/Deploy-IISModule.ps1` | Deploys one component into a new release folder and switches IIS |
| `deployment/powershell/Rollback-IISModule.ps1` | Switches one component back (state file, previous or a kept version) |
| `deployment/powershell/Test-ModuleHealth.ps1` | Component health: endpoint, assets, served version, startup errors |
| `deployment/powershell/Test-GatewayHealth.ps1` | Gateway start page and routing to each API |
| `deployment/tests/run-offserver-tests.sh` | Off-server test suite (also run by CI when the pipeline changes) |
| `deployment/tests/fake-appcmd.ps1`, `fake-iis-http.py` | Test doubles of `appcmd.exe` and the IIS sites, used by the suite only |
