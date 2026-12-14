-- Database test of script 865 (the Livestream & videos tab and the adoration hours of the member Prayer page): Parish.usp_Livestream_Get (featured event: just ended, live, next; the upcoming list;
-- homilies; formation videos with the caller's progress), Parish.usp_Video_Manage (save progress, a watched video stays watched, an unknown video or status gives 0), Parish.usp_Adoration_Manage
-- actions 1 to 3 (the day with adorers, sign up 1, again -1, a past or foreign hour 0, cancel 1 then 0) and the unknown-action THROWs. Fictional data (a temporary diocese, two parishes, two users).
-- Nothing is left behind: one transaction that is rolled back. The results are kept in a table VARIABLE (a rollback does not undo it). The THROW cases run after the rollback.
-- usp_Livestream_Get returns four result sets and the adoration get two, so they are printed for inspection (Livestream, case "ended": featured = the event of 3 hours ago with Status 3, upcoming =
-- the two later events, homilies = newest first, videos = category rows with Progress 0/1/2); every other check goes through the tables and the Result codes.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-865-livestream-adoration.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
DECLARE @x TABLE (Result int);
DECLARE @d int, @p int, @p2 int, @uA int, @uB int, @now datetime2(0) = SYSUTCDATETIME(), @today date = CAST(SYSUTCDATETIME() AS date), @v1 int, @v2 int, @h1 int, @h2 int, @hPast int, @hOther int;

BEGIN TRANSACTION;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Live Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZTLP1', N'ZZ Live Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZTLP2', N'ZZ Live Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.lv.a@test.local', 0x01, N'Mia', N'Member', 10);
SET @uA = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.lv.b@test.local', 0x01, N'Bob', N'Brown', 10);
SET @uB = SCOPE_IDENTITY();

-- Events: one that ended 2 hours ago (started 3 hours ago), two upcoming; a deleted one and another parish's one are ignored. The end must not precede the start.
INSERT INTO Parish.LivestreamEvent (ParishId, Title, Presider, StartsAt, EndsAt, WhenText, Tag, ReplayUrl) VALUES (@p, N'ZZ Ended Mass', N'Fr. A', DATEADD(HOUR, -3, @now), DATEADD(HOUR, -2, @now), N'Today', N'Today', N'https://example.test/replay');
INSERT INTO Parish.LivestreamEvent (ParishId, Title, StartsAt, EndsAt, WhenText, Tag) VALUES (@p, N'ZZ Later Mass', DATEADD(DAY, 2, @now), DATEADD(HOUR, 49, @now), N'Every Sunday', N'Weekly');
INSERT INTO Parish.LivestreamEvent (ParishId, Title, StartsAt, EndsAt, WhenText, Tag) VALUES (@p, N'ZZ Christmas Mass', DATEADD(DAY, 9, @now), DATEADD(HOUR, 217, @now), N'Christmas Eve', N'Christmas');
INSERT INTO Parish.LivestreamEvent (ParishId, Title, StartsAt, EndsAt, IsDeleted) VALUES (@p, N'ZZ Deleted Mass', DATEADD(DAY, 1, @now), DATEADD(HOUR, 25, @now), 1);
INSERT INTO Parish.LivestreamEvent (ParishId, Title, StartsAt, EndsAt) VALUES (@p2, N'ZZ Other Parish Mass', DATEADD(HOUR, 1, @now), DATEADD(HOUR, 2, @now));
BEGIN TRY
    INSERT INTO Parish.LivestreamEvent (ParishId, Title, StartsAt, EndsAt) VALUES (@p, N'ZZ Backwards', @now, DATEADD(HOUR, -1, @now));
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'event: an end before the start is refused', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'event: an end before the start is refused', N'refused', N'refused');
END CATCH
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'event: the featured one of the parish is the ended Mass with Status 3', N'ZZ Ended Mass | 3', CONCAT(Title, N' | ', Status)
FROM (SELECT TOP (1) Title, CAST(CASE WHEN StartsAt > @now THEN 1 WHEN EndsAt >= @now THEN 2 ELSE 3 END AS int) AS Status FROM Parish.LivestreamEvent
      WHERE ParishId = @p AND IsDeleted = 0 AND StartsAt <= @now AND StartsAt >= DATEADD(HOUR, -24, @now) ORDER BY StartsAt DESC) AS f;

