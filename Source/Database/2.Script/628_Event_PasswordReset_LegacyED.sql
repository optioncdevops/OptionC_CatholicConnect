-- Forgot / reset password of the Event portal. ONLY FOR optionccom_ed (the legacy Event/Donor database; run with sqlcmd -C -I -b -d optionccom_ed).
-- It reuses the table Access.PasswordResetRequests and the guarded columns that Optionccom_ed/004_Access_PasswordReset.sql (Donor) adds, so it can
-- run before or after 004; the pattern is Donor.usp_PasswordReset_Manage (Optionccom_ed/004). Only the SHA-256 hash of a token is stored; the API
-- makes the token and the hash, and the token is never stored, returned or logged outside Development.
-- Guarded changes to the reused table (the legacy rows stay, they have no TokenHash and can never be used):
--   TokenHash char(64) NULL, ExpiresAt datetime NULL, UsedAt datetime NULL,
--   UX_PasswordResetRequests_TokenHash (unique, filtered on TokenHash IS NOT NULL), IX_PasswordResetRequests_UserID_Inserted (UserID, InsertedDateTime) INCLUDE (UsedAt).
-- Who may reset: an account that is not deleted and holds an organiser membership (Event.fn_UserMembership of script 104, any licence state: the
-- sign-in refuses an expired licence with its own message). When an e-mail is on two accounts the lowest UserId is used.
-- Event.usp_PasswordReset_Manage, @ActionId in ascending order with no gaps:
--   1 = create a token for an e-mail (DefaultNumber.One)  one result set: UserId, FirstName, Email when the account may reset and has fewer than
--       @MaxRequests requests in the last @WindowMinutes minutes; otherwise no row (the API answers the same neutral message in every case).
--       One transaction: the user's earlier unused tokens are marked used and the new row is inserted.
--   2 = reset the password (DefaultNumber.Two)            one row: RowsAffected = 1 when the password was replaced, 0 when the token is unknown,
--       used or expired or its account may not reset. One transaction: the token is consumed by ONE UPDATE ... OUTPUT (single use even under two
--       concurrent calls), the new password is encrypted with dbo.usp_Password_Encrypt into dbo.UserDetails.PasswordEncrypted (ModifiedDate = now),
--       and every other unused token of the user is marked used.
--   Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: IX_UserDetails_Email, UX_PasswordResetRequests_TokenHash, IX_PasswordResetRequests_UserID_Inserted, the primary key of
-- dbo.UserDetails, IX_Ref_EventManagerDetails_UserId (104). No list, no paging.
-- Depends on: 104 (Event.fn_UserMembership), dbo.usp_Password_Encrypt. Safe to run more than once.
-- Note: dbo.UserDetails has AFTER UPDATE SSO triggers that write to other databases when the password changes; a reset fires them exactly like
-- Event.usp_Authentication_ChangePassword does.

IF COL_LENGTH(N'Access.PasswordResetRequests', N'TokenHash') IS NULL
    ALTER TABLE Access.PasswordResetRequests ADD TokenHash char(64) NULL;
GO

IF COL_LENGTH(N'Access.PasswordResetRequests', N'ExpiresAt') IS NULL
    ALTER TABLE Access.PasswordResetRequests ADD ExpiresAt datetime NULL;
GO

IF COL_LENGTH(N'Access.PasswordResetRequests', N'UsedAt') IS NULL
    ALTER TABLE Access.PasswordResetRequests ADD UsedAt datetime NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PasswordResetRequests_TokenHash' AND object_id = OBJECT_ID(N'Access.PasswordResetRequests'))
    CREATE UNIQUE INDEX UX_PasswordResetRequests_TokenHash ON Access.PasswordResetRequests (TokenHash) INCLUDE (UserID, ExpiresAt, UsedAt) WHERE TokenHash IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PasswordResetRequests_UserID_Inserted' AND object_id = OBJECT_ID(N'Access.PasswordResetRequests'))
    CREATE INDEX IX_PasswordResetRequests_UserID_Inserted ON Access.PasswordResetRequests (UserID, InsertedDateTime) INCLUDE (UsedAt);
GO

CREATE OR ALTER PROCEDURE Event.usp_PasswordReset_Manage
    @ActionId      int,
    @Email         nvarchar(255) = NULL,
    @TokenHash     char(64)      = NULL,
    @NewPassword   nvarchar(40)  = NULL,
    @ExpiryMinutes int           = 1440,
    @MaxRequests   int           = 3,
    @WindowMinutes int           = 15
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime = GETDATE();
    DECLARE @Today date = CAST(@Now AS date);
    DECLARE @GivenPassword nvarchar(40);
    SET @GivenPassword = @NewPassword;

    IF @ActionId = 1        -- create a token for an e-mail
    BEGIN
        DECLARE @UserId int, @FirstName nvarchar(100), @UserEmail nvarchar(255);

        SELECT TOP (1) @UserId = u.UserId, @FirstName = u.FirstName, @UserEmail = u.Email
        FROM dbo.UserDetails AS u
        WHERE u.Email = @Email AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND EXISTS (SELECT 1 FROM Event.fn_UserMembership(u.UserId, @Today))
        ORDER BY u.UserId;

        IF @UserId IS NULL
           OR (SELECT COUNT(*) FROM Access.PasswordResetRequests AS p
               WHERE p.UserID = @UserId AND p.InsertedDateTime > DATEADD(MINUTE, -@WindowMinutes, @Now)) >= @MaxRequests
        BEGIN
            SELECT CAST(NULL AS int) AS UserId, CAST(NULL AS nvarchar(100)) AS FirstName, CAST(NULL AS nvarchar(255)) AS Email WHERE 1 = 0;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Access.PasswordResetRequests SET UsedAt = @Now WHERE UserID = @UserId AND UsedAt IS NULL AND TokenHash IS NOT NULL;

            INSERT INTO Access.PasswordResetRequests (PasswordResetRequestID, UserID, InsertedDateTime, TokenHash, ExpiresAt)
            VALUES (CONVERT(varchar(100), NEWID()), @UserId, @Now, @TokenHash, DATEADD(MINUTE, @ExpiryMinutes, @Now));

            COMMIT TRANSACTION;
            SELECT @UserId AS UserId, @FirstName AS FirstName, @UserEmail AS Email;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- reset the password
    BEGIN
        DECLARE @Used TABLE (UserId int NOT NULL);
        DECLARE @ResetUserId int, @PasswordEncrypted varbinary(512);

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE p
            SET p.UsedAt = @Now
            OUTPUT inserted.UserID INTO @Used (UserId)
            FROM Access.PasswordResetRequests AS p
            INNER JOIN dbo.UserDetails AS u ON u.UserId = p.UserID
            WHERE p.TokenHash = @TokenHash AND p.UsedAt IS NULL AND p.ExpiresAt > @Now
              AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND EXISTS (SELECT 1 FROM Event.fn_UserMembership(u.UserId, @Today));

            SELECT @ResetUserId = UserId FROM @Used;

            IF @ResetUserId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS RowsAffected;
                RETURN;
            END;

            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

            UPDATE dbo.UserDetails
            SET PasswordEncrypted = @PasswordEncrypted, ModifiedDate = @Now
            WHERE UserId = @ResetUserId;

            UPDATE Access.PasswordResetRequests SET UsedAt = @Now WHERE UserID = @ResetUserId AND UsedAt IS NULL AND TokenHash IS NOT NULL;

            COMMIT TRANSACTION;
            SELECT 1 AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
