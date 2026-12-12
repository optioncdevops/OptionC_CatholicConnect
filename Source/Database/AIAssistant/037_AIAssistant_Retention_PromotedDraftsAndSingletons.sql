-- AIAssistant, token savings review fixes (stage 5b): two new retention actions, one setting and the indexes of the single-ask purge. Safe to run more than once. Depends on 025, 029 and 033.
-- Script 033 is not edited (its procedure is re-created here as CREATE OR ALTER): ActionIds 1 to 4 are exactly as in script 033, ActionId 3 stays reserved. The batch rules of script 025 apply (batch
-- size 100 to 10,000, most batches 1 to 10,000, one statement per batch).
--
-- @ActionId, in ascending order with no gaps: 1 = remove the TEXT of old chats (DefaultNumber.One), 2 = remove old history rows (Two), 3 = RESERVED (Three; usage and ledger rows are never purged),
--   4 = clear the SAMPLES of the question statistics (Four, script 033),
--   5 = NEW (Five): clear the CHAT-DERIVED TEXT of the Draft FAQ entries that were made by a promote (QuestionStat.PromotedFaqId points at them) and never edited since: Status 1 (Draft), UpdatedAt IS NULL
--       (UpdatedAt is written by every save, every status change, so a staff edit or an activate takes the entry out of this step) and CreatedAt older than ChatTextRetentionDays (the same setting and
--       clamp, 7 to 365, default 90, as ActionId 1). The answer is set to the empty text and the phrases of the entry are deleted; the ENTRY SHELL stays (its question text, key, scope, id and the link
--       from the statistic). A Draft with no answer cannot be activated (usp_Faq_Manage ActionId 6 answers -2 and the table check CK_FaqEntry_ActiveHasAnswer), so a forgotten promote never serves text
--       nobody reviewed; staff who still want it write the answer again (an update rebuilds the phrases). One row: DraftsCleared, RetentionDays.
--   6 = NEW (Six): DELETE the question statistic rows that were asked ONCE (AskCount = 1), hold no sample (SampleSetAt IS NULL), were not promoted (PromotedFaqId IS NULL) and not dismissed
--       (IsDismissed = 0) and whose LastAskedAt is older than the setting QuestionStatSingletonPurgeDays (default 365, clamped 30 to 3650; a row of AIAssistant.Setting, seeded below). One-off
--       questions are the bulk of the table and carry no value once they are old; this bounds its growth. One row: RowsDeleted, RetentionDays.
-- Indexes used: IX_QuestionStat_SampleSetAt (ActionId 4), IX_QuestionStat_PromotedFaqId, PK_FaqEntry and UX_FaqPhrase_Faq_Key (ActionId 5), IX_QuestionStat_Singleton (ActionId 6, created below).
-- Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'AIAssistant.QuestionStat', N'U') IS NULL OR OBJECT_ID(N'AIAssistant.FaqEntry', N'U') IS NULL
    THROW 50010, N'Script 029 (QuestionStat, FaqEntry) must be applied before script 037.', 1;
GO

-- the period of the single-ask purge (a row of Setting, like ChatTextRetentionDays); existing rows are never overwritten
IF NOT EXISTS (SELECT 1 FROM AIAssistant.Setting WHERE SettingKey = N'QuestionStatSingletonPurgeDays')
    INSERT INTO AIAssistant.Setting (SettingKey, SettingValue, Description)
    VALUES (N'QuestionStatSingletonPurgeDays', N'365', N'Days a question that was asked once, holds no sample and was never promoted or dismissed is kept in the question statistics (30 to 3650).');
GO

-- the rows ActionId 6 deletes: the predicate is written exactly as the procedure writes it, so the optimizer reads only these rows, oldest first (a row leaves the index when it is asked a second time)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_QuestionStat_Singleton' AND object_id = OBJECT_ID(N'AIAssistant.QuestionStat'))
    CREATE INDEX IX_QuestionStat_Singleton ON AIAssistant.QuestionStat (LastAskedAt) WHERE AskCount = 1 AND SampleSetAt IS NULL AND PromotedFaqId IS NULL AND IsDismissed = 0;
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
    ELSE IF @ActionId = 5   -- clear the answer and the phrases of the unedited Draft FAQ entries made from a top question
    BEGIN
        DECLARE @DraftDays int = ISNULL(TRY_CAST((SELECT s.SettingValue FROM AIAssistant.Setting AS s WHERE s.SettingKey = N'ChatTextRetentionDays') AS int), 90);
        SET @DraftDays = CASE WHEN @DraftDays < 7 THEN 7 WHEN @DraftDays > 365 THEN 365 ELSE @DraftDays END;
        DECLARE @DraftCutoff datetime2 = DATEADD(DAY, -@DraftDays, SYSUTCDATETIME());
        DECLARE @DraftsCleared bigint = 0;
        DECLARE @DraftIds TABLE (Id int NOT NULL PRIMARY KEY);

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;
                DELETE FROM @DraftIds;
                -- the promoted rows are few (a staff click each): they are found through IX_QuestionStat_PromotedFaqId, then the entry by its primary key
                INSERT INTO @DraftIds (Id)
                SELECT TOP (@BatchSize) e.Id
                FROM AIAssistant.QuestionStat AS s
                INNER JOIN AIAssistant.FaqEntry AS e ON e.Id = s.PromotedFaqId
                WHERE s.PromotedFaqId IS NOT NULL AND e.Status = 1 AND e.UpdatedAt IS NULL AND e.CreatedAt < @DraftCutoff
                  AND (LEN(e.AnswerText) > 0 OR EXISTS (SELECT 1 FROM AIAssistant.FaqPhrase AS p WHERE p.FaqId = e.Id))
                ORDER BY e.Id;
                SET @Rows = @@ROWCOUNT;
                UPDATE e SET AnswerText = N'' FROM AIAssistant.FaqEntry AS e INNER JOIN @DraftIds AS d ON d.Id = e.Id;
                DELETE p FROM AIAssistant.FaqPhrase AS p INNER JOIN @DraftIds AS d ON d.Id = p.FaqId;
                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                THROW;
            END CATCH;
            SET @DraftsCleared += @Rows; SET @Batches += 1;
        END;

        SELECT @DraftsCleared AS DraftsCleared, @DraftDays AS RetentionDays;
    END
    ELSE IF @ActionId = 6   -- delete the single-ask question statistics that hold no sample
    BEGIN
        DECLARE @SingletonDays int = ISNULL(TRY_CAST((SELECT s.SettingValue FROM AIAssistant.Setting AS s WHERE s.SettingKey = N'QuestionStatSingletonPurgeDays') AS int), 365);
        SET @SingletonDays = CASE WHEN @SingletonDays < 30 THEN 30 WHEN @SingletonDays > 3650 THEN 3650 ELSE @SingletonDays END;
        DECLARE @SingletonCutoff datetime2 = DATEADD(DAY, -@SingletonDays, SYSUTCDATETIME());
        DECLARE @SingletonsDeleted bigint = 0;

        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            -- the predicate is the one of the filtered index IX_QuestionStat_Singleton, so a batch reads only the rows that qualify, oldest first
            DELETE TOP (@BatchSize) FROM AIAssistant.QuestionStat WHERE AskCount = 1 AND SampleSetAt IS NULL AND PromotedFaqId IS NULL AND IsDismissed = 0 AND LastAskedAt < @SingletonCutoff;
            SET @Rows = @@ROWCOUNT; SET @SingletonsDeleted += @Rows; SET @Batches += 1;
        END;

        SELECT @SingletonsDeleted AS RowsDeleted, @SingletonDays AS RetentionDays;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
