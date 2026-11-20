-- Event parity re-check 2026-11-19, owner-approved safe fix: an optional month filter on the dashboard (the legacy dashboard page had a month and year picker; the Event dashboard showed only "all
-- time"). Run ONLY against optionccom_ed, after 137 (the procedure it replaces). It creates no table and no index. CREATE OR ALTER Event.usp_Dashboard_Get: the text of 137 with two new optional
-- parameters, @Year and @Month. When BOTH are given, every figure, list and card is limited to the events that START in that month (dbo.Event.StartsAtUtc >= first day of the month and < first day of the
-- next month, UTC); when either is NULL the result is exactly the one of 137 (the window is open on both sides: 0001-01-01 to 9999-12-31). The eight result sets and their columns are UNCHANGED, so the
-- repository reads them as before. The validator of the API checks the range (year 2000 to 2100, month 1 to 12, both or none), the procedure trusts it.
-- The predicate stays SARGable: a plain range on StartsAtUtc, which IX_Event_OrgId_StartsAtUtc covers. Plan: not yet checked on realistic volume (rule 0.28.8), as for 137.
-- One ActionId-free procedure (a single read), no change to the other callers. Safe to run more than once.

CREATE OR ALTER PROCEDURE Event.usp_Dashboard_Get
    @ParishId int,
    @Year     int = NULL,
    @Month    int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @Today date = CAST(@Now AS date);
    -- The optional month filter: both @Year and @Month given = the events that START in that month (UTC); otherwise every event (the window is then open on both sides, so every predicate stays SARGable).
    DECLARE @From datetime2(0) = CASE WHEN @Year IS NOT NULL AND @Month IS NOT NULL THEN CAST(DATEFROMPARTS(@Year, @Month, 1) AS datetime2(0)) ELSE CAST(N'0001-01-01' AS datetime2(0)) END;
    DECLARE @To datetime2(0) = CASE WHEN @Year IS NOT NULL AND @Month IS NOT NULL THEN DATEADD(MONTH, 1, @From) ELSE CAST(N'9999-12-31' AS datetime2(0)) END;

    -- 1. the summary row
    SELECT
        TotalEvents     = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To),
        OngoingEvents   = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.StartsAtUtc <= @Now AND e.EndsAtUtc > @Now),
        UpcomingEvents  = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.StartsAtUtc > @Now),
        PastEvents      = (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.EndsAtUtc <= @Now),
        TotalAttendees  = (SELECT COUNT(1) FROM Event.Attendee AS a INNER JOIN dbo.Event AS e ON e.Id = a.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To),
        ConfirmedBookings = (SELECT COUNT(1) FROM Event.Booking AS b INNER JOIN dbo.Event AS e ON e.Id = b.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND b.Status = 2),
        PendingBookings = (SELECT COUNT(1) FROM Event.Booking AS b INNER JOIN dbo.Event AS e ON e.Id = b.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND b.Status = 1),
        PendingTasks    = (SELECT COUNT(1) FROM Event.ChecklistTask AS t INNER JOIN dbo.Event AS e ON e.Id = t.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND t.IsCompleted = 0),
        OverdueTasks    = (SELECT COUNT(1) FROM Event.ChecklistTask AS t INNER JOIN dbo.Event AS e ON e.Id = t.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND t.IsCompleted = 0 AND t.DueDate < @Today),
        TotalSpeakers   = (SELECT COUNT(1) FROM Event.Speaker AS s INNER JOIN dbo.Event AS e ON e.Id = s.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND s.IsDeleted = 0),
        TotalSponsors   = (SELECT COUNT(1) FROM Event.Sponsor AS s INNER JOIN dbo.Event AS e ON e.Id = s.EventId WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND s.IsDeleted = 0);

    -- 2. the revenue per currency (Confirmed bookings only)
    SELECT e.CurrencyCode AS CurrencyCode, SUM(b.TotalAmount) AS Amount
    FROM Event.Booking AS b
    INNER JOIN dbo.Event AS e ON e.Id = b.EventId
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND b.Status = 2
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
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.EndsAtUtc > @Now
    ORDER BY e.StartsAtUtc, e.Id;

    -- 4. the income per currency: donations of the events and the cash sponsorships
    SELECT x.CurrencyCode AS CurrencyCode, SUM(x.DonationAmount) AS DonationAmount, SUM(x.SponsorAmount) AS SponsorAmount
    FROM (
        SELECT e.CurrencyCode AS CurrencyCode, d.Amount AS DonationAmount, CAST(0 AS decimal(18, 2)) AS SponsorAmount
        FROM Event.Donation AS d
        INNER JOIN dbo.Event AS e ON e.Id = d.EventId
        WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To
        UNION ALL
        SELECT e.CurrencyCode, CAST(0 AS decimal(18, 2)), s.Amount
        FROM Event.Sponsor AS s
        INNER JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND s.IsDeleted = 0 AND s.DonationType = 1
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
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND t.IsCompleted = 0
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
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.StartsAtUtc <= @Now AND e.EndsAtUtc > @Now
    ORDER BY e.StartsAtUtc, e.Id;

    INSERT INTO @Shown (EventId, Phase)
    SELECT TOP (5) e.Id, 2
    FROM dbo.Event AS e
    WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND e.StartsAtUtc >= @From AND e.StartsAtUtc < @To AND e.StartsAtUtc > @Now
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
