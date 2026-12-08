-- Job Portal, phase JP0b security review fixes (2026-12-04, .claude/phases/JobPortal/phase-0b-password-sign-in/). 699 and 700 are applied to the development
-- database only and are not edited.
--
--   JobPortal.usp_Authentication_SignIn   re-created from 699:
--       * the user is looked up first and the throttle is keyed on the SHA-256 of the STORED e-mail (dbo.UserDetails.Email, lower case, trimmed) when a user is
--         found, and on the typed e-mail only when none is (finding 2: a typed e-mail with characters the collation ignores found the user but got a fresh
--         throttle row, so the lockout could be bypassed);
--       * the one result row adds UserId: the dbo.UserDetails id that matched (NULL unless Outcome = 1), so the API refreshes only that person's account.
--   JobPortal.usp_PasswordReset_Manage    re-created from 700:
--       * ActionId 1 counts the user's requests inside the transaction under an application lock per user (finding 6: concurrent requests passed the count
--         together), and no longer marks the earlier unused tokens used: a request by someone else cannot cancel a link the person already holds (as
--         ParishAcutis 571). At most @MaxRequests live links per user per @WindowMinutes; a successful reset (ActionId 2) still marks every other token used.
--   JobPortal.usp_Account_Manage          re-created from 675 with a new ActionId 4 (finding 1, High: a password proves only a dbo.UserDetails row, whose e-mail
--       an admin may have typed, not the mailbox, so it must not reach the other accounts of the e-mail):
--     4 (DefaultNumber.Four)  password sign-in sync of ONE dbo.UserDetails user @Id: inserts or refreshes only its source-kind-1 account (the same rules as
--                             ActionId 1), never switches another account of the e-mail off, stamps LastSignInAt on it (the session start), and returns that
--                             account when it is current; no row when the user may not sign in.
--     1, 2, 3 unchanged (the CFR launch sync, get one current account, the accounts sharing the e-mail).
-- Depends on: 675, 699, 700. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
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
    DECLARE @Outcome int, @Matches bit = 0, @UserId int, @StoredEmail nvarchar(255), @PasswordEncrypted varbinary(512);

    -- clean-up: throttle rows with no failure and no lock in the last day
    DELETE TOP (100) FROM JobPortal.SignInThrottle
    WHERE WindowStartedAt < DATEADD(DAY, -1, @Now) AND (LockedUntil IS NULL OR LockedUntil < @Now);

    SELECT @UserId = u.Id, @StoredEmail = u.Email, @PasswordEncrypted = u.PasswordEncrypted
    FROM dbo.UserDetails AS u
    WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0;

    -- the throttle key: the stored e-mail of the user found, else the typed e-mail
    DECLARE @EmailHash char(64) = LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', LOWER(LTRIM(RTRIM(ISNULL(ISNULL(@StoredEmail, @Email), N''))))), 2));

    IF EXISTS (SELECT 1 FROM JobPortal.SignInThrottle WHERE EmailHash = @EmailHash AND LockedUntil > @Now)
    BEGIN
        SELECT -1 AS Outcome, CAST(NULL AS int) AS UserId;
        RETURN;
    END;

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

    SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @UserId END AS UserId;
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
        DECLARE @UserId int, @FirstName nvarchar(100), @UserEmail nvarchar(255), @Created bit = 0, @LockName nvarchar(255);

        SELECT @UserId = u.Id, @FirstName = u.FirstName, @UserEmail = u.Email
        FROM dbo.UserDetails AS u
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0;

        IF @UserId IS NOT NULL
        BEGIN TRY
            BEGIN TRANSACTION;

            -- one request of a user at a time: the count and the insert under one lock
            SET @LockName = CONCAT(N'JobPortal.PasswordReset.', @UserId);
            EXEC sp_getapplock @Resource = @LockName, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;

            IF (SELECT COUNT(*) FROM JobPortal.PasswordReset AS r WHERE r.UserId = @UserId AND r.CreatedAt > DATEADD(MINUTE, -@WindowMinutes, @Now)) < @MaxRequests
            BEGIN
                INSERT INTO JobPortal.PasswordReset (UserId, TokenHash, ExpiresAt)
                VALUES (@UserId, @TokenHash, DATEADD(MINUTE, @ExpiryMinutes, @Now));
                SET @Created = 1;
            END;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH;

        SELECT @UserId AS UserId, @FirstName AS FirstName, @UserEmail AS Email WHERE @Created = 1;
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
                COMMIT TRANSACTION;   -- the refused UPDATE changed nothing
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

