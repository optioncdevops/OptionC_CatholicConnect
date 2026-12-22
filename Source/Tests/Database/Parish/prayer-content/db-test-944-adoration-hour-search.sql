-- Database test of script 944 (defect DEF-085): the search of Parish.usp_AdorationHour_Manage ActionId 1 matches what the Adoration Hours grid shows: the location, "Parish Chapel" for an hour with no
-- location, the time as shown (11 AM, 3 PM), the 24-hour number (one or two digits = the start hour only, so 15 finds the 3 PM row and not every row of the 15th) and the date (12/15/2026, 2026-12-15, 2026).
-- Run it AFTER 911, 912 and 944. A server without 911 shows no rows for the time and date terms (the DEF-085 symptom); a server without 944 shows three rows for "15" instead of one.
-- Fictional data (a temporary diocese, one parish, one user): 11 AM and 12 PM with no location and 3 PM at "QA-TEST Chapel" on 2026-12-15, 9 AM at "Side Chapel" on 2026-12-16. One transaction that is
-- rolled back. The list returns two result sets (the rows, then TotalCount), which INSERT ... EXEC cannot capture, so each case PRINTs its term and the expected row count and the procedure output is read:
-- the line "TotalCount" is followed by the number that must equal the expected one. Expected: Parish 2 | QA-TEST 1 | 11 AM 1 | 12 PM 1 | 3 PM 1 | 11 1 | 15 1 (only the 3 PM row) | 9 1 |
-- 12/15/2026 3 | 2026-12-15 3 | 2026 4 | zzz 0.
-- Run: sqlcmd -S <server> -d optionccom_parish -U <user> -C -I -b -W -i db-test-944-adoration-hour-search.sql      (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
GO

BEGIN TRANSACTION;

DECLARE @d int, @p int, @uS int, @day date = '2026-12-15', @day2 date = '2026-12-16';

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Adoration Search Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZTAS1', N'ZZ Adoration Search Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.as.staff@test.local', 0x01, N'Sam', N'Staff', 7);
SET @uS = SCOPE_IDENTITY();

DECLARE @seed TABLE (Result int);
INSERT INTO @seed EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day,  @StartHour = 11, @EndHour = 12, @Location = N'';
INSERT INTO @seed EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day,  @StartHour = 15, @EndHour = 15, @Location = N'QA-TEST Chapel';
INSERT INTO @seed EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day2, @StartHour = 9,  @EndHour = 9,  @Location = N'Side Chapel';

PRINT N'=== search [Parish]      expected 2 rows (11 AM and 12 PM, no location: the grid shows Parish Chapel)';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @Search = N'Parish';
PRINT N'=== search [QA-TEST]     expected 1 row (3 PM)';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @Search = N'QA-TEST';
PRINT N'=== search [11 AM]       expected 1 row (11 AM)';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @Search = N'11 AM';
PRINT N'=== search [12 PM]       expected 1 row (12 PM)';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @Search = N'12 PM';
PRINT N'=== search [3 PM]        expected 1 row (3 PM)';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @Search = N'3 PM';
PRINT N'=== search [11]          expected 1 row (start hour 11)';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @Search = N'11';
PRINT N'=== search [15]          expected 1 row (3 PM only; 3 rows means script 944 is missing)';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @Search = N'15';
PRINT N'=== search [9]           expected 1 row (9 AM at Side Chapel)';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @Search = N'9';
PRINT N'=== search [12/15/2026]  expected 3 rows (the three rows of that date)';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @Search = N'12/15/2026';
PRINT N'=== search [2026-12-15]  expected 3 rows';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @Search = N'2026-12-15';
PRINT N'=== search [2026]        expected 4 rows (longer than two digits: the date matches)';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @Search = N'2026';
PRINT N'=== search [zzz]         expected 0 rows';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @Search = N'zzz';

ROLLBACK TRANSACTION;
GO
