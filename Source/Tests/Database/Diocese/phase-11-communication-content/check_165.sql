-- Database check of scripts 165 (dbo.usp_Circular_Manage, the Circular tables, menu and rights) and 166 (Diocese.usp_SupportData_Manage nodes 9 and 10), Diocese phase 11 /
-- Parish phase 15 step D (Circulars).
-- Everything runs inside ONE transaction that is rolled back at the end: a fictional diocese (Code starting 'CHK165') with two parishes, accounts of roles 1 and 7, then
--   part 1: every ActionId of dbo.usp_Circular_Manage with its success and refusal codes: the number assigned per owner and year ({yyyy}/{NNN}, a typed number skipped,
--           kept on update), the duplicate number (-10), publish without the circular file (-9) on insert, update, republish and file removal, the circular file replaced in
--           place, at most 10 attachments (-8), withdraw and republish (-13 otherwise), supersede (one superseding circular, another owner and a cycle refused with -4),
--           the visibility through action 9 (parish A role 7 yes, parish B no, a withdrawn circular still visible, a draft never for a reader), the acknowledgment (once per
--           parish, -11 the second time, -12 for a parish circular or a withdrawn one, 0 for a reader or the Diocese portal), the supersede options, the menu rows 62 and
--           116 and their rights;
--   part 2: Diocese.usp_SupportData_Manage nodes 9 and 10 (insert, duplicate, rename, system row refused, in use, delete) and node 8 unchanged;
--   part 3: the plan check: 100,000 circulars (40,000 diocese circulars: 20,000 for all parishes, 20,000 targeted to one of 100 parishes; 60,000 parish circulars: 30,000 in
--           parish A, 30,000 over the 99 other parishes; a third with audience role 7; a third published, a third withdrawn; a fifth requiring acknowledgment; issue dates
--           over 20 years), one all-parish circular acknowledged by 60 of the 100 parishes, and the elapsed time and logical reads of the list, get-by-id, report,
--           supersede-options and acknowledge calls.
-- Run: sqlcmd -C -I -b -i check_165.sql (the password through SQLCMDPASSWORD). The result sets are the case table (every row must say PASS) and the timing table.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @Case TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(300), Actual nvarchar(300));
DECLARE @R TABLE (Result int, StoredName nvarchar(100) NULL, PreviousStoredName nvarchar(100) NULL);
DECLARE @F TABLE (StoredName nvarchar(100), OriginalName nvarchar(255) NULL, ContentType nvarchar(100));
DECLARE @O TABLE (Id int, CircularNumber nvarchar(50), Title nvarchar(200), IssueDate char(10));
DECLARE @SL TABLE (Id int, Name nvarchar(100), EducationLevelId int NULL, EducationLevelName nvarchar(50) NULL, IsSystem bit, InUse bit);
DECLARE @NoIds dbo.NewsIdListType, @ParishA dbo.NewsIdListType, @Role7 dbo.NewsIdListType, @BadParish dbo.NewsIdListType, @BadRole dbo.NewsIdListType;
DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
DECLARE @Past datetime2(0) = DATEADD(DAY, -1, @Now);
DECLARE @Bishop int = (SELECT Id FROM dbo.CircularIssuer WHERE DioceseId IS NULL AND Name = N'Bishop');
DECLARE @Decree int = (SELECT Id FROM dbo.CircularCategory WHERE DioceseId IS NULL AND Name = N'Decree');
DECLARE @Liturgical int = (SELECT Id FROM dbo.CircularCategory WHERE DioceseId IS NULL AND Name = N'Liturgical');
DECLARE @English int = (SELECT TOP (1) Id FROM dbo.Language WHERE IsActive = 1 ORDER BY Id);

INSERT INTO dbo.Diocese (Code, Name) VALUES (N'CHK165', N'CHK165 Diocese');
DECLARE @D int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Diocese (Code, Name) VALUES (N'CHK165X', N'CHK165 Other Diocese');
DECLARE @OtherD int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@D, N'CHK165A', N'CHK165 Parish A', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PA int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@D, N'CHK165B', N'CHK165 Parish B', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PB int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@OtherD, N'CHK165O', N'CHK165 Other Parish', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PO int = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@D, NULL, N'chk165.dadmin@check.local', 0x00, N'D', N'Admin', 1);
DECLARE @UDiocese int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@D, @PA, N'chk165.astaff@check.local', 0x00, N'A7', N'Staff', 7);
DECLARE @UAStaff int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@D, @PA, N'chk165.aadmin@check.local', 0x00, N'Anna', N'Admin', 1);
DECLARE @UAAdmin int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@D, @PB, N'chk165.bstaff@check.local', 0x00, N'B7', N'Staff', 7);
DECLARE @UBStaff int = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO @ParishA (Id) VALUES (@PA);
INSERT INTO @Role7 (Id) VALUES (7);
INSERT INTO @BadParish (Id) VALUES (@PO);
INSERT INTO @BadRole (Id) VALUES (2147480000);

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 1: dbo.usp_Circular_Manage
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @C1 int, @C2 int, @C3 int, @C4 int, @CA int, @CW int, @File1 int, @File2 int, @Att int;

