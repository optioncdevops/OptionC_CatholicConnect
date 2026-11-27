-- Database check of script 489 (dbo.News.SourceEventId, UX_News_SourceEventId, dbo.usp_NewsConversion_Manage: convert a finished event into a news item).
-- Everything runs inside ONE transaction that is rolled back at the end: a fictional diocese (Code starting 'CHK489') with two parishes and a few events, then every outcome
-- of the procedure: converted (Diocese portal and Parish portal, with the copied columns, targets and roles), already converted (the same news id, nothing written), a draft
-- event (-10), an event not finished yet (-11), a recurring event whose repeats are not over (-11), a wrong category (-5), no right (0), another scope (0), a deleted event
-- (0), and a second conversion allowed after the news item is deleted; the unique index refuses a second live news item of one event.
-- Run: sqlcmd -C -I -b -i check_489.sql (the password through SQLCMDPASSWORD). The last result set is the case table: every row must say PASS.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @Case TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200));
DECLARE @R TABLE (Result int, NewsId int NULL);
DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @EventCat int = (SELECT Id FROM dbo.ChurchEventCategory WHERE DioceseId IS NULL AND Name = N'Diocesan');
DECLARE @NewsCat int = (SELECT TOP (1) Id FROM dbo.NewsCategory WHERE DioceseId IS NULL AND IsDeleted = 0 ORDER BY Id);

INSERT INTO dbo.Diocese (Code, Name) VALUES (N'CHK489', N'CHK489 Diocese');
DECLARE @D int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Diocese (Code, Name) VALUES (N'CHK489X', N'CHK489 Other Diocese');
DECLARE @OtherD int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@D, N'CHK489A', N'CHK489 Parish A', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PA int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@D, N'CHK489B', N'CHK489 Parish B', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PB int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.NewsCategory (DioceseId, Name) VALUES (@OtherD, N'CHK489 Other Diocese Category');
DECLARE @OtherCat int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, PrimaryRoleId) VALUES (@D, NULL, N'chk489.dadmin@check.local', 0x00, N'D', 1);
DECLARE @U int = CAST(SCOPE_IDENTITY() AS int);

-- Diocese events: a finished published one targeted at parish A with role 7, a timed one, a draft, one not finished, a recurring one still repeating, a deleted one.
INSERT INTO dbo.ChurchEvent (DioceseId, ParishId, CategoryId, Title, StartDate, EndDate, IsAllDay, TimeFrom, TimeTo, ShortDescription, Description, Status, PublishAt, AllParishes,
                             BannerOriginalName, BannerStoredName, VenueName)
VALUES (@D, NULL, @EventCat, N'CHK489 Finished', DATEADD(DAY, -10, @Today), DATEADD(DAY, -9, @Today), 1, NULL, NULL, N'Short', N'<p>Body</p>', 2, DATEADD(DAY, -20, @Now), 0,
        N'banner.png', N'chk489banner.png', N'Hall');
DECLARE @EFinished int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.ChurchEventParish (ChurchEventId, ParishId) VALUES (@EFinished, @PA);
INSERT INTO dbo.ChurchEventRole (ChurchEventId, RoleId) VALUES (@EFinished, 7);
INSERT INTO dbo.ChurchEventFile (ChurchEventId, Kind, OriginalName, StoredName, ContentType, SizeBytes, SortOrder) VALUES (@EFinished, 1, N'g1.jpg', N'chk489g1.jpg', N'image/jpeg', 10, 1);
INSERT INTO dbo.ChurchEventFile (ChurchEventId, Kind, OriginalName, StoredName, ContentType, SizeBytes, SortOrder) VALUES (@EFinished, 2, N'flyer.pdf', N'chk489flyer.pdf', N'application/pdf', 10, 1);

