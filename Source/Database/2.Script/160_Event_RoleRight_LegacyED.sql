-- Event: role rights (owner request 2026-11-24 "add the user right: which pages access need to put in the event page"). A page of the portal, Role Rights, where an organiser picks a
-- role and sets for every page of the portal None, Read Only or Read/Write. The rights are per organisation (the tenant slot ParishId of the API carries the legacy organisation id,
-- dbo.Organizations.OrganizationId, as in script 104) and are read fresh by the access check of every Event API action and by the session menu.
-- Run ONLY against optionccom_ed, after 104, 106, 109, 130, 139, 140, 145, 150 and 156 (it needs Event.ModuleFeature, the user page 41 and the sign-in procedures of 104), and again after
-- every run of 104 (104 re-creates the two sign-in procedures below without the rights). Run with sqlcmd -C -I -b -d optionccom_ed. Safe to run more than once. NOT APPLIED: written only.
--
-- What is different from the scratch design of 078 (Event.ModuleRight keyed to dbo.Parish and dbo.Role): optionccom_ed has neither dbo.Parish nor dbo.Role. The portal knows ONE role,
-- 2 "Event Manager" (the legacy EMS role 2: sign-in and the staff pages admit only IsEMSAccess = 1 and EMSRoleId = 2, scripts 104 and 130). So:
--   * Event.ModuleRight (new here, as 104 announced: "it comes with the first per-role right"): Id, ParishId (the organisation id, NULL = the default row of every organisation), RoleId
--     (no foreign key: there is no role table), FeatureId (foreign key to Event.ModuleFeature), AccessRight (0 None, 1 Read/Write, 2 Read Only). Unique index (ParishId, RoleId, FeatureId).
--   * The roles list is the one role 2 "Event Manager"; a further role is added to the VALUES of ActionId 1 when sign-in starts to admit it.
--   * Effective access (the rule of Event.usp_ModuleRight_GetAccess, Event.usp_Authentication_GetUser and Role Rights ActionId 2): the organisation row, else the default row (ParishId NULL),
--     else 1 Read/Write. The last step keeps what script 104 gave (every active page Read/Write for the organiser), so a page that nobody has configured behaves as before and a page added by
--     a later script needs no right rows. A page set to None is left out of the session menu and its API answers 403; Read Only answers 403 to POST, PUT and DELETE.
--
-- Objects:
--   Event.ModuleRight                           the table above, created when missing.
--   Event.ModuleFeature row 43 "Role Rights"    Kind 1, /role-rights, icon ShieldCheck, in the Settings section right after Users (41); the later rows move down by one, only the first time.
--   Event.ModuleRight default row               role 2 on page 43, Read/Write, ParishId NULL (the Event Manager can always open Role Rights; the service also refuses lowering one's own role).
--   Event.usp_ModuleRight_GetAccess             re-created: 0 / 1 / 2 by the effective-access rule; same parameters and result as 104.
--   Event.usp_Authentication_GetUser            re-created: the text of 104 with the menu (result set 3) carrying the effective AccessRight and leaving out pages set to None (headers stay).
--   Event.usp_RoleRight_Manage (@ActionId, @ParishId, @RoleId, @Rights)   one procedure for the Role Rights page:
--     1 = list the roles whose rights can be edited (DefaultNumber.One)     RoleId, RoleName.
--     2 = the effective rights of @RoleId in @ParishId (DefaultNumber.Two)  FeatureId, Title, GroupTitle, RoutePath, AccessRight: every active page with a route (headers excluded), in menu order;
--                                                                          GroupTitle is the parent section or the nearest section header before the page; no rows for a role that cannot be edited.
--     3 = save the rights of @RoleId in @ParishId (DefaultNumber.Three)     @Rights is a JSON array [{"FeatureId": 3, "AccessRight": 1}, ...]; one transaction, set-based (OPENJSON, UPDATE then INSERT);
--                                                                          Result = 1 done, -1 the role cannot be edited, -2 a page does not exist, is inactive, has no route or is a header.
--     any other value THROWs 50001.
-- The API refuses a request that lowers the Role Rights page of the signed-in user's own role before it reaches this procedure (RoleRightService).
-- Indexes: UX_ModuleRight_ParishId_RoleId_FeatureId serves the access check (an equality seek on all three columns) and the rights list; Event.ModuleFeature has at most 45 rows, so the list is a
-- scan of it with a seek per row. No paged list: at most 45 rows. Compatibility level 130 or later is needed for OPENJSON (raised by script 110).
GO
IF OBJECT_ID(N'Event.ModuleRight', N'U') IS NULL
BEGIN
    CREATE TABLE Event.ModuleRight
    (
        Id          int IDENTITY(1, 1) NOT NULL,
        ParishId    int     NULL,
        RoleId      int     NOT NULL,
        FeatureId   int     NOT NULL,
        AccessRight tinyint NOT NULL,
        CONSTRAINT PK_EventModuleRight PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_EventModuleRight_Organizations FOREIGN KEY (ParishId) REFERENCES dbo.Organizations (OrganizationId),
        CONSTRAINT FK_EventModuleRight_ModuleFeature FOREIGN KEY (FeatureId) REFERENCES Event.ModuleFeature (Id),
        CONSTRAINT CK_EventModuleRight_AccessRight CHECK (AccessRight IN (0, 1, 2))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ModuleRight_ParishId_RoleId_FeatureId' AND object_id = OBJECT_ID(N'Event.ModuleRight'))
    CREATE UNIQUE INDEX UX_ModuleRight_ParishId_RoleId_FeatureId ON Event.ModuleRight (ParishId, RoleId, FeatureId);
GO
-- The page: after Users (41) in the Settings section; the later rows move down by one, once.
IF NOT EXISTS (SELECT 1 FROM Event.ModuleFeature WHERE Id = 43)
BEGIN
    DECLARE @After int = (SELECT SortOrder FROM Event.ModuleFeature WHERE Id = 41);
    IF @After IS NULL THROW 50000, N'Script 160 needs the Users page (41) of script 130: run the earlier Event scripts first.', 1;
    UPDATE Event.ModuleFeature SET SortOrder = SortOrder + 1 WHERE SortOrder > @After;
    INSERT INTO Event.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
    VALUES (43, NULL, N'Role Rights', 1, N'/role-rights', N'ShieldCheck', @After + 1, 1);
END;
GO
-- The default row of the Event Manager role on the Role Rights page.
IF NOT EXISTS (SELECT 1 FROM Event.ModuleRight WHERE ParishId IS NULL AND RoleId = 2 AND FeatureId = 43)
    INSERT INTO Event.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (NULL, 2, 43, 1);
GO
-- Event.usp_ModuleRight_GetAccess: the access of the signed-in user to one feature: 0 Deny, 1 Read/Write, 2 Read Only. Called before every Event API action by the access filter. The
-- account is read fresh, not trusted from the token: it must still be an organiser with an active licence in @ParishId (the organisation id), @RoleId must be 2 and the feature must be an
-- active page. The right is the organisation row of Event.ModuleRight, else the default row, else 1.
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
    BEGIN
        SET @AccessRight = 1;
        SELECT TOP (1) @AccessRight = r.AccessRight
        FROM Event.ModuleRight AS r
        WHERE r.FeatureId = @FeatureId AND r.RoleId = @RoleId AND (r.ParishId = @ParishId OR r.ParishId IS NULL)
        ORDER BY CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END;
    END;

    SELECT @AccessRight AS AccessRight;
END
GO
-- Event.usp_Authentication_GetUser: the procedure of script 104 (one account with its held roles and its menu, three result sets, the result columns of 079) with one change in result set 3:
-- the AccessRight of a page is its effective right (organisation row, default row, else 1) and a page whose right is 0 is left out; the section headers are always sent.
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

    SELECT f.Id AS FeatureId, f.ParentId, f.Title, f.Kind, f.RoutePath, f.Icon, f.SortOrder, CAST(a.AccessRight AS tinyint) AS AccessRight
    FROM Event.ModuleFeature AS f
    CROSS APPLY
    (
        SELECT CASE WHEN f.Kind = 0 THEN 1
                    ELSE ISNULL((SELECT TOP (1) CAST(r.AccessRight AS int)
                                 FROM Event.ModuleRight AS r
                                 WHERE r.FeatureId = f.Id AND r.RoleId = @ManagerRoleId AND (r.ParishId = @OrgId OR r.ParishId IS NULL)
                                 ORDER BY CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END), 1) END AS AccessRight
    ) AS a
    WHERE @IsActive = 1 AND f.IsActive = 1 AND a.AccessRight <> 0
    ORDER BY f.SortOrder, f.Id;
END
GO
-- Event.usp_RoleRight_Manage: the Role Rights page (actions in the header of this script).
CREATE OR ALTER PROCEDURE Event.usp_RoleRight_Manage
    @ActionId int,
    @ParishId int,
    @RoleId   int           = NULL,
    @Rights   nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The roles whose rights can be edited: the one role of the portal (see the header of script 160).
    DECLARE @Roles TABLE (RoleId int NOT NULL PRIMARY KEY, RoleName nvarchar(50) NOT NULL);
    INSERT INTO @Roles (RoleId, RoleName) VALUES (2, N'Event Manager');

    IF @ActionId = 1
    BEGIN
        SELECT RoleId, RoleName FROM @Roles ORDER BY RoleName;
        RETURN;
    END;

    IF @ActionId = 2
    BEGIN
        SELECT f.Id AS FeatureId, f.Title,
               ISNULL(p.Title, ISNULL(h.Title, N'')) AS GroupTitle,
               f.RoutePath,
               CAST(a.AccessRight AS int) AS AccessRight
        FROM Event.ModuleFeature AS f
        LEFT JOIN Event.ModuleFeature AS p ON p.Id = f.ParentId
        OUTER APPLY (SELECT TOP (1) s.Title FROM Event.ModuleFeature AS s WHERE s.Kind = 0 AND s.SortOrder < f.SortOrder ORDER BY s.SortOrder DESC) AS h
        CROSS APPLY
        (
            SELECT ISNULL((SELECT TOP (1) r.AccessRight
                           FROM Event.ModuleRight AS r
                           WHERE r.FeatureId = f.Id AND r.RoleId = @RoleId AND (r.ParishId = @ParishId OR r.ParishId IS NULL)
                           ORDER BY CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END), 1) AS AccessRight
        ) AS a
        WHERE f.Kind <> 0 AND f.IsActive = 1 AND f.RoutePath IS NOT NULL
          AND EXISTS (SELECT 1 FROM @Roles AS ro WHERE ro.RoleId = @RoleId)
        ORDER BY f.SortOrder, f.Id;
        RETURN;
    END;

    IF @ActionId = 3
    BEGIN
        DECLARE @Result int = 1;
        DECLARE @Wanted TABLE (FeatureId int NOT NULL PRIMARY KEY, AccessRight tinyint NOT NULL);

        IF NOT EXISTS (SELECT 1 FROM @Roles AS ro WHERE ro.RoleId = @RoleId)
            SET @Result = -1;
        ELSE
        BEGIN
            INSERT INTO @Wanted (FeatureId, AccessRight)
            SELECT j.FeatureId, j.AccessRight
            FROM OPENJSON(ISNULL(@Rights, N'[]')) WITH (FeatureId int '$.FeatureId', AccessRight tinyint '$.AccessRight') AS j;

            IF EXISTS (SELECT 1 FROM @Wanted AS w WHERE NOT EXISTS (SELECT 1 FROM Event.ModuleFeature AS f WHERE f.Id = w.FeatureId AND f.Kind <> 0 AND f.IsActive = 1 AND f.RoutePath IS NOT NULL))
                SET @Result = -2;
            ELSE
            BEGIN TRY
                BEGIN TRANSACTION;

                UPDATE r
                SET AccessRight = w.AccessRight
                FROM Event.ModuleRight AS r
                INNER JOIN @Wanted AS w ON w.FeatureId = r.FeatureId
                WHERE r.ParishId = @ParishId AND r.RoleId = @RoleId AND r.AccessRight <> w.AccessRight;

                INSERT INTO Event.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
                SELECT @ParishId, @RoleId, w.FeatureId, w.AccessRight
                FROM @Wanted AS w
                WHERE NOT EXISTS (SELECT 1 FROM Event.ModuleRight AS r WHERE r.ParishId = @ParishId AND r.RoleId = @RoleId AND r.FeatureId = w.FeatureId);

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                THROW;
            END CATCH;
        END;

        SELECT @Result AS Result;
        RETURN;
    END;

    THROW 50001, N'Event.usp_RoleRight_Manage: unknown @ActionId.', 1;
END
GO
