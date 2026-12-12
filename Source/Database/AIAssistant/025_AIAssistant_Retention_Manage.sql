-- AIAssistant.usp_Retention_Manage: the daily housekeeping of the AI Integration data (design decisions on retention). Safe to run more than once. Depends on 001, 003, 004, 006.
-- It is called once a day by the retention job of the AIAssistant API (AIRetentionHostedService) and removes only data that is past its retention. Every delete is a TOP (@BatchSize)
-- batch in its own statement (a short lock each, no long transaction); a run does at most @MaxBatches batches per step and the next day's run carries on.
-- What is kept: the usage rows (AssistantRequest) and the ledger (TokenLedger) are NEVER purged by this procedure: the ledger rows reconcile to the balance of a budget and the usage
-- rows are the billing evidence. Key events, account events and configuration audit rows are removed only when they are older than UsageRetentionYears.
--
-- @ActionId, in ascending order with no gaps: 1 = remove the TEXT of old chats (DefaultNumber.One): the messages older than the setting ChatTextRetentionDays (default 90, clamped to 7
--   to 365); then the title of every conversation whose last message is older than that (a title is chat text); then the conversations that have no message left AND no usage row (a
--   conversation that a usage row points to stays as an empty shell, so the usage history is intact); one row: MessagesDeleted, TitlesCleared, ConversationsDeleted, RetentionDays,
--   2 = remove old history rows (Two): ApiCredentialEvent, TenantAiAccountEvent and ConfigAuditLog rows older than the setting UsageRetentionYears (default 7, clamped to 1 to 50, so a
--   mistyped setting can never purge recent history); a row that is younger than that is never touched; one row: KeyEventsDeleted, AccountEventsDeleted, AuditRowsDeleted, RetentionYears,
--   3 = RESERVED (Three; usage and ledger rows are never purged: the action ends in THROW).
-- @BatchSize is clamped to 100 to 10000 (default 1000) and @MaxBatches to 1 to 10000 (default 1000). The procedure takes no user: it is the system's own job and writes no audit row.
-- Indexes used: IX_ConversationMessage_CreatedAt, IX_Conversation_LastMessageAt (created here), IX_AssistantRequest_ConversationId (created here, for the "no usage row" check),
-- and the primary keys of the history tables (their rows are in the same order as their dates, so a batch stops at its first TOP (@BatchSize) matches).
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Conversation_LastMessageAt' AND object_id = OBJECT_ID(N'AIAssistant.Conversation'))
    CREATE INDEX IX_Conversation_LastMessageAt ON AIAssistant.Conversation (LastMessageAt) INCLUDE (Title);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AssistantRequest_ConversationId' AND object_id = OBJECT_ID(N'AIAssistant.AssistantRequest'))
    CREATE INDEX IX_AssistantRequest_ConversationId ON AIAssistant.AssistantRequest (ConversationId) WHERE ConversationId IS NOT NULL;
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Retention_Manage
    @ActionId   int,
    @BatchSize  int = 1000,
    @MaxBatches int = 1000
AS
BEGIN
    SET NOCOUNT ON;

    SET @BatchSize = CASE WHEN @BatchSize < 100 THEN 100 WHEN @BatchSize > 10000 THEN 10000 ELSE @BatchSize END;
    SET @MaxBatches = CASE WHEN @MaxBatches < 1 THEN 1 WHEN @MaxBatches > 10000 THEN 10000 ELSE @MaxBatches END;

    DECLARE @Batches int, @Rows int;

    IF @ActionId = 1        -- remove the text of old chats
    BEGIN
        DECLARE @Days int = ISNULL(TRY_CAST((SELECT s.SettingValue FROM AIAssistant.Setting AS s WHERE s.SettingKey = N'ChatTextRetentionDays') AS int), 90);
        SET @Days = CASE WHEN @Days < 7 THEN 7 WHEN @Days > 365 THEN 365 ELSE @Days END;
        DECLARE @ChatCutoff datetime2 = DATEADD(DAY, -@Days, SYSUTCDATETIME());
        DECLARE @MessagesDeleted bigint = 0, @TitlesCleared bigint = 0, @ConversationsDeleted bigint = 0;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) FROM AIAssistant.ConversationMessage WHERE CreatedAt < @ChatCutoff;
            SET @Rows = @@ROWCOUNT; SET @MessagesDeleted += @Rows; SET @Batches += 1;
        END;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            UPDATE TOP (@BatchSize) AIAssistant.Conversation SET Title = NULL WHERE LastMessageAt < @ChatCutoff AND Title IS NOT NULL;
            SET @Rows = @@ROWCOUNT; SET @TitlesCleared += @Rows; SET @Batches += 1;
        END;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) c FROM AIAssistant.Conversation AS c
            WHERE c.LastMessageAt < @ChatCutoff
              AND NOT EXISTS (SELECT 1 FROM AIAssistant.ConversationMessage AS m WHERE m.ConversationId = c.Id)
              AND NOT EXISTS (SELECT 1 FROM AIAssistant.AssistantRequest AS r WHERE r.ConversationId = c.Id);
            SET @Rows = @@ROWCOUNT; SET @ConversationsDeleted += @Rows; SET @Batches += 1;
        END;

        SELECT @MessagesDeleted AS MessagesDeleted, @TitlesCleared AS TitlesCleared, @ConversationsDeleted AS ConversationsDeleted, @Days AS RetentionDays;
    END
    ELSE IF @ActionId = 2   -- remove old history rows
    BEGIN
        DECLARE @Years int = ISNULL(TRY_CAST((SELECT s.SettingValue FROM AIAssistant.Setting AS s WHERE s.SettingKey = N'UsageRetentionYears') AS int), 7);
        SET @Years = CASE WHEN @Years < 1 THEN 1 WHEN @Years > 50 THEN 50 ELSE @Years END;
        DECLARE @HistoryCutoff datetime2 = DATEADD(YEAR, -@Years, SYSUTCDATETIME());
        DECLARE @KeyEventsDeleted bigint = 0, @AccountEventsDeleted bigint = 0, @AuditRowsDeleted bigint = 0;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) FROM AIAssistant.ApiCredentialEvent WHERE ChangedAt < @HistoryCutoff;
            SET @Rows = @@ROWCOUNT; SET @KeyEventsDeleted += @Rows; SET @Batches += 1;
        END;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) FROM AIAssistant.TenantAiAccountEvent WHERE ChangedAt < @HistoryCutoff;
            SET @Rows = @@ROWCOUNT; SET @AccountEventsDeleted += @Rows; SET @Batches += 1;
        END;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) FROM AIAssistant.ConfigAuditLog WHERE ChangedAt < @HistoryCutoff;
            SET @Rows = @@ROWCOUNT; SET @AuditRowsDeleted += @Rows; SET @Batches += 1;
        END;

        SELECT @KeyEventsDeleted AS KeyEventsDeleted, @AccountEventsDeleted AS AccountEventsDeleted, @AuditRowsDeleted AS AuditRowsDeleted, @Years AS RetentionYears;
    END
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'Usage and ledger rows are never purged; ActionId 3 is reserved.', 1;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
