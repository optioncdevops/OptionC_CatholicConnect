-- Seminary Portal, module 1 (sign-in and access): the menu of the portal (Seminary.ModuleFeature, the feature ids of the prototype in Source/Frontend/seminary/src/prototype/access.ts)
-- and Seminary.usp_Authentication_Manage. URD sections 2.3, 4.1, 4.2, 9.1. Depends on 612 to 622 (Seminary.UserAccount) and on dbo.State, dbo.Diocese, dbo.Congregation (read only) and on
-- dbo.fn_PasswordMatches (script 117, read only: called, never changed). Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
-- Passwords as Source/Database/README.md rules 9 to 11: compared in SQL Server, never returned; the typed password is copied into a local variable before any query uses it.
--
-- Who may sign in: a Seminary.UserAccount row that is not deleted and has a password, with at least one membership (owner decision 2026-11-30: the portal has its own login
-- table; nothing is read from or written to dbo.UserDetails here). A membership is
--   a staff row (Seminary.Staff: not deleted, active, StartDate <= today, EndDate empty or >= today) of an active seminary, or
--   a seminarian row (Seminary.Seminarian: not deleted, Status 1 Active, 2 On Leave or 5 Ordained Deacon) of an active seminary.
-- PortalRole of a membership: 1 Staff, 2 Seminarian (a person who is both in one seminary is treated as staff).
-- Access right of a membership on a feature (AccessRight 1 Read/Write, 2 Read Only, 0 Deny; the values of the other portals):
--   seminarian: Read/Write on the Audience 2 features, Deny on every other;
--   staff: Deny on the Audience 2 features; on a RequiresAdministration feature Read/Write only for an Admin with the Administration group; otherwise Read/Write for the
--   Administrator (IsAdministrator), else the staff member's Seminary.ModuleRight row, else Deny. The fixed protections (URD 4.2): the Administrator always keeps Staff And Rights.
--
-- Seminary.usp_Authentication_Manage, @ActionId in order with no gap (DefaultNumber in C#):
--   1 = get the account (One)        by @UserId when given, otherwise by @Email. One row, none when the account is unknown or deleted: UserId, FirstName, LastName, Email,
--                                     PasswordMatches (1 only when @Password is exactly the password; NULL @Password gives 0), IsActive, IsLocked, MembershipCount.
--   2 = list the memberships (Two)   every seminary @UserId may enter: SeminaryId, SeminaryName, SeminaryType, City, StateName, OwnerName, PortalRole, StaffId, SeminarianId; by name.
--   3 = get the access (Three)       the membership of @UserId in @SeminaryId with the right on @FeatureId (NULL @FeatureId gives AccessRight 0). One row, none when there is no valid
--                                     membership or the account may not sign in: SeminaryId, SeminaryName, PortalRole, StaffId, SeminarianId, IsAdmin, IsFormator, IsFaculty,
--                                     IsAdministrator, HasAdministration, HasFormationDecisions, HasConfidentialDocuments, AccessRight.
--   4 = get the menu (Four)          the active features of @SeminaryId that @UserId may use, with the right: FeatureId, ParentId, Title, Kind, RoutePath, Icon, SortOrder, AccessRight.
--   5 = record the sign-in (Five)    sets Seminary.UserAccount.LastSignInAt of @UserId and inserts a Seminary.AuditLog row (Action 7 Sign In, Page N'Sign In', RecordType 8
--                                     Seminary) for @UserId in @SeminaryId. Returns RowsAffected (the audit row: 1, or 0 when the seminary is unknown).
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: UX_UserAccount_Email, PK_UserAccount, IX_Staff_User, IX_Seminarian_User, UX_SeminaryModuleRight_StaffFeature, PK_Seminary. No list is paged: a person has a
-- handful of memberships and the menu has 19 rows.

-- ===== the menu (ids of the prototype; a new menu takes the next id) =====
MERGE Seminary.ModuleFeature AS t
USING (VALUES (1,  CAST(NULL AS int), N'Dashboard',        CAST(1 AS tinyint), N'/',                 N'LayoutDashboard', 1,  CAST(1 AS tinyint), CAST(0 AS bit)),
              (2,  NULL,              N'Admissions',       1,                  N'/admissions',       N'UserPlus',        2,  1,                  0),
              (3,  NULL,              N'Seminarians',      1,                  N'/seminarians',      N'UsersRound',      3,  1,                  0),
              (4,  NULL,              N'Formation',        1,                  N'/formation',        N'ListChecks',      4,  1,                  0),
              (5,  NULL,              N'Evaluations',      1,                  N'/evaluations',      N'ClipboardCheck',  5,  1,                  0),
              (6,  NULL,              N'Academics',        1,                  N'/academics',        N'GraduationCap',   6,  1,                  0),
              (7,  NULL,              N'Internships',      1,                  N'/internships',      N'Briefcase',       7,  1,                  0),
              (8,  NULL,              N'Milestones',       1,                  N'/milestones',       N'BookMarked',      8,  1,                  0),
              (9,  NULL,              N'Reports',          1,                  N'/reports',          N'FileText',        9,  1,                  0),
              (10, NULL,              N'Administration',   1,                  NULL,                 N'Settings',        50, 1,                  1),
              (11, 10,                N'Seminary Profile', 2,                  N'/seminary-profile', NULL,               51, 1,                  1),
              (12, 10,                N'Staff And Rights', 2,                  N'/staff-rights',     NULL,               52, 1,                  1),
              (13, 10,                N'Settings',         2,                  N'/settings',         NULL,               53, 1,                  1),
              (14, 10,                N'Audit Log',        2,                  N'/audit-log',        NULL,               54, 1,                  1),
              (20, NULL,              N'My Home',          1,                  N'/my-home',          N'House',           1,  2,                  0),
              (21, NULL,              N'My Formation',     1,                  N'/my-formation',     N'ListChecks',      2,  2,                  0),
              (22, NULL,              N'My Evaluations',   1,                  N'/my-evaluations',   N'ClipboardCheck',  3,  2,                  0),
              (23, NULL,              N'My Academics',     1,                  N'/my-academics',     N'GraduationCap',   4,  2,                  0))
       AS s (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, Audience, RequiresAdministration)
    ON t.Id = s.Id
WHEN MATCHED AND (ISNULL(t.ParentId, 0) <> ISNULL(s.ParentId, 0) OR t.Title <> s.Title OR t.Kind <> s.Kind OR ISNULL(t.RoutePath, N'') <> ISNULL(s.RoutePath, N'')
                  OR ISNULL(t.Icon, N'') <> ISNULL(s.Icon, N'') OR t.SortOrder <> s.SortOrder OR t.Audience <> s.Audience OR t.RequiresAdministration <> s.RequiresAdministration) THEN
    UPDATE SET ParentId = s.ParentId, Title = s.Title, Kind = s.Kind, RoutePath = s.RoutePath, Icon = s.Icon, SortOrder = s.SortOrder, Audience = s.Audience,
               RequiresAdministration = s.RequiresAdministration
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, Audience, RequiresAdministration)
    VALUES (s.Id, s.ParentId, s.Title, s.Kind, s.RoutePath, s.Icon, s.SortOrder, s.Audience, s.RequiresAdministration);
