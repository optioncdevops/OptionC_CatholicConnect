-- =============================================================================================================
-- Script      : 912_Parish_AdorationHour_PerLocation.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Defect DEF-083: the same hour of the same date could not be added for a second location ("These adoration hours already exist"), because the duplicate check and the unique index
--               ignored the Location. An hour is now unique per parish, date, start hour AND location, so Parish Chapel and Side Chapel can both have 11 AM on the same day.
-- Objects     :
--   Parish.AdorationHour           index UX_AdorationHour_Slot rebuilt on (ParishId, AdorationDate, StartHour, Location) WHERE IsDeleted = 0 (it was the first three columns only). Only when it still
--                                  has the old three columns; no row changes, and no existing row can break the wider key.
--   Parish.usp_AdorationHour_Manage replaces the body of 911 (which is the body of 858 plus the list search); same parameters, ActionIds
--                                  and result shapes. ActionId 2 add: the "already exists" check of each hour compares the location too (trimmed, an empty location equals an empty one) and the location is
--                                  stored trimmed. ActionId 2 change (Result -1): the same check on the changed row. The other ActionIds are the 858 text unchanged.
-- Indexes     : UX_AdorationHour_Slot as above; the list and sign-up procedures read by Id or by parish and date and are not changed.
-- Plan check  : not run at 100,000 rows (a parish has a few dozen hours a day at most).
-- Depends on  : 858_Parish_Prayer_Combined.sql and 911_Parish_AdorationHour_ListSearch.sql: this script restates the whole procedure of 911 with the per-location change, so
--               run 911 first and 912 after it; run both again, in that order, after every run of 858 (or 884, which holds a copy of 858).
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

        SELECT h.Id, h.AdorationDate AS DayDate, CAST(h.StartHour AS int) AS StartHour, h.Location,
               (SELECT COUNT(1) FROM Parish.AdorationSignup AS s WHERE s.AdorationHourId = h.Id) AS Adorers
        FROM Parish.AdorationHour AS h
        WHERE h.ParishId = @ParishId AND h.IsDeleted = 0 AND (@Like IS NULL OR h.Location LIKE @Like OR (LTRIM(RTRIM(ISNULL(h.Location, N''))) = N'' AND N'Parish Chapel' LIKE @Like) OR CONCAT(CASE WHEN h.StartHour % 12 = 0 THEN 12 ELSE h.StartHour % 12 END, N' ', CASE WHEN h.StartHour < 12 THEN N'AM' ELSE N'PM' END) LIKE @Like OR CAST(h.StartHour AS nvarchar(2)) = @Search OR CONVERT(nvarchar(10), h.AdorationDate, 101) LIKE @Like OR CONVERT(nvarchar(10), h.AdorationDate, 23) LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN h.AdorationDate END ASC,
                 CASE WHEN @SortBy = N'hour' AND @SortDescending = 1 THEN h.StartHour END DESC,
                 CASE WHEN @SortBy = N'hour' AND @SortDescending = 0 THEN h.StartHour END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'hour' THEN h.AdorationDate END DESC,
                 h.StartHour, h.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Parish.AdorationHour AS h
        WHERE h.ParishId = @ParishId AND h.IsDeleted = 0 AND (@Like IS NULL OR h.Location LIKE @Like OR (LTRIM(RTRIM(ISNULL(h.Location, N''))) = N'' AND N'Parish Chapel' LIKE @Like) OR CONCAT(CASE WHEN h.StartHour % 12 = 0 THEN 12 ELSE h.StartHour % 12 END, N' ', CASE WHEN h.StartHour < 12 THEN N'AM' ELSE N'PM' END) LIKE @Like OR CAST(h.StartHour AS nvarchar(2)) = @Search OR CONVERT(nvarchar(10), h.AdorationDate, 101) LIKE @Like OR CONVERT(nvarchar(10), h.AdorationDate, 23) LIKE @Like)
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