INSERT INTO dbo.ChurchEvent (DioceseId, ParishId, CategoryId, Title, StartDate, EndDate, IsAllDay, TimeFrom, TimeTo, ShortDescription, Description, Status, PublishAt, AllParishes)
VALUES (@D, NULL, @EventCat, N'CHK489 Timed', DATEADD(DAY, -3, @Today), DATEADD(DAY, -3, @Today), 0, '18:30', '20:00', N'Short', N'Body', 2, DATEADD(DAY, -20, @Now), 1);
DECLARE @ETimed int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.ChurchEvent (DioceseId, ParishId, CategoryId, Title, StartDate, EndDate, ShortDescription, Description, Status, PublishAt, AllParishes)
VALUES (@D, NULL, @EventCat, N'CHK489 Draft', DATEADD(DAY, -10, @Today), DATEADD(DAY, -10, @Today), N'Short', N'Body', 1, DATEADD(DAY, -20, @Now), 1);
DECLARE @EDraft int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.ChurchEvent (DioceseId, ParishId, CategoryId, Title, StartDate, EndDate, ShortDescription, Description, Status, PublishAt, AllParishes)
VALUES (@D, NULL, @EventCat, N'CHK489 Today', @Today, @Today, N'Short', N'Body', 2, DATEADD(DAY, -20, @Now), 1);
DECLARE @EToday int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.ChurchEvent (DioceseId, ParishId, CategoryId, Title, StartDate, EndDate, Recurrence, RecurrenceUntil, ShortDescription, Description, Status, PublishAt, AllParishes)
VALUES (@D, NULL, @EventCat, N'CHK489 Weekly', DATEADD(DAY, -30, @Today), DATEADD(DAY, -30, @Today), 1, DATEADD(DAY, 30, @Today), N'Short', N'Body', 2, DATEADD(DAY, -40, @Now), 1);
DECLARE @EWeekly int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.ChurchEvent (DioceseId, ParishId, CategoryId, Title, StartDate, EndDate, ShortDescription, Description, Status, PublishAt, AllParishes, IsDeleted)
VALUES (@D, NULL, @EventCat, N'CHK489 Deleted', DATEADD(DAY, -10, @Today), DATEADD(DAY, -10, @Today), N'Short', N'Body', 2, DATEADD(DAY, -20, @Now), 1, 1);
DECLARE @EDeleted int = CAST(SCOPE_IDENTITY() AS int);
-- A finished event of parish A.
INSERT INTO dbo.ChurchEvent (DioceseId, ParishId, CategoryId, Title, StartDate, EndDate, ShortDescription, Description, Status, PublishAt, AllParishes)
VALUES (@D, @PA, @EventCat, N'CHK489 Parish Finished', DATEADD(DAY, -5, @Today), DATEADD(DAY, -5, @Today), N'Short', N'Body', 2, DATEADD(DAY, -20, @Now), 0);
DECLARE @EParish int = CAST(SCOPE_IDENTITY() AS int);

DECLARE @First int, @Count int;

-- 1. Converted (Diocese portal): the copied columns, the target parish, the role, the banner and the two files.
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = NULL, @CallerId = @U, @CanManage = 1, @EventId = @EFinished, @CategoryId = @NewsCat;
SELECT @First = NewsId FROM @R WHERE Result = 1;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'convert: result 1 with a news id', N'1 yes', CONCAT(Result, CASE WHEN NewsId > 0 THEN N' yes' ELSE N' no' END) FROM @R;
INSERT INTO @Case (CaseName, Expected, Actual)
SELECT N'convert: draft diocese item with the event columns', CONCAT(N'1|2|CHK489 Finished|', CONVERT(char(10), DATEADD(DAY, -10, @Today), 23), N'|null|0|', @EFinished),
       CONCAT(n.Status, N'|', n.NewsType, N'|', n.Title, N'|', CONVERT(char(10), n.NewsDate, 23), N'|', ISNULL(CONVERT(nvarchar(8), n.NewsTime), N'null'), N'|', n.AllParishes, N'|', n.SourceEventId)
FROM dbo.News AS n WHERE n.Id = @First AND n.ParishId IS NULL AND n.BannerStoredName IS NULL AND n.CreatedBy = @U AND n.IsFeatured = 0 AND n.ExpiresAt IS NULL;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'convert: target parish A copied', N'1', CONVERT(nvarchar(10), COUNT(1)) FROM dbo.NewsParish WHERE NewsId = @First AND ParishId = @PA;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'convert: role 7 copied', N'1', CONVERT(nvarchar(10), COUNT(1)) FROM dbo.NewsRole WHERE NewsId = @First AND RoleId = 7;

