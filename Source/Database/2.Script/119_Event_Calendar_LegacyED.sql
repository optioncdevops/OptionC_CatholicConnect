-- Event phase 10 (Calendar), on the legacy Event/Donor database optionccom_ed: the events calendar (legacy page calendar-events, E-A.6 / E-B.141, ActionId 1 of
-- [EMS].[GetDashboardEventsData_V1]). Run ONLY against optionccom_ed, after 107 (dbo.Event) and 105 (Event.SupportData) and 116 (the dashboard). Creates no table. Safe to run more than once (CREATE OR ALTER).
-- Event.usp_Calendar_Get answers one result set: the events of the organisation of the signed-in user (@ParishId, from the token) that overlap the window @StartDate to @EndDate
-- (both dates inclusive), at most 500 rows, ordered by start: Id, Name, StartsAt and EndsAt in the time zone of the event, LocationName, EventTypeName (NULL when the event has no type),
-- StatusName, CategoryName. Deleted events never show. The window is cut on the UTC columns (seek on IX_Event_OrgId_StartsAtUtc), so an event within a few hours of the window edge
-- is decided on its UTC date; the page asks for the visible month plus the neighbouring weeks, so this is never visible.
-- One action, so no @ActionId (rule 0.25.3). The legacy calendar had no event-type filter on the server (a menu hid colours in the browser); @EventTypeId is optional here.
-- Indexes relied on (all exist): IX_Event_OrgId_StartsAtUtc (dbo.Event). No index is added.
-- Execution plan: NOT YET CHECKED on realistic volume (rule 0.28.8): run with SET STATISTICS IO ON on a database with at least 100,000 events and read the actual plan (expect a seek on
-- IX_Event_OrgId_StartsAtUtc, a few reads for a 42-day window); record the reads here.

CREATE OR ALTER PROCEDURE Event.usp_Calendar_Get
    @ParishId    int,
    @StartDate   date,
    @EndDate     date,
    @EventTypeId int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromUtc datetime2(0) = CAST(@StartDate AS datetime2(0));
    DECLARE @ToUtc   datetime2(0) = DATEADD(DAY, 1, CAST(@EndDate AS datetime2(0)));

    SELECT TOP (500)
        e.Id AS Id,
        e.Name AS Name,
        CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS StartsAt,
        CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)) AS EndsAt,
        l.Name AS LocationName,
        t.Name AS EventTypeName,
        s.Name AS StatusName,
        c.Name AS CategoryName
    FROM dbo.Event AS e
    INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
    INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
    INNER JOIN Event.SupportData AS c ON c.Id = e.CategoryId
    LEFT JOIN Event.SupportData AS t ON t.Id = e.EventTypeId
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0
      AND e.StartsAtUtc < @ToUtc AND e.EndsAtUtc >= @FromUtc
      AND (@EventTypeId IS NULL OR e.EventTypeId = @EventTypeId)
    ORDER BY e.StartsAtUtc, e.Id
    OPTION (RECOMPILE);
END
GO
