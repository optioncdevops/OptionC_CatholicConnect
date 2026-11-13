-- ParishAcutis.PasswordReset and ParishAcutis.usp_PasswordReset_Manage: forgot / reset password of the Acutis portal
-- (Doc/Migration/ParishAcutis/MAPPING.md row 7.4, decision D-A6; audit round 2, phase 9). Replaces the legacy flow ([acutis].[CheckValidUserEmail], [GetAcutisUserMailContent],
-- [UpdatePassword] ActionId 1) whose reset link carried the user id and a time, was returned in the HTTP response, and let anyone reset any password.
--   ParishAcutis.PasswordReset   one row per reset request: Id, UserId (FK to ParishAcutis.UserDetails, ON DELETE CASCADE: a token means nothing without its user),
--                                TokenHash char(64) = the SHA-256 of the token as lower-case hexadecimal (the API makes the token, HashEncryption.CreateToken, and the hash,
--                                HashEncryption.Sha256Hex; the token itself is never stored, never returned in an answer and never logged), ExpiresAt, UsedAt (NULL = still
--                                usable), CreatedAt. UX_PasswordReset_TokenHash (unique: the look-up of ActionId 2 and 3 and a collision guard), IX_PasswordReset_UserId_CreatedAt
--                                (the per-user rate limit and the invalidation of earlier tokens).
-- @ActionId, in ascending order with no gaps:
--   1 = create a token for an e-mail (DefaultNumber.One)  one result set: UserId, FirstName, Email of the account, only when the account exists, is not deleted, is active and is not
--                                locked, and has fewer than @MaxRequests tokens created in the last @WindowMinutes minutes; otherwise no row (the API answers the same neutral message
--                                in every case). In one transaction it marks the user's earlier unused tokens as used and inserts the new row (ExpiresAt = now + @ExpiryMinutes).
--   2 = read a token (DefaultNumber.Two)                  one result set: UserId, FirstName, Email when the token exists, is unused, is not expired and its account may still sign in;
--                                otherwise no row. Reads only.
--   3 = reset the password (DefaultNumber.Three)          one row: RowsAffected = 1 when the password was replaced, 0 when the token is unknown, used, expired, or its account may not
--                                sign in. One transaction (SET XACT_ABORT ON, BEGIN TRY / BEGIN TRANSACTION / COMMIT, BEGIN CATCH / ROLLBACK / THROW): the token is consumed by ONE
--                                UPDATE ... SET UsedAt = now ... OUTPUT, which is single use even under two concurrent calls (the second finds UsedAt set); then PasswordEncrypted is made
--                                with dbo.usp_Password_Encrypt (the same encryption as ChangePassword and the user form), UpdatedBy = the user itself, UpdatedAt = now, and every other
--                                unused token of the user is marked used. The typed password is copied into a local variable before any query.
--   Any other @ActionId is raised with THROW 50001.
-- Limits (expiry 30 minutes, 3 requests per 15 minutes) are parameters passed by the API from PasswordResetLimits, so the rule is written once, in C#.
-- Depends on: 042_dbo_PasswordEncryption.sql, 051_ParishAcutis_UserDetails_Role.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_AcutisUserDetails_Email (the account look-up of ActionId 1: unique among the users that are not deleted), UX_PasswordReset_TokenHash (ActionId 2 and 3: one seek),
-- IX_PasswordReset_UserId_CreatedAt (the request count and the invalidation: a range seek on one user). No list, no paging; the table only grows by the number of requests.
-- Plan check (backend 0.28 item 8): see the phase 9 TEST.md, case DB-1 (the three actions against 100,000 rolled-back token rows).
IF OBJECT_ID(N'ParishAcutis.PasswordReset', N'U') IS NULL
BEGIN
    CREATE TABLE ParishAcutis.PasswordReset
    (
        Id        int          IDENTITY (1, 1) NOT NULL,
        UserId    int          NOT NULL,
        TokenHash char(64)     NOT NULL,
        ExpiresAt datetime2(3) NOT NULL,
        UsedAt    datetime2(3) NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_PasswordReset_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_PasswordReset PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PasswordReset_UserDetails FOREIGN KEY (UserId) REFERENCES ParishAcutis.UserDetails (Id) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PasswordReset_TokenHash' AND object_id = OBJECT_ID(N'ParishAcutis.PasswordReset'))
    CREATE UNIQUE INDEX UX_PasswordReset_TokenHash ON ParishAcutis.PasswordReset (TokenHash);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PasswordReset_UserId_CreatedAt' AND object_id = OBJECT_ID(N'ParishAcutis.PasswordReset'))
    CREATE INDEX IX_PasswordReset_UserId_CreatedAt ON ParishAcutis.PasswordReset (UserId, CreatedAt) INCLUDE (UsedAt);
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_PasswordReset_Manage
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
        FROM ParishAcutis.UserDetails AS u
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0;

        IF @UserId IS NULL
           OR (SELECT COUNT(*) FROM ParishAcutis.PasswordReset AS r WHERE r.UserId = @UserId AND r.CreatedAt > DATEADD(MINUTE, -@WindowMinutes, @Now)) >= @MaxRequests
        BEGIN
            SELECT CAST(NULL AS int) AS UserId, CAST(NULL AS nvarchar(100)) AS FirstName, CAST(NULL AS nvarchar(255)) AS Email WHERE 1 = 0;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE ParishAcutis.PasswordReset SET UsedAt = @Now WHERE UserId = @UserId AND UsedAt IS NULL;

            INSERT INTO ParishAcutis.PasswordReset (UserId, TokenHash, ExpiresAt)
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
    ELSE IF @ActionId = 2   -- read a token
    BEGIN
        SELECT u.Id AS UserId, u.FirstName, u.Email
        FROM ParishAcutis.PasswordReset AS r
        INNER JOIN ParishAcutis.UserDetails AS u ON u.Id = r.UserId
        WHERE r.TokenHash = @TokenHash AND r.UsedAt IS NULL AND r.ExpiresAt > @Now
          AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0;
    END
    ELSE IF @ActionId = 3   -- reset the password
    BEGIN
        DECLARE @Used TABLE (UserId int NOT NULL);
        DECLARE @ResetUserId int, @PasswordEncrypted varbinary(512);

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE r
            SET r.UsedAt = @Now
            OUTPUT inserted.UserId INTO @Used (UserId)
            FROM ParishAcutis.PasswordReset AS r
            INNER JOIN ParishAcutis.UserDetails AS u ON u.Id = r.UserId
            WHERE r.TokenHash = @TokenHash AND r.UsedAt IS NULL AND r.ExpiresAt > @Now
              AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0;

            SELECT @ResetUserId = UserId FROM @Used;

            IF @ResetUserId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS RowsAffected;
                RETURN;
            END;

            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

            UPDATE ParishAcutis.UserDetails
            SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @ResetUserId, UpdatedAt = @Now
            WHERE Id = @ResetUserId;

            UPDATE ParishAcutis.PasswordReset SET UsedAt = @Now WHERE UserId = @ResetUserId AND UsedAt IS NULL;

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