CREATE OR ALTER PROCEDURE JobPortal.usp_Account_Manage
    @ActionId          int,
    @Id                int           = NULL,
    @Email             nvarchar(255) = NULL,
    @OrganizationUsers nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AdultBorn date = DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date));

    IF @ActionId = 1        -- sign-in sync of every account of @Email, and the start of the session
    BEGIN
        DECLARE @Candidate TABLE
        (
            SourceKind       tinyint       NOT NULL,
            SourceId         int           NOT NULL,
            FirstName        nvarchar(100) NOT NULL,
            LastName         nvarchar(100) NOT NULL,
            SourceRoleId     int           NULL,
            UnitKind         tinyint       NULL,
            DioceseId        int           NULL,
            VicariateId      int           NULL,
            ParishId         int           NULL,
            OrganizationId   int           NULL,
            OrganizationName nvarchar(200) NULL,
            IsAdult          bit           NOT NULL,
            PRIMARY KEY (SourceKind, SourceId)
        );

        -- 1 parish database users (clergy, religious, staff, diocese and parish accounts, a parishioner with a sign-in row); adult unless their parishioner
        --   record gives a date of birth under 18.
        INSERT INTO @Candidate (SourceKind, SourceId, FirstName, LastName, SourceRoleId, UnitKind, DioceseId, VicariateId, ParishId, IsAdult)
        SELECT 1, u.Id, LEFT(ISNULL(u.FirstName, N''), 100), LEFT(ISNULL(u.LastName, N''), 100), u.PrimaryRoleId,
               CASE WHEN u.ParishId IS NOT NULL THEN 2 WHEN u.DioceseId IS NOT NULL THEN 1 END,
               COALESCE(p.DioceseId, u.DioceseId), p.VicariateId, u.ParishId,
               CASE WHEN m.DateOfBirth IS NOT NULL AND m.DateOfBirth > @AdultBorn THEN 0 ELSE 1 END
        FROM dbo.UserDetails AS u
        LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId
        LEFT JOIN Parish.Member AS m ON m.UserId = u.Id AND m.IsDeleted = 0
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0;

        -- 2 parishioners with no sign-in row: by their own e-mail, or the head member of an active family with that e-mail; role 10 is Member (004_dbo_Role.sql);
        --   adult only with a date of birth 18 or more years ago (unknown = not adult, JP-D16).
        INSERT INTO @Candidate (SourceKind, SourceId, FirstName, LastName, SourceRoleId, UnitKind, DioceseId, VicariateId, ParishId, IsAdult)
        SELECT 2, m.Id, LEFT(m.FirstName, 100), LEFT(ISNULL(m.LastName, N''), 100), 10, 2, p.DioceseId, p.VicariateId, m.ParishId,
               CASE WHEN m.DateOfBirth IS NOT NULL AND m.DateOfBirth <= @AdultBorn THEN 1 ELSE 0 END
        FROM Parish.Member AS m
        JOIN dbo.Parish AS p ON p.Id = m.ParishId
        WHERE m.UserId IS NULL AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
          AND m.Id IN (SELECT m2.Id FROM Parish.Member AS m2 WHERE m2.Email = @Email
                       UNION
                       SELECT f.HeadMemberId FROM Parish.Family AS f WHERE f.Email = @Email AND f.IsDeleted = 0 AND f.IsActive = 1 AND f.HeadMemberId IS NOT NULL);

        -- 3 organization users read by the service from optionccom_ed (a separate database: passed in, never joined here).
        INSERT INTO @Candidate (SourceKind, SourceId, FirstName, LastName, SourceRoleId, UnitKind, OrganizationId, OrganizationName, IsAdult)
        SELECT 3, j.SourceId, LEFT(ISNULL(j.FirstName, N''), 100), LEFT(ISNULL(j.LastName, N''), 100), j.RoleId, 3, j.OrganizationId, LEFT(j.OrganizationName, 200), ISNULL(j.IsAdult, 0)
        FROM OPENJSON(ISNULL(@OrganizationUsers, N'[]'))
             WITH (SourceId int '$.SourceId', FirstName nvarchar(200) '$.FirstName', LastName nvarchar(200) '$.LastName', RoleId int '$.RoleId',
                   OrganizationId int '$.OrganizationId', OrganizationName nvarchar(400) '$.OrganizationName', IsAdult bit '$.IsAdult') AS j
        WHERE j.SourceId IS NOT NULL;

        BEGIN TRY
            BEGIN TRANSACTION;

            MERGE JobPortal.Account AS target
            USING
            (
                SELECT c.SourceKind, c.SourceId, c.FirstName, c.LastName, c.SourceRoleId, c.DioceseId, c.VicariateId, c.ParishId, c.OrganizationId, c.OrganizationName, c.IsAdult,
                       CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.PosterRole AS pr WHERE pr.SourceKind = c.SourceKind AND pr.UnitKind = c.UnitKind AND pr.RoleId = c.SourceRoleId)
                                 THEN c.UnitKind + 1 ELSE 1 END AS tinyint) AS PortalRole
                FROM @Candidate AS c
            ) AS source
            ON target.SourceKind = source.SourceKind AND target.SourceId = source.SourceId
            WHEN MATCHED THEN
                UPDATE SET Email = @Email, FirstName = source.FirstName, LastName = source.LastName, SourceRoleId = source.SourceRoleId, PortalRole = source.PortalRole,
                           DioceseId = source.DioceseId, VicariateId = source.VicariateId, ParishId = source.ParishId, OrganizationId = source.OrganizationId,
                           OrganizationName = source.OrganizationName, IsAdult = source.IsAdult, IsActive = 1, UpdatedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult)
                VALUES (@Email, source.SourceKind, source.SourceId, source.FirstName, source.LastName, source.SourceRoleId, source.PortalRole, source.DioceseId, source.VicariateId,
                        source.ParishId, source.OrganizationId, source.OrganizationName, source.IsAdult);

            UPDATE a
            SET IsActive = 0, UpdatedAt = SYSUTCDATETIME()
            FROM JobPortal.Account AS a
            WHERE a.Email = @Email AND a.IsActive = 1
              AND NOT EXISTS (SELECT 1 FROM @Candidate AS c WHERE c.SourceKind = a.SourceKind AND c.SourceId = a.SourceId);

            -- the session starts now: stamped on the account the token is issued for (the first, Poster roles first)
            WITH FirstAccount AS
            (
                SELECT TOP (1) a.LastSignInAt
                FROM JobPortal.Account AS a
                WHERE a.Email = @Email AND a.IsActive = 1
                ORDER BY a.PortalRole DESC, a.Id
            )
            UPDATE FirstAccount SET LastSignInAt = SYSUTCDATETIME();

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH;

        SELECT c.AccountId, c.Email, c.FirstName, c.LastName, c.SourceKind, c.SourceRoleId, c.PortalRole, c.DioceseId, c.DioceseName, c.VicariateId, c.VicariateName,
               c.ParishId, c.ParishName, c.OrganizationId, c.OrganizationName, c.IsAdult, c.SessionStartedAt
        FROM JobPortal.fn_AccountCurrent() AS c
        WHERE c.Email = @Email
        ORDER BY c.PortalRole DESC, c.AccountId;
    END
    ELSE IF @ActionId = 2   -- get one current account
    BEGIN
        SELECT c.AccountId, c.Email, c.FirstName, c.LastName, c.SourceKind, c.SourceRoleId, c.PortalRole, c.DioceseId, c.DioceseName, c.VicariateId, c.VicariateName,
               c.ParishId, c.ParishName, c.OrganizationId, c.OrganizationName, c.IsAdult, c.SessionStartedAt
        FROM JobPortal.fn_AccountCurrent() AS c
        WHERE c.AccountId = @Id;
    END
    ELSE IF @ActionId = 3   -- the current accounts sharing the e-mail of the current account @Id
    BEGIN
        SELECT c.AccountId, c.Email, c.FirstName, c.LastName, c.SourceKind, c.SourceRoleId, c.PortalRole, c.DioceseId, c.DioceseName, c.VicariateId, c.VicariateName,
               c.ParishId, c.ParishName, c.OrganizationId, c.OrganizationName, c.IsAdult, c.SessionStartedAt
        FROM JobPortal.fn_AccountCurrent() AS me
        JOIN JobPortal.fn_AccountCurrent() AS c ON c.Email = me.Email
        WHERE me.AccountId = @Id
        ORDER BY c.PortalRole DESC, c.AccountId;
    END
    ELSE IF @ActionId = 4   -- password sign-in sync of ONE dbo.UserDetails user @Id: only its own kind-1 account, nothing switched off
    BEGIN
        DECLARE @User TABLE
        (
            SourceId     int           NOT NULL PRIMARY KEY,
            Email        nvarchar(255) NOT NULL,
            FirstName    nvarchar(100) NOT NULL,
            LastName     nvarchar(100) NOT NULL,
            SourceRoleId int           NULL,
            UnitKind     tinyint       NULL,
            DioceseId    int           NULL,
            VicariateId  int           NULL,
            ParishId     int           NULL,
            IsAdult      bit           NOT NULL
        );

        INSERT INTO @User (SourceId, Email, FirstName, LastName, SourceRoleId, UnitKind, DioceseId, VicariateId, ParishId, IsAdult)
        SELECT u.Id, u.Email, LEFT(ISNULL(u.FirstName, N''), 100), LEFT(ISNULL(u.LastName, N''), 100), u.PrimaryRoleId,
               CASE WHEN u.ParishId IS NOT NULL THEN 2 WHEN u.DioceseId IS NOT NULL THEN 1 END,
               COALESCE(p.DioceseId, u.DioceseId), p.VicariateId, u.ParishId,
               CASE WHEN m.DateOfBirth IS NOT NULL AND m.DateOfBirth > @AdultBorn THEN 0 ELSE 1 END
        FROM dbo.UserDetails AS u
        LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId
        OUTER APPLY (SELECT TOP (1) m1.DateOfBirth FROM Parish.Member AS m1 WHERE m1.UserId = u.Id AND m1.IsDeleted = 0 ORDER BY m1.Id) AS m
        WHERE u.Id = @Id AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.Email IS NOT NULL;

        IF NOT EXISTS (SELECT 1 FROM @User)
        BEGIN
            SELECT c.AccountId, c.Email, c.FirstName, c.LastName, c.SourceKind, c.SourceRoleId, c.PortalRole, c.DioceseId, c.DioceseName, c.VicariateId, c.VicariateName,
                   c.ParishId, c.ParishName, c.OrganizationId, c.OrganizationName, c.IsAdult, c.SessionStartedAt
            FROM JobPortal.fn_AccountCurrent() AS c
            WHERE 1 = 0;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            MERGE JobPortal.Account AS target
            USING
            (
                SELECT s.SourceId, s.Email, s.FirstName, s.LastName, s.SourceRoleId, s.DioceseId, s.VicariateId, s.ParishId, s.IsAdult,
                       CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.PosterRole AS pr WHERE pr.SourceKind = 1 AND pr.UnitKind = s.UnitKind AND pr.RoleId = s.SourceRoleId)
                                 THEN s.UnitKind + 1 ELSE 1 END AS tinyint) AS PortalRole
                FROM @User AS s
            ) AS source
            ON target.SourceKind = 1 AND target.SourceId = source.SourceId
            WHEN MATCHED THEN
                UPDATE SET Email = source.Email, FirstName = source.FirstName, LastName = source.LastName, SourceRoleId = source.SourceRoleId, PortalRole = source.PortalRole,
                           DioceseId = source.DioceseId, VicariateId = source.VicariateId, ParishId = source.ParishId, OrganizationId = NULL, OrganizationName = NULL,
                           IsAdult = source.IsAdult, IsActive = 1, LastSignInAt = SYSUTCDATETIME(), UpdatedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, OrganizationId, OrganizationName, IsAdult, LastSignInAt)
                VALUES (source.Email, 1, source.SourceId, source.FirstName, source.LastName, source.SourceRoleId, source.PortalRole, source.DioceseId, source.VicariateId,
                        source.ParishId, NULL, NULL, source.IsAdult, SYSUTCDATETIME());

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH;

        SELECT c.AccountId, c.Email, c.FirstName, c.LastName, c.SourceKind, c.SourceRoleId, c.PortalRole, c.DioceseId, c.DioceseName, c.VicariateId, c.VicariateName,
               c.ParishId, c.ParishName, c.OrganizationId, c.OrganizationName, c.IsAdult, c.SessionStartedAt
        FROM JobPortal.fn_AccountCurrent() AS c
        JOIN JobPortal.Account AS a ON a.Id = c.AccountId
        WHERE a.SourceKind = 1 AND a.SourceId = @Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
