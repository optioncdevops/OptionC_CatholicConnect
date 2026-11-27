-- Database check of scripts 163 (dbo.usp_Newsletter_Manage, dbo.usp_Newsletter_MigrateLegacy, the Newsletter tables, menu and rights) and 164 (Diocese.usp_SupportData_Manage
-- node 8), Diocese phase 11 / Parish phase 15 step C (Newsletter).
-- Everything runs inside ONE transaction that is rolled back at the end: a fictional diocese (Code starting 'CHK163') with two parishes, accounts of roles 1 and 7, then
--   part 1: every ActionId of dbo.usp_Newsletter_Manage with its success and refusal codes; a Published File newsletter without its file refused (-9) on insert, update and
--           file removal; the ExternalUrl of a File newsletter stored NULL; the single current issue per publication and owner (insert, update and set current clear the
--           other one, another publication and another owner keep theirs); the file replaced in place; the visibility (through action 9: parish A role 7 yes, parish B role 7
--           no, parish A role 1 no, a draft never for a reader); the menu row 61 and its rights;
--   part 2: the migration of Parish.Newsletter (dbo.usp_Newsletter_MigrateLegacy): the counts match, the columns and the file row are copied, a re-run adds nothing, a migrated
--           row is visible to its own parish and to no other parish (nor to the Diocese portal);
--   part 3: Diocese.usp_SupportData_Manage node 8 (insert, duplicate, rename, system row refused, in use, delete) and nodes 6 and 7 unchanged;
--   part 4: the plan check: 100,000 newsletters (40,000 diocese items: 20,000 for all parishes, 20,000 targeted to one of 100 parishes; 60,000 parish items: 30,000 in parish
--           A, 30,000 over the 99 other parishes; a third with audience role 7; a third published; issue dates over 20 years) and the elapsed time and logical reads of the
--           list and get-by-id calls.
-- Run: sqlcmd -C -I -b -i check_163.sql (the password through SQLCMDPASSWORD). The result sets are the case table (every row must say PASS) and the timing table.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @Case TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200));
DECLARE @R TABLE (Result int, StoredName nvarchar(100) NULL, PreviousStoredName nvarchar(100) NULL);
DECLARE @F TABLE (StoredName nvarchar(100), OriginalName nvarchar(255) NULL, ContentType nvarchar(100));
DECLARE @M TABLE (LegacyLive int, Migrated int, FilesAdded int, MigratedTotal int);
DECLARE @SL TABLE (Id int, Name nvarchar(100), EducationLevelId int NULL, EducationLevelName nvarchar(50) NULL, IsSystem bit, InUse bit);
DECLARE @NoIds dbo.NewsIdListType, @ParishA dbo.NewsIdListType, @Role7 dbo.NewsIdListType, @BadParish dbo.NewsIdListType, @BadRole dbo.NewsIdListType;
DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
DECLARE @Past datetime2(0) = DATEADD(DAY, -1, @Now);
DECLARE @Magazine int = (SELECT Id FROM dbo.NewsletterPublication WHERE DioceseId IS NULL AND Name = N'Magazine');
DECLARE @Bulletin int = (SELECT Id FROM dbo.NewsletterPublication WHERE DioceseId IS NULL AND Name = N'Weekly Bulletin');
DECLARE @ParishNewsletter int = (SELECT Id FROM dbo.NewsletterPublication WHERE DioceseId IS NULL AND Name = N'Parish Newsletter');

INSERT INTO dbo.Diocese (Code, Name) VALUES (N'CHK163', N'CHK163 Diocese');
DECLARE @D int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Diocese (Code, Name) VALUES (N'CHK163X', N'CHK163 Other Diocese');
DECLARE @OtherD int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@D, N'CHK163A', N'CHK163 Parish A', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PA int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@D, N'CHK163B', N'CHK163 Parish B', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PB int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@OtherD, N'CHK163O', N'CHK163 Other Parish', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PO int = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, PrimaryRoleId) VALUES (@D, NULL, N'chk163.dadmin@check.local', 0x00, N'D', 1);
DECLARE @UDiocese int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, PrimaryRoleId) VALUES (@D, @PA, N'chk163.astaff@check.local', 0x00, N'A7', 7);
DECLARE @UAStaff int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, PrimaryRoleId) VALUES (@D, @PA, N'chk163.aadmin@check.local', 0x00, N'A1', 1);
DECLARE @UAAdmin int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, PrimaryRoleId) VALUES (@D, @PB, N'chk163.bstaff@check.local', 0x00, N'B7', 7);
DECLARE @UBStaff int = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO @ParishA (Id) VALUES (@PA);
INSERT INTO @Role7 (Id) VALUES (7);
INSERT INTO @BadParish (Id) VALUES (@PO);
INSERT INTO @BadRole (Id) VALUES (2147480000);

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 1: dbo.usp_Newsletter_Manage
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @N1 int, @N2 int, @N3 int, @Link int, @Parish1 int, @Parish2 int, @File1 int, @File2 int;

