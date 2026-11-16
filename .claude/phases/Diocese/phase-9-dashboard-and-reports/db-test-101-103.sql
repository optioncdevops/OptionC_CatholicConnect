-- Database cases of scripts 101 to 108 (phase 9): the date rules of Diocese.usp_Dashboard_Get (29 February, the year end, the 30-day window, the three jubilee years), the personal-data flag, the
-- scope by diocese, the overlap rule of the pastor transfer report, and the save rules of Diocese.usp_CustomReport_Manage. Everything runs inside ONE transaction on a fictional diocese and is
-- rolled back at the end. A procedure that answers several result sets cannot be captured with INSERT ... EXEC, so the dashboard and the report lists are checked by their printed result sets
-- (the expected rows are in the comments, the result is recorded in TEST.md); the single-result save actions are asserted here (Pass / FAIL lines).
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-101-103.sql   (connection values only from the user-secrets of the Diocese API, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @d int, @o int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Phase9 Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Phase9 Other Diocese'); SET @o = SCOPE_IDENTITY();

INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'T9P1', N'T9 Parish One', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'11111', 1, N'111', N't9p1@plan.local', 0), (@d, N'T9P2', N'T9 Parish Two', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'11111', 1, N'111', N't9p2@plan.local', 0);
DECLARE @p1 int = (SELECT Id FROM dbo.Parish WHERE DioceseId = @d AND Code = N'T9P1'), @p2 int = (SELECT Id FROM dbo.Parish WHERE DioceseId = @d AND Code = N'T9P2');

INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES
 (@d, @p1, N't9leap@plan.local', 0x01, N'Leap', N'Born', 6), (@d, @p1, N't9wrap@plan.local', 0x01, N'Wrap', N'Year', 6), (@d, @p1, N't9edge30@plan.local', 0x01, N'Edge', N'Thirty', 6),
 (@d, @p1, N't9edge31@plan.local', 0x01, N'Edge', N'ThirtyOne', 6), (@d, @p1, N't9today@plan.local', 0x01, N'Born', N'Today', 6), (@d, @p1, N't9deleted@plan.local', 0x01, N'Deleted', N'User', 6),
 (@d, @p2, N't9j25@plan.local', 0x01, N'J', N'TwentyFive', 6), (@d, @p2, N't9j24@plan.local', 0x01, N'J', N'TwentyFour', 6), (@d, @p2, N't9j26@plan.local', 0x01, N'J', N'TwentySix', 6),
 (@d, @p2, N't9j40@plan.local', 0x01, N'J', N'Forty', 11), (@d, @p2, N't9j39@plan.local', 0x01, N'J', N'ThirtyNine', 11), (@d, @p2, N't9j41@plan.local', 0x01, N'J', N'FortyOne', 11),
 (@d, @p2, N't9j50@plan.local', 0x01, N'J', N'Fifty', 12), (@d, @p2, N't9j49@plan.local', 0x01, N'J', N'FortyNine', 12), (@d, @p2, N't9j51@plan.local', 0x01, N'J', N'FiftyOne', 12),
 (@d, @p2, N't9j40leap@plan.local', 0x01, N'J', N'FortyLeap', 6), (@o, NULL, N't9other@plan.local', 0x01, N'Other', N'Diocese', 6);
UPDATE dbo.UserDetails SET IsDeleted = 1 WHERE Email = N't9deleted@plan.local';
DECLARE @t TABLE (Email nvarchar(255), Id int);
INSERT INTO @t SELECT Email, Id FROM dbo.UserDetails WHERE Email LIKE N't9%@plan.local';

