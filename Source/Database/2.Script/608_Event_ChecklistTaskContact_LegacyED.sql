-- Checklist: a task is assigned to a contact of the event (the Contacts chosen on Event Basic Info), not to a user. ONLY FOR optionccom_ed; run with sqlcmd -C -I -b -d optionccom_ed.
-- Depends on 158 (Event.EventContact) and 605 (the procedure as it stands). Safe to run more than once.
--
-- Event.ChecklistTask.AssignedContactId int NULL (guarded), foreign key to Event.Contact, index IX_ChecklistTask_AssignedContactId. AssignedUserId stays for the tasks assigned before: they
-- keep showing that user's name until the task is edited (an edit stores the contact and clears the user).
-- Event.usp_Checklist_Manage is the text of 605 with: the new parameter @AssignedContactId (1 and 2 store it; -3 when the contact is not one of the event's contacts, unless the task already
-- holds it); 4 and 5 return AssignedContactId and AssignedName (the contact's name, else the legacy user's); 4 returns, as its last list, the event's contacts (Id, Name) instead of the users
-- of the parish. ActionIds, other parameters, sorting and the rest are unchanged.
-- Plan: unchanged (one event, at most 500 tasks); the contact list is one seek of the EventContact primary key (EventId, ContactId) joined to Event.Contact by its key.

