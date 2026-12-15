-- Documents Center, phase DC3: checks of scripts 918 to 922 (the audience, personalisation and online form tables, types and functions;
-- Parish.usp_Document_Manage actions 1, 2, 8 and 15; Parish.usp_DocumentCenter_Manage actions 3, 5 and 9; Parish.usp_DocumentForm_Manage actions 1 and 2;
-- Parish.usp_DocumentReminder_Send). Everything runs inside one transaction that is rolled back: no row is left behind. Fictional document data only; it
-- uses an existing live parish that has a user linked to a member of a live family and a second live family, and an existing staff user.
-- The actions that return several result sets (library 4, 5, 6, 14; center 1, 2, 8, 10, 11; form 3 to 6) cannot be captured by INSERT ... EXEC: run them
-- by hand after the test (examples at the end) and check their columns against the API contract.
-- Run after applying 909 to 922:  sqlcmd -C -I -b -S <server> -d optionccom_parish -U <user> -i db-test-918-documents-dc3.sql   (password in SQLCMDPASSWORD)
-- WRITTEN, NOT RUN: DC3 waits for the owner's approval. Each check prints PASS or FAIL; the last line gives the totals.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @R int, @N int, @Cat int, @DocPrivate int, @DocPdf int, @DocForm int, @DocPlain int, @FileId int, @FieldName int, @FieldChoice int, @Sub int, @I int;
DECLARE @Out2 TABLE (Result int, NotifiedCount int);
DECLARE @Out TABLE (Result int);
DECLARE @File TABLE (Result int, DocumentId int, FileId int, StoredFileName nvarchar(100), OriginalFileName nvarchar(260), ContentType varchar(100), IsPersonalised bit, AccessMode tinyint NULL);  -- AccessMode: script 923 (DC4)
DECLARE @Submit TABLE (Result int, SubmissionId int, NotifiedCount int);
DECLARE @Reminder TABLE (Documents int, Notifications int);
DECLARE @Check TABLE (Name nvarchar(200), Ok bit);
DECLARE @Families Parish.IdType, @Map Parish.DocumentFieldMapType, @Fields Parish.DocumentFormFieldType, @Answers Parish.DocumentFormAnswerType;

DECLARE @Parish int, @Member int, @UserFamily int;
SELECT TOP (1) @Parish = m.ParishId, @Member = m.UserId, @UserFamily = m.FamilyId
FROM Parish.Member AS m
     INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.IsDeleted = 0 AND f.IsActive = 1
     INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
WHERE m.UserId IS NOT NULL AND m.IsDeleted = 0 AND m.IsArchived = 0
  AND EXISTS (SELECT 1 FROM Parish.Family AS o WHERE o.ParishId = m.ParishId AND o.IsDeleted = 0 AND o.IsActive = 1 AND o.Id <> m.FamilyId)
ORDER BY m.Id;

DECLARE @OtherFamily int = (SELECT TOP (1) Id FROM Parish.Family WHERE ParishId = @Parish AND IsDeleted = 0 AND IsActive = 1 AND Id <> @UserFamily ORDER BY Id);
DECLARE @ForeignFamily int = (SELECT TOP (1) Id FROM Parish.Family WHERE ParishId <> @Parish AND IsDeleted = 0 ORDER BY Id);
DECLARE @Staff int = (SELECT TOP (1) Id FROM dbo.UserDetails WHERE IsDeleted = 0 AND Id <> @Member ORDER BY Id);
DECLARE @Today date = CAST(SYSDATETIME() AS date);

IF @Parish IS NULL OR @OtherFamily IS NULL OR @Staff IS NULL
    THROW 50000, 'The test needs a parish with a user linked to a member, a second live family and a staff user.', 1;

-- The member's family as the procedures see it (the user may have several member rows: the lowest Id wins).
SET @UserFamily = (SELECT FamilyId FROM Parish.fn_DocumentUserFamily(@Parish, @Member));
SET @OtherFamily = (SELECT TOP (1) Id FROM Parish.Family WHERE ParishId = @Parish AND IsDeleted = 0 AND IsActive = 1 AND Id <> @UserFamily ORDER BY Id);