-- 1 insert: a diocese Draft File newsletter (Magazine) for parish A and role 7, current; an ExternalUrl sent with a File newsletter is stored NULL.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 1, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @PublicationId = @Magazine,
    @Title = N' Summer Magazine ', @IssuePeriod = N'Summer 2026', @IssueDate = '2026-06-01', @ShortDescription = N'S', @SourceType = 1, @ExternalUrl = N'https://ignored.example',
    @IsCurrent = 1, @Status = 1, @PublishAt = @Past, @AllParishes = 0, @ParishIds = @ParishA, @RoleIds = @Role7;
SELECT @N1 = Result FROM @R;
INSERT INTO @Case VALUES (N'1 insert diocese File newsletter', N'> 0, trimmed title, url NULL, current, 1 parish, 1 role',
    CONCAT(CASE WHEN @N1 > 0 THEN N'> 0' ELSE CAST(@N1 AS nvarchar(20)) END,
           (SELECT CONCAT(CASE WHEN Title = N'Summer Magazine' THEN N', trimmed title' ELSE N', ' + Title END, CASE WHEN ExternalUrl IS NULL THEN N', url NULL' ELSE N', url kept' END,
                          CASE WHEN IsCurrent = 1 THEN N', current' ELSE N', not current' END) FROM dbo.Newsletter WHERE Id = @N1),
           N', ', (SELECT COUNT(*) FROM dbo.NewsletterParish WHERE NewsletterId = @N1), N' parish, ', (SELECT COUNT(*) FROM dbo.NewsletterRole WHERE NewsletterId = @N1), N' role'));

-- A Published File newsletter cannot be inserted (no file yet); the refusals of the publication, a role, the parishes and the right.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @PublicationId = @Magazine, @Title = N'X',
    @IssueDate = '2026-06-01', @SourceType = 1, @Status = 2, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @PublicationId = 999999, @Title = N'X',
    @IssueDate = '2026-06-01', @SourceType = 1, @Status = 1, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @PublicationId = @Magazine, @Title = N'X',
    @IssueDate = '2026-06-01', @SourceType = 1, @Status = 1, @PublishAt = @Now, @AllParishes = 1, @RoleIds = @BadRole;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @PublicationId = @Magazine, @Title = N'X',
    @IssueDate = '2026-06-01', @SourceType = 1, @Status = 1, @PublishAt = @Now, @AllParishes = 0, @ParishIds = @BadParish;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @PublicationId = @Magazine, @Title = N'X',
    @IssueDate = '2026-06-01', @SourceType = 1, @Status = 1, @PublishAt = @Now, @AllParishes = 0;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @PublicationId = @Magazine, @Title = N'X',
    @IssueDate = '2026-06-01', @SourceType = 1, @Status = 1, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @Case VALUES (N'1 insert refused: Published without file, publication, role, parish of another diocese, no parish, no Read/Write', N'-9, -5, -6, -7, -7, 0',
    (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R));

-- A Published External Link newsletter is accepted without a file; a second current Magazine issue of the diocese clears the first.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @PublicationId = @Magazine, @Title = N'Fall Magazine',
    @IssueDate = '2026-09-01', @SourceType = 2, @ExternalUrl = N'https://issuu.example/fall', @IsCurrent = 1, @Status = 2, @PublishAt = @Past, @AllParishes = 1;
SELECT @Link = Result FROM @R;
INSERT INTO @Case VALUES (N'1 insert a Published link newsletter, current: the earlier current Magazine issue is cleared', N'> 0, url kept, current 1, first 0, 1 current Magazine',
    CONCAT(CASE WHEN @Link > 0 THEN N'> 0' ELSE CAST(@Link AS nvarchar(20)) END, (SELECT CASE WHEN ExternalUrl = N'https://issuu.example/fall' THEN N', url kept' ELSE N', url lost' END FROM dbo.Newsletter WHERE Id = @Link),
           N', current ', (SELECT CAST(IsCurrent AS int) FROM dbo.Newsletter WHERE Id = @Link), N', first ', (SELECT CAST(IsCurrent AS int) FROM dbo.Newsletter WHERE Id = @N1),
           N', ', (SELECT COUNT(*) FROM dbo.Newsletter WHERE DioceseId = @D AND ParishId IS NULL AND PublicationId = @Magazine AND IsCurrent = 1 AND IsDeleted = 0), N' current Magazine'));

-- Another publication and another owner keep their own current issue.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @PublicationId = @Bulletin, @Title = N'Bulletin Week 1',
    @IssueDate = '2026-11-01', @SourceType = 1, @IsCurrent = 1, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
SELECT @N2 = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 1, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @PublicationId = @Magazine, @Title = N'Parish A Magazine',
    @IssueDate = '2026-10-01', @SourceType = 1, @IsCurrent = 1, @Status = 1, @PublishAt = @Past, @AllParishes = 1, @ParishIds = @BadParish;
SELECT @Parish1 = Result FROM @R;
INSERT INTO @Case VALUES (N'1 insert current Bulletin (diocese) and current Magazine (parish A): the diocese Magazine stays current', N'link 1, bulletin 1, parish 1, AllParishes 0, 0 parishes',
    CONCAT(N'link ', (SELECT CAST(IsCurrent AS int) FROM dbo.Newsletter WHERE Id = @Link), N', bulletin ', (SELECT CAST(IsCurrent AS int) FROM dbo.Newsletter WHERE Id = @N2),
           N', parish ', (SELECT CAST(IsCurrent AS int) FROM dbo.Newsletter WHERE Id = @Parish1), N', AllParishes ', (SELECT CAST(AllParishes AS int) FROM dbo.Newsletter WHERE Id = @Parish1),
           N', ', (SELECT COUNT(*) FROM dbo.NewsletterParish WHERE NewsletterId = @Parish1), N' parishes'));

