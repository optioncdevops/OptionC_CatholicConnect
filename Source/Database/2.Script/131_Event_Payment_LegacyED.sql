-- Event phase 5 (Participant Portal), the online payment of a booking, as the legacy did it (MattMoney, [EMS].[SaveParticipatePaymentInfo] and [EMS].[UpdateParticipatePaymentInfo], whose
-- bodies are not available: the rules are re-specified from EMS_ParticipatePaymentController, participate-payment.js and ParticipantRegistrationController.Confirmation).
-- ONLY FOR THE LEGACY EVENT/DONOR DATABASE optionccom_ed (owner decision 2026-11-16: the Event service uses it). The twin for optionccom_parish is not written: that database
-- does not have 092 to 103 applied yet and waits for the owner.
-- Table Event.BookingPayment: one row per start of a payment of a booking (a booking may be tried more than once). The amount is the stored total of the booking, never a value of
-- the request (legacy defect C3). Status 1 = Started, 2 = Succeeded, 3 = Failed. ProviderReference is the reference MattMoney returns (the legacy RefId), ResultCode its result
-- (0 = paid), ResultDetails its text.
-- Event.usp_Payment_Manage @ActionId, in ascending order with no gaps (DefaultNumber in the repository):
--   1 = start (One)     participant @ParticipantId, booking @BookingId: one row (Result, Amount, OrgId, BookingCode); Result = the new payment id, or 0 not the participant's booking,
--                       -6 the event is Completed, -21 the booking does not wait for payment (it is not Pending Payment)
--   2 = complete (Two)  participant @ParticipantId, payment @PaymentId, what the provider sent back (@ProviderReference, @ResultCode, @ResultDetails, @Amount): one row (Result,
--                       BookingId); Result 1 = paid now (the payment is Succeeded and the booking Confirmed, only here and never when a payment starts: legacy defect C2),
--                       2 = the payment was already Succeeded (a repeated return changes nothing), 0 not the participant's payment, -22 the provider reports a failure (the payment is
--                       Failed, the booking stays Pending Payment and can be paid again), -23 the payment was already closed as Failed, -24 the amount the provider reports is not
--                       the stored amount (the payment is Failed)
-- Indexes: PK_BookingPayment (Id); IX_BookingPayment_BookingId_Id (BookingId, Id DESC): the payments of a booking; IX_BookingPayment_ParticipantId (ParticipantId).
-- Writes: SET XACT_ABORT ON, one transaction, the payment row locked (UPDLOCK, HOLDLOCK) so a double return cannot confirm twice.
-- Depends on: 111 (Event.Booking, Event.Participant) and 107 (dbo.Event, Event.fn_EventIsCompleted). Safe to run more than once. Run with sqlcmd -I.
-- Plan: every read is a clustered key seek (Event.Booking, Event.BookingPayment, dbo.Event); no list.
GO

