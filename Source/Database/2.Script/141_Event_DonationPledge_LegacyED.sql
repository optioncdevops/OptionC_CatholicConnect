-- Event: Donate Now on the public event page (the legacy preview page's "Donate Now" button, owner decision 2026-11-19: a PLEDGE, nothing is charged). Run ONLY against
-- optionccom_ed, after 118 (Event.Donation, Event.usp_Donation_Manage), 105 and 107 (dbo.Event, Event.EventSetting, Event.fn_EventIsCompleted) and 111 / 126 (the public
-- procedure this script re-creates). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.
--   * Event.DonationPledge (new, nothing in the legacy or in Event.Donation is touched): a pledge is a PROMISE of money, not money received, so it is kept apart from
--     Event.Donation. The donation list total, the dashboard "Collected Amount" (137) and the budget "fund raised" figure stay the sums of Event.Donation and do not include
--     pledges. Columns: Id, EventId (FK dbo.Event), FirstName and LastName nvarchar(50), Email nvarchar(255) (stored in lower case), Amount decimal(18,2) CHECK 1.00 to
--     99,999,999.99 (the organiser form's maximum), Message nvarchar(500) NULL, CreatedAt. A pledge from the portal has no payment type and no user.
--   * Event.usp_DonationPledge_Manage @ActionId, in ascending order with no gaps:
--       1 add a pledge (PUBLIC, anonymous caller): locks the event row (so the checks below cannot race), then returns the new id (> 0) or
--           0 the event does not exist, is deleted or is not open to the public (the public rule of Event.usp_PublicEvent_Manage: registration enabled),
--          -6 the event is Completed, -9 the Donation module is switched off for the event, -11 the event is not a fund-raising event,
--          -12 the same e-mail address pledged to this event within @CooldownMinutes (default 60), -13 the event already has @MaxPerHour (default 100) pledges in the last hour.
--       2 organiser list: the header (EventName, IsCompleted, IsModuleEnabled, CurrencyCode, TotalAmount of the pledges of the event), one page, then the total count;
--          the event must be an event of @ParishId (the organisation id), else the header is empty. Search = prefix of first name, last name or e-mail; sort date (default,
--          newest first), name, amount.
--       3 organiser delete (hard): returns 1, or 0 not found, -6 Completed, -9 module off.
--   * Event.usp_PublicEvent_Manage is re-created from the text deployed on optionccom_ed (111 / 126) with ONE change, in ActionId 2 (the event page): the header gains
--     IsFundRaising and DonationEnabled (the Donation switch of the event, on when the event has no setting row), which the portal reads to show the Donate Now button.
--     Every other action and column is unchanged.
-- Plan: the pledge list reads IX_DonationPledge_EventId_CreatedAt (one event, newest first) and the abuse checks read IX_DonationPledge_EventId_Email_CreatedAt, so both stay
-- on one event's rows however many pledges the table holds.
IF OBJECT_ID(N'Event.DonationPledge', N'U') IS NULL
BEGIN
    CREATE TABLE Event.DonationPledge
    (
        Id        int            IDENTITY (1, 1) NOT NULL,
        EventId   int            NOT NULL,
        FirstName nvarchar(50)   NOT NULL,
        LastName  nvarchar(50)   NOT NULL,
        Email     nvarchar(255)  NOT NULL,
        Amount    decimal(18, 2) NOT NULL,
        Message   nvarchar(500)  NULL,
        CreatedAt datetime2(3)   NOT NULL CONSTRAINT DF_DonationPledge_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_DonationPledge PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_DonationPledge_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_DonationPledge_Amount CHECK (Amount >= 1.00 AND Amount <= 99999999.99)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.DonationPledge') AND name = N'IX_DonationPledge_EventId_CreatedAt')
    CREATE INDEX IX_DonationPledge_EventId_CreatedAt ON Event.DonationPledge (EventId, CreatedAt DESC, Id DESC) INCLUDE (FirstName, LastName, Email, Amount);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.DonationPledge') AND name = N'IX_DonationPledge_EventId_Email_CreatedAt')
    CREATE INDEX IX_DonationPledge_EventId_Email_CreatedAt ON Event.DonationPledge (EventId, Email, CreatedAt DESC);
GO

CREATE OR ALTER PROCEDURE Event.usp_DonationPledge_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @EventId         int            = NULL,
    @Id              int            = NULL,
    @FirstName       nvarchar(50)   = NULL,
    @LastName        nvarchar(50)   = NULL,
    @Email           nvarchar(255)  = NULL,
    @Amount          decimal(18, 2) = NULL,
    @Message         nvarchar(500)  = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0,
    @CooldownMinutes int            = 60,
    @MaxPerHour      int            = 100
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @IsFundRaising bit, @DonationOn bit, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize,
            @Since datetime2(3) = DATEADD(MINUTE, -@CooldownMinutes, SYSUTCDATETIME()), @HourAgo datetime2(3) = DATEADD(HOUR, -1, SYSUTCDATETIME());

    SET @FirstName = LTRIM(RTRIM(@FirstName));
    SET @LastName = LTRIM(RTRIM(@LastName));
    SET @Email = LOWER(LTRIM(RTRIM(@Email)));
    SET @Message = NULLIF(LTRIM(RTRIM(@Message)), N'');
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    -- An unknown or empty sort falls back to the date, newest first.
    IF @SortBy IS NULL OR @SortBy NOT IN (N'date', N'name', N'amount')
    BEGIN
        SET @SortBy = N'date';
        SET @SortDescending = 1;
    END

    IF @ActionId = 1        -- add a pledge (public)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Found = 1, @IsFundRaising = e.IsFundRaising, @DonationOn = CAST(ISNULL(st.DonationEnabled, 1) AS bit)
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id AND rs.IsRegistrationEnabled = 1
            LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
            WHERE e.Id = @EventId AND e.IsDeleted = 0;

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

            IF @DonationOn = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -9 AS Result;
                RETURN;
            END

            IF @IsFundRaising = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -11 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.DonationPledge WHERE EventId = @EventId AND Email = @Email AND CreatedAt > @Since)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -12 AS Result;
                RETURN;
            END

            IF (SELECT COUNT_BIG(*) FROM Event.DonationPledge WHERE EventId = @EventId AND CreatedAt > @HourAgo) >= @MaxPerHour
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -13 AS Result;
                RETURN;
            END

            INSERT INTO Event.DonationPledge (EventId, FirstName, LastName, Email, Amount, Message)
            VALUES (@EventId, @FirstName, @LastName, @Email, @Amount, @Message);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- organiser list: the header with the total, one page, then the total count
    BEGIN
        SELECT @Allowed = 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;

        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.DonationEnabled, 1) AS bit) AS IsModuleEnabled, e.CurrencyCode,
               ISNULL(x.TotalAmount, 0) AS TotalAmount
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        OUTER APPLY (SELECT SUM(p.Amount) AS TotalAmount FROM Event.DonationPledge AS p WHERE p.EventId = e.Id) AS x
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT p.Id, p.FirstName, p.LastName, p.Email, p.Amount, p.Message, p.CreatedAt
        FROM Event.DonationPledge AS p
        WHERE p.EventId = @EventId AND @Allowed = 1
          AND (@Search IS NULL OR p.FirstName LIKE @Search + N'%' OR p.LastName LIKE @Search + N'%' OR p.Email LIKE @Search + N'%')
        ORDER BY
            CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN p.LastName END ASC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN p.FirstName END ASC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.LastName END DESC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.FirstName END DESC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 0 THEN p.Amount END ASC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 1 THEN p.Amount END DESC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN p.CreatedAt END ASC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 1 THEN p.CreatedAt END DESC,
            CASE WHEN @SortDescending = 0 THEN p.Id END ASC,
            CASE WHEN @SortDescending = 1 THEN p.Id END DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.DonationPledge AS p
        WHERE p.EventId = @EventId AND @Allowed = 1
          AND (@Search IS NULL OR p.FirstName LIKE @Search + N'%' OR p.LastName LIKE @Search + N'%' OR p.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- organiser delete (hard)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Found = 1, @DonationOn = CAST(ISNULL(st.DonationEnabled, 1) AS bit)
            FROM dbo.Event AS e WITH (UPDLOCK)
            LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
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

            IF @DonationOn = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -9 AS Result;
                RETURN;
            END

            DELETE FROM Event.DonationPledge WHERE Id = @Id AND EventId = @EventId;
            SET @NewId = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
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
            @Today date, @DiscountsOn bit, @SpeakersOn bit, @SponsorsOn bit, @PhotosOn bit, @DonationOn bit, @TicketName nvarchar(50), @TicketPrice decimal(18, 2),
            @MinPerOrder smallint, @MaxPerOrder smallint, @FirstNumber int;

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId <> 1
        SELECT @Public = 1, @TimeZoneId = e.TimeZoneId, @DiscountsOn = CAST(ISNULL(st.DiscountsEnabled, 1) AS bit), @SpeakersOn = CAST(ISNULL(st.SpeakersEnabled, 1) AS bit),
               @SponsorsOn = CAST(ISNULL(st.SponsorsEnabled, 1) AS bit), @PhotosOn = CAST(ISNULL(st.PhotoGalleryEnabled, 1) AS bit), @DonationOn = CAST(ISNULL(st.DonationEnabled, 1) AS bit)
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
               rs.StartDate AS RegistrationStartDate, rs.EndDate AS RegistrationEndDate, e.IsFundRaising AS IsFundRaising, @DonationOn AS DonationEnabled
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
