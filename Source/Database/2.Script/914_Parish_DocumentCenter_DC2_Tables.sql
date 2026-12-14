-- =============================================================================================================
-- Script      : 914_Parish_DocumentCenter_DC2_Tables.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC2 (owner decisions D1 to D5): the saved documents of a parishioner (the star), the due-date reminder columns of a
--               document, the index of the activity lists and reports, and the two inline functions the DC2 procedures share (the portal pages a Link
--               document may open, the parishioners a document notification goes to). Scripts 909 to 913 (DC1) stay as applied; nothing of them is edited.
-- Objects     :
--   Parish.DocumentSaved              one row per user and document the user starred (section 5.4): UserId, DocumentId, CreatedAt (UTC). PK (UserId, DocumentId)
--                                     serves the per-user list and the save / unsave; the rows of a deleted or no longer live document stay (they are not
--                                     shown, and show again when the document is live again).
--   Parish.Document (new columns)     RemindDue bit (default 0): the staff ticked "Remind Parishioners Before The Due Date" (section 9, second row; the due date
--                                     is the tag date, TagDate); DueReminderSentFor date NULL: the tag date the reminder was sent for (a changed tag date sends
--                                     it again).
--   Parish.fn_DocumentPortalPage      inline table function (@ParishId, @RoleId): the active menu pages (Parish.ModuleFeature with a RoutePath starting with /)
--                                     the role may open in the parish: the parish's own Parish.ModuleRight row, else the default row (ParishId NULL), Read/Write
--                                     (1) or Read Only (2); the rule of Parish.usp_Authentication_CheckFeatureAccess (script 055). The procedures call it with the
--                                     Member role (10, ParishRoleIds.Member): the pages every parishioner can open (section 7).
--   Parish.fn_DocumentRecipient       inline table function (@ParishId): the parishioners a document notification goes to: the accounts of the parish
--                                     (dbo.UserDetails.ParishId) that are not deleted, active and may sign in to the Parish portal (HasParishPortalAccess, the
--                                     recipients of script 146) and whose master switch of the portal notifications is on (Parish.CommunicationPreference.
--                                     NotificationOn, no row = on; the rule of Parish.usp_NewsCategoryAlert_Send, script 698).
-- Indexes     : PK_DocumentSaved (UserId, DocumentId); IX_DocumentSaved_DocumentId (the foreign key); IX_DocumentActivity_DocumentTime (DocumentId, CreatedAt)
--               INCLUDE (UserId, ActivityType, DocumentFileId): the who-viewed list of a document and the activity report of a period (a seek per document);
--               IX_Document_DueReminder (TagDate) INCLUDE the reminder columns WHERE RemindDue = 1 AND IsDeleted = 0 (the reminder job).
--               Relied on (existing): IX_UserDetails_ParishId (the recipients), PK_CommunicationPreference (UserId), UX_ModuleRight_ParishId_RoleId_FeatureId.
-- Plan check  : no list here. Written, NOT applied (DC2 waits for the owner's approval).
-- Depends on  : 909_Parish_DocumentCenter_Tables.sql, 054_Parish_ModuleFeature.sql, 053_dbo_UserDetails_ParishPortalAccess.sql, 698_Parish_CommunicationCenter.sql.
-- Re-runnable : yes (IF OBJECT_ID, COL_LENGTH, sys.indexes, CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish (filtered index: -I).
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Parish.DocumentSaved', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.DocumentSaved
    (
        UserId     int          NOT NULL,
        DocumentId int          NOT NULL,
        CreatedAt  datetime2(3) NOT NULL CONSTRAINT DF_DocumentSaved_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_DocumentSaved PRIMARY KEY CLUSTERED (UserId, DocumentId),
        CONSTRAINT FK_DocumentSaved_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_DocumentSaved_Document FOREIGN KEY (DocumentId) REFERENCES Parish.Document (Id)
    );
    CREATE INDEX IX_DocumentSaved_DocumentId ON Parish.DocumentSaved (DocumentId);
END
GO

IF COL_LENGTH(N'Parish.Document', N'RemindDue') IS NULL
    ALTER TABLE Parish.Document ADD RemindDue bit NOT NULL CONSTRAINT DF_Document_RemindDue DEFAULT (0);
GO

IF COL_LENGTH(N'Parish.Document', N'DueReminderSentFor') IS NULL
    ALTER TABLE Parish.Document ADD DueReminderSentFor date NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.Document') AND name = N'IX_Document_DueReminder')
    CREATE INDEX IX_Document_DueReminder ON Parish.Document (TagDate)
        INCLUDE (ParishId, CategoryId, Status, PublishFrom, ExpireOn, DueReminderSentFor) WHERE RemindDue = 1 AND IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.DocumentActivity') AND name = N'IX_DocumentActivity_DocumentTime')
    CREATE INDEX IX_DocumentActivity_DocumentTime ON Parish.DocumentActivity (DocumentId, CreatedAt) INCLUDE (UserId, ActivityType, DocumentFileId);
GO

CREATE OR ALTER FUNCTION Parish.fn_DocumentPortalPage (@ParishId int, @RoleId int)
RETURNS TABLE
AS
RETURN
    SELECT f.Id, f.Title, f.RoutePath
    FROM Parish.ModuleFeature AS f
    WHERE f.IsActive = 1
      AND f.RoutePath LIKE N'/%'
      AND COALESCE((SELECT pr.AccessRight FROM Parish.ModuleRight AS pr WHERE pr.ParishId = @ParishId AND pr.RoleId = @RoleId AND pr.FeatureId = f.Id),
                   (SELECT dr.AccessRight FROM Parish.ModuleRight AS dr WHERE dr.ParishId IS NULL AND dr.RoleId = @RoleId AND dr.FeatureId = f.Id),
                   0) IN (1, 2);
GO

CREATE OR ALTER FUNCTION Parish.fn_DocumentRecipient (@ParishId int)
RETURNS TABLE
AS
RETURN
    SELECT u.Id AS UserId
    FROM dbo.UserDetails AS u
         LEFT JOIN Parish.CommunicationPreference AS p ON p.UserId = u.Id
    WHERE u.ParishId = @ParishId
      AND u.IsDeleted = 0
      AND u.IsActive = 1
      AND u.HasParishPortalAccess = 1
      AND ISNULL(p.NotificationOn, 1) = 1;
GO
