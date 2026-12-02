-- The MattMoney payment settings of an organisation move from Donor's Admin Payment Settings page to the Acutis portal (CHMS, ParishAcutis >
-- Organizations > Edit Organization > Payment Settings), owner decision 2026-12-01: one place per organisation for every product (Donor now,
-- Event later), so the table and its procedure are common objects in dbo. Donor only reads the keys to take payments.
-- Objects:
--   dbo.OrganizationPayment (OrganizationId int PK_OrganizationPayment, FK_OrganizationPayment_Organizations, ProviderOrganizationId int NULL,
--       OrgKeyEncrypted / AppKeyEncrypted varbinary(1024) NULL (ENCRYPTBYPASSPHRASE under the passphrase the API passes, MattMoney:OrgKeyEncryptionKey,
--       the SAME value in the ParishAcutis and Donor APIs; never in the database, a script or a log), IsActive, IsCardEnabled, IsAchEnabled,
--       RegisteredOn, RegisteredBy, SettingsUpdatedOn, SettingsUpdatedBy): the columns of Donor.PaymentOrganization (040, 065, 067) plus
--       SettingsUpdatedBy. RegisteredBy and SettingsUpdatedBy hold the id of the user who saved: a Donor user id on the rows copied from Donor,
--       an Acutis (CHMS) user id from now on. UX_OrganizationPayment_ProviderOrganizationId (filtered, not null): one organisation per MattMoney id.
--   Rows of Donor.PaymentOrganization copied (keys copied as they are, already encrypted under the same passphrase); then Donor.usp_PaymentProvider_Manage
--   and Donor.PaymentOrganization are dropped (only when every row is in dbo.OrganizationPayment).
--   dbo.usp_OrganizationPayment_Manage, @ActionId in order, no gap (the meanings of Donor.usp_PaymentProvider_Manage 1 to 3, 065 / 067):
--       1 = the keys of an organisation for a provider call (DefaultNumber.One; @OrganizationId, @EncryptionKey): OrganizationId,
--           ProviderOrganizationId, OrgKey and AppKey (decrypted, NULL with another passphrase), IsActive, IsCardEnabled, IsAchEnabled; no row without an OrgKey.
--       2 = the settings of an organisation for the Payment Settings tab (DefaultNumber.Two; @OrganizationId): OrganizationId, ProviderOrganizationId,
--           HasOrgKey, HasAppKey, IsCardEnabled, IsAchEnabled, SettingsUpdatedOn; no row when the organisation does not exist. Never a key.
--       3 = save the settings (DefaultNumber.Three; @OrganizationId, @ProviderOrganizationId, @OrgKey / @AppKey NULL = keep the stored one,
--           @EncryptionKey, @IsCardEnabled, @IsAchEnabled, @UserId): unknown organisation -> 2; MattMoney id held by another organisation -> 3;
--           else inserted or updated (1), IsActive = an OrgKey is stored. Payable = an OrgKey and a method; dbo.MattMoneyDetails (read by every
--           Donor and Event form and list as "can take payments") follows: payable -> MMOrganizationId and IsAchEnable (row inserted when
--           missing), not payable -> MMOrganizationId 0. Answer: Outcome, OrganizationId, CanPay.
--       Any other @ActionId: THROW 50001.
--   Donor.Menu_List: Admin 225 'Payment Settings' (066) set IsDeleted = 1 (the page is removed from Donor).
-- Indexes relied on: PK_OrganizationPayment, UX_OrganizationPayment_ProviderOrganizationId. Plan check: every ActionId reads one row by key.
-- Depends on: 040, 065, 066, 067. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'dbo.OrganizationPayment', N'U') IS NULL
    CREATE TABLE dbo.OrganizationPayment
    (
        OrganizationId         int             NOT NULL CONSTRAINT PK_OrganizationPayment PRIMARY KEY,
        ProviderOrganizationId int             NULL,
        OrgKeyEncrypted        varbinary(1024) NULL,
        AppKeyEncrypted        varbinary(1024) NULL,
        IsActive               bit             NOT NULL CONSTRAINT DF_OrganizationPayment_IsActive DEFAULT (0),
        IsCardEnabled          bit             NOT NULL CONSTRAINT DF_OrganizationPayment_IsCardEnabled DEFAULT (0),
        IsAchEnabled           bit             NOT NULL CONSTRAINT DF_OrganizationPayment_IsAchEnabled DEFAULT (0),
        RegisteredOn           datetime2       NULL,
        RegisteredBy           int             NULL,
        SettingsUpdatedOn      datetime2       NULL,
        SettingsUpdatedBy      int             NULL,
        CONSTRAINT FK_OrganizationPayment_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations (OrganizationId)
    );
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_OrganizationPayment_ProviderOrganizationId' AND object_id = OBJECT_ID(N'dbo.OrganizationPayment'))
    CREATE UNIQUE INDEX UX_OrganizationPayment_ProviderOrganizationId ON dbo.OrganizationPayment (ProviderOrganizationId) WHERE ProviderOrganizationId IS NOT NULL;
