-- Plan check of Diocese.usp_PastorTransfer_Manage (script 084): 100,000 fictional pastors, associate and assistant pastors (one diocese, 200 parishes, 20,000 of them posted with an open
-- history row) inserted inside ONE transaction that is rolled back at the end. Prints the elapsed milliseconds of each list call and of a transfer of 40 people.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-plan-084-transfer.sql
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @d int, @n int = 100000;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Transfer Plan Diocese'); SET @d = SCOPE_IDENTITY();

INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
SELECT TOP (200) @d, CONCAT(N'TP', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), CONCAT(N'Transfer Parish ', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), N'St P', '2000-01-01', '2000-01-01',
       N'1 Road', N'Town', N'11111', 1, N'(111) 111-1111', CONCAT(N'tplan', ROW_NUMBER() OVER (ORDER BY (SELECT NULL)), N'@plan.local'), 0
FROM sys.all_objects;

DECLARE @firstParish int = (SELECT MIN(Id) FROM dbo.Parish WHERE DioceseId = @d);

;WITH n AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId)
SELECT @d, CASE WHEN i % 5 = 0 THEN @firstParish + (i % 200) END, CONCAT(N'tplan', i, N'@plan.local'), 0x01, CONCAT(N'First', i % 5000), CONCAT(N'Last', (i * 7) % 9973),
       CASE WHEN i % 10 = 1 THEN 11 WHEN i % 10 = 2 THEN 12 ELSE 6 END
FROM n;

INSERT INTO dbo.PriestHistory (UserId, ParishId, RoleId, DateFrom)
SELECT u.Id, u.ParishId, u.PrimaryRoleId, DATEADD(DAY, -(u.Id % 3000), SYSUTCDATETIME()) FROM dbo.UserDetails AS u WHERE u.DioceseId = @d AND u.ParishId IS NOT NULL;

UPDATE STATISTICS dbo.UserDetails; UPDATE STATISTICS dbo.PriestHistory;
SELECT COUNT(*) AS PeopleInserted, SUM(CASE WHEN ParishId IS NOT NULL THEN 1 ELSE 0 END) AS Posted FROM dbo.UserDetails WHERE DioceseId = @d;

DECLARE @t datetime2(3);
DECLARE @res TABLE (Step nvarchar(80), Ms int);
SET STATISTICS IO ON;
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @PageSize = 10;
INSERT @res VALUES (N'list default sort (firstName), page 1', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @PageNumber = 5000, @PageSize = 10;
INSERT @res VALUES (N'list default sort, page 5000 (deep page)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @SortBy = N'lastName', @SortDescending = 1;
INSERT @res VALUES (N'list sort lastName desc', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @SortBy = N'parishName';
INSERT @res VALUES (N'list sort parishName (joins)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @SortBy = N'roleName';
INSERT @res VALUES (N'list sort roleName (joins)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @SortBy = N'dateFrom';
INSERT @res VALUES (N'list sort dateFrom (joins)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @Search = N'First12';
INSERT @res VALUES (N'list search prefix First12', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @ParishId = @firstParish;
INSERT @res VALUES (N'list one parish', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET STATISTICS IO OFF;

-- A transfer of the first posted pastor of each parish that has one (40 parishes in this fixture), each to the next parish.
DECLARE @moves nvarchar(max) =
    (SELECT s.Id AS UserId, @firstParish + ((s.ParishId - @firstParish + 1) % 200) AS TargetParishId, 6 AS TargetRoleId
     FROM (SELECT u.Id, u.ParishId, ROW_NUMBER() OVER (PARTITION BY u.ParishId ORDER BY u.Id) AS rn
           FROM dbo.UserDetails AS u WHERE u.DioceseId = @d AND u.ParishId IS NOT NULL AND u.PrimaryRoleId = 6) AS s
     WHERE s.rn = 1 FOR JSON PATH);
DECLARE @r TABLE (Result int, ErrorUserId int);
SET @t = SYSUTCDATETIME(); INSERT @r EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @moves, @TransferredBy = NULL;
INSERT @res VALUES (N'transfer of the first posted pastor of each reachable parish (40 people)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SELECT Result AS MovedInTransfer, ErrorUserId FROM @r;

SELECT Step, Ms FROM @res;
ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Name LIKE N'ZZ Transfer Plan%') AS LeftOverDioceses, (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'%@plan.local') AS LeftOverUsers;
