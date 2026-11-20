-- Check of script 147 (registration question types Email, Phone, Number) on optionccom_ed. Read only: it changes nothing.
-- Run with sqlcmd -C -I -b -d optionccom_ed -i db-test-input-types-147.sql ; every row of the first result must have Ok = 1 and the last three checks must print 1.
SET NOCOUNT ON;
DECLARE @Cases TABLE (InputType tinyint, Answer nvarchar(2000), ExpectedInvalid bit);
INSERT INTO @Cases VALUES
 (5, N'jane@example.com', 0), (5, N'a.b+c@sub.example.co', 0), (5, N'not-an-email', 1), (5, N'a@b', 1), (5, N'a@@b.com', 1), (5, N'a b@x.com', 1),
 (5, N'a@x..com', 1), (5, N'.a@x.com', 1), (5, N'a@x.c', 1), (5, N'jane@example.com.', 1),
 (6, N'+91 98765 43210', 0), (6, N'(555) 123-4567', 0), (6, N'12345', 1), (6, N'abc1234567', 1), (6, N'12+3456789', 1), (6, N'1234567890123456', 1),
 (7, N'42', 0), (7, N'-5.25', 0), (7, N'0.5', 0), (7, N'1.2.3', 1), (7, N'5-', 1), (7, N'abc', 1), (7, N'.', 1), (7, N'1e5', 1), (7, N'', 1),
 (1, N'anything', 0), (4, N'x', 0);
SELECT c.InputType, c.Answer, c.ExpectedInvalid, CAST(Event.fn_RegistrationAnswerInvalid(c.InputType, c.Answer) AS int) AS Invalid,
       CAST(CASE WHEN Event.fn_RegistrationAnswerInvalid(c.InputType, c.Answer) = c.ExpectedInvalid THEN 1 ELSE 0 END AS int) AS Ok
FROM @Cases AS c ORDER BY Ok, c.InputType;
-- The constraint allows 5, 6, 7 without Options.
SELECT CAST(CASE WHEN definition LIKE N'%[[]InputType]=(7)%' THEN 1 ELSE 0 END AS int) AS ConstraintAllowsNewTypes FROM sys.check_constraints WHERE name = N'CK_RegistrationQuestion_InputType';
-- Both procedures call the function in their two answer checks.
SELECT CAST((LEN(OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Booking_Manage'))) - LEN(REPLACE(OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Booking_Manage')), N'fn_RegistrationAnswerInvalid', N''))) / LEN(N'fn_RegistrationAnswerInvalid') AS int) AS BookingChecks;
SELECT CAST((LEN(OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Attendee_Manage'))) - LEN(REPLACE(OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Attendee_Manage')), N'fn_RegistrationAnswerInvalid', N''))) / LEN(N'fn_RegistrationAnswerInvalid') AS int) AS AttendeeChecks;
