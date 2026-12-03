-- Virtual Store (Parish) MattMoney payments, one script (owner request 2026-12-01, the move of the store to MattMoney's partner token API, the model of Donor phase 9 contract v3 and Event script 635).
-- It merges the former scripts 638 (payment account, step A), 639 (webhook lookup, step C) and 640 (payment method kept on the attempt); nothing else changed.
-- Only for the Parish database (optionccom_parish). Depends on 594 (Parish.StorePaymentAccount, Parish.StorePaymentAttempt), 595 and 600 (Parish.fn_StorePaymentCanPay). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_parish.
--
-- Part 1, payment account: the payment settings of a parish become a copy of Donor's and Event's Payment Settings: MattMoney's organisation id, the Organization Key and the Application Key of
-- the parish's own store product (both stored only encrypted with ENCRYPTBYPASSPHRASE under the passphrase the API passes, MattMoney:OrgKeyEncryptionKey, never in the database or a script,
-- never returned to a browser or logged) and the accepted methods (card, eCheck).
-- Objects:
--   Parish.StorePaymentAccount, guarded ADD: AppKeyEncrypted varbinary(1024) NULL, IsAchEnabled bit NOT NULL DEFAULT 0; the filtered unique index UX_StorePaymentAccount_ProviderOrganizationId
--     (one parish per MattMoney organisation id). IsActive is now maintained by the procedure: 1 while an Organization Key is saved (there is no Active switch any more).
--   Parish.usp_StorePaymentAccount_Manage (new), @ActionId in ascending order with no gaps:
--       1 = the keys of a parish for a provider call (@ParishId, @EncryptionKey): ProviderOrganizationId, OrgKey and AppKey (decrypted; NULL when none or another passphrase), IsActive, IsCardEnabled, IsAchEnabled;
--           no row when no Organization Key is saved.
--       2 = the settings of a parish for its Admin (@ParishId; never a key): ProviderOrganizationId, HasOrgKey, HasAppKey, IsCardEnabled, IsAchEnabled, UpdatedAt; no row for an unknown parish.
--       3 = save (@ParishId, @UserId, @ProviderOrganizationId, @OrgKey and @AppKey (NULL keeps the stored one), @EncryptionKey, @IsCardEnabled, @IsAchEnabled): Result 1 saved, 0 unknown parish, -11 invalid
--           (a key without a passphrase of 32 or more characters, an id below 1), -61 the MattMoney id belongs to another parish; with HasOrgKey, HasAppKey and CanPay (both keys and a method).
--   Parish.fn_StorePaymentCanPay re-created (text of 600): the account is ready when it is active (an Organization Key is saved), takes a card or an eCheck and holds both keys.
-- Indexes relied on: PK of Parish.StorePaymentAccount, UX_StorePaymentAccount_ProviderOrganizationId. Plan check: every ActionId reads or writes one row by key.
--
-- Part 2, webhook lookup (step C): MattMoney tells the store the final word on a bank debit (and a void, a refund, a return, a dispute) with an unsigned webhook that names only its own
-- transaction reference (TransRefID), so the store has to find its payment attempt by that reference. The webhook is then applied through the existing procedure (Parish.usp_StorePayment_Manage ActionId 6).
-- Objects:
--   IX_StorePaymentAttempt_GatewayReference on Parish.StorePaymentAttempt (GatewayReference) INCLUDE (ParishId, Amount, Status), filtered on a reference that is set: the lookup of the webhook
--     (the unique index of 594 starts with ParishId, so it cannot serve a lookup by reference alone).
--   Parish.usp_StorePayment_FindByReference (new): @GatewayReference -> the attempts with that reference (AttemptId, ParishId, Amount, Status); a TransRefID is unique per MattMoney organisation, so
--     two parishes could share one in theory: the service picks the parish whose Organization Key the webhook carries. No row when the reference is unknown.
-- Indexes relied on: IX_StorePaymentAttempt_GatewayReference. Plan check: one index seek.
-- Part 3, payment method (the columns, the fuzeID and Parish.usp_StorePaymentMethod_Record): see its own header further down.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'Parish.StorePaymentAccount', N'AppKeyEncrypted') IS NULL
    ALTER TABLE Parish.StorePaymentAccount ADD AppKeyEncrypted varbinary(1024) NULL;
