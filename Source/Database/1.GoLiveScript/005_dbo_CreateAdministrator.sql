-- Creates ONE administrator account for a diocese or for a parish and links it as that diocese's / parish's administrator
-- (dbo.Diocese.AdminUserId / dbo.Parish.AdminUserId), so the Acutis portal's "Sign In As" can open the Diocese or Parish portal for it
-- (owner request 2026-11-19: the migrated dioceses and parishes have no administrator; the legacy data holds none).
-- The account is the one the Acutis "add diocese" / "add parish" screens create (ParishAcutis.usp_Diocese_Manage / usp_Parish_Manage):
--   diocese: dbo.UserDetails (DioceseId, ParishId NULL, role 1 Admin, active, Diocese portal access) + Diocese.AdminUserId;
--   parish:  dbo.UserDetails (DioceseId, ParishId, role 1 Admin, active, no Diocese portal access) + Parish.AdminUserId.
-- The administrator can also sign in normally with the e-mail and password below.
--
-- HOW TO RUN (SQL Server Management Studio): fill in the SETTINGS block below, press Execute. One run = one administrator.
--   1. Run it as it is (@DryRun = 1): it checks everything, creates the account, shows it, then undoes everything.
--   2. Change @DryRun to 0 and run it again: the account is saved.
-- Find the ids:  SELECT Id, Code, Name FROM dbo.Diocese WHERE Name LIKE N'%...%';
--                SELECT Id, Code, Name FROM dbo.Parish WHERE DioceseId = <diocese id> AND Name LIKE N'%...%';
-- It stops with a message (and changes nothing) when: the diocese or parish does not exist; the parish is not in that diocese or is a mission
-- parish ("Sign In As" opens main parishes only); the e-mail is empty, not an e-mail address, or already used by a live account; the names are
-- empty; the password breaks the portal rule (8 to 40 characters, upper-case, lower-case, digit and special character); or the diocese /
-- parish already has an administrator and @ReplaceExisting = 0. With @ReplaceExisting = 1 the new account becomes the administrator and the
-- old one stays as it is (not deleted, no longer the administrator).

USE optionccom_parish;

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

-- ==================================================== SETTINGS ====================================================
DECLARE @DioceseId       int           = 0;            -- the diocese (dbo.Diocese.Id): always required
DECLARE @ParishId        int           = NULL;         -- NULL = administrator of the DIOCESE; a parish id = administrator of that PARISH
DECLARE @Email           nvarchar(255) = N'';          -- sign-in e-mail of the new administrator (must not be used by another live account)
DECLARE @FirstName       nvarchar(100) = N'';
DECLARE @LastName        nvarchar(100) = N'';
DECLARE @Password        nvarchar(80)  = N'Pass@123';  -- 8 to 40 characters: upper-case, lower-case, digit, special character
DECLARE @Gender          tinyint       = NULL;         -- NULL, 0 = male, 1 = female
DECLARE @ReplaceExisting bit           = 0;            -- 1 = replace the current administrator (the old account is kept, unchanged)
DECLARE @DryRun          bit           = 1;            -- 1 = test run (undone at the end); 0 = save for real
-- ===================================================================================================================

DECLARE @AdminRoleId int = 1;
DECLARE @CurrentAdminId int, @CurrentAdminEmail nvarchar(255), @TargetName nvarchar(250), @IsClosed bit, @NewId int, @Message nvarchar(400);

SET @Email = LTRIM(RTRIM(ISNULL(@Email, N'')));
SET @FirstName = LTRIM(RTRIM(ISNULL(@FirstName, N'')));
SET @LastName = LTRIM(RTRIM(ISNULL(@LastName, N'')));

IF DB_NAME() <> N'optionccom_parish' THROW 50960, 'This script only runs in optionccom_parish.', 1;

-- the diocese
SELECT @TargetName = d.Name, @IsClosed = d.IsClosed, @CurrentAdminId = d.AdminUserId
FROM dbo.Diocese AS d WHERE d.Id = @DioceseId AND d.IsDeleted = 0;
IF @TargetName IS NULL THROW 50961, 'The diocese does not exist (or is deleted): check @DioceseId.', 1;

-- the parish (when given): it must belong to the diocese and be a main parish
IF @ParishId IS NOT NULL
BEGIN
    SELECT @TargetName = NULL, @CurrentAdminId = NULL;
    SELECT @TargetName = p.Name, @CurrentAdminId = p.AdminUserId
    FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0;
    IF @TargetName IS NULL THROW 50962, 'The parish does not exist in this diocese (or is deleted): check @ParishId and @DioceseId.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND MainParishId IS NOT NULL)
        THROW 50963, 'This is a mission parish: "Sign In As" opens main parishes only. Use the id of its main parish.', 1;
END

