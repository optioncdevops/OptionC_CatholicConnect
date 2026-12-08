-- 720_JobPortal_ApplicationMessage_Manage.sql
-- Job Portal, phase JP5 hiring (2026-12-07, .claude/phases/JobPortal/phase-5-hiring/PHASE.md D5-1, D5-2, D5-8, D5-11): the messages of an application, both ways.
--
-- JobPortal.usp_ApplicationMessage_Manage, @ActionId in ascending order with no gap. The side is decided here from the account, never from the request: the
-- current Job Seeker who owns the application (fn_SeekerAccount; side 2, applicant), otherwise a current Poster of the job's unit (fn_PosterUnit with the
-- OwnerKind / OwnerId scope of usp_Job_Manage; side 1, employer). Anything else is -1 (not found), or -2 when the account is neither a current seeker nor a
-- current poster.
--   1 (DefaultNumber.One)   send (@Id the application, @Body): the body trimmed of tab, LF, CR and space, 1 to @BodyMaxLength characters, no control character
--                           other than tab, LF and CR (Latin1_General_BIN2) -> -3. Under the Application row lock (UPDLOCK, HOLDLOCK): -1; a Withdrawn
--                           application -6 (the thread is read only); the sender's messages on this application in the last @WindowMinutes minutes reach
--                           @PerApplicationMax -> -9; the sender account's messages on all applications in the window reach @PerAccountMax -> -9 (a seek on
--                           IX_ApplicationMessage_SenderAccountId_SentAt); a seeker whose last @UnansweredMax messages are all without an employer message
--                           after them -> -10. Then the message and the kind-4 notice of the other side, coalesced: an unread kind-4 notice of the recipient
--                           for this application has its Count raised and CreatedAt set, else one is inserted (the seeker for an employer message, every
--                           current Poster of the unit, fn_UnitPosterAccount, for an applicant message), in the same transaction. Result = the new message id.
--   2 (DefaultNumber.Two)   one page of the thread (@Id, @PageNumber, @PageSize): first Result (1, -1, -2), then the page newest first (SentAt, Id descending)
--                           with the sender's name (on the seeker's side the employer is the job's HiringName; on the poster's side the colleague's name, the
--                           applicant the ApplicantName of the snapshot), then the total. Opening the thread marks the other side's messages read (ReadAt) and
--                           the reader's unread kind-4 notice of this application read. A list, not an update: a recorded deviation.
--   any other value: THROW 50001.
-- Result codes (HiringStatus): -1 not found, -2 not a current Job Seeker or Poster, -3 a value breaks a rule, -6 withdrawn, -9 the message rate, -10 wait for a
-- reply, 1 done (a send returns the new id). A refusal inside the transaction COMMITs its own empty transaction.
-- Limits passed by the API (HiringLimits): @BodyMaxLength 2,000, @PerApplicationMax 10, @PerAccountMax 100, @WindowMinutes 60, @UnansweredMax 3.
-- Indexes relied on: PK_Application, IX_Job_Owner / PK_Job, IX_ApplicationMessage_ApplicationId_SentAt (thread, per-application rate, the last messages),
-- IX_ApplicationMessage_SenderAccountId_SentAt (per-account rate), IX_ApplicationMessage_Unread, IX_Notice_AccountId_Unread (coalescing, mark read).
-- Plan check: Source/Tests/Database/JobPortal/phase-5-hiring/db-plan-720-722-messages-notices.sql (rolled back).
-- Depends on: 704 (fn_SeekerAccount), 691 (fn_PosterUnit), 718. Check: db-test-720-message.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_ApplicationMessage_Manage
    @ActionId          int,
    @AccountId         int,
    @Id                int           = NULL,
    @Body              nvarchar(max) = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 20,
    @BodyMaxLength     int           = 2000,
    @PerApplicationMax int           = 10,
    @PerAccountMax     int           = 100,
    @WindowMinutes     int           = 60,
    @UnansweredMax     int           = 3
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @UnitKind tinyint, @UnitId int, @Side tinyint, @Found int, @FoundJob int, @OldStatus tinyint, @Owner int, @OwnerKind tinyint, @OwnerId int,
            @Refusal int, @NewId int,
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Ctrl nvarchar(20) = N'%[' + NCHAR(0) + N'-' + NCHAR(8) + NCHAR(11) + NCHAR(12) + NCHAR(14) + N'-' + NCHAR(31) + N']%';
    DECLARE @Recipient TABLE (AccountId int NOT NULL PRIMARY KEY);

    SELECT @SeekerId = s.AccountId FROM JobPortal.fn_SeekerAccount(@AccountId) AS s;
    IF @SeekerId IS NULL
        SELECT @UnitKind = u.UnitKind, @UnitId = u.UnitId FROM JobPortal.fn_PosterUnit(@AccountId) AS u;
    SET @Side = CASE WHEN @SeekerId IS NOT NULL THEN 2 WHEN @UnitKind IS NOT NULL THEN 1 END;

    IF @ActionId = 1        -- send
    BEGIN
        IF @Side IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        SET @Body = NULLIF(TRIM(@Ws FROM @Body), N'');
        IF @Body IS NULL OR LEN(@Body) > @BodyMaxLength OR @Body COLLATE Latin1_General_BIN2 LIKE @Ctrl
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Found = a.Id, @FoundJob = a.JobId, @OldStatus = a.Status, @Owner = a.AccountId, @OwnerKind = j.OwnerKind, @OwnerId = j.OwnerId
            FROM JobPortal.Application AS a WITH (UPDLOCK, HOLDLOCK)
            JOIN JobPortal.Job AS j ON j.Id = a.JobId
            WHERE a.Id = @Id
              AND ((@Side = 2 AND a.AccountId = @SeekerId) OR (@Side = 1 AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0));

            SET @Refusal =
                CASE WHEN @Found IS NULL THEN -1
                     WHEN @OldStatus = 5 THEN -6
                     WHEN (SELECT COUNT(1) FROM JobPortal.ApplicationMessage AS m
                           WHERE m.ApplicationId = @Found AND m.SentAt > DATEADD(MINUTE, -@WindowMinutes, @Now) AND m.SenderAccountId = @AccountId) >= @PerApplicationMax THEN -9
                     WHEN (SELECT COUNT(1) FROM JobPortal.ApplicationMessage AS m
                           WHERE m.SenderAccountId = @AccountId AND m.SentAt > DATEADD(MINUTE, -@WindowMinutes, @Now)) >= @PerAccountMax THEN -9
                     WHEN @Side = 2 AND (SELECT COUNT(1) FROM JobPortal.ApplicationMessage AS m
                                         WHERE m.ApplicationId = @Found AND m.SenderSide = 2
                                           AND m.Id > ISNULL((SELECT MAX(e.Id) FROM JobPortal.ApplicationMessage AS e WHERE e.ApplicationId = @Found AND e.SenderSide = 1), 0)) >= @UnansweredMax THEN -10
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            INSERT INTO JobPortal.ApplicationMessage (ApplicationId, SenderSide, SenderAccountId, Body, SentAt) VALUES (@Found, @Side, @AccountId, @Body, @Now);
            SET @NewId = SCOPE_IDENTITY();

            IF @Side = 1
                INSERT INTO @Recipient (AccountId) VALUES (@Owner);
            ELSE
                INSERT INTO @Recipient (AccountId) SELECT DISTINCT p.AccountId FROM JobPortal.fn_UnitPosterAccount(@OwnerKind, @OwnerId) AS p;

            UPDATE n SET [Count] = n.[Count] + 1, CreatedAt = @Now
            FROM JobPortal.Notice AS n
            JOIN @Recipient AS r ON r.AccountId = n.AccountId
            WHERE n.Kind = 4 AND n.ApplicationId = @Found AND n.ReadAt IS NULL;

            INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, [Count], CreatedAt)
            SELECT r.AccountId, 4, @FoundJob, @Found, 1, @Now
            FROM @Recipient AS r
            WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Notice AS n WHERE n.AccountId = r.AccountId AND n.Kind = 4 AND n.ApplicationId = @Found AND n.ReadAt IS NULL);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- one page of the thread: Result, the page, the total
    BEGIN
        SELECT @Found = a.Id, @FoundJob = a.JobId
        FROM JobPortal.Application AS a
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        WHERE a.Id = @Id
          AND ((@Side = 2 AND a.AccountId = @SeekerId) OR (@Side = 1 AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0));
        SELECT CASE WHEN @Side IS NULL THEN -2 WHEN @Found IS NULL THEN -1 ELSE 1 END AS Result;

        IF @Found IS NOT NULL
        BEGIN
            UPDATE JobPortal.ApplicationMessage SET ReadAt = @Now WHERE ApplicationId = @Found AND SenderSide <> @Side AND ReadAt IS NULL;
            UPDATE JobPortal.Notice SET ReadAt = @Now WHERE AccountId = @AccountId AND Kind = 4 AND ApplicationId = @Found AND ReadAt IS NULL;
        END

        SELECT m.Id, CAST(m.SenderSide AS int) AS Side,
               CASE WHEN m.SenderSide = 1 AND @Side = 2 THEN j.HiringName
                    WHEN m.SenderSide = 2 AND @Side = 1 THEN a.ApplicantName
                    ELSE CONCAT_WS(N' ', s.FirstName, s.LastName) END AS SenderName,
               m.Body, m.SentAt, CAST(CASE WHEN m.ReadAt IS NULL THEN 0 ELSE 1 END AS bit) AS IsRead
        FROM JobPortal.ApplicationMessage AS m
        JOIN JobPortal.Application AS a ON a.Id = m.ApplicationId
        JOIN JobPortal.Job AS j ON j.Id = a.JobId
        JOIN JobPortal.Account AS s ON s.Id = m.SenderAccountId
        WHERE m.ApplicationId = @Found
        ORDER BY m.SentAt DESC, m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM JobPortal.ApplicationMessage AS m WHERE m.ApplicationId = @Found;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_ApplicationMessage_Manage: unknown @ActionId.', 1;
END
GO
