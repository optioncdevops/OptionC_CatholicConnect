-- One void or refund at a time per donation (Donor phase 9 rework, contract v3 section 3, 2026-11-30). Before 068 two requests of the Admin
-- (a double click, two tabs, two Admins) could both read "not reversed" and both reach MattMoney. The API now claims the donation before it
-- calls MattMoney: the claim locks the donation row, re-checks its status and inserts a pending attempt that a unique filtered index allows
-- once per donation; a second request is refused without calling MattMoney. The answer of MattMoney completes the pending attempt. A claim
-- whose answer was never recorded (the API stopped, the call timed out) stays pending, so nobody can reverse the payment twice while its result
-- is unknown, until it expires after @ExpiryMinutes (PaymentLimits.ReversalClaimExpiryMinutes); MattMoney refuses a second reversal of a sale.
-- Objects:
--   Donor.PaymentRefund, guarded ADD: IsPending bit NOT NULL DF_PaymentRefund_IsPending 0; UX_PaymentRefund_Pending (DonationId) WHERE IsPending = 1.
--   Donor.usp_PaymentRefund_Manage re-created (065), in order, no gap:
--       1 = a donation of the Admin's organisation for a void / refund (DefaultNumber.One; @DonationId, @OrganizationId): unchanged, plus
--           IsPending (a live claim exists).
--       2 = complete a claimed attempt with MattMoney's answer (DefaultNumber.Two; @RefundId, @ProviderReference, @ProviderFuzeId, @StatusCode,
--           @StatusMessage): the pending row is completed (IsPending 0); when it succeeded (@StatusCode 0) the donation moves to 4 (void: from
--           0, 1 or 3) or 5 (refund: from 3); another state -> 3 (the attempt is still recorded); no pending row with that id -> 2.
--           Changed from 065: it completes the claimed row instead of inserting one (@DonationId, @Kind, @Amount, @UserId no longer taken).
--           Answer: Outcome, RefundId, PaymentStatusId.
--       3 = claim (DefaultNumber.Three; @DonationId, @OrganizationId, @Kind, @UserId, @ExpiryMinutes): under UPDLOCK / HOLDLOCK on the
--           donation; an expired claim is closed first (IsPending 0, StatusCode 2); not of the organisation / deleted / no saved-method sale -> 2;
--           a void or refund succeeded or a live claim exists -> 4; status not allowed (void: 0, 1, 3; refund: 3) -> 3; else a pending row
--           with the donation's full amount -> 1. Answer: Outcome, RefundId, PaymentStatusId.
--       Any other @ActionId: THROW 50001.
-- Indexes relied on: PK_PaymentRefund, IX_PaymentRefund_DonationId, UX_PaymentRefund_Pending, UX_PaymentRefund_ProviderReference, the
-- Donor.Donations primary key. Plan check: every ActionId reads one donation by key and its attempts by IX_PaymentRefund_DonationId.
-- Depends on: 065. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'Donor.PaymentRefund', N'IsPending') IS NULL
    ALTER TABLE Donor.PaymentRefund ADD IsPending bit NOT NULL CONSTRAINT DF_PaymentRefund_IsPending DEFAULT (0);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PaymentRefund_Pending' AND object_id = OBJECT_ID(N'Donor.PaymentRefund'))
    CREATE UNIQUE INDEX UX_PaymentRefund_Pending ON Donor.PaymentRefund (DonationId) INCLUDE (CreatedAt) WHERE IsPending = 1;
GO