BEGIN TRANSACTION;

-- Script 918: the objects.
INSERT INTO @Check SELECT N'918 tables', CASE WHEN OBJECT_ID(N'Parish.DocumentAudience', N'U') IS NOT NULL AND OBJECT_ID(N'Parish.DocumentFieldMap', N'U') IS NOT NULL
    AND OBJECT_ID(N'Parish.DocumentFormField', N'U') IS NOT NULL AND OBJECT_ID(N'Parish.DocumentFormSubmission', N'U') IS NOT NULL
    AND OBJECT_ID(N'Parish.DocumentFormAnswer', N'U') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'918 columns Audience and IsPersonalised', CASE WHEN COL_LENGTH(N'Parish.Document', N'Audience') IS NOT NULL
    AND COL_LENGTH(N'Parish.Document', N'IsPersonalised') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'918 types', CASE WHEN TYPE_ID(N'Parish.DocumentFieldMapType') IS NOT NULL AND TYPE_ID(N'Parish.DocumentFormFieldType') IS NOT NULL
    AND TYPE_ID(N'Parish.DocumentFormAnswerType') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'918 functions', CASE WHEN OBJECT_ID(N'Parish.fn_DocumentUserFamily') IS NOT NULL AND OBJECT_ID(N'Parish.fn_DocumentAudienceRecipient') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'918 indexes', CASE WHEN EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DocumentAudience_FamilyId')
    AND EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DocumentFormSubmission_Document') AND EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DocumentFormSubmission_User')
    AND EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DocumentFormAnswer_FieldId') THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'918 the access mode allows 4', CASE WHEN EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Document_AccessMode' AND definition LIKE N'%4%') THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'918 the member''s family is found', CASE WHEN @UserFamily IS NOT NULL THEN 1 ELSE 0 END;

-- A category of the test.
INSERT INTO @Out EXEC Parish.usp_DocumentCategory_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @Name = N'Zz Dc3 Category', @SortOrder = 903, @IsActive = 1;
SELECT @Cat = Result FROM @Out; DELETE @Out;

-- Script 919: the audience.
INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @CategoryId = @Cat, @Title = N'Zz Dc3 No Family', @AccessMode = 3,
     @LinkUrl = N'https://example.org/a', @Status = 1, @Audience = 2;
SELECT @R = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'919 Selected Families without a family -9', CASE WHEN @R = -9 THEN 1 ELSE 0 END;

INSERT INTO @Families (Id) VALUES (ISNULL(@ForeignFamily, 0));
INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @CategoryId = @Cat, @Title = N'Zz Dc3 Foreign', @AccessMode = 3,
     @LinkUrl = N'https://example.org/a', @Status = 1, @Audience = 2, @AudienceFamilyIds = @Families;
SELECT @R = Result FROM @Out2; DELETE @Out2; DELETE @Families;
INSERT INTO @Check SELECT N'919 a family of another parish -9', CASE WHEN @R = -9 THEN 1 ELSE 0 END;

INSERT INTO @Families (Id) VALUES (@OtherFamily);
INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @CategoryId = @Cat, @Title = N'Zz Dc3 Private', @AccessMode = 2,
     @Status = 2, @Audience = 2, @AudienceFamilyIds = @Families, @NotifyParishioners = 1, @NotifyTitle = N'New Document', @LanguageId = 1,
     @OriginalFileName = N'private.pdf', @StoredFileName = N'zz-dc3-private', @FileExtension = '.pdf', @ContentType = 'application/pdf', @SizeBytes = 100;
