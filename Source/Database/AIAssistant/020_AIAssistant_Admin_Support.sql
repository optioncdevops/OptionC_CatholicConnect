-- AIAssistant script 020: settings of the AI Settings page, the daily retention job and the staff right check.
-- usp_SettingOverride_Manage, usp_Retention_Manage (called daily by the API), usp_StaffAccess_Check.
-- Depends on: 001, 006, 009, 004, 003 and ParishAcutis.UserDetails / ModuleRight.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ======================================================================================================================================================
-- usp_SettingOverride_Manage
-- ======================================================================================================================================================

-- AI Settings (owner request 2026-12-10): the tuning values of the AI chat (the AIChat and AIRetention sections of appsettings) can be kept in the database, common to every provider and key.
--   AIAssistant.SettingOverride      ONLY the settings a staff user changed: one row per setting Code (the property name of the settings class), Value as text. A setting with no row uses the
--                                    appsettings value, else the code default (precedence: database > appsettings > code default). Removing the row is "Reset To Default".
--   AIAssistant.usp_SettingOverride_Manage   the page's procedure (see the ActionIds below).
--   27 AI Settings   /ai-settings   the staff page (Acutis menu row, child of group 19, Settings icon, sort order 8; AIAssistantFeature.Settings in the API).
-- The table is NEW and is not AIAssistant.Setting: that table (script 001) holds the platform values the SQL procedures read (MinReserveTokens, ChatTextRetentionDays, ...) and is unchanged.
-- The code of a setting is validated by the API against its catalog (type, range, unknown code); this script stores what it is given. The three security pins of AIChat (AllowedProviderHosts,
-- AllowedReplyHosts, AnthropicBaseUrl) are never stored here: the API refuses them as unknown codes.
-- Id 27 is free in every script of Source/Database (the highest ParishAcutis.ModuleFeature id in use is 26, script 030). Child is Kind 2 under group 19 (script 013); right: Read/Write for role 1
-- Acutis Admin only, like scripts 013, 027 and 030 (every other role gets a right on the User Rights page). The icon Settings exists in the shared menu map of the frontend (navIcons.ts).
-- Guard: if id 27 already holds a different menu (another route), the script stops with an error and changes nothing.
-- Depends on 001 (schema, ConfigVersion, ConfigAuditLog) and 013 (the group). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
GO

