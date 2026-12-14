-- Database test of script 864 (the Today and Catholic resources tabs of the member Prayer page): the seeded liturgical days, Angelus and links, Parish.usp_PrayerToday_Get, Parish.usp_Candle_Manage
-- (light 1, already burning -1, a candle that went out lets the user light another), Parish.usp_PrayerJournal_Manage actions 1 to 3 (add returns the new id, an empty entry returns 0, delete returns
-- 1 or 0, the list is only the caller's own and newest first) and Parish.usp_Resource_Get; the unknown-action THROWs. Fictional data (a temporary diocese, two parishes, two users); the procedures read
-- the server's UTC date. Nothing is left behind: one transaction that is rolled back (the real liturgical row of today is removed inside it and comes back with the rollback). The results are kept in a
-- table VARIABLE (a rollback does not undo it). The THROW cases run after the rollback because a THROW dooms an open transaction.
-- usp_PrayerToday_Get returns five result sets, usp_Resource_Get two and the journal list two, so they are printed for inspection (Today: the parish's own liturgical row for the parish, the church-wide
-- row for the other parish, the candle count and the caller's expiry, the joined novena in progress; Resources: the church-wide links, the parish's own link and its items); every other check goes
-- through the tables and the Result codes.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-864-today-resources.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
DECLARE @x TABLE (Result int);
DECLARE @d int, @p int, @p2 int, @uA int, @uB int, @today date = CAST(SYSUTCDATETIME() AS date), @id1 int, @id2 int, @nov int;

BEGIN TRANSACTION;

-- Seed.
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'864 seed: liturgical days of 2026-12-08 and 2026-12-09 (church-wide)', N'2', CAST(COUNT(1) AS nvarchar(10)) FROM Parish.LiturgicalDay WHERE ParishId IS NULL AND DayDate IN ('2026-12-08', '2026-12-09') AND IsDeleted = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'864 seed: the Angelus has a title and a multi-line body', N'The Angelus | 1', CONCAT(Title, N' | ', CASE WHEN Body LIKE N'%' + NCHAR(10) + N'%' THEN 1 ELSE 0 END) FROM Parish.DailyPrayer WHERE Code = N'Angelus';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'864 seed: five church-wide links of Kind 1', N'5', CAST(COUNT(1) AS nvarchar(10)) FROM Parish.CatholicResource WHERE ParishId IS NULL AND Kind = 1 AND IsDeleted = 0;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Today Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZTDP1', N'ZZ Today Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZTDP2', N'ZZ Today Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.td.a@test.local', 0x01, N'Mia', N'Member', 10);
SET @uA = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.td.b@test.local', 0x01, N'Bob', N'Brown', 10);
SET @uB = SCOPE_IDENTITY();

-- Liturgical day of today: a church-wide row and a parish row that replaces it for that parish only; a second church-wide row for the same day is refused.
DELETE FROM Parish.LiturgicalDay WHERE DayDate = @today;
INSERT INTO Parish.LiturgicalDay (ParishId, DayDate, Title, Details) VALUES (NULL, @today, N'ZZ Church Day', N'church details');
INSERT INTO Parish.LiturgicalDay (ParishId, DayDate, Title, Details) VALUES (@p, @today, N'ZZ Parish Day', N'Masses 8:00 AM');
BEGIN TRY
    INSERT INTO Parish.LiturgicalDay (ParishId, DayDate, Title) VALUES (NULL, @today, N'ZZ Duplicate');
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'day: a second church-wide row for the same date is refused', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'day: a second church-wide row for the same date is refused', N'refused', N'refused');
END CATCH

-- A novena the user A joined that is in progress today (day 3 of 9).
INSERT INTO Parish.Novena (ParishId, Title, StartDate, EndDate, Prayer) VALUES (@p, N'ZZ Today Novena', DATEADD(DAY, -2, @today), DATEADD(DAY, 6, @today), N'Prayer'); SET @nov = SCOPE_IDENTITY();
INSERT INTO Parish.NovenaMember (NovenaId, UserId) VALUES (@nov, @uA);

