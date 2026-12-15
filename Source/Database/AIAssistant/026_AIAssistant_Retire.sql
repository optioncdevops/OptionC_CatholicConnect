-- AIAssistant script 026: drops what the earlier design left behind and nothing uses any more (only does anything on a database that still holds them).
-- A database built from 001 to 025 never creates these objects, so this script changes nothing there. The shared development database, built by the earlier scripts, still holds them:
--   AIAssistant.usp_ModelPrice_Manage and AIAssistant.ModelPrice   model prices were removed on 2026-12-09 (no price is read anywhere); the table is dropped only while it holds no row
--   AIAssistant.fn_AccountModel_Allowed                              the allowed-models rule of the single-key design; no procedure calls it since the keys redesign (fn_AccountModel_AllowedAll replaced it)
--   AIAssistant.Message                                              14 seeded English and Spanish texts that no procedure and no service reads (the service keeps its own texts in code)
-- Depends on: 001 to 025.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- the row count is read through dynamic SQL so that the batch still compiles on a second run, when the table is already gone
DECLARE @PriceRows int = 0;
IF OBJECT_ID(N'AIAssistant.ModelPrice', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT @Rows = COUNT(1) FROM AIAssistant.ModelPrice', N'@Rows int OUTPUT', @Rows = @PriceRows OUTPUT;
IF @PriceRows > 0
    THROW 50010, N'AIAssistant.ModelPrice still holds price rows: script 026 does not drop a table with data. Decide what to do with the rows first.', 1;
GO

IF OBJECT_ID(N'AIAssistant.usp_ModelPrice_Manage', N'P') IS NOT NULL
    DROP PROCEDURE AIAssistant.usp_ModelPrice_Manage;
GO

IF OBJECT_ID(N'AIAssistant.ModelPrice', N'U') IS NOT NULL
    DROP TABLE AIAssistant.ModelPrice;
GO

IF OBJECT_ID(N'AIAssistant.fn_AccountModel_Allowed', N'IF') IS NOT NULL
    DROP FUNCTION AIAssistant.fn_AccountModel_Allowed;
GO

IF OBJECT_ID(N'AIAssistant.Message', N'U') IS NOT NULL
    DROP TABLE AIAssistant.Message;
GO