-- birthdays (all pastors, @Today = 2027-02-20, a non-leap year): leap 29 Feb 1980; edge30 = 2027-03-22 (day 30, listed); edge31 = 2027-03-23 (day 31, not listed); today = 2027-02-20 (listed);
-- the other diocese has a birthday on 2027-02-21 (must not appear); the deleted user's is on 2027-02-22 (must not appear); a person row marked deleted is on 2027-02-23.
INSERT INTO Diocese.Person (UserId, DioceseId, BirthDate, MailingSameAsAddress, IsDeleted)
SELECT t.Id, CASE WHEN t.Email = N't9other@plan.local' THEN @o ELSE @d END,
       CASE t.Email WHEN N't9leap@plan.local' THEN '1980-02-29' WHEN N't9wrap@plan.local' THEN '1990-01-05' WHEN N't9edge30@plan.local' THEN '1975-03-22' WHEN N't9edge31@plan.local' THEN '1975-03-23'
                    WHEN N't9today@plan.local' THEN '1985-02-20' WHEN N't9deleted@plan.local' THEN '1970-02-22' WHEN N't9other@plan.local' THEN '1970-02-21' END, 1, 0
FROM @t AS t WHERE t.Email IN (N't9leap@plan.local', N't9wrap@plan.local', N't9edge30@plan.local', N't9edge31@plan.local', N't9today@plan.local', N't9deleted@plan.local', N't9other@plan.local');

-- jubilees for @Today = 2027-06-01 (year 2027): 25 years = ordained in 2002, 40 = 1987, 50 = 1977; the neighbours 24/26, 39/41, 49/51 are not listed; 29 February 1987 does not exist: use 1987-03-01.
INSERT INTO Diocese.Person (UserId, DioceseId, MailingSameAsAddress) SELECT t.Id, @d, 1 FROM @t AS t WHERE t.Email LIKE N't9j%';
INSERT INTO Diocese.PersonSacrament (UserId, OrdinationDate)
SELECT t.Id, CASE t.Email WHEN N't9j25@plan.local' THEN '2002-12-31' WHEN N't9j24@plan.local' THEN '2003-01-01' WHEN N't9j26@plan.local' THEN '2001-12-31' WHEN N't9j40@plan.local' THEN '1987-03-01'
                           WHEN N't9j39@plan.local' THEN '1988-01-01' WHEN N't9j41@plan.local' THEN '1986-12-31' WHEN N't9j50@plan.local' THEN '1977-01-01' WHEN N't9j49@plan.local' THEN '1978-01-01'
                           WHEN N't9j51@plan.local' THEN '1976-12-31' WHEN N't9j40leap@plan.local' THEN '1988-02-29' END
FROM @t AS t WHERE t.Email LIKE N't9j%';

-- rights: role 1 sees people pages (Pastors 14), role 7 only the dashboard (1)
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (@d, 1, 14, 2), (@d, 7, 1, 1), (@d, 8, 15, 1), (@d, 9, 16, 0);

PRINT '--- D1: @Today 2027-02-20, role 1 (people): birthdays = Born Today 02-20 (turning 42), Leap Born 02-28 (29 Feb in a non-leap year, turning 47), Edge Thirty 03-22 (turning 52); NOT Edge ThirtyOne, Deleted, the other diocese. Jubilees: none for 2027-02';
EXEC Diocese.usp_Dashboard_Get @DioceseId = @d, @RoleId = 1, @Today = '2027-02-20';
PRINT '--- D2: @Today 2028-02-20 (leap year): Leap Born is listed on 2028-02-29 turning 48';
EXEC Diocese.usp_Dashboard_Get @DioceseId = @d, @RoleId = 1, @Today = '2028-02-20';
PRINT '--- D3: @Today 2026-12-20: Wrap Year (01-05) is listed on 2027-01-05 turning 37 (the year end is crossed)';
EXEC Diocese.usp_Dashboard_Get @DioceseId = @d, @RoleId = 1, @Today = '2026-12-20';
PRINT '--- D4: @Today 2027-06-01, role 1: the jubilees of 2027 by anniversary date: Golden J Fifty 2027-01-01, Ruby J Forty 2027-03-01, Silver J TwentyFive 2027-12-31; none of the neighbours 24/26/39/41/49/51';
EXEC Diocese.usp_Dashboard_Get @DioceseId = @d, @RoleId = 1, @Today = '2027-06-01';
PRINT '--- D5: @Today 2028-06-01 (year 2028, a leap year): jubilees of 2028: Golden FortyNine (1978), Ruby ThirtyNine (1988-01-01) and FortyLeap (1988-02-29 kept on 2028-02-29), Silver TwentyFour (2003); a 29 February anniversary is kept in a leap year';
EXEC Diocese.usp_Dashboard_Get @DioceseId = @d, @RoleId = 1, @Today = '2028-06-01';
PRINT '--- D6: @Today 2027-02-20, role 7 (dashboard only, no people page): CanSeePeople 0, birthdays and jubilees EMPTY, counts still shown';
EXEC Diocese.usp_Dashboard_Get @DioceseId = @d, @RoleId = 7, @Today = '2027-02-20';
PRINT '--- D7: role 9 (Deny row) and an unknown role 99: CanSeePeople 0 for both (counts only)';
EXEC Diocese.usp_Dashboard_Get @DioceseId = @d, @RoleId = 9, @Today = '2027-02-20';
EXEC Diocese.usp_Dashboard_Get @DioceseId = @d, @RoleId = 99, @Today = '2027-02-20';
PRINT '--- D8: the other diocese with role 1 (no rights there): empty person data; its own birthday never shows in diocese A (checked in D1)';
EXEC Diocese.usp_Dashboard_Get @DioceseId = @o, @RoleId = 1, @Today = '2027-02-20';

