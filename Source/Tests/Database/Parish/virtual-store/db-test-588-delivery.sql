-- Database test of scripts 588 to 592 (Virtual Store phase E, delivery; Doc/Backend/VirtualStorePhaseE.md, section 7): the delivery setting, the zones (overlap, longest prefix, no zone, inactive zone), the fee and
-- the free-above amount, the address copy at placing, the member's own delivery block, every delivery step and every refused step (-36, -38, -41, -42), the stock at Ship and at Return (damaged and not damaged),
-- the idempotent Delivered, one sale per order with the fee as a sale line without an item, the fee line that a return cannot touch, the pickup order that is not affected, another parish's order, the expiry job
-- that ignores a shipped order, the ledger types 8 and 9. Everything runs in ONE transaction that is rolled back at the end, with fictional data. Nothing is left behind. The procedures that answer several
-- result sets (queue, get, my order, zones list, movement report) are printed under a "MUST" note; every other row is Pass / FAIL.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-588-delivery.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #x (Result int);
CREATE TABLE #sv (Result int, LineCount int);
CREATE TABLE #pl (Result int, OrderId bigint, OrderNumber nvarchar(30), Total decimal(18, 2), ExpiresAt datetime2(3), Replayed bit, FailedItemId int);
CREATE TABLE #opt (OrderingEnabled bit, HasMemberProfile bit, ReservationHours int, PickupInstructions nvarchar(500), MaxOpenOrders int, MaxLinesPerOrder int, TaxRate decimal(5, 2), Currency nvarchar(3), StoreName nvarchar(100), CartLineCount int, OpenOrders int, DeliveryEnabled bit, AllowCashOnDelivery bit, DeliveryNote nvarchar(500));
CREATE TABLE #os (OrderingEnabled bit, ReservationHours int, MaxOpenOrdersPerMember int, MaxLinesPerOrder int, PickupInstructions nvarchar(500), UpdatedAt datetime2(3), DeliveryEnabled bit, AllowCashOnDelivery bit, DeliveryNote nvarchar(500));
CREATE TABLE #z3 (Result int, ZoneId int, ConflictZoneId int);
CREATE TABLE #z4 (Result int, ZoneId int);
CREATE TABLE #z2 (ZoneId int, Name nvarchar(80), ZipPrefixes nvarchar(200), Fee decimal(10, 2), FreeAbove decimal(10, 2), IsActive bit, CreatedAt datetime2(3), UpdatedAt datetime2(3));
CREATE TABLE #fee (Result int, ZoneId int, ZoneName nvarchar(80), ZoneFee decimal(10, 2), FreeAbove decimal(10, 2), DeliveryFee decimal(10, 2), IsFree bit, Subtotal decimal(18, 2), TaxAmount decimal(18, 2), Total decimal(18, 2));
CREATE TABLE #zn (ZoneId int, Name nvarchar(80), ZipPrefixes nvarchar(200), Fee decimal(10, 2), FreeAbove decimal(10, 2));
CREATE TABLE #st (Result int, OrderId bigint, OrderNumber nvarchar(30), MemberId int, MemberUserId int, Status tinyint);
CREATE TABLE #sh (Result int, OrderId bigint, OrderNumber nvarchar(30), MemberId int, MemberUserId int, Status tinyint, FailedItemId int);
CREATE TABLE #dv (Result int, OrderId bigint, SaleId bigint, ReceiptNumber nvarchar(30), Total decimal(18, 2), ChangeDue decimal(18, 2), Replayed bit, MemberId int, MemberUserId int, OrderNumber nvarchar(30), Status tinyint);
CREATE TABLE #rt (Result int, OrderId bigint, OrderNumber nvarchar(30), MemberId int, MemberUserId int, Status tinyint, RestockedUnits int, DamagedUnits int);
CREATE TABLE #cx (Result int, OrderId bigint, OrderNumber nvarchar(30), MemberId int, MemberUserId int);
CREATE TABLE #mc (Result int, OrderId bigint, OrderNumber nvarchar(30));
CREATE TABLE #cp (Result int, OrderId bigint, SaleId bigint, ReceiptNumber nvarchar(30), Total decimal(18, 2), ChangeDue decimal(18, 2), Replayed bit, FailedItemId int, MemberId int, MemberUserId int, OrderNumber nvarchar(30));
CREATE TABLE #ex (Result int, ExpiresAt datetime2(3), OrderId bigint, OrderNumber nvarchar(30), MemberId int, MemberUserId int);
CREATE TABLE #rn (Result int, ReturnId bigint, ReturnNumber nvarchar(30), RefundAmount decimal(18, 2), Replayed bit, FailedLineId bigint);
CREATE TABLE #ord (OrderId bigint, OrderNumber nvarchar(30), Status tinyint, StatusName nvarchar(30), MemberId int, MemberName nvarchar(150), Total decimal(18, 2), Currency nvarchar(3), UnitCount int, ExpiresAt datetime2(3), CreatedAt datetime2(3), UpdatedAt datetime2(3), FulfilmentType tinyint, DeliveryFee decimal(10, 2), City nvarchar(80), Zip nvarchar(10));
CREATE TABLE #mo (OrderId bigint, OrderNumber nvarchar(30), Status tinyint, StatusName nvarchar(30), Total decimal(18, 2), Currency nvarchar(3), UnitCount int, ExpiresAt datetime2(3), CreatedAt datetime2(3), SaleId bigint, FulfilmentType tinyint, DeliveryFee decimal(10, 2));
CREATE TABLE #pm (Result int, MovementId bigint, QuantityBefore int, QuantityAfter int, Replayed bit);
CREATE TABLE #ac3 (Result int, HasKey bit);
GO

-- test helper (a temporary procedure, gone with the session): the online payment of an order exactly as the gateway callback does it (start the payment, then the Funded callback). Fictional data only, no provider.
CREATE PROCEDURE #PayOrder @ParishId int, @UserId int, @OrderId bigint, @Tag nvarchar(20)
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #hst (Result int, AttemptId int, PaymentNumber nvarchar(30), OrderId bigint, OrderNumber nvarchar(30), Amount decimal(18, 2), Currency nvarchar(3), Status tinyint, Replayed bit, PageExpiresAt datetime2(3), ProviderOrganizationId int, OrgKey nvarchar(200), MemberFirstName nvarchar(100), MemberLastName nvarchar(100), MemberEmail nvarchar(255));
    CREATE TABLE #hcb (Result int, Outcome tinyint, AttemptId int, OrderId bigint, ParishId int, OrderNumber nvarchar(30), MemberUserId int, AttemptStatus tinyint, OrderStatus tinyint, PaymentStatus tinyint, MarkedPaid bit, Revived bit, RefundId bigint, RefundAmount decimal(18, 2));
    DECLARE @a int, @k nvarchar(64) = CONCAT(N'zz-pay-', @Tag, N'-', @OrderId), @ref nvarchar(100) = CONCAT(N'TR-ZZ-', @Tag, N'-', @OrderId), @h binary(32) = HASHBYTES('SHA2_256', CONCAT(N'zz-body-', @Tag, N'-', @OrderId));
    INSERT INTO #hst EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @ParishId, @UserId = @UserId, @OrderId = @OrderId, @IdempotencyKey = @k;
    SELECT @a = AttemptId FROM #hst;
    INSERT INTO #hcb EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @a, @GatewayReference = @ref, @GatewayStatus = 3, @BodyHash = @h;
END
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(300), Expected nvarchar(300), Actual nvarchar(300));
DECLARE @d int, @p int, @p2 int, @u int, @u2 int, @uM1 int, @uM2 int, @fam int, @m1 int, @m2 int, @cat int, @itA int, @itB int, @res int, @z1 int, @z2 int, @z3 int, @zx int;
DECLARE @o1 bigint, @o2 bigint, @o3 bigint, @o4 bigint, @o5 bigint, @o6 bigint, @o7 bigint, @o8 bigint, @num1 nvarchar(30), @sale1 bigint, @fl1 bigint, @mv bigint, @c bigint;
DECLARE @pay Parish.StoreSalePaymentType, @none Parish.StoreSalePaymentType, @dam Parish.StoreDeliveryDamagedType, @nodam Parish.StoreDeliveryDamagedType, @rl Parish.StoreReturnLineType;

