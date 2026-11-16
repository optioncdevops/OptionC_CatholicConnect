-- Event phase 4 (Ticketing and Registration Setup) on the legacy Event/Donor database optionccom_ed (owner decision 2026-11-16). Run ONLY against
-- optionccom_ed, after 104 to 108. The text of 088_Event_Ticket.sql (Event.Ticket, Event.usp_Ticket_Manage), 089_Event_Discount.sql (Event.Discount,
-- Event.DiscountRange, Event.usp_Discount_Manage), 090_Event_Registration.sql (Event.RegistrationSetting, Event.RegistrationForm,
-- Event.RegistrationQuestion, Event.usp_RegistrationSetting_Manage, Event.usp_RegistrationForm_Manage) and 091_Event_Invitation.sql (Event.Invitation,
-- Event.InvitationRecipient, Event.usp_Invitation_Manage), with only these changes (read the headers below for the rules, ActionIds and plan checks):
--   * the tenant column of dbo.Event, Event.SupportData and Event.SupportDataSeed is OrgId (scripts 105 and 107): every "event of the parish" check reads
--     dbo.Event.OrgId, the ticket types (node 8) are read and seeded by OrgId; every procedure keeps its parameter @ParishId, which carries the organisation
--     id, so the Event API is unchanged. Nothing in these four scripts reads a user table.
--   * the database compatibility level is raised to 130 first (owner decision 2026-11-16): optionccom_ed was at 120, and 089, 090 and 091 use STRING_SPLIT and
--     OPENJSON (level 130 or later). The level is database-wide (the legacy EMS and the Donor service share the database; none of its 360 procedures used
--     JSON or STRING_SPLIT); to undo it run ALTER DATABASE optionccom_ed SET COMPATIBILITY_LEVEL = 120 (the procedures below then fail).
-- Never run 088 to 091 on optionccom_ed, and never run this script on a database built from 001 to 103. Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

IF (SELECT compatibility_level FROM sys.databases WHERE database_id = DB_ID()) < 130
BEGIN
    DECLARE @Alter nvarchar(300) = N'ALTER DATABASE ' + QUOTENAME(DB_NAME()) + N' SET COMPATIBILITY_LEVEL = 130';
    EXEC sys.sp_executesql @Alter;
END
GO
-- =====================================================================================================================================
-- From 088_Event_Ticket.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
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
-- ticket types of the parish in name order (UX_SupportData_OrgId_NodeId_Name, OrgId and NodeId 8) and seeks the ticket of each type in the event.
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
--   search "Type1" (10 matches):               page 4 + 3 reads, count 30 + 3 (Index Seek UX_SupportData_OrgId_NodeId_Name, 10 seeks of the ticket index).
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
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @TicketTypeId AND OrgId = @ParishId AND NodeId = 8)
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

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @TicketTypeId AND OrgId = @ParishId AND NodeId = 8)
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
        WHERE t.Id = @Id AND t.EventId = @EventId AND t.IsDeleted = 0 AND e.OrgId = @ParishId AND e.IsDeleted = 0;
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
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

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
        WHERE sd.OrgId = @ParishId AND sd.NodeId = 8 AND (@Search IS NULL OR sd.Name LIKE @Search + N'%')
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
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1 AND sd.OrgId = @ParishId AND sd.NodeId = 8 AND (@Search IS NULL OR sd.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- ticket types: seed node 8 once (the default set of script 080), then the ticket types of the parish
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 8)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 8)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 8);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 8, d.Name
                    FROM (VALUES (N'General Admission'), (N'VIP'), (N'Early Bird'), (N'Student')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 8 AND s.Name = d.Name);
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
        WHERE s.OrgId = @ParishId AND s.NodeId = 8
        ORDER BY s.Name, s.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- =====================================================================================================================================