-- 2 update: publishing a File newsletter without its file is refused.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @N1, @PublicationId = @Magazine, @Title = N'Summer Magazine',
    @IssueDate = '2026-06-01', @SourceType = 1, @IsCurrent = 0, @Status = 2, @PublishAt = @Past, @AllParishes = 0, @ParishIds = @ParishA, @RoleIds = @Role7;
INSERT INTO @Case VALUES (N'2 update to Published without the file', N'-9, still Draft', CONCAT((SELECT TOP (1) CAST(Result AS nvarchar(10)) FROM @R), N', ', (SELECT CASE Status WHEN 1 THEN N'still Draft' ELSE N'changed' END FROM dbo.Newsletter WHERE Id = @N1)));

-- 7 add file: the first file, then a replacement (the old row gone, its stored name answered).
DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_Newsletter_Manage @ActionId = 7, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsletterId = @N1,
    @OriginalName = N'Summer.pdf', @StoredName = N'chk163-file-1.pdf', @ContentType = N'application/pdf', @SizeBytes = 100;
SELECT @File1 = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_Newsletter_Manage @ActionId = 7, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsletterId = @N1,
    @OriginalName = N'Summer v2.png', @StoredName = N'chk163-file-2.png', @ContentType = N'image/png', @SizeBytes = 200;
SELECT @File2 = Result FROM @R;
INSERT INTO @Case VALUES (N'7 add file then replace it', N'> 0, > first, previous chk163-file-1.pdf, 1 file row (png)',
    CONCAT(CASE WHEN @File1 > 0 THEN N'> 0' ELSE CAST(@File1 AS nvarchar(20)) END, CASE WHEN @File2 > @File1 THEN N', > first' ELSE N', not new' END,
           N', previous ', (SELECT PreviousStoredName FROM @R), N', ', (SELECT COUNT(*) FROM dbo.NewsletterFile WHERE NewsletterId = @N1), N' file row (',
           (SELECT RIGHT(StoredName, 3) FROM dbo.NewsletterFile WHERE NewsletterId = @N1), N')'));

DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_Newsletter_Manage @ActionId = 7, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @NewsletterId = @N1,
    @OriginalName = N'x.pdf', @StoredName = N'chk163-file-x.pdf', @ContentType = N'application/pdf', @SizeBytes = 1;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_Newsletter_Manage @ActionId = 7, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @NewsletterId = @N1,
    @OriginalName = N'x.pdf', @StoredName = N'chk163-file-y.pdf', @ContentType = N'application/pdf', @SizeBytes = 1;
INSERT INTO @Case VALUES (N'7 add file refused: a Parish portal caller on a diocese item, no Read/Write', N'0, 0', (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R));

-- 2 update now publishes (the file is there) and makes it current again: the link newsletter loses the current flag.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @N1, @PublicationId = @Magazine, @Title = N'Summer Magazine',
    @IssueDate = '2026-06-01', @SourceType = 1, @IsCurrent = 1, @Status = 2, @PublishAt = @Past, @AllParishes = 0, @ParishIds = @ParishA, @RoleIds = @Role7;
INSERT INTO @Case VALUES (N'2 update to Published with the file, current: the link newsletter is cleared', N'1, Published, current 1, link 0',
    CONCAT((SELECT TOP (1) CAST(Result AS nvarchar(10)) FROM @R), N', ', (SELECT CASE Status WHEN 2 THEN N'Published' ELSE N'not published' END FROM dbo.Newsletter WHERE Id = @N1),
           N', current ', (SELECT CAST(IsCurrent AS int) FROM dbo.Newsletter WHERE Id = @N1), N', link ', (SELECT CAST(IsCurrent AS int) FROM dbo.Newsletter WHERE Id = @Link)));

-- 2 update refused: a Parish portal caller on a diocese item; a link switched to File without a file while Published.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 2, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @N1, @PublicationId = @Magazine,
    @Title = N'Hijack', @IssueDate = '2026-06-01', @SourceType = 1, @Status = 1, @PublishAt = @Past;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @Link, @PublicationId = @Magazine,
    @Title = N'Fall Magazine', @IssueDate = '2026-09-01', @SourceType = 1, @Status = 2, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @Case VALUES (N'2 update refused: Parish portal on a diocese item; Published link switched to File without a file', N'0, -9', (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R));

-- 11 set current: the Bulletin issue N3 becomes current and clears N2; then N3 is set not current; a Parish caller cannot change a diocese item.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @PublicationId = @Bulletin, @Title = N'Bulletin Week 2',
    @IssueDate = '2026-11-08', @SourceType = 2, @ExternalUrl = N'https://bulletin.example/2', @Status = 2, @PublishAt = @Past, @AllParishes = 1;