-- ===== setup: two parishes, staff, two members, items, the sales and order settings =====
INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Delivery Test Diocese', NULL); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZDLV1', N'ZZ Delivery Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZDLV2', N'ZZ Delivery Parish Two', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office2@zz.test', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.dlv.staff@test.local', 0x01, N'Sam', N'Dispatcher', 1); SET @u = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p2, N'zz.dlv.staff2@test.local', 0x01, N'Tina', N'Other', 1); SET @u2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.dlv.m1@test.local', 0x01, N'Mary', N'Member', 10); SET @uM1 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.dlv.m2@test.local', 0x01, N'Paul', N'Parishioner', 10); SET @uM2 = SCOPE_IDENTITY();
INSERT INTO Parish.StoreSetting (ParishId, IsEnabled, StoreName, Currency) VALUES (@p, 1, N'ZZ Delivery Store', N'USD');
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p, N'ZDF1', N'ZZ Delivery Family', N'1', N'zz.dlv.f@test.local', N'1', N'T', N'1', 1);
SET @fam = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES (@p, @fam, @uM1, N'ZDM1', N'Mary', N'Member', '1980-01-01', 0, 1, 1, N'5550101', 1);
SET @m1 = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES (@p, @fam, @uM2, N'ZDM2', N'Paul', N'Parishioner', '1980-01-01', 0, 1, 1, N'5550102', 1);
SET @m2 = SCOPE_IDENTITY();
INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Name = N'Rosaries'; SELECT @cat = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Wooden Rosary', @Code = N'WR-1', @Quantity = 50, @UnitId = 1, @Price = 10.00; SELECT @itA = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Holy Card', @Code = N'HC-1', @Quantity = 5, @UnitId = 1, @Price = 20.00; SELECT @itB = Result FROM #x; DELETE FROM #x;
UPDATE Parish.StoreItem SET PublishStatus = 2 WHERE Id IN (@itA, @itB);
INSERT INTO #x EXEC Parish.usp_StoreSale_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @TaxRate = 10, @ReceiptPrefix = N'R', @ReceiptFooter = N'Thank You', @ReturnPeriodDays = 30, @StaffMaxDiscountPercent = 10; DELETE FROM #x;

-- ===== the delivery setting and the feature right =====
INSERT INTO #os EXEC Parish.usp_StoreOrder_Manage @ActionId = 8, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setting 8: a parish without a row has delivery off and cash on delivery off', N'0|0|NULL', CONCAT(DeliveryEnabled, N'|', AllowCashOnDelivery, N'|', ISNULL(DeliveryNote, N'NULL')) FROM #os; DELETE FROM #os;
INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 48, @MaxOpenOrdersPerMember = 10, @MaxLinesPerOrder = 5; DELETE FROM #x;
INSERT INTO #os EXEC Parish.usp_StoreOrder_Manage @ActionId = 8, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setting 9: saving the order settings without the delivery fields leaves delivery off', N'1|0|0', CONCAT(OrderingEnabled, N'|', DeliveryEnabled, N'|', AllowCashOnDelivery) FROM #os; DELETE FROM #os;
INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 48, @MaxOpenOrdersPerMember = 10, @MaxLinesPerOrder = 5, @DeliveryEnabled = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setting 9: DeliveryEnabled without AllowCashOnDelivery is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'right 125: the feature and its three default rights exist', N'1|3',
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.ModuleFeature WHERE Id = 125 AND ParentId = 117 AND RoutePath = N'/virtual-store/delivery'), N'|', (SELECT COUNT(1) FROM Parish.ModuleRight WHERE FeatureId = 125 AND ParishId IS NULL AND RoleId IN (1, 6, 7) AND AccessRight = 1))));

-- a delivery order while delivery is off, then while cash on delivery is not allowed
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 2; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'dlv-off', @FulfilmentType = 2, @RecipientName = N'Mary Member', @Phone = N'555-0101', @AddressLine1 = N'1 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94105';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: a delivery order while delivery is off is refused (-39)', N'-39', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 48, @MaxOpenOrdersPerMember = 10, @MaxLinesPerOrder = 5, @DeliveryEnabled = 1, @AllowCashOnDelivery = 0, @DeliveryNote = N'We deliver on Fridays';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setting 9: delivery on, cash on delivery off is saved', N'1', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'dlv-nocash', @FulfilmentType = 2, @RecipientName = N'Mary Member', @Phone = N'555-0101', @AddressLine1 = N'1 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94105';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: cash on delivery not allowed is refused (-45)', N'-45', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 48, @MaxOpenOrdersPerMember = 10, @MaxLinesPerOrder = 5, @DeliveryEnabled = 1, @AllowCashOnDelivery = 1, @DeliveryNote = N'We deliver on Fridays'; DELETE FROM #x;
-- the store is online only: a ready merchant account and online payment on (fictional key made up at run time); every order below is placed with payment mode 2 and, where it must go on, paid with #PayOrder
DECLARE @pk nvarchar(200) = CONCAT(N'zz-test-only-passphrase-', CAST(NEWID() AS nvarchar(36))), @ok nvarchar(200) = CONCAT(N'zz-test-org-key-', CAST(NEWID() AS nvarchar(36)));
INSERT INTO #ac3 EXEC Parish.usp_StorePayment_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ProviderOrganizationId = 501, @OrgKey = @ok, @EncryptionKey = @pk, @IsActive = 1, @IsCardEnabled = 1; DELETE FROM #ac3;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 1, @AllowPayAtPickup = 0, @PaymentHoldMinutes = 30;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setup: online payment is switched on with a ready account', N'1', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #os EXEC Parish.usp_StoreOrder_Manage @ActionId = 8, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setting 8: the saved delivery setting is read back', N'1|1|We deliver on Fridays', CONCAT(DeliveryEnabled, N'|', AllowCashOnDelivery, N'|', DeliveryNote) FROM #os; DELETE FROM #os;
INSERT INTO #opt EXEC Parish.usp_StoreShop_Manage @ActionId = 1, @ParishId = @p, @UserId = @uM1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 1: delivery is available, cash on delivery allowed, the note is answered', N'1|1|We deliver on Fridays', CONCAT(DeliveryEnabled, N'|', AllowCashOnDelivery, N'|', DeliveryNote) FROM #opt; DELETE FROM #opt;

-- from here on the store is online only: cash on delivery off again
INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 48, @MaxOpenOrdersPerMember = 10, @MaxLinesPerOrder = 5, @DeliveryEnabled = 1, @AllowCashOnDelivery = 0, @DeliveryNote = N'We deliver on Fridays'; DELETE FROM #x;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'dlv-cash', @FulfilmentType = 2, @RecipientName = N'Mary Member', @Phone = N'555-0101', @AddressLine1 = N'1 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94105', @PaymentMode = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: a delivery order paid at hand-over is refused (-45), the store is online only', N'-45', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
-- ===== zones: save, overlap, longest prefix, inactive, list, delete =====
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Local', @ZipPrefixes = N' 941 ,940,941', @Fee = 5.00, @FreeAbove = 100.00;
SELECT @z1 = ZoneId, @res = Result FROM #z3;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'zone 3: a new zone is saved', N'1', CAST(@res AS nvarchar(10))); DELETE FROM #z3;
INSERT INTO #z2 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 2, @ParishId = @p, @ZoneId = @z1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 2: the prefixes are trimmed, upper case, de-duplicated and sorted', N'940,941|5.00|100.00|1', CONCAT(ZipPrefixes, N'|', Fee, N'|', FreeAbove, N'|', IsActive) FROM #z2; DELETE FROM #z2;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Regional', @ZipPrefixes = N'9410', @Fee = 8.50;
SELECT @z2 = ZoneId, @res = Result FROM #z3;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'zone 3: a longer prefix that starts like another zone prefix is allowed', N'1', CAST(@res AS nvarchar(10))); DELETE FROM #z3;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Overlap', @ZipPrefixes = N'941, 942', @Fee = 1.00;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 3: the same prefix in another zone is refused (-43) and names that zone', CONCAT(N'-43|', @z1), CONCAT(Result, N'|', ConflictZoneId) FROM #z3; DELETE FROM #z3;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'local', @ZipPrefixes = N'960', @Fee = 1.00;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 3: a name used by another zone is refused (-46, case does not matter)', N'-46', CAST(Result AS nvarchar(10)) FROM #z3; DELETE FROM #z3;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Bad', @ZipPrefixes = N'94', @Fee = 1.00;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 3: a prefix of 2 characters is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #z3; DELETE FROM #z3;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Bad', @ZipPrefixes = N'9%1', @Fee = 1.00;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 3: a prefix with a wildcard character is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #z3; DELETE FROM #z3;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Bad', @ZipPrefixes = N'970', @Fee = -1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 3: a negative fee is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #z3; DELETE FROM #z3;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Bad', @ZipPrefixes = N'970', @Fee = 1, @FreeAbove = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 3: a free-above of 0 is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #z3; DELETE FROM #z3;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ZoneId = 999999999, @Name = N'Ghost', @ZipPrefixes = N'971', @Fee = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 3: an unknown zone id is not found (0)', N'0', CAST(Result AS nvarchar(10)) FROM #z3; DELETE FROM #z3;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ZoneId = @z1, @Name = N'Local', @ZipPrefixes = N'940,941', @Fee = 5.00, @FreeAbove = 100.00;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 3: a zone saved again with its own prefixes and name is not an overlap', N'1', CAST(Result AS nvarchar(10)) FROM #z3; DELETE FROM #z3;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Closed', @ZipPrefixes = N'950', @Fee = 3.00, @IsActive = 0;
SELECT @z3 = ZoneId FROM #z3; DELETE FROM #z3;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p2, @UserId = @u2, @Name = N'Local', @ZipPrefixes = N'941', @Fee = 2.00;
SELECT @zx = ZoneId, @res = Result FROM #z3;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'zone 3: another parish may use the same name and prefix', N'1', CAST(@res AS nvarchar(10))); DELETE FROM #z3;
INSERT INTO #z2 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 2, @ParishId = @p, @ZoneId = @zx;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'zone 2: a zone of another parish is not answered', N'0', CAST((SELECT COUNT(1) FROM #z2) AS nvarchar(10))); DELETE FROM #z2;
SELECT N'MUST: zones list of the parish: 3 rows (Closed, Local, Regional by name; Closed inactive), TotalCount 3' AS Note;
EXEC Parish.usp_StoreDelivery_Manage @ActionId = 1, @ParishId = @p, @PageNumber = 1, @PageSize = 10;
SELECT N'MUST: zones list sorted by fee descending: Regional 8.50, Local 5.00, Closed 3.00; TotalCount 3' AS Note;
EXEC Parish.usp_StoreDelivery_Manage @ActionId = 1, @ParishId = @p, @PageNumber = 1, @PageSize = 10, @SortBy = N'fee', @SortDescending = 1;
SELECT N'MUST: zones list of the other parish: one row (Local, 941), TotalCount 1' AS Note;
EXEC Parish.usp_StoreDelivery_Manage @ActionId = 1, @ParishId = @p2, @PageNumber = 1, @PageSize = 10;

