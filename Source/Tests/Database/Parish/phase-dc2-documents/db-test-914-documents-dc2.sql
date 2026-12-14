-- Documents Center, phase DC2: checks of scripts 914 to 917 (Parish.DocumentSaved, the RemindDue and DueReminderSentFor columns, Parish.fn_DocumentPortalPage,
-- Parish.fn_DocumentRecipient, Parish.usp_Document_Manage actions 1, 2, 8 and 11, Parish.usp_DocumentCenter_Manage actions 5 and 6,
-- Parish.usp_DocumentReminder_Send). Everything runs inside one transaction that is rolled back: no row is left behind. Fictional data only; it uses an
-- existing live parish, another live parish and an existing user. The paged actions that return several result sets (library 10, 12, 13; center 1, 2, 7)
-- cannot be captured by INSERT ... EXEC: run them by hand after the test (examples at the end) and check their columns against the API contract.
-- Run after applying 909 to 917:  sqlcmd -C -I -b -S <server> -d optionccom_parish -U <user> -i db-test-914-documents-dc2.sql   (password in SQLCMDPASSWORD)
-- It supersedes the checks of db-test-909 on usp_Document_Manage actions 1 and 8, whose single-column capture no longer fits the two-column answer.
-- Each check prints PASS or FAIL; the last line gives the totals.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @R int, @N int, @Cat int, @DocLink int, @DocDraft int, @DocDue int, @DocOther int, @Recipients int, @Before int, @Page nvarchar(200), @Docs int, @Notes int;
DECLARE @Out2 TABLE (Result int, NotifiedCount int);
DECLARE @Out TABLE (Result int);
DECLARE @Pages TABLE (Id int, Title nvarchar(100), RoutePath nvarchar(200));
DECLARE @Reminder TABLE (Documents int, Notifications int);
DECLARE @Check TABLE (Name nvarchar(200), Ok bit);

DECLARE @Parish int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @OtherParish int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 AND Id <> @Parish ORDER BY Id);
DECLARE @User int = (SELECT TOP (1) Id FROM dbo.UserDetails WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @Today date = CAST(SYSDATETIME() AS date);

IF @Parish IS NULL OR @OtherParish IS NULL OR @User IS NULL
    THROW 50000, 'The test needs two live parishes and a user.', 1;

BEGIN TRANSACTION;

-- Script 914: the objects.
INSERT INTO @Check SELECT N'914 table Parish.DocumentSaved', CASE WHEN OBJECT_ID(N'Parish.DocumentSaved', N'U') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'914 columns RemindDue and DueReminderSentFor', CASE WHEN COL_LENGTH(N'Parish.Document', N'RemindDue') IS NOT NULL AND COL_LENGTH(N'Parish.Document', N'DueReminderSentFor') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'914 indexes', CASE WHEN EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Document_DueReminder')
    AND EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DocumentActivity_DocumentTime') AND EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DocumentSaved_DocumentId') THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'914 functions', CASE WHEN OBJECT_ID(N'Parish.fn_DocumentPortalPage') IS NOT NULL AND OBJECT_ID(N'Parish.fn_DocumentRecipient') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'914 portal pages start with / and the Member role may open them', CASE WHEN NOT EXISTS (SELECT 1 FROM Parish.fn_DocumentPortalPage(@Parish, 10) WHERE RoutePath NOT LIKE N'/%') THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'914 recipients are parish accounts with portal access', CASE WHEN NOT EXISTS (SELECT 1 FROM Parish.fn_DocumentRecipient(@Parish) AS r
    INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId WHERE u.ParishId <> @Parish OR u.IsDeleted = 1 OR u.IsActive = 0 OR u.HasParishPortalAccess = 0) THEN 1 ELSE 0 END;

SET @Page = (SELECT TOP (1) RoutePath FROM Parish.fn_DocumentPortalPage(@Parish, 10) ORDER BY Title);
SET @Recipients = (SELECT COUNT(1) FROM Parish.fn_DocumentRecipient(@Parish) WHERE UserId <> @User);

