-- AIAssistant script 006: conversations, usage rows, the changes the chat proposes, and the audit of the data tools.
--   AIAssistant.Conversation         one per chat; belongs to the account (the portal) it was started on
--   AIAssistant.MessageFeedback      the thumbs up or down a user gives an assistant message (one row per message and user; removed with the message by the retention job)
--   AIAssistant.ConversationMessage  the text of a chat, with the choices (ChoicesJson) and the cards (ExtrasJson) of an assistant message; the retention job removes all of it
--   AIAssistant.AssistantRequest     one row per model call or FAQ answer (Source 1 or 2); the column Cost is RETIRED (always NULL for a model call, 0 for a FAQ answer, read by no procedure)
--   AIAssistant.PendingAction        a change the chat PROPOSES and the user approves (Pending, Executing, Executed, Failed, Rejected, Expired); also the audit of the action; never a token or secret
--   AIAssistant.DataToolExecution    the audit of one data-tool run (never the returned data, an argument or a name)
-- Depends on: 003, 004, 005 and dbo.UserDetails.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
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
        IsDeleted     bit           NOT NULL CONSTRAINT DF_Conversation_IsDeleted DEFAULT 0,   -- the user removed the chat from their history (the text stays until the retention job)
        IsFavorite    bit           NOT NULL CONSTRAINT DF_Conversation_IsFavorite DEFAULT 0,   -- the user starred the chat: favorites are listed first and can be listed alone
        CONSTRAINT PK_Conversation PRIMARY KEY (Id),
        CONSTRAINT FK_Conversation_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id),
        CONSTRAINT FK_Conversation_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
    CREATE INDEX IX_Conversation_User ON AIAssistant.Conversation (UserId, LastMessageAt DESC) INCLUDE (AccountId, Title, IsDeleted, IsFavorite);
    CREATE INDEX IX_Conversation_AccountId ON AIAssistant.Conversation (AccountId, LastMessageAt DESC);
END;
GO

-- A database built before the archive flag gets the column here (every existing chat stays in the history).
IF COL_LENGTH(N'AIAssistant.Conversation', N'IsDeleted') IS NULL
    ALTER TABLE AIAssistant.Conversation ADD IsDeleted bit NOT NULL CONSTRAINT DF_Conversation_IsDeleted DEFAULT 0;
GO

-- A database built before the favorite mark gets the column here (no chat is a favorite until the user stars it).
IF COL_LENGTH(N'AIAssistant.Conversation', N'IsFavorite') IS NULL
    ALTER TABLE AIAssistant.Conversation ADD IsFavorite bit NOT NULL CONSTRAINT DF_Conversation_IsFavorite DEFAULT 0;
GO

