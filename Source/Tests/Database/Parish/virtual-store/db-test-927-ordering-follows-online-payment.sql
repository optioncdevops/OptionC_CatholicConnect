-- Database test of script 927 (ordering follows Online Payment; there is no separate ordering switch).
-- Cases: payment save OFF -> OrderingEnabled 0 and CanPay 0; payment save ON -> OrderingEnabled 1 and CanPay 1;
--        saving the order settings (ActionId 9) without an ordering value leaves OrderingEnabled as the payment switch set it.
-- Everything runs in ONE transaction that is rolled back at the end. Fictional key made up at run time, no real provider.
-- Run: sqlcmd -S <server> -d optionccom_parish -U <user> -C -I -b -i db-test-927-ordering-follows-online-payment.sql      (password through SQLCMDPASSWORD; prints CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #x (Result int);
CREATE TABLE #ac (Result int, HasOrgKey bit, CanPay bit);
DECLARE @r TABLE (Seq int IDENTITY(1, 1), CaseName nvarchar(200), Expected nvarchar(50), Actual nvarchar(50));
DECLARE @p int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 ORDER BY Id), @u int = (SELECT TOP (1) Id FROM dbo.UserDetails ORDER BY Id), @pk nvarchar(200) = CONCAT(N'pass-phrase-', REPLACE(CAST(NEWID() AS nvarchar(36)), N'-', N''));
IF @p IS NULL OR @u IS NULL THROW 50001, 'The test needs one parish and one user.', 1;

DELETE FROM Parish.StorePaymentAccount WHERE ParishId = @p;
DELETE FROM Parish.StorePaymentSetting WHERE ParishId = @p;
DELETE FROM Parish.StoreOrderSetting WHERE ParishId = @p;
IF NOT EXISTS (SELECT 1 FROM Parish.StoreSetting WHERE ParishId = @p) INSERT INTO Parish.StoreSetting (ParishId, IsEnabled) VALUES (@p, 1); ELSE UPDATE Parish.StoreSetting SET IsEnabled = 1 WHERE ParishId = @p;
INSERT INTO #ac EXEC Parish.usp_StorePaymentAccount_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ProviderOrganizationId = 987654, @OrgKey = N'fictional-org-key', @EncryptionKey = @pk, @IsCardEnabled = 1, @IsAchEnabled = 0; DELETE FROM #ac;

INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 0, @AllowPayAtPickup = 0, @PaymentHoldMinutes = 30; DELETE FROM #x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'online payment off: ordering off', N'0', CAST(ISNULL((SELECT OrderingEnabled FROM Parish.StoreOrderSetting WHERE ParishId = @p), 0) AS nvarchar(5));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'online payment off: CanPay 0', N'0', CAST(CanPay AS nvarchar(5)) FROM Parish.fn_StorePaymentCanPay(@p);

INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 1, @AllowPayAtPickup = 0, @PaymentHoldMinutes = 30;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'online payment on: saved', N'1', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'online payment on: ordering on', N'1', CAST(OrderingEnabled AS nvarchar(5)) FROM Parish.StoreOrderSetting WHERE ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'online payment on: CanPay 1', N'1', CAST(CanPay AS nvarchar(5)) FROM Parish.fn_StorePaymentCanPay(@p);

INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @ReservationHours = 24, @MaxOpenOrdersPerMember = 5, @MaxLinesPerOrder = 30;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order settings saved without an ordering value', N'1', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order settings save keeps ordering on', N'1', CAST(OrderingEnabled AS nvarchar(5)) FROM Parish.StoreOrderSetting WHERE ParishId = @p;

SELECT CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'PASS' ELSE N'FAIL' END AS Pass FROM @r ORDER BY Seq;
ROLLBACK TRANSACTION;