-- Plan check of scripts 094 to 097 (backend rule 0.28: every list is fast by design). One diocese with 100,000 roles of its own; 3,000 dioceses with the full rights of the Admin role (more than
-- 100,000 Diocese.ModuleRight rows); 100,000 accounts, each with a Person row; 100,000 reset tokens. Everything is inserted inside a transaction that is rolled back at the end, so nothing
-- is left behind. STATISTICS IO / TIME are on: read the "logical reads" and "elapsed time" lines under each PRINT.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-plan-094-administration.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @d int, @u int, @i int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Plan Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'plan@zzp.local', 0x01, N'Plan', N'Person', 1, 1); SET @u = SCOPE_IDENTITY();

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.Role (Name, RoleType, DioceseId, IsSystem) SELECT CONCAT(N'Plan Role ', n.i), 1, @d, 0 FROM n;

;WITH n AS (SELECT TOP (3000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.Diocese (Name) SELECT CONCAT(N'ZZ Bulk Diocese ', n.i) FROM n;

INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT x.Id, 1, f.Id, 1 FROM dbo.Diocese AS x CROSS JOIN Diocese.ModuleFeature AS f WHERE x.Name LIKE N'ZZ Bulk Diocese %' AND f.RoutePath IS NOT NULL;

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) SELECT @d, CONCAT(N'bulk', n.i, N'@zzp.local'), 0x01, N'Bulk', CONCAT(N'User ', n.i), 7, 1 FROM n;

INSERT INTO Diocese.Person (UserId, DioceseId, Mobile) SELECT u.Id, @d, N'(111) 111-1111' FROM dbo.UserDetails AS u WHERE u.Email LIKE N'bulk%@zzp.local';

INSERT INTO Diocese.PasswordReset (UserId, TokenHash, ExpiresAt, CreatedAt)
SELECT u.Id, LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', CONCAT(N'plan', u.Id)), 2)), DATEADD(DAY, -1, SYSUTCDATETIME()), DATEADD(DAY, -2, SYSUTCDATETIME()) FROM dbo.UserDetails AS u WHERE u.Email LIKE N'bulk%@zzp.local';

UPDATE STATISTICS dbo.Role; UPDATE STATISTICS Diocese.ModuleRight; UPDATE STATISTICS dbo.UserDetails; UPDATE STATISTICS Diocese.Person; UPDATE STATISTICS Diocese.PasswordReset;
SELECT (SELECT COUNT(*) FROM dbo.Role WHERE DioceseId = @d) AS DioceseRoles, (SELECT COUNT(*) FROM Diocese.ModuleRight) AS ModuleRights, (SELECT COUNT(*) FROM dbo.UserDetails) AS Users, (SELECT COUNT(*) FROM Diocese.Person) AS People, (SELECT COUNT(*) FROM Diocese.PasswordReset) AS Tokens;

SET STATISTICS IO ON; SET STATISTICS TIME ON;
DECLARE @bulkDiocese int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE Name = N'ZZ Bulk Diocese 1500');
PRINT '--- the rights of role 1 in one of 3,000 dioceses (the tree: 43 features, one seek each)';
EXEC Diocese.usp_UserRight_Manage @ActionId = 2, @DioceseId = @bulkDiocese, @RoleId = 1;
PRINT '--- save the rights of role 1 in that diocese (every grantable feature, nothing changes)';
DECLARE @rights Diocese.UserRightType;
INSERT INTO @rights (FeatureId, AccessRight) SELECT Id, 1 FROM Diocese.ModuleFeature WHERE RoutePath IS NOT NULL;
EXEC Diocese.usp_UserRight_Manage @ActionId = 3, @DioceseId = @bulkDiocese, @RoleId = 1, @Rights = @rights, @UpdatedBy = @u, @CreatedBy = @u;
PRINT '--- Data Acquisition, user roles: page 1 by name';
EXEC Diocese.usp_SupportData_Manage @ActionId = 5, @DioceseId = @d, @SupportDataId = 1, @PageNumber = 1, @PageSize = 10;
PRINT '--- user roles: page 10,000 by name';
EXEC Diocese.usp_SupportData_Manage @ActionId = 5, @DioceseId = @d, @SupportDataId = 1, @PageNumber = 10000, @PageSize = 10;
PRINT '--- user roles: page 1 by name descending';
EXEC Diocese.usp_SupportData_Manage @ActionId = 5, @DioceseId = @d, @SupportDataId = 1, @SortDescending = 1, @PageNumber = 1, @PageSize = 10;
PRINT '--- user roles: prefix search';
EXEC Diocese.usp_SupportData_Manage @ActionId = 5, @DioceseId = @d, @SupportDataId = 1, @Search = N'Plan Role 9999', @PageNumber = 1, @PageSize = 10;
PRINT '--- user roles: another diocese with no roles of its own (the global roles only)';
EXEC Diocese.usp_SupportData_Manage @ActionId = 5, @DioceseId = @bulkDiocese, @SupportDataId = 1, @PageNumber = 1, @PageSize = 10;
PRINT '--- user role by id, with the in-use test';
DECLARE @role int = (SELECT TOP (1) Id FROM dbo.Role WHERE DioceseId = @d AND Name = N'Plan Role 50000');
EXEC Diocese.usp_SupportData_Manage @ActionId = 4, @DioceseId = @d, @SupportDataId = 1, @Id = @role;
PRINT '--- delete of a role that has no account (one seek per guard), rolled back with everything else';
EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @d, @SupportDataId = 1, @Id = @role, @UpdatedBy = @u;
PRINT '--- the four global lists: programs, page 1 sorted by education level';
EXEC Diocese.usp_SupportData_Manage @ActionId = 5, @DioceseId = @d, @SupportDataId = 4, @SortBy = N'educationLevel', @PageNumber = 1, @PageSize = 10;
PRINT '--- profile of one of 100,000 users (get)';
DECLARE @bulkUser int = (SELECT TOP (1) Id FROM dbo.UserDetails WHERE Email = N'bulk77777@zzp.local');
EXEC Diocese.usp_Profile_Manage @ActionId = 1, @DioceseId = @d, @UserId = @bulkUser;
PRINT '--- photo file name and role';
EXEC Diocese.usp_Profile_Manage @ActionId = 4, @DioceseId = @d, @UserId = @bulkUser;
PRINT '--- save contact (update of the Person row by key)';
DECLARE @country int = (SELECT TOP (1) c.Id FROM dbo.Country AS c WHERE c.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) ORDER BY c.Id);
EXEC Diocese.usp_Profile_Manage @ActionId = 2, @DioceseId = @d, @UserId = @bulkUser, @Mobile = N'(222) 222-2222', @AddressLine1 = N'1 Plan St', @City = N'Plan', @StateId = NULL, @ZipCode = N'12345', @CountryId = @country, @MailingSameAsAddress = 1, @UpdatedBy = @u;
PRINT '--- forgot password: create a token for one of 100,000 accounts (e-mail look-up by UX_UserDetails_Email, request count by IX_PasswordReset_UserId_CreatedAt)';
EXEC Diocese.usp_PasswordReset_Manage @ActionId = 1, @Email = N'bulk88888@zzp.local', @TokenHash = 'ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff';
PRINT '--- reset the password with that token (one seek by UX_PasswordReset_TokenHash)';
DECLARE @pw nvarchar(40) = N'Aa1!planPlanPlan';
EXEC Diocese.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = 'ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff', @NewPassword = @pw;
SET STATISTICS IO OFF; SET STATISTICS TIME OFF;

ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Name LIKE N'ZZ%') AS PlanDioceses, (SELECT COUNT(*) FROM dbo.Role WHERE Name LIKE N'Plan Role %') AS PlanRoles, (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'%@zzp.local') AS PlanUsers, (SELECT COUNT(*) FROM Diocese.PasswordReset) AS Tokens;
