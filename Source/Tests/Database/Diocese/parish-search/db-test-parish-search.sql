-- Check of 168_Diocese_Parish_SearchAllColumns.sql: the Parish Details list (Diocese.usp_Parish_Manage ActionId 5) finds a parish by every column the grid shows, and the total count
-- matches the rows. Read only: it changes nothing. Run with sqlcmd -C -I -b -i against optionccom_parish after 168 has been applied. Each search prints what to expect; read the two result sets (rows, then the total) after it.
SET NOCOUNT ON;
DECLARE @d int = (SELECT TOP 1 p.DioceseId FROM dbo.Parish AS p WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND p.PastorId IS NOT NULL GROUP BY p.DioceseId ORDER BY COUNT(*) DESC);
DECLARE @id int, @code nvarchar(50), @name nvarchar(250), @patron nvarchar(250), @city nvarchar(100), @vic nvarchar(250), @pastor nvarchar(250), @date varchar(10);
SELECT TOP 1 @id = p.Id, @code = p.Code, @name = p.Name, @patron = p.Patron, @city = p.City, @vic = v.Name,
       @pastor = LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))), @date = CONVERT(varchar(10), p.EstablishedOn, 101)
FROM dbo.Parish AS p
LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId
WHERE p.DioceseId = @d AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND p.Name IS NOT NULL AND p.City IS NOT NULL
ORDER BY p.Id;
PRINT CONCAT('diocese ', @d, ', parish ', @id, ': ', @code, ' | ', @name, ' | ', @patron, ' | ', @vic, ' | ', @pastor, ' | ', @city, ' | ', @date);

DECLARE @terms TABLE (Kind nvarchar(60), Term nvarchar(100));
INSERT INTO @terms VALUES (N'id (code)', @code), (N'name, middle of the text', SUBSTRING(@name, 2, 4)), (N'patron', LEFT(@patron, 5)), (N'vicariate', LEFT(@vic, 4)), (N'pastor first name', LEFT(@pastor, 4)),
                          (N'city', LEFT(@city, 4)), (N'establishment date as shown', @date), (N'nothing matches (expect 0)', N'zzzzqqqq'), (N'a typed % is not a wildcard (expect 0)', N'%');
DECLARE @t nvarchar(100), @k nvarchar(60);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT Kind, Term FROM @terms;
OPEN c; FETCH NEXT FROM c INTO @k, @t;
WHILE @@FETCH_STATUS = 0
BEGIN
    PRINT CONCAT('-- ', @k, ' [', @t, ']: expect the parish "', @code, '" in the first result set (none for the two expect 0 cases); the second result set is the total');
    EXEC Diocese.usp_Parish_Manage @ActionId = 5, @DioceseId = @d, @PageNumber = 1, @PageSize = 5, @Search = @t, @SortBy = N'name', @SortDescending = 0;
    FETCH NEXT FROM c INTO @k, @t;
END
CLOSE c; DEALLOCATE c;