-- ===== the fee of a ZIP (the cart holds 2 x 10.00, the tax is 10 percent) =====
INSERT INTO #fee EXEC Parish.usp_StoreShop_Manage @ActionId = 12, @ParishId = @p, @UserId = @uM1, @Zip = N'94105';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'fee 12: the longest prefix wins (9410 Regional, fee 8.50), the total holds items, tax and fee', CONCAT(N'1|', @z2, N'|8.50|20.00|2.00|30.50|0'), CONCAT(Result, N'|', ZoneId, N'|', DeliveryFee, N'|', Subtotal, N'|', TaxAmount, N'|', Total, N'|', IsFree) FROM #fee; DELETE FROM #fee;
INSERT INTO #fee EXEC Parish.usp_StoreShop_Manage @ActionId = 12, @ParishId = @p, @UserId = @uM1, @Zip = N'94005';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'fee 12: a ZIP with a shorter prefix gets that zone (Local, fee 5.00)', CONCAT(N'1|', @z1, N'|5.00|100.00'), CONCAT(Result, N'|', ZoneId, N'|', DeliveryFee, N'|', FreeAbove) FROM #fee; DELETE FROM #fee;
INSERT INTO #fee EXEC Parish.usp_StoreShop_Manage @ActionId = 12, @ParishId = @p, @UserId = @uM1, @Zip = N'94005 - 1234';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'fee 12: a ZIP with a space and a hyphen still matches the prefix', CONCAT(N'1|', @z1), CONCAT(Result, N'|', ZoneId) FROM #fee; DELETE FROM #fee;
INSERT INTO #fee EXEC Parish.usp_StoreShop_Manage @ActionId = 12, @ParishId = @p, @UserId = @uM1, @Zip = N'95012';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'fee 12: a ZIP of an inactive zone has no zone (-40)', N'-40|NULL', CONCAT(Result, N'|', ISNULL(CAST(ZoneId AS nvarchar(10)), N'NULL')) FROM #fee; DELETE FROM #fee;
INSERT INTO #fee EXEC Parish.usp_StoreShop_Manage @ActionId = 12, @ParishId = @p, @UserId = @uM1, @Zip = N'12345';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'fee 12: a ZIP that no zone covers (-40)', N'-40', CAST(Result AS nvarchar(10)) FROM #fee; DELETE FROM #fee;
INSERT INTO #fee EXEC Parish.usp_StoreShop_Manage @ActionId = 12, @ParishId = @p, @UserId = @uM1, @Zip = N'94';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'fee 12: a ZIP that is too short (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #fee; DELETE FROM #fee;
INSERT INTO #fee EXEC Parish.usp_StoreShop_Manage @ActionId = 12, @ParishId = @p, @UserId = @uM1, @Zip = N'9410%';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'fee 12: a ZIP with a wildcard character (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #fee; DELETE FROM #fee;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 11; DELETE FROM #sv;
INSERT INTO #fee EXEC Parish.usp_StoreShop_Manage @ActionId = 12, @ParishId = @p, @UserId = @uM1, @Zip = N'94005';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'fee 12: free above 100.00 (11 x 10.00 = 110.00): the fee is 0 and IsFree is 1, total 121.00', N'1|0.00|1|121.00', CONCAT(Result, N'|', DeliveryFee, N'|', IsFree, N'|', Total) FROM #fee; DELETE FROM #fee;
INSERT INTO #fee EXEC Parish.usp_StoreShop_Manage @ActionId = 12, @ParishId = @p, @UserId = @uM1, @Zip = N'94105';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'fee 12: the Regional zone has no free-above: the fee stays 8.50', N'8.50|0', CONCAT(DeliveryFee, N'|', IsFree) FROM #fee; DELETE FROM #fee;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 2; DELETE FROM #sv;
SELECT N'MUST: shop 13 (zones for the member): Local 940,941 5.00 FreeAbove 100.00 and Regional 9410 8.50; the inactive zone is not listed' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 13, @ParishId = @p, @UserId = @uM1;

-- ===== placing a delivery order =====
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'dlv-bad1', @FulfilmentType = 3, @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: an unknown fulfilment type is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'dlv-bad2', @FulfilmentType = 2, @RecipientName = N'Mary Member', @AddressLine1 = N'1 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94105', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: a delivery order without a phone is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'dlv-bad3', @FulfilmentType = 2, @RecipientName = N'Mary Member', @Phone = N'call me', @AddressLine1 = N'1 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94105', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: a phone with letters is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'dlv-bad4', @FulfilmentType = 2, @RecipientName = N'Mary Member', @Phone = N'555-0101', @AddressLine1 = N'1 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'12345', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: a ZIP no zone covers is refused (-40)', N'-40', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'place: the refusals placed no order and reserved nothing', N'0|0', (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StoreOrder WHERE ParishId = @p), N'|', (SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itA))));
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'dlv-1', @FulfilmentType = 2, @RecipientName = N'Mary Member', @Phone = N'555-0101', @AddressLine1 = N'1 Test Street', @AddressLine2 = N'Apt 4', @City = N'Springfield', @State = N'CA', @Zip = N'94105', @Instructions = N'Leave at the door', @PaymentMode = 2;
SELECT @o1 = OrderId, @num1 = OrderNumber, @res = Result FROM #pl;
EXEC #PayOrder @p, @uM1, @o1, N't1';
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'place: a delivery order is placed', N'1', CAST(@res AS nvarchar(10)));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: the total holds items 20.00, tax 2.00 and the fee 8.50', N'30.50', CAST(Total AS nvarchar(20)) FROM #pl; DELETE FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order: fulfilment 2, fee 8.50, zone Regional, status New, tax not on the fee', CONCAT(N'2|8.50|', @z2, N'|1|20.00|2.00'), CONCAT(FulfilmentType, N'|', DeliveryFee, N'|', ZoneId, N'|', Status, N'|', Subtotal, N'|', TaxAmount) FROM Parish.StoreOrder WHERE Id = @o1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery: the address is copied at placing', N'Mary Member|555-0101|1 Test Street|Apt 4|Springfield|CA|94105|Leave at the door', CONCAT_WS(N'|', RecipientName, Phone, AddressLine1, AddressLine2, City, State, Zip, Instructions) FROM Parish.StoreDelivery WHERE OrderId = @o1;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'place: 2 units reserved, the cart is empty, two history rows of each kind (placed, paid online)', N'2|0|2|2',
    (SELECT CONCAT((SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itA), N'|', (SELECT COUNT(1) FROM Parish.StoreCartLine WHERE MemberId = @m1), N'|', (SELECT COUNT(1) FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o1), N'|', (SELECT COUNT(1) FROM Parish.StoreDeliveryHistory WHERE OrderId = @o1))));
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'dlv-1', @FulfilmentType = 2, @RecipientName = N'Mary Member', @Phone = N'555-0101', @AddressLine1 = N'1 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94105', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: the same key again is a replay of the same order', CONCAT(N'1|1|', @o1), CONCAT(Result, N'|', Replayed, N'|', OrderId) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'dlv-1', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: the same key as a pickup order is refused (-29)', N'-29', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
-- the address is a copy: a later change of the member does not change the order
UPDATE Parish.Member SET Mobile = N'5559999' WHERE Id = @m1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery: a later change of the member record does not change the order phone', N'555-0101', Phone FROM Parish.StoreDelivery WHERE OrderId = @o1;
-- constraints
BEGIN TRY
    UPDATE Parish.StoreOrder SET Total = Total + 1.00 WHERE Id = @o1;
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'constraint: the order total must equal subtotal + tax + fee', N'blocked', N'allowed');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'constraint: the order total must equal subtotal + tax + fee', N'blocked', CASE WHEN ERROR_NUMBER() = 547 THEN N'blocked' ELSE ERROR_MESSAGE() END);
END CATCH;

