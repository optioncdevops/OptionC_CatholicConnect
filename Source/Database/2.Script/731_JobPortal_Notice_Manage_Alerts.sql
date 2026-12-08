-- 731_JobPortal_Notice_Manage_Alerts.sql
-- Job Portal, phase JP6 job alerts (2026-12-07, .claude/phases/JobPortal/phase-6-alerts/PHASE.md D6-7, D6-17): JobPortal.usp_Notice_Manage re-created with the full
-- text of 722 (722 is applied and not edited) and one change: the list (ActionId 4) also answers JobAlertId (the target of a kind-9 notice "new jobs for your
-- alert": the Alert Jobs page of that alert) and AlertName (the alert's name, which the API puts in the kind-9 sentence; a LEFT JOIN on PK_JobAlert). Kind-9
-- notices are written only by usp_AlertRun_Manage 3 (729). Parameters, ActionIds 1 to 4 (1 mark one read, 2 mark all read, 3 the unread count, 4 one page),
-- the other columns, the result sets and the result codes are unchanged (the header of 722 describes them; the deviation recorded for 722 stands).
-- Indexes relied on: those of 722 and PK_JobAlert. Plan check: db-plan-729-alert-run.sql (the notice list of a seeker with 100,000 notices in the table).
-- Depends on: 722, 727. Check: db-test-722-notice.sql (Source/Tests/Database/JobPortal/phase-5-hiring) and db-test-729-alert-run.sql (phase-6-alerts).
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Notice_Manage
    @ActionId   int,
    @AccountId  int,
    @Id         bigint = NULL,
    @UnreadOnly bit    = NULL,
    @PageNumber int    = 1,
    @PageSize   int    = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Current int, @Now datetime2(3) = SYSUTCDATETIME();
    SELECT @Current = c.AccountId FROM JobPortal.fn_AccountCurrent() AS c WHERE c.AccountId = @AccountId;
    SET @UnreadOnly = ISNULL(@UnreadOnly, 0);

    IF @ActionId = 1        -- mark one read
    BEGIN
        IF @Current IS NULL
            SELECT -2 AS Result;
        ELSE
        BEGIN
            UPDATE JobPortal.Notice SET ReadAt = ISNULL(ReadAt, @Now) WHERE Id = @Id AND AccountId = @Current;
            SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -1 END AS Result;
        END
    END
    ELSE IF @ActionId = 2        -- mark all read
    BEGIN
        IF @Current IS NULL
            SELECT -2 AS Result;
        ELSE
        BEGIN
            UPDATE JobPortal.Notice SET ReadAt = @Now WHERE AccountId = @Current AND ReadAt IS NULL;
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 3        -- the unread count
        SELECT CASE WHEN @Current IS NULL THEN -2 ELSE 1 END AS Result,
               (SELECT COUNT(1) FROM JobPortal.Notice AS n WHERE n.AccountId = @Current AND n.ReadAt IS NULL) AS [Count];
    ELSE IF @ActionId = 4        -- one page: Result, the page, the total
    BEGIN
        SELECT CASE WHEN @Current IS NULL THEN -2 ELSE 1 END AS Result;

        SELECT n.Id, CAST(n.Kind AS int) AS Kind, n.JobId, n.ApplicationId, n.InterviewId, n.JobAlertId, CAST(n.Status AS int) AS Status, n.[Count], n.CreatedAt,
               CAST(CASE WHEN n.ReadAt IS NULL THEN 0 ELSE 1 END AS bit) AS IsRead,
               ISNULL(j.Title, N'') AS JobTitle, ISNULL(j.HiringName, N'') AS HiringName, ISNULL(a.ApplicantName, N'') AS ApplicantName,
               CAST(CASE WHEN a.AccountId = n.AccountId THEN 1 ELSE 0 END AS bit) AS IsApplicantSide, ISNULL(ja.Name, N'') AS AlertName
        FROM JobPortal.Notice AS n
        LEFT JOIN JobPortal.Job AS j ON j.Id = n.JobId
        LEFT JOIN JobPortal.Application AS a ON a.Id = n.ApplicationId
        LEFT JOIN JobPortal.JobAlert AS ja ON ja.Id = n.JobAlertId
        WHERE n.AccountId = @Current AND (@UnreadOnly = 0 OR n.ReadAt IS NULL)
        ORDER BY n.CreatedAt DESC, n.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM JobPortal.Notice AS n WHERE n.AccountId = @Current AND (@UnreadOnly = 0 OR n.ReadAt IS NULL);
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Notice_Manage: unknown @ActionId.', 1;
END
GO
