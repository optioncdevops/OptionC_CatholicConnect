-- Database test of script 586 (Virtual Store phase C security fixes): Parish.fn_StoreLooksLikeCardNumber (12 or more digits anywhere), the card number refusal (-30) of the New Sale and of the order
-- completion, the member's receipt without the office's note, the cashier and the payment references (shop action 10), and the repeat of an order placing (the key, the empty cart and the open
-- order limit are decided again under the member lock). Everything runs in ONE transaction that is rolled back at the end, with fictional data. Nothing is left behind. The receipt (four result
-- sets) is printed under a "MUST" note; the other rows are Pass / FAIL. The race itself (two sessions at once) is checked by the e2e script phase 18 and by hand with two sessions.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-586-security.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #x (Result int);
CREATE TABLE #pl (Result int, OrderId bigint, OrderNumber nvarchar(30), Total decimal(18, 2), ExpiresAt datetime2(3), Replayed bit, FailedItemId int);
CREATE TABLE #st (Result int, OrderId bigint, OrderNumber nvarchar(30), MemberId int, MemberUserId int, Status tinyint);
CREATE TABLE #cp (Result int, OrderId bigint, SaleId bigint, ReceiptNumber nvarchar(30), Total decimal(18, 2), ChangeDue decimal(18, 2), Replayed bit, FailedItemId int, MemberId int, MemberUserId int, OrderNumber nvarchar(30));
CREATE TABLE #s (Result int, SaleId bigint, ReceiptNumber nvarchar(30), Total decimal(18, 2), ChangeDue decimal(18, 2), Replayed bit, FailedItemId int);
CREATE TABLE #sv (Result int, LineCount int);
CREATE TABLE #ac3 (Result int, HasKey bit);
GO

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
DECLARE @d int, @p int, @u int, @uM1 int, @fam int, @m1 int, @cat int, @itA int, @o1 bigint, @o2 bigint, @sale1 bigint, @res int;
DECLARE @none Parish.StoreSalePaymentType, @pay Parish.StoreSalePaymentType, @lines Parish.StoreSaleLineType;

-- the function
INSERT INTO @r (CaseName, Expected, Actual) VALUES
 (N'fn: 16 digits', N'1', CAST(Parish.fn_StoreLooksLikeCardNumber(N'4111111111111111') AS nvarchar(5))),
 (N'fn: dots between the groups', N'1', CAST(Parish.fn_StoreLooksLikeCardNumber(N'4111.1111.1111.1111') AS nvarchar(5))),
 (N'fn: slashes between the groups', N'1', CAST(Parish.fn_StoreLooksLikeCardNumber(N'4111/1111/1111/1111') AS nvarchar(5))),
 (N'fn: words before the number', N'1', CAST(Parish.fn_StoreLooksLikeCardNumber(N'card 4111111111111111') AS nvarchar(5))),
 (N'fn: a prefix and a colon', N'1', CAST(Parish.fn_StoreLooksLikeCardNumber(N'PAN:4111111111111111') AS nvarchar(5))),
 (N'fn: 12 digits is the limit', N'1', CAST(Parish.fn_StoreLooksLikeCardNumber(N'123456789012') AS nvarchar(5))),
 (N'fn: 11 digits is allowed', N'0', CAST(Parish.fn_StoreLooksLikeCardNumber(N'12345678901') AS nvarchar(5))),
 (N'fn: a check number', N'0', CAST(Parish.fn_StoreLooksLikeCardNumber(N'CHK 1042') AS nvarchar(5))),
 (N'fn: an approval code', N'0', CAST(Parish.fn_StoreLooksLikeCardNumber(N'AUTH-884412') AS nvarchar(5))),
 (N'fn: NULL', N'0', CAST(Parish.fn_StoreLooksLikeCardNumber(NULL) AS nvarchar(5)));

INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Security Test Diocese', NULL); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZSEP1', N'ZZ Security Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.sec.staff@test.local', 0x01, N'Sam', N'Cashier', 1); SET @u = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.sec.m1@test.local', 0x01, N'Mary', N'Member', 10); SET @uM1 = SCOPE_IDENTITY();
INSERT INTO Parish.StoreSetting (ParishId, IsEnabled, StoreName, Currency) VALUES (@p, 1, N'ZZ Security Store', N'USD');
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p, N'ZSF1', N'ZZ Security Family', N'1', N'zz.sec.f@test.local', N'1', N'T', N'1', 1);
SET @fam = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId) VALUES (@p, @fam, @uM1, N'ZSM1', N'Mary', N'Member', '1980-01-01', 0, 1, 1, N'5550101', 1);
SET @m1 = SCOPE_IDENTITY();
INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Name = N'Rosaries'; SELECT @cat = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Wooden Rosary', @Code = N'WR-1', @Quantity = 50, @UnitId = 1, @Price = 10.00; SELECT @itA = Result FROM #x; DELETE FROM #x;
UPDATE Parish.StoreItem SET PublishStatus = 2 WHERE Id = @itA;
INSERT INTO #x EXEC Parish.usp_StoreSale_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @TaxRate = 0, @ReceiptPrefix = N'R', @ReceiptFooter = N'Thank You', @ReturnPeriodDays = 30, @StaffMaxDiscountPercent = 10; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreOrder_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @OrderingEnabled = 1, @ReservationHours = 48, @MaxOpenOrdersPerMember = 2, @MaxLinesPerOrder = 5; DELETE FROM #x;
-- the store is online only: a ready merchant account and online payment on (fictional key made up at run time); orders are placed with payment mode 2 and paid with #PayOrder
DECLARE @pk nvarchar(200) = CONCAT(N'zz-test-only-passphrase-', CAST(NEWID() AS nvarchar(36))), @ok nvarchar(200) = CONCAT(N'zz-test-org-key-', CAST(NEWID() AS nvarchar(36)));
INSERT INTO #ac3 EXEC Parish.usp_StorePayment_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ProviderOrganizationId = 501, @OrgKey = @ok, @EncryptionKey = @pk, @IsActive = 1, @IsCardEnabled = 1; DELETE FROM #ac3;
INSERT INTO #x EXEC Parish.usp_StorePayment_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @OnlinePaymentEnabled = 1, @AllowPayAtPickup = 0, @PaymentHoldMinutes = 30; DELETE FROM #x;