GO

-- Copy Donor's rows, then retire Donor's table and procedure (only when every row arrived).
IF OBJECT_ID(N'Donor.PaymentOrganization', N'U') IS NOT NULL
BEGIN
    BEGIN TRANSACTION;

    EXEC (N'
        INSERT INTO dbo.OrganizationPayment (OrganizationId, ProviderOrganizationId, OrgKeyEncrypted, AppKeyEncrypted, IsActive, IsCardEnabled, IsAchEnabled,
                                             RegisteredOn, RegisteredBy, SettingsUpdatedOn)
        SELECT p.OrganizationId, p.ProviderOrganizationId, p.OrgKeyEncrypted, p.AppKeyEncrypted, p.IsActive, p.IsCardEnabled, p.IsAchEnabled,
               p.RegisteredOn, p.RegisteredBy, p.SettingsUpdatedOn
        FROM Donor.PaymentOrganization AS p
        WHERE NOT EXISTS (SELECT 1 FROM dbo.OrganizationPayment AS d WHERE d.OrganizationId = p.OrganizationId)
          AND EXISTS (SELECT 1 FROM dbo.Organizations AS o WHERE o.OrganizationId = p.OrganizationId);

        IF EXISTS (SELECT 1 FROM Donor.PaymentOrganization AS p WHERE NOT EXISTS (SELECT 1 FROM dbo.OrganizationPayment AS d WHERE d.OrganizationId = p.OrganizationId))
            THROW 50071, ''Donor.PaymentOrganization has rows that could not be copied to dbo.OrganizationPayment (unknown organisation). Nothing was dropped.'', 1;');

    IF OBJECT_ID(N'Donor.usp_PaymentProvider_Manage', N'P') IS NOT NULL
        DROP PROCEDURE Donor.usp_PaymentProvider_Manage;

    DROP TABLE Donor.PaymentOrganization;

    COMMIT TRANSACTION;
END
GO

IF OBJECT_ID(N'Donor.usp_PaymentProvider_Manage', N'P') IS NOT NULL
    DROP PROCEDURE Donor.usp_PaymentProvider_Manage;
GO

CREATE OR ALTER PROCEDURE dbo.usp_OrganizationPayment_Manage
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
        FROM dbo.OrganizationPayment AS p
        WHERE p.OrganizationId = @OrganizationId AND p.OrgKeyEncrypted IS NOT NULL;
        RETURN;
    END

    IF @ActionId = 2        -- the settings of an organisation for the Payment Settings tab (never a key)
    BEGIN
        SELECT o.OrganizationId, p.ProviderOrganizationId,
               CAST(CASE WHEN p.OrgKeyEncrypted IS NULL THEN 0 ELSE 1 END AS bit) AS HasOrgKey,
               CAST(CASE WHEN p.AppKeyEncrypted IS NULL THEN 0 ELSE 1 END AS bit) AS HasAppKey,
               ISNULL(p.IsCardEnabled, CAST(0 AS bit)) AS IsCardEnabled, ISNULL(p.IsAchEnabled, CAST(0 AS bit)) AS IsAchEnabled, p.SettingsUpdatedOn
        FROM dbo.Organizations AS o
        LEFT JOIN dbo.OrganizationPayment AS p ON p.OrganizationId = o.OrganizationId
        WHERE o.OrganizationId = @OrganizationId;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Organizations AS o WHERE o.OrganizationId = @OrganizationId)
            SET @Outcome = 2;
        ELSE IF EXISTS (SELECT 1 FROM dbo.OrganizationPayment AS p WITH (UPDLOCK, HOLDLOCK)
                        WHERE p.ProviderOrganizationId = @ProviderOrganizationId AND p.OrganizationId <> @OrganizationId)
            SET @Outcome = 3;
        ELSE
        BEGIN
            IF EXISTS (SELECT 1 FROM dbo.OrganizationPayment AS p WITH (UPDLOCK, HOLDLOCK) WHERE p.OrganizationId = @OrganizationId)
                UPDATE dbo.OrganizationPayment
                SET ProviderOrganizationId = @ProviderOrganizationId,
                    OrgKeyEncrypted = CASE WHEN @OrgKey IS NULL THEN OrgKeyEncrypted ELSE ENCRYPTBYPASSPHRASE(@EncryptionKey, @OrgKey) END,
                    AppKeyEncrypted = CASE WHEN @AppKey IS NULL THEN AppKeyEncrypted ELSE ENCRYPTBYPASSPHRASE(@EncryptionKey, @AppKey) END,
                    IsCardEnabled = @IsCardEnabled, IsAchEnabled = @IsAchEnabled,
                    RegisteredOn = CASE WHEN @OrgKey IS NULL THEN RegisteredOn ELSE SYSDATETIME() END,
                    RegisteredBy = CASE WHEN @OrgKey IS NULL THEN RegisteredBy ELSE @UserId END,
                    SettingsUpdatedOn = SYSDATETIME(), SettingsUpdatedBy = @UserId
                WHERE OrganizationId = @OrganizationId;
            ELSE
                INSERT INTO dbo.OrganizationPayment (OrganizationId, ProviderOrganizationId, OrgKeyEncrypted, AppKeyEncrypted, IsCardEnabled, IsAchEnabled,
                                                     RegisteredOn, RegisteredBy, SettingsUpdatedOn, SettingsUpdatedBy)
                VALUES (@OrganizationId, @ProviderOrganizationId, CASE WHEN @OrgKey IS NULL THEN NULL ELSE ENCRYPTBYPASSPHRASE(@EncryptionKey, @OrgKey) END,
                        CASE WHEN @AppKey IS NULL THEN NULL ELSE ENCRYPTBYPASSPHRASE(@EncryptionKey, @AppKey) END,
                        @IsCardEnabled, @IsAchEnabled, CASE WHEN @OrgKey IS NULL THEN NULL ELSE SYSDATETIME() END,
                        CASE WHEN @OrgKey IS NULL THEN NULL ELSE @UserId END, SYSDATETIME(), @UserId);

            UPDATE dbo.OrganizationPayment
            SET IsActive = CASE WHEN OrgKeyEncrypted IS NULL THEN 0 ELSE 1 END
            WHERE OrganizationId = @OrganizationId;

            SELECT @CanPay = CASE WHEN p.OrgKeyEncrypted IS NOT NULL AND (p.IsCardEnabled = 1 OR p.IsAchEnabled = 1) THEN 1 ELSE 0 END
            FROM dbo.OrganizationPayment AS p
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

-- The Payment Settings page leaves Donor's Admin menu.
UPDATE Donor.Menu_List SET IsDeleted = 1 WHERE RoleId = 2 AND Menu_Id = 225 AND IsDeleted = 0;
GO
