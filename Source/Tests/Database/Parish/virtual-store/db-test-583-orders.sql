-- Database test of scripts 583, 584 and 585 (Virtual Store phase C, member shopping without online payment: Parish.usp_StoreShop_Manage, Parish.usp_StoreOrder_Manage, Parish.usp_StoreOrder_Release,
-- the order tables, the reservation of stock, the Available quantity of the New Sale, the catalogue and the stock balance, the menu rows 123 and 124): every rule in ONE transaction that is rolled
-- back at the end, with fictional data (a temporary diocese, two parishes, three members' users, two members, items). Nothing is left behind. The single-row actions are checked with Pass / FAIL
-- rows; the actions that answer several result sets (shop 2 cart, 6 my orders, 7 my order, 9 my receipts, 10 my receipt, 11 my returns; office 1 list, 2 get one order, 10 expire; catalogue; stock
-- balance) print their result sets under a "MUST" note and their effects are checked with Pass rows from the tables. The immutability of the order history is the last check: an error raised by a
-- trigger may doom the transaction, so each case runs in its own transaction and the results are kept in a table variable.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-583-orders.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #x (Result int);
CREATE TABLE #opt (OrderingEnabled bit, HasMemberProfile bit, ReservationHours int, PickupInstructions nvarchar(500), MaxOpenOrders int, MaxLinesPerOrder int, TaxRate decimal(5, 2), Currency nvarchar(3), StoreName nvarchar(100), CartLineCount int, OpenOrders int, DeliveryEnabled bit, AllowCashOnDelivery bit, DeliveryNote nvarchar(500));
CREATE TABLE #sv (Result int, LineCount int);
CREATE TABLE #pl (Result int, OrderId bigint, OrderNumber nvarchar(30), Total decimal(18, 2), ExpiresAt datetime2(3), Replayed bit, FailedItemId int);
CREATE TABLE #cx (Result int, OrderId bigint, OrderNumber nvarchar(30));
CREATE TABLE #st (Result int, OrderId bigint, OrderNumber nvarchar(30), MemberId int, MemberUserId int, Status tinyint);
CREATE TABLE #cp (Result int, OrderId bigint, SaleId bigint, ReceiptNumber nvarchar(30), Total decimal(18, 2), ChangeDue decimal(18, 2), Replayed bit, FailedItemId int, MemberId int, MemberUserId int, OrderNumber nvarchar(30));
CREATE TABLE #ac3 (Result int, HasKey bit);
CREATE TABLE #oc (Result int, OrderId bigint, OrderNumber nvarchar(30), MemberId int, MemberUserId int);
CREATE TABLE #ex (Result int, ExpiresAt datetime2(3), OrderId bigint, OrderNumber nvarchar(30), MemberId int, MemberUserId int);
CREATE TABLE #os (OrderingEnabled bit, ReservationHours int, MaxOpenOrdersPerMember int, MaxLinesPerOrder int, PickupInstructions nvarchar(500), UpdatedAt datetime2(3), DeliveryEnabled bit, AllowCashOnDelivery bit, DeliveryNote nvarchar(500));
CREATE TABLE #cards (NewCount int, ConfirmedCount int, PackedCount int, ReadyCount int, CompletedCount int, CancelledCount int, OpenCount int, ExpiringSoonCount int, ShippedCount int, OutForDeliveryCount int, DeliveredCount int, DeliveryFailedCount int, ReturnedCount int);
CREATE TABLE #it (ItemId int, Name nvarchar(150), Code nvarchar(30), CategoryId int, CategoryName nvarchar(100), Price decimal(18, 2), Quantity int, UnitName nvarchar(20));
CREATE TABLE #s (Result int, SaleId bigint, ReceiptNumber nvarchar(30), Total decimal(18, 2), ChangeDue decimal(18, 2), Replayed bit, FailedItemId int);
CREATE TABLE #rt (Result int, ReturnId bigint, ReturnNumber nvarchar(30), RefundAmount decimal(18, 2), Replayed bit, FailedLineId bigint);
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
DECLARE @d int, @p int, @p2 int, @u int, @uM1 int, @uM2 int, @uN int, @fam int, @m1 int, @m2 int, @cat int, @cat2 int, @itA int, @itB int, @itC int, @itD int, @itE int, @itF int, @itO int;
DECLARE @o1 bigint, @o2 bigint, @o3 bigint, @o4 bigint, @o5 bigint, @o6 bigint, @o7 bigint, @sale1 bigint, @sale2 bigint, @lineB bigint, @res int;
DECLARE @now datetime2(3) = SYSUTCDATETIME();
DECLARE @none Parish.StoreSalePaymentType, @pay Parish.StoreSalePaymentType, @lines Parish.StoreSaleLineType, @rl Parish.StoreReturnLineType;

INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Orders Test Diocese', NULL); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZORP1', N'ZZ Orders Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZORP2', N'ZZ Orders Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550200', N'other@zz.test', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.orders.staff@test.local', 0x01, N'Sam', N'Staff', 1); SET @u = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.orders.m1@test.local', 0x01, N'Mary', N'Member', 10); SET @uM1 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.orders.m2@test.local', 0x01, N'Zed', N'Other', 10); SET @uM2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.orders.none@test.local', 0x01, N'Nina', N'Nobody', 10); SET @uN = SCOPE_IDENTITY();
INSERT INTO Parish.StoreSetting (ParishId, IsEnabled, StoreName, Currency) VALUES (@p, 1, N'ZZ Orders Store', N'USD');

INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p, N'ZOF1', N'ZZ Orders Family', N'1', N'zz.orders.f@test.local', N'1', N'T', N'1', 1);
SET @fam = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES (@p, @fam, @uM1, N'ZOM1', N'Mary', N'Member', '1980-01-01', 0, 1, 1, N'5550101', 1);
SET @m1 = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES (@p, @fam, @uM2, N'ZOM2', N'Zed', N'Other', '1981-01-01', 1, 1, 1, N'5550102', 1);
SET @m2 = SCOPE_IDENTITY();

INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Name = N'Rosaries'; SELECT @cat = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p2, @UserId = @u, @Name = N'Other Books'; SELECT @cat2 = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Wooden Rosary', @Code = N'WR-1', @Quantity = 20, @UnitId = 1, @Price = 10.00; SELECT @itA = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Holy Card', @Code = N'HC-1', @Quantity = 3, @UnitId = 1, @Price = 5.50; SELECT @itB = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Display Only Statue', @Quantity = 5, @UnitId = 1; SELECT @itC = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Draft Missal', @Quantity = 2, @UnitId = 1, @Price = 8.00; SELECT @itD = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Prayer Book', @Code = N'PB-1', @Quantity = 5, @UnitId = 1, @Price = 2.00; SELECT @itE = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Medal', @Code = N'MD-1', @Quantity = 50, @UnitId = 1, @Price = 1.00; SELECT @itF = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p2, @UserId = @u, @CategoryId = @cat2, @Name = N'Other Parish Item', @Quantity = 5, @UnitId = 1, @Price = 3.00; SELECT @itO = Result FROM #x; DELETE FROM #x;
-- published: the rosary, the card, the statue (no price), the prayer book, the medal (the draft missal stays a draft)
UPDATE Parish.StoreItem SET PublishStatus = 2 WHERE Id IN (@itA, @itB, @itC, @itE, @itF, @itO);