-- 1 insert: a diocese Draft circular for parish A and role 7 with an assigned number; a parish circular of parish A gets its own sequence and no acknowledgment.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N' Lenten Decree ', @IssueDate = '2026-02-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @LanguageId = @English, @ShortDescription = N'S', @Content = N'<p>Body</p>', @EffectiveDate = '2026-02-15',
    @ReadOutInstruction = N'Read at all Masses', @IsAcknowledgmentRequired = 1, @AcknowledgmentDueDate = '2026-02-10', @Status = 1, @PublishAt = @Past, @AllParishes = 0,
    @ParishIds = @ParishA, @RoleIds = @Role7;
SELECT @C1 = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'Second', @IssueDate = '2026-03-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Past, @AllParishes = 1;
SELECT @C2 = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CircularNumber = N'2026/003', @Title = N'Typed',
    @IssueDate = '2026-03-02', @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Past, @AllParishes = 1;
SELECT @C3 = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'Fourth', @IssueDate = '2026-03-03',
    @IssuedById = @Bishop, @CategoryId = @Liturgical, @ShortDescription = N'S', @Status = 1, @PublishAt = @Past, @AllParishes = 1;
SELECT @C4 = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Title = N'Parish A Letter',
    @IssueDate = '2026-04-01', @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @IsAcknowledgmentRequired = 1, @AcknowledgmentDueDate = '2026-05-01',
    @Status = 1, @PublishAt = @Past, @AllParishes = 1, @ParishIds = @BadParish;
SELECT @CA = Result FROM @R;
INSERT INTO @Case VALUES (N'1 insert: numbers per owner and year (typed 2026/003 skipped), trimmed title, the parish circular without acknowledgment or parishes',
    N'2026/001 Lenten Decree ack 1 2026-02-10 1 parish 1 role; 2026/002; 2026/003; 2026/004; parish 2026/001 ack 0 NULL all 0 0 parishes',
    CONCAT((SELECT CONCAT(CircularNumber, N' ', Title, N' ack ', CAST(IsAcknowledgmentRequired AS int), N' ', CONVERT(char(10), AcknowledgmentDueDate, 23)) FROM dbo.Circular WHERE Id = @C1),
           N' ', (SELECT COUNT(*) FROM dbo.CircularParish WHERE CircularId = @C1), N' parish ', (SELECT COUNT(*) FROM dbo.CircularRole WHERE CircularId = @C1), N' role; ',
           (SELECT CircularNumber FROM dbo.Circular WHERE Id = @C2), N'; ', (SELECT CircularNumber FROM dbo.Circular WHERE Id = @C3), N'; ',
           (SELECT CircularNumber FROM dbo.Circular WHERE Id = @C4), N'; parish ',
           (SELECT CONCAT(CircularNumber, N' ack ', CAST(IsAcknowledgmentRequired AS int), N' ', ISNULL(CONVERT(nvarchar(10), AcknowledgmentDueDate, 23), N'NULL'), N' all ', CAST(AllParishes AS int)) FROM dbo.Circular WHERE Id = @CA),
           N' ', (SELECT COUNT(*) FROM dbo.CircularParish WHERE CircularId = @CA), N' parishes'));

-- Refusals of an insert.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'X', @IssueDate = '2026-03-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 2, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'X', @IssueDate = '2026-03-01',
    @IssuedById = 999999, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'X', @IssueDate = '2026-03-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @LanguageId = 999999, @ShortDescription = N'S', @Status = 1, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'X', @IssueDate = '2026-03-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @SupersedesId = @CA, @ShortDescription = N'S', @Status = 1, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'X', @IssueDate = '2026-03-01',
    @IssuedById = @Bishop, @CategoryId = 999999, @ShortDescription = N'S', @Status = 1, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'X', @IssueDate = '2026-03-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Now, @AllParishes = 1, @RoleIds = @BadRole;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'X', @IssueDate = '2026-03-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Now, @AllParishes = 0, @ParishIds = @BadParish;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'X', @IssueDate = '2026-03-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Now, @AllParishes = 0;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CircularNumber = N' 2026/002 ', @Title = N'X',
    @IssueDate = '2026-03-01', @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @Title = N'X', @IssueDate = '2026-03-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @Case VALUES (N'1 insert refused: Published, issuer, language, supersede another owner, category, role, parish of another diocese, no parish, duplicate number, no right',
    N'-9, -2, -3, -4, -5, -6, -7, -7, -10, 0', (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R));

-- 2 update: an empty number keeps it; a used number is refused; publishing without the circular file is refused.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C2, @CircularNumber = N'', @Title = N'Second Edited',
    @IssueDate = '2026-03-01', @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C2, @CircularNumber = N'2026/001', @Title = N'Second Edited',
    @IssueDate = '2026-03-01', @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C1, @Title = N'Lenten Decree',
    @IssueDate = '2026-02-01', @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @IsAcknowledgmentRequired = 1, @AcknowledgmentDueDate = '2026-02-10',
    @Status = 2, @PublishAt = @Past, @AllParishes = 0, @ParishIds = @ParishA, @RoleIds = @Role7;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @C2, @Title = N'Hijack',
    @IssueDate = '2026-03-01', @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Past;
INSERT INTO @Case VALUES (N'2 update: number kept, a used number, Published without the file, a Parish caller on a diocese circular',
    N'1, -10, -9, 0; 2026/002 Second Edited', CONCAT((SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R), N'; ', (SELECT CONCAT(CircularNumber, N' ', Title) FROM dbo.Circular WHERE Id = @C2)));

