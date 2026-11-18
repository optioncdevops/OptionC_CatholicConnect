-- Check of script 131 (Event.usp_Payment_Manage): start and complete, every outcome, inside one transaction that is rolled back. Run it on a scratch database whose dbo.Event has the
-- ParishId column (the parish stream, 092 to 103); on optionccom_ed (script 131 uses dbo.Event.OrgId) change that column name in the INSERT INTO dbo.Event. Never run it on a shared database.
SET NOCOUNT ON;
BEGIN TRANSACTION;
ALTER TABLE dbo.Event NOCHECK CONSTRAINT ALL;
ALTER TABLE Event.Booking NOCHECK CONSTRAINT ALL;
DECLARE @e int, @p int, @p2 int, @b int, @bfree int;
INSERT INTO dbo.Event (ParishId, Name, Description, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, StatusId, CoordinatorUserId)
VALUES (3, N'Feast', N'd', DATEADD(day, 5, SYSUTCDATETIME()), DATEADD(day, 6, SYSUTCDATETIME()), N'UTC', 1, 1, 1, 1);
SET @e = SCOPE_IDENTITY();
INSERT INTO Event.Participant (Email, PasswordEncrypted, FirstName, LastName, Phone, AddressLine1, City, ZipCode) VALUES (N'a@x.org', 0x01, N'A', N'B', N'1', N'x', N'y', N'z');
SET @p = SCOPE_IDENTITY();
INSERT INTO Event.Participant (Email, PasswordEncrypted, FirstName, LastName, Phone, AddressLine1, City, ZipCode) VALUES (N'b@x.org', 0x01, N'B', N'B', N'1', N'x', N'y', N'z');
SET @p2 = SCOPE_IDENTITY();
INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount) VALUES (@e, @p, 'BKTEST000001', 1, 75, 0, 75);
SET @b = SCOPE_IDENTITY();
INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount) VALUES (@e, @p, 'BKTEST000002', 2, 0, 0, 0);
SET @bfree = SCOPE_IDENTITY();

CREATE TABLE #r (Step varchar(60), Result int, A decimal(18,2) NULL, B varchar(20) NULL);
CREATE TABLE #s (Result int, Amount decimal(18,2), OrgId int, BookingCode varchar(12));
CREATE TABLE #c (Result int, BookingId int);

-- start: another participant, a confirmed booking, then the right one
INSERT #s EXEC Event.usp_Payment_Manage @ActionId = 1, @ParticipantId = @p2, @BookingId = @b;
INSERT #r SELECT 'start by other participant (0)', Result, Amount, BookingCode FROM #s; DELETE #s;
INSERT #s EXEC Event.usp_Payment_Manage @ActionId = 1, @ParticipantId = @p, @BookingId = @bfree;
INSERT #r SELECT 'start of a confirmed booking (-21)', Result, Amount, BookingCode FROM #s; DELETE #s;
INSERT #s EXEC Event.usp_Payment_Manage @ActionId = 1, @ParticipantId = @p, @BookingId = @b;
INSERT #r SELECT 'start ok (payment id, 75, org 3)', Result, Amount, CAST(OrgId AS varchar(20)) FROM #s;
DECLARE @pay int = (SELECT TOP 1 Result FROM #s); DELETE #s;
INSERT #r SELECT 'booking still pending after start (1)', Status, NULL, NULL FROM Event.Booking WHERE Id = @b;

-- complete: other participant, wrong amount, failure, success, repeat, after failure
INSERT #c EXEC Event.usp_Payment_Manage @ActionId = 2, @ParticipantId = @p2, @PaymentId = @pay, @ResultCode = 0, @Amount = 75;
INSERT #r SELECT 'complete by other participant (0)', Result, BookingId, NULL FROM #c; DELETE #c;
INSERT #c EXEC Event.usp_Payment_Manage @ActionId = 2, @ParticipantId = @p, @PaymentId = @pay, @ProviderReference = 'R1', @ResultCode = 0, @Amount = 50;
INSERT #r SELECT 'complete with wrong amount (-24)', Result, BookingId, NULL FROM #c; DELETE #c;
INSERT #r SELECT 'booking pending after mismatch (1)', Status, NULL, NULL FROM Event.Booking WHERE Id = @b;
INSERT #c EXEC Event.usp_Payment_Manage @ActionId = 2, @ParticipantId = @p, @PaymentId = @pay, @ResultCode = 0, @Amount = 75;
INSERT #r SELECT 'complete after the payment failed (-23)', Result, BookingId, NULL FROM #c; DELETE #c;

INSERT #s EXEC Event.usp_Payment_Manage @ActionId = 1, @ParticipantId = @p, @BookingId = @b;
DECLARE @pay2 int = (SELECT TOP 1 Result FROM #s); DELETE #s;
INSERT #c EXEC Event.usp_Payment_Manage @ActionId = 2, @ParticipantId = @p, @PaymentId = @pay2, @ProviderReference = 'R2', @ResultCode = 5, @ResultDetails = N'declined';
INSERT #r SELECT 'provider failure (-22)', Result, BookingId, NULL FROM #c; DELETE #c;
INSERT #r SELECT 'booking pending after failure (1)', Status, NULL, NULL FROM Event.Booking WHERE Id = @b;

INSERT #s EXEC Event.usp_Payment_Manage @ActionId = 1, @ParticipantId = @p, @BookingId = @b;
DECLARE @pay3 int = (SELECT TOP 1 Result FROM #s); DELETE #s;
INSERT #c EXEC Event.usp_Payment_Manage @ActionId = 2, @ParticipantId = @p, @PaymentId = @pay3, @ProviderReference = 'R3', @ResultCode = 0, @Amount = 75;
INSERT #r SELECT 'paid now (1)', Result, BookingId, NULL FROM #c; DELETE #c;
INSERT #r SELECT 'booking confirmed (2)', Status, NULL, NULL FROM Event.Booking WHERE Id = @b;
INSERT #c EXEC Event.usp_Payment_Manage @ActionId = 2, @ParticipantId = @p, @PaymentId = @pay3, @ResultCode = 0;
INSERT #r SELECT 'repeat return (2)', Result, BookingId, NULL FROM #c; DELETE #c;
INSERT #s EXEC Event.usp_Payment_Manage @ActionId = 1, @ParticipantId = @p, @BookingId = @b;
INSERT #r SELECT 'start after confirmed (-21)', Result, Amount, NULL FROM #s; DELETE #s;
INSERT #r SELECT 'payment rows by status 1/2/3', Status, COUNT(*), NULL FROM Event.BookingPayment GROUP BY Status;

SELECT * FROM #r;
BEGIN TRY EXEC Event.usp_Payment_Manage @ActionId = 99; END TRY BEGIN CATCH SELECT ERROR_MESSAGE() AS UnknownAction; END CATCH
ROLLBACK TRANSACTION;
