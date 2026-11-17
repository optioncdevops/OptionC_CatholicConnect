-- Pledges: the donor's own in-kind pledges and My Commitments, and the Admin's Pledges, Pledge Status and Confirm Donation (Donor phase 2 slice C,
-- PHASE.md 2.1, items D-A.24, D-A.28, D-A.32). Legacy re-specified (read with OBJECT_DEFINITION, analysis
-- Doc/Migration/Donor/Inventory/D_phase2_donations_recheck.md 1.3, 1.6, 1.7): Donor.SaveCommittments, Donor.GetDetailsforDonation (the in-kind
-- panel of Make Donation), Donor.GetPledges (ActionId 0 list, 2 item delete, 3 money delete) and the view Donor.DonorCommitments,
-- Donor.GetCommittments, Donor.GetPledgesStatus and Donor.GetCommittmentsForConfirmation (ActionId 1 load, 2 confirm).
-- Not carried over (PHASE.md 1.1, defects 1, 2, 9 to 13, 16, 21): the donor, organisation, receiver and pledge ids from the browser (the donor is
-- @UserId of the token, the Admin's organisation @OrgId of the token; a pledge of another donor or organisation answers not found); the GET that
-- deleted; the CSV lists parsed with System_PopString and the dates read in the server language (typed rows Donor.PledgeLineList and
-- Donor.ReceiptLineList, a date column); a quantity 0 kept as an open pledge (0 now removes the open pledge, defect 12); the hard delete of a
-- money pledge (IsDeleted = 1, defect 13); the dynamic SQL, the paid scheduled donations listed as pledges and the row-number blanking that hid the
-- Confirm link (defect 11: every open pledge is a row with its own link; a money pledge is unpaid, PaymentStatusId <> 3); the committed quantity
-- summed over every organisation, an item listed only with both a receipt and a pledge, and a negative "yet to receive" (defect 9); the partial
-- receipt that closed the pledge, the positional INSERT ... SELECT, the missing transaction and the receivers without the Ref-row Admins (defect
-- 10); the organisation name read from another database (defect 16: dbo.Organizations); deactivated items offered (defect 21).
-- Kept from the legacy: the tables Donor.Commitments (19 rows: 16 open, 3 received; the rows are left as they are), Donor.InKindOrCashInHand and
-- Donor.Ref_InKindOrGiftDetails; one open pledge per (donor, event, item), edited in place (quantity, date, donor type and group); a donor
-- pledges individually or for one of his joined groups; a confirmed receipt writes one header per line (FromInHand 0, DonationType 2 gift,
-- IsInkindEvent 1, IsOrgDonation 0, OrgDonationCategoryId 0, ReceivedOn now, the pledge's donor type, group, donor and event) and one gift line
-- (InkindItemId, InkindQuantity, EstimatedAmount, IsInkind 1), as the three legacy confirmed rows; a closed pledge gets IsItemReceived 1 and
-- ReceivedOn today; money pledges are Donor.Donations rows with DonationFequency 2 ("One Time (Schedule)") and FuzeId NULL; the raised quantity
-- of an item = every receipt of that item for its event (in-hand lines and confirmed pledges); My Commitments newest first.
--
-- Outcome codes (column Outcome, the Application enum DonationOutcome): 1 done, 2 not found (the event is not a fund-raising, not-deleted event of
-- one of the caller's organisations; the group is not one of the caller's joined groups; the pledge is not the caller's own open item pledge or
-- own money pledge; the Admin's pledge is not an open pledge of that event of the organisation), 5 invalid reference (a pledge line whose item is
-- not an offered item of the event (active, not deleted), an item twice, a quantity outside 0 to 9,999, a pledged line without a date or with a
-- date before today; a receipt line twice), 9 invalid receiver (a Received By who is not an Admin of the organisation), 10 paid (a money pledge
-- already paid, PaymentStatusId 3, cannot be deleted).
--
-- The caller's organisations (donor side) = Donor.fn_UserOrganization (012) rows that are accepted and not deleted (the home organisation and the
-- accepted memberships, as the Subscription page). The caller's joined groups = Donor.DonorGroupMembers rows of the caller with StatusId 2, not
-- exited, not deleted, of a group not deleted and not an OptionC group (as usp_Subscription_Manage 1; the legacy listed the joined groups of
-- every organisation). An Admin of the organisation = a member (Donor.fn_OrganizationMember, 009: the home row or a Ref row) with role 2 whose
-- membership and account are not deleted.
--
-- Objects:
--   IX_Commitments_EventId_IsItemReceived  Donor.Commitments (EventId, IsItemReceived) INCLUDE (ItemId, DonatedDonorId, DonorTypeId,
--       DonatedByGroup, CommittedQuantity, CommittedOn): the pledges of an event (Admin lists, status, confirmation, the pledge form).
--   IX_Commitments_DonatedDonorId_IsItemReceived  (DonatedDonorId, IsItemReceived) INCLUDE (EventId, ItemId, DonorTypeId, DonatedByGroup,
--       CommittedQuantity, CommittedOn): the open pledges of one donor (My Commitments, the save).
--   IX_Ref_InKindOrGiftDetails_InkindItemId  Donor.Ref_InKindOrGiftDetails (InkindItemId) INCLUDE (Ref_InHandId, InkindQuantity): the receipts of
--       an item (raised quantity, Pledge Status).
--   All indexes are created only when missing; the legacy tables keep their rows and columns.
--   Donor.PledgeLineList (ItemId int, Quantity int, CommittedOn date NULL)  table type of ActionId 1.
--   Donor.ReceiptLineList (CommitmentId int, Quantity int, EstimatedAmount decimal(18,2), ReceivedBy int)  table type of ActionId 9.
--       Both are created only when missing (a table type cannot be altered).
--   Donor.usp_Commitment_Manage (@UserId of the token; @OrgId of the token for the Admin actions), @ActionId in ascending order with no gaps:
--       1 = save pledges (DefaultNumber.One; Donor; @EventId, @DonorTypeId 1 individual or 2 group, @GroupId, @PledgeLines). One transaction.
--           Checks: the event (2), the group of a group pledge (2), the lines (5). Then per line of the caller's own open pledge of that item and
--           event: quantity 0 -> the open pledge is deleted (none: nothing); an open pledge -> quantity, date, donor type and group updated; none
--           -> a new open pledge (DonatedDonorId the caller, DonatedByGroup the group or 0, IsItemReceived 0, ReceivedOn NULL). Items not sent are
--           left as they are. Answer: Outcome, EventId, SavedCount, RemovedCount.
--       2 = event picker (DefaultNumber.Two; Donor): the fund-raising, not-deleted events of the caller's organisations: EventId, EventName,
--           OrganizationId, OrganizationName, StartDate, EndDate, StatusId (shown: an Active event past its end date is Completed, 013), newest
--           start first. Bounded by the caller's organisations, returned whole.
--       3 = delete own (DefaultNumber.Three; Donor; @CommitmentId or @DonationId): an item pledge must be the caller's and open -> deleted (legacy
--           DELETE); a money pledge must be the caller's (DonorId), DonationFequency 2, FuzeId NULL, not deleted -> 10 when paid, else IsDeleted = 1;
--           else 2. Answer: Outcome, CommitmentId, DonationId.
--       4 = pledge form (DefaultNumber.Four; Donor; @EventId): result set 1 Found (the event check of 1); result set 2 the event (EventId,
--           EventName, OrganizationId, OrganizationName, StartDate, EndDate, Location, StatusId shown); result set 3 the offered items (active, not
--           deleted; legacy listed deactivated ones, defect 21) by id: ItemId, ItemName, RequiredQuantity, Purpose, DateFrom, DateTo,
--           RaisedQuantity (every receipt of the item), DonatedQuantity (the caller's receipts), CommitmentId, CommittedQuantity, CommittedOn,
--           DonorTypeId, GroupId (the caller's open pledge, NULL when none); result set 4 the caller's joined groups (GroupId, GroupName,
--           IsFamilyGroup) by name.
--       5 = my list (DefaultNumber.Five; Donor): the caller's open item pledges (IsItemReceived 0) and money pledges (DonationFequency 2, FuzeId
--           NULL, not deleted, not paid); sort date (default: newest first) / event; columns KindId (1 item, 2 money), CommitmentId (0 for money),
--           DonationId (0 for an item), EventId, EventName, OrganizationName (the event's), DonorTypeId, GroupId, GroupName, ItemId, GiftName (the
--           item name, "Cash" for money, legacy), CommittedQuantity (NULL for money), CommittedOn (the pledge date or the money pledge's
--           TransactionOn), Amount (NULL for an item); result set 2 TotalCount.
--       6 = pledges list (DefaultNumber.Six; Admin): the open item pledges and the unpaid money pledges of the organisation's events (deleted
--           events included, legacy), filters @EventId (NULL = all) and @DonorTypeId (1 or 2, required, legacy); sort event (default, legacy) /
--           donor / date; columns KindId, CommitmentId, DonationId, EventId, EventName, DonorTypeId, DonorId, DonorName ("Last, First"), GroupId,
--           GroupName, ItemId, GiftName, CommittedQuantity, CommittedOn, Amount; result set 2 TotalCount.
--       7 = pledge status (DefaultNumber.Seven; Admin; @EventId optional): one row per item of the organisation's events with at least one pledge
--           or receipt: EventId, EventName, ItemId, ItemName, RequiredQuantity, CommittedQuantity (open and received pledges of the item),
--           ReceivedQuantity (every receipt of the item), YetToReceive (committed - received, never below 0, defect 9); by event and item name;
--           result set 2 TotalCount.
--       8 = confirmation load (DefaultNumber.Eight; Admin; @DonorId, @EventId, @DonorTypeId): result set 1 Found (the event is the organisation's
--           and the donor has open pledges of that type on it); result set 2 the donor (fn_DonorProfile, 010, no New York default; empty texts for
--           a legacy donor without an account) and GroupName (the group of the first open pledge, type 2); result set 3 the event (EventName,
--           OrganizationName "{name} ({id})", dates and times, Location, StatusId shown); result set 4 its image ids by sort order; result set 5
--           the open pledges (CommitmentId, ItemId, ItemName, RequiredQuantity, CommittedQuantity, CommittedOn, GroupId, GroupName) by item; result
--           set 6 the Admins of the organisation (UserId, Name) by name.
--       9 = confirm (DefaultNumber.Nine; Admin; @EventId, @Receipts). One transaction; the pledges read with UPDLOCK, HOLDLOCK. Checks: at least
--           one line, no pledge twice (5); every pledge an open pledge of @EventId, an event of the organisation (2); every receiver an Admin (9).
--           Then per line: a header Donor.InKindOrCashInHand and a gift line (see Kept); a quantity equal to or above the pledge closes it
--           (IsItemReceived 1, ReceivedOn today); a smaller quantity leaves the rest open: the open pledge keeps CommittedQuantity - quantity and a
--           received pledge row of the received quantity is added (same event, donor, type, group, item and pledge date), so the committed total
--           of the item does not change. Answer: Outcome, EventId, ReceiptCount, ClosedCount.
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: the ones above, IX_Event_OrgId_IsDeleted_StartDate, IX_EventItem_EventId_IsDeleted (013), IX_InKindOrCashInHand_* and the
-- child indexes (015), IX_Donations_DonorId_PaymentStatusId, IX_Donations_EventId_PaymentStatusId (015), IX_DonorGroupMembers_DonorId_StatusId,
-- IX_Ref_DonorDetails_DonorId, IX_Ref_DonorDetails_OrgId_DonorId (004, 008), the primary keys.
-- Plan check (2026-11-16, SET STATISTICS IO ON, real data: 19 pledges, 664 online donations, organisation 1030 with the most pledges; the
-- 100,000-row seed of rule 0.28 was not run, PHASE.md 3 open): see LOG.md for the numbers of 5, 6, 7 and 8.
-- Depends on: 009 (Donor.fn_OrganizationMember), 010 (Donor.fn_DonorProfile), 012 (Donor.fn_UserOrganization), 013, 015 (indexes). Safe to run
-- more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Commitments_EventId_IsItemReceived' AND object_id = OBJECT_ID(N'Donor.Commitments'))
    CREATE INDEX IX_Commitments_EventId_IsItemReceived ON Donor.Commitments (EventId, IsItemReceived)
        INCLUDE (ItemId, DonatedDonorId, DonorTypeId, DonatedByGroup, CommittedQuantity, CommittedOn);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Commitments_DonatedDonorId_IsItemReceived' AND object_id = OBJECT_ID(N'Donor.Commitments'))
    CREATE INDEX IX_Commitments_DonatedDonorId_IsItemReceived ON Donor.Commitments (DonatedDonorId, IsItemReceived)
        INCLUDE (EventId, ItemId, DonorTypeId, DonatedByGroup, CommittedQuantity, CommittedOn);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ref_InKindOrGiftDetails_InkindItemId' AND object_id = OBJECT_ID(N'Donor.Ref_InKindOrGiftDetails'))
    CREATE INDEX IX_Ref_InKindOrGiftDetails_InkindItemId ON Donor.Ref_InKindOrGiftDetails (InkindItemId) INCLUDE (Ref_InHandId, InkindQuantity);

