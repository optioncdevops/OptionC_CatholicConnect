-- Prayer & Faith (Parish): the Recorded Homilies of the member Livestream & Videos tab follow the Sort Order of the video (defect DEF-093, PMS-633).
-- Why: the homilies of Parish.usp_Livestream_Get were ordered by PublishedOn and Id only, so the Sort Order the admin saved on a video had no effect (the Faith Formation Videos already used it).
-- Change: the homilies select (Kind = 1) is ordered by v.SortOrder, then v.PublishedOn DESC, v.Id DESC (the same rule as the formation videos). The rest of the live definition is patched in place; re-runnable.
-- Only for the Parish database (optionccom_parish). Depends on 858 and 927. Run with sqlcmd -C -I -b -d optionccom_parish. Check: Source/Tests/Database/Parish/prayer/db-test-928-livestream-homilies-sort-order.sql.
SET NOCOUNT ON;
GO

DECLARE @Definition nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_Livestream_Get'));

IF @Definition IS NULL
    THROW 50001, 'Parish.usp_Livestream_Get does not exist: run 858 first.', 1;

DECLARE @Old nvarchar(300) = N'WHERE v.ParishId = @ParishId AND v.IsDeleted = 0 AND v.Kind = 1' + CHAR(13) + CHAR(10) + N'    ORDER BY v.PublishedOn DESC, v.Id DESC;',
        @New nvarchar(300) = N'WHERE v.ParishId = @ParishId AND v.IsDeleted = 0 AND v.Kind = 1' + CHAR(13) + CHAR(10) + N'    ORDER BY v.SortOrder, v.PublishedOn DESC, v.Id DESC;';

IF CHARINDEX(@Old, @Definition) > 0
BEGIN
    SET @Definition = REPLACE(@Definition, @Old, @New);
    SET @Definition = N'ALTER ' + SUBSTRING(@Definition, CHARINDEX(N'PROCEDURE', @Definition), LEN(@Definition));

    EXEC sys.sp_executesql @Definition;
END
ELSE IF @Definition NOT LIKE N'%Kind = 1%ORDER BY v.SortOrder, v.PublishedOn DESC, v.Id DESC%'
    THROW 50002, 'The homilies select of Parish.usp_Livestream_Get is not the expected text: check 858 before running this script.', 1;
GO