-- 7 add file: the circular file, then a replacement; 10 attachments then an eleventh refused.
DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_Circular_Manage @ActionId = 7, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CircularId = @C1, @Kind = 2,
    @OriginalName = N'Decree.pdf', @StoredName = N'chk165-file-1.pdf', @ContentType = N'application/pdf', @SizeBytes = 100;
SELECT @File1 = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_Circular_Manage @ActionId = 7, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CircularId = @C1, @Kind = 2,
    @OriginalName = N'Decree v2.pdf', @StoredName = N'chk165-file-2.pdf', @ContentType = N'application/pdf', @SizeBytes = 200;
SELECT @File2 = Result FROM @R;
INSERT INTO @Case VALUES (N'7 add the circular file then replace it', N'> 0, > first, previous chk165-file-1.pdf, 1 circular file',
    CONCAT(CASE WHEN @File1 > 0 THEN N'> 0' ELSE CAST(@File1 AS nvarchar(20)) END, CASE WHEN @File2 > @File1 THEN N', > first' ELSE N', not new' END,
           N', previous ', (SELECT PreviousStoredName FROM @R), N', ', (SELECT COUNT(*) FROM dbo.CircularFile WHERE CircularId = @C1 AND Kind = 2), N' circular file'));

DECLARE @k int = 1;
WHILE @k <= 11
BEGIN
    DELETE FROM @R;
    DECLARE @AttName nvarchar(100) = CONCAT(N'chk165-att-', @k, N'.png');
    INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_Circular_Manage @ActionId = 7, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CircularId = @C1, @Kind = 1,
        @OriginalName = N'a.png', @StoredName = @AttName, @ContentType = N'image/png', @SizeBytes = 10;
    IF @k = 1 SELECT @Att = Result FROM @R;
    SET @k += 1;
END
INSERT INTO @Case VALUES (N'7 attachments: ten accepted, the eleventh refused', N'-8, 10 attachments', CONCAT((SELECT Result FROM @R), N', ', (SELECT COUNT(*) FROM dbo.CircularFile WHERE CircularId = @C1 AND Kind = 1), N' attachments'));

-- Publish now (the file is there), then the file cannot be removed; an attachment can.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C1, @Title = N'Lenten Decree',
    @IssueDate = '2026-02-01', @IssuedById = @Bishop, @CategoryId = @Decree, @LanguageId = @English, @ShortDescription = N'S', @IsAcknowledgmentRequired = 1,
    @AcknowledgmentDueDate = '2026-02-10', @Status = 2, @PublishAt = @Past, @AllParishes = 0, @ParishIds = @ParishA, @RoleIds = @Role7;
INSERT INTO @R (Result, StoredName) EXEC dbo.usp_Circular_Manage @ActionId = 8, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CircularId = @C1, @Kind = 2;
INSERT INTO @R (Result, StoredName) EXEC dbo.usp_Circular_Manage @ActionId = 8, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CircularId = @C1, @Kind = 1, @FileId = @Att;
INSERT INTO @R (Result, StoredName) EXEC dbo.usp_Circular_Manage @ActionId = 8, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CircularId = @C1, @Kind = 1, @FileId = @Att;
INSERT INTO @Case VALUES (N'2 publish with the file; 8 remove the circular file refused, an attachment removed, removed again', N'1, -9, 1 chk165-att-1.png, 0',
    (SELECT STRING_AGG(CONCAT(CAST(Result AS nvarchar(10)), CASE WHEN StoredName IS NULL THEN N'' ELSE N' ' + StoredName END), N', ') FROM @R));

-- 10 set status: withdraw, a second withdraw refused, republish; a Draft cannot be withdrawn; republish without the circular file refused.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C1, @Status = 3;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C1, @Status = 3;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C1, @Status = 2;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C2, @Status = 3;
UPDATE dbo.Circular SET Status = 3 WHERE Id = @C2;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C2, @Status = 2;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @Id = @C1, @Status = 3;
UPDATE dbo.Circular SET Status = 1 WHERE Id = @C2;
INSERT INTO @Case VALUES (N'10 withdraw, withdraw again, republish, withdraw a Draft, republish without the file, no right', N'1, -13, 1, -13, -9, 0',
    (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R));

-- Supersede: C3 supersedes C2; C4 cannot also supersede C2; C2 cannot supersede C3 (a cycle); C4 supersedes C3 (a chain), then C2 cannot supersede C4 (a longer cycle).
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C3, @Title = N'Typed', @IssueDate = '2026-03-02',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @SupersedesId = @C2, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C4, @Title = N'Fourth', @IssueDate = '2026-03-03',
    @IssuedById = @Bishop, @CategoryId = @Liturgical, @ShortDescription = N'S', @SupersedesId = @C2, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C2, @Title = N'Second Edited', @IssueDate = '2026-03-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @SupersedesId = @C3, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C4, @Title = N'Fourth', @IssueDate = '2026-03-03',
    @IssuedById = @Bishop, @CategoryId = @Liturgical, @ShortDescription = N'S', @SupersedesId = @C3, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C2, @Title = N'Second Edited', @IssueDate = '2026-03-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @SupersedesId = @C4, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C2, @Title = N'Second Edited', @IssueDate = '2026-03-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @SupersedesId = @C2, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @Case VALUES (N'Supersede: C3 > C2; C4 > C2 again; C2 > C3 (cycle); C4 > C3 (chain); C2 > C4 (longer cycle); C2 > itself', N'1, -4, -4, 1, -4, -4',
    (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R));

