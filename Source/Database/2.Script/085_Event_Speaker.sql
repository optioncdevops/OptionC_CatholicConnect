-- Event phase 3 (Content), part 1: the speakers of an event. Table Event.Speaker and procedure Event.usp_Speaker_Manage. Replaces the legacy procedures
-- [EMS].[SpeakersDetails] (ActionIds 1 list, 2 save, 3 delete, 5 get by id) and [EMS].[GetExistingSpeakers], whose bodies are not available (no .sql exists in the
-- legacy repository): the rules below are re-specified from the callers (EMS_SpeakersController, speakers.js) and recorded as decisions P3-1 to P3-15 of
-- .claude/phases/Event/phase-3-content/PHASE.md.
-- A speaker belongs to one event of the parish. Two kinds (decision P3-2): a "new" speaker typed on the form, or an "existing user" (UserId, a dbo.UserDetails row of
-- the same parish, active and not deleted) whose first name, last name and e-mail are copied at each save. One logo file per speaker (server-chosen name).
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (a Result column with a FileName column; the service maps each to a message and a status): > 0 the new id, 1 done, 0 the event or the speaker is not
-- found in the parish, -1 a live speaker of the event already has this e-mail or this user, -3 the user is not an active user of the parish, -6 the event is Completed
-- (Event.fn_EventIsCompleted), -9 the Speakers module of the event is switched off (Event.EventSetting.SpeakersEnabled = 0).
-- Every write (ActionIds 1, 2, 3, 7) first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6), module on (-9).
-- Event.usp_Speaker_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)               Result = the new id, or 0 / -1 / -3 / -6 / -9
--   2 = update (Two)                             Result 1, or 0 / -1 / -3 / -6 / -9 (0 also for a speaker that is not of the event or is deleted)
--   3 = delete (Three)                           soft delete (IsDeleted = 1; the logo file stays, decision P3-8); Result 1, or 0 / -6 / -9
--   4 = get by id (Four)                         one speaker row; no row when it is not of the event, the event is not of the parish, or it is deleted
--   5 = list (Five)                              three result sets: the event header (EventName, IsCompleted, IsModuleEnabled; no row when the event is not of the
--                                                parish), one page (prefix search on the first or last name; sort name / email, ascending or descending), the total count
--   6 = existing users (Six)                     one page of the active users of the parish (Id, Name, Email, IsSpeaker for @EventId; prefix search on the first or
--                                                last name), then the total count
--   7 = set logo (Seven)                         @FileName (NULL removes it); Result 1 with FileName = the previous file (the service removes it), or 0 / -6 / -9
--   8 = get logo file name (Eight)               one row: Result 1 with FileName, or Result 0
-- Indexes: IX_Speaker_EventId_LastName_FirstName (EventId, LastName, FirstName, Id) and UX_Speaker_EventId_Email (EventId, Email), both WHERE IsDeleted = 0 and
-- covering the list columns (the name and e-mail sorts read one index in its order, no key lookup); UX_Speaker_EventId_UserId (a user once per event);
-- IX_Speaker_UserId (the foreign key). The existing-users page uses IX_UserDetails_ParishUsers (ParishId, LastName, FirstName, Id), as Event.usp_Event_Manage 8.
-- Insert and update: SET XACT_ABORT ON, one transaction, UPDLOCK + HOLDLOCK on the duplicate check, the unique-index errors 2601 / 2627 answered -1.
-- Depends on: 082_dbo_Event.sql, 083_Event_Event.sql (Event.EventSetting, Event.fn_EventIsCompleted), dbo.UserDetails. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-13, scratch database CcEventScratch, 100,000 speakers of one event plus 3 of another, inserted inside a transaction that was rolled back;
-- SET STATISTICS IO ON, actual plans): see the figures below and .claude/phases/Event/phase-3-content/TEST.md.
--   ActionId 5, default sort (name ascending), page 1:   6 reads, Index Seek IX_Speaker_EventId_LastName_FirstName ORDERED FORWARD + Top, no Sort, no key lookup
--   name descending, page 1:                              4 reads, the same index ORDERED BACKWARD + Top, no Sort
--   email ascending / descending, page 1:                 38 / 39 reads, Index Seek UX_Speaker_EventId_Email in order (forward / backward) + Top, no Sort, 10 key lookups (the narrow unique index)
--   search "Last0001" (prefix of the last name):          page 16 reads (100 matches); the count reads 2,076: a seek on the event with the two prefixes as a residual (first OR last name), bounded by the event
--   last page (10,000):                                   2,076 reads (the index is read to the offset)
--   total count:                                          552 reads, Stream Aggregate over a seek of the narrowest index UX_Speaker_EventId_Email
--   another event (3 speakers):                           page 4 reads, count 4 reads
--   ActionId 1, duplicate check:                          3 reads, Index Seek UX_Speaker_EventId_Email (EventId, Email)

