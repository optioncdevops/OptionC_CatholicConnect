-- Checks scripts 612 (ParishAcutis.usp_UserRight_Manage @ApplyToAll), 640 (Diocese.usp_UserRight_Manage) and 641 (Parish.usp_UserRight_Manage): a system role is set once on the Acutis page and
-- applies to every diocese and parish, and the Diocese and Parish portals cannot change it.
-- The script creates three temporary roles ("ZZ Test ...") and removes them and every right it wrote at the end (and before it starts, if an earlier run was cut short): the procedures roll back
-- their own transactions on a refusal, so the script cannot hold one transaction around them.
-- Note: SQL Server cannot capture a procedure that rolls back with INSERT ... EXEC, so the refusal cases (D-3, P-3, A-7, A-8) call the procedure directly: read their printed Result row
-- (expected values are printed above each) and the check asserts that nothing was written. The other cases assert on the returned or stored values.
-- Run after the three scripts are applied:  sqlcmd -C -I -b -S <server> -d optionccom_parish -U <user> -i db-test-640-641-system-rights.sql   (password in SQLCMDPASSWORD)
SET NOCOUNT ON;
SET XACT_ABORT OFF;

DECLARE @Pass int = 0, @Fail int = 0;
DECLARE @Case TABLE (Name nvarchar(200), Ok bit);

-- Clean up a cut-short earlier run.
DELETE mr FROM Diocese.ModuleRight AS mr INNER JOIN dbo.Role AS r ON r.Id = mr.RoleId WHERE r.Name LIKE N'ZZ Test %';
DELETE dd FROM ParishAcutis.DioceseDefaultRight AS dd INNER JOIN dbo.Role AS r ON r.Id = dd.RoleId WHERE r.Name LIKE N'ZZ Test %';
DELETE pr FROM Parish.ModuleRight AS pr INNER JOIN dbo.Role AS r ON r.Id = pr.RoleId WHERE r.Name LIKE N'ZZ Test %';
DELETE FROM dbo.Role WHERE Name LIKE N'ZZ Test %';

DECLARE @DioceseId int = (SELECT TOP 1 Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @ParishId int = (SELECT TOP 1 Id FROM dbo.Parish WHERE IsDeleted = 0 AND MainParishId IS NULL ORDER BY Id);
DECLARE @UserId int = (SELECT TOP 1 Id FROM ParishAcutis.UserDetails WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @LiveDioceses int = (SELECT COUNT(1) FROM dbo.Diocese WHERE IsDeleted = 0);
DECLARE @SysRole int, @OwnDioceseRole int, @OwnParishRole int, @DioceseFeature int, @ParishFeature int;

INSERT INTO dbo.Role (Name, RoleType) VALUES (N'ZZ Test System Role', 0);
SET @SysRole = SCOPE_IDENTITY();
INSERT INTO dbo.Role (Name, RoleType, DioceseId) VALUES (N'ZZ Test Diocese Role', 1, @DioceseId);
SET @OwnDioceseRole = SCOPE_IDENTITY();
INSERT INTO dbo.Role (Name, RoleType, ParishId) VALUES (N'ZZ Test Parish Role', 2, @ParishId);
SET @OwnParishRole = SCOPE_IDENTITY();
SELECT TOP 1 @DioceseFeature = Id FROM Diocese.ModuleFeature WHERE IsActive = 1 AND RoutePath IS NOT NULL ORDER BY Id DESC;
SELECT TOP 1 @ParishFeature = Id FROM Parish.ModuleFeature WHERE IsActive = 1 AND RoutePath IS NOT NULL ORDER BY Id DESC;

DECLARE @Roles TABLE (Id int, Name nvarchar(50), IsSystem bit);
DECLARE @Out TABLE (Result int, Changed int);
DECLARE @DR Diocese.UserRightType, @PR Parish.UserRightType, @AR ParishAcutis.UserRightType;

-- Diocese portal ------------------------------------------------------------------------------------------------------------------------------------------------------------
INSERT INTO @Roles EXEC Diocese.usp_UserRight_Manage @ActionId = 1, @DioceseId = @DioceseId, @Rights = @DR;
INSERT INTO @Case SELECT N'D-1 role list: the system role has IsSystem 1', CASE WHEN EXISTS (SELECT 1 FROM @Roles WHERE Id = @SysRole AND IsSystem = 1) THEN 1 ELSE 0 END;
INSERT INTO @Case SELECT N'D-2 role list: the diocese own role has IsSystem 0', CASE WHEN EXISTS (SELECT 1 FROM @Roles WHERE Id = @OwnDioceseRole AND IsSystem = 0) THEN 1 ELSE 0 END;

INSERT INTO @DR (FeatureId, AccessRight) VALUES (@DioceseFeature, 1);
DELETE FROM @Out;
SELECT N'D-3 expects Result -7, Changed 0' AS [Printed outcome];
EXEC Diocese.usp_UserRight_Manage @ActionId = 3, @DioceseId = @DioceseId, @RoleId = @SysRole, @Rights = @DR, @UpdatedBy = @UserId, @CreatedBy = @UserId;
INSERT INTO @Case SELECT N'D-4 nothing was written for the system role', CASE WHEN NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE RoleId = @SysRole) THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Diocese.usp_UserRight_Manage @ActionId = 3, @DioceseId = @DioceseId, @RoleId = @OwnDioceseRole, @Rights = @DR, @UpdatedBy = @UserId, @CreatedBy = @UserId;
INSERT INTO @Case SELECT N'D-5 saving the diocese own role works', CASE WHEN EXISTS (SELECT 1 FROM @Out WHERE Result = 1 AND Changed = 1) THEN 1 ELSE 0 END;

-- Parish portal -------------------------------------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @Roles;
INSERT INTO @Roles EXEC Parish.usp_UserRight_Manage @ActionId = 1, @ParishId = @ParishId, @Rights = @PR;
INSERT INTO @Case SELECT N'P-1 role list: the system role has IsSystem 1', CASE WHEN EXISTS (SELECT 1 FROM @Roles WHERE Id = @SysRole AND IsSystem = 1) THEN 1 ELSE 0 END;
INSERT INTO @Case SELECT N'P-2 role list: the parish own role has IsSystem 0', CASE WHEN EXISTS (SELECT 1 FROM @Roles WHERE Id = @OwnParishRole AND IsSystem = 0) THEN 1 ELSE 0 END;

INSERT INTO @PR (FeatureId, AccessRight) VALUES (@ParishFeature, 1);
DELETE FROM @Out;
SELECT N'P-3 expects Result -7, Changed 0' AS [Printed outcome];
EXEC Parish.usp_UserRight_Manage @ActionId = 3, @ParishId = @ParishId, @RoleId = @SysRole, @Rights = @PR, @UpdatedBy = @UserId, @CreatedBy = @UserId;
INSERT INTO @Case SELECT N'P-4 nothing was written for the system role', CASE WHEN NOT EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE RoleId = @SysRole) THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_UserRight_Manage @ActionId = 3, @ParishId = @ParishId, @RoleId = @OwnParishRole, @Rights = @PR, @UpdatedBy = @UserId, @CreatedBy = @UserId;
INSERT INTO @Case SELECT N'P-5 saving the parish own role works', CASE WHEN EXISTS (SELECT 1 FROM @Out WHERE Result = 1 AND Changed = 1) THEN 1 ELSE 0 END;

