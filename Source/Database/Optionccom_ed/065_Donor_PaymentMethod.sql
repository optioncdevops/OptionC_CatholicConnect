-- MattMoney partner token API of the Donor online giving (Donor phase 9 rework, contract v3 .claude/phases/Donor/phase-9-mattmoney/CONTRACT.md,
-- owner decisions 2026-11-30). Replaces the hosted-page flow of 040 to 042 (MMAccessToken, the signed return, MMUpdateOrgDetails and the signed
-- settings push), which MattMoney never shipped. Card and bank details are entered in Donor and tokenised by MattMoney server to server; only the
-- token, the last 4 digits and the display fields are stored here (never the full number, the CVV, the routing or the account number).
-- Saved methods follow MattMoney's own Member app: several per donor and organisation, one Primary, the first one Primary, soft delete, the
-- Primary one cannot be deleted, no edit, the same token revives a deleted row.
--
-- Objects:
--   Donor.PaymentMethod (PaymentMethodId int IDENTITY PK_PaymentMethod, DonorId, OrganizationId, MethodType tinyint (1 Card, 2 eCheck), Token
--       varchar(25), TokenSf varchar(25) NULL, Last4 char(4), CardType tinyint NULL (1 Amex, 2 Discover, 3 MasterCard, 4 Visa), ExpirationMonth
--       tinyint NULL, ExpirationYear smallint NULL, AchHolderType tinyint NULL (0 Personal, 1 Business), HolderFirstName / HolderLastName
--       nvarchar(32), IsPrimary, IsDeleted, CreatedBy, CreatedAt, UpdatedBy, UpdatedAt): UX_PaymentMethod_Token (OrganizationId, DonorId, Token)
--       serves the list, the add and the revive; UX_PaymentMethod_Primary (DonorId, OrganizationId) WHERE IsPrimary = 1 AND IsDeleted = 0 (one
--       Primary). Writers need QUOTED_IDENTIFIER ON (filtered index).
--   Donor.PaymentRefund (RefundId int IDENTITY PK_PaymentRefund, DonationId FK, Kind tinyint (1 Void, 2 Refund), Amount decimal(18,2),
--       ProviderReference varchar(100) NULL, ProviderFuzeId bigint NULL, StatusCode int, StatusMessage nvarchar(250) NULL, IsSucceeded bit,
--       CreatedBy, CreatedAt): every void / refund attempt of a Donor Admin; IX_PaymentRefund_DonationId; UX_PaymentRefund_ProviderReference
--       (filtered, not null) for the webhook.
--   Donor.Donations, guarded ADD: PaymentMethodId int NULL (FK_Donations_PaymentMethod), ProviderFuzeId bigint NULL (MattMoney's fuzeID, needed
--       to void or refund). Legacy rows are not changed.
--   Donor.usp_PaymentMethod_Manage, @ActionId in order, no gap (outcomes GivingOutcome: 1 done, 2 not found, 3 invalid state, 4 duplicate):
--       1 = add a method of a donor for an organisation (DefaultNumber.One; the donor must be an accepted member of the organisation, else 2).
--           The same token of the donor and organisation revives and refreshes that row (deleted or not); else a new row. It becomes Primary
--           when the donor has no Primary of the organisation. Answer: Outcome, PaymentMethodId, IsPrimary.
--       2 = make a method the Primary one (DefaultNumber.Two; @PaymentMethodId, @DonorId): not the donor's or deleted -> 2. Answer: Outcome,
--           PaymentMethodId, IsPrimary.
--       3 = delete a method (DefaultNumber.Three; soft): not the donor's or deleted -> 2; the Primary one -> 3. Answer as 2.
--       4 = one method of the donor with its token, for a charge (DefaultNumber.Four; @PaymentMethodId, @DonorId, @OrganizationId): no row when
--           it is not the donor's, deleted or of another organisation.
--       5 = the donor's methods of an organisation, no token (DefaultNumber.Five): Primary first, then the newest (a donor's saved methods,
--           a bounded list, not paged).
--       6 = the donor's Primary method of an organisation with its token (DefaultNumber.Six), or no row.
--       Any other @ActionId: THROW 50001.
--   Donor.usp_PaymentProvider_Manage re-created (040 ActionIds 2 to 4 retired with the hosted-page flow), in order, no gap:
--       1 = the OrgKey of an organisation for a provider call (DefaultNumber.One; @OrganizationId, @EncryptionKey): OrganizationId,
--           ProviderOrganizationId, OrgKey (decrypted, NULL with another passphrase), IsActive, IsCardEnabled, IsAchEnabled; no row without a key.
--       2 = the payment settings of an organisation for its Admin (DefaultNumber.Two): OrganizationId, ProviderOrganizationId, HasOrgKey,
--           IsCardEnabled, IsAchEnabled, SettingsUpdatedOn; no row when the organisation does not exist. Never the key.
--       3 = save the payment settings (DefaultNumber.Three; @OrganizationId, @ProviderOrganizationId, @OrgKey NULL = keep the stored key,
--           @EncryptionKey, @IsCardEnabled, @IsAchEnabled, @UserId): unknown organisation -> 2; MattMoney id held by another organisation -> 3;
--           else inserted or updated (1), IsActive = a key is stored. Payable = a key and a method; dbo.MattMoneyDetails (read by every form and
--           list as "can take payments") follows: payable -> MMOrganizationId and IsAchEnable (row inserted when missing), not payable ->
--           MMOrganizationId 0. Answer: Outcome, OrganizationId, CanPay.
--       Any other @ActionId: THROW 50001.
--   Donor.usp_Payment_Manage re-created (040 to 042; the return of ActionId 3 is retired), in order, no gap:
--       1 = apply a gateway result to a donation just saved (DefaultNumber.One; @DonationId, @PaymentStatusId, @ProviderReference,
--           @ProviderFuzeId, @PaymentMethodId, @FailedReason).
--       2 = apply a webhook update (DefaultNumber.Two; @ProviderReference, @PaymentStatusId, @FailedReason): the donation of the reference, else
--           the donation of a void / refund with that reference; logged once per reference and status (Donor.PaymentCallback, a repeat -> 4).
--       Transitions of 1 and 2 (else 3): 7 -> 0, 1, 2, 3; 0 -> 1, 2, 3, 4; 1 -> 2, 3, 4; 3 -> 2, 4, 5, 6; the same status -> 4 (2 only). A move
--           to 2 writes FailedReason / FailedOn; to 2 or 3 completes the transaction. Answer: Outcome, DonationId, PaymentStatusId, ProviderReference.
--       3 = claim the due automatic instalments (DefaultNumber.Three; @Today, @EarliestDate, @BatchSize; was ActionId 4): as 042, but the donor
--           must have a Primary method of the organisation (no longer dbo.UserDetails.MM_UserId). Answer: DonationId, Amount, OrganizationId, DonorId.
--       4 = find a payment by MattMoney reference (DefaultNumber.Four; @ProviderReference): DonationId, OrganizationId, Kind (0 sale, 1 void,
--           2 refund); no row when unknown.
--       Any other @ActionId: THROW 50001.
--   Donor.usp_PaymentRefund_Manage, in order, no gap:
--       1 = a donation of the Admin's organisation for a void / refund (DefaultNumber.One; @DonationId, @OrganizationId): DonationId, Amount,
--           PaymentStatusId, ProviderReference, ProviderFuzeId, OrganizationId, MethodType, Token, TokenSf, CardType, HasReversal; no row when it
--           is not of that organisation, deleted, or not paid through a saved method (no reference, no fuze id).
--       2 = record a void / refund attempt (DefaultNumber.Two; @DonationId, @Kind, @Amount, @ProviderReference, @ProviderFuzeId, @StatusCode,
--           @StatusMessage, @UserId): the attempt is inserted; when it succeeded (@StatusCode 0) the donation moves to 4 (void: from 0, 1 or 3)
--           or 5 (refund: from 3); another state -> 3 (the attempt is still recorded). Answer: Outcome, RefundId, PaymentStatusId.
--       Any other @ActionId: THROW 50001.
-- Indexes relied on: the primary keys, UX_PaymentMethod_Token, UX_PaymentMethod_Primary, UX_Donations_ProviderReference (019),
-- UX_PaymentCallback_ProviderReference_PaymentStatusId (019), IX_Donations_AutoCharge (040), UX_PaymentRefund_ProviderReference,
-- IX_PaymentRefund_DonationId.
-- Plan check: every ActionId reads by a key or a seek on the indexes above (a donor's methods of one organisation, one donation, one
-- reference); ActionId 3 of usp_Payment_Manage seeks the filtered IX_Donations_AutoCharge as in 040.
-- Depends on: 019, 040 to 042, 012 (Donor.fn_UserOrganization). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Donor.PaymentMethod', N'U') IS NULL
    CREATE TABLE Donor.PaymentMethod
    (
        PaymentMethodId  int           IDENTITY(1, 1) NOT NULL CONSTRAINT PK_PaymentMethod PRIMARY KEY,
        DonorId          int           NOT NULL,
        OrganizationId   int           NOT NULL,
        MethodType       tinyint       NOT NULL CONSTRAINT CK_PaymentMethod_MethodType CHECK (MethodType IN (1, 2)),
        Token            varchar(25)   NOT NULL,
        TokenSf          varchar(25)   NULL,
        Last4            char(4)       NOT NULL,
        CardType         tinyint       NULL,
        ExpirationMonth  tinyint       NULL,
        ExpirationYear   smallint      NULL,
        AchHolderType    tinyint       NULL,
        HolderFirstName  nvarchar(32)  NOT NULL,
        HolderLastName   nvarchar(32)  NOT NULL,
        IsPrimary        bit           NOT NULL CONSTRAINT DF_PaymentMethod_IsPrimary DEFAULT (0),
        IsDeleted        bit           NOT NULL CONSTRAINT DF_PaymentMethod_IsDeleted DEFAULT (0),
        CreatedBy        int           NOT NULL,
        CreatedAt        datetime2(0)  NOT NULL CONSTRAINT DF_PaymentMethod_CreatedAt DEFAULT (SYSDATETIME()),
        UpdatedBy        int           NULL,
        UpdatedAt        datetime2(0)  NULL
    );
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PaymentMethod_Token' AND object_id = OBJECT_ID(N'Donor.PaymentMethod'))
    CREATE UNIQUE INDEX UX_PaymentMethod_Token ON Donor.PaymentMethod (OrganizationId, DonorId, Token)
        INCLUDE (MethodType, Last4, CardType, IsPrimary, IsDeleted, CreatedAt);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PaymentMethod_Primary' AND object_id = OBJECT_ID(N'Donor.PaymentMethod'))
    CREATE UNIQUE INDEX UX_PaymentMethod_Primary ON Donor.PaymentMethod (DonorId, OrganizationId) WHERE IsPrimary = 1 AND IsDeleted = 0;
