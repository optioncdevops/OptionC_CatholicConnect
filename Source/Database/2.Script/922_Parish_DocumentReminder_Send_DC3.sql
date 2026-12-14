-- =============================================================================================================
-- Script      : 922_Parish_DocumentReminder_Send_DC3.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC3: re-creates Parish.usp_DocumentReminder_Send (script 917) unchanged in parameters, result and behaviour, but
--               for one rule: the reminder of a Selected Families document (Audience 2, script 918) goes only to the users of its families. The recipients
--               now come from Parish.fn_DocumentAudienceRecipient (the recipients of fn_DocumentRecipient filtered by the document's audience).
-- Objects     :
--   Parish.usp_DocumentReminder_Send   a purpose procedure (no ActionId: one action), as 917: @DaysBefore, @BatchSize, @Title; one row Documents,
--                    Notifications. Called only by the background job of the Parish API (DocumentReminderWorker).
-- Indexes     : IX_Document_DueReminder (script 914), IX_UserDetails_ParishId (the recipients), IX_DocumentAudience_FamilyId and UX_Member_UserId (the
--               audience check of a Selected Families document).
-- Plan check  : not run at 100,000 rows (written, NOT applied: DC3 waits for the owner's approval); a call takes at most @BatchSize documents.
-- Depends on  : 909, 914, 917, 918 (Parish.fn_DocumentAudienceRecipient), 081_Parish_NotificationRequest.sql.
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
             CROSS APPLY Parish.fn_DocumentAudienceRecipient(due.ParishId, due.Id) AS r;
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
