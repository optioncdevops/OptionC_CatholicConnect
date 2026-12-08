-- Job Portal, phase JP0b (2026-12-04, .claude/phases/JobPortal/phase-0b-password-sign-in/): the password sign-in next to the CFR launch, with a lockout, and the
-- forgot / reset password flow. Owner decision JP-Q7 ("refer other products": Donor and Event pair the CFR launch with a password sign-in).
-- Only dbo.UserDetails users have a password (staff, clergy, diocese and parish accounts, a parishioner given sign-in access: account source kind 1). The
-- password is the one of the parish site (dbo.UserDetails.PasswordEncrypted, dbo.fn_PasswordMatches, dbo.usp_Password_Encrypt): a reset here changes it there too.
--
--   JobPortal.SignInThrottle       one row per e-mail with recent wrong passwords: EmailHash char(64) (SHA-256 of the lower-case e-mail as hexadecimal: no e-mail
--                                  is kept for an unknown address), FailedCount, WindowStartedAt, LockedUntil. Rows older than a day are removed by the procedure.
--   JobPortal.PasswordReset        one row per reset request (a port of Diocese.PasswordReset, script 097): UserId (FK dbo.UserDetails, ON DELETE CASCADE), TokenHash
--                                  char(64) = SHA-256 of the token made by the API (HashEncryption.CreateToken / Sha256Hex; the token is never stored, returned or
--                                  logged), ExpiresAt, UsedAt (NULL = usable), CreatedAt.
--   JobPortal.usp_Authentication_SignIn   (one purpose, no @ActionId) checks @Password for @Email. One row: Outcome 1 = the password matches a live dbo.UserDetails
--                                  row (active, unlocked, not deleted) and the e-mail is not locked (its throttle row is removed); 0 = wrong password, unknown e-mail
--                                  or a user that may not sign in (counted); -1 = the e-mail is locked, or this failure reached @MaxFailures within @WindowMinutes
--                                  (locked for @LockMinutes). A locked e-mail is answered before any password check. An unknown e-mail does the same
--                                  decrypt-and-compare as a known one (equal work, script 572). Known and unknown e-mails are counted and locked alike.
--   JobPortal.usp_PasswordReset_Manage  @ActionId in ascending order with no gap:
--     1 (DefaultNumber.One)   create a token for @Email: one row UserId, FirstName, Email when the user may sign in and has fewer than @MaxRequests tokens in the
--                             last @WindowMinutes; otherwise no row (the API answers the same neutral text). Earlier unused tokens are marked used.
--     2 (DefaultNumber.Two)   reset the password: RowsAffected 1 when the token was consumed (one UPDATE ... OUTPUT: single use under concurrent calls) and the
--                             password replaced (dbo.usp_Password_Encrypt), every other unused token of the user marked used and the lockout of the e-mail
--                             removed; 0 when the token is unknown, used, expired or its user may no longer sign in.
--   Any other @ActionId is raised with THROW 50001.
-- The limits (5 failures in 15 minutes lock for 15 minutes; a token lives 1,440 minutes; 3 requests per 60 minutes) are parameters passed by the API from
-- SignInLimits / PasswordResetLimits, so each rule is written once, in C#.
-- Indexes relied on: UX_UserDetails_Email (the user look-up), PK_SignInThrottle (one seek per sign-in), IX_SignInThrottle_WindowStartedAt (the clean-up),
-- UX_PasswordReset_TokenHash (ActionId 2), IX_PasswordReset_UserId_CreatedAt (the request count and the invalidation). No list, no paging.
-- Plan check (backend 0.28 item 8): Source/Tests/Database/JobPortal/phase-0b-password-sign-in/db-test-699-password-sign-in.sql (100,000 rolled-back throttle and token rows).
-- Depends on: 005_dbo_UserDetails.sql, 042_dbo_PasswordEncryption.sql, 117_dbo_PasswordEncryption_Passphrase.sql, 674_JobPortal_Account.sql. Safe to run more than
-- once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'JobPortal.SignInThrottle', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.SignInThrottle
    (
        EmailHash       char(64)     NOT NULL,
        FailedCount     int          NOT NULL,
        WindowStartedAt datetime2(3) NOT NULL,
        LockedUntil     datetime2(3) NULL,
        CONSTRAINT PK_SignInThrottle PRIMARY KEY CLUSTERED (EmailHash)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SignInThrottle_WindowStartedAt' AND object_id = OBJECT_ID(N'JobPortal.SignInThrottle'))
    CREATE INDEX IX_SignInThrottle_WindowStartedAt ON JobPortal.SignInThrottle (WindowStartedAt) INCLUDE (LockedUntil);
GO

IF OBJECT_ID(N'JobPortal.PasswordReset', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.PasswordReset
    (
        Id        int          IDENTITY (1, 1) NOT NULL,
        UserId    int          NOT NULL,
        TokenHash char(64)     NOT NULL,
        ExpiresAt datetime2(3) NOT NULL,
        UsedAt    datetime2(3) NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_JobPortalPasswordReset_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_JobPortalPasswordReset PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_JobPortalPasswordReset_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PasswordReset_TokenHash' AND object_id = OBJECT_ID(N'JobPortal.PasswordReset'))
    CREATE UNIQUE INDEX UX_PasswordReset_TokenHash ON JobPortal.PasswordReset (TokenHash);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PasswordReset_UserId_CreatedAt' AND object_id = OBJECT_ID(N'JobPortal.PasswordReset'))
    CREATE INDEX IX_PasswordReset_UserId_CreatedAt ON JobPortal.PasswordReset (UserId, CreatedAt) INCLUDE (UsedAt);
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Authentication_SignIn
    @Email         nvarchar(255),
    @Password      nvarchar(40),
    @MaxFailures   int = 5,
    @WindowMinutes int = 15,
    @LockMinutes   int = 15
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @GivenPassword nvarchar(40);
    SET @GivenPassword = @Password;
    DECLARE @EmailHash char(64) = LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', LOWER(LTRIM(RTRIM(ISNULL(@Email, N''))))), 2));
    DECLARE @Outcome int, @Matches bit = 0, @UserId int, @PasswordEncrypted varbinary(512);

    -- clean-up: throttle rows with no failure and no lock in the last day
    DELETE TOP (100) FROM JobPortal.SignInThrottle
    WHERE WindowStartedAt < DATEADD(DAY, -1, @Now) AND (LockedUntil IS NULL OR LockedUntil < @Now);

    IF EXISTS (SELECT 1 FROM JobPortal.SignInThrottle WHERE EmailHash = @EmailHash AND LockedUntil > @Now)
    BEGIN
        SELECT -1 AS Outcome;
        RETURN;
    END;

    SELECT @UserId = u.Id, @PasswordEncrypted = u.PasswordEncrypted
    FROM dbo.UserDetails AS u
    WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0;

    -- equal work for an unknown e-mail (script 572): the same decrypt-and-compare, the answer discarded
    IF @UserId IS NULL
    BEGIN
        DECLARE @Discarded bit = dbo.fn_PasswordMatches(dbo.fn_PasswordEncrypt(N'dummy-password-for-equal-work'), @GivenPassword);
        SET @Matches = 0;
    END
    ELSE
        SET @Matches = ISNULL(dbo.fn_PasswordMatches(@PasswordEncrypted, @GivenPassword), 0);

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @Matches = 1
        BEGIN
            DELETE FROM JobPortal.SignInThrottle WHERE EmailHash = @EmailHash;
            SET @Outcome = 1;
        END
        ELSE
        BEGIN
            -- one row per e-mail, read and written under an update lock so two concurrent failures are both counted
            DECLARE @Count int, @WindowStart datetime2(3);
            SELECT @Count = t.FailedCount, @WindowStart = t.WindowStartedAt
            FROM JobPortal.SignInThrottle AS t WITH (UPDLOCK, HOLDLOCK)
            WHERE t.EmailHash = @EmailHash;

            IF @Count IS NULL
            BEGIN
                SET @Count = 1;
                INSERT INTO JobPortal.SignInThrottle (EmailHash, FailedCount, WindowStartedAt, LockedUntil) VALUES (@EmailHash, 1, @Now, NULL);
            END
            ELSE
            BEGIN
                SET @Count = CASE WHEN @WindowStart > DATEADD(MINUTE, -@WindowMinutes, @Now) THEN @Count + 1 ELSE 1 END;
                UPDATE JobPortal.SignInThrottle
                SET FailedCount = @Count,
                    WindowStartedAt = CASE WHEN @Count = 1 THEN @Now ELSE WindowStartedAt END,
                    LockedUntil = NULL
                WHERE EmailHash = @EmailHash;
            END;

            IF @Count >= @MaxFailures
            BEGIN
                UPDATE JobPortal.SignInThrottle
                SET FailedCount = 0, WindowStartedAt = @Now, LockedUntil = DATEADD(MINUTE, @LockMinutes, @Now)
                WHERE EmailHash = @EmailHash;
                SET @Outcome = -1;
            END
            ELSE
                SET @Outcome = 0;
        END;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;

    SELECT @Outcome AS Outcome;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_PasswordReset_Manage
    @ActionId      int,
    @Email         nvarchar(255) = NULL,
    @TokenHash     char(64)      = NULL,
    @NewPassword   nvarchar(40)  = NULL,
    @ExpiryMinutes int           = 1440,
    @MaxRequests   int           = 3,
    @WindowMinutes int           = 60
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
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0;

        IF @UserId IS NULL
           OR (SELECT COUNT(*) FROM JobPortal.PasswordReset AS r WHERE r.UserId = @UserId AND r.CreatedAt > DATEADD(MINUTE, -@WindowMinutes, @Now)) >= @MaxRequests
        BEGIN
            SELECT CAST(NULL AS int) AS UserId, CAST(NULL AS nvarchar(100)) AS FirstName, CAST(NULL AS nvarchar(255)) AS Email WHERE 1 = 0;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE JobPortal.PasswordReset SET UsedAt = @Now WHERE UserId = @UserId AND UsedAt IS NULL;

            INSERT INTO JobPortal.PasswordReset (UserId, TokenHash, ExpiresAt)
            VALUES (@UserId, @TokenHash, DATEADD(MINUTE, @ExpiryMinutes, @Now));

            COMMIT TRANSACTION;
            SELECT @UserId AS UserId, @FirstName AS FirstName, @UserEmail AS Email;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH;
    END
    ELSE IF @ActionId = 2   -- reset the password
    BEGIN
        DECLARE @Used TABLE (UserId int NOT NULL);
        DECLARE @ResetUserId int, @ResetEmail nvarchar(255), @PasswordEncrypted varbinary(512);

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE r
            SET r.UsedAt = @Now
            OUTPUT inserted.UserId INTO @Used (UserId)
            FROM JobPortal.PasswordReset AS r
            INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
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

            UPDATE dbo.UserDetails
            SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @ResetUserId, UpdatedAt = @Now
            WHERE Id = @ResetUserId;

            SELECT @ResetEmail = Email FROM dbo.UserDetails WHERE Id = @ResetUserId;

            UPDATE JobPortal.PasswordReset SET UsedAt = @Now WHERE UserId = @ResetUserId AND UsedAt IS NULL;

            DELETE FROM JobPortal.SignInThrottle
            WHERE EmailHash = LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', LOWER(LTRIM(RTRIM(ISNULL(@ResetEmail, N''))))), 2));

            COMMIT TRANSACTION;
            SELECT 1 AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
