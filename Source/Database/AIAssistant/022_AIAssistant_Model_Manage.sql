-- AIAssistant.usp_Model_Manage: the models of the AI Providers & Models page of the Acutis portal (menu feature 23). Safe to run more than once. Depends on 002, 021.
-- A model is never deleted: staff set IsActive = 0. The model code is fixed once saved (the usage history and the provider call use it); to change it, add a new model.
-- ToolChatStatus is the result of the tool-chat evaluation and is not edited here. A CHECK constraint keeps the limits of a model positive and the output below the context window.
--
-- @ActionId, in ascending order with no gaps: 1 = add a model (DefaultNumber.One): the provider must exist (Id -1) and the code must be new for that provider (Id -2, checked under
--   UPDLOCK, HOLDLOCK inside the transaction); returns the new Id; writes a ConfigAuditLog row and bumps ConfigVersion, 2 = update a model (Two): display name, capability flags,
--   context window, maximum output and the active flag; returns RowsAffected (0 = no such model), 3 = RESERVED (Three; a model is deactivated, never deleted: the action ends in THROW),
--   4 = RESERVED (Four; the list already carries every column of a model: the action ends in THROW), 5 = list the models (Five): the models of @ProviderId (every provider when NULL),
--   active ones first then by display name, with HasPrice = 1 when a price is in force today; a provider has a handful of models, so it returns the whole list and is not paged.
-- Indexes used: IX_Model_ProviderId (script 021), UX_Model_Provider_ModelCode, UX_ModelPrice_Model_EffectiveFrom (script 002: the HasPrice check).

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Model_Limits' AND parent_object_id = OBJECT_ID(N'AIAssistant.Model'))
    ALTER TABLE AIAssistant.Model WITH CHECK ADD CONSTRAINT CK_Model_Limits
        CHECK ((ContextWindow IS NULL OR ContextWindow > 0) AND (MaxOutputTokens IS NULL OR MaxOutputTokens > 0)
               AND (ContextWindow IS NULL OR MaxOutputTokens IS NULL OR MaxOutputTokens <= ContextWindow));
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Model_Manage
    @ActionId          int,
    @Id                int           = NULL,
    @ProviderId        int           = NULL,
    @ModelCode         nvarchar(100) = NULL,
    @DisplayName       nvarchar(100) = NULL,
    @SupportsTools     bit           = NULL,
    @SupportsStreaming bit           = NULL,
    @SupportsCaching   bit           = NULL,
    @SupportsThinking  bit           = NULL,
    @ContextWindow     int           = NULL,
    @MaxOutputTokens   int           = NULL,
    @IsActive          bit           = NULL,
    @CreatedBy         int           = NULL,
    @UpdatedBy         int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- add a model
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @NewId int, @After nvarchar(max);

            IF NOT EXISTS (SELECT 1 FROM AIAssistant.Provider WHERE Id = @ProviderId)
                SET @NewId = -1;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.Model WITH (UPDLOCK, HOLDLOCK) WHERE ProviderId = @ProviderId AND ModelCode = @ModelCode)
                SET @NewId = -2;
            ELSE
            BEGIN
                INSERT INTO AIAssistant.Model (ProviderId, ModelCode, DisplayName, SupportsTools, SupportsStreaming, SupportsCaching, SupportsThinking, ContextWindow, MaxOutputTokens, IsActive, CreatedBy)
                VALUES (@ProviderId, @ModelCode, @DisplayName, ISNULL(@SupportsTools, 0), ISNULL(@SupportsStreaming, 0), ISNULL(@SupportsCaching, 0), ISNULL(@SupportsThinking, 0),
                        @ContextWindow, @MaxOutputTokens, ISNULL(@IsActive, 1), @CreatedBy);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);

                SELECT @After = (SELECT m.Id, m.ProviderId, m.ModelCode, m.DisplayName, m.SupportsTools, m.SupportsStreaming, m.SupportsCaching, m.SupportsThinking, m.ContextWindow, m.MaxOutputTokens, m.IsActive
                                 FROM AIAssistant.Model AS m WHERE m.Id = @NewId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'Model', CAST(@NewId AS nvarchar(50)), N'Insert', NULL, @After, @CreatedBy);
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            END;
            COMMIT TRANSACTION;
            SELECT @NewId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update a model
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Before nvarchar(max), @Rows int;
            SELECT @Before = (SELECT m.Id, m.ProviderId, m.ModelCode, m.DisplayName, m.SupportsTools, m.SupportsStreaming, m.SupportsCaching, m.SupportsThinking, m.ContextWindow, m.MaxOutputTokens, m.IsActive
                              FROM AIAssistant.Model AS m WHERE m.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            UPDATE AIAssistant.Model
            SET DisplayName = @DisplayName, SupportsTools = ISNULL(@SupportsTools, SupportsTools), SupportsStreaming = ISNULL(@SupportsStreaming, SupportsStreaming),
                SupportsCaching = ISNULL(@SupportsCaching, SupportsCaching), SupportsThinking = ISNULL(@SupportsThinking, SupportsThinking),
                ContextWindow = @ContextWindow, MaxOutputTokens = @MaxOutputTokens, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            SET @Rows = @@ROWCOUNT;

            IF @Rows > 0
            BEGIN
                SELECT @After = (SELECT m.Id, m.ProviderId, m.ModelCode, m.DisplayName, m.SupportsTools, m.SupportsStreaming, m.SupportsCaching, m.SupportsThinking, m.ContextWindow, m.MaxOutputTokens, m.IsActive
                                 FROM AIAssistant.Model AS m WHERE m.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'Model', CAST(@Id AS nvarchar(50)), N'Update', @Before, @After, @UpdatedBy);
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
        THROW 50003, 'A model is deactivated and never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- reserved
        THROW 50003, 'The model list carries every column of a model; ActionId 4 is reserved.', 1;
    ELSE IF @ActionId = 5   -- list the models of a provider (the whole list)
    BEGIN
        DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
        SELECT m.Id, m.ProviderId, p.Name AS ProviderName, m.ModelCode, m.DisplayName, m.SupportsTools, m.SupportsStreaming, m.SupportsCaching, m.SupportsThinking, m.ContextWindow,
               m.MaxOutputTokens, m.ToolChatStatus, m.IsActive,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM AIAssistant.ModelPrice AS mp WHERE mp.ModelId = m.Id AND mp.EffectiveFrom <= @Today) THEN 1 ELSE 0 END AS bit) AS HasPrice,
               m.UpdatedAt
        FROM AIAssistant.Model AS m
        INNER JOIN AIAssistant.Provider AS p ON p.Id = m.ProviderId
        WHERE @ProviderId IS NULL OR m.ProviderId = @ProviderId
        ORDER BY m.IsActive DESC, m.DisplayName, m.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
