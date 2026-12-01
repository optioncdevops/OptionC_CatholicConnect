-- Copy of an event with its setup (the Copy action of the event view page). ONLY FOR optionccom_ed (the legacy Event/Donor database); run with
-- sqlcmd -C -I -b -d optionccom_ed. Depends on 107 (Event tables) and the setup scripts 108 to 113 (tickets, discounts, registration form, speakers,
-- sponsors, budget, checklist, in-kind items, live stream, badges). Safe to run more than once (CREATE OR ALTER, no table change, no seed row).
--
-- Event.usp_Event_Copy @ParishId, @UserId, @Id  (one result row: Result)
--   Result > 0  the identifier of the new event.
--   Result = 0  the event does not exist in the parish (or is deleted).
--   Result = -2 the parish has no Planned status (Event.SupportData NodeId 4, SystemKey 2) to give the copy.
--
-- What is copied (one transaction; the source event is only read):
--   dbo.Event             the event row: description, mode, location, category, type, coordinator, fund raising, currency, global share. The name is
--                         "Copy of {name}" cut to 50 characters, and "(2)", "(3)" ... when that name is taken. The status is the parish's Planned status.
--                         The cover image is NOT copied (files stay with the source event).
--   Event.EventDetail     participants, tags, volunteer settings, greetings (not the organiser logo file).
--   Event.EventSetting    every on/off switch of the setup pages.
--   Event.RegistrationForm, RegistrationSetting, RegistrationQuestion.
--   Event.Ticket          the tickets that are not deleted, each with a NEW barcode (the barcode is unique).
--   Event.Discount, DiscountRange   the discounts that are not deleted, attached to the copied tickets.
--   Event.Speaker, Sponsor           the ones that are not deleted (logo files are NOT copied).
--   Event.InKindItem, Budget, ChecklistTask (every task starts not done), LiveStream, EventContact, BadgeTemplate (the parish's own templates, not the
--   system ones; background files are NOT copied).
--   NOT copied: bookings, attendees, orders, payments, donations, pledges, invitations, surveys, feedback, notifications, images, photo gallery, expenses.
-- Dates: when the start of the source event is already past, the copy is moved forward by whole days (the same local time of day, in the time zone
-- of the event) so that it starts in the future and stays an upcoming event that can be edited; the dates of the setup (ticket sales, registration
-- window, discount validity, task due dates, live stream times) move by the same number of days. A future event is copied with its own dates.
-- Plan: one seek on the primary key of dbo.Event, then seeks on the EventId indexes of the child tables (a few dozen rows at most). No list, no paging.

