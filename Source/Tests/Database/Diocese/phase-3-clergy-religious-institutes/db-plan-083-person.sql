-- Plan check of Diocese.usp_Person_Manage (script 083): 100,000 fictional people (role 6, one diocese, 200 parishes) inserted inside ONE transaction that is rolled back at the end.
-- Prints the elapsed milliseconds of each list / get call. Run: sqlcmd -S <server> -d <database> -C -I -b -i db-plan-083-person.sql
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @d int, @n int = 100000;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Plan Diocese'); SET @d = SCOPE_IDENTITY();

INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
SELECT TOP (200) @d, CONCAT(N'PP', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), CONCAT(N'Plan Parish ', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), N'St P', '2000-01-01', '2000-01-01',
       N'1 Road', N'Town', N'11111', 1, N'(111) 111-1111', CONCAT(N'plan', ROW_NUMBER() OVER (ORDER BY (SELECT NULL)), N'@plan.local'), 0
FROM sys.all_objects;

DECLARE @firstParish int = (SELECT MIN(Id) FROM dbo.Parish WHERE DioceseId = @d);

;WITH n AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId)
SELECT @d, CASE WHEN i % 5 = 0 THEN @firstParish + (i % 200) END, CONCAT(N'plan', i, N'@plan.local'), 0x01, CONCAT(N'First', i % 5000), CONCAT(N'Last', (i * 7) % 9973), 6
FROM n;

INSERT INTO Diocese.Person (UserId, DioceseId, ContactEmail, Mobile, DesignationId)
SELECT u.Id, @d, CONCAT(N'contact', u.Id, N'@plan.local'), CONCAT(N'(555) ', 100 + u.Id % 800, N'-', 1000 + u.Id % 9000), NULL
FROM dbo.UserDetails AS u WHERE u.DioceseId = @d;

UPDATE STATISTICS dbo.UserDetails; UPDATE STATISTICS Diocese.Person;
SELECT COUNT(*) AS PeopleInserted FROM dbo.UserDetails WHERE DioceseId = @d;

DECLARE @t datetime2(3), @mid int = (SELECT Id FROM dbo.UserDetails WHERE DioceseId = @d ORDER BY Id OFFSET 50000 ROWS FETCH NEXT 1 ROWS ONLY);
DECLARE @res TABLE (Step nvarchar(80), Ms int);

SET STATISTICS IO ON;
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 10;
INSERT @res VALUES (N'list default sort (firstName), page 1', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @PageNumber = 5000, @PageSize = 10;
INSERT @res VALUES (N'list default sort, page 5000 (deep page)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'lastName', @SortDescending = 1;
INSERT @res VALUES (N'list sort lastName desc', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'email';
INSERT @res VALUES (N'list sort email', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'parishName';
INSERT @res VALUES (N'list sort parishName (joins)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'mobile';
INSERT @res VALUES (N'list sort mobile (joins)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @Search = N'First12';
INSERT @res VALUES (N'list search prefix First12', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @Search = N'NoSuchName';
INSERT @res VALUES (N'list search with no match', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Person_Manage @ActionId = 4, @DioceseId = @d, @Id = @mid;
INSERT @res VALUES (N'get by id', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET STATISTICS IO OFF;

SELECT Step, Ms FROM @res;
ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Name = N'ZZ Plan Diocese') AS LeftOverDioceses, (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'%@plan.local') AS LeftOverUsers;
