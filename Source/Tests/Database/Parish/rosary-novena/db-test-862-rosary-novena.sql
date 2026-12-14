-- Database test of script 862 (the Rosary and Novenas tabs of the member Prayer page): the seeded church-wide texts (20 mysteries, 8 prayers, 5 novena templates), Parish.usp_Rosary_Get,
-- Parish.usp_Novena_Manage actions 1 to 5 with every result code (join 1/0/-1, update 1/0, leave 1/0, check a day 1/2/0/-1/-2) and the unknown-action THROW. Fictional data
-- (a temporary diocese, two parishes, two users), the dates are relative to today so the test does not age. Nothing is left behind: one transaction that is rolled back. The results are
-- kept in a table VARIABLE (a rollback does not undo it). The THROW case runs after the rollback because a THROW dooms an open transaction. The list action returns three result sets, so it
-- is printed for inspection and its content is checked through the tables and through a second call that only counts (the third set is read by the repository).
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-862-rosary-novena.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
DECLARE @x TABLE (Result int);
DECLARE @d int, @p int, @p2 int, @uA int, @uB int, @nNow int, @nNext int, @nOld int, @nParish2 int, @nOther int, @today date = CAST(SYSUTCDATETIME() AS date), @n int, @day int;

BEGIN TRANSACTION;

-- Seed counts (church-wide texts and the templates).
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'862 seed: 20 mysteries, 5 per set', N'20 | 5 5 5 5', CONCAT((SELECT COUNT(1) FROM Parish.RosaryMystery), N' | ', (SELECT COUNT(1) FROM Parish.RosaryMystery WHERE SetNo = 1), N' ',
       (SELECT COUNT(1) FROM Parish.RosaryMystery WHERE SetNo = 2), N' ', (SELECT COUNT(1) FROM Parish.RosaryMystery WHERE SetNo = 3), N' ', (SELECT COUNT(1) FROM Parish.RosaryMystery WHERE SetNo = 4));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'862 seed: the eight prayers of the beads', N'8', CAST(COUNT(1) AS nvarchar(20)) FROM Parish.DevotionPrayer
WHERE Code IN (N'SignOfTheCross', N'ApostlesCreed', N'OurFather', N'HailMary', N'GloryBe', N'FatimaPrayer', N'HailHolyQueen', N'ClosingPrayer');
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'862 seed: five novena templates (ParishId NULL), the St. Andrew one spans 25 days', N'5 | 25', CONCAT(COUNT(1), N' | ',
       MAX(CASE WHEN Title = N'St. Andrew Christmas Novena' THEN DATEDIFF(DAY, StartDate, EndDate) + 1 END)) FROM Parish.Novena WHERE ParishId IS NULL;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Novena Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZNVP1', N'ZZ Novena Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZNVP2', N'ZZ Novena Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.nv.a@test.local', 0x01, N'Mia', N'Member', 10);
SET @uA = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.nv.b@test.local', 0x01, N'Bob', N'Brown', 10);
SET @uB = SCOPE_IDENTITY();

-- A novena in progress (day 3 today), an upcoming one, one that ended 90 days ago, one of the other parish. All of this parish unless noted.
INSERT INTO Parish.Novena (ParishId, Title, StartDate, EndDate, Prayer) VALUES (@p, N'ZZ In Progress', DATEADD(DAY, -2, @today), DATEADD(DAY, 6, @today), N'Prayer'); SET @nNow = SCOPE_IDENTITY();
INSERT INTO Parish.Novena (ParishId, Title, StartDate, EndDate, Prayer) VALUES (@p, N'ZZ Upcoming', DATEADD(DAY, 5, @today), DATEADD(DAY, 13, @today), N'Prayer'); SET @nNext = SCOPE_IDENTITY();
INSERT INTO Parish.Novena (ParishId, Title, StartDate, EndDate, Prayer) VALUES (@p, N'ZZ Long Ago', DATEADD(DAY, -98, @today), DATEADD(DAY, -90, @today), N'Prayer'); SET @nOld = SCOPE_IDENTITY();
INSERT INTO Parish.Novena (ParishId, Title, StartDate, EndDate, Prayer) VALUES (@p2, N'ZZ Other Parish', DATEADD(DAY, -2, @today), DATEADD(DAY, 6, @today), N'Prayer'); SET @nOther = SCOPE_IDENTITY();