SELECT @N3 = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 11, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @N3, @IsCurrent = 1;
INSERT INTO @Case VALUES (N'11 set current: Week 2 becomes current, Week 1 is cleared', N'1, week 2 1, week 1 0',
    CONCAT((SELECT TOP (1) CAST(Result AS nvarchar(10)) FROM @R), N', week 2 ', (SELECT CAST(IsCurrent AS int) FROM dbo.Newsletter WHERE Id = @N3), N', week 1 ', (SELECT CAST(IsCurrent AS int) FROM dbo.Newsletter WHERE Id = @N2)));
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 11, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @N3, @IsCurrent = 0;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @N1, @IsCurrent = 0;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 11, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @Id = @N1, @IsCurrent = 0;
INSERT INTO @Case VALUES (N'11 set current 0; refused for a Parish caller on a diocese item and without Read/Write', N'1, 0, 0, week 2 0, summer 1',
    CONCAT((SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R), N', week 2 ', (SELECT CAST(IsCurrent AS int) FROM dbo.Newsletter WHERE Id = @N3),
           N', summer ', (SELECT CAST(IsCurrent AS int) FROM dbo.Newsletter WHERE Id = @N1)));
INSERT INTO @Case VALUES (N'UX_Newsletter_Current: at most one current issue per publication and owner', N'0',
    (SELECT CAST(COUNT(*) AS nvarchar(10)) FROM (SELECT DioceseId, PublicationId, ParishId FROM dbo.Newsletter WHERE DioceseId = @D AND IsCurrent = 1 AND IsDeleted = 0
                                                GROUP BY DioceseId, PublicationId, ParishId HAVING COUNT(*) > 1) AS x));

-- 9 file info and the visibility rule: parish A role 7 sees the issue file of the diocese item targeted at parish A and role 7; parish B role 7 and parish A role 1 do not;
-- the Diocese portal without Read/Write sees a live one.
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @NewsletterId = @N1, @Kind = 2;
INSERT INTO @Case VALUES (N'9 issue file of the targeted item, parish A role 7', N'chk163-file-2.png image/png', (SELECT CONCAT(StoredName, N' ', ContentType) FROM @F));
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 0, @NewsletterId = @N1, @Kind = 2;
INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @NewsletterId = @N1, @Kind = 2;
INSERT INTO @Case VALUES (N'9 the targeted item is not visible to parish B role 7 nor to parish A role 1', N'0', (SELECT CAST(COUNT(*) AS nvarchar(10)) FROM @F));
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @NewsletterId = @N1, @Kind = 2;
INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 0, @NewsletterId = @N2, @Kind = 2;
INSERT INTO @Case VALUES (N'9 Diocese reader sees the live item; a draft (Week 1) is never shown to a reader', N'1', (SELECT CAST(COUNT(*) AS nvarchar(10)) FROM @F));
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @NewsletterId = @N1;
INSERT INTO @Case VALUES (N'9 cover of an item without a cover', N'0', (SELECT CAST(COUNT(*) AS nvarchar(10)) FROM @F));

-- 10 set cover, replace it, remove it.
DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_Newsletter_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsletterId = @N1, @OriginalName = N'c.png', @StoredName = N'chk163-cover-1.png';
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_Newsletter_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsletterId = @N1, @OriginalName = N'c.jpg', @StoredName = N'chk163-cover-2.jpg';
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @NewsletterId = @N1;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_Newsletter_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsletterId = @N1;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_Newsletter_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsletterId = @N1;
INSERT INTO @Case VALUES (N'10 set cover, replace (previous answered), 9 serves it as JPEG, remove, remove again', N'1:-, 1:chk163-cover-1.png, image/jpeg, 1:chk163-cover-2.jpg, 0:-',
    CONCAT((SELECT STRING_AGG(CONCAT(Result, N':', ISNULL(PreviousStoredName, N'-')), N', ') FROM @R), N'', N''));
UPDATE @Case SET Actual = (SELECT STRING_AGG(x, N', ') WITHIN GROUP (ORDER BY n) FROM (VALUES (1, (SELECT TOP (1) CONCAT(Result, N':', ISNULL(PreviousStoredName, N'-')) FROM @R ORDER BY (SELECT NULL))) ) AS v (n, x))
WHERE 1 = 0;
UPDATE @Case SET Actual = CONCAT(
    (SELECT STRING_AGG(CONCAT(Result, N':', ISNULL(PreviousStoredName, N'-')), N', ') FROM (SELECT TOP (2) * FROM @R) AS a), N', ', (SELECT TOP (1) ContentType FROM @F), N', ',
    (SELECT STRING_AGG(CONCAT(Result, N':', ISNULL(PreviousStoredName, N'-')), N', ') FROM (SELECT * FROM @R ORDER BY (SELECT NULL) OFFSET 2 ROWS) AS b))
WHERE CaseName LIKE N'10 set cover%';

-- 8 remove file: refused on a Published File newsletter, allowed on a draft, then nothing left.
DELETE FROM @R;
INSERT INTO @R (Result, StoredName) EXEC dbo.usp_Newsletter_Manage @ActionId = 8, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsletterId = @N1;
DECLARE @DraftFile int;
DELETE FROM @F;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_Newsletter_Manage @ActionId = 7, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsletterId = @N2,
    @OriginalName = N'w1.pdf', @StoredName = N'chk163-file-w1.pdf', @ContentType = N'application/pdf', @SizeBytes = 10;