-- the card number refusal of the New Sale
INSERT INTO @lines (ItemId, Quantity) VALUES (@itA, 1);
DELETE FROM @pay; INSERT INTO @pay (Method, Amount, Reference) VALUES (2, 10.00, N'card 4111111111111111');
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @IdempotencyKey = N'sec-sale-1', @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'new sale: a card number hidden in words is refused (-30)', N'-30', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount, Reference) VALUES (3, 10.00, N'CHK 1042');
INSERT INTO #s EXEC Parish.usp_StoreSale_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @RoleId = 1, @IdempotencyKey = N'sec-sale-2', @Lines = @lines, @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'new sale: a check number is accepted', N'1', CAST(Result AS nvarchar(10)) FROM #s; DELETE FROM #s;

-- placing, and the repeat of a placing
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 2; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'sec-place-1', @PaymentMode = 2, @Notes = N'first';
SELECT @o1 = OrderId, @res = Result FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'place: the first submission places the order', N'1', CAST(@res AS nvarchar(10))); DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'sec-place-1', @PaymentMode = 2, @Notes = N'first';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: the same key again is a replay of the same order', CONCAT(N'1|1|', @o1), CONCAT(Result, N'|', Replayed, N'|', OrderId) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'sec-place-1', @PaymentMode = 2, @Notes = N'other';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: the same key with another note is refused (-29)', N'-29', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'sec-place-2', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: a new key with an empty cart is refused (-33)', N'-33', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'place: one order only, 2 units reserved', N'1|2', (SELECT CONCAT((SELECT COUNT(1) FROM Parish.StoreOrder WHERE ParishId = @p), N'|', (SELECT ReservedQuantity FROM Parish.StoreItem WHERE Id = @itA))));
-- the open order limit (2): a second order passes, a third is refused
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'sec-place-3', @PaymentMode = 2; SELECT @o2 = OrderId FROM #pl; DELETE FROM #pl;
INSERT INTO #sv EXEC Parish.usp_StoreShop_Manage @ActionId = 3, @ParishId = @p, @UserId = @uM1, @ItemId = @itA, @Quantity = 1; DELETE FROM #sv;
INSERT INTO #pl EXEC Parish.usp_StoreShop_Manage @ActionId = 5, @ParishId = @p, @UserId = @uM1, @IdempotencyKey = N'sec-place-4', @PaymentMode = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'place: a third open order is refused (-37)', N'-37', CAST(Result AS nvarchar(10)) FROM #pl; DELETE FROM #pl;

-- the order completion: the card number refusal, then a real completion with an office note and a reference
EXEC #PayOrder @p, @uM1, @o1, N't1';
INSERT INTO #st EXEC Parish.usp_StoreOrder_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @OrderId = @o1, @ToStatus = 2; DELETE FROM #st;
DELETE FROM @pay; INSERT INTO @pay (Method, Amount, Reference) VALUES (2, 20.00, N'PAN:4111111111111111');
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'sec-complete-1', @Payments = @pay;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'complete: an order paid online refuses a payment form, a card number in it too (-29): the completion of a paid order has no payment form any more', N'-29', CAST(Result AS nvarchar(10)) FROM #cp; DELETE FROM #cp;
INSERT INTO #cp EXEC Parish.usp_StoreOrder_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @OrderId = @o1, @IdempotencyKey = N'sec-complete-2', @Payments = @none, @Note = N'internal: owes a balance';
SELECT @sale1 = SaleId, @res = Result FROM #cp;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'complete: a check number is accepted', N'1', CAST(@res AS nvarchar(10))); DELETE FROM #cp;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'staff receipt data exists: note, cashier and reference are saved', N'1|1|1',
    (SELECT CONCAT(CASE WHEN s.Notes IS NOT NULL THEN 1 ELSE 0 END, N'|', CASE WHEN s.CreatedBy IS NOT NULL THEN 1 ELSE 0 END, N'|', CASE WHEN EXISTS (SELECT 1 FROM Parish.StoreSalePayment WHERE SaleId = @sale1 AND Reference IS NOT NULL) THEN 1 ELSE 0 END)
     FROM Parish.StoreSale AS s WHERE s.Id = @sale1));

-- the member's receipt: MUST show Notes, CreatedBy, CreatedByName and Reference as NULL in the four sets, the lines and totals as saved
SELECT N'MUST: Notes, CreatedBy, CreatedByName NULL; CanReturn 0; the lines and the totals as saved' AS Note;
EXEC Parish.usp_StoreShop_Manage @ActionId = 10, @ParishId = @p, @UserId = @uM1, @SaleId = @sale1;
SELECT N'MUST: the same receipt for the staff (usp_StoreSale_Manage 2) still shows the note, the cashier and the reference' AS Note;
EXEC Parish.usp_StoreSale_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @SaleId = @sale1;

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @r ORDER BY Seq;
GO

ROLLBACK TRANSACTION;
SELECT COUNT(1) AS LeftoverTestDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Security Test%';
GO
