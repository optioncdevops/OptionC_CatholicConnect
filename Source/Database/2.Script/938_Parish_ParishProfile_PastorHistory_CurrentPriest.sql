-- Pastor History on the Parish page also lists the current priest (QA defect DEF-043, owner decision 2026-12-16).
-- 1 Parish.usp_ParishProfile_PastorHistory (CREATE OR ALTER, version 2 of script 850): the Diocese portal stays the only writer of dbo.PriestHistory, but a priest who
--   was set on the parish without a posting (dbo.Parish.PastorId) was missing. The priest is now one extra row: Id 0, the primary role of the account, DateFrom NULL (the start is not known)
--   and DateTo NULL (still serving). The row is left out when the priest has an open posting (DateTo IS NULL) for this parish, or when the account is deleted.
--   Parameters, whitelist, search and the two result sets are those of version 1; DateFrom can now be NULL. On the default sort a row without a start date counts as
--   the newest. One parish has a handful of rows, so they are collected once and the page and the count are both cut from them.
--   Index: IX_PriestHistory_ParishId_DateFrom (script 082). Tie-breaker: Id, then UserId.
-- Depends on: 850, 013_dbo_Parish.sql, 082_Diocese_Person.sql, 004_dbo_Role.sql, 005_dbo_UserDetails.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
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
    DECLARE @History TABLE (Id int NOT NULL, UserId int NOT NULL, FirstName nvarchar(200) NOT NULL, LastName nvarchar(200) NOT NULL, RoleName nvarchar(200) NOT NULL,
                            DateFrom datetime2(3) NULL, DateTo datetime2(3) NULL, PRIMARY KEY (Id, UserId));

    INSERT INTO @History (Id, UserId, FirstName, LastName, RoleName, DateFrom, DateTo)
    SELECT h.Id, h.UserId, u.FirstName, ISNULL(u.LastName, N''), r.Name, h.DateFrom, h.DateTo
    FROM dbo.PriestHistory AS h
         INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId
         INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
    WHERE h.ParishId = @ParishId
    UNION ALL
    SELECT 0, u.Id, u.FirstName, ISNULL(u.LastName, N''), r.Name, NULL, NULL
    FROM dbo.Parish AS p
         INNER JOIN dbo.UserDetails AS u ON u.Id = p.PastorId AND u.IsDeleted = 0
         INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
    WHERE p.Id = @ParishId
      AND NOT EXISTS (SELECT 1 FROM dbo.PriestHistory AS o WHERE o.ParishId = p.Id AND o.UserId = u.Id AND o.DateTo IS NULL);

    DELETE FROM @History WHERE @SearchPattern IS NOT NULL AND FirstName + N' ' + LastName NOT LIKE @SearchPattern AND RoleName NOT LIKE @SearchPattern;

    SELECT h.Id, h.UserId, LTRIM(RTRIM(h.FirstName + N' ' + h.LastName)) AS Name, h.RoleName, h.DateFrom, h.DateTo
    FROM @History AS h
    ORDER BY CASE WHEN @SortBy = N'pastor' AND @SortDescending = 0 THEN h.FirstName END ASC,
             CASE WHEN @SortBy = N'pastor' AND @SortDescending = 1 THEN h.FirstName END DESC,
             CASE WHEN @SortBy = N'pastor' AND @SortDescending = 0 THEN h.LastName END ASC,
             CASE WHEN @SortBy = N'pastor' AND @SortDescending = 1 THEN h.LastName END DESC,
             CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN h.RoleName END ASC,
             CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN h.RoleName END DESC,
             CASE WHEN @SortBy = N'dateTo' AND @SortDescending = 0 THEN h.DateTo END ASC,
             CASE WHEN @SortBy = N'dateTo' AND @SortDescending = 1 THEN h.DateTo END DESC,
             CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'pastor', N'role', N'dateTo')) AND @SortDescending = 1 THEN ISNULL(h.DateFrom, '99991231') END DESC,
             CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'pastor', N'role', N'dateTo')) AND @SortDescending = 0 THEN ISNULL(h.DateFrom, '99991231') END ASC,
             h.Id DESC, h.UserId
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

    SELECT COUNT(*) AS TotalCount FROM @History;
END
GO
