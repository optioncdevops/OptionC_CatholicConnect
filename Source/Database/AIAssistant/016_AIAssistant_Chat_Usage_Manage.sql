-- AIAssistant script 016: the conversation store and the usage ledger of the chat.
-- usp_Chat_Manage, usp_Usage_Manage.
-- Depends on: 006, 010, 014.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ======================================================================================================================================================
-- usp_Chat_Manage
-- ======================================================================================================================================================

-- AIAssistant.usp_Chat_Manage and AIAssistant.usp_Usage_Manage: the Phase 1 chat (no tools) and the usage record. Safe to run more than once. Depends on 002, 006, 010.
--
-- AIAssistant.usp_Chat_Manage: a user's own conversations. A user can only ever read or add to a conversation of their own (the owner is checked in SQL).
-- @ActionId, in ascending order with no gaps: 1 = start a conversation (DefaultNumber.One), 2 = add a message (Two: returns NULL when the conversation is not the user's),
--   3 = RESERVED (Three; chat text is removed only by the retention job: the action ends in THROW),
--   4 = get the last @PageSize messages of a conversation, oldest first (Four), 5 = list the user's conversations (Five): one page, newest first, then the total count.
-- Indexes used: IX_Conversation_User, IX_ConversationMessage_Conversation.
--
-- AIAssistant.usp_Usage_Manage: the per-call usage record.
-- @ActionId, in ascending order with no gaps: 1 = record one model call (DefaultNumber.One): computes the weighted tokens from AIAssistant.TokenWeight (the model's row,
--   else the default row) and the cost from the latest AIAssistant.ModelPrice not after today (NULL when the model has no price), stores the AssistantRequest row and, when
--   the weighted tokens are above zero, debits every applicable budget through usp_TokenBudget_Manage ActionId 6 in the same transaction; the weights never come from the caller,
--   2 = RESERVED (Two; usage rows are never changed), 3 = RESERVED (Three; never deleted: they are kept UsageRetentionYears), 4 = get one request (Four),
--   5 = list the usage (Five): one page, newest first, then the total count (filters: account, user, key source, from/to date).
-- Indexes used: IX_AssistantRequest_Account, IX_AssistantRequest_UserId.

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

-- AIAssistant.usp_Chat_Manage ActionId 8 and AIAssistant.usp_Model_Manage ActionId 6, step 52: THE MODELS ACROSS ALL THE KEYS OF A CUSTOMER (owner decision 2026-12-08, see scripts 047 and 048). Safe to run more than once. Depends on 022, 041, 045, 048.
-- Scripts 045 and 041 created the current text of these procedures; this script re-creates both (CREATE OR ALTER) with every other action unchanged, so no applied script is edited.
--
-- AIAssistant.usp_Chat_Manage. @ActionId, in ascending order with no gaps: 1 = start a conversation (DefaultNumber.One), 2 = add a message (Two: NULL when the conversation is not the user's), 3 = RESERVED (Three), 4 = the last @PageSize
--   messages of a conversation, oldest first (Four), 5 = the user's conversations: one page, then the total count (Five), 6 = the MODEL CALLS of TODAY (UTC) of one user and one account (Six), 7 = the FAQ answers of TODAY of one user (Seven),
--   8 = CHANGED (Eight): the MODELS the signed-in user can pick for an account: Id, DisplayName, SizeTier, IsDefault and the NEW ProviderName, at most 20 rows, smallest size first (unclassified last), then provider name, then display name,
--       from AIAssistant.fn_AccountModel_AllowedAll(@AccountId) = the allowed models across ALL the usable keys of the account (script 048: one list, a Gemini model next to a Grok model; the default is flagged once). @AccountId is the value
--       usp_Access_Resolve answered (the service never takes it from the request). @CredentialId is still accepted and IGNORED (the key of each model is resolved by the access procedure when the model is used).
-- AIAssistant.usp_Model_Manage. @ActionId, in ascending order with no gaps (all of script 041 unchanged except ActionId 6): 1 = add a model, 2 = update a model, 3 and 4 = RESERVED, 5 = list the models of a provider (the whole list),
--   6 = CHANGED (Six): the ACTIVE models staff can pick for a customer (the picker of the AI Customers form, which needs it BEFORE the account exists): Id, DisplayName, ModelCode, SizeTier, ProviderId, ordered by size (unclassified last), display
--       name, Id. NEW parameter @ProviderIds (a comma separated list of provider ids, at most the ids given; NULL or empty = as before). The first rule that applies wins: @ProviderId given = the active models of that provider; else @ProviderIds
--       given = the active models of those providers; else @AccountId given = the active models of the providers of the account's USABLE keys (own keys and linked platform keys, fn_AccountKey_Usable); else every active model. Bounded, not paged.
-- Indexes used: IX_ApiCredential_AccountId, PK_TenantAiAccountKey, PK_ApiCredential, IX_Model_ProviderId, PK_TenantAiAccountModel, PK_ApiCredentialModel, IX_Conversation_User, IX_ConversationMessage_Conversation, IX_AssistantRequest_User_CreatedAt, IX_AssistantRequest_Account_CreatedAt.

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

-- AIAssistant.ConversationMessage.ChoicesJson and AIAssistant.usp_Chat_Manage, step 80: THE CHOICE THE ASSISTANT OFFERS WITH A MESSAGE (portal chat actions, "ask" with options; owner requirement 2026-12-10). Safe to run
-- more than once (re-runnable). Depends on 006 and 057 (script 057 holds the current text of usp_Chat_Manage; this script re-creates it with CREATE OR ALTER so no applied script is edited).
-- The assistant may answer with a question and two to four options (one possibly "Recommended"). The server validates them (question <= 200, label <= 80, description <= 160, plain text, no links) and stores the JSON with the
-- assistant message so a reloaded conversation shows the same options; the page lets the user choose only while no later message exists (an option is only a way of typing the answer: it is an ordinary user message).
-- CHANGED: ConversationMessage gets the nullable column ChoicesJson (nvarchar(max), checked as JSON when present; it is purged with the message by the retention job, there is no new table);
--   2 = add a message (Two): the new optional @ChoicesJson is stored with an assistant message (the owner predicate of 057 is unchanged: NULL is returned and nothing is written unless the conversation is the user's own on that account),
--   4 = the last @PageSize messages (Four): the result gains the column ChoicesJson.
-- UNCHANGED: every other ActionId (1, 3 reserved, 5, 6, 7, 8) and the parameters of 057 (the new one is last and optional, so an old caller still works).
-- Indexes used: IX_Conversation_User, IX_ConversationMessage_Conversation, IX_AssistantRequest_User_CreatedAt, IX_AssistantRequest_Account_CreatedAt, IX_Model_ProviderId. No new index (the column is read with the message row).
-- Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.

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
    @ExtrasJson     nvarchar(max) = NULL,
    @MessageId      bigint        = NULL,
    @Rating         tinyint       = NULL,
    @Search         nvarchar(100) = NULL,
    @IsFavorite     bit           = NULL,
    @FavoritesOnly  bit           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- 2026-12-14 history and feedback: 5 = the list skips archived chats and filters by @Search (a part of the title); 4 = the messages come with the user's own @Rating of each answer and an archived chat is not read;
    -- 9 = rename a chat (@Title), 10 = archive a chat (hide it from the history), 11 = save the thumbs of the user for an answer (@Rating 1 or 2, @Title holds the optional reason; @Rating 0 removes it).
    -- 2026-12-14 favorites: 5 = the list returns IsFavorite and MessageCount, puts the favorites first and, with @FavoritesOnly = 1, lists only them; 12 = star or unstar the user's own chat (@IsFavorite).
    -- 9 to 11 act only on the user's own chat of the account (the owner predicate of action 2) and return Affected (1 or 0).
    IF @ActionId = 1        -- start a conversation
    BEGIN
        INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language, Title) VALUES (@AccountId, @UserId, @Language, @Title);
        SELECT CAST(SCOPE_IDENTITY() AS bigint) AS Id;
    END
    ELSE IF @ActionId = 2   -- add a message to the user's own conversation (an assistant message may carry the choice it offers)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @NewMessageId bigint;
            IF EXISTS (SELECT 1 FROM AIAssistant.Conversation WHERE Id = @ConversationId AND UserId = @UserId AND AccountId = @AccountId)
            BEGIN
                INSERT INTO AIAssistant.ConversationMessage (ConversationId, Role, Content, ChoicesJson, ExtrasJson) VALUES (@ConversationId, @Role, @Content, CASE WHEN @Role = 2 THEN @ChoicesJson END, CASE WHEN @Role = 2 THEN @ExtrasJson END);
                SET @NewMessageId = CAST(SCOPE_IDENTITY() AS bigint);
                UPDATE AIAssistant.Conversation SET LastMessageAt = SYSUTCDATETIME() WHERE Id = @ConversationId;
            END;
            COMMIT TRANSACTION;
            SELECT @NewMessageId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'Chat text is removed only by the retention job; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- last messages of the user's own conversation, oldest first
        SELECT m.Id, m.Role, m.Content, m.CreatedAt, m.ChoicesJson, m.ExtrasJson, fb.Rating
        FROM (SELECT TOP (@PageSize) x.Id, x.Role, x.Content, x.CreatedAt, x.ChoicesJson, x.ExtrasJson
              FROM AIAssistant.ConversationMessage AS x
              INNER JOIN AIAssistant.Conversation AS c ON c.Id = x.ConversationId AND c.UserId = @UserId AND c.AccountId = @AccountId AND c.IsDeleted = 0
              WHERE x.ConversationId = @ConversationId ORDER BY x.Id DESC) AS m
             LEFT JOIN AIAssistant.MessageFeedback AS fb ON fb.MessageId = m.Id AND fb.UserId = @UserId
        ORDER BY m.Id;
    ELSE IF @ActionId = 5   -- the user's conversations: one page, then the total count
    BEGIN
        SELECT c.Id, c.AccountId, c.Language, c.Title, c.CreatedAt, c.LastMessageAt, c.IsFavorite,
               (SELECT COUNT(1) FROM AIAssistant.ConversationMessage AS m WHERE m.ConversationId = c.Id) AS MessageCount
        FROM AIAssistant.Conversation AS c
        WHERE c.UserId = @UserId AND c.AccountId = @AccountId AND c.IsDeleted = 0 AND (@Search IS NULL OR CHARINDEX(@Search, c.Title) > 0) AND (ISNULL(@FavoritesOnly, 0) = 0 OR c.IsFavorite = 1)   -- one user's own chats: a few hundred rows at most, read by IX_Conversation_User
        ORDER BY c.IsFavorite DESC, c.LastMessageAt DESC, c.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM AIAssistant.Conversation WHERE UserId = @UserId AND AccountId = @AccountId AND IsDeleted = 0 AND (@Search IS NULL OR CHARINDEX(@Search, Title) > 0) AND (ISNULL(@FavoritesOnly, 0) = 0 OR IsFavorite = 1);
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
    ELSE IF @ActionId = 9   -- rename the user's own chat
    BEGIN
        UPDATE AIAssistant.Conversation SET Title = @Title WHERE Id = @ConversationId AND UserId = @UserId AND AccountId = @AccountId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Affected;
    END
    ELSE IF @ActionId = 10  -- archive (remove from the history) the user's own chat; the text goes with the retention job
    BEGIN
        UPDATE AIAssistant.Conversation SET IsDeleted = 1 WHERE Id = @ConversationId AND UserId = @UserId AND AccountId = @AccountId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Affected;
    END
    ELSE IF @ActionId = 11  -- the thumbs of the user for an assistant answer of the user's own chat
    BEGIN
        DECLARE @OwnAnswer bit = CASE WHEN EXISTS (SELECT 1 FROM AIAssistant.ConversationMessage AS m INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId
                                                   WHERE m.Id = @MessageId AND m.Role = 2 AND c.UserId = @UserId AND c.AccountId = @AccountId AND c.IsDeleted = 0) THEN 1 ELSE 0 END;
        IF @OwnAnswer = 0
            SELECT CAST(0 AS int) AS Affected;
        ELSE IF @Rating = 0
        BEGIN
            DELETE FROM AIAssistant.MessageFeedback WHERE MessageId = @MessageId AND UserId = @UserId;
            SELECT CAST(1 AS int) AS Affected;
        END
        ELSE
        BEGIN
            UPDATE AIAssistant.MessageFeedback SET Rating = @Rating, Comment = CASE WHEN @Rating = 2 THEN @Title END, UpdatedAt = SYSUTCDATETIME() WHERE MessageId = @MessageId AND UserId = @UserId;
            IF @@ROWCOUNT = 0
                INSERT INTO AIAssistant.MessageFeedback (MessageId, UserId, Rating, Comment) VALUES (@MessageId, @UserId, @Rating, CASE WHEN @Rating = 2 THEN @Title END);
            SELECT CAST(1 AS int) AS Affected;
        END
    END
    ELSE IF @ActionId = 12  -- star or unstar the user's own chat
    BEGIN
        UPDATE AIAssistant.Conversation SET IsFavorite = ISNULL(@IsFavorite, 0) WHERE Id = @ConversationId AND UserId = @UserId AND AccountId = @AccountId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Affected;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- ======================================================================================================================================================
-- usp_Usage_Manage
-- ======================================================================================================================================================

-- AIAssistant.usp_Usage_Manage, step 19: the AI Usage page of the Acutis portal (menu feature 21). Safe to run more than once. Depends on 002, 003, 006, 010, 012.
-- Script 012 created this procedure; this script re-creates it (CREATE OR ALTER) with every action of 012 unchanged and two additions, so no applied script is edited:
--   * ActionId 5 (the usage list) also returns the account name and accepts two more filters: @ModelId and @Outcome (1 OK, 2 Error, 3 Blocked). The old callers pass neither, so
--     their result is the same as before (plus the AccountName and TenantType columns).
--   * ActionId 6 (new) = the usage summary of a date range, one row per account (set based, one GROUP BY), see below.
-- The usage row never holds chat text, so nothing here can return chat text.
--
-- @ActionId, in ascending order with no gaps: 1 = record one model call (DefaultNumber.One), 2 = RESERVED (Two; usage rows are never changed), 3 = RESERVED (Three; usage rows are
--   never deleted), 4 = get one request (Four), 5 = list the usage (Five): one page, newest first by default, then the total count (filters: account, user, key source, model,
--   outcome, from/to date; @DateTo is exclusive), 6 = usage summary (Six): one page of accounts with their requests, weighted tokens, input and output tokens, cost and the number of
--   requests with no cost (the model had no price row), searched by account name prefix, sorted by AccountName, Requests, WeightedTokens or Cost (default WeightedTokens, highest first),
--   then the total count of accounts, then ONE row with the totals of all matching accounts (not only the page). A request is counted for the account that made it.
-- Indexes used: IX_AssistantRequest_Account, IX_AssistantRequest_UserId and the new IX_AssistantRequest_CreatedAt (the date range of the summary and of an unfiltered list).

-- AIAssistant, token savings stage 4: SHOW THE SAVINGS in the usage report. Safe to run more than once. Depends on 006, 012, 019 (usp_Usage_Manage) and 029 (AssistantRequest.Source and SavedTokens).
-- Script 019 created the current usp_Usage_Manage; this script re-creates it (CREATE OR ALTER) with every action of 019 unchanged except the two below, so no applied script is edited. Every new column is
-- APPENDED after the old columns (an old caller that reads by name or position is not affected):
--   * ActionId 5 (the usage list): two columns appended to each row: Source (1 a model call, 2 answered from the FAQ) and SavedTokens (the model tokens a FAQ answer is estimated to have saved; 0 for a model
--     call). A FAQ row has no key, provider or model and shows no tokens.
--   * ActionId 6 (the usage summary per account, and its totals row): five columns appended to every account row and to the totals row:
--       FaqAnswerCount    the requests answered from the FAQ (Source = 2) in the range,
--       SavedTokens       the sum of SavedTokens (the estimated model tokens those answers saved),
--       CacheReadTokens   the sum of the tokens read from the provider cache, CacheWriteTokens the sum of the tokens written to it,
--       CacheHitRatio     CacheReadTokens / NULLIF(InputTokens + CacheReadTokens + CacheWriteTokens, 0), computed in SQL as decimal(9, 4) between 0 and 1 (NULL when no input was sent, so no division by
--                         zero); the totals row computes it from the summed tokens, not as an average of the account ratios.
--     One change of an existing column: UnpricedRequests now counts only the MODEL calls without a price (Source = 1). A FAQ answer has no model and no cost by design, so counting it as "unpriced" (what
--     script 019 did once script 029 existed) made a customer with FAQ answers look as if a price were missing. Requests still counts every request, FAQ answers included.
-- The summary is still ONE GROUP BY over the date range. To keep it a covering range seek, the existing index IX_AssistantRequest_CreatedAt (script 019) is widened with the new columns
-- (CREATE INDEX ... WITH (DROP_EXISTING = ON), only when it does not hold SavedTokens yet; a plain CREATE INDEX when it does not exist).
-- @ActionId, in ascending order with no gaps: 1 = record one model call (One), 2 = RESERVED (Two), 3 = RESERVED (Three), 4 = get one request (Four), 5 = usage list (Five), 6 = usage summary (Six).
-- Indexes used: IX_AssistantRequest_Account, IX_AssistantRequest_UserId and IX_AssistantRequest_CreatedAt (the date range of the summary and of an unfiltered list). Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.

-- AIAssistant, step 56: NO MODEL PRICES (owner decision 2026-12-09: "I don't want the model pricing"). Safe to run more than once. Depends on 006, 022, 024, 036, 041, 052.
-- Scripts 036 and 052 created the current text of AIAssistant.usp_Usage_Manage and AIAssistant.usp_Model_Manage; this script re-creates both (CREATE OR ALTER) so no applied script is edited.
-- NOTHING in the chat, the usage or the access path needs a price row any more. The table AIAssistant.ModelPrice, its procedure AIAssistant.usp_ModelPrice_Manage (script 023) and the column AssistantRequest.Cost STAY in the database
-- untouched (old rows, no data loss); the API no longer calls usp_ModelPrice_Manage and no code reads a price. TOKEN WEIGHTS (script 024, usp_TokenWeight_Manage) stay: they decide how many limit tokens one real token costs and
-- do not need a price.
-- usp_Usage_Manage @ActionId, in ascending order with no gaps: 1 = record one model call (One: CHANGED: the weighted tokens come from AIAssistant.TokenWeight as before; NO price is read and AssistantRequest.Cost is stored NULL; the key's
--   token limit is debited through usp_TokenBudget_Manage ActionId 6 in the same transaction; the first result row is RequestId and WeightedTokens (the Cost column is gone), the second the debited budgets), 2 = RESERVED (Two), 3 = RESERVED
--   (Three), 4 = get one request (Four: the Cost column is gone), 5 = usage list (Five: CHANGED: the Cost column is gone; everything else, Source and SavedTokens included, unchanged), 6 = usage summary per account and its totals (Six:
--   CHANGED: Cost and UnpricedRequests are gone from the account rows and from the totals row; Requests, WeightedTokens, InputTokens, OutputTokens, FaqAnswerCount, SavedTokens, CacheReadTokens, CacheWriteTokens and CacheHitRatio are
--   unchanged; a sort by Cost is no longer a sort column and falls back to the default order, weighted tokens highest first).
-- usp_Model_Manage @ActionId (script 052 unchanged except 5): 1 add a model, 2 update a model, 3 and 4 RESERVED, 5 = list the models of @ProviderId, every provider when NULL (CHANGED: the HasPrice column is gone; no price table is read),
--   6 = the picker of active models (unchanged).
-- Indexes used: IX_AssistantRequest_Account, IX_AssistantRequest_UserId, IX_AssistantRequest_CreatedAt, IX_Model_ProviderId, UX_Model_Provider_ModelCode.
GO
CREATE OR ALTER PROCEDURE AIAssistant.usp_Usage_Manage
    @ActionId         int,
    @RequestId        bigint        = NULL,
    @ConversationId   bigint        = NULL,
    @AccountId        int           = NULL,
    @UserId           int           = NULL,
    @DioceseId        int           = NULL,
    @ParishId         int           = NULL,
    @CredentialId     int           = NULL,
    @KeySource        tinyint       = NULL,
    @ProviderId       int           = NULL,
    @ModelId          int           = NULL,
    @InputTokens      bigint        = NULL,
    @OutputTokens     bigint        = NULL,
    @CacheReadTokens  bigint        = NULL,
    @CacheWriteTokens bigint        = NULL,
    @LatencyMs        int           = NULL,
    @Outcome          tinyint       = NULL,
    @ErrorCode        nvarchar(50)  = NULL,
    @IsEstimated      bit           = NULL,
    @DateFrom         datetime2     = NULL,
    @DateTo           datetime2     = NULL,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @Search           nvarchar(100) = NULL,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- record one model call
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @In bigint = ISNULL(@InputTokens, 0), @Out bigint = ISNULL(@OutputTokens, 0), @CacheRead bigint = ISNULL(@CacheReadTokens, 0), @CacheWrite bigint = ISNULL(@CacheWriteTokens, 0);
            DECLARE @WIn decimal(9, 4), @WOut decimal(9, 4), @WCw decimal(9, 4), @WCr decimal(9, 4);
            SELECT TOP (1) @WIn = InputWeight, @WOut = OutputWeight, @WCw = CacheWriteWeight, @WCr = CacheReadWeight
            FROM AIAssistant.TokenWeight WHERE ModelId = @ModelId OR ModelId IS NULL ORDER BY CASE WHEN ModelId IS NULL THEN 1 ELSE 0 END;
            DECLARE @Weighted bigint = CAST(CEILING(@In * ISNULL(@WIn, 1) + @Out * ISNULL(@WOut, 1) + @CacheWrite * ISNULL(@WCw, 1) + @CacheRead * ISNULL(@WCr, 0.1)) AS bigint);

            INSERT INTO AIAssistant.AssistantRequest (ConversationId, AccountId, UserId, CredentialId, KeySource, IsBillable, ProviderId, ModelId, InputTokens, OutputTokens,
                                                      CacheReadTokens, CacheWriteTokens, WeightedTokens, LatencyMs, Outcome, ErrorCode, IsEstimated)
            VALUES (@ConversationId, @AccountId, @UserId, @CredentialId, @KeySource, CASE WHEN @KeySource = 1 THEN 1 ELSE 0 END, @ProviderId, @ModelId, @In, @Out, @CacheRead, @CacheWrite,
                    @Weighted, @LatencyMs, @Outcome, @ErrorCode, ISNULL(@IsEstimated, 0));
            DECLARE @NewId bigint = CAST(SCOPE_IDENTITY() AS bigint);

            DECLARE @Debited TABLE (BudgetId int NOT NULL, ScopeType tinyint NOT NULL, BalanceTokens bigint NOT NULL, PeriodGrantedTokens bigint NOT NULL, WarnAtPercent tinyint NOT NULL);
            IF @Weighted > 0 AND @CredentialId IS NOT NULL
                INSERT INTO @Debited (BudgetId, ScopeType, BalanceTokens, PeriodGrantedTokens, WarnAtPercent)
                EXEC AIAssistant.usp_TokenBudget_Manage @ActionId = 6, @DioceseId = @DioceseId, @ParishId = @ParishId, @CredentialId = @CredentialId, @KeySource = @KeySource,
                                                        @WeightedTokens = @Weighted, @RequestId = @NewId;
            COMMIT TRANSACTION;

            SELECT @NewId AS RequestId, @Weighted AS WeightedTokens;
            SELECT BudgetId, ScopeType, BalanceTokens, PeriodGrantedTokens, WarnAtPercent FROM @Debited ORDER BY ScopeType, BudgetId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- reserved
        THROW 50003, 'Usage rows are never changed; ActionId 2 is reserved.', 1;
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'Usage rows are never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- get one request
        SELECT r.Id, r.ConversationId, r.AccountId, r.UserId, r.CredentialId, r.KeySource, r.IsBillable, r.ProviderId, r.ModelId, r.InputTokens, r.OutputTokens, r.CacheReadTokens,
               r.CacheWriteTokens, r.WeightedTokens, r.LatencyMs, r.Outcome, r.ErrorCode, r.IsEstimated, r.CreatedAt
        FROM AIAssistant.AssistantRequest AS r WHERE r.Id = @RequestId;
    ELSE IF @ActionId = 5   -- usage list: one page, then the total count
    BEGIN
        -- page the keys first, then join the names of the rows of the page only (a deep page must not join every skipped row)
        ;WITH Page AS
        (
            SELECT r.Id, r.WeightedTokens, r.CreatedAt
            FROM AIAssistant.AssistantRequest AS r
            WHERE (@AccountId IS NULL OR r.AccountId = @AccountId) AND (@UserId IS NULL OR r.UserId = @UserId) AND (@KeySource IS NULL OR r.KeySource = @KeySource)
              AND (@ModelId IS NULL OR r.ModelId = @ModelId) AND (@Outcome IS NULL OR r.Outcome = @Outcome)
              AND (@DateFrom IS NULL OR r.CreatedAt >= @DateFrom) AND (@DateTo IS NULL OR r.CreatedAt < @DateTo)
            ORDER BY CASE WHEN @SortBy = N'WeightedTokens' AND @SortDescending = 1 THEN r.WeightedTokens END DESC,
                     CASE WHEN @SortBy = N'WeightedTokens' AND @SortDescending = 0 THEN r.WeightedTokens END ASC,
                     CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 0 THEN r.CreatedAt END ASC,
                     CASE WHEN ISNULL(@SortBy, N'CreatedAt') = N'CreatedAt' AND @SortDescending = 1 THEN r.CreatedAt END DESC,
                     r.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT r.Id, r.AccountId, ISNULL(ap.Name, ad.Name) AS AccountName, a.TenantType, r.UserId, LTRIM(CONCAT(u.FirstName, N' ', u.LastName)) AS UserName, r.KeySource, r.IsBillable,
               pr.Name AS ProviderName, m.ModelCode, r.InputTokens, r.OutputTokens, r.CacheReadTokens, r.CacheWriteTokens, r.WeightedTokens, r.Outcome, r.ErrorCode, r.IsEstimated, r.CreatedAt, r.Source, r.SavedTokens
        FROM Page AS pg
        INNER JOIN AIAssistant.AssistantRequest AS r ON r.Id = pg.Id
        LEFT JOIN AIAssistant.TenantAiAccount AS a ON a.Id = r.AccountId
        LEFT JOIN dbo.Diocese AS ad ON ad.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        LEFT JOIN AIAssistant.Provider AS pr ON pr.Id = r.ProviderId
        LEFT JOIN AIAssistant.Model AS m ON m.Id = r.ModelId
        ORDER BY CASE WHEN @SortBy = N'WeightedTokens' AND @SortDescending = 1 THEN pg.WeightedTokens END DESC,
                 CASE WHEN @SortBy = N'WeightedTokens' AND @SortDescending = 0 THEN pg.WeightedTokens END ASC,
                 CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 0 THEN pg.CreatedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, N'CreatedAt') = N'CreatedAt' AND @SortDescending = 1 THEN pg.CreatedAt END DESC,
                 pg.Id DESC
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.AssistantRequest AS r
        WHERE (@AccountId IS NULL OR r.AccountId = @AccountId) AND (@UserId IS NULL OR r.UserId = @UserId) AND (@KeySource IS NULL OR r.KeySource = @KeySource)
          AND (@ModelId IS NULL OR r.ModelId = @ModelId) AND (@Outcome IS NULL OR r.Outcome = @Outcome)
          AND (@DateFrom IS NULL OR r.CreatedAt >= @DateFrom) AND (@DateTo IS NULL OR r.CreatedAt < @DateTo)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- usage summary per account for a date range
    BEGIN
        DECLARE @Agg TABLE (AccountId int NOT NULL PRIMARY KEY, TenantType tinyint NULL, AccountName nvarchar(500) NULL, Requests bigint NOT NULL, WeightedTokens bigint NOT NULL,
                            InputTokens bigint NOT NULL, OutputTokens bigint NOT NULL,
                            FaqAnswerCount bigint NOT NULL, SavedTokens bigint NOT NULL, CacheReadTokens bigint NOT NULL, CacheWriteTokens bigint NOT NULL);

        INSERT INTO @Agg (AccountId, TenantType, AccountName, Requests, WeightedTokens, InputTokens, OutputTokens, FaqAnswerCount, SavedTokens, CacheReadTokens, CacheWriteTokens)
        SELECT t.AccountId, a.TenantType, ISNULL(ap.Name, ad.Name), t.Requests, t.WeightedTokens, t.InputTokens, t.OutputTokens, t.FaqAnswerCount, t.SavedTokens, t.CacheReadTokens, t.CacheWriteTokens
        FROM (SELECT r.AccountId, COUNT_BIG(1) AS Requests, SUM(r.WeightedTokens) AS WeightedTokens, SUM(r.InputTokens) AS InputTokens, SUM(r.OutputTokens) AS OutputTokens,
                     SUM(CASE WHEN r.Source = 2 THEN CAST(1 AS bigint) ELSE CAST(0 AS bigint) END) AS FaqAnswerCount, SUM(r.SavedTokens) AS SavedTokens,
                     SUM(r.CacheReadTokens) AS CacheReadTokens, SUM(r.CacheWriteTokens) AS CacheWriteTokens
              FROM AIAssistant.AssistantRequest AS r
              WHERE (@DateFrom IS NULL OR r.CreatedAt >= @DateFrom) AND (@DateTo IS NULL OR r.CreatedAt < @DateTo)
              GROUP BY r.AccountId) AS t
        LEFT JOIN AIAssistant.TenantAiAccount AS a ON a.Id = t.AccountId
        LEFT JOIN dbo.Diocese AS ad ON ad.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
        WHERE @Search IS NULL OR ISNULL(ap.Name, ad.Name) LIKE @Search + N'%';

        -- an unknown or missing sort column (the retired Cost included) falls back to the default order: weighted tokens, highest first
        DECLARE @Col nvarchar(50) = CASE WHEN @SortBy IN (N'AccountName', N'Requests', N'WeightedTokens') THEN @SortBy ELSE N'WeightedTokens' END;
        DECLARE @Desc bit = CASE WHEN @SortBy IN (N'AccountName', N'Requests', N'WeightedTokens') THEN @SortDescending ELSE 1 END;

        SELECT g.AccountId, g.TenantType, g.AccountName, g.Requests, g.WeightedTokens, g.InputTokens, g.OutputTokens,
               g.FaqAnswerCount, g.SavedTokens, g.CacheReadTokens, g.CacheWriteTokens,
               CAST(CAST(g.CacheReadTokens AS decimal(28, 6)) / NULLIF(g.InputTokens + g.CacheReadTokens + g.CacheWriteTokens, 0) AS decimal(9, 4)) AS CacheHitRatio
        FROM @Agg AS g
        ORDER BY CASE WHEN @Col = N'AccountName' AND @Desc = 1 THEN g.AccountName END DESC,
                 CASE WHEN @Col = N'AccountName' AND @Desc = 0 THEN g.AccountName END ASC,
                 CASE WHEN @Col = N'Requests' AND @Desc = 1 THEN g.Requests END DESC,
                 CASE WHEN @Col = N'Requests' AND @Desc = 0 THEN g.Requests END ASC,
                 CASE WHEN @Col = N'WeightedTokens' AND @Desc = 1 THEN g.WeightedTokens END DESC,
                 CASE WHEN @Col = N'WeightedTokens' AND @Desc = 0 THEN g.WeightedTokens END ASC,
                 g.AccountId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Agg;

        SELECT t.Requests, t.WeightedTokens, t.InputTokens, t.OutputTokens, t.FaqAnswerCount, t.SavedTokens, t.CacheReadTokens, t.CacheWriteTokens,
               CAST(CAST(t.CacheReadTokens AS decimal(28, 6)) / NULLIF(t.InputTokens + t.CacheReadTokens + t.CacheWriteTokens, 0) AS decimal(9, 4)) AS CacheHitRatio
        FROM (SELECT ISNULL(SUM(g.Requests), 0) AS Requests, ISNULL(SUM(g.WeightedTokens), 0) AS WeightedTokens, ISNULL(SUM(g.InputTokens), 0) AS InputTokens,
                     ISNULL(SUM(g.OutputTokens), 0) AS OutputTokens, ISNULL(SUM(g.FaqAnswerCount), 0) AS FaqAnswerCount,
                     ISNULL(SUM(g.SavedTokens), 0) AS SavedTokens, ISNULL(SUM(g.CacheReadTokens), 0) AS CacheReadTokens, ISNULL(SUM(g.CacheWriteTokens), 0) AS CacheWriteTokens
              FROM @Agg AS g) AS t;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
