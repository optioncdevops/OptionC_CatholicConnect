-- Event phase 4 (Ticketing and Registration Setup), part 1: the tickets of an event. Table Event.Ticket and procedure Event.usp_Ticket_Manage. Replaces the legacy
-- procedures [EMS].[SaveTicketing] (ActionIds 1 list, 2 save, 3 delete, 5 get by id) and [EMS].[FetchTicketingBarcodeList] (the barcode side effect of the save),
-- whose bodies are not available: the rules are re-specified from the callers (EMS_RegistrationController, ticketing.js, CreateRegistrationForm.cshtml) and recorded
-- as decisions of .claude/phases/Event/phase-4-ticketing-and-registration-setup/PHASE.md (P4-1 to P4-6).
-- A ticket belongs to one event of the parish and is of one ticket type (Event.SupportData node 8 of the parish; the legacy "Ticket Category"): one live ticket per
-- type per event (the legacy -2 rule). Free (Price 0) or paid (Price > 0), an available quantity (0 = unlimited, the legacy rule), a description, a sales period
-- (the wall clock of the event's time zone, stored UTC), the tickets per order (1 to 100) and a server-generated code (Barcode: "TK" and 10 characters of the
-- Crockford base-32 alphabet from CRYPT_GEN_RANDOM, unique in the table, never changed; the legacy CODE128 images per seat are not built, decision P4-3).
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (one result set, one row: Result): > 0 the new id, 1 done, 0 the event or the ticket is not found in the parish, -1 the event already has a live
-- ticket of this type, -2 the ticket type is not a ticket type of the parish, -5 the sales period does not end in the future (on create, or when the end changes) or
-- ends after the event, -6 the event is Completed (Event.fn_EventIsCompleted), -8 the event already has 50 live tickets, -9 the Registration Form module of the event
-- is switched off (Event.EventSetting.RegistrationFormEnabled = 0), -10 the limited quantities of the live tickets would exceed the number of participants of the event.
-- Every write (ActionIds 1, 2, 3) first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6), module on (-9).
-- Event.usp_Ticket_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)          Result = the new id, or 0 / -1 / -2 / -5 / -6 / -8 / -9 / -10
--   2 = update (Two)                        Result 1, or 0 / -1 / -2 / -5 / -6 / -9 / -10 (0 also for a ticket that is not of the event or is deleted)
--   3 = delete (Three)                      soft delete of the ticket and of its live discounts (Event.Discount, script 089, decision P4-6); Result 1, or 0 / -6 / -9
--   4 = get by id (Four)                    one ticket row; no row when it is not of the event, the event is not of the parish, or it is deleted
--   5 = list (Five)                         three result sets: the event header (EventName, IsCompleted, IsModuleEnabled, NumberOfParticipants, EventEndDate, EventEndTime,
--                                           TimeZoneId; no row when the event is not of the parish), one page (prefix search on the ticket type name; sort name / price /
--                                           salesStart, ascending or descending), the total count
--   6 = ticket types (Six)                  seeds the default ticket types of the parish once (node 8, as script 080), then the ticket types (Id, Name; at most 500, by name)
-- Indexes: UX_Ticket_EventId_TicketTypeId (EventId, TicketTypeId) WHERE IsDeleted = 0, covering (the duplicate rule, and every read of the live tickets of one
-- event: the list, the 50-ticket limit and the capacity sum, at most 50 rows), IX_Ticket_TicketTypeId (the foreign key), UX_Ticket_Barcode. The list reads the
-- ticket types of the parish in name order (UX_SupportData_ParishId_NodeId_Name, ParishId and NodeId 8) and seeks the ticket of each type in the event.
-- Writes: SET XACT_ABORT ON, one transaction, UPDLOCK + HOLDLOCK on the duplicate check, the unique-index errors 2601 / 2627 of the duplicate rule answered -1.
-- Depends on: 080_Event_SupportData.sql, 081_Event_SupportData_SystemKey.sql, 082_dbo_Event.sql, 083_Event_Event.sql (Event.EventDetail, Event.EventSetting,
-- Event.fn_EventIsCompleted). ActionId 3 also updates Event.Discount, which script 089 creates: SQL Server resolves the table when the procedure first runs
-- (deferred name resolution), so this script is applied before 089 and ActionId 3 is used only after 089 is applied (the two scripts go together).
-- Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-13, scratch database CcEventScratch, 100,000 tickets: 2,000 events of one parish with 50 tickets each (the most an event may hold), 50
-- ticket types, inserted inside a transaction that was rolled back; SET STATISTICS IO ON and PROFILE ON, actual plans; figures also in
-- .claude/phases/Event/phase-4-ticketing-and-registration-setup/TEST.md section 4):
--   ActionId 5, default sort (name), page 1:   Ticket 4 reads (one Index Seek of UX_Ticket_EventId_TicketTypeId, 50 rows), SupportData 3 reads, TopN Sort of the
--                                              50 rows of the event; total count 4 + 3 reads. First run: 54,085 reads (the plan walked IX_Ticket_TicketTypeId through
--                                              the tickets of every event, 18,001 key lookups); fixed by the TOP (50) derived table and the covering unique index.
--   sort price descending:                     Ticket 4 reads, SupportData 30 (10 primary-key seeks), TopN Sort of 50 rows.
--   search "Type1" (10 matches):               page 4 + 3 reads, count 30 + 3 (Index Seek UX_SupportData_ParishId_NodeId_Name, 10 seeks of the ticket index).
--   ActionId 4 (get by id):                    3 reads of Event.Ticket (PK_Ticket seek), 3 of SupportData, 3 of dbo.Event.
--   The SupportData reads are a 3-page scan of PK_SupportData in the scratch database (a small table); the seek variant is the price sort above.

