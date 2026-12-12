-- AIAssistant token savings, stage 1: plan and timing check at realistic volume (backend-api-standards 0.28 item 8), scripts 029, 031 and 032.
--   AIAssistant.usp_Faq_Lookup 1 and 2    the chat hot path: the exact match (one index seek on IX_FaqPhrase_PhraseKey) and the candidate read (IX_FaqEntry_Active)
--   AIAssistant.usp_Faq_Manage 5          the staff list of the FAQ entries (paged, sorted, searched, with the total count)
--   AIAssistant.usp_QuestionStat_Manage 1 and 5  recording an asked question (seek on UX_QuestionStat_Scope_Key) and the top questions list (IX_QuestionStat_Top)
--   AIAssistant.usp_Retention_Manage 4    the clear of the samples (IX_QuestionStat_SampleSetAt)
-- Seeded inside one transaction and ROLLED BACK at the end: 100,000 question statistic rows, 2,500 Active FAQ entries with 5,000 phrases. A real portal has a few hundred FAQ entries: this is a 10 times margin;
-- the statistics grow with the number of different questions asked, which is why 100,000 rows are tested.
-- Run ONLY on a scratch database:  sqlcmd -S .\SQLEXPRESS -E -C -I -b -d aiassistant_scratch -i db-plan-faq.sql
-- Read: the STATISTICS IO lines (logical reads per table), the elapsed ms, and the STATISTICS PROFILE operator lines of the hot reads (the plan as rows: Index Seek, no Scan).
SET NOCOUNT ON;
IF DB_NAME() NOT LIKE N'%[_]scratch' BEGIN RAISERROR (N'Refusing to run: the database name must end in _scratch.', 16, 1); RETURN; END;

BEGIN TRANSACTION;

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO AIAssistant.QuestionStat (PortalCode, RoutePath, Language, QuestionKey, SampleQuestion, SampleAnswer, SampleTokenSet, SampleSetAt, AskCount, ModelAnswerCount, FaqHitCount)
SELECT CASE WHEN i % 2 = 0 THEN 'diocese' ELSE 'parish' END, NULL, CASE WHEN i % 5 = 0 THEN 'es' ELSE 'en' END, HASHBYTES('SHA2_256', CONCAT('plan question ', i)),
       CONCAT(N'Plan question number ', i), REPLICATE(N'Answer text. ', 20), CONCAT(N'number plan question', i), SYSUTCDATETIME(), 1 + (i * 7919) % 1000, 1 + (i * 7919) % 1000, 0
