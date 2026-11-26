-- Check of scripts 490 to 496 (ParishAcutis lists searched on every column the grid shows): Diocese Details and its users, Parish Details and its users, User Details, the User Rights pickers,
-- Data Acquisition, Liturgy Calendar, CFR Sync. Read only: it changes nothing. Run with sqlcmd -C -I -b -i against optionccom_parish after 490 to 496 have been applied.
-- Each search prints what to expect; read the result sets (rows, then the total) after it. A term that is not at the start of a name must still find the row.
SET NOCOUNT ON;

DECLARE @did int, @dcode nvarchar(50), @dname nvarchar(250), @dcity nvarchar(100), @dmail nvarchar(255), @dstart varchar(10);
SELECT TOP 1 @did = d.Id, @dcode = d.Code, @dname = d.Name, @dcity = d.City, @dmail = d.Email, @dstart = CONVERT(varchar(10), d.StartedOn, 101)
FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND d.City IS NOT NULL AND d.Email IS NOT NULL AND d.StartedOn IS NOT NULL ORDER BY d.Id;
PRINT CONCAT('-- 490 Diocese ', @did, ': ', @dname, ' | ', @dcode, ' | ', @dcity, ' | ', @dmail, ' | ', @dstart);
DECLARE @dt TABLE (Term nvarchar(100));
INSERT INTO @dt VALUES (SUBSTRING(@dname, 2, 4)), (@dcity), (@dmail), (@dstart), (N'zzzzqqqq'), (N'%');
DECLARE @t nvarchar(100);
DECLARE c1 CURSOR LOCAL FAST_FORWARD FOR SELECT Term FROM @dt;
OPEN c1; FETCH NEXT FROM c1 INTO @t;
WHILE @@FETCH_STATUS = 0
BEGIN
    PRINT CONCAT('-- diocese list [', @t, ']: expect diocese ', @did, ' (none for zzzzqqqq and %)');
    EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5, @Search = @t, @SortBy = N'name', @SortDescending = 0;
    FETCH NEXT FROM c1 INTO @t;
END
CLOSE c1; DEALLOCATE c1;

DECLARE @pid int, @pname nvarchar(250), @pdiocese nvarchar(250);
SELECT TOP 1 @pid = p.Id, @pname = p.Name, @pdiocese = d.Name FROM dbo.Parish AS p INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 ORDER BY p.Id;
PRINT CONCAT('-- 491 Parish ', @pid, ': ', @pname, ' | diocese ', @pdiocese);
PRINT '-- parish list by the middle of the name: expect the parish';
DECLARE @pt nvarchar(100) = SUBSTRING(@pname, 2, 4);
EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5, @Search = @pt, @SortBy = N'name', @SortDescending = 0;
PRINT '-- parish list by the diocese name: expect parishes of that diocese';
EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5, @Search = @pdiocese, @SortBy = N'code', @SortDescending = 0;
PRINT '-- users of the diocese by the word Active: expect the active accounts';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 7, @Id = @did, @PageNumber = 1, @PageSize = 5, @Search = N'Active', @SortBy = N'role', @SortDescending = 0;
PRINT '-- users of the parish by the word Yes: expect locked or administrator accounts, if any';
EXEC ParishAcutis.usp_Parish_Manage @ActionId = 7, @Id = @pid, @PageNumber = 1, @PageSize = 5, @Search = N'Yes', @SortBy = N'email', @SortDescending = 0;

PRINT '-- 492 Acutis users by the word Inactive and by a middle part of an email';
EXEC ParishAcutis.usp_User_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5, @Search = N'Inactive', @SortBy = N'name', @SortDescending = 0;
EXEC ParishAcutis.usp_User_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5, @Search = N'@', @SortBy = N'role', @SortDescending = 0;

PRINT '-- 493 pickers: parish by the diocese name (ActionId 5), diocese by the middle of the name (ActionId 4)';
EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5, @Search = @pdiocese;
DECLARE @dm nvarchar(100) = SUBSTRING(@dname, 2, 4);
EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 4, @PageNumber = 1, @PageSize = 5, @Search = @dm;

PRINT '-- 494 Data Acquisition: states by the country name (3), roles by the word Yes (System) (1), countries by the middle of a name (3)';
DECLARE @cn nvarchar(60) = (SELECT TOP 1 c.Name FROM dbo.Country AS c INNER JOIN dbo.State AS s ON s.CountryId = c.Id ORDER BY c.Id);
EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 4, @PageNumber = 1, @PageSize = 5, @Search = @cn, @SortBy = N'name', @SortDescending = 0;
EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 1, @PageNumber = 1, @PageSize = 5, @Search = N'Yes', @SortBy = N'name', @SortDescending = 0;
DECLARE @cm nvarchar(60) = SUBSTRING(@cn, 2, 3);
EXEC ParishAcutis.usp_SupportData_Manage @ActionId = 5, @SupportDataId = 3, @PageNumber = 1, @PageSize = 5, @Search = @cm, @SortBy = N'name', @SortDescending = 0;

PRINT '-- 495 Liturgy Calendar: by a date as shown (MM/DD/YYYY) and by the middle of a title';
DECLARE @ld varchar(10), @lt nvarchar(100);
SELECT TOP 1 @ld = CONVERT(varchar(10), r.LiturgyDate, 101), @lt = SUBSTRING(r.LiturgyTitle, 3, 5) FROM ParishAcutis.LiturgyReading AS r WHERE r.IsDeleted = 0 ORDER BY r.LiturgyId;
EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5, @Search = @ld, @SortBy = N'date', @SortDescending = 0;
EXEC ParishAcutis.usp_LiturgyReading_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5, @Search = @lt, @SortBy = N'title', @SortDescending = 0;

PRINT '-- 496 CFR Sync (both kinds): by the word Not Synced and by the word User';
EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 2, @Kind = 1, @PageNumber = 1, @PageSize = 5, @Search = N'Not Synced', @SortBy = N'DisplayName', @SortDescending = 0;
EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 2, @Kind = 2, @PageNumber = 1, @PageSize = 5, @Search = N'User', @SortBy = N'DisplayName', @SortDescending = 0;