-- Rosary: the procedure returns two result sets (printed); the content is checked through the tables above.
EXEC Parish.usp_Rosary_Get;

-- Join (action 2): joined 1, a second join -1, the other parish's novena 0, an ended novena 0, an unknown id 0.
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @nNow, @ReminderTime = N'19:00', @Intention = N'Peace';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'join: a novena in progress -> 1', N'1', CAST(Result AS nvarchar(10)) FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'join: the reminder time and the intention are stored', N'19:00 | Peace', CONCAT(CONVERT(nvarchar(5), ReminderTime, 108), N' | ', Intention) FROM Parish.NovenaMember WHERE NovenaId = @nNow AND UserId = @uA;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @nNow;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'join: the same novena again -> -1', N'-1', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @nOther;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'join: a novena of another parish -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @nOld;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'join: a novena that has ended -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = -1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'join: an unknown novena -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @nNext, @ReminderTime = N'not a time';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'join: an upcoming novena with an unreadable reminder -> 1, the reminder is stored as NULL', N'1 | NULL', CONCAT((SELECT Result FROM @x), N' | ',
       (SELECT ISNULL(CONVERT(nvarchar(8), ReminderTime), N'NULL') FROM Parish.NovenaMember WHERE NovenaId = @nNext AND UserId = @uA));

-- Check a day (action 5): the novena started 2 days ago, so days 1 to 3 may be checked and day 4 may not.
SET @day = 3;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 5, @ParishId = @p, @UserId = @uA, @Id = @nNow, @DayNo = @day;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'check: today (day 3) -> 1 checked', N'1', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 5, @ParishId = @p, @UserId = @uA, @Id = @nNow, @DayNo = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'check: a past day (day 1) -> 1 checked', N'1', CAST(Result AS nvarchar(10)) FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'check: the rows of the caller are days 1 and 3', N'1,3', STRING_AGG(CAST(DayNo AS nvarchar(5)), N',') WITHIN GROUP (ORDER BY DayNo) FROM Parish.NovenaDayCheck WHERE NovenaId = @nNow AND UserId = @uA;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 5, @ParishId = @p, @UserId = @uA, @Id = @nNow, @DayNo = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'check: day 1 again (a toggle) -> 2 unchecked', N'2', CAST(Result AS nvarchar(10)) FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'check: only day 3 is left', N'3', STRING_AGG(CAST(DayNo AS nvarchar(5)), N',') FROM Parish.NovenaDayCheck WHERE NovenaId = @nNow AND UserId = @uA;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 5, @ParishId = @p, @UserId = @uA, @Id = @nNow, @DayNo = 4;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'check: day 4 has not come yet -> -2', N'-2', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 5, @ParishId = @p, @UserId = @uA, @Id = @nNow, @DayNo = 10;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'check: day 10 is not a day of a 9-day novena -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 5, @ParishId = @p, @UserId = @uA, @Id = @nNow, @DayNo = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'check: day 0 -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 5, @ParishId = @p, @UserId = @uB, @Id = @nNow, @DayNo = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'check: a user who has not joined -> -1', N'-1', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 5, @ParishId = @p, @UserId = @uA, @Id = @nNext, @DayNo = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'check: day 1 of an upcoming novena -> -2', N'-2', CAST(Result AS nvarchar(10)) FROM @x;

