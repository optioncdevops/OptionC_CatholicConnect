-- AIAssistant, token savings stage 4: PER-DAY LIMITS of the portal chat. Safe to run more than once. Depends on 006 (AssistantRequest), 012 (usp_Chat_Manage) and 029 (AssistantRequest.Source).
-- Script 012 created AIAssistant.usp_Chat_Manage; this script re-creates it (CREATE OR ALTER) with every action of 012 unchanged and ONE addition, so no applied script is edited:
--   @ActionId, in ascending order with no gaps: 1 = start a conversation (DefaultNumber.One), 2 = add a message (Two: NULL when the conversation is not the user's), 3 = RESERVED (Three; chat text is
--   removed only by the retention job), 4 = the last @PageSize messages of a conversation, oldest first (Four), 5 = the user's conversations: one page, then the total count (Five),
--   6 = NEW (Six): the MODEL CALLS of TODAY (the UTC day) of one user and of one account, for the per-day limits of the chat: ONE row with UserCalls and AccountCalls. Only Source = 1 rows count (a call
--       that went to the model, whatever its outcome); a question answered from the FAQ (Source 2) costs no tokens and is not counted. The service reads it only when AIChat:MessagesPerUserPerDay or
--       AIChat:ModelCallsPerAccountPerDay is above 0, after the FAQ lookup and before any pack or model call; the limits themselves are service settings, never stored here.
--   7 = NEW (Seven): the answers from the FAQ that one user received TODAY (the UTC day): ONE row with UserFaqAnswers, the count of AssistantRequest rows of the user with Source = 2 since the start of the
--       UTC day. The service reads it (setting AIChat:FaqAnswersPerUserPerDay, default 300, 0 = off and then no read at all) only when an entry was found for the question, before the answer is served;
--       at or over the limit the message is not served from the FAQ and goes the normal model path (which has its own per-day limits). It bounds the usage rows one account can create through the FAQ
--       (a FAQ answer writes one). Same index as ActionId 6, so it is one index seek: IX_AssistantRequest_User_CreatedAt (UserId, CreatedAt) INCLUDE (Source).
-- The count is one index seek per scope (the day start is computed once as a datetime2, so the predicate on CreatedAt is a plain range and stays SARGable):
--   IX_AssistantRequest_User_CreatedAt     (UserId, CreatedAt)    INCLUDE (Source)
--   IX_AssistantRequest_Account_CreatedAt  (AccountId, CreatedAt) INCLUDE (Source)
-- Both are narrow (two keys and one tinyint), so they cost little on the insert of a usage row. Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.
SET NOCOUNT ON;
GO

IF COL_LENGTH(N'AIAssistant.AssistantRequest', N'Source') IS NULL
    THROW 50010, N'Script 029 (AssistantRequest.Source) must be applied before script 035.', 1;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AssistantRequest_User_CreatedAt' AND object_id = OBJECT_ID(N'AIAssistant.AssistantRequest'))
    CREATE INDEX IX_AssistantRequest_User_CreatedAt ON AIAssistant.AssistantRequest (UserId, CreatedAt) INCLUDE (Source);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AssistantRequest_Account_CreatedAt' AND object_id = OBJECT_ID(N'AIAssistant.AssistantRequest'))
    CREATE INDEX IX_AssistantRequest_Account_CreatedAt ON AIAssistant.AssistantRequest (AccountId, CreatedAt) INCLUDE (Source);
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Chat_Manage
    @ActionId       int,
    @ConversationId bigint        = NULL,
    @AccountId      int           = NULL,
    @UserId         int           = NULL,
    @Language       nvarchar(10)  = NULL,
    @Title          nvarchar(200) = NULL,
    @Role           tinyint       = NULL,
    @Content        nvarchar(max) = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- start a conversation
    BEGIN
        INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language, Title) VALUES (@AccountId, @UserId, @Language, @Title);
        SELECT CAST(SCOPE_IDENTITY() AS bigint) AS Id;
    END
    ELSE IF @ActionId = 2   -- add a message to the user's own conversation
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @MessageId bigint;
            IF EXISTS (SELECT 1 FROM AIAssistant.Conversation WHERE Id = @ConversationId AND UserId = @UserId)
            BEGIN
                INSERT INTO AIAssistant.ConversationMessage (ConversationId, Role, Content) VALUES (@ConversationId, @Role, @Content);
                SET @MessageId = CAST(SCOPE_IDENTITY() AS bigint);
                UPDATE AIAssistant.Conversation SET LastMessageAt = SYSUTCDATETIME() WHERE Id = @ConversationId;
            END;
            COMMIT TRANSACTION;
            SELECT @MessageId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'Chat text is removed only by the retention job; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- last messages of the user's own conversation, oldest first
        SELECT m.Id, m.Role, m.Content, m.CreatedAt
        FROM (SELECT TOP (@PageSize) x.Id, x.Role, x.Content, x.CreatedAt
              FROM AIAssistant.ConversationMessage AS x
              INNER JOIN AIAssistant.Conversation AS c ON c.Id = x.ConversationId AND c.UserId = @UserId
              WHERE x.ConversationId = @ConversationId ORDER BY x.Id DESC) AS m
        ORDER BY m.Id;
    ELSE IF @ActionId = 5   -- the user's conversations: one page, then the total count
    BEGIN
        SELECT c.Id, c.AccountId, c.Language, c.Title, c.CreatedAt, c.LastMessageAt
        FROM AIAssistant.Conversation AS c
        WHERE c.UserId = @UserId AND (@AccountId IS NULL OR c.AccountId = @AccountId)
        ORDER BY c.LastMessageAt DESC, c.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM AIAssistant.Conversation WHERE UserId = @UserId AND (@AccountId IS NULL OR AccountId = @AccountId);
    END
    ELSE IF @ActionId = 6   -- the model calls made today (UTC) by the user and by the account, for the per-day limits
    BEGIN
        DECLARE @DayStart datetime2 = CAST(CAST(SYSUTCDATETIME() AS date) AS datetime2);
        SELECT (SELECT COUNT(1) FROM AIAssistant.AssistantRequest WHERE UserId = @UserId AND CreatedAt >= @DayStart AND Source = 1) AS UserCalls,
               (SELECT COUNT(1) FROM AIAssistant.AssistantRequest WHERE AccountId = @AccountId AND CreatedAt >= @DayStart AND Source = 1) AS AccountCalls;
    END
    ELSE IF @ActionId = 7   -- the answers from the FAQ that the user received today (UTC), for the per-day FAQ limit
    BEGIN
        DECLARE @FaqDayStart datetime2 = CAST(CAST(SYSUTCDATETIME() AS date) AS datetime2);
        SELECT COUNT(1) AS UserFaqAnswers FROM AIAssistant.AssistantRequest WHERE UserId = @UserId AND CreatedAt >= @FaqDayStart AND Source = 2;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
