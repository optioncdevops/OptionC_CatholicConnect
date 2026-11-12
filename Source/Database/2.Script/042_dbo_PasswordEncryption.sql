-- Reversible password encryption in SQL Server (owner decision 2026-11-10: administrators must be able to read a user's password, so
-- the one-way PBKDF2 hash made in C# is replaced by AES-256 encryption done in the database). From this script on, no password hash and
-- no password encryption happen in C#: the API passes the typed password to the procedures, the procedures encrypt it with
-- dbo.usp_Password_Encrypt and compare it with dbo.fn_PasswordMatches, and an administrator reads it with dbo.fn_PasswordDecrypt.
--   Database master key  created once, protected by the password in the sqlcmd variable DbMasterKeyPassword (give it as an environment
--                        variable, never in a file; it is used only when the database has no master key yet) and by the service master key,
--                        so the server opens it on its own. Keep that password in the password vault: it is needed to open the key after
--                        the database is restored on another server (OPEN MASTER KEY DECRYPTION BY PASSWORD = '...';
--                        ALTER MASTER KEY ADD ENCRYPTION BY SERVICE MASTER KEY;). Without it, a restored copy cannot read any password.
--   PasswordCertificate  protects PasswordKey; no expiry, so the key never stops opening.
--   PasswordKey          the AES_256 symmetric key that encrypts every password.
--   dbo.UserDetails.PasswordEncrypted  varbinary(512) NOT NULL: ENCRYPTBYKEY output of the password as nvarchar (UTF-16). Since
--                        2026-11-11 script 005 creates it (right after Email, NOT NULL); the ADD below runs only on a table built
--                        before then, and script 050 then fills, tightens and moves it. Passwords are at most 40 characters
--                        (AuthenticationLimits).
--   dbo.usp_Password_Encrypt   @Password nvarchar(40) -> @PasswordEncrypted OUTPUT; THROWs 50042 when the key cannot encrypt (missing key or
--                        certificate), so a password is never saved as NULL by mistake. Called by every procedure that saves a password.
--   dbo.fn_PasswordMatches     1 when the encrypted value decrypts to exactly @Password (binary comparison: case, accents and trailing
--                        spaces count), otherwise 0 (also for a NULL value or password). Used by the sign-in and password-change procedures.
--   dbo.fn_PasswordDecrypt     the password in clear, for an administrator in SQL Server Management Studio, for example
--                        SELECT Email, dbo.fn_PasswordDecrypt(PasswordEncrypted) FROM dbo.UserDetails WHERE Id = 1;
-- Permissions: a login that is not db_owner needs CONTROL on PasswordCertificate and VIEW DEFINITION on PasswordKey to run the procedures
-- (OPEN SYMMETRIC KEY is not covered by ownership chaining); grant them to the application login of each environment. Anyone who holds
-- them can read every password.
-- Depends on: 005_dbo_UserDetails.sql. Safe to run more than once (the keys, the certificate and the column are created only when missing).
-- Run with sqlcmd -C -I -b and the environment variable DbMasterKeyPassword set (any value is accepted once the master key exists).

IF NOT EXISTS (SELECT 1 FROM sys.symmetric_keys WHERE name = N'##MS_DatabaseMasterKey##')
    CREATE MASTER KEY ENCRYPTION BY PASSWORD = '$(DbMasterKeyPassword)';
GO

IF NOT EXISTS (SELECT 1 FROM sys.certificates WHERE name = N'PasswordCertificate')
    CREATE CERTIFICATE PasswordCertificate WITH SUBJECT = N'Catholic Connect user account passwords', EXPIRY_DATE = N'99991231';
GO

IF NOT EXISTS (SELECT 1 FROM sys.symmetric_keys WHERE name = N'PasswordKey')
    CREATE SYMMETRIC KEY PasswordKey WITH ALGORITHM = AES_256 ENCRYPTION BY CERTIFICATE PasswordCertificate;
GO

IF COL_LENGTH(N'dbo.UserDetails', N'PasswordEncrypted') IS NULL
    ALTER TABLE dbo.UserDetails ADD PasswordEncrypted varbinary(512) NULL;
GO

-- dbo.usp_Password_Encrypt: encrypts one password with PasswordKey. NULL in, NULL out (no password to save).
CREATE OR ALTER PROCEDURE dbo.usp_Password_Encrypt
    @Password          nvarchar(40),
    @PasswordEncrypted varbinary(512) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SET @PasswordEncrypted = NULL;
    IF @Password IS NULL
        RETURN;

    OPEN SYMMETRIC KEY PasswordKey DECRYPTION BY CERTIFICATE PasswordCertificate;
    SET @PasswordEncrypted = ENCRYPTBYKEY(KEY_GUID(N'PasswordKey'), @Password);
    CLOSE SYMMETRIC KEY PasswordKey;

    IF @PasswordEncrypted IS NULL
        THROW 50042, 'The password could not be encrypted: check PasswordKey and PasswordCertificate (042_dbo_PasswordEncryption.sql).', 1;
END
GO

-- dbo.fn_PasswordMatches: 1 when @PasswordEncrypted decrypts to exactly @Password, otherwise 0.
CREATE OR ALTER FUNCTION dbo.fn_PasswordMatches (@PasswordEncrypted varbinary(512), @Password nvarchar(40))
RETURNS bit
AS
BEGIN
    DECLARE @Stored varbinary(512) = DECRYPTBYKEYAUTOCERT(CERT_ID(N'PasswordCertificate'), NULL, @PasswordEncrypted);
    DECLARE @Given varbinary(512) = CONVERT(varbinary(512), @Password);

    RETURN CASE WHEN @Stored IS NOT NULL AND @Given IS NOT NULL AND DATALENGTH(@Stored) = DATALENGTH(@Given) AND @Stored = @Given
                THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END;
END
GO

-- dbo.fn_PasswordDecrypt: the password in clear, or NULL when there is none (or the key cannot be opened).
CREATE OR ALTER FUNCTION dbo.fn_PasswordDecrypt (@PasswordEncrypted varbinary(512))
RETURNS nvarchar(40)
AS
BEGIN
    RETURN CONVERT(nvarchar(40), DECRYPTBYKEYAUTOCERT(CERT_ID(N'PasswordCertificate'), NULL, @PasswordEncrypted));
END
GO
