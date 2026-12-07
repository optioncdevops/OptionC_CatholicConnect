-- AIAssistant.usp_ApiCredential_Manage: API keys (platform key catalogue and the client keys of the accounts). Safe to run more than once.
-- Depends on 004. The cipher text is written only here (ActionId 1) and read only by ActionId 4, which the SERVICE uses to decrypt for a model call; no list returns it,
-- and neither the history nor the audit row ever contains it.
-- @ActionId, in ascending order with no gaps: 1 = add a key (DefaultNumber.One): a client key replaces the account's active client key (the old one becomes
--   Disabled with a 'Replaced' event, it is never deleted), 2 = change the status of a key (Two: 1 Active, 2 Invalid, 3 Disabled; a status of Active or Invalid also
--   stamps LastValidatedOn, because those come from a connection test), 3 = RESERVED (Three; keys are disabled, never deleted: the action ends in THROW),
--   4 = get one key for use by the service (Four): two result sets: the key with its provider (including the cipher text), then its allowed model ids,
--   5 = list keys (Five): a platform key list when @AccountId is NULL, otherwise the keys of that account; no key value is returned. Bounded and tiny (a few keys per
--   account, a few platform keys): it returns the whole list.
-- Every change writes an ApiCredentialEvent row and an audit row (without the cipher text) and bumps ConfigVersion. @ModelIds is a comma separated list; empty = every
-- active model of the provider.
-- Indexes used: IX_ApiCredential_AccountId, IX_ApiCredentialEvent_CredentialId, UX_ApiCredential_Platform_KeyRef.
CREATE OR ALTER PROCEDURE AIAssistant.usp_ApiCredential_Manage
    @ActionId     int,
    @Id           int            = NULL,
    @AccountId    int            = NULL,
    @ProviderId   int            = NULL,
    @Source       tinyint        = NULL,
    @Label        nvarchar(100)  = NULL,
    @KeyRef       nvarchar(100)  = NULL,
    @CipherText   varbinary(max) = NULL,
    @MasterKeyId  nvarchar(50)   = NULL,
    @Last4        nvarchar(8)    = NULL,
    @BaseUrl      nvarchar(500)  = NULL,
    @Status       tinyint        = NULL,
    @ExpiresOn    datetime2      = NULL,
    @ModelIds     nvarchar(max)  = NULL,
    @Detail       nvarchar(1000) = NULL,
    @CreatedBy    int            = NULL,
    @UpdatedBy    int            = NULL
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
                LastValidatedOn = CASE WHEN @Status IN (1, 2) THEN SYSUTCDATETIME() ELSE LastValidatedOn END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            DECLARE @Rows int = @@ROWCOUNT;

            IF @Rows > 0
            BEGIN
                INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy)
                VALUES (@Id, CASE @Status WHEN 1 THEN N'Tested' WHEN 2 THEN N'Failed' ELSE N'Disabled' END, @Detail, @UpdatedBy);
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
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
