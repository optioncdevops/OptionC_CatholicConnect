-- Event phase 10 (Dashboard, second part), on the legacy Event/Donor database optionccom_ed: the parts of the legacy dashboard that script 116 left out (E-A.1, E-B.43, E-B.157): speakers, sponsors,
-- donation income and the checklist widget. Run ONLY against optionccom_ed, after 116 (the procedure it replaces), 108 (Event.Speaker, Event.Sponsor), 113 (Event.ChecklistTask) and 118 (Event.Donation).
-- It creates no table. CREATE OR ALTER Event.usp_Dashboard_Get: the first three result sets of 116 are UNCHANGED (summary row, revenue per currency, next events), so older callers keep working; the
-- summary row gains two columns at its end and two result sets are appended. Safe to run more than once. Parameter: @ParishId (the organisation id, dbo.Event.OrgId, from the token).
--   1. summary row: the 9 columns of 116 plus TotalSpeakers and TotalSponsors (not deleted, of not-deleted events);
--   2. revenue per currency of the Confirmed bookings (as 116);
--   3. the next 5 events not ended (as 116);
--   4. income per currency: CurrencyCode, DonationAmount (sum of Event.Donation.Amount), SponsorAmount (sum of the cash sponsorships, Event.Sponsor DonationType 1, not deleted); one row per currency, none when empty;
--      sponsors with an in-kind donation add nothing here (decision P8-10: they stay out of the money figures);
--   5. the task widget: at most 10 pending tasks (not completed) of not-deleted events: Id, EventId, EventName, Title, DueDate, IsImportant, IsOverdue (DueDate before today, UTC date); order: overdue first,
--      then by due date (tasks without a date last), then important first, then Id. The legacy widget could filter and sort on the server; here the page shows the ten most urgent tasks and completes a task through
--      the existing Checklist/SetTaskCompleted endpoint (right and event rules are that endpoint's).
-- Indexes relied on (exist): IX_Event_OrgId_StartsAtUtc, IX_Booking_EventId_Id, IX_Attendee_EventId, the (EventId, IsCompleted, SortOrder) index of Event.ChecklistTask, IX_Donation_EventId_DonationDate, the EventId
-- indexes of Event.Speaker and Event.Sponsor. No index is added here.
-- Execution plan: NOT YET CHECKED on realistic volume (rule 0.28.8): run it with SET STATISTICS IO ON on a database with at least 100,000 attendees and read the actual plan; record the reads here.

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
END
GO