IF OBJECT_ID(N'Event.Ticket', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Ticket
    (
        Id            int            IDENTITY (1, 1) NOT NULL,
        EventId       int            NOT NULL,
        TicketTypeId  int            NOT NULL,
        IsPaid        bit            NOT NULL,
        Price         decimal(18, 2) NOT NULL,
        Quantity      int            NOT NULL,
        Description   nvarchar(500)  NULL,
        SalesStartUtc datetime2(0)   NOT NULL,
        SalesEndUtc   datetime2(0)   NOT NULL,
        MinPerOrder   smallint       NOT NULL,
        MaxPerOrder   smallint       NOT NULL,
        Barcode       varchar(12)    NOT NULL,
        IsDeleted     bit            NOT NULL CONSTRAINT DF_Ticket_IsDeleted DEFAULT (0),
        CreatedBy     int            NULL,
        CreatedAt     datetime2(3)   NOT NULL CONSTRAINT DF_Ticket_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int            NULL,
        UpdatedAt     datetime2(3)   NULL,
        CONSTRAINT PK_Ticket PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Ticket_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_Ticket_SupportData FOREIGN KEY (TicketTypeId) REFERENCES Event.SupportData (Id),
        CONSTRAINT CK_Ticket_Price CHECK ((IsPaid = 0 AND Price = 0) OR (IsPaid = 1 AND Price > 0)),
        CONSTRAINT CK_Ticket_Quantity CHECK (Quantity BETWEEN 0 AND 99999),
        CONSTRAINT CK_Ticket_SalesPeriod CHECK (SalesEndUtc > SalesStartUtc),
        CONSTRAINT CK_Ticket_PerOrder CHECK (MinPerOrder >= 1 AND MaxPerOrder >= MinPerOrder AND MaxPerOrder <= 100)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Ticket') AND name = N'UX_Ticket_EventId_TicketTypeId')
    CREATE UNIQUE INDEX UX_Ticket_EventId_TicketTypeId ON Event.Ticket (EventId, TicketTypeId)
        INCLUDE (IsPaid, Price, Quantity, Description, SalesStartUtc, SalesEndUtc, MinPerOrder, MaxPerOrder, Barcode) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Ticket') AND name = N'IX_Ticket_TicketTypeId')
    CREATE INDEX IX_Ticket_TicketTypeId ON Event.Ticket (TicketTypeId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Ticket') AND name = N'UX_Ticket_Barcode')
    CREATE UNIQUE INDEX UX_Ticket_Barcode ON Event.Ticket (Barcode);
GO

CREATE OR ALTER PROCEDURE Event.usp_Ticket_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @UserId          int            = NULL,
    @EventId         int            = NULL,
    @Id              int            = NULL,
    @TicketTypeId    int            = NULL,
    @IsPaid          bit            = NULL,
    @Price           decimal(18, 2) = NULL,
    @Quantity        int            = NULL,
    @Description     nvarchar(500)  = NULL,
    @SalesStartLocal datetime2(0)   = NULL,
    @SalesEndLocal   datetime2(0)   = NULL,
    @MinPerOrder     smallint       = NULL,
    @MaxPerOrder     smallint       = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Now datetime2(0) = SYSUTCDATETIME(),
            @TimeZoneId nvarchar(50), @EventEndsUtc datetime2(0), @Participants int, @SalesStartUtc datetime2(0), @SalesEndUtc datetime2(0), @OldEndUtc datetime2(0),
            @Barcode varchar(12), @Random varbinary(10) = CRYPT_GEN_RANDOM(10);

    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    -- A free ticket has no price (the check constraint CK_Ticket_Price holds the same rule).
    SET @Price = CASE WHEN @IsPaid = 1 THEN @Price ELSE 0 END;

    -- The write guard of ActionIds 1, 2 and 3: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1, @TimeZoneId = e.TimeZoneId, @EventEndsUtc = e.EndsAtUtc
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

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND RegistrationFormEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END

        SELECT @Participants = d.NumberOfParticipants FROM Event.EventDetail AS d WHERE d.EventId = @EventId;
        IF @ActionId IN (1, 2)
        BEGIN
            SET @SalesStartUtc = CAST(@SalesStartLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            SET @SalesEndUtc = CAST(@SalesEndLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND ParishId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @TicketTypeId AND ParishId = @ParishId AND NodeId = 8)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @SalesEndUtc <= @Now OR @SalesEndUtc > @EventEndsUtc OR @SalesStartUtc >= @SalesEndUtc
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF (SELECT COUNT(1) FROM (SELECT TOP (50) t.Id FROM Event.Ticket AS t WHERE t.EventId = @EventId AND t.IsDeleted = 0) AS l) >= 50
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Ticket WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND TicketTypeId = @TicketTypeId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @Quantity > 0 AND @Quantity + (SELECT ISNULL(SUM(CAST(t.Quantity AS bigint)), 0) FROM Event.Ticket AS t WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND t.Quantity > 0) > @Participants
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result;
                RETURN;
            END

            -- The ticket code: "TK" and 10 characters of the Crockford base-32 alphabet (no I, L, O, U), one per random byte.
            SELECT @Barcode = 'TK' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(@Random, n.Position, 1) AS int) % 32) + 1, 1), '') WITHIN GROUP (ORDER BY n.Position)
            FROM (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position);

            INSERT INTO Event.Ticket (EventId, TicketTypeId, IsPaid, Price, Quantity, Description, SalesStartUtc, SalesEndUtc, MinPerOrder, MaxPerOrder, Barcode, CreatedBy)
            VALUES (@EventId, @TicketTypeId, @IsPaid, @Price, @Quantity, @Description, @SalesStartUtc, @SalesEndUtc, @MinPerOrder, @MaxPerOrder, @Barcode, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Ticket_EventId_TicketTypeId%'
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            SELECT @OldEndUtc = t.SalesEndUtc FROM Event.Ticket AS t WITH (UPDLOCK) WHERE t.Id = @Id AND t.EventId = @EventId AND t.IsDeleted = 0;
            IF @OldEndUtc IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @TicketTypeId AND ParishId = @ParishId AND NodeId = 8)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            -- The end must be in the future only when it changes (an open sale keeps its period; a ticket whose sale has ended can still be corrected).
            IF (@SalesEndUtc <> @OldEndUtc AND @SalesEndUtc <= @Now) OR @SalesEndUtc > @EventEndsUtc OR @SalesStartUtc >= @SalesEndUtc
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Ticket WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND TicketTypeId = @TicketTypeId AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @Quantity > 0 AND @Quantity + (SELECT ISNULL(SUM(CAST(t.Quantity AS bigint)), 0) FROM Event.Ticket AS t WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND t.Quantity > 0 AND t.Id <> @Id) > @Participants
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result;
                RETURN;
            END

            UPDATE Event.Ticket
            SET TicketTypeId = @TicketTypeId, IsPaid = @IsPaid, Price = @Price, Quantity = @Quantity, Description = @Description, SalesStartUtc = @SalesStartUtc,
                SalesEndUtc = @SalesEndUtc, MinPerOrder = @MinPerOrder, MaxPerOrder = @MaxPerOrder, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Ticket_EventId_TicketTypeId%'
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft): the ticket and its live discounts
    BEGIN
        BEGIN TRY
            UPDATE Event.Ticket SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            IF @NewId > 0
                UPDATE Event.Discount SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE TicketId = @Id AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT t.Id, t.TicketTypeId, sd.Name, t.IsPaid, t.Price, t.Quantity, t.Description,
               CONVERT(char(10), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS SalesStartDate,
               CONVERT(char(5), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS SalesStartTime,
               CONVERT(char(10), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS SalesEndDate,
               CONVERT(char(5), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS SalesEndTime,
               CAST(t.MinPerOrder AS int) AS MinPerOrder, CAST(t.MaxPerOrder AS int) AS MaxPerOrder, t.Barcode
        FROM Event.Ticket AS t
        INNER JOIN dbo.Event AS e ON e.Id = t.EventId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.Id = @Id AND t.EventId = @EventId AND t.IsDeleted = 0 AND e.ParishId = @ParishId AND e.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.RegistrationFormEnabled, 1) AS bit) AS IsModuleEnabled,
               d.NumberOfParticipants,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventEndDate,
               CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EventEndTime, e.TimeZoneId
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        LEFT JOIN Event.EventDetail AS d ON d.EventId = e.Id
        WHERE e.Id = @EventId AND e.ParishId = @ParishId AND e.IsDeleted = 0;

        SELECT @TimeZoneId = e.TimeZoneId FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        -- An event holds at most 50 live tickets: the page is the matching tickets of one event (the TOP (50) derived table reads them first, by a seek of
        -- UX_Ticket_EventId_TicketTypeId, so the plan never walks the tickets of other events), joined to their type by its primary key and sorted.
        -- The sort column comes from a fixed whitelist (name, price, salesStart); an unknown name falls back to the name; Id is the tie-breaker.
        SELECT t.Id, t.TicketTypeId, sd.Name, t.IsPaid, t.Price, t.Quantity, t.Description,
               CONVERT(char(10), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesStartDate,
               CONVERT(char(5), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesStartTime,
               CONVERT(char(10), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesEndDate,
               CONVERT(char(5), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesEndTime,
               CAST(t.MinPerOrder AS int) AS MinPerOrder, CAST(t.MaxPerOrder AS int) AS MaxPerOrder, t.Barcode
        FROM (SELECT TOP (50) l.Id, l.TicketTypeId, l.IsPaid, l.Price, l.Quantity, l.Description, l.SalesStartUtc, l.SalesEndUtc, l.MinPerOrder, l.MaxPerOrder, l.Barcode
              FROM Event.Ticket AS l
              WHERE l.EventId = @EventId AND l.IsDeleted = 0 AND @Allowed = 1) AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE sd.ParishId = @ParishId AND sd.NodeId = 8 AND (@Search IS NULL OR sd.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'price' AND @SortDescending = 0 THEN t.Price END ASC,
                 CASE WHEN @SortBy = N'price' AND @SortDescending = 1 THEN t.Price END DESC,
                 CASE WHEN @SortBy = N'salesStart' AND @SortDescending = 0 THEN t.SalesStartUtc END ASC,
                 CASE WHEN @SortBy = N'salesStart' AND @SortDescending = 1 THEN t.SalesStartUtc END DESC,
                 CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'price', N'salesStart') AND @SortDescending = 0 THEN sd.Name END ASC,
                 CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'price', N'salesStart') AND @SortDescending = 1 THEN sd.Name END DESC,
                 CASE WHEN @SortDescending = 0 THEN t.Id END ASC,
                 CASE WHEN @SortDescending = 1 THEN t.Id END DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1 AND sd.ParishId = @ParishId AND sd.NodeId = 8 AND (@Search IS NULL OR sd.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- ticket types: seed node 8 once (the default set of script 080), then the ticket types of the parish
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE ParishId = @ParishId AND NodeId = 8)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND NodeId = 8)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (ParishId, NodeId) VALUES (@ParishId, 8);

                    INSERT INTO Event.SupportData (ParishId, NodeId, Name)
                    SELECT @ParishId, 8, d.Name
                    FROM (VALUES (N'General Admission'), (N'VIP'), (N'Early Bird'), (N'Student')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.ParishId = @ParishId AND s.NodeId = 8 AND s.Name = d.Name);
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

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.ParishId = @ParishId AND s.NodeId = 8
        ORDER BY s.Name, s.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
