-- Documents Center, phase DC1 (updated 2026-12-14 for script 915: actions 1 and 8 answer Result and NotifiedCount; a / link must be a Member portal page): checks of scripts 909 to 913 (Parish.DocumentCategory, Parish.Document, Parish.DocumentFile, Parish.DocumentActivity,
-- Parish.usp_DocumentCategory_Manage, Parish.usp_Document_Manage, Parish.usp_DocumentCenter_Manage, menu items 320 and 321). Everything runs inside one
-- transaction that is rolled back: no row is left behind. Fictional data only; it uses an existing live parish, another live parish and an existing user.
-- Run after applying 909 to 913:  sqlcmd -C -I -b -S <server> -d optionccom_parish -U <user> -i db-test-909-documents.sql   (password in SQLCMDPASSWORD)
-- Each check prints PASS or FAIL; the last line gives the totals.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @T nvarchar(150), @R int, @Cat int, @Cat2 int, @DocView int, @DocDown int, @DocLink int, @DocFeat int, @FileId int, @Count int, @I int;
DECLARE @Out TABLE (Result int, NotifiedCount int NULL);
DECLARE @Check TABLE (Name nvarchar(200), Ok bit);
DECLARE @File TABLE (Result int, DocumentId int, FileId int, StoredFileName nvarchar(100), OriginalFileName nvarchar(260), ContentType varchar(100), IsPersonalised bit NULL, AccessMode tinyint NULL);  -- IsPersonalised: script 920 (DC3), AccessMode: script 923 (DC4) add them to center action 3
DECLARE @CatRow TABLE (Id int, Name nvarchar(100), Description nvarchar(250), SortOrder int, IsActive bit, DocumentCount int);
DECLARE @Total TABLE (TotalCount int);

DECLARE @Parish int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @OtherParish int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 AND Id <> @Parish ORDER BY Id);
DECLARE @User int = (SELECT TOP (1) Id FROM dbo.UserDetails WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @Stamp nvarchar(20) = LEFT(CONVERT(nvarchar(36), NEWID()), 20);

IF @Parish IS NULL OR @OtherParish IS NULL OR @User IS NULL
    THROW 50000, 'The test needs two live parishes and a user.', 1;

BEGIN TRANSACTION;

-- Script 909 and 913: the objects and the menu rows.
INSERT INTO @Check SELECT N'909 tables exist', CASE WHEN OBJECT_ID(N'Parish.DocumentCategory') IS NOT NULL AND OBJECT_ID(N'Parish.Document') IS NOT NULL
    AND OBJECT_ID(N'Parish.DocumentFile') IS NOT NULL AND OBJECT_ID(N'Parish.DocumentActivity') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'909 every live parish has categories', CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.IsDeleted = 0
    AND NOT EXISTS (SELECT 1 FROM Parish.DocumentCategory AS c WHERE c.ParishId = p.Id)) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'913 menu 320 Document Library', CASE WHEN EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 320 AND RoutePath = N'/document-library' AND ParentId IS NULL AND Kind = 1) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'913 menu 321 Documents Center under 300', CASE WHEN EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 321 AND RoutePath = N'/documents' AND ParentId = 300 AND Kind = 2) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'913 320 Read/Write for roles 1 and 6 only', CASE WHEN (SELECT COUNT(1) FROM Parish.ModuleRight WHERE ParishId IS NULL AND FeatureId = 320 AND AccessRight = 1 AND RoleId IN (1, 6)) = 2
    AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE ParishId IS NULL AND FeatureId = 320 AND RoleId NOT IN (1, 6)) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'913 321 Read Only for every role with a default right', CASE WHEN NOT EXISTS (SELECT DISTINCT mr.RoleId FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL
    AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS x WHERE x.ParishId IS NULL AND x.RoleId = mr.RoleId AND x.FeatureId = 321)) THEN 1 ELSE 0 END;

-- Script 910: categories.
INSERT INTO @Out (Result) EXEC Parish.usp_DocumentCategory_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @Name = N'Zz Test Category', @SortOrder = 900, @IsActive = 1;
SELECT @Cat = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'910 insert a category', CASE WHEN @Cat > 0 THEN 1 ELSE 0 END;

