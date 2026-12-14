-- AIAssistant service, step 74: EDIT THE WHOLE KEY (owner request 2026-12-10: the key dialog "Edit Limit And Models" becomes "Edit Key" and also changes the label and the key value). Safe to run more than once.
-- Depends on 002, 004, 046, 053 and 071 (apply the scripts in number order: Apply-AIAssistantScripts.ps1 -Mode Apply -FromNumber 73 applies 073 and this one).
-- Script 071 created AIAssistant.usp_ApiCredential_Manage; this script re-creates it (CREATE OR ALTER) so no applied script is edited. Only ActionId 8 changes and ActionId 9 is new; the parameters of the
-- procedure are exactly those of script 071 (@Label, @CipherText, @MasterKeyId and @Last4 were already there for the add). usp_ApiCredentialModel_Apply, usp_ApiCredentialLimit_Apply and usp_CustomerKey_Add are NOT touched.
-- Running 071 again after this script would bring the old ActionId 8 back: apply in number order.
--
-- AIAssistant.usp_ApiCredential_Manage. @ActionId, in ascending order with no gaps: 1 = add a key (DefaultNumber.One), 2 = status (Two), 3 = RESERVED (Three: a key is never deleted), 4 = get one for the service
--   with its cipher text (Four), 5 = list the keys of one account or the platform keys (Five), 6 = list all keys, one page (Six), 7 = add a platform key (Seven), 8 = EDIT A KEY (Eight, CHANGED), 9 = get the
--   header of a key for the edit (Nine, NEW); any other value = THROW 50001. ActionIds 1 to 7 are exactly as in script 071.
--   8 = edit a key, ONE transaction. @Id = the key, @UpdatedBy = the staff user. It is a full replacement of the token limit (@TokenLimit, @LimitPeriod) and of the model set (@ModelIds, @NewModelCodes), as in 071, and since
--       this script also of:
--       @Label       NULL = keep the stored label; otherwise trimmed. Blank = -5. A PLATFORM key refuses a label another platform key of the same provider already has (-2, checked under UPDLOCK, HOLDLOCK like the add);
--                    a client key has no such rule (the add has none).
--       @CipherText  NULL = keep the stored key. A value replaces the key: it needs @MasterKeyId and @Last4 too (otherwise -6; nothing is written), the new CipherText, MasterKeyId and Last4 are stored,
--                    LastValidatedOn is cleared (the new key is untested), an Invalid key becomes Active again and a Disabled key stays Disabled; a platform key that was only a name (KeyRef) becomes a stored key
--                    (KeyRef NULL, the check constraint CK_ApiCredential_Value of script 046). The cipher text is bound by the SERVICE to the key's owner (AES-GCM associated data) before it gets here; this procedure
--                    never sees a plain key. NEITHER THE CIPHER TEXT NOR THE KEY APPEARS in the audit row, the key event or any result set.
--       Result (one row, RowsAffected): 1 done, 0 no such key, -2 a platform key of the provider already has the label, -3 a model is invalid, -4 the limit is invalid, -5 the label is blank, -6 the key value is incomplete.
--       Audit: one ConfigAuditLog row (Before and After JSON: Id, Label, Last4, Status, TokenLimit, LimitPeriod, ModelIds; no cipher text), one ApiCredentialEvent 'Updated' and, when the key value was replaced, one
--       ApiCredentialEvent 'KeyReplaced' ("The key value was replaced."); ConfigVersion is bumped once.
--   9 = get the header of a key for the edit (no cipher text): Id, AccountId, ProviderId, Source, Label; no row when the key does not exist. The service needs it to bind the new cipher text to the right owner.
-- Indexes used: PK_ApiCredential, UX_ApiCredential_Platform_Label (the label check), PK_ApiCredentialModel, UX_Model_Provider_ModelCode, PK_Model.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_ApiCredential_Manage
    @ActionId             int,
    @Id                   int            = NULL,
    @AccountId            int            = NULL,
    @ProviderId           int            = NULL,
    @Source               tinyint        = NULL,
    @Label                nvarchar(100)  = NULL,
    @KeyRef               nvarchar(100)  = NULL,
    @CipherText           varbinary(max) = NULL,
    @MasterKeyId          nvarchar(50)   = NULL,
    @Last4                nvarchar(8)    = NULL,
    @BaseUrl              nvarchar(500)  = NULL,
    @Status               tinyint        = NULL,
    @ExpiresOn            datetime2      = NULL,
    @ModelIds             nvarchar(max)  = NULL,
    @Detail               nvarchar(1000) = NULL,
    @CreatedBy            int            = NULL,
    @UpdatedBy            int            = NULL,
    @IsTest               bit            = 1,
    @PageNumber           int            = 1,
    @PageSize             int            = 10,
    @Search               nvarchar(100)  = NULL,
    @SortBy               nvarchar(50)   = NULL,
    @SortDescending       bit            = 0,
    @TokenLimit           bigint         = NULL,
    @LimitPeriod          tinyint        = NULL,
    @NewModelCodes        nvarchar(max)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NewId int, @After nvarchar(max), @Before nvarchar(max), @Out int;

    IF @ActionId = 1        -- add a key
    BEGIN
        -- every expected refusal is found before the first write (this action is reached through INSERT ... EXEC by usp_CustomerKey_Add, where a ROLLBACK is not allowed)
        EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = NULL, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0
        BEGIN
            SELECT @Out AS Id, CAST(NULL AS int) AS ReplacedKeyId;
            RETURN;
        END;
        EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = NULL, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
                                                      @ReplaceAll = 0, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0
        BEGIN
            SELECT @Out AS Id, CAST(NULL AS int) AS ReplacedKeyId;
            RETURN;
        END;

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

            -- the models the key was bought for (a typed new code is created here), then the key's own token limit
            EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = @NewId, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
                                                          @ReplaceAll = 0, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT;
            IF @Out < 0 THROW 50004, 'The model check passed before the write and failed inside the transaction.', 1;
            EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = @NewId, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT;
            IF @Out < 0 THROW 50004, 'The limit check passed before the write and failed inside the transaction.', 1;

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
    ELSE IF @ActionId = 5   -- list keys, no key value; then the models of the listed keys
    BEGIN
        SELECT k.Id, k.AccountId, k.ProviderId, p.Name AS ProviderName, k.Source, k.Label, k.KeyRef, k.Last4, k.BaseUrl, k.Status, k.LastValidatedOn, k.ExpiresOn, k.CreatedAt,
               li.TokenLimit, li.LimitPeriod, li.TokensUsed, li.TokensRemaining
        FROM AIAssistant.ApiCredential AS k
        INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
        CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li
        WHERE (@AccountId IS NULL AND k.Source = 1) OR (@AccountId IS NOT NULL AND k.AccountId = @AccountId)
        ORDER BY k.Id DESC;

        SELECT k.Id AS KeyId, m.Id AS ModelId, m.ModelCode, m.DisplayName, m.SizeTier
        FROM AIAssistant.ApiCredential AS k
        INNER JOIN AIAssistant.ApiCredentialModel AS cm ON cm.CredentialId = k.Id
        INNER JOIN AIAssistant.Model AS m ON m.Id = cm.ModelId
        WHERE (@AccountId IS NULL AND k.Source = 1) OR (@AccountId IS NOT NULL AND k.AccountId = @AccountId)
        ORDER BY k.Id DESC, ISNULL(m.SizeTier, 255), m.DisplayName, m.Id;
    END
    ELSE IF @ActionId = 6   -- list all keys: one page, then the total count, then the models of the page (no cipher text, no key reference)
    BEGIN
        DECLARE @Page TABLE (Ord int IDENTITY(1, 1) NOT NULL PRIMARY KEY, KeyId int NOT NULL);
        INSERT INTO @Page (KeyId)
        SELECT k.Id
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

        SELECT k.Id, k.AccountId, ISNULL(ap.Name, ad.Name) AS AccountName, k.ProviderId, p.Name AS ProviderName, k.Source, k.Label, k.Last4, k.Status, k.LastValidatedOn, k.ExpiresOn, k.CreatedAt,
               li.TokenLimit, li.LimitPeriod, li.TokensUsed, li.TokensRemaining
        FROM @Page AS pg
        INNER JOIN AIAssistant.ApiCredential AS k ON k.Id = pg.KeyId
        INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
        LEFT JOIN AIAssistant.TenantAiAccount AS a ON a.Id = k.AccountId
        LEFT JOIN dbo.Diocese AS ad ON ad.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
        CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li
        ORDER BY pg.Ord
        OPTION (FORCE ORDER, LOOP JOIN, RECOMPILE);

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

        SELECT pg.KeyId, m.Id AS ModelId, m.ModelCode, m.DisplayName, m.SizeTier
        FROM @Page AS pg
        INNER JOIN AIAssistant.ApiCredentialModel AS cm ON cm.CredentialId = pg.KeyId
        INNER JOIN AIAssistant.Model AS m ON m.Id = cm.ModelId
        ORDER BY pg.Ord, ISNULL(m.SizeTier, 255), m.DisplayName, m.Id;
    END
    ELSE IF @ActionId = 7   -- add a platform key whose value is stored as cipher text
    BEGIN
        EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = NULL, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0
        BEGIN
            SELECT @Out AS Id;
            RETURN;
        END;
        EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = NULL, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
                                                      @ReplaceAll = 0, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0 AND EXISTS (SELECT 1 FROM AIAssistant.Provider WHERE Id = @ProviderId AND IsActive = 1)
        BEGIN
            SELECT @Out AS Id;
            RETURN;
        END;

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

                EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = @NewId, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
                                                              @ReplaceAll = 0, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT;
                IF @Out < 0 THROW 50004, 'The model check passed before the write and failed inside the transaction.', 1;
                EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = @NewId, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT;
                IF @Out < 0 THROW 50004, 'The limit check passed before the write and failed inside the transaction.', 1;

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
    END
    ELSE IF @ActionId = 8   -- edit a key: label, key value, token limit and models, one transaction
    BEGIN
        DECLARE @KeyProviderId int, @KeySource tinyint;
        SELECT @KeyProviderId = k.ProviderId, @KeySource = k.Source FROM AIAssistant.ApiCredential AS k WHERE k.Id = @Id;
        IF @KeyProviderId IS NULL
        BEGIN
            SELECT CAST(0 AS int) AS RowsAffected;
            RETURN;
        END;

        -- the label (NULL = keep it; blank is refused) and the key value (NULL = keep it; a value needs its master key id and last characters) are checked before anything is written
        SET @Label = LTRIM(RTRIM(@Label));
        IF @Label IS NOT NULL AND @Label = N''
        BEGIN
            SELECT CAST(-5 AS int) AS RowsAffected;
            RETURN;
        END;
        IF @CipherText IS NOT NULL AND (DATALENGTH(@CipherText) = 0 OR ISNULL(@MasterKeyId, N'') = N'' OR ISNULL(@Last4, N'') = N'')
        BEGIN
            SELECT CAST(-6 AS int) AS RowsAffected;
            RETURN;
        END;

        EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = @Id, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0
        BEGIN
            SELECT @Out AS RowsAffected;
            RETURN;
        END;
        EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = @Id, @ProviderId = @KeyProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
                                                      @ReplaceAll = 1, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0
        BEGIN
            SELECT @Out AS RowsAffected;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            -- a platform key keeps a label that is unique within its provider (the same rule and the same lock as the add)
            IF @KeySource = 1 AND @Label IS NOT NULL
               AND EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WITH (UPDLOCK, HOLDLOCK) WHERE Source = 1 AND ProviderId = @KeyProviderId AND Label = @Label AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT CAST(-2 AS int) AS RowsAffected;
                RETURN;
            END;

            SELECT @Before = (SELECT k.Id, k.Label, k.Last4, k.Status, li.TokenLimit, li.LimitPeriod, (SELECT x.ModelId FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = k.Id ORDER BY x.ModelId FOR JSON PATH) AS ModelIds
                              FROM AIAssistant.ApiCredential AS k CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li WHERE k.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = @Id, @ProviderId = @KeyProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
                                                          @ReplaceAll = 1, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT;
            IF @Out < 0 THROW 50004, 'The model check passed before the write and failed inside the transaction.', 1;
            EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = @Id, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT;
            IF @Out < 0 THROW 50004, 'The limit check passed before the write and failed inside the transaction.', 1;

            -- the label and, when a new key value came, the key: its validation time is cleared (it is untested), an Invalid key is Active again and a Disabled key stays Disabled
            UPDATE AIAssistant.ApiCredential
            SET Label = ISNULL(@Label, Label),
                CipherText = ISNULL(@CipherText, CipherText),
                MasterKeyId = CASE WHEN @CipherText IS NOT NULL THEN @MasterKeyId ELSE MasterKeyId END,
                Last4 = CASE WHEN @CipherText IS NOT NULL THEN @Last4 ELSE Last4 END,
                KeyRef = CASE WHEN @CipherText IS NOT NULL THEN NULL ELSE KeyRef END,
                LastValidatedOn = CASE WHEN @CipherText IS NOT NULL THEN NULL ELSE LastValidatedOn END,
                Status = CASE WHEN @CipherText IS NOT NULL AND Status = 2 THEN CAST(1 AS tinyint) ELSE Status END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            SELECT @After = (SELECT k.Id, k.Label, k.Last4, k.Status, li.TokenLimit, li.LimitPeriod, (SELECT x.ModelId FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = k.Id ORDER BY x.ModelId FOR JSON PATH) AS ModelIds
                             FROM AIAssistant.ApiCredential AS k CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li WHERE k.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy) VALUES (@Id, N'Updated', ISNULL(@Detail, N'Key details saved.'), @UpdatedBy);
            IF @CipherText IS NOT NULL
                INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy) VALUES (@Id, N'KeyReplaced', N'The key value was replaced.', @UpdatedBy);
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'ApiCredential', CAST(@Id AS nvarchar(50)), N'Update', @Before, @After, @UpdatedBy);
            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;

            COMMIT TRANSACTION;
            SELECT CAST(1 AS int) AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 9   -- the header of a key for the edit: who owns it and what it is called, never the cipher text
    BEGIN
        SELECT k.Id, k.AccountId, k.ProviderId, k.Source, k.Label
        FROM AIAssistant.ApiCredential AS k
        WHERE k.Id = @Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
