-- 712_JobPortal_ExternalApply_Manage.sql
-- Job Portal, phase JP4 find and apply (2026-12-07, .claude/phases/JobPortal/phase-4-find-and-apply/PHASE.md D4-9; JP-D19): apply on the employer's website.
--
-- JobPortal.usp_ExternalApply_Manage, @ActionId in ascending order with no gap, the default meanings of rule 0.25 (1 insert, 2 update). Every action starts with
-- JobPortal.fn_SeekerAccount (704): not a current Job Seeker = -2.
--   1 (DefaultNumber.One)    the seeker opens the employer's link of @JobId: only a job the seeker may see now (JobPortal.fn_VisibleJob: Open, not deleted, in the
--                            audience) whose ApplyMethod is 2, else -1. Records the click in JobPortal.ExternalApply (one row per account and job: first and last
--                            click time, click count) with MERGE ... HOLDLOCK, so two clicks at once cannot insert twice. Job.ExternalClickCount counts PEOPLE:
--                            it is raised only when the row is inserted (an account's first click), in the same transaction. Result 1 with Url (Job.ApplyUrl)
--   2 (DefaultNumber.Two)    "I applied" on @JobId: @Applied 1 sets ExternalApply.AppliedAt (kept when set already), 0 clears it. Only after a click was recorded
--                            (no row = -9). No visibility check: the seeker marks an own record (also after the job closed)
--   any other value: THROW 50001.
-- Result codes (JobPortal Infrastructure enum SeekerJobStatus): 1 done, -1 not found, -2 not a current Job Seeker, -9 no click recorded.
-- Every refusal is answered before a transaction starts (nothing to undo; safe under INSERT ... EXEC).
-- Indexes relied on: PK_ExternalApply (the MERGE and the mark), PK_Job, fn_VisibleJob's (707).
-- Depends on: 691 (Job.ApplyUrl, Job.ExternalClickCount), 704 (fn_SeekerAccount), 707 (fn_VisibleJob), 708 (ExternalApply).
-- Check: db-test-712-external-apply.sql in Source/Tests/Database/JobPortal/phase-4-find-and-apply. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_ExternalApply_Manage
    @ActionId  int,
    @AccountId int,
    @JobId     int = NULL,
    @Applied   bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Url nvarchar(500), @Found int,
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Merged TABLE (Act nvarchar(10) NOT NULL);
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    IF @ActionId IN (1, 2) AND @SeekerId IS NULL
    BEGIN
        SELECT -2 AS Result, CAST(NULL AS nvarchar(500)) AS Url;
        RETURN;
    END

    IF @ActionId = 1        -- open the employer's link: record the click, answer the link
    BEGIN
        SELECT @Found = j.Id, @Url = j.ApplyUrl
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE v.JobId = @JobId AND j.ApplyMethod = 2 AND j.ApplyUrl IS NOT NULL;

        IF @Found IS NULL
        BEGIN
            SELECT -1 AS Result, CAST(NULL AS nvarchar(500)) AS Url;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            MERGE JobPortal.ExternalApply WITH (HOLDLOCK) AS t
            USING (SELECT @SeekerId AS AccountId, @Found AS JobId) AS s
               ON t.AccountId = s.AccountId AND t.JobId = s.JobId
            WHEN MATCHED THEN
                UPDATE SET t.LastClickAt = @Now, t.ClickCount = t.ClickCount + 1
            WHEN NOT MATCHED THEN
                INSERT (AccountId, JobId, FirstClickAt, LastClickAt, ClickCount) VALUES (s.AccountId, s.JobId, @Now, @Now, 1)
            OUTPUT $action INTO @Merged (Act);

            IF EXISTS (SELECT 1 FROM @Merged WHERE Act = N'INSERT')
                UPDATE JobPortal.Job SET ExternalClickCount = ExternalClickCount + 1 WHERE Id = @Found;        -- people, not clicks
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, @Url AS Url;
    END
    ELSE IF @ActionId = 2        -- "I applied": set or clear, only after a click
    BEGIN
        UPDATE JobPortal.ExternalApply
        SET AppliedAt = CASE WHEN @Applied = 1 THEN ISNULL(AppliedAt, @Now) END
        WHERE AccountId = @SeekerId AND JobId = @JobId;

        IF @@ROWCOUNT = 0
            SELECT -9 AS Result, CAST(NULL AS nvarchar(500)) AS Url;
        ELSE
            SELECT 1 AS Result, CAST(NULL AS nvarchar(500)) AS Url;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_ExternalApply_Manage: unknown @ActionId.', 1;
END
GO