-- 13 supersede options: for C2 (being edited) neither itself, nor C3 and C4 (they supersede it through the chain), nor C1's... C1 qualifies; for a new circular C2 is out
-- (C3 supersedes it) and C3 is out (C4 supersedes it).
DELETE FROM @O;
INSERT INTO @O EXEC dbo.usp_Circular_Manage @ActionId = 13, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @ExcludeId = @C2;
DECLARE @OptionsForC2 nvarchar(200) = (SELECT STRING_AGG(Title, N', ') WITHIN GROUP (ORDER BY Title) FROM @O);
DELETE FROM @O;
INSERT INTO @O EXEC dbo.usp_Circular_Manage @ActionId = 13, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1;
DECLARE @OptionsForNew nvarchar(200) = (SELECT STRING_AGG(Title, N', ') WITHIN GROUP (ORDER BY Title) FROM @O);
DELETE FROM @O;
INSERT INTO @O EXEC dbo.usp_Circular_Manage @ActionId = 13, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Search = N'2026/00';
INSERT INTO @O EXEC dbo.usp_Circular_Manage @ActionId = 13, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1;
INSERT INTO @O EXEC dbo.usp_Circular_Manage @ActionId = 13, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0;
INSERT INTO @Case VALUES (N'13 supersede options: for C2; for a new circular; search by number prefix, parish A own, no right',
    N'Lenten Decree; Fourth, Lenten Decree; 2 by number + 1 parish + 0',
    CONCAT(@OptionsForC2, N'; ', @OptionsForNew, N'; ', (SELECT COUNT(*) FROM @O WHERE Title <> N'Parish A Letter'), N' by number + ', (SELECT COUNT(*) FROM @O WHERE Title = N'Parish A Letter'), N' parish + 0'));

-- 9 file info and the visibility: C1 (Published, parish A, role 7): parish A role 7 yes, parish B no, parish A role 1 no, the Diocese portal reader yes; withdrawn still visible;
-- C2 (Draft) never for a reader.
DELETE FROM @F;
INSERT INTO @F EXEC dbo.usp_Circular_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @CircularId = @C1, @Kind = 2;
INSERT INTO @F EXEC dbo.usp_Circular_Manage @ActionId = 9, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @CircularId = @C1, @Kind = 2;
DECLARE @VisibleCount int = (SELECT COUNT(*) FROM @F WHERE StoredName = N'chk165-file-2.pdf');
DELETE FROM @F;
INSERT INTO @F EXEC dbo.usp_Circular_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 0, @CircularId = @C1, @Kind = 2;
INSERT INTO @F EXEC dbo.usp_Circular_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @CircularId = @C1, @Kind = 2;
INSERT INTO @F EXEC dbo.usp_Circular_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @CircularId = @C2, @Kind = 2;
INSERT INTO @F EXEC dbo.usp_Circular_Manage @ActionId = 9, @DioceseId = @OtherD, @ParishId = @PO, @CallerId = @UDiocese, @CanManage = 1, @CircularId = @C1, @Kind = 2;
DECLARE @HiddenCount int = (SELECT COUNT(*) FROM @F);
UPDATE dbo.Circular SET Status = 3 WHERE Id = @C1;
DECLARE @Att2 int = @Att + 1;
DELETE FROM @F;
INSERT INTO @F EXEC dbo.usp_Circular_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @CircularId = @C1, @Kind = 1, @FileId = @File2;
INSERT INTO @F EXEC dbo.usp_Circular_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @CircularId = @C1, @FileId = @Att;
INSERT INTO @F EXEC dbo.usp_Circular_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @CircularId = @C1, @Kind = 1, @FileId = @Att2;
UPDATE dbo.Circular SET Status = 2 WHERE Id = @C1;
INSERT INTO @Case VALUES (N'9 visibility: parish A role 7 and the Diocese reader see C1; parish B, parish A role 1, a draft, another diocese do not; withdrawn still visible (an attachment)',
    N'2 visible, 0 hidden, withdrawn chk165-att-2.png', CONCAT(@VisibleCount, N' visible, ', @HiddenCount, N' hidden, withdrawn ', (SELECT STRING_AGG(StoredName, N', ') FROM @F)));

