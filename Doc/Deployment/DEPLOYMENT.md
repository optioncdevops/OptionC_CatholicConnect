# Releasing and deploying to production

## 1. From commit to release candidate

1. A pull request to `master` runs **CI** on GitHub-hosted runners: only the changed components are built and
   tested (`Detect-ChangedModules.ps1`); the required check **CI result** must pass before merging.
2. The merge (push to `master`) runs CI again in release mode: the whole backend is built and tested, every frontend
   app is checked and built with `vite --mode live` and the production gateway URL, every component is published and
   zipped, and `release-manifest.json` + `SHA256SUMS.txt` are written and validated. Artifact `release-{version}`.
3. **Release** runs when that CI run succeeds: it validates the bundle against the commit and creates the GitHub
   Release `v{version}` (pre-release, tag on the built commit, the bundle files as assets). The release notes list
   every component, whether it changed since the previous release, its SHA-256, and a warning when database scripts
   changed.

`version` is `{yyyyMMdd}.{CI run number}` (for example `20261116.42`); the tag is `v20261116.42`. Each running
component also carries `InformationalVersion = {version}+{commit}` and a `release.json` in its folder.

## 2. Deploying

Actions -> **Deploy production** -> Run workflow, branch **master**:

| Input | Meaning |
|---|---|
| `release_tag` | The release to deploy, for example `v20261116.42` |
| `components` | `auto` = every confirmed component whose source differs from what runs (from `deployed.json`); `all` = every confirmed component; or a list such as `api-parish,frontend-parish` |
| `rollback_scope` | `Group` (default): a failure rolls back every component switched in this run; `Component`: only the failed one |
| `dry_run` | `true` runs every check on the server and changes nothing |

What happens:

1. **validate** (GitHub-hosted): the workflow runs from master; the tag exists and its commit is on master; a CI run
   on push succeeded for that commit; the assets are downloaded and checked (manifest, checksums, zip safety,
   required files; provenance when `ENABLE_ATTESTATIONS` is on). The summary shows the changed components and any
   database warning. The verified files are passed to the next job.
2. **deploy** waits for an approval in the `production` environment (see 3). After approval it runs on the IIS server:
   `Deploy-Release.ps1` validates the bundle again, takes the deployment lock, checks every IIS target
   (`Test-IISConfiguration.ps1`), then deploys the components in order (APIs, gateway, frontends) with
   `Deploy-IISModule.ps1`:
   - extract to `{deployment.directory}\Releases\{version}`, check the required files
   - copy `web.config` and `appsettings*.json` from the folder IIS serves now (server configuration always wins; if
     the artifact's copy differs, a warning is logged and the server copy is used)
   - link `serilogs` to `{deployment.directory}\Shared\serilogs`, grant the pool identity read access
   - switch the IIS application's physical path to the new folder; recycle only that component's pool (APIs, gateway)
   - health check: the component URL, the served `release.json` version, ASP.NET Core Module errors in the event
     log and Serilog `[FTL]` lines since the start
   Then the gateway routes to every deployed API are checked (`Test-GatewayHealth.ps1`). On any failure the group is
   rolled back (see ROLLBACK.md). On success `deployed.json` is updated and release folders older than the newest
   `releasesToKeep` are deleted (the current and the previous one are always kept).
3. **record** marks the GitHub Release as deployed (no longer pre-release, "latest", a line with date, person,
   components and run link).

Exit codes of `Deploy-Release.ps1` (the job fails on anything but 0): `0` deployed or nothing to deploy; `1` failed and
rolled back; `2` failed and the rollback also failed - act now; `3` refused before any change.

## 3. Approving

Reviewers get a notification (and the run shows "Waiting"). Before approving, open the **validate** job summary:

- the release tag and commit are the ones you expect, and CI for that commit is green
- the components to be deployed (the `components` input; with `auto`, the server decides from `deployed.json` and
  logs the list first)
- the database warning: when the release contains database script changes, approve only after the manual database
  change was completed and verified (DATABASE-POLICY.md)
- the time is inside the agreed change window (APIs restart for a few seconds each)

Approve with "Review deployments" -> `production` -> Approve and deploy; or Reject. The approver cannot be the person who
started the run (prevent self-review). The approval is recorded by GitHub and the approvers' names are written into
the server log.

## 4. Logs and audit

| Where | What |
|---|---|
| Server `{logRoot}\{yyyy-MM-dd}\deployment-NNN.log` | Every step: deployment id, version, commit, run id and URL, requester, approvers, service identity, components, previous and new release, IIS sites and pools, health results, config drift, rollback, final status |
| Server `{logRoot}\{yyyy-MM-dd}\deployment-NNN.json` | The same as a structured record |
| Server `{deploymentRoot}\_state\deployed.json` | What runs now per component (version, commit, fingerprint, folder, previous folder) with the last 20 changes |
| Server `{deploymentRoot}\_state\deployments\{id}\` | The release manifest and the pre-deployment state of each component of that run |
| GitHub run | Summary table, the log and record uploaded as artifact `deployment-log-{run}` (90 days), the approval |
| GitHub Release | The deployment line appended to the release notes |

Secrets are never written: the scripts do not read connection strings or passwords, and every log line passes
through a masking filter.

## 5. Running on the server by hand (break-glass)

With the bundle downloaded from the GitHub Release into a folder (all assets, including the manifest):
```powershell
cd D:\ActionsRunner\OptionC\_work\OptionC_CatholicConnect\OptionC_CatholicConnect   # or a checkout of master
pwsh -File .\deployment\powershell\Deploy-Release.ps1 -ReleaseDirectory D:\Temp\v20261116.42 `
  -Components api-parish -ExpectedCommitSha <commit of the tag> -RequestedBy "<your name>" -ApprovedBy "<approver>"
```
Use this only when GitHub is unavailable and the change was approved through your change process; it writes the same
log and record.
