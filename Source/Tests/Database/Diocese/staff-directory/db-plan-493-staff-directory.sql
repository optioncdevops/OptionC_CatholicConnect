-- Plan check of Diocese.usp_Staff_Manage ActionId 5 (script 493, the staff directory) on the data that is there: the diocese with the most diocese-portal accounts, every sort key, a deep
-- page and the searches. Writes nothing. Prints the elapsed milliseconds of each call and the indexes the list used. Run: sqlcmd -S <server> -d <database> -C -I -b -i db-plan-493-staff-directory.sql
SET NOCOUNT ON;
DECLARE @d int = (SELECT TOP 1 DioceseId FROM dbo.UserDetails WHERE ParishId IS NULL AND HasDiocesePortalAccess = 1 AND IsDeleted = 0 GROUP BY DioceseId ORDER BY COUNT(*) DESC, DioceseId);
SELECT @d AS DioceseId, COUNT(*) AS DiocesePortalAccounts,
       (SELECT COUNT(*) FROM dbo.UserDetails WHERE ParishId IS NULL AND HasDiocesePortalAccess = 1 AND IsDeleted = 0) AS AllDiocesePortalAccounts
FROM dbo.UserDetails WHERE DioceseId = @d AND ParishId IS NULL AND HasDiocesePortalAccess = 1 AND IsDeleted = 0;

DECLARE @t datetime2(3);
DECLARE @res TABLE (Step nvarchar(80), Ms int);

SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 10;
INSERT @res VALUES (N'default sort (firstName), page 1 (includes compile)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageNumber = 10, @PageSize = 10;
INSERT @res VALUES (N'default sort, page 10 (the last pages)', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'code';
INSERT @res VALUES (N'sort code', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'lastName', @SortDescending = 1;
INSERT @res VALUES (N'sort lastName desc', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'mobile';
INSERT @res VALUES (N'sort mobile', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'email';
INSERT @res VALUES (N'sort email', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'isActive';
INSERT @res VALUES (N'sort isActive', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'role', @SortDescending = 1;
INSERT @res VALUES (N'sort role desc', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @Search = N'A';
INSERT @res VALUES (N'prefix search A', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @Search = N'Staff';
INSERT @res VALUES (N'search by role name Staff', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SET @t = SYSUTCDATETIME(); EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @Search = N'zzzz-no-match';
INSERT @res VALUES (N'search with no match', DATEDIFF(MILLISECOND, @t, SYSUTCDATETIME()));
SELECT Step, Ms FROM @res;

-- The plan of the page query: expect a seek on IX_UserDetails_DioceseUsers (the filtered index of the diocese-portal accounts) and seeks on PK_Staff, PK_Person and PK_Role.
SET STATISTICS IO ON;
SET STATISTICS XML ON;
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 10, @SortBy = N'role', @Search = N'S';
SET STATISTICS XML OFF;
SET STATISTICS IO OFF;
