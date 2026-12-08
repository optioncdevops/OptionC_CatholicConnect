-- 728_JobPortal_JobAlert_Manage.sql
-- Job Portal, phase JP6 job alerts (2026-12-07, .claude/phases/JobPortal/phase-6-alerts/PHASE.md A1, A3, D6-1 to D6-4, D6-7, D6-17): the job alerts of the
-- signed-in Job Seeker and the jobs one alert has found.
--
-- JobPortal.usp_JobAlert_Manage, @ActionId in ascending order with no gap. Every action starts with JobPortal.fn_SeekerAccount (704): a write of an account that
-- is not a current Job Seeker answers -2, a read answers no row. An alert is reached only by its own account (AccountId = the token's account); another account's
-- alert answers -1 / no row, the same as an unknown id (404 "Job alert not found.").
--   1 (DefaultNumber.One)   insert: the filters are checked live (-3), then under the JobPortal.Account row lock (UPDLOCK, HOLDLOCK: the 710 pattern) at most
--                           @AlertsMax alerts per account (-8) and the name unique per account (-7); WatermarkAt = CreatedAt = now (a new alert never sends the
--                           jobs published before it, D6-4), NextRunAt = now + 1 day (Daily) or 7 days (Weekly). Result = the new id.
--   2 (DefaultNumber.Two)   update the name, the filters and the frequency of @Id (-1, -3, -7 as above); a changed frequency re-computes NextRunAt from the last
--                           run (or the creation); the watermark, the sent rows and the pause are kept. Result 1.
--   3 (DefaultNumber.Three) delete @Id (hard): its notices first (Notice.JobAlertId does not cascade, 727), then the alert; its types and sent rows cascade.
--                           The alert row is locked first (UPDLOCK, HOLDLOCK), so a delete during a run of that alert waits for the run's transaction and no
--                           notice is left without its alert (D6-14). Result 1, or -1.
--   4 (DefaultNumber.Four)  get @Id: (1) Id, Name, Frequency, IsPaused, Search, CategoryId, HiringKind, DioceseId (no row = not found), (2) the employment type
--                           ids, (3) the workplace type ids.
--   5 (DefaultNumber.Five)  the list of the account (at most @AlertsMax rows, newest first; returned whole, rule 0.28.2): (1) Id, Name, Frequency, IsPaused,
--                           PausedBySystem, Search, CategoryName, HiringKind, DioceseName, LastRunAt, NextRunAt (NULL while paused), UnreadCount (the new jobs
--                           of the alert's unread kind-9 notices), (2) JobAlertId + Name of the employment types, (3) the same of the workplace types.
--   6 (DefaultNumber.Six)   pause (@IsPaused 1) or resume (0) @Id: a resume of a paused alert clears PausedBySystem and FailCount, sets WatermarkAt to now (no
--                           burst of the jobs published while paused) and NextRunAt to now + one period (D6-4). Result 1, -1, or -3 (@IsPaused missing).
--   7 (DefaultNumber.Seven) Alert Jobs of @Id (A3, D6-1): (1) the alert (Id, Name; no row = not found), (2) one page of the jobs it sent that are visible now
--                           (JobAlertSent joined to JobPortal.fn_VisibleJob; the JobPortal.fn_JobCard columns and SentAt), newest sent first (SentAt, then JobId
--                           descending), (3) the total. The same call marks the alert's unread kind-9 notices read (the notice's target is this page, D6-7).
--   any other value: THROW 50001.
-- ActionIds 1 to 5 keep the default meanings of rule 0.25; 6 and 7 are feature-specific (recorded in known-deviations.md with the JP6 procedures).
-- Result codes (Infrastructure enum AlertStatus): -1 not found, -2 not a current Job Seeker, -3 a filter or value is not valid, -7 the name is taken, -8 the alert
-- limit; a refusal inside the transaction COMMITs its own empty transaction (the JP4 rule).
-- Filters checked live (-3): the name trimmed is not empty, Frequency 1 or 2, HiringKind NULL or 1 to 4, CategoryId an active dbo.InstitutionRoleCategory,
-- DioceseId a live dbo.Diocese, @EmploymentTypeIds / @WorkplaceTypeIds NULL or JSON arrays (at most 200 characters, read only after the length check) of ids
-- of JobPortal.EmploymentType / WorkplaceType.
-- Indexes relied on: PK_Account (the account lock, fn_AccountCurrent), UX_JobAlert_AccountId_Name (the count, the name rule, the list), PK_JobAlert,
-- PK_JobAlertEmploymentType, PK_JobAlertWorkplaceType, PK_JobAlertSent (Alert Jobs of one alert), IX_Notice_JobAlertId (the unread count, the read mark, the
-- delete), IX_JobAudience_Place and PK_PreferencePlace (fn_VisibleJob), PK_Job, PK_SavedJob, UX_Application_JobId_AccountId (fn_JobCard).
-- Plan check (rule 0.28.8): Source/Tests/Database/JobPortal/phase-6-alerts/db-plan-729-alert-run.sql (100,000 jobs, 100,000 alerts of 20,000 seekers, rolled
-- back): the list and Alert Jobs; figures in TEST.md.
-- Depends on: 704 (fn_SeekerAccount), 707 (fn_VisibleJob), 709 (fn_JobCard), 727. Check: db-test-728-job-alert.sql in the same folder. Safe to run more than once.
-- Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_JobAlert_Manage
    @ActionId          int,
    @AccountId         int,
    @Id                int           = NULL,
    @Name              nvarchar(100) = NULL,
    @Search            nvarchar(100) = NULL,
    @CategoryId        int           = NULL,
    @EmploymentTypeIds nvarchar(max) = NULL,
    @WorkplaceTypeIds  nvarchar(max) = NULL,
    @HiringKind        tinyint       = NULL,
    @DioceseId         int           = NULL,
    @Frequency         tinyint       = NULL,
    @IsPaused          bit           = NULL,
    @AlertsMax         int           = 10,
    @PageNumber        int           = 1,
    @PageSize          int           = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Locked int, @NewId int, @Found int, @OldFrequency tinyint, @Bad bit = 0,
            @ListMaxLength int = 200,            -- characters of an id list: far above 6 employment or 3 workplace type ids, refused before ISJSON or OPENJSON
            @Now datetime2(3) = SYSUTCDATETIME(),
            @CleanName nvarchar(100) = NULLIF(TRIM(@Name), N''),
            @CleanSearch nvarchar(100) = NULLIF(TRIM(@Search), N'');
    DECLARE @EmploymentType TABLE (Id tinyint NOT NULL PRIMARY KEY);
    DECLARE @WorkplaceType TABLE (Id tinyint NOT NULL PRIMARY KEY);
    DECLARE @Hit TABLE (JobId int NOT NULL PRIMARY KEY, SentAt datetime2(3) NOT NULL);
    DECLARE @Page TABLE (Seq int NOT NULL PRIMARY KEY, JobId int NOT NULL, SentAt datetime2(3) NOT NULL);
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    IF @ActionId IN (1, 2, 3, 6) AND @SeekerId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)        -- the filters, checked live (D6-2); the id lists: the length first, in its own IF, before ISJSON or OPENJSON read the text
    BEGIN
        IF @CleanName IS NULL OR @Frequency IS NULL OR @Frequency NOT IN (1, 2) OR (@HiringKind IS NOT NULL AND @HiringKind NOT BETWEEN 1 AND 4)
            SET @Bad = 1;
        ELSE IF DATALENGTH(@EmploymentTypeIds) / 2 > @ListMaxLength OR DATALENGTH(@WorkplaceTypeIds) / 2 > @ListMaxLength
            SET @Bad = 1;
        ELSE IF (@EmploymentTypeIds IS NOT NULL AND (ISJSON(@EmploymentTypeIds) = 0 OR LEFT(LTRIM(@EmploymentTypeIds), 1) <> N'['))
             OR (@WorkplaceTypeIds IS NOT NULL AND (ISJSON(@WorkplaceTypeIds) = 0 OR LEFT(LTRIM(@WorkplaceTypeIds), 1) <> N'['))
            SET @Bad = 1;
        ELSE IF EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@EmploymentTypeIds, N'[]')) AS j
                        WHERE j.type <> 2 OR NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType AS t WHERE t.Id = TRY_CONVERT(tinyint, j.value)))
             OR EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@WorkplaceTypeIds, N'[]')) AS j
                        WHERE j.type <> 2 OR NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType AS t WHERE t.Id = TRY_CONVERT(tinyint, j.value)))
             OR (@CategoryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory AS c WHERE c.Id = @CategoryId AND c.IsActive = 1))
             OR (@DioceseId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.Id = @DioceseId AND d.IsDeleted = 0))
            SET @Bad = 1;
        ELSE
        BEGIN
            INSERT INTO @EmploymentType (Id) SELECT DISTINCT TRY_CONVERT(tinyint, j.value) FROM OPENJSON(ISNULL(@EmploymentTypeIds, N'[]')) AS j;
            INSERT INTO @WorkplaceType (Id) SELECT DISTINCT TRY_CONVERT(tinyint, j.value) FROM OPENJSON(ISNULL(@WorkplaceTypeIds, N'[]')) AS j;
        END

        IF @Bad = 1
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;        -- one alert write of an account at a time
            IF (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE AccountId = @SeekerId) >= @AlertsMax
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT -8 AS Result;
                RETURN;
            END
            IF EXISTS (SELECT 1 FROM JobPortal.JobAlert WHERE AccountId = @SeekerId AND Name = @CleanName)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            INSERT INTO JobPortal.JobAlert (AccountId, Name, Search, CategoryId, HiringKind, DioceseId, Frequency, WatermarkAt, NextRunAt, CreatedAt)
            VALUES (@SeekerId, @CleanName, @CleanSearch, @CategoryId, @HiringKind, @DioceseId, @Frequency, @Now,
                    DATEADD(DAY, CASE @Frequency WHEN 1 THEN 1 ELSE 7 END, @Now), @Now);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            INSERT INTO JobPortal.JobAlertEmploymentType (JobAlertId, EmploymentTypeId) SELECT @NewId, Id FROM @EmploymentType;
            INSERT INTO JobPortal.JobAlertWorkplaceType (JobAlertId, WorkplaceTypeId) SELECT @NewId, Id FROM @WorkplaceType;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;
            SELECT @OldFrequency = Frequency FROM JobPortal.JobAlert WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND AccountId = @SeekerId;
            IF @OldFrequency IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END
            IF EXISTS (SELECT 1 FROM JobPortal.JobAlert WHERE AccountId = @SeekerId AND Name = @CleanName AND Id <> @Id)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            UPDATE JobPortal.JobAlert
            SET Name = @CleanName, Search = @CleanSearch, CategoryId = @CategoryId, HiringKind = @HiringKind, DioceseId = @DioceseId, Frequency = @Frequency,
                NextRunAt = CASE WHEN @Frequency <> @OldFrequency THEN DATEADD(DAY, CASE @Frequency WHEN 1 THEN 1 ELSE 7 END, ISNULL(LastRunAt, CreatedAt)) ELSE NextRunAt END,
                UpdatedAt = @Now
            WHERE Id = @Id;
            DELETE FROM JobPortal.JobAlertEmploymentType WHERE JobAlertId = @Id;
            DELETE FROM JobPortal.JobAlertWorkplaceType WHERE JobAlertId = @Id;
            INSERT INTO JobPortal.JobAlertEmploymentType (JobAlertId, EmploymentTypeId) SELECT @Id, Id FROM @EmploymentType;
            INSERT INTO JobPortal.JobAlertWorkplaceType (JobAlertId, WorkplaceTypeId) SELECT @Id, Id FROM @WorkplaceType;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- delete: the notices first, then the alert (types and sent rows cascade)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;
            SELECT @Found = Id FROM JobPortal.JobAlert WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND AccountId = @SeekerId;        -- waits for an open run of the alert
            IF @Found IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            DELETE FROM JobPortal.Notice WHERE JobAlertId = @Found;
            DELETE FROM JobPortal.JobAlert WHERE Id = @Found;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 4        -- get one alert with its type ids
    BEGIN
        SELECT a.Id, a.Name, CAST(a.Frequency AS int) AS Frequency, a.IsPaused, a.Search, a.CategoryId, CAST(a.HiringKind AS int) AS HiringKind, a.DioceseId
        FROM JobPortal.JobAlert AS a
        WHERE a.Id = @Id AND a.AccountId = @SeekerId;

        SELECT CAST(t.EmploymentTypeId AS int) AS Id
        FROM JobPortal.JobAlertEmploymentType AS t
        JOIN JobPortal.JobAlert AS a ON a.Id = t.JobAlertId
        WHERE a.Id = @Id AND a.AccountId = @SeekerId
        ORDER BY t.EmploymentTypeId;

        SELECT CAST(t.WorkplaceTypeId AS int) AS Id
        FROM JobPortal.JobAlertWorkplaceType AS t
        JOIN JobPortal.JobAlert AS a ON a.Id = t.JobAlertId
        WHERE a.Id = @Id AND a.AccountId = @SeekerId
        ORDER BY t.WorkplaceTypeId;
    END
    ELSE IF @ActionId = 5        -- the list of the account, newest first, with the names of the types
    BEGIN
        SELECT a.Id, a.Name, CAST(a.Frequency AS int) AS Frequency, a.IsPaused, a.PausedBySystem, a.Search, c.Name AS CategoryName,
               CAST(a.HiringKind AS int) AS HiringKind, d.Name AS DioceseName, a.LastRunAt,
               CASE WHEN a.IsPaused = 1 THEN NULL ELSE a.NextRunAt END AS NextRunAt,
               ISNULL((SELECT SUM(n.[Count]) FROM JobPortal.Notice AS n WHERE n.JobAlertId = a.Id AND n.Kind = 9 AND n.ReadAt IS NULL), 0) AS UnreadCount
        FROM JobPortal.JobAlert AS a
        LEFT JOIN dbo.InstitutionRoleCategory AS c ON c.Id = a.CategoryId
        LEFT JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
        WHERE a.AccountId = @SeekerId
        ORDER BY a.CreatedAt DESC, a.Id DESC;

        SELECT t.JobAlertId, et.Name
        FROM JobPortal.JobAlert AS a
        JOIN JobPortal.JobAlertEmploymentType AS t ON t.JobAlertId = a.Id
        JOIN JobPortal.EmploymentType AS et ON et.Id = t.EmploymentTypeId
        WHERE a.AccountId = @SeekerId
        ORDER BY t.JobAlertId, et.SortOrder;

        SELECT t.JobAlertId, wt.Name
        FROM JobPortal.JobAlert AS a
        JOIN JobPortal.JobAlertWorkplaceType AS t ON t.JobAlertId = a.Id
        JOIN JobPortal.WorkplaceType AS wt ON wt.Id = t.WorkplaceTypeId
        WHERE a.AccountId = @SeekerId
        ORDER BY t.JobAlertId, wt.SortOrder;
    END
    ELSE IF @ActionId = 6        -- pause or resume
    BEGIN
        IF @IsPaused IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;
            SELECT @Found = Id FROM JobPortal.JobAlert WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND AccountId = @SeekerId;
            IF @Found IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @IsPaused = 1
                UPDATE JobPortal.JobAlert SET IsPaused = 1, UpdatedAt = @Now WHERE Id = @Found AND IsPaused = 0;
            ELSE        -- a resume starts the alert again from now: no burst of the jobs of the pause (D6-4)
                UPDATE JobPortal.JobAlert
                SET IsPaused = 0, PausedBySystem = 0, FailCount = 0, WatermarkAt = @Now,
                    NextRunAt = DATEADD(DAY, CASE Frequency WHEN 1 THEN 1 ELSE 7 END, @Now), UpdatedAt = @Now
                WHERE Id = @Found AND IsPaused = 1;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 7        -- Alert Jobs: the alert, one page of the jobs it sent that are visible now, the total; marks its notices read
    BEGIN
        SELECT @Found = a.Id FROM JobPortal.JobAlert AS a WHERE a.Id = @Id AND a.AccountId = @SeekerId;
        SELECT a.Id, a.Name FROM JobPortal.JobAlert AS a WHERE a.Id = @Found;

        INSERT INTO @Hit (JobId, SentAt)
        SELECT s.JobId, s.SentAt
        FROM JobPortal.JobAlertSent AS s
        WHERE s.JobAlertId = @Found AND s.JobId IN (SELECT v.JobId FROM JobPortal.fn_VisibleJob(@SeekerId) AS v);

        INSERT INTO @Page (Seq, JobId, SentAt)
        SELECT x.Seq, x.JobId, x.SentAt
        FROM (SELECT h.JobId, h.SentAt, ROW_NUMBER() OVER (ORDER BY h.SentAt DESC, h.JobId DESC) AS Seq FROM @Hit AS h) AS x
        ORDER BY x.Seq
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied, p.SentAt
        FROM @Page AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Seq;

        SELECT COUNT(1) AS TotalCount FROM @Hit;

        IF @Found IS NOT NULL        -- the notice's target is this page (D6-7)
            UPDATE JobPortal.Notice SET ReadAt = @Now WHERE JobAlertId = @Found AND Kind = 9 AND ReadAt IS NULL AND AccountId = @SeekerId;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_JobAlert_Manage: unknown @ActionId.', 1;
END
GO