GO

IF OBJECT_ID(N'Donor.PaymentRefund', N'U') IS NULL
    CREATE TABLE Donor.PaymentRefund
    (
        RefundId           int            IDENTITY(1, 1) NOT NULL CONSTRAINT PK_PaymentRefund PRIMARY KEY,
        DonationId         int            NOT NULL CONSTRAINT FK_PaymentRefund_Donations REFERENCES Donor.Donations (DonationId),
        Kind               tinyint        NOT NULL CONSTRAINT CK_PaymentRefund_Kind CHECK (Kind IN (1, 2)),
        Amount             decimal(18, 2) NOT NULL,
        ProviderReference  varchar(100)   NULL,
        ProviderFuzeId     bigint         NULL,
        StatusCode         int            NOT NULL,
        StatusMessage      nvarchar(250)  NULL,
        IsSucceeded        bit            NOT NULL,
        CreatedBy          int            NOT NULL,
        CreatedAt          datetime2(0)   NOT NULL CONSTRAINT DF_PaymentRefund_CreatedAt DEFAULT (SYSDATETIME())
    );
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentRefund_DonationId' AND object_id = OBJECT_ID(N'Donor.PaymentRefund'))
    CREATE INDEX IX_PaymentRefund_DonationId ON Donor.PaymentRefund (DonationId) INCLUDE (Kind, IsSucceeded);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PaymentRefund_ProviderReference' AND object_id = OBJECT_ID(N'Donor.PaymentRefund'))
    CREATE UNIQUE INDEX UX_PaymentRefund_ProviderReference ON Donor.PaymentRefund (ProviderReference) INCLUDE (DonationId, Kind) WHERE ProviderReference IS NOT NULL;
