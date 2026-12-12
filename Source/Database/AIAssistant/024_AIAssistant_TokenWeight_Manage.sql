-- AIAssistant.usp_TokenWeight_Manage: the token weights of the AI Providers & Models page (menu feature 23). Safe to run more than once. Depends on 002, 022.
-- A weight says how many budget tokens one real token costs (input 1, output 1, cache write 1, cache read 0.1 by default). The default row (ModelId NULL) is seeded by script 002 and
-- applies to every model without a row of its own; a model row overrides it. usp_Usage_Manage ActionId 1 reads the weights; the caller never supplies them.
-- A CHECK constraint keeps every weight between 0 and 10 (the API validator says the same).
--
-- @ActionId, in ascending order with no gaps: 1 = save the weights of one scope (DefaultNumber.One): @ModelId NULL changes the default row (added when it is missing), a model id changes
--   that model's override (added when the model has none); an unknown model returns Id -1; returns the row Id; writes a before/after ConfigAuditLog row and bumps ConfigVersion,
--   2 = RESERVED (Two; the save above adds and changes), 3 = RESERVED (Three; a weight row is never deleted), 4 = RESERVED (Four; the list carries every column), 5 = the weights (Five): the
--   default row first, then the models with an override by provider and display name; bounded (one row per model at most), so it returns the whole list.
-- Indexes used: UX_TokenWeight_ModelId (the filtered unique index of script 002).
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TokenWeight_Range' AND parent_object_id = OBJECT_ID(N'AIAssistant.TokenWeight'))
    ALTER TABLE AIAssistant.TokenWeight WITH CHECK ADD CONSTRAINT CK_TokenWeight_Range
        CHECK (InputWeight BETWEEN 0 AND 10 AND OutputWeight BETWEEN 0 AND 10 AND CacheWriteWeight BETWEEN 0 AND 10 AND CacheReadWeight BETWEEN 0 AND 10);
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_TokenWeight_Manage
    @ActionId         int,
    @ModelId          int           = NULL,
    @InputWeight      decimal(9, 4) = NULL,
    @OutputWeight     decimal(9, 4) = NULL,
    @CacheWriteWeight decimal(9, 4) = NULL,
    @CacheReadWeight  decimal(9, 4) = NULL,
    @UpdatedBy        int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- save the weights of the default row or of one model
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @RowId int, @Before nvarchar(max), @After nvarchar(max), @Action nvarchar(20);

            IF @ModelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM AIAssistant.Model WHERE Id = @ModelId)
                SET @RowId = -1;
            ELSE
            BEGIN
                SELECT @RowId = w.Id FROM AIAssistant.TokenWeight AS w WITH (UPDLOCK, HOLDLOCK) WHERE (@ModelId IS NULL AND w.ModelId IS NULL) OR w.ModelId = @ModelId;

                IF @RowId IS NULL
                BEGIN
                    INSERT INTO AIAssistant.TokenWeight (ModelId, InputWeight, OutputWeight, CacheWriteWeight, CacheReadWeight, UpdatedBy)
                    VALUES (@ModelId, @InputWeight, @OutputWeight, @CacheWriteWeight, @CacheReadWeight, @UpdatedBy);
                    SET @RowId = CAST(SCOPE_IDENTITY() AS int);
                    SET @Action = N'Insert';
                END
                ELSE
                BEGIN
                    SELECT @Before = (SELECT w.Id, w.ModelId, w.InputWeight, w.OutputWeight, w.CacheWriteWeight, w.CacheReadWeight FROM AIAssistant.TokenWeight AS w WHERE w.Id = @RowId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                    UPDATE AIAssistant.TokenWeight
                    SET InputWeight = @InputWeight, OutputWeight = @OutputWeight, CacheWriteWeight = @CacheWriteWeight, CacheReadWeight = @CacheReadWeight, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                    WHERE Id = @RowId;
                    SET @Action = N'Update';
                END;

                SELECT @After = (SELECT w.Id, w.ModelId, w.InputWeight, w.OutputWeight, w.CacheWriteWeight, w.CacheReadWeight FROM AIAssistant.TokenWeight AS w WHERE w.Id = @RowId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'TokenWeight', CAST(@RowId AS nvarchar(50)), @Action, @Before, @After, @UpdatedBy);
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            END;
            COMMIT TRANSACTION;
            SELECT @RowId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- reserved
        THROW 50003, 'The save of ActionId 1 adds and changes a weight row; ActionId 2 is reserved.', 1;
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'A weight row is never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- reserved
        THROW 50003, 'The weight list carries every column of a weight row; ActionId 4 is reserved.', 1;
    ELSE IF @ActionId = 5   -- the weights (the whole list)
        SELECT w.Id, w.ModelId, m.ModelCode, m.DisplayName AS ModelName, p.Name AS ProviderName, w.InputWeight, w.OutputWeight, w.CacheWriteWeight, w.CacheReadWeight, w.UpdatedAt
        FROM AIAssistant.TokenWeight AS w
        LEFT JOIN AIAssistant.Model AS m ON m.Id = w.ModelId
        LEFT JOIN AIAssistant.Provider AS p ON p.Id = m.ProviderId
        ORDER BY CASE WHEN w.ModelId IS NULL THEN 0 ELSE 1 END, p.Name, m.DisplayName, w.Id;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
