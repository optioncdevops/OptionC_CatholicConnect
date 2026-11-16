-- Event phase 5 (Participant Portal and Orders) on the legacy Event/Donor database optionccom_ed (owner decision 2026-11-16). Run ONLY against
-- optionccom_ed, after 104 to 110. The text of 092_Event_Participant.sql (Event.Participant, Event.ParticipantCode, Event.ParticipantNotification,
-- Event.usp_Participant_Manage, Event.usp_ParticipantNotification_Manage), 093_Event_Booking.sql (Event.Booking, Event.BookingItem, Event.BookingDiscount,
-- Event.Attendee, Event.AttendeeAnswer, Event.fn_TicketOrderDiscount, Event.usp_Booking_Manage), 094_Event_Discount_Pricing.sql (Event.usp_Discount_Manage
-- re-created: the price preview on the shared pricing function) and 095_Event_PublicEvent.sql (Event.usp_PublicEvent_Manage and the filtered index
-- IX_RegistrationSetting_Enabled), with only these changes (read the headers below for the rules, ActionIds and plan checks):
--   * the tenant column of dbo.Event is OrgId (script 107): every "event of the parish" check reads dbo.Event.OrgId; every procedure keeps its parameter
--     @ParishId, which carries the organisation id, so the Event API is unchanged;
--   * the organiser name of the public pages (the column ParishName of usp_PublicEvent_Manage ActionIds 1 and 2, the name the portal shows) is read from
--     dbo.Organizations (OrganizationName) instead of dbo.Parish (Name); the column keeps its name;
--   * the public event list (usp_PublicEvent_Manage ActionId 1: the find-events page and its count) no longer filters on a deleted parish: dbo.Organizations has no
--     IsDeleted column. It lists the events of every organisation, as the legacy EMS did; whether only organisations with a current EMS licence (IsEMSAccess,
--     DMSEndDate, script 104) should appear is an open owner question;
--   * a participant is not tied to an organisation: Event.Participant, the e-mail codes and the password handling (dbo.usp_Password_Encrypt and
--     dbo.fn_PasswordMatches, which exist on optionccom_ed with the same signatures and were checked) are unchanged. dbo.Country and dbo.State come from
--     002_dbo_Reference.sql (applied there, script 105).
--   * script 110 raised the compatibility level to 130 (the booking procedure uses OPENJSON and STRING_SPLIT).
-- Never run 092 to 095 on optionccom_ed, and never run this script on a database built from 001 to 103. Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

-- =====================================================================================================================================
-- From 092_Event_Participant.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
-- Event phase 5 (Participant Portal and Orders), part 1: the participants of the public event portal, their e-mail verification codes and their notifications.
-- Tables Event.Participant, Event.ParticipantCode, Event.ParticipantNotification; procedures Event.usp_Participant_Manage and Event.usp_ParticipantNotification_Manage.
-- Replaces the legacy procedures [EMS].[SaveParticipantRegistration], [EMS].[ParticipantLogin], [EMS].[UpdateParticipantPassword] and [EMS].[GetNotification] and the
-- inline UPDATE of [EMS].[Notifications], whose bodies are not available: the rules are re-specified from the callers (EMS_ParticipantAuthentication,
-- EMS_ParticipantsController, participantregistration.js, the participant pages) and recorded as decisions of
-- .claude/phases/Event/phase-5-participant-portal-and-orders/PHASE.md (P5-1 to P5-5, P5-13).
-- A participant is one account per e-mail (any letter case), not of a parish (decision EV3, P5-2). The password is encrypted with dbo.usp_Password_Encrypt and checked
-- with dbo.fn_PasswordMatches (EV10); no result set carries it. The e-mail verification code is never stored: only HASHBYTES('SHA2_256', '<participant id>:<code>'),
-- with an expiry and a try counter (P5-3); a new code replaces the previous one; a verified code is deleted.
-- The participant is ALWAYS @ParticipantId from the participant token (or the row found by the e-mail at sign-in); a row of another participant is "not found" (0).
-- Event.usp_Participant_Manage @ActionId, in ascending order with no gaps (DefaultNumber in the repository):
--   1 = sign up (One)              Result = the new id, or -1 the e-mail is used
--   2 = sign-in read (Two)          one row (Id, Email, FirstName, LastName, IsEmailVerified, IsActive, PasswordMatches) for the e-mail; no row when none
--   3 = profile (Three)             one row of the participant (no password); no row when none or inactive
--   4 = change password (Four)      Result 1, 0 not found or inactive, -3 the current password is wrong
--   5 = save a code (Five)          Result 1 (the code of @Code with @CodeMinutes of life, replaces the previous one), 0 not found
--   6 = verify a code (Six)         Result 1 (IsEmailVerified set, the code deleted), 0 not found, -4 no live code or expired, -5 wrong code, -7 too many tries
-- Event.usp_ParticipantNotification_Manage @ActionId:
--   1 = list (One)                  two result sets: one page (newest first), the total count
--   2 = summary (Two)               two result sets: the unread count, the latest 5
--   3 = mark read (Three)           Result 1, 0 not a notification of the participant
-- Indexes: UX_Participant_Email; PK_ParticipantCode (ParticipantId); IX_ParticipantNotification_ParticipantId_Id (ParticipantId, Id DESC) INCLUDE (IsRead): the list,
-- the summary and the unread count of one participant.
-- Writes: SET XACT_ABORT ON; the e-mail duplicate answered -1 also from the unique-index errors 2601 / 2627 (two sign-ups at once).
-- Depends on: 042_dbo_PasswordEncryption.sql (dbo.usp_Password_Encrypt, dbo.fn_PasswordMatches), dbo.Country, dbo.State, 082_dbo_Event.sql. Safe to run more than once.
-- Run with sqlcmd -I.
-- Plan check (2026-11-14, scratch database, 100,000 notifications of one participant inside a rolled-back transaction): ActionId 1 page 1 ParticipantNotification
-- 2 reads (IX_ParticipantNotification_ParticipantId_Id ORDERED), count 188 reads; ActionId 2 unread count 188, latest five 2 reads.

