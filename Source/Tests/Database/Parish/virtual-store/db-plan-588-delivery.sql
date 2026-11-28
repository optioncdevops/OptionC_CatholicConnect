-- Plan check of scripts 588 to 592 (rule 0.28): the delivery procedures of the Virtual Store on realistic volume. One parish with 100,000 orders over 400 days (half of them delivery orders with their address row
-- and 20 zones, spread over every status; 8,000 open pickup or delivery orders hold a reservation; 25,000 receipts for completed or delivered orders; a parish store takes a few thousand orders a year:
-- this is the stress case) is inserted in ONE transaction that is rolled back at the end, so nothing is left behind. The elapsed milliseconds of every call are printed at the end; the logical reads come
-- from SET STATISTICS IO. Read the actual plans (Include Actual Execution Plan in SSMS, or SET STATISTICS XML ON) for: no scan of Parish.StoreOrder for a queue page (IX_StoreOrder_Delivery, UX_StoreOrder_Number,
-- IX_StoreDelivery_Recipient), the cards on IX_StoreOrder_Delivery, the zone in-use counts on IX_StoreOrder_Zone, the expiry job on the filtered index IX_StoreOrder_Expiry, no implicit-conversion warning.
-- A page should answer in well under 200 ms.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-plan-588-delivery.sql      (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @d int, @p int, @cat int, @u int, @items int, @fam int, @members int, @firstMember int;
INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Delivery Plan Diocese', NULL); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZDPLN', N'ZZ Delivery Plan Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'plan@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.delivery.plan@test.local', 0x01, N'Plan', N'User', 1);
SET @u = SCOPE_IDENTITY();
INSERT INTO Parish.StoreCategory (ParishId, Name, CreatedBy) VALUES (@p, N'Plan Category', @u); SET @cat = SCOPE_IDENTITY();
INSERT INTO Parish.StoreSetting (ParishId, IsEnabled, StoreName, Currency) VALUES (@p, 1, N'Plan Store', N'USD');
INSERT INTO Parish.StoreOrderSetting (ParishId, OrderingEnabled, ReservationHours, MaxOpenOrdersPerMember, MaxLinesPerOrder) VALUES (@p, 1, 48, 50, 30);
-- the store is online only: online payment on with a ready merchant account (fictional key), so the placing below is the real one (payment mode 2)
INSERT INTO Parish.StorePaymentSetting (ParishId, OnlinePaymentEnabled, AllowPayAtPickup, PaymentHoldMinutes) VALUES (@p, 1, 0, 30);
INSERT INTO Parish.StorePaymentAccount (ParishId, ProviderOrganizationId, OrgKeyEncrypted, IsActive, IsCardEnabled) VALUES (@p, 1, ENCRYPTBYPASSPHRASE(N'zz-plan-only-passphrase-zz-plan-only-passphrase', N'zz-plan-key'), 1, 1);
INSERT INTO Parish.StoreDeliverySetting (ParishId, DeliveryEnabled, AllowCashOnDelivery, DeliveryNote) VALUES (@p, 1, 1, N'Plan');

;WITH n AS (SELECT TOP (300) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects)
INSERT INTO Parish.StoreItem (ParishId, CategoryId, Name, Code, Quantity, UnitId, Price, PublishStatus, CreatedBy)
SELECT @p, @cat, CONCAT(N'Plan Item ', k), CONCAT(N'P', k), 99999, 1, CAST(1 + k % 50 AS decimal(9, 2)), 2, @u FROM n;
SELECT @items = MIN(Id) FROM Parish.StoreItem WHERE ParishId = @p;

-- 20 zones with a 3-character prefix each (900 to 919), flat fee 5.00
;WITH n AS (SELECT TOP (20) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects)
INSERT INTO Parish.StoreDeliveryZone (ParishId, Name, ZipPrefixes, Fee, FreeAbove, IsActive, CreatedBy) SELECT @p, CONCAT(N'Plan Zone ', k), CAST(899 + k AS nvarchar(10)), 5.00, CASE WHEN k % 2 = 0 THEN 100.00 END, 1, @u FROM n;

INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p, N'ZDPF', N'ZZ Plan Family', N'1', N'zz.dplan.f@test.local', N'1', N'T', N'1', 1);
SET @fam = SCOPE_IDENTITY();
-- 2,000 members (the first one is the user of the plan: the shop calls are made as that member)
;WITH n AS (SELECT TOP (2000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
SELECT @p, @fam, CASE WHEN k = 1 THEN @u END, CONCAT(N'ZM', k), CONCAT(N'First', k % 300), CONCAT(N'Last', k), '1980-01-01', 0, 1, 1, N'5550101', 1 FROM n;
SELECT @firstMember = MIN(Id), @members = COUNT(1) FROM Parish.Member WHERE ParishId = @p;

-- 100,000 orders over 400 days. Even k: delivery order (status by k % 10: 0 New, 1 Confirmed, 2 Packed, 3 Shipped, 4 Out For Delivery, 5 Delivered, 6 Delivery Failed, 7 Returned To Parish, 8 Cancelled, 9 Delivered)
-- with the fee 5.00 and a zone; odd k: pickup order (k % 50 in 1 to 7 open: statuses 1 to 4, half of them past their hold; the others completed or cancelled)
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO Parish.StoreOrder (ParishId, OrderNumber, MemberId, Status, FulfilmentType, Subtotal, TaxRate, TaxAmount, DeliveryFee, ZoneId, Total, Currency, ExpiresAt, CancelSource, CreatedAt, UpdatedAt)
SELECT @p, CONCAT(N'O-', RIGHT(CONCAT(N'000000', k), 6)), @firstMember + (k % @members),
       CASE WHEN k % 2 = 0 THEN CAST(CHOOSE(k % 10 + 1, 1, 2, 3, 7, 8, 9, 10, 11, 6, 9) AS tinyint)
            WHEN k % 50 IN (1, 3, 5, 7) THEN CAST(1 + (k % 50) / 2 AS tinyint) WHEN k % 4 = 1 THEN CAST(5 AS tinyint) ELSE CAST(6 AS tinyint) END,
       CASE WHEN k % 2 = 0 THEN 2 ELSE 1 END,
       CAST(10 + k % 50 AS decimal(18, 2)), 10, CAST((10 + k % 50) / 10.0 AS decimal(18, 2)), CASE WHEN k % 2 = 0 THEN 5.00 ELSE 0 END,
       CASE WHEN k % 2 = 0 THEN (SELECT MIN(Id) + (k % 20) FROM Parish.StoreDeliveryZone WHERE ParishId = @p) END,
       CAST((10 + k % 50) + (10 + k % 50) / 10.0 AS decimal(18, 2)) + CASE WHEN k % 2 = 0 THEN 5.00 ELSE 0 END, N'USD',
       CASE WHEN k % 10 IN (0, 1, 2) AND k % 2 = 0 THEN DATEADD(HOUR, 1 + k % 47, SYSUTCDATETIME())
            WHEN k % 50 IN (1, 3, 5, 7) AND k % 100 < 50 THEN DATEADD(HOUR, -(1 + k % 40), SYSUTCDATETIME()) WHEN k % 50 IN (1, 3, 5, 7) THEN DATEADD(HOUR, 1 + k % 47, SYSUTCDATETIME())
            ELSE DATEADD(DAY, -(k % 400), SYSUTCDATETIME()) END,
       CASE WHEN (k % 2 = 0 AND k % 10 = 8) OR (k % 2 = 1 AND k % 50 NOT IN (1, 3, 5, 7) AND k % 4 <> 1) THEN 1 END, DATEADD(DAY, -(k % 400), SYSUTCDATETIME()), DATEADD(DAY, -(k % 400), SYSUTCDATETIME())
FROM n;

INSERT INTO Parish.StoreDelivery (OrderId, ParishId, RecipientName, Phone, AddressLine1, City, State, Zip, Carrier, TrackingNumber, ShippedAt, DeliveredAt, CreatedAt)
SELECT o.Id, @p, CONCAT(N'Recipient ', o.Id % 997, N' Last', o.Id), N'5550101', N'1 Plan Street', N'Plan City', N'CA', CONCAT(CAST(900 + o.Id % 20 AS nvarchar(10)), N'01'),
       CASE WHEN o.Status >= 7 THEN N'Plan Carrier' END, CASE WHEN o.Status >= 7 THEN CONCAT(N'TRK', o.Id) END, CASE WHEN o.Status >= 7 THEN o.UpdatedAt END, CASE WHEN o.Status = 9 THEN o.UpdatedAt END, o.CreatedAt
FROM Parish.StoreOrder AS o WHERE o.ParishId = @p AND o.FulfilmentType = 2;

INSERT INTO Parish.StoreOrderLine (OrderId, ParishId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, TaxAmount, LineTotal)
SELECT o.Id, @p, @items + (o.Id % 300), N'Plan Item', N'P', 1, o.Subtotal, o.Subtotal, o.TaxAmount, o.Subtotal + o.TaxAmount FROM Parish.StoreOrder AS o WHERE o.ParishId = @p;
INSERT INTO Parish.StoreReservation (ParishId, OrderId, OrderLineId, ItemId, Quantity, Status, ExpiresAt)
SELECT @p, o.Id, l.Id, l.ItemId, 1, 1, o.ExpiresAt FROM Parish.StoreOrder AS o INNER JOIN Parish.StoreOrderLine AS l ON l.OrderId = o.Id WHERE o.ParishId = @p AND o.Status IN (1, 2, 3, 4);
INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedAt)
SELECT o.Id, @p, NULL, 1, N'Order Placed', o.CreatedAt FROM Parish.StoreOrder AS o WHERE o.ParishId = @p;
INSERT INTO Parish.StoreDeliveryHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedAt)
SELECT o.Id, @p, NULL, 1, N'Order Placed', o.CreatedAt FROM Parish.StoreOrder AS o WHERE o.ParishId = @p AND o.FulfilmentType = 2;
INSERT INTO Parish.StoreDeliveryHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedAt)
SELECT o.Id, @p, 1, o.Status, NULL, o.UpdatedAt FROM Parish.StoreOrder AS o WHERE o.ParishId = @p AND o.FulfilmentType = 2 AND o.Status > 1;