-- the member's views: only their own address
SELECT N'MUST: shop 7 for the owner (member 1): header FulfilmentType 2, DeliveryFee 8.50, ZoneName Regional, StatusName New; fourth set: the address Mary Member, 1 Test Street, Springfield, 94105, no carrier yet' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 7, @ParishId = @p, @UserId = @uM1, @OrderId = @o1;
SELECT N'MUST: shop 7 for another member (member 2): every set is empty (no header, no lines, no history, no address)' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 7, @ParishId = @p, @UserId = @uM2, @OrderId = @o1;
SELECT N'MUST: shop 6 (my orders) of member 1: the delivery order answers StatusName New, FulfilmentType 2 and DeliveryFee 8.50 at the end of the row; TotalCount 1' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 6, @ParishId = @p, @UserId = @uM1, @PageNumber = 1, @PageSize = 10;

-- ===== a pickup order is not affected =====
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 2; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'pickup-1', @PaymentMode = 2;
SELECT @o2 = OrderId FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'pickup: a pickup order is placed with no fee, no zone, no delivery row and the old total 22.00', N'1|22.00|1|0.00|NULL|0', CONCAT(p.Result, N'|', p.Total, N'|', o.FulfilmentType, N'|', o.DeliveryFee, N'|', ISNULL(CAST(o.ZoneId AS nvarchar(10)), N'NULL'), N'|', (SELECT COUNT(1) FROM Parish.StoreDelivery WHERE OrderId = o.Id))
    FROM #pl AS p INNER JOIN Parish.StoreOrder AS o ON o.Id = p.OrderId; DELETE FROM #pl;
BEGIN TRY
    UPDATE Parish.StoreOrder SET DeliveryFee = 1.00, Total = Total + 1.00 WHERE Id = @o2;
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'constraint: a pickup order cannot carry a delivery fee', N'blocked', N'allowed');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'constraint: a pickup order cannot carry a delivery fee', N'blocked', CASE WHEN ERROR_NUMBER() = 547 THEN N'blocked' ELSE ERROR_MESSAGE() END);
END CATCH;

-- the pickup steps refuse a delivery order, the delivery steps refuse a pickup order
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o1, @ToStatus = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order 4: a pickup step on a delivery order is refused (-41)', N'-41', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'dlv-cp', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order 5: Complete Order on a delivery order is refused (-41)', N'-41', CAST(Result AS nvarchar(10)) FROM #cp; DELETE FROM #cp;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 7: Pack on a pickup order is refused (-42)', N'-42', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @o2, @Carrier = N'Courier';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 8: Ship on a pickup order is refused (-42)', N'-42', CAST(Result AS nvarchar(10)) FROM #sh; DELETE FROM #sh;
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o2, @IdempotencyKey = N'pk-dv', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: Delivered on a pickup order is refused (-42)', N'-42', CAST(Result AS nvarchar(10)) FROM #dv; DELETE FROM #dv;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderId = @o2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 9: Out For Delivery on a pickup order is refused (-42)', N'-42', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @OrderId = @o2, @Reason = N'No one home';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 11: Delivery Failed on a pickup order is refused (-42)', N'-42', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #rt EXEC Parish.usp_StoreDelivery_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @OrderId = @o2, @Damaged = @nodam;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 12: Return To Parish on a pickup order is refused (-42)', N'-42', CAST(Result AS nvarchar(10)) FROM #rt; DELETE FROM #rt;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o2, @ToStatus = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order 4: a pickup step on an order that still awaits its payment is refused (-48)', N'-48', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;

-- another parish
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p2, @UserId = @u2, @OrderId = @o1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 7: another parish cannot pack the order (0)', N'0', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #z4 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 4, @ParishId = @p2, @UserId = @u2, @ZoneId = @z1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 4: another parish cannot delete the zone (0)', N'0', CAST(Result AS nvarchar(10)) FROM #z4; DELETE FROM #z4;
SELECT N'MUST: delivery 6 for another parish: no header, no lines, no history' AS Note;
EXEC Parish.usp_StoreDelivery_Manage @ActionId = 6, @ParishId = @p2, @OrderId = @o1;

-- ===== the steps of order 1: pack, ship, out for delivery, delivered =====
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderId = @o1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 9: Out For Delivery before Shipped is refused (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Carrier = N'Local Courier';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 8: Ship before Packed is refused (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #sh; DELETE FROM #sh;
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'dv-early', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: Delivered before Shipped is refused (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #dv; DELETE FROM #dv;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Note = N'Packed in a box';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 7: a New delivery order is packed (status 3)', CONCAT(N'1|3|', @num1), CONCAT(Result, N'|', Status, N'|', OrderNumber) FROM #st; DELETE FROM #st;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 7: Pack twice is refused (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Carrier = N'   ';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 8: Ship without a carrier is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #sh; DELETE FROM #sh;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'ship: before shipping the stock is 50 and 4 are reserved (2 for this order, 2 for the pickup order)', N'50|4', (SELECT CONCAT(Quantity, N'|', ReservedQuantity) FROM Parish.StoreItem WHERE Id = @itA));
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Carrier = N'Local Courier', @TrackingNumber = N'TRK-0001';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 8: a Packed order is shipped (status 7)', CONCAT(N'1|7|', @num1), CONCAT(Result, N'|', Status, N'|', OrderNumber) FROM #sh; DELETE FROM #sh;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'ship: the stock is 48, only the pickup order still reserves 2, the reservation is Fulfilled', N'48|2|3',
    (SELECT CONCAT(i.Quantity, N'|', i.ReservedQuantity, N'|', (SELECT MIN(Status) FROM Parish.StoreReservation WHERE OrderId = @o1)) FROM Parish.StoreItem AS i WHERE i.Id = @itA));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'ship: one Delivery Dispatch movement (type 8, -2, the order number as reference)', CONCAT(N'1|8|-2|50|48|', @num1), CONCAT(COUNT(1), N'|', MAX(MovementType), N'|', MAX(QuantityChange), N'|', MAX(QuantityBefore), N'|', MAX(QuantityAfter), N'|', MAX(Reference))
    FROM Parish.StoreStockMovement WHERE ParishId = @p AND Reference = @num1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'ship: carrier and tracking number are saved, ShippedAt is set', N'Local Courier|TRK-0001|1', CONCAT(Carrier, N'|', TrackingNumber, N'|', CASE WHEN ShippedAt IS NOT NULL THEN 1 ELSE 0 END) FROM Parish.StoreDelivery WHERE OrderId = @o1;
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Carrier = N'Local Courier';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 8: Ship twice is refused (-36) and the stock is not deducted twice', N'-36|48', CONCAT(Result, N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA)) FROM #sh; DELETE FROM #sh;
-- a shipped order cannot be cancelled, extended or expired
INSERT INTO #cx EXEC Parish.usp_StoreOrder_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Reason = N'Changed my mind';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order 6: cancel after Shipped is refused (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #cx; DELETE FROM #cx;
INSERT INTO #ex EXEC Parish.usp_StoreOrder_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Hours = 5;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order 7: extending the hold after Shipped is refused (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #ex; DELETE FROM #ex;
INSERT INTO #mc EXEC Parish.usp_StoreShop_Manage @ActionId = 8, @ParishId = @p, @UserId = @uM1, @OrderId = @o1, @Reason = N'Changed my mind';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 8: the member cannot cancel a shipped order (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #mc; DELETE FROM #mc;
-- the expiry job ignores the shipped order and still expires an open pickup order
UPDATE Parish.StoreOrder SET ExpiresAt = DATEADD(HOUR, -5, SYSUTCDATETIME()) WHERE Id IN (@o1, @o2);
SELECT N'MUST: expiry job (usp_StoreOrder_Manage 10) for this parish: Expired 1 (the pickup order only), the list holds that one order' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = @p, @Batch = 50;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'expiry: the shipped order is still Shipped, its reservation Fulfilled', N'7|3',
    (SELECT CONCAT(Status, N'|', (SELECT MIN(Status) FROM Parish.StoreReservation WHERE OrderId = @o1)) FROM Parish.StoreOrder WHERE Id = @o1));
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'expiry: the open pickup order is expired (Cancelled, source 3) and its reservation released', N'6|3|0',
    (SELECT CONCAT(Status, N'|', CancelSource, N'|', (SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itA)) FROM Parish.StoreOrder WHERE Id = @o2));

