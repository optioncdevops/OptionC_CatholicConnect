-- The Acutis portal keeps its users and its roles in tables of its own (owner decision 2026-11-11, revises decision D-A1 of
-- Doc/Migration/ParishAcutis/README.md, under which Acutis users were rows of dbo.UserDetails with the flag HasAcutisPortalAccess, their contact
-- details sat in ParishAcutis.UserProfile, and their roles were rows 36 to 40 of dbo.Role with role type 4).
--   ParishAcutis.Role         the Acutis roles, seeded with new ids: 1 Acutis Admin, 2 Member Service, 3 Developer PM, 4 Developer, 5 Clerical.
--                             Role 1 always keeps Read/Write on User Rights and the last active user of role 1 cannot be removed (procedures below).
--   ParishAcutis.UserDetails  one row per Acutis user: the sign-in columns (e-mail, password encrypted with PasswordKey right after the e-mail,
--                             names, gender, role, status, audit) and the profile of the user form (phones, address, photo), so the old
--                             ParishAcutis.UserProfile is no longer needed. E-mail is unique among the users that are not deleted; the same
--                             e-mail may also be a Diocese or Parish account in dbo.UserDetails (each portal has its own logins). The profile
--                             columns are NULL until the user form has saved them (the administrator made by the go-live script has none).
--                             Column sizes are those of dbo.UserDetails and of the former ParishAcutis.UserProfile, so UserLimits is unchanged.
--   ParishAcutis.ModuleRight  RoleId now references ParishAcutis.Role (FK_AcutisModuleRight_AcutisRole); Read/Write on every page for role 1 is
--                             seeded here (script 020 used to seed role 36).
-- One-time move of a database built before this script (dbo.UserDetails still has HasAcutisPortalAccess), in ONE transaction: every Acutis user
-- (deleted ones too, as history) is copied with its profile into ParishAcutis.UserDetails under a NEW id (owner decision: no id is kept, so the
-- audit columns written before the move keep the old account ids), roles 36..40 become 1..5 in the copied users and in ParishAcutis.ModuleRight,
-- then the old Acutis rows of dbo.UserDetails, ParishAcutis.UserProfile, the four Acutis list indexes of dbo.UserDetails, the column
-- HasAcutisPortalAccess and the role type 4 rows of dbo.Role are removed, and CK_Role_RoleType no longer allows 4. Sign-in tokens issued
-- before the move carry the old ids: the users sign in again.
-- Procedures (new versions, same parameters, result sets and codes as before; only the tables change):
--   ParishAcutis.usp_Authentication_GetUser version 3 and ParishAcutis.usp_Authentication_ChangePassword version 3 (were script 045),
--   ParishAcutis.usp_ModuleRight_GetAccess version 2 (was script 021), ParishAcutis.usp_User_Manage version 3 (was script 046; script 023
--   describes every action), ParishAcutis.usp_UserRight_Manage version 2 (was script 036, which describes every action).
-- Indexes: UX_AcutisUserDetails_Email (sign-in look-up and the duplicate check, INCLUDEs what the sign-in reads), the list indexes
-- IX_AcutisUserDetails_ListName / _ListFirstName / _ListEmail / _ListStatus (the same keys as the former IX_UserDetails_Acutis* indexes, which
-- the plan check of phase 1 asked for), IX_AcutisUserDetails_RoleId (role sort and the last-administrator check), IX_AcutisUserDetails_StateId
-- and _CountryId (foreign keys), UX_AcutisRole_Name.
-- Depends on: 002, 020, 026, 036 (table type ParishAcutis.UserRightType), 042 (dbo.usp_Password_Encrypt, dbo.fn_PasswordMatches), 050.
-- Safe to run more than once. Run with sqlcmd -C -I -b (QUOTED_IDENTIFIER ON for the filtered indexes and MERGE).

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'ParishAcutis.Role', N'U') IS NULL
BEGIN
    CREATE TABLE ParishAcutis.Role
    (
        Id        int          IDENTITY (1, 1) NOT NULL,
        Name      nvarchar(50) NOT NULL,
        IsSystem  bit          NOT NULL CONSTRAINT DF_AcutisRole_IsSystem DEFAULT (0),
        IsDeleted bit          NOT NULL CONSTRAINT DF_AcutisRole_IsDeleted DEFAULT (0),
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_AcutisRole_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int          NULL,
        UpdatedAt datetime2(3) NULL,
        CONSTRAINT PK_AcutisRole PRIMARY KEY CLUSTERED (Id)
    );
    CREATE UNIQUE INDEX UX_AcutisRole_Name ON ParishAcutis.Role (Name) WHERE IsDeleted = 0;
