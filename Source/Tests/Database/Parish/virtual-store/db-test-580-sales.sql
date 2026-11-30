-- Database test of scripts 580, 581 and 582 (Virtual Store phase B, physical sales: Parish.usp_StoreSale_Manage, the Sale and Return movements of Parish.usp_StoreStock_Post, the sales and return
-- tables, their triggers, the menu rows 120 to 122): every rule in ONE transaction that is rolled back at the end, with fictional data (a temporary diocese, two parishes, two members, one user).
-- Nothing is left behind. The single-row actions (1 sale, 4 summary, 5 items, 6 members, 7 return, 10 and 11 settings, 15 options) are checked with Pass / FAIL rows; the actions that answer
-- several result sets (2 get a sale, 3 history, 8 returns, 9 get a return, 12 to 14 reports) print their result sets under a "MUST" note. The immutability checks are the last ones: an error raised
-- by a trigger may doom the transaction, so they run after everything else and the results are printed from a table variable (it survives a rollback).
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-580-sales.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #x (Result int);
CREATE TABLE #s (Result int, SaleId bigint, ReceiptNumber nvarchar(30), Total decimal(18, 2), ChangeDue decimal(18, 2), Replayed bit, FailedItemId int);
CREATE TABLE #rt (Result int, ReturnId bigint, ReturnNumber nvarchar(30), RefundAmount decimal(18, 2), Replayed bit, FailedLineId bigint);
CREATE TABLE #cfg (TaxRate decimal(5, 2), ReceiptPrefix nvarchar(10), ReceiptFooter nvarchar(250), ReturnPeriodDays int, StaffMaxDiscountPercent decimal(5, 2), Currency nchar(3), UpdatedAt datetime2(3));
CREATE TABLE #sum (SalesCount int, GrossSales decimal(18, 2), Discounts decimal(18, 2), Tax decimal(18, 2), TotalSales decimal(18, 2), ReturnsCount int, ReturnsTotal decimal(18, 2), NetSales decimal(18, 2), DateFrom date, DateTo date);
CREATE TABLE #it (ItemId int, Name nvarchar(150), Code nvarchar(30), CategoryId int, CategoryName nvarchar(100), Price decimal(18, 2), Quantity int, UnitName nvarchar(20));
CREATE TABLE #mb (MemberId int, Code nvarchar(20), FullName nvarchar(201), Mobile nvarchar(20), Email nvarchar(255));
CREATE TABLE #op (TaxRate decimal(5, 2), Currency nchar(3), ReceiptPrefix nvarchar(10), CanDiscountAny bit, MaxDiscountPercent decimal(5, 2), ReturnPeriodDays int, StoreName nvarchar(100), IsEnabled bit, Today date);
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(300), Expected nvarchar(200), Actual nvarchar(200));
DECLARE @d int, @p int, @p2 int, @u int, @cat int, @cat2 int, @itA int, @itB int, @itC int, @itD int, @itO int, @fam int, @m1 int, @m2 int, @res int, @sale1 bigint, @sale2 bigint, @sale3 bigint, @sale4 bigint;
DECLARE @la bigint, @lb bigint, @ls2 bigint, @ret1 bigint, @ret2 bigint, @old bigint, @oldLine bigint, @err int;
DECLARE @today date = (SELECT CAST(SYSUTCDATETIME() AS date));
DECLARE @lines Parish.StoreSaleLineType, @pay Parish.StoreSalePaymentType, @rl Parish.StoreReturnLineType, @none Parish.StoreSaleLineType;

INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Sales Test Diocese', NULL); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZSLP1', N'ZZ Sales Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZSLP2', N'ZZ Sales Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550200', N'other@zz.test', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.sales.staff@test.local', 0x01, N'Sam', N'Staff', 1);
SET @u = SCOPE_IDENTITY();
INSERT INTO Parish.StoreSetting (ParishId, IsEnabled, StoreName, Currency) VALUES (@p, 1, N'ZZ Sales Store', N'USD');
SET @today = (SELECT Today FROM Parish.fn_StoreToday(@p));

INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p, N'ZSF1', N'ZZ Sales Family', N'1', N'zz.sales.f@test.local', N'1', N'T', N'1', 1);
SET @fam = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES (@p, @fam, N'ZSM1', N'Mary', N'Member', '1980-01-01', 0, 1, 1, N'5550101', 1);
SET @m1 = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES (@p, @fam, N'ZSM2', N'Zed', N'Other', '1981-01-01', 1, 1, 1, N'5550102', 1);
SET @m2 = SCOPE_IDENTITY();

INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Name = N'Rosaries'; SELECT @cat = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p2, @UserId = @u, @Name = N'Other Books'; SELECT @cat2 = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Wooden Rosary', @Code = N'WR-1', @Quantity = 20, @UnitId = 1, @Price = 10.00; SELECT @itA = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Holy Card', @Code = N'HC-1', @Quantity = 3, @UnitId = 1, @Price = 5.50; SELECT @itB = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Display Only Statue', @Quantity = 5, @UnitId = 1; SELECT @itC = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Old Missal', @Quantity = 2, @UnitId = 1, @Price = 8.00; SELECT @itD = Result FROM #x; DELETE FROM #x;
DECLARE @ids Parish.StoreIdType; INSERT INTO @ids (Id) VALUES (@itD);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @Operation = 3, @Ids = @ids; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p2, @UserId = @u, @CategoryId = @cat2, @Name = N'Other Parish Item', @Quantity = 5, @UnitId = 1, @Price = 3.00; SELECT @itO = Result FROM #x; DELETE FROM #x;

