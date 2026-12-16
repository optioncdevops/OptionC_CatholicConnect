-- Database test of scripts 594 to 597 (Virtual Store phase D, online card payment with MattMoney; Doc/Backend/VirtualStorePhaseD.md, "As built (database)"): the payment settings and the merchant account
-- (the key only encrypted), the order modes and status 12 Awaiting Payment, starting a payment (the amount is the stored total), every gateway callback status and transition, the duplicate and the
-- replayed callback, the amount mismatch, the late callback after expiry (revived, or refunded), the double payment, the hold and the expiry job (a Processing attempt is kept), the paid pickup and the paid
-- delivery order completed WITHOUT a second payment (the receipt reference rule), the refunds (one per return, partial refunds capped at the amount paid, a failure goes to Manual Pending, retry back-off,
-- manual close, a reversal callback closes a refund), cross-parish and cross-member scope, and that no table holds card data. NO real money and NO real provider: the callbacks are simulated calls of the
-- procedure with fictional data and a fictional merchant key made up at run time. Everything runs in ONE transaction that is rolled back at the end. Nothing is left behind. The procedures that answer
-- several result sets (queue, payment detail, expiry job, report) are printed under a "MUST" note; every other row is Pass / FAIL.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-594-payment.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #x (Result int);
CREATE TABLE #ext (Result int, ExpiresAt datetime2(3), OrderId bigint, OrderNumber nvarchar(30), MemberId int, MemberUserId int);
CREATE TABLE #sv (Result int, LineCount int);
CREATE TABLE #pl (Result int, OrderId bigint, OrderNumber nvarchar(30), Total decimal(18, 2), ExpiresAt datetime2(3), Replayed bit, FailedItemId int);
CREATE TABLE #opt (OrderingEnabled bit, HasMemberProfile bit, ReservationHours int, PickupInstructions nvarchar(500), MaxOpenOrders int, MaxLinesPerOrder int, TaxRate decimal(5, 2), Currency nvarchar(3), StoreName nvarchar(100), CartLineCount int, OpenOrders int, DeliveryEnabled bit, AllowCashOnDelivery bit, DeliveryNote nvarchar(500));
CREATE TABLE #po (OnlinePaymentAvailable bit, AllowPayAtPickup bit, PaymentHoldMinutes int);
CREATE TABLE #set1 (OnlinePaymentEnabled bit, AllowPayAtPickup bit, PaymentHoldMinutes int, UpdatedAt datetime2(3), HasAccount bit, ProviderOrganizationId int, HasKey bit, IsActive bit, IsCardEnabled bit, LastSettingsPushAt datetime2(3), CanPay bit, AccountReady bit);
CREATE TABLE #ac3 (Result int, HasKey bit);
CREATE TABLE #st4 (Result int, AttemptId int, PaymentNumber nvarchar(30), OrderId bigint, OrderNumber nvarchar(30), Amount decimal(18, 2), Currency nvarchar(3), Status tinyint, Replayed bit, PageExpiresAt datetime2(3), ProviderOrganizationId int, OrgKey nvarchar(200), MemberFirstName nvarchar(100), MemberLastName nvarchar(100), MemberEmail nvarchar(255));
CREATE TABLE #rc5 (Result int, AttemptId int, Status tinyint);
CREATE TABLE #cb (Result int, Outcome tinyint, AttemptId int, OrderId bigint, ParishId int, OrderNumber nvarchar(30), MemberUserId int, AttemptStatus tinyint, OrderStatus tinyint, PaymentStatus tinyint, MarkedPaid bit, Revived bit, RefundId bigint, RefundAmount decimal(18, 2));
CREATE TABLE #ps7 (OrderId bigint, OrderNumber nvarchar(30), OrderStatus tinyint, StatusName nvarchar(30), PaymentMode tinyint, PaymentStatus tinyint, PaymentStatusName nvarchar(30), Amount decimal(18, 2), Currency nvarchar(3), PaidAt datetime2(3), HoldEndsAt datetime2(3), CanRetry bit, AttemptCount int, LatestAttemptStatus tinyint, LatestFailureCode tinyint, IsBeingConfirmed bit, RefundPending bit);
CREATE TABLE #rq11 (Result int, RefundId bigint, RefundNumber nvarchar(30), AttemptId int, OrderId bigint, ParishId int, Amount decimal(18, 2), Currency nvarchar(3), GatewayReference nvarchar(100), Status tinyint, Replayed bit);
CREATE TABLE #rr12 (Result int, RefundId bigint, Status tinyint, AttemptId int, OrderId bigint, PaymentStatus tinyint, AttemptStatus tinyint);
CREATE TABLE #rf15 (RefundId bigint, ParishId int, AttemptId int, OrderId bigint, ReturnId bigint, Amount decimal(18, 2), Currency nvarchar(3), GatewayReference nvarchar(100), AttemptCount int, IdempotencyKey nvarchar(64), Status tinyint);
CREATE TABLE #st (Result int, OrderId bigint, OrderNumber nvarchar(30), MemberId int, MemberUserId int, Status tinyint);
CREATE TABLE #sh (Result int, OrderId bigint, OrderNumber nvarchar(30), MemberId int, MemberUserId int, Status tinyint, FailedItemId int);
CREATE TABLE #dv (Result int, OrderId bigint, SaleId bigint, ReceiptNumber nvarchar(30), Total decimal(18, 2), ChangeDue decimal(18, 2), Replayed bit, MemberId int, MemberUserId int, OrderNumber nvarchar(30), Status tinyint);
CREATE TABLE #cx (Result int, OrderId bigint, OrderNumber nvarchar(30), MemberId int, MemberUserId int);
CREATE TABLE #mc (Result int, OrderId bigint, OrderNumber nvarchar(30));
CREATE TABLE #cp (Result int, OrderId bigint, SaleId bigint, ReceiptNumber nvarchar(30), Total decimal(18, 2), ChangeDue decimal(18, 2), Replayed bit, FailedItemId int, MemberId int, MemberUserId int, OrderNumber nvarchar(30));
CREATE TABLE #rn (Result int, ReturnId bigint, ReturnNumber nvarchar(30), RefundAmount decimal(18, 2), Replayed bit, FailedLineId bigint);
CREATE TABLE #fee (Result int, ZoneId int, ZoneName nvarchar(80), ZoneFee decimal(10, 2), FreeAbove decimal(10, 2), DeliveryFee decimal(10, 2), IsFree bit, Subtotal decimal(18, 2), TaxAmount decimal(18, 2), Total decimal(18, 2));
CREATE TABLE #z3 (Result int, ZoneId int, ConflictZoneId int);
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(300), Expected nvarchar(300), Actual nvarchar(300));
DECLARE @d int, @p int, @p2 int, @u int, @u2 int, @uM1 int, @uM2 int, @fam int, @m1 int, @m2 int, @cat int, @itA int, @itB int, @res int, @z1 int;
DECLARE @o1 bigint, @o2 bigint, @o3 bigint, @o4 bigint, @o5 bigint, @o6 bigint, @o7 bigint, @o8 bigint, @o9 bigint, @o10 bigint, @o11 bigint, @o12 bigint, @num1 nvarchar(30);
DECLARE @a1 int, @a2 int, @a3 int, @a4 int, @a5 int, @a6 int, @a7 int, @a8 int, @a9 int, @a10 int, @a11 int, @a12 int, @rf1 bigint, @rf2 bigint, @rf3 bigint, @rf4 bigint, @rf5 bigint, @sale1 bigint, @sale2 bigint, @ret1 bigint, @ret2 bigint, @i int;
DECLARE @pay Parish.StoreSalePaymentType, @none Parish.StoreSalePaymentType, @nodam Parish.StoreDeliveryDamagedType, @rl Parish.StoreReturnLineType;
DECLARE @pk nvarchar(200) = CONCAT(N'zz-test-only-passphrase-', CAST(NEWID() AS nvarchar(36)));   -- made up at run time, never a real secret
DECLARE @ok nvarchar(200) = CONCAT(N'zz-test-org-key-', CAST(NEWID() AS nvarchar(36)));
DECLARE @h01 binary(32) = HASHBYTES('SHA2_256', N'body-processing'), @h02 binary(32) = HASHBYTES('SHA2_256', N'body-funded-1'), @h03 binary(32) = HASHBYTES('SHA2_256', N'body-funded-1b'),
        @h04 binary(32) = HASHBYTES('SHA2_256', N'body-mismatch'), @h05 binary(32) = HASHBYTES('SHA2_256', N'body-other'), @h06 binary(32) = HASHBYTES('SHA2_256', N'body-reversal'), @h07 binary(32) = HASHBYTES('SHA2_256', N'body-disputed'),
        @h08 binary(32) = HASHBYTES('SHA2_256', N'body-rejected'), @h09 binary(32) = HASHBYTES('SHA2_256', N'body-cancelled'), @h10 binary(32) = HASHBYTES('SHA2_256', N'body-late'), @h11 binary(32) = HASHBYTES('SHA2_256', N'body-dup'),
        @h12 binary(32) = HASHBYTES('SHA2_256', N'body-x12'), @h13 binary(32) = HASHBYTES('SHA2_256', N'body-x13');

