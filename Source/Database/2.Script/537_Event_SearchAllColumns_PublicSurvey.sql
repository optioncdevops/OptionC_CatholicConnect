-- Event: the search box of the public Find Events grid (the participant portal) and of the Pending Respondents grid of a survey matches every column the grid shows, anywhere in the text and in any case (script 168 is the model).
-- Event.usp_PublicEvent_Manage ActionId 1 (find events): event name, the dates as the grid shows them (start and end, MM/DD/YYYY, also written 18 Nov 2026 and 2026-11-18, in the time zone of the event), the location and the parish name.
-- Event.usp_EventSurvey_Manage ActionId 6 (invited attendees who have not answered): name ("First Last"), e-mail, event name and the invited moment (UTC as stored; the grid shows the browser time zone). The "-" shown for a missing e-mail is not searched.
-- The wildcards of the typed text are escaped, so a typed %, _ or [ is an ordinary character. The page and the total count use the same predicate. Nothing else changes: the same parameters, result sets, sorting, paging
-- and every other ActionId as in scripts 141_Event_DonationPledge_LegacyED.sql (PublicEvent) and 144_Event_Survey_QuestionDeleteAndPending_LegacyED.sql (EventSurvey).
-- Cost: a contains-match cannot use an index seek. Find Events is the public list of every event open for registration (hundreds to a few thousand rows, already limited to events that have not ended); the pending list is bounded
-- by the invitations of one survey (EventId optional), a few hundred rows.
-- Depends on: 141_Event_DonationPledge_LegacyED.sql, 144_Event_Survey_QuestionDeleteAndPending_LegacyED.sql, 530_Event_SearchAllColumns_SupportDataRoleUser.sql (Event.fn_SearchDateText). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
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
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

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
          AND (@SearchPattern IS NULL OR e.Name LIKE @SearchPattern OR l.Name LIKE @SearchPattern OR p.OrganizationName LIKE @SearchPattern
               OR Event.fn_SearchDateText(CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 0) LIKE @SearchPattern
               OR Event.fn_SearchDateText(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 0) LIKE @SearchPattern)
        ORDER BY e.StartsAtUtc, e.Id
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT_BIG(*) AS TotalCount
        FROM Event.RegistrationSetting AS rs
        INNER JOIN dbo.Event AS e ON e.Id = rs.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN dbo.Organizations AS p ON p.OrganizationId = e.OrgId
        WHERE rs.IsRegistrationEnabled = 1 AND e.IsDeleted = 0 AND e.EndsAtUtc > @Now AND ISNULL(s.SystemKey, 0) <> 1
          AND (@SearchPattern IS NULL OR e.Name LIKE @SearchPattern OR l.Name LIKE @SearchPattern OR p.OrganizationName LIKE @SearchPattern
               OR Event.fn_SearchDateText(CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 0) LIKE @SearchPattern
               OR Event.fn_SearchDateText(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 0) LIKE @SearchPattern)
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

CREATE OR ALTER PROCEDURE Event.usp_EventSurvey_Manage
    @ActionId  int,
    @ParishId  int            = NULL,
    @UserId    int            = NULL,
    @Id        int            = NULL,
    @EventId   int            = NULL,
    @BookingId int            = NULL,
    @Ids       nvarchar(max)  = NULL,
    @Subject   nvarchar(150)  = NULL,
    @Message   nvarchar(2000) = NULL,
    @Answers   nvarchar(max)  = NULL,
    @QuestionId int           = NULL,
    @PageNumber int           = 1,
    @PageSize  int            = 10,
    @Search    nvarchar(100)  = NULL,
    @SortBy    nvarchar(50)   = NULL,
    @SortDescending bit       = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @Found bit = 0, @Count int, @Name nvarchar(150), @Email nvarchar(255);
    DECLARE @Attendees TABLE (AttendeeId int NOT NULL PRIMARY KEY);
    DECLARE @Recorded TABLE (Email nvarchar(255) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(150) COLLATE DATABASE_DEFAULT NULL);

    -- The participant actions: the event and the parish of a Confirmed booking of the participant of the token (nothing found leaves both NULL).
    IF @ActionId IN (2, 3, 4, 5)
    BEGIN
        SELECT @EventId = b.EventId, @ParishId = e.OrgId
        FROM Event.Booking AS b
        INNER JOIN dbo.Event AS e ON e.Id = b.EventId AND e.IsDeleted = 0
        WHERE b.Id = @BookingId AND b.ParticipantId = @UserId AND b.Status = 2;

        IF @EventId IS NULL
            SET @ParishId = NULL;
    END

    IF @ActionId = 1        -- share with attendees of the event (recorded Not Sent while mail is off)
    BEGIN
        SET @Subject = LTRIM(RTRIM(@Subject));
        SET @Message = LTRIM(RTRIM(@Message));

        INSERT INTO @Attendees (AttendeeId)
        SELECT DISTINCT CAST(j.value AS int) FROM OPENJSON(@Ids) AS j;

        BEGIN TRANSACTION;
        BEGIN TRY
            SELECT @Found = 1
            FROM dbo.Survey AS s WITH (UPDLOCK)
            INNER JOIN dbo.Event AS e ON e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0
            WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0 AND s.Audience = 1 AND (s.EventId IS NULL OR s.EventId = @EventId);
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                SELECT CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(150)) AS Name WHERE 1 = 0;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM dbo.Survey WHERE Id = @Id AND Status = 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -30 AS Result;
                SELECT CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(150)) AS Name WHERE 1 = 0;
                RETURN;
            END

            SET @Count = (SELECT COUNT(1) FROM @Attendees);
            IF @Count NOT BETWEEN 1 AND 200
               OR EXISTS (SELECT 1 FROM @Attendees AS t WHERE NOT EXISTS (SELECT 1 FROM Event.Attendee AS a WHERE a.Id = t.AttendeeId AND a.EventId = @EventId))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                SELECT CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(150)) AS Name WHERE 1 = 0;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.Attendee AS a INNER JOIN @Attendees AS t ON t.AttendeeId = a.Id WHERE NULLIF(LTRIM(RTRIM(a.Email)), N'') IS NOT NULL)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                SELECT CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(150)) AS Name WHERE 1 = 0;
                RETURN;
            END

            INSERT INTO Event.SurveyInvitation (SurveyId, EventId, AttendeeId, Email, Subject, Message, Status, CreatedBy)
            OUTPUT inserted.Email, NULL INTO @Recorded (Email, Name)
            SELECT @Id, @EventId, a.Id, a.Email, @Subject, @Message, 1, @UserId
            FROM Event.Attendee AS a
            INNER JOIN @Attendees AS t ON t.AttendeeId = a.Id
            WHERE NULLIF(LTRIM(RTRIM(a.Email)), N'') IS NOT NULL;

            UPDATE r SET Name = LTRIM(RTRIM(CONCAT(a.FirstName, N' ', a.LastName)))
            FROM @Recorded AS r
            INNER JOIN Event.Attendee AS a ON a.Email = r.Email AND a.EventId = @EventId
            INNER JOIN @Attendees AS t ON t.AttendeeId = a.Id;

            COMMIT TRANSACTION;
            SELECT COUNT(1) AS Result FROM @Recorded;
            SELECT Email, Name FROM @Recorded ORDER BY Email;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- the surveys of a Confirmed booking
    BEGIN
        SELECT e.Name AS EventName FROM dbo.Event AS e WHERE e.Id = @EventId AND @ParishId IS NOT NULL;

        SELECT TOP (200) s.Id AS SurveyId, s.Title, CAST(CASE WHEN s.ImageFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
               (SELECT COUNT(1) FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = s.Id) AS QuestionCount,
               CAST(CASE WHEN r.Id IS NULL THEN 0 ELSE 1 END AS bit) AS IsAnswered, r.SubmittedAt AS AnsweredAt
        FROM dbo.Survey AS s
        LEFT JOIN dbo.SurveyResponse AS r ON r.SurveyId = s.Id AND r.EventId = @EventId AND r.RespondentType = 1 AND r.RespondentId = @UserId
        WHERE s.OrgId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL) AND (s.Status = 2 OR r.Id IS NOT NULL)
        ORDER BY CASE WHEN s.EventId IS NULL THEN 1 ELSE 0 END, s.CreatedAt DESC, s.Id DESC;
    END
    ELSE IF @ActionId = 3   -- the participant form (read only once answered)
    BEGIN
        EXEC dbo.usp_Survey_Manage @ActionId = 9, @ParishId = @ParishId, @Id = @Id, @EventId = @EventId, @Audience = 1, @RespondentType = 1, @RespondentId = @UserId;
    END
    ELSE IF @ActionId = 4   -- the participant's answers (once per survey and event)
    BEGIN
        IF @ParishId IS NULL OR @Id IS NULL
        BEGIN
            SELECT 0 AS Result, CAST(0 AS bit) AS IsUpdate;
            RETURN;
        END

        SELECT @Name = LTRIM(RTRIM(CONCAT(p.FirstName, N' ', p.LastName))), @Email = p.Email FROM Event.Participant AS p WHERE p.Id = @UserId;

        EXEC dbo.usp_Survey_Manage @ActionId = 8, @ParishId = @ParishId, @Id = @Id, @EventId = @EventId, @Audience = 1, @RespondentType = 1, @RespondentId = @UserId,
             @RespondentName = @Name, @RespondentEmail = @Email, @Answers = @Answers;
    END
    ELSE IF @ActionId = 5   -- the image of a survey of the booking
    BEGIN
        SELECT CAST(CASE WHEN s.ImageFile IS NULL THEN 0 ELSE 1 END AS int) AS Result, s.ImageFile AS FileName
        FROM dbo.Survey AS s
        WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL)
        UNION ALL
        SELECT 0, NULL
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Survey AS s
                          WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL));
    END
    ELSE IF @ActionId = 6   -- the invited attendees who have not answered (staff): one page, then the total count
    BEGIN
        SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

        SELECT @Found = 1 FROM dbo.Survey AS s WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0;

        -- One row per invited attendee and event (the latest invitation); an attendee whose participant already answered this survey for the event is left out. An attendee added by
        -- staff has no participant, so he cannot answer in the portal and stays on the list. The invitations of one survey are few (200 attendees per share), so the page is cut after the filter.
        DECLARE @Pending TABLE (AttendeeId int NOT NULL PRIMARY KEY, Name nvarchar(101) COLLATE DATABASE_DEFAULT NOT NULL, Email nvarchar(255) COLLATE DATABASE_DEFAULT NULL,
                                EventName nvarchar(400) COLLATE DATABASE_DEFAULT NOT NULL, InvitedAt datetime2(3) NOT NULL);

        INSERT INTO @Pending (AttendeeId, Name, Email, EventName, InvitedAt)
        SELECT a.Id, LTRIM(RTRIM(CONCAT(a.FirstName, N' ', a.LastName))), a.Email, e.Name, inv.InvitedAt
        FROM (SELECT si.AttendeeId, si.EventId, MAX(si.CreatedAt) AS InvitedAt
              FROM Event.SurveyInvitation AS si
              WHERE si.SurveyId = @Id AND @Found = 1 AND (@EventId IS NULL OR si.EventId = @EventId)
              GROUP BY si.AttendeeId, si.EventId) AS inv
        INNER JOIN Event.Attendee AS a ON a.Id = inv.AttendeeId
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        INNER JOIN dbo.Event AS e ON e.Id = inv.EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0
        WHERE NOT EXISTS (SELECT 1 FROM dbo.SurveyResponse AS r
                          WHERE r.SurveyId = @Id AND r.EventId = inv.EventId AND r.RespondentType = 1 AND r.RespondentId = b.ParticipantId)
          AND (@SearchPattern IS NULL OR CONCAT(a.FirstName, N' ', a.LastName) LIKE @SearchPattern OR a.Email LIKE @SearchPattern OR e.Name LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(inv.InvitedAt AS datetime2(0)), 1) LIKE @SearchPattern);

        SELECT p.AttendeeId, p.Name, p.Email, p.EventName, p.InvitedAt
        FROM @Pending AS p
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN p.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.Name END DESC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN p.Email END ASC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN p.Email END DESC,
                 CASE WHEN @SortBy = N'invitedAt' AND @SortDescending = 0 THEN p.InvitedAt END ASC,
                 CASE WHEN @SortBy = N'invitedAt' AND @SortDescending = 1 THEN p.InvitedAt END DESC,
                 CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'name', N'email', N'invitedAt') THEN p.InvitedAt END DESC,
                 p.AttendeeId DESC
        OFFSET (CAST(@PageNumber AS bigint) - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Pending;
    END
    ELSE IF @ActionId = 7   -- delete one question (staff) of a survey that has no responses and keeps at least one question
    BEGIN
        BEGIN TRANSACTION;
        BEGIN TRY
            SELECT @Found = 1
            FROM dbo.Survey AS s WITH (UPDLOCK)
            INNER JOIN dbo.SurveyQuestion AS q ON q.Id = @QuestionId AND q.SurveyId = s.Id
            WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0;
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.SurveyResponse WHERE SurveyId = @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -28 AS Result;
                RETURN;
            END

            IF (SELECT COUNT(1) FROM dbo.SurveyQuestion WHERE SurveyId = @Id) <= 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            DELETE FROM dbo.SurveyOption WHERE QuestionId = @QuestionId;
            DELETE FROM dbo.SurveyQuestion WHERE Id = @QuestionId AND SurveyId = @Id;

            -- the remaining questions keep their order, renumbered without a gap
            UPDATE q SET SortOrder = n.RowNo
            FROM dbo.SurveyQuestion AS q
            INNER JOIN (SELECT Id, ROW_NUMBER() OVER (ORDER BY SortOrder, Id) AS RowNo FROM dbo.SurveyQuestion WHERE SurveyId = @Id) AS n ON n.Id = q.Id
            WHERE q.SurveyId = @Id AND q.SortOrder <> n.RowNo;

            UPDATE dbo.Survey SET UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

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

