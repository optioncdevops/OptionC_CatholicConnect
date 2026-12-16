-- Virtual Store (Parish) payment account: the Application Key is no longer used (owner request 2026-12-15: a parish has only its Organization Key). Only for the Parish database (optionccom_parish).
-- Depends on 670 (Parish.StorePaymentAccount, Parish.fn_StorePaymentCanPay, Parish.usp_StorePaymentAccount_Manage). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
-- Objects:
--   Parish.fn_StorePaymentCanPay re-created (text of 670 without the Application Key): the account is ready when it is active (an Organization Key is saved) and takes a card or an eCheck. This is the rule
--     the Online Payment Enabled switch (Parish.usp_StorePayment_Manage ActionId 2, -47) and the checkout (CanPay) read, so a parish with an Organization Key and a method can now turn online payment on.
--   Parish.usp_StorePaymentAccount_Manage re-created (text of 670), @ActionId 1 to 3 unchanged in meaning, without @AppKey: 1 no longer answers AppKey, 2 no longer answers HasAppKey, 3 no longer takes or
--     writes an Application Key and answers Result, HasOrgKey and CanPay (the key and a method). The parameter list loses @AppKey, so the API of this change is deployed with this script.
--   Parish.StorePaymentAccount.AppKeyEncrypted is left in place and unused (no data is dropped here); a later script can drop it once the owner agrees.
-- Indexes relied on: PK of Parish.StorePaymentAccount, UX_StorePaymentAccount_ProviderOrganizationId. Plan check: every ActionId reads or writes one row by key.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER FUNCTION Parish.fn_StorePaymentCanPay (@ParishId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(CASE WHEN ISNULL(ss.IsEnabled, 0) = 1 AND ISNULL(os.OrderingEnabled, 0) = 1 AND ISNULL(ps.OnlinePaymentEnabled, 0) = 1
                      AND ISNULL(pa.IsActive, 0) = 1 AND (ISNULL(pa.IsCardEnabled, 0) = 1 OR ISNULL(pa.IsAchEnabled, 0) = 1)
                      AND pa.OrgKeyEncrypted IS NOT NULL THEN 1 ELSE 0 END AS bit) AS CanPay,
           CAST(0 AS bit) AS AllowPayAtPickup,
           ISNULL(ps.PaymentHoldMinutes, 30) AS PaymentHoldMinutes,
           CAST(CASE WHEN ISNULL(pa.IsActive, 0) = 1 AND (ISNULL(pa.IsCardEnabled, 0) = 1 OR ISNULL(pa.IsAchEnabled, 0) = 1)
                      AND pa.OrgKeyEncrypted IS NOT NULL THEN 1 ELSE 0 END AS bit) AS AccountReady,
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
    @EncryptionKey          nvarchar(200)  = NULL,
    @IsCardEnabled          bit            = NULL,
    @IsAchEnabled           bit            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Result int = 0, @HasOrgKey bit = 0, @CanPay bit = 0;

    IF @ActionId NOT IN (1, 2, 3)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1        -- the key of a parish, for a provider call
    BEGIN
        SELECT p.ParishId, p.ProviderOrganizationId, CONVERT(nvarchar(200), DECRYPTBYPASSPHRASE(@EncryptionKey, p.OrgKeyEncrypted)) AS OrgKey,
               p.IsActive, p.IsCardEnabled, p.IsAchEnabled
        FROM Parish.StorePaymentAccount AS p
        WHERE p.ParishId = @ParishId AND p.OrgKeyEncrypted IS NOT NULL;
        RETURN;
    END

    IF @ActionId = 2        -- the settings of a parish for its Admin (never a key)
    BEGIN
        SELECT d.Id AS ParishId, p.ProviderOrganizationId,
               CAST(CASE WHEN p.OrgKeyEncrypted IS NULL THEN 0 ELSE 1 END AS bit) AS HasOrgKey,
               CAST(ISNULL(p.IsCardEnabled, 0) AS bit) AS IsCardEnabled, CAST(ISNULL(p.IsAchEnabled, 0) AS bit) AS IsAchEnabled, p.UpdatedAt AS SettingsUpdatedOn
        FROM dbo.Parish AS d
        LEFT JOIN Parish.StorePaymentAccount AS p ON p.ParishId = d.Id
        WHERE d.Id = @ParishId AND d.IsDeleted = 0;
        RETURN;
    END

    SET @OrgKey = NULLIF(LTRIM(RTRIM(@OrgKey)), N'');

    IF @IsCardEnabled IS NULL OR @IsAchEnabled IS NULL OR @ProviderOrganizationId IS NULL OR @ProviderOrganizationId < 1
       OR (@OrgKey IS NOT NULL AND (@EncryptionKey IS NULL OR LEN(@EncryptionKey) < 32))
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
                    IsCardEnabled = @IsCardEnabled, IsAchEnabled = @IsAchEnabled, UpdatedBy = @UserId, UpdatedAt = @Now
                WHERE ParishId = @ParishId;

                IF @@ROWCOUNT = 0
                    INSERT INTO Parish.StorePaymentAccount (ParishId, ProviderOrganizationId, OrgKeyEncrypted, IsActive, IsCardEnabled, IsAchEnabled, CreatedBy, CreatedAt, UpdatedBy, UpdatedAt)
                    VALUES (@ParishId, @ProviderOrganizationId, CASE WHEN @OrgKey IS NOT NULL THEN ENCRYPTBYPASSPHRASE(@EncryptionKey, @OrgKey) END, 0, @IsCardEnabled, @IsAchEnabled, @UserId, @Now, @UserId, @Now);

                UPDATE Parish.StorePaymentAccount SET IsActive = CASE WHEN OrgKeyEncrypted IS NULL THEN 0 ELSE 1 END WHERE ParishId = @ParishId;

                SELECT @HasOrgKey = CASE WHEN OrgKeyEncrypted IS NULL THEN 0 ELSE 1 END,
                       @CanPay = CASE WHEN OrgKeyEncrypted IS NOT NULL AND (IsCardEnabled = 1 OR IsAchEnabled = 1) THEN 1 ELSE 0 END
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

    SELECT @Result AS Result, @HasOrgKey AS HasOrgKey, @CanPay AS CanPay;
END
GO
