-- Database check of scripts 158 (dbo.usp_News_Manage, the News tables, menu and rights) and 159 (Diocese.usp_SupportData_Manage node 6), Diocese phase 11 / Parish phase 15 step A.
-- Everything runs inside ONE transaction that is rolled back at the end: a fictional diocese (Code starting 'CHK158') with two parishes, accounts of roles 1 and 7, then
--   part 1: every ActionId of dbo.usp_News_Manage with its success and refusal codes, and the visibility rule probed through ActionId 9 (a banner is answered only for a
--           visible item): a diocese item targeted to parish A and role 7 is seen by a parish-A user of role 7, not by a parish-A user of role 1, not by a parish-B user;
--   part 2: Diocese.usp_SupportData_Manage node 6 (insert, duplicate, rename, system row refused, in use, delete);
--   part 3: the plan check: 100,000 news rows (40,000 diocese items: 20,000 for all parishes, 20,000 targeted to one of 100 parishes, a third of them with an audience role;
--           60,000 parish items: 30,000 in parish A, 30,000 spread over the 99 other parishes) and the elapsed time and logical reads of the list calls.
-- Run: sqlcmd -C -I -b -i check_158.sql (the password through SQLCMDPASSWORD). The last result sets are the case table (every row must say PASS) and the timing table.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @Case TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(100), Actual nvarchar(100));
DECLARE @R TABLE (Result int, StoredName nvarchar(100) NULL, PreviousStoredName nvarchar(100) NULL);
DECLARE @F TABLE (StoredName nvarchar(100), OriginalName nvarchar(255) NULL, ContentType nvarchar(100));
DECLARE @NoIds dbo.NewsIdListType, @NoTags dbo.NewsTagType, @ParishA dbo.NewsIdListType, @Role7 dbo.NewsIdListType, @BadParish dbo.NewsIdListType, @BadRole dbo.NewsIdListType, @Tags dbo.NewsTagType;
DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
DECLARE @Past datetime2(0) = DATEADD(DAY, -1, @Now), @Future datetime2(0) = DATEADD(DAY, 5, @Now);

INSERT INTO dbo.Diocese (Code, Name) VALUES (N'CHK158', N'CHK158 Diocese');
DECLARE @D int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Diocese (Code, Name) VALUES (N'CHK158X', N'CHK158 Other Diocese');
DECLARE @OtherD int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@D, N'CHK158A', N'CHK158 Parish A', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PA int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@D, N'CHK158B', N'CHK158 Parish B', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PB int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@OtherD, N'CHK158O', N'CHK158 Other Parish', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PO int = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, PrimaryRoleId) VALUES (@D, NULL, N'chk158.dadmin@check.local', 0x00, N'D', 1);
DECLARE @UDiocese int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, PrimaryRoleId) VALUES (@D, @PA, N'chk158.astaff@check.local', 0x00, N'A7', 7);
DECLARE @UAStaff int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, PrimaryRoleId) VALUES (@D, @PA, N'chk158.aadmin@check.local', 0x00, N'A1', 1);
DECLARE @UAAdmin int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, PrimaryRoleId) VALUES (@D, @PB, N'chk158.bstaff@check.local', 0x00, N'B7', 7);
DECLARE @UBStaff int = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO @ParishA (Id) VALUES (@PA);
INSERT INTO @Role7 (Id) VALUES (7);
INSERT INTO @BadParish (Id) VALUES (@PO);
INSERT INTO @BadRole (Id) VALUES (2147480000);
INSERT INTO @Tags (Tag) VALUES (N'Feast'), (N'Youth');

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 1: dbo.usp_News_Manage
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @Res int, @Diocese1 int, @Parish1 int, @FileId int;

-- 1 insert: a diocese item for parish A and role 7, published yesterday.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 1, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = 1, @NewsType = 2, @Title = N' Targeted ',
    @NewsDate = '2026-11-23', @NewsTime = '09:30', @ShortDescription = N'S', @Description = N'<p>D</p>', @Status = 2, @PublishAt = @Past, @AllParishes = 0, @ParishIds = @ParishA, @RoleIds = @Role7, @Tags = @Tags;