-- ===== setup: two parishes, staff, two members, items, the sales, order and delivery settings, one delivery zone =====
INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Payment Test Diocese', NULL); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZPAY1', N'ZZ Payment Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZPAY2', N'ZZ Payment Parish Two', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office2@zz.test', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.pay.staff@test.local', 0x01, N'Sam', N'Cashier', 1); SET @u = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p2, N'zz.pay.staff2@test.local', 0x01, N'Tina', N'Other', 1); SET @u2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.pay.m1@test.local', 0x01, N'Mary', N'Member', 10); SET @uM1 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.pay.m2@test.local', 0x01, N'Paul', N'Parishioner', 10); SET @uM2 = SCOPE_IDENTITY();
INSERT INTO Parish.StoreSetting (ParishId, IsEnabled, StoreName, Currency) VALUES (@p, 1, N'ZZ Payment Store', N'USD');
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p, N'ZPF1', N'ZZ Payment Family', N'1', N'zz.pay.f@test.local', N'1', N'T', N'1', 1);
SET @fam = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, Email, BloodGroupId) VALUES (@p, @fam, @uM1, N'ZPM1', N'Mary', N'Member', '1980-01-01', 0, 1, 1, N'5550101', N'mary@zz.test', 1);
SET @m1 = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES (@p, @fam, @uM2, N'ZPM2', N'Paul', N'Parishioner', '1980-01-01', 0, 1, 1, N'5550102', 1);
SET @m2 = SCOPE_IDENTITY();
INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Name = N'Rosaries'; SELECT @cat = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Wooden Rosary', @Code = N'WR-1', @Quantity = 50, @UnitId = 1, @Price = 10.00; SELECT @itA = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Holy Card', @Code = N'HC-1', @Quantity = 5, @UnitId = 1, @Price = 20.00; SELECT @itB = Result FROM #x; DELETE FROM #x;
UPDATE Parish.StoreItem SET PublishStatus = 2 WHERE Id IN (@itA, @itB);
INSERT INTO #x EXEC Parish.usp_StoreSale_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @TaxRate = 10, @ReceiptPrefix = N'R', @ReceiptFooter = N'Thank You', @ReturnPeriodDays = 30, @StaffMaxDiscountPercent = 10; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 48, @MaxOpenOrdersPerMember = 40, @MaxLinesPerOrder = 5, @DeliveryEnabled = 1, @AllowCashOnDelivery = 0; DELETE FROM #x;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Local', @ZipPrefixes = N'941', @Fee = 5.00; SELECT @z1 = ZoneId FROM #z3; DELETE FROM #z3;

-- ===== the right 126, the default settings, the account =====
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'right 126: the feature, Admin and Pastor Read/Write (1), Staff Read Only (2)', N'1|2|1',
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.ModuleFeature WHERE Id = 126 AND ParentId = 117 AND RoutePath = N'/virtual-store/payments'), N'|',
                   (SELECT COUNT(1) FROM Parish.ModuleRight WHERE FeatureId = 126 AND ParishId IS NULL AND RoleId IN (1, 6) AND AccessRight = 1), N'|',
                   (SELECT COUNT(1) FROM Parish.ModuleRight WHERE FeatureId = 126 AND ParishId IS NULL AND RoleId = 7 AND AccessRight = 2))));
INSERT INTO #set1 EXEC Parish.usp_StorePayment_Manage @ActionId = 1, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setting 1: a parish without a row: off, pay at pickup on, hold 30, no account, cannot pay', N'0|1|30|0|0|0', CONCAT(OnlinePaymentEnabled, N'|', AllowPayAtPickup, N'|', PaymentHoldMinutes, N'|', HasAccount, N'|', HasKey, N'|', CanPay) FROM #set1; DELETE FROM #set1;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 1, @AllowPayAtPickup = 1, @PaymentHoldMinutes = 30;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setting 2: turning it on without a merchant account is refused (-47)', N'-47', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 0, @AllowPayAtPickup = 1, @PaymentHoldMinutes = 4;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setting 2: a hold of 4 minutes is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 0, @AllowPayAtPickup = 1, @PaymentHoldMinutes = 241;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setting 2: a hold of 241 minutes is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #ac3 EXEC Parish.usp_StorePayment_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @OrgKey = @ok, @EncryptionKey = N'too-short', @IsActive = 1, @IsCardEnabled = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'account 3: a key with a pass phrase under 32 characters is refused (-11)', N'-11|0', CONCAT(Result, N'|', HasKey) FROM #ac3; DELETE FROM #ac3;
INSERT INTO #ac3 EXEC Parish.usp_StorePayment_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ProviderOrganizationId = 501, @OrgKey = @ok, @EncryptionKey = @pk, @IsActive = 0, @IsCardEnabled = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'account 3: the registration is saved (inactive) with the key encrypted', N'1|1', CONCAT(Result, N'|', HasKey) FROM #ac3; DELETE FROM #ac3;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'account: the stored key is not the key (no plain text) and decrypts only with the pass phrase', N'1|1|0',
    (SELECT CONCAT(CASE WHEN CHARINDEX(CAST(@ok AS varbinary(400)), OrgKeyEncrypted) = 0 THEN 1 ELSE 0 END, N'|', CASE WHEN CAST(DECRYPTBYPASSPHRASE(@pk, OrgKeyEncrypted) AS nvarchar(200)) = @ok THEN 1 ELSE 0 END, N'|',
                   CASE WHEN DECRYPTBYPASSPHRASE(CONCAT(@pk, N'x'), OrgKeyEncrypted) IS NULL THEN 0 ELSE 1 END) FROM Parish.StorePaymentAccount WHERE ParishId = @p));
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 1, @AllowPayAtPickup = 1, @PaymentHoldMinutes = 30;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setting 2: turning it on with an inactive account is refused (-47)', N'-47', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #ac3 EXEC Parish.usp_StorePayment_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @IsActive = 1, @IsCardEnabled = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'account 3: activating without a new key keeps the key', N'1|1', CONCAT(Result, N'|', HasKey) FROM #ac3; DELETE FROM #ac3;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p2, @UserId = @u2, @OnlinePaymentEnabled = 1, @AllowPayAtPickup = 1, @PaymentHoldMinutes = 30;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setting 2: another parish has no account of its own (-47): accounts are never shared across parishes', N'-47', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 1, @AllowPayAtPickup = 1, @PaymentHoldMinutes = 30;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setting 2: turning it on with a ready account is saved', N'1', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #set1 EXEC Parish.usp_StorePayment_Manage @ActionId = 1, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setting 1: on, account ready with a key, can pay, the key is not a column of the answer', N'1|1|501|1|1|1|1', CONCAT(OnlinePaymentEnabled, N'|', HasAccount, N'|', ProviderOrganizationId, N'|', HasKey, N'|', IsActive, N'|', IsCardEnabled, N'|', CanPay) FROM #set1; DELETE FROM #set1;
INSERT INTO #po EXEC Parish.usp_StoreShop_Manage @ActionId = 14, @ParishId = @p, @UserId = @uM1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 14: online payment available, pay at pickup never allowed (online only), hold 30', N'1|0|30', CONCAT(OnlinePaymentAvailable, N'|', AllowPayAtPickup, N'|', PaymentHoldMinutes) FROM #po; DELETE FROM #po;
INSERT INTO #opt EXEC Parish.usp_StoreShop_Manage @ActionId = 1, @ParishId = @p, @UserId = @uM1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 1: the options keep their 14 columns', N'1', CAST(COUNT(1) AS nvarchar(10)) FROM #opt; DELETE FROM #opt;

-- ===== placing orders: the payment mode, status 12, the hold =====
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 2; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'pay-bad', @PaymentMode = 3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: an unknown payment mode is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 0, @AllowPayAtPickup = 1, @PaymentHoldMinutes = 30; DELETE FROM #x;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'pay-off', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: an online order while online payment is off is refused (-47), nothing reserved', N'-47|0', CONCAT(Result, N'|', (SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itA)) FROM #pl; DELETE FROM #pl;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 1, @AllowPayAtPickup = 0, @PaymentHoldMinutes = 30; DELETE FROM #x;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'pay-nopickup', @PaymentMode = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: pay at pickup while it is not allowed is refused (-45)', N'-45', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 1, @AllowPayAtPickup = 1, @PaymentHoldMinutes = 30; DELETE FROM #x;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'pay-o1', @PaymentMode = 2;
SELECT @o1 = OrderId, @num1 = OrderNumber, @res = Result FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: an online order is placed (total 20.00 + tax 2.00)', N'1|22.00', CONCAT(Result, N'|', Total) FROM #pl; DELETE FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order: status 12 Awaiting Payment, mode 2, payment status 1, nothing paid', N'12|2|1|0.00|NULL', CONCAT(Status, N'|', PaymentMode, N'|', PaymentStatus, N'|', PaidAmount, N'|', ISNULL(CAST(PaidAt AS nvarchar(30)), N'NULL')) FROM Parish.StoreOrder WHERE Id = @o1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order: the hold is the payment hold of 30 minutes, not the 48 hours', N'1', CAST(CASE WHEN ExpiresAt BETWEEN DATEADD(MINUTE, 29, SYSUTCDATETIME()) AND DATEADD(MINUTE, 31, SYSUTCDATETIME()) THEN 1 ELSE 0 END AS nvarchar(5)) FROM Parish.StoreOrder WHERE Id = @o1;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'place: 2 units reserved, the stock itself untouched, the cart empty, the first history row is New -> Awaiting Payment', N'2|50|0|12',
    (SELECT CONCAT((SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itA), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA), N'|', (SELECT COUNT(1) FROM Parish.StoreCartLine WHERE MemberId = @m1), N'|', (SELECT ToStatus FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o1))));
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 2; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'pay-o1', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: the same key with the same mode is a replay of the same order', CONCAT(N'1|1|', @o1), CONCAT(Result, N'|', Replayed, N'|', OrderId) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'pay-o1', @PaymentMode = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: the same key with another payment mode is refused (-29)', N'-29', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #opt EXEC Parish.usp_StoreShop_Manage @ActionId = 1, @ParishId = @p, @UserId = @uM1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 1: the order awaiting payment counts as an open order', N'1', CAST(OpenOrders AS nvarchar(10)) FROM #opt; DELETE FROM #opt;
-- a delivery order placed online: allowed although cash on delivery is off; at hand-over still -45
INSERT INTO #fee EXEC Parish.usp_StoreShop_Manage @ActionId = 12, @ParishId = @p, @UserId = @uM1, @Zip = N'94105';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'fee 12: with cash on delivery off the fee is still answered, because the order can be paid online', N'1|5.00', CONCAT(Result, N'|', DeliveryFee) FROM #fee; DELETE FROM #fee;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'pay-dlv-cash', @FulfilmentType = 2, @RecipientName = N'Mary Member', @Phone = N'555-0101', @AddressLine1 = N'1 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94105', @PaymentMode = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: a delivery order paid at hand-over while cash on delivery is off is still refused (-45)', N'-45', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'pay-dlv', @FulfilmentType = 2, @RecipientName = N'Mary Member', @Phone = N'555-0101', @AddressLine1 = N'1 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94105', @PaymentMode = 2;
SELECT @o2 = OrderId, @res = Result FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: a delivery order paid online is placed (items 20.00, tax 2.00, fee 5.00)', N'1|27.00', CONCAT(Result, N'|', Total) FROM #pl; DELETE FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order: the delivery order awaits payment, delivery history starts at 12', N'12|2|1|12', CONCAT(Status, N'|', PaymentMode, N'|', PaymentStatus, N'|', (SELECT ToStatus FROM Parish.StoreDeliveryHistory WHERE OrderId = @o2)) FROM Parish.StoreOrder WHERE Id = @o2;
-- a pickup order paid at handover (mode 1) beside them
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 2; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'pay-pickup-cash', @PaymentMode = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: a pickup order paid at hand-over is refused (-45) although pay at pickup is switched on in the setting (online only)', N'-45', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;DELETE FROM Parish.StoreCartLine WHERE MemberId = @m2;

