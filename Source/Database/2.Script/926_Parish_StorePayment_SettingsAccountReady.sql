-- NOTE: this script also holds what was script 927 (ordering follows Online Payment; there is no Ordering Enabled switch). Part 0 = payment account without the Application Key (was 914); part 1 = settings read answers AccountReady; part 2 = ordering follows Online Payment.
-- Check scripts: Source/Tests/Database/Parish/virtual-store/db-test-926-settings-account-ready.sql and db-test-927-ordering-follows-online-payment.sql
-- ===== Part 0 (was script 914: payment account without the Application Key) =====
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

-- ===== Part 1 (was the first 926: settings read answers AccountReady) =====
GO

-- Virtual Store (Parish): the payment settings read (Parish.usp_StorePayment_Manage ActionId 1) answers AccountReady, the database's own "can the parish take payments" answer (Parish.fn_StorePaymentCanPay, script 670).
-- Why: the Store Settings switch "Online Payment Enabled" decided "account ready" in the browser from HasKey, IsActive and IsCardEnabled, while the rule of script 670 also needs the Application Key and a method (card or eCheck),
--      so a parish without an Application Key got an enabled switch and the save was refused with -47 "Online payment is not available at the moment."
-- Change: ONE column added to the ActionId 1 select (cp.AccountReady). The rest of the procedure is the live definition, patched in place; nothing else changes. Re-runnable: a procedure that already answers AccountReady is left as it is.
-- Only for the Parish database (optionccom_parish). Depends on 598 and 670. Run with sqlcmd -C -I -b -d optionccom_parish.
-- Check: Source/Tests/Database/Parish/virtual-store/db-test-926-settings-account-ready.sql.

DECLARE @Definition nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_StorePayment_Manage'));

IF @Definition IS NULL
    THROW 50001, 'Parish.usp_StorePayment_Manage does not exist: run 595 and 598 first.', 1;

IF @Definition NOT LIKE N'%cp.AccountReady%'
BEGIN
    DECLARE @Old nvarchar(100) = N'pa.LastSettingsPushAt, cp.CanPay',
            @New nvarchar(100) = N'pa.LastSettingsPushAt, cp.CanPay, cp.AccountReady';

    IF @Definition NOT LIKE N'%' + @Old + N'%'
        THROW 50002, 'The ActionId 1 select of Parish.usp_StorePayment_Manage is not the expected text: check 598 before running this script.', 1;

    SET @Definition = REPLACE(@Definition, @Old, @New);
    -- The live text starts with "CREATE   PROCEDURE" (three spaces) in the development database, so a REPLACE of a fixed "CREATE PROCEDURE" does not match and the CREATE fails with
    -- "There is already an object named": keep everything from the word PROCEDURE and put ALTER in front, whatever the spacing or "OR ALTER" before it.
    SET @Definition = N'ALTER ' + SUBSTRING(@Definition, CHARINDEX(N'PROCEDURE', @Definition), LEN(@Definition));

    EXEC sys.sp_executesql @Definition;
END
GO

-- ===== Part 2 (was script 927) =====
-- Virtual Store (Parish): there is no separate "Ordering Enabled" setting any more; members can order exactly when Online Payment Enabled is on (owner request 2026-12-16).
-- Only for the Parish database (optionccom_parish). Depends on 583 (Parish.StoreOrderSetting), 598 and 926 (Parish.usp_StorePayment_Manage), 883 (Parish.usp_StoreOrder_Manage). Re-runnable.
-- Run with sqlcmd -C -I -b -d optionccom_parish.
-- Why: a parish that turned Online Payment on and had a ready MattMoney account still showed "Online Ordering Not Available Yet" and no cart, because the cart also needed Parish.StoreOrderSetting.OrderingEnabled,
--      a second switch on the Order Settings tab that nobody had to find. Every shop and order procedure (usp_StoreShop_Manage, usp_StoreOrder_Manage, Parish.fn_StorePaymentCanPay) reads that column.
-- Change (the column stays, now a mirror that is never entered by hand, so none of those procedures is rewritten):
--   1. One-off sync: OrderingEnabled = StorePaymentSetting.OnlinePaymentEnabled for every parish with a payment setting (a missing order settings row is created with the column defaults).
--   2. Parish.usp_StorePayment_Manage ActionId 2 (save the payment settings): the same transaction writes OrderingEnabled = @OnlinePaymentEnabled (row created when missing).
--   3. Parish.usp_StoreOrder_Manage ActionId 9 (save the Order Settings): @OrderingEnabled is no longer required or written; OrderingEnabled is the parish's OnlinePaymentEnabled (0 when it has no payment setting), so the
--      Order Settings page can never switch ordering on or off.
-- Both procedures are patched in place in their live text (the text of 598 + 926 and of 883), each patch is skipped when its anchor is gone (already patched); a missing procedure stops the script.
-- Check: Source/Tests/Database/Parish/virtual-store/db-test-927-ordering-follows-online-payment.sql.