SELECT @Diocese1 = Result FROM @R;
INSERT INTO @Case VALUES (N'1 insert diocese item', N'> 0, trimmed title, 1 parish, 1 role, 2 tags',
    CONCAT(CASE WHEN @Diocese1 > 0 THEN N'> 0' ELSE CAST(@Diocese1 AS nvarchar(20)) END, N', ', (SELECT CASE WHEN Title = N'Targeted' THEN N'trimmed title' ELSE Title END FROM dbo.News WHERE Id = @Diocese1),
           N', ', (SELECT COUNT(*) FROM dbo.NewsParish WHERE NewsId = @Diocese1), N' parish, ', (SELECT COUNT(*) FROM dbo.NewsRole WHERE NewsId = @Diocese1), N' role, ',
           (SELECT COUNT(*) FROM dbo.NewsTag WHERE NewsId = @Diocese1), N' tags'));

DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = 999999, @NewsType = 2, @Title = N'X', @NewsDate = '2026-11-23',
    @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @Case SELECT N'1 insert, unknown category', N'-5', CAST(Result AS nvarchar(20)) FROM @R;

DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = 1, @NewsType = 3, @Title = N'X', @NewsDate = '2026-11-23',
    @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @Case SELECT N'1 insert, Diocese portal with type Parish', N'-2', CAST(Result AS nvarchar(20)) FROM @R;

DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = 1, @NewsType = 2, @Title = N'X', @NewsDate = '2026-11-23',
    @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now, @AllParishes = 1, @RoleIds = @BadRole;
INSERT INTO @Case SELECT N'1 insert, role not offered', N'-6', CAST(Result AS nvarchar(20)) FROM @R;

DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = 1, @NewsType = 2, @Title = N'X', @NewsDate = '2026-11-23',
    @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now, @AllParishes = 0, @ParishIds = @BadParish;
INSERT INTO @Case SELECT N'1 insert, parish of another diocese', N'-7', CAST(Result AS nvarchar(20)) FROM @R;

DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = 1, @NewsType = 2, @Title = N'X', @NewsDate = '2026-11-23',
    @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now, @AllParishes = 0;
INSERT INTO @Case SELECT N'1 insert, no parish without All Parishes', N'-7', CAST(Result AS nvarchar(20)) FROM @R;

DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @CategoryId = 1, @NewsType = 2, @Title = N'X', @NewsDate = '2026-11-23',
    @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @Case SELECT N'1 insert without Read/Write', N'0', CAST(Result AS nvarchar(20)) FROM @R;

-- A parish item of parish A (AllParishes and parishes sent are ignored).
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 1, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @CategoryId = 2, @NewsType = 3, @Title = N'Parish Draft',
    @NewsDate = '2026-11-22', @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now, @AllParishes = 1, @ParishIds = @BadParish;
SELECT @Parish1 = Result FROM @R;
INSERT INTO @Case VALUES (N'1 insert parish item (AllParishes and parishes ignored)', N'> 0, AllParishes 0, 0 parishes',
    CONCAT(CASE WHEN @Parish1 > 0 THEN N'> 0' ELSE CAST(@Parish1 AS nvarchar(20)) END, N', AllParishes ', (SELECT CAST(AllParishes AS int) FROM dbo.News WHERE Id = @Parish1), N', ',
           (SELECT COUNT(*) FROM dbo.NewsParish WHERE NewsId = @Parish1), N' parishes'));

DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 1, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @CategoryId = 1, @NewsType = 2, @Title = N'X', @NewsDate = '2026-11-23',
    @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now;
INSERT INTO @Case SELECT N'1 insert, Parish portal with type Diocese', N'-2', CAST(Result AS nvarchar(20)) FROM @R;

-- 2 update
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 2, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @Diocese1, @CategoryId = 1, @NewsType = 3, @Title = N'Hijack',
    @NewsDate = '2026-11-23', @ShortDescription = N'S', @Description = N'', @Status = 2, @PublishAt = @Past;
INSERT INTO @Case SELECT N'2 update a diocese item from the Parish portal', N'0', CAST(Result AS nvarchar(20)) FROM @R;

DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 2, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @Parish1, @CategoryId = 2, @NewsType = 3, @Title = N'Parish Live',
    @NewsDate = '2026-11-22', @ShortDescription = N'S', @Description = N'<p>x</p>', @Status = 2, @PublishAt = @Past, @ExpiresAt = @Future, @IsFeatured = 1, @Tags = @Tags;
