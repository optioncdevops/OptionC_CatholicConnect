-- Diocese.usp_Ministry_ListAll: one page of every ministry body of the diocese, all kinds or one, for the "Ministries" page (menu "Ministries" >
-- "Ministries", feature 50, owner decision O10 of Doc/Migration/OptionCDioceseApi/03-implementation-plan.md). Read only; the bodies are still
-- added, edited and deleted on the page of their kind (usp_Ministry_Manage).
-- Parameters: @DioceseId (the signed-in user's, never from the browser), @Kind NULL = every kind or 1 association, 2 council, 3 commission,
-- 4 community (else THROW 50002), paging @PageNumber / @PageSize, @Search (prefix of the name), @SortBy name (default) | kind | establishedOn | status,
-- @SortDescending. Id is the tie-breaker. Result 1: the page (Id, Kind, Name, EstablishedOn, IsActive, DirectorNames, ActiveMemberCount, the same
-- columns as usp_Ministry_Manage 5 plus Kind); result 2: TotalCount.
-- Index added: IX_Ministry_DioceseId_Name (the default all-kinds list by name). IX_Ministry_DioceseId_Kind_EstablishedOn and
-- UX_Ministry_DioceseId_Kind_Name (script 089) serve the one-kind lists. IX_MinistryMember_MinistryId serves the director names and member counts.
-- Plan check (2026-11-19, development database, 100,000 rolled-back bodies of one diocese, 25,000 per kind): all kinds by name page 1 = 3 reads
-- (seek on IX_Ministry_DioceseId_Name) + count 643 reads, 22 ms; page 2,000 = 352 reads; one kind by date descending = 1,016 reads, 49 ms;
-- a name prefix = 75 reads for the rows of the page. Director names and member counts: 100 reads of MinistryMember per page of 25.
-- Depends on 089. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ministry_DioceseId_Name' AND object_id = OBJECT_ID(N'Diocese.Ministry'))
    CREATE INDEX IX_Ministry_DioceseId_Name ON Diocese.Ministry (DioceseId, Name) INCLUDE (Kind, EstablishedOn, IsActive) WHERE IsDeleted = 0;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Ministry_ListAll
    @DioceseId      int,
    @Kind           tinyint       = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF @Kind IS NOT NULL AND @Kind NOT IN (1, 2, 3, 4)
        THROW 50002, 'Unknown Kind.', 1;

    DECLARE @DirectorRoleId int = 1;
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

    INSERT INTO @Page (Id)
    SELECT g.Id
    FROM Diocese.Ministry AS g
    WHERE g.DioceseId = @DioceseId AND g.IsDeleted = 0
      AND (@Kind IS NULL OR g.Kind = @Kind)
      AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
    ORDER BY CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN g.Kind END ASC,
             CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN g.Kind END DESC,
             CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
             CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
             CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN g.IsActive END ASC,
             CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN g.IsActive END DESC,
             CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
             g.Name ASC,
             g.Id ASC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);

    SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive,
           (SELECT STRING_AGG(LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), N'; ')
            FROM Diocese.MinistryMember AS m
            INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
            WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = @DirectorRoleId) AS DirectorNames,
           (SELECT COUNT(1) FROM Diocese.MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
    FROM @Page AS pg
    INNER JOIN Diocese.Ministry AS g ON g.Id = pg.Id
    ORDER BY pg.RowNo;

    SELECT COUNT(1) AS TotalCount
    FROM Diocese.Ministry AS g
    WHERE g.DioceseId = @DioceseId AND g.IsDeleted = 0
      AND (@Kind IS NULL OR g.Kind = @Kind)
      AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
    OPTION (RECOMPILE);
END
GO