-- AIAssistant.usp_SettingOverride_Manage: the overrides of the AI Settings page (menu feature 27).
-- @ActionId, in ascending order with no gaps:
--   1 = the overrides (DefaultNumber.One): Code, Value, UpdatedAt of every stored row by Code; bounded (one row per catalog setting at most), so it returns the whole list. Read by the page and by the
--       service's refresh every 30 seconds.
--   2 = save a set (Two): @SettingsJson is a JSON array of {"code": "...", "value": "..."} (text values); every item is added or changed (upsert) in ONE transaction, a before/after ConfigAuditLog row
--       is written for each changed code and ConfigVersion is bumped once; returns one row RowsAffected = the number of codes saved. A value that is not valid JSON, an item with no code or no
--       value, a code over 60 or a value over 1000 characters, or a duplicate code makes the whole call fail (THROW) and nothing is saved. The API validates the codes and values before it calls this.
--   3 = reset one (Three): @Code is removed (the setting uses the appsettings value again); returns RowsAffected 1 or 0 (it had no row).
--   4 = reset all (Four): every row is removed; returns RowsAffected = the rows removed.
-- Any other value THROWs. @UserId is the signed-in staff user (the repository passes UserContextData.UserId).
-- Indexes used: PK_SettingOverride (the whole table is read: at most one row per catalog setting).
CREATE OR ALTER PROCEDURE AIAssistant.usp_SettingOverride_Manage
    @ActionId     int,
    @Code         varchar(60)    = NULL,
    @SettingsJson nvarchar(max)  = NULL,
    @UserId       int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- the overrides (the whole list)
        SELECT o.Code, o.Value, o.UpdatedAt FROM AIAssistant.SettingOverride AS o ORDER BY o.Code;
    ELSE IF @ActionId = 2   -- save a set in one transaction
    BEGIN
        BEGIN TRY
            IF @SettingsJson IS NULL OR ISJSON(@SettingsJson) <> 1
                THROW 50002, 'SettingsJson must be a JSON array of code and value items.', 1;

            -- read wide first: OPENJSON would cut a longer text to the column size without an error
            DECLARE @Raw TABLE (Code nvarchar(200) NULL, Value nvarchar(max) NULL);
            INSERT INTO @Raw (Code, Value)
            SELECT j.code, j.value FROM OPENJSON(@SettingsJson) WITH (code nvarchar(200) '$.code', value nvarchar(max) '$.value') AS j;

            IF EXISTS (SELECT 1 FROM @Raw WHERE Code IS NULL OR LEN(Code) = 0 OR Value IS NULL)
                THROW 50002, 'Every item needs a code and a value.', 1;
            IF EXISTS (SELECT 1 FROM @Raw WHERE LEN(Code) > 60 OR LEN(Value) > 1000)
                THROW 50002, 'A code is at most 60 characters and a value at most 1000.', 1;

            DECLARE @Items TABLE (Code varchar(60) NOT NULL PRIMARY KEY, Value nvarchar(1000) NOT NULL);
            INSERT INTO @Items (Code, Value) SELECT CAST(r.Code AS varchar(60)), CAST(r.Value AS nvarchar(1000)) FROM @Raw AS r;

            BEGIN TRANSACTION;

            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            SELECT N'SettingOverride', i.Code, CASE WHEN o.Code IS NULL THEN N'Insert' ELSE N'Update' END,
                   CASE WHEN o.Code IS NULL THEN NULL ELSE (SELECT o.Code AS code, o.Value AS value FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) END,
                   (SELECT i.Code AS code, i.Value AS value FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), @UserId
            FROM @Items AS i
            LEFT JOIN AIAssistant.SettingOverride AS o ON o.Code = i.Code
            WHERE o.Code IS NULL OR o.Value <> i.Value;

            MERGE AIAssistant.SettingOverride WITH (HOLDLOCK) AS target
            USING @Items AS source ON target.Code = source.Code
            WHEN MATCHED AND target.Value <> source.Value THEN
                UPDATE SET Value = source.Value, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (Code, Value, UpdatedBy, UpdatedAt) VALUES (source.Code, source.Value, @UserId, SYSUTCDATETIME());

            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            COMMIT TRANSACTION;
            SELECT (SELECT COUNT(1) FROM @Items) AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reset one
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Removed TABLE (Code varchar(60) NOT NULL, Value nvarchar(1000) NOT NULL);
            DELETE FROM AIAssistant.SettingOverride OUTPUT deleted.Code, deleted.Value INTO @Removed WHERE Code = @Code;
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            SELECT N'SettingOverride', r.Code, N'Delete', (SELECT r.Code AS code, r.Value AS value FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), NULL, @UserId FROM @Removed AS r;
            IF EXISTS (SELECT 1 FROM @Removed)
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            COMMIT TRANSACTION;
            SELECT (SELECT COUNT(1) FROM @Removed) AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- reset all
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @RemovedAll TABLE (Code varchar(60) NOT NULL, Value nvarchar(1000) NOT NULL);
            DELETE FROM AIAssistant.SettingOverride OUTPUT deleted.Code, deleted.Value INTO @RemovedAll;
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            SELECT N'SettingOverride', r.Code, N'Delete', (SELECT r.Code AS code, r.Value AS value FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), NULL, @UserId FROM @RemovedAll AS r;
            IF EXISTS (SELECT 1 FROM @RemovedAll)
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            COMMIT TRANSACTION;
            SELECT (SELECT COUNT(1) FROM @RemovedAll) AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- ======================================================================================================================================================
-- usp_Retention_Manage
-- ======================================================================================================================================================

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

-- AIAssistant.usp_Retention_Manage re-created (CREATE OR ALTER) with the new ActionId 4: the question statistics samples. Safe to run more than once. Depends on 025 and 029.
-- Script 025 is not edited (it is applied); ActionIds 1, 2 and 3 are exactly as in script 025. The header of script 025 holds the rules of the procedure (batches, clamps, what is kept).
--
-- @ActionId, in ascending order with no gaps: 1 = remove the TEXT of old chats (DefaultNumber.One), 2 = remove old history rows (Two), 3 = RESERVED (Three; usage and ledger rows are never purged),
--   4 = clear the SAMPLES of the question statistics (Four): the sample question, the sample answer and the keywords of every AIAssistant.QuestionStat row whose sample was written more than
--   ChatTextRetentionDays ago (the same setting and clamp, 7 to 365, default 90, as ActionId 1: a sample is chat-derived text), in TOP (@BatchSize) batches of one statement each. The COUNTS, the
--   key, the dates and the link to a promoted FAQ entry stay: a statistic row is never deleted, only its text is. One row: SamplesCleared, RetentionDays.
-- Indexes used (ActionId 4): IX_QuestionStat_SampleSetAt (script 029, filtered on SampleSetAt IS NOT NULL: a batch reads only rows that still hold a sample).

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

