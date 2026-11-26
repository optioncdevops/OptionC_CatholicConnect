-- Event: the public event page shows every ACTIVE event, with registration on or off (owner request 2026-11-25: "if the registration is not enabled the event details full need to
-- show", then "only show the active events"). Run ONLY against optionccom_ed, after 141 (it re-creates Event.usp_PublicEvent_Manage from the text of 141, the last one). Safe to run more
-- than once. Run with sqlcmd -C -I -b -d optionccom_ed. NOT APPLIED: written only.
--   * Event.usp_PublicEvent_Manage: three changes, all in the lookup that decides whether an event is public (ActionIds 2 to 6) and in the two headers that read the registration row:
--     1. An event is public when it is not deleted, has not ended (EndsAtUtc later than now) and is not Completed (SystemKey 1). The registration switch is no longer part of the rule:
--        before, an event with Enable Registration off answered no row (404). Anything else (deleted, ended, Completed) still answers no row.
--     2. Event.RegistrationSetting is joined with LEFT JOIN in ActionIds 2 and 3, so an event that never saved registration settings still shows its details.
--     3. RegistrationOpen (ActionIds 2 and 3) also requires IsRegistrationEnabled = 1, so an event with registration off shows its details but sells nothing (the booking procedure of
--        126 refuses it as well).
--   * ActionId 1 (the find-events list) is unchanged: it lists only the events whose registration is on. Tickets, the registration form and the discount preview of an event with
--     registration off answer their rows but RegistrationOpen is 0 and the booking is refused. Event.usp_EventContact_Manage ActionId 9 (public contacts, 157 / 158) still answers
--     only events with registration on: it is NOT changed here.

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
        INNER JOIN Event.SupportData AS ps ON ps.Id = e.StatusId
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.IsDeleted = 0 AND e.EndsAtUtc > @Now AND ISNULL(ps.SystemKey, 0) <> 1;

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
               CAST(CASE WHEN ISNULL(s.SystemKey, 0) <> 1 AND ISNULL(rs.IsRegistrationEnabled, 0) = 1 AND @Today BETWEEN rs.StartDate AND rs.EndDate THEN 1 ELSE 0 END AS bit) AS RegistrationOpen,
               rs.StartDate AS RegistrationStartDate, rs.EndDate AS RegistrationEndDate, e.IsFundRaising AS IsFundRaising, @DonationOn AS DonationEnabled
        FROM dbo.Event AS e
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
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
               CAST(CASE WHEN ISNULL(s.SystemKey, 0) <> 1 AND ISNULL(rs.IsRegistrationEnabled, 0) = 1 AND @Today BETWEEN rs.StartDate AND rs.EndDate THEN 1 ELSE 0 END AS bit) AS RegistrationOpen
        FROM dbo.Event AS e
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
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