-- Videos: two homilies and three formation videos (one deleted).
INSERT INTO Parish.ParishVideo (ParishId, Kind, Title, Subtitle, DurationSeconds, PublishedOn) VALUES (@p, 1, N'ZZ Old Homily', N'Nov 22', 725, DATEADD(DAY, -17, @today));
INSERT INTO Parish.ParishVideo (ParishId, Kind, Title, Subtitle, DurationSeconds, PublishedOn) VALUES (@p, 1, N'ZZ New Homily', N'Dec 6', 702, DATEADD(DAY, -3, @today));
INSERT INTO Parish.ParishVideo (ParishId, Kind, Title, Category, DurationSeconds, PublishedOn, SortOrder) VALUES (@p, 2, N'ZZ Baptism', N'Sacraments', 372, @today, 1); SET @v1 = SCOPE_IDENTITY();
INSERT INTO Parish.ParishVideo (ParishId, Kind, Title, Category, DurationSeconds, PublishedOn, SortOrder) VALUES (@p, 2, N'ZZ The Mass', N'The Mass', 750, @today, 2); SET @v2 = SCOPE_IDENTITY();
INSERT INTO Parish.ParishVideo (ParishId, Kind, Title, Category, PublishedOn, SortOrder, IsDeleted) VALUES (@p, 2, N'ZZ Deleted Video', N'Kids', @today, 3, 1);
BEGIN TRY
    INSERT INTO Parish.ParishVideo (ParishId, Kind, Title, PublishedOn) VALUES (@p, 3, N'ZZ Bad Kind', @today);
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'video: a kind other than 1 and 2 is refused', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'video: a kind other than 1 and 2 is refused', N'refused', N'refused');
END CATCH

-- Progress: 2 (continue) -> 1; 1 (watched) -> 1; then 2 again keeps it watched; status 3 and an unknown video give 0; a video of another parish gives 0.
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Video_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @Id = @v1, @Status = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'progress: continue watching -> 1, stored as 2', N'1 | 2', CONCAT((SELECT Result FROM @x), N' | ', (SELECT Status FROM Parish.VideoProgress WHERE VideoId = @v1 AND UserId = @uA));
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Video_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @Id = @v1, @Status = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'progress: marked watched -> stored as 1', N'1 | 1', CONCAT((SELECT Result FROM @x), N' | ', (SELECT Status FROM Parish.VideoProgress WHERE VideoId = @v1 AND UserId = @uA));
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Video_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @Id = @v1, @Status = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'progress: a watched video stays watched', N'1 | 1', CONCAT((SELECT Result FROM @x), N' | ', (SELECT Status FROM Parish.VideoProgress WHERE VideoId = @v1 AND UserId = @uA));
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Video_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @Id = @v2, @Status = 3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'progress: status 3 -> 0 and nothing stored', N'0 | 0', CONCAT((SELECT Result FROM @x), N' | ', (SELECT COUNT(1) FROM Parish.VideoProgress WHERE VideoId = @v2));
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Video_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @Id = 0, @Status = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'progress: an unknown video -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Video_Manage @ActionId = 1, @ParishId = @p2, @UserId = @uA, @Id = @v2, @Status = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'progress: a video of another parish -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Video_Manage @ActionId = 1, @ParishId = @p, @UserId = @uB, @Id = @v2, @Status = 2;

-- Printed for inspection: Livestream for user A (ZZ Ended Mass Status 3; upcoming ZZ Later Mass then ZZ Christmas Mass; homilies ZZ New Homily then ZZ Old Homily; videos ZZ Baptism Progress 1 then
-- ZZ The Mass Progress 0, no deleted video) and for user B (ZZ The Mass Progress 2), and for the other parish (its own event only, as an upcoming Status 1).
EXEC Parish.usp_Livestream_Get @ParishId = @p, @UserId = @uA;
EXEC Parish.usp_Livestream_Get @ParishId = @p, @UserId = @uB;
EXEC Parish.usp_Livestream_Get @ParishId = @p2, @UserId = @uA;

