-- AIAssistant script 007: the KNOWLEDGE CATALOG tables (2026-12-07): the assistant learns each product from the database, never from the developer notes.
-- Portals, versions (Draft, Published, Archived, Discarded), pages, fields, actions, endpoints, file rules, relations and the English/Spanish glossary. The original header of the catalog design follows.
-- Depends on: 001.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- AIAssistant service, step 16 (owner requirements 2026-12-07): the KNOWLEDGE CATALOG tables. The assistant learns each product from the DATABASE, never from the
-- developer notes (.claude/architecture) at runtime. The catalog describes one portal (Diocese, Parish; Event, Congregation, Donor, Seminary can be added later by one
-- row in KnowledgePortal) as an immutable VERSION: Draft (extracted or edited) -> Published (one per portal, the only one the chat reads) -> Archived; a Draft can also
-- be Discarded. The procedures are in script 017 (AIAssistant.usp_Knowledge_Manage); the rules the assistant must obey are in script 018 (GuardrailRule).
--
--   KnowledgePortal   one row per portal (Code, Name, the menu table it is extracted from). Seed: diocese and parish are ACTIVE; event, congregation, donor and
--                     seminary exist but are inactive (no Draft can be created for an inactive portal until a later script or the Acutis UI switches it on).
--   KnowledgeVersion  one row per build of a portal's catalog. Status 1 Draft, 2 Published, 3 Archived, 4 Discarded. VersionNumber counts per portal. BuildLabel is free
--                     text naming the build (app version or commit). ContentHash = SHA2-256 over the hashes of all its pages and terms. Two filtered unique indexes: only
--                     ONE Published and only ONE open Draft per portal.
--   KnowledgePage     the menu hierarchy, ParentId (module -> sub-module -> page) inside one version; Kind 0 module (group, no route) or 1 page. Code is stable across
--                     versions (the key used to diff). SourceFeatureId is the Id of the row in the portal's own menu table ({Portal}.ModuleFeature, same columns for
--                     Diocese and Parish: Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder), so the catalog points at the real menu and copies nothing else from it.
--                     PackText is the PRE-RENDERED compact text the model receives (format below), PackTokenEstimate about characters / 4, ContentHash = hash of the pack
--                     plus every stored value the pack leaves out (Spanish texts, endpoint procedure, source id, parent code, sort order): any change shows in a diff.
--   KnowledgeField    a field of the page: label EN/ES, data type, required, maximum length, a pattern text, Sensitivity 0 None, 1 Personal, 2 Sensitive, 3 Restricted.
--   KnowledgeAction   what the user can do on the page: title EN/ES, a description, Verb (read, create, update, delete, approve, other), RequiredRight 1 Read or 2 Write,
--                     RiskLevel 0 low / 1 medium / 2 high, RequiresConfirmation, IsDestructive, and EndpointCode (the endpoint behind it). Table rules: a change verb
--                     (create, update, delete, approve) needs the Write right and a confirmation; a destructive action needs a confirmation.
--   KnowledgeEndpoint the API call behind an action: service, controller, action, HTTP method, route, summary, stored procedure and its ActionId. Per version.
--   KnowledgeFileRule the files a page or one of its actions needs: kind, allowed extensions, maximum MB, required, maximum count. ActionId NULL = the page itself.
--   KnowledgeRelation page -> related page (by the related page's Code, resolved inside the same version).
--   KnowledgeTerm     glossary per version (portal-wide): the term in English and Spanish, its meaning and synonyms (Spanish questions find the right page).
-- References between catalog rows that a batch upload may send in any order (a parent page, a related page, an action's endpoint) are kept as CODES and checked when
-- the Draft is published; the links that cannot dangle (a field to its page, a page to its version) are foreign keys. The catalog holds no real personal data: it
-- describes pages, never records. Texts that go into a pack never hold the characters | or a line break (the upsert replaces them, script 017).
--
-- PACK FORMAT (version 1): one page = lines separated by a line feed, one record per line, fields separated by |, in this order (P, then F, A, X, L lines):
--   P|route|title|title_es|menu path|purpose           route is - for a module; the menu path lists the ancestors joined by >
--   F|label|type|r or o|max length|sensitivity|pattern  r required, o optional; sensitivity 0 none, 1 personal, 2 sensitive, 3 restricted; the pattern is omitted when empty
--   A|code|title|verb|R or W|risk|flags|METHOD route|note   R read or W write right; risk 0 to 2; flags C needs confirmation, D destructive, - none; the call is - when
--                                                          the action has no endpoint; the note is omitted when empty
--   X|scope|kind|extensions|max MB|r or o|max files    scope * = the page, otherwise the action code
--   L|related route|related title                      a link to a related page
-- Real example (rendered by script 017 from the sample data of Source/Tests/Database/AIAssistant/phase-1/db-test-knowledge.ps1, about 150 tokens):
--   P|/sample-registry|Sample Registry|Registro de Muestra|Sample Module|Lists and maintains the sample records of the diocese.
--   F|Record Name|Text|r|100|0
--   F|Contact Email|Email|o|200|1|email
--   F|Private Notes|Text|o|2000|3
--   A|add|Add Record|create|W|1|C|POST /api/v1/Sample/SaveSample|Creates a sample record.
--   A|view|View Record|read|R|0|-|GET /api/v1/Sample/GetSample
--   A|deactivate|Deactivate Record|delete|W|2|C|POST /api/v1/Sample/DeactivateSample|Deactivates the record; it is never removed permanently.
--   X|*|logo|jpg,png|2|o|1
--   X|add|document|pdf|10|r|2
--   L|/sample-other|Sample Other
-- Only the pack of the CURRENT page (script 017 ActionId 9) and the rules pack (script 018 ActionId 7) are sent to the model, and both are cacheable prefixes.
--
-- Indexes (named in the procedures that use them): UX_KnowledgeVersion_Portal_Number, UX_KnowledgeVersion_OnePublished, UX_KnowledgeVersion_OneDraft,
-- UX_KnowledgePage_Version_Code, UX_KnowledgePage_Version_Route (the HOT READ: version + route), IX_KnowledgePage_ParentId, IX_KnowledgePage_Version_Sort,
-- IX_KnowledgePage_Version_Title, UX_KnowledgeField_Page_Code, UX_KnowledgeAction_Page_Code, UX_KnowledgeEndpoint_Version_Code, UX_KnowledgeFileRule_Page_Code,
-- IX_KnowledgeFileRule_ActionId, UX_KnowledgeRelation_Page_Related, UX_KnowledgeTerm_Version_TermEn, IX_KnowledgeTerm_Version_TermEs.
-- Depends on: 001 (schema). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (-I is needed for the filtered indexes).
GO

IF OBJECT_ID(N'AIAssistant.KnowledgePortal', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.KnowledgePortal
    (
        Code      varchar(30)   NOT NULL,
        Name      nvarchar(100) NOT NULL,
        MenuTable nvarchar(100) NULL,   -- the portal's own menu table the catalog is extracted from (NULL when the portal has none of its own)
        IsActive  bit           NOT NULL CONSTRAINT DF_KnowledgePortal_IsActive DEFAULT (0),
        CONSTRAINT PK_KnowledgePortal PRIMARY KEY (Code),
        CONSTRAINT CK_KnowledgePortal_Code CHECK (Code NOT LIKE '%[^a-z0-9-]%')
    );
END;
GO

-- Insert-only seed: a later change of IsActive (switching a portal on) is a new script or the Acutis UI, never overwritten by a re-run.
MERGE AIAssistant.KnowledgePortal AS target
USING (VALUES
    ('diocese',      N'Diocese portal',      N'Diocese.ModuleFeature',      1),
    ('parish',       N'Parish portal',       N'Parish.ModuleFeature',       1),
    ('event',        N'Event portal',        N'Event.ModuleFeature',        0),
    ('congregation', N'Congregation portal', N'Congregation.ModuleFeature', 0),
    ('donor',        N'Donor portal',        NULL,                          0),
    ('seminary',     N'Seminary portal',     NULL,                          0)
) AS source (Code, Name, MenuTable, IsActive)
ON target.Code = source.Code
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Code, Name, MenuTable, IsActive) VALUES (source.Code, source.Name, source.MenuTable, source.IsActive);
GO

IF OBJECT_ID(N'AIAssistant.KnowledgeVersion', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.KnowledgeVersion
    (
        Id            int           IDENTITY(1, 1) NOT NULL,
        PortalCode    varchar(30)   NOT NULL,
        VersionNumber int           NOT NULL,
        Status        tinyint       NOT NULL CONSTRAINT DF_KnowledgeVersion_Status DEFAULT (1),   -- 1 Draft, 2 Published, 3 Archived, 4 Discarded
        BuildLabel    nvarchar(100) NULL,
        ContentHash   binary(32)    NULL,                    -- set when the Draft is published
        PageCount     int           NULL,                    -- pages of Kind 1, set when published
        TermCount     int           NULL,
        CreatedBy     int           NULL,
        CreatedAt     datetime2     NOT NULL CONSTRAINT DF_KnowledgeVersion_CreatedAt DEFAULT SYSUTCDATETIME(),
        PublishedBy   int           NULL,
        PublishedAt   datetime2     NULL,
        ClosedBy      int           NULL,                    -- who archived (by publishing the next) or discarded it
        ClosedAt      datetime2     NULL,
        CONSTRAINT PK_KnowledgeVersion PRIMARY KEY (Id),
        CONSTRAINT FK_KnowledgeVersion_KnowledgePortal FOREIGN KEY (PortalCode) REFERENCES AIAssistant.KnowledgePortal (Code),
        CONSTRAINT CK_KnowledgeVersion_Status CHECK (Status IN (1, 2, 3, 4))
    );
    CREATE UNIQUE INDEX UX_KnowledgeVersion_Portal_Number ON AIAssistant.KnowledgeVersion (PortalCode, VersionNumber);
    CREATE UNIQUE INDEX UX_KnowledgeVersion_OnePublished ON AIAssistant.KnowledgeVersion (PortalCode) INCLUDE (VersionNumber) WHERE Status = 2;
    CREATE UNIQUE INDEX UX_KnowledgeVersion_OneDraft ON AIAssistant.KnowledgeVersion (PortalCode) WHERE Status = 1;
END;
GO

IF OBJECT_ID(N'AIAssistant.KnowledgePage', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.KnowledgePage
    (
        Id                 int            IDENTITY(1, 1) NOT NULL,
        VersionId          int            NOT NULL,
        ParentId           int            NULL,
        ParentCode         nvarchar(100)  NULL,    -- the parent as the extractor sent it; ParentId is resolved from it inside the version, a dangling code stops the publish
        Code               nvarchar(100)  NOT NULL,
        Kind               tinyint        NOT NULL CONSTRAINT DF_KnowledgePage_Kind DEFAULT (1),   -- 0 module (a group, no route), 1 page
        RoutePath          nvarchar(200)  NULL,
        TitleEn            nvarchar(200)  NOT NULL,
        TitleEs            nvarchar(200)  NOT NULL,
        PurposeEn          nvarchar(1000) NULL,
        PurposeEs          nvarchar(1000) NULL,
        SourceFeatureId    int            NULL,    -- Id in the portal's menu table ({Portal}.ModuleFeature); NULL for a page the menu does not list
        SortOrder          int            NOT NULL CONSTRAINT DF_KnowledgePage_SortOrder DEFAULT (0),
        ContentHash        binary(32)     NULL,    -- NULL = not rendered yet (the Draft is rendered before a diff and before it is published)
        PackText           nvarchar(max)  NULL,
        PackTokenEstimate  int            NULL,
        UpdatedAt          datetime2      NOT NULL CONSTRAINT DF_KnowledgePage_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_KnowledgePage PRIMARY KEY (Id),
        CONSTRAINT FK_KnowledgePage_KnowledgeVersion FOREIGN KEY (VersionId) REFERENCES AIAssistant.KnowledgeVersion (Id),
        CONSTRAINT FK_KnowledgePage_KnowledgePage FOREIGN KEY (ParentId) REFERENCES AIAssistant.KnowledgePage (Id),
        CONSTRAINT CK_KnowledgePage_Kind CHECK (Kind IN (0, 1))
    );
    CREATE UNIQUE INDEX UX_KnowledgePage_Version_Code ON AIAssistant.KnowledgePage (VersionId, Code);
    -- The hot read: the Published version's page of one route (a version is one portal, so (VersionId, RoutePath) is unique).
    CREATE UNIQUE INDEX UX_KnowledgePage_Version_Route ON AIAssistant.KnowledgePage (VersionId, RoutePath) INCLUDE (Code, PackTokenEstimate, ContentHash) WHERE RoutePath IS NOT NULL;
    CREATE INDEX IX_KnowledgePage_ParentId ON AIAssistant.KnowledgePage (ParentId, SortOrder);
    CREATE INDEX IX_KnowledgePage_Version_Sort ON AIAssistant.KnowledgePage (VersionId, SortOrder, Id);
    CREATE INDEX IX_KnowledgePage_Version_Title ON AIAssistant.KnowledgePage (VersionId, TitleEn, Id);
END;
GO

IF OBJECT_ID(N'AIAssistant.KnowledgeField', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.KnowledgeField
    (
        Id          int           IDENTITY(1, 1) NOT NULL,
        PageId      int           NOT NULL,
        Code        nvarchar(100) NOT NULL,
        LabelEn     nvarchar(200) NOT NULL,
        LabelEs     nvarchar(200) NULL,
        DataType    nvarchar(30)  NOT NULL,
        IsRequired  bit           NOT NULL CONSTRAINT DF_KnowledgeField_IsRequired DEFAULT (0),
        MaxLength   int           NULL,
        PatternText nvarchar(200) NULL,
        Sensitivity tinyint       NOT NULL CONSTRAINT DF_KnowledgeField_Sensitivity DEFAULT (0),   -- 0 None, 1 Personal, 2 Sensitive, 3 Restricted
        SortOrder   int           NOT NULL CONSTRAINT DF_KnowledgeField_SortOrder DEFAULT (0),
        CONSTRAINT PK_KnowledgeField PRIMARY KEY (Id),
        CONSTRAINT FK_KnowledgeField_KnowledgePage FOREIGN KEY (PageId) REFERENCES AIAssistant.KnowledgePage (Id),
        CONSTRAINT CK_KnowledgeField_Sensitivity CHECK (Sensitivity BETWEEN 0 AND 3)
    );
    CREATE UNIQUE INDEX UX_KnowledgeField_Page_Code ON AIAssistant.KnowledgeField (PageId, Code);
END;
GO

IF OBJECT_ID(N'AIAssistant.KnowledgeAction', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.KnowledgeAction
    (
        Id                   int           IDENTITY(1, 1) NOT NULL,
        PageId               int           NOT NULL,
        Code                 nvarchar(100) NOT NULL,
        TitleEn              nvarchar(200) NOT NULL,
        TitleEs              nvarchar(200) NULL,
        DescriptionEn        nvarchar(500) NULL,
        Verb                 varchar(10)   NOT NULL,
        RequiredRight        tinyint       NOT NULL CONSTRAINT DF_KnowledgeAction_RequiredRight DEFAULT (1),   -- 1 Read, 2 Write (the portal's AccessRight values)
        RiskLevel            tinyint       NOT NULL CONSTRAINT DF_KnowledgeAction_RiskLevel DEFAULT (0),       -- 0 low, 1 medium, 2 high
        RequiresConfirmation bit           NOT NULL CONSTRAINT DF_KnowledgeAction_RequiresConfirmation DEFAULT (0),
        IsDestructive        bit           NOT NULL CONSTRAINT DF_KnowledgeAction_IsDestructive DEFAULT (0),   -- removes data permanently; the locked rules refuse it
        EndpointCode         nvarchar(150) NULL,
        SortOrder            int           NOT NULL CONSTRAINT DF_KnowledgeAction_SortOrder DEFAULT (0),
        CONSTRAINT PK_KnowledgeAction PRIMARY KEY (Id),
        CONSTRAINT FK_KnowledgeAction_KnowledgePage FOREIGN KEY (PageId) REFERENCES AIAssistant.KnowledgePage (Id),
        CONSTRAINT CK_KnowledgeAction_Verb CHECK (Verb IN ('read', 'create', 'update', 'delete', 'approve', 'other')),
        CONSTRAINT CK_KnowledgeAction_RequiredRight CHECK (RequiredRight IN (1, 2)),
        CONSTRAINT CK_KnowledgeAction_RiskLevel CHECK (RiskLevel BETWEEN 0 AND 2),
        CONSTRAINT CK_KnowledgeAction_ChangeNeedsWrite CHECK (Verb IN ('read', 'other') OR RequiredRight = 2),
        CONSTRAINT CK_KnowledgeAction_ChangeNeedsConfirmation CHECK (Verb IN ('read', 'other') OR RequiresConfirmation = 1),
        CONSTRAINT CK_KnowledgeAction_DestructiveNeedsConfirmation CHECK (IsDestructive = 0 OR RequiresConfirmation = 1)
    );
    CREATE UNIQUE INDEX UX_KnowledgeAction_Page_Code ON AIAssistant.KnowledgeAction (PageId, Code);
END;
GO

IF OBJECT_ID(N'AIAssistant.KnowledgeEndpoint', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.KnowledgeEndpoint
    (
        Id            int           IDENTITY(1, 1) NOT NULL,
        VersionId     int           NOT NULL,
        Code          nvarchar(150) NOT NULL,
        ServiceName   nvarchar(50)  NOT NULL,
        ControllerName nvarchar(100) NOT NULL,
        ActionName    nvarchar(100) NOT NULL,
        HttpMethod    varchar(10)   NOT NULL,
        Route         nvarchar(300) NOT NULL,
        Summary       nvarchar(500) NULL,
        ProcedureName nvarchar(200) NULL,
        ProcedureActionId int       NULL,
        CONSTRAINT PK_KnowledgeEndpoint PRIMARY KEY (Id),
        CONSTRAINT FK_KnowledgeEndpoint_KnowledgeVersion FOREIGN KEY (VersionId) REFERENCES AIAssistant.KnowledgeVersion (Id),
        CONSTRAINT CK_KnowledgeEndpoint_HttpMethod CHECK (HttpMethod IN ('GET', 'POST', 'PUT', 'PATCH', 'DELETE'))
    );
    CREATE UNIQUE INDEX UX_KnowledgeEndpoint_Version_Code ON AIAssistant.KnowledgeEndpoint (VersionId, Code);
END;
GO

IF OBJECT_ID(N'AIAssistant.KnowledgeFileRule', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.KnowledgeFileRule
    (
        Id                int           IDENTITY(1, 1) NOT NULL,
        PageId            int           NOT NULL,
        ActionId          int           NULL,   -- NULL = the file belongs to the page itself
        Code              nvarchar(100) NOT NULL,
        FileKind          nvarchar(50)  NOT NULL,
        AllowedExtensions nvarchar(100) NOT NULL,   -- lower case, no dot, comma separated: pdf,jpg
        MaxSizeMb         int           NOT NULL,
        IsRequired        bit           NOT NULL CONSTRAINT DF_KnowledgeFileRule_IsRequired DEFAULT (0),
        MaxCount          tinyint       NOT NULL CONSTRAINT DF_KnowledgeFileRule_MaxCount DEFAULT (1),
        CONSTRAINT PK_KnowledgeFileRule PRIMARY KEY (Id),
        CONSTRAINT FK_KnowledgeFileRule_KnowledgePage FOREIGN KEY (PageId) REFERENCES AIAssistant.KnowledgePage (Id),
        CONSTRAINT FK_KnowledgeFileRule_KnowledgeAction FOREIGN KEY (ActionId) REFERENCES AIAssistant.KnowledgeAction (Id),
        CONSTRAINT CK_KnowledgeFileRule_MaxSizeMb CHECK (MaxSizeMb > 0)
    );
    CREATE UNIQUE INDEX UX_KnowledgeFileRule_Page_Code ON AIAssistant.KnowledgeFileRule (PageId, Code);
    CREATE INDEX IX_KnowledgeFileRule_ActionId ON AIAssistant.KnowledgeFileRule (ActionId) WHERE ActionId IS NOT NULL;
END;
GO

IF OBJECT_ID(N'AIAssistant.KnowledgeRelation', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.KnowledgeRelation
    (
        Id              int           IDENTITY(1, 1) NOT NULL,
        PageId          int           NOT NULL,
        RelatedPageCode nvarchar(100) NOT NULL,
        SortOrder       int           NOT NULL CONSTRAINT DF_KnowledgeRelation_SortOrder DEFAULT (0),
        CONSTRAINT PK_KnowledgeRelation PRIMARY KEY (Id),
        CONSTRAINT FK_KnowledgeRelation_KnowledgePage FOREIGN KEY (PageId) REFERENCES AIAssistant.KnowledgePage (Id)
    );
    CREATE UNIQUE INDEX UX_KnowledgeRelation_Page_Related ON AIAssistant.KnowledgeRelation (PageId, RelatedPageCode);
END;
GO

IF OBJECT_ID(N'AIAssistant.KnowledgeTerm', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.KnowledgeTerm
    (
        Id          int           IDENTITY(1, 1) NOT NULL,
        VersionId   int           NOT NULL,
        TermEn      nvarchar(200) NOT NULL,
        TermEs      nvarchar(200) NOT NULL,
        MeaningEn   nvarchar(500) NULL,
        MeaningEs   nvarchar(500) NULL,
        Synonyms    nvarchar(400) NULL,    -- English and Spanish synonyms, comma separated
        ContentHash binary(32)    NOT NULL,
        CONSTRAINT PK_KnowledgeTerm PRIMARY KEY (Id),
        CONSTRAINT FK_KnowledgeTerm_KnowledgeVersion FOREIGN KEY (VersionId) REFERENCES AIAssistant.KnowledgeVersion (Id)
    );
    CREATE UNIQUE INDEX UX_KnowledgeTerm_Version_TermEn ON AIAssistant.KnowledgeTerm (VersionId, TermEn);
    CREATE INDEX IX_KnowledgeTerm_Version_TermEs ON AIAssistant.KnowledgeTerm (VersionId, TermEs);
END;
GO
