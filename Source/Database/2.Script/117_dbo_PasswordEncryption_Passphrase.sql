-- Moves a database from the first password encryption (database master key, PasswordCertificate, PasswordKey: the 2026-11-10 version of
-- script 042) to the key kept inside dbo.fn_PasswordEncrypt and dbo.fn_PasswordDecrypt (owner request 2026-11-17: a restored copy must
-- read its passwords on any server, local, pilot or live, with no key to open). The rewritten 042 builds the same objects on a new
-- database; this script is for a database that already holds passwords encrypted with PasswordKey (development, pilot).
-- Steps, in one transaction (any error undoes all of them):
--   1. dbo.fn_PasswordEncrypt, dbo.fn_PasswordDecrypt (both WITH ENCRYPTION, they hold the key), dbo.fn_PasswordMatches and
--      dbo.usp_Password_Encrypt are created or re-created exactly as in 042 (same names and parameters, so no caller changes).
--   2. When PasswordKey exists: every stored password must open with it, else THROW 50045 (the master key is not open on this server:
--      see below). Then each one is decrypted with PasswordKey and encrypted again with the key, in the tables that hold one (dbo.UserDetails,
--      ParishAcutis.UserDetails, Parish.StaffImportRow, Parish.FamilyImportMember, Event.Participant, each when it exists; THROW 50046
--      when any other table has a PasswordEncrypted column), and PasswordKey,
--      PasswordCertificate and, when nothing else uses it, the database master key are dropped.
--   3. Every stored password must open with the key, else THROW 50043 (a different key than the one the database was built with).
-- Scripts 118 (Parish.usp_Family_Manage, Parish.usp_StaffImport_Manage, Parish.usp_FamilyImport_Manage) and 119
-- (Diocese.usp_ParishImport_Manage) re-create the four procedures that opened PasswordKey themselves: run them right after this one.
-- On a copy restored on another server the master key does not open by itself (its service master key copy belongs to the old server).
-- There, run first, once, in SQL Server Management Studio, with the master key password from the password vault:
--   OPEN MASTER KEY DECRYPTION BY PASSWORD = '<master key password>';
--   ALTER MASTER KEY DROP ENCRYPTION BY SERVICE MASTER KEY;   -- only when sys.databases.is_master_key_encrypted_by_server = 1
--   ALTER MASTER KEY ADD ENCRYPTION BY SERVICE MASTER KEY;
--   CLOSE MASTER KEY;
-- and then this script (rehearsed on LocalDB 2026-11-17: without that step it stops with 50045 and changes nothing). After this script
-- the master key password is no longer needed.
-- The key: the sqlcmd variable PasswordEncryptionKey, as in 042 (environment variable only; development value in the Diocese API
-- user-secrets as Database:PasswordEncryptionKey). Use the same value on every later run.
-- ActionIds: none. Indexes relied on: none (one pass over each table, a one-time conversion). Plan check: not applicable.
-- Depends on: 042 (first version), 051, 075. Safe to run more than once with the same key: once PasswordKey is gone, step 2 is skipped.
-- Run with sqlcmd -C -I -b and the environment variable PasswordEncryptionKey set.

SET NOCOUNT ON;
SET XACT_ABORT ON;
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

