-- AIAssistant.ModelPrice and AIAssistant.usp_ModelPrice_Manage, step 81: REMOVED (owner decision 2026-12-09: "I don't want the model pricing"). Safe to run more than once (re-runnable). Depends on 056.
-- Since script 056 nothing reads or writes a price: the chat, the usage report and the access path ignore it, the API has no endpoint for it and the Acutis AI Providers & Models page shows no price. The price
--   table (script 002) and its procedure (script 023) were only left in place "untouched" then; this script drops them. No other table has a foreign key to ModelPrice and no procedure reads it now (checked on
--   the shared database 2026-12-10: the only module that named it was usp_ModelPrice_Manage itself). The table is dropped ONLY while it holds no row (it held none: no script ever seeded a price and the owner never
--   entered one); a table that has rows makes the script stop so that no price is lost without a decision. The ConfigAuditLog rows that name the table stay as history.
-- KEPT: AIAssistant.TokenWeight and usp_TokenWeight_Manage (they decide how a model's tokens count against a key limit) and AIAssistant.TokenBudget with usp_TokenBudget_Manage: the Token Budgets page is gone, but the
--   table is still where a key's own limit (ScopeType 1) is stored and debited, so it is not a leftover.
-- DROPPED: procedure AIAssistant.usp_ModelPrice_Manage; table AIAssistant.ModelPrice (with its primary key, foreign key to Model, unique key UX_ModelPrice_Model_EffectiveFrom and check CK_ModelPrice_NonNegative).
-- Scripts 002 and 023 are never edited: a full re-run of 001 to the last script creates the table and the procedure again and this script drops them again, so the end state is the same.
-- Indexes used: none (DDL only).
-- Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- the row count is read through dynamic SQL so that the batch still compiles on a second run, when the table is already gone
DECLARE @PriceRows int = 0;
IF OBJECT_ID(N'AIAssistant.ModelPrice', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT @Rows = COUNT(1) FROM AIAssistant.ModelPrice', N'@Rows int OUTPUT', @Rows = @PriceRows OUTPUT;
IF @PriceRows > 0
    THROW 50010, N'AIAssistant.ModelPrice still holds price rows: script 081 does not drop a table with data. Decide what to do with the rows first.', 1;
GO

IF OBJECT_ID(N'AIAssistant.usp_ModelPrice_Manage', N'P') IS NOT NULL
    DROP PROCEDURE AIAssistant.usp_ModelPrice_Manage;
GO

IF OBJECT_ID(N'AIAssistant.ModelPrice', N'U') IS NOT NULL
    DROP TABLE AIAssistant.ModelPrice;
GO
