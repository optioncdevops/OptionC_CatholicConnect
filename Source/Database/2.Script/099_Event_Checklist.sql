-- Event phase 7 (Operations), part 2: the checklist (task list) of an event. Table Event.ChecklistTask, procedure Event.usp_Checklist_Manage. Replaces the legacy
-- procedures [EMS].[CheckListDetails] (ActionIds 1 list DataSet, 2 save, 3 delete, 5 by id, 6 priority, 7 / 8 completed) and [EMS].[SaveSortOrder], whose bodies
-- are not available: the rules are re-specified from the callers (EMS_CheckListController, Checklist.cshtml, checklist.js) and recorded as decisions P7-2, P7-7 and
-- P7-8 of .claude/phases/Event/phase-7-operations/PHASE.md. The volunteer availability check (legacy codes -1 / N / 0), the "Volunteers Required" field and the
-- donation request are dropped (decision EV9); the assignment is to an active user of the parish.
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (a Result column): > 0 the new id, 1 done, 0 not found (event or task), -1 another task of the event has this title (any letter case), -2 the task
-- category is not a Task Category (node 7) of the parish, or the order does not list exactly the pending tasks of the event, -3 the assigned user is not an active
-- user of the parish, -5 the due date is after the event's last day, or before today when it is set or changed (the event's time zone), -6 the event is Completed,
-- -8 the event already has 500 tasks, -9 the Checklist module of the event is switched off.
-- Every write (ActionIds 1, 2, 3, 6, 7, 8) first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6), module on (-9).
-- Event.usp_Checklist_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)       Result = the new id, or 0 / -1 / -2 / -3 / -5 / -6 / -8 / -9; a new pending task goes last in the order
--   2 = update (Two)                     Result 1, or 0 / -1 / -2 / -3 / -5 / -6 / -9; a task reopened goes last in the order
--   3 = delete (Three)                   hard delete; Result 1, or 0 / -6 / -9
--   4 = by id (Four)                     four result sets: the header (EventName, IsCompleted, IsModuleEnabled, EventEndDate; no row = event not of the parish), the
--                                        task (no row when @Id = 0 or not of the event), the task categories (node 7, seeded once as script 080), the active users of the
--                                        parish (Id, Name; at most 500, by name)
--   5 = list (Five)                      two result sets: the header with PendingCount and CompletedCount, then every task of the event (at most 500: the pending ones
--                                        by SortOrder, then the completed ones newest first)
--   6 = set completed (Six)              @IsCompleted; Result 1, or 0 / -6 / -9 (stamps CompletedAt / CompletedBy, clears them when reopened)
--   7 = set important (Seven)            @IsImportant; Result 1, or 0 / -6 / -9
--   8 = save order (Eight)               @Ids = JSON array of the pending task ids in the new order; Result 1, or -2 (nothing changed) / 0 / -6 / -9
-- Indexes: UX_ChecklistTask_EventId_Title (the unique title), IX_ChecklistTask_EventId_IsCompleted_SortOrder (EventId, IsCompleted, SortOrder, Id) INCLUDE the list
-- columns (the list reads it in order, no key lookup), IX_ChecklistTask_CategoryId and IX_ChecklistTask_AssignedUserId (the foreign keys).
-- Writes: SET XACT_ABORT ON, one transaction, the event row locked first (so the 500-task limit and the order hold under concurrency); 2601 / 2627 answered -1.
-- Depends on: 005_dbo_UserDetails.sql, 080_Event_SupportData.sql, 082_dbo_Event.sql, 083_Event_Event.sql (Event.EventSetting.ChecklistEnabled,
-- Event.fn_EventIsCompleted). Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-14, scratch database, 500 tasks of one event, removed afterwards): ActionId 5 ChecklistTask 10 + 7 reads (the counts and the list in index
-- order), no read of dbo.UserDetails beyond the assigned and creating users (OUTER APPLY seeks; a LEFT JOIN had scanned the user table, 2,002 reads, fixed).