END
GO

SET IDENTITY_INSERT ParishAcutis.Role ON;
MERGE ParishAcutis.Role AS target
USING (VALUES
    (1, N'Acutis Admin'),
    (2, N'Member Service'),
    (3, N'Developer PM'),
    (4, N'Developer'),
    (5, N'Clerical')
) AS source (Id, Name)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.IsSystem = 0) THEN
    UPDATE SET Name = source.Name, IsSystem = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, Name, IsSystem) VALUES (source.Id, source.Name, 1);
SET IDENTITY_INSERT ParishAcutis.Role OFF;
GO

IF OBJECT_ID(N'ParishAcutis.UserDetails', N'U') IS NULL
BEGIN
    CREATE TABLE ParishAcutis.UserDetails
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        Email             nvarchar(255)  NOT NULL,
        PasswordEncrypted varbinary(512) NOT NULL,
        FirstName         nvarchar(100)  NOT NULL,
        MiddleName        nvarchar(50)   NULL,
        LastName          nvarchar(100)  NULL,
        Gender            tinyint        NULL,
        RoleId            int            NOT NULL,
        HomePhone         nvarchar(20)   NULL,
        CellPhone         nvarchar(20)   NULL,
        OfficePhone       nvarchar(20)   NULL,
        Address1          nvarchar(150)  NULL,
        Address2          nvarchar(150)  NULL,
        City              nvarchar(50)   NULL,
        StateId           int            NULL,
        CountryId         int            NULL,
        ZipCode           nvarchar(20)   NULL,
        PhotoFileName     nvarchar(255)  NULL,
        IsActive          bit            NOT NULL CONSTRAINT DF_AcutisUserDetails_IsActive DEFAULT (1),
        IsLocked          bit            NOT NULL CONSTRAINT DF_AcutisUserDetails_IsLocked DEFAULT (0),
        IsDeleted         bit            NOT NULL CONSTRAINT DF_AcutisUserDetails_IsDeleted DEFAULT (0),
        CreatedBy         int            NULL,
        CreatedAt         datetime2(3)   NOT NULL CONSTRAINT DF_AcutisUserDetails_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int            NULL,
        UpdatedAt         datetime2(3)   NULL,
        CONSTRAINT PK_AcutisUserDetails PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_AcutisUserDetails_AcutisRole FOREIGN KEY (RoleId) REFERENCES ParishAcutis.Role (Id),
        CONSTRAINT FK_AcutisUserDetails_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_AcutisUserDetails_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT CK_AcutisUserDetails_Gender CHECK (Gender IN (0, 1))
    );
    CREATE UNIQUE INDEX UX_AcutisUserDetails_Email ON ParishAcutis.UserDetails (Email) INCLUDE (PasswordEncrypted, RoleId, IsActive, IsLocked) WHERE IsDeleted = 0;
    CREATE INDEX IX_AcutisUserDetails_ListName ON ParishAcutis.UserDetails (LastName, FirstName, Id) INCLUDE (Email, RoleId, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_AcutisUserDetails_ListFirstName ON ParishAcutis.UserDetails (FirstName, Id) INCLUDE (LastName, Email, RoleId, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_AcutisUserDetails_ListEmail ON ParishAcutis.UserDetails (Email, Id) INCLUDE (FirstName, LastName, RoleId, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_AcutisUserDetails_ListStatus ON ParishAcutis.UserDetails (IsActive, Id) WHERE IsDeleted = 0;
    CREATE INDEX IX_AcutisUserDetails_RoleId ON ParishAcutis.UserDetails (RoleId, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_AcutisUserDetails_StateId ON ParishAcutis.UserDetails (StateId) WHERE StateId IS NOT NULL;
    CREATE INDEX IX_AcutisUserDetails_CountryId ON ParishAcutis.UserDetails (CountryId) WHERE CountryId IS NOT NULL;
END
GO

-- One-time move (only on a database built before this script). Dynamic SQL, because the old column and table do not exist on a new database.
IF COL_LENGTH(N'dbo.UserDetails', N'HasAcutisPortalAccess') IS NOT NULL
BEGIN
    DECLARE @Move nvarchar(max) = N'
    DECLARE @RoleMap TABLE (OldId int NOT NULL PRIMARY KEY, NewId int NOT NULL);
    INSERT INTO @RoleMap (OldId, NewId) VALUES (36, 1), (37, 2), (38, 3), (39, 4), (40, 5);

    IF EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.HasAcutisPortalAccess = 1 AND NOT EXISTS (SELECT 1 FROM @RoleMap AS m WHERE m.OldId = u.PrimaryRoleId))
        THROW 50051, ''An Acutis account has a role outside 36 to 40: nothing was moved.'', 1;
    IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WHERE NOT EXISTS (SELECT 1 FROM @RoleMap AS m WHERE m.OldId = mr.RoleId))
        THROW 50052, ''ParishAcutis.ModuleRight has a role outside 36 to 40: nothing was moved.'', 1;

    BEGIN TRANSACTION;

    INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, MiddleName, LastName, Gender, RoleId, HomePhone, CellPhone, OfficePhone,
                                          Address1, Address2, City, StateId, CountryId, ZipCode, PhotoFileName, IsActive, IsLocked, IsDeleted,
                                          CreatedBy, CreatedAt, UpdatedBy, UpdatedAt)
    SELECT u.Email, u.PasswordEncrypted, u.FirstName, p.MiddleName, u.LastName, u.Gender, m.NewId, p.HomePhone, p.CellPhone, p.OfficePhone,
           p.Address1, p.Address2, p.City, p.StateId, p.CountryId, p.ZipCode, p.PhotoFileName, u.IsActive, u.IsLocked, u.IsDeleted,
           u.CreatedBy, u.CreatedAt, u.UpdatedBy, u.UpdatedAt
    FROM dbo.UserDetails AS u
    INNER JOIN @RoleMap AS m ON m.OldId = u.PrimaryRoleId
    LEFT JOIN ParishAcutis.UserProfile AS p ON p.UserId = u.Id
    WHERE u.HasAcutisPortalAccess = 1
    ORDER BY u.Id;
    PRINT CONCAT(@@ROWCOUNT, '' Acutis user(s) moved to ParishAcutis.UserDetails.'');

    IF OBJECT_ID(N''ParishAcutis.FK_AcutisModuleRight_Role'', N''F'') IS NOT NULL
        ALTER TABLE ParishAcutis.ModuleRight DROP CONSTRAINT FK_AcutisModuleRight_Role;

    UPDATE mr SET RoleId = m.NewId
    FROM ParishAcutis.ModuleRight AS mr
    INNER JOIN @RoleMap AS m ON m.OldId = mr.RoleId;

    DELETE p FROM ParishAcutis.UserProfile AS p INNER JOIN dbo.UserDetails AS u ON u.Id = p.UserId WHERE u.HasAcutisPortalAccess = 1;
    DELETE FROM dbo.UserDetails WHERE HasAcutisPortalAccess = 1;
    DROP TABLE ParishAcutis.UserProfile;

    DROP INDEX IF EXISTS IX_UserDetails_AcutisName ON dbo.UserDetails;
    DROP INDEX IF EXISTS IX_UserDetails_AcutisFirstName ON dbo.UserDetails;
    DROP INDEX IF EXISTS IX_UserDetails_AcutisEmail ON dbo.UserDetails;
    DROP INDEX IF EXISTS IX_UserDetails_AcutisStatus ON dbo.UserDetails;
    IF OBJECT_ID(N''dbo.DF_UserDetails_HasAcutisPortalAccess'', N''D'') IS NOT NULL
        ALTER TABLE dbo.UserDetails DROP CONSTRAINT DF_UserDetails_HasAcutisPortalAccess;
    ALTER TABLE dbo.UserDetails DROP COLUMN HasAcutisPortalAccess;

    DELETE FROM dbo.Role WHERE RoleType = 4;

    COMMIT TRANSACTION;';

    EXEC sys.sp_executesql @Move;
END
GO

IF OBJECT_ID(N'ParishAcutis.FK_AcutisModuleRight_Role', N'F') IS NOT NULL
    ALTER TABLE ParishAcutis.ModuleRight DROP CONSTRAINT FK_AcutisModuleRight_Role;
GO
IF OBJECT_ID(N'ParishAcutis.FK_AcutisModuleRight_AcutisRole', N'F') IS NULL
    ALTER TABLE ParishAcutis.ModuleRight WITH CHECK ADD CONSTRAINT FK_AcutisModuleRight_AcutisRole FOREIGN KEY (RoleId) REFERENCES ParishAcutis.Role (Id);
GO

-- Read/Write on every page feature for the Acutis Admin role (1); a right that already exists is left as it is.
INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight)
SELECT 1, f.Id, 1
FROM ParishAcutis.ModuleFeature AS f
WHERE f.RoutePath IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WHERE mr.RoleId = 1 AND mr.FeatureId = f.Id);
GO

