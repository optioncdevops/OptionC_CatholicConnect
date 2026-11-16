-- Sign-in, access check and password change of the Event portal on the legacy Event/Donor database optionccom_ed (owner decision
-- 2026-11-16: the Event service uses optionccom_ed). Run ONLY against optionccom_ed: it replaces, for that database, the procedures of
-- 079_Event_Authentication.sql, which need the new dbo.UserDetails / dbo.Parish / dbo.Role tables that optionccom_ed does not have.
-- Never run 077, 078 or 079 against optionccom_ed, and never run this script against optionccom_parish or a database built from 001 to 103.
-- The procedure names, parameters and result columns are the same as in 079, so the Event API is unchanged; the tenant slot ParishId of the
-- API (token claim, UserContextData.ParishId, @ParishId) carries the legacy organisation id (dbo.Organizations.OrganizationId), DioceseId is 0.
-- The password is encrypted and compared in SQL Server (dbo.usp_Password_Encrypt, dbo.fn_PasswordMatches, already in optionccom_ed); no
-- procedure returns it, encrypted or not. Every password parameter is copied into a local variable before any query uses it.
--
-- Legacy re-specified (read with OBJECT_DEFINITION in optionccom_ed): dbo.UserAuthentication, EMS.GetEMSRoleAndAccess, the view
-- dbo.UserOrganizationsAndAccess, dbo.UserPasswordUpdation. Not carried over: the universal default password, the decrypted password in the
-- sign-in answer, the different answers for an unknown e-mail and a wrong password, the licence switch-off written at sign-in, the chat purge.
--
-- Rules (legacy kept):
--   Memberships  the home organisation (dbo.UserDetails.OrgId, IsEMSAccess, EMSRoleId) plus every dbo.Ref_EventManagerDetails row of the user
--                (OrgId, IsEMSAccess, EMSRoleId). A deleted account has none.
--   Organiser    a membership with IsEMSAccess = 1 and EMSRoleId = 2 (EMS.GetEMSRoleAndAccess grants EMS only for role 2). An account with no
--                organiser membership cannot use the portal: no row, so the API answers "Invalid Email Or Password.".
--   Licence      an organiser membership is active when dbo.Organizations.IsEMSAccess = 1, DMSStartDate is NULL or on or before today and
--                DMSEndDate is on or after today (server date; the legacy sign-in switched expired organisations off, so an expired licence
--                never gave access). With organiser memberships but none active, IsActive = 0 ("Your Account Is Disabled. ...").
--   Organisation the home organisation when its organiser membership is active, otherwise the lowest active organisation id. Choosing among
--                several organisations is not built yet.
--   Role         one role, 2 Event Manager (the legacy EMS role 2). IsLocked is always 0 (the legacy has no lock).
--   Menu         every active page of Event.ModuleFeature with Read/Write (1), plus the section headers: the legacy EMS had no per-page rights.
--   Rights       1 Read/Write for an active organiser on an active page of Event.ModuleFeature, otherwise 0. Event.ModuleRight is not created
--                here; it comes with the first per-role right.
--
-- Objects:
--   Event.ModuleFeature                        the menu, created when missing and seeded as in 078 (no foreign key to dbo.Parish / dbo.Role).
--   Event.fn_UserMembership(@UserId, @Today)    inline table function: the organiser memberships with IsActive and OrganizationName.
--   Event.usp_Authentication_GetUser(@Email, @UserId, @RoleId, @Password)   three result sets as in 079.
--   Event.usp_ModuleRight_GetAccess(@ParishId, @UserId, @RoleId, @FeatureId)   AccessRight 1 or 0; @ParishId is the organisation id.
--   Event.usp_Authentication_ChangePassword(@UserId, @CurrentPassword, @NewPassword, @UpdatedBy)   RowsAffected 1 or 0.
-- Indexes relied on: IX_UserDetails_Email (e-mail look-up), the primary keys of dbo.UserDetails and dbo.Organizations,
-- IX_Ref_EventManagerDetails_UserId (created here). No paged list: the menu is at most the 33 feature rows.
-- Plan check (2026-11-16, optionccom_ed: 563 accounts, 44 event-manager rows): the e-mail look-up is a seek on IX_UserDetails_Email
-- (the varchar column is compared with a varchar local, so no implicit conversion); the memberships are seeks on the user's primary key and
-- IX_Ref_EventManagerDetails_UserId.
-- Depends on: dbo.usp_Password_Encrypt and dbo.fn_PasswordMatches (Donor script 001 in optionccom_ed). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ref_EventManagerDetails_UserId' AND object_id = OBJECT_ID(N'dbo.Ref_EventManagerDetails'))
    CREATE INDEX IX_Ref_EventManagerDetails_UserId ON dbo.Ref_EventManagerDetails (UserId) INCLUDE (OrgId, IsEMSAccess, EMSRoleId);
