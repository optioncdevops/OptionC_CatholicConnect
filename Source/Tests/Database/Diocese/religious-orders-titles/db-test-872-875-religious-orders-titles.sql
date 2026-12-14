-- Check of scripts 872 to 875 (Religious Men / Women renamed to Religious Orders Men / Women in the Parish and Diocese menus and the custom report type names, owner requests
-- 2026-12-11). Part 1 reads the menu rows and the procedure texts. Part 2 creates one type 6 and one type 7 custom report in each portal through the procedures, inside a
-- transaction that is rolled back, and reads the list back: the Diocese list returns the new type name, the Parish list finds the reports by the new words. Nothing is kept.
-- Run on the development database after scripts 872 to 875 (connection values only from the user-secrets, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-872-875-religious-orders-titles.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);

-- Part 1: menus and procedure texts
INSERT INTO @Results (Name, Pass)
SELECT N'1 Parish menu 36 and 37 are Religious Orders Men and Religious Orders Women on their old routes',
    CASE WHEN (SELECT COUNT(*) FROM Parish.ModuleFeature WHERE (Id = 36 AND Title = N'Religious Orders Men' AND RoutePath = N'/religious-men')
                                                          OR (Id = 37 AND Title = N'Religious Orders Women' AND RoutePath = N'/religious-women')) = 2 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'2 Diocese menu 15 and 16 are Religious Orders Men and Religious Orders Women on their old routes, under Members (13)',
    CASE WHEN (SELECT COUNT(*) FROM Diocese.ModuleFeature WHERE ParentId = 13 AND ((Id = 15 AND Title = N'Religious Orders Men' AND RoutePath = N'/religious-men')
                                                          OR (Id = 16 AND Title = N'Religious Orders Women' AND RoutePath = N'/religious-women'))) = 2 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'3 Diocese congregation menus 71 and 72 keep their titles',
    CASE WHEN (SELECT COUNT(*) FROM Diocese.ModuleFeature WHERE (Id = 71 AND Title = N'Religious Men Congregations') OR (Id = 72 AND Title = N'Religious Women Congregations')) = 2 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'4 neither custom report procedure still holds the old type words',
    CASE WHEN NOT EXISTS (SELECT 1 FROM sys.sql_modules WHERE object_id IN (OBJECT_ID(N'Diocese.usp_CustomReport_Manage'), OBJECT_ID(N'Parish.usp_CustomReport_Manage'))
                                                       AND (definition LIKE N'%N''Religious Men''%' OR definition LIKE N'%N''Religious Women''%')) THEN 1 ELSE 0 END;

-- Part 2: behaviour, rolled back
DECLARE @DioceseId int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @ParishId int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @DCol6 int = (SELECT TOP (1) Id FROM Diocese.CustomReportColumnCatalog WHERE TypeId = 6 AND IsActive = 1 ORDER BY Id);
DECLARE @DCol7 int = (SELECT TOP (1) Id FROM Diocese.CustomReportColumnCatalog WHERE TypeId = 7 AND IsActive = 1 ORDER BY Id);
DECLARE @PCol6 int = (SELECT TOP (1) Id FROM Parish.CustomReportColumn WHERE ReportType = 6 ORDER BY Id);
DECLARE @PCol7 int = (SELECT TOP (1) Id FROM Parish.CustomReportColumn WHERE ReportType = 7 ORDER BY Id);
DECLARE @R TABLE (Result int NOT NULL);
DECLARE @Json nvarchar(max);
DECLARE @P6 Parish.CustomReportColumnType, @P7 Parish.CustomReportColumnType;
INSERT INTO @P6 (ColumnId, SortOrder) VALUES (@PCol6, 1);
INSERT INTO @P7 (ColumnId, SortOrder) VALUES (@PCol7, 1);
DECLARE @D6 int, @D7 int, @PR6 int, @PR7 int;

BEGIN TRANSACTION;

SET @Json = N'[' + CAST(@DCol6 AS nvarchar(20)) + N']';
INSERT INTO @R EXEC Diocese.usp_CustomReport_Manage @ActionId = 1, @DioceseId = @DioceseId, @TypeId = 6, @Name = N'zz db-test-874 men', @Columns = @Json, @CreatedBy = 1;
SET @D6 = (SELECT MAX(Result) FROM @R); DELETE FROM @R;
SET @Json = N'[' + CAST(@DCol7 AS nvarchar(20)) + N']';
INSERT INTO @R EXEC Diocese.usp_CustomReport_Manage @ActionId = 1, @DioceseId = @DioceseId, @TypeId = 7, @Name = N'zz db-test-874 women', @Columns = @Json, @CreatedBy = 1;
SET @D7 = (SELECT MAX(Result) FROM @R); DELETE FROM @R;
INSERT INTO @R EXEC Parish.usp_CustomReport_Manage @ActionId = 1, @ParishId = @ParishId, @ReportType = 6, @Name = N'zz db-test-875 men', @Columns = @P6, @UserId = 1;
SET @PR6 = (SELECT MAX(Result) FROM @R); DELETE FROM @R;
INSERT INTO @R EXEC Parish.usp_CustomReport_Manage @ActionId = 1, @ParishId = @ParishId, @ReportType = 7, @Name = N'zz db-test-875 women', @Columns = @P7, @UserId = 1;
SET @PR7 = (SELECT MAX(Result) FROM @R); DELETE FROM @R;

INSERT INTO @Results (Name, Pass) SELECT N'5 the four reports were created (ids > 0)', CASE WHEN @D6 > 0 AND @D7 > 0 AND @PR6 > 0 AND @PR7 > 0 THEN 1 ELSE 0 END;

-- The lists return a page and a count (two shapes), so they are printed here: read the TypeName column and the two rows found.
PRINT N'Diocese list (ActionId 5, search "zz db-test-874"): expect TypeName Religious Orders Men and Religious Orders Women';
EXEC Diocese.usp_CustomReport_Manage @ActionId = 5, @DioceseId = @DioceseId, @Search = N'zz db-test-874';
PRINT N'Parish list (ActionId 5, search "Religious Orders"): expect the two zz db-test-875 reports';
EXEC Parish.usp_CustomReport_Manage @ActionId = 5, @ParishId = @ParishId, @Search = N'Religious Orders';

ROLLBACK TRANSACTION;

INSERT INTO @Results (Name, Pass) SELECT N'6 nothing kept after the rollback',
    CASE WHEN NOT EXISTS (SELECT 1 FROM Diocese.CustomReport WHERE Name LIKE N'zz db-test-874%') AND NOT EXISTS (SELECT 1 FROM Parish.CustomReport WHERE Name LIKE N'zz db-test-875%') THEN 1 ELSE 0 END;

SELECT No, Name, CASE Pass WHEN 1 THEN 'PASS' ELSE 'FAIL' END AS Result FROM @Results ORDER BY No;
SELECT SUM(CAST(Pass AS int)) AS Passed, COUNT(*) AS Total FROM @Results;
IF EXISTS (SELECT 1 FROM @Results WHERE Pass = 0) THROW 50000, 'db-test-872-875: a check failed.', 1;