IF OBJECT_ID(N'Event.ChecklistTask', N'U') IS NULL
BEGIN
    CREATE TABLE Event.ChecklistTask
    (
        Id             int           IDENTITY (1, 1) NOT NULL,
        EventId        int           NOT NULL,
        Title          nvarchar(200) NOT NULL,
        DueDate        date          NULL,
        CategoryId     int           NULL,
        AssignedUserId int           NULL,
        IsCompleted    bit           NOT NULL CONSTRAINT DF_ChecklistTask_IsCompleted DEFAULT (0),
        CompletedAt    datetime2(3)  NULL,
        CompletedBy    int           NULL,
        IsImportant    bit           NOT NULL CONSTRAINT DF_ChecklistTask_IsImportant DEFAULT (0),
        SortOrder      int           NOT NULL,
        CreatedBy      int           NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_ChecklistTask_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int           NULL,
        UpdatedAt      datetime2(3)  NULL,
        CONSTRAINT PK_ChecklistTask PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ChecklistTask_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_ChecklistTask_SupportData FOREIGN KEY (CategoryId) REFERENCES Event.SupportData (Id),
        CONSTRAINT FK_ChecklistTask_UserDetails FOREIGN KEY (AssignedUserId) REFERENCES dbo.UserDetails (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.ChecklistTask') AND name = N'UX_ChecklistTask_EventId_Title')
    CREATE UNIQUE INDEX UX_ChecklistTask_EventId_Title ON Event.ChecklistTask (EventId, Title);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.ChecklistTask') AND name = N'IX_ChecklistTask_EventId_IsCompleted_SortOrder')
    CREATE INDEX IX_ChecklistTask_EventId_IsCompleted_SortOrder ON Event.ChecklistTask (EventId, IsCompleted, SortOrder, Id)
        INCLUDE (Title, DueDate, CategoryId, AssignedUserId, CompletedAt, IsImportant, CreatedBy, CreatedAt);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.ChecklistTask') AND name = N'IX_ChecklistTask_CategoryId')
    CREATE INDEX IX_ChecklistTask_CategoryId ON Event.ChecklistTask (CategoryId) WHERE CategoryId IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.ChecklistTask') AND name = N'IX_ChecklistTask_AssignedUserId')
    CREATE INDEX IX_ChecklistTask_AssignedUserId ON Event.ChecklistTask (AssignedUserId) WHERE AssignedUserId IS NOT NULL;
GO

CREATE OR ALTER PROCEDURE Event.usp_Checklist_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @EventId        int           = NULL,
    @Id             int           = NULL,
    @Title          nvarchar(200) = NULL,
    @DueDate        date          = NULL,
    @CategoryId     int           = NULL,
    @AssignedUserId int           = NULL,
    @IsCompleted    bit           = NULL,
    @IsImportant    bit           = NULL,
    @Ids            nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Today date, @EndDate date, @OldDueDate date, @WasCompleted bit, @NextOrder int, @Count int;

    SET @Title = LTRIM(RTRIM(@Title));

    -- The write guard: lock the event row, then the event of the parish (0), the Completed lock (-6) and the Checklist switch (-9). The transaction it opens is
    -- committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 6, 7, 8)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1,
               @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS date),
               @EndDate = CAST(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date)
        FROM dbo.Event AS e WITH (UPDLOCK)
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND ChecklistEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId IN (1, 2)  -- insert or update
    BEGIN
        BEGIN TRY
            IF @ActionId = 2
            BEGIN
                SELECT @NewId = Id, @OldDueDate = DueDate, @WasCompleted = IsCompleted FROM Event.ChecklistTask WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId;
                IF @NewId IS NULL
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END
            END
            ELSE IF (SELECT COUNT(1) FROM Event.ChecklistTask WHERE EventId = @EventId) >= 500
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.ChecklistTask WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Title = @Title AND (@ActionId = 1 OR Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @CategoryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND ParishId = @ParishId AND NodeId = 7)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @AssignedUserId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @AssignedUserId AND ParishId = @ParishId AND IsActive = 1 AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            -- The due date: never after the event's last day; not before today when it is new or changed (an unchanged past date of an existing task stays).
            IF @DueDate IS NOT NULL AND (@DueDate > @EndDate OR (@DueDate < @Today AND (@ActionId = 1 OR @OldDueDate IS NULL OR @OldDueDate <> @DueDate)))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            SET @NextOrder = ISNULL((SELECT MAX(SortOrder) FROM Event.ChecklistTask WHERE EventId = @EventId), 0) + 1;
            SET @IsCompleted = ISNULL(@IsCompleted, 0);

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.ChecklistTask (EventId, Title, DueDate, CategoryId, AssignedUserId, IsCompleted, CompletedAt, CompletedBy, SortOrder, CreatedBy)
                VALUES (@EventId, @Title, @DueDate, @CategoryId, @AssignedUserId, @IsCompleted, CASE WHEN @IsCompleted = 1 THEN SYSUTCDATETIME() END,
                        CASE WHEN @IsCompleted = 1 THEN @UserId END, @NextOrder, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.ChecklistTask
                SET Title = @Title, DueDate = @DueDate, CategoryId = @CategoryId, AssignedUserId = @AssignedUserId, IsCompleted = @IsCompleted,
                    CompletedAt = CASE WHEN @IsCompleted = 0 THEN NULL WHEN @WasCompleted = 1 THEN CompletedAt ELSE SYSUTCDATETIME() END,
                    CompletedBy = CASE WHEN @IsCompleted = 0 THEN NULL WHEN @WasCompleted = 1 THEN CompletedBy ELSE @UserId END,
                    SortOrder = CASE WHEN @WasCompleted = 1 AND @IsCompleted = 0 THEN @NextOrder ELSE SortOrder END,
                    UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND EventId = @EventId;
                SET @NewId = 1;
            END

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (hard)
    BEGIN
        BEGIN TRY
            DELETE FROM Event.ChecklistTask WHERE Id = @Id AND EventId = @EventId;
            SET @Count = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @Count = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- by id (or the blank form for @Id = 0): header, task, task categories, users of the parish
    BEGIN
        IF @Allowed = 1 AND NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE ParishId = @ParishId AND NodeId = 7)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND NodeId = 7)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (ParishId, NodeId) VALUES (@ParishId, 7);

                    INSERT INTO Event.SupportData (ParishId, NodeId, Name)
                    SELECT @ParishId, 7, d.Name
                    FROM (VALUES (N'Planning'), (N'Logistics'), (N'Publicity'), (N'Finance')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.ParishId = @ParishId AND s.NodeId = 7 AND s.Name = d.Name);
                END

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                -- The unique indexes make a second copy harmless: only another error is real.
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.ChecklistEnabled, 1) AS bit) AS IsModuleEnabled,
               CAST(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date) AS EventEndDate
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        SELECT t.Id, t.Title, t.DueDate, t.CategoryId, c.Name AS CategoryName, t.AssignedUserId,
               au.Name AS AssignedUserName, t.IsCompleted, t.CompletedAt, t.IsImportant, t.SortOrder,
               cu.Name AS CreatedByName, t.CreatedAt
        FROM Event.ChecklistTask AS t
        LEFT JOIN Event.SupportData AS c ON c.Id = t.CategoryId
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name FROM dbo.UserDetails AS u WHERE u.Id = t.AssignedUserId) AS au
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name FROM dbo.UserDetails AS u WHERE u.Id = t.CreatedBy) AS cu
        WHERE t.Id = @Id AND t.EventId = @EventId AND @Allowed = 1;

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.ParishId = @ParishId AND s.NodeId = 7 AND @Allowed = 1
        ORDER BY s.Name, s.Id;

        SELECT TOP (500) u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name
        FROM dbo.UserDetails AS u
        WHERE u.ParishId = @ParishId AND u.IsActive = 1 AND u.IsDeleted = 0 AND @Allowed = 1
        ORDER BY u.LastName, u.FirstName, u.Id;
    END
    ELSE IF @ActionId = 5   -- list: the header with the counts, then every task of the event (bounded: at most 500)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.ChecklistEnabled, 1) AS bit) AS IsModuleEnabled,
               CAST(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date) AS EventEndDate,
               (SELECT COUNT(1) FROM Event.ChecklistTask AS t WHERE t.EventId = e.Id AND t.IsCompleted = 0) AS PendingCount,
               (SELECT COUNT(1) FROM Event.ChecklistTask AS t WHERE t.EventId = e.Id AND t.IsCompleted = 1) AS CompletedCount
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        SELECT TOP (500) t.Id, t.Title, t.DueDate, t.CategoryId, c.Name AS CategoryName, t.AssignedUserId,
               au.Name AS AssignedUserName, t.IsCompleted, t.CompletedAt, t.IsImportant, t.SortOrder,
               cu.Name AS CreatedByName, t.CreatedAt
        FROM Event.ChecklistTask AS t
        LEFT JOIN Event.SupportData AS c ON c.Id = t.CategoryId
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name FROM dbo.UserDetails AS u WHERE u.Id = t.AssignedUserId) AS au
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name FROM dbo.UserDetails AS u WHERE u.Id = t.CreatedBy) AS cu
        WHERE t.EventId = @EventId AND @Allowed = 1
        ORDER BY t.IsCompleted, CASE WHEN t.IsCompleted = 0 THEN t.SortOrder END, t.CompletedAt DESC, t.Id;
    END
    ELSE IF @ActionId IN (6, 7) -- set completed / set important
    BEGIN
        BEGIN TRY
            SELECT @NewId = Id, @WasCompleted = IsCompleted FROM Event.ChecklistTask WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @ActionId = 6
            BEGIN
                SET @NextOrder = ISNULL((SELECT MAX(SortOrder) FROM Event.ChecklistTask WHERE EventId = @EventId), 0) + 1;
                UPDATE Event.ChecklistTask
                SET IsCompleted = @IsCompleted,
                    CompletedAt = CASE WHEN @IsCompleted = 0 THEN NULL WHEN @WasCompleted = 1 THEN CompletedAt ELSE SYSUTCDATETIME() END,
                    CompletedBy = CASE WHEN @IsCompleted = 0 THEN NULL WHEN @WasCompleted = 1 THEN CompletedBy ELSE @UserId END,
                    SortOrder = CASE WHEN @WasCompleted = 1 AND @IsCompleted = 0 THEN @NextOrder ELSE SortOrder END,
                    UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND EventId = @EventId;
            END
            ELSE
                UPDATE Event.ChecklistTask SET IsImportant = @IsImportant, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- save order: the pending tasks in the new order (all of them, each once)
    BEGIN
        BEGIN TRY
            DECLARE @Order TABLE (Id int NOT NULL, Position int NOT NULL);
            INSERT INTO @Order (Id, Position)
            SELECT TRY_CAST(j.[value] AS int), CAST(j.[key] AS int) + 1 FROM OPENJSON(@Ids) AS j;

            SET @Count = (SELECT COUNT(1) FROM Event.ChecklistTask WITH (UPDLOCK) WHERE EventId = @EventId AND IsCompleted = 0);
            IF (SELECT COUNT(1) FROM @Order) <> @Count
               OR (SELECT COUNT(DISTINCT o.Id) FROM @Order AS o INNER JOIN Event.ChecklistTask AS t ON t.Id = o.Id AND t.EventId = @EventId AND t.IsCompleted = 0) <> @Count
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            UPDATE t SET SortOrder = o.Position, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Event.ChecklistTask AS t
            INNER JOIN @Order AS o ON o.Id = t.Id
            WHERE t.EventId = @EventId AND t.SortOrder <> o.Position;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
