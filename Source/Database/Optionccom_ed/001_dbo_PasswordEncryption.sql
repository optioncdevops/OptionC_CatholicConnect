-- Reversible password encryption in SQL Server for the Donor database optionccom_ed (Donor phase 0; also used by the Event scripts
-- 104 to 116 of ../2.Script that run here). The same objects as ../2.Script/042_dbo_PasswordEncryption.sql with one difference:
-- passwords are up to 50 characters (nvarchar(50)), because the legacy EcoSystem accepted 8 to 50 characters
-- (dbo.EncryptUserPassword(varchar(50)), change-password.js) and the existing passwords were converted as they are (script 002). The API
-- passes the typed password to the procedures; the procedures encrypt it with dbo.usp_Password_Encrypt (one value) or
-- dbo.fn_PasswordEncrypt (set-based), compare it with dbo.fn_PasswordMatches, and an administrator reads it with dbo.fn_PasswordDecrypt.
-- The legacy functions dbo.EncryptUserPassword / dbo.DecryptUserPassword and the legacy column dbo.UserDetails.Password are left in place
-- and are not changed (.claude/architecture/Donor/database/SKILL.md section 1.1).
-- Rewritten 2026-11-17 (owner request): one encryption key kept inside dbo.fn_PasswordEncrypt and dbo.fn_PasswordDecrypt
-- (ENCRYPTBYPASSPHRASE / DECRYPTBYPASSPHRASE, AES-256 with a random IV per value). The key travels with the database, so a copy restored
-- on any server reads its passwords with no key to open and no server step. The first version (database master key, PasswordCertificate,
-- PasswordKey) is no longer used: a database built with it is converted by 018_dbo_PasswordEncryption_Passphrase.sql, and this script
-- refuses to run while PasswordKey exists.
-- Objects:
--   dbo.UserDetails.PasswordEncrypted  varbinary(512) NULL (guarded ADD on the reused legacy table; script 002 fills it for every row);
--                        at most 132 bytes for 50 characters.
--   dbo.fn_PasswordEncrypt     @Password nvarchar(50) -> the encrypted value (NULL in, NULL out). WITH ENCRYPTION: its text, which holds
--                        the key, cannot be read from sys.sql_modules or scripted in SQL Server Management Studio.
--   dbo.fn_PasswordDecrypt     the password in clear, or NULL when there is none (or the value was made with another key). WITH ENCRYPTION.
--   dbo.fn_PasswordMatches     1 when the encrypted value decrypts to exactly @Password (binary comparison: case, accents and trailing
--                        spaces count), otherwise 0 (also for a NULL value or password).
--   dbo.usp_Password_Encrypt   @Password nvarchar(50) -> @PasswordEncrypted OUTPUT; THROWs 50042 when the value could not be encrypted.
-- The key: the sqlcmd variable PasswordEncryptionKey (give it as an environment variable, never in a file and never with -v; 16 to 128
-- characters, no single quote). Keep it in the password vault (and, for development, in the Donor API user-secrets as
-- Database:PasswordEncryptionKey). Every database must keep the key it was built with: the last batch checks that every stored password
-- (dbo.UserDetails, Event.Participant when it exists) opens with the given key and rolls the whole script back when one does not.
-- ActionIds: none (no Manage procedure). Indexes relied on: none. Plan check: one pass over dbo.UserDetails in the key check.
-- Permissions: none beyond EXECUTE on the calling procedures (ownership chaining); no key or certificate to grant.
-- Depends on: the legacy dbo.UserDetails. Safe to run more than once with the same key.
-- Run with sqlcmd -C -I -b -d optionccom_ed and the environment variable PasswordEncryptionKey set.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF EXISTS (SELECT 1 FROM sys.symmetric_keys WHERE name = N'PasswordKey')
    THROW 50044, 'This database still uses PasswordKey: run 018_dbo_PasswordEncryption_Passphrase.sql, which converts the stored passwords.', 1;
GO

IF COL_LENGTH(N'dbo.UserDetails', N'PasswordEncrypted') IS NULL
    ALTER TABLE dbo.UserDetails ADD PasswordEncrypted varbinary(512) NULL;
GO

BEGIN TRANSACTION;
GO

-- dbo.fn_PasswordEncrypt: encrypts one password with the key. NULL in, NULL out.
CREATE OR ALTER FUNCTION dbo.fn_PasswordEncrypt (@Password nvarchar(50))
RETURNS varbinary(512)
WITH ENCRYPTION
AS
BEGIN
    RETURN ENCRYPTBYPASSPHRASE(N'$(PasswordEncryptionKey)', @Password);
END
GO

-- dbo.fn_PasswordDecrypt: the password in clear, or NULL when there is none.
CREATE OR ALTER FUNCTION dbo.fn_PasswordDecrypt (@PasswordEncrypted varbinary(512))
RETURNS nvarchar(50)
WITH ENCRYPTION
AS
BEGIN
    RETURN CONVERT(nvarchar(50), DECRYPTBYPASSPHRASE(N'$(PasswordEncryptionKey)', @PasswordEncrypted));
END
GO

-- dbo.fn_PasswordMatches: 1 when @PasswordEncrypted decrypts to exactly @Password, otherwise 0.
CREATE OR ALTER FUNCTION dbo.fn_PasswordMatches (@PasswordEncrypted varbinary(512), @Password nvarchar(50))
RETURNS bit
AS
BEGIN
    DECLARE @Stored varbinary(512) = CONVERT(varbinary(512), dbo.fn_PasswordDecrypt(@PasswordEncrypted));
    DECLARE @Given varbinary(512) = CONVERT(varbinary(512), @Password);

    RETURN CASE WHEN @Stored IS NOT NULL AND @Given IS NOT NULL AND DATALENGTH(@Stored) = DATALENGTH(@Given) AND @Stored = @Given
                THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END;
END
GO

-- dbo.usp_Password_Encrypt: encrypts one password. NULL in, NULL out (no password to save).
CREATE OR ALTER PROCEDURE dbo.usp_Password_Encrypt
    @Password          nvarchar(50),
    @PasswordEncrypted varbinary(512) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SET @PasswordEncrypted = NULL;
    IF @Password IS NULL
        RETURN;

    SET @PasswordEncrypted = dbo.fn_PasswordEncrypt(@Password);

    IF @PasswordEncrypted IS NULL
        THROW 50042, 'The password could not be encrypted: check dbo.fn_PasswordEncrypt (001_dbo_PasswordEncryption.sql).', 1;
END
GO

-- Every stored password must open with this key; otherwise the key differs from the one the database was built with: undo everything.
-- The tables of later scripts are read only when they exist (a statement is compiled only when it runs).
DECLARE @Unreadable int = (SELECT COUNT(1) FROM dbo.UserDetails WHERE PasswordEncrypted IS NOT NULL AND dbo.fn_PasswordDecrypt(PasswordEncrypted) IS NULL);
IF OBJECT_ID(N'Event.Participant', N'U') IS NOT NULL
    SET @Unreadable += (SELECT COUNT(1) FROM Event.Participant WHERE PasswordEncrypted IS NOT NULL AND dbo.fn_PasswordDecrypt(PasswordEncrypted) IS NULL);
IF @Unreadable > 0
    THROW 50043, 'PasswordEncryptionKey is not the key this database was built with: nothing was changed.', 1;
GO

COMMIT TRANSACTION;
GO