INSERT INTO #x EXEC Parish.usp_StoreSale_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @TaxRate = 10, @ReceiptPrefix = N'R', @ReceiptFooter = N'Thank You', @ReturnPeriodDays = 30, @StaffMaxDiscountPercent = 10; DELETE FROM #x;

-- Menu rows and rights, the stock columns
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'menu: 123 and 124 are tab rows of 117 with their route markers', N'Store Orders|2|/virtual-store/orders|117;Store Shopping|2|/virtual-store/shop|117',
    (SELECT STRING_AGG(CONCAT(Title, N'|', Kind, N'|', RoutePath, N'|', ParentId), N';') WITHIN GROUP (ORDER BY Id) FROM Parish.ModuleFeature WHERE Id IN (123, 124));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'rights: 123 for roles 1, 6, 7 Read/Write; 124 for roles 1, 6, 7, 10, 11, 12 Read/Write', N'123:1:1,123:6:1,123:7:1,124:1:1,124:6:1,124:7:1,124:10:1,124:11:1,124:12:1',
    (SELECT STRING_AGG(CONCAT(FeatureId, N':', RoleId, N':', AccessRight), N',') WITHIN GROUP (ORDER BY FeatureId, RoleId) FROM Parish.ModuleRight WHERE FeatureId IN (123, 124) AND ParishId IS NULL);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock: a new item has no reservation and AvailableQuantity = Quantity', N'20|0|20', (SELECT CONCAT(Quantity, N'|', ReservedQuantity, N'|', AvailableQuantity) FROM Parish.StoreItem WHERE Id = @itA);
BEGIN TRY
    UPDATE Parish.StoreItem SET ReservedQuantity = -1 WHERE Id = @itA;
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'stock: a negative ReservedQuantity is refused by CK_StoreItem_Reserved', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'stock: a negative ReservedQuantity is refused by CK_StoreItem_Reserved', N'refused', CASE WHEN ERROR_NUMBER() = 547 THEN N'refused' ELSE N'other error' END);
END CATCH;