INSERT INTO @Out (Result) EXEC Parish.usp_DocumentCategory_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @Name = N'Zz Test Category', @SortOrder = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'910 duplicate name -99', CASE WHEN @R = -99 THEN 1 ELSE 0 END;

INSERT INTO @Out (Result) EXEC Parish.usp_DocumentCategory_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @Name = N'Zz Test Category Two', @SortOrder = 901;
SELECT @Cat2 = Result FROM @Out; DELETE @Out;

INSERT INTO @Out (Result) EXEC Parish.usp_DocumentCategory_Manage @ActionId = 2, @ParishId = @OtherParish, @UserId = @User, @Id = @Cat, @Name = N'Zz Other', @SortOrder = 1, @IsActive = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'910 update from another parish 0', CASE WHEN @R = 0 THEN 1 ELSE 0 END;

INSERT INTO @CatRow EXEC Parish.usp_DocumentCategory_Manage @ActionId = 4, @ParishId = @Parish, @Id = @Cat;
INSERT INTO @Check SELECT N'910 get by id', CASE WHEN EXISTS (SELECT 1 FROM @CatRow WHERE Id = @Cat AND DocumentCount = 0) THEN 1 ELSE 0 END;
DELETE @CatRow;

-- Script 911: documents.
INSERT INTO @Out (Result, NotifiedCount) EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat, @Title = N'Zz View Only', @AccessMode = 1,
     @Status = 2, @LanguageId = 1, @OriginalFileName = N'form.pdf', @StoredFileName = @Stamp, @FileExtension = '.pdf', @ContentType = 'application/pdf', @SizeBytes = 100;
SELECT @DocView = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 insert a View Only document with a PDF', CASE WHEN @DocView > 0 AND EXISTS (SELECT 1 FROM Parish.DocumentFile WHERE DocumentId = @DocView AND IsCurrent = 1) THEN 1 ELSE 0 END;

INSERT INTO @Out (Result, NotifiedCount) EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat, @Title = N'Zz View Only Docx', @AccessMode = 1,
     @Status = 1, @LanguageId = 1, @OriginalFileName = N'form.docx', @StoredFileName = N'zz-docx', @FileExtension = '.docx', @ContentType = 'application/msword', @SizeBytes = 100;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 View Only refuses a DOCX -6', CASE WHEN @R = -6 THEN 1 ELSE 0 END;

INSERT INTO @Out (Result, NotifiedCount) EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat, @Title = N'Zz View Only', @AccessMode = 3,
     @LinkUrl = N'/announcements', @Status = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 duplicate title -99', CASE WHEN @R = -99 THEN 1 ELSE 0 END;

INSERT INTO @Out (Result, NotifiedCount) EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat, @Title = N'Zz Link', @AccessMode = 3,
     @LinkUrl = N'/announcements', @Status = 2;
SELECT @DocLink = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 insert a Link document', CASE WHEN @DocLink > 0 THEN 1 ELSE 0 END;

INSERT INTO @Out (Result, NotifiedCount) EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat, @Title = N'Zz Download', @AccessMode = 2,
     @Status = 2, @ShowFileSize = 0, @LanguageId = 1, @OriginalFileName = N'report.xlsx', @StoredFileName = N'zz-xlsx-1', @FileExtension = '.xlsx',
     @ContentType = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet', @SizeBytes = 200;
SELECT @DocDown = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 insert a View And Download document', CASE WHEN @DocDown > 0 THEN 1 ELSE 0 END;

INSERT INTO @Out (Result, NotifiedCount) EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = 0, @Title = N'Zz No Category', @AccessMode = 3,
     @LinkUrl = N'/x', @Status = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 invalid category -2', CASE WHEN @R = -2 THEN 1 ELSE 0 END;

-- Update: a second language, then a replacement of the first.
INSERT INTO @Out (Result) EXEC Parish.usp_Document_Manage @ActionId = 2, @ParishId = @Parish, @UserId = @User, @Id = @DocDown, @CategoryId = @Cat, @Title = N'Zz Download', @AccessMode = 2,
     @ShowFileSize = 0, @LanguageId = 3, @OriginalFileName = N'informe.xlsx', @StoredFileName = N'zz-xlsx-2', @FileExtension = '.xlsx', @ContentType = 'application/vnd.ms-excel', @SizeBytes = 300;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 update adds a second language', CASE WHEN @R = 1 AND (SELECT COUNT(1) FROM Parish.DocumentFile WHERE DocumentId = @DocDown AND IsCurrent = 1) = 2 THEN 1 ELSE 0 END;

