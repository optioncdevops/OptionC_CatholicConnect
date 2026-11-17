-- Payment model of the Donor online giving (Donor phase 3 slice A, PHASE.md 1.1 Q3, Q4, Q5, Q11 and 2.2; items D-A.3, D-A.4). Legacy
-- re-specified (read with OBJECT_DEFINITION, analysis Doc/Migration/Donor/Inventory/E_phase3_online_giving_recheck.md 1.2, 1.3): Donor.UpdatePaymentInfo
-- (the browser return), dbo.UpdatePaymentStatus (the anonymous settlement callback api/UpdatePaymentStatus), ACH.PaymentStatus (its log) and
-- ACH.UpdateFailedTransactionInfo (the failures of the wishlist path).
-- Not carried over (defects 1, 2, 16, 22, 24): a status written from the browser's query string or from an unsigned call (the API calls this
-- procedure only with the verified answer of IPaymentGateway or with a callback whose HMAC signature was checked); any status value and any
-- direction (Funded could go back to New: only the forward transitions below are applied); the callback that also changed EMS.ParticipatePayment
-- (the Event area's payments are not Donor's); the failure kept in a separate table without its donation (it is now on the donation itself);
-- the varchar(1) result text and the float amounts; the three code lists of the statuses (one lookup table).
-- Kept from the legacy: the table Donor.Donations and its codes 0 New, 1 Processing, 2 Rejected, 3 Funded, 4 Cancelled (stopped by the donor),
-- 5 Reversal, 6 Disputed, 7 saved and waiting for the provider (labelled "Pending", legacy "On Reserve"); only 3 counts as paid; the legacy rows
-- and their ACHTransactionRefId / FuzeId columns are left as they are and never changed by this script.
--
-- Objects:
--   Donor.PaymentStatus (PaymentStatusId int PK_PaymentStatus, StatusName varchar(20), IsPaid bit DF_PaymentStatus_IsPaid 0): the lookup of the
--       codes, seeded by MERGE (the name PK_PaymentStatus is also used by the legacy ACH.PaymentStatus, in another schema).
--   Donor.Donations, guarded ADD: FailedReason nvarchar(250) NULL (the provider's reason of a rejected payment), FailedOn datetime2(0) NULL,
--       ProviderReference varchar(100) NULL (the provider's transaction reference; never card or bank data, Q5);
--       UX_Donations_ProviderReference (ProviderReference) WHERE ProviderReference IS NOT NULL: one donation per reference, the callback reads
--       the donation by it. A filtered index: every writer of Donor.Donations needs QUOTED_IDENTIFIER ON (the new procedures are created with
--       sqlcmd -I; the legacy writers are not called by the new code).
--   Donor.PaymentCallback (CallbackId int IDENTITY PK_PaymentCallback, ProviderReference varchar(100), PaymentStatusId int
--       FK_PaymentCallback_PaymentStatus, FailedReason nvarchar(250) NULL, DonationId int NULL, ReceivedOn datetime2(0) DF_PaymentCallback_ReceivedOn,
--       LastReceivedOn datetime2(0), ReceivedCount int DF 1, IsApplied bit DF 0, Outcome tinyint): the idempotency log of the signed callbacks,
--       UX_PaymentCallback_ProviderReference_PaymentStatusId (one row per reference and status).
--   Donor.usp_Payment_Manage, @ActionId in ascending order with no gaps:
--       1 = apply a gateway result to a donation (DefaultNumber.One; @DonationId, @PaymentStatusId, @ProviderReference, @FailedReason): the
--           answer of IPaymentGateway.StartPaymentAsync / ChargeStoredMethodAsync for a donation the API has just saved. One transaction, the
--           donation read with UPDLOCK, HOLDLOCK. Unknown or deleted donation -> 2; a transition that is not forward -> 3 (InvalidState: 7 -> 0, 1,
--           2 or 3; 0 -> 1, 2 or 3; 1 -> 2 or 3; 3 -> 5 or 6; nothing else, the same status included, except 7 -> 7 with a reference: the
--           provider's hosted page is open and only the reference is stored); else the status is written with the
--           reference (kept when none is sent), a rejection (2) also writes FailedReason and FailedOn, a final status (2 or 3) writes
--           IsTransactionCompleted 1 and TransactionCompletedOn (legacy UpdatePaymentInfo set IsTransactionCompleted).
--       2 = record and apply a signed callback (DefaultNumber.Two; @ProviderReference, @PaymentStatusId, @FailedReason). One transaction. The log
--           row of the reference and status is read with UPDLOCK, HOLDLOCK: one already applied -> 4 (Duplicate: accepted, nothing changes, the
--           row counts the call); otherwise the donation of the reference is read: none -> 2, the same status -> 4, a transition that is not
--           forward (as 1) -> 3, else applied as 1. The log row is written (or updated) with the outcome, IsApplied 1 only when the donation
--           changed; a refused call (2, 3) can be sent again and is evaluated again (the provider may call before the reference is stored).
--       Answer of both: Outcome, DonationId, PaymentStatusId (the donation's status after the call), ProviderReference.
--       Any other @ActionId is raised with THROW 50001.
--   Outcome codes (the Application enum GivingOutcome, shared with script 020): 1 done, 2 not found, 3 invalid state, 4 duplicate.
-- Indexes relied on: UX_Donations_ProviderReference, UX_PaymentCallback_ProviderReference_PaymentStatusId, the primary keys.
-- Plan check (2026-11-17, SET STATISTICS IO ON, real data): both actions read one row by a primary key or a unique index (seeks only).
-- Depends on: nothing new (Donor.Donations is the legacy table). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'Donor.PaymentStatus', N'U') IS NULL
    CREATE TABLE Donor.PaymentStatus
    (
        PaymentStatusId int         NOT NULL CONSTRAINT PK_PaymentStatus PRIMARY KEY,
        StatusName      varchar(20) NOT NULL,
        IsPaid          bit         NOT NULL CONSTRAINT DF_PaymentStatus_IsPaid DEFAULT (0)
    );

MERGE Donor.PaymentStatus AS t
USING (VALUES (0, 'New', 0), (1, 'Processing', 0), (2, 'Rejected', 0), (3, 'Funded', 1), (4, 'Cancelled', 0), (5, 'Reversal', 0), (6, 'Disputed', 0), (7, 'Pending', 0))
      AS s (PaymentStatusId, StatusName, IsPaid)
ON t.PaymentStatusId = s.PaymentStatusId
WHEN MATCHED AND (t.StatusName <> s.StatusName OR t.IsPaid <> s.IsPaid) THEN
    UPDATE SET t.StatusName = s.StatusName, t.IsPaid = s.IsPaid
WHEN NOT MATCHED BY TARGET THEN
    INSERT (PaymentStatusId, StatusName, IsPaid) VALUES (s.PaymentStatusId, s.StatusName, s.IsPaid);

IF COL_LENGTH(N'Donor.Donations', N'FailedReason') IS NULL
    ALTER TABLE Donor.Donations ADD FailedReason nvarchar(250) NULL;

IF COL_LENGTH(N'Donor.Donations', N'FailedOn') IS NULL
    ALTER TABLE Donor.Donations ADD FailedOn datetime2(0) NULL;

IF COL_LENGTH(N'Donor.Donations', N'ProviderReference') IS NULL
    ALTER TABLE Donor.Donations ADD ProviderReference varchar(100) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Donations_ProviderReference' AND object_id = OBJECT_ID(N'Donor.Donations'))
    CREATE UNIQUE INDEX UX_Donations_ProviderReference ON Donor.Donations (ProviderReference) WHERE ProviderReference IS NOT NULL;

IF OBJECT_ID(N'Donor.PaymentCallback', N'U') IS NULL
    CREATE TABLE Donor.PaymentCallback
    (
        CallbackId        int           IDENTITY (1, 1) NOT NULL CONSTRAINT PK_PaymentCallback PRIMARY KEY,
        ProviderReference varchar(100)  NOT NULL,
        PaymentStatusId   int           NOT NULL CONSTRAINT FK_PaymentCallback_PaymentStatus REFERENCES Donor.PaymentStatus (PaymentStatusId),
        FailedReason      nvarchar(250) NULL,
        DonationId        int           NULL,
        ReceivedOn        datetime2(0)  NOT NULL CONSTRAINT DF_PaymentCallback_ReceivedOn DEFAULT (SYSDATETIME()),
        LastReceivedOn    datetime2(0)  NOT NULL CONSTRAINT DF_PaymentCallback_LastReceivedOn DEFAULT (SYSDATETIME()),
        ReceivedCount     int           NOT NULL CONSTRAINT DF_PaymentCallback_ReceivedCount DEFAULT (1),
        IsApplied         bit           NOT NULL CONSTRAINT DF_PaymentCallback_IsApplied DEFAULT (0),
        Outcome           tinyint       NOT NULL,
        CONSTRAINT UX_PaymentCallback_ProviderReference_PaymentStatusId UNIQUE (ProviderReference, PaymentStatusId)
    );
GO

CREATE OR ALTER PROCEDURE Donor.usp_Payment_Manage
    @ActionId          int,
    @DonationId        int           = NULL,
    @PaymentStatusId   int           = NULL,
    @ProviderReference varchar(100)  = NULL,
    @FailedReason      nvarchar(250) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @Current int, @Applied bit = 0, @Logged bit, @CallbackId int, @Reference varchar(100) = NULLIF(LTRIM(RTRIM(@ProviderReference)), '');

    IF @ActionId NOT IN (1, 2)
        THROW 50001, 'Unknown ActionId.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 2    -- a signed callback: the log first, then the donation of the reference
        BEGIN
            SELECT @CallbackId = c.CallbackId, @Logged = c.IsApplied
            FROM Donor.PaymentCallback AS c WITH (UPDLOCK, HOLDLOCK)
            WHERE c.ProviderReference = @Reference AND c.PaymentStatusId = @PaymentStatusId;

            SELECT @DonationId = d.DonationId
            FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
            WHERE d.ProviderReference = @Reference AND ISNULL(d.IsDeleted, 0) = 0;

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
                         OR (@ActionId = 1 AND @Current = 7 AND @PaymentStatusId = 7 AND @Reference IS NOT NULL)
                         OR (@Current = 0 AND @PaymentStatusId IN (1, 2, 3))
                         OR (@Current = 1 AND @PaymentStatusId IN (2, 3))
                         OR (@Current = 3 AND @PaymentStatusId IN (5, 6)))
                SET @Outcome = 3;
            ELSE
            BEGIN
                UPDATE Donor.Donations
                SET PaymentStatusId = @PaymentStatusId,
                    ProviderReference = ISNULL(@Reference, ProviderReference),
                    FailedReason = CASE WHEN @PaymentStatusId = 2 THEN @FailedReason ELSE FailedReason END,
                    FailedOn = CASE WHEN @PaymentStatusId = 2 THEN SYSDATETIME() ELSE FailedOn END,
                    IsTransactionCompleted = CASE WHEN @PaymentStatusId IN (2, 3) THEN 1 ELSE IsTransactionCompleted END,
                    TransactionCompletedOn = CASE WHEN @PaymentStatusId IN (2, 3) THEN GETDATE() ELSE TransactionCompletedOn END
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