IF OBJECT_ID(N'Event.BookingPayment', N'U') IS NULL
BEGIN
    CREATE TABLE Event.BookingPayment
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        BookingId         int            NOT NULL,
        ParticipantId     int            NOT NULL,
        Amount            decimal(18, 2) NOT NULL,
        Status            tinyint        NOT NULL CONSTRAINT DF_BookingPayment_Status DEFAULT (1),
        ProviderReference varchar(100)   NULL,
        ResultCode        int            NULL,
        ResultDetails     nvarchar(500)  NULL,
        StartedAt         datetime2(3)   NOT NULL CONSTRAINT DF_BookingPayment_StartedAt DEFAULT (SYSUTCDATETIME()),
        CompletedAt       datetime2(3)   NULL,
        CONSTRAINT PK_BookingPayment PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_BookingPayment_Booking FOREIGN KEY (BookingId) REFERENCES Event.Booking (Id),
        CONSTRAINT FK_BookingPayment_Participant FOREIGN KEY (ParticipantId) REFERENCES Event.Participant (Id),
        CONSTRAINT CK_BookingPayment_Status CHECK (Status BETWEEN 1 AND 3),
        CONSTRAINT CK_BookingPayment_Amount CHECK (Amount > 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.BookingPayment') AND name = N'IX_BookingPayment_BookingId_Id')
    CREATE INDEX IX_BookingPayment_BookingId_Id ON Event.BookingPayment (BookingId, Id DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.BookingPayment') AND name = N'IX_BookingPayment_ParticipantId')
    CREATE INDEX IX_BookingPayment_ParticipantId ON Event.BookingPayment (ParticipantId);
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

    DECLARE @EventId int, @Status tinyint, @Total decimal(18, 2), @OrgId int, @BookingCode varchar(12), @PaymentStatus tinyint, @StoredAmount decimal(18, 2),
            @Result int = 0, @Now datetime2(3) = SYSUTCDATETIME();

    IF @ActionId = 1   -- start the payment of my booking
    BEGIN
        SELECT @EventId = b.EventId, @Status = b.Status, @Total = b.TotalAmount, @BookingCode = b.BookingCode, @OrgId = e.OrgId
        FROM Event.Booking AS b
        INNER JOIN dbo.Event AS e ON e.Id = b.EventId
        WHERE b.Id = @BookingId AND b.ParticipantId = @ParticipantId;

        IF @EventId IS NULL
            SET @Result = 0;
        ELSE IF Event.fn_EventIsCompleted(@EventId) = 1
            SET @Result = -6;
        ELSE IF @Status <> 1 OR @Total <= 0
            SET @Result = -21;
        ELSE
        BEGIN
            INSERT INTO Event.BookingPayment (BookingId, ParticipantId, Amount) VALUES (@BookingId, @ParticipantId, @Total);
            SET @Result = SCOPE_IDENTITY();
        END

        SELECT @Result AS Result, ISNULL(@Total, 0) AS Amount, ISNULL(@OrgId, 0) AS OrgId, ISNULL(@BookingCode, '') AS BookingCode;
    END
    ELSE IF @ActionId = 2   -- complete the payment with what the provider sent back
    BEGIN
        BEGIN TRANSACTION;

        SELECT @BookingId = p.BookingId, @PaymentStatus = p.Status, @StoredAmount = p.Amount
        FROM Event.BookingPayment AS p WITH (UPDLOCK, HOLDLOCK)
        WHERE p.Id = @PaymentId AND p.ParticipantId = @ParticipantId;

        IF @BookingId IS NULL
            SET @Result = 0;
        ELSE IF @PaymentStatus = 2
            SET @Result = 2;
        ELSE IF @PaymentStatus = 3
            SET @Result = -23;
        ELSE IF @ResultCode IS NULL OR @ResultCode <> 0
        BEGIN
            UPDATE Event.BookingPayment SET Status = 3, ProviderReference = @ProviderReference, ResultCode = @ResultCode, ResultDetails = @ResultDetails, CompletedAt = @Now WHERE Id = @PaymentId;
            SET @Result = -22;
        END
        ELSE IF @Amount IS NOT NULL AND @Amount <> @StoredAmount
        BEGIN
            UPDATE Event.BookingPayment SET Status = 3, ProviderReference = @ProviderReference, ResultCode = @ResultCode, ResultDetails = @ResultDetails, CompletedAt = @Now WHERE Id = @PaymentId;
            SET @Result = -24;
        END
        ELSE
        BEGIN
            UPDATE Event.BookingPayment SET Status = 2, ProviderReference = @ProviderReference, ResultCode = @ResultCode, ResultDetails = @ResultDetails, CompletedAt = @Now WHERE Id = @PaymentId;
            UPDATE Event.Booking SET Status = 2, UpdatedAt = @Now WHERE Id = @BookingId AND Status = 1;
            SET @Result = 1;
        END

        COMMIT TRANSACTION;

        SELECT @Result AS Result, ISNULL(@BookingId, 0) AS BookingId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