-- Adoration: three hours on a coming day (9, 10, 11), one on a past day, one of another parish.
INSERT INTO Parish.AdorationHour (ParishId, AdorationDate, StartHour, Location) VALUES (@p, DATEADD(DAY, 3, @today), 9, N'Church'); SET @h1 = SCOPE_IDENTITY();
INSERT INTO Parish.AdorationHour (ParishId, AdorationDate, StartHour, Location) VALUES (@p, DATEADD(DAY, 3, @today), 10, N'Church'); SET @h2 = SCOPE_IDENTITY();
INSERT INTO Parish.AdorationHour (ParishId, AdorationDate, StartHour, Location) VALUES (@p, DATEADD(DAY, 3, @today), 11, N'Church');
INSERT INTO Parish.AdorationHour (ParishId, AdorationDate, StartHour, Location) VALUES (@p, DATEADD(DAY, -1, @today), 9, N'Church'); SET @hPast = SCOPE_IDENTITY();
INSERT INTO Parish.AdorationHour (ParishId, AdorationDate, StartHour, Location) VALUES (@p2, DATEADD(DAY, 3, @today), 9, N'Chapel'); SET @hOther = SCOPE_IDENTITY();
BEGIN TRY
    INSERT INTO Parish.AdorationHour (ParishId, AdorationDate, StartHour) VALUES (@p, DATEADD(DAY, 3, @today), 9);
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'adoration: the same hour twice is refused', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'adoration: the same hour twice is refused', N'refused', N'refused');
END CATCH
BEGIN TRY
    INSERT INTO Parish.AdorationHour (ParishId, AdorationDate, StartHour) VALUES (@p, DATEADD(DAY, 4, @today), 24);
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'adoration: an hour of 24 is refused', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'adoration: an hour of 24 is refused', N'refused', N'refused');
END CATCH

DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Adoration_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @h1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sign up: a coming hour -> 1', N'1', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Adoration_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @h1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sign up: the same hour again -> -1, still one row', N'-1 | 1', CONCAT((SELECT Result FROM @x), N' | ', (SELECT COUNT(1) FROM Parish.AdorationSignup WHERE AdorationHourId = @h1 AND UserId = @uA));
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Adoration_Manage @ActionId = 2, @ParishId = @p, @UserId = @uB, @Id = @h1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sign up: another user, same hour -> 1 (two adorers)', N'1 | 2', CONCAT((SELECT Result FROM @x), N' | ', (SELECT COUNT(1) FROM Parish.AdorationSignup WHERE AdorationHourId = @h1));
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Adoration_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @hPast;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sign up: an hour of a past day -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Adoration_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @hOther;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sign up: an hour of another parish -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Adoration_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'sign up: an unknown hour -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;

-- Printed for inspection: user A without a date sees the coming day (3 days ahead, Church) with hours 9 (2 adorers, IsMine 1), 10 (0, 0), 11 (0, 0); user B sees IsMine 1 on 9; the other parish sees its
-- own day (Chapel, hour 9, 0 adorers); a date with no hours gives DayDate = that date and no hours.
EXEC Parish.usp_Adoration_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA;
EXEC Parish.usp_Adoration_Manage @ActionId = 1, @ParishId = @p, @UserId = @uB;
EXEC Parish.usp_Adoration_Manage @ActionId = 1, @ParishId = @p2, @UserId = @uA;
EXEC Parish.usp_Adoration_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @DayDate = '2001-01-01';

DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Adoration_Manage @ActionId = 3, @ParishId = @p, @UserId = @uA, @Id = @h1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'cancel: the own sign-up -> 1, one adorer left', N'1 | 1', CONCAT((SELECT Result FROM @x), N' | ', (SELECT COUNT(1) FROM Parish.AdorationSignup WHERE AdorationHourId = @h1));
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Adoration_Manage @ActionId = 3, @ParishId = @p, @UserId = @uA, @Id = @h1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'cancel: again -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_Adoration_Manage @ActionId = 3, @ParishId = @p2, @UserId = @uB, @Id = @h1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'cancel: through another parish -> 0, the sign-up stays', N'0 | 1', CONCAT((SELECT Result FROM @x), N' | ', (SELECT COUNT(1) FROM Parish.AdorationSignup WHERE AdorationHourId = @h2 OR AdorationHourId = @h1));

ROLLBACK TRANSACTION;

-- The THROW cases run after the rollback (a THROW dooms an open transaction).
BEGIN TRY
    EXEC Parish.usp_Video_Manage @ActionId = 99, @ParishId = 1, @UserId = 1;
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'video: unknown ActionId throws 50001', N'50001', N'no error');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'video: unknown ActionId throws 50001', N'50001', CAST(ERROR_NUMBER() AS nvarchar(10)));
END CATCH
BEGIN TRY
    EXEC Parish.usp_Adoration_Manage @ActionId = 99, @ParishId = 1, @UserId = 1;
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'adoration: unknown ActionId throws 50001', N'50001', N'no error');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'adoration: unknown ActionId throws 50001', N'50001', CAST(ERROR_NUMBER() AS nvarchar(10)));
END CATCH

INSERT INTO @r (CaseName, Expected, Actual) SELECT N'nothing is left behind', N'0', CAST(COUNT(1) AS nvarchar(10)) FROM dbo.Diocese WHERE Name = N'ZZ Live Test Diocese';

SELECT Seq, CaseName, Expected, Actual, Pass FROM @r ORDER BY Seq;
GO