CREATE OR ALTER PROCEDURE Event.usp_Event_Copy
    @ParishId int,
    @UserId   int,
    @Id       int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @Name nvarchar(100), @TimeZoneId nvarchar(100), @StartsUtc datetime2, @NewStartsUtc datetime2, @PlannedId int;
    DECLARE @Shift int = 0, @NewId int, @Candidate nvarchar(100), @Suffix nvarchar(10), @Number int = 1;

    SELECT @Name = e.Name, @TimeZoneId = e.TimeZoneId, @StartsUtc = e.StartsAtUtc
    FROM dbo.Event AS e
    WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

    IF @@ROWCOUNT = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    SELECT TOP (1) @PlannedId = s.Id FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 4 AND s.SystemKey = 2 ORDER BY s.Id;

    IF @PlannedId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    -- Whole days to move the copy forward when the source has started already (0 for an upcoming event), in the local time of the event.
    IF @StartsUtc <= @Now
    BEGIN
        SET @Shift = DATEDIFF(MINUTE, @StartsUtc, @Now) / 1440 + 1;
        SET @NewStartsUtc = CAST(CAST(DATEADD(DAY, @Shift, CAST(@StartsUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0))) AS datetime2(0)) AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
    END
    ELSE
        SET @NewStartsUtc = @StartsUtc;

    -- The shift of the setup dates in whole days equals the shift of the event.
    DECLARE @ShiftDays int = DATEDIFF(DAY, CAST(@StartsUtc AS date), CAST(@NewStartsUtc AS date));

    DECLARE @TicketMap TABLE (OldId int NOT NULL PRIMARY KEY, NewId int NOT NULL);
    DECLARE @DiscountMap TABLE (OldId int NOT NULL PRIMARY KEY, NewId int NOT NULL);

    BEGIN TRY
        BEGIN TRANSACTION;

        -- A free name: "Copy of {name}", then "(2)", "(3)" ...
        SET @Candidate = LEFT(N'Copy of ' + @Name, 50);
        WHILE EXISTS (SELECT 1 FROM dbo.Event WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND Name = @Candidate AND IsDeleted = 0) AND @Number < 100
        BEGIN
            SET @Number += 1;
            SET @Suffix = N' (' + CAST(@Number AS nvarchar(3)) + N')';
            SET @Candidate = LEFT(N'Copy of ' + @Name, 50 - LEN(@Suffix)) + @Suffix;
        END

        INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId,
                               IsFundRaising, TargetAmount, CurrencyCode, IsGlobalShare, CoverFileName, IsDeleted, CreatedBy, CreatedAt)
        SELECT e.OrgId, @Candidate, e.Description, e.ModeOfEvent, @NewStartsUtc, DATEADD(MINUTE, DATEDIFF(MINUTE, e.StartsAtUtc, e.EndsAtUtc), @NewStartsUtc), e.TimeZoneId,
               e.LocationId, e.CategoryId, e.EventTypeId, @PlannedId, e.CoordinatorUserId, e.IsFundRaising, e.TargetAmount, e.CurrencyCode, e.IsGlobalShare, NULL, 0, @UserId, SYSUTCDATETIME()
        FROM dbo.Event AS e
        WHERE e.Id = @Id;

        SET @NewId = CAST(SCOPE_IDENTITY() AS int);

        INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, Tags, IsVolunteerRequired, MaxVolunteers, Greeting1, Greeting2, OrganizerLogoFileName, CreatedBy, CreatedAt)
        SELECT @NewId, d.NumberOfParticipants, d.Tags, d.IsVolunteerRequired, d.MaxVolunteers, d.Greeting1, d.Greeting2, NULL, @UserId, SYSUTCDATETIME()
        FROM Event.EventDetail AS d WHERE d.EventId = @Id;

        INSERT INTO Event.EventSetting (EventId, ChecklistEnabled, BudgetEnabled, DonationEnabled, InKindGiftsEnabled, RegistrationFormEnabled, DiscountsEnabled, SponsorsEnabled,
                                        SpeakersEnabled, PhotoGalleryEnabled, UpdatedBy, UpdatedAt)
        SELECT @NewId, s.ChecklistEnabled, s.BudgetEnabled, s.DonationEnabled, s.InKindGiftsEnabled, s.RegistrationFormEnabled, s.DiscountsEnabled, s.SponsorsEnabled,
               s.SpeakersEnabled, s.PhotoGalleryEnabled, @UserId, SYSUTCDATETIME()
        FROM Event.EventSetting AS s WHERE s.EventId = @Id;

        INSERT INTO Event.RegistrationForm (EventId, Title, Description, CreatedBy, CreatedAt)
        SELECT @NewId, f.Title, f.Description, @UserId, SYSUTCDATETIME() FROM Event.RegistrationForm AS f WHERE f.EventId = @Id;

        INSERT INTO Event.RegistrationSetting (EventId, IsRegistrationEnabled, StartDate, EndDate, MaxRegistrations, CreatedBy, CreatedAt)
        SELECT @NewId, r.IsRegistrationEnabled, DATEADD(DAY, @ShiftDays, r.StartDate), DATEADD(DAY, @ShiftDays, r.EndDate), r.MaxRegistrations, @UserId, SYSUTCDATETIME()
        FROM Event.RegistrationSetting AS r WHERE r.EventId = @Id;

        INSERT INTO Event.RegistrationQuestion (EventId, Label, InputType, Options, IsRequired, SortOrder, CreatedBy, CreatedAt)
        SELECT @NewId, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder, @UserId, SYSUTCDATETIME() FROM Event.RegistrationQuestion AS q WHERE q.EventId = @Id;

        -- Tickets one by one: every ticket gets its own random barcode ("TK" and 10 characters), as Event.usp_Ticket_Manage makes it.
        DECLARE @OldTicketId int = 0, @Barcode varchar(12), @Random varbinary(10), @NewTicketId int;
        WHILE 1 = 1
        BEGIN
            SELECT TOP (1) @OldTicketId = t.Id FROM Event.Ticket AS t WHERE t.EventId = @Id AND t.IsDeleted = 0 AND t.Id > @OldTicketId ORDER BY t.Id;
            IF @@ROWCOUNT = 0
                BREAK;

            SET @Random = CRYPT_GEN_RANDOM(10);
            SELECT @Barcode = 'TK' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(@Random, n.Position, 1) AS int) % 32) + 1, 1), '') WITHIN GROUP (ORDER BY n.Position)
            FROM (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position);

            INSERT INTO Event.Ticket (EventId, TicketTypeId, IsPaid, Price, Quantity, Description, SalesStartUtc, SalesEndUtc, MinPerOrder, MaxPerOrder, Barcode, IsDeleted, CreatedBy, CreatedAt)
            SELECT @NewId, t.TicketTypeId, t.IsPaid, t.Price, t.Quantity, t.Description, DATEADD(DAY, @ShiftDays, t.SalesStartUtc), DATEADD(DAY, @ShiftDays, t.SalesEndUtc),
                   t.MinPerOrder, t.MaxPerOrder, @Barcode, 0, @UserId, SYSUTCDATETIME()
            FROM Event.Ticket AS t WHERE t.Id = @OldTicketId;

            SET @NewTicketId = CAST(SCOPE_IDENTITY() AS int);
            INSERT INTO @TicketMap (OldId, NewId) VALUES (@OldTicketId, @NewTicketId);
        END

        MERGE Event.Discount AS target
        USING (SELECT d.Id AS OldId, m.NewId AS NewTicketId, d.Code, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.AppliesTo, d.TicketNumbers, d.ValidFrom, d.ValidTo, d.UsageLimit
               FROM Event.Discount AS d INNER JOIN @TicketMap AS m ON m.OldId = d.TicketId
               WHERE d.EventId = @Id AND d.IsDeleted = 0) AS source
        ON 1 = 0
        WHEN NOT MATCHED THEN
            INSERT (EventId, TicketId, Code, OfferType, BuyQuantity, GetQuantity, Value, AppliesTo, TicketNumbers, ValidFrom, ValidTo, UsageLimit, IsDeleted, CreatedBy, CreatedAt)
            VALUES (@NewId, source.NewTicketId, source.Code, source.OfferType, source.BuyQuantity, source.GetQuantity, source.Value, source.AppliesTo, source.TicketNumbers,
                    DATEADD(DAY, @ShiftDays, source.ValidFrom), DATEADD(DAY, @ShiftDays, source.ValidTo), source.UsageLimit, 0, @UserId, SYSUTCDATETIME())
        OUTPUT source.OldId, inserted.Id INTO @DiscountMap (OldId, NewId);

        INSERT INTO Event.DiscountRange (DiscountId, FromNumber, ToNumber)
        SELECT m.NewId, r.FromNumber, r.ToNumber FROM Event.DiscountRange AS r INNER JOIN @DiscountMap AS m ON m.OldId = r.DiscountId;

        INSERT INTO Event.Speaker (EventId, UserId, FirstName, LastName, Email, JobTitle, Organization, Profile, LogoFileName, IsDeleted, CreatedBy, CreatedAt)
        SELECT @NewId, s.UserId, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization, s.Profile, NULL, 0, @UserId, SYSUTCDATETIME()
        FROM Event.Speaker AS s WHERE s.EventId = @Id AND s.IsDeleted = 0;

        INSERT INTO Event.Sponsor (EventId, Name, SponsorshipType, DonationType, Amount, ItemName, ItemCount, LogoFileName, IsDeleted, CreatedBy, CreatedAt)
        SELECT @NewId, s.Name, s.SponsorshipType, s.DonationType, s.Amount, s.ItemName, s.ItemCount, NULL, 0, @UserId, SYSUTCDATETIME()
        FROM Event.Sponsor AS s WHERE s.EventId = @Id AND s.IsDeleted = 0;

        INSERT INTO Event.InKindItem (EventId, Name, RequiredQuantity, IsActive, CreatedBy, CreatedAt)
        SELECT @NewId, i.Name, i.RequiredQuantity, i.IsActive, @UserId, SYSUTCDATETIME() FROM Event.InKindItem AS i WHERE i.EventId = @Id;

        INSERT INTO Event.Budget (EventId, Name, CategoryId, EstimatedAmount, FundAllotted, Notes, CreatedBy, CreatedAt)
        SELECT @NewId, b.Name, b.CategoryId, b.EstimatedAmount, b.FundAllotted, b.Notes, @UserId, SYSUTCDATETIME() FROM Event.Budget AS b WHERE b.EventId = @Id;

        INSERT INTO Event.ChecklistTask (EventId, Title, DueDate, CategoryId, AssignedUserId, IsCompleted, CompletedAt, CompletedBy, IsImportant, SortOrder, CreatedBy, CreatedAt)
        SELECT @NewId, c.Title, DATEADD(DAY, @ShiftDays, c.DueDate), c.CategoryId, c.AssignedUserId, 0, NULL, NULL, c.IsImportant, c.SortOrder, @UserId, SYSUTCDATETIME()
        FROM Event.ChecklistTask AS c WHERE c.EventId = @Id;

        INSERT INTO Event.LiveStream (EventId, Title, Description, JoinUrl, MeetingId, Passcode, StartsAtUtc, EndsAtUtc, CreatedBy, CreatedAt)
        SELECT @NewId, l.Title, l.Description, l.JoinUrl, l.MeetingId, l.Passcode, DATEADD(DAY, @ShiftDays, l.StartsAtUtc), DATEADD(DAY, @ShiftDays, l.EndsAtUtc), @UserId, SYSUTCDATETIME()
        FROM Event.LiveStream AS l WHERE l.EventId = @Id;

        INSERT INTO Event.EventContact (OrgId, EventId, ContactId, CreatedBy, CreatedAt)
        SELECT c.OrgId, @NewId, c.ContactId, @UserId, SYSUTCDATETIME() FROM Event.EventContact AS c WHERE c.EventId = @Id;

        INSERT INTO Event.BadgeTemplate (EventId, Title, BodyText, TextColor, FontSize, Alignment, BackgroundFile, IsSystem, CreatedBy, CreatedAt)
        SELECT @NewId, b.Title, b.BodyText, b.TextColor, b.FontSize, b.Alignment, NULL, 0, @UserId, SYSUTCDATETIME()
        FROM Event.BadgeTemplate AS b WHERE b.EventId = @Id AND b.IsSystem = 0;

        COMMIT TRANSACTION;
        SELECT @NewId AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END
GO