GO

CREATE OR ALTER PROCEDURE Seminary.usp_Authentication_Manage
    @ActionId   int,
    @UserId     int           = NULL,
    @Email      nvarchar(255) = NULL,
    @Password   nvarchar(40)  = NULL,
    @SeminaryId int           = NULL,
    @FeatureId  int           = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40) = @Password;
    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);

    IF @ActionId = 1        -- get the account
    BEGIN
        DECLARE @Id int;
        IF @UserId IS NOT NULL
            SELECT @Id = u.Id FROM Seminary.UserAccount AS u WHERE u.Id = @UserId AND u.IsDeleted = 0;
        ELSE
            SELECT @Id = u.Id FROM Seminary.UserAccount AS u WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.PasswordEncrypted IS NOT NULL;

        SELECT u.Id AS UserId, u.FirstName, ISNULL(u.LastName, N'') AS LastName, u.Email,
               CAST(CASE WHEN @GivenPassword IS NOT NULL AND u.PasswordEncrypted IS NOT NULL AND dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) = 1 THEN 1 ELSE 0 END AS bit) AS PasswordMatches,
               u.IsActive, u.IsLocked,
               (SELECT COUNT(*) FROM Seminary.Staff AS s JOIN Seminary.Seminary AS sy ON sy.Id = s.SeminaryId
                WHERE s.UserId = u.Id AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today) AND sy.IsActive = 1 AND sy.IsDeleted = 0)
             + (SELECT COUNT(*) FROM Seminary.Seminarian AS m JOIN Seminary.Seminary AS sy ON sy.Id = m.SeminaryId
                WHERE m.UserId = u.Id AND m.IsDeleted = 0 AND m.Status IN (1, 2, 5) AND sy.IsActive = 1 AND sy.IsDeleted = 0) AS MembershipCount
        FROM Seminary.UserAccount AS u
        WHERE u.Id = @Id;
    END
    ELSE IF @ActionId = 2   -- list the memberships
    BEGIN
        ;WITH Membership AS
        (
            SELECT s.SeminaryId, CAST(1 AS tinyint) AS PortalRole, s.Id AS StaffId, CAST(NULL AS int) AS SeminarianId
            FROM Seminary.Staff AS s
            WHERE s.UserId = @UserId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today)
            UNION ALL
            SELECT m.SeminaryId, CAST(2 AS tinyint), NULL, m.Id
            FROM Seminary.Seminarian AS m
            WHERE m.UserId = @UserId AND m.IsDeleted = 0 AND m.Status IN (1, 2, 5)
              AND NOT EXISTS (SELECT 1 FROM Seminary.Staff AS s2 WHERE s2.UserId = @UserId AND s2.SeminaryId = m.SeminaryId AND s2.IsDeleted = 0 AND s2.IsActive = 1
                              AND s2.StartDate <= @Today AND (s2.EndDate IS NULL OR s2.EndDate >= @Today))
        )
        SELECT sy.Id AS SeminaryId, sy.Name AS SeminaryName, sy.SeminaryType, sy.City, ISNULL(st.Name, N'') AS StateName,
               ISNULL(CASE WHEN sy.OwnerType = 1 THEN d.Name ELSE c.Name END, N'') AS OwnerName, mb.PortalRole, mb.StaffId, mb.SeminarianId
        FROM Membership AS mb
        JOIN Seminary.Seminary AS sy ON sy.Id = mb.SeminaryId AND sy.IsActive = 1 AND sy.IsDeleted = 0
        LEFT JOIN dbo.State AS st ON st.Id = sy.StateId
        LEFT JOIN dbo.Diocese AS d ON d.Id = sy.OwnerDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = sy.OwnerCongregationId
        WHERE EXISTS (SELECT 1 FROM Seminary.UserAccount AS u WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0)
        ORDER BY sy.Name, sy.Id;
    END
    ELSE IF @ActionId IN (3, 4)   -- the access of one membership: one feature (3) or the whole menu (4)
    BEGIN
        DECLARE @StaffId int, @SeminarianId int, @IsAdmin bit, @IsFormator bit, @IsFaculty bit, @IsAdministrator bit, @HasAdministration bit, @HasFormationDecisions bit,
                @HasConfidential bit, @SeminaryName nvarchar(200);

        SELECT @SeminaryName = sy.Name
        FROM Seminary.Seminary AS sy
        WHERE sy.Id = @SeminaryId AND sy.IsActive = 1 AND sy.IsDeleted = 0
          AND EXISTS (SELECT 1 FROM Seminary.UserAccount AS u WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0);

        IF @SeminaryName IS NOT NULL
        BEGIN
            SELECT @StaffId = s.Id, @IsAdmin = s.IsAdmin, @IsFormator = s.IsFormator, @IsFaculty = s.IsFaculty, @IsAdministrator = s.IsAdministrator,
                   @HasAdministration = s.HasAdministration, @HasFormationDecisions = s.HasFormationDecisions, @HasConfidential = s.HasConfidentialDocuments
            FROM Seminary.Staff AS s
            WHERE s.UserId = @UserId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today);

            IF @StaffId IS NULL
                SELECT @SeminarianId = m.Id FROM Seminary.Seminarian AS m WHERE m.UserId = @UserId AND m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status IN (1, 2, 5);
        END

        IF @ActionId = 3
        BEGIN
            SELECT @SeminaryId AS SeminaryId, @SeminaryName AS SeminaryName, CAST(CASE WHEN @StaffId IS NOT NULL THEN 1 ELSE 2 END AS tinyint) AS PortalRole, @StaffId AS StaffId,
                   @SeminarianId AS SeminarianId, ISNULL(@IsAdmin, 0) AS IsAdmin, ISNULL(@IsFormator, 0) AS IsFormator, ISNULL(@IsFaculty, 0) AS IsFaculty,
                   ISNULL(@IsAdministrator, 0) AS IsAdministrator, ISNULL(@HasAdministration, 0) AS HasAdministration, ISNULL(@HasFormationDecisions, 0) AS HasFormationDecisions,
                   ISNULL(@HasConfidential, 0) AS HasConfidentialDocuments,
                   CAST(ISNULL((SELECT CASE
                                           WHEN @StaffId IS NULL THEN CASE WHEN f.Audience = 2 THEN 1 ELSE 0 END
                                           WHEN f.Audience = 2 THEN 0
                                           WHEN f.RequiresAdministration = 1 THEN CASE WHEN @IsAdmin = 1 AND @HasAdministration = 1 THEN 1 ELSE 0 END
                                           WHEN @IsAdministrator = 1 THEN 1
                                           ELSE ISNULL((SELECT r.AccessRight FROM Seminary.ModuleRight AS r WHERE r.StaffId = @StaffId AND r.FeatureId = f.Id), 0)
                                       END
                                FROM Seminary.ModuleFeature AS f WHERE f.Id = @FeatureId), 0) AS tinyint) AS AccessRight
            WHERE @StaffId IS NOT NULL OR @SeminarianId IS NOT NULL;
        END
        ELSE
        BEGIN
            SELECT x.FeatureId, x.ParentId, x.Title, x.Kind, x.RoutePath, x.Icon, x.SortOrder, x.AccessRight
            FROM
            (
                SELECT f.Id AS FeatureId, f.ParentId, f.Title, f.Kind, f.RoutePath, f.Icon, f.SortOrder,
                       CAST(CASE
                                WHEN @StaffId IS NULL THEN CASE WHEN f.Audience = 2 THEN 1 ELSE 0 END
                                WHEN f.Audience = 2 THEN 0
                                WHEN f.RequiresAdministration = 1 THEN CASE WHEN @IsAdmin = 1 AND @HasAdministration = 1 THEN 1 ELSE 0 END
                                WHEN @IsAdministrator = 1 THEN 1
                                ELSE ISNULL(r.AccessRight, 0)
                            END AS tinyint) AS AccessRight
                FROM Seminary.ModuleFeature AS f
                LEFT JOIN Seminary.ModuleRight AS r ON r.StaffId = @StaffId AND r.FeatureId = f.Id
                WHERE f.IsActive = 1 AND (@StaffId IS NOT NULL OR @SeminarianId IS NOT NULL)
            ) AS x
            WHERE x.AccessRight > 0
            ORDER BY x.SortOrder, x.FeatureId;
        END
    END
    ELSE IF @ActionId = 5   -- record the sign-in
    BEGIN
        UPDATE Seminary.UserAccount SET LastSignInAt = SYSUTCDATETIME() WHERE Id = @UserId AND IsDeleted = 0;

        INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action)
        SELECT @SeminaryId, @UserId, N'Sign In', 8, @SeminaryId, 7
        WHERE EXISTS (SELECT 1 FROM Seminary.Seminary AS sy WHERE sy.Id = @SeminaryId);
        SELECT @@ROWCOUNT AS RowsAffected;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