GO

IF COL_LENGTH(N'Donor.Donations', N'PaymentMethodId') IS NULL
    ALTER TABLE Donor.Donations ADD PaymentMethodId int NULL;

IF COL_LENGTH(N'Donor.Donations', N'ProviderFuzeId') IS NULL
    ALTER TABLE Donor.Donations ADD ProviderFuzeId bigint NULL;
GO

IF OBJECT_ID(N'Donor.FK_Donations_PaymentMethod', N'F') IS NULL
    ALTER TABLE Donor.Donations ADD CONSTRAINT FK_Donations_PaymentMethod FOREIGN KEY (PaymentMethodId) REFERENCES Donor.PaymentMethod (PaymentMethodId);
GO

CREATE OR ALTER PROCEDURE Donor.usp_PaymentMethod_Manage
    @ActionId         int,
    @PaymentMethodId  int           = NULL,
    @DonorId          int           = NULL,
    @OrganizationId   int           = NULL,
    @MethodType       tinyint       = NULL,
    @Token            varchar(25)   = NULL,
    @TokenSf          varchar(25)   = NULL,
    @Last4            char(4)       = NULL,
    @CardType         tinyint       = NULL,
    @ExpirationMonth  tinyint       = NULL,
    @ExpirationYear   smallint      = NULL,
    @AchHolderType    tinyint       = NULL,
    @HolderFirstName  nvarchar(32)  = NULL,
    @HolderLastName   nvarchar(32)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @Primary bit, @Deleted bit, @Org int;

    IF @ActionId NOT IN (1, 2, 3, 4, 5, 6)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 4        -- one method of the donor with its token, for a charge
    BEGIN
        SELECT m.PaymentMethodId, m.OrganizationId, m.MethodType, m.Token, m.TokenSf, m.Last4, m.CardType
        FROM Donor.PaymentMethod AS m
        WHERE m.PaymentMethodId = @PaymentMethodId AND m.DonorId = @DonorId AND m.OrganizationId = @OrganizationId AND m.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5        -- the donor's methods of an organisation, without the token
    BEGIN
        SELECT m.PaymentMethodId, m.MethodType, m.Last4, m.CardType, m.ExpirationMonth, m.ExpirationYear, m.AchHolderType,
               m.HolderFirstName, m.HolderLastName, m.IsPrimary, m.CreatedAt
        FROM Donor.PaymentMethod AS m
        WHERE m.OrganizationId = @OrganizationId AND m.DonorId = @DonorId AND m.IsDeleted = 0
        ORDER BY m.IsPrimary DESC, m.CreatedAt DESC, m.PaymentMethodId DESC;
        RETURN;
    END

    IF @ActionId = 6        -- the donor's Primary method of an organisation with its token
    BEGIN
        SELECT m.PaymentMethodId, m.OrganizationId, m.MethodType, m.Token, m.TokenSf, m.Last4, m.CardType
        FROM Donor.PaymentMethod AS m
        WHERE m.DonorId = @DonorId AND m.OrganizationId = @OrganizationId AND m.IsPrimary = 1 AND m.IsDeleted = 0;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1    -- add (or revive) a method
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM Donor.fn_UserOrganization(@DonorId) AS o WHERE o.OrganizationId = @OrganizationId AND o.IsDeleted = 0 AND o.Isaccepted = 1)
                SET @Outcome = 2;
            ELSE
            BEGIN
                SELECT @Primary = CASE WHEN EXISTS (SELECT 1 FROM Donor.PaymentMethod AS p WITH (UPDLOCK, HOLDLOCK)
                                                    WHERE p.DonorId = @DonorId AND p.OrganizationId = @OrganizationId AND p.IsPrimary = 1 AND p.IsDeleted = 0)
                                       THEN 0 ELSE 1 END;

                SELECT @PaymentMethodId = m.PaymentMethodId
                FROM Donor.PaymentMethod AS m WITH (UPDLOCK, HOLDLOCK)
                WHERE m.OrganizationId = @OrganizationId AND m.DonorId = @DonorId AND m.Token = @Token;

                IF @PaymentMethodId IS NOT NULL
                    UPDATE Donor.PaymentMethod
                    SET MethodType = @MethodType, TokenSf = @TokenSf, Last4 = @Last4, CardType = @CardType, ExpirationMonth = @ExpirationMonth,
                        ExpirationYear = @ExpirationYear, AchHolderType = @AchHolderType, HolderFirstName = @HolderFirstName,
                        HolderLastName = @HolderLastName, IsPrimary = CASE WHEN IsPrimary = 1 AND IsDeleted = 0 THEN 1 ELSE @Primary END,
                        IsDeleted = 0, UpdatedBy = @DonorId, UpdatedAt = SYSDATETIME()
                    WHERE PaymentMethodId = @PaymentMethodId;
                ELSE
                BEGIN
                    INSERT INTO Donor.PaymentMethod (DonorId, OrganizationId, MethodType, Token, TokenSf, Last4, CardType, ExpirationMonth, ExpirationYear,
                                                     AchHolderType, HolderFirstName, HolderLastName, IsPrimary, CreatedBy)
                    VALUES (@DonorId, @OrganizationId, @MethodType, @Token, @TokenSf, @Last4, @CardType, @ExpirationMonth, @ExpirationYear,
                            @AchHolderType, @HolderFirstName, @HolderLastName, @Primary, @DonorId);
                    SET @PaymentMethodId = SCOPE_IDENTITY();
                END
            END
        END

        IF @ActionId IN (2, 3)  -- make Primary / delete
        BEGIN
            SELECT @Org = m.OrganizationId, @Primary = m.IsPrimary
            FROM Donor.PaymentMethod AS m WITH (UPDLOCK, HOLDLOCK)
            WHERE m.PaymentMethodId = @PaymentMethodId AND m.DonorId = @DonorId AND m.IsDeleted = 0;

            IF @Org IS NULL
                SET @Outcome = 2;
            ELSE IF @ActionId = 3 AND @Primary = 1
                SET @Outcome = 3;
            ELSE IF @ActionId = 3
                UPDATE Donor.PaymentMethod SET IsDeleted = 1, UpdatedBy = @DonorId, UpdatedAt = SYSDATETIME() WHERE PaymentMethodId = @PaymentMethodId;
            ELSE IF @Primary = 0
            BEGIN
                UPDATE Donor.PaymentMethod
                SET IsPrimary = 0, UpdatedBy = @DonorId, UpdatedAt = SYSDATETIME()
                WHERE DonorId = @DonorId AND OrganizationId = @Org AND IsPrimary = 1 AND IsDeleted = 0;

                UPDATE Donor.PaymentMethod SET IsPrimary = 1, UpdatedBy = @DonorId, UpdatedAt = SYSDATETIME() WHERE PaymentMethodId = @PaymentMethodId;
            END
        END

        COMMIT TRANSACTION;

        SELECT @Outcome AS Outcome, ISNULL(@PaymentMethodId, 0) AS PaymentMethodId, ISNULL(m.IsPrimary, CAST(0 AS bit)) AS IsPrimary
        FROM (SELECT 1 AS One) AS x
        LEFT JOIN Donor.PaymentMethod AS m ON m.PaymentMethodId = @PaymentMethodId AND m.DonorId = @DonorId;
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
    @IsCardEnabled          bit            = NULL,
    @IsAchEnabled           bit            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @CanPay bit = 0;

    IF @ActionId NOT IN (1, 2, 3)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1        -- the key of an organisation, for a provider call
    BEGIN
        SELECT p.OrganizationId, p.ProviderOrganizationId, CONVERT(nvarchar(200), DECRYPTBYPASSPHRASE(@EncryptionKey, p.OrgKeyEncrypted)) AS OrgKey,
               p.IsActive, p.IsCardEnabled, p.IsAchEnabled
        FROM Donor.PaymentOrganization AS p
        WHERE p.OrganizationId = @OrganizationId AND p.OrgKeyEncrypted IS NOT NULL;
        RETURN;
    END

    IF @ActionId = 2        -- the settings of an organisation for its Admin (never the key)
    BEGIN
        SELECT o.OrganizationId, p.ProviderOrganizationId,
               CAST(CASE WHEN p.OrgKeyEncrypted IS NULL THEN 0 ELSE 1 END AS bit) AS HasOrgKey,
               ISNULL(p.IsCardEnabled, CAST(0 AS bit)) AS IsCardEnabled, ISNULL(p.IsAchEnabled, CAST(0 AS bit)) AS IsAchEnabled, p.SettingsUpdatedOn
        FROM dbo.Organizations AS o
        LEFT JOIN Donor.PaymentOrganization AS p ON p.OrganizationId = o.OrganizationId
        WHERE o.OrganizationId = @OrganizationId;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Organizations AS o WHERE o.OrganizationId = @OrganizationId)
            SET @Outcome = 2;
        ELSE IF EXISTS (SELECT 1 FROM Donor.PaymentOrganization AS p WITH (UPDLOCK, HOLDLOCK)
                        WHERE p.ProviderOrganizationId = @ProviderOrganizationId AND p.OrganizationId <> @OrganizationId)
            SET @Outcome = 3;
        ELSE
        BEGIN
            IF EXISTS (SELECT 1 FROM Donor.PaymentOrganization AS p WITH (UPDLOCK, HOLDLOCK) WHERE p.OrganizationId = @OrganizationId)
                UPDATE Donor.PaymentOrganization
                SET ProviderOrganizationId = @ProviderOrganizationId,
                    OrgKeyEncrypted = CASE WHEN @OrgKey IS NULL THEN OrgKeyEncrypted ELSE ENCRYPTBYPASSPHRASE(@EncryptionKey, @OrgKey) END,
                    IsCardEnabled = @IsCardEnabled, IsAchEnabled = @IsAchEnabled,
                    RegisteredOn = CASE WHEN @OrgKey IS NULL THEN RegisteredOn ELSE SYSDATETIME() END,
                    RegisteredBy = CASE WHEN @OrgKey IS NULL THEN RegisteredBy ELSE @UserId END,
                    SettingsUpdatedOn = SYSDATETIME()
                WHERE OrganizationId = @OrganizationId;
            ELSE
                INSERT INTO Donor.PaymentOrganization (OrganizationId, ProviderOrganizationId, OrgKeyEncrypted, IsCardEnabled, IsAchEnabled, RegisteredOn,
                                                       RegisteredBy, SettingsUpdatedOn)
                VALUES (@OrganizationId, @ProviderOrganizationId, CASE WHEN @OrgKey IS NULL THEN NULL ELSE ENCRYPTBYPASSPHRASE(@EncryptionKey, @OrgKey) END,
                        @IsCardEnabled, @IsAchEnabled, CASE WHEN @OrgKey IS NULL THEN NULL ELSE SYSDATETIME() END,
                        CASE WHEN @OrgKey IS NULL THEN NULL ELSE @UserId END, SYSDATETIME());

            UPDATE Donor.PaymentOrganization
            SET IsActive = CASE WHEN OrgKeyEncrypted IS NULL THEN 0 ELSE 1 END
            WHERE OrganizationId = @OrganizationId;

            SELECT @CanPay = CASE WHEN p.OrgKeyEncrypted IS NOT NULL AND (p.IsCardEnabled = 1 OR p.IsAchEnabled = 1) THEN 1 ELSE 0 END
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

