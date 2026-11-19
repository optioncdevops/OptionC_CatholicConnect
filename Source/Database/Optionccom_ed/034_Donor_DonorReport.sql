-- Donor List report and Top Donor List (Donor phase 6 slice A, PHASE.md 1.1 "Donor List (D-B.21)", "Top Donor List (D-A.21)"; items D-B.21,
-- D-A.21). Legacy re-specified (read with OBJECT_DEFINITION and the page scripts, analysis Doc/Migration/Donor/Inventory/H_phase6_reports_recheck.md
-- 1.1, 1.2): Donor.ReportDonorList (Onlyfilters 1 the filter bounds, 0 the rows) and Donor.GetTopDonorDetails over the view Donor.OverAllDonations.
-- Not carried over (defects 1, 3, 6, 7, 8, 11): the organisation from the query string (the token's @OrgId); the transaction around reads and the
-- CATCH that printed '..'; the four legacy donation views (every amount comes from Donor.fn_OrganizationDonation, 016); the donated-event count of
-- pending and rejected donations (only counted donations now); gift estimates of event donations added to Funds Donated (money only now:
-- online, cash, approved cheques, events and the organisation alike); Association by calendar years (whole years since MemberSince now); CASE
-- filters and "LastName <> null"; no paging (paged, sorted, searched and totalled in SQL).
-- Kept from the legacy: members of role 2 or 3 with Donor access (IsDMSAccess 1); an OptionC user only when he gave to the organisation (the
-- " * " mark is the IsOptionCUser column); Group Associated = joined (status 2), not exited, not deleted memberships of not-deleted groups;
-- Gender 1 Male, 2 Female, any other Others and empty Male; the filter bounds (the organisation's event count, the largest member money total,
-- the largest membership in years); Top Donor rows = donors with a counted donation and an e-mail, Funds Raised (money) and Estimated Gifts
-- Value (gift estimates) apart, by name (what the user saw).
--
-- Objects:
--   Donor.usp_DonorReport_Manage (Admin; @OrgId and @UserId of the token; read only, no transaction), @ActionId in ascending order with no gaps:
--       1 = filter bounds (DefaultNumber.One): EventsCount (the organisation's not-deleted events of Donor.Event), MaxAmountDonated (the largest
--           money total of a listed member), YearCount (the largest whole years of membership of a listed member).
--       2 = Donor List (DefaultNumber.Two): one row per member (fn_OrganizationMember, 009: role 2 or 3, IsDMSAccess 1; an OptionC user only
--           with a counted donation); filters @StateId (PhysicalState), @IsDeleted (0 Active: membership and account not deleted, 1 Inactive,
--           NULL All), @EventsFrom / @EventsTo (donated events), @AmountFrom / @AmountTo (funds donated), @AssociationYears (whole years, 0 =
--           Below 1 Year), @DateFrom / @DateTo (inclusive days on MemberSince); search = first name, last name or e-mail prefix; sort name
--           (default) / joined / events / amount with DonorId as tie-breaker. Columns DonorId, DonorName, IsOptionCUser, GenderName, Email,
--           PhoneNumber, Address, City, StateName, ZipCode, InvitedOn, GroupCount, DonatedEventCount, AssociationYears, FundsDonated; result set 2
--           TotalCount, TotalAmount (the sum of FundsDonated).
--       3 = Top Donors (DefaultNumber.Three): one row per donor with a counted donation to the organisation and an e-mail; search = first or
--           last name prefix; sort name (default) / funds / gifts with DonorId as tie-breaker. Columns DonorId, DonorName, PhoneNumber, Email,
--           EstimatedGiftsValue, FundsRaised; result set 2 TotalCount, TotalFunds, TotalGifts.
--       Paged (@PageNumber, @PageSize) as given; an export asks for page 1 with the export cap (10,000) and reads TotalCount.
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: those of Donor.fn_OrganizationDonation (015, 016: IX_Donations_EventId_PaymentStatusId, IX_Donations_DonateToOrgId_PaymentStatusId,
-- IX_InKindOrCashInHand_OrganizationId_DonationType_ReceivedOn and the child indexes on Ref_InHandId), of Donor.fn_OrganizationMember (008, 009:
-- IX_UserDetails_OrgId_LastName, IX_Ref_DonorDetails_OrgId_DonorId), IX_DonorGroupMembers_DonorId_StatusId (008), IX_Event_OrgId_IsDeleted_StartDate
-- (013), the primary keys. No index is added.
-- Plan check (2026-11-19, SET STATISTICS IO ON, real data, organisation 1030): see the phase 6 LOG.md. The 100,000-row seed of rule 0.28 is
-- waived by the owner.
-- Depends on: 009 (Donor.fn_OrganizationMember), 013 (Donor.Event), 016 (Donor.fn_OrganizationDonation). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_DonorReport_Manage
    @ActionId         int,
    @OrgId            int,
    @UserId           int,
    @StateId          int            = NULL,
    @IsDeleted        bit            = NULL,
    @EventsFrom       int            = NULL,
    @EventsTo         int            = NULL,
    @AmountFrom       decimal(18, 2) = NULL,
    @AmountTo         decimal(18, 2) = NULL,
    @AssociationYears int            = NULL,
    @DateFrom         date           = NULL,
    @DateTo           date           = NULL,
    @PageNumber       int            = 1,
    @PageSize         int            = 10,
    @Search           nvarchar(100)  = NULL,
    @SortBy           varchar(50)    = NULL,
    @SortDescending   bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @DateToNext datetime = CASE WHEN @DateTo IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(@DateTo AS datetime)) END;

    IF @ActionId NOT IN (1, 2, 3)
        THROW 50001, 'Unknown ActionId.', 1;

    -- what every donor gave to the organisation (counted donations only): money, gift estimates, distinct events
    CREATE TABLE #Given (DonorId int NOT NULL PRIMARY KEY, Funds decimal(18, 2) NOT NULL, Gifts decimal(18, 2) NOT NULL, EventCount int NOT NULL);

    INSERT INTO #Given (DonorId, Funds, Gifts, EventCount)
    SELECT x.DonorId, SUM(CASE WHEN x.DonationTypeId <> 2 THEN x.Amount ELSE 0 END), SUM(CASE WHEN x.DonationTypeId = 2 THEN x.Amount ELSE 0 END),
           COUNT(DISTINCT CASE WHEN x.IsOrgDonation = 0 THEN x.EventId END)
    FROM Donor.fn_OrganizationDonation(@OrgId) AS x
    WHERE x.DonorId > 0
    GROUP BY x.DonorId;

    IF @ActionId IN (1, 2)
    BEGIN
        -- the listed members: role 2 or 3 with Donor access; an OptionC user only when he gave (legacy)
        CREATE TABLE #Member (DonorId int NOT NULL PRIMARY KEY, IsOptionCUser bit NOT NULL, IsDeleted bit NOT NULL, MemberSince datetime NULL,
                              AssociationYears int NOT NULL);

        INSERT INTO #Member (DonorId, IsOptionCUser, IsDeleted, MemberSince, AssociationYears)
        SELECT m.UserId, CAST(CASE WHEN m.IsHome = 1 THEN ISNULL(u.IsOptionCUser, 0) ELSE ISNULL(r.IsOptionCUser, 0) END AS bit),
               CAST(CASE WHEN m.IsDeleted = 1 OR m.IsAccountDeleted = 1 THEN 1 ELSE 0 END AS bit), m.MemberSince,
               CASE WHEN m.MemberSince IS NULL THEN 0
                    ELSE DATEDIFF(YEAR, m.MemberSince, @Today) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, m.MemberSince, @Today), CAST(m.MemberSince AS date)) > @Today THEN 1 ELSE 0 END END
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        LEFT JOIN Donor.Ref_DonorDetails AS r ON r.Ref_DonorId = m.RefId AND m.IsHome = 0
        WHERE m.RoleId IN (2, 3) AND m.IsDMSAccess = 1;

        DELETE mb FROM #Member AS mb WHERE mb.IsOptionCUser = 1 AND NOT EXISTS (SELECT 1 FROM #Given AS g WHERE g.DonorId = mb.DonorId);

        UPDATE #Member SET AssociationYears = 0 WHERE AssociationYears < 0;
    END

    IF @ActionId = 1        -- filter bounds
    BEGIN
        SELECT (SELECT COUNT(1) FROM Donor.Event AS e WHERE e.OrgId = @OrgId AND e.IsDeleted = 0) AS EventsCount,
               ISNULL((SELECT MAX(g.Funds) FROM #Given AS g INNER JOIN #Member AS mb ON mb.DonorId = g.DonorId), 0) AS MaxAmountDonated,
               ISNULL((SELECT MAX(mb.AssociationYears) FROM #Member AS mb), 0) AS YearCount;
    END
    ELSE IF @ActionId = 2   -- Donor List
    BEGIN
        SELECT mb.DonorId,
               CASE WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
               mb.IsOptionCUser,
               CASE WHEN ISNULL(u.Gender, 0) IN (0, 1) THEN 'Male' WHEN u.Gender = 2 THEN 'Female' ELSE 'Others' END AS GenderName,
               ISNULL(u.Email, '') AS Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber, ISNULL(u.PhysicalAddress1, '') AS Address,
               ISNULL(u.PhysicalCity, '') AS City, ISNULL(st.StateName, '') AS StateName, ISNULL(u.PhysicalZipCode, '') AS ZipCode,
               mb.MemberSince AS InvitedOn, ISNULL(gc.GroupCount, 0) AS GroupCount, ISNULL(g.EventCount, 0) AS DonatedEventCount,
               mb.AssociationYears, ISNULL(g.Funds, 0) AS FundsDonated
        INTO #List
        FROM #Member AS mb
        INNER JOIN dbo.UserDetails AS u ON u.UserId = mb.DonorId
        LEFT JOIN #Given AS g ON g.DonorId = mb.DonorId
        LEFT JOIN dbo.States_Full AS st ON st.ID = u.PhysicalState
        OUTER APPLY (SELECT COUNT(1) AS GroupCount
                     FROM Donor.DonorGroupMembers AS gm
                     INNER JOIN Donor.GroupsDetails AS gd ON gd.GroupId = gm.GroupId
                     WHERE gm.DonorId = mb.DonorId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND ISNULL(gm.IsDeleted, 0) = 0
                       AND ISNULL(gd.IsDeleted, 0) = 0) AS gc
        WHERE (@IsDeleted IS NULL OR mb.IsDeleted = @IsDeleted)
          AND (@StateId IS NULL OR u.PhysicalState = @StateId)
          AND (@EventsFrom IS NULL OR ISNULL(g.EventCount, 0) >= @EventsFrom)
          AND (@EventsTo IS NULL OR ISNULL(g.EventCount, 0) <= @EventsTo)
          AND (@AmountFrom IS NULL OR ISNULL(g.Funds, 0) >= @AmountFrom)
          AND (@AmountTo IS NULL OR ISNULL(g.Funds, 0) <= @AmountTo)
          AND (@AssociationYears IS NULL OR mb.AssociationYears = @AssociationYears)
          AND (@DateFrom IS NULL OR mb.MemberSince >= @DateFrom)
          AND (@DateToNext IS NULL OR mb.MemberSince < @DateToNext)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%' OR u.Email LIKE @Search + '%')
        OPTION (RECOMPILE);

        SELECT l.DonorId, l.DonorName, l.IsOptionCUser, l.GenderName, l.Email, l.PhoneNumber, l.Address, l.City, l.StateName, l.ZipCode, l.InvitedOn,
               l.GroupCount, l.DonatedEventCount, l.AssociationYears, l.FundsDonated
        FROM #List AS l
        ORDER BY CASE WHEN @SortBy = 'joined' AND @SortDescending = 0 THEN l.InvitedOn END ASC,
                 CASE WHEN @SortBy = 'joined' AND @SortDescending = 1 THEN l.InvitedOn END DESC,
                 CASE WHEN @SortBy = 'events' AND @SortDescending = 0 THEN l.DonatedEventCount END ASC,
                 CASE WHEN @SortBy = 'events' AND @SortDescending = 1 THEN l.DonatedEventCount END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN l.FundsDonated END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN l.FundsDonated END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('joined', 'events', 'amount') AND @SortDescending = 0 THEN l.DonorName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('joined', 'events', 'amount') AND @SortDescending = 1 THEN l.DonorName END DESC,
                 l.DonorId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(l.FundsDonated), 0) AS TotalAmount FROM #List AS l;
    END
    ELSE                    -- 3 Top Donors
    BEGIN
        SELECT g.DonorId,
               CASE WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
               ISNULL(u.PhoneNumber, '') AS PhoneNumber, u.Email, g.Gifts AS EstimatedGiftsValue, g.Funds AS FundsRaised
        INTO #Top
        FROM #Given AS g
        INNER JOIN dbo.UserDetails AS u ON u.UserId = g.DonorId
        WHERE ISNULL(u.Email, '') <> ''
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%')
        OPTION (RECOMPILE);

        SELECT t.DonorId, t.DonorName, t.PhoneNumber, t.Email, t.EstimatedGiftsValue, t.FundsRaised
        FROM #Top AS t
        ORDER BY CASE WHEN @SortBy = 'funds' AND @SortDescending = 0 THEN t.FundsRaised END ASC,
                 CASE WHEN @SortBy = 'funds' AND @SortDescending = 1 THEN t.FundsRaised END DESC,
                 CASE WHEN @SortBy = 'gifts' AND @SortDescending = 0 THEN t.EstimatedGiftsValue END ASC,
                 CASE WHEN @SortBy = 'gifts' AND @SortDescending = 1 THEN t.EstimatedGiftsValue END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('funds', 'gifts') AND @SortDescending = 0 THEN t.DonorName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('funds', 'gifts') AND @SortDescending = 1 THEN t.DonorName END DESC,
                 t.DonorId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(t.FundsRaised), 0) AS TotalFunds, ISNULL(SUM(t.EstimatedGiftsValue), 0) AS TotalGifts FROM #Top AS t;
    END
END
GO