-- 11 acknowledge: parish A Read/Write once, then -11; a reader 0; the Diocese portal 0; parish B (not targeted) 0; a parish circular -12; withdrawn -12; not required -12.
UPDATE dbo.Circular SET Status = 2 WHERE Id = @CA;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @CircularId = @C1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 1, @CircularId = @C1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 1, @CircularId = @C1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 11, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CircularId = @C1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 1, @CircularId = @C1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @CircularId = @CA;
UPDATE dbo.Circular SET Status = 2 WHERE Id = @C4;
INSERT INTO dbo.CircularFile (CircularId, Kind, OriginalName, StoredName, ContentType, SizeBytes) VALUES (@C4, 2, N'f.pdf', N'chk165-c4.pdf', N'application/pdf', 1);
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @CircularId = @C4;
UPDATE dbo.Circular SET Status = 3, IsAcknowledgmentRequired = 1, AcknowledgmentDueDate = '2026-12-31' WHERE Id = @C4;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @CircularId = @C4;
INSERT INTO @Case VALUES (N'11 acknowledge: reader, Read/Write, again, Diocese portal, parish B, parish circular, not required, withdrawn', N'0, 1, -11, 0, 0, -12, -12, -12; by A7 Staff late',
    CONCAT((SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R), N'; by ',
           (SELECT CONCAT(u.FirstName, N' ', u.LastName, CASE WHEN CAST(a.AcknowledgedAt AS date) > c.AcknowledgmentDueDate THEN N' late' ELSE N' on time' END)
            FROM dbo.CircularAcknowledgment AS a INNER JOIN dbo.UserDetails AS u ON u.Id = a.AcknowledgedBy INNER JOIN dbo.Circular AS c ON c.Id = a.CircularId WHERE a.CircularId = @C1)));

-- 3 delete: a Parish caller on a diocese circular 0, delete 1, again 0; a deleted superseding circular frees the superseded one (C4 superseded C3).
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 3, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @C4;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 3, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C4;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 3, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C4;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @C2, @Title = N'Second Edited', @IssueDate = '2026-03-01',
    @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @SupersedesId = @C1, @Status = 1, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @Case VALUES (N'3 delete: Parish caller on a diocese circular, delete, again; C2 may then supersede C1', N'0, 1, 0, 1', (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R));

-- 6 options: the system categories and issuers.
INSERT INTO @Case VALUES (N'6 options: the system issuers and categories', N'Bishop, Chancellor, Department, Parish Priest, Vicar General; Administrative, Clergy Assignment, Collection / Finance, Decree, Education, Liturgical, Pastoral Letter',
    CONCAT((SELECT STRING_AGG(Name, N', ') WITHIN GROUP (ORDER BY Name) FROM dbo.CircularIssuer WHERE DioceseId IS NULL AND IsSystem = 1 AND IsDeleted = 0), N'; ',
           (SELECT STRING_AGG(Name, N', ') WITHIN GROUP (ORDER BY Name) FROM dbo.CircularCategory WHERE DioceseId IS NULL AND IsSystem = 1 AND IsDeleted = 0)));

-- Menu and rights.
INSERT INTO @Case VALUES (N'Menu: Diocese 62 Circulars /circulars FileText 29; Parish 116 under 17 /circulars 54', N'62 Circulars /circulars FileText 29; 116 17 /circulars 54',
    CONCAT((SELECT CONCAT(Id, N' ', Title, N' ', RoutePath, N' ', Icon, N' ', SortOrder) FROM Diocese.ModuleFeature WHERE Id = 62), N'; ',
           (SELECT CONCAT(Id, N' ', ParentId, N' ', RoutePath, N' ', SortOrder) FROM Parish.ModuleFeature WHERE Id = 116)));
INSERT INTO @Case VALUES (N'Rights: every Announcements right of a diocese, of the template and of the Parish portal is on Circulars', N'0 missing',
    CONCAT((SELECT COUNT(*) FROM Diocese.ModuleRight AS a WHERE a.FeatureId = 5 AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS b WHERE b.FeatureId = 62 AND b.DioceseId = a.DioceseId AND b.RoleId = a.RoleId))
         + (SELECT COUNT(*) FROM ParishAcutis.DioceseDefaultRight AS a WHERE a.FeatureId = 5 AND NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS b WHERE b.FeatureId = 62 AND b.RoleId = a.RoleId))
         + (SELECT COUNT(*) FROM Parish.ModuleRight AS a WHERE a.FeatureId = 21 AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS b WHERE b.FeatureId = 116 AND b.RoleId = a.RoleId
                                                                                              AND (b.ParishId = a.ParishId OR (b.ParishId IS NULL AND a.ParishId IS NULL)))), N' missing'));

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 2: Diocese.usp_SupportData_Manage nodes 9 and 10
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @Issuer int, @Category int;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 1, @DioceseId = @D, @SupportDataId = 9, @Name = N' CHK165 Curia Office ', @CreatedBy = @UDiocese;
SELECT @Issuer = Result FROM @R;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 1, @DioceseId = @D, @SupportDataId = 9, @Name = N'Bishop', @CreatedBy = @UDiocese;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 2, @DioceseId = @D, @SupportDataId = 9, @Id = @Bishop, @Name = N'Renamed', @UpdatedBy = @UDiocese;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 2, @DioceseId = @OtherD, @SupportDataId = 9, @Id = @Issuer, @Name = N'Stolen', @UpdatedBy = @UDiocese;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 2, @DioceseId = @D, @SupportDataId = 9, @Id = @Issuer, @Name = N'CHK165 Chancery', @UpdatedBy = @UDiocese;
INSERT INTO @Case VALUES (N'Node 9: insert, a system name, rename a system row, rename from another diocese, rename', N'> 0, -1, -2, 0, 1',
    (SELECT STRING_AGG(CASE WHEN Result > 1 THEN N'> 0' ELSE CAST(Result AS nvarchar(10)) END, N', ') FROM @R));