-- The order settings (office 8 and 9) and the refusals while ordering is off
INSERT INTO #os EXEC Parish.usp_StoreOrder_Manage @ActionId = 8, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order settings 8: a parish without a row gets the defaults (off, 48 hours, 5 open orders, 30 lines)', N'0|48|5|30|', (SELECT CONCAT(OrderingEnabled, N'|', ReservationHours, N'|', MaxOpenOrdersPerMember, N'|', MaxLinesPerOrder, N'|', PickupInstructions) FROM #os); DELETE FROM #os;
INSERT INTO #opt EXEC Parish.usp_StoreShop_Manage @ActionId = 1, @ParishId = @p, @UserId = @uM1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 1: ordering is off by default (member found, tax 10, USD, store name, empty cart)', N'0|1|48|5|30|10.00|USD|ZZ Orders Store|0|0',
    (SELECT CONCAT(OrderingEnabled, N'|', HasMemberProfile, N'|', ReservationHours, N'|', MaxOpenOrders, N'|', MaxLinesPerOrder, N'|', TaxRate, N'|', Currency, N'|', StoreName, N'|', CartLineCount, N'|', OpenOrders) FROM #opt); DELETE FROM #opt;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: saving a cart line while ordering is off is refused (-31)', N'-31', CAST(Result AS nvarchar(10)) FROM #sv; DELETE FROM #sv;
INSERT INTO #x EXEC Parish.usp_StoreShop_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 4: clearing the cart while ordering is off is refused (-31)', N'-31', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'off-1';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: placing an order while ordering is off is refused (-31)', N'-31', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;

INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 0, @MaxOpenOrdersPerMember = 2, @MaxLinesPerOrder = 3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order settings 9: 0 reservation hours is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 721, @MaxOpenOrdersPerMember = 2, @MaxLinesPerOrder = 3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order settings 9: 721 reservation hours is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 48, @MaxOpenOrdersPerMember = 51, @MaxLinesPerOrder = 3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order settings 9: 51 open orders is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 48, @MaxOpenOrdersPerMember = 2, @MaxLinesPerOrder = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order settings 9: 0 lines per order is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = 2147483000, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 48, @MaxOpenOrdersPerMember = 2, @MaxLinesPerOrder = 3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order settings 9: an unknown parish is not found (0)', N'0', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 48, @MaxOpenOrdersPerMember = 2, @MaxLinesPerOrder = 3, @PickupInstructions = N'Collect At The Office';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order settings 9: on, 48 hours, 2 open orders, 3 lines, pickup text is saved (1)', N'1', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #os EXEC Parish.usp_StoreOrder_Manage @ActionId = 8, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'order settings 8: the saved values are read back', N'1|48|2|3|Collect At The Office', (SELECT CONCAT(OrderingEnabled, N'|', ReservationHours, N'|', MaxOpenOrdersPerMember, N'|', MaxLinesPerOrder, N'|', PickupInstructions) FROM #os); DELETE FROM #os;
-- the store is online only: a ready merchant account and online payment on (fictional key made up at run time); every order below is placed with payment mode 2 and, where it must go on, paid with #PayOrder
DECLARE @pk nvarchar(200) = CONCAT(N'zz-test-only-passphrase-', CAST(NEWID() AS nvarchar(36))), @ok nvarchar(200) = CONCAT(N'zz-test-org-key-', CAST(NEWID() AS nvarchar(36)));
INSERT INTO #ac3 EXEC Parish.usp_StorePayment_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ProviderOrganizationId = 501, @OrgKey = @ok, @EncryptionKey = @pk, @IsActive = 1, @IsCardEnabled = 1; DELETE FROM #ac3;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 1, @AllowPayAtPickup = 0, @PaymentHoldMinutes = 30;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'setup: online payment is switched on with a ready account (the store is online only)', N'1', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'cash-1', @PaymentMode = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: an order paid at hand-over is refused (-45): the store is online only', N'-45', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;

INSERT INTO #opt EXEC Parish.usp_StoreShop_Manage @ActionId = 1, @ParishId = @p, @UserId = @uM1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 1: ordering is on', N'1|1|48|2|3', (SELECT CONCAT(OrderingEnabled, N'|', HasMemberProfile, N'|', ReservationHours, N'|', MaxOpenOrders, N'|', MaxLinesPerOrder) FROM #opt); DELETE FROM #opt;
UPDATE Parish.StoreSetting SET IsEnabled = 0 WHERE ParishId = @p;
INSERT INTO #opt EXEC Parish.usp_StoreShop_Manage @ActionId = 1, @ParishId = @p, @UserId = @uM1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 1: ordering is off while the store itself is not enabled', N'0', (SELECT CAST(OrderingEnabled AS nvarchar(5)) FROM #opt); DELETE FROM #opt;
UPDATE Parish.StoreSetting SET IsEnabled = 1 WHERE ParishId = @p;

-- A user with no member row
INSERT INTO #opt EXEC Parish.usp_StoreShop_Manage @ActionId = 1, @ParishId = @p, @UserId = @uN;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 1: a user with no member row has no member profile', N'1|0', (SELECT CONCAT(OrderingEnabled, N'|', HasMemberProfile) FROM #opt); DELETE FROM #opt;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uN, @ItemId = @itA, @Quantity = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: a user with no member row cannot save a cart line (-32)', N'-32', CAST(Result AS nvarchar(10)) FROM #sv; DELETE FROM #sv;
INSERT INTO #x EXEC Parish.usp_StoreShop_Manage @ActionId = 4, @ParishId = @p, @UserId = @uN;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 4: a user with no member row cannot clear a cart (-32)', N'-32', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uN, @IdempotencyKey = N'none-1', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: a user with no member row cannot place an order (-32)', N'-32', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #cx EXEC Parish.usp_StoreShop_Manage @ActionId = 8, @ParishId = @p, @UserId = @uN, @OrderId = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 8: a user with no member row cannot cancel an order (-32)', N'-32', CAST(Result AS nvarchar(10)) FROM #cx; DELETE FROM #cx;

-- The cart (shop 2 and 3): the member is the first member
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: the rosary x 2 is added (1, one line)', N'1|1', CONCAT(Result, N'|', LineCount) FROM #sv; DELETE FROM #sv;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itB, @Quantity = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: the holy card x 1 is added (1, two lines)', N'1|2', CONCAT(Result, N'|', LineCount) FROM #sv; DELETE FROM #sv;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itC, @Quantity = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: an item with no price cannot be ordered (-35)', N'-35', CAST(Result AS nvarchar(10)) FROM #sv; DELETE FROM #sv;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itD, @Quantity = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: a draft item cannot be ordered (-35)', N'-35', CAST(Result AS nvarchar(10)) FROM #sv; DELETE FROM #sv;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itO, @Quantity = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: an item of another parish cannot be ordered (-35)', N'-35', CAST(Result AS nvarchar(10)) FROM #sv; DELETE FROM #sv;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 100000;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: a quantity of 100000 is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #sv; DELETE FROM #sv;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = -1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: a negative quantity is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #sv; DELETE FROM #sv;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itE, @Quantity = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: the prayer book is the third line (1, three lines)', N'1|3', CONCAT(Result, N'|', LineCount) FROM #sv; DELETE FROM #sv;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itF, @Quantity = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: a fourth line is more than the 3 lines allowed (-33)', N'-33|3', CONCAT(Result, N'|', LineCount) FROM #sv; DELETE FROM #sv;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: the quantity of an existing line is changed even at the line limit (1, three lines)', N'1|3|3', CONCAT(Result, N'|', LineCount, N'|', (SELECT Quantity FROM Parish.StoreCartLine WHERE MemberId = @m1 AND ItemId = @itA)) FROM #sv; DELETE FROM #sv;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itE, @Quantity = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: a quantity of 0 removes the line (1, two lines)', N'1|2', CONCAT(Result, N'|', LineCount) FROM #sv; DELETE FROM #sv;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: the rosary is back to 2', N'1|2', CONCAT(Result, N'|', (SELECT Quantity FROM Parish.StoreCartLine WHERE MemberId = @m1 AND ItemId = @itA)) FROM #sv; DELETE FROM #sv;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 3: the second member and the other parish see no line of this cart', N'0', CAST((SELECT COUNT(1) FROM Parish.StoreCartLine WHERE MemberId = @m2) AS nvarchar(10));

-- the cart shows a problem when the quantity is more than is available (the card has 3): MUST be Problem 2 on the card, ProblemCount 1
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itB, @Quantity = 10; DELETE FROM #sv;
SELECT N'MUST: shop 2 cart: Wooden Rosary x 2 (Problem 0, 10.00), Holy Card x 10 (Available 3, Problem 2); totals count both orderable lines: Subtotal 75.00, Tax 7.50, Total 82.50, LineCount 2, ProblemCount 1' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 2, @ParishId = @p, @UserId = @uM1;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itB, @Quantity = 1; DELETE FROM #sv;

-- Order 1 (member 1): rosary x 2 (20.00) + card x 1 (5.50): subtotal 25.50, tax 10 percent 2.55, total 28.05
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @Notes = N'First Order', @IdempotencyKey = N'order-1', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: order 1 is placed (O-000001, total 28.05, not a replay)', N'1|O-000001|28.05|0', (SELECT CONCAT(Result, N'|', OrderNumber, N'|', Total, N'|', Replayed) FROM #pl);
SELECT @o1 = OrderId FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: the order awaits its payment, the hold ends in about 30 minutes (the payment hold)', N'1', CAST(CASE WHEN (SELECT ExpiresAt FROM #pl) BETWEEN DATEADD(MINUTE, 29, @now) AND DATEADD(MINUTE, 31, SYSUTCDATETIME()) THEN 1 ELSE 0 END AS nvarchar(5));
DELETE FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: the order holds the prices and the tax as ordered (Awaiting Payment, pickup, 25.50, 10.00 percent, 2.55, 28.05, USD, the note)', N'12|1|25.50|10.00|2.55|28.05|USD|First Order',
    (SELECT CONCAT(Status, N'|', FulfilmentType, N'|', Subtotal, N'|', TaxRate, N'|', TaxAmount, N'|', Total, N'|', Currency, N'|', Notes) FROM Parish.StoreOrder WHERE Id = @o1);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: two order lines with the price as ordered', N'2|22.00|6.05', (SELECT CONCAT(COUNT(1), N'|', MAX(CASE WHEN ItemId = @itA THEN LineTotal END), N'|', MAX(CASE WHEN ItemId = @itB THEN LineTotal END)) FROM Parish.StoreOrderLine WHERE OrderId = @o1);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: the cart is emptied', N'0', CAST((SELECT COUNT(1) FROM Parish.StoreCartLine WHERE MemberId = @m1) AS nvarchar(10));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reservation: the rosary 20 physical, 2 reserved, 18 available; the card 3, 1, 2', N'20|2|18;3|1|2',
    (SELECT CONCAT((SELECT CONCAT(Quantity, N'|', ReservedQuantity, N'|', AvailableQuantity) FROM Parish.StoreItem WHERE Id = @itA), N';', (SELECT CONCAT(Quantity, N'|', ReservedQuantity, N'|', AvailableQuantity) FROM Parish.StoreItem WHERE Id = @itB)));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reservation: two active reservations of the order', N'2|1', (SELECT CONCAT(COUNT(1), N'|', MIN(Status)) FROM Parish.StoreReservation WHERE OrderId = @o1);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'history: one row, from nothing to Awaiting Payment (12)', N'1|12', (SELECT CONCAT(COUNT(1), N'|', MAX(ToStatus)) FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o1 AND FromStatus IS NULL);

INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 2; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @Notes = N'First Order', @IdempotencyKey = N'order-1', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5 again: the same key, member and note answers the first order (replay) and reserves nothing more', CONCAT(N'1|O-000001|1|2|', @o1),
    (SELECT CONCAT(Result, N'|', OrderNumber, N'|', Replayed, N'|', (SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itA), N'|', OrderId) FROM #pl); DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @Notes = N'Another Note', @IdempotencyKey = N'order-1', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: the same key with another note is refused (-29)', N'-29', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @Notes = N'First Order', @IdempotencyKey = N'order-1', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: the same key from another member is refused (-29)', N'-29', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #x EXEC Parish.usp_StoreShop_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1; DELETE FROM #x;
DELETE FROM #x; INSERT INTO #x EXEC Parish.usp_StoreShop_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'order-empty', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: an empty cart is refused (-33)', N'-33', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl; DELETE FROM #x;

-- Order 2 (member 2): the rosary x 19 is more than the 18 available (-34, nothing reserved); x 18 is exactly what is available
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 19; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'order-2a', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: 19 rosaries are more than the 18 available (-34, the rosary is the failed item, nothing is reserved)', CONCAT(N'-34|', @itA, N'|2|0'),
    (SELECT CONCAT(Result, N'|', FailedItemId, N'|', (SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itA), N'|', (SELECT COUNT(1) FROM Parish.StoreOrder WHERE MemberId = @m2)) FROM #pl); DELETE FROM #pl;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itA, @Quantity = 18; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'order-2', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: 18 rosaries (all that is available) are ordered: O-000002, total 198.00 (180.00 + 18.00 tax)', N'1|O-000002|198.00', (SELECT CONCAT(Result, N'|', OrderNumber, N'|', Total) FROM #pl);
SELECT @o2 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reservation: the rosary is fully reserved (20 physical, 20 reserved, 0 available)', N'20|20|0', (SELECT CONCAT(Quantity, N'|', ReservedQuantity, N'|', AvailableQuantity) FROM Parish.StoreItem WHERE Id = @itA);

-- The New Sale, the catalogue and the stock balance now use the available quantity
INSERT INTO #it EXEC Parish.usp_StoreSale_Manage @ActionId = 5, @ParishId = @p, @RoleId = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'New Sale 5: the quantity offered is the available one (the card 2 = 3 physical - 1 reserved, the rosary 0)', N'Holy Card:2;Wooden Rosary:0', (SELECT STRING_AGG(CONCAT(Name, N':', Quantity), N';') WITHIN GROUP (ORDER BY Name) FROM #it WHERE ItemId IN (@itA, @itB)); DELETE FROM #it;
DELETE FROM @lines; INSERT INTO @lines (ItemId, Quantity) VALUES (@itA, 1);
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 100.00);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @IdempotencyKey = N'walk-in-1', @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'New Sale 1: a rosary cannot be sold when all of them are reserved (-23, the rosary is the failed item)', CONCAT(N'-23|', @itA), (SELECT CONCAT(Result, N'|', FailedItemId) FROM #s); DELETE FROM #s;
DELETE FROM @lines; INSERT INTO @lines (ItemId, Quantity) VALUES (@itB, 3);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @IdempotencyKey = N'walk-in-2', @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'New Sale 1: 3 holy cards are more than the 2 available (3 physical, 1 reserved) (-23)', CONCAT(N'-23|', @itB), (SELECT CONCAT(Result, N'|', FailedItemId) FROM #s); DELETE FROM #s;
SELECT N'MUST: catalogue 2 (member list of the parish): Wooden Rosary Quantity 0 and AvailabilityId 3 (Out Of Stock), Holy Card Quantity 2 (3 physical, 1 reserved) and AvailabilityId 1 or 2, Prayer Book 5, Medal 50' AS Note;
EXEC Parish.usp_StoreCatalog_Manage @ActionId = 2, @ParishId = @p, @PageNumber = 1, @PageSize = 20, @SortBy = N'newest';
SELECT N'MUST: stock balance (inventory 6): Wooden Rosary Quantity 20, Reserved 20, Available 0; Holy Card Quantity 3, Reserved 1, Available 2; Prayer Book 5, 0, 5; Medal 50, 0, 50 (then the total count 6)' AS Note;
EXEC Parish.usp_StoreInventory_Manage @ActionId = 6, @ParishId = @p, @PageNumber = 1, @PageSize = 20;

-- Order 3 (member 1): the card x 1, then the open orders limit (2) and a refusal at placing for an item that is no longer orderable
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itB, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'order-3', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: order 3 (a holy card) is placed: O-000003, total 6.05', N'1|O-000003|6.05', (SELECT CONCAT(Result, N'|', OrderNumber, N'|', Total) FROM #pl);
SELECT @o3 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itE, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'order-limit', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: a third open order is refused when 2 are allowed (-37)', N'-37', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #x EXEC Parish.usp_StoreShop_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM1; DELETE FROM #x;
INSERT INTO #opt EXEC Parish.usp_StoreShop_Manage @ActionId = 1, @ParishId = @p, @UserId = @uM1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 1: the member has 2 open orders and an empty cart', N'2|0', (SELECT CONCAT(OpenOrders, N'|', CartLineCount) FROM #opt); DELETE FROM #opt;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itE, @Quantity = 1; DELETE FROM #sv;
UPDATE Parish.StoreItem SET PublishStatus = 3 WHERE Id = @itE;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'order-unpublished', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: an item that was unpublished after it went into the cart is refused at placing (-35, the prayer book is the failed item)', CONCAT(N'-35|', @itE), (SELECT CONCAT(Result, N'|', FailedItemId) FROM #pl); DELETE FROM #pl;
UPDATE Parish.StoreItem SET PublishStatus = 2 WHERE Id = @itE;
INSERT INTO #x EXEC Parish.usp_StoreShop_Manage @ActionId = 4, @ParishId = @p, @UserId = @uM2; DELETE FROM #x;

-- order 1 is paid online (start the payment, then the Funded callback): it becomes New and paid, the hold no longer applies
EXEC #PayOrder @p, @uM1, @o1, N't1';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'online payment: order 1 is New and paid (mode 2, payment status 2), the reservation stays', N'1|2|2|2', (SELECT CONCAT(Status, N'|', PaymentMode, N'|', PaymentStatus, N'|', (SELECT COUNT(1) FROM Parish.StoreReservation WHERE OrderId = @o1 AND Status = 1)) FROM Parish.StoreOrder WHERE Id = @o1);

-- The status steps of order 1 (office 4)
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 30.00);
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'complete-new', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: a New order cannot be completed (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #cp; DELETE FROM #cp;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o1, @ToStatus = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 4: the target status New is not allowed (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o1, @ToStatus = 5;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 4: the target status Completed is not allowed here (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p2, @UserId = @u, @OrderId = @o1, @ToStatus = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 4: another parish cannot change the order (0)', N'0', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = 2147483000, @ToStatus = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 4: an unknown order is not found (0)', N'0', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o1, @ToStatus = 2, @Note = N'Confirmed By Phone';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 4: New to Confirmed (the member and the member user are answered for the notification)', CONCAT(N'1|O-000001|', @m1, N'|', @uM1, N'|2'),
    (SELECT CONCAT(Result, N'|', OrderNumber, N'|', MemberId, N'|', MemberUserId, N'|', Status) FROM #st); DELETE FROM #st;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o1, @ToStatus = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 4: the same status again is refused (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o1, @ToStatus = 4;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 4: Confirmed to Ready For Pickup (a step may be skipped)', N'1|4', (SELECT CONCAT(Result, N'|', Status) FROM #st); DELETE FROM #st;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o1, @ToStatus = 3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 4: back from Ready For Pickup to Packed is refused (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #cx EXEC Parish.usp_StoreShop_Manage @ActionId = 8, @ParishId = @p, @UserId = @uM1, @OrderId = @o1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 8: a member cannot cancel an order that is Ready For Pickup (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #cx; DELETE FROM #cx;
INSERT INTO #cx EXEC Parish.usp_StoreShop_Manage @ActionId = 8, @ParishId = @p, @UserId = @uM2, @OrderId = @o1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 8: a member cannot cancel the order of another member (0)', N'0', CAST(Result AS nvarchar(10)) FROM #cx; DELETE FROM #cx;
INSERT INTO #oc EXEC Parish.usp_StoreOrder_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Reason = N'   ';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 6: cancelling needs a reason (-13)', N'-13', CAST(Result AS nvarchar(10)) FROM #oc; DELETE FROM #oc;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'history: Awaiting Payment, New (paid), Confirmed (with the note), Ready For Pickup', N'>12,12>1,1>2:Confirmed By Phone,2>4', (SELECT STRING_AGG(CONCAT(ISNULL(CAST(FromStatus AS nvarchar(3)), N''), N'>', ToStatus, CASE WHEN Note = N'Confirmed By Phone' THEN N':Confirmed By Phone' ELSE N'' END), N',') WITHIN GROUP (ORDER BY Id) FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o1);

-- Completion of order 1 (office 5): the payment rules of the sale, then the receipt with the order's saved prices
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 28.05);
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'complete-1', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: an order paid online refuses a payment form (-29): it is never paid twice', N'-29', CAST(Result AS nvarchar(10)) FROM #cp; DELETE FROM #cp;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: after the refusals nothing was posted (no sale, stock still 20 and 3, order still Ready For Pickup)', N'0|20|3|4',
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StoreSale WHERE ParishId = @p), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itB), N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o1)));
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 30.00);
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p2, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'complete-other', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: another parish cannot complete the order (0)', N'0', CAST(Result AS nvarchar(10)) FROM #cp; DELETE FROM #cp;
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'complete-1', @Payments = @none, @Note = N'Handed Over At The Counter';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: an order paid online is completed without a payment form: receipt R-000001, total 28.05, change 0.00, not a replay, the member is answered', CONCAT(N'1|R-000001|28.05|0.00|0|O-000001|', @m1, N'|', @uM1),
    (SELECT CONCAT(Result, N'|', ReceiptNumber, N'|', Total, N'|', ChangeDue, N'|', Replayed, N'|', OrderNumber, N'|', MemberId, N'|', MemberUserId) FROM #cp);
SELECT @sale1 = SaleId FROM #cp; DELETE FROM #cp;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: the sale points at the order and the member and has the order''s prices (25.50, no discount, tax 2.55, total 28.05, paid 28.05, USD, completed)', N'order|member|25.50|0.00|2.55|28.05|28.05|USD|1',
    (SELECT CONCAT(CASE WHEN OrderId = @o1 THEN N'order' END, N'|', CASE WHEN MemberId = @m1 THEN N'member' END, N'|', Subtotal, N'|', DiscountAmount, N'|', TaxAmount, N'|', Total, N'|', AmountPaid, N'|', Currency, N'|', Status) FROM Parish.StoreSale WHERE Id = @sale1);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: two sale lines (22.00 and 6.05) and one payment', N'2|22.00|6.05|1',
    (SELECT CONCAT(COUNT(1), N'|', MAX(CASE WHEN ItemId = @itA THEN LineTotal END), N'|', MAX(CASE WHEN ItemId = @itB THEN LineTotal END), N'|', (SELECT COUNT(1) FROM Parish.StoreSalePayment WHERE SaleId = @sale1)) FROM Parish.StoreSaleLine WHERE SaleId = @sale1);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: the physical stock is deducted once (rosary 20 to 18, card 3 to 2) and the reservation of this order is released (rosary 18 of order 2, card 1 of order 3)', N'18|18|0;2|1|1',
    (SELECT CONCAT((SELECT CONCAT(Quantity, N'|', ReservedQuantity, N'|', AvailableQuantity) FROM Parish.StoreItem WHERE Id = @itA), N';', (SELECT CONCAT(Quantity, N'|', ReservedQuantity, N'|', AvailableQuantity) FROM Parish.StoreItem WHERE Id = @itB)));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: two Sale movements (type 6) with the receipt as the reference (rosary -2)', N'2|-2',
    (SELECT CONCAT(COUNT(1), N'|', MAX(CASE WHEN ItemId = @itA THEN QuantityChange END)) FROM Parish.StoreStockMovement WHERE MovementType = 6 AND Reference = N'R-000001' AND ParishId = @p);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: the reservations of the order are Fulfilled and the order is Completed with its sale', CONCAT(N'2|3|5|', @sale1),
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StoreReservation WHERE OrderId = @o1 AND Status = 3), N'|', MIN(rv.Status), N'|', o.Status, N'|', o.SaleId) FROM Parish.StoreOrder AS o INNER JOIN Parish.StoreReservation AS rv ON rv.OrderId = o.Id WHERE o.Id = @o1 GROUP BY o.Status, o.SaleId);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'history: ... Ready For Pickup to Completed with the note', N'4>5:Handed Over At The Counter', (SELECT TOP (1) CONCAT(FromStatus, N'>', ToStatus, N':', Note) FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o1 ORDER BY Id DESC);
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'complete-1', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5 again: the same key and payments answer the first receipt (replay) and post nothing (rosary still 18)', CONCAT(N'1|R-000001|1|', @sale1, N'|18'),
    (SELECT CONCAT(Result, N'|', ReceiptNumber, N'|', Replayed, N'|', SaleId, N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA)) FROM #cp); DELETE FROM #cp;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 31.00);
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'complete-1', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: the same key with other payments is refused (-29)', N'-29', CAST(Result AS nvarchar(10)) FROM #cp; DELETE FROM #cp;
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'complete-again', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: a completed order cannot be completed again with a new key (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #cp; DELETE FROM #cp;
INSERT INTO #oc EXEC Parish.usp_StoreOrder_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Reason = N'Too Late';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 6: a completed order cannot be cancelled (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #oc; DELETE FROM #oc;
INSERT INTO #ex EXEC Parish.usp_StoreOrder_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o1, @Hours = 5;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 7: the hold of a completed order cannot be extended (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #ex; DELETE FROM #ex;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o1, @ToStatus = 4;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 4: a completed order cannot change its status (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;

EXEC #PayOrder @p, @uM2, @o2, N't1';
-- Completion with too little physical stock (-34): the rosary is cut to 5 behind the order's back, order 2 wants 18
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o2, @ToStatus = 2; DELETE FROM #st;
UPDATE Parish.StoreItem SET Quantity = 5 WHERE Id = @itA;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 200.00);
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o2, @IdempotencyKey = N'complete-2', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: only 5 rosaries on the shelf for an order of 18 (-34, the rosary is the failed item, the order stays Confirmed, nothing posted)', CONCAT(N'-34|', @itA, N'|2|5|1'),
    (SELECT CONCAT(Result, N'|', FailedItemId, N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o2), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA), N'|', (SELECT COUNT(1) FROM Parish.StoreSale WHERE ParishId = @p)) FROM #cp); DELETE FROM #cp;
