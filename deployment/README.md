# deployment

Configuration and PowerShell scripts of the OptionC Catholic Connect CI/CD pipeline (GitHub Actions to Windows Server IIS 10).
The documentation is in [`Doc/Deployment/`](../Doc/Deployment/README.md) (repository rule: documents live in `Doc/`).

```
config/
  modules.json                 component map (13 components); IIS values stay null until confirmed from the server
  environment.json             server settings (deployment and log roots, gateway URL, health-check timing)
powershell/
  OptionC.Common.ps1           shared helpers (dot-sourced)
  Write-DeploymentLog.ps1      audit log and JSON record, secret masking
  Detect-ChangedModules.ps1    CI: changed components and fingerprints from git and the project graph
  Build-Release.ps1            CI: publish/zip, dist validation, release manifest and checksums
  Validate-Release.ps1         CI and server: manifest, checksums, zip safety, required files
  Export-IISInventory.ps1      server, read-only: IIS inventory and proposed component map
  Test-IISConfiguration.ps1    server, read-only: pre-deployment IIS and prerequisite checks
  Deploy-Release.ps1           server: orchestrates a deployment (selection, order, group rollback, audit)
  Deploy-IISModule.ps1         server: one component into a new release folder, IIS physical path switch
  Rollback-IISModule.ps1       server: switch one component back
  Test-ModuleHealth.ps1        server: component health (endpoint, assets, served version, startup errors)
  Test-GatewayHealth.ps1       server: gateway start page and routing to each API
tests/
  run-offserver-tests.sh       off-server test suite (pwsh 7, python3, git, zip, jq); CI runs it
  fake-appcmd.ps1, fake-iis-http.py   test doubles used by the suite only
```

Quick start: [SETUP.md](../Doc/Deployment/SETUP.md) · Deploy: [DEPLOYMENT.md](../Doc/Deployment/DEPLOYMENT.md) ·
Rollback: [ROLLBACK.md](../Doc/Deployment/ROLLBACK.md) · Before go-live: [READINESS-CHECKLIST.md](../Doc/Deployment/READINESS-CHECKLIST.md)