-- Role type 4 (Acutis) is no longer a role type of dbo.Role: 0 every portal, 1 diocese, 2 parish, 3 ministry.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Role_RoleType' AND parent_object_id = OBJECT_ID(N'dbo.Role') AND definition LIKE N'%(4)%')
   AND NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleType = 4)
BEGIN
    ALTER TABLE dbo.Role DROP CONSTRAINT CK_Role_RoleType;
    ALTER TABLE dbo.Role ADD CONSTRAINT CK_Role_RoleType CHECK (RoleType IN (0, 1, 2, 3));
END
GO

-- ParishAcutis.usp_Authentication_GetUser version 3: one Acutis user with the menu of its role, in two result sets (one round trip).
--   Look-up by @UserId when given (session refresh, password change), otherwise by @Email (sign-in); only users that are not deleted are found.
--   @Password: the password typed on the sign-in form, or NULL. Result 1 carries PasswordMatches = 1 only when it is exactly the stored password
--   (dbo.fn_PasswordMatches), so an unknown e-mail and a wrong password look the same to the service. The password is copied into a local
--   variable first, so the cached plan never records it.
--   Result 1: the user (no row when not found). Result 2: the menu of the user's role: features with Read/Write (1) or Read Only (2), plus the
--   headers and groups (AccessRight 1, no route of their own). No row at all when the user is not found.
CREATE OR ALTER PROCEDURE ParishAcutis.usp_Authentication_GetUser
    @Email    nvarchar(255) = NULL,
    @UserId   int           = NULL,
    @Password nvarchar(40)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40);
    SET @GivenPassword = @Password;

    DECLARE @Id int, @RoleId int;

    IF @UserId IS NOT NULL
        SELECT @Id = u.Id, @RoleId = u.RoleId
        FROM ParishAcutis.UserDetails AS u
        WHERE u.Id = @UserId AND u.IsDeleted = 0;
    ELSE
        SELECT @Id = u.Id, @RoleId = u.RoleId
        FROM ParishAcutis.UserDetails AS u
        WHERE u.Email = @Email AND u.IsDeleted = 0;

    SELECT u.Id AS UserId, u.Email, u.FirstName, ISNULL(u.LastName, N'') AS LastName,
           dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) AS PasswordMatches,
           r.Id AS RoleId, r.Name AS RoleName, u.IsActive, u.IsLocked
    FROM ParishAcutis.UserDetails AS u
    INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
    WHERE u.Id = @Id;

    SELECT f.Id AS FeatureId, f.ParentId, f.Title, f.Kind, f.RoutePath, f.Icon, f.SortOrder,
           CASE WHEN f.RoutePath IS NULL THEN CAST(1 AS tinyint) ELSE mr.AccessRight END AS AccessRight
    FROM ParishAcutis.ModuleFeature AS f
    LEFT JOIN ParishAcutis.ModuleRight AS mr ON mr.FeatureId = f.Id AND mr.RoleId = @RoleId
    WHERE @Id IS NOT NULL
      AND f.IsActive = 1
      AND (f.RoutePath IS NULL OR mr.AccessRight IN (1, 2))
    ORDER BY f.SortOrder, f.Id;