-- out for delivery, delivered
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Note = N'On the van';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 9: a shipped order goes out for delivery (status 8)', N'1|8', CONCAT(Result, N'|', Status) FROM #st; DELETE FROM #st;
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p2, @UserId = @u2, @OrderId = @o1, @IdempotencyKey = N'dv-other', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: another parish cannot deliver the order (0)', N'0', CAST(Result AS nvarchar(10)) FROM #dv; DELETE FROM #dv;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 10.00);
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'dv-short', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: a payment form for an order that was paid online is refused (-29)', N'-29', CAST(Result AS nvarchar(10)) FROM #dv; DELETE FROM #dv;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'delivery 10: the refusals changed nothing: still Out For Delivery, no sale, no receipt number used', N'8|0',
    (SELECT CONCAT(Status, N'|', (SELECT COUNT(1) FROM Parish.StoreSale WHERE OrderId = @o1)) FROM Parish.StoreOrder WHERE Id = @o1));
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'dv-1', @Payments = @none, @Note = N'Delivered To The Door';
SELECT @sale1 = SaleId, @res = Result FROM #dv;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: delivered and paid: status 9, total 30.50, change 0.00, not a replay', N'1|9|30.50|0.00|0', CONCAT(Result, N'|', Status, N'|', Total, N'|', ChangeDue, N'|', Replayed) FROM #dv; DELETE FROM #dv;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivered: one sale for the order, linked both ways, the sale subtotal holds items and fee, the tax is the order tax', N'1|9|28.50|2.00|30.50|30.50|0.00',
    CONCAT((SELECT COUNT(1) FROM Parish.StoreSale WHERE OrderId = @o1), N'|', o.Status, N'|', s.Subtotal, N'|', s.TaxAmount, N'|', s.Total, N'|', s.AmountPaid, N'|', s.ChangeDue)
    FROM Parish.StoreOrder AS o INNER JOIN Parish.StoreSale AS s ON s.Id = o.SaleId WHERE o.Id = @o1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivered: the sale has the item line and a fee line without an item (Delivery Fee, 1 x 8.50, nothing left to return)', N'2|Delivery Fee|8.50|8.50|1|0.00|1',
    CONCAT((SELECT COUNT(1) FROM Parish.StoreSaleLine WHERE SaleId = @sale1), N'|', l.ItemName, N'|', l.UnitPrice, N'|', l.LineTotal, N'|', l.ReturnedQuantity, N'|', l.RefundedAmount, N'|', CASE WHEN l.ItemId IS NULL THEN 1 ELSE 0 END)
    FROM Parish.StoreSaleLine AS l WHERE l.SaleId = @sale1 AND l.ItemId IS NULL;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'delivered: Delivered posts no stock (the quantity stays 48) and DeliveredAt is set', N'48|1',
    (SELECT CONCAT(i.Quantity, N'|', CASE WHEN d.DeliveredAt IS NOT NULL THEN 1 ELSE 0 END) FROM Parish.StoreItem AS i, Parish.StoreDelivery AS d WHERE i.Id = @itA AND d.OrderId = @o1));
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'delivered: the history holds every step in both tables (placed, paid, packed, shipped, out, delivered = 6)', N'6|6',
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o1), N'|', (SELECT COUNT(1) FROM Parish.StoreDeliveryHistory WHERE OrderId = @o1))));
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'dv-1', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: the same key and payments again is a replay of the same sale (one sale only)', CONCAT(N'1|1|', @sale1, N'|1'), CONCAT(Result, N'|', Replayed, N'|', SaleId, N'|', (SELECT COUNT(1) FROM Parish.StoreSale WHERE OrderId = @o1)) FROM #dv; DELETE FROM #dv;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 40.00);
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'dv-1', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: the same key with other payments is refused (-29)', N'-29', CAST(Result AS nvarchar(10)) FROM #dv; DELETE FROM #dv;
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'dv-again', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: Delivered again with a new key is refused (-36), no second sale', N'-36|1', CONCAT(Result, N'|', (SELECT COUNT(1) FROM Parish.StoreSale WHERE OrderId = @o1)) FROM #dv; DELETE FROM #dv;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Reason = N'Late';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 11: a delivered order cannot fail (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
SELECT N'MUST: shop 10 (my receipt of the delivered order): Subtotal 28.50, TaxAmount 2.00, Total 30.50; two lines: the item and Delivery Fee (ItemId NULL, ReturnableQuantity 0); Notes, CreatedBy and Reference NULL' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 10, @ParishId = @p, @UserId = @uM1, @SaleId = @sale1;

-- the fee line cannot be returned; the item line can, and the sale becomes Fully Returned
SELECT @fl1 = Id FROM Parish.StoreSaleLine WHERE SaleId = @sale1 AND ItemId IS NULL;
DELETE FROM @rl; INSERT INTO @rl (SaleLineId, Quantity, Restock) VALUES (@fl1, 1, 0);
INSERT INTO #rn EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = N'Test', @RefundMethod = 2, @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return: the delivery fee line cannot be returned (0, the line is not found)', CONCAT(N'0|', @fl1), CONCAT(Result, N'|', FailedLineId) FROM #rn; DELETE FROM #rn;
DELETE FROM @rl; INSERT INTO @rl (SaleLineId, Quantity, Restock) SELECT Id, Quantity, 1 FROM Parish.StoreSaleLine WHERE SaleId = @sale1 AND ItemId IS NOT NULL;
INSERT INTO #rn EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = N'Test', @RefundMethod = 2, @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return: the item line is returned (refund 22.00 = 20.00 + its 2.00 tax), the sale is Fully Returned (3), the stock is back at 50', N'1|22.00|3|50',
    CONCAT(Result, N'|', RefundAmount, N'|', (SELECT Status FROM Parish.StoreSale WHERE Id = @sale1), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA)) FROM #rn; DELETE FROM #rn;

-- ===== a failed delivery that is returned with a damaged item (order 3: 3 x A and 2 x B, zone Local, fee 5.00) =====
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 3; DELETE FROM #sv;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itB, @Quantity = 2; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'dlv-3', @FulfilmentType = 2, @RecipientName = N'Mary Member', @Phone = N'555-0101', @AddressLine1 = N'1 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94005', @PaymentMode = 2;
SELECT @o3 = OrderId, @res = Result FROM #pl;
EXEC #PayOrder @p, @uM1, @o3, N't1';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order 3: placed in zone Local: items 70.00 + tax 7.00 + fee 5.00', N'1|82.00', CONCAT(Result, N'|', Total) FROM #pl; DELETE FROM #pl;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o3; DELETE FROM #st;
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @o3, @Carrier = N'Parish Van'; DELETE FROM #sh;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'order 3: shipped without a tracking number: stock A 47, B 3', N'47|3|NULL',
    (SELECT CONCAT((SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itB), N'|', ISNULL((SELECT TrackingNumber FROM Parish.StoreDelivery WHERE OrderId = @o3), N'NULL'))));
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @OrderId = @o3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 11: a reason is required (-13)', N'-13', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @OrderId = @o3, @Reason = N'Nobody at home';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 11: a shipped order fails (status 10), the reason is saved, the stock stays out', N'1|10|Nobody at home|47', CONCAT(s.Result, N'|', s.Status, N'|', (SELECT FailureReason FROM Parish.StoreDelivery WHERE OrderId = @o3), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA)) FROM #st AS s; DELETE FROM #st;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderId = @o3, @Note = N'Second attempt';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 9: a failed delivery goes out again (status 8)', N'1|8', CONCAT(Result, N'|', Status) FROM #st; DELETE FROM #st;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @OrderId = @o3, @Reason = N'Address not found'; DELETE FROM #st;
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o3, @IdempotencyKey = N'dv-3', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: a failed delivery cannot be delivered without going out again (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #dv; DELETE FROM #dv;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 7: Pack after Delivery Failed is refused (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #cx EXEC Parish.usp_StoreOrder_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @OrderId = @o3, @Reason = N'Cancel';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order 6: cancel after Delivery Failed is refused (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #cx; DELETE FROM #cx;
INSERT INTO #rt EXEC Parish.usp_StoreDelivery_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Damaged = @nodam;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 12: only a Delivery Failed order can be returned (a delivered order: -36)', N'-36', CAST(Result AS nvarchar(10)) FROM #rt; DELETE FROM #rt;
DELETE FROM @dam; INSERT INTO @dam (ItemId) VALUES (@itB);
INSERT INTO #rt EXEC Parish.usp_StoreDelivery_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @OrderId = @o3, @Damaged = @dam;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 12: a damaged item needs a note (-13)', N'-13', CAST(Result AS nvarchar(10)) FROM #rt; DELETE FROM #rt;
DELETE FROM @dam; INSERT INTO @dam (ItemId) VALUES (999999999);
INSERT INTO #rt EXEC Parish.usp_StoreDelivery_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @OrderId = @o3, @Damaged = @dam, @Note = N'x';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 12: a damaged item that is not in the order is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #rt; DELETE FROM #rt;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'delivery 12: the refusals put nothing back (A 47, B 3, still Delivery Failed)', N'47|3|10',
    (SELECT CONCAT((SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itB), N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o3))));
