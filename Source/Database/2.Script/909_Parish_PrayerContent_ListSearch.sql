-- =============================================================================================================
-- Script      : 909_Parish_PrayerContent_ListSearch.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Defect DEF-089: the search box of the admin Novenas and Reading Plans lists matched the title only, so a date, a status or the prayer text shown or kept in the row found nothing.
--               The search now also matches what the list shows.
-- Objects     :
--   Parish.usp_ParishNovena_Manage      replaces the body of 858 (part 862 to 878); same parameters, ActionIds and result shapes. ActionId 1 (list and count): @Search matches the title, the
--                 prayer text, the start date and the end date (as 12/31/2026 or 2026-12-31, whole or a part such as 12/31) and the status (Active or Inactive, from the start of the word).
--   Parish.usp_ParishReadingPlan_Manage replaces the body of 858 (as changed by 877); same parameters, ActionIds and result shapes. ActionId 1 (list and count): @Search matches the title, the
--                 description, the start date, the end date and the status in the same way.
--   The other ActionIds are the 858 text unchanged.
-- Indexes     : none new. Both lists are already limited to one parish (a few dozen rows), so the extra predicates read that parish's rows only.
-- Plan check  : not run at 100,000 rows (the result is bounded by the rows of one parish; the CONVERT calls are on that bounded set).
-- Depends on  : 858_Parish_Prayer_Combined.sql.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish. Run 909 again after every run of 858 (or 884, which holds a copy of 858).
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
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
