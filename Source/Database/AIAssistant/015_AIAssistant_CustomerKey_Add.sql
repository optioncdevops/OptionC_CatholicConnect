-- AIAssistant.usp_CustomerKey_Add: the "Save key" button of the AI Keys page: adds the client key of an AI Customer. Safe to run more than once.
-- Depends on 003, 004, 007 and 009. It is one unit of work: the key is added through AIAssistant.usp_ApiCredential_Manage ActionId 1 (Source 2: the account's active client key
-- is replaced, the old one is kept Disabled) and, when the account does not use its own key yet, its KeyMode becomes 2 (client key) in the same transaction, with a history row
-- (TenantAiAccountEvent) and a before/after audit row (ConfigAuditLog). The cipher text is written only through ActionId 1 and never appears in a history or audit row.
-- The cipher text is made by the SERVICE (AES-GCM with the master key from settings); the plain key never reaches SQL Server.
-- Result: one row with Id = the new key id, or -1 = the account does not exist, -2 = the provider does not exist or is not active.
-- Indexes used: PK_TenantAiAccount, PK_Provider.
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
        SELECT CAST(-1 AS int) AS Id;
        RETURN;
    END;

    IF NOT EXISTS (SELECT 1 FROM AIAssistant.Provider WHERE Id = @ProviderId AND IsActive = 1)
    BEGIN
        SELECT CAST(-2 AS int) AS Id;
        RETURN;
    END;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @Added TABLE (Id int NOT NULL);
        INSERT INTO @Added (Id)
        EXEC AIAssistant.usp_ApiCredential_Manage @ActionId = 1, @AccountId = @AccountId, @ProviderId = @ProviderId, @Source = 2, @Label = @Label, @CipherText = @CipherText,
                                                  @MasterKeyId = @MasterKeyId, @Last4 = @Last4, @CreatedBy = @CreatedBy;
        DECLARE @NewId int = (SELECT TOP (1) Id FROM @Added);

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
        SELECT @NewId AS Id;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
