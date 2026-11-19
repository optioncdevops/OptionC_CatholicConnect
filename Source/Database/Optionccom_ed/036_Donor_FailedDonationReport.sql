-- Failed Donations report of the Admin (Donor phase 6 slice C, PHASE.md 1.1 "Failed Donations, Admin (D-B.25)", owner answer Q2 2026-11-19 "do as
-- legacy"; item D-B.25). Legacy re-specified (read with OBJECT_DEFINITION and the page, analysis Doc/Migration/Donor/Inventory/H_phase6_reports_recheck.md
-- 1.6): Donor.FailedOnlineDonations and Donor.FetchAllFailedTransactions ActionId 2. The donor's own Failed Donations (Donor.usp_Giving_Manage 8,
-- 021, phase 3) is unchanged.
-- Not carried over (defects 1, 5, 7, 8, 12): the organisation from the query string (the token's @OrgId); donations of non-members left out
-- (every donation to the organisation's events or to the organisation is listed); the cheque dates filtered on ChequeDate while the page showed
-- SubmittedOn (SubmittedOn now, the date shown); the decimal(8,2) amount; dates as text; the status text by CASE (Donor.PaymentStatus, 019); no
-- paging (paged, sorted, searched and totalled in SQL).
-- Kept from the legacy (owner Q2): the online rows are every online donation of the organisation (an event of the organisation, or EventId 0 with
-- DonateToOrgId) with a completed transaction (IsTransactionCompleted 1) that is neither Funded (3) nor Pending (7), dated by TransactionOn, with
-- the Payment Type and Payment Status; the check rows are the organisation's rejected in-hand cheques (IsChequeStatus 2) with their reason; the
-- organisation donations marked (IsOrgDonation). Added: the Failed Reason of a rejected online donation (phase 3 column).
--
-- Objects:
--   Donor.usp_FailedDonationReport_Manage (Admin; @OrgId and @UserId of the token; read only, no transaction), @ActionId in ascending order with
--       no gaps; filters @DateFrom / @DateTo (inclusive days); search = donor first or last name prefix; sort date (default, newest first) /
--       donor / amount with RecordId as tie-breaker. Rows: RecordId (DonationId or Ref_InHandChequeId), DonorId, DonorName, Email, PhoneNumber,
--       EventId, EventName, IsOrgDonation, CategoryName, GroupId, GroupName, DonatedOn, PaymentType, PaymentStatusId, PaymentStatusName,
--       FailedReason, ChequeNumber, Amount; result set 2 TotalCount, TotalAmount (Grand Total).
--       1 = Online Donations (DefaultNumber.One): DonatedOn = TransactionOn, PaymentType = the payment method ("-" when empty), PaymentStatusId
--           and its Donor.PaymentStatus name, FailedReason ("" when none), ChequeNumber "".
--       2 = Check Donations (DefaultNumber.Two): DonatedOn = SubmittedOn, FailedReason = the reject reason, ChequeNumber, Amount = ChequeAmount,
--           PaymentType "", PaymentStatusId 0, PaymentStatusName "".
--       Paged (@PageNumber, @PageSize) as given; an export asks for page 1 with the export cap (10,000) and reads TotalCount.
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: IX_Donations_EventId_PaymentStatusId, IX_Donations_DonateToOrgId_PaymentStatusId,
-- IX_InKindOrCashInHand_OrganizationId_DonationType_ReceivedOn and the cheque index on Ref_InHandId (015), IX_Event_OrgId_IsDeleted_StartDate
-- (013), the primary keys; and, added here, IX_Donations_EventId_TransactionOn (EventId, TransactionOn) INCLUDE (PaymentStatusId,
-- IsTransactionCompleted, DonorId, DonorTypeId, DonatedBy, Amount, PaymentMethod, DonateToOrgId, OrgDonationCategoryId) on the reused legacy
-- table (rows unchanged): the first plan read showed two clustered scans of Donor.Donations for the failed online rows (the status range and
-- IsTransactionCompleted are not in the 015 indexes), the case PHASE.md 2.1 names. Created only when no index of the table has the same key
-- columns (checked in sys.indexes). At today's 664 rows (13 pages) the optimizer still prefers the scan; the index covers the event branch (7
-- reads when used) and is there for the volume to come.
-- Plan check (2026-11-19, SET STATISTICS IO ON, real data, organisation 1030): see the phase 6 LOG.md. The 100,000-row seed of rule 0.28 is
-- waived by the owner.
-- Depends on: 013 (Donor.Event), 015 (indexes), 019 (Donor.PaymentStatus, Donor.Donations.FailedReason). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Donor.Donations') AND name = N'IX_Donations_EventId_TransactionOn')
   AND NOT EXISTS (SELECT 1
                   FROM sys.indexes AS i
                   WHERE i.object_id = OBJECT_ID(N'Donor.Donations')
                     AND (SELECT STRING_AGG(c.name, ',') WITHIN GROUP (ORDER BY ic.key_ordinal)
                          FROM sys.index_columns AS ic
                          INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                          WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0) = N'EventId,TransactionOn')
    CREATE NONCLUSTERED INDEX IX_Donations_EventId_TransactionOn
        ON Donor.Donations (EventId, TransactionOn)
        INCLUDE (PaymentStatusId, IsTransactionCompleted, DonorId, DonorTypeId, DonatedBy, Amount, PaymentMethod, DonateToOrgId, OrgDonationCategoryId);
GO

CREATE OR ALTER PROCEDURE Donor.usp_FailedDonationReport_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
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

    DECLARE @DateToNext datetime = CASE WHEN @DateTo IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(@DateTo AS datetime)) END;

    IF @ActionId NOT IN (1, 2)
        THROW 50001, 'Unknown ActionId.', 1;

    CREATE TABLE #Failed (RecordId int NOT NULL PRIMARY KEY, DonorId int NOT NULL, GroupId int NOT NULL, EventId int NOT NULL, IsOrgDonation bit NOT NULL,
                          CategoryId int NOT NULL, DonatedOn datetime NULL, PaymentType varchar(50) NOT NULL, PaymentStatusId int NOT NULL,
                          FailedReason nvarchar(500) NOT NULL, ChequeNumber varchar(30) NOT NULL, Amount decimal(18, 2) NOT NULL);

    IF @ActionId = 1        -- Online Donations: completed, neither Funded nor Pending (legacy rule, owner Q2)
    BEGIN
        INSERT INTO #Failed
        SELECT d.DonationId, ISNULL(d.DonorId, 0), CASE WHEN d.DonorTypeId = 2 THEN ISNULL(d.DonatedBy, 0) ELSE 0 END, d.EventId, 0, 0, d.TransactionOn,
               ISNULL(NULLIF(d.PaymentMethod, ''), '-'), d.PaymentStatusId, ISNULL(d.FailedReason, ''), '', ISNULL(d.Amount, 0)
        FROM Donor.Event AS e
        INNER JOIN Donor.Donations AS d ON d.EventId = e.EventId
        WHERE e.OrgId = @OrgId AND d.PaymentStatusId NOT IN (3, 7) AND d.IsTransactionCompleted = 1
          AND (@DateFrom IS NULL OR d.TransactionOn >= @DateFrom)
          AND (@DateToNext IS NULL OR d.TransactionOn < @DateToNext);

        INSERT INTO #Failed
        SELECT d.DonationId, ISNULL(d.DonorId, 0), CASE WHEN d.DonorTypeId = 2 THEN ISNULL(d.DonatedBy, 0) ELSE 0 END, 0, 1, ISNULL(d.OrgDonationCategoryId, 0),
               d.TransactionOn, ISNULL(NULLIF(d.PaymentMethod, ''), '-'), d.PaymentStatusId, ISNULL(d.FailedReason, ''), '', ISNULL(d.Amount, 0)
        FROM Donor.Donations AS d
        WHERE d.DonateToOrgId = @OrgId AND d.EventId = 0 AND d.PaymentStatusId NOT IN (3, 7) AND d.IsTransactionCompleted = 1
          AND (@DateFrom IS NULL OR d.TransactionOn >= @DateFrom)
          AND (@DateToNext IS NULL OR d.TransactionOn < @DateToNext);
    END
    ELSE                    -- 2 Check Donations: rejected in-hand cheques
        INSERT INTO #Failed
        SELECT q.Ref_InHandChequeId, ISNULL(h.DonatedDonorId, 0), ISNULL(h.DonatedByGroup, 0), ISNULL(h.EventId, 0), CAST(ISNULL(h.IsOrgDonation, 0) AS bit),
               ISNULL(h.OrgDonationCategoryId, 0), CAST(q.SubmittedOn AS datetime), '', 0, ISNULL(q.Reason, ''), ISNULL(q.ChequeNumber, ''),
               ISNULL(q.ChequeAmount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InHandChequeDetails AS q ON q.Ref_InHandId = h.InHandId
        WHERE h.OrganizationId = @OrgId AND h.DonationType = 3 AND q.IsChequeStatus = 2
          AND (@DateFrom IS NULL OR q.SubmittedOn >= @DateFrom)
          AND (@DateTo IS NULL OR q.SubmittedOn <= @DateTo);

    SELECT f.RecordId, f.DonorId,
           CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
           ISNULL(u.Email, '') AS Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber, f.EventId, CAST(ISNULL(ev.EventName, '') AS nvarchar(200)) AS EventName,
           f.IsOrgDonation, ISNULL(cat.CategoryName, '') AS CategoryName, f.GroupId, ISNULL(g.GroupName, '') AS GroupName, f.DonatedOn, f.PaymentType,
           f.PaymentStatusId, CASE WHEN @ActionId = 2 THEN '' ELSE ISNULL(ps.StatusName, '-') END AS PaymentStatusName, f.FailedReason, f.ChequeNumber,
           f.Amount
    INTO #Shown
    FROM #Failed AS f
    LEFT JOIN dbo.UserDetails AS u ON u.UserId = f.DonorId
    LEFT JOIN Donor.Event AS ev ON ev.EventId = f.EventId AND f.IsOrgDonation = 0
    LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = f.CategoryId AND f.IsOrgDonation = 1
    LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = f.GroupId AND f.GroupId > 0
    LEFT JOIN Donor.PaymentStatus AS ps ON ps.PaymentStatusId = f.PaymentStatusId
    WHERE @Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%';

    SELECT s.RecordId, s.DonorId, s.DonorName, s.Email, s.PhoneNumber, s.EventId, s.EventName, s.IsOrgDonation, s.CategoryName, s.GroupId, s.GroupName,
           s.DonatedOn, s.PaymentType, s.PaymentStatusId, s.PaymentStatusName, s.FailedReason, s.ChequeNumber, s.Amount
    FROM #Shown AS s
    ORDER BY CASE WHEN @SortBy = 'donor' AND @SortDescending = 0 THEN s.DonorName END ASC,
             CASE WHEN @SortBy = 'donor' AND @SortDescending = 1 THEN s.DonorName END DESC,
             CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN s.Amount END ASC,
             CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN s.Amount END DESC,
             CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN s.DonatedOn END ASC,
             CASE WHEN ISNULL(@SortBy, '') NOT IN ('donor', 'amount') AND NOT (@SortBy = 'date' AND @SortDescending = 0) THEN s.DonatedOn END DESC,
             s.RecordId DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

    SELECT COUNT(1) AS TotalCount, ISNULL(SUM(s.Amount), 0) AS TotalAmount FROM #Shown AS s;
END
GO