UPDATE Parish.StoreItem SET Quantity = 18 WHERE Id = @itA;
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o2, @IdempotencyKey = N'complete-2', @Payments = @none;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: with 18 on the shelf order 2 is completed: R-000002, total 198.00, change 0.00', N'1|R-000002|198.00|0.00', (SELECT CONCAT(Result, N'|', ReceiptNumber, N'|', Total, N'|', ChangeDue) FROM #cp);
SELECT @sale2 = SaleId FROM #cp; DELETE FROM #cp;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: the rosary is sold out (0 physical, 0 reserved, 0 available)', N'0|0|0', (SELECT CONCAT(Quantity, N'|', ReservedQuantity, N'|', AvailableQuantity) FROM Parish.StoreItem WHERE Id = @itA);

-- Cancellation: order 3 by the member, order 4 by the office
INSERT INTO #cx EXEC Parish.usp_StoreShop_Manage @ActionId = 8, @ParishId = @p, @UserId = @uM1, @OrderId = @o3, @Reason = N'Changed My Mind';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 8: the member cancels a New order (1)', N'1|O-000003', (SELECT CONCAT(Result, N'|', OrderNumber) FROM #cx); DELETE FROM #cx;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 8: the order is Cancelled by the member with the reason, the reservation is Released (reason 1) and the card is available again', N'6|1|Changed My Mind|2|1|2|0|2',
    (SELECT CONCAT(o.Status, N'|', o.CancelSource, N'|', o.CancelReason, N'|', rv.Status, N'|', rv.ReleasedReason, N'|', i.Quantity, N'|', i.ReservedQuantity, N'|', i.AvailableQuantity)
     FROM Parish.StoreOrder AS o INNER JOIN Parish.StoreReservation AS rv ON rv.OrderId = o.Id INNER JOIN Parish.StoreItem AS i ON i.Id = @itB WHERE o.Id = @o3);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'history: Awaiting Payment to Cancelled by the member', N'12>6:Cancelled By The Member', (SELECT TOP (1) CONCAT(FromStatus, N'>', ToStatus, N':', Note) FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o3 ORDER BY Id DESC);
