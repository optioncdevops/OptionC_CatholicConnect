-- The Bishop's message becomes rich text (the shared editor of the apps, as the pastor message of 092): the column Diocese.BishopMessage.Message
-- is widened from nvarchar(4000) to nvarchar(max) (HTML markup takes characters; the request is bounded to 20,000 by the validator,
-- BishopMessageLimits.MessageMaxLength, the value of PastorMessageLimits) and Diocese.usp_BishopMessage_Manage is re-created with @Message
-- nvarchar(max). Nothing else changes: the text of the body, the ActionIds (1 = get, 2 = save) and the result (1) are those of
-- 100_dbo_Announcement.sql. Messages saved before this script are plain text and stay valid (the app shows both). The API sanitises the HTML
-- before it is saved (ConversionHelper.ToSafeRichText); the dashboard procedures read the column as it is.
-- Depends on: 100_dbo_Announcement.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Diocese.BishopMessage') AND name = N'Message' AND max_length <> -1)
    ALTER TABLE Diocese.BishopMessage ALTER COLUMN Message nvarchar(max) NOT NULL;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_BishopMessage_Manage
    @ActionId  int,
    @DioceseId int,
    @Message   nvarchar(max) = NULL,
    @CreatedBy int           = NULL,
    @UpdatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 2
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1
    BEGIN
        SELECT b.Message FROM Diocese.BishopMessage AS b WHERE b.DioceseId = @DioceseId;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF EXISTS (SELECT 1 FROM Diocese.BishopMessage WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @DioceseId)
            UPDATE Diocese.BishopMessage SET Message = @Message, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE DioceseId = @DioceseId;
        ELSE
            INSERT INTO Diocese.BishopMessage (DioceseId, Message, CreatedBy) VALUES (@DioceseId, @Message, @CreatedBy);

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END
GO