IF OBJECT_ID(N'AIAssistant.ConversationMessage', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.ConversationMessage
    (
        Id             bigint         IDENTITY(1, 1) NOT NULL,
        ConversationId bigint         NOT NULL,
        Role           tinyint        NOT NULL,   -- 1 user, 2 assistant
        Content        nvarchar(max)  NOT NULL,
        ChoicesJson    nvarchar(max)  NULL,       -- the options of a question the assistant asks (2 to 4), validated by the service
        ExtrasJson     nvarchar(max)  NULL,       -- the cards of an answer: {"visuals":[...],"navigation":{...},"form":{...}}, built by the server from the user's rights
        CreatedAt      datetime2      NOT NULL CONSTRAINT DF_ConversationMessage_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_ConversationMessage PRIMARY KEY (Id),
        CONSTRAINT FK_ConversationMessage_Conversation FOREIGN KEY (ConversationId) REFERENCES AIAssistant.Conversation (Id),
        CONSTRAINT CK_ConversationMessage_Role CHECK (Role IN (1, 2)),
        CONSTRAINT CK_ConversationMessage_ChoicesJson CHECK (ChoicesJson IS NULL OR ISJSON(ChoicesJson) = 1),
        CONSTRAINT CK_ConversationMessage_ExtrasJson CHECK (ExtrasJson IS NULL OR ISJSON(ExtrasJson) = 1)
    );
    CREATE INDEX IX_ConversationMessage_Conversation ON AIAssistant.ConversationMessage (ConversationId, Id);
    CREATE INDEX IX_ConversationMessage_CreatedAt ON AIAssistant.ConversationMessage (CreatedAt);
END;
GO

IF OBJECT_ID(N'AIAssistant.MessageFeedback', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.MessageFeedback
    (
        Id        bigint        IDENTITY(1, 1) NOT NULL,
        MessageId bigint        NOT NULL,
        UserId    int           NOT NULL,
        Rating    tinyint       NOT NULL,   -- 1 helpful (thumbs up), 2 not helpful (thumbs down)
        Comment   nvarchar(300) NULL,       -- the optional reason typed with a thumbs down; plain text, purged with the message
        CreatedAt datetime2     NOT NULL CONSTRAINT DF_MessageFeedback_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAt datetime2     NOT NULL CONSTRAINT DF_MessageFeedback_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_MessageFeedback PRIMARY KEY (Id),
        CONSTRAINT FK_MessageFeedback_ConversationMessage FOREIGN KEY (MessageId) REFERENCES AIAssistant.ConversationMessage (Id),
        CONSTRAINT FK_MessageFeedback_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_MessageFeedback_Rating CHECK (Rating IN (1, 2)),
        CONSTRAINT UQ_MessageFeedback_MessageUser UNIQUE (MessageId, UserId)
    );
    CREATE INDEX IX_MessageFeedback_UserId ON AIAssistant.MessageFeedback (UserId, MessageId);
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
        Cost             decimal(18, 6) NULL,   -- RETIRED: NULL (no prices exist since 2026-12-09), 0 for a FAQ answer; no procedure reads it
        LatencyMs        int            NULL,
        Outcome          tinyint        NOT NULL,   -- 1 OK, 2 Error, 3 Blocked
        ErrorCode        nvarchar(50)   NULL,
        IsEstimated      bit            NOT NULL CONSTRAINT DF_AssistantRequest_IsEstimated DEFAULT 0,
        Source           tinyint        NOT NULL CONSTRAINT DF_AssistantRequest_Source DEFAULT (1),   -- 1 a model call (any shape), 2 answered from the FAQ
        SavedTokens      bigint         NOT NULL CONSTRAINT DF_AssistantRequest_SavedTokens DEFAULT (0),
        CreatedAt        datetime2      NOT NULL CONSTRAINT DF_AssistantRequest_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_AssistantRequest PRIMARY KEY (Id),
        CONSTRAINT FK_AssistantRequest_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id),
        CONSTRAINT FK_AssistantRequest_Conversation FOREIGN KEY (ConversationId) REFERENCES AIAssistant.Conversation (Id),
        CONSTRAINT FK_AssistantRequest_ApiCredential FOREIGN KEY (CredentialId) REFERENCES AIAssistant.ApiCredential (Id),
        CONSTRAINT FK_AssistantRequest_Provider FOREIGN KEY (ProviderId) REFERENCES AIAssistant.Provider (Id),
        CONSTRAINT FK_AssistantRequest_Model FOREIGN KEY (ModelId) REFERENCES AIAssistant.Model (Id),
        CONSTRAINT CK_AssistantRequest_Outcome CHECK (Outcome IN (1, 2, 3)),
        -- a FAQ answer (Source 2) has no key, provider or model, is not billable, is outcome OK and has no tokens
        CONSTRAINT CK_AssistantRequest_Source CHECK (Source = 1
               OR (Source = 2 AND IsBillable = 0 AND Outcome = 1 AND CredentialId IS NULL AND ProviderId IS NULL AND ModelId IS NULL
                   AND InputTokens = 0 AND OutputTokens = 0 AND CacheReadTokens = 0 AND CacheWriteTokens = 0 AND WeightedTokens = 0))
    );
    CREATE INDEX IX_AssistantRequest_Account ON AIAssistant.AssistantRequest (AccountId, Id DESC) INCLUDE (UserId, KeySource, WeightedTokens, Outcome, CreatedAt);
    CREATE INDEX IX_AssistantRequest_UserId ON AIAssistant.AssistantRequest (UserId, Id DESC);
    CREATE INDEX IX_AssistantRequest_CredentialId ON AIAssistant.AssistantRequest (CredentialId) INCLUDE (WeightedTokens, Source) WHERE CredentialId IS NOT NULL;
    CREATE INDEX IX_AssistantRequest_CreatedAt ON AIAssistant.AssistantRequest (CreatedAt)
        INCLUDE (AccountId, WeightedTokens, InputTokens, OutputTokens, Cost, CacheReadTokens, CacheWriteTokens, SavedTokens, Source);
    CREATE INDEX IX_AssistantRequest_ConversationId ON AIAssistant.AssistantRequest (ConversationId) WHERE ConversationId IS NOT NULL;
    CREATE INDEX IX_AssistantRequest_User_CreatedAt ON AIAssistant.AssistantRequest (UserId, CreatedAt) INCLUDE (Source);
    CREATE INDEX IX_AssistantRequest_Account_CreatedAt ON AIAssistant.AssistantRequest (AccountId, CreatedAt) INCLUDE (Source);
END;
GO

