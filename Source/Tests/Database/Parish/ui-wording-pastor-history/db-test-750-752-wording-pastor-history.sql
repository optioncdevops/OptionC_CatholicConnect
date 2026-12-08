-- Database test of scripts 750 to 752 (2026-12-07, owner decisions): the menu titles (Parish 32 Deanery, 86 Disabled Users, 102 My Ministries; Diocese 9 Deanery) and
-- Parish.usp_ParishProfile_PastorHistory (one page of dbo.PriestHistory for a parish: default newest first, the sort whitelist, the search with escaped wildcards,
-- paging with the total count). The postings are fictional closed rows (dates in 1901 to 1903) added for a parish that has no history, inside ONE transaction that
-- is rolled back at the end: nothing is left behind. The menu checks print Pass / FAIL; the procedure answers two result sets (INSERT ... EXEC cannot take both),
-- so each call is printed under a "MUST" line to be read.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-750-752-wording-pastor-history.sql      (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200));

INSERT #r (CaseName, Expected, Actual) VALUES (N'750: Parish menu 32 title', N'Deanery', (SELECT Title FROM Parish.ModuleFeature WHERE Id = 32));
INSERT #r (CaseName, Expected, Actual) VALUES (N'750: Parish menu 86 title', N'Disabled Users', (SELECT Title FROM Parish.ModuleFeature WHERE Id = 86));
INSERT #r (CaseName, Expected, Actual) VALUES (N'750: Parish menu 102 title', N'My Ministries', (SELECT Title FROM Parish.ModuleFeature WHERE Id = 102));
INSERT #r (CaseName, Expected, Actual) VALUES (N'750: routes unchanged', N'/vicariate|/archived-members|/ministry-groups', (SELECT STRING_AGG(RoutePath, N'|') WITHIN GROUP (ORDER BY Id) FROM Parish.ModuleFeature WHERE Id IN (32, 86, 102)));
INSERT #r (CaseName, Expected, Actual) VALUES (N'751: Diocese menu 9 title and route', N'Deanery|/vicariates', (SELECT Title + N'|' + RoutePath FROM Diocese.ModuleFeature WHERE Id = 9));
INSERT #r (CaseName, Expected, Actual) VALUES (N'752: procedure exists', N'1', CAST(CASE WHEN OBJECT_ID(N'Parish.usp_ParishProfile_PastorHistory', N'P') IS NOT NULL THEN 1 ELSE 0 END AS nvarchar(10)));

DECLARE @ParishId int = (SELECT TOP (1) p.Id FROM dbo.Parish AS p WHERE NOT EXISTS (SELECT 1 FROM dbo.PriestHistory AS h WHERE h.ParishId = p.Id) ORDER BY p.Id);
DECLARE @UserA int = (SELECT TOP (1) Id FROM dbo.UserDetails ORDER BY Id);
DECLARE @UserB int = (SELECT TOP (1) Id FROM dbo.UserDetails WHERE Id > @UserA ORDER BY Id);
INSERT #r (CaseName, Expected, Actual) VALUES (N'setup: a parish without history and two users', N'1', CAST(CASE WHEN @ParishId IS NOT NULL AND @UserA IS NOT NULL AND @UserB IS NOT NULL THEN 1 ELSE 0 END AS nvarchar(10)));

INSERT INTO dbo.PriestHistory (UserId, ParishId, RoleId, DateFrom, DateTo) VALUES
    (@UserA, @ParishId, 6,  '1901-01-01', '1901-12-31'),
    (@UserB, @ParishId, 11, '1902-01-01', '1902-12-31'),
    (@UserA, @ParishId, 12, '1903-01-01', '1903-12-31');
INSERT #r (CaseName, Expected, Actual) VALUES (N'setup: three postings', N'3', (SELECT CAST(COUNT(*) AS nvarchar(10)) FROM dbo.PriestHistory WHERE ParishId = @ParishId));

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM #r ORDER BY Seq;

PRINT N'MUST: default (newest first): 3 rows dated 1903, 1902, 1901; total 3';
EXEC Parish.usp_ParishProfile_PastorHistory @ParishId = @ParishId, @PageNumber = 1, @PageSize = 10, @Search = NULL, @SortBy = NULL, @SortDescending = 1;
PRINT N'MUST: dateFrom ascending, page size 2: rows 1901, 1902; total 3';
EXEC Parish.usp_ParishProfile_PastorHistory @ParishId = @ParishId, @PageNumber = 1, @PageSize = 2, @Search = NULL, @SortBy = N'dateFrom', @SortDescending = 0;
PRINT N'MUST: page 2 of the same: row 1903; total 3';
EXEC Parish.usp_ParishProfile_PastorHistory @ParishId = @ParishId, @PageNumber = 2, @PageSize = 2, @Search = NULL, @SortBy = N'dateFrom', @SortDescending = 0;
PRINT N'MUST: role ascending: Assistant Pastor, Associate Pastor, Pastor; total 3';
EXEC Parish.usp_ParishProfile_PastorHistory @ParishId = @ParishId, @PageNumber = 1, @PageSize = 10, @Search = NULL, @SortBy = N'role', @SortDescending = 0;
PRINT N'MUST: search "associate": 1 row (1902); total 1';
EXEC Parish.usp_ParishProfile_PastorHistory @ParishId = @ParishId, @PageNumber = 1, @PageSize = 10, @Search = N'associate', @SortBy = NULL, @SortDescending = 1;
PRINT N'MUST: search "%" (a literal, escaped): 0 rows; total 0';
EXEC Parish.usp_ParishProfile_PastorHistory @ParishId = @ParishId, @PageNumber = 1, @PageSize = 10, @Search = N'%', @SortBy = NULL, @SortDescending = 1;
PRINT N'MUST: unknown sort key falls back to the default (1903 first); total 3';
EXEC Parish.usp_ParishProfile_PastorHistory @ParishId = @ParishId, @PageNumber = 1, @PageSize = 10, @Search = NULL, @SortBy = N'nope', @SortDescending = 1;

ROLLBACK TRANSACTION;