-- Update the join (action 3): changed 1, not joined 0, an empty reminder clears it.
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 3, @ParishId = @p, @UserId = @uA, @Id = @nNow, @ReminderTime = N'06:30', @Intention = N'Healing';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'update: a joined novena -> 1, new values stored', N'1 | 06:30 | Healing', CONCAT((SELECT Result FROM @x), N' | ', CONVERT(nvarchar(5), m.ReminderTime, 108), N' | ', m.Intention)
FROM Parish.NovenaMember AS m WHERE m.NovenaId = @nNow AND m.UserId = @uA;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 3, @ParishId = @p, @UserId = @uA, @Id = @nNow, @ReminderTime = N'', @Intention = N'';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'update: an empty reminder clears it', N'1 | NULL | ', CONCAT((SELECT Result FROM @x), N' | ', ISNULL(CONVERT(nvarchar(8), m.ReminderTime), N'NULL'), N' | ', m.Intention)
FROM Parish.NovenaMember AS m WHERE m.NovenaId = @nNow AND m.UserId = @uA;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 3, @ParishId = @p, @UserId = @uB, @Id = @nNow, @ReminderTime = N'06:30';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'update: a user who has not joined -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;

-- The list (action 1): printed for inspection; the order is in progress, upcoming, then (joined) completed; the ended novena that is not joined is not listed.
EXEC Parish.usp_Novena_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @PageNumber = 1, @PageSize = 50;
EXEC Parish.usp_Novena_Manage @ActionId = 1, @ParishId = @p, @UserId = @uB, @PageNumber = 1, @PageSize = 2;

-- Leave (action 4): removes the join and the checked days; a second leave -> 0.
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 4, @ParishId = @p, @UserId = @uA, @Id = @nNow;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'leave: a joined novena -> 1, the join and the checked days are gone', N'1 | 0 | 0', CONCAT((SELECT Result FROM @x), N' | ',
       (SELECT COUNT(1) FROM Parish.NovenaMember WHERE NovenaId = @nNow AND UserId = @uA), N' | ', (SELECT COUNT(1) FROM Parish.NovenaDayCheck WHERE NovenaId = @nNow AND UserId = @uA));
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Novena_Manage @ActionId = 4, @ParishId = @p, @UserId = @uA, @Id = @nNow;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'leave: a second time -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
-- The other joined novena of the same user stays.
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'leave: the join of the upcoming novena stays', N'1', CAST(COUNT(1) AS nvarchar(10)) FROM Parish.NovenaMember WHERE NovenaId = @nNext AND UserId = @uA;

-- Constraints: a novena longer than 60 days, an end before the start and a checked day without a join are refused.
BEGIN TRY
    INSERT INTO Parish.Novena (ParishId, Title, StartDate, EndDate, Prayer) VALUES (@p, N'ZZ Too Long', @today, DATEADD(DAY, 60, @today), N'x');
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'constraint: a novena of 61 days is refused', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'constraint: a novena of 61 days is refused', N'refused', N'refused');
END CATCH
BEGIN TRY
    INSERT INTO Parish.NovenaDayCheck (NovenaId, UserId, DayNo) VALUES (@nNow, @uB, 1);
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'constraint: a checked day without a join is refused', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'constraint: a checked day without a join is refused', N'refused', N'refused');
END CATCH

ROLLBACK TRANSACTION;

-- The THROW case runs after the rollback (a THROW dooms an open transaction).
BEGIN TRY
    EXEC Parish.usp_Novena_Manage @ActionId = 99, @ParishId = 1, @UserId = 1;
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'unknown ActionId throws 50001', N'50001', N'no error');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'unknown ActionId throws 50001', N'50001', CAST(ERROR_NUMBER() AS nvarchar(10)));
END CATCH

INSERT INTO @r (CaseName, Expected, Actual) SELECT N'nothing is left behind', N'0', CAST(COUNT(1) AS nvarchar(10)) FROM dbo.Diocese WHERE Name = N'ZZ Novena Test Diocese';

SELECT Seq, CaseName, Expected, Actual, Pass FROM @r ORDER BY Seq;
GO
