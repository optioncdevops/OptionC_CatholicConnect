-- AIAssistant phase 1: plan and timing check of the two lists that grow without bound, at 200,000 rows each (backend-api-standards 0.28 item 8).
--   AIAssistant.usp_Usage_Manage   @ActionId = 5  (usage list of one account, newest first, paged, with the total count)
--   AIAssistant.usp_TokenBudget_Manage @ActionId = 5  (ledger of one budget, newest first, paged, with the total count)
-- Everything is seeded inside one transaction and ROLLED BACK at the end. Run ONLY on a scratch database:
--   sqlcmd -S .\SQLEXPRESS -E -C -I -b -d aiassistant_scratch -i db-plan-usage-ledger.sql
-- Read the STATISTICS lines (logical reads, elapsed ms). To see the actual plan, run the two EXEC lines in SSMS with "Include Actual Execution Plan".
SET NOCOUNT ON;
IF DB_NAME() NOT LIKE N'%[_]scratch' BEGIN RAISERROR (N'Refusing to run: the database name must end in _scratch.', 16, 1); RETURN; END;

BEGIN TRANSACTION;

INSERT INTO AIAssistant.TenantAiAccount (TenantType, DioceseId, ParishId, IsEnabled) VALUES (1, 2, NULL, 1);
DECLARE @Account int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO AIAssistant.TokenBudget (ScopeType, ScopeId, BalanceTokens, PeriodGrantedTokens) VALUES (3, 2, 1000000, 1000000);
DECLARE @Budget int = CAST(SCOPE_IDENTITY() AS int);

;WITH n AS (SELECT TOP (200000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO AIAssistant.AssistantRequest (AccountId, UserId, KeySource, IsBillable, WeightedTokens, Outcome, CreatedAt)
SELECT @Account, 201 + (i % 3) * 0, 1, 1, i % 5000, 1, DATEADD(SECOND, -i, SYSUTCDATETIME()) FROM n;

;WITH n AS (SELECT TOP (200000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, CreatedAt)
SELECT @Budget, 2, -(i % 100), 1000000 - i, DATEADD(SECOND, -i, SYSUTCDATETIME()) FROM n;

UPDATE STATISTICS AIAssistant.AssistantRequest;
UPDATE STATISTICS AIAssistant.TokenLedger;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
PRINT N'--- usage list, page 1, newest first';
EXEC AIAssistant.usp_Usage_Manage @ActionId = 5, @AccountId = @Account, @PageNumber = 1, @PageSize = 20;
PRINT N'--- usage list, page 500 (deep page), sorted by WeightedTokens';
EXEC AIAssistant.usp_Usage_Manage @ActionId = 5, @AccountId = @Account, @PageNumber = 500, @PageSize = 20, @SortBy = N'WeightedTokens', @SortDescending = 1;
PRINT N'--- ledger, page 1, newest first';
EXEC AIAssistant.usp_TokenBudget_Manage @ActionId = 5, @BudgetId = @Budget, @PageNumber = 1, @PageSize = 20;
PRINT N'--- ledger, page 1000 (deep page)';
EXEC AIAssistant.usp_TokenBudget_Manage @ActionId = 5, @BudgetId = @Budget, @PageNumber = 1000, @PageSize = 20;
SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