-- AIAssistant, AI actions (phase 4): the retention job also removes old proposals of the chat. Safe to run more than once. Depends on 037 and 078.
-- Script 037 is not edited: its procedure is re-created here (CREATE OR ALTER) with ActionIds 1 to 6 exactly as in 037 and the same result columns, except that
--   ActionId 1 (remove the TEXT of old chats) ALSO deletes the rows of AIAssistant.PendingAction older than the same ChatTextRetentionDays (a proposal holds the text the user typed in its payload and the API's answer, so it is
--   treated like chat text), in batches, BEFORE the empty old conversations are deleted, and a conversation that still has a proposal is not deleted (the foreign key). Indexes used: IX_PendingAction_CreatedAt.
-- The batch rules of script 025 apply (batch size 100 to 10,000, most batches 1 to 10,000, one statement per batch). ActionId 3 stays reserved. Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.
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

        -- NEW in 079: the proposals of the chat (their payload holds typed text) go with the chat text; a Pending or Executing row that old is long expired
        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) FROM AIAssistant.PendingAction WHERE CreatedAt < @ChatCutoff;
            SET @Rows = @@ROWCOUNT; SET @Batches += 1;
        END;

        -- the thumbs of an answer go with the answer (the rows of a message that is about to be removed)
        SET @Batches = 0; SET @Rows = 1;
        WHILE @Rows > 0 AND @Batches < @MaxBatches
        BEGIN
            DELETE TOP (@BatchSize) fb FROM AIAssistant.MessageFeedback AS fb INNER JOIN AIAssistant.ConversationMessage AS m ON m.Id = fb.MessageId WHERE m.CreatedAt < @ChatCutoff;
            SET @Rows = @@ROWCOUNT; SET @Batches += 1;
        END;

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
              AND NOT EXISTS (SELECT 1 FROM AIAssistant.AssistantRequest AS r WHERE r.ConversationId = c.Id)
              AND NOT EXISTS (SELECT 1 FROM AIAssistant.PendingAction AS p WHERE p.ConversationId = c.Id);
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

-- ======================================================================================================================================================
-- usp_StaffAccess_Check
-- ======================================================================================================================================================

-- AIAssistant.usp_StaffAccess_Check: the right of the signed-in ACUTIS staff user to one AI Integration page. Safe to run more than once. Depends on 013.
-- The AIAssistant API checks this on every management request, reading the right fresh from the database, never from the token (backend-api-standards 0.21; the
-- ParishAcutis FeatureAccessFilter does the same for its own pages). It reads the Acutis rights tables (ParishAcutis.UserDetails, ParishAcutis.ModuleRight) on purpose:
-- the rights of the Acutis portal are kept there and nowhere else, so a second copy would drift. Nothing is written.
-- Result, one row: AccessRight 0 = no right (or the user is unknown, inactive or locked), 1 = Read/Write, 2 = Read only (ParishAcutis.ModuleRight.AccessRight; a missing
-- row means 0). The route-less group row never needs a right.
-- Index used: ParishAcutis.UserDetails primary key, ParishAcutis.ModuleRight (RoleId, FeatureId) lookup.
GO
-- AIAssistant.usp_StaffAccess_Check: the right of the signed-in ACUTIS staff user to one AI Integration page. Safe to run more than once. Depends on 013.
-- The AIAssistant API checks this on every management request, reading the right fresh from the database, never from the token (backend-api-standards 0.21; the
-- ParishAcutis FeatureAccessFilter does the same for its own pages). It reads the Acutis rights tables (ParishAcutis.UserDetails, ParishAcutis.ModuleRight) on purpose:
-- the rights of the Acutis portal are kept there and nowhere else, so a second copy would drift. Nothing is written.
-- Result, one row: AccessRight 0 = no right (or the user is unknown, inactive or locked), 1 = Read/Write, 2 = Read only (ParishAcutis.ModuleRight.AccessRight; a missing
-- row means 0). The route-less group row never needs a right.
-- Index used: ParishAcutis.UserDetails primary key, ParishAcutis.ModuleRight (RoleId, FeatureId) lookup.
CREATE OR ALTER PROCEDURE AIAssistant.usp_StaffAccess_Check
    @UserId    int,
    @FeatureId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CAST(ISNULL((SELECT TOP (1) mr.AccessRight
                        FROM ParishAcutis.UserDetails AS u
                        INNER JOIN ParishAcutis.ModuleRight AS mr ON mr.RoleId = u.RoleId AND mr.FeatureId = @FeatureId
                        WHERE u.Id = @UserId AND u.IsActive = 1 AND u.IsLocked = 0), 0) AS tinyint) AS AccessRight;
END
GO
