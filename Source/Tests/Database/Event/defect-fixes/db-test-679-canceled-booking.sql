-- D67 check of script 679 (optionccom_ed): a Canceled event is closed on the public side and for booking. All inside a transaction that is rolled back.
-- Replace the event, organisation and canceled-status ids with an upcoming event that has tickets and the Canceled status row (Event.SupportData node 4, SystemKey 4) of its organisation.
﻿SET NOCOUNT ON;
DECLARE @E int=203644, @Org int=2150, @Canceled int=7528, @Part int, @T int, @Items nvarchar(max);
SELECT TOP 1 @Part = Id FROM Event.Participant ORDER BY Id;
SELECT TOP 1 @T = Id FROM Event.Ticket WHERE EventId=@E ORDER BY Id;
SET @Items = CONCAT(N'[{"ticketId":', @T, N',"quantity":1}]');
PRINT CONCAT('participant ', @Part, ' ticket ', @T);
BEGIN TRAN;
UPDATE dbo.Event SET StatusId=@Canceled WHERE Id=@E;
PRINT '--- booking on canceled event (expect Result -6)';
EXEC Event.usp_Booking_Manage @ActionId=1, @ParticipantId=@Part, @ParishId=@Org, @EventId=@E, @Items=@Items;
IF @@TRANCOUNT > 0 ROLLBACK;
SELECT StatusId FROM dbo.Event WHERE Id=@E;
SELECT COUNT(1) AS BookingsOfEvent FROM Event.Booking WHERE EventId=@E;