IF OBJECT_ID(N'Event.Participant', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Participant
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        Email             nvarchar(255)  NOT NULL,
        PasswordEncrypted varbinary(512) NOT NULL,
        FirstName         nvarchar(50)   NOT NULL,
        MiddleName        nvarchar(50)   NULL,
        LastName          nvarchar(50)   NOT NULL,
        DateOfBirth       date           NULL,
        Gender            tinyint        NULL,
        Phone             nvarchar(20)   NOT NULL,
        AddressLine1      nvarchar(100)  NOT NULL,
        AddressLine2      nvarchar(100)  NULL,
        City              nvarchar(50)   NOT NULL,
        StateId           int            NULL,
        ZipCode           nvarchar(10)   NOT NULL,
        CountryId         int            NULL,
        IsEmailVerified   bit            NOT NULL CONSTRAINT DF_Participant_IsEmailVerified DEFAULT (0),
        IsActive          bit            NOT NULL CONSTRAINT DF_Participant_IsActive DEFAULT (1),
        CreatedAt         datetime2(3)   NOT NULL CONSTRAINT DF_Participant_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt         datetime2(3)   NULL,
        CONSTRAINT PK_Participant PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Participant_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Participant_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT CK_Participant_Gender CHECK (Gender IS NULL OR Gender BETWEEN 1 AND 3)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Participant') AND name = N'UX_Participant_Email')
    CREATE UNIQUE INDEX UX_Participant_Email ON Event.Participant (Email);
GO

IF OBJECT_ID(N'Event.ParticipantCode', N'U') IS NULL
BEGIN
    CREATE TABLE Event.ParticipantCode
    (
        ParticipantId int           NOT NULL,
        CodeHash      varbinary(32) NOT NULL,
        ExpiresAtUtc  datetime2(0)  NOT NULL,
        Attempts      tinyint       NOT NULL CONSTRAINT DF_ParticipantCode_Attempts DEFAULT (0),
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_ParticipantCode_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ParticipantCode PRIMARY KEY CLUSTERED (ParticipantId),
        CONSTRAINT FK_ParticipantCode_Participant FOREIGN KEY (ParticipantId) REFERENCES Event.Participant (Id)
    );
END
GO

IF OBJECT_ID(N'Event.ParticipantNotification', N'U') IS NULL
BEGIN
    CREATE TABLE Event.ParticipantNotification
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        ParticipantId int           NOT NULL,
        EventId       int           NULL,
        Title         nvarchar(100) NOT NULL,
        Message       nvarchar(500) NOT NULL,
        IsRead        bit           NOT NULL CONSTRAINT DF_ParticipantNotification_IsRead DEFAULT (0),
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_ParticipantNotification_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ParticipantNotification PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ParticipantNotification_Participant FOREIGN KEY (ParticipantId) REFERENCES Event.Participant (Id),
        CONSTRAINT FK_ParticipantNotification_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.ParticipantNotification') AND name = N'IX_ParticipantNotification_ParticipantId_Id')
    CREATE INDEX IX_ParticipantNotification_ParticipantId_Id ON Event.ParticipantNotification (ParticipantId, Id DESC) INCLUDE (IsRead);
GO

CREATE OR ALTER PROCEDURE Event.usp_Participant_Manage
    @ActionId        int,
    @ParticipantId   int            = NULL,
    @Email           nvarchar(255)  = NULL,
    @Password        nvarchar(40)   = NULL,
    @NewPassword     nvarchar(40)   = NULL,
    @FirstName       nvarchar(50)   = NULL,
    @MiddleName      nvarchar(50)   = NULL,
    @LastName        nvarchar(50)   = NULL,
    @DateOfBirth     date           = NULL,
    @Gender          tinyint        = NULL,
    @Phone           nvarchar(20)   = NULL,
    @AddressLine1    nvarchar(100)  = NULL,
    @AddressLine2    nvarchar(100)  = NULL,
    @City            nvarchar(50)   = NULL,
    @StateId         int            = NULL,
    @ZipCode         nvarchar(10)   = NULL,
    @CountryId       int            = NULL,
    @Code            nvarchar(6)    = NULL,
    @CodeMinutes     int            = NULL,
    @MaxAttempts     int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @GivenPassword nvarchar(40), @PasswordEncrypted varbinary(512), @NewId int, @Hash varbinary(32), @Attempts int, @ExpiresAtUtc datetime2(0);
    SET @GivenPassword = @Password;
    SET @Email = LTRIM(RTRIM(@Email));

    IF @ActionId = 1   -- sign up
    BEGIN
        IF EXISTS (SELECT 1 FROM Event.Participant AS p WITH (UPDLOCK, HOLDLOCK) WHERE p.Email = @Email)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
        BEGIN TRY
            INSERT INTO Event.Participant (Email, PasswordEncrypted, FirstName, MiddleName, LastName, DateOfBirth, Gender, Phone, AddressLine1, AddressLine2, City, StateId,
                                           ZipCode, CountryId)
            VALUES (@Email, @PasswordEncrypted, LTRIM(RTRIM(@FirstName)), NULLIF(LTRIM(RTRIM(@MiddleName)), N''), LTRIM(RTRIM(@LastName)), @DateOfBirth, @Gender,
                    LTRIM(RTRIM(@Phone)), LTRIM(RTRIM(@AddressLine1)), NULLIF(LTRIM(RTRIM(@AddressLine2)), N''), LTRIM(RTRIM(@City)), @StateId, LTRIM(RTRIM(@ZipCode)), @CountryId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2   -- sign-in read: the account of the e-mail and whether the password matches
    BEGIN
        SELECT p.Id, p.Email, p.FirstName, p.LastName, p.IsEmailVerified, p.IsActive, dbo.fn_PasswordMatches(p.PasswordEncrypted, @GivenPassword) AS PasswordMatches
        FROM Event.Participant AS p
        WHERE p.Email = @Email;
    END
    ELSE IF @ActionId = 3   -- profile
    BEGIN
        SELECT p.Id, p.Email, p.FirstName, p.MiddleName, p.LastName, p.DateOfBirth, p.Gender, p.Phone, p.AddressLine1, p.AddressLine2, p.City, p.StateId,
               s.Name AS StateName, p.ZipCode, p.CountryId, c.Name AS CountryName, p.IsEmailVerified
        FROM Event.Participant AS p
        LEFT JOIN dbo.State AS s ON s.Id = p.StateId
        LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
        WHERE p.Id = @ParticipantId AND p.IsActive = 1;
    END
    ELSE IF @ActionId = 4   -- change password (the current password is checked here)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.Participant AS p WHERE p.Id = @ParticipantId AND p.IsActive = 1)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        EXEC dbo.usp_Password_Encrypt @Password = @NewPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
        UPDATE p
        SET PasswordEncrypted = @PasswordEncrypted, UpdatedAt = SYSUTCDATETIME()
        FROM Event.Participant AS p
        WHERE p.Id = @ParticipantId AND p.IsActive = 1 AND dbo.fn_PasswordMatches(p.PasswordEncrypted, @GivenPassword) = 1;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -3 END AS Result;
    END
    ELSE IF @ActionId = 5   -- save a verification code (replaces the previous one)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.Participant AS p WHERE p.Id = @ParticipantId AND p.IsActive = 1)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        SET @Hash = HASHBYTES('SHA2_256', CONCAT(CAST(@ParticipantId AS nvarchar(12)), N':', @Code));
        SET @ExpiresAtUtc = DATEADD(MINUTE, @CodeMinutes, SYSUTCDATETIME());
        MERGE Event.ParticipantCode WITH (HOLDLOCK) AS target
        USING (SELECT @ParticipantId AS ParticipantId) AS source ON target.ParticipantId = source.ParticipantId
        WHEN MATCHED THEN UPDATE SET CodeHash = @Hash, ExpiresAtUtc = @ExpiresAtUtc, Attempts = 0, CreatedAt = SYSUTCDATETIME()
        WHEN NOT MATCHED THEN INSERT (ParticipantId, CodeHash, ExpiresAtUtc) VALUES (@ParticipantId, @Hash, @ExpiresAtUtc);

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 6   -- verify a code
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.Participant AS p WHERE p.Id = @ParticipantId AND p.IsActive = 1)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;
        SELECT @Hash = c.CodeHash, @ExpiresAtUtc = c.ExpiresAtUtc, @Attempts = c.Attempts
        FROM Event.ParticipantCode AS c WITH (UPDLOCK)
        WHERE c.ParticipantId = @ParticipantId;

        IF @Hash IS NULL OR @ExpiresAtUtc <= SYSUTCDATETIME()
        BEGIN
            COMMIT TRANSACTION;
            SELECT -4 AS Result;
            RETURN;
        END

        IF @Attempts >= @MaxAttempts
        BEGIN
            COMMIT TRANSACTION;
            SELECT -7 AS Result;
            RETURN;
        END

        IF @Hash <> HASHBYTES('SHA2_256', CONCAT(CAST(@ParticipantId AS nvarchar(12)), N':', @Code))
        BEGIN
            UPDATE Event.ParticipantCode SET Attempts = Attempts + 1 WHERE ParticipantId = @ParticipantId;
            COMMIT TRANSACTION;
            SELECT CASE WHEN @Attempts + 1 >= @MaxAttempts THEN -7 ELSE -5 END AS Result;
            RETURN;
        END

        DELETE FROM Event.ParticipantCode WHERE ParticipantId = @ParticipantId;
        UPDATE Event.Participant SET IsEmailVerified = 1, UpdatedAt = SYSUTCDATETIME() WHERE Id = @ParticipantId;
        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_ParticipantNotification_Manage
    @ActionId       int,
    @ParticipantId  int,
    @NotificationId int = NULL,
    @PageNumber     int = 1,
    @PageSize       int = 10
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    IF @ActionId = 1   -- list: newest first
    BEGIN
        SELECT n.Id, n.EventId, e.Name AS EventName, n.Title, n.Message, n.IsRead, n.CreatedAt
        FROM Event.ParticipantNotification AS n
        LEFT JOIN dbo.Event AS e ON e.Id = n.EventId
        WHERE n.ParticipantId = @ParticipantId
        ORDER BY n.Id DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT_BIG(*) AS TotalCount FROM Event.ParticipantNotification AS n WHERE n.ParticipantId = @ParticipantId;
    END
    ELSE IF @ActionId = 2   -- summary: the unread count and the latest five
    BEGIN
        SELECT COUNT_BIG(*) AS UnreadCount FROM Event.ParticipantNotification AS n WHERE n.ParticipantId = @ParticipantId AND n.IsRead = 0;

        SELECT TOP (5) n.Id, n.EventId, e.Name AS EventName, n.Title, n.Message, n.IsRead, n.CreatedAt
        FROM Event.ParticipantNotification AS n
        LEFT JOIN dbo.Event AS e ON e.Id = n.EventId
        WHERE n.ParticipantId = @ParticipantId
        ORDER BY n.Id DESC;
    END
    ELSE IF @ActionId = 3   -- mark read
    BEGIN
        UPDATE Event.ParticipantNotification SET IsRead = 1 WHERE Id = @NotificationId AND ParticipantId = @ParticipantId;
        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS Result;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- =====================================================================================================================================
