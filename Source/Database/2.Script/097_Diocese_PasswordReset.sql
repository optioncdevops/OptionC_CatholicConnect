-- Diocese.PasswordReset and Diocese.usp_PasswordReset_Manage: forgot / reset password of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md row 0.8, phase 7, decision D17). A port of
-- ParishAcutis.PasswordReset / ParishAcutis.usp_PasswordReset_Manage (script 075) to the accounts of dbo.UserDetails that may sign in to the Diocese portal. Replaces the legacy flow
-- ([Parish].[CheckValidUserEmail], the mail with a link that carried the user id and a time, and the anonymous [Parish].[UpdatePassword] / Profile/ChangeUserPasswordById that let anyone reset
-- any password, plus the answer "Email does not exist" that told which e-mails have an account).
--   Diocese.PasswordReset   one row per reset request: Id, UserId (FK to dbo.UserDetails, ON DELETE CASCADE: a token means nothing without its user), TokenHash char(64) = the SHA-256 of the
--                           token as lower-case hexadecimal (the API makes the token, HashEncryption.CreateToken, and the hash, HashEncryption.Sha256Hex; the token itself is never stored,
--                           never returned in an answer and never logged), ExpiresAt, UsedAt (NULL = still usable), CreatedAt. UX_PasswordReset_TokenHash (unique: the look-up of ActionId 2 and
--                           a collision guard), IX_PasswordReset_UserId_CreatedAt (the per-user rate limit and the invalidation of earlier tokens).
-- The accounts that may reset: dbo.UserDetails with HasDiocesePortalAccess = 1, not deleted, active (IsActive = 1), not locked (IsLocked = 0), in a diocese that is not deleted.
-- @ActionId, in ascending order with no gaps:
--   1 = create a token for an e-mail (DefaultNumber.One)  one result set: UserId, FirstName, Email of the account, only when the account may reset and has fewer than @MaxRequests tokens created
--                                                         in the last @WindowMinutes minutes; otherwise no row (the API answers the same neutral message in every case). In one transaction it
--                                                         marks the user's earlier unused tokens as used and inserts the new row (ExpiresAt = now + @ExpiryMinutes).
--   2 = reset the password (DefaultNumber.Two)            one row: RowsAffected = 1 when the password was replaced, 0 when the token is unknown, used, expired, or its account may not reset.
--                                                         One transaction (SET XACT_ABORT ON, BEGIN TRY / BEGIN TRANSACTION / COMMIT, BEGIN CATCH / ROLLBACK / THROW): the token is consumed by ONE
--                                                         UPDATE ... SET UsedAt = now ... OUTPUT, which is single use even under two concurrent calls (the second finds UsedAt set); then PasswordEncrypted
--                                                         is made with dbo.usp_Password_Encrypt (the same encryption as ChangePassword and the user forms), UpdatedBy = the user itself, UpdatedAt = now,
--                                                         and every other unused token of the user is marked used. The typed password is copied into a local variable before any query.
--   Any other @ActionId is raised with THROW 50001. (The ParishAcutis procedure has a read-only "check a token" action 2; the Diocese page has no such call, so the Diocese procedure has two actions.)
-- Limits (expiry 30 minutes, 3 requests per 15 minutes) are parameters passed by the API from PasswordResetLimits, so the rule is written once, in C#.
-- Depends on: 005_dbo_UserDetails.sql, 012_dbo_UserDetails_PortalAccess.sql, 042_dbo_PasswordEncryption.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_UserDetails_Email (the account look-up of ActionId 1: unique among the users that are not deleted), PK_Diocese, UX_PasswordReset_TokenHash (ActionId 2: one seek),
-- IX_PasswordReset_UserId_CreatedAt (the request count and the invalidation: a range seek on one user). No list, no paging; the table only grows by the number of requests.
-- Plan check (backend 0.28 item 8): see TEST.md case DB-5 (both actions against 100,000 rolled-back token rows).
IF OBJECT_ID(N'Diocese.PasswordReset', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.PasswordReset
    (
        Id        int          IDENTITY (1, 1) NOT NULL,
        UserId    int          NOT NULL,
        TokenHash char(64)     NOT NULL,
        ExpiresAt datetime2(3) NOT NULL,
        UsedAt    datetime2(3) NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_PasswordReset_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_PasswordReset PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PasswordReset_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PasswordReset_TokenHash' AND object_id = OBJECT_ID(N'Diocese.PasswordReset'))
    CREATE UNIQUE INDEX UX_PasswordReset_TokenHash ON Diocese.PasswordReset (TokenHash);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PasswordReset_UserId_CreatedAt' AND object_id = OBJECT_ID(N'Diocese.PasswordReset'))
    CREATE INDEX IX_PasswordReset_UserId_CreatedAt ON Diocese.PasswordReset (UserId, CreatedAt) INCLUDE (UsedAt);
GO

CREATE OR ALTER PROCEDURE Diocese.usp_PasswordReset_Manage
    @ActionId      int,
    @Email         nvarchar(255) = NULL,
    @TokenHash     char(64)      = NULL,
    @NewPassword   nvarchar(40)  = NULL,
    @ExpiryMinutes int           = 30,
    @MaxRequests   int           = 3,
    @WindowMinutes int           = 15
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @GivenPassword nvarchar(40);
    SET @GivenPassword = @NewPassword;

    IF @ActionId = 1        -- create a token for an e-mail
    BEGIN
        DECLARE @UserId int, @FirstName nvarchar(100), @UserEmail nvarchar(255);

        SELECT @UserId = u.Id, @FirstName = u.FirstName, @UserEmail = u.Email
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Diocese AS d ON d.Id = u.DioceseId AND d.IsDeleted = 0
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasDiocesePortalAccess = 1;

        IF @UserId IS NULL
           OR (SELECT COUNT(*) FROM Diocese.PasswordReset AS r WHERE r.UserId = @UserId AND r.CreatedAt > DATEADD(MINUTE, -@WindowMinutes, @Now)) >= @MaxRequests
        BEGIN
            SELECT CAST(NULL AS int) AS UserId, CAST(NULL AS nvarchar(100)) AS FirstName, CAST(NULL AS nvarchar(255)) AS Email WHERE 1 = 0;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Diocese.PasswordReset SET UsedAt = @Now WHERE UserId = @UserId AND UsedAt IS NULL;

            INSERT INTO Diocese.PasswordReset (UserId, TokenHash, ExpiresAt)
            VALUES (@UserId, @TokenHash, DATEADD(MINUTE, @ExpiryMinutes, @Now));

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

            UPDATE r
            SET r.UsedAt = @Now
            OUTPUT inserted.UserId INTO @Used (UserId)
            FROM Diocese.PasswordReset AS r
            INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
            INNER JOIN dbo.Diocese AS d ON d.Id = u.DioceseId AND d.IsDeleted = 0
            WHERE r.TokenHash = @TokenHash AND r.UsedAt IS NULL AND r.ExpiresAt > @Now
              AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasDiocesePortalAccess = 1;

            SELECT @ResetUserId = UserId FROM @Used;

            IF @ResetUserId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS RowsAffected;
                RETURN;
            END;

            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

            UPDATE dbo.UserDetails
            SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @ResetUserId, UpdatedAt = @Now
            WHERE Id = @ResetUserId;

            UPDATE Diocese.PasswordReset SET UsedAt = @Now WHERE UserId = @ResetUserId AND UsedAt IS NULL;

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
