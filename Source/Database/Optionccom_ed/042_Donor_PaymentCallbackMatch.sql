-- Callback matching of the Donor MattMoney integration (Donor phase 9, contract v2 section 4, 2026-11-20): Donor.usp_Payment_Manage re-created
-- with the body of 041 and one change in ActionId 2. The signed callback now also carries MattMoney's echo of our donation id (paymentId, passed
-- as @DonationId) and of the payer (partnerUserId, passed as @UserId; 0 for an MMAutoPayment result). The donation is found by @ProviderReference
-- first; when no donation has that reference and @DonationId is above 0, the donation with that id is used when it is not deleted, has no
-- reference yet and, for @UserId above 0, belongs to that user; the transition is then applied as before and the reference is stored on it
-- (the UPDATE of 019 writes ProviderReference = ISNULL(@Reference, ProviderReference)). So a payment is applied even when the donor never came
-- back to the return page (v1 answered 404 until MattMoney's retries ended). A donation that already has another reference is not matched (2).
-- ActionIds 1, 3 and 4, the idempotency log per reference and status, the transitions and the answers are unchanged; see 040 and 041.
-- Depends on: 041. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Payment_Manage
    @ActionId          int,
    @DonationId        int           = NULL,
    @PaymentStatusId   int           = NULL,
    @ProviderReference varchar(100)  = NULL,
    @FailedReason      nvarchar(250) = NULL,
    @UserId            int           = NULL,
    @ProviderUserId    int           = NULL,
    @Today             date          = NULL,
    @EarliestDate      date          = NULL,
    @BatchSize         int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @Current int, @CurrentReference varchar(100), @Applied bit = 0, @Logged bit, @CallbackId int;
    DECLARE @Reference varchar(100) = NULLIF(LTRIM(RTRIM(@ProviderReference)), '');

    IF @ActionId NOT IN (1, 2, 3, 4)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 4    -- claim the due automatic instalments (the daily job)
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
              AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.UserId = d.DonorId AND u.MM_UserId > 0)
              AND EXISTS (SELECT 1 FROM dbo.MattMoneyDetails AS mm WHERE mm.OrganizationId = d.DonateToOrgId AND mm.MMOrganizationId > 0)
            ORDER BY d.TransactionOn, d.DonationId
        )
        UPDATE due
        SET AutoChargeOn = SYSDATETIME(), IsAutowithdrawalComplete = 1
        OUTPUT inserted.DonationId INTO @Claimed (DonationId);

        SELECT d.DonationId, d.Amount, d.DonateToOrgId AS OrganizationId, mm.MMOrganizationId AS ProviderOrganizationId, u.MM_UserId AS ProviderUserId
        FROM @Claimed AS c
        INNER JOIN Donor.Donations AS d ON d.DonationId = c.DonationId
        INNER JOIN dbo.UserDetails AS u ON u.UserId = d.DonorId
        INNER JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = d.DonateToOrgId
        ORDER BY d.TransactionOn, d.DonationId;

        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 2    -- a signed callback: the log first, then the donation of the reference
        BEGIN
            SELECT @CallbackId = c.CallbackId, @Logged = c.IsApplied
            FROM Donor.PaymentCallback AS c WITH (UPDLOCK, HOLDLOCK)
            WHERE c.ProviderReference = @Reference AND c.PaymentStatusId = @PaymentStatusId;

            -- contract v2: by the reference first, else by our donation id (@DonationId = paymentId, @UserId = partnerUserId, 0 for MMAutoPayment)
            DECLARE @ByReference int, @ByPayment int;
            SELECT @ByReference = d.DonationId
            FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
            WHERE d.ProviderReference = @Reference AND ISNULL(d.IsDeleted, 0) = 0;

            IF @ByReference IS NULL AND ISNULL(@DonationId, 0) > 0
                SELECT @ByPayment = d.DonationId
                FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
                WHERE d.DonationId = @DonationId AND ISNULL(d.IsDeleted, 0) = 0 AND d.ProviderReference IS NULL
                  AND (ISNULL(@UserId, 0) = 0 OR d.DonorId = @UserId);

            SET @DonationId = ISNULL(@ByReference, @ByPayment);

            IF @Logged = 1
                SET @Outcome = 4;
        END

        IF @ActionId = 3    -- a signed hosted-page return of the caller
        BEGIN
            IF ISNULL(@DonationId, 0) > 0
            BEGIN
                SELECT @Current = d.PaymentStatusId, @CurrentReference = d.ProviderReference
                FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
                WHERE d.DonationId = @DonationId AND d.DonorId = @UserId AND ISNULL(d.IsDeleted, 0) = 0;

                IF @Current IS NULL
                    SET @Outcome = 2;
                ELSE IF @Reference IS NOT NULL AND @CurrentReference = @Reference
                    SET @Outcome = 4;
                ELSE IF @Reference IS NOT NULL AND (@CurrentReference IS NOT NULL OR @Current <> 7)
                    SET @Outcome = 3;
                ELSE IF @Reference IS NOT NULL
                BEGIN
                    UPDATE Donor.Donations SET ProviderReference = @Reference WHERE DonationId = @DonationId;
                    SET @Applied = 1;
                END
                ELSE IF @PaymentStatusId = 2 AND @Current = 7 AND @CurrentReference IS NULL
                BEGIN
                    UPDATE Donor.Donations
                    SET PaymentStatusId = 2, FailedReason = @FailedReason, FailedOn = SYSDATETIME(), IsTransactionCompleted = 1, TransactionCompletedOn = GETDATE()
                    WHERE DonationId = @DonationId;
                    SET @Applied = 1;
                END
                ELSE
                    SET @Outcome = 4;
            END

            -- the payer's MattMoney id only for an account set-up or a donation of the caller (never on a refused return)
            IF ISNULL(@ProviderUserId, 0) > 0 AND @Outcome IN (1, 4)
                UPDATE dbo.UserDetails SET MM_UserId = @ProviderUserId WHERE UserId = @UserId AND ISNULL(MM_UserId, 0) <> @ProviderUserId;
        END
        ELSE IF @Outcome = 1
        BEGIN
            SELECT @Current = d.PaymentStatusId
            FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
            WHERE d.DonationId = @DonationId AND ISNULL(d.IsDeleted, 0) = 0;

            IF @Current IS NULL
                SET @Outcome = 2;
            ELSE IF @ActionId = 2 AND @Current = @PaymentStatusId
                SET @Outcome = 4;
            ELSE IF NOT ((@Current = 7 AND @PaymentStatusId IN (0, 1, 2, 3))
                         OR (@ActionId = 1 AND @Current = 7 AND @PaymentStatusId = 7)
                         OR (@Current = 0 AND @PaymentStatusId IN (1, 2, 3, 4))
                         OR (@Current = 1 AND @PaymentStatusId IN (2, 3, 4))
                         OR (@Current = 3 AND @PaymentStatusId IN (2, 4, 5, 6)))
                SET @Outcome = 3;
            ELSE
            BEGIN
                UPDATE Donor.Donations
                SET PaymentStatusId = @PaymentStatusId,
                    ProviderReference = ISNULL(@Reference, ProviderReference),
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
        LEFT JOIN Donor.Donations AS d ON d.DonationId = @DonationId AND (@ActionId <> 3 OR d.DonorId = @UserId);
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END
GO
