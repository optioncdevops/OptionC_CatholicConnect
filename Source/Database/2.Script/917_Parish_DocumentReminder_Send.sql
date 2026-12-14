-- =============================================================================================================
-- Script      : 917_Parish_DocumentReminder_Send.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC2 (section 9, second row): the due-date reminder of a document. A document whose staff ticked "Remind Parishioners
--               Before The Due Date" (Parish.Document.RemindDue, script 914) and whose due date (the tag date, TagDate: "Due Dec 20") falls between today and
--               today + @DaysBefore gets one portal notification per parishioner, once per due date (DueReminderSentFor; a changed tag date sends it again).
--               Called only by the background job of the Parish API (DocumentReminderWorker, setting DocumentReminder), never by a request: no parish and no
--               user, every parish in one call.
-- Objects     :
--   Parish.usp_DocumentReminder_Send   a purpose procedure (no ActionId: one action). @DaysBefore (0 or more), @BatchSize (the most documents of one call),
--                    @Title (the notification title, from the API's catalog). Takes at most @BatchSize live (published, not deleted, active category, inside the
--                    publish and expiry days) documents with RemindDue 1 and a due date in the window not yet reminded for, the soonest first, claimed with
--                    UPDLOCK and READPAST (two API instances never take the same document); writes Parish.Notification (Title @Title, Content the document
--                    title and the tag, LinkPath /documents, no sender) to every recipient of Parish.fn_DocumentRecipient of the document's parish, stamps
--                    DueReminderSentFor, all in one transaction. One row: Documents (the documents reminded), Notifications (the rows written).
-- Indexes     : IX_Document_DueReminder (script 914: TagDate, filtered on RemindDue 1 and not deleted), IX_UserDetails_ParishId (the recipients).
-- Plan check  : not run at 100,000 rows (written, NOT applied: DC2 waits for the owner's approval); the filtered index holds only the documents with a
--               reminder, and a call takes at most @BatchSize of them.
-- Depends on  : 909, 914 (the columns, the index, Parish.fn_DocumentRecipient), 081_Parish_NotificationRequest.sql.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_DocumentReminder_Send
    @DaysBefore int,
    @BatchSize  int,
    @Title      nvarchar(200)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSDATETIME() AS date), @Published tinyint = 2, @CenterLink nvarchar(200) = N'/documents', @Notifications int = 0;
    DECLARE @Until date = DATEADD(day, CASE WHEN @DaysBefore < 0 THEN 0 ELSE @DaysBefore END, @Today);
    DECLARE @Due TABLE (Id int NOT NULL PRIMARY KEY, ParishId int NOT NULL, Title nvarchar(150) NOT NULL, TagText nvarchar(50) NULL, TagDate date NOT NULL);

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO @Due (Id, ParishId, Title, TagText, TagDate)
        SELECT TOP (@BatchSize) d.Id, d.ParishId, d.Title, d.TagText, d.TagDate
        FROM Parish.Document AS d WITH (UPDLOCK, READPAST)
             INNER JOIN Parish.DocumentCategory AS c ON c.Id = d.CategoryId
        WHERE d.RemindDue = 1 AND d.IsDeleted = 0 AND d.Status = @Published
          AND d.TagDate >= @Today AND d.TagDate <= @Until
          AND (d.DueReminderSentFor IS NULL OR d.DueReminderSentFor <> d.TagDate)
          AND c.IsActive = 1 AND c.IsDeleted = 0
          AND (d.PublishFrom IS NULL OR d.PublishFrom <= @Today)
          AND (d.ExpireOn IS NULL OR d.ExpireOn >= @Today)
        ORDER BY d.TagDate, d.Id;

        INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
        SELECT due.ParishId, r.UserId, NULL, @Title, LEFT(CONCAT(due.Title, N' - ', due.TagText), 2000), @CenterLink
        FROM @Due AS due
             CROSS APPLY Parish.fn_DocumentRecipient(due.ParishId) AS r;
        SET @Notifications = @@ROWCOUNT;

        UPDATE d
        SET DueReminderSentFor = due.TagDate
        FROM Parish.Document AS d
             INNER JOIN @Due AS due ON due.Id = d.Id;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH

    SELECT (SELECT COUNT(1) FROM @Due) AS Documents, @Notifications AS Notifications;
END
GO