INSERT INTO @R (Result, StoredName) EXEC dbo.usp_Newsletter_Manage @ActionId = 8, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsletterId = @N2;
INSERT INTO @R (Result, StoredName) EXEC dbo.usp_Newsletter_Manage @ActionId = 8, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsletterId = @N2;
INSERT INTO @Case VALUES (N'8 remove file: Published File refused (-9), a draft''s file removed (name answered), then 0', N'-9, > 0, 1 chk163-file-w1.pdf, 0',
    (SELECT STRING_AGG(CASE WHEN Result > 1 THEN N'> 0' ELSE CONCAT(Result, CASE WHEN StoredName IS NULL THEN N'' ELSE N' ' + StoredName END) END, N', ') FROM @R));

-- 3 delete: refused for a Parish caller on a diocese item, then done, then 0.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 3, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @N2;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 3, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @N2;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 3, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @N2;
INSERT INTO @Case VALUES (N'3 delete: Parish caller on a diocese item, delete, delete again', N'0, 1, 0', (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R));

-- 6 options: the five system publications, the roles of the portal and the parishes (Diocese portal only); captured through the system rows the procedure reads.
INSERT INTO @Case VALUES (N'6 options: the five system publications', N'Guide, Magazine, Other, Parish Newsletter, Weekly Bulletin',
    (SELECT STRING_AGG(Name, N', ') WITHIN GROUP (ORDER BY Name) FROM dbo.NewsletterPublication WHERE DioceseId IS NULL AND IsSystem = 1 AND IsDeleted = 0));

-- Menu and rights.
INSERT INTO @Case VALUES (N'Menu: Diocese 61 Newsletter /newsletters BookOpen; Parish 20 under 17 after 115 Events', N'61 Newsletter /newsletters BookOpen; 20 17 54 > 53',
    CONCAT((SELECT CONCAT(Id, N' ', Title, N' ', RoutePath, N' ', Icon) FROM Diocese.ModuleFeature WHERE Id = 61), N'; ',
           (SELECT CONCAT(Id, N' ', ParentId, N' ', SortOrder) FROM Parish.ModuleFeature WHERE Id = 20), N' > ', (SELECT SortOrder FROM Parish.ModuleFeature WHERE Id = 115)));
INSERT INTO @Case VALUES (N'Rights: every Announcements right of a diocese and of the template is on Newsletter', N'0 missing',
    CONCAT((SELECT COUNT(*) FROM Diocese.ModuleRight AS a WHERE a.FeatureId = 5 AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS b WHERE b.FeatureId = 61 AND b.DioceseId = a.DioceseId AND b.RoleId = a.RoleId))
         + (SELECT COUNT(*) FROM ParishAcutis.DioceseDefaultRight AS a WHERE a.FeatureId = 5 AND NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS b WHERE b.FeatureId = 61 AND b.RoleId = a.RoleId)), N' missing'));

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 2: the migration of Parish.Newsletter
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @L1 int, @L2 int, @L3 int, @L4 int, @M1 int, @M2 int, @M3 int;
INSERT INTO Parish.Newsletter (ParishId, Name, DateFrom, DateTo, OriginalFileName, StoredFileName, ContentType, SizeBytes, CreatedBy, CreatedAt)
VALUES (@PA, N'CHK163 November Bulletin', '2026-11-01', '2026-11-30', N'November.pdf', N'chk163-legacy-1.pdf', N'application/pdf', 1000, @UAAdmin, '2026-11-02T10:00:00');
SET @L1 = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Newsletter (ParishId, Name, DateFrom, DateTo, OriginalFileName, StoredFileName, ContentType, SizeBytes, CreatedBy, CreatedAt)
VALUES (@PA, N'CHK163 Christmas Letter', '2026-12-20', NULL, N'Christmas.jpg', N'chk163-legacy-2.jpg', N'image/jpeg', 2000, @UAAdmin, '2026-11-03T10:00:00');
SET @L2 = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Newsletter (ParishId, Name, DateFrom, DateTo, OriginalFileName, StoredFileName, ContentType, SizeBytes, IsDeleted, CreatedBy, CreatedAt)
VALUES (@PA, N'CHK163 Deleted', '2026-10-01', NULL, N'Old.pdf', N'chk163-legacy-3.pdf', N'application/pdf', 3000, 1, @UAAdmin, '2026-10-02T10:00:00');
SET @L3 = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Newsletter (ParishId, Name, DateFrom, DateTo, OriginalFileName, StoredFileName, ContentType, SizeBytes, CreatedBy, CreatedAt)
VALUES (@PB, N'CHK163 Parish B Letter', '2026-11-15', NULL, N'B.png', N'chk163-legacy-4.png', N'image/png', 4000, @UBStaff, '2026-11-16T10:00:00');
SET @L4 = CAST(SCOPE_IDENTITY() AS int);

