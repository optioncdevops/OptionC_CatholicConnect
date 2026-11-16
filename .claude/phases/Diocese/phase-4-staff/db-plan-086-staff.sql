-- Plan check of Diocese.usp_Staff_Manage (script 086): 100,000 fictional staff (one diocese, with a person row and a staff row each) inserted inside ONE transaction that is rolled back at the end.
-- Prints the elapsed milliseconds of each list / get call. Run: sqlcmd -S <server> -d <database> -C -I -b -i db-plan-086-staff.sql
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @d int, @n int = 100000;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Staff Plan Diocese'); SET @d = SCOPE_IDENTITY();

;WITH n AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess)
SELECT @d, CONCAT(N'splan', i, N'@plan.local'), 0x01, CONCAT(N'First', i % 5000), CONCAT(N'Last', (i * 7) % 9973), 7, 1
FROM n;

INSERT INTO Diocese.Person (UserId, DioceseId, ContactEmail, Mobile)
SELECT u.Id, @d, CONCAT(N'scontact', u.Id, N'@plan.local'), CONCAT(N'(555) ', 100 + u.Id % 800, N'-', 1000 + u.Id % 9000)
FROM dbo.UserDetails AS u WHERE u.DioceseId = @d;

INSERT INTO Diocese.Staff (UserId, DioceseId, Code)
SELECT u.Id, @d, CONCAT(N'S', u.Id) FROM dbo.UserDetails AS u WHERE u.DioceseId = @d;

UPDATE STATISTICS dbo.UserDetails; UPDATE STATISTICS Diocese.Person; UPDATE STATISTICS Diocese.Staff;
SELECT COUNT(*) AS StaffInserted FROM Diocese.Staff WHERE DioceseId = @d;

DECLARE @t datetime2(3), @mid int = (SELECT UserId FROM Diocese.Staff WHERE DioceseId = @d ORDER BY UserId OFFSET 50000 ROWS FETCH NEXT 1 ROWS ONLY);
DECLARE @res TABLE (Step nvarchar(80), Ms int);

SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 10;
INSERT @res VALUES (N'list default sort (firstName), page 1 (includes compile)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageNumber = 5000, @PageSize = 10;
INSERT @res VALUES (N'list default sort, page 5000 (deep page)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'code';
INSERT @res VALUES (N'list sort code', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'lastName', @SortDescending = 1;
INSERT @res VALUES (N'list sort lastName desc', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'email';
INSERT @res VALUES (N'list sort email', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'isActive';
INSERT @res VALUES (N'list sort isActive', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'mobile';
INSERT @res VALUES (N'list sort mobile (join to the person)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @Search = N'First12';
INSERT @res VALUES (N'list search prefix First12', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @Search = N'NoSuchName';
INSERT @res VALUES (N'list search with no match', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 4, @DioceseId = @d, @Id = @mid;
INSERT @res VALUES (N'get by id', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 6, @DioceseId = @d;
INSERT @res VALUES (N'options', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));

SELECT Step, Ms FROM @res;
ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Name = N'ZZ Staff Plan Diocese') AS LeftOverDioceses, (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'%@plan.local') AS LeftOverUsers;
