-- AIAssistant service, step 6: conversations, their messages and the per-call usage record (Phase 1: chat without tools).
--   AIAssistant.Conversation         one chat of one user in one account
--   AIAssistant.ConversationMessage  the text of a chat (role 1 = user, 2 = assistant); purged after ChatTextRetentionDays (Setting)
--   AIAssistant.AssistantRequest     one row per model call: key, source, provider, model, the four token counts, weighted tokens, outcome. Kept UsageRetentionYears.
-- The usage row never holds chat text, so the text can be purged while the usage history stays.
-- Depends on: 699_AIAssistant_Tenant.sql, 700_AIAssistant_Credential.sql, 701_AIAssistant_Token.sql. Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'AIAssistant.Conversation', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.Conversation
    (
        Id            bigint        IDENTITY(1, 1) NOT NULL,
        AccountId     int           NOT NULL,
        UserId        int           NOT NULL,
        Language      nvarchar(10)  NOT NULL,
        Title         nvarchar(200) NULL,
        CreatedAt     datetime2     NOT NULL CONSTRAINT DF_Conversation_CreatedAt DEFAULT SYSUTCDATETIME(),
        LastMessageAt datetime2     NOT NULL CONSTRAINT DF_Conversation_LastMessageAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_Conversation PRIMARY KEY (Id),
        CONSTRAINT FK_Conversation_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id),
        CONSTRAINT FK_Conversation_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
    CREATE INDEX IX_Conversation_User ON AIAssistant.Conversation (UserId, LastMessageAt DESC) INCLUDE (AccountId, Title);
    CREATE INDEX IX_Conversation_AccountId ON AIAssistant.Conversation (AccountId, LastMessageAt DESC);
END;
GO

IF OBJECT_ID(N'AIAssistant.ConversationMessage', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.ConversationMessage
    (
        Id             bigint         IDENTITY(1, 1) NOT NULL,
        ConversationId bigint         NOT NULL,
        Role           tinyint        NOT NULL,   -- 1 user, 2 assistant
        Content        nvarchar(max)  NOT NULL,
        CreatedAt      datetime2      NOT NULL CONSTRAINT DF_ConversationMessage_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_ConversationMessage PRIMARY KEY (Id),
        CONSTRAINT FK_ConversationMessage_Conversation FOREIGN KEY (ConversationId) REFERENCES AIAssistant.Conversation (Id),
        CONSTRAINT CK_ConversationMessage_Role CHECK (Role IN (1, 2))
    );
    CREATE INDEX IX_ConversationMessage_Conversation ON AIAssistant.ConversationMessage (ConversationId, Id);
    CREATE INDEX IX_ConversationMessage_CreatedAt ON AIAssistant.ConversationMessage (CreatedAt);
END;
GO

IF OBJECT_ID(N'AIAssistant.AssistantRequest', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.AssistantRequest
    (
        Id               bigint         IDENTITY(1, 1) NOT NULL,
        ConversationId   bigint         NULL,
        AccountId        int            NOT NULL,
        UserId           int            NOT NULL,
        CredentialId     int            NULL,
        KeySource        tinyint        NULL,   -- snapshot: 1 Platform, 2 Client
        IsBillable       bit            NOT NULL CONSTRAINT DF_AssistantRequest_IsBillable DEFAULT 0,
        ProviderId       int            NULL,
        ModelId          int            NULL,
        InputTokens      bigint         NOT NULL CONSTRAINT DF_AssistantRequest_InputTokens DEFAULT 0,
        OutputTokens     bigint         NOT NULL CONSTRAINT DF_AssistantRequest_OutputTokens DEFAULT 0,
        CacheReadTokens  bigint         NOT NULL CONSTRAINT DF_AssistantRequest_CacheReadTokens DEFAULT 0,
        CacheWriteTokens bigint         NOT NULL CONSTRAINT DF_AssistantRequest_CacheWriteTokens DEFAULT 0,
        WeightedTokens   bigint         NOT NULL CONSTRAINT DF_AssistantRequest_WeightedTokens DEFAULT 0,
        Cost             decimal(18, 6) NULL,   -- NULL when the model has no price row
        LatencyMs        int            NULL,
        Outcome          tinyint        NOT NULL,   -- 1 OK, 2 Error, 3 Blocked
        ErrorCode        nvarchar(50)   NULL,
        IsEstimated      bit            NOT NULL CONSTRAINT DF_AssistantRequest_IsEstimated DEFAULT 0,
        CreatedAt        datetime2      NOT NULL CONSTRAINT DF_AssistantRequest_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_AssistantRequest PRIMARY KEY (Id),
        CONSTRAINT FK_AssistantRequest_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id),
        CONSTRAINT FK_AssistantRequest_Conversation FOREIGN KEY (ConversationId) REFERENCES AIAssistant.Conversation (Id),
        CONSTRAINT FK_AssistantRequest_ApiCredential FOREIGN KEY (CredentialId) REFERENCES AIAssistant.ApiCredential (Id),
        CONSTRAINT FK_AssistantRequest_Provider FOREIGN KEY (ProviderId) REFERENCES AIAssistant.Provider (Id),
        CONSTRAINT FK_AssistantRequest_Model FOREIGN KEY (ModelId) REFERENCES AIAssistant.Model (Id),
        CONSTRAINT CK_AssistantRequest_Outcome CHECK (Outcome IN (1, 2, 3))
    );
    CREATE INDEX IX_AssistantRequest_Account ON AIAssistant.AssistantRequest (AccountId, Id DESC) INCLUDE (UserId, KeySource, WeightedTokens, Outcome, CreatedAt);
    CREATE INDEX IX_AssistantRequest_UserId ON AIAssistant.AssistantRequest (UserId, Id DESC);
    CREATE INDEX IX_AssistantRequest_CredentialId ON AIAssistant.AssistantRequest (CredentialId) WHERE CredentialId IS NOT NULL;
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TokenLedger_AssistantRequest')
    ALTER TABLE AIAssistant.TokenLedger ADD CONSTRAINT FK_TokenLedger_AssistantRequest FOREIGN KEY (RequestId) REFERENCES AIAssistant.AssistantRequest (Id);
GO
