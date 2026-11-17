-- Donation lists of the Admin, cheque approve / reject, the single donor donations view and the group donations of the Group Donors tab (Donor
-- phase 2 slice B, PHASE.md 2.1, items D-A.22, D-A.26 and the group donations modal carried from phase 1). Legacy re-specified (read with
-- OBJECT_DEFINITION, analysis Doc/Migration/Donor/Inventory/D_phase2_donations_recheck.md 1.1, 1.5, 1.9): Donor.GetDonationDetails (FilterId 1
-- online, 2 in-hand, 3 cheques), Donor.UpdateChequePayment, Donor.GetOnlineDonationHistory, Donor.GetIndividualDonorDonationDetails,
-- Donor.GetGroupDonationByGroupAdmin and the views Donor.InKindDonations, Donor.EventFundedDonations, Donor.OrganizationFundedDonations,
-- Donor.OverAllDonations (left in place, not used by the new code).
-- Not carried over (PHASE.md 1.1, defects 1, 2, 6, 7, 8, 19, 26): the organisation, cheque and donor ids from the browser without a check (every
-- read is bounded by @OrgId of the token; a cheque, donor or group of another organisation answers not found); the GET that approved or rejected
-- a cheque; the status change without a rule (only a Submitted cheque changes, a reject keeps its reason, defect 6); the OR without parentheses
-- of the group online branch and the ">=" status filter of the in-hand branch (defect 7: every filter applies to every row, the status is
-- compared with "="); the event status read from the stored value (the shown status of 013 is used: an Active event past its end date counts as
-- Completed); "Last, First" built with "LastName <> null" (defect 8: first name only when there is no last name); the New York / United States
-- default of the single donor profile and the missing membership check (defect 19); the whole list sorted and paged in the browser (defect 26:
-- paged, sorted and totalled in SQL); the row-number blanking of repeated names; the e-mail and phone of the group creator on the group in-hand
-- rows (the donor's own e-mail and phone are shown, as on the online and cheque rows).
-- Kept from the legacy: only Donor.Donations rows with PaymentStatusId = 3 are online donations (no other status counts); in-hand cash and gifts
-- count at once, a cheque only when approved (IsChequeStatus 1); a gift counts with its estimate; the online list is summed per donor (or per
-- group and member) and event, with the per-donor history; organisation donations (EventId 0) belong to DonateToOrgId (online) or
-- OrganizationId (in-hand); cheque statuses 0 Submitted, 1 Approved ("Reconciliation"), 2 Rejected; the texts of the donation types "By Cash",
-- "By Gift", "By Check", "By CC", "By eCheck" (legacy "By cheque" written as the screens write it). Legacy rows have no foreign keys and some
-- point at organisations, users, groups, events or items that no longer exist: every name is read with a LEFT JOIN, so such rows are listed with
-- an empty name instead of breaking the list.
--
-- Outcome codes (column Outcome, the Application enum DonationOutcome): 1 done, 2 not found (the cheque, donor or group is not one of the
-- organisation's), 7 invalid state (the cheque is not Submitted).
--
-- Objects:
--   Donor.fn_OrganizationDonation(@OrgId)  inline table function: every counted donation of the organisation, one row per online donation, cash
--       header, gift line and approved cheque. Columns: SourceId (1 online, 2 in hand), RecordId (DonationId or InHandId), LineId (the gift line,
--       else 0), DonorId, DonorTypeId (1 individual, 2 group), GroupId (DonatedBy of a group online donation, DonatedByGroup in hand, else 0),
--       EventId, IsOrgDonation, CategoryId (0 for an event donation), DonatedOn (TransactionOn / ReceivedOn), DonationTypeId (1 cash, 2 gift,
--       3 cheque, 4 credit card ('Credit Card', 'Credit', '4'), 5 eCheck ('eCheck', '5'), 0 another online method), PaymentMethod, IsInKind,
--       ItemId, GiftType, Quantity (InkindQuantity of a per-item gift, else GiftQuantity), ChequeNumber, Amount, Description. Online rows:
--       PaymentStatusId 3 and an event of the organisation (Donor.Event, 013, same ids as the legacy events) or EventId 0 with DonateToOrgId =
--       the organisation; in-hand rows: OrganizationId = the organisation.
--   Donor.usp_Donation_Manage (Admin; @OrgId and @UserId of the token), @ActionId in ascending order with no gaps:
--       1 = cheque status (DefaultNumber.One, @ChequeId, @Approve, @Reason): 2 when the cheque is not one of the organisation's in-hand cheques;
--           7 when it is not Submitted (IsChequeStatus 0); else IsChequeStatus 1 with Reason '' (legacy approve) or 2 with the reason. One
--           transaction, the cheque read with UPDLOCK, HOLDLOCK. Answer: Outcome, ChequeId.
--       2 = online list (DefaultNumber.Two): the paid online donations summed per (donor, event) for @DonorTypeId 1 and per (group, member, event)
--           for 2; filters below on TransactionOn; sort event (default, legacy) / donor / amount; columns DonorId, GroupId, GroupName, DonorName,
--           Email, EventId, EventName, IsOrgDonation, Amount (the sum), DonationCount; result set 2 TotalCount, TotalAmount.
--       3 = online history (DefaultNumber.Three, @DonorId, @EventId (0 = organisation donations), @DonorTypeId, @GroupId for a group): the paid
--           online donations of that row of the list, filters @DateFrom / @DateTo, oldest first (legacy): DonationId, DonatedOn, Amount,
--           PaymentMethod ('-' when empty). Bounded by one donor and event, returned whole.
--       4 = in-hand list (DefaultNumber.Four): one row per cash header, gift line and approved cheque of @DonorTypeId; filters below on ReceivedOn;
--           sort date (default: newest first) / event / donor / amount; columns InHandId, LineId, EventId, EventName, IsOrgDonation, CategoryName,
--           GroupId, GroupName, DonorId, DonorName, Email, PhoneNumber, DonationTypeId, GiftName ("By Cash", "By Check", the item name of a
--           per-item gift (Donor.EventItem, same ids as the legacy items) or the gift type), IsInKind, Quantity, Amount, Description, DonatedOn;
--           result set 2 TotalCount, TotalAmount.
--       5 = cheque list (DefaultNumber.Five): every cheque of @DonorTypeId, any status; filters below on SubmittedOn; sort submitted (default:
--           newest first) / donor / amount / status; columns ChequeId, InHandId, EventId, EventName, IsOrgDonation, CategoryName, GroupId,
--           GroupName, DonorId, DonorName, Email, ChequeNumber, SubmittedOn, ChequeDate, Description, Amount, StatusId (0, 1, 2), Reason;
--           result set 2 TotalCount, TotalAmount.
--       6 = single donor (DefaultNumber.Six, @DonorId): result set 1 Found (the donor is a member of the organisation whose membership and
--           account are not deleted, role 2 or 3); result set 2 the profile (Donor.fn_DonorProfile, 010: no state or country when none is
--           stored, defect 19); result set 3 one page of every counted donation of the donor to the organisation (fn_OrganizationDonation),
--           newest first unless @SortBy 'date' with @SortDescending 0; result set 4 TotalCount, TotalAmount.
--       7 = group donations (DefaultNumber.Seven, @GroupId): result set 1 Found (a group of the organisation, not deleted, not an OptionC group:
--           the Group Donors tab); result set 2 one page of the donations made for the group (DonorTypeId 2) to the organisation, newest first;
--           result set 3 TotalCount, TotalAmount.
--       Filters of 2, 4 and 5: @DonorTypeId (1 or 2, required, legacy), @DonatedBy (the donor for 1, the group for 2; NULL = all), @EventId (NULL =
--           all, 0 = organisation donations only, else that event), @EventStatusId (the shown status 1 to 4 of the event; organisation donations
--           have none and are left out when it is set), @DateFrom / @DateTo (inclusive days). Paged (@PageNumber, @PageSize) with a unique
--           tie-breaker.
--       Rows of 6 and 7: SourceId, RecordId, LineId, DonorId, DonorName, Email, PhoneNumber, EventId, EventName, IsOrgDonation, OrganizationName
--           ("{name} ({id})" for an organisation donation, legacy), CategoryName, GroupId, GroupName, DonatedOn, DonationTypeId, DonationTypeName,
--           IsInKind, GiftName, Quantity, ChequeNumber, Amount.
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on (015): IX_InKindOrCashInHand_OrganizationId_DonationType_ReceivedOn, IX_InKindOrCashInHand_DonatedDonorId,
-- IX_InKindOrCashInHand_DonatedByGroup, the child indexes on Ref_InHandId, IX_Donations_EventId_PaymentStatusId,
-- IX_Donations_DonateToOrgId_PaymentStatusId, IX_Donations_DonorId_PaymentStatusId; IX_Event_OrgId_IsDeleted_StartDate (013); the primary keys.
-- Plan check (2026-11-16, SET STATISTICS IO ON, real data: 81 headers, 664 online donations; the 100,000-row seed of rule 0.28 was not run,
-- PHASE.md 3 open): see LOG.md for the numbers of 2, 4, 5, 6 and 7.
-- Depends on: 009 (Donor.fn_OrganizationMember), 010 (Donor.fn_DonorProfile), 013, 014, 015 (indexes). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

CREATE OR ALTER FUNCTION Donor.fn_OrganizationDonation (@OrgId int)
RETURNS TABLE
AS
RETURN
(
    -- online, event donations of the organisation's events
    SELECT 1 AS SourceId, d.DonationId AS RecordId, 0 AS LineId, d.DonorId, d.DonorTypeId,
           CASE WHEN d.DonorTypeId = 2 THEN d.DonatedBy ELSE 0 END AS GroupId, d.EventId, CAST(0 AS bit) AS IsOrgDonation, 0 AS CategoryId,
           d.TransactionOn AS DonatedOn,
           CASE WHEN d.PaymentMethod IN ('Credit Card', 'Credit', '4') THEN 4 WHEN d.PaymentMethod IN ('eCheck', '5') THEN 5 ELSE 0 END AS DonationTypeId,
           d.PaymentMethod, CAST(0 AS bit) AS IsInKind, CAST(NULL AS int) AS ItemId, CAST(NULL AS varchar(100)) AS GiftType,
           CAST(NULL AS int) AS Quantity, CAST(NULL AS varchar(30)) AS ChequeNumber, ISNULL(d.Amount, 0) AS Amount, CAST(NULL AS varchar(1000)) AS Description
    FROM Donor.Donations AS d
    INNER JOIN Donor.Event AS e ON e.EventId = d.EventId
    WHERE d.EventId > 0 AND d.PaymentStatusId = 3 AND e.OrgId = @OrgId
    UNION ALL
    -- online, organisation donations
    SELECT 1, d.DonationId, 0, d.DonorId, d.DonorTypeId, CASE WHEN d.DonorTypeId = 2 THEN d.DonatedBy ELSE 0 END, 0, CAST(1 AS bit),
           ISNULL(d.OrgDonationCategoryId, 0), d.TransactionOn,
           CASE WHEN d.PaymentMethod IN ('Credit Card', 'Credit', '4') THEN 4 WHEN d.PaymentMethod IN ('eCheck', '5') THEN 5 ELSE 0 END,
           d.PaymentMethod, CAST(0 AS bit), NULL, NULL, NULL, NULL, ISNULL(d.Amount, 0), NULL
    FROM Donor.Donations AS d
    WHERE d.EventId = 0 AND d.DonateToOrgId = @OrgId AND d.PaymentStatusId = 3
    UNION ALL
    -- in hand, cash
    SELECT 2, h.InHandId, 0, h.DonatedDonorId, h.DonorTypeId, ISNULL(h.DonatedByGroup, 0), h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit),
           ISNULL(h.OrgDonationCategoryId, 0), h.ReceivedOn, 1, NULL, CAST(0 AS bit), NULL, NULL, NULL, NULL, ISNULL(c.Amount, 0), h.Description
    FROM Donor.InKindOrCashInHand AS h
    INNER JOIN Donor.Ref_InHandCashDetails AS c ON c.Ref_InHandId = h.InHandId
    WHERE h.OrganizationId = @OrgId AND h.DonationType = 1
    UNION ALL
    -- in hand, gifts (one row per line)
    SELECT 2, h.InHandId, g.Ref_InKindId, h.DonatedDonorId, h.DonorTypeId, ISNULL(h.DonatedByGroup, 0), h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit),
           ISNULL(h.OrgDonationCategoryId, 0), h.ReceivedOn, 2, NULL, CAST(ISNULL(h.IsInkindEvent, 0) AS bit),
           CASE WHEN h.IsInkindEvent = 1 THEN g.InkindItemId END, g.GiftType,
           CASE WHEN h.IsInkindEvent = 1 THEN g.InkindQuantity ELSE g.GiftQuantity END, NULL, ISNULL(g.EstimatedAmount, 0), h.Description
    FROM Donor.InKindOrCashInHand AS h
    INNER JOIN Donor.Ref_InKindOrGiftDetails AS g ON g.Ref_InHandId = h.InHandId
    WHERE h.OrganizationId = @OrgId AND h.DonationType = 2
    UNION ALL
    -- in hand, approved cheques
    SELECT 2, h.InHandId, 0, h.DonatedDonorId, h.DonorTypeId, ISNULL(h.DonatedByGroup, 0), h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit),
           ISNULL(h.OrgDonationCategoryId, 0), h.ReceivedOn, 3, NULL, CAST(0 AS bit), NULL, NULL, NULL, q.ChequeNumber, ISNULL(q.ChequeAmount, 0), h.Description
    FROM Donor.InKindOrCashInHand AS h
    INNER JOIN Donor.Ref_InHandChequeDetails AS q ON q.Ref_InHandId = h.InHandId
    WHERE h.OrganizationId = @OrgId AND h.DonationType = 3 AND q.IsChequeStatus = 1
);
GO