DELETE FROM @dam; INSERT INTO @dam (ItemId) VALUES (@itB);
INSERT INTO #rt EXEC Parish.usp_StoreDelivery_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @OrderId = @o3, @Damaged = @dam, @Note = N'Two cards were torn';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 12: returned with item B damaged: status 11, 3 units put back, 2 damaged', N'1|11|3|2', CONCAT(Result, N'|', Status, N'|', RestockedUnits, N'|', DamagedUnits) FROM #rt; DELETE FROM #rt;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'delivery 12: A is back at 50, the damaged B stays at 3; one Delivery Return movement (type 9, +3) for A only', N'50|3|1|9|3',
    (SELECT CONCAT((SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itB), N'|',
                   (SELECT COUNT(1) FROM Parish.StoreStockMovement WHERE ParishId = @p AND MovementType = 9 AND Reference = (SELECT OrderNumber FROM Parish.StoreOrder WHERE Id = @o3)), N'|',
                   (SELECT MAX(MovementType) FROM Parish.StoreStockMovement WHERE ParishId = @p AND MovementType = 9 AND Reference = (SELECT OrderNumber FROM Parish.StoreOrder WHERE Id = @o3)), N'|',
                   (SELECT MAX(QuantityChange) FROM Parish.StoreStockMovement WHERE ParishId = @p AND MovementType = 9 AND Reference = (SELECT OrderNumber FROM Parish.StoreOrder WHERE Id = @o3)))));
INSERT INTO #rt EXEC Parish.usp_StoreDelivery_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @OrderId = @o3, @Damaged = @nodam;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 12: a second return is refused (-36) and puts nothing back', N'-36|50', CONCAT(Result, N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA)) FROM #rt; DELETE FROM #rt;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'order 3: no sale was created by a failed or returned delivery; the history holds 8 rows in both tables', N'0|8|8',
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StoreSale WHERE OrderId = @o3), N'|', (SELECT COUNT(1) FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o3), N'|', (SELECT COUNT(1) FROM Parish.StoreDeliveryHistory WHERE OrderId = @o3))));

-- ===== a return without damage (order 4: 1 x A, zone Regional) =====
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'dlv-4', @FulfilmentType = 2, @RecipientName = N'Mary Member', @Phone = N'555-0101', @AddressLine1 = N'1 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94105', @PaymentMode = 2;
SELECT @o4 = OrderId FROM #pl; DELETE FROM #pl;
EXEC #PayOrder @p, @uM1, @o4, N't1';
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o4; DELETE FROM #st;
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @o4, @Carrier = N'Parish Van', @TrackingNumber = N'TRK-4'; DELETE FROM #sh;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @OrderId = @o4, @Reason = N'Refused by the recipient'; DELETE FROM #st;
INSERT INTO #rt EXEC Parish.usp_StoreDelivery_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @OrderId = @o4, @Damaged = @nodam;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 12: returned without damage: 1 unit put back, stock A 50, a dispatch (type 8) and a return (type 9) movement', N'1|11|1|0|50|1|1',
    CONCAT(Result, N'|', Status, N'|', RestockedUnits, N'|', DamagedUnits, N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA), N'|',
           (SELECT COUNT(1) FROM Parish.StoreStockMovement WHERE ParishId = @p AND MovementType = 8 AND Reference = (SELECT OrderNumber FROM Parish.StoreOrder WHERE Id = @o4)), N'|',
           (SELECT COUNT(1) FROM Parish.StoreStockMovement WHERE ParishId = @p AND MovementType = 9 AND Reference = (SELECT OrderNumber FROM Parish.StoreOrder WHERE Id = @o4))) FROM #rt; DELETE FROM #rt;

-- ===== not enough physical stock at Ship (order 5: 2 x B) =====
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itB, @Quantity = 2; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'dlv-5', @FulfilmentType = 2, @RecipientName = N'Paul Parishioner', @Phone = N'555-0102', @AddressLine1 = N'2 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94005', @PaymentMode = 2;
SELECT @o5 = OrderId FROM #pl; DELETE FROM #pl;
EXEC #PayOrder @p, @uM2, @o5, N't1';
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o5; DELETE FROM #st;
UPDATE Parish.StoreItem SET Quantity = 1 WHERE Id = @itB;
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @o5, @Carrier = N'Parish Van';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 8: not enough physical stock is refused (-34) and names the item', CONCAT(N'-34|', @itB, N'|3|1'), CONCAT(Result, N'|', FailedItemId, N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o5), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itB)) FROM #sh; DELETE FROM #sh;
UPDATE Parish.StoreItem SET Quantity = 3 WHERE Id = @itB;
-- cancel before Shipped is allowed for a Packed delivery order and frees the reservation
INSERT INTO #cx EXEC Parish.usp_StoreOrder_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @OrderId = @o5, @Reason = N'Customer asked';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order 6: a Packed delivery order can be cancelled before Shipped; the reservation is released', N'1|0', CONCAT(Result, N'|', (SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itB)) FROM #cx; DELETE FROM #cx;
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @o5, @Carrier = N'Parish Van';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 8: a cancelled order cannot be shipped (-38)', N'-38', CAST(Result AS nvarchar(10)) FROM #sh; DELETE FROM #sh;

-- ===== an order whose hold has expired cannot be packed =====
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'dlv-6', @FulfilmentType = 2, @RecipientName = N'Paul Parishioner', @Phone = N'555-0102', @AddressLine1 = N'2 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94005', @PaymentMode = 2;
SELECT @o6 = OrderId FROM #pl; DELETE FROM #pl;
EXEC #PayOrder @p, @uM2, @o6, N't1';
UPDATE Parish.StoreOrder SET ExpiresAt = DATEADD(HOUR, -1, SYSUTCDATETIME()) WHERE Id = @o6;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o6;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 7: an order whose hold has expired cannot be packed (-38)', N'-38', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = @p, @Batch = 50;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'expiry: the expired New delivery order is cancelled by the job (an order before Shipped expires)', N'6|3', (SELECT CONCAT(Status, N'|', CancelSource) FROM Parish.StoreOrder WHERE Id = @o6));

-- ===== paid online, delivered from Shipped (order 7: 1 x A, zone Local, fee 5.00, total 16.00) =====
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'dlv-7', @FulfilmentType = 2, @RecipientName = N'Paul Parishioner', @Phone = N'555-0102', @AddressLine1 = N'2 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94005', @PaymentMode = 2;
SELECT @o7 = OrderId FROM #pl;
EXEC #PayOrder @p, @uM2, @o7, N't1';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order 7: total 16.00 (10.00 + 1.00 tax + 5.00 fee)', N'16.00', CAST(Total AS nvarchar(20)) FROM #pl; DELETE FROM #pl;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o7; DELETE FROM #st;
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @o7, @Carrier = N'Parish Van'; DELETE FROM #sh;
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o7, @IdempotencyKey = N'dv-7', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delivery 10: an order paid online is delivered from Shipped (no Out For Delivery step needed), no payment form, change 0.00', N'1|9|16.00|0.00', CONCAT(Result, N'|', Status, N'|', Total, N'|', ChangeDue) FROM #dv; DELETE FROM #dv;

-- ===== free above: the fee line is left out (order 8: 11 x A in zone Local, total 121.00) =====
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 11; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'dlv-8', @FulfilmentType = 2, @RecipientName = N'Paul Parishioner', @Phone = N'555-0102', @AddressLine1 = N'2 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94005', @PaymentMode = 2;
SELECT @o8 = OrderId FROM #pl;
EXEC #PayOrder @p, @uM2, @o8, N't1';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order 8: free above 100.00: no fee, total 121.00', N'1|121.00|0.00', CONCAT(p.Result, N'|', p.Total, N'|', o.DeliveryFee) FROM #pl AS p INNER JOIN Parish.StoreOrder AS o ON o.Id = p.OrderId; DELETE FROM #pl;
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o8; DELETE FROM #st;
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @o8, @Carrier = N'Parish Van'; DELETE FROM #sh;
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @o8, @IdempotencyKey = N'dv-8', @Payments = @none;
SELECT @sale1 = SaleId FROM #dv; DELETE FROM #dv;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'delivered: a free delivery has no fee line (one line, subtotal 110.00, total 121.00)', N'1|110.00|121.00',
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StoreSaleLine WHERE SaleId = @sale1), N'|', Subtotal, N'|', Total) FROM Parish.StoreSale WHERE Id = @sale1));

