-- AIAssistant.usp_Provider_Manage, step 40: STAFF CAN ADD AN OPENAI COMPATIBLE PROVIDER (owner decision 2026-12-08). Safe to run more than once. Depends on 002, 021.
-- Script 021 created this procedure with ActionId 1 RESERVED (a provider was not added by staff). This script re-creates it (CREATE OR ALTER) with every other action of 021 unchanged:
--
-- @ActionId, in ascending order with no gaps: 1 = ADD A PROVIDER (DefaultNumber.One, was reserved): kind 4 ONLY (an OpenAI compatible API: the service already has the adapter), a name, a code of the characters
--   a-z, 0-9 and - (at most 50), and an https BaseUrl that includes the version path (for example https://api.x.ai/v1). Id -1 = a provider with this code already exists (checked under UPDLOCK, HOLDLOCK
--   inside the transaction; the unique index UX_Provider_Code is the backstop), Id -2 = the kind is not 4, the code is not a slug, the name is blank or the BaseUrl is not an https address; returns the new Id.
--   The new provider is Active with HasAdapter 1. A ConfigAuditLog row is written and ConfigVersion bumped in the same transaction. The API has already screened the URL with OutboundUrlPolicy
--   (no credentials, no query, no private or loopback address); this procedure keeps only the shape guard, so a direct call cannot store a non-https address.
--   2 = update a provider (Two): display name, base URL (NULL = the provider's public endpoint) and the active flag; returns RowsAffected (0 = no such provider),
--   3 = RESERVED (Three; providers are deactivated, never deleted: the action ends in THROW),
--   4 = get one provider (Four), 5 = the provider catalogue (Five): every provider with its number of models and of active models; bounded and tiny, so it returns the whole list and is not paged.
-- Indexes used: PK_Provider, UX_Provider_Code, IX_Model_ProviderId.
CREATE OR ALTER PROCEDURE AIAssistant.usp_Provider_Manage
    @ActionId  int,
    @Id        int           = NULL,
    @Name      nvarchar(100) = NULL,
    @BaseUrl   nvarchar(500) = NULL,
    @IsActive  bit           = NULL,
    @UpdatedBy int           = NULL,
    @Code      nvarchar(50)  = NULL,
    @Kind      tinyint       = NULL,
    @CreatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- add a provider (kind 4 only)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @NewId int, @AddAfter nvarchar(max);

            IF @Kind IS NULL OR @Kind <> 4
               OR @Code IS NULL OR LEN(@Code) = 0 OR (@Code COLLATE Latin1_General_BIN) LIKE N'%[^a-z0-9-]%'
               OR @Name IS NULL OR LEN(LTRIM(RTRIM(@Name))) = 0
               OR @BaseUrl IS NULL OR @BaseUrl NOT LIKE N'https://_%'
                SET @NewId = -2;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.Provider WITH (UPDLOCK, HOLDLOCK) WHERE Code = @Code)
                SET @NewId = -1;
            ELSE
            BEGIN
                INSERT INTO AIAssistant.Provider (Code, Name, Kind, BaseUrl, HasAdapter, IsActive, CreatedBy)
                VALUES (@Code, LTRIM(RTRIM(@Name)), @Kind, @BaseUrl, 1, 1, @CreatedBy);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);

                SELECT @AddAfter = (SELECT p.Id, p.Code, p.Name, p.Kind, p.BaseUrl, p.HasAdapter, p.IsActive FROM AIAssistant.Provider AS p WHERE p.Id = @NewId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'Provider', CAST(@NewId AS nvarchar(50)), N'Insert', NULL, @AddAfter, @CreatedBy);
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