-- Menu rows and rights
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'menu: 120, 121 and 122 are tab rows of 117 with their route markers', N'Store Sales|2|/virtual-store/sales|117;Store Returns And Refunds|2|/virtual-store/returns|117;Store Financial Reports|2|/virtual-store/reports|117',
    (SELECT STRING_AGG(CONCAT(Title, N'|', Kind, N'|', RoutePath, N'|', ParentId), N';') WITHIN GROUP (ORDER BY Id) FROM Parish.ModuleFeature WHERE Id IN (120, 121, 122));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'rights: 120 for roles 1, 6, 7 Read/Write; 121 and 122 for roles 1 and 6 only', N'120:1:1,120:6:1,120:7:1,121:1:1,121:6:1,122:1:1,122:6:1',
    (SELECT STRING_AGG(CONCAT(FeatureId, N':', RoleId, N':', AccessRight), N',') WITHIN GROUP (ORDER BY FeatureId, RoleId) FROM Parish.ModuleRight WHERE FeatureId IN (120, 121, 122) AND ParishId IS NULL);

-- The sales settings (10 and 11)
INSERT INTO #cfg EXEC Parish.usp_StoreSale_Manage @ActionId = 10, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'settings 10: a parish without a row gets the defaults (tax 0, prefix R, 30 days, staff 10 percent, currency USD)', N'0.00|R|30|10.00|USD',
    (SELECT CONCAT(TaxRate, N'|', ReceiptPrefix, N'|', ReturnPeriodDays, N'|', StaffMaxDiscountPercent, N'|', Currency) FROM #cfg); DELETE FROM #cfg;
INSERT INTO #x EXEC Parish.usp_StoreSale_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @TaxRate = 101, @ReceiptPrefix = N'R', @ReturnPeriodDays = 30, @StaffMaxDiscountPercent = 10;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'settings 11: a tax rate above 100 is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreSale_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @TaxRate = 10, @ReceiptPrefix = N'A B', @ReturnPeriodDays = 30, @StaffMaxDiscountPercent = 10;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'settings 11: a prefix with a space is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreSale_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @TaxRate = 10, @ReceiptPrefix = N'R', @ReturnPeriodDays = 4000, @StaffMaxDiscountPercent = 10;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'settings 11: a return period of 4000 days is refused (-11)', N'-11', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreSale_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @TaxRate = 10, @ReceiptPrefix = N'R', @ReceiptFooter = N'Thank You', @ReturnPeriodDays = 30, @StaffMaxDiscountPercent = 10;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'settings 11: tax 10, prefix R, 30 days, staff 10 percent is saved (1)', N'1', CAST(Result AS nvarchar(10)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreSale_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @TaxRate = 10, @ReceiptPrefix = N'R', @ReceiptFooter = N'Thank You', @ReturnPeriodDays = 30, @StaffMaxDiscountPercent = 10;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'settings 11: saved a second time updates the one row', N'1|1', CONCAT(Result, N'|', (SELECT COUNT(1) FROM Parish.StoreSalesSetting WHERE ParishId = @p)) FROM #x; DELETE FROM #x;
INSERT INTO #cfg EXEC Parish.usp_StoreSale_Manage @ActionId = 10, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'settings 10: the saved values are read back', N'10.00|R|Thank You|30|10.00', (SELECT CONCAT(TaxRate, N'|', ReceiptPrefix, N'|', ReceiptFooter, N'|', ReturnPeriodDays, N'|', StaffMaxDiscountPercent) FROM #cfg); DELETE FROM #cfg;

-- Options of the caller (15)
INSERT INTO #op EXEC Parish.usp_StoreSale_Manage @ActionId = 15, @ParishId = @p, @RoleId = 7;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'options 15: a Staff user may not give any discount and is limited to 10 percent', N'10.00|USD|R|0|10.00|30|ZZ Sales Store|1', (SELECT CONCAT(TaxRate, N'|', Currency, N'|', ReceiptPrefix, N'|', CanDiscountAny, N'|', MaxDiscountPercent, N'|', ReturnPeriodDays, N'|', StoreName, N'|', IsEnabled) FROM #op); DELETE FROM #op;
INSERT INTO #op EXEC Parish.usp_StoreSale_Manage @ActionId = 15, @ParishId = @p, @RoleId = 6;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'options 15: a Pastor may give any discount (limit 100)', N'1|100.00', (SELECT CONCAT(CanDiscountAny, N'|', MaxDiscountPercent) FROM #op); DELETE FROM #op;

-- Sale 1: 2 x Wooden Rosary (10.00) + 1 x Holy Card (5.50), tax 10 percent: subtotal 25.50, tax 2.55, total 28.05, paid cash 30.00, change 1.95
INSERT INTO @lines (ItemId, Quantity) VALUES (@itA, 2), (@itB, 1);
INSERT INTO @pay (Method, Amount) VALUES (1, 30.00);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @IdempotencyKey = N'sale-1', @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale 1: done, receipt R-000001, total 28.05, change 1.95, not a replay', N'1|R-000001|28.05|1.95|0', (SELECT CONCAT(Result, N'|', ReceiptNumber, N'|', Total, N'|', ChangeDue, N'|', Replayed) FROM #s);
SELECT @sale1 = SaleId FROM #s; DELETE FROM #s;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale 1: the sale row holds the subtotal 25.50, tax 2.55, paid 30.00, USD, today, status 1', CONCAT(N'25.50|0.00|2.55|30.00|USD|', @today, N'|1'),
    (SELECT CONCAT(Subtotal, N'|', DiscountAmount, N'|', TaxAmount, N'|', AmountPaid, N'|', Currency, N'|', SaleDate, N'|', Status) FROM Parish.StoreSale WHERE Id = @sale1);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale 1: two lines (the price as sold) and one payment', N'2|10.00|5.50|22.00|6.05|1',
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StoreSaleLine WHERE SaleId = @sale1), N'|', (SELECT UnitPrice FROM Parish.StoreSaleLine WHERE SaleId = @sale1 AND ItemId = @itA), N'|', (SELECT UnitPrice FROM Parish.StoreSaleLine WHERE SaleId = @sale1 AND ItemId = @itB), N'|',
                   (SELECT LineTotal FROM Parish.StoreSaleLine WHERE SaleId = @sale1 AND ItemId = @itA), N'|', (SELECT LineTotal FROM Parish.StoreSaleLine WHERE SaleId = @sale1 AND ItemId = @itB), N'|', (SELECT COUNT(1) FROM Parish.StoreSalePayment WHERE SaleId = @sale1)));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale 1: stock Wooden Rosary 20 to 18 and Holy Card 3 to 2, two Sale movements (type 6) with the receipt as the reference', N'18|2|2|R-000001|-2',
    (SELECT CONCAT((SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itB), N'|', (SELECT COUNT(1) FROM Parish.StoreStockMovement WHERE MovementType = 6 AND Reference = N'R-000001'), N'|',
                   (SELECT MAX(Reference) FROM Parish.StoreStockMovement WHERE MovementType = 6 AND ItemId = @itA), N'|', (SELECT QuantityChange FROM Parish.StoreStockMovement WHERE MovementType = 6 AND ItemId = @itA)));