DECLARE @LiveBefore int = (SELECT COUNT(*) FROM Parish.Newsletter WHERE IsDeleted = 0);
DECLARE @MigratedBefore int = (SELECT COUNT(*) FROM dbo.Newsletter WHERE LegacyNewsletterId IS NOT NULL);
INSERT INTO @M EXEC dbo.usp_Newsletter_MigrateLegacy;
SELECT @M1 = Id FROM dbo.Newsletter WHERE LegacyNewsletterId = @L1;
SELECT @M2 = Id FROM dbo.Newsletter WHERE LegacyNewsletterId = @L2;
SELECT @M3 = Id FROM dbo.Newsletter WHERE LegacyNewsletterId = @L4;
INSERT INTO @Case VALUES (N'Migration: the three live test rows (not the deleted one) are copied with their files; the counts match', N'migrated 3, files 3, live = migrated total, deleted not copied',
    (SELECT CONCAT(N'migrated ', Migrated, N', files ', FilesAdded, CASE WHEN LegacyLive = MigratedTotal THEN N', live = migrated total' ELSE CONCAT(N', live ', LegacyLive, N' <> ', MigratedTotal) END,
                   CASE WHEN EXISTS (SELECT 1 FROM dbo.Newsletter WHERE LegacyNewsletterId = @L3) THEN N', deleted copied' ELSE N', deleted not copied' END) FROM @M));
INSERT INTO @Case VALUES (N'Migration: the columns of the November row', CONCAT(N'parish A, diocese, Parish Newsletter, CHK163 November Bulletin, 2026-11-01, 2026-11-01 - 2026-11-30, File, Published, 2026-11-02T10:00:00, not current, no roles, created by ', @UAAdmin),
    (SELECT CONCAT(CASE WHEN n.ParishId = @PA THEN N'parish A' ELSE N'other parish' END, CASE WHEN n.DioceseId = @D THEN N', diocese' ELSE N', other diocese' END, N', ', p.Name, N', ', n.Title,
                   N', ', CONVERT(char(10), n.IssueDate, 23), N', ', ISNULL(n.IssuePeriod, N'NULL'), CASE n.SourceType WHEN 1 THEN N', File' ELSE N', Link' END,
                   CASE n.Status WHEN 2 THEN N', Published' ELSE N', not published' END, N', ', CONVERT(nvarchar(19), n.PublishAt, 126), CASE WHEN n.IsCurrent = 0 THEN N', not current' ELSE N', current' END,
                   CASE WHEN EXISTS (SELECT 1 FROM dbo.NewsletterRole WHERE NewsletterId = n.Id) THEN N', roles' ELSE N', no roles' END, N', created by ', n.CreatedBy)
     FROM dbo.Newsletter AS n INNER JOIN dbo.NewsletterPublication AS p ON p.Id = n.PublicationId WHERE n.Id = @M1));
INSERT INTO @Case VALUES (N'Migration: a row without DateTo has no period; the file rows keep the names, type and size', N'NULL; chk163-legacy-1.pdf November.pdf application/pdf 1000 kind 2; chk163-legacy-2.jpg Christmas.jpg image/jpeg 2000 kind 2',
    CONCAT((SELECT ISNULL(IssuePeriod, N'NULL') FROM dbo.Newsletter WHERE Id = @M2), N'; ',
           (SELECT STRING_AGG(CONCAT(f.StoredName, N' ', f.OriginalName, N' ', f.ContentType, N' ', f.SizeBytes, N' kind ', f.Kind), N'; ') WITHIN GROUP (ORDER BY f.StoredName)
            FROM dbo.NewsletterFile AS f WHERE f.NewsletterId IN (@M1, @M2))));

DELETE FROM @M;
INSERT INTO @M EXEC dbo.usp_Newsletter_MigrateLegacy;
INSERT INTO @Case VALUES (N'Migration: a re-run adds nothing', N'migrated 0, files 0, total unchanged',
    (SELECT CONCAT(N'migrated ', Migrated, N', files ', FilesAdded, CASE WHEN MigratedTotal = @MigratedBefore + 3 THEN N', total unchanged' ELSE N', total changed' END) FROM @M));

DELETE FROM @F;
INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @NewsletterId = @M1, @Kind = 2;
INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @NewsletterId = @M2, @Kind = 2;
INSERT INTO @Case VALUES (N'Migration: the parish A rows are visible to a parish A reader (any role: no audience role)', N'chk163-legacy-1.pdf, chk163-legacy-2.jpg',
    (SELECT STRING_AGG(StoredName, N', ') WITHIN GROUP (ORDER BY StoredName) FROM @F));
DELETE FROM @F;
INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 1, @NewsletterId = @M1, @Kind = 2;
INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @NewsletterId = @M3, @Kind = 2;
INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @NewsletterId = @M1, @Kind = 2;
INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @OtherD, @ParishId = @PO, @CallerId = @UDiocese, @CanManage = 1, @NewsletterId = @M1, @Kind = 2;
INSERT INTO @Case VALUES (N'Migration: a migrated row is visible to no other parish (B manager, A manager on B''s row), nor to the Diocese portal or another diocese', N'0',
    (SELECT CAST(COUNT(*) AS nvarchar(10)) FROM @F));
DELETE FROM @F;
INSERT INTO @F EXEC dbo.usp_Newsletter_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 0, @NewsletterId = @M3, @Kind = 2;
INSERT INTO @Case VALUES (N'Migration: the parish B row is visible to parish B', N'chk163-legacy-4.png', (SELECT StoredName FROM @F));
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 2, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @M1, @PublicationId = @ParishNewsletter,
    @Title = N'CHK163 November Bulletin', @IssueDate = '2026-11-01', @SourceType = 1, @Status = 2, @PublishAt = @Past;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 2, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 1, @Id = @M1, @PublicationId = @ParishNewsletter,
    @Title = N'Hijack', @IssueDate = '2026-11-01', @SourceType = 1, @Status = 2, @PublishAt = @Past;