SELECT @DocPrivate = Result, @N = NotifiedCount FROM @Out2; DELETE @Out2; DELETE @Families;
INSERT INTO @Check SELECT N'919 insert a Selected Families document', CASE WHEN @DocPrivate > 0
    AND EXISTS (SELECT 1 FROM Parish.DocumentAudience WHERE DocumentId = @DocPrivate AND FamilyId = @OtherFamily) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'919 only the chosen families are notified', CASE WHEN @N = (SELECT COUNT(1) FROM Parish.fn_DocumentAudienceRecipient(@Parish, @DocPrivate) WHERE UserId <> @Staff)
    AND NOT EXISTS (SELECT 1 FROM Parish.Notification WHERE ParishId = @Parish AND Content = N'Zz Dc3 Private' AND ToUserId = @Member) THEN 1 ELSE 0 END;

-- Script 920: the member does not see the document of another family.
INSERT INTO @File EXEC Parish.usp_DocumentCenter_Manage @ActionId = 3, @ParishId = @Parish, @UserId = @Member, @Id = @DocPrivate, @ActivityType = 1;
INSERT INTO @Check SELECT N'920 a document of another family is not visible', CASE WHEN NOT EXISTS (SELECT 1 FROM @File) THEN 1 ELSE 0 END;
DELETE @File;

INSERT INTO @Out EXEC Parish.usp_DocumentCenter_Manage @ActionId = 5, @ParishId = @Parish, @UserId = @Member, @Id = @DocPrivate;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'920 a document of another family cannot be saved', CASE WHEN @R = 0 THEN 1 ELSE 0 END;

INSERT INTO @Families (Id) VALUES (@UserFamily);
INSERT INTO @Out EXEC Parish.usp_Document_Manage @ActionId = 2, @ParishId = @Parish, @UserId = @Staff, @Id = @DocPrivate, @CategoryId = @Cat, @Title = N'Zz Dc3 Private',
     @AccessMode = 2, @Audience = 2, @AudienceFamilyIds = @Families;
SELECT @R = Result FROM @Out; DELETE @Out; DELETE @Families;
INSERT INTO @Check SELECT N'919 update replaces the families', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Parish.DocumentAudience WHERE DocumentId = @DocPrivate AND FamilyId = @UserFamily)
    AND NOT EXISTS (SELECT 1 FROM Parish.DocumentAudience WHERE DocumentId = @DocPrivate AND FamilyId = @OtherFamily) THEN 1 ELSE 0 END;

INSERT INTO @File EXEC Parish.usp_DocumentCenter_Manage @ActionId = 3, @ParishId = @Parish, @UserId = @Member, @Id = @DocPrivate, @ActivityType = 1;
INSERT INTO @Check SELECT N'920 a document of the member''s family is visible', CASE WHEN EXISTS (SELECT 1 FROM @File WHERE Result = 1 AND IsPersonalised = 0) THEN 1 ELSE 0 END;
DELETE @File;

INSERT INTO @Out EXEC Parish.usp_Document_Manage @ActionId = 2, @ParishId = @Parish, @UserId = @Staff, @Id = @DocPrivate, @CategoryId = @Cat, @Title = N'Zz Dc3 Private',
     @AccessMode = 2, @Audience = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'919 All Parishioners removes the families', CASE WHEN @R = 1 AND NOT EXISTS (SELECT 1 FROM Parish.DocumentAudience WHERE DocumentId = @DocPrivate) THEN 1 ELSE 0 END;

-- Script 919: personalisation.
INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @CategoryId = @Cat, @Title = N'Zz Dc3 Docx', @AccessMode = 2,
     @Status = 1, @IsPersonalised = 1, @LanguageId = 1, @OriginalFileName = N'form.docx', @StoredFileName = N'zz-dc3-docx', @FileExtension = '.docx',
     @ContentType = 'application/msword', @SizeBytes = 100;
SELECT @R = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'919 a personalised DOCX -10', CASE WHEN @R = -10 THEN 1 ELSE 0 END;

INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @CategoryId = @Cat, @Title = N'Zz Dc3 Pdf', @AccessMode = 1,
     @Status = 2, @IsPersonalised = 1, @LanguageId = 1, @OriginalFileName = N'form.pdf', @StoredFileName = N'zz-dc3-pdf', @FileExtension = '.pdf',
     @ContentType = 'application/pdf', @SizeBytes = 100;