GO
IF COL_LENGTH(N'Parish.StorePaymentAccount', N'IsAchEnabled') IS NULL
    ALTER TABLE Parish.StorePaymentAccount ADD IsAchEnabled bit NOT NULL CONSTRAINT DF_StorePaymentAccount_IsAchEnabled DEFAULT (0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_StorePaymentAccount_ProviderOrganizationId' AND object_id = OBJECT_ID(N'Parish.StorePaymentAccount'))
    CREATE UNIQUE INDEX UX_StorePaymentAccount_ProviderOrganizationId ON Parish.StorePaymentAccount (ProviderOrganizationId) WHERE ProviderOrganizationId IS NOT NULL;
GO

CREATE OR ALTER FUNCTION Parish.fn_StorePaymentCanPay (@ParishId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(CASE WHEN ISNULL(ss.IsEnabled, 0) = 1 AND ISNULL(os.OrderingEnabled, 0) = 1 AND ISNULL(ps.OnlinePaymentEnabled, 0) = 1
                      AND ISNULL(pa.IsActive, 0) = 1 AND (ISNULL(pa.IsCardEnabled, 0) = 1 OR ISNULL(pa.IsAchEnabled, 0) = 1)
                      AND pa.OrgKeyEncrypted IS NOT NULL AND pa.AppKeyEncrypted IS NOT NULL THEN 1 ELSE 0 END AS bit) AS CanPay,
           CAST(0 AS bit) AS AllowPayAtPickup,
           ISNULL(ps.PaymentHoldMinutes, 30) AS PaymentHoldMinutes,
           CAST(CASE WHEN ISNULL(pa.IsActive, 0) = 1 AND (ISNULL(pa.IsCardEnabled, 0) = 1 OR ISNULL(pa.IsAchEnabled, 0) = 1)
                      AND pa.OrgKeyEncrypted IS NOT NULL AND pa.AppKeyEncrypted IS NOT NULL THEN 1 ELSE 0 END AS bit) AS AccountReady,
           pa.ProviderOrganizationId
    FROM (SELECT 1 AS One) AS o
    LEFT JOIN Parish.StoreSetting AS ss ON ss.ParishId = @ParishId
    LEFT JOIN Parish.StoreOrderSetting AS os ON os.ParishId = @ParishId
    LEFT JOIN Parish.StorePaymentSetting AS ps ON ps.ParishId = @ParishId
    LEFT JOIN Parish.StorePaymentAccount AS pa ON pa.ParishId = @ParishId
);
GO

CREATE OR ALTER PROCEDURE Parish.usp_StorePaymentAccount_Manage
    @ActionId               int,
    @ParishId               int            = NULL,
    @UserId                 int            = NULL,
    @ProviderOrganizationId int            = NULL,
    @OrgKey                 nvarchar(200)  = NULL,
    @AppKey                 nvarchar(200)  = NULL,
    @EncryptionKey          nvarchar(200)  = NULL,
    @IsCardEnabled          bit            = NULL,
    @IsAchEnabled           bit            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Result int = 0, @HasOrgKey bit = 0, @HasAppKey bit = 0, @CanPay bit = 0;

    IF @ActionId NOT IN (1, 2, 3)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1        -- the keys of a parish, for a provider call
    BEGIN
        SELECT p.ParishId, p.ProviderOrganizationId, CONVERT(nvarchar(200), DECRYPTBYPASSPHRASE(@EncryptionKey, p.OrgKeyEncrypted)) AS OrgKey,
               CONVERT(nvarchar(200), DECRYPTBYPASSPHRASE(@EncryptionKey, p.AppKeyEncrypted)) AS AppKey,
               p.IsActive, p.IsCardEnabled, p.IsAchEnabled
        FROM Parish.StorePaymentAccount AS p
        WHERE p.ParishId = @ParishId AND p.OrgKeyEncrypted IS NOT NULL;
        RETURN;
    END

    IF @ActionId = 2        -- the settings of a parish for its Admin (never a key)
    BEGIN
        SELECT d.Id AS ParishId, p.ProviderOrganizationId,
               CAST(CASE WHEN p.OrgKeyEncrypted IS NULL THEN 0 ELSE 1 END AS bit) AS HasOrgKey,
               CAST(CASE WHEN p.AppKeyEncrypted IS NULL THEN 0 ELSE 1 END AS bit) AS HasAppKey,
               CAST(ISNULL(p.IsCardEnabled, 0) AS bit) AS IsCardEnabled, CAST(ISNULL(p.IsAchEnabled, 0) AS bit) AS IsAchEnabled, p.UpdatedAt AS SettingsUpdatedOn
        FROM dbo.Parish AS d
        LEFT JOIN Parish.StorePaymentAccount AS p ON p.ParishId = d.Id
        WHERE d.Id = @ParishId AND d.IsDeleted = 0;
        RETURN;
    END

    SET @OrgKey = NULLIF(LTRIM(RTRIM(@OrgKey)), N'');
    SET @AppKey = NULLIF(LTRIM(RTRIM(@AppKey)), N'');

    IF @IsCardEnabled IS NULL OR @IsAchEnabled IS NULL OR @ProviderOrganizationId IS NULL OR @ProviderOrganizationId < 1
       OR ((@OrgKey IS NOT NULL OR @AppKey IS NOT NULL) AND (@EncryptionKey IS NULL OR LEN(@EncryptionKey) < 32))
        SET @Result = -11;
    ELSE IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        SET @Result = 0;
    ELSE
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM Parish.StorePaymentAccount AS p WITH (UPDLOCK, HOLDLOCK) WHERE p.ProviderOrganizationId = @ProviderOrganizationId AND p.ParishId <> @ParishId)
                SET @Result = -61;
            ELSE
            BEGIN
                UPDATE Parish.StorePaymentAccount
                SET ProviderOrganizationId = @ProviderOrganizationId,
                    OrgKeyEncrypted = CASE WHEN @OrgKey IS NOT NULL THEN ENCRYPTBYPASSPHRASE(@EncryptionKey, @OrgKey) ELSE OrgKeyEncrypted END,
                    AppKeyEncrypted = CASE WHEN @AppKey IS NOT NULL THEN ENCRYPTBYPASSPHRASE(@EncryptionKey, @AppKey) ELSE AppKeyEncrypted END,
                    IsCardEnabled = @IsCardEnabled, IsAchEnabled = @IsAchEnabled, UpdatedBy = @UserId, UpdatedAt = @Now
                WHERE ParishId = @ParishId;

                IF @@ROWCOUNT = 0
                    INSERT INTO Parish.StorePaymentAccount (ParishId, ProviderOrganizationId, OrgKeyEncrypted, AppKeyEncrypted, IsActive, IsCardEnabled, IsAchEnabled, CreatedBy, CreatedAt, UpdatedBy, UpdatedAt)
                    VALUES (@ParishId, @ProviderOrganizationId, CASE WHEN @OrgKey IS NOT NULL THEN ENCRYPTBYPASSPHRASE(@EncryptionKey, @OrgKey) END,
                            CASE WHEN @AppKey IS NOT NULL THEN ENCRYPTBYPASSPHRASE(@EncryptionKey, @AppKey) END, 0, @IsCardEnabled, @IsAchEnabled, @UserId, @Now, @UserId, @Now);

                UPDATE Parish.StorePaymentAccount SET IsActive = CASE WHEN OrgKeyEncrypted IS NULL THEN 0 ELSE 1 END WHERE ParishId = @ParishId;

                SELECT @HasOrgKey = CASE WHEN OrgKeyEncrypted IS NULL THEN 0 ELSE 1 END, @HasAppKey = CASE WHEN AppKeyEncrypted IS NULL THEN 0 ELSE 1 END,
                       @CanPay = CASE WHEN OrgKeyEncrypted IS NOT NULL AND AppKeyEncrypted IS NOT NULL AND (IsCardEnabled = 1 OR IsAchEnabled = 1) THEN 1 ELSE 0 END
                FROM Parish.StorePaymentAccount WHERE ParishId = @ParishId;

                SET @Result = 1;
            END

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END

    SELECT @Result AS Result, @HasOrgKey AS HasOrgKey, @HasAppKey AS HasAppKey, @CanPay AS CanPay;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_StorePaymentAttempt_GatewayReference' AND object_id = OBJECT_ID(N'Parish.StorePaymentAttempt'))
    CREATE NONCLUSTERED INDEX IX_StorePaymentAttempt_GatewayReference ON Parish.StorePaymentAttempt (GatewayReference) INCLUDE (ParishId, Amount, Status) WHERE GatewayReference IS NOT NULL;
