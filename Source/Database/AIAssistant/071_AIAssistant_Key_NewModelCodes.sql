-- AIAssistant service, step 71: SEVERAL NEW MODEL CODES ON ONE KEY (owner / frontend change 2026-12-09: the key dialog lets staff type several model codes at once; each code that does not exist for the key's
-- provider is created as an active model, the rest are reused). Safe to run more than once. Depends on 002, 022, 041, 053.
-- Script 053 created AIAssistant.usp_ApiCredentialModel_Apply, usp_ApiCredential_Manage and usp_CustomerKey_Add with ONE typed code (@NewModelCode) and its display name (@NewModelDisplayName); this script
-- re-creates all three (CREATE OR ALTER) with ONE list parameter instead, so no applied script is edited. The two old parameters are GONE (the display name of a new model is its code; staff rename it on AI Providers & Models).
-- Running 053 again after this script would bring the old signatures back: apply the scripts in number order (Apply-AIAssistantScripts.ps1 does).
--
-- AIAssistant.usp_ApiCredentialModel_Apply(@CredentialId, @ProviderId, @ModelIds, @NewModelCodes, @ReplaceAll, @ActorId, @Outcome OUTPUT, @ValidateOnly = 0): no ActionId (single purpose), NO TRANSACTION of its own
--   (the caller wraps it, XACT_ABORT ON). @ModelIds is a comma list of ids (empty or NULL = none), as before. @NewModelCodes is a COMMA LIST of model codes (empty or NULL = none): it is split with STRING_SPLIT, never
--   concatenated into SQL text, and EVERY code is validated here again (the API validator is the first line, this is the second):
--     each token is trimmed (spaces) and must be 1 to 100 characters, start with a letter or digit and hold only letters, digits and . _ : / - (the hyphen is written first in the LIKE set, where it is a literal; the pattern ^[A-Za-z0-9][A-Za-z0-9._:/\-]*$ of the AI Providers page; the
--     comma, the separator, can never be part of a code; checked in a binary collation so a letter range cannot match an accented letter); at most 20 codes; the codes distinct without regard to case; and
--     the ids plus the codes at most 50 in total (the models of one key). Anything else = @Outcome -3 and NOTHING is written.
--   Each code that does not exist for @ProviderId is CREATED as an active AIAssistant.Model (SizeTier 2 Medium, display name = the code, no price, no limits) with one ConfigAuditLog row per model and ONE
--   ConfigVersion bump, under UPDLOCK, HOLDLOCK (two concurrent adds cannot create the same code twice); a code that exists and is ACTIVE is reused; a code that exists but is INACTIVE = -3 (staff reactivate it first).
--   The key is then linked to the chosen ids plus all those models through AIAssistant.ApiCredentialModel (the key's restriction: no row = every active model of the provider, script 048). @ReplaceAll = 1 (an edit)
--   replaces the key's rows by exactly that set; 0 (an add) only inserts. @ValidateOnly = 1 checks and writes nothing (usp_CustomerKey_Add reaches usp_ApiCredential_Manage through INSERT ... EXEC, where a ROLLBACK is
--   not allowed, so every expected refusal is found BEFORE the first write).
--   @Outcome 0 ok, -3 a model id or a code is invalid (see above).
-- AIAssistant.usp_ApiCredential_Manage: ActionIds 1 to 8 exactly as in script 053 (1 add, 2 status, 3 RESERVED, 4 get one for the service, 5 list, 6 list all, 7 add a platform key, 8 update a key; unknown = THROW); the only
--   change is the parameter: @NewModelCodes nvarchar(max) replaces @NewModelCode and @NewModelDisplayName, passed to usp_ApiCredentialModel_Apply. Id / RowsAffected -3 now also means a bad or duplicate code, more than
--   20 codes or more than 50 models.
-- AIAssistant.usp_CustomerKey_Add (no ActionId, one unit of work): as script 053 with @NewModelCodes in place of the two old parameters.
-- Indexes used: PK_ApiCredentialModel, UX_Model_Provider_ModelCode (the existence check and the duplicate guard), PK_Model, IX_ApiCredential_AccountId, PK_TenantAiAccount, PK_Provider.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_ApiCredentialModel_Apply
    @CredentialId   int,
    @ProviderId     int,
    @ModelIds       nvarchar(max),
    @NewModelCodes  nvarchar(max),
    @ReplaceAll     bit,
    @ActorId        int,
    @Outcome        int OUTPUT,
    @ValidateOnly   bit = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Outcome = 0;
    DECLARE @Ids TABLE (ModelId int NOT NULL PRIMARY KEY);
    DECLARE @Raw TABLE (Code nvarchar(max) NOT NULL);
    DECLARE @Codes TABLE (Code nvarchar(100) NOT NULL PRIMARY KEY);

    -- a token of the id list that is not a whole number is invalid, not ignored
    IF EXISTS (SELECT 1 FROM STRING_SPLIT(ISNULL(@ModelIds, N''), N',') AS s WHERE LTRIM(RTRIM(s.value)) <> N'' AND TRY_CAST(LTRIM(RTRIM(s.value)) AS int) IS NULL)
    BEGIN
        SET @Outcome = -3;
        RETURN;
    END;
    INSERT INTO @Ids (ModelId)
    SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(s.value)) AS int) FROM STRING_SPLIT(ISNULL(@ModelIds, N''), N',') AS s WHERE LTRIM(RTRIM(s.value)) <> N'';

    IF EXISTS (SELECT 1 FROM @Ids AS i LEFT JOIN AIAssistant.Model AS m ON m.Id = i.ModelId AND m.ProviderId = @ProviderId AND m.IsActive = 1 WHERE m.Id IS NULL)
    BEGIN
        SET @Outcome = -3;
        RETURN;
    END;

    -- the typed codes: split, trim, then validate EVERY token (an empty token, one that is too long, one with a character a code never has, a repeat without regard to case)
    IF LTRIM(RTRIM(ISNULL(@NewModelCodes, N''))) <> N''
        INSERT INTO @Raw (Code) SELECT LTRIM(RTRIM(s.value)) FROM STRING_SPLIT(@NewModelCodes, N',') AS s;

    IF (SELECT COUNT(1) FROM @Raw) > 20
       OR EXISTS (SELECT 1 FROM @Raw AS r
                  WHERE r.Code = N'' OR LEN(r.Code) > 100
                     OR r.Code COLLATE Latin1_General_BIN2 NOT LIKE N'[A-Za-z0-9]%'
                     OR r.Code COLLATE Latin1_General_BIN2 LIKE N'%[^-A-Za-z0-9._:/]%')
       OR EXISTS (SELECT 1 FROM @Raw AS r GROUP BY r.Code COLLATE Latin1_General_100_CI_AS HAVING COUNT(1) > 1)
    BEGIN
        SET @Outcome = -3;
        RETURN;
    END;
    INSERT INTO @Codes (Code) SELECT r.Code FROM @Raw AS r;

    -- the models of one key: the chosen ids plus the typed codes, at most 50
    IF (SELECT COUNT(1) FROM @Ids) + (SELECT COUNT(1) FROM @Codes) > 50
    BEGIN
        SET @Outcome = -3;
        RETURN;
    END;

    -- a typed code that exists for the provider must be active (an inactive model is reactivated by staff first)
    IF EXISTS (SELECT 1 FROM @Codes AS c INNER JOIN AIAssistant.Model AS m ON m.ProviderId = @ProviderId AND m.ModelCode = c.Code WHERE m.IsActive = 0)
    BEGIN
        SET @Outcome = -3;
        RETURN;
    END;
    IF @ValidateOnly = 1
        RETURN;

    DECLARE @Now datetime2 = SYSUTCDATETIME();
    DECLARE @Created TABLE (ModelId int NOT NULL, ModelCode nvarchar(100) NOT NULL);
    IF EXISTS (SELECT 1 FROM @Codes)
    BEGIN
        -- lock the provider's code range, create the codes that do not exist yet (set-based, one statement), then link every code to the key
        INSERT INTO AIAssistant.Model (ProviderId, ModelCode, DisplayName, SizeTier, IsActive, CreatedBy)
        OUTPUT inserted.Id, inserted.ModelCode INTO @Created (ModelId, ModelCode)
        SELECT @ProviderId, c.Code, c.Code, 2, 1, @ActorId
        FROM @Codes AS c
        WHERE NOT EXISTS (SELECT 1 FROM AIAssistant.Model AS m WITH (UPDLOCK, HOLDLOCK) WHERE m.ProviderId = @ProviderId AND m.ModelCode = c.Code);

        IF EXISTS (SELECT 1 FROM @Created)
        BEGIN
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            SELECT N'Model', CAST(m.Id AS nvarchar(50)), N'Insert', NULL,
                   (SELECT m2.Id, m2.ProviderId, m2.ModelCode, m2.DisplayName, m2.SizeTier, m2.IsActive FROM AIAssistant.Model AS m2 WHERE m2.Id = m.Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), @ActorId
            FROM AIAssistant.Model AS m
            INNER JOIN @Created AS cr ON cr.ModelId = m.Id;
            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = @Now WHERE Id = 1;
        END;

        INSERT INTO @Ids (ModelId)
        SELECT m.Id
        FROM @Codes AS c
        INNER JOIN AIAssistant.Model AS m ON m.ProviderId = @ProviderId AND m.ModelCode = c.Code
        WHERE NOT EXISTS (SELECT 1 FROM @Ids AS i WHERE i.ModelId = m.Id);
    END;

    DECLARE @ModelsBefore nvarchar(max), @ModelsAfter nvarchar(max);
    SELECT @ModelsBefore = (SELECT x.ModelId FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = @CredentialId ORDER BY x.ModelId FOR JSON PATH);
    IF @ReplaceAll = 1
        DELETE FROM AIAssistant.ApiCredentialModel WHERE CredentialId = @CredentialId AND ModelId NOT IN (SELECT ModelId FROM @Ids);
    INSERT INTO AIAssistant.ApiCredentialModel (CredentialId, ModelId)
    SELECT @CredentialId, i.ModelId FROM @Ids AS i WHERE NOT EXISTS (SELECT 1 FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = @CredentialId AND x.ModelId = i.ModelId);
    SELECT @ModelsAfter = (SELECT x.ModelId FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = @CredentialId ORDER BY x.ModelId FOR JSON PATH);

    IF @ReplaceAll = 1 AND ISNULL(@ModelsBefore, N'') <> ISNULL(@ModelsAfter, N'')
    BEGIN
        INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
        VALUES (N'ApiCredentialModel', CAST(@CredentialId AS nvarchar(50)), N'Update', @ModelsBefore, @ModelsAfter, @ActorId);
        UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = @Now WHERE Id = 1;
    END;
