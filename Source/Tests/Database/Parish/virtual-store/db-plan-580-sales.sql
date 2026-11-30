-- Plan check of scripts 580 to 582 (rule 0.28): the sales procedure of the Virtual Store on realistic volume. One parish with 100,000 sales over 400 days (100,000 lines and payments, 10,000
-- returns; a parish store sells a few thousand a year: this is the stress case) is inserted in ONE transaction that is rolled back at the end, so nothing is left behind. The elapsed
-- milliseconds of every call are printed at the end; the logical reads come from SET STATISTICS IO. Read the actual plans (Include Actual Execution Plan in SSMS, or SET STATISTICS XML ON) for:
-- no scan of Parish.StoreSale for a filtered page (IX_StoreSale_Date, UX_StoreSale_Receipt), no implicit-conversion warning. A page should answer in well under 200 ms.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-plan-580-sales.sql      (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @d int, @p int, @cat int, @u int, @items int;
INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Sales Plan Diocese', NULL); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZSPLN', N'ZZ Sales Plan Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'plan@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.sales.plan@test.local', 0x01, N'Plan', N'User', 1);
SET @u = SCOPE_IDENTITY();
INSERT INTO Parish.StoreCategory (ParishId, Name, CreatedBy) VALUES (@p, N'Plan Category', @u); SET @cat = SCOPE_IDENTITY();
INSERT INTO Parish.StoreSetting (ParishId, IsEnabled, StoreName, Currency) VALUES (@p, 1, N'Plan Store', N'USD');

;WITH n AS (SELECT TOP (300) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects)
INSERT INTO Parish.StoreItem (ParishId, CategoryId, Name, Code, Quantity, UnitId, Price, PublishStatus, CreatedBy)
SELECT @p, @cat, CONCAT(N'Plan Item ', k), CONCAT(N'P', k), 99999, 1, CAST(1 + k % 50 AS decimal(9, 2)), 2, @u FROM n;
SELECT @items = MIN(Id) FROM Parish.StoreItem WHERE ParishId = @p;

-- 100,000 sales over 400 days, a subtotal of 10.00 to 59.00 with 10 percent tax
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO Parish.StoreSale (ParishId, ReceiptNumber, SaleDate, CustomerName, Subtotal, TaxRate, TaxAmount, Total, AmountPaid, ChangeDue, Currency, Status, CreatedBy)
SELECT @p, CONCAT(N'R-', RIGHT(CONCAT(N'000000', k), 6)), DATEADD(DAY, -(k % 400), CAST(SYSUTCDATETIME() AS date)), CASE WHEN k % 3 = 0 THEN CONCAT(N'Customer ', k % 5000) END,
       CAST(10 + k % 50 AS decimal(18, 2)), 10, CAST((10 + k % 50) / 10.0 AS decimal(18, 2)), CAST((10 + k % 50) + (10 + k % 50) / 10.0 AS decimal(18, 2)),
       CAST((10 + k % 50) + (10 + k % 50) / 10.0 AS decimal(18, 2)), 0, N'USD', 1, @u
FROM n;

INSERT INTO Parish.StoreSaleLine (SaleId, ParishId, ItemId, ItemName, ItemCode, Quantity, UnitPrice, LineSubtotal, TaxAmount, LineTotal)
SELECT s.Id, @p, @items + (s.Id % 300), N'Plan Item', N'P', 1, s.Subtotal, s.Subtotal, s.TaxAmount, s.Total FROM Parish.StoreSale AS s WHERE s.ParishId = @p;
INSERT INTO Parish.StoreSalePayment (SaleId, ParishId, Method, Amount)
SELECT s.Id, @p, CAST(1 + s.Id % 4 AS tinyint), s.Total FROM Parish.StoreSale AS s WHERE s.ParishId = @p;

-- 10,000 returns of the first 10,000 sales (their only line, restocked)
;WITH r AS (SELECT TOP (10000) s.Id AS SaleId, s.SaleDate, s.Total, ROW_NUMBER() OVER (ORDER BY s.Id) AS k FROM Parish.StoreSale AS s WHERE s.ParishId = @p ORDER BY s.Id)
INSERT INTO Parish.StoreReturn (ParishId, SaleId, ReturnNumber, ReturnDate, Reason, RefundMethod, RefundAmount, CreatedBy)
SELECT @p, SaleId, CONCAT(N'RT-', RIGHT(CONCAT(N'000000', k), 6)), SaleDate, N'Plan', CAST(1 + k % 4 AS tinyint), Total, @u FROM r;
INSERT INTO Parish.StoreReturnLine (ReturnId, ParishId, SaleLineId, ItemId, Quantity, RefundAmount, Restock)
SELECT r.Id, @p, l.Id, l.ItemId, 1, r.RefundAmount, 1 FROM Parish.StoreReturn AS r INNER JOIN Parish.StoreSaleLine AS l ON l.SaleId = r.SaleId WHERE r.ParishId = @p;

INSERT INTO Parish.StoreNumberSequence (ParishId, SequenceType, LastNumber) VALUES (@p, 1, 100000), (@p, 2, 10000);
UPDATE STATISTICS Parish.StoreSale; UPDATE STATISTICS Parish.StoreSaleLine; UPDATE STATISTICS Parish.StoreSalePayment; UPDATE STATISTICS Parish.StoreReturn; UPDATE STATISTICS Parish.StoreReturnLine;

DECLARE @t0 datetime2(3);
DECLARE @times TABLE (Seq int IDENTITY (1, 1), Call nvarchar(160), Ms int);
DECLARE @one Parish.StoreSaleLineType, @pay Parish.StoreSalePaymentType;
DECLARE @mid bigint = (SELECT MIN(Id) + 50000 FROM Parish.StoreSale WHERE ParishId = @p);

SET STATISTICS IO ON;

SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 3, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'3 history, page 1, newest first', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 3, @ParishId = @p, @PageNumber = 2500, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'3 history, deep page 2500', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 3, @ParishId = @p, @DateFrom = '2026-11-01', @DateTo = '2026-11-30', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'3 history, one month', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 3, @ParishId = @p, @Search = N'R-0999', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'3 history, receipt prefix search', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 3, @ParishId = @p, @PaymentMethod = 2, @SortBy = N'total', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'3 history, payment method Card, sorted by total', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 3, @ParishId = @p, @Search = N'Customer 12', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'3 history, customer name prefix search', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 2, @ParishId = @p, @SaleId = @mid;
INSERT INTO @times (Call, Ms) VALUES (N'2 get one sale by id', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 2, @ParishId = @p, @ReceiptNumber = N'R-050000';
INSERT INTO @times (Call, Ms) VALUES (N'2 get one sale by receipt number', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 4, @ParishId = @p;
INSERT INTO @times (Call, Ms) VALUES (N'4 summary, this month', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 4, @ParishId = @p, @DateFrom = '2025-01-01', @DateTo = '2026-12-31';
INSERT INTO @times (Call, Ms) VALUES (N'4 summary, the whole 400 days', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 5, @ParishId = @p, @Search = N'Plan Item 1';
INSERT INTO @times (Call, Ms) VALUES (N'5 items for the New Sale, search', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 8, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'8 returns list, page 1', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 8, @ParishId = @p, @Search = N'RT-0050', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'8 returns list, number prefix search', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 12, @ParishId = @p, @DateFrom = '2025-11-01', @DateTo = '2026-11-30', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'12 daily report, 366 days', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 13, @ParishId = @p, @DateFrom = '2025-11-01', @DateTo = '2026-11-30', @PageNumber = 1, @PageSize = 20;
INSERT INTO @times (Call, Ms) VALUES (N'13 item report, 366 days, 300 items', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 14, @ParishId = @p, @DateFrom = '2025-11-01', @DateTo = '2026-11-30';
INSERT INTO @times (Call, Ms) VALUES (N'14 payment summary, 366 days', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));

-- a new sale on top of the 100,000 (one line, cash)
INSERT INTO @one (ItemId, Quantity) VALUES (@items, 1); INSERT INTO @pay (Method, Amount) VALUES (1, 100.00);
SET @t0 = SYSUTCDATETIME(); EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @Lines = @one, @Payments = @pay;
INSERT INTO @times (Call, Ms) VALUES (N'1 create a sale (1 line) with 100,000 sales in the table', DATEDIFF(MILLISECOND, @t0, SYSUTCDATETIME()));

SET STATISTICS IO OFF;
SELECT Seq, Call, Ms FROM @times ORDER BY Seq;
SELECT COUNT(1) AS SalesSeeded FROM Parish.StoreSale WHERE ParishId = @p;

SET XACT_ABORT OFF;
IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
SELECT COUNT(1) AS LeftoverTestDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Sales Plan%';
GO
