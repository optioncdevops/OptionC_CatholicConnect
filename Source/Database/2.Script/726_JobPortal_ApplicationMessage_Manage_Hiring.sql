-- 726_JobPortal_ApplicationMessage_Manage_Hiring.sql
-- Job Portal, phase JP5 hiring (2026-12-07, .claude/phases/JobPortal/phase-5-hiring/PHASE.md D5-8, D5-16; the JP5 review): fixes of the review. 720 is applied and
-- not edited.
--
--   JobPortal.usp_ApplicationMessage_Manage is re-created from the text of 720 with these changes; parameters, ActionIds 1 and 2, result codes and the limits are
--   otherwise unchanged (the header of 720 describes them):
--     1 (DefaultNumber.One)  the sender's JobPortal.Account row is locked first (UPDLOCK, HOLDLOCK on PK_Account, the 710 saved-job pattern), then the
--                            Application row as before: two sends of one account on two applications at once can no longer both pass the per-account count
--                            (@PerAccountMax in @WindowMinutes). Lock order everywhere in this procedure: account, then application.
--     2 (DefaultNumber.Two)  the page answers IsNew: an incoming message (sent by the other side) that was unread when the reader opened the thread, read from
--                            the OUTPUT of the read-mark update (so it is the state before the mark); always 0 for the reader's own side. IsRead keeps its
--                            meaning: the other side opened the thread (ReadAt set).
-- Indexes relied on: PK_Account (the lock), as 720 for the rest.
-- Depends on: 718, 720. Check: Source/Tests/Database/JobPortal/phase-5-hiring/db-test-720-message.sql (cases M1 to M12; M12 IsNew) and
-- the two-session tests db-test-720-race-session-a/-b.sql (R6, the per-account limit; setup and clean-up db-test-race-setup.sql / db-test-race-cleanup.sql). Plan
-- check: db-plan-719-applicants.sql (thread and send; rolled back). Safe to run more than once. Run with sqlcmd -C -I -b.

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
            @Refusal int, @NewId int, @Locked int,
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Ctrl nvarchar(20) = N'%[' + NCHAR(0) + N'-' + NCHAR(8) + NCHAR(11) + NCHAR(12) + NCHAR(14) + N'-' + NCHAR(31) + N']%';
    DECLARE @Recipient TABLE (AccountId int NOT NULL PRIMARY KEY);
    DECLARE @NewIds TABLE (Id int NOT NULL PRIMARY KEY);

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
            -- (726) one send of an account at a time, so the per-account count below cannot be passed by two sends at once; the account row first, then the
            -- application row (the same order in every call)
            SELECT @Locked = ac.Id FROM JobPortal.Account AS ac WITH (UPDLOCK, HOLDLOCK) WHERE ac.Id = @AccountId;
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
            -- (726) the messages this open marks read are the reader's new ones (unread before the mark)
            UPDATE JobPortal.ApplicationMessage SET ReadAt = @Now
            OUTPUT inserted.Id INTO @NewIds (Id)
            WHERE ApplicationId = @Found AND SenderSide <> @Side AND ReadAt IS NULL;
            UPDATE JobPortal.Notice SET ReadAt = @Now WHERE AccountId = @AccountId AND Kind = 4 AND ApplicationId = @Found AND ReadAt IS NULL;
        END

        SELECT m.Id, CAST(m.SenderSide AS int) AS Side,
               CASE WHEN m.SenderSide = 1 AND @Side = 2 THEN j.HiringName
                    WHEN m.SenderSide = 2 AND @Side = 1 THEN a.ApplicantName
                    ELSE CONCAT_WS(N' ', s.FirstName, s.LastName) END AS SenderName,
               m.Body, m.SentAt, CAST(CASE WHEN m.ReadAt IS NULL THEN 0 ELSE 1 END AS bit) AS IsRead,
               CAST(CASE WHEN nw.Id IS NULL THEN 0 ELSE 1 END AS bit) AS IsNew
        FROM JobPortal.ApplicationMessage AS m
        LEFT JOIN @NewIds AS nw ON nw.Id = m.Id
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
