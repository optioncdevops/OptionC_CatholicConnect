-- =============================================================================================================
-- Script      : Parish_PrayerContent_909_911_912_944_Combined.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : One script for a server that has 858 but not 909, 911, 912 and 944 (for example the QA server). It is those four merged, with the same result as running them in number order:
--               DEF-089 the search box of the admin Novenas and Reading Plans lists matches what the lists show (title, prayer text or description, start and end date, status Active / Inactive);
--               DEF-085 the search box of the Adoration Hours list matches what the grid shows (location, "Parish Chapel" for no location, the time as shown, the date), and a search of one or two digits
--               means the start hour only (15 finds the 3 PM row, not every row of the 15th), a longer term still matches the date;
--               DEF-083 the same hour of the same date can be added for a second location ("These adoration hours already exist" only when the same location holds it).
-- Objects     :
--   Parish.AdorationHour              index UX_AdorationHour_Slot rebuilt on (ParishId, AdorationDate, StartHour, Location) WHERE IsDeleted = 0, only when it still has the old three columns (no row changes).
--   Parish.usp_AdorationHour_Manage   replaced once with the final text: 858 + the list search of 911 + the per-location check of 912 + the hour-number search of 944; same parameters, ActionIds, result shapes.
--   Parish.usp_ParishNovena_Manage    replaced with the text of 909 (858 + the list search); same parameters, ActionIds, result shapes.
--   Parish.usp_ParishReadingPlan_Manage replaced with the text of 909 (858 + the list search); same parameters, ActionIds, result shapes.
-- Indexes     : UX_AdorationHour_Slot as above.
-- Plan check  : not run at 100,000 rows (every list is limited to one parish, a few dozen rows).
-- Depends on  : 858_Parish_Prayer_Combined.sql (the tables and the first procedures). Do NOT run 909, 911 or 912 alone after this: each puts an older procedure text back.
--               The original files 909, 911, 912 and 944 stay in Source/Database/2.Script and are not changed; this file is only a convenience bundle of the four.
-- Re-runnable : yes (guarded index rebuild, CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish. Run it again, instead of 909, 911, 912 and 944, after every run of 858.
-- Check       : Source/Tests/Database/Parish/prayer-content/db-test-912-adoration-hour-per-location.sql (ends with a PASS / FAIL verdict line),
--               db-test-944-adoration-hour-search.sql and db-test-909-novena-readingplan-search.sql (counts printed beside each term).
-- No secrets, no personal data.
-- =============================================================================================================
SET NOCOUNT ON;
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_AdorationHour_Slot' AND object_id = OBJECT_ID(N'Parish.AdorationHour'))
   AND (SELECT COUNT(1) FROM sys.index_columns AS ic INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
        WHERE i.name = N'UX_AdorationHour_Slot' AND i.object_id = OBJECT_ID(N'Parish.AdorationHour') AND ic.is_included_column = 0) < 4
    DROP INDEX UX_AdorationHour_Slot ON Parish.AdorationHour;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_AdorationHour_Slot' AND object_id = OBJECT_ID(N'Parish.AdorationHour'))
    CREATE UNIQUE INDEX UX_AdorationHour_Slot ON Parish.AdorationHour (ParishId, AdorationDate, StartHour, Location) WHERE IsDeleted = 0;
GO

CREATE OR ALTER PROCEDURE Parish.usp_AdorationHour_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int            = NULL,
    @DayDate        date           = NULL,
    @StartHour      int            = NULL,
    @EndHour        int            = NULL,
    @Location       nvarchar(100)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;
        DECLARE @IsHour bit = CASE WHEN @Search LIKE N'[0-9]' OR @Search LIKE N'[0-9][0-9]' THEN 1 ELSE 0 END;

        SELECT h.Id, h.AdorationDate AS DayDate, CAST(h.StartHour AS int) AS StartHour, h.Location,
               (SELECT COUNT(1) FROM Parish.AdorationSignup AS s WHERE s.AdorationHourId = h.Id) AS Adorers
        FROM Parish.AdorationHour AS h
        WHERE h.ParishId = @ParishId AND h.IsDeleted = 0 AND (@Like IS NULL OR h.Location LIKE @Like OR (LTRIM(RTRIM(ISNULL(h.Location, N''))) = N'' AND N'Parish Chapel' LIKE @Like) OR CONCAT(CASE WHEN h.StartHour % 12 = 0 THEN 12 ELSE h.StartHour % 12 END, N' ', CASE WHEN h.StartHour < 12 THEN N'AM' ELSE N'PM' END) LIKE @Like OR CAST(h.StartHour AS nvarchar(2)) = @Search OR (@IsHour = 0 AND (CONVERT(nvarchar(10), h.AdorationDate, 101) LIKE @Like OR CONVERT(nvarchar(10), h.AdorationDate, 23) LIKE @Like)))
        ORDER BY CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN h.AdorationDate END ASC,
                 CASE WHEN @SortBy = N'hour' AND @SortDescending = 1 THEN h.StartHour END DESC,
                 CASE WHEN @SortBy = N'hour' AND @SortDescending = 0 THEN h.StartHour END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'hour' THEN h.AdorationDate END DESC,
                 h.StartHour, h.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.AdorationHour AS h
        WHERE h.ParishId = @ParishId AND h.IsDeleted = 0 AND (@Like IS NULL OR h.Location LIKE @Like OR (LTRIM(RTRIM(ISNULL(h.Location, N''))) = N'' AND N'Parish Chapel' LIKE @Like) OR CONCAT(CASE WHEN h.StartHour % 12 = 0 THEN 12 ELSE h.StartHour % 12 END, N' ', CASE WHEN h.StartHour < 12 THEN N'AM' ELSE N'PM' END) LIKE @Like OR CAST(h.StartHour AS nvarchar(2)) = @Search OR (@IsHour = 0 AND (CONVERT(nvarchar(10), h.AdorationDate, 101) LIKE @Like OR CONVERT(nvarchar(10), h.AdorationDate, 23) LIKE @Like)))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Id, 0) = 0
        BEGIN
            DECLARE @Last int = ISNULL(@EndHour, @StartHour), @Added int;

            INSERT INTO Parish.AdorationHour (ParishId, AdorationDate, StartHour, Location, CreatedBy)
            SELECT @ParishId, @DayDate, n.H, LTRIM(RTRIM(ISNULL(@Location, N''))), @UserId
            FROM (SELECT TOP (24) CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS int) AS H FROM sys.all_columns) AS n
            WHERE n.H BETWEEN @StartHour AND @Last
              AND NOT EXISTS (SELECT 1 FROM Parish.AdorationHour AS x WHERE x.ParishId = @ParishId AND x.AdorationDate = @DayDate AND x.StartHour = n.H AND x.Location = LTRIM(RTRIM(ISNULL(@Location, N''))) AND x.IsDeleted = 0);
            SET @Added = @@ROWCOUNT;
            SELECT @Added AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Parish.AdorationHour WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT CAST(0 AS int) AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.AdorationHour WHERE ParishId = @ParishId AND AdorationDate = @DayDate AND StartHour = @StartHour AND Location = LTRIM(RTRIM(ISNULL(@Location, N''))) AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT CAST(-1 AS int) AS Result;
            RETURN;
        END

        UPDATE Parish.AdorationHour SET AdorationDate = @DayDate, StartHour = @StartHour, Location = LTRIM(RTRIM(ISNULL(@Location, N''))), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT @Id AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.AdorationHour SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_AdorationHour_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishNovena_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int            = NULL,
    @Title          nvarchar(150)  = NULL,
    @StartDate      date           = NULL,
    @EndDate        date           = NULL,
    @Prayer         nvarchar(2000) = NULL,
    @Note           nvarchar(300)  = NULL,
    @FeastNote      nvarchar(200)  = NULL,
    @IsActive       bit            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT n.Id, n.Title, n.StartDate, n.EndDate, n.Prayer, n.Note, n.FeastNote, n.IsActive, (SELECT COUNT(1) FROM Parish.NovenaMember AS m WHERE m.NovenaId = n.Id) AS MemberCount
        FROM Parish.Novena AS n
        WHERE n.ParishId = @ParishId AND n.IsDeleted = 0 AND (@Like IS NULL OR n.Title LIKE @Like OR n.Prayer LIKE @Like OR CONVERT(nvarchar(10), n.StartDate, 101) LIKE @Like OR CONVERT(nvarchar(10), n.StartDate, 23) LIKE @Like OR CONVERT(nvarchar(10), n.EndDate, 101) LIKE @Like OR CONVERT(nvarchar(10), n.EndDate, 23) LIKE @Like OR (CASE WHEN n.IsActive = 1 THEN N'Active' ELSE N'Inactive' END) LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN n.Title END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN n.Title END ASC,
                 CASE WHEN @SortBy = N'startDate' AND @SortDescending = 0 THEN n.StartDate END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'title' THEN n.StartDate END DESC,
                 n.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.Novena AS n
        WHERE n.ParishId = @ParishId AND n.IsDeleted = 0 AND (@Like IS NULL OR n.Title LIKE @Like OR n.Prayer LIKE @Like OR CONVERT(nvarchar(10), n.StartDate, 101) LIKE @Like OR CONVERT(nvarchar(10), n.StartDate, 23) LIKE @Like OR CONVERT(nvarchar(10), n.EndDate, 101) LIKE @Like OR CONVERT(nvarchar(10), n.EndDate, 23) LIKE @Like OR (CASE WHEN n.IsActive = 1 THEN N'Active' ELSE N'Inactive' END) LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Parish.Novena (ParishId, Title, StartDate, EndDate, Prayer, Note, FeastNote, IsActive, CreatedBy)
            VALUES (@ParishId, @Title, @StartDate, @EndDate, @Prayer, ISNULL(@Note, N''), ISNULL(@FeastNote, N''), ISNULL(@IsActive, 1), @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        UPDATE Parish.Novena
        SET Title = @Title, StartDate = @StartDate, EndDate = @EndDate, Prayer = @Prayer, Note = ISNULL(@Note, N''), FeastNote = ISNULL(@FeastNote, N''), IsActive = ISNULL(@IsActive, 1),
            UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN @Id ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Novena SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_ParishNovena_Manage: unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishReadingPlan_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int            = NULL,
    @Title          nvarchar(150)  = NULL,
    @Description    nvarchar(300)  = NULL,
    @StartDate      date           = NULL,
    @EndDate        date           = NULL,
    @IsActive       bit            = NULL,
    @ItemsJson      nvarchar(max)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 20,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + @Search + N'%' END;

        SELECT p.Id, p.Title, p.Description, p.StartDate, p.EndDate, p.IsActive, (SELECT COUNT(1) FROM Parish.ReadingPlanItem AS i WHERE i.PlanId = p.Id) AS ItemCount,
               (SELECT COUNT(DISTINCT g.UserId) FROM Parish.ReadingPlanProgress AS g WHERE g.PlanId = p.Id) AS ReaderCount
        FROM Parish.ReadingPlan AS p
        WHERE p.ParishId = @ParishId AND p.IsDeleted = 0 AND (@Like IS NULL OR p.Title LIKE @Like OR p.Description LIKE @Like OR CONVERT(nvarchar(10), p.StartDate, 101) LIKE @Like OR CONVERT(nvarchar(10), p.StartDate, 23) LIKE @Like OR CONVERT(nvarchar(10), p.EndDate, 101) LIKE @Like OR CONVERT(nvarchar(10), p.EndDate, 23) LIKE @Like OR (CASE WHEN p.IsActive = 1 THEN N'Active' ELSE N'Inactive' END) LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN p.Title END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN p.Title END ASC,
                 CASE WHEN @SortBy = N'startDate' AND @SortDescending = 0 THEN p.StartDate END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'title' THEN p.StartDate END DESC,
                 p.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.ReadingPlan AS p
        WHERE p.ParishId = @ParishId AND p.IsDeleted = 0 AND (@Like IS NULL OR p.Title LIKE @Like OR p.Description LIKE @Like OR CONVERT(nvarchar(10), p.StartDate, 101) LIKE @Like OR CONVERT(nvarchar(10), p.StartDate, 23) LIKE @Like OR CONVERT(nvarchar(10), p.EndDate, 101) LIKE @Like OR CONVERT(nvarchar(10), p.EndDate, 23) LIKE @Like OR (CASE WHEN p.IsActive = 1 THEN N'Active' ELSE N'Inactive' END) LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF ISNULL(@Id, 0) > 0 AND NOT EXISTS (SELECT 1 FROM Parish.ReadingPlan WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT CAST(0 AS int) AS Result;
            RETURN;
        END

        DECLARE @Items TABLE (Position smallint NOT NULL PRIMARY KEY, Reference nvarchar(100) NOT NULL, Title nvarchar(150) NOT NULL);
        INSERT INTO @Items (Position, Reference, Title)
        SELECT CAST(CAST(j.[key] AS int) + 1 AS smallint), JSON_VALUE(j.value, '$.Reference'), ISNULL(JSON_VALUE(j.value, '$.Title'), N'')
        FROM OPENJSON(ISNULL(@ItemsJson, N'[]')) AS j;

        BEGIN TRANSACTION;

        IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Parish.ReadingPlan (ParishId, Title, Description, StartDate, EndDate, IsActive, CreatedBy)
            VALUES (@ParishId, @Title, ISNULL(@Description, N''), @StartDate, @EndDate, ISNULL(@IsActive, 1), @UserId);
            SET @Id = SCOPE_IDENTITY();
        END
        ELSE
            UPDATE Parish.ReadingPlan
            SET Title = @Title, Description = ISNULL(@Description, N''), StartDate = @StartDate, EndDate = @EndDate, IsActive = ISNULL(@IsActive, 1), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        -- Passages beyond the new last position go with their progress; the others are updated or added by position, so the progress of a kept passage stays.
        DELETE g FROM Parish.ReadingPlanProgress AS g WHERE g.PlanId = @Id AND NOT EXISTS (SELECT 1 FROM @Items AS i WHERE i.Position = g.Position);
        DELETE t FROM Parish.ReadingPlanItem AS t WHERE t.PlanId = @Id AND NOT EXISTS (SELECT 1 FROM @Items AS i WHERE i.Position = t.Position);
        UPDATE t SET Reference = i.Reference, Title = i.Title FROM Parish.ReadingPlanItem AS t INNER JOIN @Items AS i ON i.Position = t.Position WHERE t.PlanId = @Id AND (t.Reference <> i.Reference OR t.Title <> i.Title);
        INSERT INTO Parish.ReadingPlanItem (PlanId, Position, Reference, Title)
        SELECT @Id, i.Position, i.Reference, i.Title FROM @Items AS i WHERE NOT EXISTS (SELECT 1 FROM Parish.ReadingPlanItem AS t WHERE t.PlanId = @Id AND t.Position = i.Position);

        COMMIT TRANSACTION;
        SELECT CAST(@Id AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.ReadingPlan SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CAST(CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT p.Id, p.Title, p.Description, p.StartDate, p.EndDate, p.IsActive FROM Parish.ReadingPlan AS p WHERE p.Id = @Id AND p.ParishId = @ParishId AND p.IsDeleted = 0;

        SELECT CAST(i.Position AS int) AS Position, i.Reference, i.Title,
               (SELECT COUNT(1) FROM Parish.ReadingPlanProgress AS g WHERE g.PlanId = i.PlanId AND g.Position = i.Position) AS ReadCount
        FROM Parish.ReadingPlanItem AS i
        INNER JOIN Parish.ReadingPlan AS p ON p.Id = i.PlanId
        WHERE i.PlanId = @Id AND p.ParishId = @ParishId AND p.IsDeleted = 0
        ORDER BY i.Position;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_ParishReadingPlan_Manage: unknown ActionId.', 1;
END
GO