GO

CREATE OR ALTER PROCEDURE Parish.usp_StorePayment_FindByReference
    @GatewayReference nvarchar(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT a.Id AS AttemptId, a.ParishId, a.Amount, a.Status
    FROM Parish.StorePaymentAttempt AS a
    WHERE a.GatewayReference = @GatewayReference AND a.GatewayReference IS NOT NULL;
END
GO

-- ====================================================================================================
-- Part 3, payment method (former 640_Parish_StorePaymentMethod.sql)
-- ====================================================================================================
-- Virtual Store (Parish) payment method and MattMoney transaction kept on the payment attempt (owner request 2026-12-01: implement the store payment like Donor's, contract v3
-- .claude/phases/Donor/phase-9-mattmoney/CONTRACT.md, "we take the credit card and eCheck on our side and store the transactions on our side"). Donor keeps, per payment, the method used (the token,
-- the last 4 digits, the card type, the expiry, the holder type and names; never the full number, the CVV, the routing or the account number) and MattMoney's fuzeID, because a void or a refund
-- (CCVoid / ACHVoid / CCRefund / ACHRefund) needs TransRefID, FuzeID, Token and the amount. The store did not keep them, so a store payment could not be voided or refunded through MattMoney.
-- Only for the Parish database (optionccom_parish). Depends on 594 (Parish.StorePaymentAttempt). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
-- Objects:
--   Parish.StorePaymentAttempt, guarded ADD (all NULL: the attempts of the hosted-page flow and the legacy rows keep NULL): MethodType tinyint (1 Card, 2 eCheck), CardType tinyint (1 Amex, 2 Discover,
--     3 MasterCard, 4 Visa), Last4 char(4), ExpirationMonth tinyint, ExpirationYear smallint, AchHolderType tinyint (0 Personal, 1 Business), HolderFirstName / HolderLastName nvarchar(32),
--     Token varchar(25), TokenSf varchar(25) (MattMoney's token of the stored account, as Donor.PaymentMethod keeps it), ProviderFuzeId bigint (MattMoney's fuzeID of the sale).
--   Parish.usp_StorePaymentMethod_Record (new): @ParishId, @AttemptId and the columns above, written once the account is stored and again with @FuzeId once the sale is answered (a NULL @FuzeId keeps
--     the stored one). Result 1 written, 0 unknown attempt or another parish's attempt, -11 a value out of range.
-- Indexes relied on: PK of Parish.StorePaymentAttempt. Plan check: one row by key.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'Parish.StorePaymentAttempt', N'MethodType') IS NULL ALTER TABLE Parish.StorePaymentAttempt ADD MethodType tinyint NULL;
GO
IF COL_LENGTH(N'Parish.StorePaymentAttempt', N'CardType') IS NULL ALTER TABLE Parish.StorePaymentAttempt ADD CardType tinyint NULL;
GO
IF COL_LENGTH(N'Parish.StorePaymentAttempt', N'Last4') IS NULL ALTER TABLE Parish.StorePaymentAttempt ADD Last4 char(4) NULL;
GO
IF COL_LENGTH(N'Parish.StorePaymentAttempt', N'ExpirationMonth') IS NULL ALTER TABLE Parish.StorePaymentAttempt ADD ExpirationMonth tinyint NULL;
GO
IF COL_LENGTH(N'Parish.StorePaymentAttempt', N'ExpirationYear') IS NULL ALTER TABLE Parish.StorePaymentAttempt ADD ExpirationYear smallint NULL;
GO
IF COL_LENGTH(N'Parish.StorePaymentAttempt', N'AchHolderType') IS NULL ALTER TABLE Parish.StorePaymentAttempt ADD AchHolderType tinyint NULL;
GO
IF COL_LENGTH(N'Parish.StorePaymentAttempt', N'HolderFirstName') IS NULL ALTER TABLE Parish.StorePaymentAttempt ADD HolderFirstName nvarchar(32) NULL;
GO
IF COL_LENGTH(N'Parish.StorePaymentAttempt', N'HolderLastName') IS NULL ALTER TABLE Parish.StorePaymentAttempt ADD HolderLastName nvarchar(32) NULL;
GO
IF COL_LENGTH(N'Parish.StorePaymentAttempt', N'Token') IS NULL ALTER TABLE Parish.StorePaymentAttempt ADD Token varchar(25) NULL;
GO
IF COL_LENGTH(N'Parish.StorePaymentAttempt', N'TokenSf') IS NULL ALTER TABLE Parish.StorePaymentAttempt ADD TokenSf varchar(25) NULL;
GO
IF COL_LENGTH(N'Parish.StorePaymentAttempt', N'ProviderFuzeId') IS NULL ALTER TABLE Parish.StorePaymentAttempt ADD ProviderFuzeId bigint NULL;
GO