END
GO

-- ParishAcutis.usp_Authentication_ChangePassword version 3: replaces the password of an Acutis user that is not deleted, but only when
-- @CurrentPassword is exactly its present password (checked here). The new password is encrypted with dbo.usp_Password_Encrypt.
-- Returns RowsAffected: 1 changed, 0 not changed (wrong current password, or no such user).
CREATE OR ALTER PROCEDURE ParishAcutis.usp_Authentication_ChangePassword
    @UserId          int,
    @CurrentPassword nvarchar(40),
    @NewPassword     nvarchar(40),
    @UpdatedBy       int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40), @PasswordEncrypted varbinary(512);
    SET @GivenPassword = @CurrentPassword;
    EXEC dbo.usp_Password_Encrypt @Password = @NewPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

    UPDATE ParishAcutis.UserDetails
    SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
    WHERE Id = @UserId AND IsDeleted = 0
      AND dbo.fn_PasswordMatches(PasswordEncrypted, @GivenPassword) = 1;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO

-- ParishAcutis.usp_ModuleRight_GetAccess version 2: the access of the signed-in user to one feature: 1 Read/Write, 2 Read Only, 0 Deny (also
-- when there is no right row, or the user is deleted, inactive, locked or no longer has that role).
CREATE OR ALTER PROCEDURE ParishAcutis.usp_ModuleRight_GetAccess
    @UserId    int,
    @RoleId    int,
    @FeatureId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT ISNULL((SELECT mr.AccessRight
                   FROM ParishAcutis.ModuleRight AS mr
                   WHERE mr.RoleId = @RoleId AND mr.FeatureId = @FeatureId
                     AND EXISTS (SELECT 1
                                 FROM ParishAcutis.UserDetails AS u
                                 WHERE u.Id = @UserId AND u.RoleId = @RoleId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0)),
                  CAST(0 AS tinyint)) AS AccessRight;