-- From 093_Event_Booking.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
-- Event phase 5 (Participant Portal and Orders), part 2: the bookings of the participants (tickets, attendees and their answers), the shared pricing of an order
-- and the staff orders list. Tables Event.Booking, Event.BookingItem, Event.BookingDiscount, Event.Attendee, Event.AttendeeAnswer; function
-- Event.fn_TicketOrderDiscount; procedure Event.usp_Booking_Manage. Replaces the legacy procedures [EMS].[SaveCustomParticipantRegistration],
-- [EMS].[GetMyEvents], [EMS].[GetRegistrationToUpdate], [EMS].[GetOrder] and the price part of [EMS].[ApplyTicketDiscountDetails], whose bodies are not available:
-- the rules are re-specified from the callers (participantregistration.js, registrationquestions.js, ViewMyEvents, ViewOrders) and recorded as decisions of
-- .claude/phases/Event/phase-5-participant-portal-and-orders/PHASE.md (P5-6 to P5-13, P5-16).
-- The browser sends only the ticket lines ({ticketId, quantity}) and the attendees with their answers; the server checks the sale rules, prices every line, numbers
-- the tickets and stores the totals (legacy defect C3 fixed). A booking with a total of 0 is Confirmed (2); otherwise it is Pending Payment (1) until a payment
-- provider confirms it (EV6; never before, legacy C2). Status 3 (Cancelled) is reserved: no action of this phase cancels.
-- Tickets sold = the attendees of the ticket in bookings that are not Cancelled. The number of a ticket is its place in the sale of its ticket (1 = first sold, P4-8):
-- an order continues after the highest number the ticket has given out.
-- Event.fn_TicketOrderDiscount(@TicketId, @Price, @FirstNumber, @Quantity, @Today, @DiscountsOn): one row per discount that applies to an order of @Quantity tickets
-- numbered @FirstNumber to @FirstNumber + @Quantity - 1 (DiscountId, Code, TicketCount, Amount). The phase 4 rules (089): live discounts of the ticket valid on @Today,
-- the Discounts module on, a paid ticket; a reduction is at most the price, a percentage is rounded to cents per ticket, offer 1 gives GetQuantity free of every
-- BuyQuantity + GetQuantity tickets; the usage limit counts the tickets each discount was already used for in bookings that are not Cancelled (P5-9).
-- Event.usp_Booking_Manage @ActionId, in ascending order with no gaps (DefaultNumber in the repository):
--   1 = create (One)            participant @ParticipantId, event @EventId, @Items JSON [{"TicketId":7,"Quantity":2}], @Attendees JSON
--                               [{"TicketId":7,"FirstName":"..","LastName":"..","Email":"..","Answers":[{"QuestionId":31,"Answer":".."}]}]; Result = the new booking id, or
--                               0 the event is not found, -6 Completed, -15 registration is closed (off, or today outside its dates), -16 a ticket is not on sale (not a
--                               live ticket of the event, or now outside its sales period), -14 a quantity is outside the tickets per order, -17 sold out (the ticket
--                               quantity, the event's number of participants or the max registrations), -20 the attendees do not match the quantities, -18 a required
--                               answer is missing, -19 an answer is not valid (a question of another event, a value that is not one of the question's values, a date
--                               that is not yyyy-MM-dd)
--   2 = my bookings (Two)       two result sets: one page of the participant's bookings (newest first), the total count
--   3 = my booking (Three)      five result sets of the participant's booking @BookingId: header, items, attendees, answers, the questions of the event; no header row
--                               when it is not the participant's
--   4 = update attendees (Four) @Attendees JSON [{"AttendeeId":1,"FirstName":"..","LastName":"..","Email":"..","Answers":[...]}] for every attendee of the booking;
--                               Result 1, or 0 not the participant's booking, -6 Completed, -20 the attendees are not exactly those of the booking, -18, -19
--   5 = orders (Five)           staff @ParishId: three result sets: the event header (EventName, IsCompleted; no row when the event is not of the parish), one page
--                               (sort createdAt (default newest first), buyer, amount; prefix search on the booking code or the buyer's e-mail), the total count
-- Indexes: UX_Booking_BookingCode, IX_Booking_EventId_Id (EventId, Id DESC) INCLUDE (Status, TotalAmount): the orders of an event; IX_Booking_ParticipantId_Id
-- (ParticipantId, Id DESC): my bookings; IX_BookingItem_BookingId; IX_BookingDiscount_DiscountId (DiscountId) INCLUDE (TicketCount): the usage of a discount;
-- UX_Attendee_TicketId_TicketNumber (one holder per number; also the highest number and the sold count of a ticket); IX_Attendee_EventId (EventId) INCLUDE
-- (BookingId): the participants of an event; IX_Attendee_BookingId; UX_Attendee_AttendeeCode; PK_AttendeeAnswer (AttendeeId, QuestionId).
-- Writes: SET XACT_ABORT ON, one transaction; the event row is locked (UPDLOCK, HOLDLOCK) before the capacity checks so two bookings cannot sell the same seat;
-- a refusal ends the transaction with COMMIT (nothing is written before the last check), so the procedure also works inside INSERT ... EXEC.
-- Depends on: 082, 083, 088, 089, 090 and 092. Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-14, scratch database CcEventScratch, 99,990 participants with one booking, one item and one attendee each on one event and 100,000
-- notifications of one participant, inserted inside a transaction that was rolled back; SET STATISTICS IO ON):
--   ActionId 5, page 1 (newest first):   Booking 32 reads (IX_Booking_EventId_Id ORDERED), the 10 rows' columns ~360 reads, count 300 reads.
--   ActionId 5, search by e-mail prefix: ~1,700 reads in all. First run: an OR of the booking code and the buyer's e-mail over the join computed the ticket names
--                                         of every booking before paging (BookingItem 123,606, Participant 75,579, SupportData 74,028 reads); fixed by collecting the
--                                         matching ids with two seeks (UX_Booking_BookingCode, UX_Participant_Email) and paging the ids before the display columns.
--   ActionId 5, sort by amount:           Booking 330 reads (sort of the event's bookings), count 300.
--   ActionId 2 (my bookings):             Booking 7 reads, BookingItem 5.
--   ActionId 1 over 99,990 sold:          Attendee 225 reads (IX_Attendee_EventId), Booking 300 (the status of the sold seats), the other reads 2 to 4 each.

IF OBJECT_ID(N'Event.Booking', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Booking
    (
        Id             int            IDENTITY (1, 1) NOT NULL,
        EventId        int            NOT NULL,
        ParticipantId  int            NOT NULL,
        BookingCode    varchar(12)    NOT NULL,
        Status         tinyint        NOT NULL,
        TicketAmount   decimal(18, 2) NOT NULL,
        DiscountAmount decimal(18, 2) NOT NULL,
        TotalAmount    decimal(18, 2) NOT NULL,
        CreatedAt      datetime2(3)   NOT NULL CONSTRAINT DF_Booking_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt      datetime2(3)   NULL,
        CONSTRAINT PK_Booking PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Booking_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_Booking_Participant FOREIGN KEY (ParticipantId) REFERENCES Event.Participant (Id),
        CONSTRAINT CK_Booking_Status CHECK (Status BETWEEN 1 AND 3),
        CONSTRAINT CK_Booking_Amounts CHECK (TicketAmount >= 0 AND DiscountAmount >= 0 AND TotalAmount = TicketAmount - DiscountAmount AND TotalAmount >= 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Booking') AND name = N'UX_Booking_BookingCode')
    CREATE UNIQUE INDEX UX_Booking_BookingCode ON Event.Booking (BookingCode);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Booking') AND name = N'IX_Booking_EventId_Id')
    CREATE INDEX IX_Booking_EventId_Id ON Event.Booking (EventId, Id DESC) INCLUDE (Status, TotalAmount);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Booking') AND name = N'IX_Booking_ParticipantId_Id')
    CREATE INDEX IX_Booking_ParticipantId_Id ON Event.Booking (ParticipantId, Id DESC);
GO

IF OBJECT_ID(N'Event.BookingItem', N'U') IS NULL
BEGIN
    CREATE TABLE Event.BookingItem
    (
        Id             int            IDENTITY (1, 1) NOT NULL,
        BookingId      int            NOT NULL,
        TicketId       int            NOT NULL,
        Quantity       smallint       NOT NULL,
        UnitPrice      decimal(18, 2) NOT NULL,
        TicketAmount   decimal(18, 2) NOT NULL,
        DiscountAmount decimal(18, 2) NOT NULL,
        TotalAmount    decimal(18, 2) NOT NULL,
        CONSTRAINT PK_BookingItem PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_BookingItem_Booking FOREIGN KEY (BookingId) REFERENCES Event.Booking (Id),
        CONSTRAINT FK_BookingItem_Ticket FOREIGN KEY (TicketId) REFERENCES Event.Ticket (Id),
        CONSTRAINT CK_BookingItem_Quantity CHECK (Quantity BETWEEN 1 AND 100)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.BookingItem') AND name = N'IX_BookingItem_BookingId')
    CREATE INDEX IX_BookingItem_BookingId ON Event.BookingItem (BookingId);
GO

IF OBJECT_ID(N'Event.BookingDiscount', N'U') IS NULL
BEGIN
    CREATE TABLE Event.BookingDiscount
    (
        BookingItemId int            NOT NULL,
        DiscountId    int            NOT NULL,
        TicketCount   int            NOT NULL,
        Amount        decimal(18, 2) NOT NULL,
        CONSTRAINT PK_BookingDiscount PRIMARY KEY CLUSTERED (BookingItemId, DiscountId),
        CONSTRAINT FK_BookingDiscount_BookingItem FOREIGN KEY (BookingItemId) REFERENCES Event.BookingItem (Id),
        CONSTRAINT FK_BookingDiscount_Discount FOREIGN KEY (DiscountId) REFERENCES Event.Discount (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.BookingDiscount') AND name = N'IX_BookingDiscount_DiscountId')
    CREATE INDEX IX_BookingDiscount_DiscountId ON Event.BookingDiscount (DiscountId) INCLUDE (TicketCount);
GO

IF OBJECT_ID(N'Event.Attendee', N'U') IS NULL
BEGIN
    CREATE TABLE Event.Attendee
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        BookingId     int           NOT NULL,
        BookingItemId int           NOT NULL,
        EventId       int           NOT NULL,
        TicketId      int           NOT NULL,
        TicketNumber  int           NOT NULL,
        AttendeeCode  varchar(12)   NOT NULL,
        FirstName     nvarchar(50)  NOT NULL,
        LastName      nvarchar(50)  NOT NULL,
        Email         nvarchar(255) NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_Attendee_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_Attendee PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Attendee_Booking FOREIGN KEY (BookingId) REFERENCES Event.Booking (Id),
        CONSTRAINT FK_Attendee_BookingItem FOREIGN KEY (BookingItemId) REFERENCES Event.BookingItem (Id),
        CONSTRAINT FK_Attendee_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT FK_Attendee_Ticket FOREIGN KEY (TicketId) REFERENCES Event.Ticket (Id),
        CONSTRAINT CK_Attendee_TicketNumber CHECK (TicketNumber >= 1)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Attendee') AND name = N'UX_Attendee_TicketId_TicketNumber')
    CREATE UNIQUE INDEX UX_Attendee_TicketId_TicketNumber ON Event.Attendee (TicketId, TicketNumber) INCLUDE (BookingId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Attendee') AND name = N'UX_Attendee_AttendeeCode')
    CREATE UNIQUE INDEX UX_Attendee_AttendeeCode ON Event.Attendee (AttendeeCode);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Attendee') AND name = N'IX_Attendee_EventId')
    CREATE INDEX IX_Attendee_EventId ON Event.Attendee (EventId) INCLUDE (BookingId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Attendee') AND name = N'IX_Attendee_BookingId')
    CREATE INDEX IX_Attendee_BookingId ON Event.Attendee (BookingId);
GO

IF OBJECT_ID(N'Event.AttendeeAnswer', N'U') IS NULL
BEGIN
    CREATE TABLE Event.AttendeeAnswer
    (
        AttendeeId int            NOT NULL,
        QuestionId int            NOT NULL,
        Answer     nvarchar(1000) NOT NULL,
        CONSTRAINT PK_AttendeeAnswer PRIMARY KEY CLUSTERED (AttendeeId, QuestionId),
        CONSTRAINT FK_AttendeeAnswer_Attendee FOREIGN KEY (AttendeeId) REFERENCES Event.Attendee (Id),
        CONSTRAINT FK_AttendeeAnswer_Question FOREIGN KEY (QuestionId) REFERENCES Event.RegistrationQuestion (Id)
    );
END
GO

-- The discounts that apply to one order of a ticket (see the header). Inline, so the callers' plans see through it.
CREATE OR ALTER FUNCTION Event.fn_TicketOrderDiscount
(
    @TicketId    int,
    @Price       decimal(18, 2),
    @FirstNumber int,
    @Quantity    int,
    @Today       date,
    @DiscountsOn bit
)
RETURNS TABLE
AS
RETURN
    WITH Numbers AS
    (
        -- the ticket numbers of the order (at most 100, the largest tickets per order): constant rows, no table read
        SELECT TOP (@Quantity) @FirstNumber - 1 + CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS int) AS Number
        FROM (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS a (Digit) CROSS JOIN (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS b (Digit)
    ),
    Live AS
    (
        SELECT d.Id, d.Code, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value,
               CASE WHEN d.UsageLimit IS NULL THEN NULL
                    ELSE d.UsageLimit - ISNULL((SELECT SUM(bd.TicketCount)
                                                FROM Event.BookingDiscount AS bd
                                                INNER JOIN Event.BookingItem AS bi ON bi.Id = bd.BookingItemId
                                                INNER JOIN Event.Booking AS b ON b.Id = bi.BookingId
                                                WHERE bd.DiscountId = d.Id AND b.Status <> 3), 0) END AS Remaining
        FROM Event.Discount AS d
        WHERE d.TicketId = @TicketId AND d.IsDeleted = 0 AND @DiscountsOn = 1 AND @Price > 0
          AND (d.ValidFrom IS NULL OR d.ValidFrom <= @Today) AND (d.ValidTo IS NULL OR d.ValidTo >= @Today)
    ),
    PerTicket AS    -- offers 2 and 3: the discount of each ticket number of the order, numbered per discount for the usage limit
    (
        SELECT l.Id, l.Code, l.Remaining,
               CASE WHEN l.OfferType = 2 THEN CASE WHEN l.Value < @Price THEN l.Value ELSE @Price END ELSE ROUND(@Price * l.Value / 100, 2) END AS Amount,
               ROW_NUMBER() OVER (PARTITION BY l.Id ORDER BY n.Number) AS Used
        FROM Numbers AS n
        INNER JOIN Event.DiscountRange AS r ON n.Number BETWEEN r.FromNumber AND r.ToNumber
        INNER JOIN Live AS l ON l.Id = r.DiscountId
        WHERE l.OfferType IN (2, 3)
    ),
    Applied AS
    (
        SELECT p.Id AS DiscountId, p.Code, COUNT_BIG(*) AS TicketCount, SUM(p.Amount) AS Amount
        FROM PerTicket AS p
        WHERE p.Remaining IS NULL OR p.Used <= p.Remaining
        GROUP BY p.Id, p.Code
        UNION ALL
        -- offer 1: of every BuyQuantity + GetQuantity tickets of the order, GetQuantity are free (at most the remaining usage)
        SELECT f.Id, f.Code, f.Free, @Price * f.Free
        FROM Live AS l
        CROSS APPLY (SELECT l.Id, l.Code,
                            CAST(CASE WHEN l.Remaining IS NOT NULL AND l.Remaining < (@Quantity / (l.BuyQuantity + l.GetQuantity)) * l.GetQuantity
                                      THEN CASE WHEN l.Remaining > 0 THEN l.Remaining ELSE 0 END
                                      ELSE (@Quantity / (l.BuyQuantity + l.GetQuantity)) * l.GetQuantity END AS bigint) AS Free) AS f
        WHERE l.OfferType = 1
    )
    SELECT a.DiscountId, a.Code, CAST(a.TicketCount AS int) AS TicketCount, CAST(a.Amount AS decimal(18, 2)) AS Amount
    FROM Applied AS a
    WHERE a.TicketCount > 0 AND a.Amount > 0;
GO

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
        WHERE b.EventId = @EventId AND @Allowed = 1 AND (@Search IS NULL OR b.Id IN (SELECT h.Id FROM @Hits AS h))
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- =====================================================================================================================================
-- From 094_Event_Discount_Pricing.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
-- Event phase 5 (Participant Portal and Orders), part 3: Event.usp_Discount_Manage re-created so that its price preview (ActionId 7) uses the shared pricing of
-- Event.fn_TicketOrderDiscount (script 093), the same function the booking (Event.usp_Booking_Manage ActionId 1) and the public preview
-- (Event.usp_PublicEvent_Manage ActionId 4) use. The preview now numbers the tickets of the order after the highest number the ticket has given out (phase 4 used
-- 1 to @Quantity until tickets were sold, P4-12) and a discount's usage limit counts the tickets it was already used for (P5-9). ActionIds 1 to 6 and every result
-- code are unchanged from 089_Event_Discount.sql (whose header documents them); script 089 is not edited (an applied script is never changed).
-- ActionId 7 = price preview (Seven): one row: Result (1, 0 ticket or event not found, -14 quantity outside the tickets per order), TicketName, UnitPrice, Quantity,
-- TicketAmount, DiscountAmount, TotalAmount, DiscountCodes.
-- Depends on: 089_Event_Discount.sql, 093_Event_Booking.sql. Safe to run more than once. Run with sqlcmd -I.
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
        DECLARE @FirstNumber int = ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = @TicketId), 0) + 1;

        SELECT 1 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity, @TicketPrice * @Quantity AS TicketAmount,
               CAST(ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS DiscountAmount, CAST(@TicketPrice * @Quantity - ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS TotalAmount,
               STRING_AGG(f.Code, N', ') WITHIN GROUP (ORDER BY f.Code) AS DiscountCodes
        FROM Event.fn_TicketOrderDiscount(@TicketId, @TicketPrice, @FirstNumber, @Quantity, @Today, @DiscountsOn) AS f;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- =====================================================================================================================================
-- From 095_Event_PublicEvent.sql (text unchanged except for the optionccom_ed changes listed in the header of this script)
-- =====================================================================================================================================
-- Event phase 5 (Participant Portal and Orders), part 4: the anonymous reads of the public event portal. Procedure Event.usp_PublicEvent_Manage and the filtered
-- index IX_RegistrationSetting_Enabled. Replaces the anonymous legacy reads view-events (Status 4), get-event-by-id, get-tickets, applyDiscountDetail and
-- get-registration-Questions (procedures Event_GetEventDetails, Event_GetEventDetailsById, GetTickets, ApplyTicketDiscountDetails, GetRegistrationQuestions), whose
-- bodies are not available; decisions P5-6 and P5-15 of .claude/phases/Event/phase-5-participant-portal-and-orders/PHASE.md.
-- A public event: not deleted and registration enabled in its settings (Event.RegistrationSetting.IsRegistrationEnabled = 1). Anything else answers no row
-- (the service answers 404), never data: the legacy accepted any id (C4). No parish and no user: these reads run without a token.
-- Event.usp_PublicEvent_Manage @ActionId, in ascending order with no gaps (DefaultNumber in the repository):
--   1 = find events (One)       two result sets: one page of the public events that have not ended and are not Completed (sort by start, then id; prefix search on
--                               the name), the total count
--   2 = event (Two)             five result sets: the event (no row when it is not public), its images, its speakers, its sponsors, its latest 50 photos; the
--                               speakers, sponsors and photos only when their module is on in the event settings
--   3 = tickets (Three)         three result sets: the header (EventName, CurrencyCode, RegistrationOpen; no row when not public), the live tickets with what is
--                               left (Remaining NULL = unlimited) and whether they are on sale now, the offers of today of those tickets (Discounts module on)
--   4 = price preview (Four)    one row as Event.usp_Discount_Manage ActionId 7 (Result 1, 0 not found or not public, -14 outside the tickets per order)
--   5 = registration form (Five) two result sets: the header (EventName, Title, Description; no row when not public), the questions in their order
--   6 = file name (Six)         one row (FileName) of a public image of the event: @Kind 1 event image (@FileId), 2 organizer logo, 3 speaker logo (@FileId),
--                               4 sponsor logo (@FileId), 5 photo (@FileId); the speakers, sponsors and photos only when their module is on; no row otherwise
-- Indexes: IX_RegistrationSetting_Enabled (EventId) WHERE IsRegistrationEnabled = 1 (the public events, a small part of all events), the primary keys of dbo.Event
-- and Event.EventDetail; the content tables' event indexes (085 to 088).
-- Depends on: 082 to 090, 093 (sold tickets), 094 (pricing). Safe to run more than once. Run with sqlcmd -I.
-- Plan check (2026-11-14, scratch database, 99,990 sold seats of one ticket inside a rolled-back transaction): ActionId 3 (tickets with what is left) Booking 600 and
-- Attendee 7 reads; ActionId 4 (preview, first number after 99,990) 30 reads in all. ActionId 1 (find events) reads only the events with registration enabled
-- (IX_RegistrationSetting_Enabled); it was checked on the few public events of the scratch database only.

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.RegistrationSetting') AND name = N'IX_RegistrationSetting_Enabled')
    CREATE INDEX IX_RegistrationSetting_Enabled ON Event.RegistrationSetting (EventId) INCLUDE (StartDate, EndDate, MaxRegistrations) WHERE IsRegistrationEnabled = 1;
GO

CREATE OR ALTER PROCEDURE Event.usp_PublicEvent_Manage
    @ActionId   int,
    @EventId    int           = NULL,
    @TicketId   int           = NULL,
    @Quantity   int           = NULL,
    @Kind       tinyint       = NULL,
    @FileId     int           = NULL,
    @PageNumber int           = 1,
    @PageSize   int           = 10,
    @Search     nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Now datetime2(0) = SYSUTCDATETIME(), @Public bit = 0, @TimeZoneId nvarchar(50),
            @Today date, @DiscountsOn bit, @SpeakersOn bit, @SponsorsOn bit, @PhotosOn bit, @TicketName nvarchar(50), @TicketPrice decimal(18, 2),
            @MinPerOrder smallint, @MaxPerOrder smallint, @FirstNumber int;

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId <> 1
        SELECT @Public = 1, @TimeZoneId = e.TimeZoneId, @DiscountsOn = CAST(ISNULL(st.DiscountsEnabled, 1) AS bit), @SpeakersOn = CAST(ISNULL(st.SpeakersEnabled, 1) AS bit),
               @SponsorsOn = CAST(ISNULL(st.SponsorsEnabled, 1) AS bit), @PhotosOn = CAST(ISNULL(st.PhotoGalleryEnabled, 1) AS bit)
        FROM dbo.Event AS e
        INNER JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id AND rs.IsRegistrationEnabled = 1
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.IsDeleted = 0;

    IF @TimeZoneId IS NOT NULL
        SET @Today = CAST(@Now AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);

    IF @ActionId = 1   -- find events
    BEGIN
        SELECT e.Id, e.Name, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate, e.TimeZoneId,
               l.Name AS LocationName, p.OrganizationName AS ParishName,
               (SELECT TOP (1) i.Id FROM Event.EventImage AS i WHERE i.EventId = e.Id ORDER BY i.SortOrder, i.Id) AS CoverImageId
        FROM Event.RegistrationSetting AS rs
        INNER JOIN dbo.Event AS e ON e.Id = rs.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN dbo.Organizations AS p ON p.OrganizationId = e.OrgId
        WHERE rs.IsRegistrationEnabled = 1 AND e.IsDeleted = 0 AND e.EndsAtUtc > @Now AND ISNULL(s.SystemKey, 0) <> 1
          AND (@Search IS NULL OR e.Name LIKE @Search + N'%')
        ORDER BY e.StartsAtUtc, e.Id
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT_BIG(*) AS TotalCount
        FROM Event.RegistrationSetting AS rs
        INNER JOIN dbo.Event AS e ON e.Id = rs.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN dbo.Organizations AS p ON p.OrganizationId = e.OrgId
        WHERE rs.IsRegistrationEnabled = 1 AND e.IsDeleted = 0 AND e.EndsAtUtc > @Now AND ISNULL(s.SystemKey, 0) <> 1
          AND (@Search IS NULL OR e.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- the event page
    BEGIN
        SELECT e.Id, e.Name, e.Description, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate,
               CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EndTime, e.TimeZoneId,
               l.Name AS LocationName, p.OrganizationName AS ParishName, d.Greeting1, d.Greeting2, e.CurrencyCode,
               CAST(CASE WHEN d.OrganizerLogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasOrganizerLogo,
               CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CAST(CASE WHEN ISNULL(s.SystemKey, 0) <> 1 AND @Today BETWEEN rs.StartDate AND rs.EndDate THEN 1 ELSE 0 END AS bit) AS RegistrationOpen,
               rs.StartDate AS RegistrationStartDate, rs.EndDate AS RegistrationEndDate
        FROM dbo.Event AS e
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        INNER JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN dbo.Organizations AS p ON p.OrganizationId = e.OrgId
        WHERE e.Id = @EventId AND @Public = 1;

        SELECT i.Id, i.SortOrder FROM Event.EventImage AS i WHERE i.EventId = @EventId AND @Public = 1 ORDER BY i.SortOrder, i.Id;

        SELECT sp.Id, sp.FirstName, sp.LastName, sp.JobTitle, sp.Organization, sp.Profile, CAST(CASE WHEN sp.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM Event.Speaker AS sp
        WHERE sp.EventId = @EventId AND sp.IsDeleted = 0 AND @Public = 1 AND @SpeakersOn = 1
        ORDER BY sp.LastName, sp.FirstName, sp.Id;

        SELECT so.Id, so.Name, so.SponsorshipType, CAST(CASE WHEN so.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM Event.Sponsor AS so
        WHERE so.EventId = @EventId AND so.IsDeleted = 0 AND @Public = 1 AND @SponsorsOn = 1
        ORDER BY so.SponsorshipType, so.Name, so.Id;

        SELECT TOP (50) ph.Id FROM Event.EventPhoto AS ph WHERE ph.EventId = @EventId AND @Public = 1 AND @PhotosOn = 1 ORDER BY ph.Id DESC;
    END
    ELSE IF @ActionId = 3   -- tickets on sale and their offers of today
    BEGIN
        SELECT e.Name AS EventName, e.CurrencyCode,
               CAST(CASE WHEN ISNULL(s.SystemKey, 0) <> 1 AND @Today BETWEEN rs.StartDate AND rs.EndDate THEN 1 ELSE 0 END AS bit) AS RegistrationOpen
        FROM dbo.Event AS e
        INNER JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        WHERE e.Id = @EventId AND @Public = 1;

        SELECT t.Id, sd.Name, t.Description, t.IsPaid, t.Price, t.Quantity,
               CASE WHEN t.Quantity = 0 THEN NULL
                    ELSE t.Quantity - (SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
                                       WHERE a.TicketId = t.Id AND b.Status <> 3) END AS Remaining,
               t.MinPerOrder, t.MaxPerOrder,
               CONVERT(char(10), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesStartDate,
               CONVERT(char(5), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesStartTime,
               CONVERT(char(10), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesEndDate,
               CONVERT(char(5), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesEndTime,
               CAST(CASE WHEN t.SalesStartUtc <= @Now AND t.SalesEndUtc > @Now THEN 1 ELSE 0 END AS bit) AS IsOnSale
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Public = 1
        ORDER BY sd.Name, t.Id;

        SELECT d.TicketId, d.Code, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.AppliesTo, d.TicketNumbers, d.ValidTo
        FROM Event.Discount AS d
        INNER JOIN Event.Ticket AS t ON t.Id = d.TicketId AND t.IsDeleted = 0 AND t.IsPaid = 1
        WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Public = 1 AND @DiscountsOn = 1
          AND (d.ValidFrom IS NULL OR d.ValidFrom <= @Today) AND (d.ValidTo IS NULL OR d.ValidTo >= @Today)
        ORDER BY d.TicketId, d.Code;
    END
    ELSE IF @ActionId = 4   -- public price preview of one order of a ticket
    BEGIN
        SELECT @TicketName = sd.Name, @TicketPrice = t.Price, @MinPerOrder = t.MinPerOrder, @MaxPerOrder = t.MaxPerOrder
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.Id = @TicketId AND t.EventId = @EventId AND t.IsDeleted = 0 AND @Public = 1;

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

        SET @FirstNumber = ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = @TicketId), 0) + 1;

        SELECT 1 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity, @TicketPrice * @Quantity AS TicketAmount,
               CAST(ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS DiscountAmount, CAST(@TicketPrice * @Quantity - ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS TotalAmount,
               STRING_AGG(f.Code, N', ') WITHIN GROUP (ORDER BY f.Code) AS DiscountCodes
        FROM Event.fn_TicketOrderDiscount(@TicketId, @TicketPrice, @FirstNumber, @Quantity, @Today, @DiscountsOn) AS f;
    END
    ELSE IF @ActionId = 5   -- registration form
    BEGIN
        SELECT e.Name AS EventName, f.Title, f.Description
        FROM dbo.Event AS e
        LEFT JOIN Event.RegistrationForm AS f ON f.EventId = e.Id
        WHERE e.Id = @EventId AND @Public = 1;

        SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
        FROM Event.RegistrationQuestion AS q
        WHERE q.EventId = @EventId AND @Public = 1
        ORDER BY q.SortOrder, q.Id;
    END
    ELSE IF @ActionId = 6   -- the file name of a public image
    BEGIN
        IF @Kind = 1
            SELECT i.FileName FROM Event.EventImage AS i WHERE i.Id = @FileId AND i.EventId = @EventId AND @Public = 1;
        ELSE IF @Kind = 2
            SELECT d.OrganizerLogoFileName AS FileName FROM Event.EventDetail AS d WHERE d.EventId = @EventId AND d.OrganizerLogoFileName IS NOT NULL AND @Public = 1;
        ELSE IF @Kind = 3
            SELECT sp.LogoFileName AS FileName FROM Event.Speaker AS sp
            WHERE sp.Id = @FileId AND sp.EventId = @EventId AND sp.IsDeleted = 0 AND sp.LogoFileName IS NOT NULL AND @Public = 1 AND @SpeakersOn = 1;
        ELSE IF @Kind = 4
            SELECT so.LogoFileName AS FileName FROM Event.Sponsor AS so
            WHERE so.Id = @FileId AND so.EventId = @EventId AND so.IsDeleted = 0 AND so.LogoFileName IS NOT NULL AND @Public = 1 AND @SponsorsOn = 1;
        ELSE IF @Kind = 5
            SELECT ph.FileName FROM Event.EventPhoto AS ph WHERE ph.Id = @FileId AND ph.EventId = @EventId AND @Public = 1 AND @PhotosOn = 1;
        ELSE
            SELECT CAST(NULL AS nvarchar(255)) AS FileName WHERE 1 = 0;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
