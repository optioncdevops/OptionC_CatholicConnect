# Production setup, step by step

Do these in order. Nothing deploys to production until step 8, and only after a person approves it.
Repository: `optioncdevops/OptionC_CatholicConnect` (default branch `master`).

## 1. Merge the pipeline into master

1. Review the pull request that adds `.github/`, `deployment/` and `Doc/Deployment/`.
2. After the merge, CI runs on master. It fails at the frontend packaging until the variable in step 2 exists; that is
   expected and harmless (nothing deploys from CI).

## 2. GitHub secrets and variables

The pipeline needs **no custom secret**: it uses the per-run `GITHUB_TOKEN` with least-privilege permissions declared
in each workflow. No database, IIS or server credential is ever stored in GitHub.

| Kind | Name | Value | Used by |
|---|---|---|---|
| Repository variable | `PROD_VITE_API_BASE_URL` | Public URL of the production gateway as the browsers reach it, for example `https://api.<your-domain>` (no trailing slash). Public value, not a secret | `ci.yml` production frontend build |
| Repository variable (optional) | `ENABLE_ATTESTATIONS` | `true` to sign build provenance and verify it before deployment. Available for public repositories, and for private repositories on GitHub Enterprise Cloud | `ci.yml`, `deploy-production.yml` |

Settings -> Secrets and variables -> Actions -> Variables -> New repository variable.

## 3. Repository settings

1. **Actions permissions** (Settings -> Actions -> General): "Allow OWNER, and select non-OWNER, actions" with
   `actions/*` allowed (every third-party action is pinned to a full commit SHA in the workflows); "Workflow
   permissions": *Read repository contents*; "Fork pull request workflows": require approval for all outside
   collaborators.
2. **Branch protection / ruleset on `master`**: require a pull request with at least one review, require the status
   check **CI result**, block force pushes and deletion. Production deploys only from master, so this is what keeps
   unreviewed code and unreviewed deployment scripts away from the server.
3. **Tag protection / ruleset** for `v*`: only the release workflow (GitHub Actions) and administrators may create
   tags; nobody may update or delete them (releases are immutable). If available, turn on immutable releases.

## 4. GitHub environment `production` (manual approval)

Settings -> Environments -> New environment -> `production`:

| Setting | Value |
|---|---|
| Required reviewers | The people (or team) who approve production deployments; at least one |
| Prevent self-review | On (the person who starts the deployment cannot approve it) |
| Wait timer | Optional (for example 5 minutes) |
| Deployment branches and tags | Selected branches: `master` only |
| Environment secrets / variables | None needed |

The `deploy` job of `deploy-production.yml` uses this environment: it waits for an approval and only then is sent
to the production runner.

## 5. Prepare the IIS server

On the production server, as an administrator:

1. **PowerShell 7** (the workflow steps use `pwsh`): install the current PowerShell 7 MSI from Microsoft, or
   `winget install --id Microsoft.PowerShell --source winget`.
2. **Git for Windows** (2.28 or later; `actions/checkout` uses it for the sparse checkout of `deployment/`).
3. **Prerequisites already needed by the application**: IIS 10, the ASP.NET Core 10 Hosting Bundle (module
   `AspNetCoreModuleV2`), IIS URL Rewrite (the frontend `web.config` uses it). `Test-IISConfiguration.ps1
   -CheckPrerequisites` checks them.
4. **Folders** (examples; use the drive the application already uses):
   ```powershell
   New-Item -ItemType Directory D:\Applications\OptionC, D:\DeploymentLogs\OptionC, D:\ActionsRunner\OptionC -Force
   ```
5. **Inventory (read-only)**: copy the repository's `deployment` folder to the server (or use the runner's checkout
   later) and run
   `pwsh -File deployment\powershell\Export-IISInventory.ps1 -OutputDirectory D:\DeploymentLogs\OptionC\inventory`.
   Fill `modules.json` and `environment.json` as described in [CONFIGURATION.md](CONFIGURATION.md), commit them
   through a pull request.
