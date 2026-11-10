-- ParishAcutis.usp_LiturgyReading_Manage: the Liturgy Calendar of the Acutis portal (Doc/Migration/ParishAcutis/MAPPING.md rows 6.1 to 6.5; phase 6).
-- Replaces the legacy [dbo].[ManageLiturgyCalendarDetails] (ActionId 1 insert-or-update by a flag, 2 by id, 3 delete, 4 list of every reading with every long text, unpaged) and
-- [dbo].[ManageLiturgyCalendarDetailsForCalendarView]. The legacy procedure took the date as a varchar converted by the session settings, formatted dates with FORMAT(), had no
-- duplicate-date check on update, no audit columns, no row-count check on delete and ran no transaction. This one takes typed dates, stamps the audit columns from the signed-in user,
-- answers a typed outcome for every case and lets the filtered unique index UX_LiturgyReading_LiturgyDate (script 040) be the last line of defence against two concurrent saves.
-- @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)     one row: Result = the new LiturgyId, or -1 a reading already exists for the date (a deleted reading does not count). The date is checked inside the
--                                      transaction under a range lock; a concurrent insert that wins the race ends in the unique-index error 2601 / 2627, which answers the same -1.
--                                      An optional text (Psalms, SecondReading, DayOfSpecial, Notes) that is empty or only white space (spaces, tabs, new lines) is stored as NULL. CreatedBy = @CreatedBy.
--   2 = update (DefaultNumber.Two)     one row: Result = 1 updated, 0 not found (or deleted), -1 another reading already has the date (the legacy allowed two readings on one date after an
--                                      edit). Replaces all nine content columns; UpdatedBy = @UpdatedBy, UpdatedAt = now (UTC); the creator is never touched.
--   3 = delete (DefaultNumber.Three)   one row: Result = 1 deleted (soft delete, UpdatedBy / UpdatedAt stamped), 0 not found or already deleted (the legacy answered 200 for anything).
--   4 = get by id (DefaultNumber.Four) the reading with its nine content columns (LiturgyId, LiturgyDate, LiturgyTitle, FirstReading, Psalms, SecondReading, Alleluia, Gospel, DayOfSpecial,
--                                      Notes), or no row when it does not exist or is deleted.
--   5 = get list (DefaultNumber.Five)  one page, then the total count (two result sets, one round trip). Columns: LiturgyId, LiturgyDate, LiturgyTitle, FirstReading and Gospel cut to 200
--                                      characters for the grid (longer text ends with an ellipsis; the full text is ActionId 4). Search (@Search): prefix of the title. Filter: @FromDate /
--                                      @ToDate (both optional, inclusive). Sort (@SortBy): date (default), title; an unknown name sorts by date; every order ends with a unique key: LiturgyId for the title order, and for the date order the date
--                                      itself (one reading per date among the rows that are not deleted, so the order is total and the index UX_LiturgyReading_LiturgyDate delivers it). No
--                                      page is ever longer than @PageSize rows.
--   6 = calendar window (DefaultNumber.Six)   one result set: LiturgyId, LiturgyDate, LiturgyTitle of the readings from @FromDate to @ToDate inclusive, by date, at most 500 rows (a window
--                                      is at most 62 days and one reading per day exists, so the limit is a safety belt; the API validator refuses a longer window). Only the three
--                                      columns the calendar shows: the detail is ActionId 4 on a click (the legacy sent every long text of every reading for every view).
-- Depends on: 040_ParishAcutis_LiturgyReading.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_LiturgyReading_LiturgyDate (the duplicate check, the window seek, the list by date; covering for date + title) and IX_LiturgyReading_ListTitle (the list by title and the title
-- search), PK_LiturgyReading (the page rows are read by key for the two cut texts). Plan checked on 100,000 readings (rows inserted and rolled back): see the phase 6 TEST.md case DB-1.
CREATE OR ALTER PROCEDURE ParishAcutis.usp_LiturgyReading_Manage
    @ActionId       int,
    @Id             int            = NULL,
    @LiturgyDate    date           = NULL,
    @LiturgyTitle   nvarchar(500)  = NULL,
    @FirstReading   nvarchar(max)  = NULL,
    @Psalms         nvarchar(max)  = NULL,
    @SecondReading  nvarchar(max)  = NULL,
    @Alleluia       nvarchar(max)  = NULL,
    @Gospel         nvarchar(max)  = NULL,
    @DayOfSpecial   nvarchar(max)  = NULL,
    @Notes          nvarchar(max)  = NULL,
    @FromDate       date           = NULL,
    @ToDate         date           = NULL,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The characters that make a text "empty": space, tab, line feed, carriage return (a reading typed with only a new line is no reading).
    DECLARE @Blank nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + NCHAR(32);

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM ParishAcutis.LiturgyReading WITH (UPDLOCK, HOLDLOCK) WHERE LiturgyDate = @LiturgyDate AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO ParishAcutis.LiturgyReading (LiturgyDate, LiturgyTitle, FirstReading, Psalms, SecondReading, Alleluia, Gospel, DayOfSpecial, Notes, CreatedBy)
            VALUES (@LiturgyDate, @LiturgyTitle, @FirstReading,
                    CASE WHEN TRIM(@Blank FROM @Psalms) = N'' THEN NULL ELSE @Psalms END,
                    CASE WHEN TRIM(@Blank FROM @SecondReading) = N'' THEN NULL ELSE @SecondReading END,
                    @Alleluia, @Gospel,
                    CASE WHEN TRIM(@Blank FROM @DayOfSpecial) = N'' THEN NULL ELSE @DayOfSpecial END,
                    CASE WHEN TRIM(@Blank FROM @Notes) = N'' THEN NULL ELSE @Notes END,
                    @CreatedBy);

            DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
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
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM ParishAcutis.LiturgyReading WITH (UPDLOCK) WHERE LiturgyId = @Id AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM ParishAcutis.LiturgyReading WITH (UPDLOCK, HOLDLOCK) WHERE LiturgyDate = @LiturgyDate AND IsDeleted = 0 AND LiturgyId <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            UPDATE ParishAcutis.LiturgyReading
            SET LiturgyDate = @LiturgyDate,
                LiturgyTitle = @LiturgyTitle,
                FirstReading = @FirstReading,
                Psalms = CASE WHEN TRIM(@Blank FROM @Psalms) = N'' THEN NULL ELSE @Psalms END,
                SecondReading = CASE WHEN TRIM(@Blank FROM @SecondReading) = N'' THEN NULL ELSE @SecondReading END,
                Alleluia = @Alleluia,
                Gospel = @Gospel,
                DayOfSpecial = CASE WHEN TRIM(@Blank FROM @DayOfSpecial) = N'' THEN NULL ELSE @DayOfSpecial END,
                Notes = CASE WHEN TRIM(@Blank FROM @Notes) = N'' THEN NULL ELSE @Notes END,
                UpdatedBy = @UpdatedBy,
                UpdatedAt = SYSUTCDATETIME()
            WHERE LiturgyId = @Id AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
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
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        UPDATE ParishAcutis.LiturgyReading
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE LiturgyId = @Id AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT r.LiturgyId, r.LiturgyDate, r.LiturgyTitle, r.FirstReading, r.Psalms, r.SecondReading, r.Alleluia, r.Gospel, r.DayOfSpecial, r.Notes
        FROM ParishAcutis.LiturgyReading AS r
        WHERE r.LiturgyId = @Id AND r.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- The page is chosen on the narrow filtered index of the sort column (one branch per column, so the index order is used), then its rows are read by key for the two cut texts.
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, LiturgyId int NOT NULL);

        IF @SortBy = N'title'
            INSERT INTO @Page (LiturgyId)
            SELECT r.LiturgyId
            FROM ParishAcutis.LiturgyReading AS r
            WHERE r.IsDeleted = 0
              AND (@FromDate IS NULL OR r.LiturgyDate >= @FromDate) AND (@ToDate IS NULL OR r.LiturgyDate <= @ToDate)
              AND (@Search IS NULL OR r.LiturgyTitle LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.LiturgyTitle END ASC, CASE WHEN @SortDescending = 1 THEN r.LiturgyTitle END DESC,
                     CASE WHEN @SortDescending = 0 THEN r.LiturgyId END ASC, CASE WHEN @SortDescending = 1 THEN r.LiturgyId END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (LiturgyId)
            SELECT r.LiturgyId
            FROM ParishAcutis.LiturgyReading AS r
            WHERE r.IsDeleted = 0
              AND (@FromDate IS NULL OR r.LiturgyDate >= @FromDate) AND (@ToDate IS NULL OR r.LiturgyDate <= @ToDate)
              AND (@Search IS NULL OR r.LiturgyTitle LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.LiturgyDate END ASC, CASE WHEN @SortDescending = 1 THEN r.LiturgyDate END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT r.LiturgyId, r.LiturgyDate, r.LiturgyTitle,
               CAST(CASE WHEN DATALENGTH(r.FirstReading) > 400 THEN LEFT(r.FirstReading, 199) + NCHAR(8230) ELSE r.FirstReading END AS nvarchar(200)) AS FirstReading,
               CAST(CASE WHEN DATALENGTH(r.Gospel) > 400 THEN LEFT(r.Gospel, 199) + NCHAR(8230) ELSE r.Gospel END AS nvarchar(200)) AS Gospel
        FROM @Page AS pg
        INNER JOIN ParishAcutis.LiturgyReading AS r ON r.LiturgyId = pg.LiturgyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM ParishAcutis.LiturgyReading AS r
        WHERE r.IsDeleted = 0
          AND (@FromDate IS NULL OR r.LiturgyDate >= @FromDate) AND (@ToDate IS NULL OR r.LiturgyDate <= @ToDate)
          AND (@Search IS NULL OR r.LiturgyTitle LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- calendar window: id, date and title only, by date, at most 500 rows
    BEGIN
        SELECT TOP (500) r.LiturgyId, r.LiturgyDate, r.LiturgyTitle
        FROM ParishAcutis.LiturgyReading AS r
        WHERE r.IsDeleted = 0 AND r.LiturgyDate >= @FromDate AND r.LiturgyDate <= @ToDate
        ORDER BY r.LiturgyDate;
    END
    ELSE
        THROW 50040, 'Unknown ActionId.', 1;
END
GO