-- ===== deleting a zone =====
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'dlv-9', @FulfilmentType = 2, @RecipientName = N'Paul Parishioner', @Phone = N'555-0102', @AddressLine1 = N'2 Test Street', @City = N'Springfield', @State = N'CA', @Zip = N'94005', @PaymentMode = 2;
SELECT @c = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #z4 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @ZoneId = @z1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 4: a zone used by an open delivery order, one still awaiting its payment (status 12) included, cannot be deleted (-44)', N'-44', CAST(Result AS nvarchar(10)) FROM #z4; DELETE FROM #z4;
INSERT INTO #cx EXEC Parish.usp_StoreOrder_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @OrderId = @c, @Reason = N'Test cleanup'; DELETE FROM #cx;
INSERT INTO #z4 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @ZoneId = @z1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 4: once no open order uses it (the others are delivered, returned or cancelled) the zone is deleted', CONCAT(N'1|', @z1), CONCAT(Result, N'|', ZoneId) FROM #z4; DELETE FROM #z4;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'zone 4: the zone is marked deleted, orders keep their ZoneId', N'1|3', (SELECT CONCAT(IsDeleted, N'|', (SELECT COUNT(1) FROM Parish.StoreOrder WHERE ZoneId = @z1 AND Status IN (9, 11))) FROM Parish.StoreDeliveryZone WHERE Id = @z1));
INSERT INTO #z4 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @ZoneId = @z1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 4: a deleted zone is not found (0)', N'0', CAST(Result AS nvarchar(10)) FROM #z4; DELETE FROM #z4;
INSERT INTO #fee EXEC Parish.usp_StoreShop_Manage @ActionId = 12, @ParishId = @p, @UserId = @uM1, @Zip = N'94005';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'fee 12: a deleted zone no longer matches (-40)', N'-40', CAST(Result AS nvarchar(10)) FROM #fee; DELETE FROM #fee;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Local', @ZipPrefixes = N'940, 941', @Fee = 4.00;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'zone 3: the name and the prefixes of a deleted zone can be used again', N'1', CAST(Result AS nvarchar(10)) FROM #z3; DELETE FROM #z3;

-- ===== the ledger types 8 and 9 in Parish.usp_StoreStock_Post =====
DECLARE @pr int, @pmv bigint, @pb int, @pa int, @prp bit;
EXEC Parish.usp_StoreStock_Post @ParishId = @p, @ItemId = @itA, @MovementType = 8, @Quantity = 1, @Reference = N'ZZ-LEDGER', @UserId = @u, @Result = @pr OUTPUT, @MovementId = @pmv OUTPUT, @QuantityBefore = @pb OUTPUT, @QuantityAfter = @pa OUTPUT, @Replayed = @prp OUTPUT;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'ledger: type 8 Delivery Dispatch lowers the stock by 1', N'1|38|37', CONCAT(@pr, N'|', @pb, N'|', @pa));
SET @mv = @pmv;
EXEC Parish.usp_StoreStock_Post @ParishId = @p, @ItemId = @itA, @MovementType = 9, @Quantity = 1, @Reference = N'ZZ-LEDGER', @UserId = @u, @Result = @pr OUTPUT, @MovementId = @pmv OUTPUT, @QuantityBefore = @pb OUTPUT, @QuantityAfter = @pa OUTPUT, @Replayed = @prp OUTPUT;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'ledger: type 9 Delivery Return raises the stock by 1', N'1|37|38', CONCAT(@pr, N'|', @pb, N'|', @pa));
EXEC Parish.usp_StoreStock_Post @ParishId = @p, @ItemId = @itA, @MovementType = 5, @LinkedMovementId = @mv, @Reason = N'Test', @UserId = @u, @Result = @pr OUTPUT, @MovementId = @pmv OUTPUT, @QuantityBefore = @pb OUTPUT, @QuantityAfter = @pa OUTPUT, @Replayed = @prp OUTPUT;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'ledger: a reversal of a Delivery Dispatch is refused (-16)', N'-16', CAST(@pr AS nvarchar(10)));
EXEC Parish.usp_StoreStock_Post @ParishId = @p, @ItemId = @itA, @MovementType = 8, @Quantity = 60, @UserId = @u, @Result = @pr OUTPUT, @MovementId = @pmv OUTPUT, @QuantityBefore = @pb OUTPUT, @QuantityAfter = @pa OUTPUT, @Replayed = @prp OUTPUT;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'ledger: a Delivery Dispatch above the stock is refused (-14)', N'-14', CAST(@pr AS nvarchar(10)));
SELECT N'MUST: movement report (usp_StoreInventory_Manage 8) of the Wooden Rosary: Closing = Opening + Receipts - Issues + Adjustments + Reversals, the delivery returns count as receipts and the dispatches as issues; Closing 38' AS Note;
EXEC Parish.usp_StoreInventory_Manage @ActionId = 8, @ParishId = @p, @ItemId = @itA, @PageNumber = 1, @PageSize = 10;

-- ===== the queue and the order lists (printed) =====
SELECT N'MUST: delivery queue (action 5), no filter: 8 rows (orders 1, 3, 4, 5, 6, 7, 8 and the cancelled last one; the pickup order O-000002 is not listed), newest first; TotalCount 8; the cards: Delivered 3, Returned 2, Cancelled 3, Open 0' AS Note;
EXEC Parish.usp_StoreDelivery_Manage @ActionId = 5, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
SELECT N'MUST: delivery queue, status 9 and recipient prefix Mary: exactly the first order (Mary Member, Springfield, 94105, Local Courier, TRK-0001); TotalCount 1' AS Note;
EXEC Parish.usp_StoreDelivery_Manage @ActionId = 5, @ParishId = @p, @OrderStatus = 9, @Search = N'Mary', @PageNumber = 1, @PageSize = 20;
SELECT N'MUST: delivery queue searched by order number prefix O- and sorted by number ascending: all delivery orders from O-000001 up; the pickup order is never listed' AS Note;
EXEC Parish.usp_StoreDelivery_Manage @ActionId = 5, @ParishId = @p, @Search = N'O-', @SortBy = N'number', @SortDescending = 0, @PageNumber = 1, @PageSize = 3;
SELECT N'MUST: delivery queue of the other parish: no row, TotalCount 0, cards all 0' AS Note;
EXEC Parish.usp_StoreDelivery_Manage @ActionId = 5, @ParishId = @p2, @PageNumber = 1, @PageSize = 20;
SELECT N'MUST: get delivery (action 6) of the first order: the address, Local Courier, TRK-0001, ReceiptNumber, status Delivered; 1 line; 5 history rows' AS Note;
EXEC Parish.usp_StoreDelivery_Manage @ActionId = 6, @ParishId = @p, @OrderId = @o1;
SELECT N'MUST: get delivery of a pickup order: nothing' AS Note;
EXEC Parish.usp_StoreDelivery_Manage @ActionId = 6, @ParishId = @p, @OrderId = @o2;
SELECT N'MUST: office orders list (usp_StoreOrder_Manage 1): the delivery orders answer FulfilmentType 2, DeliveryFee, City Springfield and Zip; the pickup order City and Zip NULL; status names Delivered, Returned To Parish ...' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
SELECT N'MUST: office order (usp_StoreOrder_Manage 2) of the first order: StatusName Delivered, FulfilmentType 2, DeliveryFee 8.50, City, Zip at the end of the header' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 2, @ParishId = @p, @OrderId = @o1;
SELECT N'MUST: cards (usp_StoreOrder_Manage 3): the five new columns at the end: ShippedCount 0, OutForDeliveryCount 0, DeliveredCount 3, DeliveryFailedCount 0, ReturnedCount 2 (the cards count both fulfilment types)' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 3, @ParishId = @p;

-- ===== review fixes (script 593): S1 replay needs the same address, S2 the zone is read again under its lock, S3 delivered replay, S4 the member never reads a staff text =====
DECLARE @s1z int, @s2z int, @s3z int, @rv1 bigint, @rv2 bigint, @rv3 bigint, @rvpk bigint, @rvsale bigint;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Review One', @ZipPrefixes = N'ZZ7', @Fee = 4.00; SELECT @s1z = ZoneId FROM #z3; DELETE FROM #z3;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Review Two', @ZipPrefixes = N'ZZ8', @Fee = 6.00; SELECT @s2z = ZoneId FROM #z3; DELETE FROM #z3;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Review Three', @ZipPrefixes = N'ZZ9', @Fee = 7.00; SELECT @s3z = ZoneId FROM #z3; DELETE FROM #z3;