-- Candle: light 1, again -1, the other user 1; an expired candle lets the same user light again.
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Candle_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @Intention = N'Private intention';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'candle: light -> 1', N'1', CAST(Result AS nvarchar(10)) FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'candle: the intention is stored and it burns 24 hours', N'Private intention | 24', CONCAT(Intention, N' | ', DATEDIFF(HOUR, LitAt, ExpiresAt)) FROM Parish.PrayerCandle WHERE UserId = @uA;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Candle_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @Intention = N'Again';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'candle: a second candle while one burns -> -1', N'-1', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Candle_Manage @ActionId = 1, @ParishId = @p, @UserId = @uB;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'candle: another user lights one -> 1', N'1', CAST(Result AS nvarchar(10)) FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'candle: two candles in the parish', N'2', CAST(COUNT(1) AS nvarchar(10)) FROM Parish.PrayerCandle WHERE ParishId = @p;
UPDATE Parish.PrayerCandle SET LitAt = DATEADD(HOUR, -30, SYSUTCDATETIME()), ExpiresAt = DATEADD(HOUR, -6, SYSUTCDATETIME()) WHERE UserId = @uA;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Candle_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'candle: after the first one went out the user may light another -> 1', N'1', CAST(Result AS nvarchar(10)) FROM @x;

-- Printed for inspection: Today for the parish (ZZ Parish Day, 2 candles burning, the caller's expiry, the novena day 3 of 9, the Angelus) and for the other parish (ZZ Church Day, no novena).
EXEC Parish.usp_PrayerToday_Get @ParishId = @p, @UserId = @uA;
EXEC Parish.usp_PrayerToday_Get @ParishId = @p2, @UserId = @uB;

-- Journal: add returns the new id, an empty or blank entry returns 0 and stores nothing, the list is the caller's own, newest first.
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_PrayerJournal_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Entry = N'  First entry  ';
SELECT @id1 = Result FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'journal: add -> a new id, the text is trimmed and dated today', N'1 | First entry | ' + CONVERT(nvarchar(10), @today, 23), CONCAT(CASE WHEN @id1 > 0 THEN 1 ELSE 0 END, N' | ', Entry, N' | ', CONVERT(nvarchar(10), EntryDate, 23))
FROM Parish.PrayerJournalEntry WHERE Id = @id1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_PrayerJournal_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Entry = N'Second entry';
SELECT @id2 = Result FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_PrayerJournal_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Entry = N'   ';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'journal: a blank entry -> 0 and nothing stored', N'0 | 2', CONCAT((SELECT Result FROM @x), N' | ', (SELECT COUNT(1) FROM Parish.PrayerJournalEntry WHERE UserId = @uA));
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_PrayerJournal_Manage @ActionId = 2, @ParishId = @p, @UserId = @uB, @Entry = N'Bob entry';
-- Printed for inspection: user A sees "Second entry" then "First entry" (newest first) and a count of 2; user B sees only "Bob entry".
EXEC Parish.usp_PrayerJournal_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @PageNumber = 1, @PageSize = 10;
EXEC Parish.usp_PrayerJournal_Manage @ActionId = 1, @ParishId = @p, @UserId = @uB, @PageNumber = 1, @PageSize = 10;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_PrayerJournal_Manage @ActionId = 3, @ParishId = @p, @UserId = @uB, @Id = @id1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'journal: deleting another user''s entry -> 0, it stays', N'0 | 0', CONCAT((SELECT Result FROM @x), N' | ', (SELECT CAST(IsDeleted AS int) FROM Parish.PrayerJournalEntry WHERE Id = @id1));
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_PrayerJournal_Manage @ActionId = 3, @ParishId = @p, @UserId = @uA, @Id = @id1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'journal: deleting the own entry -> 1 (soft delete)', N'1 | 1', CONCAT((SELECT Result FROM @x), N' | ', (SELECT CAST(IsDeleted AS int) FROM Parish.PrayerJournalEntry WHERE Id = @id1));
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_PrayerJournal_Manage @ActionId = 3, @ParishId = @p, @UserId = @uA, @Id = @id1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'journal: deleting it again -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_PrayerJournal_Manage @ActionId = 3, @ParishId = @p2, @UserId = @uA, @Id = @id2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'journal: deleting through another parish -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;

-- Resources: the church-wide links, the parish's own link and its items; the other parish sees neither.
INSERT INTO Parish.CatholicResource (ParishId, Kind, Title, Url, SortOrder) VALUES (@p, 1, N'ZZ Parish Link', N'https://example.test/', 99);
INSERT INTO Parish.CatholicResource (ParishId, Kind, Title, Description, SortOrder) VALUES (@p, 2, N'ZZ Parish Item', N'Request visits', 1);
INSERT INTO Parish.CatholicResource (ParishId, Kind, Title, SortOrder, IsDeleted) VALUES (@p, 2, N'ZZ Deleted Item', 2, 1);
BEGIN TRY
    INSERT INTO Parish.CatholicResource (ParishId, Kind, Title) VALUES (NULL, 2, N'ZZ Church Item');
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'resource: a parish item without a parish is refused', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'resource: a parish item without a parish is refused', N'refused', N'refused');
END CATCH
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'resource: the parish sees 6 links and 1 item, the other parish 5 links and 0 items', N'6 | 1 | 5 | 0', CONCAT(
       (SELECT COUNT(1) FROM Parish.CatholicResource WHERE Kind = 1 AND IsDeleted = 0 AND (ParishId IS NULL OR ParishId = @p)), N' | ',
       (SELECT COUNT(1) FROM Parish.CatholicResource WHERE Kind = 2 AND IsDeleted = 0 AND ParishId = @p), N' | ',
       (SELECT COUNT(1) FROM Parish.CatholicResource WHERE Kind = 1 AND IsDeleted = 0 AND (ParishId IS NULL OR ParishId = @p2)), N' | ',
       (SELECT COUNT(1) FROM Parish.CatholicResource WHERE Kind = 2 AND IsDeleted = 0 AND ParishId = @p2));
