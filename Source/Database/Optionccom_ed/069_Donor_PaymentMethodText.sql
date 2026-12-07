-- The legacy payment type text of a donation paid through a saved method (Donor phase 9 rework, 2026-11-30). The legacy wrote
-- Donor.Donations.PaymentMethod ('Credit Card' / 'eCheck'; older rows '4' / '5'), and everything that shows or groups online donations reads it
-- through Donor.fn_OrganizationDonation (DonationTypeId 4 card / 5 eCheck: the Admin Donation History "Transaction Type", the donation and donor
-- reports). From 065 a payment applied with a saved method set only PaymentMethodId, so those donations showed "-" and counted as "another
-- online method". Found in the browser check of 2026-11-30 (donations 1870 card, 1871 eCheck).
-- Objects:
--   Donor.usp_Payment_Manage re-created (text of 065), ActionIds unchanged (1 apply, 2 webhook, 3 claim, 4 find by reference): ActionId 1 with a
--       @PaymentMethodId also sets PaymentMethod from Donor.PaymentMethod.MethodType (1 -> 'Credit Card', 2 -> 'eCheck'), as the legacy did.
--   Backfill (re-runnable): every donation with a PaymentMethodId and no PaymentMethod text gets it the same way.
-- Indexes relied on: as 065 (the primary keys, UX_Donations_ProviderReference, UX_PaymentCallback_ProviderReference_PaymentStatusId,
-- IX_Donations_AutoCharge); the backfill reads Donor.PaymentMethod by its primary key. Plan check: unchanged from 065 (one row by key).
-- Depends on: 065. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Payment_Manage
    @ActionId          int,
    @DonationId        int           = NULL,
    @PaymentStatusId   int           = NULL,
    @ProviderReference varchar(100)  = NULL,
    @ProviderFuzeId    bigint        = NULL,
    @PaymentMethodId   int           = NULL,
    @FailedReason      nvarchar(250) = NULL,
    @Today             date          = NULL,
    @EarliestDate      date          = NULL,
    @BatchSize         int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @Current int, @Applied bit = 0, @Logged bit, @CallbackId int;
    DECLARE @Reference varchar(100) = NULLIF(LTRIM(RTRIM(@ProviderReference)), '');

    IF @ActionId NOT IN (1, 2, 3, 4)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 3    -- claim the due automatic instalments (the daily job)
    BEGIN
        DECLARE @Claimed TABLE (DonationId int NOT NULL PRIMARY KEY);
        DECLARE @Tomorrow datetime = DATEADD(DAY, 1, CAST(@Today AS datetime));

        WITH due AS
        (
            SELECT TOP (@BatchSize) d.DonationId, d.AutoChargeOn, d.IsAutowithdrawalComplete
            FROM Donor.Donations AS d WITH (UPDLOCK, READPAST, ROWLOCK)
            WHERE d.PaymentStatusId = 7 AND d.IsAutoPayment = 1
              AND d.TransactionOn >= CAST(@EarliestDate AS datetime) AND d.TransactionOn < @Tomorrow
              AND (d.AutoChargeOn IS NULL OR d.AutoChargeOn < CAST(@Today AS datetime2(0)))
              AND ISNULL(d.IsRecurringstopped, 0) = 0 AND ISNULL(d.IsDeleted, 0) = 0
              AND d.ProviderReference IS NULL AND d.FuzeId IS NULL AND d.ACHTransactionRefId IS NULL AND d.MMRecurringTransactionId IS NULL
              AND EXISTS (SELECT 1 FROM Donor.PaymentMethod AS m WHERE m.DonorId = d.DonorId AND m.OrganizationId = d.DonateToOrgId AND m.IsPrimary = 1 AND m.IsDeleted = 0)
              AND EXISTS (SELECT 1 FROM dbo.MattMoneyDetails AS mm WHERE mm.OrganizationId = d.DonateToOrgId AND mm.MMOrganizationId > 0)
            ORDER BY d.TransactionOn, d.DonationId
        )
        UPDATE due
        SET AutoChargeOn = SYSDATETIME(), IsAutowithdrawalComplete = 1
        OUTPUT inserted.DonationId INTO @Claimed (DonationId);

        SELECT d.DonationId, d.Amount, d.DonateToOrgId AS OrganizationId, d.DonorId
        FROM @Claimed AS c
        INNER JOIN Donor.Donations AS d ON d.DonationId = c.DonationId
        ORDER BY d.TransactionOn, d.DonationId;

        RETURN;
    END

    IF @ActionId = 4    -- find a payment by MattMoney reference (webhook routing)
    BEGIN
        SELECT TOP (1) x.DonationId, x.OrganizationId, x.Kind
        FROM
        (
            SELECT d.DonationId, d.DonateToOrgId AS OrganizationId, CAST(0 AS tinyint) AS Kind, 0 AS SortOrder
            FROM Donor.Donations AS d
            WHERE d.ProviderReference = @Reference AND ISNULL(d.IsDeleted, 0) = 0
            UNION ALL
            SELECT d.DonationId, d.DonateToOrgId, r.Kind, 1
            FROM Donor.PaymentRefund AS r
            INNER JOIN Donor.Donations AS d ON d.DonationId = r.DonationId
            WHERE r.ProviderReference = @Reference
        ) AS x
        ORDER BY x.SortOrder;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 2    -- a webhook update: the log first, then the donation of the reference (a sale, else a void / refund)
        BEGIN
            SELECT @CallbackId = c.CallbackId, @Logged = c.IsApplied
            FROM Donor.PaymentCallback AS c WITH (UPDLOCK, HOLDLOCK)
            WHERE c.ProviderReference = @Reference AND c.PaymentStatusId = @PaymentStatusId;

            SELECT @DonationId = d.DonationId
            FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
            WHERE d.ProviderReference = @Reference AND ISNULL(d.IsDeleted, 0) = 0;

            IF @DonationId IS NULL
                SELECT @DonationId = r.DonationId FROM Donor.PaymentRefund AS r WHERE r.ProviderReference = @Reference;

            IF @Logged = 1
                SET @Outcome = 4;
        END

        IF @Outcome = 1
        BEGIN
            SELECT @Current = d.PaymentStatusId
            FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
            WHERE d.DonationId = @DonationId AND ISNULL(d.IsDeleted, 0) = 0;

            IF @Current IS NULL
                SET @Outcome = 2;
            ELSE IF @ActionId = 2 AND @Current = @PaymentStatusId
                SET @Outcome = 4;
            ELSE IF NOT ((@Current = 7 AND @PaymentStatusId IN (0, 1, 2, 3))
                         OR (@Current = 0 AND @PaymentStatusId IN (1, 2, 3, 4))
                         OR (@Current = 1 AND @PaymentStatusId IN (2, 3, 4))
                         OR (@Current = 3 AND @PaymentStatusId IN (2, 4, 5, 6)))
                SET @Outcome = 3;
            ELSE
            BEGIN
                UPDATE Donor.Donations
                SET PaymentStatusId = @PaymentStatusId,
                    ProviderReference = CASE WHEN @ActionId = 1 THEN ISNULL(@Reference, ProviderReference) ELSE ProviderReference END,
                    ProviderFuzeId = CASE WHEN @ActionId = 1 THEN ISNULL(@ProviderFuzeId, ProviderFuzeId) ELSE ProviderFuzeId END,
                    PaymentMethodId = CASE WHEN @ActionId = 1 THEN ISNULL(@PaymentMethodId, PaymentMethodId) ELSE PaymentMethodId END,
                    PaymentMethod = CASE WHEN @ActionId = 1 AND @PaymentMethodId IS NOT NULL
                                         THEN ISNULL((SELECT CASE m.MethodType WHEN 1 THEN 'Credit Card' WHEN 2 THEN 'eCheck' END
                                                      FROM Donor.PaymentMethod AS m WHERE m.PaymentMethodId = @PaymentMethodId), PaymentMethod)
                                         ELSE PaymentMethod END,
                    FailedReason = CASE WHEN @PaymentStatusId = 2 THEN @FailedReason ELSE FailedReason END,
                    FailedOn = CASE WHEN @PaymentStatusId = 2 THEN SYSDATETIME() ELSE FailedOn END,
                    IsTransactionCompleted = CASE WHEN @PaymentStatusId IN (2, 3) THEN 1 ELSE IsTransactionCompleted END,
                    TransactionCompletedOn = CASE WHEN @PaymentStatusId IN (2, 3) AND ISNULL(IsTransactionCompleted, 0) = 0 THEN GETDATE() ELSE TransactionCompletedOn END
                WHERE DonationId = @DonationId;

                SET @Applied = 1;
            END
        END

        IF @ActionId = 2
        BEGIN
            IF @CallbackId IS NULL
                INSERT INTO Donor.PaymentCallback (ProviderReference, PaymentStatusId, FailedReason, DonationId, IsApplied, Outcome)
                VALUES (@Reference, @PaymentStatusId, @FailedReason, @DonationId, @Applied, @Outcome);
            ELSE
                UPDATE Donor.PaymentCallback
                SET LastReceivedOn = SYSDATETIME(), ReceivedCount = ReceivedCount + 1, DonationId = ISNULL(@DonationId, DonationId),
                    IsApplied = CASE WHEN @Applied = 1 THEN 1 ELSE IsApplied END, Outcome = @Outcome
                WHERE CallbackId = @CallbackId;
        END

        COMMIT TRANSACTION;

        SELECT @Outcome AS Outcome, ISNULL(@DonationId, 0) AS DonationId, ISNULL(d.PaymentStatusId, -1) AS PaymentStatusId, d.ProviderReference
        FROM (SELECT 1 AS One) AS x
        LEFT JOIN Donor.Donations AS d ON d.DonationId = @DonationId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END
GO

UPDATE d
SET PaymentMethod = CASE m.MethodType WHEN 1 THEN 'Credit Card' WHEN 2 THEN 'eCheck' END
FROM Donor.Donations AS d
INNER JOIN Donor.PaymentMethod AS m ON m.PaymentMethodId = d.PaymentMethodId
WHERE d.PaymentMethodId IS NOT NULL AND NULLIF(d.PaymentMethod, '') IS NULL AND m.MethodType IN (1, 2);
GO
