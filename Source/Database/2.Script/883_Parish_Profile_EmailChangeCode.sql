-- My Profile / Communication Center: the Change Email dialog proves the NEW sign-in e-mail with a one-time code mailed to it, instead of the current password
-- (owner decision 2026-12-14: the code goes to the new address, the password is no longer asked). Replaces the use of Parish.usp_Profile_ChangeEmail (script 699),
-- which stays in the database unused until a clean-up script drops it.
--
-- Parish.EmailChangeCode    one pending code per user: the new e-mail it was sent to, the SHA2-256 hash of user, e-mail and code (the code itself is never stored),
--                           when it expires, the wrong tries of the current one-hour window, when that window started and when the last code was sent.
--
-- Parish.usp_Profile_EmailChange_Manage, @ActionId in ascending order with no gaps; @UserId is always the signed-in user. The account rules are those of script 699:
-- not deleted, of a live parish, with Parish portal access or the parish administrator.
--   1 = send code (DefaultNumber.One)    store a new code for @Email (replaces the previous one). Result 1 stored, 2 the e-mail is already the user's, 0 user not found,
--                                         -2 e-mail used by another account, -3 a code was sent less than @ResendSeconds ago. The wrong-try counter is kept while the
--                                         one-hour window is open (a new code does not reset it, see script 123 finding M1).
--   2 = verify and change (Two)          check @Code for @Email and change dbo.UserDetails.Email. Result 1 changed, 0 user not found, -2 e-mail taken meanwhile,
--                                         -4 no live code for this e-mail (none, expired or sent to another address), -5 wrong code, -7 too many wrong tries.
--   any other value THROWs 50001.
-- CFR: nothing to do here. The CFR user worker (script 606) pushes the new e-mail on its next round, as for script 699.
-- Depends on: 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 699_Parish_Profile_ChangeEmail.sql (same account rules). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: the clustered primary key UserId is the only access path (one row per user); no list reads this table.

IF OBJECT_ID(N'Parish.EmailChangeCode', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.EmailChangeCode
    (
        UserId          int            NOT NULL,
        NewEmail        nvarchar(255)  NOT NULL,
        CodeHash        varbinary(32)  NOT NULL,
        ExpiresAtUtc    datetime2(0)   NOT NULL,
        Attempts        int            NOT NULL CONSTRAINT DF_EmailChangeCode_Attempts DEFAULT (0),
        WindowStartedAt datetime2(0)   NOT NULL CONSTRAINT DF_EmailChangeCode_WindowStartedAt DEFAULT (SYSUTCDATETIME()),
        SentAt          datetime2(0)   NOT NULL CONSTRAINT DF_EmailChangeCode_SentAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_EmailChangeCode PRIMARY KEY CLUSTERED (UserId),
        CONSTRAINT FK_EmailChangeCode_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Profile_EmailChange_Manage
    @ActionId       int,
    @UserId         int,
    @Email          nvarchar(255),
    @Code           nvarchar(6)    = NULL,
    @CodeMinutes    int            = NULL,
    @MaxAttempts    int            = NULL,
    @ResendSeconds  int            = NULL,
    @UpdatedBy      int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NewEmail nvarchar(255) = LTRIM(RTRIM(@Email)), @OldEmail nvarchar(255), @Hash varbinary(32), @StoredEmail nvarchar(255), @ExpiresAtUtc datetime2(0),
            @Attempts int, @Now datetime2(0) = SYSUTCDATETIME();

    IF @ActionId NOT IN (1, 2)
        THROW 50001, 'Unknown ActionId.', 1;

    SELECT @OldEmail = u.Email
    FROM dbo.UserDetails AS u
         INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
    WHERE u.Id = @UserId AND u.IsDeleted = 0 AND (u.HasParishPortalAccess = 1 OR p.AdminUserId = u.Id);

    IF @@ROWCOUNT = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 1   -- send code
    BEGIN
        IF @OldEmail = @NewEmail
        BEGIN
            SELECT 2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = @NewEmail AND IsDeleted = 0 AND Id <> @UserId)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.EmailChangeCode WHERE UserId = @UserId AND SentAt > DATEADD(SECOND, -@ResendSeconds, @Now))
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        SET @Hash = HASHBYTES('SHA2_256', CONCAT(CAST(@UserId AS nvarchar(12)), N':', @NewEmail, N':', @Code));
        SET @ExpiresAtUtc = DATEADD(MINUTE, @CodeMinutes, @Now);
        MERGE Parish.EmailChangeCode WITH (HOLDLOCK) AS target
        USING (SELECT @UserId AS UserId) AS source ON target.UserId = source.UserId
        WHEN MATCHED THEN UPDATE SET NewEmail = @NewEmail, CodeHash = @Hash, ExpiresAtUtc = @ExpiresAtUtc, SentAt = @Now,
            Attempts = CASE WHEN target.WindowStartedAt <= DATEADD(MINUTE, -60, @Now) THEN 0 ELSE target.Attempts END,
            WindowStartedAt = CASE WHEN target.WindowStartedAt <= DATEADD(MINUTE, -60, @Now) THEN @Now ELSE target.WindowStartedAt END
        WHEN NOT MATCHED THEN INSERT (UserId, NewEmail, CodeHash, ExpiresAtUtc, WindowStartedAt, SentAt) VALUES (@UserId, @NewEmail, @Hash, @ExpiresAtUtc, @Now, @Now);

        SELECT 1 AS Result;
        RETURN;
    END

    -- ActionId 2: verify and change
    BEGIN TRANSACTION;

    SELECT @Hash = c.CodeHash, @StoredEmail = c.NewEmail, @ExpiresAtUtc = c.ExpiresAtUtc, @Attempts = c.Attempts
    FROM Parish.EmailChangeCode AS c WITH (UPDLOCK, HOLDLOCK)
    WHERE c.UserId = @UserId;

    IF @Hash IS NULL OR @ExpiresAtUtc <= @Now OR @StoredEmail <> @NewEmail
    BEGIN
        COMMIT TRANSACTION;
        SELECT -4 AS Result;
        RETURN;
    END

    IF @Attempts >= @MaxAttempts
    BEGIN
        COMMIT TRANSACTION;
        SELECT -7 AS Result;
        RETURN;
    END

    IF @Hash <> HASHBYTES('SHA2_256', CONCAT(CAST(@UserId AS nvarchar(12)), N':', @NewEmail, N':', @Code))
    BEGIN
        UPDATE Parish.EmailChangeCode SET Attempts = Attempts + 1 WHERE UserId = @UserId;
        COMMIT TRANSACTION;
        SELECT CASE WHEN @Attempts + 1 >= @MaxAttempts THEN -7 ELSE -5 END AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @NewEmail AND IsDeleted = 0 AND Id <> @UserId)
    BEGIN
        DELETE FROM Parish.EmailChangeCode WHERE UserId = @UserId;
        COMMIT TRANSACTION;
        SELECT -2 AS Result;
        RETURN;
    END

    UPDATE dbo.UserDetails SET Email = @NewEmail, UpdatedBy = @UpdatedBy, UpdatedAt = @Now WHERE Id = @UserId;
    DELETE FROM Parish.EmailChangeCode WHERE UserId = @UserId;

    COMMIT TRANSACTION;
    SELECT 1 AS Result;
END
GO
