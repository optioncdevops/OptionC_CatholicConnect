-- The MattMoney AppKey per organisation (Donor phase 9 rework, contract v3, 2026-11-30). In MattMoney an AppKey belongs to one product of
-- one organisation (MattMoney checks ACH.ServiceProduct by OrgId and AppKey), so one AppKey in the Donor settings could serve only one
-- organisation. Each organisation's "Catholic Connect Donor" product key is now entered on Payment Settings with its OrgKey and stored the same
-- way: only encrypted with ENCRYPTBYPASSPHRASE under the passphrase the API passes (MattMoney:OrgKeyEncryptionKey), never returned.
-- Objects:
--   Donor.PaymentOrganization, guarded ADD: AppKeyEncrypted varbinary(1024) NULL.
--   Donor.usp_PaymentProvider_Manage re-created (text of 065 plus the AppKey), ActionIds unchanged:
--       1 = the keys of an organisation for a provider call: + AppKey (decrypted; NULL when none or another passphrase).
--       2 = the settings for its Admin: + HasAppKey (never the key).
--       3 = save the settings: + @AppKey (NULL = keep the stored one), encrypted like @OrgKey.
--       Any other @ActionId: THROW 50001.
-- Indexes relied on: PK_PaymentOrganization, UX_PaymentOrganization_ProviderOrganizationId. Plan check: every ActionId reads one row by key.
-- Depends on: 040, 065. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'Donor.PaymentOrganization', N'AppKeyEncrypted') IS NULL
    ALTER TABLE Donor.PaymentOrganization ADD AppKeyEncrypted varbinary(1024) NULL;
GO

CREATE OR ALTER PROCEDURE Donor.usp_PaymentProvider_Manage
    @ActionId               int,
    @OrganizationId         int            = NULL,
    @ProviderOrganizationId int            = NULL,
    @OrgKey                 nvarchar(200)  = NULL,
    @AppKey                 nvarchar(200)  = NULL,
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

    IF @ActionId = 1        -- the keys of an organisation, for a provider call
    BEGIN
        SELECT p.OrganizationId, p.ProviderOrganizationId, CONVERT(nvarchar(200), DECRYPTBYPASSPHRASE(@EncryptionKey, p.OrgKeyEncrypted)) AS OrgKey,
               CONVERT(nvarchar(200), DECRYPTBYPASSPHRASE(@EncryptionKey, p.AppKeyEncrypted)) AS AppKey,
               p.IsActive, p.IsCardEnabled, p.IsAchEnabled
        FROM Donor.PaymentOrganization AS p
        WHERE p.OrganizationId = @OrganizationId AND p.OrgKeyEncrypted IS NOT NULL;
        RETURN;
    END

    IF @ActionId = 2        -- the settings of an organisation for its Admin (never a key)
    BEGIN
        SELECT o.OrganizationId, p.ProviderOrganizationId,
               CAST(CASE WHEN p.OrgKeyEncrypted IS NULL THEN 0 ELSE 1 END AS bit) AS HasOrgKey,
               CAST(CASE WHEN p.AppKeyEncrypted IS NULL THEN 0 ELSE 1 END AS bit) AS HasAppKey,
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
                    AppKeyEncrypted = CASE WHEN @AppKey IS NULL THEN AppKeyEncrypted ELSE ENCRYPTBYPASSPHRASE(@EncryptionKey, @AppKey) END,
                    IsCardEnabled = @IsCardEnabled, IsAchEnabled = @IsAchEnabled,
                    RegisteredOn = CASE WHEN @OrgKey IS NULL THEN RegisteredOn ELSE SYSDATETIME() END,
                    RegisteredBy = CASE WHEN @OrgKey IS NULL THEN RegisteredBy ELSE @UserId END,
                    SettingsUpdatedOn = SYSDATETIME()
                WHERE OrganizationId = @OrganizationId;
            ELSE
                INSERT INTO Donor.PaymentOrganization (OrganizationId, ProviderOrganizationId, OrgKeyEncrypted, AppKeyEncrypted, IsCardEnabled, IsAchEnabled,
                                                       RegisteredOn, RegisteredBy, SettingsUpdatedOn)
                VALUES (@OrganizationId, @ProviderOrganizationId, CASE WHEN @OrgKey IS NULL THEN NULL ELSE ENCRYPTBYPASSPHRASE(@EncryptionKey, @OrgKey) END,
                        CASE WHEN @AppKey IS NULL THEN NULL ELSE ENCRYPTBYPASSPHRASE(@EncryptionKey, @AppKey) END,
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