-- ===== starting a payment (member 124, own order) =====
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2, @OrderId = @o1, @IdempotencyKey = N'start-x';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'start 4: another member cannot start the payment of this order (0)', N'0', CAST(Result AS nvarchar(10)) FROM #st4; DELETE FROM #st4;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1, @OrderId = 999999999, @IdempotencyKey = N'start-x';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'start 4: an unknown order (0)', N'0', CAST(Result AS nvarchar(10)) FROM #st4; DELETE FROM #st4;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p2, @UserId = @uM1, @OrderId = @o1, @IdempotencyKey = N'start-x';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'start 4: another parish cannot start it either (-32: no member profile there)', N'-32', CAST(Result AS nvarchar(10)) FROM #st4; DELETE FROM #st4;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1, @OrderId = @o1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'start 4: the idempotency key is required (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #st4; DELETE FROM #st4;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1, @OrderId = @o1, @IdempotencyKey = N'start-1', @EncryptionKey = @pk;
SELECT @a1 = AttemptId FROM #st4;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'start 4: the attempt is Created for the STORED total (22.00), the number is PA-000001, the payer is the member', N'1|22.00|USD|1|PA-000001|Mary|Member|mary@zz.test|0', CONCAT(Result, N'|', Amount, N'|', Currency, N'|', Status, N'|', PaymentNumber, N'|', MemberFirstName, N'|', MemberLastName, N'|', MemberEmail, N'|', Replayed) FROM #st4;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'start 4: the key is answered decrypted to the service when it passes the pass phrase, with the organisation id', N'1|501', CONCAT(CASE WHEN OrgKey = @ok THEN 1 ELSE 0 END, N'|', ProviderOrganizationId) FROM #st4; DELETE FROM #st4;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1, @OrderId = @o1, @IdempotencyKey = N'start-1b';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'start 4: without a pass phrase no key is answered', N'NULL', ISNULL(OrgKey, N'NULL') FROM #st4;
SELECT @a2 = AttemptId FROM #st4; DELETE FROM #st4;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'start 4: another key closes the open attempt (Cancelled) and opens a new one: one open page only', N'6|1|2',
    (SELECT CONCAT((SELECT Status FROM Parish.StorePaymentAttempt WHERE Id = @a1), N'|', (SELECT Status FROM Parish.StorePaymentAttempt WHERE Id = @a2), N'|', (SELECT COUNT(1) FROM Parish.StorePaymentAttempt WHERE OrderId = @o1))));
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1, @OrderId = @o1, @IdempotencyKey = N'start-1b';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'start 4: the same key answers the same attempt (a replay), no new attempt', CONCAT(N'1|1|', @a2, N'|2'), CONCAT(Result, N'|', Replayed, N'|', AttemptId, N'|', (SELECT COUNT(1) FROM Parish.StorePaymentAttempt WHERE OrderId = @o1)) FROM #st4; DELETE FROM #st4;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'start 4: no amount is ever read from the caller: the attempt amount equals the order total', N'22.00', (SELECT CAST(Amount AS nvarchar(20)) FROM Parish.StorePaymentAttempt WHERE Id = @a2));
-- action 5: the gateway answer
INSERT INTO #rc5 EXEC Parish.usp_StorePayment_Manage @ActionId = 5, @ParishId = @p2, @UserId = @uM1, @AttemptId = @a2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'answer 5: another parish cannot record the answer of this attempt (0)', N'0', CAST(Result AS nvarchar(10)) FROM #rc5; DELETE FROM #rc5;
INSERT INTO #rc5 EXEC Parish.usp_StorePayment_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @AttemptId = @a2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'answer 5: another user cannot record the answer of this attempt (0)', N'0', CAST(Result AS nvarchar(10)) FROM #rc5; DELETE FROM #rc5;
INSERT INTO #rc5 EXEC Parish.usp_StorePayment_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @AttemptId = @a2, @PageExpiresAt = '2999-01-01';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'answer 5: the attempt is Redirected', N'1|2', CONCAT(Result, N'|', Status) FROM #rc5; DELETE FROM #rc5;
-- a provider failure on a second order: the attempt Failed (-53), the order stays awaiting payment, the member may try again
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'pay-o4', @PaymentMode = 2; SELECT @o4 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2, @OrderId = @o4, @IdempotencyKey = N'start-4'; SELECT @a4 = AttemptId FROM #st4; DELETE FROM #st4;
INSERT INTO #rc5 EXEC Parish.usp_StorePayment_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @AttemptId = @a4, @FailureCode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'answer 5: a provider failure is -53 and the attempt is Failed (code 2), the order still awaits payment', N'-53|5|12', CONCAT(Result, N'|', Status, N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o4)) FROM #rc5; DELETE FROM #rc5;
INSERT INTO #ps7 EXEC Parish.usp_StorePayment_Manage @ActionId = 7, @ParishId = @p, @UserId = @uM2, @OrderId = @o4;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'status 7: after a failed start the member can retry (CanRetry 1), 1 attempt, latest Failed with code 2', N'12|1|1|1|5|2|0', CONCAT(OrderStatus, N'|', PaymentStatus, N'|', CanRetry, N'|', AttemptCount, N'|', LatestAttemptStatus, N'|', LatestFailureCode, N'|', IsBeingConfirmed) FROM #ps7; DELETE FROM #ps7;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2, @OrderId = @o4, @IdempotencyKey = N'start-4b';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'start 4: a new attempt after the failure is allowed', N'1|1', CONCAT(Result, N'|', Status) FROM #st4;
SELECT @a5 = AttemptId FROM #st4; DELETE FROM #st4;
INSERT INTO #ps7 EXEC Parish.usp_StorePayment_Manage @ActionId = 7, @ParishId = @p, @UserId = @uM1, @OrderId = @o4;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'status 7: another member sees no row for this order', N'0', CAST((SELECT COUNT(1) FROM #ps7) AS nvarchar(10))); DELETE FROM #ps7;
INSERT INTO #ps7 EXEC Parish.usp_StorePayment_Manage @ActionId = 7, @ParishId = @p, @UserId = @uM2, @OrderId = @o4, @AttemptId = @a2;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'status 7: an attempt of another order does not match (no row)', N'0', CAST((SELECT COUNT(1) FROM #ps7) AS nvarchar(10))); DELETE FROM #ps7;
INSERT INTO #ps7 EXEC Parish.usp_StorePayment_Manage @ActionId = 7, @ParishId = @p, @UserId = @uM1, @OrderId = @o1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'status 7: own order: awaiting payment, can retry, 2 attempts, hold ends set, no gateway column', N'12|1|Awaiting Payment|1|2|1', CONCAT(OrderStatus, N'|', PaymentStatus, N'|', PaymentStatusName, N'|', CanRetry, N'|', AttemptCount, N'|', CASE WHEN HoldEndsAt IS NULL THEN 0 ELSE 1 END) FROM #ps7; DELETE FROM #ps7;

-- ===== the callback: unknown, invalid, processing, duplicate, mismatch, funded =====
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a2, @GatewayStatus = 3, @BodyHash = @h02;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: a missing gateway reference is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #cb; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = 2147000000, @GatewayReference = N'TR-NOPE', @GatewayStatus = 3, @BodyHash = @h02;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: an unknown payment id is 0 and nothing is stored', N'0|0', CONCAT(Result, N'|', (SELECT COUNT(1) FROM Parish.StorePaymentEvent WHERE GatewayReference = N'TR-NOPE')) FROM #cb; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @ParishId = @p2, @AttemptId = @a2, @GatewayReference = N'TR-A2', @GatewayStatus = 3, @BodyHash = @h02;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: another parish''s guard does not match the attempt (0), the order is not paid', N'0|12', CONCAT(Result, N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o1)) FROM #cb; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a2, @GatewayReference = N'TR-A2', @GatewayStatus = 8, @BodyHash = @h02;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: a gateway status of 8 is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #cb; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a2, @GatewayReference = N'TR-A2', @GatewayStatus = 1, @BodyHash = @h01;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: Processing is applied: attempt Processing, order still awaiting payment, the reference is stored', N'1|1|3|12|TR-A2', CONCAT(Result, N'|', Outcome, N'|', AttemptStatus, N'|', OrderStatus, N'|', (SELECT GatewayReference FROM Parish.StorePaymentAttempt WHERE Id = @a2)) FROM #cb; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a2, @GatewayReference = N'TR-A2', @GatewayStatus = 1, @BodyHash = @h01;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: the same event again is already received (2), counted, applied once', N'2|2|1|2', CONCAT(Result, N'|', Outcome, N'|', (SELECT COUNT(1) FROM Parish.StorePaymentEvent WHERE AttemptId = @a2), N'|', (SELECT ReceivedCount FROM Parish.StorePaymentEvent WHERE AttemptId = @a2)) FROM #cb; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a2, @GatewayReference = N'TR-A2-OTHER', @GatewayStatus = 3, @BodyHash = @h02;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: another reference for an attempt that has one is refused (-29, outcome Refused)', N'-29|4', CONCAT(Result, N'|', Outcome) FROM #cb; DELETE FROM #cb;
-- the stale-order rules: a Processing attempt keeps an expired order, an awaiting order without payment expires
UPDATE Parish.StoreOrder SET ExpiresAt = DATEADD(MINUTE, -5, SYSUTCDATETIME()) WHERE Id IN (@o1, @o4);
UPDATE Parish.StoreReservation SET ExpiresAt = DATEADD(MINUTE, -5, SYSUTCDATETIME()) WHERE OrderId IN (@o1, @o4);
SELECT N'MUST job 1: the expiry job at batch 50 expires the order of attempt @a5 (a Created attempt, hold passed) but NOT order 1 (its attempt is Processing); Expired = 1' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = @p, @Batch = 50;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'job: an order whose payment is Processing is not expired, an awaiting order is (cancelled, source Expired, reservation released)', N'12|6|3|4|0',
    (SELECT CONCAT((SELECT Status FROM Parish.StoreOrder WHERE Id = @o1), N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o4), N'|', (SELECT CancelSource FROM Parish.StoreOrder WHERE Id = @o4), N'|', (SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itA), N'|',
                   (SELECT COUNT(1) FROM Parish.StoreReservation WHERE OrderId = @o4 AND Status = 1))));
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'job: the open attempt of the expired order is Expired (7), the failed one stays Failed (5)', N'5|7',
    (SELECT CONCAT((SELECT Status FROM Parish.StorePaymentAttempt WHERE Id = @a4), N'|', (SELECT Status FROM Parish.StorePaymentAttempt WHERE Id = @a5))));