DELETE FROM @R;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 1, @DioceseId = @D, @SupportDataId = 10, @Name = N'CHK165 Youth', @CreatedBy = @UDiocese;
SELECT @Category = Result FROM @R;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 1, @DioceseId = @D, @SupportDataId = 10, @Name = N'Decree', @CreatedBy = @UDiocese;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 10, @Id = @Decree, @UpdatedBy = @UDiocese;
INSERT INTO @Case VALUES (N'Node 10: insert, a system name, delete a system row', N'> 0, -1, -2', (SELECT STRING_AGG(CASE WHEN Result > 1 THEN N'> 0' ELSE CAST(Result AS nvarchar(10)) END, N', ') FROM @R));

DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'Uses Own Lists', @IssueDate = '2026-06-01',
    @IssuedById = @Issuer, @CategoryId = @Category, @ShortDescription = N'S', @Status = 1, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @OtherD, @CallerId = @UDiocese, @CanManage = 1, @Title = N'Other Diocese', @IssueDate = '2026-06-01',
    @IssuedById = @Issuer, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @OtherD, @CallerId = @UDiocese, @CanManage = 1, @Title = N'Other Diocese', @IssueDate = '2026-06-01',
    @IssuedById = @Bishop, @CategoryId = @Category, @ShortDescription = N'S', @Status = 1, @PublishAt = @Past, @AllParishes = 1;
DELETE FROM @SL;
INSERT INTO @SL EXEC Diocese.usp_SupportData_Manage @ActionId = 4, @DioceseId = @D, @SupportDataId = 9, @Id = @Issuer;
INSERT INTO @SL EXEC Diocese.usp_SupportData_Manage @ActionId = 4, @DioceseId = @D, @SupportDataId = 10, @Id = @Category;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 9, @Id = @Issuer, @UpdatedBy = @UDiocese;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 10, @Id = @Category, @UpdatedBy = @UDiocese;
UPDATE dbo.Circular SET IsDeleted = 1 WHERE IssuedById = @Issuer;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 9, @Id = @Issuer, @UpdatedBy = @UDiocese;
INSERT INTO @R (Result) EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 10, @Id = @Category, @UpdatedBy = @UDiocese;
INSERT INTO @Case VALUES (N'Nodes 9 and 10: a circular uses the own rows; another diocese cannot; get (in use); delete in use; delete',
    N'> 0, -2, -5, -4, -4, 1, 1; CHK165 Chancery InUse 1, CHK165 Youth InUse 1',
    CONCAT((SELECT STRING_AGG(CASE WHEN Result > 1 THEN N'> 0' ELSE CAST(Result AS nvarchar(10)) END, N', ') FROM @R), N'; ',
           (SELECT STRING_AGG(CONCAT(Name, N' InUse ', CAST(InUse AS int)), N', ') WITHIN GROUP (ORDER BY Name) FROM @SL)));
DELETE FROM @SL;
INSERT INTO @SL EXEC Diocese.usp_SupportData_Manage @ActionId = 4, @DioceseId = @D, @SupportDataId = 8, @Id = 1;
INSERT INTO @Case VALUES (N'Node 8 unchanged (a system row)', N'1 system rows', CONCAT((SELECT COUNT(*) FROM @SL WHERE IsSystem = 1), N' system rows'));

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 3: the plan check at 100,000 circulars
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @Parishes TABLE (No int PRIMARY KEY, Id int NOT NULL);
DECLARE @i int = 1;
INSERT INTO @Parishes (No, Id) VALUES (0, @PA);
WHILE @i < 100
BEGIN
    INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
    VALUES (@D, CONCAT(N'CHK165P', @i), CONCAT(N'CHK165 Parish ', @i), N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
    INSERT INTO @Parishes (No, Id) VALUES (@i, CAST(SCOPE_IDENTITY() AS int));
    SET @i += 1;
END

DECLARE @Cats TABLE (No int PRIMARY KEY, Id int NOT NULL);
INSERT INTO @Cats (No, Id) SELECT ROW_NUMBER() OVER (ORDER BY Id) - 1, Id FROM dbo.CircularCategory WHERE DioceseId IS NULL AND IsSystem = 1 AND IsDeleted = 0;

WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b),
     d AS (SELECT i, DATEADD(DAY, -(i % 7300), DATEADD(DAY, 365, CAST(SYSUTCDATETIME() AS date))) AS IssueDate FROM n)
INSERT INTO dbo.Circular (DioceseId, ParishId, CircularNumber, Title, IssueDate, IssuedById, CategoryId, LanguageId, ShortDescription, IsAcknowledgmentRequired, AcknowledgmentDueDate,
                          Status, PublishAt, IsFeatured, AllParishes, CreatedBy)
SELECT @D,
       CASE WHEN d.i <= 40000 THEN NULL WHEN d.i <= 70000 THEN @PA ELSE (SELECT p.Id FROM @Parishes AS p WHERE p.No = 1 + d.i % 99) END,
       CONCAT(N'B/', d.i), CONCAT(N'Circular ', d.i), d.IssueDate, @Bishop, (SELECT c.Id FROM @Cats AS c WHERE c.No = d.i % 7), CASE WHEN d.i % 2 = 0 THEN @English END, N'S',
       CASE WHEN d.i <= 40000 AND d.i % 5 = 0 THEN 1 ELSE 0 END, CASE WHEN d.i <= 40000 AND d.i % 5 = 0 THEN DATEADD(DAY, 30, d.IssueDate) END,
       1 + d.i % 3, @Past, CASE WHEN d.i % 10 = 0 THEN 1 ELSE 0 END, CASE WHEN d.i <= 20000 THEN 1 ELSE 0 END, @UDiocese
