-- Plan check of scripts 583 to 585 (rule 0.28): the shop and order procedures of the Virtual Store on realistic volume. One parish with 100,000 orders over 400 days (8,000 of them open with a
-- reservation, the others completed or cancelled; 50,000 receipts linked to completed orders and 5,000 returns; a parish store takes a few thousand orders a year: this is the stress case) is
-- inserted in ONE transaction that is rolled back at the end, so nothing is left behind. The elapsed milliseconds of every call are printed at the end; the logical reads come from
-- SET STATISTICS IO. Read the actual plans (Include Actual Execution Plan in SSMS, or SET STATISTICS XML ON) for: no scan of Parish.StoreOrder for a filtered page (IX_StoreOrder_Queue,
-- IX_StoreOrder_Member, UX_StoreOrder_Number), the expiry job on the filtered index IX_StoreOrder_Expiry, no implicit-conversion warning. A page should answer in well under 200 ms.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-plan-583-orders.sql      (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @d int, @p int, @cat int, @u int, @items int, @fam int, @members int, @firstMember int;
INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Orders Plan Diocese', NULL); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZOPLN', N'ZZ Orders Plan Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'plan@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.orders.plan@test.local', 0x01, N'Plan', N'User', 1);
SET @u = SCOPE_IDENTITY();
INSERT INTO Parish.StoreCategory (ParishId, Name, CreatedBy) VALUES (@p, N'Plan Category', @u); SET @cat = SCOPE_IDENTITY();
INSERT INTO Parish.StoreSetting (ParishId, IsEnabled, StoreName, Currency) VALUES (@p, 1, N'Plan Store', N'USD');
INSERT INTO Parish.StoreOrderSetting (ParishId, OrderingEnabled, ReservationHours, MaxOpenOrdersPerMember, MaxLinesPerOrder) VALUES (@p, 1, 48, 50, 30);
-- the store is online only: online payment on with a ready merchant account (fictional key), so the placing below is the real one (payment mode 2)
INSERT INTO Parish.StorePaymentSetting (ParishId, OnlinePaymentEnabled, AllowPayAtPickup, PaymentHoldMinutes) VALUES (@p, 1, 0, 30);
INSERT INTO Parish.StorePaymentAccount (ParishId, ProviderOrganizationId, OrgKeyEncrypted, IsActive, IsCardEnabled) VALUES (@p, 1, ENCRYPTBYPASSPHRASE(N'zz-plan-only-passphrase-zz-plan-only-passphrase', N'zz-plan-key'), 1, 1);

;WITH n AS (SELECT TOP (300) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects)
INSERT INTO Parish.StoreItem (ParishId, CategoryId, Name, Code, Quantity, UnitId, Price, PublishStatus, CreatedBy)
SELECT @p, @cat, CONCAT(N'Plan Item ', k), CONCAT(N'P', k), 99999, 1, CAST(1 + k % 50 AS decimal(9, 2)), 2, @u FROM n;
SELECT @items = MIN(Id) FROM Parish.StoreItem WHERE ParishId = @p;

INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p, N'ZOPF', N'ZZ Plan Family', N'1', N'zz.plan.f@test.local', N'1', N'T', N'1', 1);
SET @fam = SCOPE_IDENTITY();
-- 2,000 members (the first one is the user of the plan: the shop calls are made as that member)
;WITH n AS (SELECT TOP (2000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
SELECT @p, @fam, CASE WHEN k = 1 THEN @u END, CONCAT(N'ZM', k), CONCAT(N'First', k % 300), CONCAT(N'Last', k), '1980-01-01', 0, 1, 1, N'5550101', 1 FROM n;
SELECT @firstMember = MIN(Id), @members = COUNT(1) FROM Parish.Member WHERE ParishId = @p;

-- 100,000 orders over 400 days: k % 50 in 0 to 3 are open (statuses 1 to 4, half of them past their hold), the others completed (even) or cancelled (odd)
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO Parish.StoreOrder (ParishId, OrderNumber, MemberId, Status, FulfilmentType, Subtotal, TaxRate, TaxAmount, Total, Currency, ExpiresAt, CancelSource, CreatedAt, UpdatedAt)
SELECT @p, CONCAT(N'O-', RIGHT(CONCAT(N'000000', k), 6)), @firstMember + (k % @members),
       CASE WHEN k % 50 < 4 THEN CAST(1 + k % 50 AS tinyint) WHEN k % 2 = 0 THEN CAST(5 AS tinyint) ELSE CAST(6 AS tinyint) END, 1,
       CAST(10 + k % 50 AS decimal(18, 2)), 10, CAST((10 + k % 50) / 10.0 AS decimal(18, 2)), CAST((10 + k % 50) + (10 + k % 50) / 10.0 AS decimal(18, 2)), N'USD',
       CASE WHEN k % 50 < 4 AND k % 100 < 50 THEN DATEADD(HOUR, -(1 + k % 40), SYSUTCDATETIME()) WHEN k % 50 < 4 THEN DATEADD(HOUR, 1 + k % 47, SYSUTCDATETIME()) ELSE DATEADD(DAY, -(k % 400), SYSUTCDATETIME()) END,
       CASE WHEN k % 50 >= 4 AND k % 2 = 1 THEN 1 END, DATEADD(DAY, -(k % 400), SYSUTCDATETIME()), DATEADD(DAY, -(k % 400), SYSUTCDATETIME())
FROM n;

INSERT INTO Parish.StoreOrderLine (OrderId, ParishId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, TaxAmount, LineTotal)
SELECT o.Id, @p, @items + (o.Id % 300), N'Plan Item', N'P', 1, o.Subtotal, o.Subtotal, o.TaxAmount, o.Total FROM Parish.StoreOrder AS o WHERE o.ParishId = @p;
INSERT INTO Parish.StoreReservation (ParishId, OrderId, OrderLineId, ItemId, Quantity, Status, ExpiresAt)
SELECT @p, o.Id, l.Id, l.ItemId, 1, 1, o.ExpiresAt FROM Parish.StoreOrder AS o INNER JOIN Parish.StoreOrderLine AS l ON l.OrderId = o.Id WHERE o.ParishId = @p AND o.Status IN (1, 2, 3, 4);
INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedAt)
SELECT o.Id, @p, NULL, 1, N'Order Placed', o.CreatedAt FROM Parish.StoreOrder AS o WHERE o.ParishId = @p;
INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedAt)
SELECT o.Id, @p, 1, o.Status, NULL, o.UpdatedAt FROM Parish.StoreOrder AS o WHERE o.ParishId = @p AND o.Status IN (2, 3, 4, 5, 6);