-- the account values (the rules of the Acutis add screens)
IF @FirstName = N'' OR @LastName = N'' THROW 50964, 'Fill in @FirstName and @LastName.', 1;
IF @Email = N'' OR @Email NOT LIKE N'%_@_%._%' OR @Email LIKE N'% %' OR @Email LIKE N'%@%@%'
    THROW 50965, 'Fill in @Email with a valid e-mail address.', 1;
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = @Email AND IsDeleted = 0)
BEGIN
    SET @Message = CONCAT(N'The e-mail is already used by the live account ', (SELECT TOP (1) Id FROM dbo.UserDetails WHERE Email = @Email AND IsDeleted = 0), N': choose another e-mail.');
    THROW 50966, @Message, 1;
END
IF LEN(@Password) NOT BETWEEN 8 AND 40
   OR @Password COLLATE Latin1_General_CS_AS NOT LIKE N'%[A-Z]%'
   OR @Password COLLATE Latin1_General_CS_AS NOT LIKE N'%[a-z]%'
   OR @Password NOT LIKE N'%[0-9]%'
   OR @Password NOT LIKE N'%[^A-Za-z0-9]%'
    THROW 50967, 'The password must have 8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a special character.', 1;

-- an administrator is already set
IF @CurrentAdminId IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @CurrentAdminId AND IsDeleted = 0) AND @ReplaceExisting = 0
BEGIN
    SELECT @CurrentAdminEmail = Email FROM dbo.UserDetails WHERE Id = @CurrentAdminId;
    SET @Message = CONCAT(N'This ', IIF(@ParishId IS NULL, N'diocese', N'parish'), N' already has the administrator account ', @CurrentAdminId,
                          N' (', ISNULL(@CurrentAdminEmail, N'no e-mail'), N'). Set @ReplaceExisting = 1 to replace it.');
    THROW 50968, @Message, 1;
END

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Pwd varbinary(512) = dbo.fn_PasswordEncrypt(@Password);
    IF @Pwd IS NULL THROW 50969, 'The password could not be encrypted: check dbo.fn_PasswordEncrypt (042_dbo_PasswordEncryption.sql).', 1;

    IF @ParishId IS NULL
    BEGIN
        INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, HasDiocesePortalAccess, Gender)
        VALUES (@DioceseId, @Email, @Pwd, @FirstName, @LastName, @AdminRoleId, 1, 1, @Gender);
        SET @NewId = CAST(SCOPE_IDENTITY() AS int);

        UPDATE dbo.Diocese SET AdminUserId = @NewId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @DioceseId;

        -- what the "add diocese" screen creates with a diocese, in case it is missing: the settings row and the default rights
        IF NOT EXISTS (SELECT 1 FROM Diocese.DioceseSetting WHERE DioceseId = @DioceseId)
            INSERT INTO Diocese.DioceseSetting (DioceseId) VALUES (@DioceseId);
        INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
        SELECT @DioceseId, r.RoleId, r.FeatureId, r.AccessRight
        FROM ParishAcutis.DioceseDefaultRight AS r
        WHERE NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS m WHERE m.DioceseId = @DioceseId AND m.RoleId = r.RoleId AND m.FeatureId = r.FeatureId);
    END
    ELSE
    BEGIN
        INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, Gender, PrimaryRoleId, IsActive, HasDiocesePortalAccess)
        VALUES (@DioceseId, @ParishId, @Email, @Pwd, @FirstName, @LastName, @Gender, @AdminRoleId, 1, 0);
        SET @NewId = CAST(SCOPE_IDENTITY() AS int);

        UPDATE dbo.Parish SET AdminUserId = @NewId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @ParishId;
    END

    -- the result: the new administrator and the place it administers
    SELECT u.Id AS AdministratorUserId, u.Email, u.FirstName, u.LastName, r.Name AS Role,
           IIF(@ParishId IS NULL, N'Diocese', N'Parish') AS AdministratorOf, @DioceseId AS DioceseId, @ParishId AS ParishId, @TargetName AS Name,
           IIF(@ParishId IS NULL AND @IsClosed = 1, N'The diocese is closed: "Sign In As" refuses a closed diocese until it is reopened.', N'Ready for "Sign In As".') AS Note
    FROM dbo.UserDetails AS u JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
    WHERE u.Id = @NewId;

    IF @DryRun = 1
    BEGIN
        ROLLBACK TRANSACTION;
        -- a rollback does not give the identity value back: put the counter back on the highest Id, so a test run leaves no gap
        DECLARE @MaxId int = ISNULL((SELECT MAX(Id) FROM dbo.UserDetails), 0);
        DBCC CHECKIDENT (N'dbo.UserDetails', RESEED, @MaxId) WITH NO_INFOMSGS;
        PRINT 'DRY RUN: the account above was not saved. Set @DryRun = 0 and run again to save it.';
    END
    ELSE
    BEGIN
        COMMIT TRANSACTION;
        PRINT CONCAT('Saved: account ', @NewId, ' is now the administrator of ', IIF(@ParishId IS NULL, 'diocese ', 'parish '), ISNULL(@ParishId, @DioceseId), '.');
    END
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT CONCAT('FAILED, rolled back: error ', ERROR_NUMBER(), ' line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    THROW;
END CATCH
GO

-- the password typed above does not stay in the plan cache
DBCC FREESYSTEMCACHE (N'SQL Plans') WITH NO_INFOMSGS;
GO
