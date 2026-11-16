-- The family statistics and the ministry reports of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 13.6, 13.11, 13.13 and 13.16, phase 13 step C,
-- decisions P74 and P77). Replaces the legacy [Parish].[GetFamilyStatisticsSupportData] (a recursive CTE of the years that failed past 100 years and returned
-- nothing without an establishment date), [Parish].[GetFamilyStatistics] (the year never reached it, the transfers of every year summed into each month by the
-- month name, CONVERT on every predicate, a temp table filled by the helper procedure dbo.GetTwelveMonths), [Parish].[GetTagReportSupportData] (the commission
-- names under the wrong column), [Parish].[GetTagReportData] (the parish filter commented out: every parish's association members) and
-- [Parish].[GetCustomReportParishMinistries] (the heads joined with STUFF ... FOR XML, the dates as text); all of them were called by anonymous controllers with
-- the parish of the browser.
--
-- Parish.usp_Report_FamilyStatistics: @ActionId, in ascending order with no gaps; @ParishId is the token's.
--   1 = options (DefaultNumber.One)        two result sets: the years from the earliest of the parish's start date, its establishment date and the first family
--                                          registration (not before 1800) to this year, latest first; the churches: the parish itself first (its families
--                                          without a mission parish), then its live mission parishes by name
--   2 = statistics (Two)                   @Year and @ChurchId (NULL = every family of the parish, the parish's own id = the families without a mission parish, a
--                                          mission parish id = its families): two result sets, the church row (ChurchName, NULL for all; no row when @ChurchId is
--                                          neither the parish nor one of its live mission parishes), then one row per month of the year that has started (UTC):
--                                          NewFamilies registered in the month, ActiveFamilies active at the month's end (registered by then, not deleted by then,
--                                          active or made inactive after it), InactiveFamilies made inactive in the month (and still inactive), DeletedFamilies
--                                          deleted in the month, TransferredFamilies moved to another parish in the month (Parish.FamilyTransfer from this parish).
--                                          A family moved here keeps its registration date, so it counts as new in the month it was first registered.
--
-- Parish.usp_Report_Ministry: @ActionId, in ascending order with no gaps; @ParishId is the token's; @Kind is a ministry kind (1 association, 2 council,
--   4 community, the kinds of Parish.vw_Ministry).
--   1 = ministries of a kind (One)         the live ministries of @Kind (Id, Name) by name: the Ministry select of the ministry member report
--   2 = ministry members (Two)             one page of the live members of the live ministries of @Kind, all of them or one (@MinistryId): the ministry, the person
--                                          ("Last, First" of the member, the religious person or the pastor), the person type, the role, the dates of joining and
--                                          exit, the status (1 Active, 2 Inactive, 3 Exit); search: the prefix of the person's last or first name or of the
--                                          ministry name; sort ministryName (default: the ministry, the role order, the person), name, role, status, dateFrom;
--                                          then the total count
--   3 = ministries with heads (Three)      one page of the live ministries of @Kind, or of every kind when @Kind is NULL: the kind, the name, the active directors
--                                          (management role 1, "Last, First" joined with "; "), the establishment date, the status and the active member count;
--                                          search: the prefix of the name; sort kind (default: the kind, then the name), name, establishedOn, status; then the
--                                          total count
--
-- Depends on: 013_dbo_Parish.sql, 064_Parish_People.sql, 072_dbo_ReligiousPerson.sql, 073_dbo_ManagementRole.sql, 100_Parish_MinistryTables.sql. Safe to run
--   more than once. Run with sqlcmd -I.
-- Indexes: IX_Family_Statistics (ParishId, RegisteredOn) with the status and deletion columns (deleted families included), IX_FamilyTransfer_FromParish
--   (FromParishId, TransferredAt); the others relied on: IX_Parish_MainParishId, IX_{Association,Council,Community}_List, IX_{...}Member_{...}Id,
--   PK_ManagementRole.
-- Row checks (2026-11-15, check_107, rolled back): the years from the start date to this year and the parish before its mission; a year of four families (new,
--   made inactive, deleted, transferred) gives the expected twelve months for all, for the main parish only and for the mission; another parish as the church
--   answers two empty sets; this year answers the months started; the members of another parish's association are not listed; the heads and the counts of
--   ministries of two kinds.
-- Plan check (2026-11-15, on a scratch copy of the schema built from scripts 001 to 107 on a local SQL Server 2022, because the development server did not
--   answer; one parish with 20,000 families over ten years, 2,000 transfers out, 20,000 members and 50 associations holding 100,000 members, inserted and
--   rolled back): the options 8 reads; the statistics of a year 804 to 924 reads of Parish.Family (one seek per month) and 23 of Parish.FamilyTransfer, 87 to
--   241 ms; the members of every association page 1 923 + 442 reads, 650 to 990 ms (all 100,000 rows sorted by the ministry, the role and the name; a parish
--   holds a few hundred); one association page 1 34 ms and at the export size (2,000 rows) 28 ms; a prefix search 443 to 819 ms; the ministries of every kind
--   page 1 217 ms (the test gave each association 667 directors, which the first version's STRING_AGG over nvarchar(4000) refused: the names are now
--   nvarchar(max)).

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.Family') AND name = N'IX_Family_Statistics')
BEGIN
    CREATE INDEX IX_Family_Statistics ON Parish.Family (ParishId, RegisteredOn) INCLUDE (MissionParishId, IsActive, InactiveOn, IsDeleted, DeletedAt);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.FamilyTransfer') AND name = N'IX_FamilyTransfer_FromParish')
