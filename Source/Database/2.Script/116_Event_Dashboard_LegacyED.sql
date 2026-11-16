-- Event phase 10 (Dashboard), on the legacy Event/Donor database optionccom_ed (owner request 2026-11-16): the figures of the Event staff dashboard (legacy page event-dashboard,
-- E-A.1 / E-B.143). Run ONLY against optionccom_ed, after 107 (dbo.Event), 111 (Event.Booking, Event.Attendee), 105 (Event.SupportData) and 113 (Event.ChecklistTask).
-- It creates no table: Event.usp_Dashboard_Get reads the tables of those scripts. Safe to run more than once (CREATE OR ALTER).
-- The legacy dashboard was an 8-table DataSet built by [EMS].[GetDashboardEventsData_V1] (events, sponsors, speakers, checklist, donation income) read through a table order.
-- This procedure answers three typed result sets instead, in a fixed order, for the organisation of the signed-in user (decision: the organisation is ALWAYS @ParishId from the token):
--   1. one summary row: TotalEvents, OngoingEvents, UpcomingEvents, PastEvents (from the dates on the server clock: Upcoming StartsAtUtc > now, Ongoing StartsAtUtc <= now < EndsAtUtc,
--      Past EndsAtUtc <= now, the same split as the tabs of Event.usp_Event_Manage), TotalAttendees, ConfirmedBookings (Event.Booking.Status 2), PendingBookings (Status 1),
--      PendingTasks (Event.ChecklistTask not completed), OverdueTasks (not completed and DueDate before today, UTC date);
--   2. the revenue per currency: CurrencyCode (Event.CurrencyCode of the event) and Amount (the sum of TotalAmount of the Confirmed bookings), one row per currency, none when empty;
--   3. the next events: at most 5 not-ended events by start date: Id, Name, StartsAt and EndsAt in the time zone of the event (AT TIME ZONE, so the client clock decides nothing),
--      LocationName, AttendeeCount.
-- Deleted events (IsDeleted = 1) count nowhere. Revenue is never summed across currencies.
-- Event.usp_Dashboard_Get has one action, so it takes no @ActionId (rule 0.25.3). Parameter: @ParishId (the organisation id, dbo.Event.OrgId).
-- Indexes relied on (all exist): IX_Event_OrgId_StartsAtUtc and IX_Event_OrgId_EndsAtUtc (dbo.Event), IX_Booking_EventId_Id (Event.Booking, covers Status and TotalAmount),
-- IX_Attendee_EventId (Event.Attendee), the (EventId, IsCompleted, SortOrder) index of Event.ChecklistTask. No index is added here.
-- Execution plan: NOT YET CHECKED on realistic volume (rule 0.28.8). Before go-live run it with SET STATISTICS IO ON against a database with at least 100,000 attendees and read the
-- actual plan (expect seeks on the indexes above, no scan of Event.Attendee or Event.Booking); record the reads here.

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
        OverdueTasks    = (SELECT COUNT(1) FROM Event.ChecklistTask AS t INNER JOIN dbo.Event AS e ON e.Id = t.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND t.IsCompleted = 0 AND t.DueDate < @Today);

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
END
GO