END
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
    ELSE IF @ActionId = 8   -- update a key: its token limit and its models (a full replacement)
    BEGIN
        DECLARE @KeyProviderId int;
        SELECT @KeyProviderId = k.ProviderId FROM AIAssistant.ApiCredential AS k WHERE k.Id = @Id;
        IF @KeyProviderId IS NULL
        BEGIN
            SELECT CAST(0 AS int) AS RowsAffected;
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

            SELECT @Before = (SELECT k.Id, li.TokenLimit, li.LimitPeriod, (SELECT x.ModelId FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = k.Id ORDER BY x.ModelId FOR JSON PATH) AS ModelIds
                              FROM AIAssistant.ApiCredential AS k CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li WHERE k.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = @Id, @ProviderId = @KeyProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
                                                          @ReplaceAll = 1, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT;
            IF @Out < 0 THROW 50004, 'The model check passed before the write and failed inside the transaction.', 1;
            EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = @Id, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT;
            IF @Out < 0 THROW 50004, 'The limit check passed before the write and failed inside the transaction.', 1;

            UPDATE AIAssistant.ApiCredential SET UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            SELECT @After = (SELECT k.Id, li.TokenLimit, li.LimitPeriod, (SELECT x.ModelId FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = k.Id ORDER BY x.ModelId FOR JSON PATH) AS ModelIds
                             FROM AIAssistant.ApiCredential AS k CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li WHERE k.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy) VALUES (@Id, N'Updated', ISNULL(@Detail, N'Token limit and models saved.'), @UpdatedBy);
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
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_CustomerKey_Add
    @AccountId            int,
    @ProviderId           int,
    @Label                nvarchar(100),
    @CipherText           varbinary(max),
    @MasterKeyId          nvarchar(50),
    @Last4                nvarchar(8),
    @CreatedBy            int,
    @TokenLimit           bigint        = NULL,
    @LimitPeriod          tinyint       = NULL,
    @ModelIds             nvarchar(max) = NULL,
    @NewModelCodes        nvarchar(max) = NULL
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

    -- the limit and the models are checked before anything is written
    DECLARE @Out int;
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

        DECLARE @Added TABLE (Id int NOT NULL, ReplacedKeyId int NULL);
        INSERT INTO @Added (Id, ReplacedKeyId)
        EXEC AIAssistant.usp_ApiCredential_Manage @ActionId = 1, @AccountId = @AccountId, @ProviderId = @ProviderId, @Source = 2, @Label = @Label, @CipherText = @CipherText,
                                                  @MasterKeyId = @MasterKeyId, @Last4 = @Last4, @CreatedBy = @CreatedBy, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod,
                                                  @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes;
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
