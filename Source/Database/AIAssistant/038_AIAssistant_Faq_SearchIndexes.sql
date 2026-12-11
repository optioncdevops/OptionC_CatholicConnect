-- AIAssistant, token savings review fixes (stage 5b): the indexes of the two prefix searches. Safe to run more than once. Depends on 029.
-- The staff lists search a PREFIX (LIKE @Search + N'%', a SARGable predicate):
--   IX_QuestionStat_SampleQuestion   AIAssistant.QuestionStat (SampleQuestion)   the search box of the top questions list (usp_QuestionStat_Manage ActionId 5)
--   IX_FaqEntry_QuestionText         AIAssistant.FaqEntry (QuestionText)         the search box of the FAQ list (usp_Faq_Manage ActionId 5)
-- Measured with Source/Tests/Database/AIAssistant/phase-2-token-savings/db-test-faq.ps1 (section 8) and db-plan-faq.sql on the scratch database at 100,000 question rows and 2,500 FAQ entries
-- (a search that matches about 1,100 question rows and 111 entries; the figures are in the headers of scripts 031 and 032).
-- Not indexed on purpose: the sorts of the top list by FaqHitCount and ModelAnswerCount (an accepted decision, header of script 029). Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'AIAssistant.QuestionStat', N'U') IS NULL OR OBJECT_ID(N'AIAssistant.FaqEntry', N'U') IS NULL
    THROW 50010, N'Script 029 (QuestionStat, FaqEntry) must be applied before script 038.', 1;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_QuestionStat_SampleQuestion' AND object_id = OBJECT_ID(N'AIAssistant.QuestionStat'))
    CREATE INDEX IX_QuestionStat_SampleQuestion ON AIAssistant.QuestionStat (SampleQuestion);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FaqEntry_QuestionText' AND object_id = OBJECT_ID(N'AIAssistant.FaqEntry'))
    CREATE INDEX IX_FaqEntry_QuestionText ON AIAssistant.FaqEntry (QuestionText);
GO
