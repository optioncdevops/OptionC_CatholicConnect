# Database deployment policy

The production SQL Server 2022 database (`CatholicConnect`, plus the audit log database) is **outside** the pipeline.

What the pipeline guarantees:

- No workflow or script opens a database connection, runs `sqlcmd`, executes a file from `Source/Database`, or runs a
  migration (the solution has no Entity Framework; its schema is managed by the numbered scripts in
  `Source/Database/2.Script`).
- No connection string is read, written, logged or replaced: `appsettings*.json` on the server are carried forward
  unchanged into each release folder, and GitHub holds no database credential.
- When a change touches `Source/Database/`, change detection reports it: a warning in CI, a line in the release
  manifest (`databaseChanged: true`), a warning in the GitHub Release notes and in the deployment validation summary.

How a database change goes to production (the existing process of `Source/Database/README.md`):

1. The script is reviewed in the pull request with the code that needs it (numbered, re-runnable, never editing an
   applied script).
2. A separate, explicitly approved change: a database administrator backs up the database and applies the script(s)
   in number order with `sqlcmd -C -I -b -i {script}` (credentials from the vault or `SQLCMDPASSWORD`, never from a
   file), verifies, and records the result.
3. Only then is the application release that depends on it approved in the `production` environment.

Compatibility rule for releases: a script that the new code needs must be applied before the deployment; a script
that removes something the old code uses must wait until the new code is deployed and stable (so that an application
rollback still works with the database).
