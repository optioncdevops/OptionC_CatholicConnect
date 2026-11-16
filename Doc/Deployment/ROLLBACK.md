# Rollback

A deployment never overwrites or deletes the folder IIS was serving: it creates a new release folder and switches the
IIS application's physical path. Rolling back is switching the path back. Configuration is not touched (each folder
keeps the server-owned files it had), the database is not touched, and only the component's own pool is recycled.

## 1. Automatic (during a deployment)

Before each component is switched, its state is saved to
`{deploymentRoot}\_state\deployments\{deploymentId}\{component}.pre-deploy.json` (site, application, pool, previous
physical path exactly as stored in IIS, previous version).

If a component fails (extraction, configuration copy, switch, health check, startup error) or the gateway routing check
fails afterwards, `Deploy-Release.ps1`:

1. names the failed component and the reason in the log and the run summary
2. with `rollback_scope` **Group** (default) switches back every component switched in this run, newest first; with
   **Component** only the failed one
3. recycles only those components' pools (when `recycleAppPool` is true)
4. runs their health checks again
5. records `rollbackStatus` (`RolledBack` or `RollbackFailed`) and exits 1 (rolled back) or 2 (rollback failed)

Components of one release are built from the same commit, so the group rollback keeps them consistent (for example the
Diocese and Parish APIs after a `DPCommon` change). Components that were already healthy before the failed one are
rolled back too; that is intended.

`deployed.json` is only updated when the whole deployment succeeds, so after a rollback it still describes what runs.

## 2. Manual

On the server, from the runner's checkout of master (or any copy of `deployment/` with the same configuration), in
PowerShell 7 as the deployment account or an administrator:

```powershell
cd <checkout>\deployment\powershell

# back to the folder that was active before the current deployment of this component
.\Rollback-IISModule.ps1 -ComponentName api-parish -ToPrevious

# back to a specific kept release
Get-ChildItem D:\Applications\OptionC\ParishApi\Releases      # versions still on disk
.\Rollback-IISModule.ps1 -ComponentName api-parish -ToVersion 20261115.40

# back to the state saved by a given deployment (also works for the very first, pre-pipeline folder)
.\Rollback-IISModule.ps1 -ComponentName api-parish -StateFile D:\Applications\OptionC\_state\deployments\gh123456-1\api-parish.pre-deploy.json
```

Each run checks that the IIS application and pool are still the configured ones, switches the path, recycles the pool
(APIs and gateway), runs the health check (including the served `release.json` version when the folder has one),
updates `deployed.json` and logs to the console. For several components, roll back in reverse deployment order:
frontends, gateway, APIs.

Re-deploying a known-good release through the workflow (`components` = the names, `release_tag` = the good release) is
also a rollback; it reuses the release folder if it is still on disk.

## 3. If the rollback itself fails (exit code 2)

1. Look at the log: which component, which step.
2. Check IIS directly: `appcmd list app "<site>/" /text:*` (physical path, pool) and `appcmd list apppool "<pool>"`.
3. If the folder exists but the application does not start: open the component's `serilogs` and the Windows
   Application event log (source "IIS AspNetCore Module V2"); a common cause is a server-owned file changed by hand.
4. Point the application at the original folder from the pre-deploy state file:
   `appcmd set vdir "<site>/" /physicalPath:"<previousPhysicalPath>"` and `appcmd recycle apppool /apppool.name:"<pool>"`.
5. As a last resort restore the IIS configuration backup taken before the first deployment
   (`appcmd restore backup "before-optionc-pipeline"`) - this restores every site's configuration, so use it only when
   other changes since then are known.

## 4. What rollback does not do

- It does not undo database changes; those follow their own approved process with its own rollback script.
- It does not restore a server configuration file edited by hand after the deployment.
- Pruned releases (older than `releasesToKeep`, never the current or previous one) cannot be switched back to; re-deploy
  them from their GitHub Release instead.
