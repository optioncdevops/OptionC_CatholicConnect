-- 774_JobPortal_Invitation_Groups.sql
-- Job Portal, phase JP8 groups (2026-12-07, .claude/phases/JobPortal/phase-8-groups/PHASE.md D8-11, D8-13 W2; safety gap: no membership inference). 752, 760
-- and 763 are applied and not edited.
--
-- Why: with groups, the invite form's Reason (0 can invite / 3 cannot see this job) and the invite's -5 would tell a poster whether a person belongs to a group
-- (a job limited to "Members of congregation X" would turn the invite form into a membership test of anyone in reach, also of someone who hid the badge).
--   JobPortal.usp_Invitation_Manage  re-created from 763 (the latest text; the note's format-character rule kept); parameters, ActionIds 1 to 8 and result sets
--                               unchanged. A job with any JobAudienceGroup row cannot be offered in Invite To Apply, decided from the job alone, before and without
--                               the person's visibility:
--     1 (invite)     answers -15 (GroupLimitedJob; the design's -14 is already TooManyUnitProfiles of 762) after -1 (person) and -4 (job), before -5
--                    (cannot see), -6, -7 and the limits. The job's group rows are read WITH (HOLDLOCK) inside the invite transaction, after the person's Account and Preference rows and before Invitation (the D7-13 order), so
--                    a save of the job's groups (771, which writes the group rows first under the Job row lock) and an invite are serialised: either the
--                    invite sees the groups (-15) or its invitation is written before the groups (W2).
--     4 (invite form) Reason 4 "shown only to chosen groups" (CanInvite 0) for every person and every group-limited job, before reasons 1 to 3.
--     6 (My Invitations) unchanged: canViewJob comes from fn_VisibleJob (772), the seeker's own view, no inference for a poster.
-- Result codes (TalentStatus): as before plus -15 a job shown only to chosen groups. Copy 3 / 4 of the visibility rule list of 772. Never re-run 752, 760 or
-- 763 after this script.
-- Indexes: PK_JobAudienceGroup (the job's group rows, one seek), and those of 763. Check: db-test-774-invitation-groups.sql (G-I1 to G-I3), the JP7
-- db-test-752-invitation.sql again, the W2 session pair. Depends on: 763, 770. Safe to run more than once. Run with sqlcmd -C -I -b.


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
            @Applied bit, @Like nvarchar(320), @Listed bit, @GroupLimited bit,
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Ctrl nvarchar(20) = N'%[' + NCHAR(0) + N'-' + NCHAR(8) + NCHAR(11) + NCHAR(12) + NCHAR(14) + N'-' + NCHAR(31) + N']%',        -- control characters but tab, LF, CR
            -- (763) the format characters (Unicode category Cf) of the BMP but the zero width joiner U+200D: soft hyphen, Arabic number signs, the Mongolian
            -- vowel separator, zero width space and non-joiner, direction marks, embeddings and overrides, word joiner and invisible operators, isolates,
            -- deprecated format characters, the byte order mark, interlinear annotation; the same set as char.GetUnicodeCategory = Format in .NET
            @Fmt nvarchar(60) = N'%[' + NCHAR(0x00AD) + NCHAR(0x0600) + N'-' + NCHAR(0x0605) + NCHAR(0x061C) + NCHAR(0x06DD) + NCHAR(0x070F)
                                + NCHAR(0x0890) + N'-' + NCHAR(0x0891) + NCHAR(0x08E2) + NCHAR(0x180E) + NCHAR(0x200B) + N'-' + NCHAR(0x200C)
                                + NCHAR(0x200E) + N'-' + NCHAR(0x200F) + NCHAR(0x202A) + N'-' + NCHAR(0x202E) + NCHAR(0x2060) + N'-' + NCHAR(0x2064)
                                + NCHAR(0x2066) + N'-' + NCHAR(0x206F) + NCHAR(0xFEFF) + NCHAR(0xFFF9) + N'-' + NCHAR(0xFFFB) + N']%',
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
        IF LEN(@Message) > @MessageMaxLength OR @Message COLLATE Latin1_General_BIN2 LIKE @Ctrl OR @Message COLLATE Latin1_General_BIN2 LIKE @Fmt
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
            -- (774, D8-11) the job is limited to groups: decided from the job alone; the rows are read under HOLDLOCK so a save of the groups waits for this
            -- invite, or this invite waits for that save (W2)
            SET @GroupLimited = CASE WHEN EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WITH (HOLDLOCK) WHERE g.JobId = @FoundJob) THEN 1 ELSE 0 END;

            SET @Refusal =
                CASE WHEN @Reach IS NULL THEN -1
                     WHEN @FoundJob IS NULL THEN -4
                     WHEN @GroupLimited = 1 THEN -15        -- (774) before the visibility of the person: no membership inference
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
                     CASE WHEN EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = j.Id) THEN 4        -- (774) the same answer for every person
                          WHEN EXISTS (SELECT 1 FROM JobPortal.Invitation AS i WHERE i.JobId = j.Id AND i.SeekerAccountId = @SeekerId) THEN 1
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
                                   WHEN live.AccountId IS NULL THEN 5        -- (760) the person is no longer listed (a minor now, source removed, Open to Work off)
                                   WHEN j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt <= @Now AND j.ClosingDate >= @Today THEN 1
                                   ELSE 5 END AS tinyint) AS Shown
                  FROM JobPortal.Invitation AS i
                  JOIN JobPortal.Account AS a ON a.Id = i.SeekerAccountId
                  JOIN JobPortal.Job AS j ON j.Id = i.JobId
                  LEFT JOIN JobPortal.fn_TalentAccount() AS live ON live.AccountId = i.SeekerAccountId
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
                                 WHEN NOT EXISTS (SELECT 1 FROM JobPortal.fn_TalentAccount() AS live WHERE live.AccountId = i.SeekerAccountId) THEN 5        -- (760)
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
        -- (760) a person who is no longer listed (a minor now, source removed, Open to Work off) sees every Pending invitation as Closed, with no answer
        SET @Listed = CASE WHEN EXISTS (SELECT 1 FROM JobPortal.fn_TalentAccount() AS live WHERE live.AccountId = @SeekerAccount) THEN 1 ELSE 0 END;

        INSERT INTO @Match (Id, SentAt, Name, Shown)
        SELECT x.Id, x.SentAt, NULL, x.Shown
        FROM (SELECT i.Id, i.SentAt,
                     CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS ap WHERE ap.JobId = i.JobId AND ap.AccountId = i.SeekerAccountId)
                                 OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS e WHERE e.AccountId = i.SeekerAccountId AND e.JobId = i.JobId AND e.AppliedAt IS NOT NULL) THEN 2
                               WHEN i.Status = 2 THEN 3
                               WHEN @Listed = 0 THEN 5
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