INSERT INTO @Case SELECT N'2 update own parish item', N'1, title Parish Live, UpdatedBy set, CreatedBy kept',
    CONCAT(CAST(Result AS nvarchar(20)), N', title ', (SELECT Title FROM dbo.News WHERE Id = @Parish1),
           CASE WHEN (SELECT UpdatedBy FROM dbo.News WHERE Id = @Parish1) = @UAAdmin THEN N', UpdatedBy set' ELSE N', UpdatedBy missing' END,
           CASE WHEN (SELECT CreatedBy FROM dbo.News WHERE Id = @Parish1) = @UAAdmin THEN N', CreatedBy kept' ELSE N', CreatedBy changed' END) FROM @R;

DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 2, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 0, @Id = @Diocese1, @CategoryId = 1, @NewsType = 2, @Title = N'X',
    @NewsDate = '2026-11-23', @ShortDescription = N'S', @Description = N'', @Status = 2, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @Case SELECT N'2 update without Read/Write', N'0', CAST(Result AS nvarchar(20)) FROM @R;

-- 10 set banner, then 9 file info as the visibility probe.
DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_News_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsId = @Diocese1, @OriginalName = N'b.png', @StoredName = N'chk158-1.png';
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_News_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsId = @Diocese1, @OriginalName = N'b.jpg', @StoredName = N'chk158-2.jpg';
INSERT INTO @Case VALUES (N'10 set banner, then replace it', N'1 NULL, 1 chk158-1.png',
    (SELECT STRING_AGG(CONCAT(Result, N' ', ISNULL(PreviousStoredName, N'NULL')), N', ') FROM @R));
DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_News_Manage @ActionId = 10, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @NewsId = @Diocese1, @OriginalName = N'b.png', @StoredName = N'chk158-3.png';
INSERT INTO @Case SELECT N'10 set banner of a diocese item from the Parish portal', N'0', CAST(Result AS nvarchar(20)) FROM @R;

DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_News_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @NewsId = @Diocese1;
INSERT INTO @Case SELECT N'Visibility: targeted diocese item, parish A user of role 7', N'chk158-2.jpg image/jpeg', ISNULL((SELECT CONCAT(StoredName, N' ', ContentType) FROM @F), N'no row');
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_News_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @NewsId = @Diocese1;
INSERT INTO @Case SELECT N'Visibility: targeted diocese item, parish A user of role 1 (with Read/Write)', N'no row', ISNULL((SELECT StoredName FROM @F), N'no row');
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_News_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 0, @NewsId = @Diocese1;
INSERT INTO @Case SELECT N'Visibility: targeted diocese item, parish B user of role 7', N'no row', ISNULL((SELECT StoredName FROM @F), N'no row');
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_News_Manage @ActionId = 9, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 0, @NewsId = @Diocese1;
INSERT INTO @Case SELECT N'Visibility: live diocese item, Diocese portal Read Only', N'chk158-2.jpg', ISNULL((SELECT StoredName FROM @F), N'no row');
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_News_Manage @ActionId = 9, @DioceseId = @OtherD, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @NewsId = @Diocese1;
INSERT INTO @Case SELECT N'Visibility: another diocese', N'no row', ISNULL((SELECT StoredName FROM @F), N'no row');

-- The diocese item becomes a draft: the parish user no longer sees it, the diocese manager still does.
UPDATE dbo.News SET Status = 1 WHERE Id = @Diocese1;
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_News_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @NewsId = @Diocese1;
INSERT INTO @Case SELECT N'Visibility: draft diocese item, parish A user of role 7', N'no row', ISNULL((SELECT StoredName FROM @F), N'no row');
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_News_Manage @ActionId = 9, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @NewsId = @Diocese1;
INSERT INTO @Case SELECT N'Visibility: draft diocese item, Diocese portal Read/Write', N'chk158-2.jpg', ISNULL((SELECT StoredName FROM @F), N'no row');
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_News_Manage @ActionId = 9, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 0, @NewsId = @Diocese1;
INSERT INTO @Case SELECT N'Visibility: draft diocese item, Diocese portal Read Only', N'no row', ISNULL((SELECT StoredName FROM @F), N'no row');
UPDATE dbo.News SET Status = 2 WHERE Id = @Diocese1;