FROM d;

INSERT INTO dbo.CircularParish (CircularId, ParishId)
SELECT x.Id, p.Id
FROM dbo.Circular AS x
INNER JOIN @Parishes AS p ON p.No = x.Id % 100
WHERE x.DioceseId = @D AND x.ParishId IS NULL AND x.AllParishes = 0 AND x.Title LIKE N'Circular %';

INSERT INTO dbo.CircularRole (CircularId, RoleId)
SELECT x.Id, 7 FROM dbo.Circular AS x WHERE x.DioceseId = @D AND x.Title LIKE N'Circular %' AND x.Id % 3 = 0;

-- The report circular: for all parishes, published, due in the past; acknowledged by 60 of the 100 parishes (20 of them late).
DECLARE @Report int = (SELECT MIN(Id) FROM dbo.Circular WHERE DioceseId = @D AND ParishId IS NULL AND AllParishes = 1 AND IsAcknowledgmentRequired = 1 AND Status = 2 AND Title LIKE N'Circular %'
                       AND NOT EXISTS (SELECT 1 FROM dbo.CircularRole WHERE CircularId = Circular.Id));
UPDATE dbo.Circular SET IssueDate = DATEADD(DAY, -60, CAST(@Now AS date)), AcknowledgmentDueDate = DATEADD(DAY, -10, CAST(@Now AS date)) WHERE Id = @Report;
INSERT INTO dbo.CircularAcknowledgment (CircularId, ParishId, AcknowledgedBy, AcknowledgedAt)
SELECT @Report, p.Id, @UAAdmin, CASE WHEN p.No < 40 THEN DATEADD(DAY, -20, @Now) ELSE DATEADD(DAY, -2, @Now) END FROM @Parishes AS p WHERE p.No < 60;
INSERT INTO dbo.CircularAcknowledgment (CircularId, ParishId, AcknowledgedBy, AcknowledgedAt)
SELECT x.Id, @PA, @UAAdmin, @Past FROM dbo.Circular AS x WHERE x.DioceseId = @D AND x.ParishId IS NULL AND x.AllParishes = 1 AND x.IsAcknowledgmentRequired = 1 AND x.Id % 2 = 0 AND x.Id <> @Report;

UPDATE STATISTICS dbo.Circular;
UPDATE STATISTICS dbo.CircularParish;
UPDATE STATISTICS dbo.CircularRole;
UPDATE STATISTICS dbo.CircularAcknowledgment;

-- The data the report reads (its result sets have different shapes, so the report itself is checked by e2e-circulars.ps1 and timed below).
DECLARE @ReportCheck nvarchar(100) = (SELECT CONCAT(COUNT(*), N' targets, ', SUM(CASE WHEN a.CircularId IS NOT NULL THEN 1 ELSE 0 END), N' acknowledged, ',
                                                     SUM(CASE WHEN a.CircularId IS NOT NULL AND CAST(a.AcknowledgedAt AS date) > c.AcknowledgmentDueDate THEN 1 ELSE 0 END), N' late')
                                      FROM dbo.Parish AS p CROSS JOIN dbo.Circular AS c LEFT JOIN dbo.CircularAcknowledgment AS a ON a.CircularId = c.Id AND a.ParishId = p.Id
                                      WHERE c.Id = @Report AND p.DioceseId = @D AND p.MainParishId IS NULL AND p.IsDeleted = 0);
INSERT INTO @Case VALUES (N'Report data: the all-parish circular for the 101 live main parishes, 60 acknowledged, 20 of them after the due date (41 overdue)', N'101 targets, 60 acknowledged, 20 late', @ReportCheck);

DECLARE @Timing TABLE (No int IDENTITY (1, 1), CallName nvarchar(200), Ms int, Reads bigint);
DECLARE @T0 datetime2(7), @R0 bigint, @Warm int = 0;
DECLARE @P50 int = (SELECT Id FROM @Parishes WHERE No = 50);
DECLARE @P70 int = (SELECT Id FROM @Parishes WHERE No = 70);
DECLARE @ThisYear int = YEAR(SYSUTCDATETIME());
DECLARE @Sample int = (SELECT MIN(Id) FROM dbo.Circular WHERE DioceseId = @D AND ParishId IS NULL AND AllParishes = 1 AND Status = 2 AND Title LIKE N'Circular %');