-- Step 2: re-encrypt what PasswordKey encrypted, then drop the old keys. Each table is read only when it exists (a statement is compiled
-- only when it runs).
IF EXISTS (SELECT 1 FROM sys.symmetric_keys WHERE name = N'PasswordKey')
BEGIN
    -- A table this script does not know could hold passwords that would be lost with the key: stop.
    IF EXISTS (SELECT 1 FROM sys.columns AS c INNER JOIN sys.tables AS t ON t.object_id = c.object_id
               WHERE c.name = N'PasswordEncrypted'
                 AND c.object_id NOT IN (ISNULL(OBJECT_ID(N'dbo.UserDetails', N'U'), 0), ISNULL(OBJECT_ID(N'ParishAcutis.UserDetails', N'U'), 0), ISNULL(OBJECT_ID(N'Parish.StaffImportRow', N'U'), 0),
                                         ISNULL(OBJECT_ID(N'Parish.FamilyImportMember', N'U'), 0), ISNULL(OBJECT_ID(N'Event.Participant', N'U'), 0)))
        THROW 50046, 'A table that this script does not convert has a PasswordEncrypted column: nothing was changed.', 1;

    DECLARE @Unreadable int = 0;
    IF OBJECT_ID(N'dbo.UserDetails', N'U') IS NOT NULL
        SET @Unreadable += (SELECT COUNT(1) FROM dbo.UserDetails WHERE PasswordEncrypted IS NOT NULL AND DECRYPTBYKEYAUTOCERT(CERT_ID(N'PasswordCertificate'), NULL, PasswordEncrypted) IS NULL);
    IF OBJECT_ID(N'ParishAcutis.UserDetails', N'U') IS NOT NULL
        SET @Unreadable += (SELECT COUNT(1) FROM ParishAcutis.UserDetails WHERE PasswordEncrypted IS NOT NULL AND DECRYPTBYKEYAUTOCERT(CERT_ID(N'PasswordCertificate'), NULL, PasswordEncrypted) IS NULL);
    IF OBJECT_ID(N'Parish.StaffImportRow', N'U') IS NOT NULL
        SET @Unreadable += (SELECT COUNT(1) FROM Parish.StaffImportRow WHERE PasswordEncrypted IS NOT NULL AND DECRYPTBYKEYAUTOCERT(CERT_ID(N'PasswordCertificate'), NULL, PasswordEncrypted) IS NULL);
    IF OBJECT_ID(N'Parish.FamilyImportMember', N'U') IS NOT NULL
        SET @Unreadable += (SELECT COUNT(1) FROM Parish.FamilyImportMember WHERE PasswordEncrypted IS NOT NULL AND DECRYPTBYKEYAUTOCERT(CERT_ID(N'PasswordCertificate'), NULL, PasswordEncrypted) IS NULL);
    IF OBJECT_ID(N'Event.Participant', N'U') IS NOT NULL
        SET @Unreadable += (SELECT COUNT(1) FROM Event.Participant WHERE PasswordEncrypted IS NOT NULL AND DECRYPTBYKEYAUTOCERT(CERT_ID(N'PasswordCertificate'), NULL, PasswordEncrypted) IS NULL);

    IF @Unreadable > 0
        THROW 50045, 'Stored passwords cannot be read with PasswordKey: the database master key is not open on this server. Open it with its password first (header of this script).', 1;

    IF OBJECT_ID(N'dbo.UserDetails', N'U') IS NOT NULL
        UPDATE dbo.UserDetails SET PasswordEncrypted = dbo.fn_PasswordEncrypt(CONVERT(nvarchar(40), DECRYPTBYKEYAUTOCERT(CERT_ID(N'PasswordCertificate'), NULL, PasswordEncrypted))) WHERE PasswordEncrypted IS NOT NULL;
    IF OBJECT_ID(N'ParishAcutis.UserDetails', N'U') IS NOT NULL
        UPDATE ParishAcutis.UserDetails SET PasswordEncrypted = dbo.fn_PasswordEncrypt(CONVERT(nvarchar(40), DECRYPTBYKEYAUTOCERT(CERT_ID(N'PasswordCertificate'), NULL, PasswordEncrypted))) WHERE PasswordEncrypted IS NOT NULL;
    IF OBJECT_ID(N'Parish.StaffImportRow', N'U') IS NOT NULL
        UPDATE Parish.StaffImportRow SET PasswordEncrypted = dbo.fn_PasswordEncrypt(CONVERT(nvarchar(40), DECRYPTBYKEYAUTOCERT(CERT_ID(N'PasswordCertificate'), NULL, PasswordEncrypted))) WHERE PasswordEncrypted IS NOT NULL;
    IF OBJECT_ID(N'Parish.FamilyImportMember', N'U') IS NOT NULL
        UPDATE Parish.FamilyImportMember SET PasswordEncrypted = dbo.fn_PasswordEncrypt(CONVERT(nvarchar(40), DECRYPTBYKEYAUTOCERT(CERT_ID(N'PasswordCertificate'), NULL, PasswordEncrypted))) WHERE PasswordEncrypted IS NOT NULL;
    IF OBJECT_ID(N'Event.Participant', N'U') IS NOT NULL
        UPDATE Event.Participant SET PasswordEncrypted = dbo.fn_PasswordEncrypt(CONVERT(nvarchar(40), DECRYPTBYKEYAUTOCERT(CERT_ID(N'PasswordCertificate'), NULL, PasswordEncrypted))) WHERE PasswordEncrypted IS NOT NULL;

    DROP SYMMETRIC KEY PasswordKey;
    DROP CERTIFICATE PasswordCertificate;

    -- The master key goes too when no other key or certificate of the database depends on it.
    IF EXISTS (SELECT 1 FROM sys.symmetric_keys WHERE name = N'##MS_DatabaseMasterKey##')
       AND NOT EXISTS (SELECT 1 FROM sys.symmetric_keys WHERE name <> N'##MS_DatabaseMasterKey##')
       AND NOT EXISTS (SELECT 1 FROM sys.certificates WHERE pvt_key_encryption_type = 'MK')
       AND NOT EXISTS (SELECT 1 FROM sys.asymmetric_keys WHERE pvt_key_encryption_type = 'MK')
        DROP MASTER KEY;
END
GO

-- Step 3: every stored password must open with the key; otherwise undo everything.
DECLARE @Unreadable int = 0;
IF OBJECT_ID(N'dbo.UserDetails', N'U') IS NOT NULL
    SET @Unreadable += (SELECT COUNT(1) FROM dbo.UserDetails WHERE PasswordEncrypted IS NOT NULL AND dbo.fn_PasswordDecrypt(PasswordEncrypted) IS NULL);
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
