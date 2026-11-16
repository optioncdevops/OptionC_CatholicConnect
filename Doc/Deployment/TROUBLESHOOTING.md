# Troubleshooting

| Symptom | Cause | What to do |
|---|---|---|
| CI: "modules.json does not match the code: ... dependencies ... differ from the project graph" | A `ProjectReference` was added or removed, but `deployment/config/modules.json` was not updated | Copy the "project graph" list from the message into that component's `dependencies` in the same pull request |
| CI frontend: "PROD_VITE_API_BASE_URL is not set" | Repository variable missing | SETUP.md step 2 |
| CI frontend: "...contains 'https://api.example.org'" | The bundle still has a placeholder or localhost API URL | Check the variable value; check the app's `.env.live` is not overriding with a hard-coded URL in code |
| CI backend: "web.config is in the publish output, but it is server-owned" | A project lost its `CopyToPublishDirectory=Never` for `web.config`/`appsettings.json` | Restore the `<Content Update=...>` items in the `.csproj` |
| CI package: "Artifact X.zip is missing; a release build must package every component" | A backend or frontend job did not upload its package | Look at the failed job above it |
| Release did not appear | CI was not a push to master, or it failed, or the tag already exists | Check the Release workflow run; tags are immutable, a re-run does not replace them |
| Deploy validate: "is not on master" / "No successful CI run" | The tag points at a commit that was never merged to master, or CI failed for it | Deploy a release created from master |
| Deploy job stays "Queued" after approval | No online runner with labels `self-hosted, windows, optionc-production`, or the runner group does not allow this workflow | Settings -> Actions -> Runners; on the server `Get-Service actions.runner.*`; runner logs in `D:\ActionsRunner\OptionC\_diag` |
| Deploy: "Not deployable until confirmed: ..." / "Unconfirmed settings" | `modules.json`/`environment.json` still has `null` values or `confirmed: false` for that component | CONFIGURATION.md section 3 |
| Deploy: "Bindings differ" | The site's bindings changed since they were confirmed | If the change was approved, update `expectedBindings`; the pipeline never changes bindings |
| Deploy: "Pool ... also hosts ..." | The pool is shared; recycling it would restart other applications | Keep refusing, or decide (separately) to give the component its own pool, or set `allowSharedAppPool` knowingly |
| Deploy: "Server-owned file ... not found" | The folder IIS serves has no `web.config`/`appsettings.json` | Investigate the server; never let the pipeline create production configuration |
| Deploy: "Another deployment holds the lock" | A deployment is running, or one was killed | Check no deployment is running (GitHub and server), then delete `{deploymentRoot}\_state\deploy.lock` |
| Deploy: "appcmd ... failed" / access denied | The runner account cannot write the IIS configuration | SETUP.md step 6 |
| Health: `HTTP 500.30` / `502.5` / connection refused after the switch | The application did not start: missing runtime, configuration error, file locked | Read the component's `Shared\serilogs`, the Application event log ("IIS AspNetCore Module V2"); the deployment has already rolled back |
| Health: "IIS serves ..., expected ..." | Another change switched the path, or the release folder lacks `release.json` | Check `appcmd list app "<site>/"`; redeploy |
| Health: frontend asset 404 | `index.html` and `assets` out of step, or the site's `web.config` rewrite rule changed | Compare the release folder with the artifact; check the server `web.config` |
| Warning: "the artifact copy differs from the server copy; the server copy is kept" | Expected for `appsettings.Live.json` (repository holds placeholders) and for a frontend `web.config` that differs from the repository's | Review once; if the repository's frontend `web.config` should be adopted on the server, change the server file through your change process |
| `auto` deploys nothing for a component | It was never deployed by the pipeline (no entry in `deployed.json`) | Name it explicitly the first time |
| A rollback failed (exit 2) | See ROLLBACK.md section 3 | |
| Serilog files are in each release folder instead of `Shared\serilogs` | `serilogs` is not in `sharedDirectories`, or the junction could not be created | Check the component configuration and folder permissions |

Useful read-only commands on the server:
```powershell
$appcmd = "$env:windir\System32\inetsrv\appcmd.exe"
& $appcmd list app /text:*                         # every application, pool and path
& $appcmd list apppool /text:name,state            # pool states
Get-Content D:\Applications\OptionC\_state\deployed.json
pwsh -File <checkout>\deployment\powershell\Test-IISConfiguration.ps1 -CheckPrerequisites
pwsh -File <checkout>\deployment\powershell\Test-GatewayHealth.ps1
```
