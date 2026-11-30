-- Plan check of scripts 594 to 597 (rule 0.28): the payment procedures of the Virtual Store on realistic volume. One parish with 100,000 orders over 400 days (70 percent paid online or awaiting payment, so
-- about 93,000 payment attempts, 100,000 gateway events, 10,000 refunds and their history; 5,000 awaiting orders are past their hold, 2,000 of them with a Created or Redirected attempt whose page ended and
-- 300 with a Processing attempt; 25,000 receipts) is inserted in ONE transaction that is rolled back at the end, so nothing is left behind. The elapsed milliseconds of every call are printed at the end; the
-- logical reads come from SET STATISTICS IO. Read the actual plans (Include Actual Execution Plan in SSMS, or SET STATISTICS XML ON) for: no scan of Parish.StorePaymentAttempt for a queue page
-- (IX_StorePaymentAttempt_Parish, _Queue, UX_StorePaymentAttempt_Number, IX_StoreOrder UX_StoreOrder_Number), the cards on the narrow queue index, the job on IX_StorePaymentAttempt_Open and _Processing,
-- the event duplicate check on UX_StorePaymentEvent_Event, the refund lists on IX_StorePaymentRefund_*, the order expiry job on the filtered IX_StoreOrder_Expiry (now with the status 12), no
-- implicit-conversion warning. A page should answer in well under 100 ms.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-plan-594-payment.sql      (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @d int, @p int, @cat int, @u int, @items int, @fam int, @members int, @firstMember int;
INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Payment Plan Diocese', NULL); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZPPLN', N'ZZ Payment Plan Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'plan@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.payment.plan@test.local', 0x01, N'Plan', N'User', 1);
SET @u = SCOPE_IDENTITY();
INSERT INTO Parish.StoreCategory (ParishId, Name, CreatedBy) VALUES (@p, N'Plan Category', @u); SET @cat = SCOPE_IDENTITY();
INSERT INTO Parish.StoreSetting (ParishId, IsEnabled, StoreName, Currency) VALUES (@p, 1, N'Plan Store', N'USD');
INSERT INTO Parish.StoreOrderSetting (ParishId, OrderingEnabled, ReservationHours, MaxOpenOrdersPerMember, MaxLinesPerOrder) VALUES (@p, 1, 48, 50, 30);
INSERT INTO Parish.StorePaymentSetting (ParishId, OnlinePaymentEnabled, AllowPayAtPickup, PaymentHoldMinutes) VALUES (@p, 1, 0, 30);
INSERT INTO Parish.StorePaymentAccount (ParishId, ProviderOrganizationId, OrgKeyEncrypted, IsActive, IsCardEnabled) VALUES (@p, 1, ENCRYPTBYPASSPHRASE(N'zz-plan-only-passphrase-zz-plan-only-passphrase', N'zz-plan-key'), 1, 1);

;WITH n AS (SELECT TOP (300) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects)
INSERT INTO Parish.StoreItem (ParishId, CategoryId, Name, Code, Quantity, UnitId, Price, PublishStatus, CreatedBy)
SELECT @p, @cat, CONCAT(N'Plan Item ', k), CONCAT(N'P', k), 99999, 1, CAST(1 + k % 50 AS decimal(9, 2)), 2, @u FROM n;
SELECT @items = MIN(Id) FROM Parish.StoreItem WHERE ParishId = @p;

INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p, N'ZPPF', N'ZZ Plan Family', N'1', N'zz.ppay.f@test.local', N'1', N'T', N'1', 1);
SET @fam = SCOPE_IDENTITY();
-- 2,000 members (the first one is the user of the plan: the shop calls are made as that member)
;WITH n AS (SELECT TOP (2000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, Email, BloodGroupId)
SELECT @p, @fam, CASE WHEN k = 1 THEN @u END, CONCAT(N'ZM', k), CONCAT(N'First', k % 300), CONCAT(N'Last', k), '1980-01-01', 0, 1, 1, N'5550101', N'plan@zz.test', 1 FROM n;
SELECT @firstMember = MIN(Id), @members = COUNT(1) FROM Parish.Member WHERE ParishId = @p;

-- 100,000 orders over 400 days, by k % 10: 0 awaiting payment (half still held, half past the hold), 1 and 2 paid New, 3 paid Confirmed, 4 paid Completed (with receipt), 5 Cancelled, 6 pickup order paid at hand-over
-- Completed, 7 New paid at hand-over, 8 awaiting payment past its hold, 9 paid Ready For Pickup
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO Parish.StoreOrder (ParishId, OrderNumber, MemberId, Status, FulfilmentType, PaymentMode, PaymentStatus, PaidAt, PaidAmount, Subtotal, TaxRate, TaxAmount, DeliveryFee, Total, Currency, ExpiresAt, CancelSource, CreatedAt, UpdatedAt)
SELECT @p, CONCAT(N'O-', RIGHT(CONCAT(N'000000', k), 6)), @firstMember + (k % @members),
       CAST(CHOOSE(k % 10 + 1, 12, 1, 1, 2, 5, 6, 5, 1, 12, 4) AS tinyint), 1,
       CASE WHEN k % 10 IN (6, 7) THEN 1 ELSE 2 END,
       CASE WHEN k % 10 IN (0, 8) THEN 1 WHEN k % 10 IN (6, 7, 5) THEN 0 ELSE 2 END,
       CASE WHEN k % 10 IN (1, 2, 3, 4, 9) THEN DATEADD(DAY, -(k % 400), SYSUTCDATETIME()) END,
       CASE WHEN k % 10 IN (1, 2, 3, 4, 9) THEN CAST((10 + k % 50) + (10 + k % 50) / 10.0 AS decimal(18, 2)) ELSE 0 END,
       CAST(10 + k % 50 AS decimal(18, 2)), 10, CAST((10 + k % 50) / 10.0 AS decimal(18, 2)), 0, CAST((10 + k % 50) + (10 + k % 50) / 10.0 AS decimal(18, 2)), N'USD',
       CASE WHEN k % 10 IN (1, 2, 3, 4, 9) THEN CAST('2999-12-31' AS datetime2(3))
            WHEN k % 10 = 0 AND k % 100 < 50 THEN DATEADD(MINUTE, 1 + k % 29, SYSUTCDATETIME())
            WHEN k % 10 IN (0, 8) THEN DATEADD(MINUTE, -(1 + k % 600), SYSUTCDATETIME())
            WHEN k % 10 = 7 THEN DATEADD(HOUR, 1 + k % 47, SYSUTCDATETIME())
            ELSE DATEADD(DAY, -(k % 400), SYSUTCDATETIME()) END,
       CASE WHEN k % 10 = 5 THEN 1 END, DATEADD(DAY, -(k % 400), SYSUTCDATETIME()), DATEADD(DAY, -(k % 400), SYSUTCDATETIME())
FROM n;

INSERT INTO Parish.StoreOrderLine (OrderId, ParishId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, TaxAmount, LineTotal)
SELECT o.Id, @p, @items + (o.Id % 300), N'Plan Item', N'P', 1, o.Subtotal, o.Subtotal, o.TaxAmount, o.Subtotal + o.TaxAmount FROM Parish.StoreOrder AS o WHERE o.ParishId = @p;
INSERT INTO Parish.StoreReservation (ParishId, OrderId, OrderLineId, ItemId, Quantity, Status, ExpiresAt)
SELECT @p, o.Id, l.Id, l.ItemId, 1, 1, o.ExpiresAt FROM Parish.StoreOrder AS o INNER JOIN Parish.StoreOrderLine AS l ON l.OrderId = o.Id WHERE o.ParishId = @p AND o.Status IN (1, 2, 3, 4, 12);
INSERT INTO Parish.StoreOrderStatusHistory (OrderId, ParishId, FromStatus, ToStatus, Note, ChangedAt)
SELECT o.Id, @p, NULL, CASE WHEN o.PaymentMode = 2 THEN 12 ELSE 1 END, N'Order Placed', o.CreatedAt FROM Parish.StoreOrder AS o WHERE o.ParishId = @p;

-- the attempts: one for every online order (status by the order), plus a second, failed or cancelled one for a third of them
;WITH oo AS (SELECT o.Id, o.Status, o.PaymentStatus, o.MemberId, o.Total, o.CreatedAt, ROW_NUMBER() OVER (ORDER BY o.Id) AS rn FROM Parish.StoreOrder AS o WHERE o.ParishId = @p AND o.PaymentMode = 2)
INSERT INTO Parish.StorePaymentAttempt (ParishId, OrderId, MemberId, PaymentNumber, Amount, Currency, Status, GatewayReference, FailureCode, IdempotencyKey, PageExpiresAt, CreatedBy, CreatedAt, UpdatedAt, PaidAt)
SELECT @p, oo.Id, oo.MemberId, CONCAT(N'PA-', RIGHT(CONCAT(N'000000', oo.rn), 6)), oo.Total, N'USD',
       CASE WHEN oo.PaymentStatus = 2 THEN CAST(4 AS tinyint) WHEN oo.Status = 6 THEN CAST(6 AS tinyint) WHEN oo.rn % 40 = 0 THEN CAST(3 AS tinyint) WHEN oo.rn % 2 = 0 THEN CAST(2 AS tinyint) ELSE CAST(1 AS tinyint) END,
       CASE WHEN oo.PaymentStatus = 2 OR oo.rn % 40 = 0 THEN CONCAT(N'TR-', oo.rn) END, NULL, CONCAT(N'plan-', oo.Id),
       CASE WHEN oo.PaymentStatus = 1 AND oo.rn % 3 = 0 THEN DATEADD(MINUTE, -10, SYSUTCDATETIME()) ELSE DATEADD(MINUTE, 20, oo.CreatedAt) END,
       @u, oo.CreatedAt, CASE WHEN oo.rn % 40 = 0 AND oo.PaymentStatus = 1 THEN DATEADD(MINUTE, -90, SYSUTCDATETIME()) ELSE oo.CreatedAt END, CASE WHEN oo.PaymentStatus = 2 THEN oo.CreatedAt END
FROM oo;
INSERT INTO Parish.StorePaymentAttempt (ParishId, OrderId, MemberId, PaymentNumber, Amount, Currency, Status, FailureCode, IdempotencyKey, PageExpiresAt, CreatedBy, CreatedAt, UpdatedAt)
SELECT TOP (7000) @p, a.OrderId, a.MemberId, CONCAT(N'PB-', RIGHT(CONCAT(N'000000', a.Id), 6)), a.Amount, N'USD', CASE WHEN a.Id % 2 = 0 THEN CAST(5 AS tinyint) ELSE CAST(6 AS tinyint) END, CASE WHEN a.Id % 2 = 0 THEN CAST(1 AS tinyint) END,
       CONCAT(N'plan-b-', a.OrderId), a.CreatedAt, @u, a.CreatedAt, a.CreatedAt
FROM Parish.StorePaymentAttempt AS a WHERE a.ParishId = @p AND a.Status IN (4, 6) AND a.Id % 3 = 0;

INSERT INTO Parish.StorePaymentEvent (ParishId, AttemptId, GatewayReference, GatewayStatus, BodyHash, Outcome, ReceivedAt, LastReceivedAt)
SELECT @p, a.Id, a.GatewayReference, 1, HASHBYTES('SHA2_256', CONCAT(a.GatewayReference, N'-1')), 1, a.CreatedAt, a.CreatedAt FROM Parish.StorePaymentAttempt AS a WHERE a.ParishId = @p AND a.GatewayReference IS NOT NULL;
INSERT INTO Parish.StorePaymentEvent (ParishId, AttemptId, GatewayReference, GatewayStatus, BodyHash, Outcome, ReceivedAt, LastReceivedAt)
SELECT @p, a.Id, a.GatewayReference, 3, HASHBYTES('SHA2_256', CONCAT(a.GatewayReference, N'-3')), 1, a.CreatedAt, a.CreatedAt FROM Parish.StorePaymentAttempt AS a WHERE a.ParishId = @p AND a.Status = 4;
INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, FromStatus, ToStatus, Note, ChangedAt)
SELECT @p, a.Id, NULL, 1, N'Payment Started', a.CreatedAt FROM Parish.StorePaymentAttempt AS a WHERE a.ParishId = @p;
INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, FromStatus, ToStatus, Note, ChangedAt)
SELECT @p, a.Id, 1, a.Status, N'Plan', a.UpdatedAt FROM Parish.StorePaymentAttempt AS a WHERE a.ParishId = @p AND a.Status > 1;

