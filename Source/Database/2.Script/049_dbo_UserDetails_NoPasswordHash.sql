-- dbo.UserDetails.PasswordHash is retired (owner decision 2026-11-10): passwords are kept only in PasswordEncrypted (042_dbo_PasswordEncryption.sql).
-- Every stored PBKDF2 hash is removed. A hash cannot be turned back into the password, so it cannot be converted: an account that had only a hash
-- has no password after this script; script 050 gives it the default password.
-- Since 2026-11-11 the column itself is gone: script 005 no longer creates it and script 050 rebuilds an older table without it (the procedure
-- versions of scripts 009 to 039 that named it were removed from those scripts; the current ones are 043 to 048). This script used to add the
-- check constraint CK_UserDetails_PasswordHash_Empty; script 050 drops it together with the column. The statement below runs only on a
-- table that still has the column, through dynamic SQL so that the batch compiles on a table without it.
-- Depends on: 043 to 048 (no current procedure reads or writes PasswordHash). Safe to run more than once. Run with sqlcmd -I.

IF COL_LENGTH(N'dbo.UserDetails', N'PasswordHash') IS NOT NULL
    EXEC sys.sp_executesql N'UPDATE dbo.UserDetails SET PasswordHash = NULL WHERE PasswordHash IS NOT NULL;';
GO