-- Printed for inspection: the parish gets 6 links (ZZ Parish Link last) and the item ZZ Parish Item (the deleted one is absent); the other parish gets the 5 church-wide links and no items.
EXEC Parish.usp_Resource_Get @ParishId = @p;
EXEC Parish.usp_Resource_Get @ParishId = @p2;

ROLLBACK TRANSACTION;

-- The THROW cases run after the rollback (a THROW dooms an open transaction).
BEGIN TRY
    EXEC Parish.usp_Candle_Manage @ActionId = 99, @ParishId = 1, @UserId = 1;
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'candle: unknown ActionId throws 50001', N'50001', N'no error');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'candle: unknown ActionId throws 50001', N'50001', CAST(ERROR_NUMBER() AS nvarchar(10)));
END CATCH
BEGIN TRY
    EXEC Parish.usp_PrayerJournal_Manage @ActionId = 99, @ParishId = 1, @UserId = 1;
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'journal: unknown ActionId throws 50001', N'50001', N'no error');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'journal: unknown ActionId throws 50001', N'50001', CAST(ERROR_NUMBER() AS nvarchar(10)));
END CATCH

INSERT INTO @r (CaseName, Expected, Actual) SELECT N'nothing is left behind', N'0', CAST(COUNT(1) AS nvarchar(10)) FROM dbo.Diocese WHERE Name = N'ZZ Today Test Diocese';

SELECT Seq, CaseName, Expected, Actual, Pass FROM @r ORDER BY Seq;
GO