IF TYPE_ID(N'Donor.PledgeLineList') IS NULL
    CREATE TYPE Donor.PledgeLineList AS TABLE
    (
        ItemId      int  NOT NULL,
        Quantity    int  NOT NULL,
        CommittedOn date NULL
    );

IF TYPE_ID(N'Donor.ReceiptLineList') IS NULL
    CREATE TYPE Donor.ReceiptLineList AS TABLE
    (
        CommitmentId    int            NOT NULL,
        Quantity        int            NOT NULL,
        EstimatedAmount decimal(18, 2) NOT NULL,
        ReceivedBy      int            NOT NULL
    );
GO

CREATE OR ALTER PROCEDURE Donor.usp_Commitment_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int                   = NULL,
    @EventId        int                   = NULL,
    @DonorTypeId    int                   = 1,
    @GroupId        int                   = NULL,
    @DonorId        int                   = NULL,
    @CommitmentId   int                   = NULL,
    @DonationId     int                   = NULL,
    @PledgeLines    Donor.PledgeLineList  READONLY,
    @Receipts       Donor.ReceiptLineList READONLY,
    @PageNumber     int                   = 1,
    @PageSize       int                   = 10,
    @SortBy         varchar(50)           = NULL,
    @SortDescending bit                   = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date), @Now datetime = GETDATE();
    DECLARE @Outcome int = 1, @Found bit = 0, @Saved int = 0, @Removed int = 0, @Closed int = 0, @Paid bit, @Receipt int = 0;

    IF @ActionId = 1        -- save the caller's pledges of one event
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM Donor.Event AS e
                           WHERE e.EventId = @EventId AND e.IsFundRaising = 1 AND e.IsDeleted = 0
                             AND e.OrgId IN (SELECT m.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.IsDeleted = 0 AND m.Isaccepted = 1))
                SET @Outcome = 2;
            ELSE IF @DonorTypeId = 1
                SET @GroupId = 0;
            ELSE IF @DonorTypeId = 2
            BEGIN
                IF NOT EXISTS (SELECT 1
                               FROM Donor.DonorGroupMembers AS gm
                               INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
                               WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
                                 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                                 AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL))
                    SET @Outcome = 2;
            END
            ELSE
                SET @Outcome = 2;

            IF @Outcome = 1
               AND (NOT EXISTS (SELECT 1 FROM @PledgeLines)
                    OR EXISTS (SELECT 1 FROM @PledgeLines AS l GROUP BY l.ItemId HAVING COUNT(*) > 1)
                    OR EXISTS (SELECT 1 FROM @PledgeLines AS l
                               WHERE l.Quantity < 0 OR l.Quantity > 9999
                                  OR (l.Quantity > 0 AND (l.CommittedOn IS NULL OR l.CommittedOn < @Today))
                                  OR NOT EXISTS (SELECT 1 FROM Donor.EventItem AS t
                                                 WHERE t.ItemId = l.ItemId AND t.EventId = @EventId AND t.IsActive = 1 AND t.IsDeleted = 0)))
                SET @Outcome = 5;

            IF @Outcome = 1
            BEGIN
                DELETE c
                FROM Donor.Commitments AS c
                INNER JOIN @PledgeLines AS l ON l.ItemId = c.ItemId
                WHERE c.EventId = @EventId AND c.DonatedDonorId = @UserId AND ISNULL(c.IsItemReceived, 0) = 0 AND l.Quantity = 0;

                SET @Removed = @@ROWCOUNT;

                UPDATE c
                SET c.CommittedQuantity = l.Quantity, c.CommittedOn = l.CommittedOn, c.DonorTypeId = @DonorTypeId, c.DonatedByGroup = @GroupId
                FROM Donor.Commitments AS c WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @PledgeLines AS l ON l.ItemId = c.ItemId
                WHERE c.EventId = @EventId AND c.DonatedDonorId = @UserId AND ISNULL(c.IsItemReceived, 0) = 0 AND l.Quantity > 0;

                SET @Saved = @@ROWCOUNT;

                INSERT INTO Donor.Commitments (EventId, DonorTypeId, DonatedByGroup, DonatedDonorId, ItemId, CommittedQuantity, IsItemReceived, CommittedOn, ReceivedOn)
                SELECT @EventId, @DonorTypeId, @GroupId, @UserId, l.ItemId, l.Quantity, 0, l.CommittedOn, NULL
                FROM @PledgeLines AS l
                WHERE l.Quantity > 0
                  AND NOT EXISTS (SELECT 1 FROM Donor.Commitments AS c WITH (UPDLOCK, HOLDLOCK)
                                  WHERE c.EventId = @EventId AND c.DonatedDonorId = @UserId AND c.ItemId = l.ItemId AND ISNULL(c.IsItemReceived, 0) = 0)
                ORDER BY l.ItemId;

                SET @Saved = @Saved + @@ROWCOUNT;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@EventId, 0) AS EventId, @Saved AS SavedCount, @Removed AS RemovedCount;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- event picker of the caller's organisations
        SELECT e.EventId, e.EventName, e.OrgId AS OrganizationId, ISNULL(o.OrganizationName, '') AS OrganizationName,
               CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate,
               CAST(CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS int) AS StatusId
        FROM Donor.Event AS e
        INNER JOIN Donor.fn_UserOrganization(@UserId) AS m ON m.OrganizationId = e.OrgId AND m.IsDeleted = 0 AND m.Isaccepted = 1
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        WHERE e.IsFundRaising = 1 AND e.IsDeleted = 0
        ORDER BY e.StartDate DESC, e.EventId DESC;
    ELSE IF @ActionId = 3   -- delete the caller's own pledge
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @CommitmentId IS NOT NULL
            BEGIN
                DELETE FROM Donor.Commitments
                WHERE CommitmentId = @CommitmentId AND DonatedDonorId = @UserId AND ISNULL(IsItemReceived, 0) = 0;

                SET @Outcome = CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 2 END;
            END
            ELSE
            BEGIN
                SELECT @Paid = CASE WHEN d.PaymentStatusId = 3 THEN 1 ELSE 0 END
                FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
                WHERE d.DonationId = @DonationId AND d.DonorId = @UserId AND d.DonationFequency = 2 AND d.FuzeId IS NULL AND ISNULL(d.IsDeleted, 0) = 0;

                IF @Paid IS NULL
                    SET @Outcome = 2;
                ELSE IF @Paid = 1
                    SET @Outcome = 10;
                ELSE
                    UPDATE Donor.Donations SET IsDeleted = 1 WHERE DonationId = @DonationId;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@CommitmentId, 0) AS CommitmentId, ISNULL(@DonationId, 0) AS DonationId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- pledge form of one event
    BEGIN
        SET @Found = CASE WHEN EXISTS (SELECT 1 FROM Donor.Event AS e
                                       WHERE e.EventId = @EventId AND e.IsFundRaising = 1 AND e.IsDeleted = 0
                                         AND e.OrgId IN (SELECT m.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.IsDeleted = 0 AND m.Isaccepted = 1))
                          THEN 1 ELSE 0 END;

        SELECT @Found AS Found;

        SELECT e.EventId, e.EventName, e.OrgId AS OrganizationId, ISNULL(o.OrganizationName, '') AS OrganizationName,
               CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate, e.Location,
               CAST(CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS int) AS StatusId
        FROM Donor.Event AS e
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        WHERE @Found = 1 AND e.EventId = @EventId;

        SELECT t.ItemId, t.ItemName, t.RequiredQuantity, t.Purpose, CAST(t.DateFrom AS datetime) AS DateFrom, CAST(t.DateTo AS datetime) AS DateTo,
               ISNULL(rq.Quantity, 0) AS RaisedQuantity, ISNULL(rq.MyQuantity, 0) AS DonatedQuantity,
               c.CommitmentId, c.CommittedQuantity, CAST(c.CommittedOn AS datetime) AS CommittedOn, c.DonorTypeId, c.DonatedByGroup AS GroupId
        FROM Donor.EventItem AS t
        OUTER APPLY (SELECT SUM(ISNULL(g.InkindQuantity, 0)) AS Quantity,
                            SUM(CASE WHEN h.DonatedDonorId = @UserId THEN ISNULL(g.InkindQuantity, 0) ELSE 0 END) AS MyQuantity
                     FROM Donor.Ref_InKindOrGiftDetails AS g
                     INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = g.Ref_InHandId
                     WHERE g.InkindItemId = t.ItemId AND h.EventId = t.EventId AND h.DonationType = 2 AND h.IsInkindEvent = 1) AS rq
        OUTER APPLY (SELECT TOP (1) x.CommitmentId, x.CommittedQuantity, x.CommittedOn, x.DonorTypeId, x.DonatedByGroup
                     FROM Donor.Commitments AS x
                     WHERE x.EventId = t.EventId AND x.ItemId = t.ItemId AND x.DonatedDonorId = @UserId AND ISNULL(x.IsItemReceived, 0) = 0
                     ORDER BY x.CommitmentId) AS c
        WHERE @Found = 1 AND t.EventId = @EventId AND t.IsActive = 1 AND t.IsDeleted = 0
        ORDER BY t.ItemId;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE @Found = 1 AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
        ORDER BY g.GroupName, g.GroupId;
    END
    ELSE IF @ActionId = 5   -- my list: open item pledges and unpaid money pledges of the caller
    BEGIN
        SELECT r.KindId, r.CommitmentId, r.DonationId, r.EventId, ISNULL(e.EventName, '') AS EventName, ISNULL(o.OrganizationName, '') AS OrganizationName,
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
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN ISNULL(e.EventName, '') END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN ISNULL(e.EventName, '') END DESC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN r.CommittedOn END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'event' AND NOT (@SortBy = 'date' AND @SortDescending = 0) THEN r.CommittedOn END DESC,
                 r.KindId, r.CommitmentId DESC, r.DonationId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT (SELECT COUNT(1) FROM Donor.Commitments AS c WHERE c.DonatedDonorId = @UserId AND ISNULL(c.IsItemReceived, 0) = 0)
             + (SELECT COUNT(1) FROM Donor.Donations AS d
                WHERE d.DonorId = @UserId AND d.DonationFequency = 2 AND d.FuzeId IS NULL AND ISNULL(d.IsDeleted, 0) = 0 AND d.PaymentStatusId <> 3) AS TotalCount
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- pledges list of the organisation
    BEGIN
        SELECT r.KindId, r.CommitmentId, r.DonationId, r.EventId, r.EventName, r.DonorTypeId, r.DonorId,
               CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
               r.GroupId, ISNULL(g.GroupName, '') AS GroupName, r.ItemId,
               CASE WHEN r.KindId = 2 THEN 'Cash' ELSE ISNULL(t.ItemName, '') END AS GiftName, r.CommittedQuantity, r.CommittedOn, r.Amount
        FROM
        (
            SELECT 1 AS KindId, c.CommitmentId, 0 AS DonationId, c.EventId, e.EventName, ISNULL(c.DonorTypeId, 1) AS DonorTypeId, ISNULL(c.DonatedDonorId, 0) AS DonorId,
                   CASE WHEN c.DonorTypeId = 2 THEN ISNULL(c.DonatedByGroup, 0) ELSE 0 END AS GroupId, c.ItemId, c.CommittedQuantity,
                   CAST(c.CommittedOn AS datetime) AS CommittedOn, CAST(NULL AS decimal(18, 2)) AS Amount
            FROM Donor.Commitments AS c
            INNER JOIN Donor.Event AS e ON e.EventId = c.EventId
            WHERE e.OrgId = @OrgId AND ISNULL(c.IsItemReceived, 0) = 0 AND ISNULL(c.DonorTypeId, 1) = @DonorTypeId
              AND (@EventId IS NULL OR c.EventId = @EventId)
            UNION ALL
            SELECT 2, 0, d.DonationId, d.EventId, e.EventName, d.DonorTypeId, d.DonorId, CASE WHEN d.DonorTypeId = 2 THEN d.DonatedBy ELSE 0 END, NULL, NULL,
                   d.TransactionOn, ISNULL(d.Amount, 0)
            FROM Donor.Donations AS d
            INNER JOIN Donor.Event AS e ON e.EventId = d.EventId
            WHERE e.OrgId = @OrgId AND d.EventId > 0 AND d.DonationFequency = 2 AND d.FuzeId IS NULL AND ISNULL(d.IsDeleted, 0) = 0 AND d.PaymentStatusId <> 3
              AND d.DonorTypeId = @DonorTypeId AND (@EventId IS NULL OR d.EventId = @EventId)
        ) AS r
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId
        LEFT JOIN Donor.EventItem AS t ON t.ItemId = r.ItemId
        LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = r.GroupId AND r.GroupId > 0
        ORDER BY CASE WHEN @SortBy = 'donor' AND @SortDescending = 0 THEN CONCAT(u.LastName, ', ', u.FirstName) END ASC,
                 CASE WHEN @SortBy = 'donor' AND @SortDescending = 1 THEN CONCAT(u.LastName, ', ', u.FirstName) END DESC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN r.CommittedOn END ASC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 1 THEN r.CommittedOn END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('donor', 'date') AND @SortDescending = 0 THEN r.EventName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('donor', 'date') AND @SortDescending = 1 THEN r.EventName END DESC,
                 r.EventId, r.DonorId, r.KindId, r.CommitmentId, r.DonationId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT (SELECT COUNT(1) FROM Donor.Commitments AS c INNER JOIN Donor.Event AS e ON e.EventId = c.EventId
                WHERE e.OrgId = @OrgId AND ISNULL(c.IsItemReceived, 0) = 0 AND ISNULL(c.DonorTypeId, 1) = @DonorTypeId AND (@EventId IS NULL OR c.EventId = @EventId))
             + (SELECT COUNT(1) FROM Donor.Donations AS d INNER JOIN Donor.Event AS e ON e.EventId = d.EventId
                WHERE e.OrgId = @OrgId AND d.EventId > 0 AND d.DonationFequency = 2 AND d.FuzeId IS NULL AND ISNULL(d.IsDeleted, 0) = 0 AND d.PaymentStatusId <> 3
                  AND d.DonorTypeId = @DonorTypeId AND (@EventId IS NULL OR d.EventId = @EventId)) AS TotalCount
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- pledge status per item
    BEGIN
        DECLARE @Status TABLE (EventId int NOT NULL, EventName nvarchar(50) NOT NULL, ItemId int NOT NULL PRIMARY KEY, ItemName nvarchar(50) NOT NULL,
                               RequiredQuantity int NOT NULL, CommittedQuantity int NOT NULL, ReceivedQuantity int NOT NULL);

        INSERT INTO @Status (EventId, EventName, ItemId, ItemName, RequiredQuantity, CommittedQuantity, ReceivedQuantity)
        SELECT x.EventId, x.EventName, x.ItemId, x.ItemName, x.RequiredQuantity, x.CommittedQuantity, x.ReceivedQuantity
        FROM
        (
            SELECT e.EventId, e.EventName, t.ItemId, t.ItemName, t.RequiredQuantity,
                   ISNULL((SELECT SUM(ISNULL(c.CommittedQuantity, 0)) FROM Donor.Commitments AS c WHERE c.EventId = t.EventId AND c.ItemId = t.ItemId), 0) AS CommittedQuantity,
                   ISNULL((SELECT SUM(ISNULL(g.InkindQuantity, 0))
                           FROM Donor.Ref_InKindOrGiftDetails AS g
                           INNER JOIN Donor.InKindOrCashInHand AS h ON h.InHandId = g.Ref_InHandId
                           WHERE g.InkindItemId = t.ItemId AND h.EventId = t.EventId AND h.DonationType = 2 AND h.IsInkindEvent = 1), 0) AS ReceivedQuantity
            FROM Donor.EventItem AS t
            INNER JOIN Donor.Event AS e ON e.EventId = t.EventId
            WHERE e.OrgId = @OrgId AND (@EventId IS NULL OR e.EventId = @EventId)
        ) AS x
        WHERE x.CommittedQuantity > 0 OR x.ReceivedQuantity > 0
        OPTION (RECOMPILE);

        SELECT s.EventId, s.EventName, s.ItemId, s.ItemName, s.RequiredQuantity, s.CommittedQuantity, s.ReceivedQuantity,
               CASE WHEN s.CommittedQuantity > s.ReceivedQuantity THEN s.CommittedQuantity - s.ReceivedQuantity ELSE 0 END AS YetToReceive
        FROM @Status AS s
        ORDER BY s.EventName, s.EventId, s.ItemName, s.ItemId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Status;
    END
    ELSE IF @ActionId = 8   -- confirmation load
    BEGIN
        SET @Found = CASE WHEN EXISTS (SELECT 1 FROM Donor.Commitments AS c
                                       INNER JOIN Donor.Event AS e ON e.EventId = c.EventId
                                       WHERE c.EventId = @EventId AND e.OrgId = @OrgId AND c.DonatedDonorId = @DonorId
                                         AND ISNULL(c.IsItemReceived, 0) = 0 AND ISNULL(c.DonorTypeId, 1) = @DonorTypeId)
                          THEN 1 ELSE 0 END;

        SELECT @Found AS Found;

        SELECT @DonorId AS UserId, ISNULL(p.FirstName, '') AS FirstName, ISNULL(p.LastName, '') AS LastName, ISNULL(p.Email, '') AS Email,
               ISNULL(p.PhoneNumber, '') AS PhoneNumber, ISNULL(p.PhysicalAddress1, '') AS PhysicalAddress1, ISNULL(p.PhysicalAddress2, '') AS PhysicalAddress2,
               ISNULL(p.PhysicalCity, '') AS PhysicalCity, ISNULL(p.PhysicalStateName, '') AS PhysicalStateName, ISNULL(p.PhysicalZipCode, '') AS PhysicalZipCode,
               ISNULL(p.PhysicalCountryName, '') AS PhysicalCountryName, CAST(ISNULL(p.HasPhoto, 0) AS bit) AS HasPhoto,
               CASE WHEN @DonorTypeId = 2 THEN ISNULL((SELECT TOP (1) g.GroupName
                                                       FROM Donor.Commitments AS c
                                                       INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = c.DonatedByGroup
                                                       WHERE c.EventId = @EventId AND c.DonatedDonorId = @DonorId AND ISNULL(c.IsItemReceived, 0) = 0 AND c.DonorTypeId = 2
                                                       ORDER BY c.CommitmentId), '') ELSE '' END AS GroupName
        FROM (SELECT 1 AS One) AS x
        OUTER APPLY Donor.fn_DonorProfile(@DonorId) AS p
        WHERE @Found = 1;

        SELECT e.EventId, e.EventName, CONCAT(ISNULL(o.OrganizationName, ''), ' (', e.OrgId, ')') AS OrganizationName,
               CAST(e.StartDate AS datetime) AS StartDate, CONVERT(char(8), e.StartTime, 108) AS StartTime,
               CAST(e.EndDate AS datetime) AS EndDate, CONVERT(char(8), e.EndTime, 108) AS EndTime, e.Location,
               CAST(CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS int) AS StatusId
        FROM Donor.Event AS e
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        WHERE @Found = 1 AND e.EventId = @EventId;

        SELECT m.EventImageId
        FROM Donor.EventImage AS m
        WHERE @Found = 1 AND m.EventId = @EventId
        ORDER BY m.SortOrder, m.EventImageId;

        SELECT c.CommitmentId, ISNULL(c.ItemId, 0) AS ItemId, ISNULL(t.ItemName, '') AS ItemName, ISNULL(t.RequiredQuantity, 0) AS RequiredQuantity,
               ISNULL(c.CommittedQuantity, 0) AS CommittedQuantity, CAST(c.CommittedOn AS datetime) AS CommittedOn,
               CASE WHEN c.DonorTypeId = 2 THEN ISNULL(c.DonatedByGroup, 0) ELSE 0 END AS GroupId, ISNULL(g.GroupName, '') AS GroupName
        FROM Donor.Commitments AS c
        LEFT JOIN Donor.EventItem AS t ON t.ItemId = c.ItemId
        LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = c.DonatedByGroup AND c.DonorTypeId = 2
        WHERE @Found = 1 AND c.EventId = @EventId AND c.DonatedDonorId = @DonorId AND ISNULL(c.IsItemReceived, 0) = 0 AND ISNULL(c.DonorTypeId, 1) = @DonorTypeId
        ORDER BY c.ItemId, c.CommitmentId;

        SELECT u.UserId, CASE WHEN ISNULL(u.LastName, '') = '' THEN u.FirstName ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS Name
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE @Found = 1 AND m.RoleId = 2 AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0
        ORDER BY u.LastName, u.FirstName, u.UserId;
    END
    ELSE IF @ActionId = 9   -- confirm received quantities
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Lines TABLE (CommitmentId int NOT NULL PRIMARY KEY, Quantity int NOT NULL, EstimatedAmount decimal(18, 2) NOT NULL, ReceivedBy int NOT NULL,
                                  DonorTypeId int NOT NULL, GroupId int NOT NULL, DonorId int NULL, ItemId int NULL, CommittedQuantity int NOT NULL,
                                  CommittedOn date NULL);
            DECLARE @Map TABLE (CommitmentId int NOT NULL PRIMARY KEY, InHandId int NOT NULL);

            IF NOT EXISTS (SELECT 1 FROM @Receipts) OR EXISTS (SELECT 1 FROM @Receipts AS r GROUP BY r.CommitmentId HAVING COUNT(*) > 1)
                SET @Outcome = 5;
            ELSE
            BEGIN
                INSERT INTO @Lines (CommitmentId, Quantity, EstimatedAmount, ReceivedBy, DonorTypeId, GroupId, DonorId, ItemId, CommittedQuantity, CommittedOn)
                SELECT r.CommitmentId, r.Quantity, r.EstimatedAmount, r.ReceivedBy, ISNULL(c.DonorTypeId, 1),
                       CASE WHEN c.DonorTypeId = 2 THEN ISNULL(c.DonatedByGroup, 0) ELSE 0 END, c.DonatedDonorId, c.ItemId, ISNULL(c.CommittedQuantity, 0), c.CommittedOn
                FROM @Receipts AS r
                INNER JOIN Donor.Commitments AS c WITH (UPDLOCK, HOLDLOCK) ON c.CommitmentId = r.CommitmentId
                INNER JOIN Donor.Event AS e ON e.EventId = c.EventId
                WHERE c.EventId = @EventId AND e.OrgId = @OrgId AND ISNULL(c.IsItemReceived, 0) = 0;

                IF @@ROWCOUNT <> (SELECT COUNT(1) FROM @Receipts)
                    SET @Outcome = 2;
                ELSE IF EXISTS (SELECT 1 FROM @Lines AS l
                                WHERE NOT EXISTS (SELECT 1 FROM Donor.fn_OrganizationMember(@OrgId) AS m
                                                  WHERE m.UserId = l.ReceivedBy AND m.RoleId = 2 AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0))
                    SET @Outcome = 9;
                ELSE IF EXISTS (SELECT 1 FROM @Lines AS l WHERE l.Quantity < 1 OR l.Quantity > 9999 OR l.EstimatedAmount < 0)
                    SET @Outcome = 5;
            END

            IF @Outcome = 1
            BEGIN
                MERGE INTO Donor.InKindOrCashInHand AS h
                USING @Lines AS l
                ON 1 = 0
                WHEN NOT MATCHED THEN
                    INSERT (FromInHand, DonorTypeId, DonatedByGroup, DonatedDonorId, EventId, DonationType, OrganizationId, ReceivedBy, ReceivedOn, Description,
                            IsInkindEvent, IsOrgDonation, OrgDonationCategoryId)
                    VALUES (0, l.DonorTypeId, l.GroupId, l.DonorId, @EventId, 2, @OrgId, l.ReceivedBy, @Now, NULL, 1, 0, 0)
                OUTPUT l.CommitmentId, inserted.InHandId INTO @Map (CommitmentId, InHandId);

                INSERT INTO Donor.Ref_InKindOrGiftDetails (Ref_InHandId, GiftType, GiftQuantity, InkindItemId, InkindQuantity, IsInkind, EstimatedAmount)
                SELECT m.InHandId, NULL, NULL, l.ItemId, l.Quantity, 1, l.EstimatedAmount
                FROM @Lines AS l
                INNER JOIN @Map AS m ON m.CommitmentId = l.CommitmentId
                ORDER BY l.CommitmentId;

                SET @Receipt = @@ROWCOUNT;

                INSERT INTO Donor.Commitments (EventId, DonorTypeId, DonatedByGroup, DonatedDonorId, ItemId, CommittedQuantity, IsItemReceived, CommittedOn, ReceivedOn)
                SELECT @EventId, l.DonorTypeId, l.GroupId, l.DonorId, l.ItemId, l.Quantity, 1, l.CommittedOn, @Today
                FROM @Lines AS l
                WHERE l.Quantity < l.CommittedQuantity
                ORDER BY l.CommitmentId;

                UPDATE c
                SET c.CommittedQuantity = CASE WHEN l.Quantity < l.CommittedQuantity THEN l.CommittedQuantity - l.Quantity ELSE c.CommittedQuantity END,
                    c.IsItemReceived = CASE WHEN l.Quantity < l.CommittedQuantity THEN 0 ELSE 1 END,
                    c.ReceivedOn = CASE WHEN l.Quantity < l.CommittedQuantity THEN NULL ELSE @Today END
                FROM Donor.Commitments AS c
                INNER JOIN @Lines AS l ON l.CommitmentId = c.CommitmentId;

                SET @Closed = (SELECT COUNT(1) FROM @Lines AS l WHERE l.Quantity >= l.CommittedQuantity);
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@EventId, 0) AS EventId, @Receipt AS ReceiptCount, @Closed AS ClosedCount;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
