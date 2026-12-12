-- AIAssistant.usp_Provider_Manage: the provider catalogue of the AI Providers & Models page of the Acutis portal (menu feature 23). Safe to run more than once. Depends on 001, 002.
-- The four providers (one per kind) are seeded by script 002; staff activate or deactivate them and set the display name and the base URL here. A provider is never deleted.
-- Whether a base URL is acceptable (https, not a private or loopback address unless the provider kind is a local one) is decided by the API before this procedure runs.
--
-- @ActionId, in ascending order with no gaps: 1 = RESERVED (DefaultNumber.One; a provider is not added by staff: the kinds are seeded, the action ends in THROW),
--   2 = update a provider (Two): display name, base URL (NULL = the provider's public endpoint) and the active flag; returns RowsAffected (0 = no such provider); writes a before/after
--   ConfigAuditLog row and bumps ConfigVersion in the same transaction, 3 = RESERVED (Three; providers are deactivated, never deleted: the action ends in THROW),
--   4 = get one provider (Four): the row the API needs to apply the rules of its kind, 5 = the provider catalogue (Five): every provider with its number of models and of active models;
--   bounded and tiny (one row per provider kind), so it returns the whole list and is not paged.
-- Indexes used: PK_Provider, IX_Model_ProviderId (created here when missing: the model count per provider and the model list read through it).
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Model_ProviderId' AND object_id = OBJECT_ID(N'AIAssistant.Model'))
    CREATE INDEX IX_Model_ProviderId ON AIAssistant.Model (ProviderId) INCLUDE (IsActive);
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Provider_Manage
    @ActionId  int,
    @Id        int           = NULL,
    @Name      nvarchar(100) = NULL,
    @BaseUrl   nvarchar(500) = NULL,
    @IsActive  bit           = NULL,
    @UpdatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- reserved
        THROW 50003, 'A provider is not added by staff; ActionId 1 is reserved.', 1;
    ELSE IF @ActionId = 2   -- update a provider
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Before nvarchar(max), @After nvarchar(max), @Rows int;
            SELECT @Before = (SELECT p.Id, p.Name, p.BaseUrl, p.IsActive FROM AIAssistant.Provider AS p WHERE p.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            UPDATE AIAssistant.Provider SET Name = @Name, BaseUrl = @BaseUrl, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            SET @Rows = @@ROWCOUNT;

            IF @Rows > 0
            BEGIN
                SELECT @After = (SELECT p.Id, p.Name, p.BaseUrl, p.IsActive FROM AIAssistant.Provider AS p WHERE p.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'Provider', CAST(@Id AS nvarchar(50)), N'Update', @Before, @After, @UpdatedBy);
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            END;
            COMMIT TRANSACTION;
            SELECT @Rows AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'A provider is deactivated and never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- get one provider
        SELECT p.Id, p.Code, p.Name, p.Kind, p.BaseUrl, p.HasAdapter, p.IsActive FROM AIAssistant.Provider AS p WHERE p.Id = @Id;
    ELSE IF @ActionId = 5   -- the provider catalogue (the whole list)
        SELECT p.Id, p.Code, p.Name, p.Kind, p.BaseUrl, p.HasAdapter, p.IsActive,
               (SELECT COUNT(1) FROM AIAssistant.Model AS m WHERE m.ProviderId = p.Id) AS ModelCount,
               (SELECT COUNT(1) FROM AIAssistant.Model AS m WHERE m.ProviderId = p.Id AND m.IsActive = 1) AS ActiveModelCount,
               p.UpdatedAt
        FROM AIAssistant.Provider AS p
        ORDER BY p.Kind, p.Id;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