-- From 089_Event_Discount.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
-- Event phase 4 (Ticketing and Registration Setup), part 2: the discounts of the tickets of an event and the price preview. Tables Event.Discount and
-- Event.DiscountRange, procedure Event.usp_Discount_Manage. Replaces the legacy procedures [EMS].[DiscountCodeDetails] (ActionIds 1 list, 2 save, 3 delete, 5 get by
-- id) and [EMS].[ApplyTicketDiscountDetails] (the price preview), whose bodies are not available: the rules are re-specified from the callers
-- (EMS_DiscountsController, EMS_RegistrationController.ApplyDiscountDetail, discount-codes.js, ViewDiscounts.cshtml, participantregistration.js) and recorded as
-- decisions of .claude/phases/Event/phase-4-ticketing-and-registration-setup/PHASE.md (P4-7 to P4-12).
-- A discount belongs to one live ticket of an event of the parish and has a code (unique among the live discounts of the event, any letter case), an offer type
-- (1 Buy X Get Y Free: BuyQuantity and GetQuantity; 2 Reduction: a fixed amount per ticket below the ticket price; 3 Percentage: above 0 and at most 100), for offers
-- 2 and 3 the tickets it applies to (1 all, 2 specific ticket numbers "1,2,5", 3 a range "1-10"; the number of a ticket is its place in the sale of its ticket type,
-- 1 for the first ticket sold), an optional validity (ValidFrom / ValidTo, dates of the event's time zone, inclusive) and an optional usage limit (the most tickets
-- the discount applies to). An offer 1 discount applies to all the tickets of an order. The fields of the other offer types are stored NULL.
-- Event.DiscountRange holds the ticket numbers of each discount as ranges (all = 1 to 2147483647, a list = one row per number, a range = one row) so the rule of the
-- legacy (a ticket number has at most one discount, legacy -9999) is one set-based overlap test.
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (one result set, one row: Result): > 0 the new id, 1 done, 0 the event or the discount is not found in the parish, -1 the code exists among the live
-- discounts of the event, -2 the ticket is not a live ticket of the event, -6 the event is Completed, -9 the Discounts module of the event is switched off
-- (Event.EventSetting.DiscountsEnabled = 0), -11 a ticket number already has another live discount of the ticket, -12 the ticket is free or the reduction is not below
-- its price (legacy "<n>@Price"), -13 a ticket number is above the ticket quantity (legacy "<n>@Count"; a ticket of unlimited quantity has no bound), -14 (preview) the
-- quantity is outside the tickets per order of the ticket.
-- Every write (ActionIds 1, 2, 3) first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6), module on (-9).
-- Event.usp_Discount_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)          Result = the new id, or 0 / -1 / -2 / -6 / -9 / -11 / -12 / -13
--   2 = update (Two)                        Result 1, or 0 / -1 / -2 / -6 / -9 / -11 / -12 / -13 (0 also for a discount that is not of the event or is deleted)
--   3 = delete (Three)                      soft delete; Result 1, or 0 / -6 / -9
--   4 = get by id (Four)                    one discount row; no row when it is not of the event, the event is not of the parish, or it is deleted
--   5 = list (Five)                         three result sets: the event header (EventName, IsCompleted, IsModuleEnabled; no row when the event is not of the parish), one
--                                           page (prefix search on the code; sort code ascending or descending), the total count
--   6 = ticket options (Six)                the live tickets of the event for the discount form (Id, Name, IsPaid, Price, Quantity; at most 50, by name)
--   7 = price preview (Seven)               one row: Result (1, 0 ticket or event not found, -14 quantity outside the tickets per order), TicketName, UnitPrice, Quantity,
--                                           TicketAmount, DiscountAmount, TotalAmount, DiscountCodes. The discounts that apply: live, of the ticket, valid today in the
--                                           event's time zone, the Discounts module on, the ticket paid; the ticket numbers of the order are 1 to @Quantity (no ticket
--                                           is sold before phase 5, which passes the numbers after the tickets already sold); a reduction is at most the price.
-- Indexes: UX_Discount_EventId_Code (EventId, Code) WHERE IsDeleted = 0, narrow on purpose (the default sort, the prefix search, the duplicate rule and the
-- narrowest index for the count; the page rows are fetched by 10 key lookups);
-- IX_Discount_TicketId (TicketId, IsDeleted), the foreign key and the discounts of a ticket (overlap test and preview); PK_DiscountRange (DiscountId, FromNumber).
-- Writes: SET XACT_ABORT ON, one transaction, UPDLOCK + HOLDLOCK on the duplicate check, the unique-index errors 2601 / 2627 of the code answered -1.
-- Depends on: 082_dbo_Event.sql, 083_Event_Event.sql, 088_Event_Ticket.sql. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-13, scratch database CcEventScratch, 100,000 discounts of one event plus 3 of another, inserted inside a transaction that was rolled back;
-- SET STATISTICS IO ON, actual plans):
--   ActionId 5, default sort (code ascending), page 1:   Discount 38 reads (Index Seek UX_Discount_EventId_Code ORDERED, 10 key lookups), Ticket 30 and
--                                                         SupportData 30 (10 primary-key seeks each), no Sort; total count 401 reads (seek of the narrow unique index).
--                                                         First run: the count scanned PK_Discount (1,225 reads) because the unique index carried every list
--                                                         column; fixed by narrowing it to (EventId, Code).
--   code descending, page 1:                              38 reads, the same index ORDERED BACKWARD, no Sort; count 401.
--   search "D0001" (10 matches):                          page 38 reads, count 3 reads (range seek).
--   last page (10,000):                                   1,225 reads (the index read to the offset), count 401.
--   another event (no discount):                          page 3, count 4 reads.
--   ActionId 6 (ticket options, 50 tickets):              Ticket 3 reads, SupportData 150 (50 primary-key seeks).
--   ActionId 7 (preview, 100 tickets, 2,000 discounts on the ticket): Discount 36 reads (Index Seek IX_Discount_TicketId), DiscountRange 4,010 reads (2,000 seeks
--                                                         of PK_DiscountRange), Worktable 4,199 (the sort of the 100 numbers per discount). First run: the
--                                                         numbers came from sys.all_objects (8,000 reads); now from constant rows. Bounded by the discounts of one
--                                                         ticket (a known limit: a ticket has a handful of discounts in practice).