DECLARE @r TABLE (Result int);
DECLARE @fail int = 0;

-- announcements text: only the ids named, only live diocese announcements of this diocese
INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, CreatedBy) VALUES (@d, NULL, N'T9 A', N'text A', '2027-01-01', 1), (@d, NULL, N'T9 B', N'text B', '2027-01-01', 1), (@o, NULL, N'T9 O', N'text O', '2027-01-01', 1), (@d, @p1, N'T9 P', N'text P', '2027-01-01', 1);
DECLARE @ids nvarchar(max);
SET @ids = (SELECT CONCAT('[', STRING_AGG(CAST(Id AS nvarchar(20)), ','), ']') FROM dbo.Announcement WHERE Title IN (N'T9 A', N'T9 O', N'T9 P'));
PRINT '--- D10: the text of announcements T9 A, T9 O (other diocese) and T9 P (a parish announcement) is asked for: only T9 A comes back (last result set)';
EXEC Diocese.usp_Dashboard_Get @DioceseId = @d, @RoleId = 7, @AnnouncementIds = @ids, @Today = '2027-02-20';

-- transfers
DELETE FROM @r;
INSERT INTO dbo.PriestHistory (UserId, ParishId, RoleId, DateFrom, DateTo)
SELECT (SELECT Id FROM @t WHERE Email = N't9j25@plan.local'), @p1, 6, '2026-01-01', '2026-03-31'
UNION ALL SELECT (SELECT Id FROM @t WHERE Email = N't9j24@plan.local'), @p1, 6, '2026-04-01', NULL
UNION ALL SELECT (SELECT Id FROM @t WHERE Email = N't9j26@plan.local'), @p2, 6, '2025-01-01', '2025-12-31'
UNION ALL SELECT (SELECT Id FROM @t WHERE Email = N't9j40@plan.local'), @p2, 11, '2026-05-01', NULL;
PRINT '--- T1: range 2026-03-31 .. 2026-04-01: the posting ENDING on 2026-03-31 and the one STARTING on 2026-04-01 both overlap (2 rows) and the open posting of J Forty does not start before the range end? it starts 2026-05-01: not listed. Expected: TwentyFive (to 03-31), TwentyFour (from 04-01, open), total 2';
EXEC Diocese.usp_Report_Manage @ActionId = 8, @DioceseId = @d, @FromDate = '2026-03-31', @ToDate = '2026-04-01';
PRINT '--- T2: range 2025-12-31 .. 2025-12-31 (one day): only TwentySix (2025-01-01 .. 2025-12-31). Expected total 1';
EXEC Diocese.usp_Report_Manage @ActionId = 8, @DioceseId = @d, @FromDate = '2025-12-31', @ToDate = '2025-12-31';
PRINT '--- T3: no dates, @Today 2026-06-01: the last 12 months = 2025-06-01 .. 2026-06-01: TwentySix (ends 2025-12-31) yes, TwentyFive yes, TwentyFour (open) yes, Forty (2026-05-01, open) yes. Expected total 4, newest first: Forty, TwentyFour, TwentyFive, TwentySix';
EXEC Diocese.usp_Report_Manage @ActionId = 8, @DioceseId = @d, @Today = '2026-06-01';
PRINT '--- T4: the other diocese sees none (total 0), also with this diocese''s parish id';
EXEC Diocese.usp_Report_Manage @ActionId = 8, @DioceseId = @o, @ParishId = @p1, @FromDate = '2000-01-01', @ToDate = '2030-01-01';

