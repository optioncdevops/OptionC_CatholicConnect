-- AIAssistant service, step 42: THE MODELS A CUSTOMER MAY USE (owner decision 2026-12-08: on the key place staff can add a small, a medium and a large model, n models for a single diocese or parish; the default is "all").
-- Safe to run more than once. Depends on 002, 003, 004, 041.
--   AIAssistant.TenantAiAccountModel  (AccountId, ModelId, IsDefault, CreatedBy, CreatedAt): the models Acutis staff allowed for ONE account, and the one the account uses by default.
--     PK (AccountId, ModelId); FKs to TenantAiAccount and Model; IX_TenantAiAccountModel_ModelId (the model side of the foreign key); the filtered unique index UX_TenantAiAccountModel_Default keeps AT MOST ONE default per account.
--   AIAssistant.fn_AccountModel_Allowed(@AccountId, @CredentialId)  inline table-valued function: THE ONE DEFINITION of "which models may this account use with this key", read by usp_Access_Resolve,
--     usp_Access_ResolveAccount and usp_Chat_Manage ActionId 8, so the rule is written once.
-- THE RULE (decisions 2026-12-08):
--   * NO row for the account = "all": every ACTIVE model of the provider of the key (the provider must be active).
--   * rows = only those models. A model of ANOTHER provider than the key's is never allowed. Account rows only restrict while at least one of them is a model of the key's provider: when the customer's key moves to
--     another provider, the stale rows simply do not match and the account is "all" again for the new provider (staff see the stale rows flagged on read: usp_TenantAccount_Manage ActionId 4). A restriction whose
--     models are all inactive keeps the restriction (the account then has NO allowed model, ReasonCode 8 NoModel) so staff notice and fix it.
--   * The existing key restriction (AIAssistant.ApiCredentialModel: a key limited to some models) still applies as an extra filter.
--   * The DEFAULT model (IsDefault = 1 in the result, exactly one row, none when the set is empty): the row staff marked, if it is in the set; else the model named by the setting DefaultModelCode; else the smallest
--     SizeTier (unclassified last); else the lowest Id.
-- Returns: ModelId, ModelCode, DisplayName, SizeTier, ProviderId, IsDefault. Indexes used: PK_ApiCredential, IX_Model_ProviderId, PK_TenantAiAccountModel, PK_ApiCredentialModel, PK_Setting.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'AIAssistant.TenantAiAccountModel', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.TenantAiAccountModel
    (
        AccountId int       NOT NULL,
        ModelId   int       NOT NULL,
        IsDefault bit       NOT NULL CONSTRAINT DF_TenantAiAccountModel_IsDefault DEFAULT 0,
        CreatedBy int       NULL,
        CreatedAt datetime2 NOT NULL CONSTRAINT DF_TenantAiAccountModel_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_TenantAiAccountModel PRIMARY KEY (AccountId, ModelId),
        CONSTRAINT FK_TenantAiAccountModel_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id),
        CONSTRAINT FK_TenantAiAccountModel_Model FOREIGN KEY (ModelId) REFERENCES AIAssistant.Model (Id)
    );
    CREATE INDEX IX_TenantAiAccountModel_ModelId ON AIAssistant.TenantAiAccountModel (ModelId);
    CREATE UNIQUE INDEX UX_TenantAiAccountModel_Default ON AIAssistant.TenantAiAccountModel (AccountId) WHERE IsDefault = 1;
END;
GO

CREATE OR ALTER FUNCTION AIAssistant.fn_AccountModel_Allowed (@AccountId int, @CredentialId int)
RETURNS TABLE
AS
RETURN
(
    WITH Candidate AS
    (
        SELECT m.Id AS ModelId, m.ModelCode, m.DisplayName, m.SizeTier, m.ProviderId, ISNULL(am.IsDefault, 0) AS IsMarked
        FROM AIAssistant.ApiCredential AS k
        INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId AND p.IsActive = 1
        INNER JOIN AIAssistant.Model AS m ON m.ProviderId = k.ProviderId AND m.IsActive = 1
        LEFT JOIN AIAssistant.TenantAiAccountModel AS am ON am.AccountId = @AccountId AND am.ModelId = m.Id
        WHERE k.Id = @CredentialId
          AND (NOT EXISTS (SELECT 1 FROM AIAssistant.ApiCredentialModel AS cm WHERE cm.CredentialId = k.Id)
               OR EXISTS (SELECT 1 FROM AIAssistant.ApiCredentialModel AS cm WHERE cm.CredentialId = k.Id AND cm.ModelId = m.Id))
          AND (am.ModelId IS NOT NULL
               OR NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccountModel AS x INNER JOIN AIAssistant.Model AS xm ON xm.Id = x.ModelId
                              WHERE x.AccountId = @AccountId AND xm.ProviderId = k.ProviderId))
    )
    SELECT c.ModelId, c.ModelCode, c.DisplayName, c.SizeTier, c.ProviderId,
           CAST(CASE WHEN ROW_NUMBER() OVER (ORDER BY CASE WHEN c.IsMarked = 1 THEN 0 ELSE 1 END,
                                                      CASE WHEN c.ModelCode = s.SettingValue THEN 0 ELSE 1 END,
                                                      ISNULL(c.SizeTier, 255), c.ModelId) = 1 THEN 1 ELSE 0 END AS bit) AS IsDefault
    FROM Candidate AS c
    LEFT JOIN AIAssistant.Setting AS s ON s.SettingKey = N'DefaultModelCode'
);
GO
