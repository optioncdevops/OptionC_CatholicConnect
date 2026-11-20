-- Dashboards: the Donor dashboard, the Admin dashboard, the Super Admin counters and the donor's notification bell (Donor phase 7, PHASE.md 1.1
-- decisions P7-1 to P7-29; items D-A.15, D-A.16). Legacy re-specified (read with OBJECT_DEFINITION and the page scripts, analysis
-- Doc/Migration/Donor/Inventory/I_phase7_dashboards_recheck.md): Donor.FetchDonorDashboardDetails (7 result sets), Donor.GetAdminDashboardDetails
-- (10 result sets), dbo.GetSuperAdminDashboardDetails (the counters) and the views and functions they read (Donor.OverAllDonations,
-- EventFundedDonations, OrganizationFundedDonations, DonorCommitments, DonorDetails, EventDonationAmount, GetEventAmount_Year, IsThisMonthEvent).
-- Not carried over (defects of I 1.6 and I 2.7): the donor, user and organisation from the browser (the token's @UserId and @OrgId); totals held as
-- decimal(8,2) (decimal(18,2) now); the one-off table index that showed the 5 largest donations as "Recent 10 Donations" and group invitations as
-- event invitations (the 10 newest donations and the events shared with the donor's groups now); the commitments list without a limit and a count
-- that left out organisation money pledges (the 10 newest of My Commitments, 017 ActionId 5, and its full count); deleted donations in the donor's
-- totals (left out, as My Giving); dates ordered as MM/dd/yyyy text, TOP without ORDER BY (real dates and a unique tie-breaker now); chart months
-- that added every earlier year (this year only now); a retention value rounded to a whole number by its column type (one decimal now);
-- SELECT * of the events; the coordinator filters that were never passed; the user's Event / Volunteer flags of the app switcher (dropped, P7-27);
-- deleted events in Upcoming Events, the next event and Target Exceeded; the Super Admin call that failed on a parameter mismatch.
-- Kept from the legacy: Year to Date = 1 January of the current calendar year (server clock) to today; the donor dashboard reads every
-- organisation of the donor (as My Giving, 021 ActionId 6); counted money = Funded online (PaymentStatusId 3), cash and approved cheques
-- (IsChequeStatus 1); gifts (count and estimated value) on their own card, all time; the donor's recent donations list gifts too ("By Gift"),
-- an organisation donation shows the organisation's name and IsOrgDonation; Active Events = fund-raising events, Planning or Active, not deleted,
-- of the organisations where the donor is accepted, subscribed and has Donor access, the organisation with Donor access, no date filter; the
-- Admin's money = Donor.fn_OrganizationDonation (016, as the event Raised of phase 4 and the reports of phase 6: paid online, cash, gift
-- estimates, approved cheques); donors = members of role 2 or 3 with Donor access (admins included, legacy), an OptionC user only when he gave
-- (as the Donor List of phase 6), Year to Date = Member Since this year; retention = members not deleted * 100 / all members; Events Year to
-- Date = fund-raising, not-deleted events started this year and already ended; Events Overall = fund-raising, not-deleted events; the next
-- event = Active or Completed, start after today, the first by start date; Upcoming Events = fund-raising, Planning or Active, start after today
-- (5 shown, a sixth switches on View More); Top Donors = the Top Donor List rule of phase 6 (034 ActionId 3: a counted donation and an e-mail,
-- Funds Raised money and Estimated Gifts Value apart), ranked by both together (legacy), 6 rows; Target Exceeded = up to 4 Active or Completed
-- events whose raised amount is above the goal; the chart = up to 10 fund-raising events whose dates touch the current month, the cumulative
-- raised amount of each month from January to the current month; the licence days left (the Access Permission Alert, 10-day rule in the app);
-- the Super Admin counters = every organisation and those created this calendar year; the bell = the donor's unread group invitations.
--
-- Objects:
--   Donor.usp_Dashboard_Manage (read only, no transaction; @UserId and @OrgId of the token), @ActionId in ascending order with no gaps:
--       1 = Donor dashboard (DefaultNumber.One; Donor; @UserId): result set 1 totals (YearToDateAmount, OverallAmount, GiftQuantity, GiftAmount,
--           ActiveEventCount, CommitmentCount); result set 2 the 10 newest counted donations (SourceId 1 online / 2 in hand, RecordId, LineId,
--           EventId, EventName, IsOrgDonation, OrganizationId, OrganizationName, GroupId, GroupName, DonationTypeId, PaymentMethod ('By CC',
--           'By eCheck', 'By Cash', 'By Gift', 'By Cheque', '' when the online method is unknown), DonatedOn, Amount); result set 3 the 10 newest
--           commitments (the columns of 017 ActionId 5: KindId 1 item / 2 money, CommitmentId, DonationId, EventId, EventName, OrganizationName,
--           DonorTypeId, GroupId, GroupName, ItemId, GiftName, CommittedQuantity, CommittedOn, Amount); result set 4 the 5 newest events shared
--           with the donor's joined, subscribed groups (the rows of 026 ActionId 6: SharedId, EventId, EventName, GroupId, GroupName,
--           InvitedBy, SharedOn).
--       2 = Admin dashboard (DefaultNumber.Two; Admin; @OrgId): result set 1 funds (YearToDateAmount, OverallAmount, GiftQuantity, GiftAmount);
--           result set 2 counts (DonorsYearToDate, DonorsOverall, RetentionYearToDate, RetentionOverall (decimal(5,1)), EventsYearToDate,
--           EventsOverall, LicenceDaysLeft (NULL without an end date)); result set 3 the next event (EventId, EventName, StartDate, TargetAmount,
--           RaisedAmount; no row when none); result set 4 the upcoming events (the same columns, at most 6); result set 5 the top donors
--           (DonorId, DonorName, PhoneNumber, Email, EstimatedGiftsValue, FundsRaised; at most 6); result set 6 target exceeded (EventId,
--           EventName, StartDate, TargetAmount, RaisedAmount; at most 4, newest start first); result set 7 the chart (EventId, EventName,
--           MonthNumber 1 to the current month, Amount cumulative from 1 January; at most 10 events).
--       3 = Super Admin counters (DefaultNumber.Three; SuperAdmin): OverallCount, YearToDateCount of dbo.Organizations.
--       4 = Donor notifications (DefaultNumber.Four; Donor; @UserId): result set 1 the donor's open (StatusId 1), unread, not-deleted group
--           invitations of not-deleted groups, newest first, at most 20 (GroupId, GroupName, InvitedOn); result set 2 TotalCount.
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: IX_Donations_DonorId_PaymentStatusId (014 / 015), IX_InKindOrCashInHand_DonatedDonorId (015), IX_Commitments_DonatedDonorId_IsItemReceived
-- (017), IX_DonorGroupMembers_DonorId_StatusId (008), IX_EventsSharedViaGroup_GroupId (026), IX_Event_OrgId_IsDeleted_StartDate (013), those of
-- Donor.fn_OrganizationDonation (015, 016) and Donor.fn_OrganizationMember (008, 009), the primary keys. No index is added.
-- Plan check (2026-11-19, SET STATISTICS IO ON, real data, organisation 1030 and its busiest donor): see the phase 7 LOG.md. The 100,000-row seed
-- of rule 0.28 is waived by the owner.
-- Depends on: 009 (Donor.fn_OrganizationMember), 012 (Donor.fn_UserOrganization), 013 (Donor.Event), 016 (Donor.fn_OrganizationDonation),
-- 017 (the My Commitments rule), 026 (the Shared Events rule). Safe to run more than once.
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
                WHERE e.IsFundRaising = 1 AND e.StatusId IN (1, 2) AND e.IsDeleted = 0) AS ActiveEventCount,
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
          AND e.IsDeleted = 0 AND e.IsFundRaising = 1
        ORDER BY s.SharedOn DESC, s.SharedId DESC;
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