IF OBJECT_ID(N'Event.Speaker', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Speaker
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        EventId      int           NOT NULL,
        UserId       int           NULL,
        FirstName    nvarchar(100) NOT NULL,
        LastName     nvarchar(100) NOT NULL,
        Email        nvarchar(255) NOT NULL,
        JobTitle     nvarchar(250) NULL,
        Organization nvarchar(100) NULL,
        Profile      nvarchar(500) NULL,
        LogoFileName nvarchar(255) NULL,
        IsDeleted    bit           NOT NULL CONSTRAINT DF_Speaker_IsDeleted DEFAULT (0),
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_Speaker_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int           NULL,
        UpdatedAt    datetime2(3)  NULL,
        CONSTRAINT PK_Speaker PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Speaker_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_Speaker_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Speaker') AND name = N'IX_Speaker_EventId_LastName_FirstName')
    CREATE INDEX IX_Speaker_EventId_LastName_FirstName ON Event.Speaker (EventId, LastName, FirstName, Id) INCLUDE (UserId, Email, JobTitle, Organization, Profile, LogoFileName) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Speaker') AND name = N'UX_Speaker_EventId_Email')
    CREATE UNIQUE INDEX UX_Speaker_EventId_Email ON Event.Speaker (EventId, Email) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Speaker') AND name = N'UX_Speaker_EventId_UserId')
    CREATE UNIQUE INDEX UX_Speaker_EventId_UserId ON Event.Speaker (EventId, UserId) WHERE IsDeleted = 0 AND UserId IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Speaker') AND name = N'IX_Speaker_UserId')
    CREATE INDEX IX_Speaker_UserId ON Event.Speaker (UserId) WHERE UserId IS NOT NULL;
GO

CREATE OR ALTER PROCEDURE Event.usp_Speaker_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @EventId        int           = NULL,
    @Id             int           = NULL,
    @SpeakerUserId  int           = NULL,
    @FirstName      nvarchar(100) = NULL,
    @LastName       nvarchar(100) = NULL,
    @Email          nvarchar(255) = NULL,
    @JobTitle       nvarchar(250) = NULL,
    @Organization   nvarchar(100) = NULL,
    @Profile        nvarchar(500) = NULL,
    @FileName       nvarchar(255) = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Previous nvarchar(255), @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @FirstName = LTRIM(RTRIM(@FirstName));
    SET @LastName = LTRIM(RTRIM(@LastName));
    SET @Email = LTRIM(RTRIM(@Email));
    SET @JobTitle = NULLIF(LTRIM(RTRIM(@JobTitle)), N'');
    SET @Organization = NULLIF(LTRIM(RTRIM(@Organization)), N'');
    SET @Profile = NULLIF(LTRIM(RTRIM(@Profile)), N'');

    -- The write guard of ActionIds 1, 2, 3 and 7: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 7)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND SpeakersEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            IF @SpeakerUserId IS NOT NULL
            BEGIN
                SELECT @FirstName = u.FirstName, @LastName = ISNULL(u.LastName, N''), @Email = u.Email
                FROM dbo.UserDetails AS u
                WHERE u.Id = @SpeakerUserId AND u.ParishId = @ParishId AND u.IsActive = 1 AND u.IsDeleted = 0;

                IF @@ROWCOUNT = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                    RETURN;
                END
            END

            IF EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND IsDeleted = 0 AND Email = @Email)
               OR (@SpeakerUserId IS NOT NULL AND EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND IsDeleted = 0 AND UserId = @SpeakerUserId))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            INSERT INTO Event.Speaker (EventId, UserId, FirstName, LastName, Email, JobTitle, Organization, Profile, CreatedBy)
            VALUES (@EventId, @SpeakerUserId, @FirstName, @LastName, @Email, @JobTitle, @Organization, @Profile, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            IF @SpeakerUserId IS NOT NULL
            BEGIN
                SELECT @FirstName = u.FirstName, @LastName = ISNULL(u.LastName, N''), @Email = u.Email
                FROM dbo.UserDetails AS u
                WHERE u.Id = @SpeakerUserId AND u.ParishId = @ParishId AND u.IsActive = 1 AND u.IsDeleted = 0;

                IF @@ROWCOUNT = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                    RETURN;
                END
            END

            IF EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND IsDeleted = 0 AND Email = @Email AND Id <> @Id)
               OR (@SpeakerUserId IS NOT NULL AND EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND IsDeleted = 0 AND UserId = @SpeakerUserId AND Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            UPDATE Event.Speaker
            SET UserId = @SpeakerUserId, FirstName = @FirstName, LastName = @LastName, Email = @Email, JobTitle = @JobTitle, Organization = @Organization, Profile = @Profile,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            UPDATE Event.Speaker SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization,
               s.Profile, s.LogoFileName
        FROM Event.Speaker AS s
        WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.SpeakersEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        -- One statement per sort and direction, so each reads one index in its order (no sort operator); an unknown sort falls back to the name. The e-mail is unique among
        -- the live speakers of an event (UX_Speaker_EventId_Email), so it is its own tie-breaker and the e-mail sort reads that index in order.
        IF @SortBy = N'email' AND @SortDescending = 1
            SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization, s.Profile, s.LogoFileName
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR s.FirstName LIKE @Search + N'%' OR s.LastName LIKE @Search + N'%')
            ORDER BY s.Email DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'email'
            SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization, s.Profile, s.LogoFileName
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR s.FirstName LIKE @Search + N'%' OR s.LastName LIKE @Search + N'%')
            ORDER BY s.Email ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortDescending = 1
            SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization, s.Profile, s.LogoFileName
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR s.FirstName LIKE @Search + N'%' OR s.LastName LIKE @Search + N'%')
            ORDER BY s.LastName DESC, s.FirstName DESC, s.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization, s.Profile, s.LogoFileName
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR s.FirstName LIKE @Search + N'%' OR s.LastName LIKE @Search + N'%')
            ORDER BY s.LastName ASC, s.FirstName ASC, s.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Speaker AS s
        WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR s.FirstName LIKE @Search + N'%' OR s.LastName LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- existing users: active users of the parish, one page, then the total count
    BEGIN
        IF @SortDescending = 0
            SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, u.Email,
                   CAST(CASE WHEN @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.Speaker AS s WHERE s.EventId = @EventId AND s.UserId = u.Id AND s.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS IsSpeaker
            FROM dbo.UserDetails AS u
            WHERE u.ParishId = @ParishId AND u.IsDeleted = 0 AND u.IsActive = 1
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
            ORDER BY u.LastName ASC, u.FirstName ASC, u.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, u.Email,
                   CAST(CASE WHEN @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.Speaker AS s WHERE s.EventId = @EventId AND s.UserId = u.Id AND s.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS IsSpeaker
            FROM dbo.UserDetails AS u
            WHERE u.ParishId = @ParishId AND u.IsDeleted = 0 AND u.IsActive = 1
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
            ORDER BY u.LastName DESC, u.FirstName DESC, u.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.ParishId = @ParishId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- set the logo (NULL removes it): returns the previous FileName so the service removes that file
    BEGIN
        BEGIN TRY
            SELECT @Previous = LogoFileName, @NewId = Id FROM Event.Speaker WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            UPDATE Event.Speaker SET LogoFileName = @FileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- get the logo FileName (for serving): one result set, one row
    BEGIN
        SET @Previous = (SELECT s.LogoFileName FROM Event.Speaker AS s WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1);
        SELECT CAST(CASE WHEN @Previous IS NULL THEN 0 ELSE 1 END AS int) AS Result, @Previous AS FileName;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
