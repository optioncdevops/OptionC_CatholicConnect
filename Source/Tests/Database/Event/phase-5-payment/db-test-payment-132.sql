-- Check of script 132 (Event.usp_Payment_Manage after the hardening) on optionccom_ed. Everything runs in one transaction that is rolled back; it copies the newest event
-- of the database for its foreign keys and writes only test rows. Run with sqlcmd -I (QUOTED_IDENTIFIER). Expected values are in the first column.
SET NOCOUNT ON;
BEGIN TRANSACTION;
DECLARE @e int, @p int, @p2 int, @b int, @b2 int;
INSERT INTO dbo.Event (OrgId, Name, Description, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, StatusId, CoordinatorUserId)
SELECT OrgId, N'Verify132', N'd', DATEADD(day, 5, SYSUTCDATETIME()), DATEADD(day, 6, SYSUTCDATETIME()), TimeZoneId, LocationId, CategoryId, StatusId, CoordinatorUserId FROM dbo.Event WHERE Id = (SELECT MAX(Id) FROM dbo.Event);
SET @e = SCOPE_IDENTITY();
INSERT INTO Event.Participant (Email, PasswordEncrypted, FirstName, LastName, Phone, AddressLine1, City, ZipCode) VALUES (N'verify132a@example.invalid', 0x01, N'A', N'B', N'1', N'x', N'y', N'z');
SET @p = SCOPE_IDENTITY();
INSERT INTO Event.Participant (Email, PasswordEncrypted, FirstName, LastName, Phone, AddressLine1, City, ZipCode) VALUES (N'verify132b@example.invalid', 0x01, N'B', N'B', N'1', N'x', N'y', N'z');
SET @p2 = SCOPE_IDENTITY();
INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount) VALUES (@e, @p, 'BK132000001', 1, 75, 0, 75);
SET @b = SCOPE_IDENTITY();
INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount) VALUES (@e, @p, 'BK132000002', 1, 40, 0, 40);
SET @b2 = SCOPE_IDENTITY();

CREATE TABLE #r (Step varchar(70), Result int, A decimal(18,2) NULL);
CREATE TABLE #s (Result int, Amount decimal(18,2), OrgId int, BookingCode varchar(12));
CREATE TABLE #c (Result int, BookingId int);

-- start twice: the second start reuses the open payment (same id, one Started row)
INSERT #s EXEC Event.usp_Payment_Manage @ActionId = 1, @ParticipantId = @p, @BookingId = @b;
DECLARE @first int = (SELECT TOP 1 Result FROM #s); DELETE #s;
INSERT #s EXEC Event.usp_Payment_Manage @ActionId = 1, @ParticipantId = @p, @BookingId = @b;
DECLARE @second int = (SELECT TOP 1 Result FROM #s); DELETE #s;
INSERT #r SELECT 'second start reuses the open payment (1)', CASE WHEN @first = @second AND @first > 0 THEN 1 ELSE 0 END, NULL;
INSERT #r SELECT 'one Started row for the booking (1)', COUNT(*), NULL FROM Event.BookingPayment WHERE BookingId = @b AND Status = 1;

-- the total of the booking changes: the old open payment is closed and a new one started
UPDATE Event.Booking SET TotalAmount = 90, TicketAmount = 90 WHERE Id = @b;
INSERT #s EXEC Event.usp_Payment_Manage @ActionId = 1, @ParticipantId = @p, @BookingId = @b;
DECLARE @third int = (SELECT TOP 1 Result FROM #s); DELETE #s;
INSERT #r SELECT 'changed total starts a new payment (1)', CASE WHEN @third > @second THEN 1 ELSE 0 END, NULL;
INSERT #r SELECT 'old payment closed as Failed (3)', Status, NULL FROM Event.BookingPayment WHERE Id = @second;
INSERT #r SELECT 'one Started row again (1)', COUNT(*), NULL FROM Event.BookingPayment WHERE BookingId = @b AND Status = 1;

-- another participant cannot complete it
INSERT #c EXEC Event.usp_Payment_Manage @ActionId = 2, @ParticipantId = @p2, @PaymentId = @third, @ResultCode = 0, @Amount = 90;
INSERT #r SELECT 'complete by other participant (0)', Result, BookingId FROM #c; DELETE #c;
-- paid now
INSERT #c EXEC Event.usp_Payment_Manage @ActionId = 2, @ParticipantId = @p, @PaymentId = @third, @ProviderReference = 'R1', @ResultCode = 0, @Amount = 90;
INSERT #r SELECT 'paid now (1)', Result, BookingId FROM #c; DELETE #c;
INSERT #r SELECT 'booking confirmed (2)', Status, NULL FROM Event.Booking WHERE Id = @b;
INSERT #c EXEC Event.usp_Payment_Manage @ActionId = 2, @ParticipantId = @p, @PaymentId = @third, @ResultCode = 0;
INSERT #r SELECT 'repeat return (2)', Result, NULL FROM #c; DELETE #c;

-- the booking is cancelled after the payment started: paid but not confirmable
INSERT #s EXEC Event.usp_Payment_Manage @ActionId = 1, @ParticipantId = @p, @BookingId = @b2;
DECLARE @pay2 int = (SELECT TOP 1 Result FROM #s); DELETE #s;
UPDATE Event.Booking SET Status = 3 WHERE Id = @b2;
INSERT #c EXEC Event.usp_Payment_Manage @ActionId = 2, @ParticipantId = @p, @PaymentId = @pay2, @ProviderReference = 'R2', @ResultCode = 0, @Amount = 40;
INSERT #r SELECT 'cancelled booking, provider paid (-25)', Result, NULL FROM #c; DELETE #c;
INSERT #r SELECT 'booking still Cancelled (3)', Status, NULL FROM Event.Booking WHERE Id = @b2;
INSERT #r SELECT 'payment kept as Succeeded with its reference (2)', Status, NULL FROM Event.BookingPayment WHERE Id = @pay2 AND ProviderReference = 'R2';
INSERT #s EXEC Event.usp_Payment_Manage @ActionId = 1, @ParticipantId = @p, @BookingId = @b2;
INSERT #r SELECT 'start of a cancelled booking (-21)', Result, NULL FROM #s; DELETE #s;

SELECT * FROM #r;
BEGIN TRY EXEC Event.usp_Payment_Manage @ActionId = 99; END TRY BEGIN CATCH SELECT ERROR_MESSAGE() AS UnknownAction; END CATCH
ROLLBACK TRANSACTION;