-- S1: the first order, then the same key
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'rv-key', @FulfilmentType = 2, @RecipientName = N'Paul Parishioner', @Phone = N'555-0102', @AddressLine1 = N'1 Review Street', @City = N'Springfield', @State = N'CA', @Zip = N'zz701', @PaymentMode = 2;
SELECT @rv1 = OrderId FROM #pl;
EXEC #PayOrder @p, @uM2, @rv1, N't1';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S1 place: the first delivery order (zone fee 4.00 + item 10.00 + tax 1.00)', N'1|0|15.00', CONCAT(Result, N'|', Replayed, N'|', Total) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'rv-key', @FulfilmentType = 2, @RecipientName = N'Paul Parishioner', @Phone = N'555-0102', @AddressLine1 = N'1 Review Street', @City = N'Springfield', @State = N'CA', @Zip = N'ZZ701', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S1 place: the same key with the same address is a replay of the first order', CONCAT(N'1|1|', @rv1), CONCAT(Result, N'|', Replayed, N'|', OrderId) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'rv-key', @FulfilmentType = 2, @RecipientName = N'Paul Parishioner', @Phone = N'555-0102', @AddressLine1 = N'2 Other Street', @City = N'Springfield', @State = N'CA', @Zip = N'ZZ701', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S1 place: the same key with another address line 1 is refused (-29)', N'-29|0', CONCAT(Result, N'|', Replayed) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'rv-key', @FulfilmentType = 2, @RecipientName = N'Paul Parishioner', @Phone = N'555-0102', @AddressLine1 = N'1 Review Street', @City = N'Springfield', @State = N'CA', @Zip = N'ZZ801', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S1 place: the same key with another ZIP (another zone) is refused (-29)', N'-29|0', CONCAT(Result, N'|', Replayed) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'rv-key', @FulfilmentType = 2, @RecipientName = N'Someone Else', @Phone = N'555-0102', @AddressLine1 = N'1 Review Street', @City = N'Springfield', @State = N'CA', @Zip = N'ZZ701', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S1 place: the same key with another recipient is refused (-29)', N'-29|0', CONCAT(Result, N'|', Replayed) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'rv-key', @FulfilmentType = 1, @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S1 place: the same key as a pickup order is refused (-29)', N'-29|0', CONCAT(Result, N'|', Replayed) FROM #pl; DELETE FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'S1 place: no second order was created by the refused repeats', N'1', CAST((SELECT COUNT(1) FROM Parish.StoreOrder WHERE ParishId = @p AND IdempotencyKey = N'rv-key') AS nvarchar(10)));

-- S2: the zone is read again inside the transaction: the changed fee is charged, a deleted or inactive zone refuses (-40)
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ZoneId = @s2z, @Name = N'Review Two', @ZipPrefixes = N'ZZ8', @Fee = 9.00; DELETE FROM #z3;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'rv-fee', @FulfilmentType = 2, @RecipientName = N'Paul Parishioner', @Phone = N'555-0102', @AddressLine1 = N'1 Review Street', @City = N'Springfield', @State = N'CA', @Zip = N'ZZ801', @PaymentMode = 2;
SELECT @rv2 = OrderId FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S2 place: the saved (changed) zone fee 9.00 is charged', N'1|20.00', CONCAT(Result, N'|', Total) FROM #pl; DELETE FROM #pl;
INSERT INTO #z4 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @ZoneId = @s2z;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S2 zone 4: a zone with an open delivery order cannot be deleted (-44)', N'-44', CAST(Result AS nvarchar(10)) FROM #z4; DELETE FROM #z4;
INSERT INTO #z4 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @ZoneId = @s3z; DELETE FROM #z4;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'rv-del', @FulfilmentType = 2, @RecipientName = N'Paul Parishioner', @Phone = N'555-0102', @AddressLine1 = N'1 Review Street', @City = N'Springfield', @State = N'CA', @Zip = N'ZZ901', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S2 place: a deleted zone refuses the order (-40) and the cart is kept', N'-40|1', CONCAT(Result, N'|', (SELECT COUNT(1) FROM Parish.StoreCartLine WHERE MemberId = @m2)) FROM #pl; DELETE FROM #pl;
INSERT INTO #z3 EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ZoneId = @s1z, @Name = N'Review One', @ZipPrefixes = N'ZZ7', @Fee = 4.00, @IsActive = 0; DELETE FROM #z3;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'rv-off', @FulfilmentType = 2, @RecipientName = N'Paul Parishioner', @Phone = N'555-0102', @AddressLine1 = N'1 Review Street', @City = N'Springfield', @State = N'CA', @Zip = N'ZZ701', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S2 place: a deactivated zone refuses the order (-40)', N'-40', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #x EXEC Parish.usp_StoreShop_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2; DELETE FROM #x;

-- S3: delivered twice with the same key answers the replay, never -36 (the order is Delivered the second time)
INSERT INTO #st EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @rv1; DELETE FROM #st;
INSERT INTO #sh EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @rv1, @Carrier = N'Review Courier', @Note = N'SECRET-SHIP-NOTE'; DELETE FROM #sh;
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @rv1, @IdempotencyKey = N'rv-dv', @Payments = @none, @Note = N'SECRET-DELIVERED-NOTE';
SELECT @rvsale = SaleId FROM #dv;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S3 delivered: the first delivery', N'1|0|15.00', CONCAT(Result, N'|', Replayed, N'|', Total) FROM #dv; DELETE FROM #dv;
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @rv1, @IdempotencyKey = N'rv-dv', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S3 delivered: the same key again answers the replay of the first sale (not -36)', CONCAT(N'1|1|', @rvsale), CONCAT(Result, N'|', Replayed, N'|', SaleId) FROM #dv; DELETE FROM #dv;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 20.00);
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @rv1, @IdempotencyKey = N'rv-dv', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S3 delivered: the same key with other payments is refused (-29)', N'-29', CAST(Result AS nvarchar(10)) FROM #dv; DELETE FROM #dv;
INSERT INTO #dv EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @rv1, @IdempotencyKey = N'rv-dv-2', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'S3 delivered: another key on a delivered order is still -36', N'-36', CAST(Result AS nvarchar(10)) FROM #dv; DELETE FROM #dv;

-- S4: the member never reads a staff text (delivery order and pickup order); the staff text stays in the history tables
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'S4 data: the staff notes are kept in the office history', N'1|1',
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StoreDeliveryHistory WHERE OrderId = @rv1 AND Note = N'SECRET-SHIP-NOTE'), N'|', (SELECT COUNT(1) FROM Parish.StoreDeliveryHistory WHERE OrderId = @rv1 AND Note = N'SECRET-DELIVERED-NOTE'))));
SELECT N'MUST S4 delivery order: shop 7 of the Delivered order for member 2: third set (history) shows only fixed texts (Order Placed, Packed, Shipped, Delivered And Paid); no SECRET text anywhere' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 7, @ParishId = @p, @UserId = @uM2, @OrderId = @rv1;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'rv-pk', @FulfilmentType = 1, @PaymentMode = 2;
SELECT @rvpk = OrderId FROM #pl; DELETE FROM #pl;
EXEC #PayOrder @p, @uM2, @rvpk, N't1';
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @rvpk, @ToStatus = 2, @Note = N'SECRET-STAFF-NOTE'; DELETE FROM #st;
INSERT INTO #ex EXEC Parish.usp_StoreOrder_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @rvpk, @Note = N'SECRET-EXTEND-NOTE'; DELETE FROM #ex;
SELECT N'MUST S4 pickup order: shop 7 for member 2 (Confirmed, hold extended): history texts Order Placed, Confirmed, Hold Extended; no SECRET text' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 7, @ParishId = @p, @UserId = @uM2, @OrderId = @rvpk;
INSERT INTO #cx EXEC Parish.usp_StoreOrder_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @OrderId = @rvpk, @Reason = N'SECRET-OFFICE-REASON'; DELETE FROM #cx;
SELECT N'MUST S4 pickup order cancelled by the office: header CancelReason NULL (CancelSource 2), history last text Cancelled By The Office; no SECRET text' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 7, @ParishId = @p, @UserId = @uM2, @OrderId = @rvpk;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'S4 data: the office reason is kept on the order', N'SECRET-OFFICE-REASON', (SELECT CancelReason FROM Parish.StoreOrder WHERE Id = @rvpk));
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'rv-pk2', @FulfilmentType = 1, @PaymentMode = 2;
SELECT @rv3 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #mc EXEC Parish.usp_StoreShop_Manage @ActionId = 8, @ParishId = @p, @UserId = @uM2, @OrderId = @rv3, @Reason = N'MEMBER-OWN-REASON'; DELETE FROM #mc;
SELECT N'MUST S4 order cancelled by the member: header CancelReason MEMBER-OWN-REASON (the member own text, CancelSource 1); history Cancelled By The Member' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 7, @ParishId = @p, @UserId = @uM2, @OrderId = @rv3;

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @r ORDER BY Seq;
GO

ROLLBACK TRANSACTION;
SELECT COUNT(1) AS LeftoverTestDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Delivery Test%';
GO