IF COL_LENGTH(N'Event.ChecklistTask', N'AssignedContactId') IS NULL
    ALTER TABLE Event.ChecklistTask ADD AssignedContactId int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ChecklistTask_Contact' AND parent_object_id = OBJECT_ID(N'Event.ChecklistTask'))
    ALTER TABLE Event.ChecklistTask ADD CONSTRAINT FK_ChecklistTask_Contact FOREIGN KEY (AssignedContactId) REFERENCES Event.Contact (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.ChecklistTask') AND name = N'IX_ChecklistTask_AssignedContactId')
    CREATE INDEX IX_ChecklistTask_AssignedContactId ON Event.ChecklistTask (AssignedContactId) WHERE AssignedContactId IS NOT NULL;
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
    @AssignedContactId int        = NULL,
    @IsCompleted    bit           = NULL,
    @IsImportant    bit           = NULL,
    @TaskStatus     tinyint       = NULL,
    @Ids            nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Today date, @StartDate date, @EndDate date, @OldDueDate date, @WasCompleted bit, @NextOrder int, @Count int;

    SET @Title = LTRIM(RTRIM(@Title));

    -- The write guard: lock the event row, then the event of the parish (0), the Completed lock (-6) and the Checklist switch (-9). The transaction it opens is
    -- committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 6, 7, 8, 9)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1,
               @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS date),
               @StartDate = CAST(CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date),
               @EndDate = CAST(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date)
        FROM dbo.Event AS e WITH (UPDLOCK)
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;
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
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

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

            IF @CategoryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 7)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @AssignedUserId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @AssignedUserId AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            -- The assignee: a contact of the event (the Contacts of Event Basic Info); the contact a task already holds stays valid on an edit, even when it left the event's contacts.
            IF @AssignedContactId IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM Event.EventContact AS ec WHERE ec.EventId = @EventId AND ec.ContactId = @AssignedContactId)
               AND NOT EXISTS (SELECT 1 FROM Event.ChecklistTask AS ct WHERE ct.Id = @Id AND ct.EventId = @EventId AND ct.AssignedContactId = @AssignedContactId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            -- The due date: inside the days of the event, from its first day to its last day, when it is new or changed (an unchanged date of an existing task stays).
            IF @DueDate IS NOT NULL AND (@ActionId = 1 OR @OldDueDate IS NULL OR @OldDueDate <> @DueDate) AND (@DueDate < @StartDate OR @DueDate > @EndDate)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            SET @NextOrder = ISNULL((SELECT MAX(SortOrder) FROM Event.ChecklistTask WHERE EventId = @EventId), 0) + 1;
            SET @IsCompleted = ISNULL(@IsCompleted, 0);

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.ChecklistTask (EventId, Title, DueDate, CategoryId, AssignedUserId, AssignedContactId, IsCompleted, CompletedAt, CompletedBy, SortOrder, CreatedBy, TaskStatus)
                VALUES (@EventId, @Title, @DueDate, @CategoryId, @AssignedUserId, @AssignedContactId, @IsCompleted, CASE WHEN @IsCompleted = 1 THEN SYSUTCDATETIME() END,
                        CASE WHEN @IsCompleted = 1 THEN @UserId END, @NextOrder, @UserId, ISNULL(@TaskStatus, 0));
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.ChecklistTask
                SET Title = @Title, DueDate = @DueDate, CategoryId = @CategoryId, AssignedUserId = @AssignedUserId, AssignedContactId = @AssignedContactId, IsCompleted = @IsCompleted, TaskStatus = ISNULL(@TaskStatus, TaskStatus),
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
    ELSE IF @ActionId = 4   -- by id (or the blank form for @Id = 0): header, task, task categories, contacts of the event
    BEGIN
        IF @Allowed = 1 AND NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 7)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 7)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 7);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 7, d.Name
                    FROM (VALUES (N'Planning'), (N'Logistics'), (N'Publicity'), (N'Finance')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 7 AND s.Name = d.Name);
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
               CAST(CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date) AS EventStartDate,
               CAST(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date) AS EventEndDate
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT t.Id, t.Title, t.DueDate, t.CategoryId, c.Name AS CategoryName, t.AssignedUserId, t.AssignedContactId,
               COALESCE(ac.Name, au.Name) AS AssignedName, t.IsCompleted, t.CompletedAt, t.IsImportant, t.SortOrder,
               CAST(t.TaskStatus AS int) AS TaskStatus, cu.Name AS CreatedByName, t.CreatedAt
        FROM Event.ChecklistTask AS t
        LEFT JOIN Event.SupportData AS c ON c.Id = t.CategoryId
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS Name FROM dbo.UserDetails AS u WHERE u.UserId = t.AssignedUserId) AS au
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(ISNULL(k.FirstName, N'') + N' ' + ISNULL(k.LastName, N''))) AS Name FROM Event.Contact AS k WHERE k.Id = t.AssignedContactId) AS ac
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS Name FROM dbo.UserDetails AS u WHERE u.UserId = t.CreatedBy) AS cu
        WHERE t.Id = @Id AND t.EventId = @EventId AND @Allowed = 1;

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = 7 AND @Allowed = 1
        ORDER BY s.Name, s.Id;

        SELECT TOP (500) k.Id, LTRIM(RTRIM(ISNULL(k.FirstName, N'') + N' ' + ISNULL(k.LastName, N''))) AS Name
        FROM Event.Contact AS k
        WHERE @Allowed = 1
          AND (k.Id IN (SELECT ec.ContactId FROM Event.EventContact AS ec WHERE ec.EventId = @EventId)
               OR k.Id = (SELECT ct.AssignedContactId FROM Event.ChecklistTask AS ct WHERE ct.Id = @Id AND ct.EventId = @EventId))
        ORDER BY k.FirstName, k.LastName, k.Id;
    END
    ELSE IF @ActionId = 5   -- list: the header with the counts, then every task of the event (bounded: at most 500)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.ChecklistEnabled, 1) AS bit) AS IsModuleEnabled,
               CAST(CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date) AS EventStartDate,
               CAST(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date) AS EventEndDate,
               (SELECT COUNT(1) FROM Event.ChecklistTask AS t WHERE t.EventId = e.Id AND t.IsCompleted = 0) AS PendingCount,
               (SELECT COUNT(1) FROM Event.ChecklistTask AS t WHERE t.EventId = e.Id AND t.IsCompleted = 1) AS CompletedCount
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT TOP (500) t.Id, t.Title, t.DueDate, t.CategoryId, c.Name AS CategoryName, t.AssignedUserId, t.AssignedContactId,
               COALESCE(ac.Name, au.Name) AS AssignedName, t.IsCompleted, t.CompletedAt, t.IsImportant, t.SortOrder,
               CAST(t.TaskStatus AS int) AS TaskStatus, cu.Name AS CreatedByName, t.CreatedAt
        FROM Event.ChecklistTask AS t
        LEFT JOIN Event.SupportData AS c ON c.Id = t.CategoryId
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS Name FROM dbo.UserDetails AS u WHERE u.UserId = t.AssignedUserId) AS au
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(ISNULL(k.FirstName, N'') + N' ' + ISNULL(k.LastName, N''))) AS Name FROM Event.Contact AS k WHERE k.Id = t.AssignedContactId) AS ac
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS Name FROM dbo.UserDetails AS u WHERE u.UserId = t.CreatedBy) AS cu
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
    ELSE IF @ActionId = 9   -- set the status of a task (0 Not Started, 1 In Progress, 2 On Hold); Completed is the Done flag, not a status
    BEGIN
        BEGIN TRY
            UPDATE Event.ChecklistTask SET TaskStatus = @TaskStatus, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId;
            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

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