-- 50,000 receipts linked to the completed orders (a line and a cash payment each) and 5,000 returns of the first of them
INSERT INTO Parish.StoreSale (ParishId, ReceiptNumber, SaleDate, MemberId, CustomerName, Subtotal, TaxRate, TaxAmount, Total, AmountPaid, ChangeDue, Currency, Status, CreatedBy, CreatedAt, OrderId)
SELECT @p, CONCAT(N'R-', RIGHT(CONCAT(N'000000', ROW_NUMBER() OVER (ORDER BY o.Id)), 6)), CAST(o.CreatedAt AS date), o.MemberId, N'Plan Member', o.Subtotal, o.TaxRate, o.TaxAmount, o.Total, o.Total, 0, N'USD', 1, @u, o.CreatedAt, o.Id
FROM Parish.StoreOrder AS o WHERE o.ParishId = @p AND o.Status = 5;
INSERT INTO Parish.StoreSaleLine (SaleId, ParishId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, TaxAmount, LineTotal)
SELECT s.Id, @p, @items + (s.Id % 300), N'Plan Item', N'P', 1, s.Subtotal, s.Subtotal, s.TaxAmount, s.Total FROM Parish.StoreSale AS s WHERE s.ParishId = @p;
INSERT INTO Parish.StoreSalePayment (SaleId, ParishId, Method, Amount) SELECT s.Id, @p, 1, s.Total FROM Parish.StoreSale AS s WHERE s.ParishId = @p;
;WITH r AS (SELECT TOP (5000) s.Id AS SaleId, s.SaleDate, s.Total, ROW_NUMBER() OVER (ORDER BY s.Id) AS k FROM Parish.StoreSale AS s WHERE s.ParishId = @p ORDER BY s.Id)
INSERT INTO Parish.StoreReturn (ParishId, SaleId, ReturnNumber, ReturnDate, Reason, RefundMethod, RefundAmount, CreatedBy)
SELECT @p, SaleId, CONCAT(N'RT-', RIGHT(CONCAT(N'000000', k), 6)), SaleDate, N'Plan', 1, Total, @u FROM r;
INSERT INTO Parish.StoreReturnLine (ReturnId, ParishId, SaleLineId, ItemId, Quantity, RefundAmount, Restock)
SELECT r.Id, @p, l.Id, l.ItemId, 1, r.RefundAmount, 1 FROM Parish.StoreReturn AS r INNER JOIN Parish.StoreSaleLine AS l ON l.SaleId = r.SaleId WHERE r.ParishId = @p;

INSERT INTO Parish.StoreNumberSequence (ParishId, SequenceType, LastNumber) VALUES (@p, 1, 50000), (@p, 2, 5000), (@p, 3, 100000);
UPDATE STATISTICS Parish.StoreOrder; UPDATE STATISTICS Parish.StoreOrderLine; UPDATE STATISTICS Parish.StoreReservation; UPDATE STATISTICS Parish.StoreOrderStatusHistory;
UPDATE STATISTICS Parish.StoreSale; UPDATE STATISTICS Parish.StoreSaleLine; UPDATE STATISTICS Parish.StoreReturn; UPDATE STATISTICS Parish.Member;