INSERT INTO @Out (Result) EXEC Parish.usp_Document_Manage @ActionId = 2, @ParishId = @Parish, @UserId = @User, @Id = @DocDown, @CategoryId = @Cat, @Title = N'Zz Download', @AccessMode = 2,
     @ShowFileSize = 0, @LanguageId = 1, @OriginalFileName = N'report-v2.xlsx', @StoredFileName = N'zz-xlsx-3', @FileExtension = '.xlsx', @ContentType = 'application/vnd.ms-excel', @SizeBytes = 400;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 update replaces the file of its language', CASE WHEN @R = 1 AND (SELECT COUNT(1) FROM Parish.DocumentFile WHERE DocumentId = @DocDown AND IsCurrent = 1) = 2
    AND EXISTS (SELECT 1 FROM Parish.DocumentFile WHERE StoredFileName = N'zz-xlsx-1' AND IsCurrent = 0) THEN 1 ELSE 0 END;

INSERT INTO @Out (Result) EXEC Parish.usp_Document_Manage @ActionId = 2, @ParishId = @Parish, @UserId = @User, @Id = @DocDown, @CategoryId = @Cat, @Title = N'Zz Download', @AccessMode = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 switching to View Only with XLSX files -6', CASE WHEN @R = -6 THEN 1 ELSE 0 END;

-- Remove file: the second language can go, the last cannot.
SELECT @FileId = Id FROM Parish.DocumentFile WHERE StoredFileName = N'zz-xlsx-2';
INSERT INTO @Out (Result) EXEC Parish.usp_Document_Manage @ActionId = 7, @ParishId = @Parish, @UserId = @User, @Id = @DocDown, @FileId = @FileId;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 remove a file', CASE WHEN @R = 1 THEN 1 ELSE 0 END;

SELECT @FileId = Id FROM Parish.DocumentFile WHERE StoredFileName = N'zz-xlsx-3';
INSERT INTO @Out (Result) EXEC Parish.usp_Document_Manage @ActionId = 7, @ParishId = @Parish, @UserId = @User, @Id = @DocDown, @FileId = @FileId;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 the last file stays -7', CASE WHEN @R = -7 THEN 1 ELSE 0 END;

-- Featured limit: four published featured documents, the fifth is refused.
SET @Count = (SELECT COUNT(1) FROM Parish.Document WHERE ParishId = @Parish AND Status = 2 AND IsFeatured = 1 AND IsDeleted = 0);
SET @I = @Count;
WHILE @I < 4
BEGIN
    SET @T = N'Zz Featured ' + CAST(@I AS nvarchar(10));
    INSERT INTO @Out (Result, NotifiedCount) EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat2, @Title = @T, @AccessMode = 3,
         @LinkUrl = N'https://example.org', @Status = 2, @IsFeatured = 1;
    DELETE @Out;
    SET @I += 1;
END
INSERT INTO @Out (Result, NotifiedCount) EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat2, @Title = N'Zz Featured Five', @AccessMode = 3,
     @LinkUrl = N'https://example.org', @Status = 2, @IsFeatured = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 the fifth featured published -5', CASE WHEN @R = -5 THEN 1 ELSE 0 END;

INSERT INTO @Out (Result, NotifiedCount) EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat2, @Title = N'Zz Featured Draft', @AccessMode = 3,
     @LinkUrl = N'https://example.org', @Status = 1, @IsFeatured = 1;
SELECT @DocFeat = Result FROM @Out; DELETE @Out;
INSERT INTO @Out (Result, NotifiedCount) EXEC Parish.usp_Document_Manage @ActionId = 8, @ParishId = @Parish, @UserId = @User, @Id = @DocFeat, @Status = 2;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 publishing a fifth featured -5', CASE WHEN @DocFeat > 0 AND @R = -5 THEN 1 ELSE 0 END;

-- Category in use.
INSERT INTO @Out (Result) EXEC Parish.usp_DocumentCategory_Manage @ActionId = 3, @ParishId = @Parish, @UserId = @User, @Id = @Cat;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'910 delete a category in use -4', CASE WHEN @R = -4 THEN 1 ELSE 0 END;

