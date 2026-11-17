-- Converts the passwords of the reused legacy table dbo.UserDetails to the new encryption of script 001 (Donor phase 0, PHASE.md 2.1).
--   1. Every row whose PasswordEncrypted IS NULL and that has a legacy password (dbo.UserDetails.Password, reversible EncryptByPassPhrase)
--      gets its own password: it is decrypted with the existing legacy function dbo.DecryptUserPassword (so no passphrase appears in this
--      script) and encrypted with PasswordKey, in one set-based UPDATE (the same ENCRYPTBYKEY call as dbo.usp_Password_Encrypt, which
--      handles one value only). The legacy check compared the decrypted text as varchar; the new check compares it as nvarchar, which is
--      the same text for every legacy value.
--   2. Every row that is still NULL (no legacy password, or one that decrypts to nothing) gets the default password, the sqlcmd variable
--      DefaultUserPassword: give it as an environment variable, never in a file and never with -v. It is kept in the Donor API
--      user-secrets as Database:DefaultUserPassword. 8 to 50 characters with an upper-case letter, a lower-case letter, a digit and one
--      of !@#$%& (the password rule of the Donor API), no single quote. It is checked and used only when such a row exists.
--   3. The legacy column Password is left in place and unchanged (rule 1.1.2 of the Donor database note): nothing reads it any more.
--   4. IX_UserDetails_Email: non-unique (one legacy e-mail appears on two active accounts), with the columns the sign-in, the reset and
--      the sign-up read in INCLUDE, so the e-mail look-up is one seek with no key lookup.
--   5. The cached ad-hoc plans are cleared, so the batch text that carried the default password does not stay in the plan cache
--      (needs ALTER SERVER STATE).
-- Objects: dbo.UserDetails.PasswordEncrypted (filled), IX_UserDetails_Email. ActionIds: none.
-- Indexes relied on: the primary key of dbo.UserDetails (UserId). Plan check: a one-time conversion over the 571 rows of the table (the
-- scalar legacy function runs once per row, accepted for a one-time script); the index is checked by the sign-in procedure (script 005).
-- Depends on: 001_dbo_PasswordEncryption.sql and the legacy dbo.DecryptUserPassword. Safe to run more than once: it touches only rows whose
-- PasswordEncrypted is NULL. Run with sqlcmd -C -I -b -d optionccom_ed and the environment variable DefaultUserPassword set.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE PasswordEncrypted IS NULL)
BEGIN
    DECLARE @Converted int, @Defaulted int;

    BEGIN TRY
        BEGIN TRANSACTION;

        OPEN SYMMETRIC KEY PasswordKey DECRYPTION BY CERTIFICATE PasswordCertificate;

        UPDATE u
        SET u.PasswordEncrypted = ENCRYPTBYKEY(KEY_GUID(N'PasswordKey'), CONVERT(nvarchar(50), legacy.Password))
        FROM dbo.UserDetails AS u
        CROSS APPLY (SELECT dbo.DecryptUserPassword(u.Password) AS Password) AS legacy
        WHERE u.PasswordEncrypted IS NULL AND legacy.Password IS NOT NULL AND legacy.Password <> '';

        SET @Converted = @@ROWCOUNT;
        SET @Defaulted = 0;

        IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE PasswordEncrypted IS NULL)
        BEGIN
            DECLARE @DefaultPassword nvarchar(60) = N'$(DefaultUserPassword)';

            IF LEN(@DefaultPassword) NOT BETWEEN 8 AND 50
               OR PATINDEX(N'%[A-Z]%', @DefaultPassword COLLATE Latin1_General_BIN) = 0
               OR PATINDEX(N'%[a-z]%', @DefaultPassword COLLATE Latin1_General_BIN) = 0
               OR PATINDEX(N'%[0-9]%', @DefaultPassword COLLATE Latin1_General_BIN) = 0
               OR PATINDEX(N'%[!@#$%&]%', @DefaultPassword COLLATE Latin1_General_BIN) = 0
                THROW 50050, 'DefaultUserPassword must have 8 to 50 characters with an upper-case letter, a lower-case letter, a digit and one of !@#$%&.', 1;

            UPDATE dbo.UserDetails
            SET PasswordEncrypted = ENCRYPTBYKEY(KEY_GUID(N'PasswordKey'), @DefaultPassword)
            WHERE PasswordEncrypted IS NULL;

            SET @Defaulted = @@ROWCOUNT;
        END;

        CLOSE SYMMETRIC KEY PasswordKey;

        IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE PasswordEncrypted IS NULL)
            THROW 50051, 'A password could not be encrypted: check PasswordKey and PasswordCertificate (001_dbo_PasswordEncryption.sql).', 1;

        COMMIT TRANSACTION;

        PRINT CONCAT(@Converted, ' account(s) kept their own password; ', @Defaulted, ' account(s) without a password got the default password.');
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserDetails_Email' AND object_id = OBJECT_ID(N'dbo.UserDetails'))
    CREATE INDEX IX_UserDetails_Email ON dbo.UserDetails (Email) INCLUDE (OrgId, FirstName, LastName, IsDeleted, PasswordEncrypted);
GO

DBCC FREESYSTEMCACHE (N'SQL Plans') WITH NO_INFOMSGS;
GO