INSERT INTO #cx EXEC Parish.usp_StoreShop_Manage @ActionId = 8, @ParishId = @p, @UserId = @uM1, @OrderId = @o3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 8: a cancelled order cannot be cancelled again (-36)', N'-36', CAST(Result AS nvarchar(10)) FROM #cx; DELETE FROM #cx;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itB, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'order-4', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'shop 5: order 4 (a holy card) is placed: O-000004', N'1|O-000004', (SELECT CONCAT(Result, N'|', OrderNumber) FROM #pl);
SELECT @o4 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #oc EXEC Parish.usp_StoreOrder_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @OrderId = @o4, @Reason = N'Out Of Season';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 6: the office cancels the order with a reason', CONCAT(N'1|O-000004|', @m1, N'|', @uM1), (SELECT CONCAT(Result, N'|', OrderNumber, N'|', MemberId, N'|', MemberUserId) FROM #oc); DELETE FROM #oc;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 6: Cancelled by the office (source 2), reservation Released, the card available again', N'6|2|Out Of Season|2|0|0', (SELECT CONCAT(o.Status, N'|', o.CancelSource, N'|', o.CancelReason, N'|', rv.Status, N'|', i.ReservedQuantity, N'|', i.ReservedQuantity) FROM Parish.StoreOrder AS o INNER JOIN Parish.StoreReservation AS rv ON rv.OrderId = o.Id INNER JOIN Parish.StoreItem AS i ON i.Id = @itB WHERE o.Id = @o4);
INSERT INTO #oc EXEC Parish.usp_StoreOrder_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @OrderId = @o4, @Reason = N'Again';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 6: a cancelled order cannot be cancelled again (-38)', N'-38', CAST(Result AS nvarchar(10)) FROM #oc; DELETE FROM #oc;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o4, @ToStatus = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 4: a cancelled order cannot change its status (-38)', N'-38', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 50.00);
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o4, @IdempotencyKey = N'complete-4', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: a cancelled order cannot be completed (-38)', N'-38', CAST(Result AS nvarchar(10)) FROM #cp; DELETE FROM #cp;

