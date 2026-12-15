-- AIAssistant script 027: every ACTIVE-CUSTOMER diocese and parish is an active AI customer by default.
--   Only the Active Customers load (dbo.Diocese.CustomersType = 1 / dbo.Parish.CustomersType = 1, script 635 of 2.Script: the same value the Customers Type filter of the Acutis Diocese and Parish grids uses); Non-Customers (2), Former Customers (3) and Temporarily Closed (4) get no account.
--   Adds one AIAssistant.TenantAiAccount row (IsEnabled = 1, AllowAllUsers = 1, language auto, no own key, no chosen models) for each live active-customer diocese (TenantType 1) and each live active-customer parish (TenantType 2)
--   that has no account yet. A parish never falls back to its diocese account, so each parish gets its own row. An existing account is never touched (its switch, its users and its keys stay as staff set them).
--   What an active default customer still needs before the chat can answer: a platform key linked to it (AI Keys / AI Customers page, usp_TenantAccount_Manage ActionId 8). Staff change a default account on the
--   AI Customers page of the Acutis portal (IsEnabled = 0 stops it; the row is kept, never deleted). A diocese or parish created or changed to Active Customers AFTER this script has no account until the script is run again (it adds only the missing ones; a customer that later stops being active keeps its account, staff stop it on the AI Customers page).
--   Every account added here is marked CreatedBy = -1 (the marker of a script-made row; a staff user is a positive number) and has a "Created" event and a ConfigAuditLog row like an account added on the screen.
-- Depends on: 001 to 026, the tables dbo.Diocese, dbo.Parish and their CustomersType column (2.Script 635).
-- Safe to run more than once (the second run adds nothing). Run with sqlcmd -C -I -b -d optionccom_parish (see README.md).
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'dbo.Diocese', N'CustomersType') IS NULL OR COL_LENGTH(N'dbo.Parish', N'CustomersType') IS NULL
    THROW 50027, N'dbo.Diocese.CustomersType or dbo.Parish.CustomersType is missing: apply Source/Database/2.Script (script 635) before script 027.', 1;
GO

DECLARE @Added TABLE (Id int NOT NULL PRIMARY KEY);

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO AIAssistant.TenantAiAccount
        (TenantType, DioceseId, ParishId, IsEnabled, ApplyToChildParishes, DefaultLanguage, KeyMode, PlatformCredentialId, FallbackToPlatform, AllowAllUsers, CreatedBy)
    OUTPUT inserted.Id INTO @Added (Id)
    SELECT CAST(1 AS tinyint), d.Id, CAST(NULL AS int), CAST(1 AS bit), CAST(0 AS bit), N'auto', CAST(1 AS tinyint), CAST(NULL AS int), CAST(0 AS bit), CAST(1 AS bit), -1
    FROM dbo.Diocese AS d
    WHERE d.IsDeleted = 0 AND d.CustomersType = 1
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount AS a WHERE a.TenantType = 1 AND a.DioceseId = d.Id)
    UNION ALL
    SELECT CAST(2 AS tinyint), p.DioceseId, p.Id, CAST(1 AS bit), CAST(0 AS bit), N'auto', CAST(1 AS tinyint), CAST(NULL AS int), CAST(0 AS bit), CAST(1 AS bit), -1
    FROM dbo.Parish AS p
    INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
    WHERE p.IsDeleted = 0 AND p.CustomersType = 1
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount AS a WHERE a.TenantType = 2 AND a.ParishId = p.Id);

    IF EXISTS (SELECT 1 FROM @Added)
    BEGIN
        INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy)
        SELECT x.Id, N'Created', N'Default account added (active).', -1 FROM @Added AS x;

        INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
        SELECT N'TenantAiAccount', CAST(x.Id AS nvarchar(50)), N'Insert', NULL,
               (SELECT a.* FROM AIAssistant.TenantAiAccount AS a WHERE a.Id = x.Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), -1
        FROM @Added AS x;

        UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
    END;

    COMMIT TRANSACTION;

    DECLARE @AddedCount int = (SELECT COUNT(1) FROM @Added);
    PRINT CONCAT(N'027: default AI customers added: ', @AddedCount, N'.');
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
