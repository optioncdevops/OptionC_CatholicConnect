-- 752_JobPortal_Invitation_Manage.sql
-- Job Portal, phase JP7 invitations to apply (2026-12-07, .claude/phases/JobPortal/phase-7-talent-search/PHASE.md D7-6 to D7-8, D7-10 to D7-13; items T3 to
-- T6).
--
--   JobPortal.usp_Invitation_Manage   both sides of an invitation; the side is decided from the account (the usp_ApplicationMessage_Manage pattern): the poster
--   actions need JobPortal.fn_PosterUnit(@AccountId), the seeker actions JobPortal.fn_SeekerAccount(@AccountId), else -2. @ActionId in ascending order with no
--   gap (4 is a form read and 6 to 8 are beyond the default meanings of rule 0.25: recorded in backend-api-standards references/known-deviations.md):
--     1 (DefaultNumber.One)    insert (poster): invite @SeekerId to @JobId with an optional @Message. Message trimmed (spaces, tab, LF, CR), 1 to @MessageMaxLength
--                              characters or none, no control character other than tab, LF, CR (Latin1_General_BIN2), else -3. In one transaction, in the lock
--                              order of D7-13: sp_getapplock 'JobPortal.Invite.{UnitKind}.{UnitId}' (Exclusive, owner Transaction), the person's Account row,
--                              the person's Preference row (both UPDLOCK, HOLDLOCK), then: the person not in reach (fn_TalentReach: not listed, out of reach,
--                              blocking the unit) -1; the job not of the unit, deleted or not Open -4; the job not visible to the person now (fn_VisibleJob: an
--                              invitation never widens who can see a job, owner question Q7-1) -5; the person applied (an Application, or an "I applied" mark
--                              in ExternalApply) -6; already invited to the job, whatever the status, -7; the poster sent @PerPosterMax, or the unit
--                              @PerUnitMax, in @RateWindowHours -9; the unit sent the person @PerPersonUnitMax in @PersonUnitWindowDays -11; the person received
--                              @PerPersonMax from all units in @PersonWindowDays -12. Then the Invitation (UnitName copied) and the person's kind-10 notice
--                              (JobId, Count 1). Returns the new id. A 2601 / 2627 on UX_Invitation_JobId_SeekerAccountId answers -7 (the backstop).
--     2 (DefaultNumber.Two)    update (seeker): Not Interested on invitation @Id, with @BlockEmployer: under the person's Account row lock, then the Invitation row
--                              (UPDLOCK, HOLDLOCK): not the person's -1; not Pending, or applied, -8; Status 2, AnsweredAt; the invitation's kind-10 notices
--                              marked read; with @BlockEmployer = 1 an InvitationBlock row of the unit (kept when one exists). Result 1.
--     3 (DefaultNumber.Three)  delete (poster, soft): withdraw invitation @Id of the unit: under the Invitation row lock: not of the unit -1; not Pending, or
--                              applied, -8; Status 3, WithdrawnAt, WithdrawnBy; the person's UNREAD kind-10 notice of the job deleted (a read one stays). Result 1.
--     4 (DefaultNumber.Four)   get (poster): the invite form for @SeekerId: Result (-1 when not in reach, the same answer as the profile), then the person's name
--                              (SeekerName), one page of the unit's Open jobs by title (@Search contained, wildcards escaped), title A to Z then id: JobId,
--                              Title, HiringName, ClosingDate, CanInvite, Reason (0 can invite, 1 already invited, 2 already applied, 3 cannot see this job; the
--                              visible set is read for the page's job ids only), then the total.
--     5 (DefaultNumber.Five)   list (poster): Sent Invitations of the unit (every Poster of the unit shares them, D5-1): @JobId (optional), @Status (the shown
--                              status 1 Pending, 2 Applied, 3 Not Interested, 4 Withdrawn, 5 Closed; none = all), @Search (the person's name, contained), @SortBy
--                              '1' newest (default), '2' oldest, '3' name; tie-breaker id descending ('2': ascending). Result, the page (Id, JobId, JobTitle,
--                              SeekerId, SeekerName, SentAt, SentByName, Status, AnsweredAt, CanWithdraw), the total.
--     6 (DefaultNumber.Six)    My Invitations (seeker): @PendingOnly (1 = shown Pending only), newest first; Withdrawn invitations are never listed. Marks the
--                              person's kind-10 notices read first. Result, the page (Id, JobId, JobTitle, HiringName, EmployerKind, EmployerId, EmployerName,
--                              Message, SentAt, Status 1 Pending, 2 Applied, 3 Not Interested, 5 Closed, CanViewJob (fn_VisibleJob for the page's job ids),
--                              CanAnswer (Pending, not applied, the job Open)), the total.
--     7 (DefaultNumber.Seven)  Blocked Employers (seeker): Result, the page (EmployerKind, EmployerId, EmployerName, BlockedAt), newest first, the total.
--     8 (DefaultNumber.Eight)  unblock (seeker): @EmployerKind, @EmployerId: no block row -1, else the row deleted, 1.
--   Any other @ActionId: THROW 50001.
-- Shown status (D7-6): Withdrawn (stored 3) first, then Applied (an Application of the job and person, or ExternalApply.AppliedAt), then Not Interested (stored
-- 2), then Pending while the job is Open, else Closed. Open = Status 2, not deleted, PublishAt reached, ClosingDate today or later (the fn_VisibleJob clock).
-- A refusal inside a transaction COMMITs its own empty transaction (the JP4 rule, safe under INSERT ... EXEC).
-- Result codes (TalentStatus): -1 not found (profile or invitation), -2 not a current Poster / Job Seeker, -3 a value breaks a rule, -4 job not found, -5 the
-- person cannot see the job, -6 already applied, -7 already invited, -8 can no longer be changed, -9 invitation rate, -11 3 per person per unit, -12 the person
-- received too many, 1 done (an insert returns the new id).
-- Plans (100,000 rows, rolled back, D7-15): db-plan-752-invitation.sql; the figures are in TEST.md (Q5 to Q8).
-- Depends on: 750, 751 (none of its objects), 691, 704, 708, 718, 734. Check: db-test-752-invitation.sql and the two-session files db-test-752-race-*.sql.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Invitation_Manage
    @ActionId             int,
    @AccountId            int,
    @Id                   int           = NULL,
    @SeekerId             int           = NULL,
    @JobId                int           = NULL,
    @Message              nvarchar(max) = NULL,
    @BlockEmployer        bit           = NULL,
    @EmployerKind         tinyint       = NULL,
    @EmployerId           int           = NULL,
    @Status               tinyint       = NULL,
    @PendingOnly          bit           = NULL,
    @Search               nvarchar(100) = NULL,
    @SortBy               varchar(50)   = NULL,
    @PageNumber           int           = 1,
    @PageSize             int           = 20,
    @MessageMaxLength     int           = 500,      -- InvitationLimits.MessageMaxLength
    @PerPosterMax         int           = 30,       -- InvitationLimits.PerPosterMax
    @PerUnitMax           int           = 100,      -- InvitationLimits.PerUnitMax
    @RateWindowHours      int           = 24,       -- InvitationLimits.RateWindowHours
    @PerPersonUnitMax     int           = 3,        -- InvitationLimits.PerPersonUnitMax
    @PersonUnitWindowDays int           = 30,       -- InvitationLimits.PersonUnitWindowDays
    @PerPersonMax         int           = 10,       -- InvitationLimits.PerPersonMax
    @PersonWindowDays     int           = 7         -- InvitationLimits.PersonWindowDays
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @UnitName nvarchar(250), @SeekerAccount int, @Reach tinyint, @Locked int, @FoundJob int, @Found int, @Refusal int,
            @NewId int, @Lock int, @Resource nvarchar(255), @OldStatus tinyint, @Seeker int, @InvJob int, @InvKind tinyint, @InvUnit int, @InvUnitName nvarchar(250),
            @Applied bit, @Like nvarchar(320),
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Ctrl nvarchar(20) = N'%[' + NCHAR(0) + N'-' + NCHAR(8) + NCHAR(11) + NCHAR(12) + NCHAR(14) + N'-' + NCHAR(31) + N']%',        -- control characters but tab, LF, CR
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = CAST(DATEADD(HOUR, -12, @Now) AS date);        -- the earliest calendar date anywhere, the "today" of fn_VisibleJob
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
    DECLARE @Match TABLE (Id int NOT NULL PRIMARY KEY, SentAt datetime2 NOT NULL, Name nvarchar(250) NULL, Shown tinyint NOT NULL);
    DECLARE @Visible TABLE (JobId int NOT NULL PRIMARY KEY);

    IF @ActionId IN (1, 3, 4, 5)
    BEGIN
        SELECT @UnitKind = u.UnitKind, @UnitId = u.UnitId, @UnitName = ISNULL(u.UnitName, N'') FROM JobPortal.fn_PosterUnit(@AccountId) AS u;
        IF @UnitKind IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END
    END
    ELSE IF @ActionId IN (2, 6, 7, 8)
    BEGIN
        SELECT @SeekerAccount = s.AccountId FROM JobPortal.fn_SeekerAccount(@AccountId) AS s;
        IF @SeekerAccount IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- invite
    BEGIN
        SET @Message = NULLIF(TRIM(@Ws FROM @Message), N'');
        IF LEN(@Message) > @MessageMaxLength OR @Message COLLATE Latin1_General_BIN2 LIKE @Ctrl
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            -- D7-13: the unit's lock, then the person's Account row, then the person's Preference row (the same order in every call)
            SET @Resource = CONCAT(N'JobPortal.Invite.', @UnitKind, N'.', @UnitId);
            EXEC @Lock = sp_getapplock @Resource = @Resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
            IF @Lock < 0
                THROW 50002, N'JobPortal.usp_Invitation_Manage: the invitation lock of the unit was not granted.', 1;
            SELECT @Locked = ac.Id FROM JobPortal.Account AS ac WITH (UPDLOCK, HOLDLOCK) WHERE ac.Id = @SeekerId;
            SELECT @Locked = pr.AccountId FROM JobPortal.Preference AS pr WITH (UPDLOCK, HOLDLOCK) WHERE pr.AccountId = @SeekerId;

            SELECT @Reach = r.Reach FROM JobPortal.fn_TalentReach(@AccountId, NULL, NULL) AS r WHERE r.AccountId = @SeekerId;
            SELECT @FoundJob = j.Id FROM JobPortal.Job AS j
            WHERE j.Id = @JobId AND j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0 AND j.Status = 2 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today;

            SET @Refusal =
                CASE WHEN @Reach IS NULL THEN -1
                     WHEN @FoundJob IS NULL THEN -4
                     WHEN NOT EXISTS (SELECT 1 FROM JobPortal.fn_VisibleJob(@SeekerId) AS v WHERE v.JobId = @FoundJob) THEN -5
                     WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = @FoundJob AND a.AccountId = @SeekerId)
                       OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS x WHERE x.AccountId = @SeekerId AND x.JobId = @FoundJob AND x.AppliedAt IS NOT NULL) THEN -6
                     WHEN EXISTS (SELECT 1 FROM JobPortal.Invitation AS i WHERE i.JobId = @FoundJob AND i.SeekerAccountId = @SeekerId) THEN -7
                     WHEN (SELECT COUNT(1) FROM JobPortal.Invitation AS i WHERE i.InvitedBy = @AccountId AND i.SentAt > DATEADD(HOUR, -@RateWindowHours, @Now)) >= @PerPosterMax THEN -9
                     WHEN (SELECT COUNT(1) FROM JobPortal.Invitation AS i
                           WHERE i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND i.SentAt > DATEADD(HOUR, -@RateWindowHours, @Now)) >= @PerUnitMax THEN -9
                     WHEN (SELECT COUNT(1) FROM JobPortal.Invitation AS i
                           WHERE i.SeekerAccountId = @SeekerId AND i.SentAt > DATEADD(DAY, -@PersonUnitWindowDays, @Now) AND i.UnitKind = @UnitKind AND i.UnitId = @UnitId) >= @PerPersonUnitMax THEN -11
                     WHEN (SELECT COUNT(1) FROM JobPortal.Invitation AS i
                           WHERE i.SeekerAccountId = @SeekerId AND i.SentAt > DATEADD(DAY, -@PersonWindowDays, @Now)) >= @PerPersonMax THEN -12
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            INSERT INTO JobPortal.Invitation (JobId, SeekerAccountId, UnitKind, UnitId, UnitName, InvitedBy, Message, Status, SentAt)
            VALUES (@FoundJob, @SeekerId, @UnitKind, @UnitId, @UnitName, @AccountId, @Message, 1, @Now);
            SET @NewId = SCOPE_IDENTITY();
            INSERT INTO JobPortal.Notice (AccountId, Kind, JobId, [Count], CreatedAt) VALUES (@SeekerId, 10, @FoundJob, 1, @Now);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -7 AS Result;        -- the unique index is the backstop of the duplicate check
                RETURN;
            END;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- Not Interested, optionally with a block of the unit
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            -- D7-13: the person's Account row first (an invite of the same person waits), then the Invitation row
            SELECT @Locked = ac.Id FROM JobPortal.Account AS ac WITH (UPDLOCK, HOLDLOCK) WHERE ac.Id = @SeekerAccount;
            SELECT @Found = i.Id, @OldStatus = i.Status, @InvJob = i.JobId, @InvKind = i.UnitKind, @InvUnit = i.UnitId, @InvUnitName = i.UnitName
            FROM JobPortal.Invitation AS i WITH (UPDLOCK, HOLDLOCK)
            WHERE i.Id = @Id AND i.SeekerAccountId = @SeekerAccount;
            SET @Applied = CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = @InvJob AND a.AccountId = @SeekerAccount)
                                  OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS x WHERE x.AccountId = @SeekerAccount AND x.JobId = @InvJob AND x.AppliedAt IS NOT NULL)
                                THEN 1 ELSE 0 END;

            SET @Refusal = CASE WHEN @Found IS NULL OR @OldStatus = 3 THEN -1 WHEN @OldStatus <> 1 OR @Applied = 1 THEN -8 END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            UPDATE JobPortal.Invitation SET Status = 2, AnsweredAt = @Now WHERE Id = @Found;
            UPDATE JobPortal.Notice SET ReadAt = @Now WHERE AccountId = @SeekerAccount AND Kind = 10 AND JobId = @InvJob AND ReadAt IS NULL;
            IF @BlockEmployer = 1
               AND NOT EXISTS (SELECT 1 FROM JobPortal.InvitationBlock AS b WITH (UPDLOCK, HOLDLOCK) WHERE b.SeekerAccountId = @SeekerAccount AND b.UnitKind = @InvKind AND b.UnitId = @InvUnit)
                INSERT INTO JobPortal.InvitationBlock (SeekerAccountId, UnitKind, UnitId, UnitName, BlockedAt) VALUES (@SeekerAccount, @InvKind, @InvUnit, @InvUnitName, @Now);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- withdraw (soft delete), Pending only
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Found = i.Id, @OldStatus = i.Status, @InvJob = i.JobId, @Seeker = i.SeekerAccountId
            FROM JobPortal.Invitation AS i WITH (UPDLOCK, HOLDLOCK)
            WHERE i.Id = @Id AND i.UnitKind = @UnitKind AND i.UnitId = @UnitId;
            SET @Applied = CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = @InvJob AND a.AccountId = @Seeker)
                                  OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS x WHERE x.AccountId = @Seeker AND x.JobId = @InvJob AND x.AppliedAt IS NOT NULL)
                                THEN 1 ELSE 0 END;

            SET @Refusal = CASE WHEN @Found IS NULL THEN -1 WHEN @OldStatus <> 1 OR @Applied = 1 THEN -8 END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            UPDATE JobPortal.Invitation SET Status = 3, WithdrawnAt = @Now, WithdrawnBy = @AccountId WHERE Id = @Found;
            DELETE FROM JobPortal.Notice WHERE AccountId = @Seeker AND Kind = 10 AND JobId = @InvJob AND ReadAt IS NULL;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 4        -- the invite form: Result, the person's name, one page of the unit's Open jobs, the total
    BEGIN
        SELECT @Reach = r.Reach FROM JobPortal.fn_TalentReach(@AccountId, NULL, NULL) AS r WHERE r.AccountId = @SeekerId;
        IF @Reach IS NULL
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        SELECT 1 AS Result;
        SELECT CAST(CONCAT_WS(N' ', a.FirstName, a.LastName) AS nvarchar(250)) AS SeekerName FROM JobPortal.Account AS a WHERE a.Id = @SeekerId;

        SET @Search = NULLIF(TRIM(@Ws FROM @Search), N'');
        SET @Like = CASE WHEN @Search IS NOT NULL THEN UPPER(N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%') END;

        INSERT INTO @Page (Id)
        SELECT j.Id FROM JobPortal.Job AS j
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0 AND j.Status = 2 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today
          AND (@Like IS NULL OR UPPER(j.Title) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
        ORDER BY j.Title, j.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        -- the visible set of the person, for the page's jobs only
        INSERT INTO @Visible (JobId) SELECT v.JobId FROM JobPortal.fn_VisibleJob(@SeekerId) AS v WHERE v.JobId IN (SELECT p.Id FROM @Page AS p);

        SELECT x.JobId, x.Title, x.HiringName, x.ClosingDate, CAST(CASE WHEN x.Reason = 0 THEN 1 ELSE 0 END AS bit) AS CanInvite, x.Reason
        FROM (SELECT p.RowNo, j.Id AS JobId, j.Title, j.HiringName, j.ClosingDate,
                     CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Invitation AS i WHERE i.JobId = j.Id AND i.SeekerAccountId = @SeekerId) THEN 1
                          WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = j.Id AND a.AccountId = @SeekerId)
                            OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS e WHERE e.AccountId = @SeekerId AND e.JobId = j.Id AND e.AppliedAt IS NOT NULL) THEN 2
                          WHEN NOT EXISTS (SELECT 1 FROM @Visible AS v WHERE v.JobId = j.Id) THEN 3
                          ELSE 0 END AS Reason
              FROM @Page AS p JOIN JobPortal.Job AS j ON j.Id = p.Id) AS x
        ORDER BY x.RowNo;

        SELECT COUNT(1) AS TotalCount FROM JobPortal.Job AS j
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0 AND j.Status = 2 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today
          AND (@Like IS NULL OR UPPER(j.Title) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2);
    END
    ELSE IF @ActionId = 5        -- Sent Invitations: Result, the page, the total
    BEGIN
        SELECT 1 AS Result;
        SET @Search = NULLIF(TRIM(@Ws FROM @Search), N'');
        SET @Like = CASE WHEN @Search IS NOT NULL THEN UPPER(N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%') END;

        IF @Like IS NULL AND @Status IS NULL AND ISNULL(@SortBy, '1') <> '3'
        BEGIN
            -- IX_Invitation_Unit_SentAt read in order: no shown status is computed beyond the page
            IF @SortBy = '2'
                INSERT INTO @Page (Id)
                SELECT i.Id FROM JobPortal.Invitation AS i
                WHERE i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND (@JobId IS NULL OR i.JobId = @JobId)
                ORDER BY i.SentAt, i.Id
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
            ELSE
                INSERT INTO @Page (Id)
                SELECT i.Id FROM JobPortal.Invitation AS i
                WHERE i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND (@JobId IS NULL OR i.JobId = @JobId)
                ORDER BY i.SentAt DESC, i.Id DESC
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        END
        ELSE
        BEGIN
            -- the unit's set with the name and the shown status, filtered, then one page
            INSERT INTO @Match (Id, SentAt, Name, Shown)
            SELECT x.Id, x.SentAt, x.Name, x.Shown
            FROM (SELECT i.Id, i.SentAt, CAST(CONCAT_WS(N' ', a.FirstName, a.LastName) AS nvarchar(250)) AS Name,
                         CAST(CASE WHEN i.Status = 3 THEN 4
                                   WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS ap WHERE ap.JobId = i.JobId AND ap.AccountId = i.SeekerAccountId)
                                     OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS e WHERE e.AccountId = i.SeekerAccountId AND e.JobId = i.JobId AND e.AppliedAt IS NOT NULL) THEN 2
                                   WHEN i.Status = 2 THEN 3
                                   WHEN j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today THEN 1
                                   ELSE 5 END AS tinyint) AS Shown
                  FROM JobPortal.Invitation AS i
                  JOIN JobPortal.Account AS a ON a.Id = i.SeekerAccountId
                  JOIN JobPortal.Job AS j ON j.Id = i.JobId
                  WHERE i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND (@JobId IS NULL OR i.JobId = @JobId)) AS x
            WHERE (@Status IS NULL OR x.Shown = @Status)
              AND (@Like IS NULL OR UPPER(x.Name) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2);

            INSERT INTO @Page (Id)
            SELECT m.Id FROM @Match AS m
            ORDER BY CASE WHEN @SortBy = '3' THEN m.Name END,
                     CASE WHEN @SortBy = '2' THEN m.SentAt END, CASE WHEN @SortBy = '2' THEN m.Id END,
                     m.SentAt DESC, m.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        END

        SELECT i.Id, i.JobId, j.Title AS JobTitle, i.SeekerAccountId AS SeekerId, CAST(CONCAT_WS(N' ', a.FirstName, a.LastName) AS nvarchar(250)) AS SeekerName,
               i.SentAt, CAST(CONCAT_WS(N' ', b.FirstName, b.LastName) AS nvarchar(250)) AS SentByName, CAST(s.Shown AS int) AS Status, i.AnsweredAt,
               CAST(CASE WHEN s.Shown IN (1, 5) THEN 1 ELSE 0 END AS bit) AS CanWithdraw
        FROM @Page AS p
        JOIN JobPortal.Invitation AS i ON i.Id = p.Id
        JOIN JobPortal.Job AS j ON j.Id = i.JobId
        JOIN JobPortal.Account AS a ON a.Id = i.SeekerAccountId
        JOIN JobPortal.Account AS b ON b.Id = i.InvitedBy
        CROSS APPLY (SELECT CASE WHEN i.Status = 3 THEN 4
                                 WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS ap WHERE ap.JobId = i.JobId AND ap.AccountId = i.SeekerAccountId)
                                   OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS e WHERE e.AccountId = i.SeekerAccountId AND e.JobId = i.JobId AND e.AppliedAt IS NOT NULL) THEN 2
                                 WHEN i.Status = 2 THEN 3
                                 WHEN j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today THEN 1
                                 ELSE 5 END AS Shown) AS s
        ORDER BY p.RowNo;

        IF @Like IS NULL AND @Status IS NULL AND ISNULL(@SortBy, '1') <> '3'
            SELECT COUNT(1) AS TotalCount FROM JobPortal.Invitation AS i WHERE i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND (@JobId IS NULL OR i.JobId = @JobId);
        ELSE
            SELECT COUNT(1) AS TotalCount FROM @Match;
    END
    ELSE IF @ActionId = 6        -- My Invitations: marks the kind-10 notices read, then Result, the page, the total
    BEGIN
        UPDATE JobPortal.Notice SET ReadAt = @Now WHERE AccountId = @SeekerAccount AND Kind = 10 AND ReadAt IS NULL;
        SELECT 1 AS Result;

        INSERT INTO @Match (Id, SentAt, Name, Shown)
        SELECT x.Id, x.SentAt, NULL, x.Shown
        FROM (SELECT i.Id, i.SentAt,
                     CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS ap WHERE ap.JobId = i.JobId AND ap.AccountId = i.SeekerAccountId)
                                 OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS e WHERE e.AccountId = i.SeekerAccountId AND e.JobId = i.JobId AND e.AppliedAt IS NOT NULL) THEN 2
                               WHEN i.Status = 2 THEN 3
                               WHEN j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today THEN 1
                               ELSE 5 END AS tinyint) AS Shown
              FROM JobPortal.Invitation AS i
              JOIN JobPortal.Job AS j ON j.Id = i.JobId
              WHERE i.SeekerAccountId = @SeekerAccount AND i.Status <> 3) AS x
        WHERE ISNULL(@PendingOnly, 1) = 0 OR x.Shown = 1;

        INSERT INTO @Page (Id)
        SELECT m.Id FROM @Match AS m ORDER BY m.SentAt DESC, m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        INSERT INTO @Visible (JobId)
        SELECT v.JobId FROM JobPortal.fn_VisibleJob(@SeekerAccount) AS v WHERE v.JobId IN (SELECT i.JobId FROM @Page AS p JOIN JobPortal.Invitation AS i ON i.Id = p.Id);

        SELECT i.Id, i.JobId, j.Title AS JobTitle, j.HiringName, CAST(i.UnitKind AS int) AS EmployerKind, i.UnitId AS EmployerId, i.UnitName AS EmployerName,
               i.Message, i.SentAt, CAST(m.Shown AS int) AS Status,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM @Visible AS v WHERE v.JobId = i.JobId) THEN 1 ELSE 0 END AS bit) AS CanViewJob,
               CAST(CASE WHEN m.Shown = 1 THEN 1 ELSE 0 END AS bit) AS CanAnswer
        FROM @Page AS p
        JOIN @Match AS m ON m.Id = p.Id
        JOIN JobPortal.Invitation AS i ON i.Id = p.Id
        JOIN JobPortal.Job AS j ON j.Id = i.JobId
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Match;
    END
    ELSE IF @ActionId = 7        -- Blocked Employers: Result, the page, the total
    BEGIN
        SELECT 1 AS Result;
        SELECT CAST(b.UnitKind AS int) AS EmployerKind, b.UnitId AS EmployerId, b.UnitName AS EmployerName, b.BlockedAt
        FROM JobPortal.InvitationBlock AS b
        WHERE b.SeekerAccountId = @SeekerAccount
        ORDER BY b.BlockedAt DESC, b.UnitKind DESC, b.UnitId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        SELECT COUNT(1) AS TotalCount FROM JobPortal.InvitationBlock AS b WHERE b.SeekerAccountId = @SeekerAccount;
    END
    ELSE IF @ActionId = 8        -- unblock
    BEGIN
        DELETE FROM JobPortal.InvitationBlock WHERE SeekerAccountId = @SeekerAccount AND UnitKind = @EmployerKind AND UnitId = @EmployerId;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN -1 ELSE 1 END AS Result;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Invitation_Manage: unknown @ActionId.', 1;
END
GO