-- directory: a deleted parish, an inactive association
UPDATE dbo.Parish SET IsDeleted = 1 WHERE Id = @p2;
INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive) VALUES (@d, 1, N'T9 Active Association', '2020-01-01', 1), (@d, 1, N'T9 Inactive Association', '2020-01-01', 0), (@d, 2, N'T9 Council', '2020-01-01', 1);
PRINT '--- R1: directory parishes: the deleted parish is not listed (total 1: T9 Parish One)';
EXEC Diocese.usp_Report_Manage @ActionId = 1, @DioceseId = @d;
PRINT '--- R2: directory associations: only T9 Active Association (the inactive one and the council are not listed), total 1';
EXEC Diocese.usp_Report_Manage @ActionId = 3, @DioceseId = @d;
PRINT '--- R3: unknown action 10 throws 50001';

-- custom reports
DECLARE @n int, @id int, @id2 int;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 1, @DioceseId = @d, @TypeId = 4, @Name = N'T9 Report', @Description = N'x', @Columns = N'[402,404]', @CreatedBy = 1;
SET @id = (SELECT Result FROM @r);
SELECT CASE WHEN @id > 0 THEN 'Pass C1 insert returns the new id' ELSE 'FAIL C1 insert' END AS Result;
SELECT CASE WHEN (SELECT Code FROM Diocese.CustomReport WHERE Id = @id) = CONCAT(N'CR/PR/DIO-', @d, N'/', @id) THEN 'Pass C2 the code is built from the diocese and the identity' ELSE 'FAIL C2 code' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 1, @DioceseId = @d, @TypeId = 4, @Name = N'  T9 REPORT ', @Columns = N'[402]';
SELECT CASE WHEN (SELECT Result FROM @r) = -99 THEN 'Pass C3 the same name (case and spaces ignored) for the same type is -99' ELSE 'FAIL C3' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 1, @DioceseId = @d, @TypeId = 5, @Name = N'T9 Report', @Columns = N'[501]';
SET @id2 = (SELECT Result FROM @r);
SELECT CASE WHEN @id2 > 0 AND (SELECT Code FROM Diocese.CustomReport WHERE Id = @id2) = CONCAT(N'CR/SR/DIO-', @d, N'/', @id2) THEN 'Pass C4 the same name for another type is allowed, code prefix SR' ELSE 'FAIL C4' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 1, @DioceseId = @o, @TypeId = 4, @Name = N'T9 Report', @Columns = N'[402]';
SELECT CASE WHEN (SELECT Result FROM @r) > 0 THEN 'Pass C5 another diocese may use the same name' ELSE 'FAIL C5' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 1, @DioceseId = @d, @TypeId = 4, @Name = N'T9 Bad', @Columns = N'[402,502]';
SELECT CASE WHEN (SELECT Result FROM @r) = -2 THEN 'Pass C6 a column of another type is -2' ELSE 'FAIL C6' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 1, @DioceseId = @d, @TypeId = 4, @Name = N'T9 Bad', @Columns = N'[402,402]';
SELECT CASE WHEN (SELECT Result FROM @r) = -2 THEN 'Pass C7 a repeated column is -2' ELSE 'FAIL C7' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 1, @DioceseId = @d, @TypeId = 4, @Name = N'T9 Bad', @Columns = N'[]';
SELECT CASE WHEN (SELECT Result FROM @r) = -2 THEN 'Pass C8 no column is -2' ELSE 'FAIL C8' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 1, @DioceseId = @d, @TypeId = 4, @Name = N'T9 Bad', @Columns = N'[401,402,403,404,405,406,407,408,409,410,411,412,413,414,415,416,417,418,419,420,421,422,423,424,425,426,427,428,429,430,431,432,433,434,435,436,437,438,439,440,441]';
SELECT CASE WHEN (SELECT Result FROM @r) = -2 THEN 'Pass C9 41 columns is -2' ELSE 'FAIL C9' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 1, @DioceseId = @d, @TypeId = 3, @Name = N'T9 Bad', @Columns = N'[402]';
SELECT CASE WHEN (SELECT Result FROM @r) = -3 THEN 'Pass C10 a type that is not offered is -3' ELSE 'FAIL C10' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 2, @DioceseId = @d, @Id = @id, @Name = N'T9 Renamed', @Description = NULL, @Columns = N'[404,402,417]', @UpdatedBy = 1;
SELECT CASE WHEN (SELECT Result FROM @r) = 1 AND (SELECT COUNT(*) FROM Diocese.CustomReportColumn WHERE ReportId = @id) = 3 AND (SELECT TypeId FROM Diocese.CustomReport WHERE Id = @id) = 4 THEN 'Pass C11 update replaces the columns, keeps the type' ELSE 'FAIL C11' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 2, @DioceseId = @o, @Id = @id, @Name = N'T9 Stolen', @Columns = N'[402]';
SELECT CASE WHEN (SELECT Result FROM @r) = 0 AND (SELECT Name FROM Diocese.CustomReport WHERE Id = @id) = N'T9 Renamed' THEN 'Pass C12 another diocese cannot update the report (0), nothing changed' ELSE 'FAIL C12' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 2, @DioceseId = @d, @Id = @id, @Name = N'T9 Report', @Columns = N'[402]';
SELECT CASE WHEN (SELECT Result FROM @r) = 1 THEN 'Pass C13 a report may take back its own earlier name' ELSE 'FAIL C13' END AS Result;
EXEC Diocese.usp_CustomReport_Manage @ActionId = 4, @DioceseId = @d, @Id = @id;
PRINT '--- C14: get by id in the other diocese: both result sets empty';
EXEC Diocese.usp_CustomReport_Manage @ActionId = 4, @DioceseId = @o, @Id = @id;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 3, @DioceseId = @o, @Id = @id, @UpdatedBy = 1;
SELECT CASE WHEN (SELECT Result FROM @r) = 0 AND (SELECT IsDeleted FROM Diocese.CustomReport WHERE Id = @id) = 0 THEN 'Pass C15 another diocese cannot delete (0)' ELSE 'FAIL C15' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 3, @DioceseId = @d, @Id = @id, @UpdatedBy = 1;
SELECT CASE WHEN (SELECT Result FROM @r) = 1 AND (SELECT IsDeleted FROM Diocese.CustomReport WHERE Id = @id) = 1 THEN 'Pass C16 delete is a soft delete (1)' ELSE 'FAIL C16' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 3, @DioceseId = @d, @Id = @id, @UpdatedBy = 1;
SELECT CASE WHEN (SELECT Result FROM @r) = 0 THEN 'Pass C17 deleting twice is 0' ELSE 'FAIL C17' END AS Result;
DELETE FROM @r; INSERT @r EXEC Diocese.usp_CustomReport_Manage @ActionId = 1, @DioceseId = @d, @TypeId = 4, @Name = N'T9 Report', @Columns = N'[402]';
SELECT CASE WHEN (SELECT Result FROM @r) > 0 THEN 'Pass C18 a deleted report frees its name' ELSE 'FAIL C18' END AS Result;
SET @n = (SELECT COUNT(*) FROM Diocese.CustomReportColumnCatalog WHERE IsActive = 1);
SELECT CASE WHEN (SELECT COUNT(*) FROM Diocese.CustomReportColumnCatalog WHERE TypeId = 4) = 55 AND (SELECT COUNT(*) FROM Diocese.CustomReportColumnCatalog WHERE TypeId = 5) = 28 AND (SELECT COUNT(*) FROM Diocese.CustomReportColumnCatalog WHERE TypeId = 6) = 56 AND (SELECT COUNT(*) FROM Diocese.CustomReportColumnCatalog WHERE TypeId = 7) = 56 THEN 'Pass C19 catalogue sizes 55, 28, 56, 56' ELSE 'FAIL C19' END AS Result;
SELECT CASE WHEN NOT EXISTS (SELECT 1 FROM Diocese.CustomReportColumnCatalog WHERE Id <> TypeId * 100 + SortOrder) THEN 'Pass C20 every catalogue id is type x 100 + its position' ELSE 'FAIL C20' END AS Result;

