# Production readiness checklist

Production deployments are manual and approved by design; there is no automatic production deployment, and none
should be added until every line below is checked. Values marked **server** cannot be known from the repository.

## Repository and GitHub

- [ ] Pipeline pull request reviewed and merged to `master`
- [ ] Branch ruleset on `master`: pull request + review, required check **CI result**, no force push
- [ ] Tag ruleset on `v*`: no update or deletion
- [ ] Actions settings: SHA-pinned actions allowed, default token read-only, approval for outside contributors
- [ ] Variable `PROD_VITE_API_BASE_URL` set to the real public gateway URL (**server**/DNS)
- [ ] `ENABLE_ATTESTATIONS` decided (on if the plan supports it)
- [ ] Environment `production`: required reviewers named, prevent self-review on, deployment branches = `master`
- [ ] A green CI run on master and a `v{version}` pre-release with 13 artifacts, `release-manifest.json`, `SHA256SUMS.txt`

## Server

- [ ] IIS configuration backed up (`appcmd add backup "before-optionc-pipeline"`)
- [ ] PowerShell 7, Git for Windows, ASP.NET Core 10 Hosting Bundle, URL Rewrite present (`Test-IISConfiguration.ps1 -CheckPrerequisites`)
- [ ] `Export-IISInventory.ps1` run and reviewed (**server**)
- [ ] For every component to be deployed, confirmed in `modules.json` (**server**): `siteName`, `applicationPath`,
      `appPoolName`, `expectedBindings`, `deployment.directory`, `health.url`, `confirmed: true`
- [ ] Each API's `health.url` port equals its IIS binding **and** the gateway's server `appsettings.Live.json` upstream
- [ ] No component pool shared with an unrelated application (or a recorded decision)
- [ ] `environment.json`: `deploymentRoot`, `logRoot`, `gateway.baseUrl` (**server**)
- [ ] Every API and the gateway have `web.config` and `appsettings.json` in the folder IIS serves today
- [ ] Runner account created, rights as SETUP.md step 6, interactive logon denied
- [ ] Runner installed as a service, online, label `optionc-production`, current version, restricted (runner group)
- [ ] Outbound HTTPS to GitHub allowed; no inbound port opened
- [ ] Free disk space for `releasesToKeep` copies of every component

## Proven (TESTING.md part B)

- [ ] Tests 1-11 (CI, release, validation, rejection) passed
- [ ] Dry run passed for every confirmed component
- [ ] One frontend, one API and the gateway deployed for real and verified
- [ ] A failed health check rolled back automatically
- [ ] A manual rollback performed and verified
- [ ] A multi-module (`auto`) deployment performed
- [ ] Audit log and record reviewed: complete, no secret
- [ ] Sign-in and one page per deployed portal checked by hand after the first real deployment

## Process

- [ ] Change window and approvers agreed; approvers know the database rule (DATABASE-POLICY.md)
- [ ] Rollback procedure (ROLLBACK.md) read by the people on call
- [ ] Owners of the open items below agreed

## Open items to confirm (cannot be taken from the repository)

1. IIS site names, application paths, pools, bindings and host names of the frontend apps, the gateway and each API.
2. Which of the six APIs and six frontend apps are actually hosted in production today.
3. The public gateway URL used by the browsers (`PROD_VITE_API_BASE_URL`) and the URL the server should use for the
   gateway checks (`gateway.baseUrl`).
4. The deployment and log drives/folders (`deployment.directory`, `deploymentRoot`, `logRoot`).
5. The value of `"Environment"` in each server `appsettings.json` (expected `Live`), reported by the inventory.
6. Whether the repository belongs to an organization (runner groups) and whether the plan supports attestations for
   private repositories.
7. Whether local administrator rights for the runner account are acceptable now, or the JEA hardening must be built
   before go-live.