-- The hold: order 5 (member 1, a card) and orders 6 and 7 (member 2, a prayer book each), then the expiry job
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itB, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'order-5', @PaymentMode = 2; SELECT @o5 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itE, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'order-6', @PaymentMode = 2; SELECT @o6 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM2, @ItemId = @itE, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM2, @IdempotencyKey = N'order-7', @PaymentMode = 2; SELECT @o7 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hold: the card (order 5) and 2 prayer books (orders 6 and 7) are reserved', N'1|2', (SELECT CONCAT((SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itB), N'|', (SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itE)));
UPDATE Parish.StoreOrder SET ExpiresAt = DATEADD(HOUR, -1, SYSUTCDATETIME()) WHERE Id IN (@o5, @o7);
UPDATE Parish.StoreOrder SET ExpiresAt = DATEADD(HOUR, -2, SYSUTCDATETIME()) WHERE Id = @o6;
UPDATE Parish.StoreReservation SET ExpiresAt = DATEADD(HOUR, -1, SYSUTCDATETIME()) WHERE OrderId IN (@o5, @o7);
UPDATE Parish.StoreReservation SET ExpiresAt = DATEADD(HOUR, -2, SYSUTCDATETIME()) WHERE OrderId = @o6;
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o5, @ToStatus = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 4: an order that still awaits its payment cannot move on, even when its hold has run out (-48)', N'-48', CAST(Result AS nvarchar(10)) FROM #st; DELETE FROM #st;
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o5, @IdempotencyKey = N'complete-5', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 5: and cannot be completed (-48)', N'-48', CAST(Result AS nvarchar(10)) FROM #cp; DELETE FROM #cp;
INSERT INTO #ex EXEC Parish.usp_StoreOrder_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o5, @Hours = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 7: 0 hours is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #ex; DELETE FROM #ex;
INSERT INTO #ex EXEC Parish.usp_StoreOrder_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o5, @Hours = 721;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 7: 721 hours is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #ex; DELETE FROM #ex;
INSERT INTO #ex EXEC Parish.usp_StoreOrder_Manage @ActionId = 7, @ParishId = @p2, @UserId = @u, @OrderId = @o5, @Hours = 24;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 7: another parish cannot extend the hold (0)', N'0', CAST(Result AS nvarchar(10)) FROM #ex; DELETE FROM #ex;
INSERT INTO #ex EXEC Parish.usp_StoreOrder_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @o5, @Hours = 24;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 7: the hold of an order awaiting payment cannot be extended (-36): it has its own hold time, the store is online only', N'-36', CAST(Result AS nvarchar(10)) FROM #ex; DELETE FROM #ex;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 7: nothing was changed by the refusal (the reservation time is the order time, no Hold Extended row)', N'1|0',
    (SELECT CONCAT(CASE WHEN (SELECT ExpiresAt FROM Parish.StoreReservation WHERE OrderId = @o5) = (SELECT ExpiresAt FROM Parish.StoreOrder WHERE Id = @o5) THEN 1 ELSE 0 END, N'|', (SELECT COUNT(1) FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o5 AND Note LIKE N'Hold Extended%')));
-- the awaiting-payment hold of order 5 is made to run again (a fresh 20 minutes) so that it is the one order the job leaves alone
UPDATE Parish.StoreOrder SET ExpiresAt = DATEADD(MINUTE, 20, SYSUTCDATETIME()) WHERE Id = @o5;
UPDATE Parish.StoreReservation SET ExpiresAt = DATEADD(MINUTE, 20, SYSUTCDATETIME()) WHERE OrderId = @o5;
    (SELECT CONCAT(CASE WHEN (SELECT ExpiresAt FROM Parish.StoreReservation WHERE OrderId = @o5) = (SELECT ExpiresAt FROM Parish.StoreOrder WHERE Id = @o5) THEN 1 ELSE 0 END, N'|', (SELECT TOP (1) CONCAT(FromStatus, N'>', ToStatus, N':', Note) FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o5 ORDER BY Id DESC)));
