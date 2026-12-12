-- AIAssistant.usp_Retention_Manage re-created (CREATE OR ALTER) with the new ActionId 4: the question statistics samples. Safe to run more than once. Depends on 025 and 029.
-- Script 025 is not edited (it is applied); ActionIds 1, 2 and 3 are exactly as in script 025. The header of script 025 holds the rules of the procedure (batches, clamps, what is kept).
--
-- @ActionId, in ascending order with no gaps: 1 = remove the TEXT of old chats (DefaultNumber.One), 2 = remove old history rows (Two), 3 = RESERVED (Three; usage and ledger rows are never purged),
--   4 = clear the SAMPLES of the question statistics (Four): the sample question, the sample answer and the keywords of every AIAssistant.QuestionStat row whose sample was written more than
--   ChatTextRetentionDays ago (the same setting and clamp, 7 to 365, default 90, as ActionId 1: a sample is chat-derived text), in TOP (@BatchSize) batches of one statement each. The COUNTS, the
--   key, the dates and the link to a promoted FAQ entry stay: a statistic row is never deleted, only its text is. One row: SamplesCleared, RetentionDays.
-- Indexes used (ActionId 4): IX_QuestionStat_SampleSetAt (script 029, filtered on SampleSetAt IS NOT NULL: a batch reads only rows that still hold a sample).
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
    ELSE IF @ActionId = 4   -- clear the samples of the question statistics
    BEGIN
        DECLARE @SampleDays int = ISNULL(TRY_CAST((SELECT s.SettingValue FROM AIAssistant.Setting AS s WHERE s.SettingKey = N'ChatTextRetentionDays') AS int), 90);
        SET @SampleDays = CASE WHEN @SampleDays < 7 THEN 7 WHEN @SampleDays > 365 THEN 365 ELSE @SampleDays END;
        DECLARE @SampleCutoff datetime2 = DATEADD(DAY, -@SampleDays, SYSUTCDATETIME());
        DECLARE @SamplesCleared bigint = 0;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            UPDATE TOP (@BatchSize) AIAssistant.QuestionStat SET SampleQuestion = NULL, SampleAnswer = NULL, SampleTokenSet = NULL, SampleSetAt = NULL WHERE SampleSetAt IS NOT NULL AND SampleSetAt < @SampleCutoff;
            SET @Rows = @@ROWCOUNT; SET @SamplesCleared += @Rows; SET @Batches += 1;
        END;

        SELECT @SamplesCleared AS SamplesCleared, @SampleDays AS RetentionDays;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
