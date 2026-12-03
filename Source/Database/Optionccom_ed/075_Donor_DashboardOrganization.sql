-- Dashboards, review of 01-Dec-2026 (owner choice "Filter by organization"): re-creates Donor.usp_Dashboard_Manage of 039_Donor_Dashboard.sql
-- with the Donor dashboard (ActionId 1) limited to the token's organisation for every event figure and list, and an upcoming-events list
-- added to it. ActionIds, parameters and every other result set unchanged.
-- Changes to ActionId 1 (DefaultNumber.One; Donor; now @UserId and @OrgId of the token, never of the request):
--   result set 1 ActiveEventCount counts only the fund-raising, Planning or Active, not-deleted events of @OrgId (and only while the caller
--     is an accepted, subscribed member with Donor access there, the #Org rule of 039); before, every organisation of the donor;
--   result set 4 (event invitations) lists only events of @OrgId;
--   new result set 5: the upcoming events of @OrgId (EventId, EventName, StartDate, TargetAmount, RaisedAmount; at most 6, 5 shown, a sixth
--     switches on View More): the rule of the Admin dashboard's result set 4 (fund-raising, Planning or Active, start after today, by start
--     date, EventId); RaisedAmount = the event's counted money of Donor.fn_OrganizationDonation (016), as the Admin's.
--   Kept (money of the donor, not event lists): the totals of donations and gifts, the 10 newest donations and the 10 newest commitments still
--   read every organisation of the donor (legacy, P7 decision), with each row's organisation shown.
-- Objects: Donor.usp_Dashboard_Manage (read only, no transaction), @ActionId 1 to 4 in ascending order with no gaps (see 039 for each); any
--   other @ActionId is raised with THROW 50001.
-- Indexes relied on: those of 039 (IX_Event_OrgId_IsDeleted_StartDate (013) for result set 5). No index is added.
-- Plan check: the 100,000-row seed of rule 0.28 is waived by the owner (Donor).
-- Depends on: 039_Donor_Dashboard.sql (replaces its procedure: a later re-run of 039 drops the organisation filter and result set 5 until 075
-- runs again), 009, 012, 013, 016, 017, 026. Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Dashboard_Manage
    @ActionId int,
    @OrgId    int = NULL,
    @UserId   int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Tomorrow datetime = DATEADD(DAY, 1, CAST(@Today AS datetime));
    DECLARE @YearStart date = DATEFROMPARTS(YEAR(@Today), 1, 1);
    DECLARE @NextYearStart date = DATEADD(YEAR, 1, @YearStart);
    DECLARE @MonthStart date = DATEFROMPARTS(YEAR(@Today), MONTH(@Today), 1);
    DECLARE @MonthEnd date = EOMONTH(@Today);

    IF @ActionId NOT IN (1, 2, 3, 4)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1        -- Donor dashboard
    BEGIN
        -- every counted donation of the caller, in every organisation (online Funded and not deleted, cash, gift lines, approved cheques)
        CREATE TABLE #Mine (SourceId int NOT NULL, RecordId int NOT NULL, LineId int NOT NULL, EventId int NOT NULL, IsOrgDonation bit NOT NULL,
                            OrganizationId int NULL, GroupId int NOT NULL, DonationTypeId int NOT NULL, PaymentMethod varchar(20) NOT NULL,
                            DonatedOn datetime NULL, Quantity int NOT NULL, Amount decimal(18, 2) NOT NULL,
                            PRIMARY KEY (SourceId, RecordId, LineId));

        INSERT INTO #Mine (SourceId, RecordId, LineId, EventId, IsOrgDonation, OrganizationId, GroupId, DonationTypeId, PaymentMethod, DonatedOn, Quantity, Amount)
        SELECT 1, d.DonationId, 0, d.EventId, CAST(CASE WHEN d.EventId = 0 THEN 1 ELSE 0 END AS bit), CASE WHEN d.EventId = 0 THEN d.DonateToOrgId END,
               CASE WHEN d.DonorTypeId = 2 THEN d.DonatedBy ELSE 0 END,
               CASE WHEN d.PaymentMethod IN ('Credit Card', 'Credit', '4') THEN 4 WHEN d.PaymentMethod IN ('eCheck', '5') THEN 5 ELSE 0 END,
               CASE WHEN d.PaymentMethod IN ('Credit Card', 'Credit', '4') THEN 'By CC' WHEN d.PaymentMethod IN ('eCheck', '5') THEN 'By eCheck' ELSE '' END,
               d.TransactionOn, 0, ISNULL(d.Amount, 0)
        FROM Donor.Donations AS d
        WHERE d.DonorId = @UserId AND d.PaymentStatusId = 3 AND ISNULL(d.IsDeleted, 0) = 0
        UNION ALL
        SELECT 2, h.InHandId, 0, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.DonatedByGroup, 0), 1, 'By Cash',
               h.ReceivedOn, 0, ISNULL(c.Amount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InHandCashDetails AS c ON c.Ref_InHandId = h.InHandId
        WHERE h.DonatedDonorId = @UserId AND h.DonationType = 1
        UNION ALL
        SELECT 2, h.InHandId, g.Ref_InKindId, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.DonatedByGroup, 0), 2, 'By Gift',
               h.ReceivedOn, ISNULL(g.GiftQuantity, 0) + ISNULL(g.InkindQuantity, 0), ISNULL(g.EstimatedAmount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InKindOrGiftDetails AS g ON g.Ref_InHandId = h.InHandId
        WHERE h.DonatedDonorId = @UserId AND h.DonationType = 2
        UNION ALL
        SELECT 2, h.InHandId, q.Ref_InHandChequeId, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.DonatedByGroup, 0), 3,
               'By Cheque', h.ReceivedOn, 0, ISNULL(q.ChequeAmount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InHandChequeDetails AS q ON q.Ref_InHandId = h.InHandId
        WHERE h.DonatedDonorId = @UserId AND h.DonationType = 3 AND q.IsChequeStatus = 1
        OPTION (RECOMPILE);

        -- the organisations where the caller is accepted, subscribed and has Donor access, the organisation with Donor access
        CREATE TABLE #Org (OrganizationId int NOT NULL PRIMARY KEY);

        INSERT INTO #Org (OrganizationId)
        SELECT m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = @UserId AND m.IsHome = 1
        LEFT JOIN Donor.Ref_DonorDetails AS r ON r.Ref_DonorId = m.RefId AND m.IsHome = 0
        WHERE m.Isaccepted = 1 AND m.IsDeleted = 0 AND m.Issubscribed = 1 AND o.IsDMSAccess = 1
          AND ISNULL(CASE WHEN m.IsHome = 1 THEN u.IsDMSAccess ELSE r.IsDMSAccess END, 0) = 1;

        -- result set 1: totals
        SELECT ISNULL((SELECT SUM(x.Amount) FROM #Mine AS x WHERE x.DonationTypeId <> 2 AND x.DonatedOn >= @YearStart AND x.DonatedOn < @Tomorrow), 0) AS YearToDateAmount,
               ISNULL((SELECT SUM(x.Amount) FROM #Mine AS x WHERE x.DonationTypeId <> 2), 0) AS OverallAmount,
               ISNULL((SELECT SUM(x.Quantity) FROM #Mine AS x WHERE x.DonationTypeId = 2), 0) AS GiftQuantity,
               ISNULL((SELECT SUM(x.Amount) FROM #Mine AS x WHERE x.DonationTypeId = 2), 0) AS GiftAmount,
               (SELECT COUNT(1) FROM Donor.Event AS e INNER JOIN #Org AS og ON og.OrganizationId = e.OrgId
                WHERE e.OrgId = @OrgId AND e.IsFundRaising = 1 AND e.StatusId IN (1, 2) AND e.IsDeleted = 0) AS ActiveEventCount,
               (SELECT COUNT(1) FROM Donor.Commitments AS c WHERE c.DonatedDonorId = @UserId AND ISNULL(c.IsItemReceived, 0) = 0)
             + (SELECT COUNT(1) FROM Donor.Donations AS d
                WHERE d.DonorId = @UserId AND d.DonationFequency = 2 AND d.FuzeId IS NULL AND ISNULL(d.IsDeleted, 0) = 0 AND d.PaymentStatusId <> 3) AS CommitmentCount;

        -- result set 2: the 10 newest counted donations
        SELECT TOP (10) x.SourceId, x.RecordId, x.LineId, x.EventId, ISNULL(e.EventName, '') AS EventName, x.IsOrgDonation,
               CASE WHEN x.IsOrgDonation = 1 THEN x.OrganizationId ELSE e.OrgId END AS OrganizationId,
               ISNULL(o.OrganizationName, '') AS OrganizationName, x.GroupId, ISNULL(g.GroupName, '') AS GroupName, x.DonationTypeId, x.PaymentMethod,
               x.DonatedOn, x.Amount
        FROM #Mine AS x
        LEFT JOIN Donor.Event AS e ON e.EventId = x.EventId AND x.EventId > 0
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = CASE WHEN x.IsOrgDonation = 1 THEN x.OrganizationId ELSE e.OrgId END
        LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = x.GroupId AND x.GroupId > 0
        ORDER BY x.DonatedOn DESC, x.SourceId, x.RecordId DESC, x.LineId DESC;

        -- result set 3: the 10 newest commitments (the rows of My Commitments, 017 ActionId 5)
        SELECT TOP (10) r.KindId, r.CommitmentId, r.DonationId, r.EventId, ISNULL(e.EventName, '') AS EventName, ISNULL(o.OrganizationName, '') AS OrganizationName,
               r.DonorTypeId, r.GroupId, ISNULL(g.GroupName, '') AS GroupName, r.ItemId,
               CASE WHEN r.KindId = 2 THEN 'Cash' ELSE ISNULL(t.ItemName, '') END AS GiftName, r.CommittedQuantity, r.CommittedOn, r.Amount
        FROM
        (
            SELECT 1 AS KindId, c.CommitmentId, 0 AS DonationId, c.EventId, ISNULL(c.DonorTypeId, 1) AS DonorTypeId,
                   CASE WHEN c.DonorTypeId = 2 THEN ISNULL(c.DonatedByGroup, 0) ELSE 0 END AS GroupId, c.ItemId, c.CommittedQuantity,
                   CAST(c.CommittedOn AS datetime) AS CommittedOn, CAST(NULL AS decimal(18, 2)) AS Amount
            FROM Donor.Commitments AS c
            WHERE c.DonatedDonorId = @UserId AND ISNULL(c.IsItemReceived, 0) = 0
            UNION ALL
            SELECT 2, 0, d.DonationId, d.EventId, d.DonorTypeId, CASE WHEN d.DonorTypeId = 2 THEN d.DonatedBy ELSE 0 END, NULL, NULL,
                   d.TransactionOn, ISNULL(d.Amount, 0)
            FROM Donor.Donations AS d
            WHERE d.DonorId = @UserId AND d.DonationFequency = 2 AND d.FuzeId IS NULL AND ISNULL(d.IsDeleted, 0) = 0 AND d.PaymentStatusId <> 3
        ) AS r
        LEFT JOIN Donor.Event AS e ON e.EventId = r.EventId
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        LEFT JOIN Donor.EventItem AS t ON t.ItemId = r.ItemId
        LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = r.GroupId AND r.GroupId > 0
        ORDER BY r.CommittedOn DESC, r.KindId, r.CommitmentId DESC, r.DonationId DESC;

        -- result set 4: the 5 newest events shared with the caller's joined, subscribed groups (the rows of 026 ActionId 6)
        SELECT TOP (5) s.SharedId, e.EventId, e.EventName, g.GroupId, g.GroupName,
               NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '') AS InvitedBy, s.SharedOn
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        INNER JOIN Donor.EventsSharedViaGroup AS s ON s.GroupId = g.GroupId
        INNER JOIN Donor.Event AS e ON e.EventId = s.EventId
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = s.SharedBy
        WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND ISNULL(gm.Issubscribed, 1) = 1 AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
          AND e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1
        ORDER BY s.SharedOn DESC, s.SharedId DESC;

        -- result set 5: the upcoming events of the token's organisation (the rule of the Admin's Upcoming Events: fund-raising, Planning or
        -- Active, start after today), 5 shown, a sixth switches on View More; the raised amount of each from Donor.fn_OrganizationDonation
        SELECT TOP (6) e.EventId, e.EventName, e.StartDate, e.TargetAmount,
               ISNULL((SELECT SUM(f.Amount) FROM Donor.fn_OrganizationDonation(@OrgId) AS f WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0), 0) AS RaisedAmount
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StartDate > @Today AND e.StatusId IN (1, 2)
        ORDER BY e.StartDate, e.EventId;
    END
    ELSE IF @ActionId = 2   -- Admin dashboard
    BEGIN
        -- every counted donation of the organisation, read once
        CREATE TABLE #Given (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, DonorId int NOT NULL, EventId int NOT NULL, IsOrgDonation bit NOT NULL,
                             DonationTypeId int NOT NULL, DonatedOn datetime NULL, Quantity int NOT NULL, Amount decimal(18, 2) NOT NULL);

        INSERT INTO #Given (DonorId, EventId, IsOrgDonation, DonationTypeId, DonatedOn, Quantity, Amount)
        SELECT ISNULL(f.DonorId, 0), ISNULL(f.EventId, 0), f.IsOrgDonation, f.DonationTypeId, f.DonatedOn, ISNULL(f.Quantity, 0), f.Amount
        FROM Donor.fn_OrganizationDonation(@OrgId) AS f
        OPTION (RECOMPILE);

        -- raised amount per event of the organisation
        CREATE TABLE #Raised (EventId int NOT NULL PRIMARY KEY, RaisedAmount decimal(18, 2) NOT NULL);

        INSERT INTO #Raised (EventId, RaisedAmount)
        SELECT x.EventId, SUM(x.Amount)
        FROM #Given AS x
        WHERE x.EventId > 0 AND x.IsOrgDonation = 0
        GROUP BY x.EventId;

        -- the members counted as donors: role 2 or 3 with Donor access; an OptionC user only when he gave (as the Donor List of phase 6)
        CREATE TABLE #Member (DonorId int NOT NULL PRIMARY KEY, IsDeleted bit NOT NULL, MemberSince datetime NULL);

        INSERT INTO #Member (DonorId, IsDeleted, MemberSince)
        SELECT m.UserId, CAST(CASE WHEN m.IsDeleted = 1 OR m.IsAccountDeleted = 1 THEN 1 ELSE 0 END AS bit), m.MemberSince
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        LEFT JOIN Donor.Ref_DonorDetails AS r ON r.Ref_DonorId = m.RefId AND m.IsHome = 0
        WHERE m.RoleId IN (2, 3) AND m.IsDMSAccess = 1
          AND (CASE WHEN m.IsHome = 1 THEN ISNULL(u.IsOptionCUser, 0) ELSE ISNULL(r.IsOptionCUser, 0) END = 0
               OR EXISTS (SELECT 1 FROM #Given AS gv WHERE gv.DonorId = m.UserId));

        -- result set 1: funds
        SELECT ISNULL((SELECT SUM(x.Amount) FROM #Given AS x WHERE x.DonatedOn >= @YearStart AND x.DonatedOn < @Tomorrow), 0) AS YearToDateAmount,
               ISNULL((SELECT SUM(x.Amount) FROM #Given AS x), 0) AS OverallAmount,
               ISNULL((SELECT SUM(x.Quantity) FROM #Given AS x WHERE x.DonationTypeId = 2), 0) AS GiftQuantity,
               ISNULL((SELECT SUM(x.Amount) FROM #Given AS x WHERE x.DonationTypeId = 2), 0) AS GiftAmount;

        -- result set 2: counts
        DECLARE @AllYtd int = (SELECT COUNT(1) FROM #Member AS m WHERE m.MemberSince >= @YearStart AND m.MemberSince < @NextYearStart);
        DECLARE @KeptYtd int = (SELECT COUNT(1) FROM #Member AS m WHERE m.MemberSince >= @YearStart AND m.MemberSince < @NextYearStart AND m.IsDeleted = 0);
        DECLARE @All int = (SELECT COUNT(1) FROM #Member);
        DECLARE @Kept int = (SELECT COUNT(1) FROM #Member AS m WHERE m.IsDeleted = 0);

        SELECT @KeptYtd AS DonorsYearToDate, @Kept AS DonorsOverall,
               CAST(CASE WHEN @AllYtd = 0 THEN 0 ELSE ROUND(@KeptYtd * 100.0 / @AllYtd, 1) END AS decimal(5, 1)) AS RetentionYearToDate,
               CAST(CASE WHEN @All = 0 THEN 0 ELSE ROUND(@Kept * 100.0 / @All, 1) END AS decimal(5, 1)) AS RetentionOverall,
               (SELECT COUNT(1) FROM Donor.Event AS e
                WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StartDate >= @YearStart AND e.StartDate <= @Today AND e.EndDate <= @Today) AS EventsYearToDate,
               (SELECT COUNT(1) FROM Donor.Event AS e WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1) AS EventsOverall,
               (SELECT DATEDIFF(DAY, @Today, o.DMSEndDate) FROM dbo.Organizations AS o WHERE o.OrganizationId = @OrgId) AS LicenceDaysLeft;

        -- result set 3: the next event (Active or Completed, start after today)
        SELECT TOP (1) e.EventId, e.EventName, e.StartDate, e.TargetAmount, ISNULL(r.RaisedAmount, 0) AS RaisedAmount
        FROM Donor.Event AS e
        LEFT JOIN #Raised AS r ON r.EventId = e.EventId
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.StartDate > @Today AND e.StatusId IN (2, 3)
        ORDER BY e.StartDate, e.EventId;

        -- result set 4: the upcoming events (fund-raising, Planning or Active, start after today); 5 shown, a sixth switches on View More
        SELECT TOP (6) e.EventId, e.EventName, e.StartDate, e.TargetAmount, ISNULL(r.RaisedAmount, 0) AS RaisedAmount
        FROM Donor.Event AS e
        LEFT JOIN #Raised AS r ON r.EventId = e.EventId
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StartDate > @Today AND e.StatusId IN (1, 2)
        ORDER BY e.StartDate, e.EventId;

        -- result set 5: the top donors (the Top Donor List rule of 034 ActionId 3), ranked by money and gifts together
        SELECT TOP (6) t.DonorId,
               CASE WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
               ISNULL(u.PhoneNumber, '') AS PhoneNumber, u.Email, t.Gifts AS EstimatedGiftsValue, t.Funds AS FundsRaised
        FROM
        (
            SELECT x.DonorId, SUM(CASE WHEN x.DonationTypeId <> 2 THEN x.Amount ELSE 0 END) AS Funds, SUM(CASE WHEN x.DonationTypeId = 2 THEN x.Amount ELSE 0 END) AS Gifts
            FROM #Given AS x
            WHERE x.DonorId > 0
            GROUP BY x.DonorId
        ) AS t
        INNER JOIN dbo.UserDetails AS u ON u.UserId = t.DonorId
        WHERE ISNULL(u.Email, '') <> ''
        ORDER BY t.Funds + t.Gifts DESC, t.DonorId;

        -- result set 6: target exceeded (Active or Completed, raised above the goal), newest start first
        SELECT TOP (4) e.EventId, e.EventName, e.StartDate, e.TargetAmount, r.RaisedAmount
        FROM Donor.Event AS e
        INNER JOIN #Raised AS r ON r.EventId = e.EventId
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.StatusId IN (2, 3) AND r.RaisedAmount > e.TargetAmount
        ORDER BY e.StartDate DESC, e.EventId DESC;

        -- result set 7: the chart, up to 10 fund-raising events whose dates touch the current month, cumulative raised per month of this year
        CREATE TABLE #ChartEvent (EventId int NOT NULL PRIMARY KEY, EventName nvarchar(50) NOT NULL, StartDate date NOT NULL);

        INSERT INTO #ChartEvent (EventId, EventName, StartDate)
        SELECT TOP (10) e.EventId, e.EventName, e.StartDate
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StartDate <= @MonthEnd AND e.EndDate >= @MonthStart
        ORDER BY e.StartDate, e.EventId;

        SELECT c.EventId, c.EventName, mo.MonthNumber,
               CAST(SUM(ISNULL(mt.Amount, 0)) OVER (PARTITION BY c.EventId ORDER BY mo.MonthNumber ROWS UNBOUNDED PRECEDING) AS decimal(18, 2)) AS Amount
        FROM #ChartEvent AS c
        CROSS JOIN (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10), (11), (12)) AS mo (MonthNumber)
        LEFT JOIN
        (
            SELECT x.EventId, MONTH(x.DonatedOn) AS MonthNumber, SUM(x.Amount) AS Amount
            FROM #Given AS x
            WHERE x.IsOrgDonation = 0 AND x.DonatedOn >= @YearStart AND x.DonatedOn < @Tomorrow
            GROUP BY x.EventId, MONTH(x.DonatedOn)
        ) AS mt ON mt.EventId = c.EventId AND mt.MonthNumber = mo.MonthNumber
        WHERE mo.MonthNumber <= MONTH(@Today)
        ORDER BY c.StartDate, c.EventId, mo.MonthNumber;
    END
    ELSE IF @ActionId = 3   -- Super Admin counters
    BEGIN
        SELECT (SELECT COUNT(1) FROM dbo.Organizations) AS OverallCount,
               (SELECT COUNT(1) FROM dbo.Organizations AS o WHERE o.CreatedDate >= @YearStart AND o.CreatedDate < @NextYearStart) AS YearToDateCount;
    END
    ELSE                    -- 4 Donor notifications
    BEGIN
        SELECT TOP (20) g.GroupId, g.GroupName, gm.InvitedDate AS InvitedOn
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE gm.DonorId = @UserId AND gm.StatusId = 1 AND ISNULL(gm.IsReaded, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND ISNULL(gm.IsSuperAdmin, 0) = 0 AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
        ORDER BY gm.InvitedDate DESC, gm.GMemberId DESC;

        SELECT COUNT(1) AS TotalCount
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE gm.DonorId = @UserId AND gm.StatusId = 1 AND ISNULL(gm.IsReaded, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND ISNULL(gm.IsSuperAdmin, 0) = 0 AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL);
    END
END
GO