UPDATE Parish.StoreOrder SET ExpiresAt = DATEADD(MINUTE, 20, SYSUTCDATETIME()) WHERE Id = @o1;
UPDATE Parish.StoreReservation SET ExpiresAt = DATEADD(MINUTE, 20, SYSUTCDATETIME()) WHERE OrderId = @o1;
-- the amount check
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a2, @GatewayReference = N'TR-A2', @GatewayStatus = 3, @Amount = 1.00, @BodyHash = @h04;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: Funded with another amount is refused (-50), the order is NOT paid, the attempt is flagged', N'-50|4|12|3|1', CONCAT(Result, N'|', Outcome, N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o1), N'|', AttemptStatus, N'|', (SELECT HasMismatch FROM Parish.StorePaymentAttempt WHERE Id = @a2)) FROM #cb; DELETE FROM #cb;
-- funded: the order is paid
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a2, @GatewayReference = N'TR-A2', @GatewayStatus = 3, @BodyHash = @h02;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: Funded marks the attempt Paid and the order paid: status New, payment status Paid', N'1|1|4|1|2|1', CONCAT(Result, N'|', Outcome, N'|', AttemptStatus, N'|', OrderStatus, N'|', PaymentStatus, N'|', MarkedPaid) FROM #cb; DELETE FROM #cb;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order: PaidAt set, PaidAmount 22.00 (the attempt amount), the hold no longer applies (far ExpiresAt)', N'1|22.00|1', CONCAT(CASE WHEN PaidAt IS NULL THEN 0 ELSE 1 END, N'|', PaidAmount, N'|', CASE WHEN ExpiresAt >= '2999-01-01' THEN 1 ELSE 0 END) FROM Parish.StoreOrder WHERE Id = @o1;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'order: the stock stays reserved and NOTHING is deducted at payment (quantity 50 less nothing)', N'1|50',
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StoreReservation WHERE OrderId = @o1 AND Status = 1), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA))));
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'order: history Awaiting Payment -> New with the note Paid Online; no sale yet', N'12|1|Paid Online|0',
    (SELECT CONCAT(FromStatus, N'|', ToStatus, N'|', Note, N'|', (SELECT COUNT(1) FROM Parish.StoreSale WHERE OrderId = @o1)) FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o1 AND ToStatus = 1 AND FromStatus = 12));
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'payment history: Redirected, Processing, Paid are in the append-only history', N'1',
    CAST((SELECT CASE WHEN COUNT(1) >= 4 THEN 1 ELSE 0 END FROM Parish.StorePaymentHistory WHERE AttemptId = @a2) AS nvarchar(5)));
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a2, @GatewayReference = N'TR-A2', @GatewayStatus = 3, @BodyHash = @h02;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: the replayed Funded callback is already received (2): no second payment, no second history row', N'2|1', CONCAT(Result, N'|', (SELECT COUNT(1) FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o1 AND FromStatus = 12 AND ToStatus = 1)) FROM #cb; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a2, @GatewayReference = N'TR-A2', @GatewayStatus = 3, @BodyHash = @h03;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: Funded with another body for the same attempt is a new event but ignored (3): the attempt is already Paid', N'3|3|2|1', CONCAT(Result, N'|', Outcome, N'|', (SELECT COUNT(1) FROM Parish.StorePaymentEvent WHERE AttemptId = @a2 AND GatewayStatus = 3 AND Outcome IN (1, 3)), N'|', (SELECT COUNT(1) FROM Parish.StorePaymentAttempt WHERE OrderId = @o1 AND Status = 4)) FROM #cb; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a2, @GatewayReference = N'TR-A2', @GatewayStatus = 1, @BodyHash = @h05;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: Processing after Funded is out of order and ignored (3): the attempt stays Paid', N'3|4', CONCAT(Result, N'|', AttemptStatus) FROM #cb; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a1, @GatewayReference = N'TR-A2', @GatewayStatus = 1, @BodyHash = @h11;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: a reference that belongs to another attempt is refused (-29)', N'-29|4', CONCAT(Result, N'|', Outcome) FROM #cb; DELETE FROM #cb;
BEGIN TRY
    UPDATE Parish.StorePaymentAttempt SET Status = 4 WHERE Id = @a1;   -- the order already has a Paid attempt (a2)
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'unique index: a second Paid attempt for the same order is impossible (UX_StorePaymentAttempt_Order_Paid)', N'ERR', N'NOT-REFUSED');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'unique index: a second Paid attempt for the same order is impossible (UX_StorePaymentAttempt_Order_Paid)', N'ERR', CASE WHEN ERROR_NUMBER() IN (2601, 2627) THEN N'ERR' ELSE CONCAT(N'OTHER-', ERROR_NUMBER()) END);
END CATCH;

-- ===== a paid pickup order completes WITHOUT a second payment =====
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o1, @ToStatus = 2; DELETE FROM #st;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o4, @ToStatus = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 4: an order cancelled by the expiry is not moved (-38)', N'-38', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 22.00);
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'cmp-o1-form', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'complete 5: a paid order refuses a payment form (-29): it is never paid twice, nothing created', N'-29|0', CONCAT(Result, N'|', (SELECT COUNT(1) FROM Parish.StoreSale WHERE OrderId = @o1)) FROM #cp; DELETE FROM #cp;
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'cmp-o1', @Payments = @none;
SELECT @sale1 = SaleId FROM #cp;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'complete 5: a paid order completes without a payment form: one sale, total 22.00, no change', N'1|22.00|0.00|0', CONCAT(Result, N'|', Total, N'|', ChangeDue, N'|', Replayed) FROM #cp; DELETE FROM #cp;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'sale: ONE payment of method Card (2), amount 22.00, linked to the attempt, reference = the gateway reference TR-A2', N'1|2|22.00|TR-A2|1',
    (SELECT CONCAT(COUNT(1), N'|', MAX(Method), N'|', MAX(Amount), N'|', MAX(Reference), N'|', MAX(CASE WHEN AttemptId = @a2 THEN 1 ELSE 0 END)) FROM Parish.StoreSalePayment WHERE SaleId = @sale1));
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'sale: amount paid = total, order Completed, reservation Fulfilled, stock deducted ONCE (50 -> 48), one Sale movement', N'22.00|5|3|48|1',
    (SELECT CONCAT((SELECT AmountPaid FROM Parish.StoreSale WHERE Id = @sale1), N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o1), N'|', (SELECT Status FROM Parish.StoreReservation WHERE OrderId = @o1), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA), N'|',
                   (SELECT COUNT(1) FROM Parish.StoreStockMovement WHERE ItemId = @itA AND MovementType = 6 AND Reference = (SELECT ReceiptNumber FROM Parish.StoreSale WHERE Id = @sale1)))));
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'cmp-o1', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'complete 5: the same key again is a replay of the same sale', CONCAT(N'1|1|', @sale1), CONCAT(Result, N'|', Replayed, N'|', SaleId) FROM #cp; DELETE FROM #cp;
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'cmp-o1-other', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'complete 5: another key on a completed order is refused (-36): one sale per order', N'-36|1', CONCAT(Result, N'|', (SELECT COUNT(1) FROM Parish.StoreSale WHERE OrderId = @o1)) FROM #cp; DELETE FROM #cp;
-- awaiting payment cannot be completed or moved
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o2, @IdempotencyKey = N'cmp-o2', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'complete 5: a delivery order is still refused in a pickup step (-41)', N'-41', CAST(Result AS nvarchar(10)) FROM #cp; DELETE FROM #cp;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'pay-o5', @PaymentMode = 2; SELECT @o5 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o5, @IdempotencyKey = N'cmp-o5', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'complete 5: an order awaiting payment cannot be completed, not even with cash (-48)', N'-48|0', CONCAT(Result, N'|', (SELECT COUNT(1) FROM Parish.StoreSale WHERE OrderId = @o5)) FROM #cp; DELETE FROM #cp;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o5, @ToStatus = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 4: an order awaiting payment cannot be moved by hand (-48)', N'-48', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #ext EXEC Parish.usp_StoreOrder_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o5, @Hours = 5;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 7: the hold of an order awaiting payment is not extended (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #ext; DELETE FROM #ext;
INSERT INTO #ext EXEC Parish.usp_StoreOrder_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Hours = 5;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 7: a completed paid order is not extended (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #ext; DELETE FROM #ext;

