-- AIAssistant script 009: token savings: the FAQ answer store and the question statistics (the answer store is read before any model call).
-- FaqEntry (a staff-approved question and answer), FaqPhrase (one row per phrasing), QuestionStat (what users ask: no user, account or organization). The original header of the design follows.
-- Depends on: 006, 001.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- AIAssistant, token savings stage 1: the FAQ answer store, the question statistics and the usage-row columns that tell a FAQ answer from a model call. Safe to run more than once.
-- Depends on 001, 006, 016 (KnowledgePortal, KnowledgeVersion). The procedures are scripts 031 (usp_Faq_Manage, usp_Faq_Lookup), 032 (usp_QuestionStat_Manage) and 033 (retention of the samples).
-- (030 is reserved for the Acutis menu row of the FAQ page.)
--
--   AIAssistant.FaqEntry     one staff-approved question and answer of one portal (PortalCode), optionally of one page (RoutePath NULL = every page of the portal), in one language ('en' or 'es').
--                            Status 1 Draft, 2 Active (the only one the chat answers from), 3 Needs Review (set by staff by hand), 4 Retired. An entry is never deleted: it is retired.
--                            QuestionKey = SHA-256 of the normalized question (the service computes it). HitCount, LastHitAt and SavedTokensTotal are bumped by usp_Faq_Manage ActionId 7 on every
--                            answer from the FAQ. KnowledgeVersionNumber = the Published knowledge version of the portal the answer was written (or last reviewed) against, NULL when the portal had none:
--                            the staff list shows an Active entry as "needs review" when the portal has since published a newer version (computed in the list query, never written).
--                            EstimatedTokensSaved = the tokens one answer from the FAQ is estimated to save (NULL = the platform default of the service setting AIChat:FaqEstimatedTokensPerAnswer).
--   AIAssistant.FaqPhrase    one row per phrasing of an entry, the canonical question included: PhraseKey = SHA-256 of the normalized phrase (the chat finds an entry by an index seek on it),
--                            TokenSet = the normalized, sorted, distinct keywords (stop words removed) the service compares by overlap on a miss. Replaced as a set when an entry is saved.
--   AIAssistant.QuestionStat what users ask, counted per (PortalCode, RoutePath, Language, QuestionKey). PRIVACY: no user, no account, no organization name; the row is tenant-agnostic.
--                            SampleQuestion, SampleAnswer and SampleTokenSet are screened text kept only to help staff write a FAQ entry; SampleSetAt marks that a sample is held. The retention job
--                            (script 033) clears the three sample columns after ChatTextRetentionDays while the counts stay. PromotedFaqId = the Draft FAQ entry made from the row, IsDismissed hides it
--                            from the top list (never deleted).
--   AIAssistant.AssistantRequest gets Source (1 model call, 2 answered from the FAQ) and SavedTokens (the estimated model tokens a FAQ answer saved; 0 for a model call). A FAQ row has no key,
--                            provider or model (those columns are already NULLable), IsBillable 0, Outcome 1 and four token counts of 0, which CK_AssistantRequest_Source enforces.
-- ACCEPTED DECISION (stage 5b review): the top-questions list sorts by AskCount (IX_QuestionStat_Top) and by LastAskedAt (IX_QuestionStat_LastAsked) through an index; the sorts by FaqHitCount and
-- ModelAnswerCount have NO index and read the table and sort it (measured at 100,000 rows in the header of script 032): an index on a column that changes on every asked question would slow the
-- record action of the chat for a rarely used sort, so it is not added. A sample lives 90 days from the moment it is WRITTEN (the first writer wins, script 032), then the retention job clears it.
-- Indexes: UX_FaqEntry_Scope_Question, IX_FaqEntry_Active (the candidate read), IX_FaqEntry_PortalStatus (the staff list), IX_FaqPhrase_PhraseKey (the exact lookup), UX_FaqPhrase_Faq_Key,
--          UX_QuestionStat_Scope_Key, IX_QuestionStat_Top and IX_QuestionStat_LastAsked (the top-questions list), IX_QuestionStat_SampleSetAt (the sample purge), IX_QuestionStat_PromotedFaqId.
GO

