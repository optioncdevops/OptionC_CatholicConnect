-- AIAssistant reports: plan and timing check at realistic volume (backend-api-standards 0.28 item 8), script 032.
--   AIAssistant.usp_CustomerReport_Manage @ActionId = 1   the AI Customer Report (every account, usage of a date range, totals)
--   AIAssistant.usp_Feedback_Manage @ActionId = 1, 2, 3   the AI Feedback summary, the ratings list and the questions list
-- Seeded inside one transaction and ROLLED BACK at the end: 200 dioceses, 17,800 parishes (18,000 accounts), 200,000 requests over 90 days on 9,000 of the accounts, 40,000 conversations with 80,000 messages,
-- 20,000 ratings and 50,000 question statistics (10,000 of them with a thumb). A real installation has a few hundred accounts: this is a 50 times margin.
-- Run ONLY on a scratch database that holds scripts 001 to 032:  sqlcmd -S .\SQLEXPRESS -E -C -I -b -d ainew2_scratch -i db-plan-reports.sql
-- Read: the STATISTICS lines (logical reads, elapsed ms). The table variables of the customer report are filled by one scan of IX_AssistantRequest_CreatedAt (range) each.
SET NOCOUNT ON;
IF DB_NAME() NOT LIKE N'%[_]scratch' BEGIN RAISERROR (N'Refusing to run: the database name must end in _scratch.', 16, 1); RETURN; END;

BEGIN TRANSACTION;

DECLARE @UserId int = (SELECT MIN(Id) FROM dbo.UserDetails);