BEGIN
    CREATE INDEX IX_FamilyTransfer_FromParish ON Parish.FamilyTransfer (FromParishId, TransferredAt) INCLUDE (FromMissionParishId);
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Report_FamilyStatistics
    @ActionId int,
    @ParishId int,
    @Year     int = NULL,
    @ChurchId int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @FirstYearMin int = 1800;

    IF @ActionId = 1
    BEGIN
        DECLARE @FirstYear int, @StartYear int;
        SELECT @StartYear = YEAR(CASE WHEN p.StartedOn < p.EstablishedOn THEN p.StartedOn ELSE p.EstablishedOn END)
        FROM dbo.Parish AS p
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;

        SET @FirstYear = (SELECT YEAR(MIN(f.RegisteredOn)) FROM Parish.Family AS f WHERE f.ParishId = @ParishId);
        SET @FirstYear = CASE WHEN @FirstYear IS NULL OR @FirstYear > ISNULL(@StartYear, YEAR(@Today)) THEN ISNULL(@StartYear, YEAR(@Today)) ELSE @FirstYear END;
        SET @FirstYear = CASE WHEN @FirstYear < @FirstYearMin THEN @FirstYearMin WHEN @FirstYear > YEAR(@Today) THEN YEAR(@Today) ELSE @FirstYear END;

        -- The years without recursion: a tally of 1,000 numbers covers 1800 to this year.
        SELECT YEAR(@Today) - t.n AS [Year]
        FROM (SELECT a.d * 100 + b.d * 10 + c.d AS n
              FROM (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS a (d)
                   CROSS JOIN (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS b (d)
                   CROSS JOIN (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS c (d)) AS t
        WHERE @StartYear IS NOT NULL AND t.n <= YEAR(@Today) - @FirstYear
        ORDER BY [Year] DESC;

        SELECT c.Id, c.Name
        FROM (SELECT p.Id, p.Name, 0 AS SortGroup FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0
              UNION ALL
              SELECT mp.Id, mp.Name, 1 AS SortGroup FROM dbo.Parish AS mp WHERE mp.MainParishId = @ParishId AND mp.IsDeleted = 0) AS c
        ORDER BY c.SortGroup, c.Name, c.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @Known bit = 0, @ChurchName nvarchar(250) = NULL;
        IF @ChurchId IS NULL
            SET @Known = 1;
        ELSE
            SELECT @Known = 1, @ChurchName = p.Name
            FROM dbo.Parish AS p
            WHERE p.Id = @ChurchId AND p.IsDeleted = 0 AND (p.Id = @ParishId OR p.MainParishId = @ParishId);

        IF @Known = 0 OR @Year IS NULL
        BEGIN
            SELECT CAST(NULL AS nvarchar(250)) AS ChurchName WHERE 1 = 0;
            SELECT CAST(NULL AS int) AS MonthNumber WHERE 1 = 0;
            RETURN;
        END

        SELECT @ChurchName AS ChurchName;

        DECLARE @YearStart date = DATEFROMPARTS(@Year, 1, 1);
        DECLARE @NextYear date = DATEADD(YEAR, 1, @YearStart);
        DECLARE @MainOnly bit = CASE WHEN @ChurchId = @ParishId THEN 1 ELSE 0 END;
        DECLARE @MissionId int = CASE WHEN @ChurchId <> @ParishId THEN @ChurchId END;
        DECLARE @Months TABLE (MonthNumber int NOT NULL PRIMARY KEY, MonthStart date NOT NULL, NextStart date NOT NULL, MonthStartAt datetime2(3) NOT NULL,
                               NextStartAt datetime2(3) NOT NULL);

        INSERT INTO @Months (MonthNumber, MonthStart, NextStart, MonthStartAt, NextStartAt)
        SELECT v.MonthNumber, DATEADD(MONTH, v.MonthNumber - 1, @YearStart), DATEADD(MONTH, v.MonthNumber, @YearStart),
               CAST(DATEADD(MONTH, v.MonthNumber - 1, @YearStart) AS datetime2(3)), CAST(DATEADD(MONTH, v.MonthNumber, @YearStart) AS datetime2(3))
        FROM (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10), (11), (12)) AS v (MonthNumber)
        WHERE DATEADD(MONTH, v.MonthNumber - 1, @YearStart) <= @Today;

        ;WITH Families AS
        (
            SELECT f.RegisteredOn, f.IsActive, f.InactiveOn, f.IsDeleted, f.DeletedAt
            FROM Parish.Family AS f
            WHERE f.ParishId = @ParishId AND f.RegisteredOn < @NextYear
              AND (@ChurchId IS NULL OR (@MainOnly = 1 AND f.MissionParishId IS NULL) OR f.MissionParishId = @MissionId)
        ),
        FamilyCounts AS
        (
            SELECT mo.MonthNumber,
                   SUM(CASE WHEN f.RegisteredOn >= mo.MonthStart AND f.RegisteredOn < mo.NextStart THEN 1 ELSE 0 END) AS NewFamilies,
                   SUM(CASE WHEN f.RegisteredOn < mo.NextStart AND (f.IsDeleted = 0 OR f.DeletedAt >= mo.NextStartAt) AND (f.IsActive = 1 OR f.InactiveOn >= mo.NextStart)
                            THEN 1 ELSE 0 END) AS ActiveFamilies,
                   SUM(CASE WHEN f.IsActive = 0 AND f.InactiveOn >= mo.MonthStart AND f.InactiveOn < mo.NextStart THEN 1 ELSE 0 END) AS InactiveFamilies,
                   SUM(CASE WHEN f.IsDeleted = 1 AND f.DeletedAt >= mo.MonthStartAt AND f.DeletedAt < mo.NextStartAt THEN 1 ELSE 0 END) AS DeletedFamilies
            FROM @Months AS mo
                 LEFT JOIN Families AS f ON f.RegisteredOn < mo.NextStart
            GROUP BY mo.MonthNumber
        ),
        TransferCounts AS
        (
            SELECT mo.MonthNumber, COUNT(t.Id) AS TransferredFamilies
            FROM @Months AS mo
                 INNER JOIN Parish.FamilyTransfer AS t ON t.TransferredAt >= mo.MonthStartAt AND t.TransferredAt < mo.NextStartAt
            WHERE t.FromParishId = @ParishId
              AND (@ChurchId IS NULL OR (@MainOnly = 1 AND t.FromMissionParishId IS NULL) OR t.FromMissionParishId = @MissionId)
            GROUP BY mo.MonthNumber
        )
        SELECT mo.MonthNumber, ISNULL(fc.NewFamilies, 0) AS NewFamilies, ISNULL(fc.ActiveFamilies, 0) AS ActiveFamilies,
               ISNULL(fc.InactiveFamilies, 0) AS InactiveFamilies, ISNULL(fc.DeletedFamilies, 0) AS DeletedFamilies,
               ISNULL(tc.TransferredFamilies, 0) AS TransferredFamilies
        FROM @Months AS mo
             LEFT JOIN FamilyCounts AS fc ON fc.MonthNumber = mo.MonthNumber
             LEFT JOIN TransferCounts AS tc ON tc.MonthNumber = mo.MonthNumber
        ORDER BY mo.MonthNumber
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Report_FamilyStatistics: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Report_Ministry
    @ActionId       int,
    @ParishId       int,
    @Kind           tinyint       = NULL,
    @MinistryId     int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @DirectorRoleId int = 1;
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

    IF @ActionId = 1
    BEGIN
        SELECT g.Id, g.Name
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0
        ORDER BY g.Name, g.Id
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Parish.vw_MinistryMember AS m
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND m.Kind = @Kind AND g.IsDeleted = 0 AND m.IsDeleted = 0
          AND (@MinistryId IS NULL OR (g.Id = @MinistryId AND m.MinistryId = @MinistryId))
          AND (@Search IS NULL OR g.Name LIKE @Search + N'%' OR pm.LastName LIKE @Search + N'%' OR pm.FirstName LIKE @Search + N'%'
               OR rp.LastName LIKE @Search + N'%' OR rp.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) END DESC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN mr.SortOrder END ASC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN mr.SortOrder END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN m.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN m.Status END DESC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN m.DateFrom END ASC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 1 THEN m.DateFrom END DESC,
                 CASE WHEN @SortBy = N'ministryName' AND @SortDescending = 1 THEN g.Name END DESC,
                 g.Name ASC,
                 g.Id ASC,
                 mr.SortOrder ASC,
                 COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, g.Id AS MinistryId, g.Name AS MinistryName,
               COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS PersonName,
               r.Name AS PersonTypeName, mr.Name AS ManagementRoleName, m.DateFrom, m.DateTo, m.Status
        FROM @Page AS pg
             INNER JOIN Parish.vw_MinistryMember AS m ON m.Id = pg.Id AND m.Kind = @Kind
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId AND g.Kind = @Kind
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             INNER JOIN dbo.Role AS r ON r.Id = m.PersonType
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        ORDER BY pg.RowNo
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.vw_MinistryMember AS m
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND m.Kind = @Kind AND g.IsDeleted = 0 AND m.IsDeleted = 0
          AND (@MinistryId IS NULL OR (g.Id = @MinistryId AND m.MinistryId = @MinistryId))
          AND (@Search IS NULL OR g.Name LIKE @Search + N'%' OR pm.LastName LIKE @Search + N'%' OR pm.FirstName LIKE @Search + N'%'
               OR rp.LastName LIKE @Search + N'%' OR rp.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        INSERT INTO @Page (Id)
        SELECT g.Id
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.IsDeleted = 0
          AND (@Kind IS NULL OR g.Kind = @Kind)
          AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN g.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN g.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN g.IsActive END DESC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN g.Kind END DESC,
                 g.Kind ASC,
                 g.Name ASC,
                 g.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT g.Id, g.Kind, g.Name,
               (SELECT STRING_AGG(CAST(COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS nvarchar(max)), N'; ')
                FROM Parish.vw_MinistryMember AS m
                     LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.MinistryId = g.Id AND m.Kind = g.Kind AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = @DirectorRoleId) AS DirectorNames,
               g.EstablishedOn, g.IsActive,
               (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS m WHERE m.MinistryId = g.Id AND m.Kind = g.Kind AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
        FROM @Page AS pg
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.IsDeleted = 0
          AND (@Kind IS NULL OR g.Kind = @Kind)
          AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Report_Ministry: unknown @ActionId.', 1;
END
GO
