-- Plan check of scripts 101, 102 and 103 (phase 9): Diocese.usp_Dashboard_Get, Diocese.usp_Report_Manage (actions 1 to 9), Diocese.usp_CustomReport_Manage (list) and Diocese.usp_CustomReport_Run
-- (the four types) on ONE fictional diocese holding 100,000 pastors, 100,000 staff, 100,000 religious men and women, 20,000 parishes and 10,000 mission parishes, 100,000 pastor postings,
-- 2,000 institutes (30,000 pastors belong to one), 5,000 associations and communities with 20,000 members and 100,000 custom reports with 300,000 columns, all inserted inside ONE transaction
-- that is rolled back at the end (the last query proves the rows are gone). Every call is run twice: pass 1 compiles, pass 2 is the steady state that is recorded (ms of one call, and the
-- result of STATISTICS IO is read from the output).
-- Run on the shared development database (connection values only from the user-secrets of the Diocese API, never in a file):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-101-103.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @d int, @n int = 100000;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Phase9 Plan Diocese'); SET @d = SCOPE_IDENTITY();

-- parishes and mission parishes
;WITH k AS (SELECT TOP (20000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
SELECT @d, CONCAT(N'PP', i), CONCAT(N'Plan Parish ', RIGHT(CONCAT(N'00000', (i * 7919) % 20011), 5)), N'St P', '2000-01-01', '2000-01-01', N'1 Road', CONCAT(N'Town', i % 300), N'11111', 1, N'(111) 111-1111',
       CONCAT(N'pp', i, N'@plan.local'), 0
FROM k;
DECLARE @firstParish int = (SELECT MIN(Id) FROM dbo.Parish WHERE DioceseId = @d);

;WITH k AS (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
SELECT @d, @firstParish + (i % 20000), CONCAT(N'PM', i), CONCAT(N'Plan Mission ', RIGHT(CONCAT(N'00000', (i * 7919) % 10007), 5)), N'St M', '2000-01-01', '2000-01-01', N'1 Road', CONCAT(N'Town', i % 300), N'11111', 1,
       N'(111) 111-1111', CONCAT(N'pm', i, N'@plan.local'), 0
FROM k;

-- institutes
;WITH k AS (SELECT TOP (2000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy) SELECT @d, CONCAT(N'IN', i), CONCAT(N'Plan Institute ', RIGHT(CONCAT(N'0000', (i * 31) % 2003), 4)), 1 + (i % 2) FROM k;
DECLARE @firstInstitute int = (SELECT MIN(Id) FROM Diocese.Institute WHERE DioceseId = @d);

-- pastors (roles 6, 11, 12) with person, sacrament and one posting each
;WITH k AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId)
SELECT @d, @firstParish + (i % 20000), CONCAT(N'p9pastor', i, N'@plan.local'), 0x01, CONCAT(N'First', i % 5000), CONCAT(N'Last', (i * 7) % 9973), CASE WHEN i % 10 = 1 THEN 11 WHEN i % 10 = 2 THEN 12 ELSE 6 END FROM k;
INSERT INTO Diocese.Person (UserId, DioceseId, BirthDate, Mobile, InstituteId, MailingSameAsAddress)
SELECT u.Id, @d, DATEADD(day, -(18000 + (u.Id * 13) % 12000), CAST(SYSUTCDATETIME() AS date)), N'5550000', CASE WHEN u.Id % 10 < 3 THEN @firstInstitute + (u.Id % 2000) END, 1
FROM dbo.UserDetails AS u WHERE u.DioceseId = @d AND u.PrimaryRoleId IN (6, 11, 12);
INSERT INTO Diocese.PersonSacrament (UserId, OrdinationDate)
SELECT u.Id, DATEADD(day, -(365 * (1 + u.Id % 55) + (u.Id % 300)), CAST(SYSUTCDATETIME() AS date)) FROM dbo.UserDetails AS u WHERE u.DioceseId = @d AND u.PrimaryRoleId IN (6, 11, 12);
INSERT INTO dbo.PriestHistory (UserId, ParishId, RoleId, DateFrom, DateTo)
SELECT u.Id, u.ParishId, u.PrimaryRoleId, DATEADD(DAY, -(u.Id % 3000), SYSUTCDATETIME()), CASE WHEN u.Id % 5 = 0 THEN NULL ELSE DATEADD(DAY, -(u.Id % 3000) + 200 + (u.Id % 500), SYSUTCDATETIME()) END
FROM dbo.UserDetails AS u WHERE u.DioceseId = @d AND u.PrimaryRoleId IN (6, 11, 12);

-- staff
;WITH k AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId)
SELECT @d, CONCAT(N'p9staff', i, N'@plan.local'), 0x01, CONCAT(N'SFirst', i % 5000), CONCAT(N'SLast', (i * 7) % 9973), 7 FROM k;
INSERT INTO Diocese.Staff (UserId, DioceseId, Code) SELECT u.Id, @d, CONCAT(N'ST', u.Id) FROM dbo.UserDetails AS u WHERE u.DioceseId = @d AND u.PrimaryRoleId = 7;
INSERT INTO Diocese.Person (UserId, DioceseId, BirthDate, Mobile, MailingSameAsAddress)
SELECT u.Id, @d, DATEADD(day, -(8000 + (u.Id * 17) % 12000), CAST(SYSUTCDATETIME() AS date)), N'5551111', 1 FROM dbo.UserDetails AS u WHERE u.DioceseId = @d AND u.PrimaryRoleId = 7;

-- religious men (8) and women (9)
;WITH k AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, ParishId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
SELECT 8 + (i % 2), @d, @firstParish + (i % 20000), CONCAT(N'RFirst', i % 5000), CONCAT(N'RLast', (i * 7) % 9973), DATEADD(day, -(8000 + (i * 19) % 12000), CAST(SYSUTCDATETIME() AS date)), 1, N'5552222', CONCAT(N'p9rel', i, N'@plan.local'),
       N'1 Road', N'Town', N'11111', 1 FROM k;
INSERT INTO dbo.ReligiousPersonSacrament (PersonId) SELECT Id FROM dbo.ReligiousPerson WHERE DioceseId = @d AND Id % 10 = 0;

-- associations (1) and communities (4) with four members each
;WITH k AS (SELECT TOP (5000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn) SELECT @d, CASE WHEN i % 2 = 0 THEN 1 ELSE 4 END, CONCAT(N'Plan Body ', RIGHT(CONCAT(N'0000', (i * 31) % 5003), 4)), '2010-01-01' FROM k;
INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom)
SELECT m.Id, s.UserId, r.RoleId, '2015-01-01'
FROM Diocese.Ministry AS m
CROSS APPLY (VALUES (1), (2), (5), (8)) AS r (RoleId)
CROSS APPLY (SELECT MIN(UserId) + (m.Id * 4 + r.RoleId) % 90000 AS UserId FROM Diocese.Staff WHERE DioceseId = @d) AS s
WHERE m.DioceseId = @d;

-- custom reports: 100,000 with three columns each
;WITH k AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Diocese.CustomReport (DioceseId, TypeId, Name) SELECT @d, 4 + (i % 4), CONCAT(N'Plan Report ', RIGHT(CONCAT(N'000000', (i * 7919) % 100003), 6)) FROM k;
INSERT INTO Diocese.CustomReportColumn (ReportId, ColumnId, SortOrder)
SELECT r.Id, r.TypeId * 100 + c.N, c.N FROM Diocese.CustomReport AS r CROSS APPLY (VALUES (2), (4), (7)) AS c (N) WHERE r.DioceseId = @d;

-- the signed-in role sees people pages (so the dashboard returns birthdays and jubilees)
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@d, 1, 14, 1);

UPDATE STATISTICS dbo.Parish; UPDATE STATISTICS dbo.UserDetails; UPDATE STATISTICS dbo.PriestHistory; UPDATE STATISTICS Diocese.Person; UPDATE STATISTICS Diocese.PersonSacrament;
UPDATE STATISTICS Diocese.Staff; UPDATE STATISTICS dbo.ReligiousPerson; UPDATE STATISTICS Diocese.Ministry; UPDATE STATISTICS Diocese.MinistryMember; UPDATE STATISTICS Diocese.CustomReport;
UPDATE STATISTICS Diocese.CustomReportColumn; UPDATE STATISTICS Diocese.Institute;
SELECT (SELECT COUNT(1) FROM dbo.UserDetails WHERE DioceseId = @d) AS Users, (SELECT COUNT(1) FROM dbo.Parish WHERE DioceseId = @d) AS Parishes, (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE DioceseId = @d) AS Religious,
       (SELECT COUNT(1) FROM dbo.PriestHistory h INNER JOIN dbo.UserDetails u ON u.Id = h.UserId WHERE u.DioceseId = @d) AS Postings, (SELECT COUNT(1) FROM Diocese.CustomReport WHERE DioceseId = @d) AS Reports;

DECLARE @t datetime2(3), @pass int = 1;
DECLARE @res TABLE (Seq int IDENTITY (1, 1), Step nvarchar(100), Ms int);
DECLARE @cols4 nvarchar(max) = N'[402,404,407,408,410,417,430,444,454,455]';
DECLARE @mid int = (SELECT MIN(Id) FROM dbo.Parish WHERE DioceseId = @d AND MainParishId IS NULL) + 10000;
DECLARE @firstReport int = (SELECT MIN(Id) FROM Diocese.CustomReport WHERE DioceseId = @d);
DECLARE @today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @from date = DATEADD(month, -12, @today);

WHILE @pass <= 2
BEGIN
    SET STATISTICS IO ON;

    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Dashboard_Get @DioceseId = @d, @RoleId = 1;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'dashboard (with people)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Dashboard_Get @DioceseId = @d, @RoleId = 99;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'dashboard (role without people pages)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));

    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 1, @DioceseId = @d;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'directory parishes page 1', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 1, @DioceseId = @d, @PageNumber = 1500, @PageSize = 10;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'directory parishes deep page 1500', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 1, @DioceseId = @d, @SortBy = N'city', @SortDescending = 1;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'directory parishes sort city desc', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 1, @DioceseId = @d, @SortBy = N'vicariate';
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'directory parishes sort vicariate (join)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 1, @DioceseId = @d, @Search = N'Plan Parish 0012';
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'directory parishes search', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 2, @DioceseId = @d;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'directory mission parishes page 1', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 2, @DioceseId = @d, @SortBy = N'parish', @PageNumber = 500;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'directory mission parishes sort parish, page 500', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 3, @DioceseId = @d;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'directory associations page 1', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 4, @DioceseId = @d, @PageNumber = 200, @SortDescending = 1;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'directory communities deep page desc', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 5, @DioceseId = @d;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'institutes page 1', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'manageBy', @PageNumber = 150;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'institutes sort manageBy deep page', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 6, @DioceseId = @d;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'institute members page 1 (30,000 members)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 6, @DioceseId = @d, @InstituteId = @firstInstitute, @SortBy = N'institute';
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'institute members one institute', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 7, @DioceseId = @d;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'institutions page 1', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 8, @DioceseId = @d, @FromDate = '2000-01-01', @ToDate = @today;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'pastor transfers whole history, newest first, page 1', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 8, @DioceseId = @d, @FromDate = '2000-01-01', @ToDate = @today, @PageNumber = 5000;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'pastor transfers deep page 5000', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 8, @DioceseId = @d;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'pastor transfers default last 12 months', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 8, @DioceseId = @d, @SortBy = N'pastor', @FromDate = '2000-01-01', @ToDate = @today;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'pastor transfers sort pastor', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 8, @DioceseId = @d, @ParishId = @mid, @FromDate = '2000-01-01', @ToDate = @today;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'pastor transfers one parish', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Report_Manage @ActionId = 9, @DioceseId = @d;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'pastor transfer parish filter (20,000 parishes)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));

    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Manage @ActionId = 5, @DioceseId = @d;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'custom report list page 1 (100,000)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'name', @PageNumber = 5000;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'custom report list sort name deep page', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'type', @SortDescending = 1;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'custom report list sort type', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Manage @ActionId = 5, @DioceseId = @d, @Search = N'Plan Report 0001';
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'custom report list search', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Manage @ActionId = 4, @DioceseId = @d, @Id = @firstReport;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'custom report get by id', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Manage @ActionId = 6, @DioceseId = @d, @TypeId = 4;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'custom report catalogue of a type', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));

    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Run @DioceseId = @d, @TypeId = 4, @Columns = @cols4, @PageSize = 100;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'run Pastor, 10 columns incl. education and formation, page of 100', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Run @DioceseId = @d, @TypeId = 4, @Columns = @cols4, @PageSize = 100, @PageNumber = 900, @SortBy = N'firstName', @SortDescending = 1;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'run Pastor deep page 900 sorted firstName desc', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Run @DioceseId = @d, @TypeId = 4, @Columns = @cols4, @PageSize = 100, @SortBy = N'email';
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'run Pastor sort email', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Run @DioceseId = @d, @TypeId = 4, @Columns = @cols4, @PageSize = 100, @Search = N'First12';
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'run Pastor search prefix', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Run @DioceseId = @d, @TypeId = 5, @Columns = N'[501,503,505,507,508,513,514,516]', @PageSize = 100;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'run Staff page of 100', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Run @DioceseId = @d, @TypeId = 5, @Columns = N'[501,503,505,507,508,513,514,516]', @PageSize = 100, @PageNumber = 900, @SortBy = N'firstName';
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'run Staff deep page 900 sorted firstName', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Run @DioceseId = @d, @TypeId = 6, @Columns = N'[602,604,606,607,612,613,655,656]', @PageSize = 100;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'run Religious Men page of 100', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
    SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_CustomReport_Run @DioceseId = @d, @TypeId = 7, @Columns = N'[702,704,706,707,712,713,755,756]', @PageSize = 100, @PageNumber = 400, @SortBy = N'email', @SortDescending = 1;
    IF @pass = 2 INSERT @res (Step, Ms) VALUES (N'run Religious Women deep page 400 sorted email desc', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));

    SET STATISTICS IO OFF;
    SET @pass += 1;
END

SELECT Seq, Step, Ms FROM @res ORDER BY Seq;
ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Name LIKE N'ZZ Phase9 Plan%') AS LeftOverDioceses, (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'p9%@plan.local') AS LeftOverUsers,
       (SELECT COUNT(*) FROM dbo.Parish WHERE Email LIKE N'p%@plan.local') AS LeftOverParishes, (SELECT COUNT(*) FROM dbo.ReligiousPerson WHERE Email LIKE N'p9rel%') AS LeftOverReligious,
       (SELECT COUNT(*) FROM Diocese.CustomReport WHERE Name LIKE N'Plan Report %') AS LeftOverReports;
