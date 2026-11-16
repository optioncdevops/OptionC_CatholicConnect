-- Sign-in, access check, password change and public sign-up of the Donor app (Donor phase 0, PHASE.md 2.1). The password is encrypted and
-- compared in SQL Server (001); no procedure returns it, encrypted or not. Every password parameter is copied into a local variable before
-- any query uses it, so a cached plan never records a typed password as a sniffed value.
-- Legacy re-specified (read with OBJECT_DEFINITION in optionccom_catholicsoft): dbo.UserAuthentication, Donor.GetUserRoleAndAccess,
-- dbo.SelectAdminRoleInMultipleOrganization, the view dbo.UserOrganizationsAndAccess, dbo.UserPasswordUpdation (change), dbo.GetEVDAccessOrganizationList,
-- dbo.ValidateUserViaEmail, Donor.DonorRegister. Not carried over (security fixes of PHASE.md 1.1): the universal default password, the
-- decrypted password in the sign-in answer, the different answers for an unknown e-mail and a wrong password, the role taken from the
-- client at sign-up, the password change that succeeded with a wrong current password, the licence switch-off at sign-in, the chat purge.
--
-- Rules (legacy kept):
--   Memberships  the home organisation (dbo.UserDetails.OrgId, DMSRoleId, IsDMSAccess) plus every Donor.Ref_DonorDetails row of the user that is
--                not deleted (OrgId, DMSRoleId, IsDMSAccess); Volunteer and EMS rows are ignored. A deleted account has none.
--   Licence      an organisation is active when dbo.Organizations.IsDMSAccess = 1, DMSStartDate is NULL or on or before today, and DMSEndDate
--                is on or after today (server date). Read at sign-in and on every guarded call; the flags are never switched off here.
--   Deactivated  no membership with IsDMSAccess = 1 ("Your Account Has Been Deactivated, Please Contact Administrator.").
--   Roles held   1 SuperAdmin when a membership has role 1; 2 Admin when an active membership (flag on, licence active) has role 2; 3 Donor
--                when any active membership exists. The global role is the lowest held. Role names: 1 Super Admin, 2 Admin, 3 Donor (the
--                legacy had no lookup table).
--   Scope        SuperAdmin: organisation 0 (none). Admin: the chosen active organisation where the user is Admin; with exactly one it is
--                chosen automatically; with several and none chosen RequiresOrganization = 1 and the organisations are returned. Donor: the
--                home organisation when its membership is active, otherwise the lowest active organisation id.
--   Sign-in side effects (email path, right password, may sign in): LastLoginDate = now, JoinedDate = now when it is NULL.
--
-- Objects:
--   Donor.fn_UserMembership(@UserId, @Today)             inline table function: the memberships above with IsActive and OrganizationName.
--   Donor.usp_Authentication_GetUser(@Email, @Password, @UserId, @OrgId, @RoleId)
--       Look-up by @UserId when given (session, role switch, organisation choice), otherwise by @Email (sign-in; with two accounts on one
--       e-mail the one whose password matches, then the lowest UserId). @RoleId and @OrgId are used only when the user holds them.
--       Result 1: the account (no row when not found): UserId, Email, FirstName, LastName, RoleId, RoleName, OrganizationId,
--                 OrganizationName, PasswordMatches, IsDeactivated, CanSignIn, RequiresOrganization.
--       Result 2: the roles held (RoleId, RoleName). Result 3: the organisations to choose from (only when RequiresOrganization = 1).
--       Result 4: the menu of the active role from Donor.Menu_List (FeatureId, ParentId, Title, Kind 0 group / 1 page, RoutePath, Icon,
--                 SortOrder, AccessRight 2), empty while an organisation must be chosen.
--   Donor.usp_Authentication_GetAccess(@UserId, @OrgId, @RoleId)  HasAccess 1 when the account is not deleted or deactivated and holds the
--       role in that organisation with an active licence (SuperAdmin: holds role 1, no organisation); otherwise 0. Called on every guarded call.
--   Donor.usp_Authentication_ChangePassword(@UserId, @CurrentPassword, @NewPassword)  RowsAffected 1 when the current password matched and
--       the new one was stored (dbo.usp_Password_Encrypt, ModifiedDate = now), otherwise 0.
--   Donor.usp_Registration_Manage, @ActionId in ascending order with no gaps:
--       1 = organisations open for sign-up (DefaultNumber.One): OrganizationId, OrganizationName of every organisation with an active licence,
--           by name. A bounded option list (99 organisations today), returned whole (rule 0.28 item 2).
--       2 = check an e-mail (DefaultNumber.Two): Status 'New' (no account), 'AlreadyMember' (a membership in @OrgId with IsDMSAccess = 1)
--           or 'Existing' (any other account, a deleted one included).
--       3 = sign up (DefaultNumber.Three): one row, Outcome: 1 a new account was created (dbo.UserDetails: OrgId = @OrgId, DMSRoleId = 3,
--           IsDMSAccess = 1, IsPublicUserSignUp = 1, the typed password encrypted), 2 an existing account joined @OrgId (a Donor.Ref_DonorDetails
--           row with role 3, as the legacy ValidateUserViaEmail status 4), 3 already a member, 4 the existing account's password is wrong,
--           5 the organisation is not open for sign-up, 6 the account is deleted (never reactivated), 7 the membership in @OrgId was removed
--           or denied (a row with IsDMSAccess = 0 or deleted). The role is always 3 and never comes from the client. One transaction; the
--           e-mail is read with UPDLOCK, HOLDLOCK so two sign-ups of one e-mail cannot both create an account.
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: IX_UserDetails_Email (002), the primary key of dbo.UserDetails and dbo.Organizations, IX_Ref_DonorDetails_DonorId (004),
-- UX_Menu_List_RoleId_Menu_Id (003). No paged list: the menu is at most 22 rows, the organisation list is bounded.
-- Plan check: the e-mail look-up is an index seek on IX_UserDetails_Email; the memberships are a seek on the user's primary key and on
-- IX_Ref_DonorDetails_DonorId; checked with SET STATISTICS IO (Donor phase 0).
-- Depends on: 001 to 004. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

