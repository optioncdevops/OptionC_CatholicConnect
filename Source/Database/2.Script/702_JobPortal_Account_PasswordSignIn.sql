-- Job Portal, phase JP0b (2026-12-04, .claude/phases/JobPortal/phase-0b-password-sign-in/): the password sign-in sync gets its own procedure, so
-- JobPortal.usp_Account_Manage does not reuse ActionId 4 (backend-api-standards 0.25: no gap, no reuse; 674 used 4 for "record the sign-in", 675 removed it,
-- and 701 gave 4 a new meaning; found by the notes review). 701 is applied and not edited.
--   JobPortal.usp_Account_Manage            re-created from 701 WITHOUT ActionId 4: 1 the CFR launch sync of every account of @Email (and the session start),
--                                           2 get one current account, 3 the current accounts sharing the e-mail of @Id; any other value THROWs 50001.
--   JobPortal.usp_Account_PasswordSignIn    new, one purpose (the former ActionId 4, same text): @UserId = the dbo.UserDetails id the password check of
--                                           JobPortal.usp_Authentication_SignIn answered. Inserts or refreshes only that user's source-kind-1 account (the
--                                           ActionId 1 rules), stamps LastSignInAt (the session start), switches no other account of the e-mail off, and
--                                           returns that account when it is current; no row when the user may not sign in (locked, deleted, no e-mail).
-- Indexes relied on: PK of dbo.UserDetails, UX_Account_SourceKind_SourceId of JobPortal.Account (674).
-- Depends on: 674, 675, 701. Safe to run more than once. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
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
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Account_PasswordSignIn
    @UserId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AdultBorn date = DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date));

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
    WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.Email IS NOT NULL;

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
    WHERE a.SourceKind = 1 AND a.SourceId = @UserId;
END
GO