CREATE OR ALTER PROCEDURE Donor.usp_PaymentRefund_Manage
    @ActionId          int,
    @DonationId        int            = NULL,
    @OrganizationId    int            = NULL,
    @Kind              tinyint        = NULL,
    @Amount            decimal(18, 2) = NULL,
    @ProviderReference varchar(100)   = NULL,
    @ProviderFuzeId    bigint         = NULL,
    @StatusCode        int            = NULL,
    @StatusMessage     nvarchar(250)  = NULL,
    @UserId            int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @Current int, @RefundId int;

    IF @ActionId NOT IN (1, 2)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1        -- a donation of the Admin's organisation paid through a saved method
    BEGIN
        SELECT d.DonationId, d.Amount, d.PaymentStatusId, d.ProviderReference, d.ProviderFuzeId, d.DonateToOrgId AS OrganizationId,
               m.MethodType, m.Token, m.TokenSf, m.CardType,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Donor.PaymentRefund AS r WHERE r.DonationId = d.DonationId AND r.IsSucceeded = 1) THEN 1 ELSE 0 END AS bit) AS HasReversal
        FROM Donor.Donations AS d
        INNER JOIN Donor.PaymentMethod AS m ON m.PaymentMethodId = d.PaymentMethodId
        WHERE d.DonationId = @DonationId AND d.DonateToOrgId = @OrganizationId AND ISNULL(d.IsDeleted, 0) = 0
          AND d.ProviderReference IS NOT NULL AND d.ProviderFuzeId IS NOT NULL;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @Current = d.PaymentStatusId
        FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
        WHERE d.DonationId = @DonationId AND ISNULL(d.IsDeleted, 0) = 0;

        IF @Current IS NULL
            SET @Outcome = 2;
        ELSE
        BEGIN
            INSERT INTO Donor.PaymentRefund (DonationId, Kind, Amount, ProviderReference, ProviderFuzeId, StatusCode, StatusMessage, IsSucceeded, CreatedBy)
            VALUES (@DonationId, @Kind, @Amount, NULLIF(LTRIM(RTRIM(@ProviderReference)), ''), @ProviderFuzeId, @StatusCode, @StatusMessage,
                    CASE WHEN @StatusCode = 0 THEN 1 ELSE 0 END, @UserId);
            SET @RefundId = SCOPE_IDENTITY();

            IF @StatusCode = 0 AND @Kind = 1 AND @Current IN (0, 1, 3)
                UPDATE Donor.Donations SET PaymentStatusId = 4 WHERE DonationId = @DonationId;
            ELSE IF @StatusCode = 0 AND @Kind = 2 AND @Current = 3
                UPDATE Donor.Donations SET PaymentStatusId = 5 WHERE DonationId = @DonationId;
            ELSE IF @StatusCode = 0
                SET @Outcome = 3;
        END

        COMMIT TRANSACTION;

        SELECT @Outcome AS Outcome, ISNULL(@RefundId, 0) AS RefundId, ISNULL(d.PaymentStatusId, -1) AS PaymentStatusId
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