-- 10,000 refunds on paid attempts (Requested, Sent, Done, Manual Pending)
INSERT INTO Parish.StorePaymentRefund (ParishId, AttemptId, OrderId, Amount, Reason, Kind, Status, IdempotencyKey, NextRetryAt, CreatedAt, UpdatedAt, DoneAt)
SELECT TOP (10000) @p, a.Id, a.OrderId, CAST(a.Amount / 2 AS decimal(18, 2)), N'Plan', 1, CAST(CHOOSE(a.Id % 4 + 1, 1, 2, 3, 5) AS tinyint), CONCAT(N'plan-r-', a.Id),
       CASE WHEN a.Id % 4 IN (0, 1) THEN DATEADD(MINUTE, CASE WHEN a.Id % 8 < 4 THEN -5 ELSE 60 END, SYSUTCDATETIME()) END, a.CreatedAt, a.CreatedAt, CASE WHEN a.Id % 4 = 2 THEN a.CreatedAt END
FROM Parish.StorePaymentAttempt AS a WHERE a.ParishId = @p AND a.Status = 4 ORDER BY a.Id;
INSERT INTO Parish.StorePaymentHistory (ParishId, AttemptId, RefundId, FromStatus, ToStatus, Note, ChangedAt)
SELECT @p, r.AttemptId, r.Id, NULL, r.Status, N'Refund Requested', r.CreatedAt FROM Parish.StorePaymentRefund AS r WHERE r.ParishId = @p;

