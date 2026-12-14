-- Check of script 862 (parish office timings, owner request 2026-12-10): Parish.usp_WorshipSetting_Manage ActionId 1 saves the default times and replaces the
-- office periods of the parish in one call, refuses a period that is not valid (-5: a day that is not a week day, a closing not after its opening, two
-- periods of one day that overlap) without changing anything, accepts periods that only meet, clears the periods with an empty list, answers 0 for a parish
-- that is gone and never touches another parish's periods; the table refuses a closing not after the opening by itself.
-- Every row is fictional and inserted inside ONE transaction that is rolled back at the end (the last check proves the rows are gone).
-- Run on the development database after script 862 (connection values only from the user-secrets, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-862-office-timing.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);  -- a table variable keeps its rows through the ROLLBACK
BEGIN TRANSACTION;

DECLARE @Country int = (SELECT TOP (1) c.Id FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Id);
DECLARE @d int, @p int, @p2 int, @staff int;
DECLARE @Out TABLE (Result int);
DECLARE @Three Parish.ParishOfficeTimingType, @One Parish.ParishOfficeTimingType, @None Parish.ParishOfficeTimingType, @BadDay Parish.ParishOfficeTimingType,
        @BadTimes Parish.ParishOfficeTimingType, @Overlap Parish.ParishOfficeTimingType, @Meet Parish.ParishOfficeTimingType;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Office Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZOFFICE1', N'ZZ Office Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', @Country, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZOFFICE2', N'ZZ Office Parish Two', N'St', '2000-01-01', '2000-01-01', N'2 Road', N'Town', N'1', @Country, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.office.staff@test.local', 0x01, N'Office', N'Staff', 1); SET @staff = SCOPE_IDENTITY();

INSERT INTO @Three (RowNo, DayId, OpensAt, ClosesAt) VALUES (1, 1, '09:00', '12:30'), (2, 1, '15:00', '18:00'), (3, 6, '10:00', '13:00');
INSERT INTO @One (RowNo, DayId, OpensAt, ClosesAt) VALUES (1, 3, '08:00', '11:00');
INSERT INTO @BadDay (RowNo, DayId, OpensAt, ClosesAt) VALUES (1, 8, '09:00', '12:00');
INSERT INTO @BadTimes (RowNo, DayId, OpensAt, ClosesAt) VALUES (1, 2, '12:00', '12:00');
INSERT INTO @Overlap (RowNo, DayId, OpensAt, ClosesAt) VALUES (1, 4, '09:00', '13:00'), (2, 4, '12:00', '17:00');
INSERT INTO @Meet (RowNo, DayId, OpensAt, ClosesAt) VALUES (1, 5, '09:00', '12:30'), (2, 5, '12:30', '17:00');

-- The second parish keeps its own period throughout.
INSERT INTO @Out EXEC Parish.usp_WorshipSetting_Manage @ActionId = 1, @ParishId = @p2, @OfficeTimings = @One, @UpdatedBy = @staff;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_WorshipSetting_Manage @ActionId = 1, @ParishId = @p, @WeekdayMassStartsAt = '07:00', @WeekdayMassEndsAt = '08:00', @OfficeTimings = @Three, @UpdatedBy = @staff;
INSERT INTO @Results (Name, Pass) SELECT N'T01 a first save stores the default times and the three periods (two on Monday) with the user',
    CASE WHEN (SELECT Result FROM @Out) = 1
              AND EXISTS (SELECT 1 FROM Parish.WorshipSetting WHERE ParishId = @p AND WeekdayMassStartsAt = '07:00' AND CreatedBy = @staff)
              AND (SELECT COUNT(1) FROM Parish.ParishOfficeTiming WHERE ParishId = @p AND CreatedBy = @staff) = 3
              AND (SELECT COUNT(1) FROM Parish.ParishOfficeTiming WHERE ParishId = @p AND DayId = 1) = 2 THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_WorshipSetting_Manage @ActionId = 1, @ParishId = @p, @WeekdayMassStartsAt = '07:30', @WeekdayMassEndsAt = '08:30', @OfficeTimings = @One, @UpdatedBy = @staff;
INSERT INTO @Results (Name, Pass) SELECT N'T02 a second save updates the times and replaces the periods',
    CASE WHEN (SELECT Result FROM @Out) = 1
              AND EXISTS (SELECT 1 FROM Parish.WorshipSetting WHERE ParishId = @p AND WeekdayMassStartsAt = '07:30' AND UpdatedBy = @staff)
              AND (SELECT COUNT(1) FROM Parish.ParishOfficeTiming WHERE ParishId = @p) = 1
              AND EXISTS (SELECT 1 FROM Parish.ParishOfficeTiming WHERE ParishId = @p AND DayId = 3 AND OpensAt = '08:00' AND ClosesAt = '11:00') THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_WorshipSetting_Manage @ActionId = 1, @ParishId = @p, @WeekdayMassStartsAt = '06:00', @OfficeTimings = @BadDay, @UpdatedBy = @staff;
