-- Reversible password encryption in SQL Server (owner decision 2026-11-10: administrators must be able to read a user's password, so
-- the one-way PBKDF2 hash made in C# is replaced by encryption done in the database). No password hash and no password encryption happen
-- in C#: the API passes the typed password to the procedures, the procedures encrypt it with dbo.usp_Password_Encrypt (one value) or
-- dbo.fn_PasswordEncrypt (set-based), compare it with dbo.fn_PasswordMatches, and an administrator reads it with dbo.fn_PasswordDecrypt.
-- Rewritten 2026-11-17 (owner request): one encryption key kept inside dbo.fn_PasswordEncrypt and dbo.fn_PasswordDecrypt
-- (ENCRYPTBYPASSPHRASE / DECRYPTBYPASSPHRASE, AES-256 with a random IV per value). The key travels with the database, so a copy restored
-- on any server (local, pilot, live) reads its passwords with no key to open and no server step. The first version (database master key,
-- PasswordCertificate, PasswordKey) is no longer used: a database built with it is converted by 117_dbo_PasswordEncryption_Passphrase.sql,
-- and this script refuses to run while PasswordKey exists.
-- Objects:
--   dbo.UserDetails.PasswordEncrypted  varbinary(512) NOT NULL: the encrypted password as nvarchar (UTF-16), at most 116 bytes for the 40
--                        characters allowed (AuthenticationLimits). Script 005 creates it (right after Email, NOT NULL); the ADD below
--                        runs only on a table built before 2026-11-11, and script 050 then fills, tightens and moves it.
--   dbo.fn_PasswordEncrypt     @Password nvarchar(40) -> the encrypted value (NULL in, NULL out). WITH ENCRYPTION: its text, which holds
--                        the key, cannot be read from sys.sql_modules or scripted in SQL Server Management Studio.
--   dbo.fn_PasswordDecrypt     the password in clear, or NULL when there is none (or the value was made with another key). WITH ENCRYPTION.
--                        For an administrator, for example SELECT Email, dbo.fn_PasswordDecrypt(PasswordEncrypted) FROM dbo.UserDetails;
--   dbo.fn_PasswordMatches     1 when the encrypted value decrypts to exactly @Password (binary comparison: case, accents and trailing
--                        spaces count), otherwise 0 (also for a NULL value or password). Used by the sign-in and password-change procedures.
--   dbo.usp_Password_Encrypt   @Password nvarchar(40) -> @PasswordEncrypted OUTPUT; THROWs 50042 when the value could not be encrypted,
--                        so a password is never saved as NULL by mistake. Called by every procedure that saves one password.
-- The key: the sqlcmd variable PasswordEncryptionKey (give it as an environment variable, never in a file and never with -v; 16 to 128
-- characters, no single quote). The development value is in the Diocese API user-secrets as Database:PasswordEncryptionKey; keep it in
-- the password vault. Every database must keep the key it was built with: run this script (or 117) again only with the same key. The
-- last batch checks that every stored password opens with the given key and rolls the whole script back when one does not.
-- Permissions: none beyond EXECUTE on the calling procedures (ownership chaining); no key or certificate to grant.
-- Depends on: 005_dbo_UserDetails.sql. Safe to run more than once with the same key.
-- Run with sqlcmd -C -I -b and the environment variable PasswordEncryptionKey set.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF EXISTS (SELECT 1 FROM sys.symmetric_keys WHERE name = N'PasswordKey')
    THROW 50044, 'This database still uses PasswordKey: run 117_dbo_PasswordEncryption_Passphrase.sql, which converts the stored passwords.', 1;
GO

IF COL_LENGTH(N'dbo.UserDetails', N'PasswordEncrypted') IS NULL
    ALTER TABLE dbo.UserDetails ADD PasswordEncrypted varbinary(512) NULL;
GO

BEGIN TRANSACTION;
GO

-- dbo.fn_PasswordEncrypt: encrypts one password with the key. NULL in, NULL out.
CREATE OR ALTER FUNCTION dbo.fn_PasswordEncrypt (@Password nvarchar(40))
RETURNS varbinary(512)
WITH ENCRYPTION
AS
BEGIN
    RETURN ENCRYPTBYPASSPHRASE(N'$(PasswordEncryptionKey)', @Password);
END
GO

-- dbo.fn_PasswordDecrypt: the password in clear, or NULL when there is none.
CREATE OR ALTER FUNCTION dbo.fn_PasswordDecrypt (@PasswordEncrypted varbinary(512))
RETURNS nvarchar(40)
WITH ENCRYPTION
AS
BEGIN
    RETURN CONVERT(nvarchar(40), DECRYPTBYPASSPHRASE(N'$(PasswordEncryptionKey)', @PasswordEncrypted));
END
GO

-- dbo.fn_PasswordMatches: 1 when @PasswordEncrypted decrypts to exactly @Password, otherwise 0.
CREATE OR ALTER FUNCTION dbo.fn_PasswordMatches (@PasswordEncrypted varbinary(512), @Password nvarchar(40))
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
    @Password          nvarchar(40),
    @PasswordEncrypted varbinary(512) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SET @PasswordEncrypted = NULL;
    IF @Password IS NULL
        RETURN;

    SET @PasswordEncrypted = dbo.fn_PasswordEncrypt(@Password);

    IF @PasswordEncrypted IS NULL
        THROW 50042, 'The password could not be encrypted: check dbo.fn_PasswordEncrypt (042_dbo_PasswordEncryption.sql).', 1;
END
GO

-- Every stored password must open with this key; otherwise the key differs from the one the database was built with: undo everything.
-- The tables of later scripts are read only when they exist (a statement is compiled only when it runs).
DECLARE @Unreadable int = (SELECT COUNT(1) FROM dbo.UserDetails WHERE PasswordEncrypted IS NOT NULL AND dbo.fn_PasswordDecrypt(PasswordEncrypted) IS NULL);
IF OBJECT_ID(N'ParishAcutis.UserDetails', N'U') IS NOT NULL
    SET @Unreadable += (SELECT COUNT(1) FROM ParishAcutis.UserDetails WHERE PasswordEncrypted IS NOT NULL AND dbo.fn_PasswordDecrypt(PasswordEncrypted) IS NULL);
IF OBJECT_ID(N'Parish.StaffImportRow', N'U') IS NOT NULL
    SET @Unreadable += (SELECT COUNT(1) FROM Parish.StaffImportRow WHERE PasswordEncrypted IS NOT NULL AND dbo.fn_PasswordDecrypt(PasswordEncrypted) IS NULL);
IF OBJECT_ID(N'Parish.FamilyImportMember', N'U') IS NOT NULL
    SET @Unreadable += (SELECT COUNT(1) FROM Parish.FamilyImportMember WHERE PasswordEncrypted IS NOT NULL AND dbo.fn_PasswordDecrypt(PasswordEncrypted) IS NULL);
IF OBJECT_ID(N'Event.Participant', N'U') IS NOT NULL
    SET @Unreadable += (SELECT COUNT(1) FROM Event.Participant WHERE PasswordEncrypted IS NOT NULL AND dbo.fn_PasswordDecrypt(PasswordEncrypted) IS NULL);
IF @Unreadable > 0
    THROW 50043, 'PasswordEncryptionKey is not the key this database was built with: nothing was changed.', 1;
GO

COMMIT TRANSACTION;
GO
