-- Check of script 134 (Event.usp_AttendeeAnswer_List) on optionccom_ed: run it AFTER the script is applied, or inside "BEGIN TRANSACTION; GO" + the script + GO before this file, with sqlcmd -I. It inserts its own test rows and rolls everything back.
SET NOCOUNT ON;
DECLARE @e int, @e2 int, @org int, @q1 int, @q2 int, @a1 int, @a2 int, @a3 int;
INSERT INTO dbo.Event (OrgId, Name, Description, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, StatusId, CoordinatorUserId)
SELECT OrgId, N'Verify134', N'd', DATEADD(day, 5, SYSUTCDATETIME()), DATEADD(day, 6, SYSUTCDATETIME()), TimeZoneId, LocationId, CategoryId, StatusId, CoordinatorUserId FROM dbo.Event WHERE Id = (SELECT MAX(Id) FROM dbo.Event);
SET @e = SCOPE_IDENTITY(); SELECT @org = OrgId FROM dbo.Event WHERE Id = @e;
INSERT INTO dbo.Event (OrgId, Name, Description, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, StatusId, CoordinatorUserId)
SELECT OrgId, N'Verify134b', N'd', DATEADD(day, 5, SYSUTCDATETIME()), DATEADD(day, 6, SYSUTCDATETIME()), TimeZoneId, LocationId, CategoryId, StatusId, CoordinatorUserId FROM dbo.Event WHERE Id = @e;
SET @e2 = SCOPE_IDENTITY();
INSERT INTO Event.RegistrationQuestion (EventId, Label, InputType, Options, IsRequired, SortOrder) VALUES (@e, N'Gender', 2, N'Male,Female', 1, 2);
SET @q1 = SCOPE_IDENTITY();
INSERT INTO Event.RegistrationQuestion (EventId, Label, InputType, Options, IsRequired, SortOrder) VALUES (@e, N'Phone', 1, NULL, 0, 1);
SET @q2 = SCOPE_IDENTITY();
ALTER TABLE Event.Attendee NOCHECK CONSTRAINT ALL;
INSERT INTO Event.Attendee (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName) VALUES (1, 1, @e, 1, 1, 'V134A00001', N'A', N'One');
SET @a1 = SCOPE_IDENTITY();
INSERT INTO Event.Attendee (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName) VALUES (1, 1, @e, 1, 2, 'V134A00002', N'B', N'Two');
SET @a2 = SCOPE_IDENTITY();
INSERT INTO Event.Attendee (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName) VALUES (1, 1, @e2, 1, 3, 'V134B00001', N'C', N'Other');
SET @a3 = SCOPE_IDENTITY();
ALTER TABLE Event.AttendeeAnswer NOCHECK CONSTRAINT ALL;
INSERT INTO Event.AttendeeAnswer (AttendeeId, QuestionId, Answer) VALUES (@a1, @q1, N'Female'), (@a1, @q2, N'555-0100'), (@a2, @q1, N'Male'), (@a3, @q1, N'Male');
DECLARE @ids varchar(1000) = CONCAT(@a1, ',', @a2, ', ', @a3, ',x,', @a1);
PRINT '--- own event, ids of two own attendees, one other-event attendee, junk and a duplicate (expect 2 questions Phone,Gender; 3 answers of A and B only)';
EXEC Event.usp_AttendeeAnswer_List @ParishId = @org, @EventId = @e, @AttendeeIds = @ids;
PRINT '--- other organisation (expect 0 and 0)';
EXEC Event.usp_AttendeeAnswer_List @ParishId = -1, @EventId = @e, @AttendeeIds = @ids;
PRINT '--- empty list (expect questions only, no answers)';
EXEC Event.usp_AttendeeAnswer_List @ParishId = @org, @EventId = @e, @AttendeeIds = '';
ROLLBACK TRANSACTION;