-- receipts for the completed pickup orders and the delivered delivery orders (a line and a cash payment each)
INSERT INTO Parish.StoreSale (ParishId, ReceiptNumber, SaleDate, MemberId, CustomerName, Subtotal, TaxRate, TaxAmount, Total, AmountPaid, ChangeDue, Currency, Status, CreatedBy, CreatedAt, OrderId)
SELECT @p, CONCAT(N'R-', RIGHT(CONCAT(N'000000', ROW_NUMBER() OVER (ORDER BY o.Id)), 6)), CAST(o.CreatedAt AS date), o.MemberId, N'Plan Member', o.Subtotal + o.DeliveryFee, o.TaxRate, o.TaxAmount, o.Total, o.Total, 0, N'USD', 1, @u, o.CreatedAt, o.Id
FROM Parish.StoreOrder AS o WHERE o.ParishId = @p AND o.Status IN (5, 9);
INSERT INTO Parish.StoreSaleLine (SaleId, ParishId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, TaxAmount, LineTotal)
SELECT s.Id, @p, @items + (s.Id % 300), N'Plan Item', N'P', 1, s.Subtotal, s.Subtotal, s.TaxAmount, s.Total FROM Parish.StoreSale AS s WHERE s.ParishId = @p;
INSERT INTO Parish.StoreSalePayment (SaleId, ParishId, Method, Amount) SELECT s.Id, @p, 1, s.Total FROM Parish.StoreSale AS s WHERE s.ParishId = @p;
UPDATE o SET SaleId = s.Id FROM Parish.StoreOrder AS o INNER JOIN Parish.StoreSale AS s ON s.OrderId = o.Id WHERE o.ParishId = @p;

