-- Reversible password encryption in SQL Server for the Donor database optionccom_ed (Donor phase 0). A copy of
-- ../2.Script/042_dbo_PasswordEncryption.sql for this database, with one difference: passwords are up to 50 characters (nvarchar(50)),
-- because the legacy EcoSystem accepted 8 to 50 characters (dbo.EncryptUserPassword(varchar(50)), change-password.js) and the
-- existing passwords are converted as they are (script 002). From this script on, the Donor API passes the typed password to the
-- procedures; the procedures encrypt it with dbo.usp_Password_Encrypt and compare it with dbo.fn_PasswordMatches, and an administrator
-- reads it with dbo.fn_PasswordDecrypt. The legacy functions dbo.EncryptUserPassword / dbo.DecryptUserPassword and the legacy column
-- dbo.UserDetails.Password are left in place and are not changed (.claude/architecture/Donor/database/SKILL.md section 1.1).
-- Objects:
--   Database master key  created once when the database has none, protected by the password in the sqlcmd variable DbMasterKeyPassword
--                        (give it as an environment variable, never in a file; it is kept in the Donor API user-secrets as
--                        Database:DbMasterKeyPassword so the owner can move it to the password vault) and by the service master key, so
--                        the server opens it on its own. The password is needed to open the key after the database is restored on
--                        another server (OPEN MASTER KEY DECRYPTION BY PASSWORD = '...'; ALTER MASTER KEY ADD ENCRYPTION BY SERVICE MASTER KEY;).
--   PasswordCertificate  protects PasswordKey; no expiry.
--   PasswordKey          the AES_256 symmetric key that encrypts every password.
--   dbo.UserDetails.PasswordEncrypted  varbinary(512) NULL (guarded ADD on the reused legacy table; script 002 fills it for every row).
--   dbo.usp_Password_Encrypt   @Password nvarchar(50) -> @PasswordEncrypted OUTPUT; THROWs 50042 when the key cannot encrypt, so a
--                        password is never saved as NULL by mistake. NULL in, NULL out.
--   dbo.fn_PasswordMatches     1 when the encrypted value decrypts to exactly @Password (binary comparison: case, accents and trailing
--                        spaces count), otherwise 0 (also for a NULL value or password).
--   dbo.fn_PasswordDecrypt     the password in clear, for an administrator in SQL Server Management Studio.
-- ActionIds: none (no Manage procedure). Indexes relied on: none. Plan check: not applicable (no table read).
-- Permissions: a login that is not db_owner needs CONTROL on PasswordCertificate and VIEW DEFINITION on PasswordKey.
-- Depends on: the legacy dbo.UserDetails. Safe to run more than once (the key, the certificate and the column are created only when
-- missing). Run with sqlcmd -C -I -b -d optionccom_ed and the environment variable DbMasterKeyPassword set (any value is accepted once
-- the master key exists).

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
    @Password          nvarchar(50),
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
        THROW 50042, 'The password could not be encrypted: check PasswordKey and PasswordCertificate (001_dbo_PasswordEncryption.sql).', 1;
END
GO

-- dbo.fn_PasswordMatches: 1 when @PasswordEncrypted decrypts to exactly @Password, otherwise 0.
CREATE OR ALTER FUNCTION dbo.fn_PasswordMatches (@PasswordEncrypted varbinary(512), @Password nvarchar(50))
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
RETURNS nvarchar(50)
AS
BEGIN
    RETURN CONVERT(nvarchar(50), DECRYPTBYKEYAUTOCERT(CERT_ID(N'PasswordCertificate'), NULL, @PasswordEncrypted));
END
GO
