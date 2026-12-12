-- AIAssistant.usp_Chat_Manage, step 45: THE MODELS A CHAT USER CAN PICK (owner decision 2026-12-08: "in the chatbot I can change the model according to my user"). Safe to run more than once. Depends on 035, 042.
-- Script 035 created the current text of this procedure; this script re-creates it (CREATE OR ALTER) with every action of 035 unchanged and ONE addition, so no applied script is edited. New parameter: @CredentialId int = NULL.
--   @ActionId, in ascending order with no gaps: 1 = start a conversation (DefaultNumber.One), 2 = add a message (Two: NULL when the conversation is not the user's), 3 = RESERVED (Three; chat text is
--   removed only by the retention job), 4 = the last @PageSize messages of a conversation, oldest first (Four), 5 = the user's conversations: one page, then the total count (Five),
--   6 = the MODEL CALLS of TODAY (the UTC day) of one user and of one account (Six: UserCalls, AccountCalls; only Source = 1 rows count),
--   7 = the answers from the FAQ that one user received TODAY (Seven: UserFaqAnswers),
--   8 = NEW (Eight): the MODELS the signed-in user can pick for an account: Id, DisplayName, SizeTier, IsDefault, at most 20 rows, smallest size first (unclassified last), from AIAssistant.fn_AccountModel_Allowed
--       (script 042: no stored models = every active model of the key's provider; stored models = only those; the key's own restriction still applies; one row is the account's default). @AccountId and
--       @CredentialId are the values usp_Access_Resolve answered (the service never takes them from the request); a credential that is not the account's own client key or its platform key gives no rows.
-- Indexes used: IX_Conversation_User, IX_ConversationMessage_Conversation, IX_AssistantRequest_User_CreatedAt, IX_AssistantRequest_Account_CreatedAt, PK_ApiCredential, PK_TenantAiAccountModel, IX_Model_ProviderId.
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
    @CredentialId   int           = NULL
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
    ELSE IF @ActionId = 8   -- the models the signed-in user can pick for the account of the resolved key
    BEGIN
        -- @AccountId and @CredentialId come from usp_Access_Resolve (never from the request); the key must belong to the account (its own client key, or the platform key of the account), so a mismatch gives no rows.
        -- At most 20 rows; the default model is always among them; shown smallest first.
        SELECT x.ModelId AS Id, x.DisplayName, x.SizeTier, x.IsDefault
        FROM (SELECT TOP (20) a.ModelId, a.DisplayName, a.SizeTier, a.IsDefault
              FROM AIAssistant.fn_AccountModel_Allowed(@AccountId, @CredentialId) AS a
              WHERE EXISTS (SELECT 1 FROM AIAssistant.ApiCredential AS k
                            WHERE k.Id = @CredentialId
                              AND (k.AccountId = @AccountId OR k.Id = (SELECT t.PlatformCredentialId FROM AIAssistant.TenantAiAccount AS t WHERE t.Id = @AccountId)))
              ORDER BY a.IsDefault DESC, ISNULL(a.SizeTier, 255), a.DisplayName, a.ModelId) AS x
        ORDER BY ISNULL(x.SizeTier, 255), x.DisplayName, x.ModelId;
    END    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