CREATE OR ALTER FUNCTION Donor.fn_UserMembership (@UserId int, @Today date)
RETURNS TABLE
AS
RETURN
(
    SELECT m.OrgId, m.RoleId, m.IsHome, m.IsDMSAccess, ISNULL(o.OrganizationName, '') AS OrganizationName,
           CAST(CASE WHEN m.IsDMSAccess = 1 AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today
                     THEN 1 ELSE 0 END AS bit) AS IsActive
    FROM
    (
        SELECT u.OrgId, ISNULL(u.DMSRoleId, 0) AS RoleId, CAST(1 AS bit) AS IsHome, CAST(ISNULL(u.IsDMSAccess, 0) AS bit) AS IsDMSAccess
        FROM dbo.UserDetails AS u
        WHERE u.UserId = @UserId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
        UNION ALL
        SELECT r.OrgId, ISNULL(r.DMSRoleId, 0), CAST(0 AS bit), CAST(ISNULL(r.IsDMSAccess, 0) AS bit)
        FROM Donor.Ref_DonorDetails AS r
        INNER JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
        WHERE r.DonorId = @UserId AND (r.IsDeleted = 0 OR r.IsDeleted IS NULL)
    ) AS m
    LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrgId
);
GO

CREATE OR ALTER PROCEDURE Donor.usp_Authentication_GetUser
    @Email    varchar(50)  = NULL,
    @Password nvarchar(50) = NULL,
    @UserId   int          = NULL,
    @OrgId    int          = NULL,
    @RoleId   int          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(50);
    SET @GivenPassword = @Password;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Id int, @PasswordMatches bit, @IsDeactivated bit, @ActiveRoleId int, @ActiveOrgId int, @AdminOrgCount int, @RequiresOrganization bit;
    DECLARE @Membership TABLE (OrgId int NOT NULL, RoleId int NOT NULL, IsHome bit NOT NULL, IsDMSAccess bit NOT NULL, IsActive bit NOT NULL, OrganizationName varchar(250) NOT NULL);
    DECLARE @Role TABLE (RoleId int NOT NULL PRIMARY KEY);
    DECLARE @RoleName TABLE (RoleId int NOT NULL PRIMARY KEY, RoleName varchar(20) NOT NULL);

    INSERT INTO @RoleName (RoleId, RoleName) VALUES (1, 'Super Admin'), (2, 'Admin'), (3, 'Donor');
    SET @ActiveOrgId = 0;
    SET @RequiresOrganization = 0;

    IF @UserId IS NOT NULL
        SELECT @Id = u.UserId, @PasswordMatches = CAST(0 AS bit)
        FROM dbo.UserDetails AS u
        WHERE u.UserId = @UserId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL);
    ELSE
        SELECT TOP (1) @Id = u.UserId, @PasswordMatches = dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword)
        FROM dbo.UserDetails AS u
        WHERE u.Email = @Email AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
        ORDER BY dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) DESC, u.UserId;

    INSERT INTO @Membership (OrgId, RoleId, IsHome, IsDMSAccess, IsActive, OrganizationName)
    SELECT m.OrgId, m.RoleId, m.IsHome, m.IsDMSAccess, m.IsActive, m.OrganizationName
    FROM Donor.fn_UserMembership(@Id, @Today) AS m;

    SET @IsDeactivated = CASE WHEN EXISTS (SELECT 1 FROM @Membership WHERE IsDMSAccess = 1) THEN 0 ELSE 1 END;

    IF @Id IS NOT NULL AND @IsDeactivated = 0
        INSERT INTO @Role (RoleId)
        SELECT 1 WHERE EXISTS (SELECT 1 FROM @Membership WHERE RoleId = 1)
        UNION ALL
        SELECT 2 WHERE EXISTS (SELECT 1 FROM @Membership WHERE RoleId = 2 AND IsActive = 1)
        UNION ALL
        SELECT 3 WHERE EXISTS (SELECT 1 FROM @Membership WHERE IsActive = 1);

    SET @ActiveRoleId = CASE WHEN EXISTS (SELECT 1 FROM @Role WHERE RoleId = @RoleId) THEN @RoleId ELSE (SELECT MIN(RoleId) FROM @Role) END;

    IF @ActiveRoleId = 2
    BEGIN
        SELECT @AdminOrgCount = COUNT(DISTINCT OrgId) FROM @Membership WHERE RoleId = 2 AND IsActive = 1;

        IF EXISTS (SELECT 1 FROM @Membership WHERE RoleId = 2 AND IsActive = 1 AND OrgId = @OrgId)
            SET @ActiveOrgId = @OrgId;
        ELSE IF @AdminOrgCount = 1
            SELECT @ActiveOrgId = MIN(OrgId) FROM @Membership WHERE RoleId = 2 AND IsActive = 1;
        ELSE
            SET @RequiresOrganization = 1;
    END
    ELSE IF @ActiveRoleId = 3
    BEGIN
        SELECT @ActiveOrgId = MIN(OrgId) FROM @Membership WHERE IsHome = 1 AND IsActive = 1;

        IF @ActiveOrgId IS NULL
            SELECT @ActiveOrgId = MIN(OrgId) FROM @Membership WHERE IsActive = 1;
    END;

    IF @UserId IS NULL AND @PasswordMatches = 1 AND @ActiveRoleId IS NOT NULL
        UPDATE dbo.UserDetails
        SET LastLoginDate = GETDATE(), JoinedDate = ISNULL(JoinedDate, GETDATE())
        WHERE UserId = @Id;

    SELECT u.UserId, u.Email, u.FirstName, ISNULL(u.LastName, '') AS LastName,
           ISNULL(@ActiveRoleId, 0) AS RoleId, ISNULL(n.RoleName, '') AS RoleName,
           ISNULL(@ActiveOrgId, 0) AS OrganizationId,
           ISNULL((SELECT TOP (1) m.OrganizationName FROM @Membership AS m WHERE m.OrgId = @ActiveOrgId), '') AS OrganizationName,
           @PasswordMatches AS PasswordMatches, @IsDeactivated AS IsDeactivated,
           CAST(CASE WHEN @ActiveRoleId IS NULL THEN 0 ELSE 1 END AS bit) AS CanSignIn, @RequiresOrganization AS RequiresOrganization
    FROM dbo.UserDetails AS u
    LEFT JOIN @RoleName AS n ON n.RoleId = @ActiveRoleId
    WHERE u.UserId = @Id;

    SELECT r.RoleId, n.RoleName
    FROM @Role AS r
    INNER JOIN @RoleName AS n ON n.RoleId = r.RoleId
    ORDER BY r.RoleId;

    SELECT m.OrgId AS OrganizationId, m.OrganizationName
    FROM @Membership AS m
    WHERE @RequiresOrganization = 1 AND m.RoleId = 2 AND m.IsActive = 1
    GROUP BY m.OrgId, m.OrganizationName
    ORDER BY m.OrganizationName, m.OrgId;

    SELECT ml.Menu_Id AS FeatureId, NULLIF(ml.M_P_Id, 0) AS ParentId, ml.Menu_Name AS Title,
           CAST(CASE WHEN ml.Routing = '' THEN 0 ELSE 1 END AS tinyint) AS Kind, NULLIF(ml.Routing, '') AS RoutePath, ml.Icons AS Icon,
           ml.Menu_Id AS SortOrder, CAST(2 AS tinyint) AS AccessRight
    FROM Donor.Menu_List AS ml
    WHERE @ActiveRoleId IS NOT NULL AND @RequiresOrganization = 0
      AND ml.RoleId = @ActiveRoleId AND ml.IsDeleted = 0 AND ml.Live_Flag = 1
    ORDER BY ml.Menu_Id;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Authentication_GetAccess
    @UserId int,
    @OrgId  int,
    @RoleId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Membership TABLE (OrgId int NOT NULL, RoleId int NOT NULL, IsDMSAccess bit NOT NULL, IsActive bit NOT NULL);

    INSERT INTO @Membership (OrgId, RoleId, IsDMSAccess, IsActive)
    SELECT m.OrgId, m.RoleId, m.IsDMSAccess, m.IsActive
    FROM Donor.fn_UserMembership(@UserId, @Today) AS m;

    SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM @Membership WHERE IsDMSAccess = 1)
                      AND ((@RoleId = 1 AND EXISTS (SELECT 1 FROM @Membership WHERE RoleId = 1))
                           OR (@RoleId = 2 AND EXISTS (SELECT 1 FROM @Membership WHERE RoleId = 2 AND IsActive = 1 AND OrgId = @OrgId))
                           OR (@RoleId = 3 AND EXISTS (SELECT 1 FROM @Membership WHERE IsActive = 1 AND OrgId = @OrgId)))
                     THEN 1 ELSE 0 END AS bit) AS HasAccess;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Authentication_ChangePassword
    @UserId          int,
    @CurrentPassword nvarchar(50),
    @NewPassword     nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(50), @PasswordEncrypted varbinary(512);
    SET @GivenPassword = @CurrentPassword;
    EXEC dbo.usp_Password_Encrypt @Password = @NewPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

    UPDATE dbo.UserDetails
    SET PasswordEncrypted = @PasswordEncrypted, ModifiedDate = GETDATE()
    WHERE UserId = @UserId AND (IsDeleted = 0 OR IsDeleted IS NULL)
      AND dbo.fn_PasswordMatches(PasswordEncrypted, @GivenPassword) = 1;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Registration_Manage
    @ActionId  int,
    @OrgId     int          = NULL,
    @Email     varchar(50)  = NULL,
    @FirstName varchar(50)  = NULL,
    @LastName  varchar(50)  = NULL,
    @Password  nvarchar(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @GivenPassword nvarchar(50);
    SET @GivenPassword = @Password;

    IF @ActionId = 1        -- organisations open for sign-up
    BEGIN
        SELECT o.OrganizationId, o.OrganizationName
        FROM dbo.Organizations AS o
        WHERE o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today
        ORDER BY o.OrganizationName, o.OrganizationId;
    END
    ELSE IF @ActionId = 2   -- check an e-mail
    BEGIN
        DECLARE @CheckUserId int;

        SELECT TOP (1) @CheckUserId = u.UserId
        FROM dbo.UserDetails AS u
        WHERE u.Email = @Email
        ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId;

        SELECT CASE WHEN @CheckUserId IS NULL THEN 'New'
                    WHEN EXISTS (SELECT 1 FROM Donor.fn_UserMembership(@CheckUserId, @Today) AS m WHERE m.OrgId = @OrgId AND m.IsDMSAccess = 1) THEN 'AlreadyMember'
                    ELSE 'Existing' END AS Status;
    END
    ELSE IF @ActionId = 3   -- sign up
    BEGIN
        DECLARE @Outcome int, @ExistingUserId int, @ExistingDeleted bit, @ExistingPassword varbinary(512), @PasswordEncrypted varbinary(512), @NewUserId int;

        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM dbo.Organizations AS o
                           WHERE o.OrganizationId = @OrgId AND o.IsDMSAccess = 1
                             AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today)
                SET @Outcome = 5;
            ELSE
            BEGIN
                SELECT TOP (1) @ExistingUserId = u.UserId, @ExistingDeleted = CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, @ExistingPassword = u.PasswordEncrypted
                FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                WHERE u.Email = @Email
                ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId;

                IF @ExistingUserId IS NULL
                BEGIN
                    EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

                    INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy,
                                                 DMSRoleId, IsDMSAccess, IsPublicUserSignUp, IsDeleted, IsLastInsertedRow)
                    VALUES (@OrgId, 0, @FirstName, @LastName, @Email, @PasswordEncrypted, GETDATE(), 0, 3, 1, 1, 0, 0);

                    SET @NewUserId = CAST(SCOPE_IDENTITY() AS int);
                    UPDATE dbo.UserDetails SET CreatedBy = @NewUserId WHERE UserId = @NewUserId;
                    SET @Outcome = 1;
                END
                ELSE IF @ExistingDeleted = 1
                    SET @Outcome = 6;
                ELSE IF dbo.fn_PasswordMatches(@ExistingPassword, @GivenPassword) = 0
                    SET @Outcome = 4;
                ELSE IF EXISTS (SELECT 1 FROM Donor.fn_UserMembership(@ExistingUserId, @Today) AS m WHERE m.OrgId = @OrgId AND m.IsDMSAccess = 1)
                    SET @Outcome = 3;
                ELSE IF EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.UserId = @ExistingUserId AND u.OrgId = @OrgId)
                     OR EXISTS (SELECT 1 FROM Donor.Ref_DonorDetails AS r WHERE r.DonorId = @ExistingUserId AND r.OrgId = @OrgId)
                    SET @Outcome = 7;
                ELSE
                BEGIN
                    INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                        Issubscribed, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId)
                    VALUES (@ExistingUserId, @OrgId, 0, GETDATE(), 0, @ExistingUserId, 0, 1, 1, 3, 1, 0, 0);

                    SET @Outcome = 2;
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome;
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