CREATE OR ALTER PROCEDURE Donor.usp_PaymentRefund_Manage
    @ActionId          int,
    @DonationId        int            = NULL,
    @OrganizationId    int            = NULL,
    @Kind              tinyint        = NULL,
    @RefundId          int            = NULL,
    @ProviderReference varchar(100)   = NULL,
    @ProviderFuzeId    bigint         = NULL,
    @StatusCode        int            = NULL,
    @StatusMessage     nvarchar(250)  = NULL,
    @UserId            int            = NULL,
    @ExpiryMinutes     int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @Current int, @Amount decimal(18, 2), @Kept int;

    IF @ActionId NOT IN (1, 2, 3)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1        -- a donation of the Admin's organisation paid through a saved method
    BEGIN
        SELECT d.DonationId, d.Amount, d.PaymentStatusId, d.ProviderReference, d.ProviderFuzeId, d.DonateToOrgId AS OrganizationId,
               m.MethodType, m.Token, m.TokenSf, m.CardType,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Donor.PaymentRefund AS r WHERE r.DonationId = d.DonationId AND r.IsSucceeded = 1) THEN 1 ELSE 0 END AS bit) AS HasReversal,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Donor.PaymentRefund AS r WHERE r.DonationId = d.DonationId AND r.IsPending = 1) THEN 1 ELSE 0 END AS bit) AS IsPending
        FROM Donor.Donations AS d
        INNER JOIN Donor.PaymentMethod AS m ON m.PaymentMethodId = d.PaymentMethodId
        WHERE d.DonationId = @DonationId AND d.DonateToOrgId = @OrganizationId AND ISNULL(d.IsDeleted, 0) = 0
          AND d.ProviderReference IS NOT NULL AND d.ProviderFuzeId IS NOT NULL;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 3    -- claim the donation for one void / refund
        BEGIN
            SELECT @Current = d.PaymentStatusId, @Amount = d.Amount
            FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
            WHERE d.DonationId = @DonationId AND d.DonateToOrgId = @OrganizationId AND ISNULL(d.IsDeleted, 0) = 0
              AND d.PaymentMethodId IS NOT NULL AND d.ProviderReference IS NOT NULL AND d.ProviderFuzeId IS NOT NULL;

            IF @Current IS NULL
                SET @Outcome = 2;
            ELSE
            BEGIN
                UPDATE Donor.PaymentRefund
                SET IsPending = 0
                WHERE DonationId = @DonationId AND IsPending = 1 AND CreatedAt < DATEADD(MINUTE, -@ExpiryMinutes, SYSDATETIME());

                IF EXISTS (SELECT 1 FROM Donor.PaymentRefund AS r WHERE r.DonationId = @DonationId AND (r.IsSucceeded = 1 OR r.IsPending = 1))
                    SET @Outcome = 4;
                ELSE IF NOT ((@Kind = 1 AND @Current IN (0, 1, 3)) OR (@Kind = 2 AND @Current = 3))
                    SET @Outcome = 3;
                ELSE
                BEGIN
                    INSERT INTO Donor.PaymentRefund (DonationId, Kind, Amount, StatusCode, IsSucceeded, IsPending, CreatedBy)
                    VALUES (@DonationId, @Kind, @Amount, 2, 0, 1, @UserId);
                    SET @Kept = SCOPE_IDENTITY();
                END
            END
        END
        ELSE                -- 2: complete the claimed attempt with MattMoney's answer
        BEGIN
            SELECT @DonationId = r.DonationId, @Kind = r.Kind
            FROM Donor.PaymentRefund AS r WITH (UPDLOCK, HOLDLOCK)
            WHERE r.RefundId = @RefundId AND r.IsPending = 1;

            IF @DonationId IS NULL
                SET @Outcome = 2;
            ELSE
            BEGIN
                SELECT @Current = d.PaymentStatusId FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK) WHERE d.DonationId = @DonationId;

                UPDATE Donor.PaymentRefund
                SET ProviderReference = NULLIF(LTRIM(RTRIM(@ProviderReference)), ''), ProviderFuzeId = @ProviderFuzeId, StatusCode = @StatusCode,
                    StatusMessage = @StatusMessage, IsSucceeded = CASE WHEN @StatusCode = 0 THEN 1 ELSE 0 END, IsPending = 0
                WHERE RefundId = @RefundId;
                SET @Kept = @RefundId;

                IF @StatusCode = 0 AND @Kind = 1 AND @Current IN (0, 1, 3)
                    UPDATE Donor.Donations SET PaymentStatusId = 4 WHERE DonationId = @DonationId;
                ELSE IF @StatusCode = 0 AND @Kind = 2 AND @Current = 3
                    UPDATE Donor.Donations SET PaymentStatusId = 5 WHERE DonationId = @DonationId;
                ELSE IF @StatusCode = 0
                    SET @Outcome = 3;
            END
        END

        COMMIT TRANSACTION;

        SELECT @Outcome AS Outcome, ISNULL(@Kept, 0) AS RefundId, ISNULL(d.PaymentStatusId, -1) AS PaymentStatusId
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
