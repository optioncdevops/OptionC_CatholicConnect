-- 721_JobPortal_Interview_Manage.sql
-- Job Portal, phase JP5 hiring (2026-12-07, .claude/phases/JobPortal/phase-5-hiring/PHASE.md D5-1, D5-2, D5-9, D5-10, D5-11): the interviews of an application.
--
-- JobPortal.usp_Interview_Manage, @ActionId in ascending order with no gap:
--   1 (DefaultNumber.One)   propose (poster; the unit scope of D5-1): @Id the application, @StartsAt (UTC, at least @MinLeadMinutes ahead and at most @MaxAheadDays
--                           ahead), @TimeZoneId (1 to 64 characters; the API resolves it as an IANA id), @DurationMinutes (@DurationMin to @DurationMax), @Mode 1 in
--                           person, 2 online, 3 phone, @Location (required for 1 and 3, 1 to @LocationMaxLength), @MeetingLink (required for 2: an https://
--                           address with a host, no space or control character, at most @LinkMaxLength: the 717 link rule), @Note (up to @NoteMaxLength, no
--                           control character other than tab, LF and CR); the field the mode does not use is not stored. -3 for a value that breaks a rule.
--                           Under the Application row lock (UPDLOCK, HOLDLOCK): -1 not of the unit; -6 Withdrawn; -5 not Shortlisted (README flow 4); -7 a
--                           Proposed interview is waiting (also UX_Interview_ApplicationId_Proposed, D5-10); -11 @InterviewsMax interviews reached. Then the
--                           interview (status 1, ProposedBy the poster) and the seeker's kind-5 notice. Result = the new interview id.
--   2 (DefaultNumber.Two)   answer (seeker; the application of fn_SeekerAccount): @Id the interview, @Answer 2 accept or 3 ask for another time with @Note
--                           (required for 3, 1 to @AnswerNoteMaxLength; ignored for 2) -> -3 otherwise. The Interview row is taken with UPDLOCK, HOLDLOCK and
--                           changed only while it is Proposed and its start is in the future, else -8 (a second answer, an answer racing a cancel, a past
--                           proposal). Writes Status, AnswerNote, AnsweredAt and the kind-6 or kind-7 notice of every current Poster of the unit. Result 1.
--   3 (DefaultNumber.Three) cancel (poster): @Id the interview, @Note optional (the note rules of 1, kept as CancelNote). The Interview row with UPDLOCK, HOLDLOCK;
--                           -1 not of the unit; -8 not Proposed or Accepted, or the start has passed. Soft: status 4, CancelledBy, CancelledAt, and the
--                           seeker's kind-8 notice. Result 1. The default meaning of "delete" in this schema (a soft delete).
--   any other value: THROW 50001.
-- Result codes (HiringStatus): -1 not found, -2 not a current Poster (1, 3) or Job Seeker (2), -3 a value breaks a rule, -5 not Shortlisted, -6 withdrawn,
-- -7 an interview is already proposed, -8 the interview can no longer be answered or cancelled, -11 the interview limit, 1 done (1 returns the new id). A refusal
-- inside a transaction COMMITs its own empty transaction.
-- Limits passed by the API (HiringLimits): @MinLeadMinutes 60, @MaxAheadDays 180, @DurationMin 15, @DurationMax 480, @LocationMaxLength 300, @LinkMaxLength 500,
-- @NoteMaxLength 1,000, @AnswerNoteMaxLength 500, @InterviewsMax 20.
-- Lock order: propose locks the Application row then writes Interview; answer and cancel lock the Interview row only; a status change and a withdraw lock the
-- Application row then update Interview rows. No path locks Interview before Application, so no deadlock cycle.
-- Indexes relied on: PK_Application, PK_Interview, UX_Interview_ApplicationId_Proposed, IX_Interview_ApplicationId_StartsAt, IX_Job_Owner / PK_Job.
-- Depends on: 704 (fn_SeekerAccount), 691 (fn_PosterUnit), 718. Check: db-test-721-interview.sql and the two-session tests
-- db-test-721-race-session-a/-b.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Interview_Manage
    @ActionId            int,
    @AccountId           int,
    @Id                  int           = NULL,
    @StartsAt            datetime2(0)  = NULL,
    @TimeZoneId          varchar(100)  = NULL,
    @DurationMinutes     int           = NULL,
    @Mode                tinyint       = NULL,
    @Location            nvarchar(max) = NULL,
    @MeetingLink         nvarchar(max) = NULL,
    @Note                nvarchar(max) = NULL,
    @Answer              tinyint       = NULL,
    @MinLeadMinutes      int           = 60,
    @MaxAheadDays        int           = 180,
    @DurationMin         int           = 15,
    @DurationMax         int           = 480,
    @LocationMaxLength   int           = 300,
    @LinkMaxLength       int           = 500,
    @NoteMaxLength       int           = 1000,
    @AnswerNoteMaxLength int           = 500,
    @InterviewsMax       int           = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @SeekerId int, @Found int, @FoundJob int, @FoundApp int, @OldStatus tinyint, @Owner int, @OwnerKind tinyint, @OwnerId int,
            @StartsOld datetime2(0), @Refusal int, @NewId int,
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Ctrl nvarchar(20) = N'%[' + NCHAR(0) + N'-' + NCHAR(8) + NCHAR(11) + NCHAR(12) + NCHAR(14) + N'-' + NCHAR(31) + N']%',
            @AnyCtrl nvarchar(10) = N'%[' + NCHAR(0) + N'-' + NCHAR(31) + N']%';

    SET @Note = NULLIF(TRIM(@Ws FROM @Note), N'');

    IF @ActionId IN (1, 3)
        SELECT @UnitKind = u.UnitKind, @UnitId = u.UnitId FROM JobPortal.fn_PosterUnit(@AccountId) AS u;
    ELSE IF @ActionId = 2
        SELECT @SeekerId = s.AccountId FROM JobPortal.fn_SeekerAccount(@AccountId) AS s;

    IF (@ActionId IN (1, 3) AND @UnitKind IS NULL) OR (@ActionId = 2 AND @SeekerId IS NULL)
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId = 1        -- propose
    BEGIN
        SET @Location = NULLIF(TRIM(@Ws FROM @Location), N'');
        SET @MeetingLink = NULLIF(TRIM(@Ws FROM @MeetingLink), N'');
        SET @TimeZoneId = NULLIF(TRIM(@TimeZoneId), '');
        IF @Mode = 2 SET @Location = NULL ELSE SET @MeetingLink = NULL;        -- the field the mode does not use is not stored
        IF @StartsAt IS NULL OR @StartsAt < DATEADD(MINUTE, @MinLeadMinutes, @Now) OR @StartsAt > DATEADD(DAY, @MaxAheadDays, @Now)
           OR @TimeZoneId IS NULL OR LEN(@TimeZoneId) > 64 OR @DurationMinutes IS NULL OR @DurationMinutes NOT BETWEEN @DurationMin AND @DurationMax
           OR @Mode IS NULL OR @Mode NOT BETWEEN 1 AND 3
           OR (@Mode IN (1, 3) AND (@Location IS NULL OR LEN(@Location) > @LocationMaxLength OR @Location COLLATE Latin1_General_BIN2 LIKE @Ctrl))
           OR (@Mode = 2 AND (@MeetingLink IS NULL OR LEN(@MeetingLink) > @LinkMaxLength OR @MeetingLink NOT LIKE N'https://_%' OR @MeetingLink LIKE N'% %'
                              OR @MeetingLink COLLATE Latin1_General_BIN2 LIKE @AnyCtrl))
           OR LEN(@Note) > @NoteMaxLength OR @Note COLLATE Latin1_General_BIN2 LIKE @Ctrl
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Found = a.Id, @FoundJob = a.JobId, @OldStatus = a.Status, @Owner = a.AccountId
            FROM JobPortal.Application AS a WITH (UPDLOCK, HOLDLOCK)
            JOIN JobPortal.Job AS j ON j.Id = a.JobId
            WHERE a.Id = @Id AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0;

            SET @Refusal =
                CASE WHEN @Found IS NULL THEN -1
                     WHEN @OldStatus = 5 THEN -6
                     WHEN @OldStatus <> 2 THEN -5
                     WHEN EXISTS (SELECT 1 FROM JobPortal.Interview AS i WHERE i.ApplicationId = @Found AND i.Status = 1) THEN -7
                     WHEN (SELECT COUNT(1) FROM JobPortal.Interview AS i WHERE i.ApplicationId = @Found) >= @InterviewsMax THEN -11
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            INSERT INTO JobPortal.Interview (ApplicationId, Status, StartsAt, TimeZoneId, DurationMinutes, Mode, Location, MeetingLink, Note, ProposedBy, ProposedAt)
            VALUES (@Found, 1, @StartsAt, @TimeZoneId, @DurationMinutes, @Mode, @Location, @MeetingLink, @Note, @AccountId, @Now);
            SET @NewId = SCOPE_IDENTITY();
            INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, InterviewId, [Count], CreatedAt) VALUES (@Owner, 5, @FoundJob, @Found, @NewId, 1, @Now);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId IN (2, 3)        -- answer (seeker) / cancel (poster)
    BEGIN
        IF (@ActionId = 2 AND (@Answer IS NULL OR @Answer NOT IN (2, 3) OR (@Answer = 3 AND (@Note IS NULL OR LEN(@Note) > @AnswerNoteMaxLength))))
           OR (@ActionId = 3 AND LEN(@Note) > @NoteMaxLength)
           OR @Note COLLATE Latin1_General_BIN2 LIKE @Ctrl
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END
        IF @ActionId = 2 AND @Answer = 2 SET @Note = NULL;        -- an accept carries no note

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Found = i.Id, @OldStatus = i.Status, @StartsOld = i.StartsAt, @FoundApp = a.Id, @FoundJob = a.JobId, @Owner = a.AccountId,
                   @OwnerKind = j.OwnerKind, @OwnerId = j.OwnerId
            FROM JobPortal.Interview AS i WITH (UPDLOCK, HOLDLOCK)
            JOIN JobPortal.Application AS a ON a.Id = i.ApplicationId
            JOIN JobPortal.Job AS j ON j.Id = a.JobId
            WHERE i.Id = @Id
              AND ((@ActionId = 2 AND a.AccountId = @SeekerId) OR (@ActionId = 3 AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0));

            SET @Refusal =
                CASE WHEN @Found IS NULL THEN -1
                     WHEN @StartsOld <= @Now THEN -8
                     WHEN @ActionId = 2 AND @OldStatus <> 1 THEN -8
                     WHEN @ActionId = 3 AND @OldStatus NOT IN (1, 2) THEN -8
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            IF @ActionId = 2
            BEGIN
                UPDATE JobPortal.Interview SET Status = @Answer, AnswerNote = @Note, AnsweredAt = @Now WHERE Id = @Found;
                INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, InterviewId, [Count], CreatedAt)
                SELECT DISTINCT p.AccountId, CASE WHEN @Answer = 2 THEN 6 ELSE 7 END, @FoundJob, @FoundApp, @Found, 1, @Now
                FROM JobPortal.fn_UnitPosterAccount(@OwnerKind, @OwnerId) AS p;
            END
            ELSE
            BEGIN
                UPDATE JobPortal.Interview SET Status = 4, CancelNote = @Note, CancelledBy = @AccountId, CancelledAt = @Now WHERE Id = @Found;
                INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, ApplicationId, InterviewId, [Count], CreatedAt) VALUES (@Owner, 8, @FoundJob, @FoundApp, @Found, 1, @Now);
            END
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Interview_Manage: unknown @ActionId.', 1;
END
GO