SELECT @DocPdf = Result FROM @Out2; DELETE @Out2;
SET @FileId = (SELECT Id FROM Parish.DocumentFile WHERE DocumentId = @DocPdf AND IsCurrent = 1);
INSERT INTO @Check SELECT N'919 insert a personalised PDF', CASE WHEN @DocPdf > 0 AND EXISTS (SELECT 1 FROM Parish.Document WHERE Id = @DocPdf AND IsPersonalised = 1) THEN 1 ELSE 0 END;

INSERT INTO @Map (FieldName, DataKey) VALUES (N'first_name', 'MemberFirstName'), (N'parish', 'ParishName');
INSERT INTO @Out EXEC Parish.usp_Document_Manage @ActionId = 15, @ParishId = @Parish, @UserId = @Staff, @Id = @DocPdf, @FileId = @FileId, @FieldMap = @Map;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'919 action 15 saves the field map', CASE WHEN @R = 1 AND (SELECT COUNT(1) FROM Parish.DocumentFieldMap WHERE DocumentFileId = @FileId) = 2 THEN 1 ELSE 0 END;

DELETE @Map;
INSERT INTO @Map (FieldName, DataKey) VALUES (N'last_name', 'MemberLastName');
INSERT INTO @Out EXEC Parish.usp_Document_Manage @ActionId = 15, @ParishId = @Parish, @UserId = @Staff, @Id = @DocPdf, @FileId = @FileId, @FieldMap = @Map;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'919 action 15 replaces the field map', CASE WHEN @R = 1 AND (SELECT COUNT(1) FROM Parish.DocumentFieldMap WHERE DocumentFileId = @FileId) = 1 THEN 1 ELSE 0 END;

SET @I = (SELECT TOP (1) Id FROM Parish.DocumentFile WHERE DocumentId = @DocPrivate AND IsCurrent = 1);
INSERT INTO @Out EXEC Parish.usp_Document_Manage @ActionId = 15, @ParishId = @Parish, @UserId = @Staff, @Id = @DocPrivate, @FileId = @I, @FieldMap = @Map;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'919 action 15 on a document that is not personalised -10', CASE WHEN @R = -10 THEN 1 ELSE 0 END;
DELETE @Map;

INSERT INTO @File EXEC Parish.usp_DocumentCenter_Manage @ActionId = 3, @ParishId = @Parish, @UserId = @Member, @Id = @DocPdf, @ActivityType = 1;
INSERT INTO @Check SELECT N'920 action 3 flags a personalised file', CASE WHEN EXISTS (SELECT 1 FROM @File WHERE Result = 1 AND IsPersonalised = 1 AND FileId = @FileId) THEN 1 ELSE 0 END;
DELETE @File;

-- Script 919: the online form.
INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @CategoryId = @Cat, @Title = N'Zz Dc3 Form File', @AccessMode = 4,
     @Status = 1, @LanguageId = 1, @OriginalFileName = N'form.pdf', @StoredFileName = N'zz-dc3-form-file', @FileExtension = '.pdf', @ContentType = 'application/pdf', @SizeBytes = 100;
SELECT @R = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'919 an online form takes no file -6', CASE WHEN @R = -6 THEN 1 ELSE 0 END;

INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @CategoryId = @Cat, @Title = N'Zz Dc3 Form', @AccessMode = 4, @Status = 2;
SELECT @R = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'919 a new online form cannot be published -11', CASE WHEN @R = -11 THEN 1 ELSE 0 END;

INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @CategoryId = @Cat, @Title = N'Zz Dc3 Form', @AccessMode = 4, @Status = 1;
SELECT @DocForm = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'919 insert an online form draft', CASE WHEN @DocForm > 0 THEN 1 ELSE 0 END;

INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 8, @ParishId = @Parish, @UserId = @Staff, @Id = @DocForm, @Status = 2;
SELECT @R = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'919 publishing a form without a field -11', CASE WHEN @R = -11 THEN 1 ELSE 0 END;

