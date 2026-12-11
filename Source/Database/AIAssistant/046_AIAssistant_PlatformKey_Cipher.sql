-- AIAssistant service, step 46: A PLATFORM KEY CAN BE ADDED FROM THE SCREEN (owner decision 2026-12-08: "where do I add a Platform Key?"). Safe to run more than once. Depends on 004, 009, 020.
-- Until now a platform key was only a NAME (KeyRef) in the database plus a value in user secrets (AIPlatformKeys:Keys:{KeyRef}); nothing created the row. Now staff add one on the AI Keys page and its VALUE is stored
-- ENCRYPTED in the database exactly like a client key (AES-256-GCM made by the service with the master key from user secrets; the cipher text is bound to its provider and master key id as associated data:
-- platform|{ProviderId}|{MasterKeyId}); no secret is needed in user secrets any more. The old route (KeyRef plus a settings value) keeps working.
--   1. CK_ApiCredential_Value is relaxed: a Source 1 (platform) row is valid with EITHER (KeyRef set, no cipher text) OR (cipher text, MasterKeyId and Last4 set, KeyRef NULL); either way it has no AccountId.
--      A Source 2 (client) row is unchanged: cipher text, no KeyRef, an account.
--   1b. UX_ApiCredential_Platform_KeyRef is re-created as a filtered unique index on KeyRef WHERE Source = 1 AND KeyRef IS NOT NULL: a platform key kept as cipher text has no KeyRef, and several of them must be allowed.
--   2. UX_ApiCredential_Platform_Label: one platform key label per provider (the filtered unique index is only created when no duplicate exists yet; the procedure refuses a duplicate either way).
--   3. usp_ApiCredential_Manage is re-created (CREATE OR ALTER) with every action of script 020 unchanged and ONE addition. Choice: a NEW ActionId rather than extending ActionId 1, because ActionId 1 has
--      no refusal codes and its platform branch is the KeyRef route that must keep working byte for byte; the new action has its own, and its own refusals.
--
-- AIAssistant.usp_ApiCredential_Manage. @ActionId, in ascending order with no gaps: 1 = add a key (DefaultNumber.One): a client key replaces the account's active client key (the old one becomes Disabled with a
--   'Replaced' event, it is never deleted); a platform key by KeyRef, 2 = change the status of a key (Two: 1 Active, 2 Invalid, 3 Disabled; returns RowsAffected, 0 when no such key; @IsTest = 1 stamps LastValidatedOn),
--   3 = RESERVED (Three; keys are disabled, never deleted: the action ends in THROW), 4 = get one key for use by the service (Four): two result sets: the key with its provider (including the cipher text, the
--   KeyRef and the master key id), then its allowed model ids, 5 = list keys (Five): a platform key list when @AccountId is NULL, otherwise the keys of that account; no key value is returned; bounded and tiny,
--   6 = list all keys (Six): one page then the total count; filters @AccountId, @ProviderId, @Source, @Status; @Search is a prefix of the label or of the account name; sort whitelist Label, AccountName, ProviderName,
--   Status, LastValidatedOn, CreatedAt (default CreatedAt, newest first), Id as the tie-breaker,
--   7 = NEW (Seven): add a PLATFORM key with cipher text: @ProviderId (an ACTIVE provider, else Id -1), @Label (unique among the platform keys of that provider, else Id -2, checked under UPDLOCK, HOLDLOCK inside the
--   transaction), @CipherText, @MasterKeyId, @Last4; no account, no KeyRef; an Added event and an audit row (without the cipher text) are written and ConfigVersion bumped; returns the new Id.
-- The cipher text, the master key id and the name of the settings entry (KeyRef) are never returned by any list; no history or audit row holds the cipher text.
-- Indexes used: IX_ApiCredential_AccountId, IX_ApiCredentialEvent_CredentialId, UX_ApiCredential_Platform_KeyRef, UX_ApiCredential_Platform_Label, IX_ApiCredential_ProviderId.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ApiCredential_Value' AND parent_object_id = OBJECT_ID(N'AIAssistant.ApiCredential') AND definition NOT LIKE N'%MasterKeyId%')
    ALTER TABLE AIAssistant.ApiCredential DROP CONSTRAINT CK_ApiCredential_Value;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ApiCredential_Value' AND parent_object_id = OBJECT_ID(N'AIAssistant.ApiCredential'))
    ALTER TABLE AIAssistant.ApiCredential WITH CHECK ADD CONSTRAINT CK_ApiCredential_Value CHECK
        ((Source = 1 AND AccountId IS NULL AND ((KeyRef IS NOT NULL AND CipherText IS NULL) OR (KeyRef IS NULL AND CipherText IS NOT NULL AND MasterKeyId IS NOT NULL AND Last4 IS NOT NULL)))
      OR (Source = 2 AND CipherText IS NOT NULL AND KeyRef IS NULL AND AccountId IS NOT NULL));
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ApiCredential_Platform_KeyRef' AND object_id = OBJECT_ID(N'AIAssistant.ApiCredential') AND filter_definition NOT LIKE N'%KeyRef%IS NOT NULL%')
    DROP INDEX UX_ApiCredential_Platform_KeyRef ON AIAssistant.ApiCredential;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ApiCredential_Platform_KeyRef' AND object_id = OBJECT_ID(N'AIAssistant.ApiCredential'))
    CREATE UNIQUE INDEX UX_ApiCredential_Platform_KeyRef ON AIAssistant.ApiCredential (KeyRef) WHERE Source = 1 AND KeyRef IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ApiCredential_Platform_Label' AND object_id = OBJECT_ID(N'AIAssistant.ApiCredential'))
BEGIN
    IF EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WHERE Source = 1 GROUP BY ProviderId, Label HAVING COUNT(1) > 1)
        PRINT N'UX_ApiCredential_Platform_Label was NOT created: two platform keys of one provider share a label. Rename one, then run this script again. usp_ApiCredential_Manage ActionId 7 refuses a duplicate label anyway.';
    ELSE
        CREATE UNIQUE INDEX UX_ApiCredential_Platform_Label ON AIAssistant.ApiCredential (ProviderId, Label) WHERE Source = 1;
END;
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

            IF @Source = 2
            BEGIN
                -- the new client key replaces the account's active one
                DECLARE @Replaced TABLE (CredentialId int NOT NULL);
                UPDATE AIAssistant.ApiCredential SET Status = 3, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME()
                OUTPUT inserted.Id INTO @Replaced (CredentialId)
                WHERE AccountId = @AccountId AND Source = 2 AND Status IN (1, 2);
                INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy)
                SELECT CredentialId, N'Replaced', N'Replaced by a new key.', @CreatedBy FROM @Replaced;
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
            SELECT @NewId AS Id;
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

                -- staff enabled a client key: the account keeps one active client key, so its other keys are disabled
                IF @IsTest = 0 AND @Status = 1
                BEGIN
                    DECLARE @Others TABLE (CredentialId int NOT NULL);
                    UPDATE o SET Status = 3, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                    OUTPUT inserted.Id INTO @Others (CredentialId)
                    FROM AIAssistant.ApiCredential AS o
                    INNER JOIN AIAssistant.ApiCredential AS k ON k.Id = @Id AND k.Source = 2 AND o.AccountId = k.AccountId AND o.Source = 2 AND o.Id <> k.Id AND o.Status IN (1, 2);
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