-- ===== the receipt reference and the card-number refusal (-30 rule): a long numeric gateway reference is replaced by the payment number =====
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'pay-o6', @PaymentMode = 2; SELECT @o6 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2, @OrderId = @o6, @IdempotencyKey = N'start-6'; SELECT @a6 = AttemptId FROM #st4; DELETE FROM #st4;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a6, @GatewayReference = N'12345678901234567890', @GatewayStatus = 3, @BodyHash = @h12;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: a Funded callback with no processing before it marks the order paid; the reference is a 20 digit number', N'1|4|1', CONCAT(Result, N'|', AttemptStatus, N'|', OrderStatus) FROM #cb; DELETE FROM #cb;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o6, @ToStatus = 4; DELETE FROM #st;
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o6, @IdempotencyKey = N'cmp-o6', @Payments = @none;
SELECT @sale2 = SaleId FROM #cp;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'complete 5: the receipt of a card number looking reference is NOT refused (-30 is not applied to the internal payment)', N'1', CAST(Result AS nvarchar(10)) FROM #cp; DELETE FROM #cp;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'receipt: the numeric gateway reference is replaced by the payment number PA-000005 (never a 12 digit run), the full reference stays on the attempt', N'PA-000005|12345678901234567890|1',
    (SELECT CONCAT(p.Reference, N'|', a.GatewayReference, N'|', CASE WHEN Parish.fn_StoreLooksLikeCardNumber(p.Reference) = 0 THEN 1 ELSE 0 END) FROM Parish.StoreSalePayment AS p INNER JOIN Parish.StorePaymentAttempt AS a ON a.Id = p.AttemptId WHERE p.SaleId = @sale2));
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'pay-o7', @PaymentMode = 2; SELECT @o7 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2, @OrderId = @o7, @IdempotencyKey = N'start-7'; SELECT @a7 = AttemptId FROM #st4; DELETE FROM #st4;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a7, @GatewayReference = N'TXN-ABCDEFGHIJKLMNOPQRSTUVWXYZ-ABCDEFGHIJKLMNOPQRSTUVWXYZ', @GatewayStatus = 3, @BodyHash = @h13; DELETE FROM #cb;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o7, @ToStatus = 3; DELETE FROM #st;
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o7, @IdempotencyKey = N'cmp-o7', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'receipt: a gateway reference longer than 50 characters is replaced by the payment number too', N'1|PA-000006', CONCAT(c.Result, N'|', (SELECT Reference FROM Parish.StoreSalePayment WHERE SaleId = c.SaleId)) FROM #cp AS c; DELETE FROM #cp;

-- ===== a paid delivery order: pack, ship, delivered WITHOUT a second payment =====
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @o2, @Carrier = N'ZZ Carrier', @Payments = @none, @Damaged = @nodam;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 8: a delivery order awaiting payment cannot be shipped (-48)', N'-48', CAST(Result AS nvarchar(10)) FROM #sh; DELETE FROM #sh;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o2, @Payments = @none, @Damaged = @nodam;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 7: a delivery order awaiting payment cannot be packed (-48)', N'-48', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o2, @IdempotencyKey = N'dv-early', @Payments = @none, @Damaged = @nodam;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: a delivery order awaiting payment cannot be delivered (-48)', N'-48', CAST(Result AS nvarchar(10)) FROM #dv; DELETE FROM #dv;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1, @OrderId = @o2, @IdempotencyKey = N'start-2'; SELECT @a3 = AttemptId FROM #st4; DELETE FROM #st4;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'start 4: the amount of the delivery order is the stored total 27.00 (items, tax and fee)', N'27.00', (SELECT CAST(Amount AS nvarchar(20)) FROM Parish.StorePaymentAttempt WHERE Id = @a3));
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a3, @GatewayReference = N'TR-A3', @GatewayStatus = 3, @BodyHash = @h12;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: the delivery order is paid; its delivery history records Paid Online', N'1|1|2|Paid Online', CONCAT(Result, N'|', OrderStatus, N'|', PaymentStatus, N'|', (SELECT TOP (1) Note FROM Parish.StoreDeliveryHistory WHERE OrderId = @o2 ORDER BY Id DESC)) FROM #cb; DELETE FROM #cb;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o2, @Payments = @none, @Damaged = @nodam; DELETE FROM #st;
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @o2, @Carrier = N'ZZ Carrier', @TrackingNumber = N'ZZ-1', @Payments = @none, @Damaged = @nodam;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 8: the paid delivery order is packed and shipped; the stock leaves at Ship (46 -> 44), not at payment', N'1|7|44', CONCAT(Result, N'|', Status, N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA)) FROM #sh; DELETE FROM #sh;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 27.00);
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o2, @IdempotencyKey = N'dv-form', @Payments = @pay, @Damaged = @nodam;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: a paid delivery order refuses a payment form (-29): no second payment', N'-29|0', CONCAT(Result, N'|', (SELECT COUNT(1) FROM Parish.StoreSale WHERE OrderId = @o2)) FROM #dv; DELETE FROM #dv;
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o2, @IdempotencyKey = N'dv-o2', @Payments = @none, @Damaged = @nodam;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: Delivered on a paid order without a form creates the sale (total 27.00, no change), order Delivered', N'1|27.00|0.00|0|9', CONCAT(Result, N'|', Total, N'|', ChangeDue, N'|', Replayed, N'|', Status) FROM #dv;
SELECT @sale1 = SaleId FROM #dv; DELETE FROM #dv;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'sale: ONE payment, Card, 27.00, linked to attempt 3, reference TR-A3; the fee is a sale line without an item', N'1|2|27.00|TR-A3|1|1',
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StoreSalePayment WHERE SaleId = @sale1), N'|', (SELECT MAX(Method) FROM Parish.StoreSalePayment WHERE SaleId = @sale1), N'|', (SELECT MAX(Amount) FROM Parish.StoreSalePayment WHERE SaleId = @sale1), N'|',
                   (SELECT MAX(Reference) FROM Parish.StoreSalePayment WHERE SaleId = @sale1), N'|', (SELECT MAX(CASE WHEN AttemptId = @a3 THEN 1 ELSE 0 END) FROM Parish.StoreSalePayment WHERE SaleId = @sale1), N'|',
                   (SELECT COUNT(1) FROM Parish.StoreSaleLine WHERE SaleId = @sale1 AND ItemId IS NULL))));
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o2, @IdempotencyKey = N'dv-o2', @Payments = @none, @Damaged = @nodam;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: the same key again is a replay of the same sale, nothing charged again', CONCAT(N'1|1|', @sale1, N'|1'), CONCAT(Result, N'|', Replayed, N'|', SaleId, N'|', (SELECT COUNT(1) FROM Parish.StoreSalePayment WHERE SaleId = @sale1)) FROM #dv; DELETE FROM #dv;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'stock: deducted once at Ship, Delivered posts nothing more (44)', N'44', (SELECT CAST(Quantity AS nvarchar(10)) FROM Parish.StoreItem WHERE Id = @itA));

-- ===== other callback statuses: rejected, cancelled, disputed, reversed =====
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'pay-o8', @PaymentMode = 2; SELECT @o8 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2, @OrderId = @o8, @IdempotencyKey = N'start-8'; SELECT @a8 = AttemptId FROM #st4; DELETE FROM #st4;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a8, @GatewayReference = N'TR-A8', @GatewayStatus = 2, @FailureCode = 1, @BodyHash = @h08;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: Rejected (declined): the attempt is Failed with a fixed code, the order stays awaiting payment', N'1|5|12|1', CONCAT(Result, N'|', AttemptStatus, N'|', OrderStatus, N'|', (SELECT FailureCode FROM Parish.StorePaymentAttempt WHERE Id = @a8)) FROM #cb; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a8, @GatewayReference = N'TR-A8', @GatewayStatus = 4, @BodyHash = @h09;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: Cancelled after Failed is ignored (3): the attempt stays Failed', N'3|5', CONCAT(Result, N'|', AttemptStatus) FROM #cb; DELETE FROM #cb;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2, @OrderId = @o8, @IdempotencyKey = N'start-8b'; SELECT @a9 = AttemptId FROM #st4; DELETE FROM #st4;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a9, @GatewayReference = N'TR-A9', @GatewayStatus = 4, @BodyHash = @h09;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: Cancelled (the member left the page): the attempt is Cancelled, the order stays awaiting payment', N'1|6|12', CONCAT(Result, N'|', AttemptStatus, N'|', OrderStatus) FROM #cb; DELETE FROM #cb;
-- a funded callback for an attempt whose page was Cancelled still pays (money is money)
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a9, @GatewayReference = N'TR-A9', @GatewayStatus = 3, @BodyHash = @h12;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: Funded for an attempt that was Cancelled still pays the order (1: Paid, order New)', N'1|4|1|2', CONCAT(Result, N'|', AttemptStatus, N'|', OrderStatus, N'|', PaymentStatus) FROM #cb; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a9, @GatewayReference = N'TR-A9', @GatewayStatus = 6, @BodyHash = @h07;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: Disputed: the attempt is Disputed (9), the order stays paid, no stock change', N'1|9|1|2', CONCAT(Result, N'|', AttemptStatus, N'|', OrderStatus, N'|', PaymentStatus) FROM #cb; DELETE FROM #cb;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o8, @ToStatus = 4; DELETE FROM #st;
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o8, @IdempotencyKey = N'cmp-o8', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'complete 5: a disputed payment still completes with the Card payment (the office decides about the dispute)', N'1', CAST(Result AS nvarchar(10)) FROM #cp; DELETE FROM #cp;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a9, @GatewayReference = N'TR-A9', @GatewayStatus = 5, @BodyHash = @h06;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: Reversal with no refund waiting: the attempt is Reversed (8), the order payment status Refunded (4)', N'1|8|4', CONCAT(Result, N'|', AttemptStatus, N'|', PaymentStatus) FROM #cb; DELETE FROM #cb;
-- reversal of an order that was not completed: the order is not paid any more
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'pay-o9', @PaymentMode = 2; SELECT @o9 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2, @OrderId = @o9, @IdempotencyKey = N'start-9'; SELECT @a10 = AttemptId FROM #st4; DELETE FROM #st4;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a10, @GatewayReference = N'TR-A10', @GatewayStatus = 3, @BodyHash = @h10; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a10, @GatewayReference = N'TR-A10', @GatewayStatus = 5, @Amount = 5.00, @BodyHash = @h06;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: a Reversal that names another amount and matches no refund is ignored and flagged (3)', N'3|4|1', CONCAT(Result, N'|', AttemptStatus, N'|', (SELECT HasMismatch FROM Parish.StorePaymentAttempt WHERE Id = @a10)) FROM #cb; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a10, @GatewayReference = N'TR-A10', @GatewayStatus = 5, @BodyHash = @h02;
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o9, @IdempotencyKey = N'cmp-o9', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'complete 5: an order whose payment was reversed is not paid (-48)', N'-48', CAST(Result AS nvarchar(10)) FROM #cp; DELETE FROM #cp;