-- Script 921: the fields.
SET @I = 1;
WHILE @I <= 41
BEGIN
    INSERT INTO @Fields (RowNo, Id, Label, FieldType, IsRequired, Options, HelpText, SortOrder, IsActive) VALUES (@I, NULL, CONCAT(N'Zz Field ', @I), 1, 0, NULL, NULL, @I, 1);
    SET @I += 1;
END
INSERT INTO @Out EXEC Parish.usp_DocumentForm_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @Id = @DocForm, @Fields = @Fields;
SELECT @R = Result FROM @Out; DELETE @Out; DELETE @Fields;
INSERT INTO @Check SELECT N'921 more than 40 active fields -4', CASE WHEN @R = -4 THEN 1 ELSE 0 END;

INSERT INTO @Fields (RowNo, Id, Label, FieldType, IsRequired, Options, HelpText, SortOrder, IsActive)
VALUES (1, NULL, N'Zz Name', 1, 1, NULL, N'Your full name', 1, 1), (2, NULL, N'Zz Choice', 7, 0, N'["Yes","No"]', NULL, 2, 1), (3, NULL, N'Zz Note', 2, 0, NULL, NULL, 3, 1);
INSERT INTO @Out EXEC Parish.usp_DocumentForm_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @Id = @DocForm, @Fields = @Fields;
SELECT @R = Result FROM @Out; DELETE @Out; DELETE @Fields;
SELECT @FieldName = Id FROM Parish.DocumentFormField WHERE DocumentId = @DocForm AND Label = N'Zz Name';
SELECT @FieldChoice = Id FROM Parish.DocumentFormField WHERE DocumentId = @DocForm AND Label = N'Zz Choice';
INSERT INTO @Check SELECT N'921 action 1 adds the fields', CASE WHEN @R = 1 AND (SELECT COUNT(1) FROM Parish.DocumentFormField WHERE DocumentId = @DocForm AND IsActive = 1) = 3 THEN 1 ELSE 0 END;

INSERT INTO @Fields (RowNo, Id, Label, FieldType, IsRequired, Options, HelpText, SortOrder, IsActive) VALUES (1, 2147483000, N'Zz Wrong', 1, 0, NULL, NULL, 1, 1);
INSERT INTO @Out EXEC Parish.usp_DocumentForm_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @Id = @DocForm, @Fields = @Fields;
SELECT @R = Result FROM @Out; DELETE @Out; DELETE @Fields;
INSERT INTO @Check SELECT N'921 a field of another form -2', CASE WHEN @R = -2 THEN 1 ELSE 0 END;

INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 8, @ParishId = @Parish, @UserId = @Staff, @Id = @DocForm, @Status = 2;
SELECT @R = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'919 publish the form with fields', CASE WHEN @R = 1 THEN 1 ELSE 0 END;

INSERT INTO @File EXEC Parish.usp_DocumentCenter_Manage @ActionId = 3, @ParishId = @Parish, @UserId = @Member, @Id = @DocForm, @ActivityType = 1;
INSERT INTO @Check SELECT N'920 an online form has no file -8', CASE WHEN EXISTS (SELECT 1 FROM @File WHERE Result = -8) THEN 1 ELSE 0 END;
DELETE @File;

-- Script 920: submit.
INSERT INTO @Answers (FieldId, Value) VALUES (@FieldChoice, N'Yes');
INSERT INTO @Submit EXEC Parish.usp_DocumentCenter_Manage @ActionId = 9, @ParishId = @Parish, @UserId = @Member, @Id = @DocForm, @Answers = @Answers, @NotifyTitle = N'New Form Submission';
SELECT @R = Result FROM @Submit; DELETE @Submit; DELETE @Answers;
INSERT INTO @Check SELECT N'920 a required field without an answer -5', CASE WHEN @R = -5 THEN 1 ELSE 0 END;