CREATE OR ALTER PROCEDURE Parish.usp_StorePaymentMethod_Record
    @ParishId        int,
    @AttemptId       int,
    @MethodType      tinyint       = NULL,
    @CardType        tinyint       = NULL,
    @Last4           char(4)       = NULL,
    @ExpirationMonth tinyint       = NULL,
    @ExpirationYear  smallint      = NULL,
    @AchHolderType   tinyint       = NULL,
    @HolderFirstName nvarchar(32)  = NULL,
    @HolderLastName  nvarchar(32)  = NULL,
    @Token           varchar(25)   = NULL,
    @TokenSf         varchar(25)   = NULL,
    @FuzeId          bigint        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ParishId IS NULL OR @AttemptId IS NULL OR @MethodType NOT IN (1, 2) OR @CardType NOT BETWEEN 1 AND 4 OR @AchHolderType NOT IN (0, 1) OR @ExpirationMonth NOT BETWEEN 1 AND 12 OR @FuzeId <= 0
    BEGIN
        SELECT CAST(-11 AS int) AS Result;
        RETURN;
    END;

    UPDATE Parish.StorePaymentAttempt
    SET MethodType = ISNULL(@MethodType, MethodType),
        CardType = ISNULL(@CardType, CardType),
        Last4 = ISNULL(@Last4, Last4),
        ExpirationMonth = ISNULL(@ExpirationMonth, ExpirationMonth),
        ExpirationYear = ISNULL(@ExpirationYear, ExpirationYear),
        AchHolderType = ISNULL(@AchHolderType, AchHolderType),
        HolderFirstName = ISNULL(@HolderFirstName, HolderFirstName),
        HolderLastName = ISNULL(@HolderLastName, HolderLastName),
        Token = ISNULL(@Token, Token),
        TokenSf = ISNULL(@TokenSf, TokenSf),
        ProviderFuzeId = ISNULL(@FuzeId, ProviderFuzeId)
    WHERE Id = @AttemptId AND ParishId = @ParishId;

    SELECT CAST(CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS int) AS Result;
END
GO
