-- Pastor History on the Parish page (owner decision 2026-12-07): the postings of priests to the signed-in user's parish, newest first, paged on the server.
-- 1 Parish.usp_ParishProfile_PastorHistory (new, CREATE OR ALTER; one purpose, so no @ActionId): reads dbo.PriestHistory (written by the Diocese portal: priest
--   create, Pastor Transfer) for one parish. No table, column or index is added.
--   Parameters: @ParishId (from the token, never the request), the paging of PagedQueryDTO: @PageNumber, @PageSize, @Search (contains, on the priest's name and the
--     role name; the LIKE wildcards of the text are escaped), @SortBy (whitelist: 'pastor', 'role', 'dateTo'; anything else, or NULL, sorts on 'dateFrom'),
--     @SortDescending (1 = newest first for the default sort).
--   Result set 1: the page (Id, UserId, Name, RoleName, DateFrom, DateTo; DateTo NULL = still serving). A deleted account is still listed: it is history.
--   Result set 2: the total count of the filtered rows.
--   Index: IX_PriestHistory_ParishId_DateFrom (script 082: ParishId, DateFrom INCLUDE UserId, RoleId, DateTo) serves the filter and the default order; the
--   page is cut on the posting ids first, then the names are joined for the page only. Tie-breaker: h.Id.
-- Safe to run more than once. Run with sqlcmd -I.
-- Depends on: 082_Diocese_Person.sql (dbo.PriestHistory), 004_dbo_Role.sql, 005_dbo_UserDetails.sql.
CREATE OR ALTER PROCEDURE Parish.usp_ParishProfile_PastorHistory
    @ParishId       int,
    @PageNumber     int           = 1,
    @PageSize       int           = 20,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 1
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

    IF @SearchPattern IS NULL AND (@SortBy IS NULL OR @SortBy NOT IN (N'pastor', N'role', N'dateTo'))
        -- The default page: the postings of the parish by start date, from the index alone.
        INSERT INTO @Page (Id)
        SELECT h.Id
        FROM dbo.PriestHistory AS h
        WHERE h.ParishId = @ParishId
        ORDER BY CASE WHEN @SortDescending = 1 THEN h.DateFrom END DESC,
                 CASE WHEN @SortDescending = 0 THEN h.DateFrom END ASC,
                 h.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
    ELSE
        INSERT INTO @Page (Id)
        SELECT h.Id
        FROM dbo.PriestHistory AS h
             INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId
             INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
        WHERE h.ParishId = @ParishId
          AND (@SearchPattern IS NULL OR u.FirstName + N' ' + ISNULL(u.LastName, N'') LIKE @SearchPattern OR r.Name LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'pastor' AND @SortDescending = 0 THEN u.FirstName END ASC,
                 CASE WHEN @SortBy = N'pastor' AND @SortDescending = 1 THEN u.FirstName END DESC,
                 CASE WHEN @SortBy = N'pastor' AND @SortDescending = 0 THEN u.LastName END ASC,
                 CASE WHEN @SortBy = N'pastor' AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN r.Name END ASC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN r.Name END DESC,
                 CASE WHEN @SortBy = N'dateTo' AND @SortDescending = 0 THEN h.DateTo END ASC,
                 CASE WHEN @SortBy = N'dateTo' AND @SortDescending = 1 THEN h.DateTo END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'pastor', N'role', N'dateTo')) AND @SortDescending = 1 THEN h.DateFrom END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'pastor', N'role', N'dateTo')) AND @SortDescending = 0 THEN h.DateFrom END ASC,
                 h.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

    SELECT h.Id, h.UserId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, r.Name AS RoleName, h.DateFrom, h.DateTo
    FROM @Page AS p
         INNER JOIN dbo.PriestHistory AS h ON h.Id = p.Id
         INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId
         INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
    ORDER BY p.RowNo;

    SELECT COUNT(*) AS TotalCount
    FROM dbo.PriestHistory AS h
         INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId
         INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
    WHERE h.ParishId = @ParishId
      AND (@SearchPattern IS NULL OR u.FirstName + N' ' + ISNULL(u.LastName, N'') LIKE @SearchPattern OR r.Name LIKE @SearchPattern)
    OPTION (RECOMPILE);
END
GO
