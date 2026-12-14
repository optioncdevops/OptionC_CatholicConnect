-- AIAssistant.usp_Chat_Manage, step 57: A CONVERSATION BELONGS TO THE ACCOUNT (THE PORTAL) IT WAS STARTED ON (owner decision 2026-12-09: "where I log in matters; I must not do diocese activity on the parish chat and vice versa"). Safe to run
-- more than once. Depends on 006, 035, 045, 052. Script 052 created the current text; this script re-creates it (CREATE OR ALTER) so no applied script is edited. The same user id can hold a diocese account and a parish account
-- (different Conversation.AccountId); until now the conversation predicates read the user only, so a conversation started in one portal could be listed, opened or continued from the other.
-- CHANGED (the account scope is MANDATORY: a NULL @AccountId matches NOTHING, there is no "optional" predicate; the service passes the account that usp_Access_Resolve answered for the verified token, never a request value):
--   2 = add a message (Two): returns NULL (nothing written) unless the conversation belongs to @UserId AND to @AccountId,
--   4 = the last @PageSize messages (Four): empty unless the conversation belongs to @UserId AND @AccountId,
--   5 = the user's conversations of THAT account (Five): one page, then the total count, both limited to @AccountId.
-- UNCHANGED: 1 = start a conversation (One), 3 = RESERVED (Three; THROW), 6 = the model calls of today of one user and one account (Six), 7 = the FAQ answers of today of one user (Seven), 8 = the models the user can pick (Eight;
--   @CredentialId accepted and ignored). ActionIds are in order with no gap.
-- Indexes used: IX_Conversation_User, IX_ConversationMessage_Conversation, IX_AssistantRequest_User_CreatedAt, IX_AssistantRequest_Account_CreatedAt, IX_Model_ProviderId.
SET NOCOUNT ON;
SET XACT_ABORT ON;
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
            IF EXISTS (SELECT 1 FROM AIAssistant.Conversation WHERE Id = @ConversationId AND UserId = @UserId AND AccountId = @AccountId)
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
    END    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