-- 7 add file, 9 file info, 8 remove file; the gallery limit.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 7, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @NewsId = @Parish1, @Kind = 2, @OriginalName = N'a.pdf',
    @StoredName = N'chk158-a.pdf', @ContentType = N'application/pdf', @SizeBytes = 10;
SELECT @FileId = Result FROM @R;
INSERT INTO @Case VALUES (N'7 add an attachment', N'> 0, SortOrder 1', CONCAT(CASE WHEN @FileId > 0 THEN N'> 0' ELSE CAST(@FileId AS nvarchar(20)) END, N', SortOrder ', (SELECT SortOrder FROM dbo.NewsFile WHERE Id = @FileId)));
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_News_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @NewsId = @Parish1, @FileId = @FileId;
INSERT INTO @Case SELECT N'9 file info of a live parish item, parish A reader', N'chk158-a.pdf a.pdf application/pdf', ISNULL((SELECT CONCAT(StoredName, N' ', OriginalName, N' ', ContentType) FROM @F), N'no row');
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_News_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 1, @NewsId = @Parish1, @FileId = @FileId;
INSERT INTO @Case SELECT N'9 file info of a parish A item from parish B', N'no row', ISNULL((SELECT StoredName FROM @F), N'no row');

DECLARE @n int = 1;
WHILE @n <= 10
BEGIN
    INSERT INTO dbo.NewsFile (NewsId, Kind, OriginalName, StoredName, ContentType, SizeBytes, SortOrder) VALUES (@Parish1, 2, N'f.pdf', CONCAT(N'chk158-x', @n, N'.pdf'), N'application/pdf', 1, @n + 1);
    SET @n += 1;
END
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 7, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @NewsId = @Parish1, @Kind = 2, @OriginalName = N'a.pdf',
    @StoredName = N'chk158-b.pdf', @ContentType = N'application/pdf', @SizeBytes = 10;
INSERT INTO @Case SELECT N'7 add an 11th attachment', N'-8', CAST(Result AS nvarchar(20)) FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 7, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 1, @NewsId = @Parish1, @Kind = 1, @OriginalName = N'a.png',
    @StoredName = N'chk158-c.png', @ContentType = N'image/png', @SizeBytes = 10;
INSERT INTO @Case SELECT N'7 add a file to another parish''s item', N'0', CAST(Result AS nvarchar(20)) FROM @R;

DELETE FROM @R;
INSERT INTO @R (Result, StoredName) EXEC dbo.usp_News_Manage @ActionId = 8, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @NewsId = @Parish1, @FileId = @FileId;
INSERT INTO @R (Result, StoredName) EXEC dbo.usp_News_Manage @ActionId = 8, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @NewsId = @Parish1, @FileId = @FileId;
INSERT INTO @Case VALUES (N'8 remove a file, then again', N'1 chk158-a.pdf, 0 NULL', (SELECT STRING_AGG(CONCAT(Result, N' ', ISNULL(StoredName, N'NULL')), N', ') FROM @R));

-- 10 remove banner: 1 with the file, then 0.
DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_News_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsId = @Diocese1;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_News_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsId = @Diocese1;
INSERT INTO @Case VALUES (N'10 remove the banner, then again', N'1 chk158-2.jpg, 0 NULL', (SELECT STRING_AGG(CONCAT(Result, N' ', ISNULL(PreviousStoredName, N'NULL')), N', ') FROM @R));