IF OBJECT_ID(N'AIAssistant.FaqEntry', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.FaqEntry
    (
        Id                     int            IDENTITY(1, 1) NOT NULL,
        PortalCode             varchar(30)    NOT NULL,
        RoutePath              nvarchar(200)  NULL,   -- NULL = every page of the portal
        Language               varchar(10)    NOT NULL,   -- en or es
        QuestionText           nvarchar(300)  NOT NULL,   -- the staff's canonical question
        QuestionKey            binary(32)     NOT NULL,   -- SHA-256 of the normalized question
        AnswerText             nvarchar(4000) NOT NULL,
        Status                 tinyint        NOT NULL CONSTRAINT DF_FaqEntry_Status DEFAULT (1),   -- 1 Draft, 2 Active, 3 Needs Review, 4 Retired
        HitCount               bigint         NOT NULL CONSTRAINT DF_FaqEntry_HitCount DEFAULT (0),
        LastHitAt              datetime2      NULL,
        KnowledgeVersionNumber int            NULL,
        EstimatedTokensSaved   int            NULL,
        SavedTokensTotal       bigint         NOT NULL CONSTRAINT DF_FaqEntry_SavedTokensTotal DEFAULT (0),
        CreatedBy              int            NULL,
        CreatedAt              datetime2      NOT NULL CONSTRAINT DF_FaqEntry_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedBy              int            NULL,
        UpdatedAt              datetime2      NULL,
        CONSTRAINT PK_FaqEntry PRIMARY KEY (Id),
        CONSTRAINT FK_FaqEntry_KnowledgePortal FOREIGN KEY (PortalCode) REFERENCES AIAssistant.KnowledgePortal (Code),
        CONSTRAINT CK_FaqEntry_Language CHECK (Language IN ('en', 'es')),
        CONSTRAINT CK_FaqEntry_Status CHECK (Status IN (1, 2, 3, 4)),
        CONSTRAINT CK_FaqEntry_ActiveHasAnswer CHECK (Status <> 2 OR LEN(AnswerText) > 0),
        CONSTRAINT CK_FaqEntry_EstimatedTokensSaved CHECK (EstimatedTokensSaved IS NULL OR EstimatedTokensSaved >= 0)
    );
    CREATE UNIQUE INDEX UX_FaqEntry_Scope_Question ON AIAssistant.FaqEntry (PortalCode, RoutePath, Language, QuestionKey);
    CREATE INDEX IX_FaqEntry_Active ON AIAssistant.FaqEntry (PortalCode, Language) INCLUDE (RoutePath, HitCount) WHERE Status = 2;
    CREATE INDEX IX_FaqEntry_PortalStatus ON AIAssistant.FaqEntry (PortalCode, Status, Id DESC);
END;
GO

IF OBJECT_ID(N'AIAssistant.FaqPhrase', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.FaqPhrase
    (
        Id         int           IDENTITY(1, 1) NOT NULL,
        FaqId      int           NOT NULL,
        PhraseText nvarchar(300) NOT NULL,
        PhraseKey  binary(32)    NOT NULL,   -- SHA-256 of the normalized phrase
        TokenSet   nvarchar(400) NOT NULL,   -- normalized, sorted, distinct keywords separated by one space (may be empty when the phrase is only stop words)
        CONSTRAINT PK_FaqPhrase PRIMARY KEY (Id),
        CONSTRAINT FK_FaqPhrase_FaqEntry FOREIGN KEY (FaqId) REFERENCES AIAssistant.FaqEntry (Id)
    );
    CREATE UNIQUE INDEX UX_FaqPhrase_Faq_Key ON AIAssistant.FaqPhrase (FaqId, PhraseKey) INCLUDE (TokenSet);
    CREATE INDEX IX_FaqPhrase_PhraseKey ON AIAssistant.FaqPhrase (PhraseKey) INCLUDE (FaqId);
END;
GO

IF OBJECT_ID(N'AIAssistant.QuestionStat', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.QuestionStat
    (
        Id               bigint         IDENTITY(1, 1) NOT NULL,
        PortalCode       varchar(30)    NOT NULL,
        RoutePath        nvarchar(200)  NULL,   -- NULL = no page, or a page that is not in the Published catalog
        Language         varchar(10)    NOT NULL,   -- en or es
        QuestionKey      binary(32)     NOT NULL,   -- SHA-256 of the normalized question
        SampleQuestion   nvarchar(300)  NULL,   -- screened text only; cleared by the retention job
        SampleAnswer     nvarchar(4000) NULL,   -- the latest allowed model answer; cleared by the retention job
        SampleTokenSet   nvarchar(400)  NULL,   -- the keywords of SampleQuestion, so a promote can build the phrase; cleared with the sample
        SampleSetAt      datetime2      NULL,   -- when a sample was last written; NULL = no sample held
        AskCount         bigint         NOT NULL CONSTRAINT DF_QuestionStat_AskCount DEFAULT (0),
        ModelAnswerCount bigint         NOT NULL CONSTRAINT DF_QuestionStat_ModelAnswerCount DEFAULT (0),
        FaqHitCount      bigint         NOT NULL CONSTRAINT DF_QuestionStat_FaqHitCount DEFAULT (0),
        FirstAskedAt     datetime2      NOT NULL CONSTRAINT DF_QuestionStat_FirstAskedAt DEFAULT SYSUTCDATETIME(),
        LastAskedAt      datetime2      NOT NULL CONSTRAINT DF_QuestionStat_LastAskedAt DEFAULT SYSUTCDATETIME(),
        PromotedFaqId    int            NULL,
        IsDismissed      bit            NOT NULL CONSTRAINT DF_QuestionStat_IsDismissed DEFAULT (0),
        DismissedBy      int            NULL,
        DismissedAt      datetime2      NULL,
        CONSTRAINT PK_QuestionStat PRIMARY KEY (Id),
        CONSTRAINT FK_QuestionStat_KnowledgePortal FOREIGN KEY (PortalCode) REFERENCES AIAssistant.KnowledgePortal (Code),
        CONSTRAINT FK_QuestionStat_FaqEntry FOREIGN KEY (PromotedFaqId) REFERENCES AIAssistant.FaqEntry (Id),
        CONSTRAINT CK_QuestionStat_Language CHECK (Language IN ('en', 'es'))
    );
    CREATE UNIQUE INDEX UX_QuestionStat_Scope_Key ON AIAssistant.QuestionStat (PortalCode, RoutePath, Language, QuestionKey);
    CREATE INDEX IX_QuestionStat_Top ON AIAssistant.QuestionStat (AskCount DESC, Id DESC) INCLUDE (PortalCode, Language, RoutePath, PromotedFaqId, IsDismissed);
    CREATE INDEX IX_QuestionStat_SampleSetAt ON AIAssistant.QuestionStat (SampleSetAt) WHERE SampleSetAt IS NOT NULL;
    CREATE INDEX IX_QuestionStat_PromotedFaqId ON AIAssistant.QuestionStat (PromotedFaqId) WHERE PromotedFaqId IS NOT NULL;
END;
GO

-- The "last asked" order of the top questions list (the other non-default orders, FaqHitCount and ModelAnswerCount, read the table and sort it: about 100 ms at 100,000 rows).
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_QuestionStat_LastAsked' AND object_id = OBJECT_ID(N'AIAssistant.QuestionStat'))
    CREATE INDEX IX_QuestionStat_LastAsked ON AIAssistant.QuestionStat (LastAskedAt DESC, Id DESC) INCLUDE (PortalCode, Language, RoutePath, PromotedFaqId, IsDismissed);
GO

-- the rows ActionId 6 deletes: the predicate is written exactly as the procedure writes it, so the optimizer reads only these rows, oldest first (a row leaves the index when it is asked a second time)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_QuestionStat_Singleton' AND object_id = OBJECT_ID(N'AIAssistant.QuestionStat'))
    CREATE INDEX IX_QuestionStat_Singleton ON AIAssistant.QuestionStat (LastAskedAt) WHERE AskCount = 1 AND SampleSetAt IS NULL AND PromotedFaqId IS NULL AND IsDismissed = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_QuestionStat_SampleQuestion' AND object_id = OBJECT_ID(N'AIAssistant.QuestionStat'))
    CREATE INDEX IX_QuestionStat_SampleQuestion ON AIAssistant.QuestionStat (SampleQuestion);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FaqEntry_QuestionText' AND object_id = OBJECT_ID(N'AIAssistant.FaqEntry'))
    CREATE INDEX IX_FaqEntry_QuestionText ON AIAssistant.FaqEntry (QuestionText);
GO
