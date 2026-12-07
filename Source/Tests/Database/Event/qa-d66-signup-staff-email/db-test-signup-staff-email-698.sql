-- D66 check for 698_Event_Participant_SignUpStaffEmail_LegacyED.sql (optionccom_ed only; run with sqlcmd -C -I -b -d optionccom_ed). Everything is rolled back.
-- Expect: 1) a live staff address -> Result -1, no participant row; 2) a new address -> Result > 0; 3) the same new address again -> Result -1.
SET NOCOUNT ON;
BEGIN TRANSACTION;
DECLARE @Staff nvarchar(255) = (SELECT TOP (1) Email FROM dbo.UserDetails WHERE (IsDeleted = 0 OR IsDeleted IS NULL) AND Email IS NOT NULL AND Email <> N'' ORDER BY UserId);
DECLARE @New nvarchar(255) = N'qa.d66.' + CONVERT(nvarchar(36), NEWID()) + N'@example.invalid';
DECLARE @R TABLE (Result int);

INSERT INTO @R EXEC Event.usp_Participant_Manage @ActionId = 1, @Email = @Staff, @Password = N'Test@12345', @FirstName = N'Qa', @LastName = N'Dup';
SELECT N'1 staff address (expect -1)' AS [Case], Result, (SELECT COUNT(*) FROM Event.Participant WHERE Email = @Staff) AS ParticipantRows FROM @R;
DELETE FROM @R;

INSERT INTO @R EXEC Event.usp_Participant_Manage @ActionId = 1, @Email = @New, @Password = N'Test@12345', @FirstName = N'Qa', @LastName = N'New';
SELECT N'2 new address (expect > 0)' AS [Case], Result FROM @R;
DELETE FROM @R;

INSERT INTO @R EXEC Event.usp_Participant_Manage @ActionId = 1, @Email = @New, @Password = N'Test@12345', @FirstName = N'Qa', @LastName = N'New';
SELECT N'3 same address again (expect -1)' AS [Case], Result FROM @R;
ROLLBACK TRANSACTION;
