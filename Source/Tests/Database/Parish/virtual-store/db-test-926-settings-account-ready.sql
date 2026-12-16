-- Database test of script 926 (Parish.usp_StorePayment_Manage ActionId 1 answers AccountReady, the same rule as Parish.fn_StorePaymentCanPay of script 670).
-- Cases: no account -> not ready; Organization Key only -> not ready (the case that showed the refused switch); both keys but no method -> not ready; both keys and card -> ready;
--        both keys and eCheck only -> ready; turning online payment on is refused (-47) exactly when AccountReady is 0 and saved when it is 1.
-- Everything runs in ONE transaction that is rolled back at the end. Fictional keys made up at run time, no real provider.
-- Run: sqlcmd -S <server> -d optionccom_parish -U <user> -C -I -b -i db-test-926-settings-account-ready.sql      (password through SQLCMDPASSWORD; prints CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #set1 (OnlinePaymentEnabled bit, AllowPayAtPickup bit, PaymentHoldMinutes int, UpdatedAt datetime2(3), HasAccount bit, ProviderOrganizationId int, HasKey bit, IsActive bit, IsCardEnabled bit, LastSettingsPushAt datetime2(3), CanPay bit, AccountReady bit);
CREATE TABLE #x (Result int);
CREATE TABLE #ac (Result int, HasOrgKey bit, HasAppKey bit, CanPay bit);

DECLARE @r TABLE (Seq int IDENTITY(1, 1), CaseName nvarchar(200), Expected nvarchar(50), Actual nvarchar(50));
DECLARE @p int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 ORDER BY Id), @u int = (SELECT TOP (1) Id FROM dbo.Users ORDER BY Id), @pk nvarchar(200) = CONCAT(N'pass-phrase-', REPLACE(CAST(NEWID() AS nvarchar(36)), N'-', N''));

IF @p IS NULL OR @u IS NULL THROW 50001, 'The test needs one parish and one user.', 1;

DELETE FROM Parish.StorePaymentAccount WHERE ParishId = @p;
DELETE FROM Parish.StorePaymentSetting WHERE ParishId = @p;

INSERT INTO #set1 EXEC Parish.usp_StorePayment_Manage @ActionId = 1, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'no account: not ready', N'0', CAST(AccountReady AS nvarchar(5)) FROM #set1; DELETE FROM #set1;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 1, @AllowPayAtPickup = 0, @PaymentHoldMinutes = 30;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'no account: turning it on is refused (-47)', N'-47', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;

-- Organization Key and a card, no Application Key: the old browser rule said ready, the database says not
INSERT INTO #ac EXEC Parish.usp_StorePaymentAccount_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ProviderOrganizationId = 987654, @OrgKey = N'fictional-org-key', @EncryptionKey = @pk, @IsCardEnabled = 1, @IsAchEnabled = 0; DELETE FROM #ac;
INSERT INTO #set1 EXEC Parish.usp_StorePayment_Manage @ActionId = 1, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'Organization Key and card, no Application Key: HasKey, IsActive and IsCardEnabled are 1 but not ready', N'1|1|1|0', CONCAT(HasKey, N'|', IsActive, N'|', IsCardEnabled, N'|', AccountReady) FROM #set1; DELETE FROM #set1;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 1, @AllowPayAtPickup = 0, @PaymentHoldMinutes = 30;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'no Application Key: turning it on is refused (-47), as the switch now shows', N'-47', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;

-- both keys, no method
INSERT INTO #ac EXEC Parish.usp_StorePaymentAccount_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ProviderOrganizationId = 987654, @AppKey = N'fictional-app-key', @EncryptionKey = @pk, @IsCardEnabled = 0, @IsAchEnabled = 0; DELETE FROM #ac;
INSERT INTO #set1 EXEC Parish.usp_StorePayment_Manage @ActionId = 1, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'both keys, no method: not ready', N'0', CAST(AccountReady AS nvarchar(5)) FROM #set1; DELETE FROM #set1;

-- both keys and a card
INSERT INTO #ac EXEC Parish.usp_StorePaymentAccount_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ProviderOrganizationId = 987654, @IsCardEnabled = 1, @IsAchEnabled = 0; DELETE FROM #ac;
INSERT INTO #set1 EXEC Parish.usp_StorePayment_Manage @ActionId = 1, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'both keys and card: ready, online payment still off', N'1|0|0', CONCAT(AccountReady, N'|', OnlinePaymentEnabled, N'|', CanPay) FROM #set1; DELETE FROM #set1;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 1, @AllowPayAtPickup = 0, @PaymentHoldMinutes = 30;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'ready: turning it on is saved', N'1', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #set1 EXEC Parish.usp_StorePayment_Manage @ActionId = 1, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'ready and on: CanPay needs the store and ordering too, AccountReady does not', N'1|1', CONCAT(AccountReady, N'|', OnlinePaymentEnabled) FROM #set1; DELETE FROM #set1;

-- both keys and eCheck only
INSERT INTO #ac EXEC Parish.usp_StorePaymentAccount_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ProviderOrganizationId = 987654, @IsCardEnabled = 0, @IsAchEnabled = 1; DELETE FROM #ac;
INSERT INTO #set1 EXEC Parish.usp_StorePayment_Manage @ActionId = 1, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'both keys and eCheck only: ready', N'1', CAST(AccountReady AS nvarchar(5)) FROM #set1; DELETE FROM #set1;

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @r ORDER BY Seq;

ROLLBACK TRANSACTION;
DROP TABLE #set1; DROP TABLE #x; DROP TABLE #ac;