GO

IF OBJECT_ID(N'Event.ModuleFeature', N'U') IS NULL
BEGIN
    CREATE TABLE Event.ModuleFeature
    (
        Id        int           NOT NULL,
        ParentId  int           NULL,
        Title     nvarchar(100) NOT NULL,
        Kind      tinyint       NOT NULL,
        RoutePath nvarchar(100) NULL,
        Icon      nvarchar(50)  NULL,
        SortOrder int           NOT NULL,
        IsActive  bit           NOT NULL CONSTRAINT DF_EventModuleFeature_IsActive DEFAULT (1),
        CONSTRAINT PK_EventModuleFeature PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_EventModuleFeature_EventModuleFeature FOREIGN KEY (ParentId) REFERENCES Event.ModuleFeature (Id),
        CONSTRAINT CK_EventModuleFeature_Kind CHECK (Kind IN (0, 1))
    );
    CREATE INDEX IX_EventModuleFeature_ParentId ON Event.ModuleFeature (ParentId);
END
GO

-- The same seed as 078 (6 section headers, 27 pages with the EventFeature ids of the API).
DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NULL, SortOrder int NOT NULL, IsActive bit NOT NULL);
INSERT INTO @Feature (Id, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES
    (31, N'Dashboard',          0, NULL,                     NULL,               1,  1),
    (1,  N'Home',               1, N'/',                     N'LayoutDashboard', 2,  1),
    (2,  N'Events Calendar',    1, N'/events-calendar',      N'CalendarDays',    3,  1),
    (32, N'Events',             0, NULL,                     NULL,               4,  1),
    (3,  N'Events',             1, N'/events',               N'CalendarCheck',   5,  1),
    (4,  N'Event Settings',     1, N'/event-settings',       N'Settings',        6,  1),
    (5,  N'Registration Form',  1, N'/registration-form',    N'ClipboardList',   7,  1),
    (6,  N'Tickets',            1, N'/tickets',              N'Ticket',          8,  1),
    (7,  N'Discounts',          1, N'/discounts',            N'Percent',         9,  1),
    (8,  N'Speakers',           1, N'/speakers',             N'Mic',             10, 1),
    (9,  N'Sponsors',           1, N'/sponsors',             N'Handshake',       11, 1),
    (10, N'Photo Gallery',      1, N'/photo-gallery',        N'Image',           12, 1),
    (33, N'Event Operations',   0, NULL,                     NULL,               13, 1),
    (11, N'Checklist',          1, N'/checklist',            N'ListChecks',      14, 1),
    (12, N'Budgets',            1, N'/budgets',              N'Wallet',          15, 1),
    (13, N'Donations',          1, N'/donations',            N'HeartHandshake',  16, 1),
    (14, N'In-Kind Gifts',      1, N'/in-kind-gifts',        N'Gift',            17, 1),
    (15, N'Contact Directory',  1, N'/contact-directory',    N'BookUser',        18, 1),
    (34, N'Data Acquisition',   0, NULL,                     NULL,               19, 1),
    (16, N'Locations',          1, N'/locations',            N'MapPin',          20, 1),
    (17, N'Categories',         1, N'/categories',           N'Tags',            21, 1),
    (18, N'Event Types',        1, N'/event-types',          N'Tag',             22, 1),
    (19, N'Task Categories',    1, N'/task-categories',      N'ListTodo',        23, 1),
    (20, N'Statuses',           1, N'/statuses',             N'Activity',        24, 1),
    (21, N'Offer Types',        1, N'/offer-types',          N'BadgePercent',    25, 1),
    (22, N'Payment Types',      1, N'/payment-types',        N'CreditCard',      26, 1),
    (23, N'Ticket Types',       1, N'/ticket-types',         N'TicketCheck',     27, 1),
    (24, N'Countries',          1, N'/countries',            N'Globe',           28, 1),
    (25, N'States',             1, N'/states',               N'Map',             29, 1),
    (35, N'Settings',           0, NULL,                     NULL,               30, 1),
    (26, N'Organization Profile', 1, N'/organization-profile', N'Building2',     31, 1),
    (36, N'Reports',            0, NULL,                     NULL,               32, 1),
    (27, N'Event Evaluations',  1, N'/event-evaluations',    N'ClipboardCheck',  33, 1);

MERGE Event.ModuleFeature AS target
USING (SELECT Id, Title, Kind, RoutePath, Icon, SortOrder, IsActive FROM @Feature) AS source
ON target.Id = source.Id
WHEN MATCHED THEN
    UPDATE SET Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, NULL, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);
