-- dbo.UserAccount.PasswordHash is retired (owner decision 2026-11-10): passwords are kept only in PasswordEncrypted (042_dbo_PasswordEncryption.sql).
--   1. Every stored PBKDF2 hash is removed. A hash cannot be turned back into the password, so it cannot be converted: an account that had only a hash
--      has no password after this script and cannot sign in until an administrator sets a new one (Acutis portal: the Diocese or Parish Edit form;
--      Diocese portal: the Parish Edit form; or the password reset described in Source/Database/README.md).
--   2. CK_UserAccount_PasswordHash_Empty (PasswordHash IS NULL) makes sure no hash is ever stored again.
-- The column itself stays, always NULL, so that the older scripts (005 to 039, which create procedures that name it) still run when the whole
-- folder is applied again in number order; their procedures are replaced by scripts 043 to 048, which no longer use it.
-- Depends on: 043 to 048 (no current procedure reads or writes PasswordHash). Safe to run more than once. Run with sqlcmd -I.

UPDATE dbo.UserAccount SET PasswordHash = NULL WHERE PasswordHash IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.CK_UserAccount_PasswordHash_Empty', N'C') IS NULL
    ALTER TABLE dbo.UserAccount WITH CHECK ADD CONSTRAINT CK_UserAccount_PasswordHash_Empty CHECK (PasswordHash IS NULL);
GO
