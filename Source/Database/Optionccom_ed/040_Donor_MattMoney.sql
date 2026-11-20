-- MattMoney integration of the Donor online giving (Donor phase 9, contract .claude/phases/Donor/phase-9-mattmoney/CONTRACT.md sections 1 to 6).
-- Legacy re-specified: dbo.UpdateMMSettings (the anonymous api/MattMoneySettings push, which updated dbo.MattMoneyDetails by MMOrganizationId so
-- one call could rewrite another organisation's row, D-A.4), dbo.UpdateMMSettings at the SuperAdmin organisation save (MMUpdateOrgDetails),
-- dbo.UpdateMMUserId (the anonymous account set-up return, any user id), Donor.UpdatePaymentInfo (the browser return wrote the status) and the
-- MattMoney-side recurring scheduler (EDVRecurringevents; Donor now owns the schedule and charges its own due instalments, contract 3).
-- Not carried over: an unsigned or anonymous write; a status taken from the browser; a settings push matched by the provider id alone; a second
-- copy of the recurring schedule.
--
-- Objects:
--   Donor.PaymentOrganization (OrganizationId int PK_PaymentOrganization, ProviderOrganizationId int NULL, OrgKeyEncrypted varbinary(1024)
--       NULL, IsActive / IsCardEnabled / IsAchEnabled bit DF 0, RegisteredOn datetime2(0) NULL, RegisteredBy int NULL, SettingsUpdatedOn
--       datetime2(0) NULL): the MattMoney set-up of an organisation. The OrgKey (issued once by MMUpdateOrgDetails) is stored only encrypted
--       with ENCRYPTBYPASSPHRASE (AES-256) under the key the API passes (setting MattMoney:OrgKeyEncryptionKey, user-secrets or environment,
--       never in the database or a script); UX_PaymentOrganization_ProviderOrganizationId (filtered, not null): one organisation per provider id.
--   Donor.Donations, guarded ADD: AutoChargeOn datetime2(0) NULL (when the daily job claimed the instalment); filtered IX_Donations_AutoCharge
--       (TransactionOn, DonationId) INCLUDE (DonorId, DonateToOrgId, Amount, AutoChargeOn, ProviderReference) WHERE PaymentStatusId = 7 AND
--       IsAutoPayment = 1 (writers need QUOTED_IDENTIFIER ON, as for UX_Donations_ProviderReference of 019). Legacy rows are not changed.
--   Donor.usp_Payment_Manage re-created (019 body for ActionIds 1 and 2, with the later moves of contract 5), @ActionId in order, no gap:
--       1 = apply a gateway result to a donation (DefaultNumber.One): as 019, and 7 -> 7 is accepted with or without a reference (the hosted page
--           is open; the reference arrives with the return or never), so a started payment is Done and stays Pending.
--       2 = record and apply a signed callback (DefaultNumber.Two): as 019, idempotent per reference and status (Donor.PaymentCallback).
--       Transitions of 1 and 2 (anything else -> 3 InvalidState): 7 -> 0, 1, 2, 3; 0 -> 1, 2, 3, 4; 1 -> 2, 3, 4; 3 -> 2 (an ACH return), 4
--           (a void), 5 (Reversal), 6 (Disputed); 7 -> 7 for ActionId 1 only. A move to 2 writes FailedReason and FailedOn; a move to 2 or 3
--           writes IsTransactionCompleted 1 and TransactionCompletedOn when not yet completed.
--       3 = record a signed hosted-page return of the caller (DefaultNumber.Three; @UserId, @DonationId (0 = account set-up only),
--           @ProviderUserId, @ProviderReference, @PaymentStatusId NULL or 2, @FailedReason). @ProviderUserId > 0 is written to
--           dbo.UserDetails.MM_UserId of the caller's row. For a donation: not the caller's or deleted -> 2; a reference sent: the donation has no
--           reference and is Pending -> stored (1), the same reference -> 4, another reference or not Pending -> 3; no reference with
--           @PaymentStatusId 2 (the page declined or was cancelled: no provider transaction exists) and the donation Pending without a
--           reference -> Rejected with the reason (1); no reference otherwise -> 4. The status is never set from the return otherwise: the final
--           status comes only from the signed callback (contract 2).
--       4 = claim the due instalments of the daily job (DefaultNumber.Four; @Today, @EarliestDate, @BatchSize): at most @BatchSize Pending
--           (7) instalments with IsAutoPayment 1, TransactionOn in [@EarliestDate, @Today], not stopped, not deleted, no provider reference and
--           no legacy reference (FuzeId, ACHTransactionRefId, MMRecurringTransactionId), not claimed today, whose donor has a MattMoney account
--           (dbo.UserDetails.MM_UserId > 0) and whose organisation can take payments (dbo.MattMoneyDetails.MMOrganizationId > 0); each is
--           stamped AutoChargeOn = now and IsAutowithdrawalComplete = 1 in the same statement (READPAST: two job instances never claim one row),
--           then answered: DonationId, Amount, OrganizationId, ProviderOrganizationId, ProviderUserId, oldest first.
--       Answer of 1 to 3: Outcome, DonationId, PaymentStatusId (after the call), ProviderReference. Any other @ActionId: THROW 50001.
--   Donor.usp_PaymentProvider_Manage, @ActionId in order, no gap:
--       1 = the MattMoney key of an organisation (DefaultNumber.One; @OrganizationId, @EncryptionKey, @UserId NULL or the caller, who must then be
--           an accepted member of the organisation): OrganizationId, ProviderOrganizationId, OrgKey (decrypted), IsActive, IsCardEnabled,
--           IsAchEnabled, ProviderUserId (the caller's dbo.UserDetails.MM_UserId when @UserId is given, else NULL); no row when there is none
--           (or the caller is not a member).
--       2 = the registration details of an organisation (DefaultNumber.Two; @OrganizationId): Found (0 none, 1 found, 2 an OptionC school,
--           which never takes payments), then OrganizationId, OrganizationName, Address, City, State, Zip, Email, Phone, ProviderOrganizationId.
--       3 = store a registration answer (DefaultNumber.Three; @OrganizationId, @ProviderOrganizationId, @OrgKey, @EncryptionKey, @UserId): the
--           key encrypted; an unknown organisation -> 2; a provider id already held by another organisation -> 3; else inserted or updated (1;
--           the flags are kept, a new registration starts inactive until MattMoney's settings push).
--       4 = apply a signed settings push (DefaultNumber.Four; @OrganizationId, @ProviderOrganizationId, @IsActive, @IsCardEnabled, @IsAchEnabled):
--           the organisation must be registered with this provider id (2 otherwise: no cross-organisation write, legacy D-A.4); the flags are
--           written; payable = active, a method enabled and a key stored. dbo.MattMoneyDetails (read by every form and list as the payment set-up)
--           follows it: payable -> its row gets MMOrganizationId and IsAchEnable (inserted with empty FuzeId / MerchantId when missing); not
--           payable -> MMOrganizationId 0 (the row and its legacy columns are kept). Answer: Outcome, OrganizationId, CanPay.
--       Any other @ActionId: THROW 50001.
--   Outcome codes (GivingOutcome): 1 done, 2 not found, 3 invalid state, 4 duplicate.
-- Indexes relied on: the primary keys, UX_Donations_ProviderReference, UX_PaymentCallback_ProviderReference_PaymentStatusId,
-- IX_Donations_AutoCharge, UX_PaymentOrganization_ProviderOrganizationId.
-- Plan check (2026-11-19, SET STATISTICS IO ON, real data): ActionIds 1 to 3 of both procedures read one row by a key (seeks); ActionId 4 of
-- usp_Payment_Manage seeks IX_Donations_AutoCharge (filtered to the Pending automatic instalments) on TransactionOn.
-- Depends on: 019 (Donor.PaymentStatus, Donor.PaymentCallback, Donor.Donations.ProviderReference), 012 (Donor.fn_UserOrganization). Safe to run
-- more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'Donor.PaymentOrganization', N'U') IS NULL
    CREATE TABLE Donor.PaymentOrganization
    (
        OrganizationId         int             NOT NULL CONSTRAINT PK_PaymentOrganization PRIMARY KEY,
        ProviderOrganizationId int             NULL,
        OrgKeyEncrypted        varbinary(1024) NULL,
        IsActive               bit             NOT NULL CONSTRAINT DF_PaymentOrganization_IsActive DEFAULT (0),
        IsCardEnabled          bit             NOT NULL CONSTRAINT DF_PaymentOrganization_IsCardEnabled DEFAULT (0),
        IsAchEnabled           bit             NOT NULL CONSTRAINT DF_PaymentOrganization_IsAchEnabled DEFAULT (0),
        RegisteredOn           datetime2(0)    NULL,
        RegisteredBy           int             NULL,
        SettingsUpdatedOn      datetime2(0)    NULL
    );
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PaymentOrganization_ProviderOrganizationId' AND object_id = OBJECT_ID(N'Donor.PaymentOrganization'))
    CREATE UNIQUE INDEX UX_PaymentOrganization_ProviderOrganizationId ON Donor.PaymentOrganization (ProviderOrganizationId) WHERE ProviderOrganizationId IS NOT NULL;

IF COL_LENGTH(N'Donor.Donations', N'AutoChargeOn') IS NULL
    ALTER TABLE Donor.Donations ADD AutoChargeOn datetime2(0) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Donations_AutoCharge' AND object_id = OBJECT_ID(N'Donor.Donations'))
    CREATE INDEX IX_Donations_AutoCharge ON Donor.Donations (TransactionOn, DonationId)
        INCLUDE (DonorId, DonateToOrgId, Amount, AutoChargeOn, ProviderReference, IsRecurringstopped, IsDeleted, FuzeId, ACHTransactionRefId, MMRecurringTransactionId)
        WHERE PaymentStatusId = 7 AND IsAutoPayment = 1;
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

            SELECT @DonationId = d.DonationId
            FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
            WHERE d.ProviderReference = @Reference AND ISNULL(d.IsDeleted, 0) = 0;

            IF @Logged = 1
                SET @Outcome = 4;
        END

        IF @ActionId = 3    -- a signed hosted-page return of the caller
        BEGIN
            IF ISNULL(@ProviderUserId, 0) > 0
                UPDATE dbo.UserDetails SET MM_UserId = @ProviderUserId WHERE UserId = @UserId AND ISNULL(MM_UserId, 0) <> @ProviderUserId;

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

CREATE OR ALTER PROCEDURE Donor.usp_PaymentProvider_Manage
    @ActionId               int,
    @OrganizationId         int            = NULL,
    @ProviderOrganizationId int            = NULL,
    @OrgKey                 nvarchar(200)  = NULL,
    @EncryptionKey          nvarchar(128)  = NULL,
    @UserId                 int            = NULL,
    @IsActive               bit            = NULL,
    @IsCardEnabled          bit            = NULL,
    @IsAchEnabled           bit            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @CanPay bit = 0, @Found int = 0;

    IF @ActionId NOT IN (1, 2, 3, 4)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1        -- the key of an organisation, for a payment call
    BEGIN
        SELECT p.OrganizationId, p.ProviderOrganizationId, CONVERT(nvarchar(200), DECRYPTBYPASSPHRASE(@EncryptionKey, p.OrgKeyEncrypted)) AS OrgKey,
               p.IsActive, p.IsCardEnabled, p.IsAchEnabled, (SELECT u.MM_UserId FROM dbo.UserDetails AS u WHERE u.UserId = @UserId) AS ProviderUserId
        FROM Donor.PaymentOrganization AS p
        WHERE p.OrganizationId = @OrganizationId AND p.OrgKeyEncrypted IS NOT NULL
          AND (@UserId IS NULL OR EXISTS (SELECT 1 FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.OrganizationId = p.OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1));
        RETURN;
    END

    IF @ActionId = 2        -- the registration details of an organisation
    BEGIN
        SELECT @Found = CASE WHEN o.IsOptionCSchool = 1 THEN 2 ELSE 1 END FROM dbo.Organizations AS o WHERE o.OrganizationId = @OrganizationId;

        SELECT @Found AS Found;

        SELECT o.OrganizationId, o.OrganizationName, o.OrgAddress AS Address, o.OrgCity AS City, o.OrgState AS State, o.OrgPostalCode AS Zip,
               o.SchoolEMail AS Email, o.OrgMainPhone AS Phone, p.ProviderOrganizationId
        FROM dbo.Organizations AS o
        LEFT JOIN Donor.PaymentOrganization AS p ON p.OrganizationId = o.OrganizationId
        WHERE o.OrganizationId = @OrganizationId AND @Found = 1;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 3    -- store a registration answer of MMUpdateOrgDetails
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.Organizations AS o WHERE o.OrganizationId = @OrganizationId)
                SET @Outcome = 2;
            ELSE IF EXISTS (SELECT 1 FROM Donor.PaymentOrganization AS p WITH (UPDLOCK, HOLDLOCK) WHERE p.ProviderOrganizationId = @ProviderOrganizationId AND p.OrganizationId <> @OrganizationId)
                SET @Outcome = 3;
            ELSE IF EXISTS (SELECT 1 FROM Donor.PaymentOrganization AS p WITH (UPDLOCK, HOLDLOCK) WHERE p.OrganizationId = @OrganizationId)
                UPDATE Donor.PaymentOrganization
                SET ProviderOrganizationId = @ProviderOrganizationId, OrgKeyEncrypted = ENCRYPTBYPASSPHRASE(@EncryptionKey, @OrgKey),
                    RegisteredOn = SYSDATETIME(), RegisteredBy = @UserId
                WHERE OrganizationId = @OrganizationId;
            ELSE
                INSERT INTO Donor.PaymentOrganization (OrganizationId, ProviderOrganizationId, OrgKeyEncrypted, RegisteredOn, RegisteredBy)
                VALUES (@OrganizationId, @ProviderOrganizationId, ENCRYPTBYPASSPHRASE(@EncryptionKey, @OrgKey), SYSDATETIME(), @UserId);
        END

        IF @ActionId = 4    -- apply a signed settings push of MattMoney
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM Donor.PaymentOrganization AS p WITH (UPDLOCK, HOLDLOCK) WHERE p.OrganizationId = @OrganizationId AND p.ProviderOrganizationId = @ProviderOrganizationId)
                SET @Outcome = 2;
            ELSE
            BEGIN
                UPDATE Donor.PaymentOrganization
                SET IsActive = @IsActive, IsCardEnabled = @IsCardEnabled, IsAchEnabled = @IsAchEnabled, SettingsUpdatedOn = SYSDATETIME()
                WHERE OrganizationId = @OrganizationId;

                SELECT @CanPay = CASE WHEN p.IsActive = 1 AND (p.IsCardEnabled = 1 OR p.IsAchEnabled = 1) AND p.OrgKeyEncrypted IS NOT NULL THEN 1 ELSE 0 END
                FROM Donor.PaymentOrganization AS p
                WHERE p.OrganizationId = @OrganizationId;

                IF @CanPay = 1 AND EXISTS (SELECT 1 FROM dbo.MattMoneyDetails AS mm WITH (UPDLOCK, HOLDLOCK) WHERE mm.OrganizationId = @OrganizationId)
                    UPDATE dbo.MattMoneyDetails
                    SET MMOrganizationId = @ProviderOrganizationId, IsAchEnable = @IsAchEnabled, LastUpdatedDate = CAST(GETDATE() AS date)
                    WHERE OrganizationId = @OrganizationId;
                ELSE IF @CanPay = 1
                    INSERT INTO dbo.MattMoneyDetails (OrganizationId, MMOrganizationId, FuzeId, MerchantId, LastUpdatedDate, IsAchEnable)
                    VALUES (@OrganizationId, @ProviderOrganizationId, '', '', CAST(GETDATE() AS date), @IsAchEnabled);
                ELSE
                    UPDATE dbo.MattMoneyDetails
                    SET MMOrganizationId = 0, IsAchEnable = 0, LastUpdatedDate = CAST(GETDATE() AS date)
                    WHERE OrganizationId = @OrganizationId;
            END
        END

        COMMIT TRANSACTION;

        SELECT @Outcome AS Outcome, ISNULL(@OrganizationId, 0) AS OrganizationId, @CanPay AS CanPay;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END
GO
