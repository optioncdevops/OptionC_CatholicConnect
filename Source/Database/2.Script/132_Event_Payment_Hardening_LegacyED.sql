-- Event phase 5 (Participant Portal), the online payment of a booking, hardening after the security review of script 131 (owner request 2026-11-18).
-- ONLY FOR THE LEGACY EVENT/DONOR DATABASE optionccom_ed (same as 131, which it follows). Only the procedure Event.usp_Payment_Manage is re-created; the table is unchanged.
-- What changes:
--   * ActionId 1 (start) reuses the open Started payment of the booking when its amount is still the total of the booking, so a participant who presses Pay Now again does not add a
--     row (and the portal does not ask the provider for more tokens than needed); a Started payment of an older amount is closed as Failed and a new one is started. The read and
--     the insert are one transaction with the payments of the booking range-locked, so two starts at once cannot add two rows.
--   * ActionId 2 (complete) no longer answers "paid, booking Confirmed" when the booking cannot be confirmed: when the booking is no longer Pending Payment (Cancelled by the
--     organiser) or its event is Completed, the payment is still recorded as Succeeded (the provider took the money, the reference is kept for the organiser) but the booking is not
--     touched and the answer is the new code -25.
-- Event.usp_Payment_Manage @ActionId, in ascending order with no gaps (DefaultNumber in the repository):
--   1 = start (One)     participant @ParticipantId, booking @BookingId: one row (Result, Amount, OrgId, BookingCode); Result = the payment id (new, or the open one), or 0 not the
--                       participant's booking, -6 the event is Completed, -21 the booking does not wait for payment (it is not Pending Payment)
--   2 = complete (Two)  participant @ParticipantId, payment @PaymentId, what the provider sent back (@ProviderReference, @ResultCode, @ResultDetails, @Amount): one row (Result,
--                       BookingId); Result 1 = paid now (payment Succeeded, booking Confirmed), 2 = already Succeeded (a repeat changes nothing), 0 not the participant's payment, -22
--                       the provider reports a failure (payment Failed, booking stays Pending Payment), -23 already closed as Failed, -24 the amount is not the stored amount (payment
--                       Failed), -25 paid but the booking cannot be confirmed any more (payment Succeeded, booking unchanged)
-- Status values are named variables at the top of the procedure (no bare literals in the logic).
-- Depends on: 131. Safe to run more than once. Run with sqlcmd -I.
-- Plan: every read is a key or index seek (Event.Booking PK, Event.BookingPayment PK and IX_BookingPayment_BookingId_Id, dbo.Event PK); no list.
GO