-- receipts for the completed orders (a line and a cash or card payment each)
INSERT INTO Parish.StoreSale (ParishId, ReceiptNumber, SaleDate, MemberId, CustomerName, Subtotal, TaxRate, TaxAmount, Total, AmountPaid, ChangeDue, Currency, Status, CreatedBy, CreatedAt, OrderId)
SELECT @p, CONCAT(N'R-', RIGHT(CONCAT(N'000000', ROW_NUMBER() OVER (ORDER BY o.Id)), 6)), CAST(o.CreatedAt AS date), o.MemberId, N'Plan Member', o.Subtotal, o.TaxRate, o.TaxAmount, o.Total, o.Total, 0, N'USD', 1, @u, o.CreatedAt, o.Id
FROM Parish.StoreOrder AS o WHERE o.ParishId = @p AND o.Status = 5;
INSERT INTO Parish.StoreSaleLine (SaleId, ParishId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, TaxAmount, LineTotal)
SELECT s.Id, @p, @items + (s.Id % 300), N'Plan Item', N'P', 1, s.Subtotal, s.Subtotal, s.TaxAmount, s.Total FROM Parish.StoreSale AS s WHERE s.ParishId = @p;
INSERT INTO Parish.StoreSalePayment (SaleId, ParishId, Method, Amount, AttemptId)
SELECT s.Id, @p, 2, s.Total, a.Id FROM Parish.StoreSale AS s INNER JOIN Parish.StorePaymentAttempt AS a ON a.OrderId = s.OrderId AND a.Status = 4 WHERE s.ParishId = @p;
INSERT INTO Parish.StoreSalePayment (SaleId, ParishId, Method, Amount)
SELECT s.Id, @p, 1, s.Total FROM Parish.StoreSale AS s WHERE s.ParishId = @p AND NOT EXISTS (SELECT 1 FROM Parish.StoreSalePayment AS x WHERE x.SaleId = s.Id);
UPDATE o SET SaleId = s.Id FROM Parish.StoreOrder AS o INNER JOIN Parish.StoreSale AS s ON s.OrderId = o.Id WHERE o.ParishId = @p;

