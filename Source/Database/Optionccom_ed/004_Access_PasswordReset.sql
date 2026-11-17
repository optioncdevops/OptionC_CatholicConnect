-- Forgot / reset password of the Donor app (Donor phase 0, PHASE.md 2.1, item D-A.13), on the reused legacy table
-- Access.PasswordResetRequests (legacy table, reused: PasswordResetRequestID varchar(100) PK, UserID, InsertedDateTime). Replaces the legacy
-- dbo.UserPasswordUpdation ActionIds 1 to 3, whose token was returned to the anonymous caller, never consumed and never re-checked when
-- the password was set (any user's password could be set without a token). The pattern is ../2.Script/075_ParishAcutis_PasswordReset.sql.
-- Changes to the reused table (guarded, its 11 legacy rows stay and can never be used again because they have no TokenHash):
--   TokenHash char(64) NULL   the SHA-256 of the token as lower-case hexadecimal (the API makes the token and the hash; the token is never
--                             stored, returned or logged outside Development); NULL on the legacy rows.
--   ExpiresAt datetime NULL   InsertedDateTime + @ExpiryMinutes (24 hours, as the legacy).
--   UsedAt datetime NULL      set when the token is consumed or replaced by a newer one; NULL = still usable.
--   UX_PasswordResetRequests_TokenHash (unique, filtered on TokenHash IS NOT NULL: the look-up of ActionId 2 and 3, and a collision guard).
--   IX_PasswordResetRequests_UserID_Inserted (UserID, InsertedDateTime) INCLUDE (UsedAt): the rate limit and the invalidation.
--   IX_Ref_DonorDetails_DonorId on the reused legacy table Donor.Ref_DonorDetails: the memberships of one user (this script and 005).
-- New rows: PasswordResetRequestID = NEWID() as text (the legacy key), InsertedDateTime = now. Times are the server's local time
-- (GETDATE()), like the legacy column InsertedDateTime.
-- Who may reset: an account that is not deleted and is not deactivated (it has a membership, home organisation or
-- Donor.Ref_DonorDetails row that is not deleted, with IsDMSAccess = 1). When an e-mail is on two accounts, the lowest UserId is used.
-- Donor.usp_PasswordReset_Manage, @ActionId in ascending order with no gaps:
--   1 = create a token for an e-mail (DefaultNumber.One)  one result set: UserId, FirstName, Email when the account may reset and has fewer
--       than @MaxRequests requests in the last @WindowMinutes minutes; otherwise no row (the API answers the same neutral message in every
--       case). In one transaction the user's earlier unused tokens are marked used and the new row is inserted.
--   2 = read a token (DefaultNumber.Two)                  one result set: UserId, FirstName, Email when the token exists, is unused and not
--       expired and its account may still reset; otherwise no row. Reads only.
--   3 = reset the password (DefaultNumber.Three)          one row: RowsAffected = 1 when the password was replaced, 0 when the token is
--       unknown, used or expired or its account may not reset. One transaction: the token is consumed by ONE UPDATE ... OUTPUT (single use
--       even under two concurrent calls), the new password is encrypted with dbo.usp_Password_Encrypt into PasswordEncrypted (ModifiedDate =
--       now), and every other unused token of the user is marked used. The typed password is copied into a local variable first.
--   Any other @ActionId is raised with THROW 50001.
-- Limits (expiry 1440 minutes, 3 requests per 15 minutes) are parameters passed by the API from PasswordResetLimits.
-- Indexes relied on: IX_UserDetails_Email (002), UX_PasswordResetRequests_TokenHash, IX_PasswordResetRequests_UserID_Inserted,
-- IX_Ref_DonorDetails_DonorId, the primary key of dbo.UserDetails. No list, no paging.
-- Plan check: every action is a seek on one of the indexes above (checked with SET STATISTICS IO, Donor phase 0).
-- Depends on: 001, 002. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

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

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ref_DonorDetails_DonorId' AND object_id = OBJECT_ID(N'Donor.Ref_DonorDetails'))
    CREATE INDEX IX_Ref_DonorDetails_DonorId ON Donor.Ref_DonorDetails (DonorId, OrgId) INCLUDE (DMSRoleId, IsDMSAccess, IsDeleted);
GO

CREATE OR ALTER PROCEDURE Donor.usp_PasswordReset_Manage
    @ActionId      int,
    @Email         varchar(50)  = NULL,
    @TokenHash     char(64)     = NULL,
    @NewPassword   nvarchar(50) = NULL,
    @ExpiryMinutes int          = 1440,
    @MaxRequests   int          = 3,
    @WindowMinutes int          = 15
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime = GETDATE();
    DECLARE @GivenPassword nvarchar(50);
    SET @GivenPassword = @NewPassword;

    IF @ActionId = 1        -- create a token for an e-mail
    BEGIN
        DECLARE @UserId int, @FirstName varchar(50), @UserEmail varchar(50);

        SELECT TOP (1) @UserId = u.UserId, @FirstName = u.FirstName, @UserEmail = u.Email
        FROM dbo.UserDetails AS u
        WHERE u.Email = @Email AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (u.IsDMSAccess = 1 OR EXISTS (SELECT 1 FROM Donor.Ref_DonorDetails AS r
                                            WHERE r.DonorId = u.UserId AND r.IsDMSAccess = 1 AND (r.IsDeleted = 0 OR r.IsDeleted IS NULL)))
        ORDER BY u.UserId;

        IF @UserId IS NULL
           OR (SELECT COUNT(*) FROM Access.PasswordResetRequests AS p
               WHERE p.UserID = @UserId AND p.InsertedDateTime > DATEADD(MINUTE, -@WindowMinutes, @Now)) >= @MaxRequests
        BEGIN
            SELECT CAST(NULL AS int) AS UserId, CAST(NULL AS varchar(50)) AS FirstName, CAST(NULL AS varchar(50)) AS Email WHERE 1 = 0;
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
    ELSE IF @ActionId = 2   -- read a token
    BEGIN
        SELECT u.UserId, u.FirstName, u.Email
        FROM Access.PasswordResetRequests AS p
        INNER JOIN dbo.UserDetails AS u ON u.UserId = p.UserID
        WHERE p.TokenHash = @TokenHash AND p.UsedAt IS NULL AND p.ExpiresAt > @Now
          AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (u.IsDMSAccess = 1 OR EXISTS (SELECT 1 FROM Donor.Ref_DonorDetails AS r
                                            WHERE r.DonorId = u.UserId AND r.IsDMSAccess = 1 AND (r.IsDeleted = 0 OR r.IsDeleted IS NULL)));
    END
    ELSE IF @ActionId = 3   -- reset the password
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
              AND (u.IsDMSAccess = 1 OR EXISTS (SELECT 1 FROM Donor.Ref_DonorDetails AS r
                                                WHERE r.DonorId = u.UserId AND r.IsDMSAccess = 1 AND (r.IsDeleted = 0 OR r.IsDeleted IS NULL)));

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