-- the retention job reads old conversations by their last message
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Conversation_LastMessageAt' AND object_id = OBJECT_ID(N'AIAssistant.Conversation'))
    CREATE INDEX IX_Conversation_LastMessageAt ON AIAssistant.Conversation (LastMessageAt) INCLUDE (Title);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TokenLedger_AssistantRequest')
    ALTER TABLE AIAssistant.TokenLedger ADD CONSTRAINT FK_TokenLedger_AssistantRequest FOREIGN KEY (RequestId) REFERENCES AIAssistant.AssistantRequest (Id);
GO

IF OBJECT_ID(N'AIAssistant.PendingAction', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.PendingAction
    (
        Id             bigint         IDENTITY(1, 1) NOT NULL,
        AccountId      int            NOT NULL,
        UserId         int            NOT NULL,
        ConversationId bigint         NOT NULL,
        MessageId      bigint         NULL,
        PortalCode     varchar(10)    NOT NULL,
        ActionCode     varchar(60)    NOT NULL,
        Title          nvarchar(200)  NOT NULL,
        PayloadJson    nvarchar(max)  NOT NULL,
        PayloadHash    binary(32)     NOT NULL,
        Status         tinyint        NOT NULL CONSTRAINT DF_PendingAction_Status DEFAULT (1),
        ExpiresAt      datetime2      NOT NULL,
        CreatedAt      datetime2      NOT NULL CONSTRAINT DF_PendingAction_CreatedAt DEFAULT SYSUTCDATETIME(),
        DecidedAt      datetime2      NULL,
        HttpStatus     int            NULL,
        ResultMessage  nvarchar(500)  NULL,
        ResultRef      nvarchar(100)  NULL,
        CONSTRAINT PK_PendingAction PRIMARY KEY (Id),
        CONSTRAINT FK_PendingAction_TenantAiAccount FOREIGN KEY (AccountId) REFERENCES AIAssistant.TenantAiAccount (Id),
        CONSTRAINT FK_PendingAction_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_PendingAction_Conversation FOREIGN KEY (ConversationId) REFERENCES AIAssistant.Conversation (Id),
        CONSTRAINT CK_PendingAction_Status CHECK (Status BETWEEN 1 AND 6),
        CONSTRAINT CK_PendingAction_Portal CHECK (PortalCode IN ('diocese', 'parish')),
        CONSTRAINT CK_PendingAction_PayloadJson CHECK (ISJSON(PayloadJson) = 1)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PendingAction_Conversation' AND object_id = OBJECT_ID(N'AIAssistant.PendingAction'))
    CREATE INDEX IX_PendingAction_Conversation ON AIAssistant.PendingAction (ConversationId, Id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PendingAction_Pending' AND object_id = OBJECT_ID(N'AIAssistant.PendingAction'))
    CREATE INDEX IX_PendingAction_Pending ON AIAssistant.PendingAction (ExpiresAt) WHERE Status = 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PendingAction_CreatedAt' AND object_id = OBJECT_ID(N'AIAssistant.PendingAction'))
    CREATE INDEX IX_PendingAction_CreatedAt ON AIAssistant.PendingAction (CreatedAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PendingAction_UserId' AND object_id = OBJECT_ID(N'AIAssistant.PendingAction'))
    CREATE INDEX IX_PendingAction_UserId ON AIAssistant.PendingAction (UserId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PendingAction_AccountId' AND object_id = OBJECT_ID(N'AIAssistant.PendingAction'))
    CREATE INDEX IX_PendingAction_AccountId ON AIAssistant.PendingAction (AccountId);
GO

IF OBJECT_ID(N'AIAssistant.DataToolExecution', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.DataToolExecution
    (
        Id             bigint       IDENTITY(1, 1) NOT NULL,
        AccountId      int          NOT NULL,
        UserId         int          NOT NULL,
        PortalCode     varchar(10)  NOT NULL,
        ToolCode       varchar(60)  NOT NULL,
        Outcome        tinyint      NOT NULL,
        ResultRows     int          NOT NULL CONSTRAINT DF_DataToolExecution_ResultRows DEFAULT 0,
        DurationMs     int          NOT NULL CONSTRAINT DF_DataToolExecution_DurationMs DEFAULT 0,
        ConversationId bigint       NULL,
        CreatedAt      datetime2    NOT NULL CONSTRAINT DF_DataToolExecution_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_DataToolExecution PRIMARY KEY (Id),
        CONSTRAINT CK_DataToolExecution_Outcome CHECK (Outcome IN (1, 2, 3)),
        CONSTRAINT CK_DataToolExecution_Portal CHECK (PortalCode IN ('diocese', 'parish'))
    );
    CREATE INDEX IX_DataToolExecution_Account ON AIAssistant.DataToolExecution (AccountId, CreatedAt DESC) INCLUDE (ToolCode, Outcome);
END;
GO
