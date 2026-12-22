-- =============================================================================================================
-- Script      : 944_Parish_AdorationHour_SearchHourNumber.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Defect DEF-085 (retest 2026-12-22): searching the 24-hour number of a start hour (15 for 3 PM) also matched the day of the month of every date that contains it (12/15/2026), so the list showed
--               every row of that date instead of the 3 PM row. A search of one or two digits now means the start hour only; a longer term (12/15/2026, 2026-12, 2026) still matches the date.
-- Objects     :
--   Parish.usp_AdorationHour_Manage   replaces the body of 912 (which holds 858 + the search of 911 + the per-location check of 912); same parameters, ActionIds and result shapes. Only ActionId 1 changes:
--                 the two date predicates apply only when @Search is not a one- or two-digit number (@IsHour = 0).
-- Indexes     : none new.
-- Plan check  : not run at 100,000 rows (bounded by the hours of one parish).
-- Depends on  : 858, 911 and 912 (this script restates the whole procedure and the guarded index of 912). Run 944 again, after 911 and 912, after every run of 858.
-- Re-runnable : yes (guarded index rebuild, CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish.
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