INSERT INTO Parish.StoreNumberSequence (ParishId, SequenceType, LastNumber) VALUES (@p, 1, 50000), (@p, 3, 100000);
UPDATE STATISTICS Parish.StoreOrder; UPDATE STATISTICS Parish.StoreOrderLine; UPDATE STATISTICS Parish.StoreReservation; UPDATE STATISTICS Parish.StoreOrderStatusHistory; UPDATE STATISTICS Parish.StoreDelivery;
UPDATE STATISTICS Parish.StoreDeliveryHistory; UPDATE STATISTICS Parish.StoreDeliveryZone; UPDATE STATISTICS Parish.StoreSale; UPDATE STATISTICS Parish.StoreSaleLine; UPDATE STATISTICS Parish.Member;

DECLARE @t0 datetime2(3);
DECLARE @times TABLE (Seq int IDENTITY (1, 1), Call nvarchar(160), Ms int);
DECLARE @pay Parish.StoreSalePaymentType, @nodam Parish.StoreDeliveryDamagedType;
DECLARE @z1 int = (SELECT MIN(Id) FROM Parish.StoreDeliveryZone WHERE ParishId = @p);
DECLARE @mid bigint = (SELECT MIN(Id) + 50000 FROM Parish.StoreOrder WHERE ParishId = @p AND FulfilmentType = 2);
DECLARE @myDel bigint = (SELECT TOP (1) Id FROM Parish.StoreOrder WHERE ParishId = @p AND MemberId = @firstMember AND FulfilmentType = 2 ORDER BY Id DESC);
DECLARE @anyNew bigint = (SELECT TOP (1) Id FROM Parish.StoreOrder WHERE ParishId = @p AND FulfilmentType = 2 AND Status = 1 AND ExpiresAt > SYSUTCDATETIME() ORDER BY Id DESC);
DECLARE @anyPacked bigint = (SELECT TOP (1) Id FROM Parish.StoreOrder WHERE ParishId = @p AND FulfilmentType = 2 AND Status = 3 AND ExpiresAt > SYSUTCDATETIME() ORDER BY Id DESC);
DECLARE @anyShipped bigint = (SELECT TOP (1) Id FROM Parish.StoreOrder WHERE ParishId = @p AND FulfilmentType = 2 AND Status = 7 ORDER BY Id DESC);
DECLARE @anyOut bigint = (SELECT TOP (1) Id FROM Parish.StoreOrder WHERE ParishId = @p AND FulfilmentType = 2 AND Status = 8 ORDER BY Id DESC);
DECLARE @anyFailed bigint = (SELECT TOP (1) Id FROM Parish.StoreOrder WHERE ParishId = @p AND FulfilmentType = 2 AND Status = 10 ORDER BY Id DESC);
DECLARE @anyFailed2 bigint = (SELECT TOP (1) Id FROM Parish.StoreOrder WHERE ParishId = @p AND FulfilmentType = 2 AND Status = 10 AND Id < @anyFailed ORDER BY Id DESC);
DECLARE @anyShipped2 bigint = (SELECT TOP (1) Id FROM Parish.StoreOrder WHERE ParishId = @p AND FulfilmentType = 2 AND Status = 7 AND Id < @anyShipped ORDER BY Id DESC);

