# Security configuration

## GitHub Actions

| Control | Where |
|---|---|
| Least privilege: every workflow defaults to `contents: read`; jobs add only what they need (`actions: read` to download artifacts, `contents: write` only in the release and record jobs, `id-token`/`attestations: write` only for provenance) | `permissions:` in each workflow |
| No custom secrets: only the per-run `GITHUB_TOKEN`. No database, IIS or server credential exists in GitHub | all workflows |
| Third-party actions pinned to full commit SHAs (reviewed tag in the comment): checkout v7.0.1, setup-node v7.1.0, setup-dotnet v6.1.0, upload-artifact v7.0.2, download-artifact v8.0.2, attest-build-provenance v4.2.2. Update them deliberately (Dependabot for `github-actions` can propose updates; review before merging) | all workflows |
| `persist-credentials: false` on every checkout, so the token is not left in `.git/config` | all workflows |
| Untrusted input never interpolated into scripts: inputs are validated by pattern and passed through environment variables | `deploy-production.yml` |
| Production deploys only from `master` (workflow guard + environment branch rule) | `deploy-production.yml`, environment `production` |
| Manual approval with required reviewers and prevent self-review | environment `production` |
| One deployment at a time (`concurrency: production-deployment`, plus a lock file on the server) | `deploy-production.yml`, `Deploy-Release.ps1` |
| Artifact integrity: SHA-256 of every artifact in the manifest and `SHA256SUMS.txt`, verified in CI, in the release job, before approval and again on the server; manifest commit = tag commit; tag commit must be on master and have a successful CI run | `Validate-Release.ps1`, workflows |
| Optional provenance: Sigstore build attestations bound to `ci.yml` on `refs/heads/master`, verified before deployment (`ENABLE_ATTESTATIONS`) | `ci.yml`, `deploy-production.yml` |
| Zip safety: absolute paths and `..` entries rejected before extraction | `OptionC.Common.ps1` |
| Pull requests (including forks) only run on GitHub-hosted runners; no workflow triggered by `pull_request` targets the production runner | `ci.yml` |

## Self-hosted runner

| Control | How |
|---|---|
| Dedicated machine role | The runner is used only by `deploy-production.yml` (label `optionc-production`) |
| Dedicated service account | Local account, not a domain account, denied interactive and RDP logon (SETUP.md step 6) |
| Administrator rights | Required today: `appcmd` writes `applicationHost.config` and recycles pools, which Windows allows only to administrators. Limited to this server. Hardening path: a JEA endpoint exposing only those two operations for the configured sites, with a non-administrator runner account (not implemented yet) |
| Restricted to trusted workflows | Organization runner group limited to this repository and to `deploy-production.yml@refs/heads/master`; environment approval before any job reaches it |
| Filesystem | Modify only on the deployment root, the log root and the runner folder; release folders give the pool identity read/execute, shared log folders modify |
| Network | Outbound HTTPS to GitHub only (SETUP.md step 7); no inbound port |
| Updates | Keep the runner auto-update on; patch Windows, PowerShell 7 and Git on the normal cycle |
| Workspace hygiene | `clean: true` checkout of `deployment/` only; the downloaded bundle is deleted after each run |
| Credentials in logs | The scripts never read connection strings, passwords or keys; IIS pool passwords are never read out; every log line is masked (`Protect-LogText`); the inventory reports environment variable and setting names only |

## Server configuration that the pipeline never changes

IIS sites, bindings, host names, certificates, application pools and their identities, URL rewrite rules, the
gateway's routing configuration, environment variables in `web.config`, `appsettings*.json` (connection strings, JWT
keys, SMTP), and the database. The only IIS change is the physical path of the configured application, plus a recycle
of that application's own pool. `Test-IISConfiguration.ps1` refuses to deploy when the site, pool or bindings differ
from what was confirmed, or when the pool is shared with an unrelated application.