SELECT @la = Id FROM Parish.StoreSaleLine WHERE SaleId = @sale1 AND ItemId = @itA; SELECT @lb = Id FROM Parish.StoreSaleLine WHERE SaleId = @sale1 AND ItemId = @itB;

-- Replay and conflict
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @IdempotencyKey = N'sale-1', @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale 1 again: the same key and content answers the first sale (replay) and posts nothing (stock still 18)', CONCAT(N'1|', @sale1, N'|R-000001|1|18'),
    (SELECT CONCAT(Result, N'|', SaleId, N'|', ReceiptNumber, N'|', Replayed, N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA)) FROM #s); DELETE FROM #s;
DELETE FROM @lines; INSERT INTO @lines (ItemId, Quantity) VALUES (@itA, 3), (@itB, 1);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @IdempotencyKey = N'sale-1', @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale 1 with other quantities and the same key: -29', N'-29', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;

-- Sale 2 by Staff (role 7): 5 percent is allowed (limit 10), 20 percent is not
DELETE FROM @lines; INSERT INTO @lines (ItemId, Quantity) VALUES (@itA, 1);
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (2, 10.45);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 7, @DiscountType = 1, @DiscountValue = 5, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale 2: Staff gives 5 percent (0.50 off 10.00, tax 0.95), total 10.45 paid by card, receipt R-000002, no change', N'1|R-000002|10.45|0.00',
    (SELECT CONCAT(Result, N'|', ReceiptNumber, N'|', Total, N'|', ChangeDue) FROM #s); SELECT @sale2 = SaleId FROM #s; DELETE FROM #s;
SELECT @ls2 = Id FROM Parish.StoreSaleLine WHERE SaleId = @sale2;
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 7, @DiscountType = 1, @DiscountValue = 20, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: Staff gives 20 percent: -21', N'-21', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 7, @DiscountType = 2, @DiscountValue = 1.01, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: Staff gives an amount of 1.01 off 10.00 (above 10 percent): -21', N'-21', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @DiscountType = 2, @DiscountValue = 60, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: an amount discount above the subtotal: -11', N'-11', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @DiscountType = 1, @DiscountValue = 101, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: a percent discount above 100: -11', N'-11', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @DiscountType = 3, @DiscountValue = 1, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: an unknown discount type: -11', N'-11', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;

-- Sale 3 by a Pastor (role 6): 3.00 off 15.50, shared 1.94 and 1.06, tax 0.81 + 0.44, total 13.75, paid cash 10.00 + check 4.00 (reference CHK-1001), change 0.25
DELETE FROM @lines; INSERT INTO @lines (ItemId, Quantity) VALUES (@itA, 1), (@itB, 1);
DELETE FROM @pay; INSERT INTO @pay (Method, Amount, Reference) VALUES (1, 10.00, NULL), (3, 4.00, N'CHK-1001');
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 6, @DiscountType = 2, @DiscountValue = 3.00, @Notes = N'Parish fair', @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale 3: a Pastor gives 3.00 off 15.50, total 13.75, change 0.25 (cash covers it), receipt R-000003', N'1|R-000003|13.75|0.25',
    (SELECT CONCAT(Result, N'|', ReceiptNumber, N'|', Total, N'|', ChangeDue) FROM #s); SELECT @sale3 = SaleId FROM #s; DELETE FROM #s;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale 3: the discount is shared 1.94 and 1.06 (sum 3.00) and the lines add up to the total 13.75', N'1.94|1.06|3.00|13.75',
    (SELECT CONCAT((SELECT DiscountAmount FROM Parish.StoreSaleLine WHERE SaleId = @sale3 AND ItemId = @itA), N'|', (SELECT DiscountAmount FROM Parish.StoreSaleLine WHERE SaleId = @sale3 AND ItemId = @itB), N'|', SUM(DiscountAmount), N'|', SUM(LineTotal)) FROM Parish.StoreSaleLine WHERE SaleId = @sale3);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale 3: the check reference is kept, two payments, the note is kept', N'CHK-1001|2|Parish fair',
    (SELECT CONCAT((SELECT Reference FROM Parish.StoreSalePayment WHERE SaleId = @sale3 AND Method = 3), N'|', (SELECT COUNT(1) FROM Parish.StoreSalePayment WHERE SaleId = @sale3), N'|', (SELECT Notes FROM Parish.StoreSale WHERE Id = @sale3)));

-- Refused sales (each leaves no receipt number, no stock change)
DELETE FROM @lines; INSERT INTO @lines (ItemId, Quantity) VALUES (@itB, 5);
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 100.00);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: 5 Holy Cards with 1 in stock: -23 with the item, the stock is unchanged', CONCAT(N'-23|', @itB, N'|1'), (SELECT CONCAT(Result, N'|', FailedItemId, N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itB)) FROM #s); DELETE FROM #s;
DELETE FROM @lines; INSERT INTO @lines (ItemId, Quantity) VALUES (@itC, 1);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: an item with no price cannot be sold: -24 with the item', CONCAT(N'-24|', @itC), (SELECT CONCAT(Result, N'|', FailedItemId) FROM #s); DELETE FROM #s;
DELETE FROM @lines; INSERT INTO @lines (ItemId, Quantity) VALUES (@itD, 1);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: an archived item cannot be sold: -24', CONCAT(N'-24|', @itD), (SELECT CONCAT(Result, N'|', FailedItemId) FROM #s); DELETE FROM #s;
DELETE FROM @lines; INSERT INTO @lines (ItemId, Quantity) VALUES (@itO, 1);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: an item of another parish cannot be sold: -24', CONCAT(N'-24|', @itO), (SELECT CONCAT(Result, N'|', FailedItemId) FROM #s); DELETE FROM #s;
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @Lines = @none, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: no lines: -28', N'-28', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
DELETE FROM @lines; INSERT INTO @lines (ItemId, Quantity) VALUES (@itA, 0);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: a quantity of 0: -11', N'-11', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
DELETE FROM @lines; INSERT INTO @lines (ItemId, Quantity) VALUES (@itA, 1);
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (7, 11.00);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: payment method 7: -27', N'-27', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 0.00);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: a payment of 0.00: -11', N'-11', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (1, 10.00);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: 10.00 paid for a total of 11.00: -22', N'-22', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount) VALUES (2, 20.00);
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: 20.00 on a card for a total of 11.00 (change with no cash): -22', N'-22', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount, Reference) VALUES (2, 11.00, N'4111 1111 1111 1111');
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: a reference that is a card number: -30', N'-30', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount, Reference) VALUES (2, 11.00, N'APPR-4471');
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @MemberId = 999999999, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: a member that does not exist: 0', N'0', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p2, @UserId = @u, @RoleId = 1, @MemberId = @m1, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale: a member of another parish: 0', N'0', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'refused sales: nothing was taken (3 sales, 3 receipts, Wooden Rosary 16, Holy Card 1, sequence at 3)', N'3|16|1|3',
    (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StoreSale WHERE ParishId = @p), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itB), N'|', (SELECT LastNumber FROM Parish.StoreNumberSequence WHERE ParishId = @p AND SequenceType = 1)));