6. **Back up the IIS configuration** before the first deployment (this does not change anything):
   `& $env:windir\System32\inetsrv\appcmd.exe add backup "before-optionc-pipeline"`.

## 6. Dedicated runner account

The deployment changes the physical path of IIS applications and recycles their pools through `appcmd.exe`, which
writes `applicationHost.config`. Windows only allows that to members of the local **Administrators** group. The
current scripts therefore need the runner account to be a local administrator **of this server only**:

1. Create a local account, for example `svc-optionc-deploy`, long random password kept in the password vault,
   "password never expires" per your policy. Not a domain administrator; no other server rights.
2. Add it to the local Administrators group of the IIS server (required by `appcmd set vdir` / `recycle apppool`).
3. Deny it interactive and remote desktop logon (Local Security Policy -> User Rights Assignment: "Deny log on
   locally", "Deny log on through Remote Desktop Services").
4. Give it Modify on `D:\Applications\OptionC`, `D:\DeploymentLogs\OptionC` and the runner folder; nothing else is
   needed beyond the administrator rights above.

A tighter alternative (recommended as a follow-up once the pipeline is proven): a **JEA endpoint** that exposes only
`appcmd set vdir` / `appcmd recycle apppool` for the configured sites, run by a non-administrator runner account.
That needs `Set-OptionCIISPhysicalPath` and `Invoke-OptionCAppPoolRecycle` (in `OptionC.Common.ps1`) to call the
endpoint with `Invoke-Command -ConfigurationName`; it is not implemented yet. See [SECURITY.md](SECURITY.md).

## 7. Install the self-hosted runner

1. GitHub -> repository Settings -> Actions -> Runners -> **New self-hosted runner** -> Windows x64. Copy the
   download and configuration commands shown there (they contain a short-lived registration token).
2. On the server, in `D:\ActionsRunner\OptionC`, run the download commands, then configure it as a service running
   as the account from step 6:
   ```powershell
   .\config.cmd --url https://github.com/optioncdevops/OptionC_CatholicConnect --token <token from the page> `
     --name OPTIONC-IIS-PROD --labels optionc-production --work _work `
     --runasservice --windowslogonaccount .\svc-optionc-deploy --windowslogonpassword <password>
   ```
   The runner gets the labels `self-hosted`, `Windows`, `X64` and `optionc-production`.
3. The workflow actions run on Node 24: keep the runner on the current release (it updates itself unless updates
   were disabled; check Settings -> Actions -> Runners for its version).
4. **Restrict it**: if the repository belongs to an organization, put the runner in a dedicated **runner group**
   that is available to this repository only and to the selected workflow
   `optioncdevops/OptionC_CatholicConnect/.github/workflows/deploy-production.yml@refs/heads/master`. Only
   `deploy-production.yml` targets the `optionc-production` label; CI and pull requests run on GitHub-hosted runners
   and never on this machine.
5. Outbound HTTPS from the server must reach `github.com`, `api.github.com`, `*.actions.githubusercontent.com`,
   `results-receiver.actions.githubusercontent.com`, `*.blob.core.windows.net` (artifacts) and
   `objects.githubusercontent.com` (runner updates). No inbound port is needed.

## 8. First (dry) deployment

1. Wait for a green CI run on master; the Release workflow creates `v{yyyyMMdd}.{run}` (pre-release).
2. Actions -> **Deploy production** -> Run workflow (branch `master`): `release_tag` = that tag, `components` = the
   names you confirmed (the first time `auto` deploys nothing, because nothing was deployed by the pipeline yet),
   `dry_run` = **true**. Approve it. The server runs every check and changes nothing; read the log.
3. Run it again with `dry_run` = false, for one low-risk component first (for example one frontend), then the rest.
   See [DEPLOYMENT.md](DEPLOYMENT.md) and the end-to-end checklist in [TESTING.md](TESTING.md).
4. Only after [READINESS-CHECKLIST.md](READINESS-CHECKLIST.md) is complete, use the pipeline for regular releases.