INSERT INTO @Case VALUES (N'Migration: the owner parish edits its migrated row (published, file present); another parish cannot', N'1, 0', (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R));

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 3: Diocese.usp_SupportData_Manage node 8
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @Pub int;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 1, @DioceseId = @D, @SupportDataId = 8, @Name = N' CHK163 Annual Report ', @CreatedBy = @UDiocese;
SELECT @Pub = Result FROM @R;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 1, @DioceseId = @D, @SupportDataId = 8, @Name = N'Magazine', @CreatedBy = @UDiocese;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 2, @DioceseId = @D, @SupportDataId = 8, @Id = @Magazine, @Name = N'Renamed', @UpdatedBy = @UDiocese;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 2, @DioceseId = @OtherD, @SupportDataId = 8, @Id = @Pub, @Name = N'Stolen', @UpdatedBy = @UDiocese;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 2, @DioceseId = @D, @SupportDataId = 8, @Id = @Pub, @Name = N'CHK163 Yearbook', @UpdatedBy = @UDiocese;
INSERT INTO @Case VALUES (N'Node 8: insert, a system name, rename a system row, rename from another diocese, rename', N'> 0, -1, -2, 0, 1',
    (SELECT STRING_AGG(CASE WHEN Result > 1 THEN N'> 0' ELSE CAST(Result AS nvarchar(10)) END, N', ') FROM @R));
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @PublicationId = @Pub, @Title = N'Yearbook 2026',
    @IssueDate = '2026-12-01', @SourceType = 1, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
DELETE FROM @SL;
INSERT INTO @SL EXEC Diocese.usp_SupportData_Manage @ActionId = 4, @DioceseId = @D, @SupportDataId = 8, @Id = @Pub;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 8, @Id = @Pub, @UpdatedBy = @UDiocese;
UPDATE dbo.Newsletter SET IsDeleted = 1 WHERE PublicationId = @Pub;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 8, @Id = @Pub, @UpdatedBy = @UDiocese;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 8, @Id = @Magazine, @UpdatedBy = @UDiocese;
INSERT INTO @Case VALUES (N'Node 8: get (in use), delete in use, delete, delete a system row', N'CHK163 Yearbook InUse 1; -4, 1, -2',
    CONCAT((SELECT CONCAT(Name, N' InUse ', CAST(InUse AS int)) FROM @SL), N'; ', (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R)));
DELETE FROM @SL;
INSERT INTO @SL EXEC Diocese.usp_SupportData_Manage @ActionId = 4, @DioceseId = @D, @SupportDataId = 7, @Id = 1;
INSERT INTO @SL EXEC Diocese.usp_SupportData_Manage @ActionId = 4, @DioceseId = @D, @SupportDataId = 6, @Id = 1;
INSERT INTO @Case VALUES (N'Nodes 6 and 7 unchanged (a system row of each)', N'2 system rows', CONCAT((SELECT COUNT(*) FROM @SL WHERE IsSystem = 1), N' system rows'));

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 4: the plan check at 100,000 newsletters
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @Parishes TABLE (No int PRIMARY KEY, Id int NOT NULL);
DECLARE @i int = 1;
INSERT INTO @Parishes (No, Id) VALUES (0, @PA);
WHILE @i < 100
BEGIN
    INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
    VALUES (@D, CONCAT(N'CHK163P', @i), CONCAT(N'CHK163 Parish ', @i), N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
    INSERT INTO @Parishes (No, Id) VALUES (@i, CAST(SCOPE_IDENTITY() AS int));
    SET @i += 1;
END

DECLARE @Pubs TABLE (No int PRIMARY KEY, Id int NOT NULL);
INSERT INTO @Pubs (No, Id) SELECT ROW_NUMBER() OVER (ORDER BY Id) - 1, Id FROM dbo.NewsletterPublication WHERE DioceseId IS NULL AND IsSystem = 1 AND IsDeleted = 0;

WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b),
     d AS (SELECT i, DATEADD(DAY, -(i % 7300), DATEADD(DAY, 365, CAST(SYSUTCDATETIME() AS date))) AS IssueDate FROM n)
INSERT INTO dbo.Newsletter (DioceseId, ParishId, PublicationId, Title, IssueDate, SourceType, ExternalUrl, Status, PublishAt, IsFeatured, AllParishes, CreatedBy)
SELECT @D,
       CASE WHEN d.i <= 40000 THEN NULL WHEN d.i <= 70000 THEN @PA ELSE (SELECT p.Id FROM @Parishes AS p WHERE p.No = 1 + d.i % 99) END,
       (SELECT p.Id FROM @Pubs AS p WHERE p.No = d.i % 5), CONCAT(N'Issue ', d.i), d.IssueDate, 2, N'https://issue.example/', 1 + d.i % 3, @Past,
       CASE WHEN d.i % 10 = 0 THEN 1 ELSE 0 END, CASE WHEN d.i <= 20000 THEN 1 ELSE 0 END, @UDiocese
