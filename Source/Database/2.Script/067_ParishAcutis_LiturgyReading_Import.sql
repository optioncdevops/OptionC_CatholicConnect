-- ParishAcutis.LiturgyReadingImportType and ParishAcutis.usp_LiturgyReading_Import: the Excel import of the liturgy readings of the Acutis portal
-- (Doc/Migration/ParishAcutis/MAPPING.md row 6.6, decisions D-C4 and D11; phase 7). Replaces the legacy upload that bulk-copied the workbook into the staging table
-- dbo.DataImport_Reading through OLE DB and never moved a row into dbo.LiturgyCalendarDetails (the legacy has no validate step, no commit step and always answers "Failed").
-- The new flow keeps no staging table: the API reads the workbook in memory, validates every cell, and sends the rows of a clean file here as a table-valued parameter, once to ask
-- which dates are taken (ActionId 1, used by the validate step and again by the commit step) and once to save them all (ActionId 2, one transaction).
--   ParishAcutis.LiturgyReadingImportType   the table type of the @Rows parameter: RowNumber (the worksheet row, primary key), LiturgyDate (typed date), LiturgyTitle and the eight
--                                           reading texts of ParishAcutis.LiturgyReading with the same sizes and nullability (FirstReading, Alleluia, Gospel required; Psalms, SecondReading,
--                                           DayOfSpecial, Notes optional). IX_LiturgyReadingImportType_LiturgyDate on LiturgyDate serves the join to the filtered unique index.
-- @ActionId, in ascending order with no gaps (the procedure serves one job, the import, in two steps):
--   1 = existing dates (DefaultNumber.One)  one result set: RowNumber, LiturgyDate of the rows of @Rows whose date already has a reading that is not deleted, by RowNumber (no row when none).
--                                           Reads only; set-based (one semi-join of @Rows to UX_LiturgyReading_LiturgyDate, no loop, no per-row call).
--   2 = commit all rows (DefaultNumber.Two) one row: Result = the number of readings inserted (all rows of @Rows), or -1 when a date of @Rows already has a reading (nothing is saved) or the same
--                                           date appears twice in @Rows. All or nothing: SET XACT_ABORT ON, BEGIN TRY / BEGIN TRANSACTION / COMMIT, BEGIN CATCH / ROLLBACK. The dates are checked inside the
--                                           transaction under a range lock (UPDLOCK, HOLDLOCK); a concurrent save that wins the race ends in the unique-index error 2601 / 2627, which answers the same -1
--                                           (the typed failure of usp_LiturgyReading_Manage ActionId 1, the service maps it to "A Reading Already Exists For This Date." with status 409). An optional text that
--                                           is empty or only white space (spaces, tabs, new lines) is stored as NULL, as ActionId 1 of usp_LiturgyReading_Manage does. CreatedBy = @CreatedBy (the signed-in user,
--                                           from the token), CreatedAt = now (UTC) by the column default. Any other error is raised with THROW.
--   Any other @ActionId is raised with THROW 50001.
-- Depends on: 040_ParishAcutis_LiturgyReading.sql, 041_ParishAcutis_LiturgyReading_Manage.sql. Safe to run more than once. Run with sqlcmd -I (QUOTED_IDENTIFIER ON is required by the filtered index).
-- Indexes relied on: UX_LiturgyReading_LiturgyDate (filtered on IsDeleted = 0, key LiturgyDate: the existence check of ActionId 1 and 2 and the last line of defence of ActionId 2),
-- PK_LiturgyReading (the new rows), IX_LiturgyReadingImportType_LiturgyDate (the table type). No index is added to ParishAcutis.LiturgyReading.
-- Plan check (backend 0.28 item 8), 2026-11-12, 100,000 readings (one transaction, rolled back; 0 rows left) and a 1,000-row @Rows of which 500 dates exist: ActionId 1 reads @Rows once
-- (Index Scan of the table variable) and does 1,000 Index Seeks on UX_LiturgyReading_LiturgyDate (3,213 logical reads, no scan of the large table): 187 ms for the first call (compile),
-- 15 ms warm; ActionId 2 with the 500 new rows: 57 ms, 500 rows inserted; the same rows again answer -1 and nothing is saved (the procedure's own ROLLBACK ends an outer test
-- transaction too, so the duplicate probe was the last statement). Phase 7 TEST.md case DB-1 repeats the check inside e2e-phase7.ps1.
IF TYPE_ID(N'ParishAcutis.LiturgyReadingImportType') IS NULL
BEGIN
    CREATE TYPE ParishAcutis.LiturgyReadingImportType AS TABLE
    (
        RowNumber     int            NOT NULL PRIMARY KEY,
        LiturgyDate   date           NOT NULL,
        LiturgyTitle  nvarchar(500)  NOT NULL,
        FirstReading  nvarchar(max)  NOT NULL,
        Psalms        nvarchar(max)  NULL,
        SecondReading nvarchar(max)  NULL,
        Alleluia      nvarchar(max)  NOT NULL,
        Gospel        nvarchar(max)  NOT NULL,
        DayOfSpecial  nvarchar(max)  NULL,
        Notes         nvarchar(max)  NULL,
        INDEX IX_LiturgyReadingImportType_LiturgyDate (LiturgyDate)
    );
END
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_LiturgyReading_Import
    @ActionId  int,
    @Rows      ParishAcutis.LiturgyReadingImportType READONLY,
    @CreatedBy int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The characters that make a text "empty": space, tab, line feed, carriage return.
    DECLARE @Blank nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + NCHAR(32);

    IF @ActionId = 1        -- existing dates
    BEGIN
        SELECT r.RowNumber, r.LiturgyDate
        FROM @Rows AS r
        WHERE EXISTS (SELECT 1 FROM ParishAcutis.LiturgyReading AS l WHERE l.LiturgyDate = r.LiturgyDate AND l.IsDeleted = 0)
        ORDER BY r.RowNumber;
    END
    ELSE IF @ActionId = 2   -- commit all rows
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM @Rows AS r INNER JOIN ParishAcutis.LiturgyReading AS l WITH (UPDLOCK, HOLDLOCK) ON l.LiturgyDate = r.LiturgyDate AND l.IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO ParishAcutis.LiturgyReading (LiturgyDate, LiturgyTitle, FirstReading, Psalms, SecondReading, Alleluia, Gospel, DayOfSpecial, Notes, CreatedBy)
            SELECT r.LiturgyDate, r.LiturgyTitle, r.FirstReading,
                   CASE WHEN TRIM(@Blank FROM r.Psalms) = N'' THEN NULL ELSE r.Psalms END,
                   CASE WHEN TRIM(@Blank FROM r.SecondReading) = N'' THEN NULL ELSE r.SecondReading END,
                   r.Alleluia, r.Gospel,
                   CASE WHEN TRIM(@Blank FROM r.DayOfSpecial) = N'' THEN NULL ELSE r.DayOfSpecial END,
                   CASE WHEN TRIM(@Blank FROM r.Notes) = N'' THEN NULL ELSE r.Notes END,
                   @CreatedBy
            FROM @Rows AS r
            ORDER BY r.RowNumber;

            DECLARE @Inserted int = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT @Inserted AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