INSERT INTO Parish.StoreNumberSequence (ParishId, SequenceType, LastNumber) VALUES (@p, 1, 50000), (@p, 3, 100000), (@p, 4, 200000);
UPDATE STATISTICS Parish.StoreOrder; UPDATE STATISTICS Parish.StoreOrderLine; UPDATE STATISTICS Parish.StoreReservation; UPDATE STATISTICS Parish.StoreOrderStatusHistory; UPDATE STATISTICS Parish.StorePaymentAttempt;
UPDATE STATISTICS Parish.StorePaymentEvent; UPDATE STATISTICS Parish.StorePaymentRefund; UPDATE STATISTICS Parish.StorePaymentHistory; UPDATE STATISTICS Parish.StoreSale; UPDATE STATISTICS Parish.StoreSaleLine;
UPDATE STATISTICS Parish.StoreSalePayment; UPDATE STATISTICS Parish.Member;

DECLARE @t0 datetime2(3);
DECLARE @times TABLE (Seq int IDENTITY (1, 1), Call nvarchar(160), Ms int);
DECLARE @pay Parish.StoreSalePaymentType, @none Parish.StoreSalePaymentType;
DECLARE @pk nvarchar(200) = N'zz-plan-only-passphrase-zz-plan-only-passphrase';
DECLARE @myOrder bigint = (SELECT TOP (1) Id FROM Parish.StoreOrder WHERE ParishId = @p AND MemberId = @firstMember AND PaymentMode = 2 ORDER BY Id DESC);
DECLARE @myAwaiting bigint = (SELECT TOP (1) o.Id FROM Parish.StoreOrder AS o WHERE o.ParishId = @p AND o.MemberId = @firstMember AND o.Status = 12 AND o.ExpiresAt > SYSUTCDATETIME() ORDER BY o.Id DESC);
DECLARE @anyAwaiting bigint = (SELECT TOP (1) o.Id FROM Parish.StoreOrder AS o WHERE o.ParishId = @p AND o.Status = 12 AND o.ExpiresAt > SYSUTCDATETIME() AND NOT EXISTS (SELECT 1 FROM Parish.StorePaymentAttempt AS a WHERE a.OrderId = o.Id AND a.Status = 3) ORDER BY o.Id DESC);
DECLARE @anyAwaitingAttempt int = (SELECT TOP (1) a.Id FROM Parish.StorePaymentAttempt AS a WHERE a.OrderId = @anyAwaiting ORDER BY a.Id DESC);
DECLARE @paidAttempt int = (SELECT TOP (1) a.Id FROM Parish.StorePaymentAttempt AS a WHERE a.ParishId = @p AND a.Status = 4 ORDER BY a.Id DESC);
DECLARE @paidAttempt2 int = (SELECT TOP (1) a.Id FROM Parish.StorePaymentAttempt AS a WHERE a.ParishId = @p AND a.Status = 4 AND a.Id < @paidAttempt - 5000 AND NOT EXISTS (SELECT 1 FROM Parish.StorePaymentRefund AS r WHERE r.AttemptId = a.Id) ORDER BY a.Id DESC);
DECLARE @paidNewOrder bigint = (SELECT TOP (1) o.Id FROM Parish.StoreOrder AS o WHERE o.ParishId = @p AND o.Status = 1 AND o.PaymentStatus = 2 AND NOT EXISTS (SELECT 1 FROM Parish.StorePaymentRefund AS r WHERE r.OrderId = o.Id) ORDER BY o.Id DESC);
DECLARE @paidReadyOrder bigint = (SELECT TOP (1) o.Id FROM Parish.StoreOrder AS o WHERE o.ParishId = @p AND o.Status = 4 AND o.PaymentStatus = 2 ORDER BY o.Id DESC);
DECLARE @refundDue bigint = (SELECT TOP (1) r.Id FROM Parish.StorePaymentRefund AS r WHERE r.ParishId = @p AND r.Status IN (1, 2) ORDER BY r.Id DESC);
DECLARE @refundManual bigint = (SELECT TOP (1) r.Id FROM Parish.StorePaymentRefund AS r WHERE r.ParishId = @p AND r.Status = 5 ORDER BY r.Id DESC);
DECLARE @h binary(32) = HASHBYTES('SHA2_256', N'plan-body'), @h2 binary(32) = HASHBYTES('SHA2_256', N'plan-body-2');