-- Each call runs twice; the second (steady state, compiled) is measured.
WHILE @Warm < 2
BEGIN
    DELETE FROM @Timing;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Diocese Read/Write, page 1 (40,000 diocese circulars)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @PageNumber = 1, @PageSize = 10, @Year = @ThisYear;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Diocese Read/Write, this year, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @PageNumber = 2000, @PageSize = 10, @SortBy = N'number';
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Diocese Read/Write, page 2000 by number', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 0, @PageNumber = 1, @PageSize = 10, @Search = N'Circular 1', @IsFeatured = 1, @CategoryId = @Decree;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Diocese Read Only, search, featured and category filters', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Parish A Read/Write, all sources, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @PageNumber = 1, @PageSize = 10, @Year = @ThisYear;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Parish A Read Only role 7, this year, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @PageNumber = 1, @PageSize = 10, @PendingAcknowledgment = 1;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Parish A Read/Write, pending acknowledgment', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @P50, @CallerId = @UBStaff, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List another parish (303 own circulars) Read/Write, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 4, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @Id = @Sample;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'Get by id (parish A reader, an all-parish diocese circular)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 4, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Id = @Report;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'Get by id (Diocese manager, with the summary over 100 parishes)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 12, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CircularId = @Report, @PageNumber = 1, @PageSize = 20;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'Report, 100 parishes, page 1 by parish name', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 12, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CircularId = @Report, @PageNumber = 2, @PageSize = 10, @Status = 3, @SortBy = N'acknowledgedAt', @SortDescending = 1;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'Report, overdue only, page 2 by acknowledgedAt', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_Circular_Manage @ActionId = 13, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Search = N'Circular 12', @ExcludeId = @Sample;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'Supersede options, search, excluding one', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    DELETE FROM @R;
    INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @P70, @CallerId = @UBStaff, @CanManage = 1, @CircularId = @Report;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'Acknowledge (parish 70; the measured second run answers -11)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    DELETE FROM @R;
    INSERT INTO @R (Result) EXEC dbo.usp_Circular_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @Title = N'Numbered', @IssueDate = '2026-07-01',
        @IssuedById = @Bishop, @CategoryId = @Decree, @ShortDescription = N'S', @Status = 1, @PublishAt = @Past, @AllParishes = 1;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'Insert with an assigned number (40,000 diocese circulars)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC Diocese.usp_SupportData_Manage @ActionId = 5, @DioceseId = @D, @SupportDataId = 10, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'SupportData node 10 list, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SET @Warm += 1;
END

INSERT INTO @Case VALUES (N'Two numbered inserts after 2026/001 to 2026/004 and a deleted 2026/005 (a number is never reused) among the typed B/n numbers', N'2026/006, 2026/007',
    (SELECT STRING_AGG(CircularNumber, N', ') WITHIN GROUP (ORDER BY CircularNumber) FROM dbo.Circular WHERE DioceseId = @D AND Title = N'Numbered'));

SELECT No, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'PASS' ELSE N'FAIL' END AS Outcome FROM @Case ORDER BY No;
SELECT No, CallName, Ms, Reads FROM @Timing ORDER BY No;
SELECT (SELECT COUNT(*) FROM dbo.Circular WHERE DioceseId = @D) AS CircularRows,
       (SELECT COUNT(*) FROM dbo.CircularParish AS cp INNER JOIN dbo.Circular AS x ON x.Id = cp.CircularId WHERE x.DioceseId = @D) AS TargetRows,
       (SELECT COUNT(*) FROM dbo.CircularRole AS cr INNER JOIN dbo.Circular AS x ON x.Id = cr.CircularId WHERE x.DioceseId = @D) AS RoleRows,
       (SELECT COUNT(*) FROM dbo.CircularAcknowledgment AS a INNER JOIN dbo.Circular AS x ON x.Id = a.CircularId WHERE x.DioceseId = @D) AS AcknowledgmentRows;
DECLARE @Failed int = (SELECT COUNT(*) FROM @Case WHERE Expected <> Actual OR Actual IS NULL);

ROLLBACK TRANSACTION;

-- Unknown action (outside the transaction: a THROW under XACT_ABORT dooms a caller's transaction).
DECLARE @UnknownAction nvarchar(20) = N'no error';
BEGIN TRY
    EXEC dbo.usp_Circular_Manage @ActionId = 14, @DioceseId = 0, @CallerId = 0;
END TRY
BEGIN CATCH
    SET @UnknownAction = CONCAT(N'THROW ', ERROR_NUMBER());
END CATCH
SELECT N'Unknown ActionId 14' AS CaseName, N'THROW 50001' AS Expected, @UnknownAction AS Actual, CASE WHEN @UnknownAction = N'THROW 50001' THEN N'PASS' ELSE N'FAIL' END AS Outcome;
IF @UnknownAction <> N'THROW 50001'
    SET @Failed += 1;

DECLARE @UnknownNode nvarchar(20) = N'no error';
BEGIN TRY
    EXEC Diocese.usp_SupportData_Manage @ActionId = 5, @DioceseId = 0, @SupportDataId = 11;
END TRY
BEGIN CATCH
    SET @UnknownNode = CONCAT(N'THROW ', ERROR_NUMBER());
END CATCH
SELECT N'Unknown SupportDataId 11' AS CaseName, N'THROW 50002' AS Expected, @UnknownNode AS Actual, CASE WHEN @UnknownNode = N'THROW 50002' THEN N'PASS' ELSE N'FAIL' END AS Outcome;
IF @UnknownNode <> N'THROW 50002'
    SET @Failed += 1;

SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'CHK165%') AS RowsLeftAfterRollback;
IF @Failed > 0
    THROW 50099, 'check_165: at least one case failed.', 1;