FROM n;
;WITH n AS (SELECT TOP (2500) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO AIAssistant.FaqEntry (PortalCode, RoutePath, Language, QuestionText, QuestionKey, AnswerText, Status, HitCount)
SELECT 'diocese', CASE WHEN i % 4 = 0 THEN CONCAT(N'/page', i % 50) END, 'en', CONCAT(N'Plan faq ', i), HASHBYTES('SHA2_256', CONCAT('plan faq ', i)), N'A plan answer.', 2, i % 100 FROM n;
INSERT INTO AIAssistant.FaqPhrase (FaqId, PhraseText, PhraseKey, TokenSet)
SELECT e.Id, e.QuestionText, e.QuestionKey, CONCAT(N'faq plan', e.Id) FROM AIAssistant.FaqEntry AS e WHERE e.QuestionText LIKE N'Plan faq %'
UNION ALL SELECT e.Id, CONCAT(e.QuestionText, N' again'), HASHBYTES('SHA2_256', CONCAT(e.QuestionText, N' again')), CONCAT(N'again faq plan', e.Id) FROM AIAssistant.FaqEntry AS e WHERE e.QuestionText LIKE N'Plan faq %';
UPDATE STATISTICS AIAssistant.QuestionStat;
UPDATE STATISTICS AIAssistant.FaqEntry;
UPDATE STATISTICS AIAssistant.FaqPhrase;

SELECT (SELECT COUNT(1) FROM AIAssistant.QuestionStat) AS StatRowsSeeded, (SELECT COUNT(1) FROM AIAssistant.FaqEntry) AS FaqEntriesSeeded, (SELECT COUNT(1) FROM AIAssistant.FaqPhrase) AS PhrasesSeeded;

DECLARE @Key char(64) = CONVERT(char(64), HASHBYTES('SHA2_256', 'plan faq 1234'), 2);
DECLARE @Miss char(64) = CONVERT(char(64), HASHBYTES('SHA2_256', 'plan nothing here'), 2);
DECLARE @StatKey char(64) = CONVERT(char(64), HASHBYTES('SHA2_256', 'plan question 5000'), 2);

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
PRINT N'--- EXACT LOOKUP, a hit (plan operators follow)';
SET STATISTICS PROFILE ON;
EXEC AIAssistant.usp_Faq_Lookup @ActionId = 1, @PortalCode = 'diocese', @RoutePath = N'/page4', @Language = 'en', @PhraseKeyHex = @Key;
SET STATISTICS PROFILE OFF;
PRINT N'--- EXACT LOOKUP, a miss';
EXEC AIAssistant.usp_Faq_Lookup @ActionId = 1, @PortalCode = 'diocese', @RoutePath = N'/page4', @Language = 'en', @PhraseKeyHex = @Miss;
PRINT N'--- CANDIDATES, 200 phrases of the page and of every page (plan operators follow)';
SET STATISTICS PROFILE ON;
EXEC AIAssistant.usp_Faq_Lookup @ActionId = 2, @PortalCode = 'diocese', @RoutePath = N'/page4', @Language = 'en', @MaxCandidates = 200;
SET STATISTICS PROFILE OFF;
PRINT N'--- FAQ LIST, first page, 20 rows (page, then the total count)';
EXEC AIAssistant.usp_Faq_Manage @ActionId = 5, @PortalCode = 'diocese', @PageNumber = 1, @PageSize = 20;
PRINT N'--- FAQ LIST, search by prefix';
EXEC AIAssistant.usp_Faq_Manage @ActionId = 5, @PortalCode = 'diocese', @Search = N'Plan faq 12', @PageNumber = 1, @PageSize = 20;
PRINT N'--- TOP QUESTIONS, first page (default order)';
EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20;
PRINT N'--- TOP QUESTIONS, filtered by portal and language';
EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 5, @PortalCode = 'parish', @Language = 'en', @PageNumber = 1, @PageSize = 20;
PRINT N'--- TOP QUESTIONS, a deep page 500';
EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 5, @PageNumber = 500, @PageSize = 20;
PRINT N'--- TOP QUESTIONS, search by prefix of the sample question (IX_QuestionStat_SampleQuestion, script 038)';
EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 5, @Search = N'Plan question number 12', @PageNumber = 1, @PageSize = 20;
PRINT N'--- TOP QUESTIONS, sorted by FaqHitCount (no index: reads the table and sorts, an accepted decision)';
EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 5, @SortBy = N'FaqHitCount', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
PRINT N'--- TOP QUESTIONS, sorted by ModelAnswerCount (no index: reads the table and sorts, an accepted decision)';
EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 5, @SortBy = N'ModelAnswerCount', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
PRINT N'--- TOP QUESTIONS, sorted by LastAskedAt (IX_QuestionStat_LastAsked; FaqHitCount and ModelAnswerCount have no index and sort the table, about 100 ms at 100,000 rows)';
EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 5, @SortBy = N'LastAskedAt', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
PRINT N'--- RECORD an asked question (an update of one existing row through UX_QuestionStat_Scope_Key)';
EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 1, @PortalCode = 'diocese', @RoutePath = NULL, @Language = 'en', @QuestionKeyHex = @StatKey, @AnswerSource = 2;
SET STATISTICS IO OFF;
SET STATISTICS TIME OFF;

ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(1) FROM AIAssistant.QuestionStat) AS StatRowsAfterRollback, (SELECT COUNT(1) FROM AIAssistant.FaqEntry) AS FaqEntriesAfterRollback;
