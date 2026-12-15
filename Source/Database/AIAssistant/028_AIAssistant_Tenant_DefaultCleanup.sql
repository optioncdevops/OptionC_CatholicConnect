-- AIAssistant script 028: takes back the default AI customers that script 027 added in its first version (2026-12-15) for dioceses and parishes that are NOT Active Customers.
--   The owner's rule is that only the Active Customers load (dbo.Diocese.CustomersType = 1 / dbo.Parish.CustomersType = 1). The first 027 loaded every live diocese and parish.
--   Removes an account only when ALL of these hold: CreatedBy = -1 (made by script 027) and UpdatedBy IS NULL (never edited), its diocese or parish is not an Active Customer (or is deleted),
--   and nothing uses it: no key, no own API key, no chosen model, no allowed user, no consent, no chat, no request, no pending action. Its "Created" event goes with it; the ConfigAuditLog rows stay and a
--   "Delete" row with the account as it was is added for each one. An account staff made or touched, or one with any use, is never removed. A database that never ran the first 027 removes nothing.
-- Depends on: 001 to 027 and the CustomersType columns of dbo.Diocese and dbo.Parish (2.Script 635).
-- Safe to run more than once (the second run removes nothing). Run with sqlcmd -C -I -b -d optionccom_parish (see README.md).
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'dbo.Diocese', N'CustomersType') IS NULL OR COL_LENGTH(N'dbo.Parish', N'CustomersType') IS NULL
    THROW 50028, N'dbo.Diocese.CustomersType or dbo.Parish.CustomersType is missing: apply Source/Database/2.Script (script 635) before script 028.', 1;
GO

DECLARE @Gone TABLE (Id int NOT NULL PRIMARY KEY);

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO @Gone (Id)
    SELECT a.Id
    FROM AIAssistant.TenantAiAccount AS a
    WHERE a.CreatedBy = -1 AND a.UpdatedBy IS NULL
      AND ((a.TenantType = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.Id = a.DioceseId AND d.IsDeleted = 0 AND d.CustomersType = 1))
        OR (a.TenantType = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = a.ParishId AND p.IsDeleted = 0 AND p.CustomersType = 1)))
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccountKey AS x WHERE x.AccountId = a.Id)
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.ApiCredential AS x WHERE x.AccountId = a.Id)
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccountModel AS x WHERE x.AccountId = a.Id)
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiUserAccess AS x WHERE x.AccountId = a.Id)
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.TenantConsent AS x WHERE x.AccountId = a.Id)
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.Conversation AS x WHERE x.AccountId = a.Id)
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.AssistantRequest AS x WHERE x.AccountId = a.Id)
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.PendingAction AS x WHERE x.AccountId = a.Id)
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccountEvent AS e WHERE e.AccountId = a.Id AND e.EventType <> N'Created');

    IF EXISTS (SELECT 1 FROM @Gone)
    BEGIN
        INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
        SELECT N'TenantAiAccount', CAST(g.Id AS nvarchar(50)), N'Delete',
               (SELECT a.* FROM AIAssistant.TenantAiAccount AS a WHERE a.Id = g.Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), NULL, -1
        FROM @Gone AS g;

        DELETE e FROM AIAssistant.TenantAiAccountEvent AS e INNER JOIN @Gone AS g ON g.Id = e.AccountId;
        DELETE a FROM AIAssistant.TenantAiAccount AS a INNER JOIN @Gone AS g ON g.Id = a.Id;

        UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
    END;

    COMMIT TRANSACTION;

    DECLARE @GoneCount int = (SELECT COUNT(1) FROM @Gone);
    PRINT CONCAT(N'028: default AI customers of non-active customers removed: ', @GoneCount, N'.');
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