-- 200 dioceses and 17,800 parishes
;WITH n AS (SELECT TOP (200) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.Diocese (Name, IsDeleted, CustomersType) SELECT CONCAT(N'PlanDiocese ', i), 0, 1 FROM n;
DECLARE @FirstDiocese int = (SELECT MIN(Id) FROM dbo.Diocese WHERE Name LIKE N'PlanDiocese %');
;WITH n AS (SELECT TOP (17800) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.Parish (DioceseId, Code, Name, City, StateId, Mobile, IsDeleted, CustomersType)
SELECT @FirstDiocese + (i % 200), CONCAT(N'PL', i), CONCAT(N'PlanParish ', i), N'City', 1, N'0000000000', 0, 1 FROM n;

INSERT INTO AIAssistant.TenantAiAccount (TenantType, DioceseId, IsEnabled, AllowAllUsers)
SELECT 1, d.Id, CASE WHEN d.Id % 3 = 0 THEN 0 ELSE 1 END, 1 FROM dbo.Diocese AS d WHERE d.Name LIKE N'PlanDiocese %';
INSERT INTO AIAssistant.TenantAiAccount (TenantType, DioceseId, ParishId, IsEnabled, AllowAllUsers)
SELECT 2, p.DioceseId, p.Id, CASE WHEN p.Id % 3 = 0 THEN 0 ELSE 1 END, 0 FROM dbo.Parish AS p WHERE p.Name LIKE N'PlanParish %';

-- 40,000 conversations on the first 9,000 accounts of the plan set, two messages each (user then assistant)
DECLARE @MinAccount int = (SELECT MIN(a.Id) FROM AIAssistant.TenantAiAccount AS a INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId AND a.TenantType = 1 WHERE d.Name LIKE N'PlanDiocese %');
;WITH n AS (SELECT TOP (40000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language, Title, CreatedAt, LastMessageAt)
SELECT @MinAccount + (i % 9000), @UserId, N'en', NULL, DATEADD(MINUTE, -(i % 129600), SYSUTCDATETIME()), SYSUTCDATETIME() FROM n;
INSERT INTO AIAssistant.ConversationMessage (ConversationId, Role, Content, CreatedAt)
SELECT c.Id, r.Role, N'plan check', c.CreatedAt FROM AIAssistant.Conversation AS c CROSS JOIN (VALUES (CAST(1 AS tinyint)), (CAST(2 AS tinyint))) AS r (Role) WHERE c.Title IS NULL AND c.AccountId >= @MinAccount;

-- 200,000 requests over 90 days
;WITH n AS (SELECT TOP (200000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b CROSS JOIN (SELECT TOP (3) 1 AS x FROM sys.all_objects) AS c)
INSERT INTO AIAssistant.AssistantRequest (AccountId, UserId, InputTokens, OutputTokens, WeightedTokens, Outcome, Source, SavedTokens, CreatedAt)
SELECT @MinAccount + (i % 9000), @UserId, CASE WHEN i % 5 = 0 THEN 0 ELSE 100 END, CASE WHEN i % 5 = 0 THEN 0 ELSE 50 END, CASE WHEN i % 5 = 0 THEN 0 ELSE 150 END, 1, CASE WHEN i % 5 = 0 THEN 2 ELSE 1 END, CASE WHEN i % 5 = 0 THEN 300 ELSE 0 END, DATEADD(SECOND, -(i % 7776000), SYSUTCDATETIME()) FROM n;

-- 20,000 ratings on the assistant messages
INSERT INTO AIAssistant.MessageFeedback (MessageId, UserId, Rating, Comment, CreatedAt)
SELECT TOP (20000) m.Id, @UserId, CASE WHEN m.Id % 4 = 0 THEN 2 ELSE 1 END, CASE WHEN m.Id % 8 = 0 THEN N'not right' END, DATEADD(MINUTE, -(m.Id % 129600), SYSUTCDATETIME())
FROM AIAssistant.ConversationMessage AS m WHERE m.Role = 2 AND m.Content = N'plan check' ORDER BY m.Id;

-- 50,000 question statistics, 10,000 with a thumb
;WITH n AS (SELECT TOP (50000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO AIAssistant.QuestionStat (PortalCode, RoutePath, Language, QuestionKey, SampleQuestion, SampleAnswer, AskCount, LastAskedAt, ThumbsUpCount, ThumbsDownCount, HasFeedback)
SELECT CASE WHEN i % 2 = 0 THEN 'diocese' ELSE 'parish' END, NULL, N'en', HASHBYTES('SHA2_256', CONCAT(N'q', i)), CONCAT(N'How do I do thing ', i, N'?'), N'Plan answer.', 1 + (i % 9),
       DATEADD(MINUTE, -(i % 129600), SYSUTCDATETIME()), CASE WHEN i % 5 = 0 THEN 1 + (i % 3) ELSE 0 END, CASE WHEN i % 5 = 1 THEN 1 + (i % 2) ELSE 0 END, CASE WHEN i % 5 IN (0, 1) THEN 1 ELSE 0 END
FROM n;

UPDATE STATISTICS AIAssistant.TenantAiAccount;
UPDATE STATISTICS AIAssistant.AssistantRequest;
UPDATE STATISTICS AIAssistant.ConversationMessage;
UPDATE STATISTICS AIAssistant.MessageFeedback;
UPDATE STATISTICS AIAssistant.QuestionStat;

SELECT (SELECT COUNT(1) FROM AIAssistant.TenantAiAccount) AS Accounts, (SELECT COUNT(1) FROM AIAssistant.AssistantRequest) AS Requests,
       (SELECT COUNT(1) FROM AIAssistant.MessageFeedback) AS Ratings, (SELECT COUNT(1) FROM AIAssistant.QuestionStat WHERE HasFeedback = 1) AS StatsWithThumbs;

DECLARE @From datetime2 = DATEADD(DAY, -30, CAST(CAST(SYSUTCDATETIME() AS date) AS datetime2)), @To datetime2 = DATEADD(DAY, 1, CAST(CAST(SYSUTCDATETIME() AS date) AS datetime2));
DECLARE @DefaultFrom datetime2 = DATEADD(DAY, -90, @To);

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
PRINT N'--- CUSTOMER REPORT, 30 days, default sort, first page';
EXEC AIAssistant.usp_CustomerReport_Manage @ActionId = 1, @DateFrom = @From, @DateTo = @To, @PageNumber = 1, @PageSize = 20;
PRINT N'--- CUSTOMER REPORT, 90 days, a page deep in the list';
EXEC AIAssistant.usp_CustomerReport_Manage @ActionId = 1, @DateFrom = @DefaultFrom, @DateTo = @To, @PageNumber = 400, @PageSize = 20;
PRINT N'--- CUSTOMER REPORT, sorted by the last use (reads the last use of every account)';
EXEC AIAssistant.usp_CustomerReport_Manage @ActionId = 1, @DateFrom = @From, @DateTo = @To, @SortBy = N'LastUsedAt', @SortDescending = 1;
PRINT N'--- CUSTOMER REPORT, parishes with no usage, search by a name prefix';
EXEC AIAssistant.usp_CustomerReport_Manage @ActionId = 1, @DateFrom = @From, @DateTo = @To, @TenantType = 2, @UsageFilter = 2, @Search = N'PlanParish 17';
PRINT N'--- FEEDBACK SUMMARY, 30 days';
EXEC AIAssistant.usp_Feedback_Manage @ActionId = 1, @DateFrom = @From, @DateTo = @To;
PRINT N'--- FEEDBACK LIST, 30 days, thumbs down with a comment, newest first';
EXEC AIAssistant.usp_Feedback_Manage @ActionId = 2, @DateFrom = @From, @DateTo = @To, @Rating = 2, @WithComment = 1, @PageNumber = 1, @PageSize = 20;
PRINT N'--- FEEDBACK LIST, sorted by the customer name, a page deep in the list';
EXEC AIAssistant.usp_Feedback_Manage @ActionId = 2, @DateFrom = @DefaultFrom, @DateTo = @To, @SortBy = N'CustomerName', @PageNumber = 200, @PageSize = 20;
PRINT N'--- FEEDBACK QUESTIONS, waiting, most thumbs down first';
EXEC AIAssistant.usp_Feedback_Manage @ActionId = 3, @Status = 3, @SortBy = N'ThumbsDownCount', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
PRINT N'--- FEEDBACK QUESTIONS, search by a sample question prefix';
EXEC AIAssistant.usp_Feedback_Manage @ActionId = 3, @PortalCode = 'parish', @Search = N'How do I do thing 4', @PageNumber = 1, @PageSize = 20;
SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;

SELECT (SELECT COUNT(1) FROM AIAssistant.TenantAiAccount AS a INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId WHERE d.Name LIKE N'PlanDiocese %') AS PlanAccountsLeft, (SELECT COUNT(1) FROM dbo.Parish WHERE Name LIKE N'PlanParish %') AS PlanParishesLeft;