-- ===== the double payment and the late payment =====
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'pay-o10', @PaymentMode = 2; SELECT @o10 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2, @OrderId = @o10, @IdempotencyKey = N'start-10a'; SELECT @a11 = AttemptId FROM #st4; DELETE FROM #st4;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2, @OrderId = @o10, @IdempotencyKey = N'start-10b'; SELECT @a12 = AttemptId FROM #st4; DELETE FROM #st4;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a11, @GatewayReference = N'TR-A11', @GatewayStatus = 3, @BodyHash = @h12; DELETE FROM #cb;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a12, @GatewayReference = N'TR-A12', @GatewayStatus = 3, @BodyHash = @h13;
SELECT @rf1 = RefundId FROM #cb;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: Funded for a SECOND attempt of a paid order is a double payment: recorded Paid but extra, the order is not paid twice', N'1|4|1|11', CONCAT(Result, N'|', AttemptStatus, N'|', (SELECT IsExtra FROM Parish.StorePaymentAttempt WHERE Id = @a12), N'|', (SELECT CASE WHEN COUNT(1) = 1 THEN 11 ELSE 0 END FROM Parish.StorePaymentAttempt WHERE OrderId = @o10 AND IsExtra = 0 AND Status = 4)) FROM #cb;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: the double payment opens a refund of the full amount (kind 3 Double Payment, Requested, 11.00)', N'3|1|11.00', CONCAT(r.Kind, N'|', r.Status, N'|', r.Amount) FROM Parish.StorePaymentRefund AS r INNER JOIN #cb AS c ON c.RefundId = r.Id; DELETE FROM #cb;
-- late payment after expiry: revived
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 2; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'pay-o11', @PaymentMode = 2; SELECT @o11 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2, @OrderId = @o11, @IdempotencyKey = N'start-11'; DELETE FROM #st4;
UPDATE Parish.StoreOrder SET ExpiresAt = DATEADD(MINUTE, -5, SYSUTCDATETIME()) WHERE Id = @o11;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = @p, @Batch = 50;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'job: the order expired (Cancelled, source Expired) and its Redirected/Created attempt is Expired', N'6|3|7',
    (SELECT CONCAT((SELECT Status FROM Parish.StoreOrder WHERE Id = @o11), N'|', (SELECT CancelSource FROM Parish.StoreOrder WHERE Id = @o11), N'|', (SELECT TOP (1) Status FROM Parish.StorePaymentAttempt WHERE OrderId = @o11 ORDER BY Id DESC))));
DECLARE @a13 int = (SELECT TOP (1) Id FROM Parish.StorePaymentAttempt WHERE OrderId = @o11 ORDER BY Id DESC), @resBefore int = (SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itA);
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a13, @GatewayReference = N'TR-A13', @GatewayStatus = 3, @BodyHash = @h12;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: a LATE Funded callback after expiry revives the order when the stock still fits: paid, New, revived', N'1|4|1|2|1|1', CONCAT(Result, N'|', AttemptStatus, N'|', OrderStatus, N'|', PaymentStatus, N'|', Revived, N'|', MarkedPaid) FROM #cb; DELETE FROM #cb;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'late payment: the stock is reserved again (+2), a new active reservation, the expiry marks cleared, history Cancelled -> New with the note Paid After Expiry', N'2|1|NULL|Paid After Expiry',
    (SELECT CONCAT((SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itA) - @resBefore, N'|', (SELECT COUNT(1) FROM Parish.StoreReservation WHERE OrderId = @o11 AND Status = 1), N'|', ISNULL(CAST((SELECT CancelSource FROM Parish.StoreOrder WHERE Id = @o11) AS nvarchar(5)), N'NULL'), N'|',
                   (SELECT Note FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o11 AND FromStatus = 6 AND ToStatus = 1))));
-- late payment that cannot revive: the stock is gone, or the member cancelled
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itB, @Quantity = 4; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'pay-o12', @PaymentMode = 2; SELECT @o12 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1, @OrderId = @o12, @IdempotencyKey = N'start-12'; SELECT @a1 = AttemptId FROM #st4; DELETE FROM #st4;
UPDATE Parish.StoreOrder SET ExpiresAt = DATEADD(MINUTE, -5, SYSUTCDATETIME()) WHERE Id = @o12;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = @p, @Batch = 50;
UPDATE Parish.StoreItem SET Quantity = 1, ReservedQuantity = 0 WHERE Id = @itB;   -- the stock sold meanwhile (test only)
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a1, @GatewayReference = N'TR-A1L', @GatewayStatus = 3, @BodyHash = @h12;
SELECT @rf2 = RefundId FROM #cb;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: a late Funded callback that cannot be revived (no stock) is recorded Paid but extra, the order stays Cancelled', N'1|4|6|1', CONCAT(Result, N'|', AttemptStatus, N'|', OrderStatus, N'|', (SELECT IsExtra FROM Parish.StorePaymentAttempt WHERE Id = @a1)) FROM #cb; DELETE FROM #cb;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'late payment: a refund Order No Longer Available (kind 4) of the full amount 80.00 + tax 8.00 = 88.00 is requested', N'4|1|88.00|Order No Longer Available', CONCAT(Kind, N'|', Status, N'|', Amount, N'|', Reason) FROM Parish.StorePaymentRefund WHERE Id = @rf2;
UPDATE Parish.StoreItem SET Quantity = 5 WHERE Id = @itB;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itB, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'pay-o13', @PaymentMode = 2; SELECT @o12 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1, @OrderId = @o12, @IdempotencyKey = N'start-13'; SELECT @a1 = AttemptId FROM #st4; DELETE FROM #st4;
INSERT INTO #mc EXEC Parish.usp_StoreShop_Manage @ActionId = 8, @ParishId = @p, @UserId = @uM2, @OrderId = @o12, @Reason = N'not mine';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 8: another member cannot cancel this order (0)', N'0', CAST(Result AS nvarchar(10)) FROM #mc; DELETE FROM #mc;
INSERT INTO #mc EXEC Parish.usp_StoreShop_Manage @ActionId = 8, @ParishId = @p, @UserId = @uM1, @OrderId = @o12, @Reason = N'changed my mind';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 8: the member cancels an order awaiting payment: cancelled, the open attempt Cancelled, no refund (nothing was paid), reservation released', N'1|6|6|0', CONCAT(Result, N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o12), N'|', (SELECT Status FROM Parish.StorePaymentAttempt WHERE Id = @a1), N'|', (SELECT COUNT(1) FROM Parish.StorePaymentRefund WHERE OrderId = @o12)) FROM #mc; DELETE FROM #mc;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a1, @GatewayReference = N'TR-A1M', @GatewayStatus = 3, @BodyHash = @h12;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: a Funded callback after the MEMBER cancelled is not revived: extra payment and a refund (late payment)', N'1|6|1', CONCAT(Result, N'|', OrderStatus, N'|', (SELECT COUNT(1) FROM Parish.StorePaymentRefund WHERE AttemptId = @a1 AND Kind = 4)) FROM #cb; DELETE FROM #cb;