-- Acutis page, Diocese and Parish portals (the common place) ----------------------------------------------------------------------------------------------------------------
DELETE FROM @Roles;
INSERT INTO @Roles (Id, Name) EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 1, @PortalId = 2, @Rights = @AR, @ApplyToAll = 1;
INSERT INTO @Case SELECT N'A-1 the Diocese list offers the system role and not a diocese own role', CASE WHEN EXISTS (SELECT 1 FROM @Roles WHERE Id = @SysRole) AND NOT EXISTS (SELECT 1 FROM @Roles WHERE Id = @OwnDioceseRole) THEN 1 ELSE 0 END;

DELETE FROM @Roles;
INSERT INTO @Roles (Id, Name) EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 1, @PortalId = 3, @Rights = @AR, @ApplyToAll = 1;
INSERT INTO @Case SELECT N'A-2 the Parish list offers the system role and not a parish own role', CASE WHEN EXISTS (SELECT 1 FROM @Roles WHERE Id = @SysRole) AND NOT EXISTS (SELECT 1 FROM @Roles WHERE Id = @OwnParishRole) THEN 1 ELSE 0 END;

INSERT INTO @AR (FeatureId, AccessRight) VALUES (@DioceseFeature, 1);
DELETE FROM @Out;
INSERT INTO @Out EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 3, @PortalId = 2, @RoleId = @SysRole, @Rights = @AR, @UpdatedBy = @UserId, @CreatedBy = @UserId, @ApplyToAll = 1;
INSERT INTO @Case SELECT N'A-3 saving Read/Write for all dioceses answers 1', CASE WHEN EXISTS (SELECT 1 FROM @Out WHERE Result = 1) THEN 1 ELSE 0 END;
INSERT INTO @Case SELECT N'A-4 every live diocese holds the right', CASE WHEN (SELECT COUNT(1) FROM Diocese.ModuleRight AS mr INNER JOIN dbo.Diocese AS d ON d.Id = mr.DioceseId WHERE d.IsDeleted = 0 AND mr.RoleId = @SysRole AND mr.FeatureId = @DioceseFeature AND mr.AccessRight = 1) = @LiveDioceses THEN 1 ELSE 0 END;
INSERT INTO @Case SELECT N'A-5 the new-diocese template holds the right', CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight WHERE RoleId = @SysRole AND FeatureId = @DioceseFeature AND AccessRight = 1) THEN 1 ELSE 0 END;