-- Action 2: the source files of the converted item (banner Kind 0, gallery image Kind 1, flyer Kind 2); none without the right, for another scope or a plain news item.
DECLARE @Files TABLE (Kind tinyint, OriginalName nvarchar(255), StoredName nvarchar(100), ContentType nvarchar(100), SizeBytes int NULL);
INSERT INTO @Files EXEC dbo.usp_NewsConversion_Manage @ActionId = 2, @DioceseId = @D, @ParishId = NULL, @CallerId = @U, @CanManage = 1, @NewsId = @First;
INSERT INTO @Case (CaseName, Expected, Actual)
SELECT N'source files: banner, image, flyer in order', N'0:chk489banner.png:image/png|1:chk489g1.jpg:image/jpeg|2:chk489flyer.pdf:application/pdf',
       STRING_AGG(CONCAT(Kind, N':', StoredName, N':', ContentType), N'|') WITHIN GROUP (ORDER BY Kind) FROM @Files;
DELETE FROM @Files;
INSERT INTO @Files EXEC dbo.usp_NewsConversion_Manage @ActionId = 2, @DioceseId = @D, @ParishId = NULL, @CallerId = @U, @CanManage = 0, @NewsId = @First;
INSERT INTO @Files EXEC dbo.usp_NewsConversion_Manage @ActionId = 2, @DioceseId = @D, @ParishId = @PA, @CallerId = @U, @CanManage = 1, @NewsId = @First;
INSERT INTO @Files EXEC dbo.usp_NewsConversion_Manage @ActionId = 2, @DioceseId = @OtherD, @ParishId = NULL, @CallerId = @U, @CanManage = 1, @NewsId = @First;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'source files: none without the right or for another scope', N'0', CONVERT(nvarchar(10), COUNT(1)) FROM @Files;

-- 2. Already converted: the same news id, nothing written.
SELECT @Count = COUNT(1) FROM dbo.News WHERE SourceEventId = @EFinished;
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = NULL, @CallerId = @U, @CanManage = 1, @EventId = @EFinished, @CategoryId = @NewsCat;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'again: -9 with the first news id', CONCAT(N'-9 ', @First), CONCAT(Result, N' ', NewsId) FROM @R;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'again: no second news row', CONVERT(nvarchar(10), @Count), CONVERT(nvarchar(10), COUNT(1)) FROM dbo.News WHERE SourceEventId = @EFinished;

-- 3. Timed event: NewsTime from TimeFrom, AllParishes copied.
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = NULL, @CallerId = @U, @CanManage = 1, @EventId = @ETimed, @CategoryId = @NewsCat;
INSERT INTO @Case (CaseName, Expected, Actual)
SELECT N'timed: time 18:30 and all parishes', N'18:30 1', CONCAT(CONVERT(char(5), n.NewsTime, 108), N' ', n.AllParishes) FROM @R AS r INNER JOIN dbo.News AS n ON n.Id = r.NewsId;

