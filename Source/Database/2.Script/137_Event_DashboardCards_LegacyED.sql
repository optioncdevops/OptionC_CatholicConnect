-- Event phase 10 (Dashboard, third part), on the legacy Event/Donor database optionccom_ed: the event cards of the legacy dashboard page (event-dashboard, Index.cshtml: Ongoing Events and Upcoming
-- Events as two columns of cards). Run ONLY against optionccom_ed, after 120 (the procedure it replaces), 107 (dbo.Event, Event.EventImage), 108 (Event.Speaker, Event.Sponsor), 113 (Event.ChecklistTask)
-- and 118 (Event.Donation). It creates no table. CREATE OR ALTER Event.usp_Dashboard_Get: the first five result sets of 120 are UNCHANGED (summary row, revenue per currency, next events, income per
-- currency, task widget), so older callers keep working; three result sets are appended. Safe to run more than once. Parameter: @ParishId (the organisation id, dbo.Event.OrgId, from the token).
--   6. the cards: at most 5 ongoing events (StartsAtUtc <= now < EndsAtUtc, earliest start first) and at most 5 upcoming events (StartsAtUtc > now, earliest start first), not deleted, of the organisation.
--      Columns: Id, Name, Phase ('Ongoing' or 'Upcoming'), StartsAt and EndsAt in the time zone of the event (AT TIME ZONE, as 116), LocationName, EventTypeName ('' when the event has none), IsFundRaising,
--      TargetAmount (NULL unless a fund raising event), CollectedAmount (the sum of Event.Donation.Amount of the event: the donations received, the rule of the donation list total), CurrencyCode,
--      CoverImageId (the id of the image with the lowest SortOrder, read by the page through EventFile/GetEventImage; NULL without an image), ChecklistTotal and ChecklistDone (Event.ChecklistTask).
--      The totals of the two phases that tell the page whether "View More" is needed are the OngoingEvents and UpcomingEvents columns of result set 1.
--   7. the sponsors of the shown events: EventId, Id, Name, SponsorshipType (1 Title Sponsor, 2 Associate Sponsor), LogoFileName (NULL without a logo); at most 10 per event, title sponsors first, then by name.
--   8. the speakers of the shown events: EventId, Id, Name (first and last name), Email, LogoFileName (the photo); at most 10 per event, by last name.
-- The shown events are kept in a table variable (at most 10 rows); every child read joins it, so the work is bounded by the ten events, never by the size of the tables.
-- Indexes relied on (exist): IX_Event_OrgId_StartsAtUtc (dbo.Event), UX_EventImage_EventId_SortOrder, the (EventId, IsCompleted, SortOrder) index of Event.ChecklistTask, IX_Donation_EventId_DonationDate
-- (covers Amount), IX_Sponsor_EventId_SponsorshipType, the EventId indexes of Event.Speaker. No index is added here.
-- Execution plan: checked with SET STATISTICS IO on the development data (see the log of the Event phase 10); NOT YET CHECKED on realistic volume (rule 0.28.8): before go-live run it with
-- SET STATISTICS IO ON on a database with at least 100,000 events and read the actual plan.