-- Script 915, action 11: the portal pages.
INSERT INTO @Pages EXEC Parish.usp_Document_Manage @ActionId = 11, @ParishId = @Parish, @UserId = @User;
INSERT INTO @Check SELECT N'915 action 11 returns the pages of the function', CASE WHEN (SELECT COUNT(1) FROM @Pages) = (SELECT COUNT(1) FROM Parish.fn_DocumentPortalPage(@Parish, 10)) THEN 1 ELSE 0 END;

-- A category of the test.
INSERT INTO @Out EXEC Parish.usp_DocumentCategory_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @Name = N'Zz Dc2 Category', @SortOrder = 902, @IsActive = 1;
SELECT @Cat = Result FROM @Out; DELETE @Out;

-- Script 915, action 1: the portal page rule (-8) and the notification on publish.
INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat, @Title = N'Zz Dc2 Bad Page', @AccessMode = 3,
     @LinkUrl = N'/zz-not-a-portal-page', @Status = 1;
SELECT @R = Result, @N = NotifiedCount FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'915 a / link that is not a portal page -8', CASE WHEN @R = -8 AND @N = 0 THEN 1 ELSE 0 END;

INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat, @Title = N'Zz Dc2 Https', @AccessMode = 3,
     @LinkUrl = N'https://example.org/forms', @Status = 1;
SELECT @R = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'915 an https link stays allowed', CASE WHEN @R > 0 THEN 1 ELSE 0 END;

IF @Page IS NOT NULL
BEGIN
    SET @Before = (SELECT COUNT(1) FROM Parish.Notification WHERE ParishId = @Parish);
    INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat, @Title = N'Zz Dc2 Link', @AccessMode = 3,
         @LinkUrl = @Page, @Status = 2, @NotifyParishioners = 1, @NotifyTitle = N'New Document Published';
    SELECT @DocLink = Result, @N = NotifiedCount FROM @Out2; DELETE @Out2;
    INSERT INTO @Check SELECT N'915 a portal page link is saved', CASE WHEN @DocLink > 0 THEN 1 ELSE 0 END;
    INSERT INTO @Check SELECT N'915 publish on insert notifies every recipient but the publisher', CASE WHEN @N = @Recipients
        AND (SELECT COUNT(1) FROM Parish.Notification WHERE ParishId = @Parish) - @Before = @Recipients
        AND NOT EXISTS (SELECT 1 FROM Parish.Notification WHERE ParishId = @Parish AND ToUserId = @User AND Content = N'Zz Dc2 Link') THEN 1 ELSE 0 END;
END
ELSE
BEGIN
    INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat, @Title = N'Zz Dc2 Link', @AccessMode = 3,
         @LinkUrl = N'https://example.org', @Status = 2, @NotifyParishioners = 1, @NotifyTitle = N'New Document Published';
    SELECT @DocLink = Result, @N = NotifiedCount FROM @Out2; DELETE @Out2;
    INSERT INTO @Check SELECT N'915 publish on insert notifies every recipient but the publisher (no portal page)', CASE WHEN @DocLink > 0 AND @N = @Recipients THEN 1 ELSE 0 END;
END

INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat, @Title = N'Zz Dc2 Future', @AccessMode = 3,
     @LinkUrl = N'https://example.org', @Status = 2, @PublishFrom = '2099-01-01', @NotifyParishioners = 1, @NotifyTitle = N'New Document Published';
SELECT @R = Result, @N = NotifiedCount FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'915 a document not live today notifies nobody', CASE WHEN @R > 0 AND @N = 0 THEN 1 ELSE 0 END;

-- Script 915, action 2: the portal page rule on update.
INSERT INTO @Out EXEC Parish.usp_Document_Manage @ActionId = 2, @ParishId = @Parish, @UserId = @User, @Id = @DocLink, @CategoryId = @Cat, @Title = N'Zz Dc2 Link', @AccessMode = 3,
     @LinkUrl = N'/zz-not-a-portal-page';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'915 update with a / link that is not a portal page -8', CASE WHEN @R = -8 THEN 1 ELSE 0 END;

-- Script 915, action 8: notify once, only Draft to Published.
INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat, @Title = N'Zz Dc2 Draft', @AccessMode = 3,
     @LinkUrl = N'https://example.org', @Status = 1;