GO

-- Event.fn_UserMembership: the organiser memberships (IsEMSAccess = 1, EMSRoleId = 2) of one account that is not deleted, with the licence
-- state of the organisation on @Today.
CREATE OR ALTER FUNCTION Event.fn_UserMembership (@UserId int, @Today date)
RETURNS TABLE
AS
RETURN
(
    SELECT m.OrgId, m.IsHome, ISNULL(o.OrganizationName, '') AS OrganizationName,
           CAST(CASE WHEN o.IsEMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today
                     THEN 1 ELSE 0 END AS bit) AS IsActive
    FROM
    (
        SELECT u.OrgId, CAST(1 AS bit) AS IsHome
        FROM dbo.UserDetails AS u
        WHERE u.UserId = @UserId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL) AND u.IsEMSAccess = 1 AND u.EMSRoleId = 2
        UNION ALL
        SELECT r.OrgId, CAST(0 AS bit)
        FROM dbo.Ref_EventManagerDetails AS r
        INNER JOIN dbo.UserDetails AS u ON u.UserId = r.UserId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
        WHERE r.UserId = @UserId AND r.IsEMSAccess = 1 AND r.EMSRoleId = 2
    ) AS m
    LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrgId
);
GO

-- Event.usp_Authentication_GetUser: one account with its held roles and its menu, in three result sets (one round trip), with the result
--   columns of 079. Look-up by @UserId when given (session, role switch, password change), otherwise by @Email (sign-in; with two accounts
--   on one e-mail the one whose password matches, then the lowest UserId). Only an account with an organiser membership is found.
--   @RoleId is accepted for the shape of 079; the only role is 2.
--   Result 1: UserId, DioceseId (0), DioceseName (''), ParishId (the organisation id), ParishName (the organisation name), Email, FirstName,
--             LastName, PasswordMatches, RoleId, RoleName, IsActive (an active organiser membership exists), IsLocked (0).
--   Result 2: the roles held (only while active). Result 3: the menu (only while active).
CREATE OR ALTER PROCEDURE Event.usp_Authentication_GetUser
    @Email    nvarchar(255) = NULL,
    @UserId   int           = NULL,
    @RoleId   int           = NULL,
    @Password nvarchar(40)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40), @EmailText varchar(255);
    SET @GivenPassword = @Password;
    SET @EmailText = CONVERT(varchar(255), @Email);

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Id int, @OrgId int, @IsActive bit, @ManagerRoleId int = 2;

    IF @UserId IS NOT NULL
        SELECT @Id = u.UserId
        FROM dbo.UserDetails AS u
        WHERE u.UserId = @UserId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND EXISTS (SELECT 1 FROM Event.fn_UserMembership(u.UserId, @Today));
    ELSE
        SELECT TOP (1) @Id = u.UserId
        FROM dbo.UserDetails AS u
        WHERE u.Email = @EmailText AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND EXISTS (SELECT 1 FROM Event.fn_UserMembership(u.UserId, @Today))
        ORDER BY dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) DESC, u.UserId;

    SELECT @OrgId = COALESCE(MIN(CASE WHEN m.IsHome = 1 THEN m.OrgId END), MIN(m.OrgId))
    FROM Event.fn_UserMembership(@Id, @Today) AS m
    WHERE m.IsActive = 1;

    SET @IsActive = CASE WHEN @OrgId IS NULL THEN 0 ELSE 1 END;

    SELECT u.UserId, 0 AS DioceseId, CAST(N'' AS nvarchar(250)) AS DioceseName, ISNULL(@OrgId, 0) AS ParishId,
           ISNULL(o.OrganizationName, '') AS ParishName, u.Email, u.FirstName, ISNULL(u.LastName, '') AS LastName,
           dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) AS PasswordMatches,
           @ManagerRoleId AS RoleId, CAST(N'Event Manager' AS nvarchar(50)) AS RoleName, @IsActive AS IsActive, CAST(0 AS bit) AS IsLocked
    FROM dbo.UserDetails AS u
    LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = @OrgId
    WHERE u.UserId = @Id;

    SELECT @ManagerRoleId AS RoleId, CAST(N'Event Manager' AS nvarchar(50)) AS RoleName
    WHERE @IsActive = 1;

    SELECT f.Id AS FeatureId, f.ParentId, f.Title, f.Kind, f.RoutePath, f.Icon, f.SortOrder, CAST(1 AS tinyint) AS AccessRight
    FROM Event.ModuleFeature AS f
    WHERE @IsActive = 1 AND f.IsActive = 1
    ORDER BY f.SortOrder, f.Id;