-- run: 3 chosen columns for the 16 pastors of the diocese = 48 cells (+ the deleted user is excluded)
PRINT '--- U1: run Pastor, columns 404,402,408, page size 3, search none: the cells are RowNo 1..3 x the three columns in the order sent (9 cells), total = live pastors of the diocese (15: the deleted one excluded)';
EXEC Diocese.usp_CustomReport_Run @DioceseId = @d, @TypeId = 4, @Columns = N'[404,402,408]', @PageSize = 3;
PRINT '--- U2: a column of another type (502) and an unknown one (999) are ignored: only 402 is returned (3 cells), never an error';
EXEC Diocese.usp_CustomReport_Run @DioceseId = @d, @TypeId = 4, @Columns = N'[502,999,402]', @PageSize = 3;
PRINT '--- U3: no usable column: no cells and total 0';
EXEC Diocese.usp_CustomReport_Run @DioceseId = @d, @TypeId = 4, @Columns = N'[502]';
PRINT '--- U4: the other diocese: only its own pastor (total 1)';
EXEC Diocese.usp_CustomReport_Run @DioceseId = @o, @TypeId = 4, @Columns = N'[402]';
PRINT '--- U5: a type with no people in this diocese (Religious Men): no cells, total 0';
EXEC Diocese.usp_CustomReport_Run @DioceseId = @d, @TypeId = 6, @Columns = N'[602]';