-- 3 delete
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 3, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 1, @Id = @Parish1;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 3, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @Parish1;
INSERT INTO @R (Result) EXEC dbo.usp_News_Manage @ActionId = 3, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @Parish1;
INSERT INTO @Case VALUES (N'3 delete from parish B, from parish A, again', N'0, 1, 0', (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R));

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 2: Diocese.usp_SupportData_Manage node 6
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @S TABLE (Result int);
DECLARE @Cat int;
INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 1, @DioceseId = @D, @SupportDataId = 6, @Name = N'  CHK158 Category  ', @CreatedBy = @UDiocese;
SELECT @Cat = Result FROM @S;
INSERT INTO @Case VALUES (N'SupportData 6 insert', N'> 0, trimmed', CONCAT(CASE WHEN @Cat > 0 THEN N'> 0' ELSE CAST(@Cat AS nvarchar(20)) END, CASE WHEN (SELECT Name FROM dbo.NewsCategory WHERE Id = @Cat) = N'CHK158 Category' THEN N', trimmed' ELSE N', not trimmed' END));
DELETE FROM @S; INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 1, @DioceseId = @D, @SupportDataId = 6, @Name = N'Conferences', @CreatedBy = @UDiocese;
INSERT INTO @Case SELECT N'SupportData 6 insert the name of a system category', N'-1', CAST(Result AS nvarchar(20)) FROM @S;
DELETE FROM @S; INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 2, @DioceseId = @D, @SupportDataId = 6, @Id = 1, @Name = N'Renamed', @UpdatedBy = @UDiocese;
INSERT INTO @Case SELECT N'SupportData 6 rename a system category', N'-2', CAST(Result AS nvarchar(20)) FROM @S;
DELETE FROM @S; INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 2, @DioceseId = @OtherD, @SupportDataId = 6, @Id = @Cat, @Name = N'Renamed', @UpdatedBy = @UDiocese;
INSERT INTO @Case SELECT N'SupportData 6 rename from another diocese', N'0', CAST(Result AS nvarchar(20)) FROM @S;
DELETE FROM @S; INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 2, @DioceseId = @D, @SupportDataId = 6, @Id = @Cat, @Name = N'CHK158 Renamed', @UpdatedBy = @UDiocese;
INSERT INTO @Case SELECT N'SupportData 6 rename', N'1', CAST(Result AS nvarchar(20)) FROM @S;
UPDATE dbo.News SET CategoryId = @Cat WHERE Id = @Diocese1;
DELETE FROM @S; INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 6, @Id = @Cat, @UpdatedBy = @UDiocese;
INSERT INTO @Case SELECT N'SupportData 6 delete a category in use', N'-4', CAST(Result AS nvarchar(20)) FROM @S;
UPDATE dbo.News SET CategoryId = 1 WHERE Id = @Diocese1;
DELETE FROM @S; INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 6, @Id = @Cat, @UpdatedBy = @UDiocese;
INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 6, @Id = 1, @UpdatedBy = @UDiocese;
INSERT INTO @Case VALUES (N'SupportData 6 delete, then delete a system category', N'1, -2', (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @S));
DELETE FROM @S; INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 1, @DioceseId = @D, @SupportDataId = 2, @Name = N'X', @CreatedBy = @UDiocese;
INSERT INTO @Case SELECT N'SupportData 2 (global list) insert', N'-6', CAST(Result AS nvarchar(20)) FROM @S;

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 3: plan check at 100,000 rows
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @Parishes TABLE (No int IDENTITY (0, 1) PRIMARY KEY, Id int NOT NULL);
INSERT INTO @Parishes (Id) VALUES (@PA);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
OUTPUT inserted.Id INTO @Parishes (Id)
SELECT TOP (99) @D, CONCAT(N'CHK158P', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), CONCAT(N'CHK158 Plan Parish ', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1'
FROM sys.all_objects;

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.News (DioceseId, ParishId, CategoryId, NewsType, Title, NewsDate, ShortDescription, Description, Status, PublishAt, IsFeatured, AllParishes, CreatedBy)
SELECT @D,
       CASE WHEN n.i <= 40000 THEN NULL WHEN n.i <= 70000 THEN @PA ELSE (SELECT p.Id FROM @Parishes AS p WHERE p.No = 1 + n.i % 99) END,
       1 + n.i % 7, CASE WHEN n.i <= 40000 THEN 2 ELSE 3 END, CONCAT(N'News ', n.i), DATEADD(DAY, -(n.i % 3650), '2026-11-23'), N'S', N'', 1 + n.i % 3, @Past, CASE WHEN n.i % 10 = 0 THEN 1 ELSE 0 END,
       CASE WHEN n.i <= 20000 THEN 1 ELSE 0 END, @UDiocese
FROM n;

INSERT INTO dbo.NewsParish (NewsId, ParishId)
SELECT x.Id, p.Id
FROM dbo.News AS x
INNER JOIN @Parishes AS p ON p.No = x.Id % 100
WHERE x.DioceseId = @D AND x.ParishId IS NULL AND x.AllParishes = 0 AND x.Title LIKE N'News %';

INSERT INTO dbo.NewsRole (NewsId, RoleId)
SELECT x.Id, 7 FROM dbo.News AS x WHERE x.DioceseId = @D AND x.Title LIKE N'News %' AND x.Id % 3 = 0;

UPDATE STATISTICS dbo.News;
UPDATE STATISTICS dbo.NewsParish;
UPDATE STATISTICS dbo.NewsRole;

DECLARE @Timing TABLE (No int IDENTITY (1, 1), CallName nvarchar(200), Ms int, Reads bigint);
DECLARE @T0 datetime2(7), @R0 bigint, @Warm int = 0;
DECLARE @P50 int = (SELECT Id FROM @Parishes WHERE No = 50);

-- Each call runs twice; the second (steady state, compiled) is measured.

WHILE @Warm < 2
BEGIN
    DELETE FROM @Timing;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_News_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing SELECT N'Diocese Read/Write, page 1 (40,000 diocese items)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_News_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @PageNumber = 2000, @PageSize = 10, @SortBy = N'title';
    INSERT INTO @Timing SELECT N'Diocese Read/Write, page 2000 by title', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_News_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 0, @PageNumber = 1, @PageSize = 10, @Search = N'News 1', @IsFeatured = 1;
    INSERT INTO @Timing SELECT N'Diocese Read Only, search and featured filter', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_News_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing SELECT N'Parish A Read/Write, all sources, page 1 (30,000 own + 20,200 diocese)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_News_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing SELECT N'Parish A Read Only role 7, all sources, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_News_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @PageNumber = 500, @PageSize = 10, @SortBy = N'publishAt', @SortDescending = 1;
    INSERT INTO @Timing SELECT N'Parish A Read Only role 7, page 500 by publishAt', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_News_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @PageNumber = 1, @PageSize = 10, @Source = 2;
    INSERT INTO @Timing SELECT N'Parish A Read Only role 7, source diocese', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_News_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @P50, @CallerId = @UBStaff, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing SELECT N'Another parish (303 own items) Read/Write, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_News_Manage @ActionId = 4, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @Id = @Diocese1;
    INSERT INTO @Timing SELECT N'Get by id (parish A reader)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC Diocese.usp_SupportData_Manage @ActionId = 5, @DioceseId = @D, @SupportDataId = 6, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing SELECT N'SupportData node 6 list, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SET @Warm += 1;
END

SELECT No, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'PASS' ELSE N'FAIL' END AS Outcome FROM @Case ORDER BY No;
SELECT No, CallName, Ms, Reads FROM @Timing ORDER BY No;
SELECT (SELECT COUNT(*) FROM dbo.News WHERE DioceseId = @D) AS NewsRows, (SELECT COUNT(*) FROM dbo.NewsParish AS np INNER JOIN dbo.News AS x ON x.Id = np.NewsId WHERE x.DioceseId = @D) AS TargetRows,
       (SELECT COUNT(*) FROM dbo.NewsRole AS nr INNER JOIN dbo.News AS x ON x.Id = nr.NewsId WHERE x.DioceseId = @D) AS RoleRows;
DECLARE @Failed int = (SELECT COUNT(*) FROM @Case WHERE Expected <> Actual OR Actual IS NULL);

ROLLBACK TRANSACTION;

-- Unknown action (outside the transaction: the THROW under XACT_ABORT dooms a caller's transaction).
DECLARE @UnknownAction nvarchar(20) = N'no error';
BEGIN TRY
    EXEC dbo.usp_News_Manage @ActionId = 11, @DioceseId = 0, @CallerId = 0;
END TRY
BEGIN CATCH
    SET @UnknownAction = CONCAT(N'THROW ', ERROR_NUMBER());
END CATCH
SELECT N'Unknown ActionId 11' AS CaseName, N'THROW 50001' AS Expected, @UnknownAction AS Actual, CASE WHEN @UnknownAction = N'THROW 50001' THEN N'PASS' ELSE N'FAIL' END AS Outcome;
IF @UnknownAction <> N'THROW 50001'
    SET @Failed += 1;

SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'CHK158%') + (SELECT COUNT(*) FROM dbo.News WHERE Title LIKE N'News %' AND CreatedBy IS NOT NULL AND DioceseId NOT IN (SELECT Id FROM dbo.Diocese)) AS RowsLeftAfterRollback;
IF @Failed > 0
    THROW 50099, 'check_158: at least one case failed.', 1;