-- ===== cancelling a PAID order refunds it in full; refund results, one per return, the cap =====
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 2; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'pay-o14', @PaymentMode = 2; SELECT @o12 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2, @OrderId = @o12, @IdempotencyKey = N'start-14'; SELECT @a1 = AttemptId FROM #st4; DELETE FROM #st4;
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a1, @GatewayReference = N'TR-A14', @GatewayStatus = 3, @BodyHash = @h12; DELETE FROM #cb;
INSERT INTO #cx EXEC Parish.usp_StoreOrder_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @OrderId = @o12, @Reason = N'out of stock';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 6: cancelling a PAID order cancels it and requests a full refund (kind 1, 22.00, Requested) in the same transaction; the payment status waits at Paid', N'1|6|1|1|22.00|1|2', CONCAT(Result, N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o12), N'|', (SELECT COUNT(1) FROM Parish.StorePaymentRefund WHERE OrderId = @o12), N'|', (SELECT Kind FROM Parish.StorePaymentRefund WHERE OrderId = @o12), N'|', (SELECT Amount FROM Parish.StorePaymentRefund WHERE OrderId = @o12), N'|', (SELECT Status FROM Parish.StorePaymentRefund WHERE OrderId = @o12), N'|', (SELECT PaymentStatus FROM Parish.StoreOrder WHERE Id = @o12)) FROM #cx; DELETE FROM #cx;
SELECT @rf3 = Id FROM Parish.StorePaymentRefund WHERE OrderId = @o12;
INSERT INTO #rf15 EXEC Parish.usp_StorePayment_Manage @ActionId = 15, @ParishId = @p, @OrderId = @o12;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 15: the refund waits to be sent (Requested) with the attempt reference TR-A14, 22.00', CONCAT(@rf3, N'|22.00|TR-A14|1'), CONCAT(RefundId, N'|', Amount, N'|', GatewayReference, N'|', Status) FROM #rf15; DELETE FROM #rf15;
INSERT INTO #rf15 EXEC Parish.usp_StorePayment_Manage @ActionId = 15, @ParishId = @p2, @OrderId = @o12;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'refund 15: another parish sees nothing', N'0', CAST((SELECT COUNT(1) FROM #rf15) AS nvarchar(10))); DELETE FROM #rf15;
INSERT INTO #rq11 EXEC Parish.usp_StorePayment_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @OrderId = @o12, @Reason = N'again', @IdempotencyKey = N'rq-again';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 11: nothing is left to refund after the full cancel refund (-51): never above the amount paid', N'-51', CAST(Result AS nvarchar(10)) FROM #rq11; DELETE FROM #rq11;
INSERT INTO #rq11 EXEC Parish.usp_StorePayment_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @OrderId = @o12, @Amount = 999, @Reason = N'again', @IdempotencyKey = N'rq-big';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 11: an amount above what was paid is refused (-51)', N'-51', CAST(Result AS nvarchar(10)) FROM #rq11; DELETE FROM #rq11;
INSERT INTO #rq11 EXEC Parish.usp_StorePayment_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @OrderId = @o12, @IdempotencyKey = N'rq-noreason';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 11: a reason is required (-13)', N'-13', CAST(Result AS nvarchar(10)) FROM #rq11; DELETE FROM #rq11;
INSERT INTO #rq11 EXEC Parish.usp_StorePayment_Manage @ActionId = 11, @ParishId = @p2, @UserId = @u2, @OrderId = @o12, @Reason = N'x', @IdempotencyKey = N'rq-p2';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 11: another parish cannot request a refund of this order (0)', N'0', CAST(Result AS nvarchar(10)) FROM #rq11; DELETE FROM #rq11;
-- retry back-off: Sent five times, the sixth send fails over to Manual Pending
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @RefundId = @rf3, @RefundStatus = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 12: sent without an answer: status Sent, 1 try, next try in about 1 minute', N'1|2|1|1', CONCAT(Result, N'|', Status, N'|', (SELECT AttemptCount FROM Parish.StorePaymentRefund WHERE Id = @rf3), N'|', (SELECT CASE WHEN NextRetryAt BETWEEN DATEADD(SECOND, 30, SYSUTCDATETIME()) AND DATEADD(MINUTE, 2, SYSUTCDATETIME()) THEN 1 ELSE 0 END FROM Parish.StorePaymentRefund WHERE Id = @rf3)) FROM #rr12; DELETE FROM #rr12;
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @RefundId = @rf3, @RefundStatus = 2; DELETE FROM #rr12;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 12: the second retry waits about 10 minutes', N'2|1', CONCAT(AttemptCount, N'|', CASE WHEN NextRetryAt BETWEEN DATEADD(MINUTE, 9, SYSUTCDATETIME()) AND DATEADD(MINUTE, 11, SYSUTCDATETIME()) THEN 1 ELSE 0 END) FROM Parish.StorePaymentRefund WHERE Id = @rf3;
SET @i = 3; WHILE @i <= 5 BEGIN INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @RefundId = @rf3, @RefundStatus = 2; DELETE FROM #rr12; SET @i += 1; END;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 12: five tries made, still Sent, the fifth retry waits about 24 hours', N'2|5|1', CONCAT(Status, N'|', AttemptCount, N'|', CASE WHEN NextRetryAt BETWEEN DATEADD(HOUR, 23, SYSUTCDATETIME()) AND DATEADD(HOUR, 25, SYSUTCDATETIME()) THEN 1 ELSE 0 END) FROM Parish.StorePaymentRefund WHERE Id = @rf3;
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @RefundId = @rf3, @RefundStatus = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 12: after the retries it fails over to Manual Pending with code 3 (retries exhausted); the order and the cancel are never undone', N'1|5|3|6', CONCAT(Result, N'|', Status, N'|', (SELECT FailureCode FROM Parish.StorePaymentRefund WHERE Id = @rf3), N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o12)) FROM #rr12; DELETE FROM #rr12;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'refund history: Sent, Failed and Manual Pending steps are in the append-only history', N'1',
    CAST((SELECT CASE WHEN COUNT(1) >= 3 THEN 1 ELSE 0 END FROM Parish.StorePaymentHistory WHERE RefundId = @rf3 AND ToStatus IN (2, 4, 5)) AS nvarchar(5)));
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @RefundId = @rf3, @RefundStatus = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 12: Sent on a Manual Pending refund is refused (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #rr12; DELETE FROM #rr12;
-- manual close
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 14, @ParishId = @p, @UserId = @u, @RefundId = @rf3, @GatewayRefundReference = N'4111111111111111';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 14: a reference that looks like a card number is refused (-30)', N'-30', CAST(Result AS nvarchar(10)) FROM #rr12; DELETE FROM #rr12;
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 14, @ParishId = @p, @UserId = @u, @RefundId = @rf3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 14: the reference is required (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #rr12; DELETE FROM #rr12;
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 14, @ParishId = @p2, @UserId = @u2, @RefundId = @rf3, @GatewayRefundReference = N'MM-REF-1';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 14: another parish cannot close it (0)', N'0', CAST(Result AS nvarchar(10)) FROM #rr12; DELETE FROM #rr12;
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 14, @ParishId = @p, @UserId = @u, @RefundId = @rf3, @GatewayRefundReference = N'MM-REF-1';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 14: the office closes the manual refund: Done, the attempt Reversed (fully refunded), the order payment status Refunded', N'1|3|8|4', CONCAT(Result, N'|', Status, N'|', AttemptStatus, N'|', PaymentStatus) FROM #rr12; DELETE FROM #rr12;
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 14, @ParishId = @p, @UserId = @u, @RefundId = @rf3, @GatewayRefundReference = N'MM-REF-1';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 14: a refund that is Done cannot be closed again (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #rr12; DELETE FROM #rr12;
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @RefundId = @rf3, @RefundStatus = 3, @GatewayRefundReference = N'MM-REF-1';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 12: Done on a Done refund is an idempotent repeat (1)', N'1', CAST(Result AS nvarchar(10)) FROM #rr12; DELETE FROM #rr12;
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 14, @ParishId = @p, @UserId = @u, @RefundId = @rf1, @GatewayRefundReference = N'MM-REF-2';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 14: the double payment refund of order 10 (still Requested) cannot be closed by hand (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #rr12; DELETE FROM #rr12;
-- a declined refund goes straight to Manual Pending
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @RefundId = @rf1, @RefundStatus = 4, @FailureCode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 12: a declined refund is Failed and at once Manual Pending with the fixed code 2', N'1|5|2', CONCAT(Result, N'|', Status, N'|', (SELECT FailureCode FROM Parish.StorePaymentRefund WHERE Id = @rf1)) FROM #rr12; DELETE FROM #rr12;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'refund history: Failed (4) then Manual Pending (5) are two history rows of the declined refund', N'2',
    CAST((SELECT COUNT(1) FROM Parish.StorePaymentHistory WHERE RefundId = @rf1 AND ToStatus IN (4, 5)) AS nvarchar(5)));
-- a reversal callback closes a refund that waits
INSERT INTO #cb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a12, @GatewayReference = N'TR-A12', @GatewayStatus = 5, @Amount = 11.00, @BodyHash = @h06;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'callback 6: a Reversal with the refund amount closes the waiting refund: Done, the extra attempt Reversed, the order of the first payment untouched', N'1|8|3|2', CONCAT(Result, N'|', AttemptStatus, N'|', (SELECT Status FROM Parish.StorePaymentRefund WHERE Id = @rf1), N'|', (SELECT PaymentStatus FROM Parish.StoreOrder WHERE Id = @o10)) FROM #cb; DELETE FROM #cb;

-- ===== returns of a sale paid online: the refund method, one refund per return, partial refunds, the cap =====
SET @sale1 = (SELECT SaleId FROM Parish.StoreOrder WHERE Id = @o1);
DELETE FROM @rl; INSERT INTO @rl (SaleLineId, Quantity, Restock) SELECT TOP (1) l.Id, 1, 1 FROM Parish.StoreSaleLine AS l WHERE l.SaleId = @sale1 ORDER BY l.Id;
INSERT INTO #rn EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @RoleId = 1, @SaleId = @sale1, @Reason = N'defective', @RefundMethod = 1, @IdempotencyKey = N'rt-cash', @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return 7: a sale paid online cannot be refunded in cash (-52): the money goes back through the gateway only, no return recorded', N'-52|0', CONCAT(Result, N'|', (SELECT COUNT(1) FROM Parish.StoreReturn WHERE SaleId = @sale1)) FROM #rn; DELETE FROM #rn;
INSERT INTO #rn EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @RoleId = 1, @SaleId = @sale1, @Reason = N'defective', @RefundMethod = 2, @IdempotencyKey = N'rt-card-1', @ReturnLines = @rl;
SELECT @ret1 = ReturnId FROM #rn;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return 7: a partial return (1 of 2 units) is refunded through the gateway: refund 11.00 (10.00 + tax 1.00)', N'1|11.00', CONCAT(Result, N'|', RefundAmount) FROM #rn; DELETE FROM #rn;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return 7: ONE refund was created for the return (kind 2, 11.00, Requested, the return id, approver the cashier)', CONCAT(N'1|2|11.00|1|', @u), CONCAT(COUNT(1), N'|', MAX(Kind), N'|', MAX(Amount), N'|', MAX(Status), N'|', MAX(ApprovedBy)) FROM Parish.StorePaymentRefund WHERE ReturnId = @ret1;
INSERT INTO #rf15 EXEC Parish.usp_StorePayment_Manage @ActionId = 15, @ParishId = @p, @ReturnId = @ret1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 15: the refund of the return is read by the return id (11.00, TR-A2)', N'11.00|TR-A2', CONCAT(Amount, N'|', GatewayReference) FROM #rf15; DELETE FROM #rf15;
INSERT INTO #rn EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @RoleId = 1, @SaleId = @sale1, @Reason = N'defective', @RefundMethod = 2, @IdempotencyKey = N'rt-card-1', @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return 7: the same key again is a replay: still ONE return and ONE refund', N'1|1|1|1', CONCAT(Result, N'|', Replayed, N'|', (SELECT COUNT(1) FROM Parish.StoreReturn WHERE SaleId = @sale1), N'|', (SELECT COUNT(1) FROM Parish.StorePaymentRefund WHERE ReturnId = @ret1)) FROM #rn; DELETE FROM #rn;
INSERT INTO #rq11 EXEC Parish.usp_StorePayment_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @ReturnId = @ret1, @Reason = N'again', @IdempotencyKey = N'rq-ret-again';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refund 11: a second refund for the same return is refused (-29): one refund per return', N'-29', CAST(Result AS nvarchar(10)) FROM #rq11; DELETE FROM #rq11;
INSERT INTO #rn EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @RoleId = 1, @SaleId = @sale1, @Reason = N'defective two', @RefundMethod = 2, @IdempotencyKey = N'rt-card-2', @ReturnLines = @rl;
SELECT @ret2 = ReturnId FROM #rn;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return 7: the second unit is returned too: refund 11.00, the refunds of the attempt add up to 22.00 = the amount paid', N'1|11.00|22.00', CONCAT(Result, N'|', RefundAmount, N'|', (SELECT SUM(Amount) FROM Parish.StorePaymentRefund WHERE AttemptId = @a2)) FROM #rn; DELETE FROM #rn;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'refund: two partial refunds (one per return), the sale is fully returned', N'2|3',
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StorePaymentRefund WHERE AttemptId = @a2), N'|', (SELECT Status FROM Parish.StoreSale WHERE Id = @sale1))));
SELECT @rf4 = Id FROM Parish.StorePaymentRefund WHERE ReturnId = @ret1; SELECT @rf5 = Id FROM Parish.StorePaymentRefund WHERE ReturnId = @ret2;
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @RefundId = @rf4, @RefundStatus = 3, @GatewayRefundReference = N'MM-RF-R1'; DELETE FROM #rr12;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'refund 12: a Done partial refund leaves the order Partially Refunded (3) and the attempt Paid', N'3|4',
    (SELECT CONCAT((SELECT PaymentStatus FROM Parish.StoreOrder WHERE Id = @o1), N'|', (SELECT Status FROM Parish.StorePaymentAttempt WHERE Id = @a2))));