-- Sale 4: a member; the customer name is copied from the member
DELETE FROM @pay; INSERT INTO @pay (Method, Amount, Reference) VALUES (4, 11.00, N'Gift voucher 12');
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @MemberId = @m1, @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sale 4: a sale to a member: receipt R-000004 (the refused sales used no number), customer name copied from the member', CONCAT(N'1|R-000004|Mary Member|', @m1),
    (SELECT CONCAT(s.Result, N'|', s.ReceiptNumber, N'|', sa.CustomerName, N'|', sa.MemberId) FROM #s AS s INNER JOIN Parish.StoreSale AS sa ON sa.Id = s.SaleId); SELECT @sale4 = SaleId FROM #s; DELETE FROM #s;

-- Items (5) and members (6) of the New Sale
INSERT INTO #it EXEC Parish.usp_StoreSale_Manage @ActionId = 5, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'items 5: the sellable items only (Holy Card 1 and Wooden Rosary 15: not the one with no price, the archived one or the other parish''s), the ones in stock first, by name', N'Holy Card|1|Wooden Rosary|15|2',
    (SELECT CONCAT(MIN(CASE WHEN rn = 1 THEN Name END), N'|', MIN(CASE WHEN rn = 1 THEN Quantity END), N'|', MIN(CASE WHEN rn = 2 THEN Name END), N'|', MIN(CASE WHEN rn = 2 THEN Quantity END), N'|', COUNT(1)) FROM (SELECT Name, Quantity, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS rn FROM #it) AS t); DELETE FROM #it;
INSERT INTO #it EXEC Parish.usp_StoreSale_Manage @ActionId = 5, @ParishId = @p, @Search = N'wood';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'items 5, search "wood": only the Wooden Rosary, price 10.00', N'1|Wooden Rosary|10.00', (SELECT CONCAT(COUNT(1), N'|', MIN(Name), N'|', MIN(Price)) FROM #it); DELETE FROM #it;
INSERT INTO #mb EXEC Parish.usp_StoreSale_Manage @ActionId = 6, @ParishId = @p, @Search = N'mar';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'members 6, search "mar": Mary Member only', N'1|Mary Member', (SELECT CONCAT(COUNT(1), N'|', MIN(FullName)) FROM #mb); DELETE FROM #mb;
INSERT INTO #mb EXEC Parish.usp_StoreSale_Manage @ActionId = 6, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'members 6: both members of the parish', N'2', (SELECT CAST(COUNT(1) AS nvarchar(10)) FROM #mb); DELETE FROM #mb;
INSERT INTO #mb EXEC Parish.usp_StoreSale_Manage @ActionId = 6, @ParishId = @p2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'members 6: none for the other parish', N'0', (SELECT CAST(COUNT(1) AS nvarchar(10)) FROM #mb); DELETE FROM #mb;

-- Returns. Sale 1: line A total 22.00 (2 units), line B total 6.05. One unit of A restocked: refund 11.00
DELETE FROM @rl; INSERT INTO @rl (SaleLineId, Quantity, Restock) VALUES (@la, 1, 1);
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = N'Wrong Item', @RefundMethod = 1, @IdempotencyKey = N'ret-1', @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return 1: one rosary restocked: refund 11.00, RT-000001', N'1|RT-000001|11.00|0', (SELECT CONCAT(Result, N'|', ReturnNumber, N'|', RefundAmount, N'|', Replayed) FROM #rt);
SELECT @ret1 = ReturnId FROM #rt; DELETE FROM #rt;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return 1: stock 15 to 16 with a Return movement (type 7, reference RT-000001), the sale is Partially Returned (2), the line shows 1 returned and 11.00 refunded', N'16|1|RT-000001|2|1|11.00',
    (SELECT CONCAT((SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA), N'|', (SELECT COUNT(1) FROM Parish.StoreStockMovement WHERE MovementType = 7 AND ItemId = @itA), N'|', (SELECT MAX(Reference) FROM Parish.StoreStockMovement WHERE MovementType = 7 AND ItemId = @itA), N'|',
                   (SELECT Status FROM Parish.StoreSale WHERE Id = @sale1), N'|', (SELECT ReturnedQuantity FROM Parish.StoreSaleLine WHERE Id = @la), N'|', (SELECT RefundedAmount FROM Parish.StoreSaleLine WHERE Id = @la)));
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = N'Wrong Item', @RefundMethod = 1, @IdempotencyKey = N'ret-1', @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return 1 again: the same key answers the first return (replay), stock still 16', CONCAT(N'1|', @ret1, N'|1|16'), (SELECT CONCAT(Result, N'|', ReturnId, N'|', Replayed, N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA)) FROM #rt); DELETE FROM #rt;
DELETE FROM @rl; INSERT INTO @rl (SaleLineId, Quantity, Restock) VALUES (@la, 2, 1);
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = N'Wrong Item', @RefundMethod = 1, @IdempotencyKey = N'ret-1', @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return 1 key with other lines: -29', N'-29', CAST(Result AS nvarchar(10)) FROM #rt; DELETE FROM #rt;
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = N'Wrong Item', @RefundMethod = 1, @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return: 2 units of a line that has 1 left: -26 with the line', CONCAT(N'-26|', @la), (SELECT CONCAT(Result, N'|', FailedLineId) FROM #rt); DELETE FROM #rt;
DELETE FROM @rl; INSERT INTO @rl (SaleLineId, Quantity, Restock) VALUES (@la, 1, 1);
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = NULL, @RefundMethod = 1, @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return: no reason: -13', N'-13', CAST(Result AS nvarchar(10)) FROM #rt; DELETE FROM #rt;
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = N'x', @RefundMethod = 9, @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return: refund method 9: -27', N'-27', CAST(Result AS nvarchar(10)) FROM #rt; DELETE FROM #rt;
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = N'x', @RefundMethod = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return: no lines: -28', N'-28', CAST(Result AS nvarchar(10)) FROM #rt; DELETE FROM #rt;
DELETE FROM @rl; INSERT INTO @rl (SaleLineId, Quantity, Restock) VALUES (@la, 0, 1);
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = N'x', @RefundMethod = 1, @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return: a quantity of 0: -11', N'-11', CAST(Result AS nvarchar(10)) FROM #rt; DELETE FROM #rt;
DELETE FROM @rl; INSERT INTO @rl (SaleLineId, Quantity, Restock) VALUES (@ls2, 1, 1);
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = N'x', @RefundMethod = 1, @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return: a line of another sale: 0 with the line', CONCAT(N'0|', @ls2), (SELECT CONCAT(Result, N'|', FailedLineId) FROM #rt); DELETE FROM #rt;
DELETE FROM @rl; INSERT INTO @rl (SaleLineId, Quantity, Restock) VALUES (@la, 1, 1);
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p2, @UserId = @u, @SaleId = @sale1, @Reason = N'x', @RefundMethod = 1, @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return: the sale of another parish: 0', N'0', CAST(Result AS nvarchar(10)) FROM #rt; DELETE FROM #rt;

-- Return 2: the last rosary damaged (no restock) and the holy card restocked: refunds 11.00 (what is left of 22.00) and 6.05
DELETE FROM @rl; INSERT INTO @rl (SaleLineId, Quantity, Restock) VALUES (@la, 1, 0), (@lb, 1, 1);
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = N'Damaged In Transit', @RefundMethod = 2, @Notes = N'Approved by the pastor', @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return 2: the rest of the sale: refund 17.05 by card, RT-000002 (the refused returns used no number)', N'1|RT-000002|17.05|0', (SELECT CONCAT(Result, N'|', ReturnNumber, N'|', RefundAmount, N'|', Replayed) FROM #rt);
SELECT @ret2 = ReturnId FROM #rt; DELETE FROM #rt;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return 2: the damaged rosary is not restocked (16), the holy card is (1 to 2), the sale is Fully Returned (3), the rosary line refunded exactly 22.00 in all', N'16|2|3|22.00|2',
    (SELECT CONCAT((SELECT Quantity FROM Parish.StoreItem WHERE Id = @itA), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @itB), N'|', (SELECT Status FROM Parish.StoreSale WHERE Id = @sale1), N'|', (SELECT RefundedAmount FROM Parish.StoreSaleLine WHERE Id = @la), N'|', (SELECT COUNT(1) FROM Parish.StoreReturnLine WHERE ReturnId = @ret2)));
DELETE FROM @rl; INSERT INTO @rl (SaleLineId, Quantity, Restock) VALUES (@la, 1, 1);
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @sale1, @Reason = N'Again', @RefundMethod = 1, @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return: a sale that is fully returned cannot be returned again: -26', N'-26', CAST(Result AS nvarchar(10)) FROM #rt; DELETE FROM #rt;

-- The summary of this month (4): 4 sales, 2 returns
INSERT INTO #sum EXEC Parish.usp_StoreSale_Manage @ActionId = 4, @ParishId = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'summary 4: 4 sales, subtotal 61.00, discounts 3.50, tax 5.75, total 63.25, 2 returns of 28.05, net 35.20', N'4|61.00|3.50|5.75|63.25|2|28.05|35.20',
    (SELECT CONCAT(SalesCount, N'|', GrossSales, N'|', Discounts, N'|', Tax, N'|', TotalSales, N'|', ReturnsCount, N'|', ReturnsTotal, N'|', NetSales) FROM #sum); DELETE FROM #sum;
INSERT INTO #sum EXEC Parish.usp_StoreSale_Manage @ActionId = 4, @ParishId = @p, @DateFrom = '2000-01-01', @DateTo = '2000-01-31';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'summary 4: a period with no sale is all zero', N'0|0.00|0|0.00', (SELECT CONCAT(SalesCount, N'|', TotalSales, N'|', ReturnsCount, N'|', NetSales) FROM #sum); DELETE FROM #sum;

-- The return period (-25) on a sale made 100 days ago (inserted directly: the procedure only makes sales of today); no limit when the period is NULL
INSERT INTO Parish.StoreSale (ParishId, ReceiptNumber, SaleDate, Subtotal, TaxRate, TaxAmount, Total, AmountPaid, ChangeDue, CreatedBy) VALUES (@p, N'R-OLD', DATEADD(DAY, -100, @today), 10.00, 0, 0, 10.00, 10.00, 0, @u);
SET @old = SCOPE_IDENTITY();
INSERT INTO Parish.StoreSaleLine (SaleId, ParishId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, TaxAmount, LineTotal) VALUES (@old, @p, @itA, N'Wooden Rosary', N'WR-1', 1, 10.00, 10.00, 0, 10.00);
SET @oldLine = SCOPE_IDENTITY();
DELETE FROM @rl; INSERT INTO @rl (SaleLineId, Quantity, Restock) VALUES (@oldLine, 1, 1);
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @old, @Reason = N'Late', @RefundMethod = 1, @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return: a sale 100 days old with the 30 day period: -25', N'-25', CAST(Result AS nvarchar(10)) FROM #rt; DELETE FROM #rt;
INSERT INTO #x EXEC Parish.usp_StoreSale_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @TaxRate = 10, @ReceiptPrefix = N'R', @ReceiptFooter = N'Thank You', @ReturnPeriodDays = NULL, @StaffMaxDiscountPercent = 10; DELETE FROM #x;
INSERT INTO #rt EXEC Parish.usp_StoreSale_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @SaleId = @old, @Reason = N'Late', @RefundMethod = 1, @ReturnLines = @rl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'return: the same sale with no limit (period NULL): refund 10.00, RT-000003', N'1|RT-000003|10.00', (SELECT CONCAT(Result, N'|', ReturnNumber, N'|', RefundAmount) FROM #rt); DELETE FROM #rt;

-- The unknown action fails with 50001 (checked below, after the rollback). The lists and reports print their result sets here.
SELECT N'get sale 2, by id: MUST be one header (R-000001, 25.50, tax 2.55, total 28.05, paid 30.00, change 1.95, status 3 Fully Returned, store name ZZ Sales Store, footer Thank You, RefundedTotal 28.05, CanReturn 0), 2 lines, 1 payment (Cash 30.00), 2 returns' AS Note;
EXEC Parish.usp_StoreSale_Manage @ActionId = 2, @ParishId = @p, @SaleId = @sale1;
SELECT N'get sale 2, by receipt number R-000003 in the other parish: MUST be no header, no lines, no payments, no returns' AS Note;
EXEC Parish.usp_StoreSale_Manage @ActionId = 2, @ParishId = @p2, @ReceiptNumber = N'R-000003';
SELECT N'history 3: MUST list the 5 sales newest first (R-000004, R-000003, R-000002, R-000001 of today, then R-OLD of 100 days back), TotalCount 5, with the item count, the payment methods and the status' AS Note;
EXEC Parish.usp_StoreSale_Manage @ActionId = 3, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
SELECT N'history 3, payment method 3 (Check) and search "R-0": MUST be R-000003 only (TotalCount 1)' AS Note;
EXEC Parish.usp_StoreSale_Manage @ActionId = 3, @ParishId = @p, @PaymentMethod = 3, @Search = N'R-0', @PageNumber = 1, @PageSize = 20;
SELECT N'history 3, member filter: MUST be R-000004 (Mary Member), TotalCount 1; sort total ascending MUST be R-OLD 10.00, R-000002 10.45, R-000004 11.00 (page of 3, TotalCount 5)' AS Note;
EXEC Parish.usp_StoreSale_Manage @ActionId = 3, @ParishId = @p, @MemberId = @m1, @PageNumber = 1, @PageSize = 20;
EXEC Parish.usp_StoreSale_Manage @ActionId = 3, @ParishId = @p, @SortBy = N'total', @SortDescending = 0, @PageNumber = 1, @PageSize = 3;
SELECT N'history 3, status 3 (Fully Returned): MUST be R-000001 and R-OLD (the late return took its only unit), TotalCount 2' AS Note;
EXEC Parish.usp_StoreSale_Manage @ActionId = 3, @ParishId = @p, @SaleStatus = 3, @PageNumber = 1, @PageSize = 20;
SELECT N'returns 8: MUST list RT-000003, RT-000002, RT-000001 (newest first), TotalCount 3, RefundTotal 38.05' AS Note;
EXEC Parish.usp_StoreSale_Manage @ActionId = 8, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
SELECT N'returns 8, search "RT-000002": MUST be that return only, 17.05 by Card' AS Note;
EXEC Parish.usp_StoreSale_Manage @ActionId = 8, @ParishId = @p, @Search = N'RT-000002', @PageNumber = 1, @PageSize = 20;
SELECT N'get return 9 (return 2): MUST be one header (RT-000002, R-000001, Damaged In Transit, Card, 17.05, Approved by the pastor) and 2 lines (Wooden Rosary 1 refund 11.00 no restock, Holy Card 1 refund 6.05 restock)' AS Note;
EXEC Parish.usp_StoreSale_Manage @ActionId = 9, @ParishId = @p, @ReturnId = @ret2;
SELECT N'report daily 12: MUST be one day (today): 4 sales, subtotal 61.00, discount 3.50, tax 5.75, total 63.25, 3 returns of 38.05 (the late return is dated today), net 25.20; TotalCount 1; the totals row the same' AS Note;
EXEC Parish.usp_StoreSale_Manage @ActionId = 12, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
SELECT N'report items 13: MUST list Holy Card (sold 2, returned 1, net 1, gross 10.93, refunded 6.05, net 4.88) and Wooden Rosary (sold 5, returned 3, net 2, gross 52.32, refunded 32.00, net 20.32), TotalCount 2, totals 7 sold, 4 returned, 63.25, 38.05, 25.20' AS Note;
EXEC Parish.usp_StoreSale_Manage @ActionId = 13, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
SELECT N'report payments 14: MUST be four rows. Cash received 30.00 + 10.00 - 1.95 - 0.25 = 37.80 (2 payments), Card 10.45 (1), Check 4.00 (1), Other 11.00 (1); refunds Cash 21.00 (11.00 + 10.00, 2), Card 17.05 (1), Check 0, Other 0; totals received 63.25, refunds 38.05, net 25.20' AS Note;
EXEC Parish.usp_StoreSale_Manage @ActionId = 14, @ParishId = @p;

-- The results are kept in a table variable, which a rollback does not undo. (The immutability of the tables is checked in the batch after the unknown ActionId check below.)
DECLARE @t TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(300), Expected nvarchar(200), Actual nvarchar(200));
INSERT INTO @t (CaseName, Expected, Actual) SELECT CaseName, Expected, Actual FROM @r ORDER BY Seq;

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

SELECT t.Seq, t.CaseName, t.Expected, t.Actual, CASE WHEN t.Expected = t.Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @t AS t ORDER BY t.Seq;
SELECT COUNT(1) AS LeftoverTestDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Sales Test%';
GO

-- After the rollback: an unknown ActionId fails
BEGIN TRY
    EXEC Parish.usp_StoreSale_Manage @ActionId = 99, @ParishId = 1;
    SELECT N'unknown ActionId: FAIL (no error)' AS Result;
END TRY
BEGIN CATCH
    SELECT CASE WHEN ERROR_NUMBER() = 50001 THEN N'unknown ActionId: Pass' ELSE N'unknown ActionId: FAIL' END AS Result;
END CATCH
GO

-- The immutability of the sales tables: an error raised by a trigger dooms the transaction, so every case runs in its own transaction with its own minimal rows (a temporary diocese and parish,
-- one item, a sale with a line and a payment, a return with a line), rolled back after the case. The results are kept in a table variable.
SET NOCOUNT ON;
SET XACT_ABORT OFF;
DECLARE @cases TABLE (N int IDENTITY (1, 1), CaseName nvarchar(200), Statement nvarchar(400), Expected int);
INSERT INTO @cases (CaseName, Statement, Expected) VALUES
    (N'an UPDATE of the notes of a sale fails with the trigger error 50022', N'UPDATE Parish.StoreSale SET Notes = N''x''', 50022),
    (N'a DELETE of a sale fails with the trigger error 50021', N'DELETE FROM Parish.StoreSale', 50021),
    (N'an UPDATE of the quantity of a sale line fails with the trigger error 50024', N'UPDATE Parish.StoreSaleLine SET Quantity = 1, ItemName = N''x''', 50024),
    (N'a DELETE of a sale line fails with the trigger error 50023', N'DELETE FROM Parish.StoreSaleLine', 50023),
    (N'an UPDATE of a payment fails with the trigger error 50025', N'UPDATE Parish.StoreSalePayment SET Reference = N''x''', 50025),
    (N'a DELETE of a payment fails with the trigger error 50025', N'DELETE FROM Parish.StoreSalePayment', 50025),
    (N'an UPDATE of a return fails with the trigger error 50026', N'UPDATE Parish.StoreReturn SET Notes = N''x''', 50026),
    (N'a DELETE of a return fails with the trigger error 50026', N'DELETE FROM Parish.StoreReturn', 50026),
    (N'an UPDATE of a return line fails with the trigger error 50027', N'UPDATE Parish.StoreReturnLine SET Restock = 0', 50027),
    (N'a DELETE of a return line fails with the trigger error 50027', N'DELETE FROM Parish.StoreReturnLine', 50027),
    (N'the allowed update (the returned quantity and the refunded amount of a sale line, the status of a sale) succeeds', N'UPDATE Parish.StoreSale SET Status = 2; UPDATE Parish.StoreSaleLine SET ReturnedQuantity = 0, RefundedAmount = 0', 0),
    (N'a purge session may delete the sale tables in order (SESSION_CONTEXT StoreLedgerPurge = 1)', N'EXEC sp_set_session_context N''StoreLedgerPurge'', 1; DELETE FROM Parish.StoreReturnLine; DELETE FROM Parish.StoreReturn; DELETE FROM Parish.StoreSalePayment; DELETE FROM Parish.StoreSaleLine; DELETE FROM Parish.StoreSale; EXEC sp_set_session_context N''StoreLedgerPurge'', 0', 0);
DECLARE @out TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(300), Expected nvarchar(200), Actual nvarchar(200));
DECLARE @n int = 1, @max int = (SELECT COUNT(1) FROM @cases), @stmt nvarchar(400), @name nvarchar(200), @exp int, @err int, @d int, @p int, @cat int, @item int, @sale bigint, @line bigint, @ret bigint;
WHILE @n <= @max
BEGIN
    SELECT @name = CaseName, @stmt = Statement, @exp = Expected FROM @cases WHERE N = @n;
    BEGIN TRANSACTION;
    INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Sales Test Immutable', NULL); SET @d = SCOPE_IDENTITY();
    INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
    VALUES (@d, N'ZSIP', N'ZZ Sales Immutable Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zz.test', 0); SET @p = SCOPE_IDENTITY();
    INSERT INTO Parish.StoreCategory (ParishId, Name) VALUES (@p, N'Rosaries'); SET @cat = SCOPE_IDENTITY();
    INSERT INTO Parish.StoreItem (ParishId, CategoryId, Name, Quantity, Price) VALUES (@p, @cat, N'Rosary', 5, 10.00); SET @item = SCOPE_IDENTITY();
    INSERT INTO Parish.StoreSale (ParishId, ReceiptNumber, SaleDate, Subtotal, TaxRate, TaxAmount, Total, AmountPaid, ChangeDue) VALUES (@p, N'R-000001', CAST(SYSUTCDATETIME() AS date), 10.00, 0, 0, 10.00, 10.00, 0); SET @sale = SCOPE_IDENTITY();
    INSERT INTO Parish.StoreSaleLine (SaleId, ParishId, ItemId, ItemName, Quantity, UnitPrice, LineSubtotal, TaxAmount, LineTotal) VALUES (@sale, @p, @item, N'Rosary', 1, 10.00, 10.00, 0, 10.00); SET @line = SCOPE_IDENTITY();
    INSERT INTO Parish.StoreSalePayment (SaleId, ParishId, Method, Amount) VALUES (@sale, @p, 1, 10.00);
    INSERT INTO Parish.StoreReturn (ParishId, SaleId, ReturnNumber, ReturnDate, Reason, RefundMethod, RefundAmount) VALUES (@p, @sale, N'RT-000001', CAST(SYSUTCDATETIME() AS date), N'Test', 1, 10.00); SET @ret = SCOPE_IDENTITY();
    INSERT INTO Parish.StoreReturnLine (ReturnId, ParishId, SaleLineId, ItemId, Quantity, RefundAmount, Restock) VALUES (@ret, @p, @line, @item, 1, 10.00, 1);
    SET @err = 0;
    BEGIN TRY EXEC (@stmt); END TRY BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH
    IF @name LIKE N'a purge session%' AND @err = 0 AND EXISTS (SELECT 1 FROM Parish.StoreSale WHERE ParishId = @p) SET @err = -1;
    INSERT INTO @out (CaseName, Expected, Actual) VALUES (N'immutable: ' + @name, CAST(@exp AS nvarchar(20)), CAST(@err AS nvarchar(20)));
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    SET @n += 1;
END;
SELECT o.Seq, o.CaseName, o.Expected, o.Actual, CASE WHEN o.Expected = o.Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @out AS o ORDER BY o.Seq;
SELECT COUNT(1) AS LeftoverTestDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Sales Test%';
GO