END
GO

-- ParishAcutis.usp_User_Manage version 3: the Acutis User Details screens on ParishAcutis.UserDetails and ParishAcutis.Role. Parameters, ActionIds
-- (1 insert, 2 update, 3 delete, 4 get by id, 5 paged list, 6 roles, 7 photo file name), result sets and codes are those of script 023
-- (-1 e-mail in use, -2 role not valid, -3 country, -4 state of another country, -5 state missing for a country with states, -6 the last active
-- Acutis Admin, -7 deleting yourself, 0 not found). The new password is encrypted with dbo.usp_Password_Encrypt. The e-mail is unique among
-- the Acutis users only.
CREATE OR ALTER PROCEDURE ParishAcutis.usp_User_Manage
    @ActionId       int,
    @Id             int            = NULL,
    @Email          nvarchar(255)  = NULL,
    @Password       nvarchar(40)   = NULL,
    @FirstName      nvarchar(100)  = NULL,
    @MiddleName     nvarchar(50)   = NULL,
    @LastName       nvarchar(100)  = NULL,
    @Gender         tinyint        = NULL,
    @HomePhone      nvarchar(20)   = NULL,
    @CellPhone      nvarchar(20)   = NULL,
    @OfficePhone    nvarchar(20)   = NULL,
    @Address1       nvarchar(150)  = NULL,
    @Address2       nvarchar(150)  = NULL,
    @City           nvarchar(50)   = NULL,
    @StateId        int            = NULL,
    @CountryId      int            = NULL,
    @ZipCode        nvarchar(20)   = NULL,
    @RoleId         int            = NULL,
    @IsActive       bit            = NULL,
    @PhotoFileName  nvarchar(255)  = NULL,
    @RemovePhoto    bit            = 0,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AcutisAdminRoleId int = 1;
    DECLARE @CurrentRoleId int, @CurrentIsActive bit, @PreviousPhoto nvarchar(255), @NewId int;

    DECLARE @PasswordEncrypted varbinary(512);
    IF @ActionId = 1 OR @ActionId = 2
        EXEC dbo.usp_Password_Encrypt @Password = @Password, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        -- Reference checks shared by insert and update. An update of a user that does not exist answers 0 first.
        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Id = @Id AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = @RoleId AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -4 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -5 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            INSERT INTO ParishAcutis.UserDetails (Email, PasswordEncrypted, FirstName, MiddleName, LastName, Gender, RoleId, HomePhone, CellPhone, OfficePhone,
                                                  Address1, Address2, City, StateId, CountryId, ZipCode, PhotoFileName, IsActive, CreatedBy)
            VALUES (@Email, @PasswordEncrypted, @FirstName, @MiddleName, @LastName, @Gender, @RoleId, @HomePhone, @CellPhone, @OfficePhone,
                    @Address1, @Address2, @City, @StateId, @CountryId, @ZipCode, @PhotoFileName, ISNULL(@IsActive, 1), @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentRoleId = u.RoleId, @CurrentIsActive = u.IsActive, @PreviousPhoto = u.PhotoFileName
            FROM ParishAcutis.UserDetails AS u WITH (UPDLOCK)
            WHERE u.Id = @Id AND u.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @CurrentRoleId = @AcutisAdminRoleId AND @CurrentIsActive = 1 AND (@RoleId <> @AcutisAdminRoleId OR ISNULL(@IsActive, 1) = 0)
               AND NOT EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WITH (UPDLOCK, HOLDLOCK)
                               WHERE IsDeleted = 0 AND IsActive = 1 AND RoleId = @AcutisAdminRoleId AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            UPDATE ParishAcutis.UserDetails
            SET Email = @Email, FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, Gender = @Gender, RoleId = @RoleId,
                HomePhone = @HomePhone, CellPhone = @CellPhone, OfficePhone = @OfficePhone, Address1 = @Address1, Address2 = @Address2, City = @City,
                StateId = @StateId, CountryId = @CountryId, ZipCode = @ZipCode,
                PhotoFileName = CASE WHEN @PhotoFileName IS NOT NULL THEN @PhotoFileName WHEN @RemovePhoto = 1 THEN NULL ELSE PhotoFileName END,
                IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CASE WHEN @PhotoFileName IS NOT NULL OR @RemovePhoto = 1 THEN @PreviousPhoto END AS PreviousPhotoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentRoleId = u.RoleId, @CurrentIsActive = u.IsActive, @PreviousPhoto = u.PhotoFileName
            FROM ParishAcutis.UserDetails AS u WITH (UPDLOCK)
            WHERE u.Id = @Id AND u.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @Id = @UpdatedBy
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @CurrentRoleId = @AcutisAdminRoleId AND @CurrentIsActive = 1
               AND NOT EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WITH (UPDLOCK, HOLDLOCK)
                               WHERE IsDeleted = 0 AND IsActive = 1 AND RoleId = @AcutisAdminRoleId AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            UPDATE ParishAcutis.UserDetails
            SET IsDeleted = 1, PhotoFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @PreviousPhoto AS PreviousPhotoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT u.Id AS UserId, u.FirstName, u.LastName, u.Email, u.RoleId, r.Name AS RoleName, u.IsActive, u.OfficePhone,
               u.MiddleName, u.Gender, u.HomePhone, u.CellPhone, u.Address1, u.Address2, u.City, u.StateId, u.CountryId, u.ZipCode,
               CAST(CASE WHEN u.PhotoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasPhoto
        FROM ParishAcutis.UserDetails AS u
        INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
        WHERE u.Id = @Id AND u.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- The page is chosen on the narrow filtered index of the sort column (one branch per column, so the index order is used), then its rows
        -- are read by key.
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'email'
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM ParishAcutis.UserDetails AS u
            WHERE u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.Email END ASC, CASE WHEN @SortDescending = 1 THEN u.Email END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'role'
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM ParishAcutis.UserDetails AS u
            INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
            WHERE u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'status'
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM ParishAcutis.UserDetails AS u
            WHERE u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.IsActive END ASC, CASE WHEN @SortDescending = 1 THEN u.IsActive END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM ParishAcutis.UserDetails AS u
            WHERE u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.LastName END ASC, CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT u.Id AS UserId, u.FirstName, u.LastName, u.Email, u.RoleId, r.Name AS RoleName, u.IsActive, u.OfficePhone
        FROM @Page AS pg
        INNER JOIN ParishAcutis.UserDetails AS u ON u.Id = pg.Id
        INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM ParishAcutis.UserDetails AS u
        WHERE u.IsDeleted = 0
          AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- roles of the Acutis portal (bounded list, returned whole)
    BEGIN
        SELECT r.Id AS RoleId, r.Name AS RoleName
        FROM ParishAcutis.Role AS r
        WHERE r.IsDeleted = 0
        ORDER BY r.Id;
    END
    ELSE IF @ActionId = 7   -- photo file name
    BEGIN
        SELECT u.PhotoFileName
        FROM ParishAcutis.UserDetails AS u
        WHERE u.Id = @Id AND u.PhotoFileName IS NOT NULL AND u.IsDeleted = 0;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- ParishAcutis.usp_UserRight_Manage version 2: the User Rights screen; the Acutis portal (@PortalId 1) now reads its roles from ParishAcutis.Role and
-- the signed-in user's role from ParishAcutis.UserDetails; the Diocese portal (@PortalId 2) is unchanged (dbo.Role, Diocese.ModuleRight). ActionIds
-- 1 roles of a portal, 2 the feature tree with the effective access, 3 save the rights in one transaction, 4 dioceses page; result sets and codes as
-- script 036 describes (-6 is now the floor of role 1 Acutis Admin on User Rights).
CREATE OR ALTER PROCEDURE ParishAcutis.usp_UserRight_Manage
    @ActionId   int,
    @PortalId   int                       = NULL,
    @RoleId     int                       = NULL,
    @DioceseId  int                       = NULL,
    @Rights     ParishAcutis.UserRightType READONLY,
    @UpdatedBy  int                       = NULL,
    @CreatedBy  int                       = NULL,
    @PageNumber int                       = 1,
    @PageSize   int                       = 10,
    @Search     nvarchar(100)             = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AcutisPortal int = 1, @DiocesePortal int = 2, @UserRightsFeatureId int = 7, @AdminRoleId int = 1;
    DECLARE @Result int, @RoleName nvarchar(50), @DioceseName nvarchar(250), @UserRoleId int, @Changed int = 0;

    IF @ActionId IN (1, 2, 3) AND ISNULL(@PortalId, 0) NOT IN (@AcutisPortal, @DiocesePortal)
        THROW 50002, 'Unknown PortalId.', 1;

    IF @ActionId = 1        -- roles of a portal
    BEGIN
        IF @PortalId = @AcutisPortal
            SELECT r.Id, r.Name
            FROM ParishAcutis.Role AS r
            WHERE r.IsDeleted = 0
            ORDER BY r.Name, r.Id;
        ELSE
            SELECT x.Id, x.Name
            FROM (SELECT r.Id, r.Name
                  FROM dbo.Role AS r
                  WHERE r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND r.DioceseId IS NULL
                  UNION ALL
                  SELECT r.Id, r.Name
                  FROM dbo.Role AS r
                  WHERE r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND r.DioceseId = @DioceseId) AS x
            ORDER BY x.Name, x.Id;
    END
    ELSE IF @ActionId = 2   -- get the rights of a role (the feature tree with the effective access)
    BEGIN
        SET @Result = 1;

        IF @PortalId = @AcutisPortal
        BEGIN
            SELECT @RoleName = r.Name FROM ParishAcutis.Role AS r WHERE r.Id = @RoleId AND r.IsDeleted = 0;

            IF @RoleName IS NULL
                SET @Result = -1;
        END
        ELSE
        BEGIN
            SELECT @DioceseName = d.Name FROM dbo.Diocese AS d WHERE d.Id = @DioceseId AND d.IsDeleted = 0;

            IF @DioceseName IS NULL
                SET @Result = -2;
            ELSE
            BEGIN
                SELECT @RoleName = r.Name FROM dbo.Role AS r WHERE r.Id = @RoleId AND r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND (r.DioceseId IS NULL OR r.DioceseId = @DioceseId);

                IF @RoleName IS NULL
                    SET @Result = -1;
            END
        END

        SELECT @Result AS Result, @RoleName AS RoleName, @DioceseName AS DioceseName;

        IF @Result = 1 AND @PortalId = @AcutisPortal
            SELECT f.Id AS FeatureId, f.ParentId, f.Title, CAST(f.Kind AS int) AS Kind, CAST(CASE WHEN f.RoutePath IS NULL THEN 0 ELSE 1 END AS bit) AS CanGrant,
                   CAST(ISNULL(mr.AccessRight, 0) AS int) AS AccessRight
            FROM ParishAcutis.ModuleFeature AS f
            LEFT JOIN ParishAcutis.ModuleRight AS mr ON mr.FeatureId = f.Id AND mr.RoleId = @RoleId
            WHERE f.IsActive = 1
            ORDER BY f.SortOrder, f.Id;
        ELSE IF @Result = 1
            SELECT f.Id AS FeatureId, f.ParentId, f.Title, CAST(f.Kind AS int) AS Kind, CAST(CASE WHEN f.RoutePath IS NULL THEN 0 ELSE 1 END AS bit) AS CanGrant,
                   CAST(ISNULL(mr.AccessRight, 0) AS int) AS AccessRight
            FROM Diocese.ModuleFeature AS f
            LEFT JOIN Diocese.ModuleRight AS mr ON mr.FeatureId = f.Id AND mr.DioceseId = @DioceseId AND mr.RoleId = @RoleId
            WHERE f.IsActive = 1
            ORDER BY f.SortOrder, f.Id;
        ELSE
            SELECT CAST(NULL AS int) AS FeatureId, CAST(NULL AS int) AS ParentId, CAST(NULL AS nvarchar(100)) AS Title, CAST(NULL AS int) AS Kind, CAST(NULL AS bit) AS CanGrant,
                   CAST(NULL AS int) AS AccessRight
            WHERE 1 = 0;
    END
    ELSE IF @ActionId = 3   -- save the rights of a role
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The role (and the diocese) are read under a shared range lock held to the end: neither can be deleted while the rights are written.
            IF @PortalId = @AcutisPortal
                SELECT @RoleName = r.Name FROM ParishAcutis.Role AS r WITH (HOLDLOCK) WHERE r.Id = @RoleId AND r.IsDeleted = 0;
            ELSE
            BEGIN
                SELECT @DioceseName = d.Name FROM dbo.Diocese AS d WITH (HOLDLOCK) WHERE d.Id = @DioceseId AND d.IsDeleted = 0;

                IF @DioceseName IS NOT NULL
                    SELECT @RoleName = r.Name FROM dbo.Role AS r WITH (HOLDLOCK) WHERE r.Id = @RoleId AND r.RoleType IN (0, 1) AND r.IsDeleted = 0 AND (r.DioceseId IS NULL OR r.DioceseId = @DioceseId);
            END

            IF @PortalId = @DiocesePortal AND @DioceseName IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, 0 AS Changed;
                RETURN;
            END

            IF @RoleName IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, 0 AS Changed;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM @Rights AS r WHERE r.AccessRight > 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -4 AS Result, 0 AS Changed;
                RETURN;
            END

            IF @PortalId = @AcutisPortal AND EXISTS (SELECT 1 FROM @Rights AS r WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS f WHERE f.Id = r.FeatureId AND f.IsActive = 1 AND f.RoutePath IS NOT NULL))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result, 0 AS Changed;
                RETURN;
            END

            IF @PortalId = @DiocesePortal AND EXISTS (SELECT 1 FROM @Rights AS r WHERE NOT EXISTS (SELECT 1 FROM Diocese.ModuleFeature AS f WHERE f.Id = r.FeatureId AND f.IsActive = 1 AND f.RoutePath IS NOT NULL))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result, 0 AS Changed;
                RETURN;
            END

            -- Lock-out guards of the Acutis portal: the signed-in user keeps Read/Write on User Rights for his own role (read fresh from the user row, never
            -- from the request), and the Acutis Admin role always keeps it, so the portal can never lose the screen that grants rights.
            IF @PortalId = @AcutisPortal AND EXISTS (SELECT 1 FROM @Rights AS r WHERE r.FeatureId = @UserRightsFeatureId AND r.AccessRight <> 1)
            BEGIN
                SELECT @UserRoleId = u.RoleId FROM ParishAcutis.UserDetails AS u WHERE u.Id = @UpdatedBy AND u.IsDeleted = 0;

                IF @RoleId = @UserRoleId
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -5 AS Result, 0 AS Changed;
                    RETURN;
                END

                IF @RoleId = @AdminRoleId
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -6 AS Result, 0 AS Changed;
                    RETURN;
                END
            END

            IF @PortalId = @AcutisPortal
            BEGIN
                UPDATE mr
                SET AccessRight = r.AccessRight, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                FROM ParishAcutis.ModuleRight AS mr WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @Rights AS r ON r.FeatureId = mr.FeatureId
                WHERE mr.RoleId = @RoleId AND mr.AccessRight <> r.AccessRight;

                SET @Changed = @@ROWCOUNT;

                INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight, CreatedBy)
                SELECT @RoleId, r.FeatureId, r.AccessRight, @CreatedBy
                FROM @Rights AS r
                WHERE r.AccessRight > 0
                  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WITH (UPDLOCK, HOLDLOCK) WHERE mr.RoleId = @RoleId AND mr.FeatureId = r.FeatureId);

                SET @Changed += @@ROWCOUNT;
            END
            ELSE
            BEGIN
                UPDATE mr
                SET AccessRight = r.AccessRight, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                FROM Diocese.ModuleRight AS mr WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @Rights AS r ON r.FeatureId = mr.FeatureId
                WHERE mr.DioceseId = @DioceseId AND mr.RoleId = @RoleId AND mr.AccessRight <> r.AccessRight;

                SET @Changed = @@ROWCOUNT;

                INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight, CreatedBy)
                SELECT @DioceseId, @RoleId, r.FeatureId, r.AccessRight, @CreatedBy
                FROM @Rights AS r
                WHERE r.AccessRight > 0
                  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WITH (UPDLOCK, HOLDLOCK) WHERE mr.DioceseId = @DioceseId AND mr.RoleId = @RoleId AND mr.FeatureId = r.FeatureId);

                SET @Changed += @@ROWCOUNT;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Changed AS Changed;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- dioceses: one page, then the total count (two result sets, one round trip)
    BEGIN
        SELECT d.Id, d.Code, d.Name
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0 AND (@Search IS NULL OR d.Name LIKE @Search + N'%')
        ORDER BY d.Name, d.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0 AND (@Search IS NULL OR d.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
