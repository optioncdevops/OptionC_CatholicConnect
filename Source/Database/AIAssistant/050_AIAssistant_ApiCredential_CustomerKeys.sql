-- AIAssistant service, step 50: MANY OWN KEYS PER CUSTOMER, AT MOST ONE ACTIVE PER PROVIDER (owner decision 2026-12-08, see script 047). Safe to run more than once. Depends on 009, 015, 020, 046, 047.
-- Scripts 009, 020 and 046 created AIAssistant.usp_ApiCredential_Manage and script 015 AIAssistant.usp_CustomerKey_Add; this script re-creates both (CREATE OR ALTER) so no applied script is edited.
--
-- AIAssistant.usp_ApiCredential_Manage. @ActionId, in ascending order with no gaps (all of script 046 unchanged except the two marked CHANGED): 1 = add a key (DefaultNumber.One): CHANGED: a client key replaces ONLY the
--   account's active (or invalid) client key OF THE SAME PROVIDER (the old one becomes Disabled with a 'Replaced' event, it is never deleted; the account's keys of other providers are not touched, so a customer can hold
--   a Gemini key and a Grok key at the same time); the result row now has two columns: Id (the new key) and ReplacedKeyId (the key that was replaced, the newest when there were several, NULL when none); a platform key by KeyRef,
--   2 = change the status of a key (Two: 1 Active, 2 Invalid, 3 Disabled; RowsAffected, 0 when no such key; @IsTest = 1 stamps LastValidatedOn): CHANGED: when the key becomes Active (a staff enable or a connection test that
--   re-activates a disabled key) the account's OTHER client keys of the SAME PROVIDER that are Active or Invalid are disabled with a 'Replaced' event (before: every other client key of the account),
--   3 = RESERVED (Three; keys are disabled, never deleted: THROW), 4 = get one key for use by the service (Four, the only action that returns the cipher text), 5 = list keys (Five), 6 = list all keys (Six: one page then the
--   total count), 7 = add a platform key with cipher text (Seven; Id -1 provider not active, -2 label exists).
-- AIAssistant.usp_CustomerKey_Add (no ActionId, one unit of work): adds a client key through usp_ApiCredential_Manage ActionId 1 (so ONLY the previous key of the same provider is replaced), sets the account's KeyMode to 2 (the column
--   is kept for compatibility and means only "the account has an own key"; no access rule reads it) with a TenantAiAccountEvent row and a before/after ConfigAuditLog row when it changed. Result: one row with Id (the new key id, -1 = no such
--   account, -2 = the provider does not exist or is not active) and ReplacedKeyId (the key it replaced, or NULL). The cipher text is made by the service; the plain key never reaches SQL Server; no history or audit row holds it.
-- Indexes used: IX_ApiCredential_AccountId, IX_ApiCredentialEvent_CredentialId, UX_ApiCredential_Platform_KeyRef, UX_ApiCredential_Platform_Label, IX_ApiCredential_ProviderId, PK_TenantAiAccount, PK_Provider.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
CREATE OR ALTER PROCEDURE AIAssistant.usp_ApiCredential_Manage
    @ActionId       int,
    @Id             int            = NULL,
    @AccountId      int            = NULL,
    @ProviderId     int            = NULL,
    @Source         tinyint        = NULL,
    @Label          nvarchar(100)  = NULL,
    @KeyRef         nvarchar(100)  = NULL,
    @CipherText     varbinary(max) = NULL,
    @MasterKeyId    nvarchar(50)   = NULL,
    @Last4          nvarchar(8)    = NULL,
    @BaseUrl        nvarchar(500)  = NULL,
    @Status         tinyint        = NULL,
    @ExpiresOn      datetime2      = NULL,
    @ModelIds       nvarchar(max)  = NULL,
    @Detail         nvarchar(1000) = NULL,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @IsTest         bit            = 1,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NewId int, @After nvarchar(max), @Before nvarchar(max);

    IF @ActionId = 1        -- add a key
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @ReplacedKeyId int;
            IF @Source = 2
            BEGIN
                -- the new client key replaces the account's active (or invalid) client key OF THE SAME PROVIDER only; the account's keys of other providers are not touched
                DECLARE @Replaced TABLE (CredentialId int NOT NULL);
                UPDATE AIAssistant.ApiCredential SET Status = 3, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME()
                OUTPUT inserted.Id INTO @Replaced (CredentialId)
                WHERE AccountId = @AccountId AND ProviderId = @ProviderId AND Source = 2 AND Status IN (1, 2);
                INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy)
                SELECT CredentialId, N'Replaced', N'Replaced by a new key.', @CreatedBy FROM @Replaced;
                SELECT @ReplacedKeyId = MAX(CredentialId) FROM @Replaced;
            END;

            INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label, KeyRef, CipherText, MasterKeyId, Last4, BaseUrl, ExpiresOn, CreatedBy)
            VALUES (CASE WHEN @Source = 2 THEN @AccountId END, @ProviderId, @Source, @Label, CASE WHEN @Source = 1 THEN @KeyRef END, CASE WHEN @Source = 2 THEN @CipherText END,
                    CASE WHEN @Source = 2 THEN @MasterKeyId END, @Last4, @BaseUrl, @ExpiresOn, @CreatedBy);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO AIAssistant.ApiCredentialModel (CredentialId, ModelId)
            SELECT DISTINCT @NewId, m.Id
            FROM STRING_SPLIT(ISNULL(@ModelIds, N''), N',') AS s
            INNER JOIN AIAssistant.Model AS m ON m.Id = TRY_CAST(s.value AS int) AND m.ProviderId = @ProviderId;

            INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy) VALUES (@NewId, N'Added', @Detail, @CreatedBy);
            SELECT @After = (SELECT k.Id, k.AccountId, k.ProviderId, k.Source, k.Label, k.KeyRef, k.Last4, k.BaseUrl, k.Status, k.ExpiresOn
                             FROM AIAssistant.ApiCredential AS k WHERE k.Id = @NewId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'ApiCredential', CAST(@NewId AS nvarchar(50)), N'Insert', NULL, @After, @CreatedBy);
            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;

            COMMIT TRANSACTION;
            SELECT @NewId AS Id, @ReplacedKeyId AS ReplacedKeyId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- change the status of a key
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Before = (SELECT k.Id, k.Status, k.LastValidatedOn FROM AIAssistant.ApiCredential AS k WHERE k.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            UPDATE AIAssistant.ApiCredential
            SET Status = @Status,
                LastValidatedOn = CASE WHEN @IsTest = 1 AND @Status IN (1, 2) THEN SYSUTCDATETIME() ELSE LastValidatedOn END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            DECLARE @Rows int = @@ROWCOUNT;

            IF @Rows > 0
            BEGIN
                INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy)
                VALUES (@Id, CASE WHEN @IsTest = 1 THEN CASE @Status WHEN 1 THEN N'Tested' WHEN 2 THEN N'Failed' ELSE N'Disabled' END
                                  ELSE CASE @Status WHEN 1 THEN N'Enabled' ELSE N'Disabled' END END, @Detail, @UpdatedBy);

                -- staff enabled a client key: the account keeps ONE active client key PER PROVIDER, so only its other client keys of the SAME provider are disabled (its keys of other providers stay as they are)
                -- (also when a connection test re-activates a key: the one-active-per-provider rule holds for every way a key becomes Active)
                IF @Status = 1
                BEGIN
                    DECLARE @Others TABLE (CredentialId int NOT NULL);
                    UPDATE o SET Status = 3, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                    OUTPUT inserted.Id INTO @Others (CredentialId)
                    FROM AIAssistant.ApiCredential AS o
                    INNER JOIN AIAssistant.ApiCredential AS k ON k.Id = @Id AND k.Source = 2 AND o.AccountId = k.AccountId AND o.ProviderId = k.ProviderId AND o.Source = 2 AND o.Id <> k.Id AND o.Status IN (1, 2);
                    INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy)
                    SELECT CredentialId, N'Replaced', N'Replaced by an enabled key.', @UpdatedBy FROM @Others;
                END;

                SELECT @After = (SELECT k.Id, k.Status, k.LastValidatedOn FROM AIAssistant.ApiCredential AS k WHERE k.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'ApiCredential', CAST(@Id AS nvarchar(50)), N'Status', @Before, @After, @UpdatedBy);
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
    ELSE IF @ActionId = 3   -- reserved: keys are disabled, never deleted
        THROW 50003, 'A key is disabled with Status = 3 and never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- get one key for the service (includes the cipher text)
    BEGIN
        SELECT k.Id, k.AccountId, k.ProviderId, p.Code AS ProviderCode, p.Kind AS ProviderKind, k.Source, k.Label, k.KeyRef, k.CipherText, k.MasterKeyId, k.Last4,
               ISNULL(k.BaseUrl, p.BaseUrl) AS BaseUrl, k.Status, k.LastValidatedOn, k.ExpiresOn
        FROM AIAssistant.ApiCredential AS k
        INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
        WHERE k.Id = @Id;

        SELECT ModelId FROM AIAssistant.ApiCredentialModel WHERE CredentialId = @Id ORDER BY ModelId;
    END
    ELSE IF @ActionId = 5   -- list keys, no key value
        SELECT k.Id, k.AccountId, k.ProviderId, p.Name AS ProviderName, k.Source, k.Label, k.KeyRef, k.Last4, k.BaseUrl, k.Status, k.LastValidatedOn, k.ExpiresOn, k.CreatedAt
        FROM AIAssistant.ApiCredential AS k
        INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
        WHERE (@AccountId IS NULL AND k.Source = 1) OR (@AccountId IS NOT NULL AND k.AccountId = @AccountId)
        ORDER BY k.Id DESC;
    ELSE IF @ActionId = 6   -- list all keys: one page, then the total count (no cipher text, no key reference)
    BEGIN
        SELECT k.Id, k.AccountId, ISNULL(ap.Name, ad.Name) AS AccountName, k.ProviderId, p.Name AS ProviderName, k.Source, k.Label, k.Last4, k.Status, k.LastValidatedOn, k.ExpiresOn, k.CreatedAt
        FROM AIAssistant.ApiCredential AS k
        INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
        LEFT JOIN AIAssistant.TenantAiAccount AS a ON a.Id = k.AccountId
        LEFT JOIN dbo.Diocese AS ad ON ad.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
        WHERE (@AccountId IS NULL OR k.AccountId = @AccountId) AND (@ProviderId IS NULL OR k.ProviderId = @ProviderId)
          AND (@Source IS NULL OR k.Source = @Source) AND (@Status IS NULL OR k.Status = @Status)
          AND (@Search IS NULL OR k.Label LIKE @Search + N'%' OR ISNULL(ap.Name, ad.Name) LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'Label' AND @SortDescending = 1 THEN k.Label END DESC,
                 CASE WHEN @SortBy = N'Label' AND @SortDescending = 0 THEN k.Label END ASC,
                 CASE WHEN @SortBy = N'AccountName' AND @SortDescending = 1 THEN ISNULL(ap.Name, ad.Name) END DESC,
                 CASE WHEN @SortBy = N'AccountName' AND @SortDescending = 0 THEN ISNULL(ap.Name, ad.Name) END ASC,
                 CASE WHEN @SortBy = N'ProviderName' AND @SortDescending = 1 THEN p.Name END DESC,
                 CASE WHEN @SortBy = N'ProviderName' AND @SortDescending = 0 THEN p.Name END ASC,
                 CASE WHEN @SortBy = N'Status' AND @SortDescending = 1 THEN k.Status END DESC,
                 CASE WHEN @SortBy = N'Status' AND @SortDescending = 0 THEN k.Status END ASC,
                 CASE WHEN @SortBy = N'LastValidatedOn' AND @SortDescending = 1 THEN k.LastValidatedOn END DESC,
                 CASE WHEN @SortBy = N'LastValidatedOn' AND @SortDescending = 0 THEN k.LastValidatedOn END ASC,
                 CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 0 THEN k.CreatedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, N'CreatedAt') NOT IN (N'Label', N'AccountName', N'ProviderName', N'Status', N'LastValidatedOn')
                       AND (@SortBy IS NULL OR @SortBy <> N'CreatedAt' OR @SortDescending = 1) THEN k.CreatedAt END DESC,
                 k.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.ApiCredential AS k
        INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
        LEFT JOIN AIAssistant.TenantAiAccount AS a ON a.Id = k.AccountId
        LEFT JOIN dbo.Diocese AS ad ON ad.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
        WHERE (@AccountId IS NULL OR k.AccountId = @AccountId) AND (@ProviderId IS NULL OR k.ProviderId = @ProviderId)
          AND (@Source IS NULL OR k.Source = @Source) AND (@Status IS NULL OR k.Status = @Status)
          AND (@Search IS NULL OR k.Label LIKE @Search + N'%' OR ISNULL(ap.Name, ad.Name) LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- add a platform key whose value is stored as cipher text
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM AIAssistant.Provider WHERE Id = @ProviderId AND IsActive = 1)
                SET @NewId = -1;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WITH (UPDLOCK, HOLDLOCK) WHERE Source = 1 AND ProviderId = @ProviderId AND Label = @Label)
                SET @NewId = -2;
            ELSE
            BEGIN
                INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label, KeyRef, CipherText, MasterKeyId, Last4, BaseUrl, ExpiresOn, CreatedBy)
                VALUES (NULL, @ProviderId, 1, @Label, NULL, @CipherText, @MasterKeyId, @Last4, @BaseUrl, @ExpiresOn, @CreatedBy);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);

                INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy) VALUES (@NewId, N'Added', @Detail, @CreatedBy);
                SELECT @After = (SELECT k.Id, k.AccountId, k.ProviderId, k.Source, k.Label, k.Last4, k.BaseUrl, k.Status, k.ExpiresOn
                                 FROM AIAssistant.ApiCredential AS k WHERE k.Id = @NewId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'ApiCredential', CAST(@NewId AS nvarchar(50)), N'Insert', NULL, @After, @CreatedBy);
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            END;

            COMMIT TRANSACTION;
            SELECT @NewId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_CustomerKey_Add
    @AccountId   int,
    @ProviderId  int,
    @Label       nvarchar(100),
    @CipherText  varbinary(max),
    @MasterKeyId nvarchar(50),
    @Last4       nvarchar(8),
    @CreatedBy   int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount WHERE Id = @AccountId)
    BEGIN
        SELECT CAST(-1 AS int) AS Id, CAST(NULL AS int) AS ReplacedKeyId;
        RETURN;
    END;

    IF NOT EXISTS (SELECT 1 FROM AIAssistant.Provider WHERE Id = @ProviderId AND IsActive = 1)
    BEGIN
        SELECT CAST(-2 AS int) AS Id, CAST(NULL AS int) AS ReplacedKeyId;
        RETURN;
    END;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @Added TABLE (Id int NOT NULL, ReplacedKeyId int NULL);
        INSERT INTO @Added (Id, ReplacedKeyId)
        EXEC AIAssistant.usp_ApiCredential_Manage @ActionId = 1, @AccountId = @AccountId, @ProviderId = @ProviderId, @Source = 2, @Label = @Label, @CipherText = @CipherText,
                                                  @MasterKeyId = @MasterKeyId, @Last4 = @Last4, @CreatedBy = @CreatedBy;
        DECLARE @NewId int = (SELECT TOP (1) Id FROM @Added), @ReplacedKeyId int = (SELECT TOP (1) ReplacedKeyId FROM @Added);

        IF EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount WHERE Id = @AccountId AND KeyMode <> 2)
        BEGIN
            DECLARE @Before nvarchar(max) = (SELECT a.* FROM AIAssistant.TenantAiAccount AS a WHERE a.Id = @AccountId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            UPDATE AIAssistant.TenantAiAccount SET KeyMode = 2, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @AccountId;
            DECLARE @After nvarchar(max) = (SELECT a.* FROM AIAssistant.TenantAiAccount AS a WHERE a.Id = @AccountId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy)
            VALUES (@AccountId, N'Updated', N'Key mode set to the customer''s own key.', @CreatedBy);
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'TenantAiAccount', CAST(@AccountId AS nvarchar(50)), N'Update', @Before, @After, @CreatedBy);
        END;

        COMMIT TRANSACTION;
        SELECT @NewId AS Id, @ReplacedKeyId AS ReplacedKeyId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