SET STATISTICS IO ON;

SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 1, @ParishId = @p;
INSERT INTO @times (Call, Ms) VALUES (N'payment 1 settings and account status', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 8, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'payment 8 queue, first page (newest first) with the cards', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 8, @ParishId = @p, @PageNumber = 2500, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'payment 8 queue, page 2500 of 20', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 8, @ParishId = @p, @AttemptStatus = 4, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'payment 8 queue, filter Paid', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 8, @ParishId = @p, @AttemptStatus = 5, @DateFrom = '2026-01-01', @DateTo = '2026-12-31', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'payment 8 queue, filter Failed with a date range', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 8, @ParishId = @p, @Search = N'O-0500', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'payment 8 queue, search by order number prefix', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 8, @ParishId = @p, @Search = N'PA-0123', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'payment 8 queue, search by payment number prefix', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 8, @ParishId = @p, @Search = N'Last12', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'payment 8 queue, search by member name prefix', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 8, @ParishId = @p, @SortBy = N'amount', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'payment 8 queue, sort by amount (the worst case: every attempt of the parish)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 8, @ParishId = @p, @SortBy = N'status', @SortDescending = 0, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'payment 8 queue, sort by status', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 9, @ParishId = @p, @AttemptId = @paidAttempt;
INSERT INTO @times (Call, Ms) VALUES (N'payment 9 one payment (events, refunds, history)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 13, @ParishId = @p, @DateFrom = '2025-11-27', @DateTo = '2026-11-27';
INSERT INTO @times (Call, Ms) VALUES (N'payment 13 report, 365 days', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @myOrder;
INSERT INTO @times (Call, Ms) VALUES (N'payment 7 my payment status (the poll every 3 seconds)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 15, @ParishId = @p, @OrderId = @paidReadyOrder;
INSERT INTO @times (Call, Ms) VALUES (N'payment 15 refunds waiting for an order', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @myAwaiting, @IdempotencyKey = N'plan-start', @EncryptionKey = @pk;
INSERT INTO @times (Call, Ms) VALUES (N'payment 4 start an attempt (own awaiting order)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @anyAwaitingAttempt, @GatewayReference = N'TR-PLAN-1', @GatewayStatus = 1, @BodyHash = @h;
INSERT INTO @times (Call, Ms) VALUES (N'payment 6 callback Processing (the duplicate check against 100,000 events)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @anyAwaitingAttempt, @GatewayReference = N'TR-PLAN-1', @GatewayStatus = 1, @BodyHash = @h;
INSERT INTO @times (Call, Ms) VALUES (N'payment 6 the same callback again (already received)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 6, @AttemptId = @anyAwaitingAttempt, @GatewayReference = N'TR-PLAN-1', @GatewayStatus = 3, @BodyHash = @h2;
INSERT INTO @times (Call, Ms) VALUES (N'payment 6 callback Funded: the order becomes paid', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @OrderId = @paidNewOrder, @Reason = N'plan', @IdempotencyKey = N'plan-rq';
INSERT INTO @times (Call, Ms) VALUES (N'payment 11 request a refund (an order that is not cancelled: refused -36, the lookups only)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @RefundId = @refundDue, @RefundStatus = 2;
INSERT INTO @times (Call, Ms) VALUES (N'payment 12 record a refund result (Sent)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 14, @ParishId = @p, @UserId = @u, @RefundId = @refundManual, @GatewayRefundReference = N'MM-PLAN-1';
INSERT INTO @times (Call, Ms) VALUES (N'payment 14 mark a manual refund done', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 10, @ParishId = @p, @Batch = 200;
INSERT INTO @times (Call, Ms) VALUES (N'payment 10 job: expire stale attempts, batch 200, then the refunds due', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StorePayment_Manage @ActionId = 10, @ParishId = NULL, @Batch = 1000;
INSERT INTO @times (Call, Ms) VALUES (N'payment 10 job: every parish, batch 1000', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = @p, @Batch = 200;
INSERT INTO @times (Call, Ms) VALUES (N'order 10 expiry job incl. status 12 (Processing kept), batch 200', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 10, @ParishId = @p, @Batch = 1000;
INSERT INTO @times (Call, Ms) VALUES (N'order 10 expiry job incl. status 12, batch 1000', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'order 1 list, first page with the payment columns', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 1, @ParishId = @p, @OrderStatus = 12, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'order 1 list, filter Awaiting Payment (12)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 2, @ParishId = @p, @OrderId = @paidReadyOrder;
INSERT INTO @times (Call, Ms) VALUES (N'order 2 get a paid order (payment columns)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 3, @ParishId = @p;
INSERT INTO @times (Call, Ms) VALUES (N'order 3 cards', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreOrder_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @OrderId = @paidReadyOrder, @Reason = N'plan cancel of a paid order';
INSERT INTO @times (Call, Ms) VALUES (N'order 6 cancel a PAID order (releases, full refund requested)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 6, @ParishId = @p, @UserId = @u, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'shop 6 my orders (member with 50 orders)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @OrderId = @myOrder;
INSERT INTO @times (Call, Ms) VALUES (N'shop 7 my order with the payment block', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 14, @ParishId = @p, @UserId = @u;
INSERT INTO @times (Call, Ms) VALUES (N'shop 14 payment options', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ItemId = @items, @Quantity = 2;
INSERT INTO @times (Call, Ms) VALUES (N'shop 3 add a cart line', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @IdempotencyKey = N'plan-place', @PaymentMode = 2;
INSERT INTO @times (Call, Ms) VALUES (N'shop 5 place an online order (status 12, hold 30 minutes)', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));

SET STATISTICS IO OFF;
SELECT Seq, Call, Ms, CASE WHEN Ms <= 100 THEN N'ok' ELSE N'SLOW' END AS Under100ms FROM @times ORDER BY Seq;
GO

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
SELECT COUNT(1) AS LeftoverPlanDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Payment Plan%';
GO