INSERT INTO @Answers (FieldId, Value) VALUES (@FieldName, N'Zz Person'), (2147483000, N'x');
INSERT INTO @Submit EXEC Parish.usp_DocumentCenter_Manage @ActionId = 9, @ParishId = @Parish, @UserId = @Member, @Id = @DocForm, @Answers = @Answers, @NotifyTitle = N'New Form Submission';
SELECT @R = Result FROM @Submit; DELETE @Submit; DELETE @Answers;
INSERT INTO @Check SELECT N'920 an answer of an unknown field -2', CASE WHEN @R = -2 THEN 1 ELSE 0 END;

INSERT INTO @Answers (FieldId, Value) VALUES (@FieldName, N'  Zz Person  '), (@FieldChoice, N'Yes');
INSERT INTO @Submit EXEC Parish.usp_DocumentCenter_Manage @ActionId = 9, @ParishId = @Parish, @UserId = @Member, @Id = @DocForm, @Answers = @Answers, @NotifyTitle = N'New Form Submission';
SELECT @R = Result, @Sub = SubmissionId, @N = NotifiedCount FROM @Submit; DELETE @Submit; DELETE @Answers;
INSERT INTO @Check SELECT N'920 submit stores the submission with the family', CASE WHEN @R = 1 AND @Sub > 0
    AND EXISTS (SELECT 1 FROM Parish.DocumentFormSubmission WHERE Id = @Sub AND UserId = @Member AND FamilyId = @UserFamily AND Status = 1)
    AND EXISTS (SELECT 1 FROM Parish.DocumentFormAnswer WHERE SubmissionId = @Sub AND FieldId = @FieldName AND Value = N'Zz Person') THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'920 submit notifies the staff', CASE WHEN @N = (SELECT COUNT(1) FROM Parish.Notification WHERE ParishId = @Parish AND Title = N'New Form Submission'
    AND Content = N'Zz Dc3 Form' AND LinkPath = N'/document-form-submissions') THEN 1 ELSE 0 END;

-- Script 921: type lock, deactivate, delete, review.
INSERT INTO @Fields (RowNo, Id, Label, FieldType, IsRequired, Options, HelpText, SortOrder, IsActive) VALUES (1, @FieldName, N'Zz Name', 3, 1, NULL, NULL, 1, 1);
INSERT INTO @Out EXEC Parish.usp_DocumentForm_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @Id = @DocForm, @Fields = @Fields;
SELECT @R = Result FROM @Out; DELETE @Out; DELETE @Fields;
INSERT INTO @Check SELECT N'921 the type of an answered field is locked -3', CASE WHEN @R = -3 THEN 1 ELSE 0 END;

INSERT INTO @Fields (RowNo, Id, Label, FieldType, IsRequired, Options, HelpText, SortOrder, IsActive) VALUES (1, @FieldName, N'Zz Full Name', 1, 1, NULL, NULL, 1, 1);
INSERT INTO @Out EXEC Parish.usp_DocumentForm_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @Id = @DocForm, @Fields = @Fields;
SELECT @R = Result FROM @Out; DELETE @Out; DELETE @Fields;
INSERT INTO @Check SELECT N'921 a left-out answered field is deactivated, an unanswered one deleted', CASE WHEN @R = 1
    AND EXISTS (SELECT 1 FROM Parish.DocumentFormField WHERE Id = @FieldChoice AND IsActive = 0)
    AND NOT EXISTS (SELECT 1 FROM Parish.DocumentFormField WHERE DocumentId = @DocForm AND Label = N'Zz Note')
    AND EXISTS (SELECT 1 FROM Parish.DocumentFormField WHERE Id = @FieldName AND Label = N'Zz Full Name') THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Parish.usp_DocumentForm_Manage @ActionId = 2, @ParishId = @Parish, @UserId = @Staff, @Id = @Sub;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'921 review a submission', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Parish.DocumentFormSubmission WHERE Id = @Sub AND Status = 2 AND ReviewedBy = @Staff) THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Parish.usp_DocumentForm_Manage @ActionId = 2, @ParishId = 0, @UserId = @Staff, @Id = @Sub;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'921 another parish cannot review it', CASE WHEN @R = 0 THEN 1 ELSE 0 END;

