-- AIAssistant.ConversationMessage.ExtrasJson and AIAssistant.usp_Chat_Manage, step 82: THE CARDS AN ANSWER CARRIES (figure cards and charts, the navigation card, the in-chat form) ARE STORED WITH THE ASSISTANT MESSAGE so that a page
-- refresh (F5) or a reopened conversation shows them again (owner requirement 2026-12-11). Safe to run more than once (re-runnable). Depends on 006, 057 and 080 (script 080 holds the current text of usp_Chat_Manage; this script
-- re-creates it with CREATE OR ALTER so no applied script is edited).
-- The server builds the cards itself (counts it read within the user's rights, the menu path of pages the role may open, the form of an action the role may use); it stores them as one JSON object
-- {"visuals":[...],"navigation":{...},"form":{...}} (each key optional). A conversation is only ever read by its own user (the owner predicate of 057), and the cards are purged with the message by the retention job.
-- CHANGED: ConversationMessage gets the nullable column ExtrasJson (nvarchar(max), checked as JSON when present; no new table);
--   2 = add a message (Two): the new optional @ExtrasJson is stored with an assistant message only,
--   4 = the last @PageSize messages (Four): the result gains the column ExtrasJson.
-- UNCHANGED: every other ActionId (1, 3 reserved, 5, 6, 7, 8) and the parameters of 080 (the new one is last and optional, so an old caller still works).
-- Indexes used: IX_Conversation_User, IX_ConversationMessage_Conversation, IX_AssistantRequest_User_CreatedAt, IX_AssistantRequest_Account_CreatedAt, IX_Model_ProviderId. No new index (the column is read with the message row).
-- Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'AIAssistant.ConversationMessage', N'U') IS NULL
    THROW 50010, N'Script 006 (ConversationMessage) must be applied before script 082.', 1;
GO

IF COL_LENGTH(N'AIAssistant.ConversationMessage', N'ChoicesJson') IS NULL
    THROW 50010, N'Script 080 (ChoicesJson) must be applied before script 082.', 1;
GO

IF COL_LENGTH(N'AIAssistant.ConversationMessage', N'ExtrasJson') IS NULL
    ALTER TABLE AIAssistant.ConversationMessage ADD ExtrasJson nvarchar(max) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ConversationMessage_ExtrasJson' AND parent_object_id = OBJECT_ID(N'AIAssistant.ConversationMessage'))
    ALTER TABLE AIAssistant.ConversationMessage ADD CONSTRAINT CK_ConversationMessage_ExtrasJson CHECK (ExtrasJson IS NULL OR ISJSON(ExtrasJson) = 1);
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
    @PageSize       int           = 10,
    @CredentialId   int           = NULL,
    @ChoicesJson    nvarchar(max) = NULL,
    @ExtrasJson     nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- start a conversation
    BEGIN
        INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language, Title) VALUES (@AccountId, @UserId, @Language, @Title);
        SELECT CAST(SCOPE_IDENTITY() AS bigint) AS Id;
    END
    ELSE IF @ActionId = 2   -- add a message to the user's own conversation (an assistant message may carry the choice it offers)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @MessageId bigint;
            IF EXISTS (SELECT 1 FROM AIAssistant.Conversation WHERE Id = @ConversationId AND UserId = @UserId AND AccountId = @AccountId)
            BEGIN
                INSERT INTO AIAssistant.ConversationMessage (ConversationId, Role, Content, ChoicesJson, ExtrasJson) VALUES (@ConversationId, @Role, @Content, CASE WHEN @Role = 2 THEN @ChoicesJson END, CASE WHEN @Role = 2 THEN @ExtrasJson END);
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
        SELECT m.Id, m.Role, m.Content, m.CreatedAt, m.ChoicesJson, m.ExtrasJson
        FROM (SELECT TOP (@PageSize) x.Id, x.Role, x.Content, x.CreatedAt, x.ChoicesJson, x.ExtrasJson
              FROM AIAssistant.ConversationMessage AS x
              INNER JOIN AIAssistant.Conversation AS c ON c.Id = x.ConversationId AND c.UserId = @UserId AND c.AccountId = @AccountId
              WHERE x.ConversationId = @ConversationId ORDER BY x.Id DESC) AS m
        ORDER BY m.Id;
    ELSE IF @ActionId = 5   -- the user's conversations: one page, then the total count
    BEGIN
        SELECT c.Id, c.AccountId, c.Language, c.Title, c.CreatedAt, c.LastMessageAt
        FROM AIAssistant.Conversation AS c
        WHERE c.UserId = @UserId AND c.AccountId = @AccountId
        ORDER BY c.LastMessageAt DESC, c.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM AIAssistant.Conversation WHERE UserId = @UserId AND AccountId = @AccountId;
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
    ELSE IF @ActionId = 8   -- the models the signed-in user can pick for the account of the resolved key
    BEGIN
        -- @AccountId comes from usp_Access_Resolve (never from the request); @CredentialId is accepted and ignored (script 052). The models of ALL the usable keys of the account, at most 20 rows;
        -- the default model is always among them; shown smallest first, then by provider.
        SELECT x.ModelId AS Id, x.DisplayName, x.SizeTier, x.IsDefault, x.ProviderName
        FROM (SELECT TOP (20) a.ModelId, a.DisplayName, a.SizeTier, a.IsDefault, a.ProviderName
              FROM AIAssistant.fn_AccountModel_AllowedAll(@AccountId) AS a
              ORDER BY a.IsDefault DESC, ISNULL(a.SizeTier, 255), a.ProviderName, a.DisplayName, a.ModelId) AS x
        ORDER BY ISNULL(x.SizeTier, 255), x.ProviderName, x.DisplayName, x.ModelId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