CREATE OR ALTER PROCEDURE Event.usp_Dashboard_Get
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @Today date = CAST(@Now AS date);

    -- 1. the summary row
    SELECT
        TotalEvents     = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0),
        OngoingEvents   = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc <= @Now AND e.EndsAtUtc > @Now),
        UpcomingEvents  = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc > @Now),
        PastEvents      = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.EndsAtUtc <= @Now),
        TotalAttendees  = (SELECT COUNT(1) FROM Event.Attendee AS a INNER JOIN dbo.Event AS e ON e.Id = a.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0),
        ConfirmedBookings = (SELECT COUNT(1) FROM Event.Booking AS b INNER JOIN dbo.Event AS e ON e.Id = b.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND b.Status = 2),
        PendingBookings = (SELECT COUNT(1) FROM Event.Booking AS b INNER JOIN dbo.Event AS e ON e.Id = b.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND b.Status = 1),
        PendingTasks    = (SELECT COUNT(1) FROM Event.ChecklistTask AS t INNER JOIN dbo.Event AS e ON e.Id = t.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND t.IsCompleted = 0),
        OverdueTasks    = (SELECT COUNT(1) FROM Event.ChecklistTask AS t INNER JOIN dbo.Event AS e ON e.Id = t.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND t.IsCompleted = 0 AND t.DueDate < @Today),
        TotalSpeakers   = (SELECT COUNT(1) FROM Event.Speaker AS s INNER JOIN dbo.Event AS e ON e.Id = s.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND s.IsDeleted = 0),
        TotalSponsors   = (SELECT COUNT(1) FROM Event.Sponsor AS s INNER JOIN dbo.Event AS e ON e.Id = s.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND s.IsDeleted = 0);

    -- 2. the revenue per currency (Confirmed bookings only)
    SELECT e.CurrencyCode AS CurrencyCode, SUM(b.TotalAmount) AS Amount
    FROM Event.Booking AS b
    INNER JOIN dbo.Event AS e ON e.Id = b.EventId
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND b.Status = 2
    GROUP BY e.CurrencyCode
    ORDER BY e.CurrencyCode;

    -- 3. the next events (not ended), by start date
    SELECT TOP (5)
        e.Id AS Id,
        e.Name AS Name,
        CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
        CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt,
        l.Name AS LocationName,
        (SELECT COUNT(1) FROM Event.Attendee AS a WHERE a.EventId = e.Id) AS AttendeeCount
    FROM dbo.Event AS e
    INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.EndsAtUtc > @Now
    ORDER BY e.StartsAtUtc, e.Id;

    -- 4. the income per currency: donations of the events and the cash sponsorships
    SELECT x.CurrencyCode AS CurrencyCode, SUM(x.DonationAmount) AS DonationAmount, SUM(x.SponsorAmount) AS SponsorAmount
    FROM (
        SELECT e.CurrencyCode AS CurrencyCode, d.Amount AS DonationAmount, CAST(0 AS decimal(18, 2)) AS SponsorAmount
        FROM Event.Donation AS d
        INNER JOIN dbo.Event AS e ON e.Id = d.EventId
        WHERE e.OrgId = @ParishId AND e.IsDeleted = 0
        UNION ALL
        SELECT e.CurrencyCode, CAST(0 AS decimal(18, 2)), s.Amount
        FROM Event.Sponsor AS s
        INNER JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND s.IsDeleted = 0 AND s.DonationType = 1
    ) AS x
    GROUP BY x.CurrencyCode
    ORDER BY x.CurrencyCode;

    -- 5. the task widget: the ten most urgent pending tasks
    SELECT TOP (10)
        t.Id AS Id,
        t.EventId AS EventId,
        e.Name AS EventName,
        t.Title AS Title,
        t.DueDate AS DueDate,
        t.IsImportant AS IsImportant,
        CAST(CASE WHEN t.DueDate < @Today THEN 1 ELSE 0 END AS bit) AS IsOverdue
    FROM Event.ChecklistTask AS t
    INNER JOIN dbo.Event AS e ON e.Id = t.EventId
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND t.IsCompleted = 0
    ORDER BY CASE WHEN t.DueDate < @Today THEN 0 ELSE 1 END,
             CASE WHEN t.DueDate IS NULL THEN 1 ELSE 0 END,
             t.DueDate,
             t.IsImportant DESC,
             t.Id;

    -- the events the cards show: at most 5 ongoing and 5 upcoming
    DECLARE @Shown TABLE (EventId int NOT NULL PRIMARY KEY, Phase tinyint NOT NULL);

    INSERT INTO @Shown (EventId, Phase)
    SELECT TOP (5) e.Id, 1
    FROM dbo.Event AS e
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc <= @Now AND e.EndsAtUtc > @Now
    ORDER BY e.StartsAtUtc, e.Id;

    INSERT INTO @Shown (EventId, Phase)
    SELECT TOP (5) e.Id, 2
    FROM dbo.Event AS e
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc > @Now
    ORDER BY e.StartsAtUtc, e.Id;

    -- 6. the cards
    SELECT
        e.Id AS Id,
        e.Name AS Name,
        CASE h.Phase WHEN 1 THEN N'Ongoing' ELSE N'Upcoming' END AS Phase,
        CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
        CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt,
        l.Name AS LocationName,
        ISNULL(ty.Name, N'') AS EventTypeName,
        e.IsFundRaising AS IsFundRaising,
        e.TargetAmount AS TargetAmount,
        CAST(ISNULL(dn.Total, 0) AS decimal(18, 2)) AS CollectedAmount,
        e.CurrencyCode AS CurrencyCode,
        ci.Id AS CoverImageId,
        CAST(ISNULL(ck.Total, 0) AS int) AS ChecklistTotal,
        CAST(ISNULL(ck.Done, 0) AS int) AS ChecklistDone
    FROM @Shown AS h
    INNER JOIN dbo.Event AS e ON e.Id = h.EventId
    INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
    LEFT JOIN Event.SupportData AS ty ON ty.Id = e.EventTypeId
    OUTER APPLY (SELECT TOP (1) i.Id FROM Event.EventImage AS i WHERE i.EventId = e.Id ORDER BY i.SortOrder) AS ci
    OUTER APPLY (SELECT COUNT_BIG(*) AS Total, SUM(CASE WHEN k.IsCompleted = 1 THEN 1 ELSE 0 END) AS Done FROM Event.ChecklistTask AS k WHERE k.EventId = e.Id) AS ck
    OUTER APPLY (SELECT SUM(d.Amount) AS Total FROM Event.Donation AS d WHERE d.EventId = e.Id) AS dn
    ORDER BY h.Phase, e.StartsAtUtc, e.Id;

    -- 7. the sponsors of the shown events (title sponsors first)
    SELECT r.EventId AS EventId, r.Id AS Id, r.Name AS Name, r.SponsorshipType AS SponsorshipType, r.LogoFileName AS LogoFileName
    FROM (
        SELECT s.EventId, s.Id, s.Name, s.SponsorshipType, s.LogoFileName,
               ROW_NUMBER() OVER (PARTITION BY s.EventId ORDER BY s.SponsorshipType, s.Name, s.Id) AS Position
        FROM Event.Sponsor AS s
        INNER JOIN @Shown AS h ON h.EventId = s.EventId
        WHERE s.IsDeleted = 0
    ) AS r
    WHERE r.Position <= 10
    ORDER BY r.EventId, r.SponsorshipType, r.Name, r.Id;

    -- 8. the speakers of the shown events
    SELECT r.EventId AS EventId, r.Id AS Id, r.Name AS Name, r.Email AS Email, r.LogoFileName AS LogoFileName
    FROM (
        SELECT s.EventId, s.Id, LTRIM(RTRIM(s.FirstName + N' ' + s.LastName)) AS Name, s.Email, s.LogoFileName,
               ROW_NUMBER() OVER (PARTITION BY s.EventId ORDER BY s.LastName, s.FirstName, s.Id) AS Position
        FROM Event.Speaker AS s
        INNER JOIN @Shown AS h ON h.EventId = s.EventId
        WHERE s.IsDeleted = 0
    ) AS r
    WHERE r.Position <= 10
    ORDER BY r.EventId, r.Name, r.Id;
END
GO