SELECT N'MUST: office 10 expire (ParishId = this parish, batch 1): Expired = 1, then the list holds only order 6 (O-000006, the oldest hold)' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = @p, @Batch = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'expire 10 with batch 1: only the oldest hold (order 6) is cancelled, order 7 and order 5 are not', N'6|12|12', (SELECT CONCAT((SELECT Status FROM Parish.StoreOrder WHERE Id = @o6), N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o7), N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o5)));
SELECT N'MUST: office 10 expire (all parishes, default batch): the list holds order 7 (O-000007) and no order of another parish that is not due; order 5 stays (its hold was extended)' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = NULL;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'expire 10: order 7 is now cancelled too, order 5 (hold still running) stays Awaiting Payment', N'6|12', (SELECT CONCAT((SELECT Status FROM Parish.StoreOrder WHERE Id = @o7), N'|', (SELECT Status FROM Parish.StoreOrder WHERE Id = @o5)));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'expire 10: cancelled as Expired (source 3, the reason text), reservations Released (reason 2), the prayer books and nothing else are free again', N'3|The Reservation Expired|2|2|0|1',
    (SELECT CONCAT(o.CancelSource, N'|', o.CancelReason, N'|', rv.Status, N'|', rv.ReleasedReason, N'|', (SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itE), N'|', (SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itB)) FROM Parish.StoreOrder AS o INNER JOIN Parish.StoreReservation AS rv ON rv.OrderId = o.Id WHERE o.Id = @o6);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'expire 10: the history says Reservation Expired (Awaiting Payment to Cancelled, nobody did it)', N'12>6:Reservation Expired|', (SELECT TOP (1) CONCAT(FromStatus, N'>', ToStatus, N':', Note, N'|', ChangedBy) FROM Parish.StoreOrderStatusHistory WHERE OrderId = @o6 ORDER BY Id DESC);
SELECT N'MUST: office 10 expire again: Expired = 0 and an empty list (nothing is due)' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = @p;

-- Member-side reads and the other office reads (printed), then a return of the first sale (phase B) seen from My Returns
SELECT N'MUST: shop 6 my orders (member 1): O-000005 New, O-000004 Cancelled, O-000003 Cancelled, O-000001 Completed (newest first), TotalCount 4' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 6, @ParishId = @p, @UserId = @uM1, @PageNumber = 1, @PageSize = 10;
SELECT N'MUST: shop 6 my orders (member 1), status filter Completed: only O-000001, TotalCount 1' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 6, @ParishId = @p, @UserId = @uM1, @OrderStatus = 5, @PageNumber = 1, @PageSize = 10;
SELECT N'MUST: shop 7 my order O-000001: header (Completed, 28.05, receipt R-000001, CanCancel 0, pickup instructions), 2 lines, history New > Confirmed > Ready For Pickup > Completed' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 7, @ParishId = @p, @UserId = @uM1, @OrderId = @o1;
SELECT N'MUST: shop 7 my order of ANOTHER member (member 2 asks for O-000001): no header, no lines, no history' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 7, @ParishId = @p, @UserId = @uM2, @OrderId = @o1;
SELECT N'MUST: shop 9 my receipts (member 1): R-000001 with order O-000001, 3 items, 28.05, TotalCount 1' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 9, @ParishId = @p, @UserId = @uM1, @PageNumber = 1, @PageSize = 10;
SELECT N'MUST: shop 10 my receipt R-000001 (member 1): header, 2 lines, 1 payment, no returns yet' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 10, @ParishId = @p, @UserId = @uM1, @SaleId = @sale1;
SELECT N'MUST: shop 10 the receipt of member 1 asked for by member 2: four empty result sets' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 10, @ParishId = @p, @UserId = @uM2, @SaleId = @sale1;

SELECT @lineB = Id FROM Parish.StoreSaleLine WHERE SaleId = @sale1 AND ItemId = @itB;
INSERT INTO @rl (SaleLineId, Quantity, Restock) VALUES (@lineB, 1, 1);
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = N'Wrong Card', @RefundMethod = 2, @IdempotencyKey = N'return-1', @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'phase B: the holy card of the first receipt is returned (RT-000001, 6.05)', N'1|RT-000001|6.05', (SELECT CONCAT(Result, N'|', ReturnNumber, N'|', RefundAmount) FROM #rt); DELETE FROM #rt;
SELECT N'MUST: shop 11 my returns (member 1): RT-000001 of R-000001, Cash, 6.05, Wrong Card, TotalCount 1' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 11, @ParishId = @p, @UserId = @uM1, @PageNumber = 1, @PageSize = 10;
SELECT N'MUST: shop 11 my returns (member 2): no row, TotalCount 0 (the return belongs to member 1)' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 11, @ParishId = @p, @UserId = @uM2, @PageNumber = 1, @PageSize = 10;

SELECT N'MUST: office 1 orders list: 7 orders newest first (O-000007 ... O-000001) with member names, status names, unit counts, TotalCount 7' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
SELECT N'MUST: office 1 orders list, filter Cancelled and search "Zed" (member 2): O-000007 and O-000006, TotalCount 2' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @OrderStatus = 6, @Search = N'Zed', @PageNumber = 1, @PageSize = 20;
SELECT N'MUST: office 1 orders list, expiring within 48 hours: O-000005 only (open, its hold was extended to about 24 hours), TotalCount 1' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @ExpiringHours = 48, @PageNumber = 1, @PageSize = 20;
SELECT N'MUST: office 1 orders list of the OTHER parish: empty, TotalCount 0' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p2, @PageNumber = 1, @PageSize = 20;
SELECT N'MUST: office 2 get one order O-000001: header (Completed, member name, phone, receipt R-000001, updated by Sam Staff), 2 lines, 4 history rows, 2 reservations Fulfilled' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 2, @ParishId = @p, @OrderId = @o1;
SELECT N'MUST: office 2 get the same order for the OTHER parish: four empty result sets' AS Note;
EXEC Parish.usp_StoreOrder_Manage @ActionId = 2, @ParishId = @p2, @OrderId = @o1;
INSERT INTO #cards EXEC Parish.usp_StoreOrder_Manage @ActionId = 3, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 3 cards: New 0 (order 5 still awaits its payment and is on no card), Confirmed 0, Packed 0, Ready 0, Completed 2, Cancelled 4 (3, 4, 6, 7), Open 0, Expiring within 24 hours 0', N'0|0|0|0|2|4|0|0',
    (SELECT CONCAT(NewCount, N'|', ConfirmedCount, N'|', PackedCount, N'|', ReadyCount, N'|', CompletedCount, N'|', CancelledCount, N'|', OpenCount, N'|', ExpiringSoonCount) FROM #cards); DELETE FROM #cards;
DELETE FROM #cards; INSERT INTO #cards EXEC Parish.usp_StoreOrder_Manage @ActionId = 3, @ParishId = @p2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'office 3 cards: the other parish has no order', N'0|0|0|0|0|0|0|0', (SELECT CONCAT(NewCount, N'|', ConfirmedCount, N'|', PackedCount, N'|', ReadyCount, N'|', CompletedCount, N'|', CancelledCount, N'|', OpenCount, N'|', ExpiringSoonCount) FROM #cards); DELETE FROM #cards;

-- The invariants at the end
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'invariant: for every item the ReservedQuantity is the sum of its Active reservations', N'0',
    CAST((SELECT COUNT(1) FROM Parish.StoreItem AS i WHERE i.ParishId = @p AND i.ReservedQuantity <> ISNULL((SELECT SUM(rv.Quantity) FROM Parish.StoreReservation AS rv WHERE rv.ItemId = i.Id AND rv.Status = 1), 0)) AS nvarchar(10));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'invariant: the ledger of every item agrees with its physical quantity (no posting bypassed the ledger by the orders)', N'0',
    CAST((SELECT COUNT(1) FROM Parish.StoreItem AS i WHERE i.ParishId = @p AND i.Id IN (@itB, @itE, @itF) AND i.Quantity <> ISNULL((SELECT SUM(m.QuantityChange) FROM Parish.StoreStockMovement AS m WHERE m.ItemId = i.Id), 0)) AS nvarchar(10));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'invariant: a sale of an order is made only once per order', N'1|1', (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StoreSale WHERE OrderId = @o1), N'|', (SELECT COUNT(1) FROM Parish.StoreSale WHERE OrderId = @o2)));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'number sequence: orders O-000001 to O-000007 and receipts R-000001, R-000002 (sequence 3 holds 7, sequence 1 holds 2)', N'7|2',
    (SELECT CONCAT((SELECT LastNumber FROM Parish.StoreNumberSequence WHERE ParishId = @p AND SequenceType = 3), N'|', (SELECT LastNumber FROM Parish.StoreNumberSequence WHERE ParishId = @p AND SequenceType = 1)));
IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

SELECT r.Seq, r.CaseName, r.Expected, r.Actual, CASE WHEN r.Expected = r.Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @r AS r ORDER BY r.Seq;
SELECT COUNT(1) AS LeftoverTestDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Orders Test%';
GO

-- After the rollback: an unknown ActionId fails in both procedures
BEGIN TRY
    EXEC Parish.usp_StoreShop_Manage @ActionId = 99, @ParishId = 1;
    SELECT N'unknown ActionId (shop): FAIL (no error)' AS Result;
END TRY
BEGIN CATCH
    SELECT CASE WHEN ERROR_NUMBER() = 50001 THEN N'unknown ActionId (shop): Pass' ELSE N'unknown ActionId (shop): FAIL' END AS Result;
END CATCH
GO
BEGIN TRY
    EXEC Parish.usp_StoreOrder_Manage @ActionId = 99, @ParishId = 1;
    SELECT N'unknown ActionId (office): FAIL (no error)' AS Result;
END TRY
BEGIN CATCH
    SELECT CASE WHEN ERROR_NUMBER() = 50001 THEN N'unknown ActionId (office): Pass' ELSE N'unknown ActionId (office): FAIL' END AS Result;
END CATCH
GO

-- The immutability of the order history: an error raised by a trigger dooms the transaction, so every case runs in its own transaction with its own minimal rows (a temporary diocese and
-- parish, a family, a member, an order with one history row), rolled back after the case. The results are kept in a table variable.
SET NOCOUNT ON;
SET XACT_ABORT OFF;
DECLARE @cases TABLE (N int IDENTITY (1, 1), CaseName nvarchar(200), Statement nvarchar(400), Expected int);
INSERT INTO @cases (CaseName, Statement, Expected) VALUES
    (N'an UPDATE of a history row fails with the trigger error 50028', N'UPDATE Parish.StoreOrderStatusHistory SET Note = N''x''', 50028),
    (N'a DELETE of a history row fails with the trigger error 50028', N'DELETE FROM Parish.StoreOrderStatusHistory', 50028),
    (N'the allowed changes (the status and the sale link of an order, a cart line) succeed', N'UPDATE Parish.StoreOrder SET Status = 2, UpdatedAt = SYSUTCDATETIME(); DELETE FROM Parish.StoreCartLine', 0),
    (N'a purge session may delete the history (SESSION_CONTEXT StoreLedgerPurge = 1)', N'EXEC sp_set_session_context N''StoreLedgerPurge'', 1; DELETE FROM Parish.StoreOrderStatusHistory', 0);
DECLARE @out TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(300), Expected nvarchar(200), Actual nvarchar(200));
DECLARE @n int = 1, @max int = (SELECT COUNT(1) FROM @cases), @stmt nvarchar(400), @name nvarchar(200), @exp int, @err int, @d int, @p int, @fam int, @m int, @cat int, @item int, @o bigint;
WHILE @n <= @max
BEGIN
    SELECT @name = CaseName, @stmt = Statement, @exp = Expected FROM @cases WHERE N = @n;
    BEGIN TRANSACTION;
    INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Orders Test Immutable', NULL); SET @d = SCOPE_IDENTITY();
    INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
    VALUES (@d, N'ZOIP', N'ZZ Orders Immutable Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zz.test', 0); SET @p = SCOPE_IDENTITY();
    INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p, N'ZOIF', N'ZZ Immutable Family', N'1', N'zz.orders.i@test.local', N'1', N'T', N'1', 1); SET @fam = SCOPE_IDENTITY();
    INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES (@p, @fam, N'ZOIM', N'Ivy', N'Immutable', '1980-01-01', 0, 1, 1, N'5550101', 1); SET @m = SCOPE_IDENTITY();
    INSERT INTO Parish.StoreCategory (ParishId, Name) VALUES (@p, N'Rosaries'); SET @cat = SCOPE_IDENTITY();
    INSERT INTO Parish.StoreItem (ParishId, CategoryId, Name, Quantity, Price) VALUES (@p, @cat, N'Rosary', 5, 10.00); SET @item = SCOPE_IDENTITY();
    INSERT INTO Parish.StoreCartLine (ParishId, MemberId, ItemId, Quantity) VALUES (@p, @m, @item, 1);
    INSERT INTO Parish.StoreOrder (ParishId, OrderNumber, MemberId, Status, FulfilmentType, Subtotal, TaxRate, TaxAmount, Total, ExpiresAt) VALUES (@p, N'O-000001', @m, 1, 1, 10.00, 0, 0, 10.00, DATEADD(HOUR, 48, SYSUTCDATETIME())); SET @o = SCOPE_IDENTITY();
    INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note) VALUES (@o, @p, NULL, 1, N'Order Placed');
    SET @err = 0;
    BEGIN TRY EXEC (@stmt); END TRY BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH
    IF @name LIKE N'a purge session%' AND @err = 0 AND EXISTS (SELECT 1 FROM Parish.StoreOrderStatusHistory WHERE ParishId = @p) SET @err = -1;
    INSERT INTO @out (CaseName, Expected, Actual) VALUES (N'immutable: ' + @name, CAST(@exp AS nvarchar(20)), CAST(@err AS nvarchar(20)));
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    SET @n += 1;
END;
SELECT o.Seq, o.CaseName, o.Expected, o.Actual, CASE WHEN o.Expected = o.Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @out AS o ORDER BY o.Seq;
SELECT COUNT(1) AS LeftoverTestDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Orders Test%';
GO