IF OBJECT_ID(N'Event.Discount', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Discount
    (
        Id            int            IDENTITY (1, 1) NOT NULL,
        EventId       int            NOT NULL,
        TicketId      int            NOT NULL,
        Code          nvarchar(30)   NOT NULL,
        OfferType     tinyint        NOT NULL,
        BuyQuantity   smallint       NULL,
        GetQuantity   smallint       NULL,
        Value         decimal(18, 2) NULL,
        AppliesTo     tinyint        NULL,
        TicketNumbers nvarchar(30)   NULL,
        ValidFrom     date           NULL,
        ValidTo       date           NULL,
        UsageLimit    int            NULL,
        IsDeleted     bit            NOT NULL CONSTRAINT DF_Discount_IsDeleted DEFAULT (0),
        CreatedBy     int            NULL,
        CreatedAt     datetime2(3)   NOT NULL CONSTRAINT DF_Discount_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int            NULL,
        UpdatedAt     datetime2(3)   NULL,
        CONSTRAINT PK_Discount PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Discount_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_Discount_Ticket FOREIGN KEY (TicketId) REFERENCES Event.Ticket (Id),
        CONSTRAINT CK_Discount_Offer CHECK ((OfferType = 1 AND BuyQuantity BETWEEN 1 AND 99 AND GetQuantity BETWEEN 1 AND 99 AND Value IS NULL AND AppliesTo IS NULL AND TicketNumbers IS NULL)
                                            OR (OfferType IN (2, 3) AND Value > 0 AND BuyQuantity IS NULL AND GetQuantity IS NULL
                                                AND ((AppliesTo = 1 AND TicketNumbers IS NULL) OR (AppliesTo IN (2, 3) AND TicketNumbers IS NOT NULL)))),
        CONSTRAINT CK_Discount_Percentage CHECK (OfferType <> 3 OR Value <= 100),
        CONSTRAINT CK_Discount_Validity CHECK (ValidFrom IS NULL OR ValidTo IS NULL OR ValidTo >= ValidFrom),
        CONSTRAINT CK_Discount_UsageLimit CHECK (UsageLimit IS NULL OR UsageLimit BETWEEN 1 AND 99999)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Discount') AND name = N'UX_Discount_EventId_Code')
    CREATE UNIQUE INDEX UX_Discount_EventId_Code ON Event.Discount (EventId, Code) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Discount') AND name = N'IX_Discount_TicketId')
    CREATE INDEX IX_Discount_TicketId ON Event.Discount (TicketId, IsDeleted) INCLUDE (Code, OfferType, BuyQuantity, GetQuantity, Value, ValidFrom, ValidTo, UsageLimit);
GO

IF OBJECT_ID(N'Event.DiscountRange', N'U') IS NULL
BEGIN
    CREATE TABLE Event.DiscountRange
    (
        DiscountId int NOT NULL,
        FromNumber int NOT NULL,
        ToNumber   int NOT NULL,
        CONSTRAINT PK_DiscountRange PRIMARY KEY CLUSTERED (DiscountId, FromNumber),
        CONSTRAINT FK_DiscountRange_Discount FOREIGN KEY (DiscountId) REFERENCES Event.Discount (Id),
        CONSTRAINT CK_DiscountRange_Numbers CHECK (FromNumber >= 1 AND ToNumber >= FromNumber)
    );
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Discount_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @TicketId       int            = NULL,
    @Code           nvarchar(30)   = NULL,
    @OfferType      tinyint        = NULL,
    @BuyQuantity    smallint       = NULL,
    @GetQuantity    smallint       = NULL,
    @Value          decimal(18, 2) = NULL,
    @AppliesTo      tinyint        = NULL,
    @TicketNumbers  nvarchar(30)   = NULL,
    @ValidFrom      date           = NULL,
    @ValidTo        date           = NULL,
    @UsageLimit     int            = NULL,
    @Quantity       int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize,
            @TicketPaid bit, @TicketPrice decimal(18, 2), @TicketQuantity int, @TicketName nvarchar(50), @MinPerOrder smallint, @MaxPerOrder smallint,
            @TimeZoneId nvarchar(50), @DiscountsOn bit, @Today date;
    DECLARE @Ranges TABLE (FromNumber int NOT NULL PRIMARY KEY, ToNumber int NOT NULL);

    SET @Code = LTRIM(RTRIM(@Code));
    -- Only the fields of the chosen offer type are kept (the check constraint CK_Discount_Offer holds the same rule).
    SET @BuyQuantity = CASE WHEN @OfferType = 1 THEN @BuyQuantity END;
    SET @GetQuantity = CASE WHEN @OfferType = 1 THEN @GetQuantity END;
    SET @Value = CASE WHEN @OfferType IN (2, 3) THEN @Value END;
    SET @AppliesTo = CASE WHEN @OfferType IN (2, 3) THEN @AppliesTo END;
    SET @TicketNumbers = CASE WHEN @AppliesTo IN (2, 3) THEN REPLACE(@TicketNumbers, N' ', N'') END;

    -- The write guard of ActionIds 1, 2 and 3: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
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

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND DiscountsEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId IN (1, 2)  -- insert or update: the same rules, then the row and its ranges
    BEGIN
        BEGIN TRY
            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Event.Discount WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            SELECT @TicketPaid = t.IsPaid, @TicketPrice = t.Price, @TicketQuantity = t.Quantity
            FROM Event.Ticket AS t WITH (UPDLOCK)
            WHERE t.Id = @TicketId AND t.EventId = @EventId AND t.IsDeleted = 0;
            IF @TicketPaid IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Discount WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Code = @Code AND IsDeleted = 0 AND Id <> ISNULL(@Id, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @TicketPaid = 0 OR (@OfferType = 2 AND @Value >= @TicketPrice)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -12 AS Result;
                RETURN;
            END

            -- The ticket numbers as ranges: all (offer 1, or applies to all), a list (one row per distinct number) or one range "a-b".
            IF @OfferType = 1 OR @AppliesTo = 1
                INSERT INTO @Ranges (FromNumber, ToNumber) VALUES (1, 2147483647);
            ELSE IF @AppliesTo = 2
                INSERT INTO @Ranges (FromNumber, ToNumber)
                SELECT DISTINCT TRY_CAST(s.value AS int), TRY_CAST(s.value AS int) FROM STRING_SPLIT(@TicketNumbers, N',') AS s WHERE TRY_CAST(s.value AS int) >= 1;
            ELSE IF @AppliesTo = 3
                INSERT INTO @Ranges (FromNumber, ToNumber)
                SELECT TRY_CAST(LEFT(@TicketNumbers, CHARINDEX(N'-', @TicketNumbers) - 1) AS int), TRY_CAST(SUBSTRING(@TicketNumbers, CHARINDEX(N'-', @TicketNumbers) + 1, 10) AS int)
                WHERE CHARINDEX(N'-', @TicketNumbers) > 1;

            IF @AppliesTo IN (2, 3) AND @TicketQuantity > 0 AND EXISTS (SELECT 1 FROM @Ranges WHERE ToNumber > @TicketQuantity)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -13 AS Result;
                RETURN;
            END

            -- A ticket number has at most one live discount of its ticket (whatever the validity): the ranges of the other live discounts must not meet these.
            IF EXISTS (SELECT 1
                       FROM Event.Discount AS d
                       INNER JOIN Event.DiscountRange AS x ON x.DiscountId = d.Id
                       INNER JOIN @Ranges AS r ON x.FromNumber <= r.ToNumber AND r.FromNumber <= x.ToNumber
                       WHERE d.TicketId = @TicketId AND d.IsDeleted = 0 AND d.Id <> ISNULL(@Id, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -11 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.Discount (EventId, TicketId, Code, OfferType, BuyQuantity, GetQuantity, Value, AppliesTo, TicketNumbers, ValidFrom, ValidTo, UsageLimit, CreatedBy)
                VALUES (@EventId, @TicketId, @Code, @OfferType, @BuyQuantity, @GetQuantity, @Value, @AppliesTo, @TicketNumbers, @ValidFrom, @ValidTo, @UsageLimit, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.Discount
                SET TicketId = @TicketId, Code = @Code, OfferType = @OfferType, BuyQuantity = @BuyQuantity, GetQuantity = @GetQuantity, Value = @Value, AppliesTo = @AppliesTo,
                    TicketNumbers = @TicketNumbers, ValidFrom = @ValidFrom, ValidTo = @ValidTo, UsageLimit = @UsageLimit, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
                DELETE FROM Event.DiscountRange WHERE DiscountId = @Id;
                SET @NewId = @Id;
            END

            INSERT INTO Event.DiscountRange (DiscountId, FromNumber, ToNumber) SELECT @NewId, r.FromNumber, r.ToNumber FROM @Ranges AS r;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 1 THEN @NewId ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Discount_EventId_Code%'
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            UPDATE Event.Discount SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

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
        SELECT d.Id, d.Code, d.TicketId, sd.Name AS TicketName, CAST(d.OfferType AS int) AS OfferType, CAST(d.BuyQuantity AS int) AS BuyQuantity,
               CAST(d.GetQuantity AS int) AS GetQuantity, d.Value, CAST(d.AppliesTo AS int) AS AppliesTo, d.TicketNumbers,
               CONVERT(char(10), d.ValidFrom, 23) AS ValidFrom, CONVERT(char(10), d.ValidTo, 23) AS ValidTo, d.UsageLimit
        FROM Event.Discount AS d
        INNER JOIN Event.Ticket AS t ON t.Id = d.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE d.Id = @Id AND d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.DiscountsEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        -- One statement per direction, so each reads UX_Discount_EventId_Code in its order (no sort operator); the code is unique among the live discounts of the
        -- event, so it is its own tie-breaker. The page rows are joined to their ticket and its type by primary key for the ticket name.
        IF @SortDescending = 1
            SELECT p.Id, p.Code, p.TicketId, sd.Name AS TicketName, CAST(p.OfferType AS int) AS OfferType, CAST(p.BuyQuantity AS int) AS BuyQuantity,
                   CAST(p.GetQuantity AS int) AS GetQuantity, p.Value, CAST(p.AppliesTo AS int) AS AppliesTo, p.TicketNumbers,
                   CONVERT(char(10), p.ValidFrom, 23) AS ValidFrom, CONVERT(char(10), p.ValidTo, 23) AS ValidTo, p.UsageLimit
            FROM (SELECT d.Id, d.Code, d.TicketId, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.AppliesTo, d.TicketNumbers, d.ValidFrom, d.ValidTo, d.UsageLimit
                  FROM Event.Discount AS d
                  WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR d.Code LIKE @Search + N'%')
                  ORDER BY d.Code DESC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Ticket AS t ON t.Id = p.TicketId
            INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
            ORDER BY p.Code DESC
            OPTION (RECOMPILE);
        ELSE
            SELECT p.Id, p.Code, p.TicketId, sd.Name AS TicketName, CAST(p.OfferType AS int) AS OfferType, CAST(p.BuyQuantity AS int) AS BuyQuantity,
                   CAST(p.GetQuantity AS int) AS GetQuantity, p.Value, CAST(p.AppliesTo AS int) AS AppliesTo, p.TicketNumbers,
                   CONVERT(char(10), p.ValidFrom, 23) AS ValidFrom, CONVERT(char(10), p.ValidTo, 23) AS ValidTo, p.UsageLimit
            FROM (SELECT d.Id, d.Code, d.TicketId, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.AppliesTo, d.TicketNumbers, d.ValidFrom, d.ValidTo, d.UsageLimit
                  FROM Event.Discount AS d
                  WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR d.Code LIKE @Search + N'%')
                  ORDER BY d.Code ASC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Ticket AS t ON t.Id = p.TicketId
            INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
            ORDER BY p.Code ASC
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Discount AS d
        WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1 AND (@Search IS NULL OR d.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- ticket options of the discount form: the live tickets of the event (at most 50)
    BEGIN
        SELECT t.Id, sd.Name, t.IsPaid, t.Price, t.Quantity
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1
        ORDER BY sd.Name, t.Id;
    END
    ELSE IF @ActionId = 7   -- price preview of one order of a ticket
    BEGIN
        SELECT @TicketName = sd.Name, @TicketPrice = t.Price, @MinPerOrder = t.MinPerOrder, @MaxPerOrder = t.MaxPerOrder, @TimeZoneId = e.TimeZoneId,
               @DiscountsOn = CAST(ISNULL(st.DiscountsEnabled, 1) AS bit)
        FROM dbo.Event AS e
        INNER JOIN Event.Ticket AS t ON t.EventId = e.Id
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0 AND t.Id = @TicketId AND t.IsDeleted = 0;

        IF @TicketName IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @Quantity < @MinPerOrder OR @Quantity > @MaxPerOrder
        BEGIN
            SELECT -14 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity;
            RETURN;
        END

        SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);

        WITH Numbers AS
        (
            -- 1 to @Quantity (at most 100, the largest tickets per order): ten by ten constant rows, no table read
            SELECT TOP (@Quantity) CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS int) AS Number
            FROM (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS a (Digit) CROSS JOIN (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS b (Digit)
        ),
        Live AS
        (
            SELECT d.Id, d.Code, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.UsageLimit
            FROM Event.Discount AS d
            WHERE d.TicketId = @TicketId AND d.IsDeleted = 0 AND @DiscountsOn = 1 AND @TicketPrice > 0
              AND (d.ValidFrom IS NULL OR d.ValidFrom <= @Today) AND (d.ValidTo IS NULL OR d.ValidTo >= @Today)
        ),
        PerTicket AS    -- offers 2 and 3: the discount of each ticket number of the order, numbered per discount for the usage limit
        (
            SELECT l.Id, l.Code, l.UsageLimit,
                   CASE WHEN l.OfferType = 2 THEN CASE WHEN l.Value < @TicketPrice THEN l.Value ELSE @TicketPrice END ELSE ROUND(@TicketPrice * l.Value / 100, 2) END AS Amount,
                   ROW_NUMBER() OVER (PARTITION BY l.Id ORDER BY n.Number) AS Used
            FROM Numbers AS n
            INNER JOIN Event.DiscountRange AS r ON n.Number BETWEEN r.FromNumber AND r.ToNumber
            INNER JOIN Live AS l ON l.Id = r.DiscountId
            WHERE l.OfferType IN (2, 3)
        ),
        Applied AS
        (
            SELECT p.Code, SUM(p.Amount) AS Amount FROM PerTicket AS p WHERE p.UsageLimit IS NULL OR p.Used <= p.UsageLimit GROUP BY p.Id, p.Code
            UNION ALL
            -- offer 1: of every BuyQuantity + GetQuantity tickets of the order, GetQuantity are free (at most UsageLimit free tickets)
            SELECT l.Code, @TicketPrice * CASE WHEN l.UsageLimit < (@Quantity / (l.BuyQuantity + l.GetQuantity)) * l.GetQuantity THEN l.UsageLimit
                                               ELSE (@Quantity / (l.BuyQuantity + l.GetQuantity)) * l.GetQuantity END
            FROM Live AS l
            WHERE l.OfferType = 1
        )
        SELECT 1 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity, @TicketPrice * @Quantity AS TicketAmount,
               CAST(ISNULL(SUM(a.Amount), 0) AS decimal(18, 2)) AS DiscountAmount, CAST(@TicketPrice * @Quantity - ISNULL(SUM(a.Amount), 0) AS decimal(18, 2)) AS TotalAmount,
               STRING_AGG(a.Code, N', ') WITHIN GROUP (ORDER BY a.Code) AS DiscountCodes
        FROM Applied AS a
        WHERE a.Amount > 0;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- =====================================================================================================================================
-- From 090_Event_Registration.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
-- Event phase 4 (Ticketing and Registration Setup), part 3: the registration settings and the registration form (custom questions) of an event. Tables
-- Event.RegistrationSetting, Event.RegistrationForm and Event.RegistrationQuestion, procedures Event.usp_RegistrationSetting_Manage and
-- Event.usp_RegistrationForm_Manage. Replaces the legacy procedures [EMS].[SaveRegistrationSettings] (1 get, 2 save), [EMS].[SaveCustomQuestions] and
-- [EMS].[GetCustomQuestions] (1 get, 2 delete), whose bodies are not available: the rules are re-specified from the callers (EMS_SettingsController,
-- EMS_RegistrationController, registration.js, RegistrationSettings.cshtml, CreateRegistrationForm.cshtml) and recorded as decisions of
-- .claude/phases/Event/phase-4-ticketing-and-registration-setup/PHASE.md (P4-13 to P4-17).
-- Registration settings (one row per event, none = registration off): enabled, the registration period (StartDate, EndDate: dates of the event's time zone, the end
-- no later than the event's end date; both NULL when registration is off, as the legacy cleared them) and the most registrations (0 = no limit, at most 99,999).
-- Registration form: a title (100) and a description (150) and at most 30 questions (the validator), each a field name (100, unique in the form), an input type
-- (1 text, 2 radio button, 3 dropdown, 4 date), the input values of a radio button or dropdown (a comma separated list, NULL otherwise), required or not, and the
-- order of the form. The form is saved whole (the questions not sent are removed); one question can also be deleted. No answer exists before phase 5, so a question
-- is deleted for good (phase 5 adds the rule that a question with answers is kept).
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (one result set, one row: Result): 1 done, 0 the event (or the question) is not found in the parish, -2 a question sent with an id is not a question
-- of the event, -5 the registration period ends after the event's end date, -6 the event is Completed, -9 the Registration Form module of the event is switched off
-- (the form only; the registration settings have no module switch, as the legacy menu).
-- Every write first locks the event row (UPDLOCK) and checks, in this order: event of the parish (0), Completed (-6), module on (-9, the form only).
-- Event.usp_RegistrationSetting_Manage @ActionId, in ascending order with no gaps:
--   1 = get (DefaultNumber.One)             one row: EventName, IsCompleted, EventStartDate, EventEndDate (yyyy-MM-dd, the event's time zone), IsRegistrationEnabled,
--                                           StartDate, EndDate, MaxRegistrations (the defaults when there is no row); no row when the event is not of the parish
--   2 = save (Two)                          insert or update the row; Result 1, or 0 / -5 / -6
-- Event.usp_RegistrationForm_Manage @ActionId, in ascending order with no gaps:
--   1 = get (DefaultNumber.One)             two result sets: the header (EventName, IsCompleted, IsModuleEnabled, Title, Description; no row when the event is not of the
--                                           parish), then the questions in their order (Id, Label, InputType, Options, IsRequired, SortOrder)
--   2 = save (Two)                          the title, the description and the questions (@Questions: a JSON array of Id, Label, InputType, Options, IsRequired in the
--                                           order of the form; Id 0 = a new question); Result 1, or 0 / -2 / -6 / -9
--   3 = delete a question (Three)           Result 1, or 0 / -6 / -9
-- Indexes: PK_RegistrationSetting (EventId), PK_RegistrationForm (EventId), IX_RegistrationQuestion_EventId_SortOrder (EventId, SortOrder, Id) covering the form.
-- The form holds at most 30 questions, so every read is bounded.
-- Writes: SET XACT_ABORT ON, one transaction. Depends on: 082_dbo_Event.sql, 083_Event_Event.sql. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-13, scratch database CcEventScratch): every read is bounded (one settings row by its primary key; one form row by its primary key and at most
-- 30 questions by a seek of IX_RegistrationQuestion_EventId_SortOrder in order), so no list needs paging; the hand tests read the same seeks.

IF OBJECT_ID(N'Event.RegistrationSetting', N'U') IS NULL
BEGIN
    CREATE TABLE Event.RegistrationSetting
    (
        EventId               int          NOT NULL,
        IsRegistrationEnabled bit          NOT NULL CONSTRAINT DF_RegistrationSetting_IsRegistrationEnabled DEFAULT (0),
        StartDate             date         NULL,
        EndDate               date         NULL,
        MaxRegistrations      int          NOT NULL CONSTRAINT DF_RegistrationSetting_MaxRegistrations DEFAULT (0),
        CreatedBy             int          NULL,
        CreatedAt             datetime2(3) NOT NULL CONSTRAINT DF_RegistrationSetting_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy             int          NULL,
        UpdatedAt             datetime2(3) NULL,
        CONSTRAINT PK_RegistrationSetting PRIMARY KEY CLUSTERED (EventId),
        CONSTRAINT FK_RegistrationSetting_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_RegistrationSetting_Period CHECK ((IsRegistrationEnabled = 0 AND StartDate IS NULL AND EndDate IS NULL)
                                                       OR (IsRegistrationEnabled = 1 AND StartDate IS NOT NULL AND EndDate >= StartDate)),
        CONSTRAINT CK_RegistrationSetting_MaxRegistrations CHECK (MaxRegistrations BETWEEN 0 AND 99999)
    );
END
GO

IF OBJECT_ID(N'Event.RegistrationForm', N'U') IS NULL
BEGIN
    CREATE TABLE Event.RegistrationForm
    (
        EventId     int           NOT NULL,
        Title       nvarchar(100) NULL,
        Description nvarchar(150) NULL,
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_RegistrationForm_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_RegistrationForm PRIMARY KEY CLUSTERED (EventId),
        CONSTRAINT FK_RegistrationForm_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id)
    );
END
GO

IF OBJECT_ID(N'Event.RegistrationQuestion', N'U') IS NULL
BEGIN
    CREATE TABLE Event.RegistrationQuestion
    (
        Id         int            IDENTITY (1, 1) NOT NULL,
        EventId    int            NOT NULL,
        Label      nvarchar(100)  NOT NULL,
        InputType  tinyint        NOT NULL,
        Options    nvarchar(1000) NULL,
        IsRequired bit            NOT NULL,
        SortOrder  smallint       NOT NULL,
        CreatedBy  int            NULL,
        CreatedAt  datetime2(3)   NOT NULL CONSTRAINT DF_RegistrationQuestion_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy  int            NULL,
        UpdatedAt  datetime2(3)   NULL,
        CONSTRAINT PK_RegistrationQuestion PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_RegistrationQuestion_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_RegistrationQuestion_InputType CHECK ((InputType IN (1, 4) AND Options IS NULL) OR (InputType IN (2, 3) AND Options IS NOT NULL))
    );
    CREATE INDEX IX_RegistrationQuestion_EventId_SortOrder ON Event.RegistrationQuestion (EventId, SortOrder, Id) INCLUDE (Label, InputType, Options, IsRequired);
END
GO

CREATE OR ALTER PROCEDURE Event.usp_RegistrationSetting_Manage
    @ActionId              int,
    @ParishId              int  = NULL,
    @UserId                int  = NULL,
    @EventId               int  = NULL,
    @IsRegistrationEnabled bit  = NULL,
    @StartDate             date = NULL,
    @EndDate               date = NULL,
    @MaxRegistrations      int  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @EventEndDate date;

    IF @ActionId = 1        -- get
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventStartDate,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventEndDate,
               CAST(ISNULL(r.IsRegistrationEnabled, 0) AS bit) AS IsRegistrationEnabled, CONVERT(char(10), r.StartDate, 23) AS StartDate,
               CONVERT(char(10), r.EndDate, 23) AS EndDate, ISNULL(r.MaxRegistrations, 0) AS MaxRegistrations
        FROM dbo.Event AS e
        LEFT JOIN Event.RegistrationSetting AS r ON r.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;
    END
    ELSE IF @ActionId = 2   -- save: insert or update the one row of the event
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Found = 1, @EventEndDate = CAST(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS date)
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

            -- Registration off clears the period (the legacy page did the same); on, the period ends no later than the event's end date.
            SET @StartDate = CASE WHEN @IsRegistrationEnabled = 1 THEN @StartDate END;
            SET @EndDate = CASE WHEN @IsRegistrationEnabled = 1 THEN @EndDate END;
            IF @IsRegistrationEnabled = 1 AND @EndDate > @EventEndDate
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.RegistrationSetting WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId)
                UPDATE Event.RegistrationSetting
                SET IsRegistrationEnabled = @IsRegistrationEnabled, StartDate = @StartDate, EndDate = @EndDate, MaxRegistrations = @MaxRegistrations,
                    UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE EventId = @EventId;
            ELSE
                INSERT INTO Event.RegistrationSetting (EventId, IsRegistrationEnabled, StartDate, EndDate, MaxRegistrations, CreatedBy)
                VALUES (@EventId, @IsRegistrationEnabled, @StartDate, @EndDate, @MaxRegistrations, @UserId);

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

CREATE OR ALTER PROCEDURE Event.usp_RegistrationForm_Manage
    @ActionId    int,
    @ParishId    int            = NULL,
    @UserId      int            = NULL,
    @EventId     int            = NULL,
    @Id          int            = NULL,
    @Title       nvarchar(100)  = NULL,
    @Description nvarchar(150)  = NULL,
    @Questions   nvarchar(max)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @Rows int;
    DECLARE @Form TABLE (Id int NOT NULL, Label nvarchar(100) NOT NULL, InputType tinyint NOT NULL, Options nvarchar(1000) NULL, IsRequired bit NOT NULL, SortOrder smallint NOT NULL);

    SET @Title = NULLIF(LTRIM(RTRIM(@Title)), N'');
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');

    -- The write guard of ActionIds 2 and 3: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    IF @ActionId IN (2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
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
    END

    IF @ActionId = 1        -- get: the header, then the questions in their order (two result sets)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.RegistrationFormEnabled, 1) AS bit) AS IsModuleEnabled, f.Title, f.Description
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        LEFT JOIN Event.RegistrationForm AS f ON f.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT q.Id, q.Label, CAST(q.InputType AS int) AS InputType, q.Options, q.IsRequired, CAST(q.SortOrder AS int) AS SortOrder
        FROM Event.RegistrationQuestion AS q
        WHERE q.EventId = @EventId AND EXISTS (SELECT 1 FROM dbo.Event AS e WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0)
        ORDER BY q.SortOrder, q.Id;
    END
    ELSE IF @ActionId = 2   -- save the whole form: the header, the questions sent (in their order), the questions not sent removed
    BEGIN
        BEGIN TRY
            -- The questions of the JSON array; the position in the array is the order of the form. Only the fields of the input type are kept.
            INSERT INTO @Form (Id, Label, InputType, Options, IsRequired, SortOrder)
            SELECT ISNULL(q.Id, 0), LTRIM(RTRIM(q.Label)), q.InputType, CASE WHEN q.InputType IN (2, 3) THEN LTRIM(RTRIM(q.Options)) END, ISNULL(q.IsRequired, 0),
                   CAST(j.[key] AS smallint) + 1
            FROM OPENJSON(ISNULL(@Questions, N'[]')) AS j
            CROSS APPLY OPENJSON(j.value) WITH (Id int '$.Id', Label nvarchar(100) '$.Label', InputType tinyint '$.InputType', Options nvarchar(1000) '$.Options',
                                                IsRequired bit '$.IsRequired') AS q;

            IF EXISTS (SELECT 1 FROM @Form AS f WHERE f.Id > 0 AND NOT EXISTS (SELECT 1 FROM Event.RegistrationQuestion AS q WHERE q.Id = f.Id AND q.EventId = @EventId))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.RegistrationForm WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId)
                UPDATE Event.RegistrationForm SET Title = @Title, Description = @Description, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE EventId = @EventId;
            ELSE
                INSERT INTO Event.RegistrationForm (EventId, Title, Description, CreatedBy) VALUES (@EventId, @Title, @Description, @UserId);

            DELETE q
            FROM Event.RegistrationQuestion AS q
            WHERE q.EventId = @EventId AND NOT EXISTS (SELECT 1 FROM @Form AS f WHERE f.Id = q.Id);

            UPDATE q
            SET Label = f.Label, InputType = f.InputType, Options = f.Options, IsRequired = f.IsRequired, SortOrder = f.SortOrder, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Event.RegistrationQuestion AS q
            INNER JOIN @Form AS f ON f.Id = q.Id
            WHERE q.EventId = @EventId;

            INSERT INTO Event.RegistrationQuestion (EventId, Label, InputType, Options, IsRequired, SortOrder, CreatedBy)
            SELECT @EventId, f.Label, f.InputType, f.Options, f.IsRequired, f.SortOrder, @UserId
            FROM @Form AS f
            WHERE f.Id = 0
            ORDER BY f.SortOrder;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete one question
    BEGIN
        BEGIN TRY
            DELETE FROM Event.RegistrationQuestion WHERE Id = @Id AND EventId = @EventId;
            SET @Rows = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @Rows = 0 THEN 0 ELSE 1 END AS Result;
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

-- =====================================================================================================================================
-- From 091_Event_Invitation.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
-- Event phase 4 (Ticketing and Registration Setup), part 4: the e-mail invitations of an event and the event header of the marketing (share) page. Tables
-- Event.Invitation and Event.InvitationRecipient, procedure Event.usp_Invitation_Manage. Replaces the legacy procedure [EMS].[SaveSendInvitation] (1 get, 2 save),
-- whose body is not available: the rules are re-specified from the callers (EMS_SendInvitationsController, sent-invitations.js, SendInvitations.cshtml,
-- Marketing.cshtml) and recorded as decisions of .claude/phases/Event/phase-4-ticketing-and-registration-setup/PHASE.md (P4-18 to P4-22).
-- An invitation is a subject (150), a message (2000, optional) and 1 to 50 recipients (the validator); each recipient row keeps its e-mail, its status (1 Not Sent,
-- 2 Sent) and when it was sent. Mail sending is off (SMTPMailConfig:SendMailFlag = 0, decision EV8): the invitation is stored with every recipient Not Sent and the
-- service marks the recipients the shared mail service did send (ActionId 2). An e-mail is invited to an event at most once (the legacy page refused an address of
-- the "Invitation already sent to" list).
-- The parish and the user are ALWAYS @ParishId / @UserId from the token; an event of another parish is "not found" (0), never data.
-- Result codes (one result set, one row: Result): > 0 the new invitation id, 1 done, 0 the event is not found in the parish, -1 a recipient is already invited to the
-- event, -6 the event is Completed (the legacy hid the Promotions menu of a Completed event).
-- Event.usp_Invitation_Manage @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)          @Subject, @Message, @Recipients (the e-mails, comma separated); locks the event row (UPDLOCK); Result = the new id, or 0 / -1 / -6
--   2 = mark sent (Two)                     @Id (the invitation), @Recipients (the e-mails the mail service sent); Result = the rows marked (0 when the invitation is not of
--                                           the event of the parish)
--   3 = list (Three)                        three result sets: the event header (EventName, IsCompleted, IsModuleEnabled = 1: no module switch; no row when the event is
--                                           not of the parish), one page of the recipients (prefix search on the e-mail; sort createdAt (newest first, the default) or
--                                           email), the total count
--   4 = share header (Four)                 one row: EventName, IsCompleted; no row when the event is not of the parish (the share links are built by the service)
-- Indexes: UX_InvitationRecipient_EventId_Email (EventId, Email) (the once-per-event rule, the e-mail sort and the prefix search), IX_InvitationRecipient_EventId_Id
-- (EventId, Id) (newest first), both covering the list; IX_InvitationRecipient_InvitationId and IX_Invitation_EventId (the foreign keys).
-- Writes: SET XACT_ABORT ON, one transaction, UPDLOCK + HOLDLOCK on the once-per-event check, the unique-index errors 2601 / 2627 answered -1.
-- Depends on: 082_dbo_Event.sql, 083_Event_Event.sql. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-13, scratch database CcEventScratch, 100,000 recipients of one event plus 3 of another, inserted inside a transaction that was rolled back;
-- SET STATISTICS IO ON, actual plans):
--   ActionId 3, default (newest first), page 1:   InvitationRecipient 3 reads (Index Seek IX_InvitationRecipient_EventId_Id ORDERED BACKWARD + Top, no Sort),
--                                                 Invitation 20 (10 primary-key seeks); total count 704 reads (seek of the event range).
--   createdAt ascending / email ascending / email descending, page 1: 3 reads each (IX_..._EventId_Id forward, UX_..._EventId_Email forward / backward), no Sort.
--   search "r00012" (10 matches):                 page 4 reads, count 4 reads (range seek of UX_InvitationRecipient_EventId_Email).
--   last page (10,000):                           700 reads (the index read to the offset), count 704.
--   another event (3 recipients):                 page 3, count 3 reads.

IF OBJECT_ID(N'Event.Invitation', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Invitation
    (
        Id        int            IDENTITY (1, 1) NOT NULL,
        EventId   int            NOT NULL,
        Subject   nvarchar(150)  NOT NULL,
        Message   nvarchar(2000) NULL,
        CreatedBy int            NULL,
        CreatedAt datetime2(3)   NOT NULL CONSTRAINT DF_Invitation_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Invitation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Invitation_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id)
    );
    CREATE INDEX IX_Invitation_EventId ON Event.Invitation (EventId);
END
GO

IF OBJECT_ID(N'Event.InvitationRecipient', N'U') IS NULL
BEGIN
    CREATE TABLE Event.InvitationRecipient
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        InvitationId int           NOT NULL,
        EventId      int           NOT NULL,
        Email        nvarchar(255) NOT NULL,
        Status       tinyint       NOT NULL CONSTRAINT DF_InvitationRecipient_Status DEFAULT (1),
        SentAt       datetime2(3)  NULL,
        CONSTRAINT PK_InvitationRecipient PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_InvitationRecipient_Invitation FOREIGN KEY (InvitationId) REFERENCES Event.Invitation (Id),
        CONSTRAINT FK_InvitationRecipient_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_InvitationRecipient_Status CHECK (Status IN (1, 2))
    );
    CREATE UNIQUE INDEX UX_InvitationRecipient_EventId_Email ON Event.InvitationRecipient (EventId, Email) INCLUDE (InvitationId, Status, SentAt);
    CREATE INDEX IX_InvitationRecipient_EventId_Id ON Event.InvitationRecipient (EventId, Id) INCLUDE (InvitationId, Email, Status, SentAt);
    CREATE INDEX IX_InvitationRecipient_InvitationId ON Event.InvitationRecipient (InvitationId);
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Invitation_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @Subject        nvarchar(150)  = NULL,
    @Message        nvarchar(2000) = NULL,
    @Recipients     nvarchar(max)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;
    DECLARE @List TABLE (Email nvarchar(255) NOT NULL PRIMARY KEY);

    SET @Subject = LTRIM(RTRIM(@Subject));
    SET @Message = NULLIF(LTRIM(RTRIM(@Message)), N'');
    IF @ActionId IN (1, 2)
        INSERT INTO @List (Email)
        SELECT DISTINCT CAST(LTRIM(RTRIM(s.value)) AS nvarchar(255)) FROM STRING_SPLIT(@Recipients, N',') AS s WHERE LTRIM(RTRIM(s.value)) <> N'';

    IF @ActionId = 1        -- insert the invitation and its recipients (all Not Sent)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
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

            IF EXISTS (SELECT 1 FROM Event.InvitationRecipient AS r WITH (UPDLOCK, HOLDLOCK) INNER JOIN @List AS l ON l.Email = r.Email WHERE r.EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO Event.Invitation (EventId, Subject, Message, CreatedBy) VALUES (@EventId, @Subject, @Message, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Event.InvitationRecipient (InvitationId, EventId, Email) SELECT @NewId, @EventId, l.Email FROM @List AS l;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- mark the recipients the mail service sent
    BEGIN
        UPDATE r
        SET Status = 2, SentAt = SYSUTCDATETIME()
        FROM Event.InvitationRecipient AS r
        INNER JOIN @List AS l ON l.Email = r.Email
        WHERE r.InvitationId = @Id AND r.EventId = @EventId
          AND EXISTS (SELECT 1 FROM dbo.Event AS e WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0);

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 3   -- list: the event header, one page of the recipients, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(1 AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

        -- One statement per sort and direction, so each reads one index in its order (no sort operator); the page rows are joined to their invitation by its
        -- primary key for the subject and the date. An unknown sort falls back to the newest first.
        IF @SortBy = N'email' AND @SortDescending = 1
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR r.Email LIKE @Search + N'%')
                  ORDER BY r.Email DESC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Email DESC
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'email'
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR r.Email LIKE @Search + N'%')
                  ORDER BY r.Email ASC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Email ASC
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'createdAt' AND @SortDescending = 0
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR r.Email LIKE @Search + N'%')
                  ORDER BY r.Id ASC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Id ASC
            OPTION (RECOMPILE);
        ELSE
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR r.Email LIKE @Search + N'%')
                  ORDER BY r.Id DESC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Id DESC
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.InvitationRecipient AS r
        WHERE r.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR r.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 4   -- the event header of the share page
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted
        FROM dbo.Event AS e
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
