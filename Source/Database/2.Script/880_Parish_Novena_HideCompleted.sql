-- =============================================================================================================
-- Script      : 880_Parish_Novena_HideCompleted.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : The member Novenas tab hides a novena 5 days after its last day. Until now the list kept a novena for 60 days after it ended, and for good when the
--               caller had joined it (script 858). The Parish Admin novena screens (Parish.usp_ParishNovena_Manage) are not changed.
-- Objects     :
--   Parish.usp_Novena_Manage   replaces 858; same parameters, ActionIds and result shapes. ActionId 1 (list): the page and the total count only return novenas with
--                 EndDate on or after today minus @HideCompletedAfterDays (5), joined or not; the join to Parish.NovenaMember in those two queries is gone because nothing
--                 reads it. The other ActionIds are the body of 858 unchanged. A joined novena can still be left or edited through its own ActionId while it is listed.
-- Indexes     : IX_Novena_Parish (ParishId, StartDate, EndDate) as before; the predicate is on EndDate and is SARGable.
-- Plan check  : not run at 100,000 rows (a list of a few dozen novenas per parish; the change removes one LEFT JOIN).
-- Depends on  : 858_Parish_Prayer_Combined.sql (Parish.Novena, Parish.NovenaMember, Parish.NovenaDayCheck).
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish. Run 880 again after every run of 858.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_Novena_Manage
    @ActionId     int,
    @ParishId     int,
    @UserId       int,
    @Id           int           = NULL,
    @DayNo        int           = NULL,
    @ReminderTime nvarchar(8)   = NULL,
    @Intention    nvarchar(200) = NULL,
    @PageNumber   int           = 1,
    @PageSize     int           = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @HideCompletedAfterDays int = 5;   -- a novena leaves the member list this many days after its last day
    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date), @Reminder time(0) = TRY_CAST(NULLIF(LTRIM(RTRIM(@ReminderTime)), N'') AS time(0));

    IF @ActionId = 1        -- list: the page, the checked days of the page, then the count
    BEGIN
        DECLARE @Page TABLE (Id int NOT NULL PRIMARY KEY);

        INSERT INTO @Page (Id)
        SELECT n.Id
        FROM Parish.Novena AS n
        WHERE n.IsDeleted = 0 AND n.IsActive = 1 AND (n.ParishId IS NULL OR n.ParishId = @ParishId)
          AND n.EndDate >= DATEADD(DAY, -@HideCompletedAfterDays, @Today)
        ORDER BY CASE WHEN @Today BETWEEN n.StartDate AND n.EndDate THEN 0 WHEN @Today < n.StartDate THEN 1 ELSE 2 END, n.StartDate, n.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT n.Id, n.Title, n.StartDate, n.EndDate, DATEDIFF(DAY, n.StartDate, n.EndDate) + 1 AS TotalDays, n.Prayer, n.Note, n.FeastNote,
               CAST(CASE WHEN n.ParishId IS NULL THEN 0 ELSE 1 END AS bit) AS IsParishNovena,
               CASE WHEN @Today < n.StartDate THEN 1 WHEN @Today > n.EndDate THEN 3 ELSE 2 END AS Status,
               CASE WHEN @Today BETWEEN n.StartDate AND n.EndDate THEN DATEDIFF(DAY, n.StartDate, @Today) + 1 END AS DayNumber,
               CAST(CASE WHEN m.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsJoined, m.ReminderTime, ISNULL(m.Intention, N'') AS Intention
        FROM @Page AS pg
        INNER JOIN Parish.Novena AS n ON n.Id = pg.Id
        LEFT JOIN Parish.NovenaMember AS m ON m.NovenaId = n.Id AND m.UserId = @UserId
        ORDER BY CASE WHEN @Today BETWEEN n.StartDate AND n.EndDate THEN 0 WHEN @Today < n.StartDate THEN 1 ELSE 2 END, n.StartDate, n.Id;

        SELECT c.NovenaId, c.DayNo
        FROM @Page AS pg
        INNER JOIN Parish.NovenaDayCheck AS c ON c.NovenaId = pg.Id AND c.UserId = @UserId
        ORDER BY c.NovenaId, c.DayNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Novena AS n
        WHERE n.IsDeleted = 0 AND n.IsActive = 1 AND (n.ParishId IS NULL OR n.ParishId = @ParishId)
          AND n.EndDate >= DATEADD(DAY, -@HideCompletedAfterDays, @Today);
    END
    ELSE IF @ActionId = 2   -- join
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Novena AS n
                       WHERE n.Id = @Id AND n.IsDeleted = 0 AND n.IsActive = 1 AND (n.ParishId IS NULL OR n.ParishId = @ParishId) AND n.EndDate >= @Today)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.NovenaMember AS m WHERE m.NovenaId = @Id AND m.UserId = @UserId)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        BEGIN TRY
            INSERT INTO Parish.NovenaMember (NovenaId, UserId, ReminderTime, Intention) VALUES (@Id, @UserId, @Reminder, ISNULL(@Intention, N''));
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            -- Two clicks at once: the primary key refused the second row.
            IF ERROR_NUMBER() IN (2601, 2627)
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- update the join
    BEGIN
        UPDATE m SET ReminderTime = @Reminder, Intention = ISNULL(@Intention, N'')
        FROM Parish.NovenaMember AS m
        INNER JOIN Parish.Novena AS n ON n.Id = m.NovenaId
        WHERE m.NovenaId = @Id AND m.UserId = @UserId AND n.IsDeleted = 0 AND (n.ParishId IS NULL OR n.ParishId = @ParishId);

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 4   -- leave
    BEGIN
        BEGIN TRANSACTION;
        DELETE FROM Parish.NovenaDayCheck WHERE NovenaId = @Id AND UserId = @UserId;
        DELETE FROM Parish.NovenaMember WHERE NovenaId = @Id AND UserId = @UserId;
        DECLARE @Left int = @@ROWCOUNT;
        COMMIT TRANSACTION;

        SELECT CASE WHEN @Left > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 5   -- check a day (a toggle)
    BEGIN
        DECLARE @StartDate date, @TotalDays int;
        SELECT @StartDate = n.StartDate, @TotalDays = DATEDIFF(DAY, n.StartDate, n.EndDate) + 1
        FROM Parish.Novena AS n
        INNER JOIN Parish.NovenaMember AS m ON m.NovenaId = n.Id AND m.UserId = @UserId
        WHERE n.Id = @Id AND n.IsDeleted = 0 AND (n.ParishId IS NULL OR n.ParishId = @ParishId);

        IF @StartDate IS NULL
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF @DayNo IS NULL OR @DayNo NOT BETWEEN 1 AND @TotalDays
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF DATEADD(DAY, @DayNo - 1, @StartDate) > @Today
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        DELETE FROM Parish.NovenaDayCheck WHERE NovenaId = @Id AND UserId = @UserId AND DayNo = @DayNo;

        IF @@ROWCOUNT > 0
            SELECT 2 AS Result;
        ELSE
        BEGIN
            BEGIN TRY
                INSERT INTO Parish.NovenaDayCheck (NovenaId, UserId, DayNo) VALUES (@Id, @UserId, @DayNo);
            END TRY
            BEGIN CATCH
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH

            SELECT 1 AS Result;
        END
    END
    ELSE
        THROW 50001, N'Parish.usp_Novena_Manage: unknown ActionId.', 1;
END
GO
