-- Job Portal, phase JP0 (2026-12-03, Doc/Migration/JobPortal/README.md decisions JP-D2, JP-D5, JP-D7, JP-D16; .claude/phases/JobPortal/PHASES.md):
-- the person as Job Portal knows them, the rule of who may post, and the sign-in procedure.
--
--   JobPortal.Account     one row per account of our system that signed in to Job Portal through CFR: the source (1 a parish database user of dbo.UserDetails,
--                         2 a parishioner of Parish.Member with no sign-in row, 3 an organization user of dbo.UserDetails in optionccom_ed), the source id, the
--                         names, the source role, the portal role (1 Job Seeker, 2 Diocese Poster, 3 Parish Poster, 4 Organization Poster), the place (diocese,
--                         vicariate, parish, organization), IsAdult (18 or over; JP-D16), IsActive (0 once the source account is gone) and the last sign-in.
--                         No password: Job Portal signs in only through CFR (JP-D1). Refreshed at every sign-in (JP-D7).
--   JobPortal.PosterRole  which role of which source may post for which unit (1 diocese, 2 parish, 3 organization). The owner's list is on hold (JP-Q1); these seed
--                         rows are the proposal: diocese Admin (role 1), parish Admin (1) or Pastor (6), organization Admin (Donor role 2 of optionccom_ed,
--                         DMSRoleId). The owner's answer is a later script that changes rows only.
--
-- JobPortal.usp_Account_Manage, @ActionId in ascending order with no gap:
--   1 (DefaultNumber.One)   sign-in sync: every active account of @Email (parish database users, parishioners with no sign-in row found by their own e-mail or as
--                           the head of a family with that e-mail, and the organization users passed in @OrganizationUsers, a JSON array read by the service from
--                           optionccom_ed) is inserted or refreshed; an account of @Email whose source is gone is set inactive; returns the active accounts of @Email
--   2 (DefaultNumber.Two)   get one active account by @Id (the server re-reads the account on every request instead of trusting the token)
--   3 (DefaultNumber.Three) the active accounts that share the e-mail of the active account @Id (Choose Your Account)
--   4 (DefaultNumber.Four)  record the sign-in of the active account @Id; returns RowsAffected
--
-- Indexes relied on: UX_UserDetails_Email (dbo.UserDetails), UX_Family_Email (Parish.Family), UX_Member_UserId, PK_Member, PK_Parish, IX_Account_Email,
-- UX_Account_SourceKind_SourceId. Parish.Member has no index on Email: the parishioner lookup reads the table (3 rows in development). An index
-- IX_Member_Email belongs to the Parish schema and is asked of the Parish owner (JobPortal open item), not created here (rule 0.25).
-- Plan check: no list; every action reads by a unique key or by e-mail (a handful of rows). The 100,000-row check is not waived for this service; action 1
-- is checked by Source/Tests/Database/JobPortal/phase-0-foundation/db-test-674-account.sql.
-- Depends on: 672_JobPortal_Schema.sql, dbo.UserDetails, dbo.Diocese, dbo.Vicariate, dbo.Parish, Parish.Member, Parish.Family. Safe to run more than once.
-- Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'JobPortal.Account', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.Account
    (
        Id               int            IDENTITY(1, 1) NOT NULL,
        Email            nvarchar(255)  NOT NULL,
        SourceKind       tinyint        NOT NULL,
        SourceId         int            NOT NULL,
        FirstName        nvarchar(100)  NOT NULL CONSTRAINT DF_Account_FirstName DEFAULT (N''),
        LastName         nvarchar(100)  NOT NULL CONSTRAINT DF_Account_LastName DEFAULT (N''),
        SourceRoleId     int            NULL,
        PortalRole       tinyint        NOT NULL CONSTRAINT DF_Account_PortalRole DEFAULT (1),
        DioceseId        int            NULL,
        VicariateId      int            NULL,
        ParishId         int            NULL,
        OrganizationId   int            NULL,
        OrganizationName nvarchar(200)  NULL,
        IsAdult          bit            NOT NULL CONSTRAINT DF_Account_IsAdult DEFAULT (0),
        IsActive         bit            NOT NULL CONSTRAINT DF_Account_IsActive DEFAULT (1),
        LastSignInAt     datetime2(3)   NULL,
        CreatedAt        datetime2(3)   NOT NULL CONSTRAINT DF_Account_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt        datetime2(3)   NULL,
        CONSTRAINT PK_Account PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_Account_SourceKind CHECK (SourceKind BETWEEN 1 AND 3),
        CONSTRAINT CK_Account_PortalRole CHECK (PortalRole BETWEEN 1 AND 4),
        CONSTRAINT FK_Account_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Account_Vicariate FOREIGN KEY (VicariateId) REFERENCES dbo.Vicariate (Id),
        CONSTRAINT FK_Account_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Account') AND name = N'UX_Account_SourceKind_SourceId')
    CREATE UNIQUE INDEX UX_Account_SourceKind_SourceId ON JobPortal.Account (SourceKind, SourceId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Account') AND name = N'IX_Account_Email')
    CREATE INDEX IX_Account_Email ON JobPortal.Account (Email) INCLUDE (IsActive);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Account') AND name = N'IX_Account_DioceseId')
    CREATE INDEX IX_Account_DioceseId ON JobPortal.Account (DioceseId) WHERE DioceseId IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Account') AND name = N'IX_Account_VicariateId')
    CREATE INDEX IX_Account_VicariateId ON JobPortal.Account (VicariateId) WHERE VicariateId IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Account') AND name = N'IX_Account_ParishId')
    CREATE INDEX IX_Account_ParishId ON JobPortal.Account (ParishId) WHERE ParishId IS NOT NULL;
GO

IF OBJECT_ID(N'JobPortal.PosterRole', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.PosterRole
    (
        Id         int     IDENTITY(1, 1) NOT NULL,
        SourceKind tinyint NOT NULL,
        UnitKind   tinyint NOT NULL,
        RoleId     int     NOT NULL,
        CONSTRAINT PK_PosterRole PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_PosterRole_SourceKind CHECK (SourceKind BETWEEN 1 AND 3),
        CONSTRAINT CK_PosterRole_UnitKind CHECK (UnitKind BETWEEN 1 AND 3)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.PosterRole') AND name = N'UX_PosterRole_SourceKind_UnitKind_RoleId')
    CREATE UNIQUE INDEX UX_PosterRole_SourceKind_UnitKind_RoleId ON JobPortal.PosterRole (SourceKind, UnitKind, RoleId);
GO

-- The JP-Q1 proposal (on hold): diocese Admin, parish Admin or Pastor, organization Admin. Rows are only added here, never removed: the owner's list is a later script.
INSERT INTO JobPortal.PosterRole (SourceKind, UnitKind, RoleId)
SELECT s.SourceKind, s.UnitKind, s.RoleId
FROM (VALUES (CAST(1 AS tinyint), CAST(1 AS tinyint), 1), (1, 2, 1), (1, 2, 6), (3, 3, 2)) AS s (SourceKind, UnitKind, RoleId)
WHERE NOT EXISTS (SELECT 1 FROM JobPortal.PosterRole AS p WHERE p.SourceKind = s.SourceKind AND p.UnitKind = s.UnitKind AND p.RoleId = s.RoleId);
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

    IF @ActionId = 1        -- sign-in sync of every account of @Email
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

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH;

        SELECT a.Id AS AccountId, a.Email, a.FirstName, a.LastName, a.SourceKind, a.SourceRoleId, a.PortalRole, a.DioceseId, d.Name AS DioceseName, a.VicariateId,
               v.Name AS VicariateName, a.ParishId, p.Name AS ParishName, a.OrganizationId, a.OrganizationName, a.IsAdult
        FROM JobPortal.Account AS a
        LEFT JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
        LEFT JOIN dbo.Vicariate AS v ON v.Id = a.VicariateId
        LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
        WHERE a.Email = @Email AND a.IsActive = 1
        ORDER BY a.PortalRole DESC, a.Id;
    END
    ELSE IF @ActionId = 2   -- get one active account
    BEGIN
        SELECT a.Id AS AccountId, a.Email, a.FirstName, a.LastName, a.SourceKind, a.SourceRoleId, a.PortalRole, a.DioceseId, d.Name AS DioceseName, a.VicariateId,
               v.Name AS VicariateName, a.ParishId, p.Name AS ParishName, a.OrganizationId, a.OrganizationName, a.IsAdult
        FROM JobPortal.Account AS a
        LEFT JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
        LEFT JOIN dbo.Vicariate AS v ON v.Id = a.VicariateId
        LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
        WHERE a.Id = @Id AND a.IsActive = 1;
    END
    ELSE IF @ActionId = 3   -- the active accounts sharing the e-mail of the active account @Id
    BEGIN
        SELECT a.Id AS AccountId, a.Email, a.FirstName, a.LastName, a.SourceKind, a.SourceRoleId, a.PortalRole, a.DioceseId, d.Name AS DioceseName, a.VicariateId,
               v.Name AS VicariateName, a.ParishId, p.Name AS ParishName, a.OrganizationId, a.OrganizationName, a.IsAdult
        FROM JobPortal.Account AS me
        JOIN JobPortal.Account AS a ON a.Email = me.Email AND a.IsActive = 1
        LEFT JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
        LEFT JOIN dbo.Vicariate AS v ON v.Id = a.VicariateId
        LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
        WHERE me.Id = @Id AND me.IsActive = 1
        ORDER BY a.PortalRole DESC, a.Id;
    END
    ELSE IF @ActionId = 4   -- record the sign-in
    BEGIN
        UPDATE JobPortal.Account SET LastSignInAt = SYSUTCDATETIME() WHERE Id = @Id AND IsActive = 1;
        SELECT @@ROWCOUNT AS RowsAffected;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
