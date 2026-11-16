-- Event phase 6 (Attendees, Check-In and Badges) on the legacy Event/Donor database optionccom_ed (owner decision 2026-11-16). Run ONLY against optionccom_ed,
-- after 104 to 111. The text of 096_Event_Attendee_Staff.sql (the staff-booking changes of Event.Booking and Event.Attendee, Event.usp_Booking_Manage re-created
-- with the staff orders count, Event.usp_Attendee_Manage) and 097_Event_Badge.sql (Event.BadgeTemplate with its two system templates, Event.usp_Badge_Manage), with
-- only these changes (read the headers below for the rules, ActionIds and plan checks):
--   * the tenant column of dbo.Event is OrgId (script 107): every "event of the parish" check reads dbo.Event.OrgId; every procedure keeps its parameter
--     @ParishId, which carries the organisation id, so the Event API is unchanged;
--   * the menu and rights block of 096 (the features 28 Attendees, 29 Check-In and 30 Badges, the section headers 37 and 38, the order of the menu, the default
--     rights of the roles) is left out: script 106 already wrote the final menu on optionccom_ed, and every active page is Read/Write for the organiser there
--     (script 104); there is no Event.ModuleRight table;
--   * nothing here reads a user table. The badge people are the attendees and the speakers (Event.Speaker, script 108).
-- usp_Booking_Manage is re-created here from the version of script 111 plus the one change of 096 (the staff orders total count): run this script after 111,
-- and run it again after any run of 111 (which re-creates the older text of the procedure).
-- Never run 096 or 097 on optionccom_ed, and never run this script on a database built from 001 to 103. Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

-- =====================================================================================================================================
-- From 096_Event_Attendee_Staff.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
-- Event phase 6 (Attendees, Check-in and Badges), part 1: the attendees of an event (list, view, staff add and edit, delete, import, check-in, import template), the staff
-- booking behind an attendee that no participant booked, and the three menu features Attendees (28), Check-In (29) and Badges (30). Replaces the legacy procedures
-- [EMS].[GetAttendeesDetails], [EMS].[GetManageAttendeesDetails], [EMS].[GetAttendeesDetailsById], [EMS].[DeleteAttendees], [EMS].[SetCheckin], [EMS].[ImportAttendees]
-- and [EMS].[SaveEventRegistrationDetails], whose bodies are not available: the rules are re-specified from the callers and recorded as decisions of
-- .claude/phases/Event/phase-6-attendees-check-in-and-badges/PHASE.md (P6-1 to P6-7).
-- Changes to the tables of script 093 (all re-runnable, no applied script is edited):
--   Event.Booking.ParticipantId becomes NULL (a staff booking has no participant); Source tinyint NOT NULL DEFAULT 1 (1 participant, 2 staff add, 3 import, CK_Booking_Source);
--   CreatedBy int NULL (the staff user of a staff booking); CK_Booking_ParticipantSource (source 1 has a participant, source 2 and 3 have none).
--   Event.Attendee.CheckedInAt datetime2(3) NULL and CheckedInBy int NULL (stamped by the server, P6-6).
--   IX_Booking_EventId_Id is re-created with Source in its INCLUDE list (DROP_EXISTING) so the staff orders count of usp_Booking_Manage ActionId 5 stays a covering seek.
-- usp_Booking_Manage is re-created below from the text of script 093 with ONE change: the ActionId 5 total count adds "b.Source = 1", because the staff orders page lists
-- the bookings of participants only (a staff booking is not an order, P6-2). The page rows already excluded staff bookings (INNER JOIN Event.Participant); without the
-- change the count would have included them. ActionIds 1 to 4 are unchanged and keep working with a NULL ParticipantId: the sold count and the capacity checks count the
-- attendees of bookings that are not Cancelled whoever booked them; "my bookings" and "my booking" filter on the participant (a NULL never matches).
-- Event.ModuleFeature: 28 Attendees (/attendees), 29 Check-In (/check-in), 30 Badges (/badges) and the section headers 37 Registrations and 38 During & After Event; the
-- SortOrder of the whole menu is restated so the new entries sit after Photo Gallery. Default rights (OrgId NULL) as script 078: Read/Write for the roles 1 Admin,
-- 6 Pastor, 7 Staff, 11 Associate Pastor and 12 Assistant Pastor on every new page; nothing for the other roles until a parish grants it.
-- Event.usp_Attendee_Manage @ActionId, in ascending order with no gaps (DefaultNumber in the repository). Every action is limited to the events of @ParishId:
--   1 = list (One)              header (EventName, IsCompleted; no row when the event is not of the parish), one page, the total count. Filters @TicketId, @IsPaid (the ticket
--                               is paid), @CheckedIn (1 checked in, 0 not); @Search = prefix of the first name, the last name, the e-mail or the attendee code; @SortBy name
--                               (default: last name, first name), ticket, email, checkedInAt; the attendees of Cancelled bookings are not listed
--   2 = by id (Two)             five result sets: header (EventName, IsCompleted), the attendee (none for @Id = 0 or an unknown id), its answers, the questions of the event,
--                               the live tickets of the event (the blank add form is @Id = 0)
--   3 = add (Three)             staff booking with one item and one attendee. @TicketId, @FirstName, @LastName, @Email, @Answers JSON [{"QuestionId":31,"Answer":".."}], @UserId;
--                               Result = the new attendee id, or 0 the event is not found, -6 Completed, -16 the ticket is not a live ticket of the event, -17 sold out (the ticket
--                               quantity, the event's participants or the max registrations), -18 a required answer is missing, -19 an answer is not valid
--   4 = update (Four)           @Id, @FirstName, @LastName, @Email, @Answers; Result 1, or 0, -6, -18, -19
--   5 = delete (Five)           @Id; Result 1, or 0, -6, -14 the attendee belongs to a participant booking, -15 the attendee is checked in; the empty staff booking goes with the last attendee
--   6 = import (Six)            @Rows JSON [{"Row":2,"TicketId":7,"FirstName":"..","LastName":"..","Email":"..","Answers":[{"QuestionId":31,"Answer":".."}]}], @UserId; two result
--                               sets: one row (Result = the number of attendees imported, DuplicateEmails, or 0, -6, -17, -18, -19, -22 a row is wrong), then the rows of the error
--                               (Row, Message; only after -22). All rows or none.
--   7 = check in (Seven)        @Code (the attendee code of this event, any letter case) or, when @Code is NULL, @Id; @UserId. One row: Result (1, or 0 not found, -6, -15 already
--                               checked in) and the attendee columns (NULL when not found; also given for -15 so the screen can say who and when)
--   8 = undo check-in (Eight)   @Id; one row as ActionId 7: Result 1, or 0, -6, -21 not checked in
--   9 = import template (Nine)  three result sets: header (EventName, IsCompleted), the live tickets (Id, Name, IsPaid), the questions (Id, Label, InputType, Options, IsRequired, SortOrder)
-- Indexes: IX_Attendee_EventId_CheckedInAt (EventId, CheckedInAt) INCLUDE (TicketId): the check-in status filter and its count; IX_Attendee_EventId_LastName (EventId, LastName,
-- FirstName) INCLUDE (TicketId, CheckedInAt): the default order with the ticket and check-in filters, and the last name prefix; IX_Attendee_EventId_FirstName (EventId, FirstName); IX_Attendee_EventId_Email (EventId, Email) filtered on Email IS NOT NULL;
-- UX_Attendee_AttendeeCode (script 093): check-in by code; UX_Attendee_TicketId_TicketNumber (script 093): the next ticket number.
-- Writes: SET XACT_ABORT ON, one transaction; the event row is locked (UPDLOCK, HOLDLOCK) before the capacity checks as script 093 does; a refusal ends the transaction with COMMIT.
-- Depends on: 078, 082, 083, 088, 090, 092 and 093. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-14, scratch database CcEventScratch, 100,000 attendees of ONE event, each with its own staff booking (source 3) and item, 1,000 of them checked in, inserted
-- inside a transaction that was rolled back; SET STATISTICS IO ON, logical reads of the page query plus the count; the first call of a session also pays about 150 ms of compile):
--   ActionId 1, page 1 (default order):    Attendee 293 (IX_Attendee_EventId_LastName), Booking 377, Ticket and SupportData 30 each for the 10 rows (page ~70 reads, count ~600).
--   ActionId 1, page 2,500 (offset 24,990): Attendee 2,018, Booking 654 (the index is read in order up to the offset; no sort, no lookup).
--   ActionId 1, search last name prefix:   Attendee 333 (one seek per column: last name, first name, e-mail, code); first name prefix "Ann" with 10,000 hits: 935 Attendee reads plus the
--                                          hit table (20,310 reads of the table variable, 230 ms), the worst search; e-mail and code prefix: 333.
--   ActionId 7, check in by code:          Attendee 20 reads in all (UX_Attendee_AttendeeCode seek, one indexed update); the second call (already checked in) 0 reads of the table.
--   ActionId 1, status filter:             not checked in page 1: Attendee 607, Booking 377; checked in page 1 (1,000 rows): Attendee 6,050 and Booking 6,036 (a probe of the booking for
--                                          each of the 1,000 rows, 80 ms); checked in + ticket filter sorted by checkedInAt: the same order of reads.
--   ActionId 1, paid filter:               Attendee 1,860, Booking 377 (first run: 306,574 and 300,030 reads with a probe of Event.Ticket per row; fixed by resolving the tickets that
--                                          match the ticket and paid filters into a short table variable first and seeking with it); sort by e-mail 2,018 (NULL e-mails are not in the
--                                          filtered index, so the event's rows are read and sorted); sort by ticket 2,018 + Booking 654.
--   ActionId 3, add one attendee over 100,000 sold: Attendee 225, Booking 312 (the sold count, as script 093), the other reads 2 to 4 each.
--   Event.usp_Booking_Manage ActionId 5 on this event (no participant booking, 100,000 staff bookings): Booking 1,370 reads, 0 rows (an event with a huge staff import is not an
--                                          orders event; the usual event has few staff bookings).
--   Earlier shape of the procedure: before IX_Attendee_EventId_LastName got TicketId and CheckedInAt in its INCLUDE list the filters needed a key lookup per row (page 2,500 with a
--                                          ticket filter 4,300 reads).

IF COL_LENGTH(N'Event.Booking', N'Source') IS NULL
    ALTER TABLE Event.Booking ADD Source tinyint NOT NULL CONSTRAINT DF_Booking_Source DEFAULT (1);
GO

IF COL_LENGTH(N'Event.Booking', N'CreatedBy') IS NULL
    ALTER TABLE Event.Booking ADD CreatedBy int NULL;
GO

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Event.Booking') AND name = N'ParticipantId' AND is_nullable = 0)
    ALTER TABLE Event.Booking ALTER COLUMN ParticipantId int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'Event.Booking') AND name = N'CK_Booking_Source')
    ALTER TABLE Event.Booking ADD CONSTRAINT CK_Booking_Source CHECK (Source BETWEEN 1 AND 3);
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'Event.Booking') AND name = N'CK_Booking_ParticipantSource')
    ALTER TABLE Event.Booking ADD CONSTRAINT CK_Booking_ParticipantSource CHECK ((Source = 1 AND ParticipantId IS NOT NULL) OR (Source IN (2, 3) AND ParticipantId IS NULL));