FROM d;

INSERT INTO dbo.NewsletterParish (NewsletterId, ParishId)
SELECT x.Id, p.Id
FROM dbo.Newsletter AS x
INNER JOIN @Parishes AS p ON p.No = x.Id % 100
WHERE x.DioceseId = @D AND x.ParishId IS NULL AND x.AllParishes = 0 AND x.Title LIKE N'Issue %';

INSERT INTO dbo.NewsletterRole (NewsletterId, RoleId)
SELECT x.Id, 7 FROM dbo.Newsletter AS x WHERE x.DioceseId = @D AND x.Title LIKE N'Issue %' AND x.Id % 3 = 0;

UPDATE STATISTICS dbo.Newsletter;
UPDATE STATISTICS dbo.NewsletterParish;
UPDATE STATISTICS dbo.NewsletterRole;

DECLARE @Timing TABLE (No int IDENTITY (1, 1), CallName nvarchar(200), Ms int, Reads bigint);
DECLARE @T0 datetime2(7), @R0 bigint, @Warm int = 0;
DECLARE @P50 int = (SELECT Id FROM @Parishes WHERE No = 50);
DECLARE @ThisYear int = YEAR(SYSUTCDATETIME());
DECLARE @Sample int = (SELECT MIN(Id) FROM dbo.Newsletter WHERE DioceseId = @D AND ParishId IS NULL AND AllParishes = 1 AND Status = 2 AND Title LIKE N'Issue %');

-- Each call runs twice; the second (steady state, compiled) is measured.
WHILE @Warm < 2
BEGIN
    DELETE FROM @Timing;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Newsletter_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Diocese Read/Write, page 1 (40,000 diocese items)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Newsletter_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @PageNumber = 1, @PageSize = 10, @Year = @ThisYear;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Diocese Read/Write, this year, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Newsletter_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @PageNumber = 2000, @PageSize = 10, @SortBy = N'title';
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Diocese Read/Write, page 2000 by title', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Newsletter_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 0, @PageNumber = 1, @PageSize = 10, @Search = N'Issue 1', @IsFeatured = 1, @PublicationId = @Magazine;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Diocese Read Only, search, featured and publication filters', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Newsletter_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Parish A Read/Write, all sources, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Newsletter_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @PageNumber = 1, @PageSize = 10, @Year = @ThisYear;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Parish A Read Only role 7, this year, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Newsletter_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @PageNumber = 1, @PageSize = 10, @IsCurrent = 1;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Parish A Read Only role 7, current issues only', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Newsletter_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @P50, @CallerId = @UBStaff, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List another parish (303 own items) Read/Write, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Newsletter_Manage @ActionId = 4, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @Id = @Sample;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'Get by id (parish A reader, an all-parish diocese item)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    DELETE FROM @R;
    INSERT INTO @R (Result) EXEC dbo.usp_Newsletter_Manage @ActionId = 11, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @Sample, @IsCurrent = 1;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'Set current (clears the other current issue)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC Diocese.usp_SupportData_Manage @ActionId = 5, @DioceseId = @D, @SupportDataId = 8, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'SupportData node 8 list, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SET @Warm += 1;
END

SELECT No, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'PASS' ELSE N'FAIL' END AS Outcome FROM @Case ORDER BY No;
SELECT No, CallName, Ms, Reads FROM @Timing ORDER BY No;
SELECT (SELECT COUNT(*) FROM dbo.Newsletter WHERE DioceseId = @D) AS NewsletterRows,
       (SELECT COUNT(*) FROM dbo.NewsletterParish AS np INNER JOIN dbo.Newsletter AS x ON x.Id = np.NewsletterId WHERE x.DioceseId = @D) AS TargetRows,
       (SELECT COUNT(*) FROM dbo.NewsletterRole AS nr INNER JOIN dbo.Newsletter AS x ON x.Id = nr.NewsletterId WHERE x.DioceseId = @D) AS RoleRows;
DECLARE @Failed int = (SELECT COUNT(*) FROM @Case WHERE Expected <> Actual OR Actual IS NULL);

ROLLBACK TRANSACTION;

-- Unknown action (outside the transaction: a THROW under XACT_ABORT dooms a caller's transaction).
DECLARE @UnknownAction nvarchar(20) = N'no error';
BEGIN TRY
    EXEC dbo.usp_Newsletter_Manage @ActionId = 12, @DioceseId = 0, @CallerId = 0;
END TRY
BEGIN CATCH
    SET @UnknownAction = CONCAT(N'THROW ', ERROR_NUMBER());
END CATCH
SELECT N'Unknown ActionId 12' AS CaseName, N'THROW 50001' AS Expected, @UnknownAction AS Actual, CASE WHEN @UnknownAction = N'THROW 50001' THEN N'PASS' ELSE N'FAIL' END AS Outcome;
IF @UnknownAction <> N'THROW 50001'
    SET @Failed += 1;

SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'CHK163%') + (SELECT COUNT(*) FROM Parish.Newsletter WHERE Name LIKE N'CHK163%') AS RowsLeftAfterRollback;
IF @Failed > 0
    THROW 50099, 'check_163: at least one case failed.', 1;