CREATE OR ALTER PROCEDURE Donor.usp_Donation_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @ChequeId       int          = NULL,
    @Approve        bit          = NULL,
    @Reason         varchar(500) = NULL,
    @DonorTypeId    int          = 1,
    @DonatedBy      int          = NULL,
    @DonorId        int          = NULL,
    @GroupId        int          = NULL,
    @EventId        int          = NULL,
    @EventStatusId  int          = NULL,
    @DateFrom       date         = NULL,
    @DateTo         date         = NULL,
    @PageNumber     int          = 1,
    @PageSize       int          = 10,
    @SortBy         varchar(50)  = NULL,
    @SortDescending bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @DateToNext datetime = CASE WHEN @DateTo IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(@DateTo AS datetime)) END;
    DECLARE @Outcome int, @Status int, @Found bit;
    DECLARE @OrganizationName varchar(300) = (SELECT TOP (1) CONCAT(o.OrganizationName, ' (', o.OrganizationId, ')')
                                              FROM dbo.Organizations AS o WHERE o.OrganizationId = @OrgId);

    IF @ActionId = 1        -- cheque status
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Status = ISNULL(q.IsChequeStatus, 0)
            FROM Donor.Ref_InHandChequeDetails AS q WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = q.Ref_InHandId
            WHERE q.Ref_InHandChequeId = @ChequeId AND h.OrganizationId = @OrgId AND h.DonationType = 3;

            IF @@ROWCOUNT = 0
                SET @Outcome = 2;
            ELSE IF @Status <> 0
                SET @Outcome = 7;
            ELSE
            BEGIN
                UPDATE Donor.Ref_InHandChequeDetails
                SET IsChequeStatus = CASE WHEN @Approve = 1 THEN 1 ELSE 2 END, Reason = CASE WHEN @Approve = 1 THEN '' ELSE @Reason END
                WHERE Ref_InHandChequeId = @ChequeId;

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@ChequeId, 0) AS ChequeId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- online list: summed per donor (or group and member) and event
    BEGIN
        SELECT r.DonorId, r.GroupId, ISNULL(g.GroupName, '') AS GroupName,
               CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
               ISNULL(u.Email, '') AS Email, r.EventId, ISNULL(ev.EventName, '') AS EventName, r.IsOrgDonation, r.Amount, r.DonationCount
        FROM
        (
            SELECT x.DonorId, x.GroupId, x.EventId, x.IsOrgDonation, SUM(x.Amount) AS Amount, COUNT(*) AS DonationCount
            FROM Donor.fn_OrganizationDonation(@OrgId) AS x
            LEFT JOIN Donor.Event AS e ON e.EventId = x.EventId AND x.IsOrgDonation = 0
            WHERE x.SourceId = 1 AND x.DonorTypeId = @DonorTypeId
              AND (@DonatedBy IS NULL OR (@DonorTypeId = 1 AND x.DonorId = @DonatedBy) OR (@DonorTypeId = 2 AND x.GroupId = @DonatedBy))
              AND (@EventId IS NULL OR (@EventId = 0 AND x.IsOrgDonation = 1) OR (@EventId > 0 AND x.IsOrgDonation = 0 AND x.EventId = @EventId))
              AND (@EventStatusId IS NULL OR CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END = @EventStatusId)
              AND (@DateFrom IS NULL OR x.DonatedOn >= @DateFrom)
              AND (@DateToNext IS NULL OR x.DonatedOn < @DateToNext)
            GROUP BY x.DonorId, x.GroupId, x.EventId, x.IsOrgDonation
        ) AS r
        LEFT JOIN Donor.Event AS ev ON ev.EventId = r.EventId AND r.IsOrgDonation = 0
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId
        LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = r.GroupId AND r.GroupId > 0
        ORDER BY CASE WHEN @SortBy = 'donor' AND @SortDescending = 0 THEN CONCAT(u.LastName, ', ', u.FirstName) END ASC,
                 CASE WHEN @SortBy = 'donor' AND @SortDescending = 1 THEN CONCAT(u.LastName, ', ', u.FirstName) END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('donor', 'amount') AND @SortDescending = 0 THEN ISNULL(ev.EventName, '') END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('donor', 'amount') AND @SortDescending = 1 THEN ISNULL(ev.EventName, '') END DESC,
                 r.EventId, r.GroupId, r.DonorId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(r.Amount), 0) AS TotalAmount
        FROM
        (
            SELECT SUM(x.Amount) AS Amount
            FROM Donor.fn_OrganizationDonation(@OrgId) AS x
            LEFT JOIN Donor.Event AS e ON e.EventId = x.EventId AND x.IsOrgDonation = 0
            WHERE x.SourceId = 1 AND x.DonorTypeId = @DonorTypeId
              AND (@DonatedBy IS NULL OR (@DonorTypeId = 1 AND x.DonorId = @DonatedBy) OR (@DonorTypeId = 2 AND x.GroupId = @DonatedBy))
              AND (@EventId IS NULL OR (@EventId = 0 AND x.IsOrgDonation = 1) OR (@EventId > 0 AND x.IsOrgDonation = 0 AND x.EventId = @EventId))
              AND (@EventStatusId IS NULL OR CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END = @EventStatusId)
              AND (@DateFrom IS NULL OR x.DonatedOn >= @DateFrom)
              AND (@DateToNext IS NULL OR x.DonatedOn < @DateToNext)
            GROUP BY x.DonorId, x.GroupId, x.EventId, x.IsOrgDonation
        ) AS r
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- online history of one row of the online list
        SELECT x.RecordId AS DonationId, x.DonatedOn, x.Amount, ISNULL(NULLIF(x.PaymentMethod, ''), '-') AS PaymentMethod
        FROM Donor.fn_OrganizationDonation(@OrgId) AS x
        WHERE x.SourceId = 1 AND x.DonorTypeId = @DonorTypeId AND x.DonorId = @DonorId
          AND (@DonorTypeId = 1 OR x.GroupId = @GroupId)
          AND ((@EventId = 0 AND x.IsOrgDonation = 1) OR (@EventId > 0 AND x.IsOrgDonation = 0 AND x.EventId = @EventId))
          AND (@DateFrom IS NULL OR x.DonatedOn >= @DateFrom)
          AND (@DateToNext IS NULL OR x.DonatedOn < @DateToNext)
        ORDER BY x.DonatedOn, x.RecordId
        OPTION (RECOMPILE);
    ELSE IF @ActionId = 4   -- in-hand list: cash, gift lines, approved cheques
    BEGIN
        SELECT r.InHandId, r.LineId, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryName, r.GroupId, r.GroupName, r.DonorId, r.DonorName, r.Email,
               r.PhoneNumber, r.DonationTypeId, r.GiftName, r.IsInKind, r.Quantity, r.Amount, r.Description, r.DonatedOn
        FROM
        (
            SELECT x.RecordId AS InHandId, x.LineId, x.EventId, ISNULL(ev.EventName, '') AS EventName, x.IsOrgDonation, ISNULL(cat.CategoryName, '') AS CategoryName,
                   x.GroupId, ISNULL(g.GroupName, '') AS GroupName, x.DonorId,
                   CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
                   ISNULL(u.Email, '') AS Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber, x.DonationTypeId,
                   CASE x.DonationTypeId WHEN 1 THEN 'By Cash' WHEN 3 THEN 'By Check'
                        ELSE CASE WHEN x.IsInKind = 1 THEN ISNULL(it.ItemName, '') ELSE ISNULL(x.GiftType, '') END END AS GiftName,
                   x.IsInKind, x.Quantity, x.Amount, ISNULL(x.Description, '') AS Description, x.DonatedOn
            FROM Donor.fn_OrganizationDonation(@OrgId) AS x
            LEFT JOIN Donor.Event AS ev ON ev.EventId = x.EventId AND x.IsOrgDonation = 0
            LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = x.CategoryId AND x.IsOrgDonation = 1
            LEFT JOIN Donor.EventItem AS it ON it.ItemId = x.ItemId
            LEFT JOIN dbo.UserDetails AS u ON u.UserId = x.DonorId
            LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = x.GroupId AND x.GroupId > 0
            WHERE x.SourceId = 2 AND x.DonorTypeId = @DonorTypeId
              AND (@DonatedBy IS NULL OR (@DonorTypeId = 1 AND x.DonorId = @DonatedBy) OR (@DonorTypeId = 2 AND x.GroupId = @DonatedBy))
              AND (@EventId IS NULL OR (@EventId = 0 AND x.IsOrgDonation = 1) OR (@EventId > 0 AND x.IsOrgDonation = 0 AND x.EventId = @EventId))
              AND (@EventStatusId IS NULL OR CASE WHEN ev.StatusId = 2 AND ev.EndDate < @Today THEN 3 ELSE ev.StatusId END = @EventStatusId)
              AND (@DateFrom IS NULL OR x.DonatedOn >= @DateFrom)
              AND (@DateToNext IS NULL OR x.DonatedOn < @DateToNext)
        ) AS r
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN r.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN r.EventName END DESC,
                 CASE WHEN @SortBy = 'donor' AND @SortDescending = 0 THEN r.DonorName END ASC,
                 CASE WHEN @SortBy = 'donor' AND @SortDescending = 1 THEN r.DonorName END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN r.DonatedOn END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'donor', 'amount') AND NOT (@SortBy = 'date' AND @SortDescending = 0) THEN r.DonatedOn END DESC,
                 r.InHandId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(x.Amount), 0) AS TotalAmount
        FROM Donor.fn_OrganizationDonation(@OrgId) AS x
        LEFT JOIN Donor.Event AS ev ON ev.EventId = x.EventId AND x.IsOrgDonation = 0
        WHERE x.SourceId = 2 AND x.DonorTypeId = @DonorTypeId
          AND (@DonatedBy IS NULL OR (@DonorTypeId = 1 AND x.DonorId = @DonatedBy) OR (@DonorTypeId = 2 AND x.GroupId = @DonatedBy))
          AND (@EventId IS NULL OR (@EventId = 0 AND x.IsOrgDonation = 1) OR (@EventId > 0 AND x.IsOrgDonation = 0 AND x.EventId = @EventId))
          AND (@EventStatusId IS NULL OR CASE WHEN ev.StatusId = 2 AND ev.EndDate < @Today THEN 3 ELSE ev.StatusId END = @EventStatusId)
          AND (@DateFrom IS NULL OR x.DonatedOn >= @DateFrom)
          AND (@DateToNext IS NULL OR x.DonatedOn < @DateToNext)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- cheque list: every status
    BEGIN
        SELECT r.ChequeId, r.InHandId, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryName, r.GroupId, r.GroupName, r.DonorId, r.DonorName, r.Email,
               r.ChequeNumber, r.SubmittedOn, r.ChequeDate, r.Description, r.Amount, r.StatusId, r.Reason
        FROM
        (
            SELECT q.Ref_InHandChequeId AS ChequeId, h.InHandId, h.EventId, ISNULL(ev.EventName, '') AS EventName, CAST(ISNULL(h.IsOrgDonation, 0) AS bit) AS IsOrgDonation,
                   ISNULL(cat.CategoryName, '') AS CategoryName, ISNULL(h.DonatedByGroup, 0) AS GroupId, ISNULL(g.GroupName, '') AS GroupName,
                   ISNULL(h.DonatedDonorId, 0) AS DonorId,
                   CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
                   ISNULL(u.Email, '') AS Email, q.ChequeNumber, CAST(q.SubmittedOn AS datetime) AS SubmittedOn, CAST(q.ChequeDate AS datetime) AS ChequeDate,
                   ISNULL(h.Description, '') AS Description, ISNULL(q.ChequeAmount, 0) AS Amount, ISNULL(q.IsChequeStatus, 0) AS StatusId,
                   ISNULL(q.Reason, '') AS Reason
            FROM Donor.Ref_InHandChequeDetails AS q
            INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = q.Ref_InHandId
            LEFT JOIN Donor.Event AS ev ON ev.EventId = h.EventId AND ISNULL(h.IsOrgDonation, 0) = 0
            LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = h.OrgDonationCategoryId AND h.IsOrgDonation = 1
            LEFT JOIN dbo.UserDetails AS u ON u.UserId = h.DonatedDonorId
            LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = h.DonatedByGroup AND h.DonatedByGroup > 0
            WHERE h.OrganizationId = @OrgId AND h.DonationType = 3 AND h.DonorTypeId = @DonorTypeId
              AND (@DonatedBy IS NULL OR (@DonorTypeId = 1 AND h.DonatedDonorId = @DonatedBy) OR (@DonorTypeId = 2 AND h.DonatedByGroup = @DonatedBy))
              AND (@EventId IS NULL OR (@EventId = 0 AND h.IsOrgDonation = 1) OR (@EventId > 0 AND ISNULL(h.IsOrgDonation, 0) = 0 AND h.EventId = @EventId))
              AND (@EventStatusId IS NULL OR CASE WHEN ev.StatusId = 2 AND ev.EndDate < @Today THEN 3 ELSE ev.StatusId END = @EventStatusId)
              AND (@DateFrom IS NULL OR q.SubmittedOn >= @DateFrom)
              AND (@DateTo IS NULL OR q.SubmittedOn <= @DateTo)
        ) AS r
        ORDER BY CASE WHEN @SortBy = 'donor' AND @SortDescending = 0 THEN r.DonorName END ASC,
                 CASE WHEN @SortBy = 'donor' AND @SortDescending = 1 THEN r.DonorName END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 0 THEN r.StatusId END ASC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 1 THEN r.StatusId END DESC,
                 CASE WHEN @SortBy = 'submitted' AND @SortDescending = 0 THEN r.SubmittedOn END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('donor', 'amount', 'status') AND NOT (@SortBy = 'submitted' AND @SortDescending = 0) THEN r.SubmittedOn END DESC,
                 r.ChequeId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(q.ChequeAmount), 0) AS TotalAmount
        FROM Donor.Ref_InHandChequeDetails AS q
        INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = q.Ref_InHandId
        LEFT JOIN Donor.Event AS ev ON ev.EventId = h.EventId AND ISNULL(h.IsOrgDonation, 0) = 0
        WHERE h.OrganizationId = @OrgId AND h.DonationType = 3 AND h.DonorTypeId = @DonorTypeId
          AND (@DonatedBy IS NULL OR (@DonorTypeId = 1 AND h.DonatedDonorId = @DonatedBy) OR (@DonorTypeId = 2 AND h.DonatedByGroup = @DonatedBy))
          AND (@EventId IS NULL OR (@EventId = 0 AND h.IsOrgDonation = 1) OR (@EventId > 0 AND ISNULL(h.IsOrgDonation, 0) = 0 AND h.EventId = @EventId))
          AND (@EventStatusId IS NULL OR CASE WHEN ev.StatusId = 2 AND ev.EndDate < @Today THEN 3 ELSE ev.StatusId END = @EventStatusId)
          AND (@DateFrom IS NULL OR q.SubmittedOn >= @DateFrom)
          AND (@DateTo IS NULL OR q.SubmittedOn <= @DateTo)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (6, 7)   -- single donor, group donations
    BEGIN
        IF @ActionId = 6
        BEGIN
            SET @Found = CASE WHEN EXISTS (SELECT 1 FROM Donor.fn_OrganizationMember(@OrgId) AS m
                                           WHERE m.UserId = @DonorId AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId IN (2, 3)) THEN 1 ELSE 0 END;
            SET @GroupId = NULL;
        END
        ELSE
        BEGIN
            SET @Found = CASE WHEN EXISTS (SELECT 1 FROM Donor.GroupsDetails AS g
                                           WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                                             AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)) THEN 1 ELSE 0 END;
            SET @DonorId = NULL;
        END

        SELECT @Found AS Found;

        IF @ActionId = 6
            SELECT p.UserId, p.FirstName, p.LastName, p.Email, p.PhoneNumber, p.PhysicalAddress1, p.PhysicalAddress2, p.PhysicalCity,
                   p.PhysicalStateName, p.PhysicalZipCode, p.PhysicalCountryName, p.HasPhoto
            FROM Donor.fn_DonorProfile(@DonorId) AS p
            WHERE @Found = 1;

        SELECT x.SourceId, x.RecordId, x.LineId, x.DonorId,
               CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
               ISNULL(u.Email, '') AS Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber, x.EventId, ISNULL(ev.EventName, '') AS EventName, x.IsOrgDonation,
               CASE WHEN x.IsOrgDonation = 1 THEN ISNULL(@OrganizationName, '') ELSE '' END AS OrganizationName, ISNULL(cat.CategoryName, '') AS CategoryName,
               x.GroupId, ISNULL(g.GroupName, '') AS GroupName, x.DonatedOn, x.DonationTypeId,
               CASE x.DonationTypeId WHEN 1 THEN 'By Cash' WHEN 2 THEN 'By Gift' WHEN 3 THEN 'By Check' WHEN 4 THEN 'By CC' WHEN 5 THEN 'By eCheck' ELSE '' END AS DonationTypeName,
               x.IsInKind,
               CASE WHEN x.DonationTypeId <> 2 THEN '' WHEN x.IsInKind = 1 THEN ISNULL(it.ItemName, '') ELSE ISNULL(x.GiftType, '') END AS GiftName,
               x.Quantity, ISNULL(x.ChequeNumber, '') AS ChequeNumber, x.Amount
        FROM Donor.fn_OrganizationDonation(@OrgId) AS x
        LEFT JOIN Donor.Event AS ev ON ev.EventId = x.EventId AND x.IsOrgDonation = 0
        LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = x.CategoryId AND x.IsOrgDonation = 1
        LEFT JOIN Donor.EventItem AS it ON it.ItemId = x.ItemId
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = x.DonorId
        LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = x.GroupId AND x.GroupId > 0
        WHERE @Found = 1
          AND ((@ActionId = 6 AND x.DonorId = @DonorId) OR (@ActionId = 7 AND x.DonorTypeId = 2 AND x.GroupId = @GroupId))
        ORDER BY CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN x.DonatedOn END ASC,
                 CASE WHEN NOT (@SortBy = 'date' AND @SortDescending = 0) THEN x.DonatedOn END DESC,
                 x.SourceId, x.RecordId DESC, x.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(x.Amount), 0) AS TotalAmount
        FROM Donor.fn_OrganizationDonation(@OrgId) AS x
        WHERE @Found = 1
          AND ((@ActionId = 6 AND x.DonorId = @DonorId) OR (@ActionId = 7 AND x.DonorTypeId = 2 AND x.GroupId = @GroupId))
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