INSERT INTO @Fields (RowNo, Id, Label, FieldType, IsRequired, Options, HelpText, SortOrder, IsActive) VALUES (1, @FieldName, N'Zz Full Name', 1, 1, NULL, NULL, 1, 0);
INSERT INTO @Out EXEC Parish.usp_DocumentForm_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @Id = @DocForm, @Fields = @Fields;
SELECT @R = Result FROM @Out; DELETE @Out; DELETE @Fields;
INSERT INTO @Check SELECT N'921 a published form keeps an active field -11', CASE WHEN @R = -11 THEN 1 ELSE 0 END;

-- Script 922: the reminder of a Selected Families document goes to its families only.
INSERT INTO @Families (Id) VALUES (@OtherFamily);
INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @Staff, @CategoryId = @Cat, @Title = N'Zz Dc3 Due', @AccessMode = 3,
     @LinkUrl = N'https://example.org/due', @Status = 2, @TagText = N'Due', @TagDate = @Today, @RemindDue = 1, @Audience = 2, @AudienceFamilyIds = @Families;
SELECT @DocPlain = Result FROM @Out2; DELETE @Out2; DELETE @Families;
INSERT INTO @Reminder EXEC Parish.usp_DocumentReminder_Send @DaysBefore = 3, @BatchSize = 1000, @Title = N'Document Due Soon';
INSERT INTO @Check SELECT N'922 the reminder goes to the chosen families only', CASE WHEN (SELECT COUNT(1) FROM Parish.Notification WHERE ParishId = @Parish AND Content = N'Zz Dc3 Due - Due')
    = (SELECT COUNT(1) FROM Parish.fn_DocumentAudienceRecipient(@Parish, @DocPlain))
    AND NOT EXISTS (SELECT 1 FROM Parish.Notification WHERE ParishId = @Parish AND Content = N'Zz Dc3 Due - Due' AND ToUserId = @Member) THEN 1 ELSE 0 END;
DELETE @Reminder;

ROLLBACK TRANSACTION;

SELECT CASE WHEN Ok = 1 THEN N'PASS  ' ELSE N'FAIL  ' END + Name AS Result FROM @Check;
SELECT SUM(CASE WHEN Ok = 1 THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Ok = 0 THEN 1 ELSE 0 END) AS Failed, COUNT(1) AS Total FROM @Check;

-- By hand, after the test (read only; replace the identifiers):
--   EXEC Parish.usp_Document_Manage @ActionId = 4, @ParishId = <parish>, @Id = <document>;                          -- row (+ Audience, IsPersonalised, SubmissionCount), files, families, field maps
--   EXEC Parish.usp_Document_Manage @ActionId = 6, @ParishId = <parish>;                                            -- categories, languages, modes (4 Online Form), statuses, audiences, field types
--   EXEC Parish.usp_Document_Manage @ActionId = 14, @ParishId = <parish>, @Search = N'a';                           -- families page, total
--   EXEC Parish.usp_DocumentCenter_Manage @ActionId = 8, @ParishId = <parish>, @UserId = <user>, @Id = <form>;      -- form row, active fields
--   EXEC Parish.usp_DocumentCenter_Manage @ActionId = 10, @ParishId = <parish>, @UserId = <user>;                   -- my submissions page, total
--   EXEC Parish.usp_DocumentCenter_Manage @ActionId = 11, @ParishId = <parish>, @UserId = <user>, @Id = <doc>, @FileId = <file>; -- field map, the user's data row
--   EXEC Parish.usp_DocumentForm_Manage @ActionId = 3, @ParishId = <parish>, @Id = <form>;                          -- form row, fields with HasAnswers
--   EXEC Parish.usp_DocumentForm_Manage @ActionId = 4, @ParishId = <parish>, @Id = <submission>;                    -- submission row, answers
--   EXEC Parish.usp_DocumentForm_Manage @ActionId = 5, @ParishId = <parish>, @Id = <form>;                          -- page, total
--   EXEC Parish.usp_DocumentForm_Manage @ActionId = 6, @ParishId = <parish>, @Id = <form>, @PageSize = 20000;       -- form, columns, rows, total, answers