DECLARE @t0 datetime2(3);
DECLARE @times TABLE (Seq int IDENTITY (1, 1), Call nvarchar(160), Ms int);
DECLARE @pay Parish.StoreSalePaymentType;
DECLARE @mid bigint = (SELECT MIN(Id) + 50000 FROM Parish.StoreOrder WHERE ParishId = @p);
DECLARE @mySale bigint = (SELECT TOP (1) Id FROM Parish.StoreSale WHERE ParishId = @p AND MemberId = @firstMember ORDER BY Id DESC);
DECLARE @myOpen bigint = (SELECT TOP (1) Id FROM Parish.StoreOrder WHERE ParishId = @p AND MemberId = @firstMember AND Status IN (1, 2) ORDER BY Id DESC);
DECLARE @openAny bigint = (SELECT TOP (1) Id FROM Parish.StoreOrder WHERE ParishId = @p AND Status = 2 AND ExpiresAt > SYSUTCDATETIME() ORDER BY Id DESC);
DECLARE @readyAny bigint = (SELECT TOP (1) Id FROM Parish.StoreOrder WHERE ParishId = @p AND Status = 4 AND ExpiresAt > SYSUTCDATETIME() ORDER BY Id DESC);

SET STATISTICS IO ON;

SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 1, @ParishId = @p, @UserId = @u;
INSERT INTO @times (Call, Ms) VALUES (N'shop 1 options (open orders count of the member)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 2, @ParishId = @p, @UserId = @u;
INSERT INTO @times (Call, Ms) VALUES (N'shop 2 cart (empty)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ItemId = @items, @Quantity = 2;
INSERT INTO @times (Call, Ms) VALUES (N'shop 3 save a cart line', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 2, @ParishId = @p, @UserId = @u;
INSERT INTO @times (Call, Ms) VALUES (N'shop 2 cart (1 line)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @IdempotencyKey = N'plan-order-1', @PaymentMode = 2;
INSERT INTO @times (Call, Ms) VALUES (N'shop 5 place an order with 100,000 orders in the table', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'shop 6 my orders, page 1 (the member has 50 orders)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @OrderStatus = 5, @SortBy = N'total', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'shop 6 my orders, Completed, sorted by total', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @Search = N'O-0500', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'shop 6 my orders, order number prefix search', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @myOpen;
INSERT INTO @times (Call, Ms) VALUES (N'shop 7 my order (header, lines, history)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'shop 9 my receipts, page 1', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @SaleId = @mySale;
INSERT INTO @times (Call, Ms) VALUES (N'shop 10 my receipt', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'shop 11 my returns, page 1', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));

SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'office 1 orders list, page 1, newest first', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @PageNumber = 2500, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'office 1 orders list, deep page 2500', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @OrderStatus = 2, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'office 1 orders list, status Confirmed', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @OrderStatus = 5, @DateFrom = '2026-11-01', @DateTo = '2026-11-30', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'office 1 orders list, Completed in one month', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @Search = N'O-0999', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'office 1 orders list, order number prefix search', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @Search = N'Last12', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'office 1 orders list, member last name prefix search', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @ExpiringHours = 48, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'office 1 orders list, expiring within 48 hours', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @SortBy = N'total', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'office 1 orders list, sorted by total', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 2, @ParishId = @p, @OrderId = @mid;
INSERT INTO @times (Call, Ms) VALUES (N'office 2 get one order', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 3, @ParishId = @p;
INSERT INTO @times (Call, Ms) VALUES (N'office 3 cards', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @openAny, @ToStatus = 3;
INSERT INTO @times (Call, Ms) VALUES (N'office 4 change the status', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
INSERT INTO @pay (Method, Amount) VALUES (1, 1000.00);
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @readyAny, @IdempotencyKey = N'plan-complete-1', @Payments = @pay;
INSERT INTO @times (Call, Ms) VALUES (N'office 5 complete an order with 100,000 orders and 50,000 receipts in the tables', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @OrderId = @myOpen, @Reason = N'Plan';
INSERT INTO @times (Call, Ms) VALUES (N'office 6 cancel an order', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = NULL, @Batch = 200;
INSERT INTO @times (Call, Ms) VALUES (N'office 10 expire, every parish, batch 200 (about 4,000 orders are past their hold)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = NULL, @Batch = 1000;
INSERT INTO @times (Call, Ms) VALUES (N'office 10 expire, every parish, batch 1000', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));

SET STATISTICS IO OFF;
SELECT Seq, Call, Ms FROM @times ORDER BY Seq;
SELECT COUNT(1) AS OrdersSeeded FROM Parish.StoreOrder WHERE ParishId = @p;

SET XACT_ABORT OFF;
IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
SELECT COUNT(1) AS LeftoverTestDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Orders Plan%';
GO