-- The cases that throw run last: a THROW inside a procedure (XACT_ABORT ON) dooms the transaction, which is only rolled back afterwards.
BEGIN TRY
    EXEC Diocese.usp_Dashboard_Get @DioceseId = @d, @RoleId = 1, @AnnouncementIds = N'{"a":1}';
    PRINT 'FAIL D9 an object as the announcement ids was not refused';
    SET @fail += 1;
END TRY
BEGIN CATCH
    PRINT CASE WHEN ERROR_NUMBER() = 50003 THEN 'Pass D9 announcement ids that are not a JSON array throw 50003' ELSE 'FAIL D9 wrong error' END;
END CATCH
BEGIN TRY
    EXEC Diocese.usp_Report_Manage @ActionId = 10, @DioceseId = @d;
    PRINT 'FAIL R3 no error';
    SET @fail += 1;
END TRY
BEGIN CATCH
    PRINT CASE WHEN ERROR_NUMBER() = 50001 THEN 'Pass R3 unknown ActionId throws 50001' ELSE 'FAIL R3 wrong error' END;
END CATCH
BEGIN TRY
    EXEC Diocese.usp_CustomReport_Manage @ActionId = 7, @DioceseId = @d;
    PRINT 'FAIL C21 no error';
    SET @fail += 1;
END TRY
BEGIN CATCH
    PRINT CASE WHEN ERROR_NUMBER() = 50001 THEN 'Pass C21 unknown ActionId throws 50001' ELSE 'FAIL C21 wrong error' END;
END CATCH
BEGIN TRY
    EXEC Diocese.usp_CustomReport_Run @DioceseId = @d, @TypeId = 4, @Columns = N'{"a":1}';
    PRINT 'FAIL U6 no error';
    SET @fail += 1;
END TRY
BEGIN CATCH
    PRINT CASE WHEN ERROR_NUMBER() = 50003 THEN 'Pass U6 columns that are not a JSON array throw 50003' ELSE 'FAIL U6 wrong error' END;
END CATCH
PRINT CONCAT('failures counted in blocks that use TRY: ', @fail);
ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Name LIKE N'ZZ Phase9 %') AS LeftOverDioceses, (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N't9%@plan.local') AS LeftOverUsers,
       (SELECT COUNT(*) FROM Diocese.CustomReport WHERE Name LIKE N'T9 %') AS LeftOverReports, (SELECT COUNT(*) FROM dbo.Announcement WHERE Title LIKE N'T9 %') AS LeftOverAnnouncements;