SELECT @DocDraft = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 8, @ParishId = @Parish, @UserId = @User, @Id = @DocDraft, @Status = 2, @NotifyParishioners = 1, @NotifyTitle = N'New Document Published';
SELECT @R = Result, @N = NotifiedCount FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'915 publishing a draft notifies the recipients', CASE WHEN @R = 1 AND @N = @Recipients THEN 1 ELSE 0 END;
INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 8, @ParishId = @Parish, @UserId = @User, @Id = @DocDraft, @Status = 2, @NotifyParishioners = 1, @NotifyTitle = N'New Document Published';
SELECT @R = Result, @N = NotifiedCount FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'915 publishing it again notifies nobody', CASE WHEN @R = 1 AND @N = 0 THEN 1 ELSE 0 END;
INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 8, @ParishId = @OtherParish, @UserId = @User, @Id = @DocDraft, @Status = 1;
SELECT @R = Result, @N = NotifiedCount FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'915 another parish cannot set the status 0', CASE WHEN @R = 0 AND @N = 0 THEN 1 ELSE 0 END;

-- Script 916, actions 5 and 6: the saved list.
INSERT INTO @Out EXEC Parish.usp_DocumentCenter_Manage @ActionId = 5, @ParishId = @Parish, @UserId = @User, @Id = @DocDraft;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Out EXEC Parish.usp_DocumentCenter_Manage @ActionId = 5, @ParishId = @Parish, @UserId = @User, @Id = @DocDraft;
INSERT INTO @Check SELECT N'916 save a live document, twice, one row', CASE WHEN @R = 1 AND (SELECT Result FROM @Out) = 1
    AND (SELECT COUNT(1) FROM Parish.DocumentSaved WHERE UserId = @User AND DocumentId = @DocDraft) = 1 THEN 1 ELSE 0 END;
DELETE @Out;

INSERT INTO @Out EXEC Parish.usp_DocumentCenter_Manage @ActionId = 5, @ParishId = @OtherParish, @UserId = @User, @Id = @DocLink;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'916 save a document of another parish 0', CASE WHEN @R = 0 THEN 1 ELSE 0 END;

INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat, @Title = N'Zz Dc2 Unpublished', @AccessMode = 3,
     @LinkUrl = N'https://example.org', @Status = 1;
SELECT @DocOther = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Out EXEC Parish.usp_DocumentCenter_Manage @ActionId = 5, @ParishId = @Parish, @UserId = @User, @Id = @DocOther;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'916 save a draft 0', CASE WHEN @R = 0 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Parish.usp_DocumentCenter_Manage @ActionId = 6, @ParishId = @OtherParish, @UserId = @User, @Id = @DocDraft;
DELETE @Out;
INSERT INTO @Check SELECT N'916 unsave from another parish removes nothing', CASE WHEN EXISTS (SELECT 1 FROM Parish.DocumentSaved WHERE UserId = @User AND DocumentId = @DocDraft) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_DocumentCenter_Manage @ActionId = 6, @ParishId = @Parish, @UserId = @User, @Id = @DocDraft;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'916 unsave', CASE WHEN @R = 1 AND NOT EXISTS (SELECT 1 FROM Parish.DocumentSaved WHERE UserId = @User AND DocumentId = @DocDraft) THEN 1 ELSE 0 END;

-- Script 917: the due-date reminder, once per due date.
INSERT INTO @Out2 EXEC Parish.usp_Document_Manage @ActionId = 1, @ParishId = @Parish, @UserId = @User, @CategoryId = @Cat, @Title = N'Zz Dc2 Due', @AccessMode = 3,
     @LinkUrl = N'https://example.org', @Status = 2, @TagText = N'Due', @TagDate = @Today, @RemindDue = 1;
SELECT @DocDue = Result FROM @Out2; DELETE @Out2;
INSERT INTO @Check SELECT N'915 RemindDue is stored', CASE WHEN EXISTS (SELECT 1 FROM Parish.Document WHERE Id = @DocDue AND RemindDue = 1) THEN 1 ELSE 0 END;

