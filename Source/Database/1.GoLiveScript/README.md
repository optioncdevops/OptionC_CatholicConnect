# Go-live scripts

One-time scripts run by hand after a backup, after `2.Script` has been applied.

| Script | Does |
|---|---|
| `001_dbo_FirstDioceseAdministrator.sql` | Creates the first diocese and its administrator (role Admin, Read/Write on every Diocese portal feature) in an empty database. The values are `sqlcmd` variables (`DioceseName`, `AdminEmail`, `AdminFirstName`, `AdminLastName`); the password is the environment variable `AdminPassword` (8 to 40 characters, no single quote), encrypted by the database with `dbo.usp_Password_Encrypt` (`2.Script/042_dbo_PasswordEncryption.sql`). Nothing is created when the e-mail already has an account. Ends by clearing the cached ad-hoc plans so the batch that carried the password does not stay in the plan cache. |
| `002_ParishAcutis_FirstAdministrator.sql` | Creates the first Acutis administrator (role 1 Acutis Admin of `ParishAcutis.Role`, in `ParishAcutis.UserDetails`; no diocese, no parish), the same way: `sqlcmd` variables `AdminEmail`, `AdminFirstName`, `AdminLastName` and the environment variable `AdminPassword`. |