DELETE FROM @AR;
INSERT INTO @AR (FeatureId, AccessRight) VALUES (@DioceseFeature, 0);
DELETE FROM @Out;
INSERT INTO @Out EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 3, @PortalId = 2, @RoleId = @SysRole, @Rights = @AR, @UpdatedBy = @UserId, @CreatedBy = @UserId, @ApplyToAll = 1;
INSERT INTO @Case SELECT N'A-6 saving Deny removes the right from every diocese and the template', CASE WHEN NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE RoleId = @SysRole AND FeatureId = @DioceseFeature AND AccessRight <> 0) AND NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight WHERE RoleId = @SysRole AND FeatureId = @DioceseFeature) THEN 1 ELSE 0 END;

DELETE FROM @AR;
INSERT INTO @AR (FeatureId, AccessRight) VALUES (@DioceseFeature + 100000, 1);
DELETE FROM @Out;
SELECT N'A-7 expects Result -3' AS [Printed outcome];
EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 3, @PortalId = 2, @RoleId = @SysRole, @Rights = @AR, @UpdatedBy = @UserId, @CreatedBy = @UserId, @ApplyToAll = 1;
INSERT INTO @Case SELECT N'A-7 a feature that is not a page of the portal writes nothing', CASE WHEN NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE RoleId = @SysRole AND AccessRight <> 0) THEN 1 ELSE 0 END;

DELETE FROM @AR;
INSERT INTO @AR (FeatureId, AccessRight) VALUES (@DioceseFeature, 1);
DELETE FROM @Out;
SELECT N'A-8 expects Result -1' AS [Printed outcome];
EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 3, @PortalId = 2, @RoleId = @OwnDioceseRole, @Rights = @AR, @UpdatedBy = @UserId, @CreatedBy = @UserId, @ApplyToAll = 1;
INSERT INTO @Case SELECT N'A-8 a diocese own role writes nothing on the Acutis page', CASE WHEN NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE RoleId = @OwnDioceseRole AND DioceseId <> @DioceseId) THEN 1 ELSE 0 END;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight, CreatedBy) VALUES (@ParishId, @SysRole, @ParishFeature, 2, @UserId);
DELETE FROM @AR;
INSERT INTO @AR (FeatureId, AccessRight) VALUES (@ParishFeature, 1);
DELETE FROM @Out;
INSERT INTO @Out EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 3, @PortalId = 3, @RoleId = @SysRole, @Rights = @AR, @UpdatedBy = @UserId, @CreatedBy = @UserId, @ApplyToAll = 1;
INSERT INTO @Case SELECT N'A-9 saving for all parishes answers 1', CASE WHEN EXISTS (SELECT 1 FROM @Out WHERE Result = 1) THEN 1 ELSE 0 END;
INSERT INTO @Case SELECT N'A-10 the default row holds Read/Write', CASE WHEN EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId = @SysRole AND FeatureId = @ParishFeature AND AccessRight = 1) THEN 1 ELSE 0 END;
INSERT INTO @Case SELECT N'A-11 the parish own row of the system role was removed', CASE WHEN NOT EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE ParishId IS NOT NULL AND RoleId = @SysRole AND FeatureId = @ParishFeature) THEN 1 ELSE 0 END;

-- The apply-to-all mode is for the Diocese and Parish portals only ----------------------------------------------------------------------------------------------------------
DECLARE @Err int = 0;
BEGIN TRY
    INSERT INTO @Roles (Id, Name) EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 1, @PortalId = 1, @Rights = @AR, @ApplyToAll = 1;
END TRY
BEGIN CATCH
    SET @Err = ERROR_NUMBER();
END CATCH
INSERT INTO @Case SELECT N'A-12 apply-to-all on the Acutis portal is refused (error 50003)', CASE WHEN @Err = 50003 THEN 1 ELSE 0 END;

-- Clean up.
DELETE FROM Diocese.ModuleRight WHERE RoleId IN (@SysRole, @OwnDioceseRole, @OwnParishRole);
DELETE FROM ParishAcutis.DioceseDefaultRight WHERE RoleId IN (@SysRole, @OwnDioceseRole, @OwnParishRole);
DELETE FROM Parish.ModuleRight WHERE RoleId IN (@SysRole, @OwnDioceseRole, @OwnParishRole);
DELETE FROM dbo.Role WHERE Id IN (@SysRole, @OwnDioceseRole, @OwnParishRole);
INSERT INTO @Case SELECT N'Z-1 the temporary roles and rights are gone', CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Role WHERE Name LIKE N'ZZ Test %') THEN 1 ELSE 0 END;

SELECT @Pass = COUNT(1) FROM @Case WHERE Ok = 1;
SELECT @Fail = COUNT(1) FROM @Case WHERE Ok = 0;
SELECT Name, CASE Ok WHEN 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @Case;
PRINT CONCAT('Passed: ', @Pass, '  Failed: ', @Fail);
IF @Fail > 0 THROW 50100, 'At least one check failed.', 1;
GO