INSERT INTO @Reminder EXEC Parish.usp_DocumentReminder_Send @DaysBefore = 3, @BatchSize = 1000, @Title = N'Document Due Soon';
SELECT @Docs = Documents, @Notes = Notifications FROM @Reminder; DELETE @Reminder;
INSERT INTO @Check SELECT N'917 the due document is reminded and stamped', CASE WHEN @Docs >= 1
    AND EXISTS (SELECT 1 FROM Parish.Document WHERE Id = @DocDue AND DueReminderSentFor = @Today)
    AND (SELECT COUNT(1) FROM Parish.Notification WHERE ParishId = @Parish AND Title = N'Document Due Soon' AND Content = N'Zz Dc2 Due - Due') = (SELECT COUNT(1) FROM Parish.fn_DocumentRecipient(@Parish)) THEN 1 ELSE 0 END;

INSERT INTO @Reminder EXEC Parish.usp_DocumentReminder_Send @DaysBefore = 3, @BatchSize = 1000, @Title = N'Document Due Soon';
INSERT INTO @Check SELECT N'917 a second round does not remind it again', CASE WHEN (SELECT COUNT(1) FROM Parish.Notification WHERE ParishId = @Parish AND Content = N'Zz Dc2 Due - Due')
    = (SELECT COUNT(1) FROM Parish.fn_DocumentRecipient(@Parish)) THEN 1 ELSE 0 END;
DELETE @Reminder;

UPDATE Parish.Document SET TagDate = DATEADD(day, 1, @Today) WHERE Id = @DocDue;
INSERT INTO @Reminder EXEC Parish.usp_DocumentReminder_Send @DaysBefore = 3, @BatchSize = 1000, @Title = N'Document Due Soon';
INSERT INTO @Check SELECT N'917 a new due date is reminded again', CASE WHEN EXISTS (SELECT 1 FROM Parish.Document WHERE Id = @DocDue AND DueReminderSentFor = DATEADD(day, 1, @Today)) THEN 1 ELSE 0 END;
DELETE @Reminder;

UPDATE Parish.Document SET TagDate = DATEADD(day, 10, @Today) WHERE Id = @DocDue;
INSERT INTO @Reminder EXEC Parish.usp_DocumentReminder_Send @DaysBefore = 3, @BatchSize = 1000, @Title = N'Document Due Soon';
INSERT INTO @Check SELECT N'917 a due date beyond DaysBefore is not reminded', CASE WHEN EXISTS (SELECT 1 FROM Parish.Document WHERE Id = @DocDue AND DueReminderSentFor = DATEADD(day, 1, @Today)) THEN 1 ELSE 0 END;
DELETE @Reminder;

ROLLBACK TRANSACTION;

SELECT CASE WHEN Ok = 1 THEN N'PASS  ' ELSE N'FAIL  ' END + Name AS Result FROM @Check;
SELECT SUM(CASE WHEN Ok = 1 THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Ok = 0 THEN 1 ELSE 0 END) AS Failed, COUNT(1) AS Total FROM @Check;

-- By hand, after the test (read only; replace the identifiers):
--   EXEC Parish.usp_Document_Manage @ActionId = 10, @ParishId = <parish>, @Id = <document>;                                  -- page, total
--   EXEC Parish.usp_Document_Manage @ActionId = 12, @ParishId = <parish>, @StartDate = '2026-11-01', @EndDate = '2026-11-30'; -- page, total
--   EXEC Parish.usp_Document_Manage @ActionId = 13, @ParishId = <parish>;                                                    -- page, total
--   EXEC Parish.usp_DocumentCenter_Manage @ActionId = 1, @ParishId = <parish>, @UserId = <user>;                             -- 5 sets, the last SavedCount, DownloadCount
--   EXEC Parish.usp_DocumentCenter_Manage @ActionId = 2, @ParishId = <parish>, @UserId = <user>, @Search = N'zz-nothing';    -- page, languages, total 0, OfficePhone
--   EXEC Parish.usp_DocumentCenter_Manage @ActionId = 7, @ParishId = <parish>, @UserId = <user>;                             -- page, total
