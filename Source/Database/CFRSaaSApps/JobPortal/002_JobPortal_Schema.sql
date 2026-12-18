-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 002: the schema JobPortal.
-- Runs on: CFRSaaSApps (the CFR product database that holds the users of every CFR product: SMS, Diocese, Parish, ...).
-- Depends on: auth.UserProduct, core.Product, core.Diocese, core.Parish, core.Organization (CFR, kept in step by the
--             CFRPortal triggers) and script 001 (the product row, copied here by core.trg_Product_SyncToCFRSaaSApps).
-- Phase: JP11, step C0. Owner decision 2026-12-17: every Job Portal object lives in this schema; nothing is read from
--        optionccom_parish or optionccom_ed any more; the data starts empty.
-- Owner dbo, like the other product schemas of this database (ArcAlerts, LessonPlan, CatholicContent, AIAssistant).
-- =====================================================================================================================
SET NOCOUNT ON;

IF OBJECT_ID(N'auth.UserProduct', N'U') IS NULL OR OBJECT_ID(N'core.Organization', N'U') IS NULL
    THROW 50001, N'Run this script on CFRSaaSApps: auth.UserProduct was not found.', 1;

IF NOT EXISTS (SELECT 1 FROM core.Product WHERE ProductId = 'D81C34C8-17A8-4D77-A5FD-4A69C60D6FD8')
    THROW 50002, N'The product Job Portal is missing: run script 001 on CFRPortal first.', 1;
GO

IF SCHEMA_ID(N'JobPortal') IS NULL
    EXEC (N'CREATE SCHEMA JobPortal AUTHORIZATION dbo;');
GO

SELECT name AS SchemaName, USER_NAME(principal_id) AS SchemaOwner FROM sys.schemas WHERE name = N'JobPortal';
GO
