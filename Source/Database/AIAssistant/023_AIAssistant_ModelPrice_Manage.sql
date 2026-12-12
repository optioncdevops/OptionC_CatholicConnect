-- AIAssistant.usp_ModelPrice_Manage: the effective-dated prices of the AI Providers & Models page (menu feature 23). Safe to run more than once. Depends on 002, 022.
-- NO price is seeded or invented here: staff enter the real prices. A price is per million tokens, in USD (the usage cost of every model is added together on the AI Usage page, so one
-- currency is used), and is in force from EffectiveFrom until the next price of the same model takes over (usp_Usage_Manage ActionId 1 uses the latest row not after today). So a later
-- effective date ends the previous price and two prices of a model never overlap. A price row is never edited or deleted: a correction is a new price with a later date.
--
-- @ActionId, in ascending order with no gaps: 1 = add a price (DefaultNumber.One): the model must exist (Id -1) and EffectiveFrom must be LATER than every price the model already has
--   (Id -2; checked under UPDLOCK, HOLDLOCK inside the transaction, so a price is never added in the middle of the history); returns the new Id; writes a ConfigAuditLog row and bumps
--   ConfigVersion, 2 = RESERVED (Two; a price is never edited), 3 = RESERVED (Three; a price is never deleted), 4 = RESERVED (Four; the list carries every column), 5 = the prices of a
--   model (Five): newest effective date first, with IsCurrent = 1 on the price in force today; a model has a few prices over the years, so it returns the whole list and is not paged.
-- Indexes used: UX_ModelPrice_Model_EffectiveFrom (the unique key (ModelId, EffectiveFrom) serves the list, the latest-price check and the cost lookup).
-- A CHECK constraint keeps every price non-negative.
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ModelPrice_NonNegative' AND parent_object_id = OBJECT_ID(N'AIAssistant.ModelPrice'))
    ALTER TABLE AIAssistant.ModelPrice WITH CHECK ADD CONSTRAINT CK_ModelPrice_NonNegative
        CHECK (InputPerMillion >= 0 AND OutputPerMillion >= 0 AND (CacheReadPerMillion IS NULL OR CacheReadPerMillion >= 0) AND (CacheWritePerMillion IS NULL OR CacheWritePerMillion >= 0));
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_ModelPrice_Manage
    @ActionId             int,
    @ModelId              int            = NULL,
    @EffectiveFrom        date           = NULL,
    @InputPerMillion      decimal(18, 6) = NULL,
    @OutputPerMillion     decimal(18, 6) = NULL,
    @CacheReadPerMillion  decimal(18, 6) = NULL,
    @CacheWritePerMillion decimal(18, 6) = NULL,
    @CreatedBy            int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- add a price
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @NewId int, @After nvarchar(max);

            IF NOT EXISTS (SELECT 1 FROM AIAssistant.Model WHERE Id = @ModelId)
                SET @NewId = -1;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.ModelPrice WITH (UPDLOCK, HOLDLOCK) WHERE ModelId = @ModelId AND EffectiveFrom >= @EffectiveFrom)
                SET @NewId = -2;
            ELSE
            BEGIN
                INSERT INTO AIAssistant.ModelPrice (ModelId, EffectiveFrom, Currency, InputPerMillion, OutputPerMillion, CacheReadPerMillion, CacheWritePerMillion, CreatedBy)
                VALUES (@ModelId, @EffectiveFrom, 'USD', @InputPerMillion, @OutputPerMillion, @CacheReadPerMillion, @CacheWritePerMillion, @CreatedBy);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);

                SELECT @After = (SELECT mp.Id, mp.ModelId, mp.EffectiveFrom, mp.Currency, mp.InputPerMillion, mp.OutputPerMillion, mp.CacheReadPerMillion, mp.CacheWritePerMillion
                                 FROM AIAssistant.ModelPrice AS mp WHERE mp.Id = @NewId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'ModelPrice', CAST(@NewId AS nvarchar(50)), N'Insert', NULL, @After, @CreatedBy);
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
    ELSE IF @ActionId = 2   -- reserved
        THROW 50003, 'A price is never edited; add a price with a later date. ActionId 2 is reserved.', 1;
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'A price is never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- reserved
        THROW 50003, 'The price list carries every column of a price; ActionId 4 is reserved.', 1;
    ELSE IF @ActionId = 5   -- the prices of a model (the whole list)
    BEGIN
        DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
        DECLARE @Current date = (SELECT TOP (1) mp.EffectiveFrom FROM AIAssistant.ModelPrice AS mp WHERE mp.ModelId = @ModelId AND mp.EffectiveFrom <= @Today ORDER BY mp.EffectiveFrom DESC);

        SELECT mp.Id, mp.ModelId, mp.EffectiveFrom, mp.Currency, mp.InputPerMillion, mp.OutputPerMillion, mp.CacheReadPerMillion, mp.CacheWritePerMillion, mp.CreatedBy, mp.CreatedAt,
               CAST(CASE WHEN mp.EffectiveFrom = @Current THEN 1 ELSE 0 END AS bit) AS IsCurrent
        FROM AIAssistant.ModelPrice AS mp
        WHERE mp.ModelId = @ModelId
        ORDER BY mp.EffectiveFrom DESC;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