GO

IF NOT EXISTS (SELECT 1 FROM sys.index_columns AS ic INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
               INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
               WHERE i.object_id = OBJECT_ID(N'Event.Booking') AND i.name = N'IX_Booking_EventId_Id' AND c.name = N'Source')
    CREATE INDEX IX_Booking_EventId_Id ON Event.Booking (EventId, Id DESC) INCLUDE (Status, TotalAmount, Source) WITH (DROP_EXISTING = ON);
GO

IF COL_LENGTH(N'Event.Attendee', N'CheckedInAt') IS NULL
    ALTER TABLE Event.Attendee ADD CheckedInAt datetime2(3) NULL;
GO

IF COL_LENGTH(N'Event.Attendee', N'CheckedInBy') IS NULL
    ALTER TABLE Event.Attendee ADD CheckedInBy int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Attendee') AND name = N'IX_Attendee_EventId_CheckedInAt')
    CREATE INDEX IX_Attendee_EventId_CheckedInAt ON Event.Attendee (EventId, CheckedInAt) INCLUDE (TicketId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Attendee') AND name = N'IX_Attendee_EventId_LastName')
    CREATE INDEX IX_Attendee_EventId_LastName ON Event.Attendee (EventId, LastName, FirstName) INCLUDE (TicketId, CheckedInAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Attendee') AND name = N'IX_Attendee_EventId_FirstName')
    CREATE INDEX IX_Attendee_EventId_FirstName ON Event.Attendee (EventId, FirstName);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Attendee') AND name = N'IX_Attendee_EventId_Email')
    CREATE INDEX IX_Attendee_EventId_Email ON Event.Attendee (EventId, Email) WHERE Email IS NOT NULL;
GO

-- (The menu block of 096 is left out: script 106 already wrote the final menu on optionccom_ed, features 28 Attendees, 29 Check-In and 30 Badges included; there is no Event.ModuleRight table there.)
GO


-- usp_Booking_Manage of script 093, unchanged except the staff orders total count (ActionId 5): b.Source = 1.
CREATE OR ALTER PROCEDURE Event.usp_Booking_Manage
    @ActionId       int,
    @ParticipantId  int           = NULL,
    @ParishId       int           = NULL,
    @EventId        int           = NULL,
    @BookingId      int           = NULL,
    @Items          nvarchar(max) = NULL,
    @Attendees      nvarchar(max) = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(30)   = NULL,
    @SortDescending bit           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Now datetime2(0) = SYSUTCDATETIME(), @TimeZoneId nvarchar(50), @Today date,
            @Participants int, @MaxRegistrations int, @RegistrationOn bit, @RegistrationStart date, @RegistrationEnd date, @DiscountsOn bit, @Sold int,
            @Ordered int, @NewId int, @Code varchar(12), @Random varbinary(10) = CRYPT_GEN_RANDOM(10), @Total decimal(18, 2), @EventName nvarchar(50);

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    -- The parsed request of ActionIds 1 and 4.
    DECLARE @Lines TABLE (TicketId int NOT NULL PRIMARY KEY, Quantity int NOT NULL, Price decimal(18, 2) NULL, FirstNumber int NULL, ItemId int NULL);
    DECLARE @People TABLE (Ordinal int NOT NULL PRIMARY KEY, AttendeeId int NULL, TicketId int NULL, FirstName nvarchar(50) NOT NULL, LastName nvarchar(50) NOT NULL,
                           Email nvarchar(255) NULL, NewId int NULL);
    DECLARE @Answers TABLE (Ordinal int NOT NULL, QuestionId int NOT NULL, Answer nvarchar(1000) NOT NULL, PRIMARY KEY (Ordinal, QuestionId));

    IF @ActionId IN (1, 4)
    BEGIN
        INSERT INTO @People (Ordinal, AttendeeId, TicketId, FirstName, LastName, Email)
        SELECT CAST(p.[key] AS int), j.AttendeeId, j.TicketId, LTRIM(RTRIM(j.FirstName)), LTRIM(RTRIM(j.LastName)), NULLIF(LTRIM(RTRIM(j.Email)), N'')
        FROM OPENJSON(@Attendees) AS p
        CROSS APPLY OPENJSON(p.value) WITH (AttendeeId int '$.AttendeeId', TicketId int '$.TicketId', FirstName nvarchar(50) '$.FirstName',
                                             LastName nvarchar(50) '$.LastName', Email nvarchar(255) '$.Email') AS j;

        -- blank answers are no answer; a question named twice keeps its first answer
        INSERT INTO @Answers (Ordinal, QuestionId, Answer)
        SELECT x.Ordinal, x.QuestionId, x.Answer
        FROM (SELECT CAST(p.[key] AS int) AS Ordinal, a.QuestionId, LTRIM(RTRIM(a.Answer)) AS Answer,
                     ROW_NUMBER() OVER (PARTITION BY CAST(p.[key] AS int), a.QuestionId ORDER BY CAST(q.[key] AS int)) AS Position
              FROM OPENJSON(@Attendees) AS p
              CROSS APPLY OPENJSON(p.value, '$.Answers') AS q
              CROSS APPLY OPENJSON(q.value) WITH (QuestionId int '$.QuestionId', Answer nvarchar(1000) '$.Answer') AS a
              WHERE a.QuestionId IS NOT NULL AND NULLIF(LTRIM(RTRIM(a.Answer)), N'') IS NOT NULL) AS x
        WHERE x.Position = 1;
    END

    IF @ActionId = 1   -- create a booking
    BEGIN
        INSERT INTO @Lines (TicketId, Quantity)
        SELECT j.TicketId, SUM(j.Quantity)
        FROM OPENJSON(@Items) WITH (TicketId int '$.TicketId', Quantity int '$.Quantity') AS j
        WHERE j.TicketId IS NOT NULL AND j.Quantity > 0
        GROUP BY j.TicketId;

        BEGIN TRANSACTION;

        SELECT @TimeZoneId = e.TimeZoneId, @Participants = d.NumberOfParticipants, @EventName = e.Name, @DiscountsOn = CAST(ISNULL(st.DiscountsEnabled, 1) AS bit),
               @RegistrationOn = ISNULL(rs.IsRegistrationEnabled, 0), @RegistrationStart = rs.StartDate, @RegistrationEnd = rs.EndDate,
               @MaxRegistrations = ISNULL(rs.MaxRegistrations, 0)
        FROM dbo.Event AS e WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        WHERE e.Id = @EventId AND e.IsDeleted = 0;

        IF @TimeZoneId IS NULL
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -6 AS Result;
            RETURN;
        END

        SET @Today = CAST(@Now AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
        IF @RegistrationOn = 0 OR @RegistrationStart IS NULL OR @RegistrationEnd IS NULL OR @Today < @RegistrationStart OR @Today > @RegistrationEnd
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -15 AS Result;
            RETURN;
        END

        -- every line a live ticket of the event on sale now
        IF NOT EXISTS (SELECT 1 FROM @Lines)
           OR EXISTS (SELECT 1 FROM @Lines AS l
                      LEFT JOIN Event.Ticket AS t ON t.Id = l.TicketId AND t.EventId = @EventId AND t.IsDeleted = 0 AND t.SalesStartUtc <= @Now AND t.SalesEndUtc > @Now
                      WHERE t.Id IS NULL)
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -16 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Lines AS l INNER JOIN Event.Ticket AS t ON t.Id = l.TicketId WHERE l.Quantity < t.MinPerOrder OR l.Quantity > t.MaxPerOrder)
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -14 AS Result;
            RETURN;
        END

        -- sold out: the ticket quantity (0 = unlimited), the event's participants, the max registrations (0 = no limit)
        SELECT @Ordered = SUM(l.Quantity) FROM @Lines AS l;
        SELECT @Sold = COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = @EventId AND b.Status <> 3;
        IF (@Participants > 0 AND @Sold + @Ordered > @Participants) OR (@MaxRegistrations > 0 AND @Sold + @Ordered > @MaxRegistrations)
           OR EXISTS (SELECT 1
                      FROM @Lines AS l
                      INNER JOIN Event.Ticket AS t ON t.Id = l.TicketId
                      WHERE t.Quantity > 0
                        AND l.Quantity + (SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
                                          WHERE a.TicketId = l.TicketId AND b.Status <> 3) > t.Quantity)
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -17 AS Result;
            RETURN;
        END

        -- one attendee per ticket bought
        IF (SELECT COUNT(*) FROM @People) <> @Ordered
           OR EXISTS (SELECT 1 FROM @People AS p LEFT JOIN @Lines AS l ON l.TicketId = p.TicketId WHERE l.TicketId IS NULL)
           OR EXISTS (SELECT 1 FROM @Lines AS l WHERE l.Quantity <> (SELECT COUNT(*) FROM @People AS p WHERE p.TicketId = l.TicketId))
           OR EXISTS (SELECT 1 FROM @People AS p WHERE p.FirstName = N'' OR p.LastName = N'')
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -20 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @People AS p CROSS JOIN Event.RegistrationQuestion AS q
                   WHERE q.EventId = @EventId AND q.IsRequired = 1
                     AND NOT EXISTS (SELECT 1 FROM @Answers AS a WHERE a.Ordinal = p.Ordinal AND a.QuestionId = q.Id))
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -18 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Answers AS a
                   LEFT JOIN Event.RegistrationQuestion AS q ON q.Id = a.QuestionId AND q.EventId = @EventId
                   WHERE q.Id IS NULL
                      OR (q.InputType IN (2, 3) AND NOT EXISTS (SELECT 1 FROM STRING_SPLIT(q.Options, N',') AS o WHERE LTRIM(RTRIM(o.value)) = a.Answer))
                      OR (q.InputType = 4 AND (a.Answer NOT LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' OR TRY_CONVERT(date, a.Answer, 23) IS NULL)))
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -19 AS Result;
            RETURN;
        END

        -- the price and the first ticket number of every line
        UPDATE l
        SET Price = t.Price,
            FirstNumber = ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = l.TicketId), 0) + 1
        FROM @Lines AS l
        INNER JOIN Event.Ticket AS t ON t.Id = l.TicketId;

        DECLARE @Priced TABLE (TicketId int NOT NULL, DiscountId int NOT NULL, TicketCount int NOT NULL, Amount decimal(18, 2) NOT NULL, PRIMARY KEY (TicketId, DiscountId));
        INSERT INTO @Priced (TicketId, DiscountId, TicketCount, Amount)
        SELECT l.TicketId, f.DiscountId, f.TicketCount, f.Amount
        FROM @Lines AS l
        CROSS APPLY Event.fn_TicketOrderDiscount(l.TicketId, l.Price, l.FirstNumber, l.Quantity, @Today, @DiscountsOn) AS f;

        -- the booking code: "BK" and 10 characters of the Crockford base-32 alphabet (no I, L, O, U), one per random byte
        SELECT @Code = 'BK' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(@Random, n.Position, 1) AS int) % 32) + 1, 1), '') WITHIN GROUP (ORDER BY n.Position)
        FROM (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position);

        SELECT @Total = SUM(l.Price * l.Quantity) - ISNULL((SELECT SUM(p.Amount) FROM @Priced AS p), 0) FROM @Lines AS l;

        INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount)
        SELECT @EventId, @ParticipantId, @Code, CASE WHEN @Total = 0 THEN 2 ELSE 1 END, SUM(l.Price * l.Quantity), ISNULL((SELECT SUM(p.Amount) FROM @Priced AS p), 0), @Total
        FROM @Lines AS l;
        SET @NewId = CAST(SCOPE_IDENTITY() AS int);

        DECLARE @Items_ TABLE (ItemId int NOT NULL, TicketId int NOT NULL);
        INSERT INTO Event.BookingItem (BookingId, TicketId, Quantity, UnitPrice, TicketAmount, DiscountAmount, TotalAmount)
        OUTPUT inserted.Id, inserted.TicketId INTO @Items_ (ItemId, TicketId)
        SELECT @NewId, l.TicketId, l.Quantity, l.Price, l.Price * l.Quantity, ISNULL(x.Amount, 0), l.Price * l.Quantity - ISNULL(x.Amount, 0)
        FROM @Lines AS l
        OUTER APPLY (SELECT SUM(p.Amount) AS Amount FROM @Priced AS p WHERE p.TicketId = l.TicketId) AS x;

        UPDATE l SET ItemId = i.ItemId FROM @Lines AS l INNER JOIN @Items_ AS i ON i.TicketId = l.TicketId;

        INSERT INTO Event.BookingDiscount (BookingItemId, DiscountId, TicketCount, Amount)
        SELECT l.ItemId, p.DiscountId, p.TicketCount, p.Amount
        FROM @Priced AS p
        INNER JOIN @Lines AS l ON l.TicketId = p.TicketId;

        -- the attendees: the ticket numbers continue after the highest number of the ticket, in the order of the request; one random code per attendee
        DECLARE @NewAttendees TABLE (AttendeeId int NOT NULL, Ordinal int NOT NULL);
        MERGE Event.Attendee AS target
        USING (SELECT p.Ordinal, p.TicketId, l.ItemId, l.FirstNumber - 1 + ROW_NUMBER() OVER (PARTITION BY p.TicketId ORDER BY p.Ordinal) AS TicketNumber,
                      p.FirstName, p.LastName, p.Email, c.AttendeeCode
               FROM @People AS p
               INNER JOIN @Lines AS l ON l.TicketId = p.TicketId
               CROSS APPLY (SELECT 'AT' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(r.Bytes, n.Position, 1) AS int) % 32) + 1, 1), '')
                                          WITHIN GROUP (ORDER BY n.Position) AS AttendeeCode
                            FROM (SELECT CRYPT_GEN_RANDOM(10, CAST(NEWID() AS varbinary(16)) + CAST(p.Ordinal AS varbinary(4))) AS Bytes) AS r
                            CROSS JOIN (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position)) AS c) AS source
        ON 1 = 0
        WHEN NOT MATCHED THEN
            INSERT (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName, Email)
            VALUES (@NewId, source.ItemId, @EventId, source.TicketId, source.TicketNumber, source.AttendeeCode, source.FirstName, source.LastName, source.Email)
        OUTPUT inserted.Id, source.Ordinal INTO @NewAttendees (AttendeeId, Ordinal);

        INSERT INTO Event.AttendeeAnswer (AttendeeId, QuestionId, Answer)
        SELECT n.AttendeeId, a.QuestionId, a.Answer
        FROM @Answers AS a
        INNER JOIN @NewAttendees AS n ON n.Ordinal = a.Ordinal;

        INSERT INTO Event.ParticipantNotification (ParticipantId, EventId, Title, Message)
        VALUES (@ParticipantId, @EventId,
                CASE WHEN @Total = 0 THEN N'Booking Confirmed' ELSE N'Booking Pending Payment' END,
                CASE WHEN @Total = 0 THEN CONCAT(N'Your booking ', @Code, N' for ', @EventName, N' is confirmed.')
                     ELSE CONCAT(N'Your booking ', @Code, N' for ', @EventName, N' is saved and waits for payment.') END);

        COMMIT TRANSACTION;
        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2   -- my bookings: newest first
    BEGIN
        SELECT b.Id, b.BookingCode, b.EventId, e.Name AS EventName, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventStartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EventStartTime, e.TimeZoneId,
               b.Status, b.TotalAmount, (SELECT SUM(i.Quantity) FROM Event.BookingItem AS i WHERE i.BookingId = b.Id) AS TicketCount, b.CreatedAt,
               CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted
        FROM Event.Booking AS b
        INNER JOIN dbo.Event AS e ON e.Id = b.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        WHERE b.ParticipantId = @ParticipantId
        ORDER BY b.Id DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT_BIG(*) AS TotalCount FROM Event.Booking AS b WHERE b.ParticipantId = @ParticipantId;
    END
    ELSE IF @ActionId = 3   -- my booking: header, items, attendees, answers, the questions of the event
    BEGIN
        SELECT b.Id, b.BookingCode, b.EventId, e.Name AS EventName, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventStartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EventStartTime, e.TimeZoneId,
               b.Status, b.TicketAmount, b.DiscountAmount, b.TotalAmount, b.CreatedAt, CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               pa.Email AS ParticipantEmail, pa.FirstName AS ParticipantFirstName
        FROM Event.Booking AS b
        INNER JOIN dbo.Event AS e ON e.Id = b.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN Event.Participant AS pa ON pa.Id = b.ParticipantId
        WHERE b.Id = @BookingId AND b.ParticipantId = @ParticipantId;

        SELECT i.Id, i.TicketId, sd.Name AS TicketName, i.Quantity, i.UnitPrice, i.TicketAmount, i.DiscountAmount, i.TotalAmount,
               (SELECT STRING_AGG(d.Code, N', ') WITHIN GROUP (ORDER BY d.Code) FROM Event.BookingDiscount AS bd INNER JOIN Event.Discount AS d ON d.Id = bd.DiscountId
                WHERE bd.BookingItemId = i.Id) AS DiscountCodes
        FROM Event.BookingItem AS i
        INNER JOIN Event.Booking AS b ON b.Id = i.BookingId
        INNER JOIN Event.Ticket AS t ON t.Id = i.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE i.BookingId = @BookingId AND b.ParticipantId = @ParticipantId
        ORDER BY sd.Name, i.Id;

        SELECT a.Id, a.TicketId, sd.Name AS TicketName, a.TicketNumber, a.AttendeeCode, a.FirstName, a.LastName, a.Email
        FROM Event.Attendee AS a
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        INNER JOIN Event.Ticket AS t ON t.Id = a.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE a.BookingId = @BookingId AND b.ParticipantId = @ParticipantId
        ORDER BY a.Id;

        SELECT aa.AttendeeId, aa.QuestionId, aa.Answer
        FROM Event.AttendeeAnswer AS aa
        INNER JOIN Event.Attendee AS a ON a.Id = aa.AttendeeId
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        WHERE a.BookingId = @BookingId AND b.ParticipantId = @ParticipantId
        ORDER BY aa.AttendeeId, aa.QuestionId;

        SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
        FROM Event.RegistrationQuestion AS q
        INNER JOIN Event.Booking AS b ON b.EventId = q.EventId
        WHERE b.Id = @BookingId AND b.ParticipantId = @ParticipantId
        ORDER BY q.SortOrder, q.Id;
    END
    ELSE IF @ActionId = 4   -- update the attendees of my booking
    BEGIN
        SELECT @EventId = b.EventId FROM Event.Booking AS b WHERE b.Id = @BookingId AND b.ParticipantId = @ParticipantId;
        IF @EventId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF (SELECT COUNT(*) FROM @People) <> (SELECT COUNT(*) FROM Event.Attendee AS a WHERE a.BookingId = @BookingId)
           OR EXISTS (SELECT 1 FROM @People AS p LEFT JOIN Event.Attendee AS a ON a.Id = p.AttendeeId AND a.BookingId = @BookingId WHERE a.Id IS NULL)
           OR (SELECT COUNT(DISTINCT p.AttendeeId) FROM @People AS p) <> (SELECT COUNT(*) FROM @People)
           OR EXISTS (SELECT 1 FROM @People AS p WHERE p.FirstName = N'' OR p.LastName = N'')
        BEGIN
            SELECT -20 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @People AS p CROSS JOIN Event.RegistrationQuestion AS q
                   WHERE q.EventId = @EventId AND q.IsRequired = 1
                     AND NOT EXISTS (SELECT 1 FROM @Answers AS a WHERE a.Ordinal = p.Ordinal AND a.QuestionId = q.Id))
        BEGIN
            SELECT -18 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Answers AS a
                   LEFT JOIN Event.RegistrationQuestion AS q ON q.Id = a.QuestionId AND q.EventId = @EventId
                   WHERE q.Id IS NULL
                      OR (q.InputType IN (2, 3) AND NOT EXISTS (SELECT 1 FROM STRING_SPLIT(q.Options, N',') AS o WHERE LTRIM(RTRIM(o.value)) = a.Answer))
                      OR (q.InputType = 4 AND (a.Answer NOT LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' OR TRY_CONVERT(date, a.Answer, 23) IS NULL)))
        BEGIN
            SELECT -19 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;
        UPDATE a
        SET FirstName = p.FirstName, LastName = p.LastName, Email = p.Email, UpdatedAt = SYSUTCDATETIME()
        FROM Event.Attendee AS a
        INNER JOIN @People AS p ON p.AttendeeId = a.Id;

        DELETE aa FROM Event.AttendeeAnswer AS aa INNER JOIN Event.Attendee AS a ON a.Id = aa.AttendeeId WHERE a.BookingId = @BookingId;

        INSERT INTO Event.AttendeeAnswer (AttendeeId, QuestionId, Answer)
        SELECT p.AttendeeId, a.QuestionId, a.Answer
        FROM @Answers AS a
        INNER JOIN @People AS p ON p.Ordinal = a.Ordinal;

        UPDATE Event.Booking SET UpdatedAt = SYSUTCDATETIME() WHERE Id = @BookingId;
        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 5   -- the orders of an event (staff)
    BEGIN
        DECLARE @Allowed bit = 0;
        SELECT @Allowed = 1 FROM dbo.Event AS e WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT e.Name AS EventName, CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        WHERE e.Id = @EventId AND @Allowed = 1;

        -- the bookings that match the search: two seeks (the booking code, the buyer's e-mail), never an OR over the join
        DECLARE @Hits TABLE (Id int NOT NULL PRIMARY KEY);
        IF @Search IS NOT NULL AND @Allowed = 1
            INSERT INTO @Hits (Id)
            SELECT b.Id FROM Event.Booking AS b WHERE b.BookingCode LIKE @Search + '%' AND b.EventId = @EventId
            UNION
            SELECT b.Id FROM Event.Participant AS p INNER JOIN Event.Booking AS b ON b.ParticipantId = p.Id WHERE p.Email LIKE @Search + N'%' AND b.EventId = @EventId;

        -- the page of ids first, then the display columns of those rows only
        WITH Page AS
        (
            SELECT b.Id,
                   ROW_NUMBER() OVER (ORDER BY
                       CASE WHEN @SortBy = 'buyer' AND ISNULL(@SortDescending, 0) = 0 THEN p.LastName END ASC,
                       CASE WHEN @SortBy = 'buyer' AND @SortDescending = 1 THEN p.LastName END DESC,
                       CASE WHEN @SortBy = 'amount' AND ISNULL(@SortDescending, 0) = 0 THEN b.TotalAmount END ASC,
                       CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN b.TotalAmount END DESC,
                       CASE WHEN @SortBy = 'createdAt' AND @SortDescending = 0 THEN b.Id END ASC,
                       b.Id DESC) AS Position
            FROM Event.Booking AS b
            INNER JOIN Event.Participant AS p ON p.Id = b.ParticipantId
            WHERE b.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR b.Id IN (SELECT h.Id FROM @Hits AS h))
            ORDER BY Position
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT b.Id, b.BookingCode, CONCAT(p.FirstName, N' ', p.LastName) AS BuyerName, p.Email AS BuyerEmail,
               (SELECT STRING_AGG(sd.Name, N', ') WITHIN GROUP (ORDER BY sd.Name)
                FROM Event.BookingItem AS i INNER JOIN Event.Ticket AS t ON t.Id = i.TicketId INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
                WHERE i.BookingId = b.Id) AS Tickets,
               (SELECT SUM(i.Quantity) FROM Event.BookingItem AS i WHERE i.BookingId = b.Id) AS TicketCount,
               b.CreatedAt AS BookedAt, b.TotalAmount,
               (SELECT STRING_AGG(x.Code, N', ') WITHIN GROUP (ORDER BY x.Code)
                FROM (SELECT DISTINCT d.Code FROM Event.BookingItem AS i INNER JOIN Event.BookingDiscount AS bd ON bd.BookingItemId = i.Id
                      INNER JOIN Event.Discount AS d ON d.Id = bd.DiscountId WHERE i.BookingId = b.Id) AS x) AS DiscountCodes,
               b.Status
        FROM Page AS g
        INNER JOIN Event.Booking AS b ON b.Id = g.Id
        INNER JOIN Event.Participant AS p ON p.Id = b.ParticipantId
        ORDER BY g.Position
        OPTION (RECOMPILE);

        SELECT COUNT_BIG(*) AS TotalCount
        FROM Event.Booking AS b
        WHERE b.EventId = @EventId AND b.Source = 1 AND @Allowed = 1 AND (@Search IS NULL OR b.Id IN (SELECT h.Id FROM @Hits AS h))
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Attendee_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @EventId        int           = NULL,
    @Id             int           = NULL,
    @TicketId       int           = NULL,
    @FirstName      nvarchar(50)  = NULL,
    @LastName       nvarchar(50)  = NULL,
    @Email          nvarchar(255) = NULL,
    @Code           varchar(12)   = NULL,
    @Answers        nvarchar(max) = NULL,
    @Rows           nvarchar(max) = NULL,
    @IsPaid         bit           = NULL,
    @CheckedIn      bit           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(30)   = NULL,
    @SortDescending bit           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Allowed bit = 0, @Result int = 0, @Source tinyint, @Participants int, @MaxRegistrations int, @Sold int,
            @Ordered int, @Duplicates int = 0, @BookingId int, @ItemId int, @AttendeeId int, @Checked datetime2(3), @Completed bit = 0, @NewId int,
            @SortKey varchar(12) = CASE WHEN @SortBy IN ('ticket', 'email', 'checkedInAt') THEN @SortBy ELSE 'name' END, @Desc bit = ISNULL(@SortDescending, 0);

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    SELECT @Allowed = 1, @Completed = CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit)
    FROM dbo.Event AS e
    INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
    WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

    -- The people of ActionIds 3 and 6 (one row for an add) and their answers; Row is the worksheet row of an import, 0 for an add.
    DECLARE @People TABLE (Row int NOT NULL PRIMARY KEY, TicketId int NULL, FirstName nvarchar(50) NOT NULL, LastName nvarchar(50) NOT NULL, Email nvarchar(255) NULL);
    DECLARE @PersonAnswers TABLE (Row int NOT NULL, QuestionId int NOT NULL, Answer nvarchar(1000) NOT NULL, PRIMARY KEY (Row, QuestionId));
    DECLARE @Errors TABLE (Row int NOT NULL, Message nvarchar(200) NOT NULL);

    IF @ActionId IN (3, 4, 6)
    BEGIN
        IF @ActionId = 6
        BEGIN
            INSERT INTO @People (Row, TicketId, FirstName, LastName, Email)
            SELECT j.Row, j.TicketId, ISNULL(LTRIM(RTRIM(j.FirstName)), N''), ISNULL(LTRIM(RTRIM(j.LastName)), N''), NULLIF(LTRIM(RTRIM(j.Email)), N'')
            FROM OPENJSON(@Rows) WITH (Row int '$.Row', TicketId int '$.TicketId', FirstName nvarchar(50) '$.FirstName', LastName nvarchar(50) '$.LastName', Email nvarchar(255) '$.Email') AS j;

            -- blank answers are no answer; a question named twice keeps its first answer
            INSERT INTO @PersonAnswers (Row, QuestionId, Answer)
            SELECT x.Row, x.QuestionId, x.Answer
            FROM (SELECT r.Row, a.QuestionId, LTRIM(RTRIM(a.Answer)) AS Answer,
                         ROW_NUMBER() OVER (PARTITION BY r.Row, a.QuestionId ORDER BY CAST(q.[key] AS int)) AS Position
                  FROM OPENJSON(@Rows) AS p
                  CROSS APPLY OPENJSON(p.value) WITH (Row int '$.Row') AS r
                  CROSS APPLY OPENJSON(p.value, '$.Answers') AS q
                  CROSS APPLY OPENJSON(q.value) WITH (QuestionId int '$.QuestionId', Answer nvarchar(1000) '$.Answer') AS a
                  WHERE a.QuestionId IS NOT NULL AND NULLIF(LTRIM(RTRIM(a.Answer)), N'') IS NOT NULL) AS x
            WHERE x.Position = 1;
        END
        ELSE
        BEGIN
            IF @ActionId = 3
                INSERT INTO @People (Row, TicketId, FirstName, LastName, Email) VALUES (0, @TicketId, ISNULL(LTRIM(RTRIM(@FirstName)), N''), ISNULL(LTRIM(RTRIM(@LastName)), N''), NULLIF(LTRIM(RTRIM(@Email)), N''));

            INSERT INTO @PersonAnswers (Row, QuestionId, Answer)
            SELECT 0, x.QuestionId, x.Answer
            FROM (SELECT a.QuestionId, LTRIM(RTRIM(a.Answer)) AS Answer, ROW_NUMBER() OVER (PARTITION BY a.QuestionId ORDER BY CAST(q.[key] AS int)) AS Position
                  FROM OPENJSON(@Answers) AS q
                  CROSS APPLY OPENJSON(q.value) WITH (QuestionId int '$.QuestionId', Answer nvarchar(1000) '$.Answer') AS a
                  WHERE a.QuestionId IS NOT NULL AND NULLIF(LTRIM(RTRIM(a.Answer)), N'') IS NOT NULL) AS x
            WHERE x.Position = 1;
        END
    END

    IF @ActionId = 1   -- list
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        -- the attendees that match the search: four seeks (last name, first name, e-mail, code), never an OR over the join
        DECLARE @Hits TABLE (Id int NOT NULL PRIMARY KEY);
        IF @Search IS NOT NULL AND @Allowed = 1
            INSERT INTO @Hits (Id)
            SELECT a.Id FROM Event.Attendee AS a WHERE a.EventId = @EventId AND a.LastName LIKE @Search + N'%'
            UNION
            SELECT a.Id FROM Event.Attendee AS a WHERE a.EventId = @EventId AND a.FirstName LIKE @Search + N'%'
            UNION
            SELECT a.Id FROM Event.Attendee AS a WHERE a.EventId = @EventId AND a.Email LIKE @Search + N'%'
            UNION
            SELECT a.Id FROM Event.Attendee AS a WHERE a.AttendeeCode LIKE @Search + '%' AND a.EventId = @EventId;

        -- the tickets the ticket and paid filters allow (an event has at most 50): a short set the plan can seek with, instead of a probe of Event.Ticket per attendee
        DECLARE @FilterTickets TABLE (Id int NOT NULL PRIMARY KEY);
        IF (@TicketId IS NOT NULL OR @IsPaid IS NOT NULL) AND @Allowed = 1
            INSERT INTO @FilterTickets (Id) SELECT t.Id FROM Event.Ticket AS t WHERE t.EventId = @EventId AND (@TicketId IS NULL OR t.Id = @TicketId) AND (@IsPaid IS NULL OR t.IsPaid = @IsPaid);

        -- the page of ids first, then the display columns of those rows only
        WITH Page AS
        (
            SELECT a.Id,
                   ROW_NUMBER() OVER (ORDER BY
                       CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN a.LastName END ASC,
                       CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN a.FirstName END ASC,
                       CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN a.LastName END DESC,
                       CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN a.FirstName END DESC,
                       CASE WHEN @SortKey = 'ticket' AND @Desc = 0 THEN (SELECT sd.Name FROM Event.Ticket AS t INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId WHERE t.Id = a.TicketId) END ASC,
                       CASE WHEN @SortKey = 'ticket' AND @Desc = 1 THEN (SELECT sd.Name FROM Event.Ticket AS t INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId WHERE t.Id = a.TicketId) END DESC,
                       CASE WHEN @SortKey = 'email' AND @Desc = 0 THEN a.Email END ASC,
                       CASE WHEN @SortKey = 'email' AND @Desc = 1 THEN a.Email END DESC,
                       CASE WHEN @SortKey = 'checkedInAt' AND @Desc = 0 THEN a.CheckedInAt END ASC,
                       CASE WHEN @SortKey = 'checkedInAt' AND @Desc = 1 THEN a.CheckedInAt END DESC,
                       a.Id) AS Position
            FROM Event.Attendee AS a
            WHERE a.EventId = @EventId AND @Allowed = 1
              AND ((@TicketId IS NULL AND @IsPaid IS NULL) OR a.TicketId IN (SELECT x.Id FROM @FilterTickets AS x))
              AND (@CheckedIn IS NULL OR (@CheckedIn = 1 AND a.CheckedInAt IS NOT NULL) OR (@CheckedIn = 0 AND a.CheckedInAt IS NULL))
              AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @Hits AS h))
              AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
            ORDER BY Position
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT a.Id, a.AttendeeCode, a.TicketId, sd.Name AS TicketName, a.TicketNumber, t.IsPaid, a.FirstName, a.LastName, a.Email, b.Source, a.CheckedInAt, a.CreatedAt
        FROM Page AS g
        INNER JOIN Event.Attendee AS a ON a.Id = g.Id
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        INNER JOIN Event.Ticket AS t ON t.Id = a.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        ORDER BY g.Position
        OPTION (RECOMPILE);

        SELECT COUNT_BIG(*) AS TotalCount
        FROM Event.Attendee AS a
        WHERE a.EventId = @EventId AND @Allowed = 1
          AND ((@TicketId IS NULL AND @IsPaid IS NULL) OR a.TicketId IN (SELECT x.Id FROM @FilterTickets AS x))
          AND (@CheckedIn IS NULL OR (@CheckedIn = 1 AND a.CheckedInAt IS NOT NULL) OR (@CheckedIn = 0 AND a.CheckedInAt IS NULL))
          AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @Hits AS h))
          AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- by id: header, the attendee, its answers, the questions, the live tickets
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT a.Id, a.AttendeeCode, a.TicketId, sd.Name AS TicketName, a.TicketNumber, t.IsPaid, a.FirstName, a.LastName, a.Email, b.Source, a.CheckedInAt, a.CreatedAt
        FROM Event.Attendee AS a
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        INNER JOIN Event.Ticket AS t ON t.Id = a.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE a.Id = @Id AND a.EventId = @EventId AND @Allowed = 1;

        SELECT aa.AttendeeId, aa.QuestionId, aa.Answer
        FROM Event.AttendeeAnswer AS aa
        INNER JOIN Event.Attendee AS a ON a.Id = aa.AttendeeId
        WHERE aa.AttendeeId = @Id AND a.EventId = @EventId AND @Allowed = 1
        ORDER BY aa.QuestionId;

        SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
        FROM Event.RegistrationQuestion AS q
        WHERE q.EventId = @EventId AND @Allowed = 1
        ORDER BY q.SortOrder, q.Id;

        SELECT t.Id, sd.Name, t.IsPaid, t.Price, t.Quantity
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1
        ORDER BY sd.Name, t.Id;
    END
    ELSE IF @ActionId IN (3, 6)   -- add one attendee (staff booking) / import many (staff bookings): the same sale rules
    BEGIN
        SET @Source = CASE WHEN @ActionId = 3 THEN 2 ELSE 3 END;

        BEGIN TRANSACTION;

        SELECT @Participants = d.NumberOfParticipants, @MaxRegistrations = ISNULL(rs.MaxRegistrations, 0)
        FROM dbo.Event AS e WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        IF @ActionId = 6
        BEGIN
            INSERT INTO @Errors (Row, Message)
            SELECT p.Row, N'Ticket Is Not A Ticket Of This Event.'
            FROM @People AS p
            LEFT JOIN Event.Ticket AS t ON t.Id = p.TicketId AND t.EventId = @EventId AND t.IsDeleted = 0
            WHERE t.Id IS NULL;

            INSERT INTO @Errors (Row, Message)
            SELECT p.Row, N'First Name And Last Name Are Required.' FROM @People AS p WHERE p.FirstName = N'' OR p.LastName = N'';

            IF NOT EXISTS (SELECT 1 FROM @People)
                INSERT INTO @Errors (Row, Message) VALUES (1, N'The File Has No Rows To Import.');
        END

        IF @Participants IS NULL
            SET @Result = 0;
        ELSE IF @Completed = 1
            SET @Result = -6;
        ELSE IF @ActionId = 3 AND EXISTS (SELECT 1 FROM @People AS p LEFT JOIN Event.Ticket AS t ON t.Id = p.TicketId AND t.EventId = @EventId AND t.IsDeleted = 0 WHERE t.Id IS NULL)
            SET @Result = -16;
        ELSE IF @ActionId = 6 AND EXISTS (SELECT 1 FROM @Errors)
            SET @Result = -22;
        ELSE
        BEGIN
            SELECT @Ordered = COUNT(*) FROM @People;
            SELECT @Sold = COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = @EventId AND b.Status <> 3;

            IF (@Participants > 0 AND @Sold + @Ordered > @Participants) OR (@MaxRegistrations > 0 AND @Sold + @Ordered > @MaxRegistrations)
               OR EXISTS (SELECT 1
                          FROM (SELECT p.TicketId, COUNT(*) AS Quantity FROM @People AS p GROUP BY p.TicketId) AS l
                          INNER JOIN Event.Ticket AS t ON t.Id = l.TicketId
                          WHERE t.Quantity > 0
                            AND l.Quantity + (SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
                                              WHERE a.TicketId = l.TicketId AND b.Status <> 3) > t.Quantity)
                SET @Result = -17;
            ELSE IF EXISTS (SELECT 1 FROM @People AS p CROSS JOIN Event.RegistrationQuestion AS q
                            WHERE q.EventId = @EventId AND q.IsRequired = 1
                              AND NOT EXISTS (SELECT 1 FROM @PersonAnswers AS a WHERE a.Row = p.Row AND a.QuestionId = q.Id))
                SET @Result = -18;
            ELSE IF EXISTS (SELECT 1 FROM @PersonAnswers AS a
                            LEFT JOIN Event.RegistrationQuestion AS q ON q.Id = a.QuestionId AND q.EventId = @EventId
                            WHERE q.Id IS NULL
                               OR (q.InputType IN (2, 3) AND NOT EXISTS (SELECT 1 FROM STRING_SPLIT(q.Options, N',') AS o WHERE LTRIM(RTRIM(o.value)) = a.Answer))
                               OR (q.InputType = 4 AND (a.Answer NOT LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' OR TRY_CONVERT(date, a.Answer, 23) IS NULL)))
                SET @Result = -19;
            ELSE
            BEGIN
                -- e-mail addresses already used in the event, or used by an earlier row of the file (a warning count, P6-7)
                SELECT @Duplicates = COUNT(*)
                FROM @People AS p
                WHERE p.Email IS NOT NULL
                  AND (EXISTS (SELECT 1 FROM Event.Attendee AS a WHERE a.EventId = @EventId AND a.Email = p.Email)
                       OR EXISTS (SELECT 1 FROM @People AS q WHERE q.Email = p.Email AND q.Row < p.Row));

                DECLARE @Numbers TABLE (TicketId int NOT NULL PRIMARY KEY, LastNumber int NOT NULL);
                INSERT INTO @Numbers (TicketId, LastNumber)
                SELECT l.TicketId, ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = l.TicketId), 0)
                FROM (SELECT DISTINCT p.TicketId FROM @People AS p) AS l;

                -- one staff booking per person: Confirmed, amounts 0, no discount, the staff user as creator
                DECLARE @BookingMap TABLE (Row int NOT NULL PRIMARY KEY, BookingId int NOT NULL);
                MERGE Event.Booking AS target
                USING (SELECT p.Row, c.BookingCode
                       FROM @People AS p
                       CROSS APPLY (SELECT 'BK' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(r.Bytes, n.Position, 1) AS int) % 32) + 1, 1), '')
                                                  WITHIN GROUP (ORDER BY n.Position) AS BookingCode
                                    FROM (SELECT CRYPT_GEN_RANDOM(10, CAST(NEWID() AS varbinary(16)) + CAST(p.Row AS varbinary(4))) AS Bytes) AS r
                                    CROSS JOIN (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position)) AS c) AS source
                ON 1 = 0
                WHEN NOT MATCHED THEN
                    INSERT (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount, Source, CreatedBy)
                    VALUES (@EventId, NULL, source.BookingCode, 2, 0, 0, 0, @Source, @UserId)
                OUTPUT source.Row, inserted.Id INTO @BookingMap (Row, BookingId);

                DECLARE @ItemMap TABLE (BookingId int NOT NULL PRIMARY KEY, ItemId int NOT NULL);
                INSERT INTO Event.BookingItem (BookingId, TicketId, Quantity, UnitPrice, TicketAmount, DiscountAmount, TotalAmount)
                OUTPUT inserted.BookingId, inserted.Id INTO @ItemMap (BookingId, ItemId)
                SELECT m.BookingId, p.TicketId, 1, 0, 0, 0, 0
                FROM @People AS p
                INNER JOIN @BookingMap AS m ON m.Row = p.Row;

                -- the ticket numbers continue after the highest number of the ticket, in the order of the rows; one random code per attendee
                DECLARE @NewAttendees TABLE (AttendeeId int NOT NULL, Row int NOT NULL);
                MERGE Event.Attendee AS target
                USING (SELECT p.Row, m.BookingId, i.ItemId, p.TicketId, n.LastNumber + ROW_NUMBER() OVER (PARTITION BY p.TicketId ORDER BY p.Row) AS TicketNumber,
                              p.FirstName, p.LastName, p.Email, c.AttendeeCode
                       FROM @People AS p
                       INNER JOIN @BookingMap AS m ON m.Row = p.Row
                       INNER JOIN @ItemMap AS i ON i.BookingId = m.BookingId
                       INNER JOIN @Numbers AS n ON n.TicketId = p.TicketId
                       CROSS APPLY (SELECT 'AT' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(r.Bytes, k.Position, 1) AS int) % 32) + 1, 1), '')
                                                  WITHIN GROUP (ORDER BY k.Position) AS AttendeeCode
                                    FROM (SELECT CRYPT_GEN_RANDOM(10, CAST(NEWID() AS varbinary(16)) + CAST(p.Row AS varbinary(4))) AS Bytes) AS r
                                    CROSS JOIN (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS k (Position)) AS c) AS source
                ON 1 = 0
                WHEN NOT MATCHED THEN
                    INSERT (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName, Email)
                    VALUES (source.BookingId, source.ItemId, @EventId, source.TicketId, source.TicketNumber, source.AttendeeCode, source.FirstName, source.LastName, source.Email)
                OUTPUT inserted.Id, source.Row INTO @NewAttendees (AttendeeId, Row);

                INSERT INTO Event.AttendeeAnswer (AttendeeId, QuestionId, Answer)
                SELECT n.AttendeeId, a.QuestionId, a.Answer
                FROM @PersonAnswers AS a
                INNER JOIN @NewAttendees AS n ON n.Row = a.Row;

                SET @Result = CASE WHEN @ActionId = 3 THEN (SELECT TOP (1) AttendeeId FROM @NewAttendees) ELSE @Ordered END;
            END
        END

        COMMIT TRANSACTION;   -- a refusal wrote nothing: the commit only releases the event lock

        IF @ActionId = 3
            SELECT @Result AS Result;
        ELSE
        BEGIN
            SELECT @Result AS Result, @Duplicates AS DuplicateEmails;
            SELECT e.Row, e.Message FROM @Errors AS e WHERE @Result = -22 ORDER BY e.Row, e.Message;
        END
    END
    ELSE IF @ActionId = 4   -- update
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.Attendee AS a WHERE a.Id = @Id AND a.EventId = @EventId AND @Allowed = 1)
            SELECT 0 AS Result;
        ELSE IF @Completed = 1
            SELECT -6 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM Event.RegistrationQuestion AS q
                        WHERE q.EventId = @EventId AND q.IsRequired = 1 AND NOT EXISTS (SELECT 1 FROM @PersonAnswers AS a WHERE a.QuestionId = q.Id))
            SELECT -18 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM @PersonAnswers AS a
                        LEFT JOIN Event.RegistrationQuestion AS q ON q.Id = a.QuestionId AND q.EventId = @EventId
                        WHERE q.Id IS NULL
                           OR (q.InputType IN (2, 3) AND NOT EXISTS (SELECT 1 FROM STRING_SPLIT(q.Options, N',') AS o WHERE LTRIM(RTRIM(o.value)) = a.Answer))
                           OR (q.InputType = 4 AND (a.Answer NOT LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' OR TRY_CONVERT(date, a.Answer, 23) IS NULL)))
            SELECT -19 AS Result;
        ELSE
        BEGIN
            BEGIN TRANSACTION;
            UPDATE Event.Attendee
            SET FirstName = LTRIM(RTRIM(@FirstName)), LastName = LTRIM(RTRIM(@LastName)), Email = NULLIF(LTRIM(RTRIM(@Email)), N''), UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            DELETE FROM Event.AttendeeAnswer WHERE AttendeeId = @Id;

            INSERT INTO Event.AttendeeAnswer (AttendeeId, QuestionId, Answer)
            SELECT @Id, a.QuestionId, a.Answer FROM @PersonAnswers AS a;
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 5   -- delete (a staff-added or imported attendee that is not checked in)
    BEGIN
        SELECT @BookingId = a.BookingId, @ItemId = a.BookingItemId, @Checked = a.CheckedInAt, @Source = b.Source
        FROM Event.Attendee AS a
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        WHERE a.Id = @Id AND a.EventId = @EventId AND @Allowed = 1;

        IF @BookingId IS NULL
            SELECT 0 AS Result;
        ELSE IF @Completed = 1
            SELECT -6 AS Result;
        ELSE IF @Source = 1
            SELECT -14 AS Result;
        ELSE IF @Checked IS NOT NULL
            SELECT -15 AS Result;
        ELSE
        BEGIN
            BEGIN TRANSACTION;
            DELETE FROM Event.AttendeeAnswer WHERE AttendeeId = @Id;
            DELETE FROM Event.Attendee WHERE Id = @Id;

            -- the staff booking goes with its last attendee
            IF NOT EXISTS (SELECT 1 FROM Event.Attendee AS a WHERE a.BookingId = @BookingId)
            BEGIN
                DELETE bd FROM Event.BookingDiscount AS bd INNER JOIN Event.BookingItem AS i ON i.Id = bd.BookingItemId WHERE i.BookingId = @BookingId;
                DELETE FROM Event.BookingItem WHERE BookingId = @BookingId;
                DELETE FROM Event.Booking WHERE Id = @BookingId;
            END
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 7   -- check in by code (this event only) or by id
    BEGIN
        SELECT @AttendeeId = a.Id, @Checked = a.CheckedInAt
        FROM Event.Attendee AS a
        WHERE @Allowed = 1 AND a.EventId = @EventId
          AND ((@Code IS NOT NULL AND a.AttendeeCode = UPPER(LTRIM(RTRIM(@Code)))) OR (@Code IS NULL AND a.Id = @Id));

        IF @AttendeeId IS NULL
            SET @Result = 0;
        ELSE IF @Completed = 1
            SET @Result = -6;
        ELSE IF @Checked IS NOT NULL
            SET @Result = -15;
        ELSE
        BEGIN
            -- one indexed update; the predicate makes two scanners at once check the attendee in only once
            UPDATE Event.Attendee SET CheckedInAt = SYSUTCDATETIME(), CheckedInBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @AttendeeId AND CheckedInAt IS NULL;
            SET @Result = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -15 END;
        END

        SELECT @Result AS Result, a.Id, a.AttendeeCode, a.TicketId, sd.Name AS TicketName, a.TicketNumber, t.IsPaid, a.FirstName, a.LastName, a.Email, b.Source, a.CheckedInAt, a.CreatedAt
        FROM (VALUES (1)) AS v (One)
        LEFT JOIN Event.Attendee AS a ON a.Id = @AttendeeId
        LEFT JOIN Event.Booking AS b ON b.Id = a.BookingId
        LEFT JOIN Event.Ticket AS t ON t.Id = a.TicketId
        LEFT JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId;
    END
    ELSE IF @ActionId = 8   -- undo check-in
    BEGIN
        SELECT @AttendeeId = a.Id, @Checked = a.CheckedInAt FROM Event.Attendee AS a WHERE a.Id = @Id AND a.EventId = @EventId AND @Allowed = 1;

        IF @AttendeeId IS NULL
            SET @Result = 0;
        ELSE IF @Completed = 1
            SET @Result = -6;
        ELSE IF @Checked IS NULL
            SET @Result = -21;
        ELSE
        BEGIN
            UPDATE Event.Attendee SET CheckedInAt = NULL, CheckedInBy = NULL, UpdatedAt = SYSUTCDATETIME() WHERE Id = @AttendeeId AND CheckedInAt IS NOT NULL;
            SET @Result = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -21 END;
        END

        SELECT @Result AS Result, a.Id, a.AttendeeCode, a.TicketId, sd.Name AS TicketName, a.TicketNumber, t.IsPaid, a.FirstName, a.LastName, a.Email, b.Source, a.CheckedInAt, a.CreatedAt
        FROM (VALUES (1)) AS v (One)
        LEFT JOIN Event.Attendee AS a ON a.Id = @AttendeeId
        LEFT JOIN Event.Booking AS b ON b.Id = a.BookingId
        LEFT JOIN Event.Ticket AS t ON t.Id = a.TicketId
        LEFT JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId;
    END
    ELSE IF @ActionId = 9   -- the import template: header, tickets, questions
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT t.Id, sd.Name, t.IsPaid
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1
        ORDER BY sd.Name, t.Id;

        SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
        FROM Event.RegistrationQuestion AS q
        WHERE q.EventId = @EventId AND @Allowed = 1
        ORDER BY q.SortOrder, q.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- =====================================================================================================================================
-- From 097_Event_Badge.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
-- Event phase 6 (Attendees, Check-in and Badges), part 2: the badge templates of an event and the people a badge is printed for. Table Event.BadgeTemplate and procedure
-- Event.usp_Badge_Manage. Replaces the legacy procedures [EMS].[GetEventBadgesDetails], [EMS].[SaveBadgesInfo], [EMS].[CustomizeTemplateBadges], [EMS].[PreviewBadges],
-- [EMS].[UpdatePreviewBadges], [EMS].[GenerateDynamicBadges], [EMS].[ViewTemplate], [EMS].[DeleteEventTemplate] and the file upload of the badge image, whose bodies are
-- not available: the rules are re-specified from the callers and recorded as decisions of .claude/phases/Event/phase-6-attendees-check-in-and-badges/PHASE.md
-- (P6-8 to P6-10, P6-12). A template is structured, never HTML (P6-8): a title, up to 500 characters of plain text with the placeholders [NAME], [EVENTNAME], [LOCATION]
-- and [USERROLE], a text colour (#rrggbb), a font size (12 to 48 pt), an alignment (1 left, 2 centre, 3 right) and an optional background image whose server-chosen file
-- name is stored here (the file lives under the service's Doc_BasePath, never in the database). Two system templates (ids 1 Classic and 2 Simple, EventId NULL, IsSystem 1,
-- plain and centred) belong to every event and cannot be deleted. A custom template belongs to one event (EventId). Badges are not locked by a Completed event: they are
-- printed during and after the event, so the procedure never answers -6.
-- Event.usp_Badge_Manage @ActionId, in ascending order with no gaps (DefaultNumber in the repository). Every action is limited to the events of @ParishId:
--   1 = people (One)            header (EventName, IsCompleted; no row when the event is not of the parish), one page of the people of the event, the total count. People are the
--                               attendees (Key A{id}, role 1 Participant, with the e-mail) and the speakers (Key S{id}, role 2 Speaker, no e-mail). @Role 0 or NULL all, 1 participants,
--                               2 speakers; @Search = prefix of the first or the last name; @SortBy name (default: last name, first name) or role
--   2 = templates (Two)         header, then the system templates and the event's own (Id, Title, IsSystem, BodyText, TextColor, FontSize, Alignment, HasBackground), system first then by
--                               title, at most 200 rows (a bounded list, not paged)
--   3 = template by id (Three)  one row (the columns of ActionId 2) for a system template or a template of the event, none otherwise
--   4 = add template (Four)     @Title, @BodyText, @TextColor, @FontSize, @Alignment, @FileName (the server-chosen name of the background image, or NULL), @UserId; one row: Result = the
--                               new id, or 0 the event is not found, -23 a template of the event or a system template already has the title (any letter case)
--   5 = delete template (Five)  @Id; one row: Result 1, or 0 not found (not of the event), -24 a system template cannot be deleted; FileName = the background file to remove
--   6 = print data (Six)        @Id the template, @Keys JSON ["A41","S3"] (at most 200, the order of the keys is kept): two result sets: the header row (EventName, Location,
--                               BodyText, TextColor, FontSize, Alignment, HasBackground; no row when the event or the template is not found) and the people (Key, Name, Role text) of the keys
--                               that belong to the event; a key of another event or an unknown key is skipped. @Keys '[]' gives the header only (the preview)
--   7 = background file (Seven) @Id; one row: Result 1 and FileName (NULL when the template has none), or Result 0 for a template that is not a system one nor of the event
-- Indexes: UX_BadgeTemplate_EventId_Title (EventId, Title): the title rule and the templates of an event (the system rows share EventId NULL; its leading column
-- EventId is also the index of the foreign key); the people read IX_Attendee_EventId_LastName / _FirstName (script 096) and IX_Speaker_EventId_LastName_FirstName (script 085).
-- Depends on: 082, 085, 092, 093 and 096. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-14, scratch database CcEventScratch, one event with 100,000 attendees and 1 speaker inside a rolled-back transaction; SET STATISTICS IO ON, page plus count):
--   ActionId 1, page 1 (default order, all people): Attendee 263, Booking 347 (the ordered streams of IX_Attendee_EventId_LastName and the speakers merged, then TOP).
--   ActionId 1, page 2,500 (offset 24,990):        Attendee 1,988, Booking 624.
--   ActionId 1, search by last or first name prefix (Surname99): Speaker 12 reads and 0 attendees (seeks on IX_Attendee_EventId_LastName / _FirstName).
--   ActionIds 2 to 7 read at most 200 template rows and 200 keys (table scan of a table of a few rows; the template table is small by design).

IF OBJECT_ID(N'Event.BadgeTemplate', N'U') IS NULL
BEGIN
    CREATE TABLE Event.BadgeTemplate
    (
        Id             int           IDENTITY (1, 1) NOT NULL,
        EventId        int           NULL,
        Title          nvarchar(100) NOT NULL,
        BodyText       nvarchar(500) NOT NULL,
        TextColor      char(7)       NOT NULL,
        FontSize       tinyint       NOT NULL,
        Alignment      tinyint       NOT NULL,
        BackgroundFile nvarchar(260) NULL,
        IsSystem       bit           NOT NULL CONSTRAINT DF_BadgeTemplate_IsSystem DEFAULT (0),
        CreatedBy      int           NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_BadgeTemplate_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt      datetime2(3)  NULL,
        CONSTRAINT PK_BadgeTemplate PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_BadgeTemplate_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_BadgeTemplate_FontSize CHECK (FontSize BETWEEN 12 AND 48),
        CONSTRAINT CK_BadgeTemplate_Alignment CHECK (Alignment BETWEEN 1 AND 3),
        CONSTRAINT CK_BadgeTemplate_System CHECK ((IsSystem = 1 AND EventId IS NULL) OR (IsSystem = 0 AND EventId IS NOT NULL))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.BadgeTemplate') AND name = N'UX_BadgeTemplate_EventId_Title')
    CREATE UNIQUE INDEX UX_BadgeTemplate_EventId_Title ON Event.BadgeTemplate (EventId, Title);
GO

-- The two system templates (ids 1 and 2), kept as they are when they exist.
IF NOT EXISTS (SELECT 1 FROM Event.BadgeTemplate WHERE Id = 1)
BEGIN
    SET IDENTITY_INSERT Event.BadgeTemplate ON;
    INSERT INTO Event.BadgeTemplate (Id, EventId, Title, BodyText, TextColor, FontSize, Alignment, BackgroundFile, IsSystem)
    VALUES (1, NULL, N'Classic', N'[NAME]' + NCHAR(10) + N'[USERROLE]', '#000000', 28, 2, NULL, 1);
    SET IDENTITY_INSERT Event.BadgeTemplate OFF;
END
IF NOT EXISTS (SELECT 1 FROM Event.BadgeTemplate WHERE Id = 2)
BEGIN
    SET IDENTITY_INSERT Event.BadgeTemplate ON;
    INSERT INTO Event.BadgeTemplate (Id, EventId, Title, BodyText, TextColor, FontSize, Alignment, BackgroundFile, IsSystem)
    VALUES (2, NULL, N'Simple', N'[NAME]' + NCHAR(10) + N'[EVENTNAME]' + NCHAR(10) + N'[LOCATION]', '#000000', 20, 2, NULL, 1);
    SET IDENTITY_INSERT Event.BadgeTemplate OFF;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Badge_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @Title          nvarchar(100)  = NULL,
    @BodyText       nvarchar(500)  = NULL,
    @TextColor      char(7)        = NULL,
    @FontSize       tinyint        = NULL,
    @Alignment      tinyint        = NULL,
    @FileName       nvarchar(260)  = NULL,
    @Role           int            = NULL,
    @Keys           nvarchar(max)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         varchar(30)    = NULL,
    @SortDescending bit            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Allowed bit = 0, @Completed bit = 0, @NewId int, @Result int = 0, @Stale nvarchar(260), @IsSystem bit,
            @SortKey varchar(12) = CASE WHEN @SortBy = 'role' THEN 'role' ELSE 'name' END, @Desc bit = ISNULL(@SortDescending, 0), @RoleFilter int = ISNULL(@Role, 0);

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    SELECT @Allowed = 1, @Completed = CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit)
    FROM dbo.Event AS e
    INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
    WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

    IF @ActionId = 1   -- people of the event: attendees and speakers
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        -- the people that match the search: seeks on the last and the first name, never an OR over the join
        DECLARE @AttendeeHits TABLE (Id int NOT NULL PRIMARY KEY);
        DECLARE @SpeakerHits TABLE (Id int NOT NULL PRIMARY KEY);
        IF @Search IS NOT NULL AND @Allowed = 1
        BEGIN
            INSERT INTO @AttendeeHits (Id)
            SELECT a.Id FROM Event.Attendee AS a WHERE a.EventId = @EventId AND a.LastName LIKE @Search + N'%'
            UNION
            SELECT a.Id FROM Event.Attendee AS a WHERE a.EventId = @EventId AND a.FirstName LIKE @Search + N'%';

            INSERT INTO @SpeakerHits (Id)
            SELECT s.Id FROM Event.Speaker AS s WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND s.LastName LIKE @Search + N'%'
            UNION
            SELECT s.Id FROM Event.Speaker AS s WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND s.FirstName LIKE @Search + N'%';
        END

        ;WITH People AS
        (
            SELECT CAST(a.Id AS bigint) AS RowId, CAST(1 AS tinyint) AS RoleId, a.FirstName, a.LastName, a.Email
            FROM Event.Attendee AS a
            WHERE a.EventId = @EventId AND @Allowed = 1 AND @RoleFilter IN (0, 1)
              AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @AttendeeHits AS h))
              AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
            UNION ALL
            SELECT CAST(s.Id AS bigint), CAST(2 AS tinyint), s.FirstName, s.LastName, CAST(NULL AS nvarchar(255))
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND @RoleFilter IN (0, 2)
              AND (@Search IS NULL OR s.Id IN (SELECT h.Id FROM @SpeakerHits AS h))
        )
        SELECT CASE WHEN p.RoleId = 1 THEN 'A' ELSE 'S' END + CAST(p.RowId AS varchar(12)) AS [Key], CONCAT(p.FirstName, N' ', p.LastName) AS Name, p.Email,
               CASE WHEN p.RoleId = 1 THEN N'Participant' ELSE N'Speaker' END AS Role
        FROM People AS p
        ORDER BY CASE WHEN @SortKey = 'role' AND @Desc = 0 THEN p.RoleId END ASC,
                 CASE WHEN @SortKey = 'role' AND @Desc = 1 THEN p.RoleId END DESC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN p.LastName END ASC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN p.FirstName END ASC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN p.LastName END DESC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN p.FirstName END DESC,
                 p.RoleId, p.RowId
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT (SELECT COUNT_BIG(*) FROM Event.Attendee AS a
                WHERE a.EventId = @EventId AND @Allowed = 1 AND @RoleFilter IN (0, 1)
                  AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @AttendeeHits AS h))
                  AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3))
             + (SELECT COUNT_BIG(*) FROM Event.Speaker AS s
                WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND @RoleFilter IN (0, 2)
                  AND (@Search IS NULL OR s.Id IN (SELECT h.Id FROM @SpeakerHits AS h))) AS TotalCount
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- the templates of the event: system first
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT TOP (200) t.Id, t.Title, t.IsSystem, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground
        FROM Event.BadgeTemplate AS t
        WHERE @Allowed = 1 AND t.EventId IS NULL
        UNION ALL
        SELECT TOP (200) t.Id, t.Title, t.IsSystem, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit)
        FROM Event.BadgeTemplate AS t
        WHERE @Allowed = 1 AND t.EventId = @EventId
        ORDER BY IsSystem DESC, Title, Id;
    END
    ELSE IF @ActionId = 3   -- one template
    BEGIN
        SELECT t.Id, t.Title, t.IsSystem, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground
        FROM Event.BadgeTemplate AS t
        WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId);
    END
    ELSE IF @ActionId = 4   -- add a template
    BEGIN
        IF @Allowed = 0
            SET @Result = 0;
        ELSE IF EXISTS (SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.EventId = @EventId AND t.Title = LTRIM(RTRIM(@Title))
                        UNION ALL
                        SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.EventId IS NULL AND t.Title = LTRIM(RTRIM(@Title)))
            SET @Result = -23;
        ELSE
        BEGIN
            INSERT INTO Event.BadgeTemplate (EventId, Title, BodyText, TextColor, FontSize, Alignment, BackgroundFile, IsSystem, CreatedBy)
            VALUES (@EventId, LTRIM(RTRIM(@Title)), @BodyText, @TextColor, @FontSize, @Alignment, @FileName, 0, @UserId);
            SET @Result = CAST(SCOPE_IDENTITY() AS int);
        END

        SELECT @Result AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
    END
    ELSE IF @ActionId = 5   -- delete a template
    BEGIN
        SELECT @NewId = t.Id, @IsSystem = t.IsSystem, @Stale = t.BackgroundFile
        FROM Event.BadgeTemplate AS t
        WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId);

        IF @NewId IS NULL
            SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        ELSE IF @IsSystem = 1
            SELECT -24 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        ELSE
        BEGIN
            DELETE FROM Event.BadgeTemplate WHERE Id = @Id AND EventId = @EventId AND IsSystem = 0;
            SELECT 1 AS Result, @Stale AS FileName;
        END
    END
    ELSE IF @ActionId = 6   -- print data: the header with the template, then the people of the keys
    BEGIN
        SELECT e.Name AS EventName, ISNULL(loc.Name, N'') AS Location, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground
        FROM dbo.Event AS e
        INNER JOIN Event.BadgeTemplate AS t ON t.Id = @Id AND (t.EventId IS NULL OR t.EventId = e.Id)
        LEFT JOIN Event.SupportData AS loc ON loc.Id = e.LocationId
        WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT CASE WHEN x.Kind = 'A' THEN 'A' ELSE 'S' END + CAST(x.RowId AS varchar(12)) AS [Key],
               CASE WHEN x.Kind = 'A' THEN CONCAT(a.FirstName, N' ', a.LastName) ELSE CONCAT(s.FirstName, N' ', s.LastName) END AS Name,
               CASE WHEN x.Kind = 'A' THEN N'Participant' ELSE N'Speaker' END AS Role
        FROM (SELECT TOP (200) CAST(k.[key] AS int) AS Position, LEFT(k.value, 1) AS Kind, TRY_CAST(SUBSTRING(k.value, 2, 9) AS int) AS RowId
              FROM OPENJSON(@Keys) AS k
              ORDER BY CAST(k.[key] AS int)) AS x
        LEFT JOIN Event.Attendee AS a ON x.Kind = 'A' AND a.Id = x.RowId AND a.EventId = @EventId
        LEFT JOIN Event.Speaker AS s ON x.Kind = 'S' AND s.Id = x.RowId AND s.EventId = @EventId AND s.IsDeleted = 0
        WHERE @Allowed = 1 AND (a.Id IS NOT NULL OR s.Id IS NOT NULL)
          AND EXISTS (SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.Id = @Id AND (t.EventId IS NULL OR t.EventId = @EventId))
        ORDER BY x.Position;
    END
    ELSE IF @ActionId = 7   -- the background file of a template
    BEGIN
        SELECT CAST(1 AS int) AS Result, t.BackgroundFile AS FileName
        FROM Event.BadgeTemplate AS t
        WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId)
        UNION ALL
        SELECT 0, CAST(NULL AS nvarchar(260))
        WHERE NOT EXISTS (SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId));
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