-- 4. Refusals.
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = NULL, @CallerId = @U, @CanManage = 1, @EventId = @EDraft, @CategoryId = @NewsCat;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'draft event: -10', N'-10 null', CONCAT(Result, N' ', ISNULL(CONVERT(nvarchar(10), NewsId), N'null')) FROM @R;
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = NULL, @CallerId = @U, @CanManage = 1, @EventId = @EToday, @CategoryId = @NewsCat;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'event ending today: -11', N'-11', CONVERT(nvarchar(10), Result) FROM @R;
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = NULL, @CallerId = @U, @CanManage = 1, @EventId = @EWeekly, @CategoryId = @NewsCat;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'weekly event still repeating: -11', N'-11', CONVERT(nvarchar(10), Result) FROM @R;
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = NULL, @CallerId = @U, @CanManage = 1, @EventId = @EParish, @CategoryId = @OtherCat;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'parish event from the Diocese portal: 0', N'0', CONVERT(nvarchar(10), Result) FROM @R;
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = @PA, @CallerId = @U, @CanManage = 1, @EventId = @EParish, @CategoryId = @OtherCat;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'category of another diocese: -5', N'-5', CONVERT(nvarchar(10), Result) FROM @R;
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = @PA, @CallerId = @U, @CanManage = 0, @EventId = @EParish, @CategoryId = @NewsCat;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'no Read/Write right: 0', N'0', CONVERT(nvarchar(10), Result) FROM @R;
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = NULL, @CallerId = @U, @CanManage = 1, @EventId = @EDeleted, @CategoryId = @NewsCat;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'deleted event: 0', N'0', CONVERT(nvarchar(10), Result) FROM @R;
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @OtherD, @ParishId = NULL, @CallerId = @U, @CanManage = 1, @EventId = @EFinished, @CategoryId = @NewsCat;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'event of another diocese: 0', N'0', CONVERT(nvarchar(10), Result) FROM @R;
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = @PB, @CallerId = @U, @CanManage = 1, @EventId = @EParish, @CategoryId = @NewsCat;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'event of another parish: 0', N'0', CONVERT(nvarchar(10), Result) FROM @R;
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = @PA, @CallerId = @U, @CanManage = 1, @EventId = @EFinished, @CategoryId = @NewsCat;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'diocese event from the Parish portal: 0', N'0', CONVERT(nvarchar(10), Result) FROM @R;

-- 5. Parish portal: a parish draft item, type 3, no target parishes.
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = @PA, @CallerId = @U, @CanManage = 1, @EventId = @EParish, @CategoryId = @NewsCat;
INSERT INTO @Case (CaseName, Expected, Actual)
SELECT N'parish convert: draft parish item, type 3', CONCAT(N'1 ', @PA, N' 3 1 0 0'),
       CONCAT(r.Result, N' ', n.ParishId, N' ', n.NewsType, N' ', n.Status, N' ', n.AllParishes, N' ', (SELECT COUNT(1) FROM dbo.NewsParish WHERE NewsId = n.Id))
FROM @R AS r INNER JOIN dbo.News AS n ON n.Id = r.NewsId;

-- 6. After the news item is deleted the event converts again; the unique index refuses two live news items of one event.
UPDATE dbo.News SET IsDeleted = 1 WHERE Id = @First;
DELETE FROM @R;
INSERT INTO @R EXEC dbo.usp_NewsConversion_Manage @ActionId = 1, @DioceseId = @D, @ParishId = NULL, @CallerId = @U, @CanManage = 1, @EventId = @EFinished, @CategoryId = @NewsCat;
INSERT INTO @Case (CaseName, Expected, Actual) SELECT N'after delete: converted again, new id', N'1 new', CONCAT(Result, CASE WHEN NewsId <> @First THEN N' new' ELSE N' same' END) FROM @R;
DECLARE @Refused nvarchar(10) = N'no';
SET XACT_ABORT OFF;   -- the duplicate key must end the statement only, not the transaction
BEGIN TRY
    SAVE TRANSACTION BeforeDuplicate;
    UPDATE dbo.News SET IsDeleted = 0 WHERE Id = @First;
    ROLLBACK TRANSACTION BeforeDuplicate;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() IN (2601, 2627)
        SET @Refused = N'yes';
END CATCH
SET XACT_ABORT ON;
INSERT INTO @Case (CaseName, Expected, Actual) VALUES (N'unique index: two live news items of one event refused', N'yes', @Refused);

ROLLBACK TRANSACTION;

-- Outside the transaction (a THROW under XACT_ABORT ends the transaction).
DECLARE @Unknown nvarchar(10) = N'no';
BEGIN TRY
    EXEC dbo.usp_NewsConversion_Manage @ActionId = 3, @DioceseId = @D, @ParishId = NULL, @CallerId = @U, @CanManage = 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 50001
        SET @Unknown = N'yes';
END CATCH
INSERT INTO @Case (CaseName, Expected, Actual) VALUES (N'unknown ActionId THROWs 50001', N'yes', @Unknown);

SELECT No, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'PASS' ELSE N'FAIL' END AS Outcome FROM @Case ORDER BY No;
