# Deployment configuration

Two files in `deployment/config/` drive the pipeline. Neither holds a secret. Repository facts are filled in;
every value that can only come from the production server is `null` and **must be confirmed from the IIS inventory**
before that component can be deployed (the scripts refuse otherwise).

## 1. `modules.json`

One entry per deployable component (13 today: `gateway`, six `api-*`, six `frontend-*`).

| Field | Meaning | Filled from |
|---|---|---|
| `name` | Component id used everywhere (inputs, logs, state) | repository |
| `type` | `backend-api`, `gateway` or `frontend` (sets the deployment order) | repository |
| `confirmed` | `true` only after every IIS value below was checked against the server | **you** |
| `source.projectPath` / `source.appPath` | The .csproj of the host, or the frontend app folder | repository |
| `build.command`, `build.publishCommand` | How CI builds and publishes it (documentation of what `ci.yml` / `Build-Release.ps1` run) | repository |
| `artifact.name`, `artifact.requiredFiles` | Zip name and the files that must be in it (folder entries end in `/`) | repository |
| `artifact.forbiddenContent` (frontend) | Strings that must not be in the production bundle (placeholder / localhost API URLs) | repository |
| `artifact.indexTitle` (frontend) | `<title>` of the app, used by the inventory to recognise it | repository |
| `dependencies` | Every project the host compiles (transitive `ProjectReference`). CI fails if this list and the code disagree | repository (checked on every run) |
| `consumers` / `consumes` | Who calls whom (frontend -> its API); used to flag "review" consumers when an API changes | repository |
| `iis.siteName` | Existing IIS site | **inventory** |
| `iis.applicationPath` | `/` for a site root, `/name` for an application under a site | **inventory** |
| `iis.appPoolName` | Existing pool of that application | **inventory** |
| `iis.expectedBindings` | Exact list of the site's bindings (`protocol`, `bindingInformation`); any difference stops the deployment | **inventory** |
| `iis.recycleAppPool` | Recycle the pool after the switch (APIs and gateway: `true`; static frontends: `false`) | default |
| `iis.allowSharedAppPool` | Allow deploying when the pool also hosts other applications (they would restart) | default `false` |
| `deployment.directory` | Folder that will hold `Releases\` and `Shared\` for this component (new, next to or under the current deployment drive) | **you** |
| `deployment.preserveFiles` | Server-owned files copied from the folder IIS serves today into each new release (`web.config`, `appsettings.json`, `appsettings.*.json`) | repository |
| `deployment.requiredPreservedFiles` | Files that must exist on the server before a deployment (APIs: `web.config`, `appsettings.json`) | repository |
| `deployment.sharedDirectories` | Folders linked to `Shared\{name}` so they survive releases (`serilogs`) | repository |
| `health.url` | Health URL on the server. APIs: `http://localhost:{port}/swagger/docs.json` (port from the gateway's Live upstreams; confirm it is the site binding). Gateway: its local start page. Frontend: its URL | repository + **inventory** |
| `health.gatewayPath` | Path checked through the gateway (`/{prefix}/swagger/docs.json`) | repository |
| `logs.serilogPattern` | Serilog files scanned for `[FTL]` after a deployment | repository |

`changeRules` lists the paths that rebuild every backend component (`Directory.Build.props`, `.editorconfig`, the
`.slnx`, `global.json`, NuGet configuration), paths that only trigger tests (`Source/Backend/tests/`), database
scripts (reported, never deployed), pipeline files and ignored paths (documentation).

## 2. `environment.json`

| Field | Meaning |
|---|---|
| `deploymentRoot` | Root of the deployment state (`{deploymentRoot}\_state\deployed.json`, lock, per-deployment state). Example: `D:\Applications\OptionC` |
| `logRoot` | Audit logs: `{logRoot}\{yyyy-MM-dd}\deployment-NNN.log` and `.json`. Example: `D:\DeploymentLogs\OptionC` |
| `releasesToKeep` | Complete release folders kept per component (the current and the previous one are always kept) |
| `appcmdPath` | `appcmd.exe` location (default IIS path) |
| `gateway.baseUrl` | URL the server uses to reach the gateway (for example its local binding `http://localhost:{port}`) |
| `healthCheck` | Timeout, retries, delay between retries, warm-up after a switch |
| `logValidation` | Event log providers (ASP.NET Core Module) and whether Serilog `[FTL]` or module errors fail the deployment |
| `prerequisites` | ASP.NET Core runtime major version, URL Rewrite for frontends, minimum free disk space |
| `runnerLabels`, `githubEnvironment` | For reference; the workflow uses `[self-hosted, windows, optionc-production]` and `production` |

## 3. Filling the values from the server

1. On the IIS server, as an administrator, with the repository's `deployment` folder copied there:
   ```powershell
   pwsh -File .\deployment\powershell\Export-IISInventory.ps1 -OutputDirectory D:\DeploymentLogs\OptionC\inventory
   ```
   It changes nothing and reads no secret. Review `iis-inventory.md` and `modules.discovered.json`.
2. For each component recognised in `modules.discovered.json` (it matches `CatholicConnect.*.API.dll` and the
   frontend `<title>`): copy `siteName`, `applicationPath`, `appPoolName`, `expectedBindings` into `modules.json`.
   Check `proposedHealthUrl` (for the APIs it uses the site's HTTP port; it must equal the port in the gateway's
   server `appsettings.Live.json`); set `health.url`.
3. Choose `deployment.directory` per component (for example `D:\Applications\OptionC\ParishApi`). It must be on a
   drive the pool identity can read; the first deployment creates `Releases\` and `Shared\` in it. The folder IIS
   serves today is not moved or changed: it becomes the rollback target of the first deployment.
4. Set `environment.json` `deploymentRoot`, `logRoot`, `gateway.baseUrl`.
5. Look at `poolShared`: a pool that hosts other applications cannot be recycled safely. Either keep
   `allowSharedAppPool: false` (the deployment refuses) or decide, as a separate approved change, to give the
   component its own pool.
6. Set `"confirmed": true` for each component you checked, commit on a branch, open a pull request, merge.
7. Run `Test-IISConfiguration.ps1 -CheckPrerequisites` on the server (read-only) - every component must pass.

Components that are not on the server yet (for example an API that is not hosted) simply stay `confirmed: false`;
CI still builds and packages them, and no deployment touches them.
