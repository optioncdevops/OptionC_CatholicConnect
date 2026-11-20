-- Donation reports: Event Based, Organization Based, Donation By Family, Donation By Individuals (Donor phase 6 slice B, PHASE.md 1.1 "One source
-- of donations", "Cash / Online Transfers vs Gifts", "Grouping as the legacy, paged in SQL", "Donation By Family / Individuals (D-B.24)"; items
-- D-B.22, D-B.23, D-B.24). Legacy re-specified (read with OBJECT_DEFINITION and the page scripts, analysis
-- Doc/Migration/Donor/Inventory/H_phase6_reports_recheck.md 1.3 to 1.5): Donor.ReportEventDonationSummary, Donor.ReportOrgDonationSummary,
-- Donor.ReportFamilyDonation, Donor.ReportIndividualDonation (FilterId 1, 2) over the views Donor.EventFundedDonations,
-- Donor.OrganizationFundedDonations, Donor.InKindDonations and the helper Donor.GetDonorsByOrganization.
-- Not carried over (defects 1, 3, 4, 5, 7, 8, 11): the organisation from the query string (the token's @OrgId; an event, category, family group or
-- donor of another organisation answers Found 0); EXEC EMS.AutoEventCompleted inside a read (the shown status of 013 instead: an Active event past
-- its end date counts as Completed); donations to other organisations' events and groups (every row comes from Donor.fn_OrganizationDonation,
-- 016, bounded by @OrgId); donations of non-members left out (every counted donation is listed); the raw dates of the Organization Based cash
-- branch; CASE filters, temp tables of every group, "Last ,First" and the ROW_NUMBER blanking of repeated names (every row carries its names);
-- the coordinator parameters; no paging (paged in SQL, the group totals over the whole filter).
-- Kept from the legacy: the tabs (@Kind 1 Cash / Online Transfers: cash, cheque, credit card, eCheck and other online rows; 2 Gifts: the gift
-- lines by their estimate); "Donated As" By Cash, By Check, By CC, By eCheck, "-" for another online method; Is Inkind, Gift Type (the item name
-- of a per-item gift, else the gift text) and Gift Quantity; Event Based grouped by event (and group in Group mode), Organization Based by
-- category (and group); Donation By Family with the member's relation ("-" when none), Donation By Individuals with the group name; the
-- organisation donations marked (IsOrgDonation).
--
-- Objects:
--   Donor.usp_DonationReport_Manage (Admin; @OrgId and @UserId of the token; read only, no transaction), @ActionId in ascending order with no gaps.
--       Common filters: @Kind (1 or 2), @DateFrom / @DateTo (inclusive days on DonatedOn). Every action answers result set 1 Found (1, or 0 when
--       the picked event, category, family group or donor is not the organisation's), then the page, then TotalCount, TotalAmount (Grand Total,
--       or Estimated Grand Total for gifts). Rows: SourceId, RecordId, LineId (the unique key of fn_OrganizationDonation), DonorId, DonorName,
--       Email, PhoneNumber, EventId, EventName, IsOrgDonation, CategoryId, CategoryName, GroupId, GroupName, DonatedAs, IsInKind, GiftType,
--       Quantity, DonatedOn, Amount.
--       1 = Event Based (DefaultNumber.One; @DonorTypeId 1 or 2, @EventId NULL = every event, @EventStatusId the shown status 1 to 4 or NULL):
--           the event donations; fixed order event name, event, group name and group (type 2), donor name, newest first; search = donor or group
--           name prefix; + EventTotal (the event's sum), GroupTotal (the event and group's sum) over the whole filter.
--       2 = Organization Based (DefaultNumber.Two; @DonorTypeId, @CategoryId NULL = every category; the organisation's or the global one (-1)):
--           the organisation donations; fixed order category name, category, group, donor name, newest first; search as 1; + CategoryTotal,
--           GroupTotal.
--       3 = Donation By Family (DefaultNumber.Three; @GroupId: a not-deleted, not-OptionC family group of the organisation): the donations made
--           as that group (DonorTypeId 2), to events and the organisation; search = member name prefix; sort member (default) / date / amount;
--           + RelationName (the member's dbo.RelationTypes, "-" when none).
--       4 = Donation By Individuals (DefaultNumber.Four; @DonorId: a member of the organisation, fn_OrganizationMember): the donor's donations,
--           individual or as a group; search = event or category name prefix; sort event (default: the event or category name) / date / amount.
--       Paged (@PageNumber, @PageSize) as given with SourceId, RecordId, LineId as tie-breaker; an export asks for page 1 with the export cap
--       (10,000) and reads TotalCount.
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: those of Donor.fn_OrganizationDonation (015, 016: IX_Donations_EventId_PaymentStatusId, IX_Donations_DonateToOrgId_PaymentStatusId,
-- IX_InKindOrCashInHand_OrganizationId_DonationType_ReceivedOn and the child indexes on Ref_InHandId), IX_Event_OrgId_IsDeleted_StartDate (013),
-- IX_DonorGroupMembers_GroupId_StatusId (008), the primary keys. No index is added.
-- Plan check (2026-11-19, SET STATISTICS IO ON, real data, organisation 1030): see the phase 6 LOG.md. The 100,000-row seed of rule 0.28 is
-- waived by the owner.
-- Depends on: 009 (Donor.fn_OrganizationMember), 013 (Donor.Event, Donor.EventItem), 016 (Donor.fn_OrganizationDonation). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_DonationReport_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @Kind           int           = 1,
    @DonorTypeId    int           = 1,
    @EventId        int           = NULL,
    @EventStatusId  int           = NULL,
    @CategoryId     int           = NULL,
    @GroupId        int           = NULL,
    @DonorId        int           = NULL,
    @DateFrom       date          = NULL,
    @DateTo         date          = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @DateToNext datetime = CASE WHEN @DateTo IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(@DateTo AS datetime)) END;
    DECLARE @Found bit = 1;

    IF @ActionId NOT IN (1, 2, 3, 4)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1 AND @EventId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Donor.Event AS e WHERE e.EventId = @EventId AND e.OrgId = @OrgId)
        SET @Found = 0;
    ELSE IF @ActionId = 2 AND @CategoryId IS NOT NULL
            AND NOT EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@OrgId, -1))
        SET @Found = 0;
    ELSE IF @ActionId = 3 AND NOT EXISTS (SELECT 1 FROM Donor.GroupsDetails AS g
                                          WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND ISNULL(g.IsDeleted, 0) = 0
                                            AND ISNULL(g.IsOptionCGroup, 0) = 0 AND g.IsFamilyGroup = 1)
        SET @Found = 0;
    ELSE IF @ActionId = 4 AND NOT EXISTS (SELECT 1 FROM Donor.fn_OrganizationMember(@OrgId) AS m WHERE m.UserId = @DonorId)
        SET @Found = 0;

    SELECT @Found AS Found;

    SELECT x.SourceId, x.RecordId, x.LineId, x.DonorId,
           CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
           ISNULL(u.Email, '') AS Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber, x.EventId, CAST(ISNULL(ev.EventName, '') AS nvarchar(200)) AS EventName,
           x.IsOrgDonation, x.CategoryId, ISNULL(cat.CategoryName, '') AS CategoryName, x.GroupId, ISNULL(g.GroupName, '') AS GroupName,
           CASE WHEN x.DonationTypeId = 2 THEN '' ELSE CASE x.DonationTypeId WHEN 1 THEN 'By Cash' WHEN 3 THEN 'By Check' WHEN 4 THEN 'By CC' WHEN 5 THEN 'By eCheck' ELSE '-' END END AS DonatedAs,
           x.IsInKind,
           CAST(CASE WHEN x.DonationTypeId <> 2 THEN '' WHEN x.IsInKind = 1 THEN ISNULL(it.ItemName, '') ELSE ISNULL(x.GiftType, '') END AS nvarchar(100)) AS GiftType,
           x.Quantity, x.DonatedOn, x.Amount,
           CAST('' AS varchar(50)) AS RelationName
    INTO #Rows
    FROM Donor.fn_OrganizationDonation(@OrgId) AS x
    LEFT JOIN Donor.Event AS ev ON ev.EventId = x.EventId AND x.IsOrgDonation = 0
    LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = x.CategoryId AND x.IsOrgDonation = 1
    LEFT JOIN Donor.EventItem AS it ON it.ItemId = x.ItemId
    LEFT JOIN dbo.UserDetails AS u ON u.UserId = x.DonorId
    LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = x.GroupId AND x.GroupId > 0
    WHERE @Found = 1
      AND ((@Kind = 1 AND x.DonationTypeId <> 2) OR (@Kind = 2 AND x.DonationTypeId = 2))
      AND (@DateFrom IS NULL OR x.DonatedOn >= @DateFrom)
      AND (@DateToNext IS NULL OR x.DonatedOn < @DateToNext)
      AND ((@ActionId = 1 AND x.IsOrgDonation = 0 AND x.DonorTypeId = @DonorTypeId
            AND (@EventId IS NULL OR x.EventId = @EventId)
            AND (@EventStatusId IS NULL OR CASE WHEN ev.StatusId = 2 AND ev.EndDate < @Today THEN 3 ELSE ev.StatusId END = @EventStatusId))
        OR (@ActionId = 2 AND x.IsOrgDonation = 1 AND x.DonorTypeId = @DonorTypeId AND (@CategoryId IS NULL OR x.CategoryId = @CategoryId))
        OR (@ActionId = 3 AND x.DonorTypeId = 2 AND x.GroupId = @GroupId)
        OR (@ActionId = 4 AND x.DonorId = @DonorId))
      AND (@Search IS NULL
        OR (@ActionId IN (1, 2) AND (u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%' OR g.GroupName LIKE @Search + '%'))
        OR (@ActionId = 3 AND (u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%'))
        OR (@ActionId = 4 AND (ev.EventName LIKE @Search + '%' OR cat.CategoryName LIKE @Search + '%')))
    OPTION (RECOMPILE);

    IF @ActionId = 1        -- Event Based: grouped by event (and group), fixed order
        SELECT r.SourceId, r.RecordId, r.LineId, r.DonorId, r.DonorName, r.Email, r.PhoneNumber, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryId,
               r.CategoryName, r.GroupId, r.GroupName, r.DonatedAs, r.IsInKind, r.GiftType, r.Quantity, r.DonatedOn, r.Amount,
               SUM(r.Amount) OVER (PARTITION BY r.EventId) AS EventTotal, SUM(r.Amount) OVER (PARTITION BY r.EventId, r.GroupId) AS GroupTotal
        FROM #Rows AS r
        ORDER BY r.EventName, r.EventId, r.GroupName, r.GroupId, r.DonorName, r.DonatedOn DESC, r.SourceId, r.RecordId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
    ELSE IF @ActionId = 2   -- Organization Based: grouped by category (and group), fixed order
        SELECT r.SourceId, r.RecordId, r.LineId, r.DonorId, r.DonorName, r.Email, r.PhoneNumber, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryId,
               r.CategoryName, r.GroupId, r.GroupName, r.DonatedAs, r.IsInKind, r.GiftType, r.Quantity, r.DonatedOn, r.Amount,
               SUM(r.Amount) OVER (PARTITION BY r.CategoryId) AS CategoryTotal, SUM(r.Amount) OVER (PARTITION BY r.CategoryId, r.GroupId) AS GroupTotal
        FROM #Rows AS r
        ORDER BY r.CategoryName, r.CategoryId, r.GroupName, r.GroupId, r.DonorName, r.DonatedOn DESC, r.SourceId, r.RecordId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
    ELSE IF @ActionId = 3   -- Donation By Family: the member's relation in the group
    BEGIN
        UPDATE r
        SET RelationName = ISNULL(rel.RelationType, '-')
        FROM #Rows AS r
        OUTER APPLY (SELECT TOP (1) rt.RelationType
                     FROM Donor.DonorGroupMembers AS gm
                     INNER JOIN dbo.RelationTypes AS rt ON rt.RelationId = gm.RelationType
                     WHERE gm.GroupId = @GroupId AND gm.DonorId = r.DonorId
                     ORDER BY ISNULL(gm.IsDeleted, 0), gm.GMemberId DESC) AS rel;

        SELECT r.SourceId, r.RecordId, r.LineId, r.DonorId, r.DonorName, r.Email, r.PhoneNumber, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryId,
               r.CategoryName, r.GroupId, r.GroupName, r.DonatedAs, r.IsInKind, r.GiftType, r.Quantity, r.DonatedOn, r.Amount, r.RelationName
        FROM #Rows AS r
        ORDER BY CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN r.DonatedOn END ASC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 1 THEN r.DonatedOn END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('date', 'amount') AND @SortDescending = 0 THEN r.DonorName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('date', 'amount') AND @SortDescending = 1 THEN r.DonorName END DESC,
                 r.DonatedOn DESC, r.SourceId, r.RecordId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
    END
    ELSE                    -- 4 Donation By Individuals
        SELECT r.SourceId, r.RecordId, r.LineId, r.DonorId, r.DonorName, r.Email, r.PhoneNumber, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryId,
               r.CategoryName, r.GroupId, r.GroupName, r.DonatedAs, r.IsInKind, r.GiftType, r.Quantity, r.DonatedOn, r.Amount
        FROM #Rows AS r
        ORDER BY CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN r.DonatedOn END ASC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 1 THEN r.DonatedOn END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('date', 'amount') AND @SortDescending = 0 THEN CASE WHEN r.IsOrgDonation = 1 THEN CAST(r.CategoryName AS nvarchar(200)) ELSE r.EventName END END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('date', 'amount') AND @SortDescending = 1 THEN CASE WHEN r.IsOrgDonation = 1 THEN CAST(r.CategoryName AS nvarchar(200)) ELSE r.EventName END END DESC,
                 r.DonatedOn DESC, r.SourceId, r.RecordId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

    SELECT COUNT(1) AS TotalCount, ISNULL(SUM(r.Amount), 0) AS TotalAmount FROM #Rows AS r;
END
GO
