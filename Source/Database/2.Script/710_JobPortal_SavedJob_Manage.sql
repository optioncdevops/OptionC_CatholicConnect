-- 710_JobPortal_SavedJob_Manage.sql
-- Job Portal, phase JP4 find and apply (2026-12-07, .claude/phases/JobPortal/phase-4-find-and-apply/PHASE.md D4-5, D4-6; JP-D15): Saved Jobs and Recently Viewed.
--
-- JobPortal.usp_SavedJob_Manage, @ActionId in ascending order with no gap. Not the default meanings of rule 0.25 (1 insert, 2 update, 3 delete, 4 get by id,
-- 5 list): a saved job has no update and no read of its own, and the Recently Viewed list (written by usp_JobSearch_Manage 3) is read here, so the "no gap"
-- rule wins (recorded in backend-api-standards references/known-deviations.md, as usp_Preference_Manage). Every action starts with JobPortal.fn_SeekerAccount
-- (704): not a current Job Seeker = -2 (the lists return empty result sets).
--   1 (DefaultNumber.One)    save the job @Id: idempotent (a job saved already answers 1 and keeps its row and SavedAt). Only a job the seeker may see now
--                            (JobPortal.fn_VisibleJob), else -1. At most 200 saved jobs per account, counted inside the transaction after a lock on the account row
--                            (UPDLOCK, HOLDLOCK on PK_Account), so two saves at once cannot make a 201st: -8
--   2 (DefaultNumber.Two)    unsave the job @Id: idempotent (a job not saved answers 1). No visibility check: the seeker removes an own row
--   3 (DefaultNumber.Three)  Saved Jobs: one page of the saved jobs the seeker may see now (newest saved first, tie-breaker job id descending), as job cards
--                            (JobPortal.fn_JobCard, 709) with SavedAt, then the total count. A saved row whose job is hidden stays stored and is not listed (JP-D15)
--   4 (DefaultNumber.Four)   Recently Viewed: the same for JobPortal.JobView (newest viewed first) with ViewedAt
--   any other value: THROW 50001.
-- Result codes (JobPortal Infrastructure enum SeekerJobStatus): 1 done, -1 not found (the job is not visible), -2 not a current Job Seeker, -8 the saved-job limit.
-- A refusal inside the transaction COMMITs its own empty transaction (nothing was written) and never ROLLBACKs (safe under INSERT ... EXEC, Msg 3915).
-- Indexes relied on: PK_Account (the lock), PK_SavedJob (the save and unsave), IX_SavedJob_AccountId_SavedAt (the count and the list), IX_JobView_AccountId_ViewedAt
-- (the Recently Viewed list), fn_VisibleJob's (707), PK_Job. Plan check (rule 0.28.8): the lists read at most 200 or 50 rows of one account and keep only the
-- visible ones; measured with 100,000 rolled-back jobs in Source/Tests/Database/JobPortal/phase-4-find-and-apply/db-plan-709-find-jobs.sql.
-- Depends on: 704 (fn_SeekerAccount), 707 (fn_VisibleJob), 708 (tables), 709 (fn_JobCard). Check: db-test-710-saved-job.sql in the same folder.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_SavedJob_Manage
    @ActionId   int,
    @AccountId  int,
    @Id         int = NULL,
    @PageNumber int = 1,
    @PageSize   int = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Locked int,
            @SavedMax int = 200,                 -- API SavedJobLimits.SavedMax
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Hit TABLE (JobId int NOT NULL PRIMARY KEY, At datetime2(3) NOT NULL);
    DECLARE @Page TABLE (Seq int NOT NULL PRIMARY KEY, JobId int NOT NULL, At datetime2(3) NOT NULL);
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    IF @ActionId IN (1, 2) AND @SeekerId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId = 1        -- save, idempotent, at most @SavedMax
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM JobPortal.fn_VisibleJob(@SeekerId) AS v WHERE v.JobId = @Id)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;        -- one saved-job write of an account at a time
            IF EXISTS (SELECT 1 FROM JobPortal.SavedJob WHERE AccountId = @SeekerId AND JobId = @Id)
            BEGIN
                COMMIT TRANSACTION;        -- saved already: nothing to write
                SELECT 1 AS Result;
                RETURN;
            END
            IF (SELECT COUNT(1) FROM JobPortal.SavedJob WHERE AccountId = @SeekerId) >= @SavedMax
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -8 AS Result;
                RETURN;
            END

            INSERT INTO JobPortal.SavedJob (AccountId, JobId, SavedAt) VALUES (@SeekerId, @Id, @Now);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 2        -- unsave, idempotent
    BEGIN
        DELETE FROM JobPortal.SavedJob WHERE AccountId = @SeekerId AND JobId = @Id;
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId IN (3, 4)        -- 3 Saved Jobs, 4 Recently Viewed: one page of the visible ones, then the total count
    BEGIN
        IF @ActionId = 3
            INSERT INTO @Hit (JobId, At)
            SELECT s.JobId, s.SavedAt
            FROM JobPortal.SavedJob AS s
            WHERE s.AccountId = @SeekerId AND s.JobId IN (SELECT v.JobId FROM JobPortal.fn_VisibleJob(@SeekerId) AS v);
        ELSE
            INSERT INTO @Hit (JobId, At)
            SELECT w.JobId, w.ViewedAt
            FROM JobPortal.JobView AS w
            WHERE w.AccountId = @SeekerId AND w.JobId IN (SELECT v.JobId FROM JobPortal.fn_VisibleJob(@SeekerId) AS v);

        INSERT INTO @Page (Seq, JobId, At)
        SELECT x.Seq, x.JobId, x.At
        FROM (SELECT h.JobId, h.At, ROW_NUMBER() OVER (ORDER BY h.At DESC, h.JobId DESC) AS Seq FROM @Hit AS h) AS x
        ORDER BY x.Seq
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied,
               CASE WHEN @ActionId = 3 THEN p.At END AS SavedAt, CASE WHEN @ActionId = 4 THEN p.At END AS ViewedAt
        FROM @Page AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Seq;

        SELECT COUNT(1) AS TotalCount FROM @Hit;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_SavedJob_Manage: unknown @ActionId.', 1;
END
GO
