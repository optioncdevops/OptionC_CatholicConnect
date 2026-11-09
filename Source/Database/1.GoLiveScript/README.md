# Go-live scripts

One-time scripts run by hand after a backup.

| Script | Does |
|---|---|
| `001_dbo_FirstDioceseAdministrator.sql` | Creates the first diocese and its administrator (role Admin, Read/Write on every Diocese portal feature) in an empty database. The values are `sqlcmd` variables (`DioceseName`, `AdminEmail`, `AdminFirstName`, `AdminLastName`, `AdminPasswordHash`); the password is passed only as its hash, made with `New-PasswordHash.ps1`. Nothing is created when the e-mail already has an account. |
| `New-PasswordHash.ps1` | Asks for a password (no echo) and prints its hash in the `HashEncryption.HashPassword` format (PBKDF2-SHA256, 600,000 iterations). |