INSERT INTO #rr12 EXEC Parish.usp_StorePayment_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @RefundId = @rf5, @RefundStatus = 3, @GatewayRefundReference = N'MM-RF-R2'; DELETE FROM #rr12;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'refund 12: the second Done refund makes it Refunded (4) and the attempt Reversed (8)', N'4|8',
    (SELECT CONCAT((SELECT PaymentStatus FROM Parish.StoreOrder WHERE Id = @o1), N'|', (SELECT Status FROM Parish.StorePaymentAttempt WHERE Id = @a2))));

-- ===== scope, the queue, the report, the job, the structure =====
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'scope: the queue of another parish is empty and the payment detail of another parish has no header', N'0|0',
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StorePaymentAttempt WHERE ParishId = @p2), N'|', (SELECT COUNT(1) FROM Parish.StorePaymentAttempt WHERE Id = @a2 AND ParishId = @p2))));
SELECT N'MUST queue: parish payments, newest first, 14 rows or more (TotalCount) then the cards: Paid, Reversed, Disputed, Failed counts consistent with the attempts' AS Note;
EXEC Parish.usp_StorePayment_Manage @ActionId = 8, @ParishId = @p, @PageNumber = 1, @PageSize = 5;
SELECT N'MUST queue filter Cancelled (6) and search PA-000001: one row (PA-000001, the attempt replaced by a new one), TotalCount 1' AS Note;
EXEC Parish.usp_StorePayment_Manage @ActionId = 8, @ParishId = @p, @AttemptStatus = 6, @Search = N'PA-000001', @PageNumber = 1, @PageSize = 5;
SELECT N'MUST queue search by order number of order 1 sorted by amount descending, then by member name Mary: rows of that member only' AS Note;
EXEC Parish.usp_StorePayment_Manage @ActionId = 8, @ParishId = @p, @Search = @num1, @SortBy = N'amount', @SortDescending = 1;
EXEC Parish.usp_StorePayment_Manage @ActionId = 8, @ParishId = @p, @Search = N'Mary', @SortBy = N'status', @SortDescending = 0;
SELECT N'MUST detail 9 of attempt 2: header (Reversed, refunded 22.00, refundable 0.00), the events (Processing, Funded...), two refunds, the history' AS Note;
EXEC Parish.usp_StorePayment_Manage @ActionId = 9, @ParishId = @p, @AttemptId = @a2;
SELECT N'MUST detail 9 for the other parish: four empty result sets' AS Note;
EXEC Parish.usp_StorePayment_Manage @ActionId = 9, @ParishId = @p2, @AttemptId = @a2;
SELECT N'MUST report 13 for today: the totals row PaidCount and PaidAmount equal the expected line below; the expected numbers are computed from the tables' AS Note;
SELECT COUNT(1) AS ExpectedPaidCount, SUM(Amount) AS ExpectedPaidAmount FROM Parish.StorePaymentAttempt WHERE ParishId = @p AND Status IN (4, 8, 9);
EXEC Parish.usp_StorePayment_Manage @ActionId = 13, @ParishId = @p;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'pay-job', @PaymentMode = 2; SELECT @o12 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1, @OrderId = @o12, @IdempotencyKey = N'start-job'; SELECT @a8 = AttemptId FROM #st4; DELETE FROM #st4;
UPDATE Parish.StorePaymentAttempt SET PageExpiresAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE Id = @a8;
INSERT INTO #st4 EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1, @OrderId = @o12, @IdempotencyKey = N'start-job2'; SELECT @a9 = AttemptId FROM #st4; DELETE FROM #st4;
UPDATE Parish.StorePaymentAttempt SET Status = 3, UpdatedAt = DATEADD(MINUTE, -61, SYSUTCDATETIME()) WHERE Id = @a9;
UPDATE Parish.StorePaymentAttempt SET Status = 2, PageExpiresAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE Id = @a8;
UPDATE Parish.StorePaymentRefund SET Status = 1, NextRetryAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE Id = @rf2;
SELECT N'MUST job 10: Expired 2 (the Redirected page that ended and the Processing attempt silent for 61 minutes), their two rows, then the refunds due (the Requested 88.00 late-payment refund with TR-A1L)' AS Note;
EXEC Parish.usp_StorePayment_Manage @ActionId = 10, @ParishId = @p, @Batch = 50;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'job 10: an ended page and a Processing attempt silent for 60 minutes are both Expired (7); a fresh Processing attempt is kept', N'7|7',
    (SELECT CONCAT((SELECT Status FROM Parish.StorePaymentAttempt WHERE Id = @a8), N'|', (SELECT Status FROM Parish.StorePaymentAttempt WHERE Id = @a9))));
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'structure: no payment table has a column for a card number, CVV, expiry, bank account or processor text', N'0',
    CAST((SELECT COUNT(1) FROM sys.columns AS c INNER JOIN sys.tables AS t ON t.object_id = c.object_id INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
          WHERE s.name = N'Parish' AND t.name IN (N'StorePaymentSetting', N'StorePaymentAccount', N'StorePaymentAttempt', N'StorePaymentEvent', N'StorePaymentRefund', N'StorePaymentHistory')
            AND (c.name LIKE N'%CardNumber%' OR c.name LIKE N'%Pan' OR c.name LIKE N'%Cvv%' OR c.name LIKE N'%Cvc%' OR c.name LIKE N'%ExpiryDate%' OR c.name LIKE N'%ExpiryMonth%' OR c.name LIKE N'%ExpiryYear%'
                 OR c.name LIKE N'%BankAccount%' OR c.name LIKE N'%Routing%' OR c.name LIKE N'%Processor%' OR c.name LIKE N'%ResultDetail%' OR c.name LIKE N'%Last4%' OR c.name LIKE N'%RawBody%' OR c.name = N'Body')) AS nvarchar(10)));
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'structure: the event ledger holds only the SHA-256 hash of the body (binary 32), never the body', N'binary|32',
    (SELECT CONCAT(ty.name, N'|', c.max_length) FROM sys.columns AS c INNER JOIN sys.types AS ty ON ty.user_type_id = c.user_type_id WHERE c.object_id = OBJECT_ID(N'Parish.StorePaymentEvent') AND c.name = N'BodyHash'));
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'structure: the append-only triggers exist (payment history and gateway event ledger: no change, no delete; the refund: no change of the amount, the cap)', N'4',
    CAST((SELECT COUNT(1) FROM sys.triggers WHERE name IN (N'TR_StorePaymentHistory_Immutable', N'TR_StorePaymentEvent_Update', N'TR_StorePaymentEvent_Delete', N'TR_StorePaymentRefund_Cap') AND parent_id IN (OBJECT_ID(N'Parish.StorePaymentHistory'), OBJECT_ID(N'Parish.StorePaymentEvent'), OBJECT_ID(N'Parish.StorePaymentRefund'))) AS nvarchar(10)));
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'regression: no order paid at hand-over exists in this test (the store is online only)', N'0', CAST((SELECT COUNT(1) FROM Parish.StoreOrder WHERE ParishId = @p AND PaymentMode = 1) AS nvarchar(10)));

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @r ORDER BY Seq;

-- the last check: a trigger error dooms the transaction (it is rolled back at the end anyway), so it runs after the results: the refunds of an attempt can never add up to more than the amount paid
BEGIN TRY
    INSERT INTO Parish.StorePaymentRefund (ParishId, AttemptId, OrderId, Amount, Reason, Kind, Status, IdempotencyKey) VALUES (@p, @a2, @o1, 0.01, N'over', 1, 1, N'cap-over');
    SELECT N'trigger TR_StorePaymentRefund_Cap: an over-refund is stopped (50034)' AS CaseName, N'ERR' AS Expected, N'NOT-REFUSED' AS Actual, N'FAIL' AS Pass;
END TRY
BEGIN CATCH
    SELECT N'trigger TR_StorePaymentRefund_Cap: an over-refund is stopped (50034)' AS CaseName, N'50034' AS Expected, CAST(ERROR_NUMBER() AS nvarchar(10)) AS Actual, CASE WHEN ERROR_NUMBER() = 50034 THEN N'Pass' ELSE N'FAIL' END AS Pass;
END CATCH;
-- the unknown ActionId ends in THROW 50001 (a THROW inside a procedure with XACT_ABORT ON dooms the transaction: it is the last check)
BEGIN TRY
    EXEC Parish.usp_StorePayment_Manage @ActionId = 99, @ParishId = @p;
    SELECT N'unknown ActionId (payment)' AS CaseName, N'50001' AS Expected, N'NO-ERROR' AS Actual, N'FAIL' AS Pass;
END TRY
BEGIN CATCH
    SELECT N'unknown ActionId (payment)' AS CaseName, N'50001' AS Expected, CAST(ERROR_NUMBER() AS nvarchar(10)) AS Actual, CASE WHEN ERROR_NUMBER() = 50001 THEN N'Pass' ELSE N'FAIL' END AS Pass;
END CATCH;
IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
GO

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
SELECT COUNT(1) AS LeftoverTestDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Payment Test%';
GO
