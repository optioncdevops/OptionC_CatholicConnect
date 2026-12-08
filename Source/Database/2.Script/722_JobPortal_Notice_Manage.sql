-- 722_JobPortal_Notice_Manage.sql
-- Job Portal, phase JP5 hiring (2026-12-07, .claude/phases/JobPortal/phase-5-hiring/PHASE.md D5-2, D5-11, D5-12): the in-app notices of the signed-in account,
-- for both roles. Notices are written only by the event procedures (usp_Application_Manage 1 and 2 since 723, usp_Applicant_Manage 2,
-- usp_ApplicationMessage_Manage 1, usp_Interview_Manage 1 to 3), never by this procedure.
--
-- JobPortal.usp_Notice_Manage, @ActionId in ascending order with no gap. Any current account (fn_AccountCurrent); -2 otherwise. A notice is reached only by its
-- recipient (AccountId = @AccountId, from the token); another account's notice is -1, as an unknown id.
--   1 (DefaultNumber.One)   mark one read (@Id): Result 1 (also when it was read already), or -1, -2.
--   2 (DefaultNumber.Two)   mark every unread notice of the account read: Result 1, or -2.
--   3 (DefaultNumber.Three) the unread count (the badge): Result (1 or -2) and Count, one seek on the filtered IX_Notice_AccountId_Unread.
--   4 (DefaultNumber.Four)  one page of the notices, newest first (CreatedAt, Id descending), @UnreadOnly 1 for the unread ones only: first Result (1 or -2), then
--                           the page with what the API needs to build the sentence (Kind, Status, Count, the job title, the hiring name, the applicant's name,
--                           whether the recipient is the applicant) and the targets (JobId, ApplicationId), then the total.
--   any other value: THROW 50001.
-- A recorded deviation: 1 is not "insert" (notices are inserted only by the event procedures), 2 is not a generic update, 3 not a delete and 4 is the list.
-- A notice whose application the recipient can no longer reach still lists; opening its target answers that target's 404 (D5-11).
-- Indexes relied on: IX_Notice_AccountId_CreatedAt (the list), IX_Notice_AccountId_Unread (the count, mark all), PK_Notice, PK_Job, PK_Application.
-- Plan check: Source/Tests/Database/JobPortal/phase-5-hiring/db-plan-720-722-messages-notices.sql (rolled back).
-- Depends on: 675 (fn_AccountCurrent), 718. Check: db-test-722-notice.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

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

        SELECT n.Id, CAST(n.Kind AS int) AS Kind, n.JobId, n.ApplicationId, n.InterviewId, CAST(n.Status AS int) AS Status, n.[Count], n.CreatedAt,
               CAST(CASE WHEN n.ReadAt IS NULL THEN 0 ELSE 1 END AS bit) AS IsRead,
               ISNULL(j.Title, N'') AS JobTitle, ISNULL(j.HiringName, N'') AS HiringName, ISNULL(a.ApplicantName, N'') AS ApplicantName,
               CAST(CASE WHEN a.AccountId = n.AccountId THEN 1 ELSE 0 END AS bit) AS IsApplicantSide
        FROM JobPortal.Notice AS n
        LEFT JOIN JobPortal.Job AS j ON j.Id = n.JobId
        LEFT JOIN JobPortal.Application AS a ON a.Id = n.ApplicationId
        WHERE n.AccountId = @Current AND (@UnreadOnly = 0 OR n.ReadAt IS NULL)
        ORDER BY n.CreatedAt DESC, n.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM JobPortal.Notice AS n WHERE n.AccountId = @Current AND (@UnreadOnly = 0 OR n.ReadAt IS NULL);
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Notice_Manage: unknown @ActionId.', 1;
END
GO