SET STATISTICS IO ON;

SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 1, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 1 zones list (20 zones, open orders counted per zone)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 1, @ParishId = @p, @IsActive = 1, @Search = N'Plan Zone 1', @SortBy = N'fee', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 1 zones list, search and sort by fee', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 2, @ParishId = @p, @ZoneId = @z1;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 2 get one zone', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Plan New Zone', @ZipPrefixes = N'990, 991, 992', @Fee = 3.00;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 3 save a new zone (prefix overlap check against 20 zones)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Name = N'Plan Overlap Zone', @ZipPrefixes = N'900', @Fee = 3.00;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 3 save a zone with an overlapping prefix (-43)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
DECLARE @newZone int = (SELECT Id FROM Parish.StoreDeliveryZone WHERE ParishId = @p AND Name = N'Plan New Zone');
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @ZoneId = @z1;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 4 delete a zone in use (-44, IX_StoreOrder_Zone)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @ZoneId = @newZone;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 4 delete an unused zone', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));

SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 5, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 5 queue, page 1, newest first, with the cards', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 5, @ParishId = @p, @PageNumber = 1250, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 5 queue, deep page 1250', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 5, @ParishId = @p, @OrderStatus = 8, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 5 queue, status Out For Delivery', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 5, @ParishId = @p, @OrderStatus = 9, @ZoneId = @z1, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 5 queue, status Delivered in one zone', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 5, @ParishId = @p, @DateFrom = '2026-11-01', @DateTo = '2026-11-30', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 5 queue, one month', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 5, @ParishId = @p, @Search = N'Recipient 12', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 5 queue, recipient name prefix search', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 5, @ParishId = @p, @Search = N'O-0999', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 5 queue, order number prefix search', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 5, @ParishId = @p, @SortBy = N'status', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 5 queue, sorted by status', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 6, @ParishId = @p, @OrderId = @mid;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 6 get one delivery', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));

SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @anyNew;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 7 pack', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @OrderId = @anyPacked, @Carrier = N'Plan Carrier', @TrackingNumber = N'TRK-PLAN';
INSERT INTO @times (Call, Ms) VALUES (N'delivery 8 ship (stock deducted) with 100,000 orders in the table', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderId = @anyShipped;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 9 out for delivery', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
INSERT INTO @pay (Method, Amount) VALUES (1, 1000.00);
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @OrderId = @anyOut, @IdempotencyKey = N'plan-delivered-1', @Payments = @pay;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 10 delivered (sale and receipt) with 100,000 orders and 25,000 receipts', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @OrderId = @anyShipped2, @Reason = N'Plan';
INSERT INTO @times (Call, Ms) VALUES (N'delivery 11 delivery failed', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreDelivery_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @OrderId = @anyFailed, @Damaged = @nodam;
INSERT INTO @times (Call, Ms) VALUES (N'delivery 12 return to the parish (stock put back)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));

SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 1, @ParishId = @p, @UserId = @u;
INSERT INTO @times (Call, Ms) VALUES (N'shop 1 options (with the delivery setting)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ItemId = @items, @Quantity = 2;
INSERT INTO @times (Call, Ms) VALUES (N'shop 3 save a cart line', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @Zip = N'90512';
INSERT INTO @times (Call, Ms) VALUES (N'shop 12 fee for a ZIP (zone by the longest prefix of 20 zones)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 13, @ParishId = @p, @UserId = @u;
INSERT INTO @times (Call, Ms) VALUES (N'shop 13 zones for the member', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @IdempotencyKey = N'plan-delivery-order-1', @PaymentMode = 2, @FulfilmentType = 2, @RecipientName = N'Plan User', @Phone = N'555-0101', @AddressLine1 = N'1 Plan Street', @City = N'Plan City', @State = N'CA', @Zip = N'90512';
INSERT INTO @times (Call, Ms) VALUES (N'shop 5 place a delivery order with 100,000 orders in the table', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'shop 6 my orders, page 1', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @myDel;
INSERT INTO @times (Call, Ms) VALUES (N'shop 7 my delivery order (header, lines, history, delivery block)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));

SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'office 1 orders list, page 1 (with the city and ZIP)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 2, @ParishId = @p, @OrderId = @mid;
INSERT INTO @times (Call, Ms) VALUES (N'office 2 get one order', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 3, @ParishId = @p;
INSERT INTO @times (Call, Ms) VALUES (N'office 3 cards (with the delivery statuses)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 8, @ParishId = @p;
INSERT INTO @times (Call, Ms) VALUES (N'office 8 get the order settings (with the delivery setting)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 48, @MaxOpenOrdersPerMember = 50, @MaxLinesPerOrder = 30, @DeliveryEnabled = 1, @AllowCashOnDelivery = 1, @DeliveryNote = N'Plan';
INSERT INTO @times (Call, Ms) VALUES (N'office 9 save the order settings (with the delivery setting)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = NULL, @Batch = 1000;
INSERT INTO @times (Call, Ms) VALUES (N'office 10 expire, every parish, batch 1000 (shipped orders are not touched)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));

SET STATISTICS IO OFF;
SELECT Seq, Call, Ms FROM @times ORDER BY Seq;
SELECT COUNT(1) AS OrdersSeeded, SUM(CASE WHEN FulfilmentType = 2 THEN 1 ELSE 0 END) AS DeliveryOrders FROM Parish.StoreOrder WHERE ParishId = @p;

SET XACT_ABORT OFF;
IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
SELECT COUNT(1) AS LeftoverTestDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Delivery Plan%';
GO
