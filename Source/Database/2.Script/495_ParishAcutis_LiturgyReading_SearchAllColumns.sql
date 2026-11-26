-- ParishAcutis.usp_LiturgyReading_Manage version 2: the Liturgy Calendar grid is searched on every column it shows, not only the start of the title.
-- ActionId 5 (list): @Search matches, anywhere in the text and in any case, the date as the grid shows it (MM/DD/YYYY), the title, and the first reading and the gospel as the grid shows them
-- (the first 199 characters when the text is cut, else the whole text; the full text is ActionId 4). The wildcards of the typed text are escaped (a typed % _ [ is an ordinary character) and the text is trimmed. The page and the
-- count use the same predicate, so the total always matches the rows. Nothing else changes: the same parameters, result sets, sorting, paging, date range filter and every other ActionId as in script 041.
-- Cost: a contains-match cannot use an index seek (the earlier prefix match could on the title index). The date range filter and IsDeleted = 0 stay first. One reading exists per day, so the
-- table holds a few thousand rows (a year is 366); only the first 200 characters of the two long texts are read for the match.
-- Depends on: 041_ParishAcutis_LiturgyReading_Manage.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
GO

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
        DECLARE @Pattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, LiturgyId int NOT NULL);

        IF @SortBy = N'title'
            INSERT INTO @Page (LiturgyId)
            SELECT r.LiturgyId
            FROM ParishAcutis.LiturgyReading AS r
            WHERE r.IsDeleted = 0
              AND (@FromDate IS NULL OR r.LiturgyDate >= @FromDate) AND (@ToDate IS NULL OR r.LiturgyDate <= @ToDate)
              AND (@Pattern IS NULL OR CONVERT(varchar(10), r.LiturgyDate, 101) LIKE @Pattern OR r.LiturgyTitle LIKE @Pattern OR CASE WHEN DATALENGTH(r.FirstReading) > 400 THEN LEFT(r.FirstReading, 199) ELSE r.FirstReading END LIKE @Pattern OR CASE WHEN DATALENGTH(r.Gospel) > 400 THEN LEFT(r.Gospel, 199) ELSE r.Gospel END LIKE @Pattern)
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
              AND (@Pattern IS NULL OR CONVERT(varchar(10), r.LiturgyDate, 101) LIKE @Pattern OR r.LiturgyTitle LIKE @Pattern OR CASE WHEN DATALENGTH(r.FirstReading) > 400 THEN LEFT(r.FirstReading, 199) ELSE r.FirstReading END LIKE @Pattern OR CASE WHEN DATALENGTH(r.Gospel) > 400 THEN LEFT(r.Gospel, 199) ELSE r.Gospel END LIKE @Pattern)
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
          AND (@Pattern IS NULL OR CONVERT(varchar(10), r.LiturgyDate, 101) LIKE @Pattern OR r.LiturgyTitle LIKE @Pattern OR CASE WHEN DATALENGTH(r.FirstReading) > 400 THEN LEFT(r.FirstReading, 199) ELSE r.FirstReading END LIKE @Pattern OR CASE WHEN DATALENGTH(r.Gospel) > 400 THEN LEFT(r.Gospel, 199) ELSE r.Gospel END LIKE @Pattern)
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
