# Operations

Runbooks for running the system: deployment, rollback, backup and restore, incident response, environment promotion (Development, Pilot, Staging, Live).

**Status (2026-12-17):** one runbook, the Live deployment. What exists elsewhere:

- A fuller pipeline (`Doc/Deployment/`, `deployment/`) is on the unmerged branch `dev_pipeline`. It is not part of this branch; the Live deployment uses the per-component workflows in `.github/workflows/` instead.
- Environment settings (`appsettings.{Development,Pilot,Staging,Live}.json`, user secrets, environment variables) are described in `.claude/architecture/Platform/backend.md`, section 2.8.
- The rules for running SQL scripts by hand are in `Source/Database/README.md`.

A runbook is a numbered list a tired person can follow: purpose, who may run it, prerequisites, steps with the exact commands, how to check it worked, how to undo it. Add one file per procedure and link it from this table.

| Runbook | State |
|---|---|
| [Deployment.md](Deployment.md): build, test and deploy to Live with GitHub Actions, and roll back | Workflows written (one per gateway, service and app); runner, `production` environmentand variables still to be set up |