-- Script 912: the Documents Center.
INSERT INTO @File EXEC Parish.usp_DocumentCenter_Manage @ActionId = 3, @ParishId = @Parish, @UserId = @User, @Id = @DocView, @ActivityType = 1;
INSERT INTO @Check SELECT N'912 preview a View Only document', CASE WHEN EXISTS (SELECT 1 FROM @File WHERE Result = 1 AND StoredFileName = @Stamp) THEN 1 ELSE 0 END;
DELETE @File;

INSERT INTO @File EXEC Parish.usp_DocumentCenter_Manage @ActionId = 3, @ParishId = @Parish, @UserId = @User, @Id = @DocView, @ActivityType = 2;
INSERT INTO @Check SELECT N'912 download a View Only document -7', CASE WHEN EXISTS (SELECT 1 FROM @File WHERE Result = -7) THEN 1 ELSE 0 END;
DELETE @File;

INSERT INTO @File EXEC Parish.usp_DocumentCenter_Manage @ActionId = 3, @ParishId = @Parish, @UserId = @User, @Id = @DocLink, @ActivityType = 1;
INSERT INTO @Check SELECT N'912 a Link document has no file -6', CASE WHEN EXISTS (SELECT 1 FROM @File WHERE Result = -6) THEN 1 ELSE 0 END;
DELETE @File;

INSERT INTO @File EXEC Parish.usp_DocumentCenter_Manage @ActionId = 3, @ParishId = @OtherParish, @UserId = @User, @Id = @DocView, @ActivityType = 1;
INSERT INTO @Check SELECT N'912 another parish sees no file', CASE WHEN NOT EXISTS (SELECT 1 FROM @File) THEN 1 ELSE 0 END;
DELETE @File;

SELECT @FileId = Id FROM Parish.DocumentFile WHERE StoredFileName = @Stamp;
INSERT INTO @Out (Result) EXEC Parish.usp_DocumentCenter_Manage @ActionId = 4, @ParishId = @Parish, @UserId = @User, @Id = @DocView, @FileId = @FileId, @ActivityType = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'912 record a preview', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Parish.DocumentActivity WHERE DocumentId = @DocView AND ActivityType = 1) THEN 1 ELSE 0 END;

-- A draft is not live; an expired document is not live.
INSERT INTO @Out (Result, NotifiedCount) EXEC Parish.usp_Document_Manage @ActionId = 8, @ParishId = @Parish, @UserId = @User, @Id = @DocView, @Status = 1;
DELETE @Out;
INSERT INTO @File EXEC Parish.usp_DocumentCenter_Manage @ActionId = 3, @ParishId = @Parish, @UserId = @User, @Id = @DocView, @ActivityType = 1;
INSERT INTO @Check SELECT N'912 a draft is not shown', CASE WHEN NOT EXISTS (SELECT 1 FROM @File) THEN 1 ELSE 0 END;
DELETE @File;

UPDATE Parish.Document SET ExpireOn = DATEADD(day, -1, CAST(SYSDATETIME() AS date)), PublishFrom = DATEADD(day, -10, CAST(SYSDATETIME() AS date)) WHERE Id = @DocDown;
INSERT INTO @File EXEC Parish.usp_DocumentCenter_Manage @ActionId = 3, @ParishId = @Parish, @UserId = @User, @Id = @DocDown, @ActivityType = 2;
INSERT INTO @Check SELECT N'912 an expired document is not shown', CASE WHEN NOT EXISTS (SELECT 1 FROM @File) THEN 1 ELSE 0 END;
DELETE @File;

-- Soft delete.
INSERT INTO @Out (Result) EXEC Parish.usp_Document_Manage @ActionId = 3, @ParishId = @Parish, @UserId = @User, @Id = @DocLink;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'911 delete a document', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Parish.Document WHERE Id = @DocLink AND IsDeleted = 1) THEN 1 ELSE 0 END;

ROLLBACK TRANSACTION;

SELECT CASE WHEN Ok = 1 THEN N'PASS  ' ELSE N'FAIL  ' END + Name AS Result FROM @Check;
SELECT SUM(CASE WHEN Ok = 1 THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Ok = 0 THEN 1 ELSE 0 END) AS Failed, COUNT(1) AS Total FROM @Check;