-- 1. one-off sync
UPDATE os
SET os.OrderingEnabled = ps.OnlinePaymentEnabled, os.UpdatedAt = SYSUTCDATETIME()
FROM Parish.StoreOrderSetting AS os
INNER JOIN Parish.StorePaymentSetting AS ps ON ps.ParishId = os.ParishId
WHERE os.OrderingEnabled <> ps.OnlinePaymentEnabled;

INSERT INTO Parish.StoreOrderSetting (ParishId, OrderingEnabled, UpdatedBy, UpdatedAt)
SELECT ps.ParishId, ps.OnlinePaymentEnabled, ps.UpdatedBy, SYSUTCDATETIME()
FROM Parish.StorePaymentSetting AS ps
WHERE ps.OnlinePaymentEnabled = 1
  AND NOT EXISTS (SELECT 1 FROM Parish.StoreOrderSetting AS os WHERE os.ParishId = ps.ParishId);
GO

-- 2. saving the payment settings keeps ordering in step
DECLARE @Definition nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_StorePayment_Manage'));

IF @Definition IS NULL
    THROW 50001, 'Parish.usp_StorePayment_Manage does not exist: run 595 and 598 first.', 1;

DECLARE @Anchor nvarchar(100) = N'SET @SetRes = 1;';

IF CHARINDEX(N'ordering follows online payment', @Definition) = 0
BEGIN
    IF (LEN(@Definition) - LEN(REPLACE(@Definition, @Anchor, N''))) / LEN(@Anchor) <> 1
        THROW 50002, 'The save of the payment settings (ActionId 2) of Parish.usp_StorePayment_Manage is not the expected text: check 598 before running this script.', 1;

    DECLARE @Mirror nvarchar(max) =
        N'-- ordering follows online payment (script 927): members order exactly when online payment is on' + NCHAR(13) + NCHAR(10) +
        N'                IF EXISTS (SELECT 1 FROM Parish.StoreOrderSetting WHERE ParishId = @ParishId)' + NCHAR(13) + NCHAR(10) +
        N'                    UPDATE Parish.StoreOrderSetting SET OrderingEnabled = @OnlinePaymentEnabled, UpdatedBy = @UserId, UpdatedAt = @Now WHERE ParishId = @ParishId;' + NCHAR(13) + NCHAR(10) +
        N'                ELSE' + NCHAR(13) + NCHAR(10) +
        N'                    INSERT INTO Parish.StoreOrderSetting (ParishId, OrderingEnabled, UpdatedBy, UpdatedAt) VALUES (@ParishId, @OnlinePaymentEnabled, @UserId, @Now);' + NCHAR(13) + NCHAR(10) +
        N'                ';

    SET @Definition = REPLACE(@Definition, @Anchor, @Mirror + @Anchor);
    SET @Definition = N'ALTER ' + SUBSTRING(@Definition, CHARINDEX(N'PROCEDURE', @Definition), LEN(@Definition));

    EXEC sys.sp_executesql @Definition;
END
GO

-- 3. saving the Order Settings no longer carries the ordering switch
DECLARE @Definition nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_StoreOrder_Manage'));

IF @Definition IS NULL
    THROW 50001, 'Parish.usp_StoreOrder_Manage does not exist: run 585 and 883 first.', 1;

DECLARE @Validation nvarchar(100) = N'IF @OrderingEnabled IS NULL OR ',
        @Update     nvarchar(100) = N'SET OrderingEnabled = @OrderingEnabled, ',
        @Insert     nvarchar(100) = N'VALUES (@ParishId, @OrderingEnabled, ',
        @Follows    nvarchar(200) = N'ISNULL((SELECT ps.OnlinePaymentEnabled FROM Parish.StorePaymentSetting AS ps WHERE ps.ParishId = @ParishId), 0)';

IF CHARINDEX(@Validation, @Definition) > 0 AND CHARINDEX(@Update, @Definition) > 0 AND CHARINDEX(@Insert, @Definition) > 0
BEGIN
    IF (LEN(@Definition) - LEN(REPLACE(@Definition, @Validation, N''))) / LEN(@Validation) <> 1
       OR (LEN(@Definition) - LEN(REPLACE(@Definition, @Update, N''))) / LEN(@Update) <> 1
       OR (LEN(@Definition) - LEN(REPLACE(@Definition, @Insert, N''))) / LEN(@Insert) <> 1
        THROW 50002, 'The save of the order settings (ActionId 9) of Parish.usp_StoreOrder_Manage is not the expected text: check 883 before running this script.', 1;

    SET @Definition = REPLACE(@Definition, @Validation, N'IF ');
    SET @Definition = REPLACE(@Definition, @Update, N'SET OrderingEnabled = ' + @Follows + N', ');
    SET @Definition = REPLACE(@Definition, @Insert, N'VALUES (@ParishId, ' + @Follows + N', ');
    SET @Definition = N'ALTER ' + SUBSTRING(@Definition, CHARINDEX(N'PROCEDURE', @Definition), LEN(@Definition));

    EXEC sys.sp_executesql @Definition;
END
GO