CREATE OR ALTER PROCEDURE Event.usp_Payment_Manage
    @ActionId          int,
    @ParticipantId     int            = NULL,
    @BookingId         int            = NULL,
    @PaymentId         int            = NULL,
    @ProviderReference varchar(100)   = NULL,
    @ResultCode        int            = NULL,
    @ResultDetails     nvarchar(500)  = NULL,
    @Amount            decimal(18, 2) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PaymentStarted tinyint = 1, @PaymentSucceeded tinyint = 2, @PaymentFailed tinyint = 3, @BookingPending tinyint = 1, @BookingConfirmed tinyint = 2,
            @NotFound int = 0, @Done int = 1, @AlreadyDone int = 2, @EventCompleted int = -6, @NotPending int = -21, @ProviderFailure int = -22, @AlreadyClosed int = -23,
            @AmountMismatch int = -24, @BookingClosed int = -25;

    DECLARE @EventId int, @Status tinyint, @Total decimal(18, 2), @OrgId int, @BookingCode varchar(12), @PaymentStatus tinyint, @StoredAmount decimal(18, 2),
            @OpenId int, @OpenAmount decimal(18, 2), @Result int = @NotFound, @Now datetime2(3) = SYSUTCDATETIME();

    IF @ActionId = 1   -- start the payment of my booking
    BEGIN
        BEGIN TRANSACTION;

        SELECT @EventId = b.EventId, @Status = b.Status, @Total = b.TotalAmount, @BookingCode = b.BookingCode, @OrgId = e.OrgId
        FROM Event.Booking AS b
        INNER JOIN dbo.Event AS e ON e.Id = b.EventId
        WHERE b.Id = @BookingId AND b.ParticipantId = @ParticipantId;

        IF @EventId IS NULL
            SET @Result = @NotFound;
        ELSE IF Event.fn_EventIsCompleted(@EventId) = 1
            SET @Result = @EventCompleted;
        ELSE IF @Status <> @BookingPending OR @Total <= 0
            SET @Result = @NotPending;
        ELSE
        BEGIN
            SELECT TOP (1) @OpenId = p.Id, @OpenAmount = p.Amount
            FROM Event.BookingPayment AS p WITH (UPDLOCK, HOLDLOCK)
            WHERE p.BookingId = @BookingId AND p.Status = @PaymentStarted
            ORDER BY p.Id DESC;

            IF @OpenId IS NOT NULL AND @OpenAmount = @Total
                SET @Result = @OpenId;
            ELSE
            BEGIN
                UPDATE Event.BookingPayment SET Status = @PaymentFailed, CompletedAt = @Now WHERE BookingId = @BookingId AND Status = @PaymentStarted;
                INSERT INTO Event.BookingPayment (BookingId, ParticipantId, Amount) VALUES (@BookingId, @ParticipantId, @Total);
                SET @Result = SCOPE_IDENTITY();
            END
        END

        COMMIT TRANSACTION;

        SELECT @Result AS Result, ISNULL(@Total, 0) AS Amount, ISNULL(@OrgId, 0) AS OrgId, ISNULL(@BookingCode, '') AS BookingCode;
    END
    ELSE IF @ActionId = 2   -- complete the payment with what the provider sent back
    BEGIN
        BEGIN TRANSACTION;

        SELECT @BookingId = p.BookingId, @PaymentStatus = p.Status, @StoredAmount = p.Amount
        FROM Event.BookingPayment AS p WITH (UPDLOCK, HOLDLOCK)
        WHERE p.Id = @PaymentId AND p.ParticipantId = @ParticipantId;

        IF @BookingId IS NULL
            SET @Result = @NotFound;
        ELSE IF @PaymentStatus = @PaymentSucceeded
            SET @Result = @AlreadyDone;
        ELSE IF @PaymentStatus = @PaymentFailed
            SET @Result = @AlreadyClosed;
        ELSE IF @ResultCode IS NULL OR @ResultCode <> 0
        BEGIN
            UPDATE Event.BookingPayment SET Status = @PaymentFailed, ProviderReference = @ProviderReference, ResultCode = @ResultCode, ResultDetails = @ResultDetails, CompletedAt = @Now WHERE Id = @PaymentId;
            SET @Result = @ProviderFailure;
        END
        ELSE IF @Amount IS NOT NULL AND @Amount <> @StoredAmount
        BEGIN
            UPDATE Event.BookingPayment SET Status = @PaymentFailed, ProviderReference = @ProviderReference, ResultCode = @ResultCode, ResultDetails = @ResultDetails, CompletedAt = @Now WHERE Id = @PaymentId;
            SET @Result = @AmountMismatch;
        END
        ELSE
        BEGIN
            UPDATE Event.BookingPayment SET Status = @PaymentSucceeded, ProviderReference = @ProviderReference, ResultCode = @ResultCode, ResultDetails = @ResultDetails, CompletedAt = @Now WHERE Id = @PaymentId;

            SELECT @EventId = b.EventId, @Status = b.Status FROM Event.Booking AS b WHERE b.Id = @BookingId;

            IF @Status = @BookingPending AND Event.fn_EventIsCompleted(@EventId) = 0
            BEGIN
                UPDATE Event.Booking SET Status = @BookingConfirmed, UpdatedAt = @Now WHERE Id = @BookingId AND Status = @BookingPending;
                SET @Result = CASE WHEN @@ROWCOUNT = 1 THEN @Done ELSE @BookingClosed END;
            END
            ELSE
                SET @Result = @BookingClosed;
        END

        COMMIT TRANSACTION;

        SELECT @Result AS Result, ISNULL(@BookingId, 0) AS BookingId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
