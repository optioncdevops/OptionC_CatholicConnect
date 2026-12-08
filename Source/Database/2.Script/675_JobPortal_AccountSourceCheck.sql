-- Job Portal, phase JP0 security review (2026-12-03, .claude/phases/JobPortal/phase-0-foundation/): an account counts only while its source account still
-- qualifies, and the sign-in session has a fixed end.
--
--   JobPortal.fn_AccountCurrent()  inline table-valued function: the active Job Portal accounts whose source still qualifies, with the place names and
--                                  SessionStartedAt (the last CFR launch of the e-mail). Source 1: the dbo.UserDetails row still has the e-mail, is active,
--                                  unlocked and not deleted, and keeps the same role and parish (a changed role or place needs a new launch, which refreshes
--                                  the account). Source 2: the parishioner still has no sign-in row, is active, not archived or deleted, in the same parish, and
--                                  still has the e-mail (own, or as head of an active family). Source 3 (optionccom_ed, another database) cannot be joined:
--                                  it is checked at each launch, and a session never outlives its launch (SessionStartedAt + the token lifetime, enforced by the
--                                  API, which never extends it when the account is switched).
--   JobPortal.usp_Account_Manage   re-created from 674. @ActionId in ascending order with no gap:
--     1 (DefaultNumber.One)   sign-in sync (unchanged rules) that now also stamps LastSignInAt on the first account of @Email, the start of the session
--                             (decides SessionStartedAt); returns the current accounts of @Email
--     2 (DefaultNumber.Two)   get one current account by @Id
--     3 (DefaultNumber.Three) the current accounts that share the e-mail of the current account @Id
--   ActionId 4 (record the sign-in) of 674 is removed: the stamp moved into ActionId 1, and Choose Your Account no longer starts a new session. 674 was applied
--   to the development database only, so no released caller uses 4. ActionIds do not follow the default meanings of rule 0.25 (no insert, update, delete or
--   list exist here): recorded in backend-api-standards references/known-deviations.md.
--
-- Indexes relied on: PK_Account, IX_Account_Email, UX_Account_SourceKind_SourceId, PK of dbo.UserDetails, PK_Member, UX_Family_Email (as in 674).
-- Plan check: no list; every action reads by a key or by one e-mail (a handful of rows per e-mail), so the 100,000-row list check does not apply; checked by
-- Source/Tests/Database/JobPortal/phase-0-foundation/db-test-675-account-source.sql.
-- Depends on: 674_JobPortal_Account.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER FUNCTION JobPortal.fn_AccountCurrent()
RETURNS TABLE
AS
RETURN
(
    SELECT a.Id AS AccountId, a.Email, a.FirstName, a.LastName, a.SourceKind, a.SourceRoleId, a.PortalRole, a.DioceseId, d.Name AS DioceseName, a.VicariateId,
           v.Name AS VicariateName, a.ParishId, p.Name AS ParishName, a.OrganizationId, a.OrganizationName, a.IsAdult,
           (SELECT MAX(s.LastSignInAt) FROM JobPortal.Account AS s WHERE s.Email = a.Email) AS SessionStartedAt
    FROM JobPortal.Account AS a
    LEFT JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
    LEFT JOIN dbo.Vicariate AS v ON v.Id = a.VicariateId
    LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
    WHERE a.IsActive = 1
      AND (   (a.SourceKind = 1 AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                                            WHERE u.Id = a.SourceId AND u.Email = a.Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0
                                              AND (u.PrimaryRoleId = a.SourceRoleId OR (u.PrimaryRoleId IS NULL AND a.SourceRoleId IS NULL))
                                              AND (u.ParishId = a.ParishId OR (u.ParishId IS NULL AND a.ParishId IS NULL))))
           OR (a.SourceKind = 2 AND EXISTS (SELECT 1 FROM Parish.Member AS m
                                            WHERE m.Id = a.SourceId AND m.UserId IS NULL AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
                                              AND m.ParishId = a.ParishId
                                              AND (m.Email = a.Email
                                                   OR EXISTS (SELECT 1 FROM Parish.Family AS f
                                                              WHERE f.Email = a.Email AND f.HeadMemberId = m.Id AND f.IsDeleted = 0 AND f.IsActive = 1))))
           OR a.SourceKind = 3)
);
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
