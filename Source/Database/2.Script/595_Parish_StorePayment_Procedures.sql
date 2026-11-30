-- Virtual Store v5, phase D: online card payment (Doc/Backend/VirtualStorePhaseD.md, "As built (database)"): Parish.usp_StorePayment_Manage (the settings and merchant account, starting a payment, the gateway
-- callback, the member's payment status, the office payment queue, the expiry job step, the refunds, the report) with the inline function Parish.fn_StorePaymentCanPay and the two helpers
-- Parish.usp_StorePayment_RefundCreate and Parish.usp_StorePayment_RefundDone (the caller owns the transaction and the locks). Depends on 594 (the payment tables) and 583 to 593 (orders, sales, delivery).
-- Safe to run more than once (CREATE OR ALTER). Run with sqlcmd -I.
--
-- No card data and no secret value is ever stored or returned except the merchant key to the service that starts a payment (action 4, only when the service passes the pass phrase from its secret configuration).
-- Lock order of every write (the same in every procedure of the store): member row, delivery zone, [sale row], order row, payment attempt row, item rows (in ItemId order), refund row. Nothing waits against that order.
--
-- Parish.usp_StorePayment_Manage, @ActionId, in ascending order with no gaps (DefaultNumber.One .. Fifteen):
--    1 get the settings and the account status (One)           office 126 Read.   One row: OnlinePaymentEnabled, AllowPayAtPickup, PaymentHoldMinutes, UpdatedAt, HasAccount, ProviderOrganizationId, HasKey,
--                                                              IsActive, IsCardEnabled, LastSettingsPushAt, CanPay (settings + account + key + store and ordering enabled). The key is never answered.
--    2 save the settings (Two)                                 office 126 Write. @OnlinePaymentEnabled, @AllowPayAtPickup, @PaymentHoldMinutes (5 to 240). One row: Result (1, -11, 0, -47 turning it on without a ready account).
--    3 save the account (Three)                                office 126 Write, or the service for the provider's settings push (@FromProvider). @ProviderOrganizationId, @OrgKey (NULL keeps the key),
--                                                              @EncryptionKey (at least 32 characters, required with @OrgKey), @IsActive, @IsCardEnabled. One row: Result (1, -11, 0), HasKey.
--    4 start an attempt (Four)                                 member 124, own order only. @OrderId, @IdempotencyKey (required), @EncryptionKey (optional: the key is answered decrypted). One row: Result, AttemptId,
--                                                              PaymentNumber, OrderId, OrderNumber, Amount, Currency, Status, Replayed, PageExpiresAt, ProviderOrganizationId, OrgKey, MemberFirstName, MemberLastName, MemberEmail.
--    5 record the gateway answer of the start (Five)           service. @AttemptId, @PageExpiresAt, @FailureCode (set = the provider refused or timed out). One row: Result, AttemptId, Status.
--    6 apply a gateway event, the callback (Six)               signed callback, no user. @AttemptId (the gateway PaymentId), @GatewayReference, @GatewayStatus (0 to 7), @EventKey, @BodyHash (SHA-256 of the raw body),
--                                                              @Amount (when the provider sends one), @FailureCode, @ParishId (optional guard). One row: Result, Outcome, AttemptId, OrderId, ParishId, OrderNumber, MemberUserId,
--                                                              AttemptStatus, OrderStatus, PaymentStatus, MarkedPaid, Revived, RefundId, RefundAmount.
--    7 get the payment status of an order (Seven)              member 124, own order only; no row when it is not the caller's. @OrderId, @AttemptId (optional: must belong to the order). One row.
--    8 payments queue (Eight)                                  office 126 Read. Page, TotalCount, cards.
--    9 get one payment (Nine)                                  office 126 Read. Four result sets: header, events, refunds, history.
--   10 expire stale attempts and list the refunds to send (Ten) job. @Batch (default 200, at most 1000). Three result sets: Expired count, the expired list, the refunds due.
--   11 request a refund (Eleven)                               office 126 Write and 121. @OrderId (a cancelled paid order) or @ReturnId, @Amount (NULL = the rest), @Reason, @IdempotencyKey, @ManualOnly.
--   12 record a refund result (Twelve)                         service or callback. @RefundId, @RefundStatus (2 Sent, 3 Done, 4 Failed, 5 Manual Pending), @GatewayRefundReference, @FailureCode.
--   13 payments report by day (Thirteen)                       office 126 Read. @DateFrom, @DateTo (UTC days, at most 366): rows per day, then the totals row.
--   14 mark a manual refund done (Fourteen)                    office 126 Write and 121. @RefundId, @GatewayRefundReference (the reference typed from the provider's admin).
--   15 refunds waiting to be sent (Fifteen)                    service, after the commit of a cancel (usp_StoreOrder_Manage 6, usp_StoreShop_Manage 8) or a return (usp_StoreSale_Manage 7). @OrderId or @ReturnId.
--                                                              Rows: RefundId, ParishId, AttemptId, OrderId, ReturnId, Amount, Currency, GatewayReference, AttemptCount, IdempotencyKey, Status (Requested or Sent).
-- Attempt status: 1 Created, 2 Redirected, 3 Processing, 4 Paid, 5 Failed, 6 Cancelled, 7 Expired, 8 Reversed, 9 Disputed. Gateway status: 0 New, 1 Processing, 2 Rejected, 3 Funded, 4 Cancelled, 5 Reversal,
-- 6 Disputed, 7 Pending. Refund status: 1 Requested, 2 Sent, 3 Done, 4 Failed, 5 Manual Pending. Refund kind: 1 Cancelled Order, 2 Return, 3 Double Payment, 4 Late Payment.
-- Attempt FailureCode: 1 Card Declined, 2 Provider Start Failed, 4 Amount Mismatch. Refund FailureCode: 1 Provider Unavailable, 2 Declined By Provider, 3 Retries Exhausted, 4 Manual Refund.
-- Result codes: 1 done, 0 not found, -11 a value out of range, -13 a reason is required, -29 the key or the reference was used with other values, -30 the reference looks like a card number, -32 no member
-- profile, -36 not allowed in this state, -47 online payment is not enabled or the parish cannot take payment, -48 the order is not paid, -49 the order is not awaiting payment, -50 an amount mismatch,
-- -51 a refund above the amount paid, -53 the payment provider is not available. Callback Result: 1 applied, 2 already received, 3 ignored (a later or lower event), 0 unknown payment, -29, -50, -11.
-- Indexes they rely on: IX_StorePaymentAttempt_Parish, _Queue, _Open, _Processing, _Paid, _Failed, UX_StorePaymentAttempt_Number, UX_StorePaymentEvent_Event, IX_StorePaymentRefund_Status, _Retry, _Done.

CREATE OR ALTER FUNCTION Parish.fn_StorePaymentCanPay (@ParishId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(CASE WHEN ISNULL(ss.IsEnabled, 0) = 1 AND ISNULL(os.OrderingEnabled, 0) = 1 AND ISNULL(ps.OnlinePaymentEnabled, 0) = 1
                      AND ISNULL(pa.IsActive, 0) = 1 AND ISNULL(pa.IsCardEnabled, 0) = 1 AND pa.OrgKeyEncrypted IS NOT NULL THEN 1 ELSE 0 END AS bit) AS CanPay,
           CAST(ISNULL(ps.AllowPayAtPickup, 1) AS bit) AS AllowPayAtPickup,
           ISNULL(ps.PaymentHoldMinutes, 30) AS PaymentHoldMinutes,
           CAST(CASE WHEN ISNULL(pa.IsActive, 0) = 1 AND ISNULL(pa.IsCardEnabled, 0) = 1 AND pa.OrgKeyEncrypted IS NOT NULL THEN 1 ELSE 0 END AS bit) AS AccountReady,
           pa.ProviderOrganizationId
    FROM (SELECT 1 AS One) AS o
    LEFT JOIN Parish.StoreSetting AS ss ON ss.ParishId = @ParishId
    LEFT JOIN Parish.StoreOrderSetting AS os ON os.ParishId = @ParishId
    LEFT JOIN Parish.StorePaymentSetting AS ps ON ps.ParishId = @ParishId
    LEFT JOIN Parish.StorePaymentAccount AS pa ON pa.ParishId = @ParishId
);
GO

-- Parish.usp_StorePayment_RefundCreate: creates one refund of a PAID attempt (status 4 or 9) under the attempt row lock. @Amount NULL = everything that is left to refund. @Kind 1 to 4. The refund is
-- Requested (the service sends it after the commit; NextRetryAt = now + 1 minute so a crashed service is recovered by the job) or Manual Pending when @ManualOnly = 1. The caller owns the transaction.
-- @Result: 1 created (or a replay of the same key: @Replayed = 1), 0 attempt not found, -11 amount out of range, -29 key or return used with other values, -48 the attempt is not paid, -51 above what is left.
CREATE OR ALTER PROCEDURE Parish.usp_StorePayment_RefundCreate
    @AttemptId      int,
    @ReturnId       bigint         = NULL,
    @Kind           tinyint,
    @Amount         decimal(18, 2) = NULL,
    @Reason         nvarchar(250)  = NULL,
    @ApprovedBy     int            = NULL,
    @IdempotencyKey nvarchar(64),
    @ManualOnly     bit            = 0,
    @RefundId       bigint         OUTPUT,
    @Result         int            OUTPUT,
    @Replayed       bit            OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @AParish int, @AOrder bigint, @AStatus tinyint, @AAmount decimal(18, 2), @Rest decimal(18, 2), @ExId bigint, @ExAmount decimal(18, 2), @ExReturn bigint, @NewStatus tinyint = CASE WHEN @ManualOnly = 1 THEN 5 ELSE 1 END;

    SELECT @RefundId = NULL, @Result = 0, @Replayed = 0;

    SELECT @AParish = ParishId, @AOrder = OrderId, @AStatus = Status, @AAmount = Amount
    FROM Parish.StorePaymentAttempt WITH (UPDLOCK, HOLDLOCK)
    WHERE Id = @AttemptId;

    IF @AParish IS NULL
        RETURN;

    SELECT @ExId = Id, @ExAmount = Amount, @ExReturn = ReturnId FROM Parish.StorePaymentRefund WHERE AttemptId = @AttemptId AND IdempotencyKey = @IdempotencyKey;

    IF @ExId IS NOT NULL
    BEGIN
        IF ISNULL(@ExReturn, 0) = ISNULL(@ReturnId, 0) AND (@Amount IS NULL OR @Amount = @ExAmount)
            SELECT @Result = 1, @Replayed = 1, @RefundId = @ExId;
        ELSE
            SET @Result = -29;

        RETURN;
    END;

    IF @ReturnId IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.StorePaymentRefund WHERE ReturnId = @ReturnId)
    BEGIN
        SET @Result = -29;
        RETURN;
    END;

    IF @AStatus NOT IN (4, 9)
    BEGIN
        SET @Result = -48;
        RETURN;
    END;

    IF @Amount IS NOT NULL AND (@Amount <= 0 OR @Amount > 99999999.99)
    BEGIN
        SET @Result = -11;
        RETURN;
    END;

    SELECT @Rest = @AAmount - ISNULL(SUM(Amount), 0) FROM Parish.StorePaymentRefund WHERE AttemptId = @AttemptId AND Status <> 4;
    SET @Amount = ISNULL(@Amount, @Rest);

    IF @Amount <= 0 OR @Amount > @Rest
    BEGIN
        SET @Result = -51;
        RETURN;
    END;

    INSERT INTO Parish.StorePaymentRefund (ParishId, AttemptId, OrderId, ReturnId, Amount, Reason, Kind, Status, FailureCode, IdempotencyKey, NextRetryAt, ApprovedBy, CreatedAt, UpdatedAt)
    VALUES (@AParish, @AttemptId, @AOrder, @ReturnId, @Amount, @Reason, @Kind, @NewStatus, CASE WHEN @ManualOnly = 1 THEN 4 END, @IdempotencyKey, CASE WHEN @ManualOnly = 1 THEN NULL ELSE DATEADD(MINUTE, 1, @Now) END, @ApprovedBy, @Now, @Now);

    SET @RefundId = SCOPE_IDENTITY();

    INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
    VALUES (@AParish, @AttemptId, @RefundId, NULL, @NewStatus, CHOOSE(@Kind, N'Refund Requested: Cancelled Order', N'Refund Requested: Return', N'Refund Requested: Double Payment', N'Refund Requested: Late Payment'), @ApprovedBy, @Now);

    SET @Result = 1;
END
GO

-- Parish.usp_StorePayment_RefundDone: marks a refund Done (idempotent: an already done refund answers 2), writes the history, and moves the attempt to Reversed (8) when everything is refunded and the order's
-- PaymentStatus to 3 Partially Refunded or 4 Refunded (only for the order's own payment, never for an extra payment). The caller owns the transaction and has locked the order and the attempt.
-- @Result: 1 done, 2 it was done already, 0 not found.
CREATE OR ALTER PROCEDURE Parish.usp_StorePayment_RefundDone
    @RefundId               bigint,
    @GatewayRefundReference nvarchar(100) = NULL,
    @UserId                 int           = NULL,
    @Note                   nvarchar(250) = NULL,
    @Result                 int           OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Cur tinyint, @AId int, @OId bigint, @Parish int, @AAmount decimal(18, 2), @AStatus tinyint, @AExtra bit, @DoneSum decimal(18, 2);

    SET @Result = 0;

    SELECT @Cur = Status, @AId = AttemptId, @OId = OrderId, @Parish = ParishId
    FROM Parish.StorePaymentRefund WITH (UPDLOCK, HOLDLOCK)
    WHERE Id = @RefundId;

    IF @Cur IS NULL
        RETURN;

    IF @Cur = 3
    BEGIN
        SET @Result = 2;
        RETURN;
    END;

    UPDATE Parish.StorePaymentRefund
    SET Status = 3, GatewayRefundReference = ISNULL(@GatewayRefundReference, GatewayRefundReference), NextRetryAt = NULL, DoneAt = @Now, UpdatedAt = @Now
    WHERE Id = @RefundId;

    INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
    VALUES (@Parish, @AId, @RefundId, @Cur, 3, ISNULL(@Note, N'Refund Done'), @UserId, @Now);

    SELECT @AAmount = Amount, @AStatus = Status, @AExtra = IsExtra FROM Parish.StorePaymentAttempt WHERE Id = @AId;
    SELECT @DoneSum = ISNULL(SUM(Amount), 0) FROM Parish.StorePaymentRefund WHERE AttemptId = @AId AND Status = 3;

    IF @DoneSum >= @AAmount AND @AStatus IN (4, 9)
    BEGIN
        UPDATE Parish.StorePaymentAttempt SET Status = 8, UpdatedAt = @Now WHERE Id = @AId;

        INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
        VALUES (@Parish, @AId, NULL, @AStatus, 8, N'Fully Refunded', @UserId, @Now);
    END;

    IF @AExtra = 0
        UPDATE Parish.StoreOrder
        SET PaymentStatus = CASE WHEN @DoneSum >= @AAmount THEN 4 ELSE 3 END, UpdatedAt = @Now
        WHERE Id = @OId AND PaymentStatus IN (2, 3);

    SET @Result = 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_StorePayment_Manage
    @ActionId               int,
    @ParishId               int            = NULL,
    @UserId                 int            = NULL,
    @OrderId                bigint         = NULL,
    @AttemptId              int            = NULL,
    @RefundId               bigint         = NULL,
    @ReturnId               bigint         = NULL,
    @OnlinePaymentEnabled   bit            = NULL,
    @AllowPayAtPickup       bit            = NULL,
    @PaymentHoldMinutes     int            = NULL,
    @ProviderOrganizationId int            = NULL,
    @OrgKey                 nvarchar(200)  = NULL,
    @EncryptionKey          nvarchar(200)  = NULL,
    @IsActive               bit            = NULL,
    @IsCardEnabled          bit            = NULL,
    @FromProvider           bit            = 0,
    @IdempotencyKey         nvarchar(64)   = NULL,
    @PageExpiresAt          datetime2(3)   = NULL,
    @GatewayReference       nvarchar(100)  = NULL,
    @GatewayStatus          tinyint        = NULL,
    @EventKey               nvarchar(100)  = NULL,
    @BodyHash               binary(32)     = NULL,
    @Amount                 decimal(18, 2) = NULL,
    @FailureCode            tinyint        = NULL,
    @RefundStatus           tinyint        = NULL,
    @GatewayRefundReference nvarchar(100)  = NULL,
    @Reason                 nvarchar(250)  = NULL,
    @ManualOnly             bit            = 0,
    @AttemptStatus          tinyint        = NULL,
    @DateFrom               date           = NULL,
    @DateTo                 date           = NULL,
    @Batch                  int            = NULL,
    @PageNumber             int            = 1,
    @PageSize               int            = 10,
    @Search                 nvarchar(100)  = NULL,
    @SortBy                 nvarchar(50)   = NULL,
    @SortDescending         bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Far datetime2(3) = '2999-12-31T00:00:00';   -- the "no hold" ExpiresAt of a paid order

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @SortBy = LOWER(NULLIF(LTRIM(RTRIM(@SortBy)), N''));
    SET @IdempotencyKey = NULLIF(LTRIM(RTRIM(@IdempotencyKey)), N'');
    SET @GatewayReference = NULLIF(LTRIM(RTRIM(@GatewayReference)), N'');
    SET @EventKey = NULLIF(LTRIM(RTRIM(@EventKey)), N'');
    SET @Reason = NULLIF(LTRIM(RTRIM(@Reason)), N'');
    SET @GatewayRefundReference = NULLIF(LTRIM(RTRIM(@GatewayRefundReference)), N'');

    IF @ActionId = 1        -- settings and account status (no key)
    BEGIN
        SELECT CAST(ISNULL(ps.OnlinePaymentEnabled, 0) AS bit) AS OnlinePaymentEnabled, CAST(ISNULL(ps.AllowPayAtPickup, 1) AS bit) AS AllowPayAtPickup, ISNULL(ps.PaymentHoldMinutes, 30) AS PaymentHoldMinutes,
               ps.UpdatedAt, CAST(CASE WHEN pa.ParishId IS NULL THEN 0 ELSE 1 END AS bit) AS HasAccount, pa.ProviderOrganizationId,
               CAST(CASE WHEN pa.OrgKeyEncrypted IS NULL THEN 0 ELSE 1 END AS bit) AS HasKey, CAST(ISNULL(pa.IsActive, 0) AS bit) AS IsActive, CAST(ISNULL(pa.IsCardEnabled, 0) AS bit) AS IsCardEnabled,
               pa.LastSettingsPushAt, cp.CanPay
        FROM (SELECT 1 AS One) AS o
        LEFT JOIN Parish.StorePaymentSetting AS ps ON ps.ParishId = @ParishId
        LEFT JOIN Parish.StorePaymentAccount AS pa ON pa.ParishId = @ParishId
        CROSS APPLY Parish.fn_StorePaymentCanPay(@ParishId) AS cp;
    END
    ELSE IF @ActionId = 2   -- save the settings
    BEGIN
        DECLARE @SetRes int = 0, @SetOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

        IF @OnlinePaymentEnabled IS NULL OR @AllowPayAtPickup IS NULL OR @PaymentHoldMinutes IS NULL OR @PaymentHoldMinutes NOT BETWEEN 5 AND 240
            SET @SetRes = -11;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
            SET @SetRes = 0;
        ELSE IF @OnlinePaymentEnabled = 1 AND NOT EXISTS (SELECT 1 FROM Parish.fn_StorePaymentCanPay(@ParishId) WHERE AccountReady = 1)
            SET @SetRes = -47;
        ELSE
        BEGIN
            BEGIN TRY
                IF @SetOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StorePaymentSettingSave;

                UPDATE Parish.StorePaymentSetting
                SET OnlinePaymentEnabled = @OnlinePaymentEnabled, AllowPayAtPickup = @AllowPayAtPickup, PaymentHoldMinutes = @PaymentHoldMinutes, UpdatedBy = @UserId, UpdatedAt = @Now
                WHERE ParishId = @ParishId;

                IF @@ROWCOUNT = 0
                    INSERT INTO Parish.StorePaymentSetting (ParishId, OnlinePaymentEnabled, AllowPayAtPickup, PaymentHoldMinutes, UpdatedBy, UpdatedAt)
                    VALUES (@ParishId, @OnlinePaymentEnabled, @AllowPayAtPickup, @PaymentHoldMinutes, @UserId, @Now);

                SET @SetRes = 1;

                IF @SetOwn = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @SetOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StorePaymentSettingSave;
                THROW;
            END CATCH;
        END;

        SELECT @SetRes AS Result;
    END
    ELSE IF @ActionId = 3   -- save the account: the registration result, a key rotation, or the provider's settings push (the key is encrypted here, never answered)
    BEGIN
        DECLARE @AcRes int = 0, @AcOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END, @AcHasKey bit = 0;

        SET @OrgKey = NULLIF(LTRIM(RTRIM(@OrgKey)), N'');

        IF @IsActive IS NULL OR @IsCardEnabled IS NULL OR (@OrgKey IS NOT NULL AND (@EncryptionKey IS NULL OR LEN(@EncryptionKey) < 32)) OR (@ProviderOrganizationId IS NOT NULL AND @ProviderOrganizationId < 1)
            SET @AcRes = -11;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
            SET @AcRes = 0;
        ELSE
        BEGIN
            BEGIN TRY
                IF @AcOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StorePaymentAccountSave;

                UPDATE Parish.StorePaymentAccount
                SET ProviderOrganizationId = ISNULL(@ProviderOrganizationId, ProviderOrganizationId),
                    OrgKeyEncrypted = CASE WHEN @OrgKey IS NOT NULL THEN ENCRYPTBYPASSPHRASE(@EncryptionKey, @OrgKey) ELSE OrgKeyEncrypted END,
                    IsActive = @IsActive, IsCardEnabled = @IsCardEnabled,
                    LastSettingsPushAt = CASE WHEN @FromProvider = 1 THEN @Now ELSE LastSettingsPushAt END, UpdatedBy = @UserId, UpdatedAt = @Now
                WHERE ParishId = @ParishId;

                IF @@ROWCOUNT = 0
                    INSERT INTO Parish.StorePaymentAccount (ParishId, ProviderOrganizationId, OrgKeyEncrypted, IsActive, IsCardEnabled, LastSettingsPushAt, CreatedBy, CreatedAt, UpdatedBy, UpdatedAt)
                    VALUES (@ParishId, @ProviderOrganizationId, CASE WHEN @OrgKey IS NOT NULL THEN ENCRYPTBYPASSPHRASE(@EncryptionKey, @OrgKey) END, @IsActive, @IsCardEnabled,
                            CASE WHEN @FromProvider = 1 THEN @Now END, @UserId, @Now, @UserId, @Now);

                SELECT @AcHasKey = CASE WHEN OrgKeyEncrypted IS NULL THEN 0 ELSE 1 END FROM Parish.StorePaymentAccount WHERE ParishId = @ParishId;
                SET @AcRes = 1;

                IF @AcOwn = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @AcOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StorePaymentAccountSave;
                THROW;
            END CATCH;
        END;

        SELECT @AcRes AS Result, @AcHasKey AS HasKey;
    END
    ELSE IF @ActionId = 4   -- start an attempt (member, own order): the amount is the stored order total, never a value of the caller
    BEGIN
        DECLARE @StRes int = 0, @StOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END, @StMember int, @StAttempt int, @StReplay bit = 0, @StNumber nvarchar(30), @StOrderNo nvarchar(30), @StAmount decimal(18, 2), @StCurrency nvarchar(3),
                @StStatus tinyint, @StPageExp datetime2(3), @StOStatus tinyint, @StMode tinyint, @StExpires datetime2(3), @StSeq int, @StOrgId int, @StOrgKey nvarchar(200), @StFirst nvarchar(100), @StLast nvarchar(100), @StEmail nvarchar(255);

        SELECT TOP (1) @StMember = m.Id, @StFirst = m.FirstName, @StLast = m.LastName, @StEmail = m.Email
        FROM Parish.Member AS m
        WHERE m.ParishId = @ParishId AND m.UserId = @UserId AND m.IsDeleted = 0
        ORDER BY m.Id;

        IF @IdempotencyKey IS NULL
            SET @StRes = -11;
        ELSE IF @StMember IS NULL
            SET @StRes = -32;
        ELSE
        BEGIN
            BEGIN TRY
                IF @StOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StorePaymentStartSave;

                -- the order row first (the member's own order only), then the attempt rows
                SELECT @StOStatus = Status, @StMode = PaymentMode, @StExpires = ExpiresAt, @StAmount = Total, @StCurrency = Currency, @StOrderNo = OrderNumber
                FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @OrderId AND ParishId = @ParishId AND MemberId = @StMember;

                IF @StOStatus IS NULL
                    SET @StRes = 0;
                ELSE
                BEGIN
                    SELECT @StAttempt = Id, @StNumber = PaymentNumber, @StStatus = Status, @StPageExp = PageExpiresAt
                    FROM Parish.StorePaymentAttempt WITH (UPDLOCK, HOLDLOCK)
                    WHERE OrderId = @OrderId AND IdempotencyKey = @IdempotencyKey;

                    IF @StAttempt IS NOT NULL
                        SELECT @StRes = 1, @StReplay = 1;   -- the same key answers the same attempt (its status says whether the page can still be used)
                    ELSE IF @StMode <> 2 OR @StOStatus <> 12 OR @StExpires <= @Now
                        SET @StRes = -49;
                    ELSE IF NOT EXISTS (SELECT 1 FROM Parish.fn_StorePaymentCanPay(@ParishId) WHERE CanPay = 1)
                        SET @StRes = -47;
                    ELSE IF EXISTS (SELECT 1 FROM Parish.StorePaymentAttempt WITH (UPDLOCK, HOLDLOCK) WHERE OrderId = @OrderId AND Status = 3)
                        SET @StRes = -49;   -- a payment is being confirmed: no second page
                    ELSE
                    BEGIN
                        -- another key with an open attempt closes the old attempt: two open pages can never both end Paid
                        DECLARE @StClosed TABLE (AttemptId int NOT NULL PRIMARY KEY, FromStatus tinyint NOT NULL);

                        UPDATE Parish.StorePaymentAttempt SET Status = 6, UpdatedAt = @Now
                        OUTPUT inserted.Id, deleted.Status INTO @StClosed (AttemptId, FromStatus)
                        WHERE OrderId = @OrderId AND Status IN (1, 2);

                        INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                        SELECT @ParishId, c.AttemptId, NULL, c.FromStatus, 6, N'Replaced By A New Attempt', @UserId, @Now FROM @StClosed AS c;

                        UPDATE Parish.StoreNumberSequence WITH (UPDLOCK, HOLDLOCK) SET @StSeq = LastNumber = LastNumber + 1 WHERE ParishId = @ParishId AND SequenceType = 4;
                        IF @@ROWCOUNT = 0
                        BEGIN
                            INSERT INTO Parish.StoreNumberSequence (ParishId, SequenceType, LastNumber) VALUES (@ParishId, 4, 1);
                            SET @StSeq = 1;
                        END;

                        SET @StNumber = N'PA-' + CASE WHEN @StSeq > 999999 THEN CAST(@StSeq AS nvarchar(10)) ELSE RIGHT(N'000000' + CAST(@StSeq AS nvarchar(10)), 6) END;
                        SET @StPageExp = DATEADD(MINUTE, 30, @Now);

                        INSERT INTO Parish.StorePaymentAttempt (ParishId, OrderId, MemberId, PaymentNumber, Amount, Currency, Status, IdempotencyKey, PageExpiresAt, CreatedBy, CreatedAt, UpdatedAt)
                        VALUES (@ParishId, @OrderId, @StMember, @StNumber, @StAmount, @StCurrency, 1, @IdempotencyKey, @StPageExp, @UserId, @Now, @Now);

                        SELECT @StAttempt = SCOPE_IDENTITY(), @StStatus = 1;

                        INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                        VALUES (@ParishId, @StAttempt, NULL, NULL, 1, N'Payment Started', @UserId, @Now);

                        SET @StRes = 1;
                    END;
                END;

                -- A refusal is decided before the first write, so ending the transaction is a commit in both cases; a failure after the first write is an error: the CATCH below rolls back.
                IF @StOwn = 1 COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @StOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StorePaymentStartSave;
                THROW;
            END CATCH;
        END;

        IF @StRes = 1
        BEGIN
            SELECT @StOrgId = ProviderOrganizationId,
                   @StOrgKey = CASE WHEN @EncryptionKey IS NOT NULL THEN CAST(DECRYPTBYPASSPHRASE(@EncryptionKey, OrgKeyEncrypted) AS nvarchar(200)) END
            FROM Parish.StorePaymentAccount WHERE ParishId = @ParishId;
        END;

        SELECT @StRes AS Result, CASE WHEN @StRes = 1 THEN @StAttempt END AS AttemptId, CASE WHEN @StRes = 1 THEN @StNumber END AS PaymentNumber, CASE WHEN @StRes = 1 THEN @OrderId END AS OrderId,
               CASE WHEN @StRes = 1 THEN @StOrderNo END AS OrderNumber, CASE WHEN @StRes = 1 THEN @StAmount END AS Amount, CASE WHEN @StRes = 1 THEN @StCurrency END AS Currency,
               CASE WHEN @StRes = 1 THEN @StStatus END AS Status, @StReplay AS Replayed, CASE WHEN @StRes = 1 THEN @StPageExp END AS PageExpiresAt,
               CASE WHEN @StRes = 1 THEN @StOrgId END AS ProviderOrganizationId, CASE WHEN @StRes = 1 THEN @StOrgKey END AS OrgKey,
               CASE WHEN @StRes = 1 THEN @StFirst END AS MemberFirstName, CASE WHEN @StRes = 1 THEN @StLast END AS MemberLastName, CASE WHEN @StRes = 1 THEN @StEmail END AS MemberEmail;
    END
    ELSE IF @ActionId = 5   -- record the gateway answer of the start (Redirected) or the provider's failure (Failed, -53)
    BEGIN
        DECLARE @RcRes int = 0, @RcOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END, @RcOrder bigint, @RcStatus tinyint, @RcCreator int;

        IF @FailureCode IS NOT NULL AND @FailureCode NOT BETWEEN 1 AND 4
            SET @RcRes = -11;
        ELSE
        BEGIN
            SELECT @RcOrder = OrderId FROM Parish.StorePaymentAttempt WHERE Id = @AttemptId AND ParishId = @ParishId;

            IF @RcOrder IS NULL
                SET @RcRes = 0;
            ELSE
            BEGIN
                BEGIN TRY
                    IF @RcOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StorePaymentAnswerSave;

                    SELECT @RcOrder = Id FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK) WHERE Id = @RcOrder AND ParishId = @ParishId;
                    SELECT @RcStatus = Status, @RcCreator = CreatedBy FROM Parish.StorePaymentAttempt WITH (UPDLOCK, HOLDLOCK) WHERE Id = @AttemptId AND ParishId = @ParishId;

                    IF @UserId IS NOT NULL AND @RcCreator IS NOT NULL AND @RcCreator <> @UserId
                        SET @RcRes = 0;
                    ELSE IF @FailureCode IS NOT NULL
                    BEGIN
                        IF @RcStatus IN (1, 2)
                        BEGIN
                            UPDATE Parish.StorePaymentAttempt SET Status = 5, FailureCode = @FailureCode, UpdatedAt = @Now WHERE Id = @AttemptId;
                            INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                            VALUES (@ParishId, @AttemptId, NULL, @RcStatus, 5, N'Provider Start Failed', @UserId, @Now);
                            SET @RcStatus = 5;
                        END;

                        SET @RcRes = -53;
                    END
                    ELSE IF @RcStatus = 1
                    BEGIN
                        UPDATE Parish.StorePaymentAttempt SET Status = 2, PageExpiresAt = ISNULL(@PageExpiresAt, PageExpiresAt), UpdatedAt = @Now WHERE Id = @AttemptId;
                        INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                        VALUES (@ParishId, @AttemptId, NULL, 1, 2, N'Redirected To The Payment Page', @UserId, @Now);
                        SELECT @RcStatus = 2, @RcRes = 1;
                    END
                    ELSE IF @RcStatus = 2
                        SET @RcRes = 1;
                    ELSE
                        SET @RcRes = -49;

                    IF @RcOwn = 1 COMMIT TRANSACTION;
                END TRY
                BEGIN CATCH
                    IF @RcOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                    ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StorePaymentAnswerSave;
                    THROW;
                END CATCH;
            END;
        END;

        SELECT @RcRes AS Result, CASE WHEN @RcRes IN (1, -53) THEN @AttemptId END AS AttemptId, CASE WHEN @RcRes IN (1, -53) THEN @RcStatus END AS Status;
    END
    ELSE IF @ActionId = 6   -- apply a gateway event (the signed callback): idempotent, amount-checked, one transaction
    BEGIN
        DECLARE @CbRes int = 0, @CbOut tinyint = 1, @CbOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END, @CbParish int, @CbOrder bigint;
        DECLARE @CbAStatus tinyint, @CbARef nvarchar(100), @CbAAmount decimal(18, 2), @CbAExtra bit, @CbOStatus tinyint, @CbOMode tinyint, @CbOPayStatus tinyint, @CbOTotal decimal(18, 2), @CbOCancelSource tinyint, @CbONumber nvarchar(30), @CbOMember int;
        DECLARE @CbExist bigint, @CbEff tinyint, @CbMarked bit = 0, @CbRevived bit = 0, @CbRefund bigint, @CbRefundAmount decimal(18, 2), @CbHasPaid bit, @CbOpenRefund bigint, @CbOpenRefundAmount decimal(18, 2), @CbR int, @CbRep bit, @CbKind tinyint, @CbKey nvarchar(64), @CbReasonText nvarchar(250);

        IF @AttemptId IS NULL OR @GatewayReference IS NULL OR LEN(@GatewayReference) > 100 OR @GatewayStatus IS NULL OR @GatewayStatus NOT BETWEEN 0 AND 7 OR @BodyHash IS NULL OR (@Amount IS NOT NULL AND @Amount <= 0)
           OR (@FailureCode IS NOT NULL AND @FailureCode NOT BETWEEN 1 AND 4)
            SET @CbRes = -11;
        ELSE
        BEGIN
            SELECT @CbParish = ParishId, @CbOrder = OrderId FROM Parish.StorePaymentAttempt WHERE Id = @AttemptId;

            IF @CbParish IS NULL OR (@ParishId IS NOT NULL AND @ParishId <> @CbParish)
                SET @CbRes = 0;   -- an unknown payment or another parish's payment: nothing is stored
            ELSE
            BEGIN
                BEGIN TRY
                    IF @CbOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StorePaymentCallbackSave;

                    -- the order row first, then the attempt row (the same order as every other write), then the items when a late payment tries to revive the order
                    SELECT @CbOStatus = Status, @CbOMode = PaymentMode, @CbOPayStatus = PaymentStatus, @CbOTotal = Total, @CbOCancelSource = CancelSource, @CbONumber = OrderNumber, @CbOMember = MemberId
                    FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK)
                    WHERE Id = @CbOrder AND ParishId = @CbParish;

                    SELECT @CbAStatus = Status, @CbARef = GatewayReference, @CbAAmount = Amount, @CbAExtra = IsExtra
                    FROM Parish.StorePaymentAttempt WITH (UPDLOCK, HOLDLOCK)
                    WHERE Id = @AttemptId;

                    SELECT @CbExist = Id FROM Parish.StorePaymentEvent
                    WHERE (GatewayReference = @GatewayReference AND GatewayStatus = @GatewayStatus AND BodyHash = @BodyHash) OR (@EventKey IS NOT NULL AND EventKey = @EventKey);

                    IF @CbExist IS NOT NULL
                    BEGIN
                        -- the same event again (MattMoney retries): counted, nothing applied twice
                        UPDATE Parish.StorePaymentEvent SET ReceivedCount = ReceivedCount + 1, LastReceivedAt = @Now WHERE Id = @CbExist;
                        SELECT @CbRes = 2, @CbOut = 2;
                    END
                    ELSE
                    BEGIN
                        SET @CbEff = CASE WHEN @GatewayStatus = 2 AND @CbAStatus IN (4, 9) THEN 5 ELSE @GatewayStatus END;   -- a rejection after the payment is handled like a reversal

                        IF (@CbARef IS NOT NULL AND @CbARef <> @GatewayReference)
                           OR (@CbARef IS NULL AND EXISTS (SELECT 1 FROM Parish.StorePaymentAttempt WHERE ParishId = @CbParish AND GatewayReference = @GatewayReference AND Id <> @AttemptId))
                            SELECT @CbRes = -29, @CbOut = 4;   -- a reference that belongs to another attempt: refused
                        ELSE
                        BEGIN
                            IF @CbARef IS NULL
                                UPDATE Parish.StorePaymentAttempt SET GatewayReference = @GatewayReference WHERE Id = @AttemptId;

                            IF @CbEff IN (0)   -- New: nothing to apply
                                SELECT @CbRes = 3, @CbOut = 3;
                            ELSE IF @CbEff IN (1, 7)   -- Processing or Pending
                            BEGIN
                                IF @CbAStatus IN (1, 2)
                                BEGIN
                                    UPDATE Parish.StorePaymentAttempt SET Status = 3, UpdatedAt = @Now WHERE Id = @AttemptId;
                                    INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@CbParish, @AttemptId, NULL, @CbAStatus, 3, N'Payment Is Being Processed', NULL, @Now);
                                    SELECT @CbRes = 1, @CbOut = 1;
                                END
                                ELSE
                                    SELECT @CbRes = 3, @CbOut = 3;
                            END
                            ELSE IF @CbEff = 2   -- Rejected: the order stays awaiting payment, the member may try again
                            BEGIN
                                IF @CbAStatus IN (1, 2, 3)
                                BEGIN
                                    UPDATE Parish.StorePaymentAttempt SET Status = 5, FailureCode = ISNULL(@FailureCode, 1), UpdatedAt = @Now WHERE Id = @AttemptId;
                                    INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@CbParish, @AttemptId, NULL, @CbAStatus, 5, N'Payment Declined', NULL, @Now);
                                    SELECT @CbRes = 1, @CbOut = 1;
                                END
                                ELSE
                                    SELECT @CbRes = 3, @CbOut = 3;
                            END
                            ELSE IF @CbEff = 4   -- Cancelled: the member left the page
                            BEGIN
                                IF @CbAStatus IN (1, 2, 3)
                                BEGIN
                                    UPDATE Parish.StorePaymentAttempt SET Status = 6, UpdatedAt = @Now WHERE Id = @AttemptId;
                                    INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@CbParish, @AttemptId, NULL, @CbAStatus, 6, N'Payment Cancelled', NULL, @Now);
                                    SELECT @CbRes = 1, @CbOut = 1;
                                END
                                ELSE
                                    SELECT @CbRes = 3, @CbOut = 3;
                            END
                            ELSE IF @CbEff = 3   -- Funded
                            BEGIN
                                IF @CbAStatus IN (4, 8, 9)
                                    SELECT @CbRes = 3, @CbOut = 3;   -- Funded again for the same attempt: no second payment
                                ELSE IF (@Amount IS NOT NULL AND @Amount <> @CbAAmount) OR @CbAAmount <> @CbOTotal
                                BEGIN
                                    -- the paid amount is always the amount stored on the attempt: another amount is refused and flagged, the order does not become paid
                                    UPDATE Parish.StorePaymentAttempt SET HasMismatch = 1, UpdatedAt = @Now WHERE Id = @AttemptId;
                                    SELECT @CbRes = -50, @CbOut = 4;
                                END
                                ELSE
                                BEGIN
                                    SET @CbHasPaid = CASE WHEN EXISTS (SELECT 1 FROM Parish.StorePaymentAttempt WHERE OrderId = @CbOrder AND IsExtra = 0 AND Status IN (4, 8, 9) AND Id <> @AttemptId) THEN 1 ELSE 0 END;

                                    -- can a payment for a cancelled order revive it? Only an order that EXPIRED (CancelSource 3) and only when every line still fits in the available stock
                                    DECLARE @CbRv TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, ItemId int NOT NULL, Qty int NOT NULL, Avail int NULL);
                                    IF @CbHasPaid = 0 AND @CbOStatus = 6 AND @CbOCancelSource = 3
                                    BEGIN
                                        INSERT INTO @CbRv (ItemId, Qty, Avail)
                                        SELECT ol.ItemId, ol.Quantity, i.AvailableQuantity
                                        FROM Parish.StoreOrderLine AS ol
                                        LEFT JOIN Parish.StoreItem AS i WITH (UPDLOCK, HOLDLOCK) ON i.Id = ol.ItemId AND i.ParishId = @CbParish AND i.IsDeleted = 0
                                        WHERE ol.OrderId = @CbOrder
                                        ORDER BY ol.ItemId;
                                    END;

                                    IF @CbHasPaid = 0 AND (@CbOStatus = 12 OR (@CbOStatus = 6 AND @CbOCancelSource = 3 AND NOT EXISTS (SELECT 1 FROM @CbRv WHERE Avail IS NULL OR Qty > Avail)))
                                    BEGIN
                                        -- THE payment of the order: the attempt is Paid, the order is paid (a new order, or an expired one that is revived), the stock stays reserved, nothing is deducted
                                        UPDATE Parish.StorePaymentAttempt SET Status = 4, PaidAt = @Now, UpdatedAt = @Now, FailureCode = NULL WHERE Id = @AttemptId;
                                        INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                                        VALUES (@CbParish, @AttemptId, NULL, @CbAStatus, 4, CASE WHEN @CbOStatus = 12 THEN N'Paid Online' ELSE N'Paid After Expiry' END, NULL, @Now);

                                        INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                                        SELECT @CbParish, a.Id, NULL, a.Status, 6, N'Another Attempt Was Paid', NULL, @Now FROM Parish.StorePaymentAttempt AS a WHERE a.OrderId = @CbOrder AND a.Id <> @AttemptId AND a.Status IN (1, 2, 3);
                                        UPDATE Parish.StorePaymentAttempt SET Status = 6, UpdatedAt = @Now WHERE OrderId = @CbOrder AND Id <> @AttemptId AND Status IN (1, 2, 3);

                                        IF @CbOStatus = 6
                                        BEGIN
                                            INSERT INTO Parish.StoreReservation (ParishId, OrderId, OrderLineId, ItemId, Quantity, Status, ExpiresAt, CreatedAt)
                                            SELECT @CbParish, @CbOrder, ol.Id, ol.ItemId, ol.Quantity, 1, @Far, @Now FROM Parish.StoreOrderLine AS ol WHERE ol.OrderId = @CbOrder;

                                            UPDATE i SET ReservedQuantity = i.ReservedQuantity + c.Qty
                                            FROM Parish.StoreItem AS i INNER JOIN @CbRv AS c ON c.ItemId = i.Id WHERE i.ParishId = @CbParish;

                                            UPDATE Parish.StoreOrder SET CancelSource = NULL, CancelReason = NULL WHERE Id = @CbOrder;
                                            SET @CbRevived = 1;
                                        END
                                        ELSE
                                            UPDATE Parish.StoreReservation SET ExpiresAt = @Far WHERE OrderId = @CbOrder AND Status = 1;

                                        UPDATE Parish.StoreOrder SET Status = 1, PaymentStatus = 2, PaidAt = @Now, PaidAmount = @CbAAmount, ExpiresAt = @Far, UpdatedAt = @Now WHERE Id = @CbOrder;

                                        INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                                        VALUES (@CbOrder, @CbParish, @CbOStatus, 1, CASE WHEN @CbRevived = 1 THEN N'Paid After Expiry' ELSE N'Paid Online' END, NULL, @Now);

                                        IF EXISTS (SELECT 1 FROM Parish.StoreDelivery WHERE OrderId = @CbOrder)
                                            INSERT INTO Parish.StoreDeliveryHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                                            VALUES (@CbOrder, @CbParish, @CbOStatus, 1, CASE WHEN @CbRevived = 1 THEN N'Paid After Expiry' ELSE N'Paid Online' END, NULL, @Now);

                                        SELECT @CbMarked = 1, @CbRes = 1, @CbOut = 1;
                                    END
                                    ELSE
                                    BEGIN
                                        -- not the payment of a live order: a second payment of a paid order (a double payment) or a payment for an order that cannot be revived (a late payment). The attempt is recorded Paid
                                        -- but extra, and a full refund is requested at once; the office sees it in the queue.
                                        UPDATE Parish.StorePaymentAttempt SET Status = 4, IsExtra = 1, PaidAt = @Now, UpdatedAt = @Now, FailureCode = NULL WHERE Id = @AttemptId;
                                        SET @CbKind = CASE WHEN @CbHasPaid = 1 THEN 3 ELSE 4 END;
                                        INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                                        VALUES (@CbParish, @AttemptId, NULL, @CbAStatus, 4, CASE WHEN @CbKind = 3 THEN N'Paid Again: Double Payment' ELSE N'Paid After The Order Was Closed' END, NULL, @Now);

                                        SELECT @CbKey = N'FUNDED-' + CAST(@AttemptId AS nvarchar(20)), @CbReasonText = CASE WHEN @CbKind = 3 THEN N'Double Payment' ELSE N'Order No Longer Available' END;

                                        EXEC Parish.usp_StorePayment_RefundCreate @AttemptId = @AttemptId, @ReturnId = NULL, @Kind = @CbKind, @Amount = NULL,
                                             @Reason = @CbReasonText, @ApprovedBy = NULL,
                                             @IdempotencyKey = @CbKey, @ManualOnly = 0, @RefundId = @CbRefund OUTPUT, @Result = @CbR OUTPUT, @Replayed = @CbRep OUTPUT;

                                        IF @CbR = 1
                                            SELECT @CbRefundAmount = Amount FROM Parish.StorePaymentRefund WHERE Id = @CbRefund;

                                        SELECT @CbRes = 1, @CbOut = 1;
                                    END;
                                END;
                            END
                            ELSE IF @CbEff = 5   -- Reversal: closes a refund that is waiting, else the payment was reversed outside the store (a refund in the provider's admin, a charge back)
                            BEGIN
                                SELECT TOP (1) @CbOpenRefund = Id, @CbOpenRefundAmount = Amount
                                FROM Parish.StorePaymentRefund
                                WHERE AttemptId = @AttemptId AND Status IN (1, 2, 4, 5) AND (@Amount IS NULL OR Amount = @Amount)
                                ORDER BY Id;

                                IF @CbOpenRefund IS NOT NULL AND @CbAStatus IN (4, 9, 8)
                                BEGIN
                                    EXEC Parish.usp_StorePayment_RefundDone @RefundId = @CbOpenRefund, @GatewayRefundReference = NULL, @UserId = NULL, @Note = N'Refund Done: Confirmed By The Provider', @Result = @CbR OUTPUT;
                                    SELECT @CbRes = 1, @CbOut = 1;
                                END
                                ELSE IF @CbAStatus IN (4, 9)
                                BEGIN
                                    IF @Amount IS NOT NULL AND @Amount <> @CbAAmount
                                    BEGIN
                                        UPDATE Parish.StorePaymentAttempt SET HasMismatch = 1, UpdatedAt = @Now WHERE Id = @AttemptId;
                                        SELECT @CbRes = 3, @CbOut = 3;
                                    END
                                    ELSE
                                    BEGIN
                                        UPDATE Parish.StorePaymentAttempt SET Status = 8, UpdatedAt = @Now WHERE Id = @AttemptId;
                                        INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@CbParish, @AttemptId, NULL, @CbAStatus, 8, N'Payment Reversed By The Provider', NULL, @Now);

                                        IF @CbAExtra = 0
                                            UPDATE Parish.StoreOrder SET PaymentStatus = 4, UpdatedAt = @Now WHERE Id = @CbOrder AND PaymentStatus IN (2, 3);

                                        SELECT @CbRes = 1, @CbOut = 1;
                                    END;
                                END
                                ELSE
                                    SELECT @CbRes = 3, @CbOut = 3;
                            END
                            ELSE IF @CbEff = 6   -- Disputed: the order stays paid, the queue shows the dispute; the office decides
                            BEGIN
                                IF @CbAStatus = 4
                                BEGIN
                                    UPDATE Parish.StorePaymentAttempt SET Status = 9, UpdatedAt = @Now WHERE Id = @AttemptId;
                                    INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@CbParish, @AttemptId, NULL, 4, 9, N'Payment Disputed', NULL, @Now);
                                    SELECT @CbRes = 1, @CbOut = 1;
                                END
                                ELSE
                                    SELECT @CbRes = 3, @CbOut = 3;
                            END;
                        END;

                        -- the event is stored once, with its outcome (never the body: only its hash)
                        INSERT INTO Parish.StorePaymentEvent (ParishId, AttemptId, GatewayReference, GatewayStatus, EventKey, BodyHash, Amount, Outcome, ReceivedAt, ReceivedCount, LastReceivedAt)
                        VALUES (@CbParish, @AttemptId, @GatewayReference, @GatewayStatus, @EventKey, @BodyHash, @Amount, @CbOut, @Now, 1, @Now);
                    END;

                    IF @CbOwn = 1 COMMIT TRANSACTION;
                END TRY
                BEGIN CATCH
                    IF @CbOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                    ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StorePaymentCallbackSave;
                    THROW;
                END CATCH;
            END;
        END;

        SELECT @CbRes AS Result, CASE WHEN @CbParish IS NOT NULL AND @CbRes <> -11 THEN @CbOut END AS Outcome, CASE WHEN @CbParish IS NOT NULL THEN @AttemptId END AS AttemptId, @CbOrder AS OrderId, @CbParish AS ParishId, @CbONumber AS OrderNumber,
               CASE WHEN @CbOMember IS NOT NULL THEN (SELECT UserId FROM Parish.Member WHERE Id = @CbOMember) END AS MemberUserId,
               (SELECT Status FROM Parish.StorePaymentAttempt WHERE Id = @AttemptId AND @CbParish IS NOT NULL) AS AttemptStatus,
               (SELECT Status FROM Parish.StoreOrder WHERE Id = @CbOrder) AS OrderStatus, (SELECT PaymentStatus FROM Parish.StoreOrder WHERE Id = @CbOrder) AS PaymentStatus,
               @CbMarked AS MarkedPaid, @CbRevived AS Revived, @CbRefund AS RefundId, @CbRefundAmount AS RefundAmount;
    END
    ELSE IF @ActionId = 7   -- the payment status of an order (member, own order; no gateway data)
    BEGIN
        DECLARE @MyMember int, @MyOrder bigint;

        SELECT TOP (1) @MyMember = m.Id FROM Parish.Member AS m WHERE m.ParishId = @ParishId AND m.UserId = @UserId AND m.IsDeleted = 0 ORDER BY m.Id;

        SELECT @MyOrder = o.Id FROM Parish.StoreOrder AS o
        WHERE o.Id = @OrderId AND o.ParishId = @ParishId AND o.MemberId = @MyMember
          AND (@AttemptId IS NULL OR EXISTS (SELECT 1 FROM Parish.StorePaymentAttempt AS a WHERE a.Id = @AttemptId AND a.OrderId = o.Id));

        SELECT o.Id AS OrderId, o.OrderNumber, o.Status AS OrderStatus,
               CHOOSE(o.Status, N'New', N'Confirmed', N'Packed', N'Ready For Pickup', N'Completed', N'Cancelled', N'Shipped', N'Out For Delivery', N'Delivered', N'Delivery Failed', N'Returned To Parish', N'Awaiting Payment') AS StatusName,
               o.PaymentMode, o.PaymentStatus, CHOOSE(o.PaymentStatus + 1, N'Not Applicable', N'Awaiting Payment', N'Paid', N'Partially Refunded', N'Refunded') AS PaymentStatusName,
               o.Total AS Amount, o.Currency, o.PaidAt, CASE WHEN o.Status = 12 THEN o.ExpiresAt END AS HoldEndsAt,
               CAST(CASE WHEN o.Status = 12 AND o.ExpiresAt > @Now AND NOT EXISTS (SELECT 1 FROM Parish.StorePaymentAttempt AS p WHERE p.OrderId = o.Id AND p.Status = 3) THEN 1 ELSE 0 END AS bit) AS CanRetry,
               (SELECT COUNT(1) FROM Parish.StorePaymentAttempt AS a WHERE a.OrderId = o.Id AND a.IsExtra = 0) AS AttemptCount,
               la.Status AS LatestAttemptStatus, la.FailureCode AS LatestFailureCode,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.StorePaymentAttempt AS p WHERE p.OrderId = o.Id AND p.Status = 3) THEN 1 ELSE 0 END AS bit) AS IsBeingConfirmed,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.StorePaymentRefund AS r WHERE r.OrderId = o.Id AND r.Status IN (1, 2, 5)) THEN 1 ELSE 0 END AS bit) AS RefundPending
        FROM Parish.StoreOrder AS o
        OUTER APPLY (SELECT TOP (1) a.Status, a.FailureCode FROM Parish.StorePaymentAttempt AS a WHERE a.OrderId = o.Id AND a.IsExtra = 0 ORDER BY a.Id DESC) AS la
        WHERE o.Id = @MyOrder;
    END
    ELSE IF @ActionId = 8   -- the payments queue: one page, the total count, then the cards
    BEGIN
        DECLARE @QFromDate datetime2(3) = CASE WHEN @DateFrom IS NULL THEN NULL ELSE CAST(@DateFrom AS datetime2(3)) END;
        DECLARE @QToExclusive datetime2(3) = CASE WHEN @DateTo IS NULL THEN NULL ELSE CAST(DATEADD(DAY, 1, @DateTo) AS datetime2(3)) END;
        DECLARE @QMode tinyint = CASE WHEN @Search IS NULL THEN 0 WHEN @Search LIKE N'[Oo]-%' THEN 1 WHEN @Search LIKE N'[Pp][Aa]-%' THEN 2 ELSE 3 END;   -- order number, payment number or member name: three seekable searches, never one OR across all
        DECLARE @Page8 TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, AttemptId int NOT NULL);

        INSERT INTO @Page8 (AttemptId)
        SELECT a.Id
        FROM Parish.StorePaymentAttempt AS a
        INNER JOIN Parish.StoreOrder AS o ON o.Id = a.OrderId
        INNER JOIN Parish.Member AS m ON m.Id = a.MemberId
        WHERE a.ParishId = @ParishId
          AND (@AttemptStatus IS NULL OR a.Status = @AttemptStatus)
          AND (@QFromDate IS NULL OR a.CreatedAt >= @QFromDate)
          AND (@QToExclusive IS NULL OR a.CreatedAt < @QToExclusive)
          AND (@QMode = 0 OR (@QMode = 1 AND o.OrderNumber LIKE @Search + N'%') OR (@QMode = 2 AND a.PaymentNumber LIKE @Search + N'%') OR (@QMode = 3 AND (m.FirstName LIKE @Search + N'%' OR m.LastName LIKE @Search + N'%')))
        ORDER BY CASE WHEN @SortBy = N'amount' AND @SortDescending = 1 THEN a.Amount END DESC,
                 CASE WHEN @SortBy = N'amount' AND @SortDescending = 0 THEN a.Amount END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN a.Status END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN a.Status END ASC,
                 CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN a.Id END ASC,
                 a.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT a.Id AS AttemptId, a.PaymentNumber, a.OrderId, o.OrderNumber, a.MemberId, LEFT(m.FirstName + N' ' + m.LastName, 150) AS MemberName, a.Amount, a.Currency, a.Status,
               CHOOSE(a.Status, N'Created', N'Redirected', N'Processing', N'Paid', N'Failed', N'Cancelled', N'Expired', N'Reversed', N'Disputed') AS StatusName,
               a.FailureCode, a.IsExtra, a.HasMismatch, a.CreatedAt, a.UpdatedAt, a.PaidAt, ISNULL(rf.RefundedAmount, 0) AS RefundedAmount, ISNULL(rf.OpenRefunds, 0) AS OpenRefundCount
        FROM @Page8 AS p
        INNER JOIN Parish.StorePaymentAttempt AS a ON a.Id = p.AttemptId
        INNER JOIN Parish.StoreOrder AS o ON o.Id = a.OrderId
        INNER JOIN Parish.Member AS m ON m.Id = a.MemberId
        OUTER APPLY (SELECT SUM(CASE WHEN r.Status = 3 THEN r.Amount END) AS RefundedAmount, SUM(CASE WHEN r.Status IN (1, 2, 5) THEN 1 ELSE 0 END) AS OpenRefunds FROM Parish.StorePaymentRefund AS r WHERE r.AttemptId = a.Id) AS rf
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StorePaymentAttempt AS a
        INNER JOIN Parish.StoreOrder AS o ON o.Id = a.OrderId
        INNER JOIN Parish.Member AS m ON m.Id = a.MemberId
        WHERE a.ParishId = @ParishId
          AND (@AttemptStatus IS NULL OR a.Status = @AttemptStatus)
          AND (@QFromDate IS NULL OR a.CreatedAt >= @QFromDate)
          AND (@QToExclusive IS NULL OR a.CreatedAt < @QToExclusive)
          AND (@QMode = 0 OR (@QMode = 1 AND o.OrderNumber LIKE @Search + N'%') OR (@QMode = 2 AND a.PaymentNumber LIKE @Search + N'%') OR (@QMode = 3 AND (m.FirstName LIKE @Search + N'%' OR m.LastName LIKE @Search + N'%')))
        OPTION (RECOMPILE);

        SELECT ISNULL(SUM(CASE WHEN g.Status IN (1, 2, 3) THEN g.Cnt END), 0) AS AwaitingCount, ISNULL(MAX(CASE WHEN g.Status = 4 THEN g.Cnt END), 0) AS PaidCount,
               ISNULL(MAX(CASE WHEN g.Status = 5 THEN g.Cnt END), 0) AS FailedCount, ISNULL(MAX(CASE WHEN g.Status = 8 THEN g.Cnt END), 0) AS ReversedCount,
               ISNULL(MAX(CASE WHEN g.Status = 9 THEN g.Cnt END), 0) AS DisputedCount,
               (SELECT COUNT(1) FROM Parish.StorePaymentRefund AS r WHERE r.ParishId = @ParishId AND r.Status IN (1, 2)) AS RefundPendingCount,
               (SELECT COUNT(1) FROM Parish.StorePaymentRefund AS r WHERE r.ParishId = @ParishId AND r.Status = 5) AS ManualPendingCount
        FROM (SELECT a.Status, COUNT(1) AS Cnt FROM Parish.StorePaymentAttempt AS a WHERE a.ParishId = @ParishId GROUP BY a.Status) AS g;
    END
    ELSE IF @ActionId = 9   -- get one payment: header, events (no body), refunds, history
    BEGIN
        DECLARE @GetAttempt int = (SELECT TOP (1) a.Id FROM Parish.StorePaymentAttempt AS a WHERE a.Id = @AttemptId AND a.ParishId = @ParishId);

        SELECT a.Id AS AttemptId, a.PaymentNumber, a.OrderId, o.OrderNumber, o.Status AS OrderStatus, o.PaymentStatus AS OrderPaymentStatus, o.Total AS OrderTotal, a.MemberId, LEFT(m.FirstName + N' ' + m.LastName, 150) AS MemberName,
               a.Amount, a.Currency, a.Status, CHOOSE(a.Status, N'Created', N'Redirected', N'Processing', N'Paid', N'Failed', N'Cancelled', N'Expired', N'Reversed', N'Disputed') AS StatusName,
               a.GatewayReference, a.AccountType, a.FailureCode, a.PageExpiresAt, a.IsExtra, a.HasMismatch, a.CreatedAt, a.UpdatedAt, a.PaidAt,
               ISNULL((SELECT SUM(r.Amount) FROM Parish.StorePaymentRefund AS r WHERE r.AttemptId = a.Id AND r.Status = 3), 0) AS RefundedAmount,
               a.Amount - ISNULL((SELECT SUM(r.Amount) FROM Parish.StorePaymentRefund AS r WHERE r.AttemptId = a.Id AND r.Status <> 4), 0) AS RefundableAmount
        FROM Parish.StorePaymentAttempt AS a
        INNER JOIN Parish.StoreOrder AS o ON o.Id = a.OrderId
        INNER JOIN Parish.Member AS m ON m.Id = a.MemberId
        WHERE a.Id = @GetAttempt;

        SELECT e.Id AS EventId, e.GatewayStatus, CHOOSE(e.GatewayStatus + 1, N'New', N'Processing', N'Rejected', N'Funded', N'Cancelled', N'Reversal', N'Disputed', N'Pending') AS GatewayStatusName,
               e.Outcome, CHOOSE(e.Outcome, N'Applied', N'Duplicate', N'Ignored', N'Refused') AS OutcomeName, e.Amount, e.ReceivedAt, e.ReceivedCount, e.LastReceivedAt
        FROM Parish.StorePaymentEvent AS e
        WHERE e.AttemptId = @GetAttempt
        ORDER BY e.Id;

        SELECT r.Id AS RefundId, r.RefundNumber, r.ReturnId, r.Amount, r.Reason, r.Kind, CHOOSE(r.Kind, N'Cancelled Order', N'Return', N'Double Payment', N'Late Payment') AS KindName, r.Status,
               CHOOSE(r.Status, N'Requested', N'Sent', N'Done', N'Failed', N'Manual Pending') AS StatusName, r.GatewayRefundReference, r.FailureCode, r.AttemptCount, r.NextRetryAt, r.ApprovedBy,
               NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS ApprovedByName, r.CreatedAt, r.UpdatedAt, r.DoneAt
        FROM Parish.StorePaymentRefund AS r
        LEFT JOIN dbo.UserDetails AS u ON u.Id = r.ApprovedBy
        WHERE r.AttemptId = @GetAttempt
        ORDER BY r.Id;

        SELECT h.Id AS HistoryId, h.RefundId, h.FromStatus, h.ToStatus, h.Note, h.ChangedBy, h.ChangedAt
        FROM Parish.StorePaymentHistory AS h
        WHERE h.AttemptId = @GetAttempt
        ORDER BY h.Id;
    END
    ELSE IF @ActionId = 10  -- the job step: expire stale attempts, then list the refunds to send or retry
    BEGIN
        DECLARE @Limit int = CASE WHEN @Batch IS NULL OR @Batch < 1 THEN 200 WHEN @Batch > 1000 THEN 1000 ELSE @Batch END;
        DECLARE @JobOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
        DECLARE @Due TABLE (AttemptId int NOT NULL PRIMARY KEY, FromStatus tinyint NOT NULL);
        DECLARE @Out TABLE (AttemptId int NOT NULL PRIMARY KEY, ParishId int NOT NULL, OrderId bigint NOT NULL);

        BEGIN TRY
            IF @JobOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StorePaymentExpireSave;

            -- READPAST skips the attempts another instance of the job (or a callback) holds: the job takes no order lock and waits for nothing.
            -- A page that was never opened or whose token ended (Created, Redirected) and a Processing attempt that has had no news for 60 minutes (MattMoney retries for about 45 minutes).
            INSERT INTO @Due (AttemptId, FromStatus)
            SELECT TOP (@Limit) a.Id, a.Status
            FROM Parish.StorePaymentAttempt AS a WITH (UPDLOCK, READPAST)
            WHERE a.Status IN (1, 2) AND a.PageExpiresAt <= @Now AND (@ParishId IS NULL OR a.ParishId = @ParishId)
            ORDER BY a.PageExpiresAt, a.Id;

            INSERT INTO @Due (AttemptId, FromStatus)
            SELECT TOP (@Limit) a.Id, a.Status
            FROM Parish.StorePaymentAttempt AS a WITH (UPDLOCK, READPAST)
            WHERE a.Status = 3 AND a.UpdatedAt <= DATEADD(MINUTE, -60, @Now) AND (@ParishId IS NULL OR a.ParishId = @ParishId)
              AND NOT EXISTS (SELECT 1 FROM @Due AS d WHERE d.AttemptId = a.Id)
            ORDER BY a.UpdatedAt, a.Id;

            UPDATE a SET Status = 7, UpdatedAt = @Now
            OUTPUT inserted.Id, inserted.ParishId, inserted.OrderId INTO @Out (AttemptId, ParishId, OrderId)
            FROM Parish.StorePaymentAttempt AS a
            INNER JOIN @Due AS d ON d.AttemptId = a.Id
            WHERE a.Status IN (1, 2, 3);

            INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
            SELECT o.ParishId, o.AttemptId, NULL, d.FromStatus, 7, N'Payment Attempt Expired', NULL, @Now
            FROM @Out AS o INNER JOIN @Due AS d ON d.AttemptId = o.AttemptId;

            IF @JobOwn = 1 COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @JobOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StorePaymentExpireSave;
            THROW;
        END CATCH;

        SELECT COUNT(1) AS Expired FROM @Out;

        SELECT AttemptId, ParishId, OrderId FROM @Out ORDER BY AttemptId;

        -- the refunds to send (Requested, a minute after they were created) or to send again (Sent, with the back-off of action 12)
        SELECT TOP (@Limit) r.Id AS RefundId, r.ParishId, r.AttemptId, r.OrderId, r.Amount, a.Currency, a.GatewayReference, r.AttemptCount, r.IdempotencyKey
        FROM Parish.StorePaymentRefund AS r
        INNER JOIN Parish.StorePaymentAttempt AS a ON a.Id = r.AttemptId
        WHERE r.Status IN (1, 2) AND r.NextRetryAt <= @Now AND (@ParishId IS NULL OR r.ParishId = @ParishId)
        ORDER BY r.NextRetryAt, r.Id;
    END
    ELSE IF @ActionId = 11  -- request a refund: of a return, or of a cancelled paid order (a cancel creates its refund by itself); the approver is the caller
    BEGIN
        DECLARE @RqRes int = 0, @RqOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END, @RqAttempt int, @RqOrder bigint, @RqKind tinyint, @RqRefund bigint, @RqRep bit = 0, @RqOStatus tinyint, @RqOPay tinyint, @RqRetAmount decimal(18, 2), @RqSale bigint;

        IF @IdempotencyKey IS NULL OR (@OrderId IS NULL AND @ReturnId IS NULL) OR (@Amount IS NOT NULL AND (@Amount <= 0 OR @Amount > 99999999.99))
            SET @RqRes = -11;
        ELSE IF @Reason IS NULL
            SET @RqRes = -13;
        ELSE
        BEGIN
            IF @ReturnId IS NOT NULL
            BEGIN
                SELECT @RqSale = r.SaleId, @RqRetAmount = r.RefundAmount FROM Parish.StoreReturn AS r WHERE r.Id = @ReturnId AND r.ParishId = @ParishId;
                SELECT @RqOrder = s.OrderId FROM Parish.StoreSale AS s WHERE s.Id = @RqSale AND s.ParishId = @ParishId;
                SET @RqKind = 2;
            END
            ELSE
                SELECT @RqOrder = @OrderId, @RqKind = 1;

            IF @RqOrder IS NULL
                SET @RqRes = 0;
            ELSE
            BEGIN
                BEGIN TRY
                    IF @RqOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StorePaymentRefundSave;

                    SELECT @RqOStatus = Status, @RqOPay = PaymentStatus FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK) WHERE Id = @RqOrder AND ParishId = @ParishId;
                    SELECT TOP (1) @RqAttempt = a.Id FROM Parish.StorePaymentAttempt AS a WHERE a.OrderId = @RqOrder AND a.IsExtra = 0 AND a.Status IN (4, 8, 9) ORDER BY a.Id;

                    IF @RqOStatus IS NULL
                        SET @RqRes = 0;
                    ELSE IF @RqAttempt IS NULL OR @RqOPay NOT IN (2, 3)
                        SET @RqRes = -48;
                    ELSE IF @RqKind = 1 AND @RqOStatus <> 6
                        SET @RqRes = -36;   -- a paid order that is not cancelled is refunded by cancelling it (or by a return after hand-over)
                    ELSE IF @RqKind = 2 AND @Amount IS NOT NULL AND @Amount > @RqRetAmount
                        SET @RqRes = -51;
                    ELSE
                    BEGIN
                        EXEC Parish.usp_StorePayment_RefundCreate @AttemptId = @RqAttempt, @ReturnId = @ReturnId, @Kind = @RqKind, @Amount = @Amount, @Reason = @Reason, @ApprovedBy = @UserId,
                             @IdempotencyKey = @IdempotencyKey, @ManualOnly = @ManualOnly, @RefundId = @RqRefund OUTPUT, @Result = @RqRes OUTPUT, @Replayed = @RqRep OUTPUT;
                    END;

                    IF @RqOwn = 1 COMMIT TRANSACTION;
                END TRY
                BEGIN CATCH
                    IF @RqOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                    ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StorePaymentRefundSave;
                    THROW;
                END CATCH;
            END;
        END;

        SELECT @RqRes AS Result, CASE WHEN @RqRes = 1 THEN r.Id END AS RefundId, CASE WHEN @RqRes = 1 THEN r.RefundNumber END AS RefundNumber, CASE WHEN @RqRes = 1 THEN r.AttemptId END AS AttemptId,
               CASE WHEN @RqRes = 1 THEN r.OrderId END AS OrderId, CASE WHEN @RqRes = 1 THEN r.ParishId END AS ParishId, CASE WHEN @RqRes = 1 THEN r.Amount END AS Amount, CASE WHEN @RqRes = 1 THEN a.Currency END AS Currency,
               CASE WHEN @RqRes = 1 THEN a.GatewayReference END AS GatewayReference, CASE WHEN @RqRes = 1 THEN r.Status END AS Status, @RqRep AS Replayed
        FROM (SELECT 1 AS One) AS x
        LEFT JOIN Parish.StorePaymentRefund AS r ON r.Id = @RqRefund
        LEFT JOIN Parish.StorePaymentAttempt AS a ON a.Id = r.AttemptId;
    END
    ELSE IF @ActionId = 12  -- record the result of a refund: Sent (retry with back-off), Done, Failed (becomes Manual Pending) or Manual Pending
    BEGIN
        DECLARE @RrRes int = 0, @RrOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END, @RrAttempt int, @RrOrder bigint, @RrCur tinyint, @RrCount int, @RrDone int;

        IF @RefundStatus IS NULL OR @RefundStatus NOT IN (2, 3, 4, 5) OR (@FailureCode IS NOT NULL AND @FailureCode NOT BETWEEN 1 AND 4)
            SET @RrRes = -11;
        ELSE
        BEGIN
            SELECT @RrAttempt = AttemptId, @RrOrder = OrderId FROM Parish.StorePaymentRefund WHERE Id = @RefundId AND ParishId = @ParishId;

            IF @RrAttempt IS NULL
                SET @RrRes = 0;
            ELSE
            BEGIN
                BEGIN TRY
                    IF @RrOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StorePaymentRefundResultSave;

                    -- the order row, the attempt row, then the refund row
                    SELECT @RrOrder = Id FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK) WHERE Id = @RrOrder AND ParishId = @ParishId;
                    SELECT @RrAttempt = Id FROM Parish.StorePaymentAttempt WITH (UPDLOCK, HOLDLOCK) WHERE Id = @RrAttempt;
                    SELECT @RrCur = Status, @RrCount = AttemptCount FROM Parish.StorePaymentRefund WITH (UPDLOCK, HOLDLOCK) WHERE Id = @RefundId;

                    IF @RrCur = 3
                        SET @RrRes = CASE WHEN @RefundStatus = 3 THEN 1 ELSE -36 END;
                    ELSE IF @RefundStatus = 3
                    BEGIN
                        IF @RrCur IN (1, 2, 4, 5)
                        BEGIN
                            EXEC Parish.usp_StorePayment_RefundDone @RefundId = @RefundId, @GatewayRefundReference = @GatewayRefundReference, @UserId = @UserId, @Note = NULL, @Result = @RrDone OUTPUT;
                            SET @RrRes = 1;
                        END
                        ELSE
                            SET @RrRes = -36;
                    END
                    ELSE IF @RefundStatus = 2   -- sent without an answer (a timeout or a 5xx): back-off 1 min, 10 min, 1 h, 6 h, 24 h, then Failed -> Manual Pending
                    BEGIN
                        IF @RrCur NOT IN (1, 2)
                            SET @RrRes = -36;
                        ELSE IF @RrCount >= 5
                        BEGIN
                            UPDATE Parish.StorePaymentRefund SET Status = 5, FailureCode = 3, NextRetryAt = NULL, UpdatedAt = @Now WHERE Id = @RefundId;
                            INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                            VALUES (@ParishId, @RrAttempt, @RefundId, @RrCur, 4, N'Refund Failed: Retries Exhausted', @UserId, @Now), (@ParishId, @RrAttempt, @RefundId, 4, 5, N'Manual Refund Needed', @UserId, @Now);
                            SET @RrRes = 1;
                        END
                        ELSE
                        BEGIN
                            UPDATE Parish.StorePaymentRefund
                            SET Status = 2, AttemptCount = AttemptCount + 1, NextRetryAt = DATEADD(MINUTE, CHOOSE(@RrCount + 1, 1, 10, 60, 360, 1440), @Now), UpdatedAt = @Now
                            WHERE Id = @RefundId;
                            IF @RrCur <> 2
                                INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@ParishId, @RrAttempt, @RefundId, @RrCur, 2, N'Refund Sent', @UserId, @Now);
                            SET @RrRes = 1;
                        END;
                    END
                    ELSE IF @RefundStatus = 4   -- declined by the provider: Failed, and at once Manual Pending (the office refunds in the provider's admin and closes it with action 14)
                    BEGIN
                        IF @RrCur NOT IN (1, 2)
                            SET @RrRes = -36;
                        ELSE
                        BEGIN
                            UPDATE Parish.StorePaymentRefund SET Status = 5, FailureCode = ISNULL(@FailureCode, 2), NextRetryAt = NULL, UpdatedAt = @Now WHERE Id = @RefundId;
                            INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt)
                            VALUES (@ParishId, @RrAttempt, @RefundId, @RrCur, 4, N'Refund Failed', @UserId, @Now), (@ParishId, @RrAttempt, @RefundId, 4, 5, N'Manual Refund Needed', @UserId, @Now);
                            SET @RrRes = 1;
                        END;
                    END
                    ELSE   -- 5 Manual Pending (no refund API, or the office decides to refund by hand)
                    BEGIN
                        IF @RrCur NOT IN (1, 2, 4)
                            SET @RrRes = CASE WHEN @RrCur = 5 THEN 1 ELSE -36 END;
                        ELSE
                        BEGIN
                            UPDATE Parish.StorePaymentRefund SET Status = 5, FailureCode = ISNULL(@FailureCode, 4), NextRetryAt = NULL, UpdatedAt = @Now WHERE Id = @RefundId;
                            INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedBy, ChangedAt) VALUES (@ParishId, @RrAttempt, @RefundId, @RrCur, 5, N'Manual Refund Needed', @UserId, @Now);
                            SET @RrRes = 1;
                        END;
                    END;

                    IF @RrOwn = 1 COMMIT TRANSACTION;
                END TRY
                BEGIN CATCH
                    IF @RrOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                    ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StorePaymentRefundResultSave;
                    THROW;
                END CATCH;
            END;
        END;

        SELECT @RrRes AS Result, CASE WHEN @RrRes = 1 THEN r.Id END AS RefundId, CASE WHEN @RrRes = 1 THEN r.Status END AS Status, CASE WHEN @RrRes = 1 THEN r.AttemptId END AS AttemptId,
               CASE WHEN @RrRes = 1 THEN r.OrderId END AS OrderId, CASE WHEN @RrRes = 1 THEN o.PaymentStatus END AS PaymentStatus, CASE WHEN @RrRes = 1 THEN a.Status END AS AttemptStatus
        FROM (SELECT 1 AS One) AS x
        LEFT JOIN Parish.StorePaymentRefund AS r ON r.Id = @RefundId AND @RrRes = 1
        LEFT JOIN Parish.StoreOrder AS o ON o.Id = r.OrderId
        LEFT JOIN Parish.StorePaymentAttempt AS a ON a.Id = r.AttemptId;
    END
    ELSE IF @ActionId = 13  -- the payments report by UTC day: paid, refunded, net and failed; then the totals row (at most 366 days)
    BEGIN
        DECLARE @RpTo date = ISNULL(@DateTo, CAST(@Now AS date));
        DECLARE @RpFrom date = ISNULL(@DateFrom, DATEADD(DAY, -30, @RpTo));
        IF @RpFrom < DATEADD(DAY, -365, @RpTo) SET @RpFrom = DATEADD(DAY, -365, @RpTo);
        DECLARE @RpFromT datetime2(3) = CAST(@RpFrom AS datetime2(3)), @RpToT datetime2(3) = CAST(DATEADD(DAY, 1, @RpTo) AS datetime2(3));
        DECLARE @Rep TABLE (Day date NOT NULL PRIMARY KEY, PaidCount int NOT NULL, PaidAmount decimal(18, 2) NOT NULL, RefundedCount int NOT NULL, RefundedAmount decimal(18, 2) NOT NULL, FailedCount int NOT NULL);

        INSERT INTO @Rep (Day, PaidCount, PaidAmount, RefundedCount, RefundedAmount, FailedCount)
        SELECT d.Day, SUM(d.PaidCount), SUM(d.PaidAmount), SUM(d.RefundedCount), SUM(d.RefundedAmount), SUM(d.FailedCount)
        FROM (SELECT CAST(a.PaidAt AS date) AS Day, 1 AS PaidCount, a.Amount AS PaidAmount, 0 AS RefundedCount, CAST(0 AS decimal(18, 2)) AS RefundedAmount, 0 AS FailedCount
              FROM Parish.StorePaymentAttempt AS a WHERE a.ParishId = @ParishId AND a.Status IN (4, 8, 9) AND a.PaidAt >= @RpFromT AND a.PaidAt < @RpToT
              UNION ALL
              SELECT CAST(r.DoneAt AS date), 0, CAST(0 AS decimal(18, 2)), 1, r.Amount, 0
              FROM Parish.StorePaymentRefund AS r WHERE r.ParishId = @ParishId AND r.Status = 3 AND r.DoneAt >= @RpFromT AND r.DoneAt < @RpToT
              UNION ALL
              SELECT CAST(a.UpdatedAt AS date), 0, CAST(0 AS decimal(18, 2)), 0, CAST(0 AS decimal(18, 2)), 1
              FROM Parish.StorePaymentAttempt AS a WHERE a.ParishId = @ParishId AND a.Status = 5 AND a.UpdatedAt >= @RpFromT AND a.UpdatedAt < @RpToT) AS d
        GROUP BY d.Day;

        SELECT Day, PaidCount, PaidAmount, RefundedCount, RefundedAmount, PaidAmount - RefundedAmount AS NetAmount, FailedCount FROM @Rep ORDER BY Day DESC;

        SELECT ISNULL(SUM(PaidCount), 0) AS PaidCount, ISNULL(SUM(PaidAmount), 0) AS PaidAmount, ISNULL(SUM(RefundedCount), 0) AS RefundedCount, ISNULL(SUM(RefundedAmount), 0) AS RefundedAmount,
               ISNULL(SUM(PaidAmount) - SUM(RefundedAmount), 0) AS NetAmount, ISNULL(SUM(FailedCount), 0) AS FailedCount
        FROM @Rep;
    END
    ELSE IF @ActionId = 14  -- mark a manual refund done: the office refunded in the provider's admin and types the reference
    BEGIN
        DECLARE @MdRes int = 0, @MdOwn bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END, @MdAttempt int, @MdOrder bigint, @MdCur tinyint, @MdDone int;

        IF @GatewayRefundReference IS NULL OR LEN(@GatewayRefundReference) > 100
            SET @MdRes = -11;
        ELSE IF Parish.fn_StoreLooksLikeCardNumber(@GatewayRefundReference) = 1
            SET @MdRes = -30;
        ELSE
        BEGIN
            SELECT @MdAttempt = AttemptId, @MdOrder = OrderId FROM Parish.StorePaymentRefund WHERE Id = @RefundId AND ParishId = @ParishId;

            IF @MdAttempt IS NULL
                SET @MdRes = 0;
            ELSE
            BEGIN
                BEGIN TRY
                    IF @MdOwn = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION StorePaymentManualDoneSave;

                    SELECT @MdOrder = Id FROM Parish.StoreOrder WITH (UPDLOCK, HOLDLOCK) WHERE Id = @MdOrder AND ParishId = @ParishId;
                    SELECT @MdAttempt = Id FROM Parish.StorePaymentAttempt WITH (UPDLOCK, HOLDLOCK) WHERE Id = @MdAttempt;
                    SELECT @MdCur = Status FROM Parish.StorePaymentRefund WITH (UPDLOCK, HOLDLOCK) WHERE Id = @RefundId;

                    IF @MdCur NOT IN (4, 5)
                        SET @MdRes = -36;   -- only a refund that failed or waits for a manual refund is closed by hand
                    ELSE
                    BEGIN
                        EXEC Parish.usp_StorePayment_RefundDone @RefundId = @RefundId, @GatewayRefundReference = @GatewayRefundReference, @UserId = @UserId, @Note = N'Refund Done Manually', @Result = @MdDone OUTPUT;
                        SET @MdRes = 1;
                    END;

                    IF @MdOwn = 1 COMMIT TRANSACTION;
                END TRY
                BEGIN CATCH
                    IF @MdOwn = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                    ELSE IF XACT_STATE() = 1 ROLLBACK TRANSACTION StorePaymentManualDoneSave;
                    THROW;
                END CATCH;
            END;
        END;

        SELECT @MdRes AS Result, CASE WHEN @MdRes = 1 THEN r.Id END AS RefundId, CASE WHEN @MdRes = 1 THEN r.Status END AS Status, CASE WHEN @MdRes = 1 THEN r.AttemptId END AS AttemptId,
               CASE WHEN @MdRes = 1 THEN r.OrderId END AS OrderId, CASE WHEN @MdRes = 1 THEN o.PaymentStatus END AS PaymentStatus, CASE WHEN @MdRes = 1 THEN a.Status END AS AttemptStatus
        FROM (SELECT 1 AS One) AS x
        LEFT JOIN Parish.StorePaymentRefund AS r ON r.Id = @RefundId AND @MdRes = 1
        LEFT JOIN Parish.StoreOrder AS o ON o.Id = r.OrderId
        LEFT JOIN Parish.StorePaymentAttempt AS a ON a.Id = r.AttemptId;
    END
    ELSE IF @ActionId = 15  -- the refunds of an order or of a return that wait to be sent (Requested or Sent): the service reads them after the commit of a cancel or a return and sends them
    BEGIN
        SELECT r.Id AS RefundId, r.ParishId, r.AttemptId, r.OrderId, r.ReturnId, r.Amount, a.Currency, a.GatewayReference, r.AttemptCount, r.IdempotencyKey, r.Status
        FROM Parish.StorePaymentRefund AS r
        INNER JOIN Parish.StorePaymentAttempt AS a ON a.Id = r.AttemptId
        WHERE r.ParishId = @ParishId AND r.Status IN (1, 2)
          AND ((@OrderId IS NOT NULL AND r.OrderId = @OrderId) OR (@ReturnId IS NOT NULL AND r.ReturnId = @ReturnId))
        ORDER BY r.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