INSERT INTO @Out EXEC Parish.usp_WorshipSetting_Manage @ActionId = 1, @ParishId = @p, @WeekdayMassStartsAt = '06:00', @OfficeTimings = @BadTimes, @UpdatedBy = @staff;
INSERT INTO @Out EXEC Parish.usp_WorshipSetting_Manage @ActionId = 1, @ParishId = @p, @WeekdayMassStartsAt = '06:00', @OfficeTimings = @Overlap, @UpdatedBy = @staff;
INSERT INTO @Results (Name, Pass) SELECT N'T03 a monthly day, a closing not after its opening and an overlap in a day each answer -5 and change nothing',
    CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = -5) = 3
              AND EXISTS (SELECT 1 FROM Parish.WorshipSetting WHERE ParishId = @p AND WeekdayMassStartsAt = '07:30')
              AND (SELECT COUNT(1) FROM Parish.ParishOfficeTiming WHERE ParishId = @p AND DayId = 3) = 1
              AND (SELECT COUNT(1) FROM Parish.ParishOfficeTiming WHERE ParishId = @p) = 1 THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_WorshipSetting_Manage @ActionId = 1, @ParishId = @p, @WeekdayMassStartsAt = '07:30', @OfficeTimings = @Meet, @UpdatedBy = @staff;
INSERT INTO @Results (Name, Pass) SELECT N'T04 two periods that only meet (12:30) are accepted',
    CASE WHEN (SELECT Result FROM @Out) = 1 AND (SELECT COUNT(1) FROM Parish.ParishOfficeTiming WHERE ParishId = @p AND DayId = 5) = 2 THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_WorshipSetting_Manage @ActionId = 1, @ParishId = @p, @WeekdayMassStartsAt = '07:30', @OfficeTimings = @None, @UpdatedBy = @staff;
INSERT INTO @Results (Name, Pass) SELECT N'T05 an empty list clears the periods and keeps the settings row',
    CASE WHEN (SELECT Result FROM @Out) = 1 AND NOT EXISTS (SELECT 1 FROM Parish.ParishOfficeTiming WHERE ParishId = @p)
              AND EXISTS (SELECT 1 FROM Parish.WorshipSetting WHERE ParishId = @p) THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_WorshipSetting_Manage @ActionId = 1, @ParishId = -1, @OfficeTimings = @Three, @UpdatedBy = @staff;
INSERT INTO @Results (Name, Pass) SELECT N'T06 a parish that does not exist answers 0',
    CASE WHEN (SELECT Result FROM @Out) = 0 AND NOT EXISTS (SELECT 1 FROM Parish.ParishOfficeTiming WHERE ParishId = -1) THEN 1 ELSE 0 END;

INSERT INTO @Results (Name, Pass) SELECT N'T07 the saves of one parish never touched the period of the other',
    CASE WHEN (SELECT COUNT(1) FROM Parish.ParishOfficeTiming WHERE ParishId = @p2) = 1
              AND EXISTS (SELECT 1 FROM Parish.ParishOfficeTiming WHERE ParishId = @p2 AND DayId = 3 AND OpensAt = '08:00') THEN 1 ELSE 0 END;

ROLLBACK TRANSACTION;

-- The CHECK constraint, in a transaction of its own (a failed statement under XACT_ABORT would doom the one above).
SET XACT_ABORT OFF;
DECLARE @Refused bit = 0;
BEGIN TRANSACTION;
BEGIN TRY
    INSERT INTO Parish.ParishOfficeTiming (ParishId, DayId, OpensAt, ClosesAt) VALUES ((SELECT TOP (1) Id FROM dbo.Parish ORDER BY Id), 2, '10:00', '09:00');
END TRY
BEGIN CATCH
    SET @Refused = CASE WHEN ERROR_NUMBER() = 547 THEN 1 ELSE 0 END;
END CATCH
IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
INSERT INTO @Results (Name, Pass) SELECT N'T08 the table itself refuses a closing before the opening (CK_ParishOfficeTiming_Times)', @Refused;

INSERT INTO @Results (Name, Pass) SELECT N'T09 the rollback left no test row',
    CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Code IN (N'ZOFFICE1', N'ZOFFICE2')) AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email LIKE N'zz.office.%@test.local') THEN 1 ELSE 0 END;

SELECT No, Name, CASE WHEN Pass = 1 THEN 'Pass' ELSE 'FAIL' END AS Outcome FROM @Results ORDER BY No;
SELECT SUM(CAST(Pass AS int)) AS Passed, COUNT(1) AS Total FROM @Results;