END
GO

-- Event.usp_ModuleRight_GetAccess: the access of the signed-in user to one feature: 1 Read/Write, 0 Deny. Called before every Event API
-- action by the access filter. The account is read fresh, not trusted from the token: it must still be an organiser with an active licence
-- in @ParishId (the organisation id), @RoleId must be 2, and the feature must be an active page.
CREATE OR ALTER PROCEDURE Event.usp_ModuleRight_GetAccess
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @FeatureId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @AccessRight tinyint;
    SET @AccessRight = 0;

    IF @RoleId = 2
       AND EXISTS (SELECT 1 FROM Event.fn_UserMembership(@UserId, @Today) AS m WHERE m.OrgId = @ParishId AND m.IsActive = 1)
       AND EXISTS (SELECT 1 FROM Event.ModuleFeature AS f WHERE f.Id = @FeatureId AND f.IsActive = 1 AND f.RoutePath IS NOT NULL)
        SET @AccessRight = 1;

    SELECT @AccessRight AS AccessRight;
END
GO

-- Event.usp_Authentication_ChangePassword: replaces the password of an organiser account that is not deleted, but only when
-- @CurrentPassword is exactly its present password (checked here). The new password is encrypted with dbo.usp_Password_Encrypt into
-- dbo.UserDetails.PasswordEncrypted (as Donor.usp_Authentication_ChangePassword); ModifiedDate is stamped (the legacy table has no
-- UpdatedBy column, so @UpdatedBy is accepted for the shape of 079 and not stored). Returns RowsAffected: 1 changed, 0 not changed.
CREATE OR ALTER PROCEDURE Event.usp_Authentication_ChangePassword
    @UserId          int,
    @CurrentPassword nvarchar(40),
    @NewPassword     nvarchar(40),
    @UpdatedBy       int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40), @PasswordEncrypted varbinary(512), @Today date = CAST(GETDATE() AS date);
    SET @GivenPassword = @CurrentPassword;
    EXEC dbo.usp_Password_Encrypt @Password = @NewPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

    UPDATE u
    SET PasswordEncrypted = @PasswordEncrypted, ModifiedDate = GETDATE()
    FROM dbo.UserDetails AS u
    WHERE u.UserId = @UserId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
      AND EXISTS (SELECT 1 FROM Event.fn_UserMembership(u.UserId, @Today))
      AND dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) = 1;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO
