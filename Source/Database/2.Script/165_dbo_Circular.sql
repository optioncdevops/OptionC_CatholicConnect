-- Circulars of the Diocese and Parish portals (Diocese phase 11, Parish phase 15, step D; .claude/phases/Diocese/phase-11-communication-content/API-CONTRACT-CIRCULARS.md, owner
-- decisions of 2026-11-24, on top of steps A News (script 158), B Events (script 161) and C Newsletter (script 163)). Shared by both portals through the DPCommon library, so
-- the objects are in dbo (decision P28). Everything not stated below works exactly as News and Newsletter: the targeting (a diocese circular, ParishId NULL, is written by the
-- Diocese portal only and reaches all parishes or the parishes of dbo.CircularParish, and the roles of dbo.CircularRole, none = every user), the visibility rule, publish /
-- expiry / featured, soft delete, the files (hard delete, the service deletes the file), the @CanManage right computed by the service from the menu right. No notifications and
-- no public-website feature (owner decisions 2 and 3).
-- Tables:
--   dbo.CircularIssuer          as dbo.NewsletterPublication: Id, DioceseId (NULL = a system issuer, IsSystem 1, read only), Name (100), soft delete, audit. Five system rows
--                               (Bishop, Vicar General, Chancellor, Department, Parish Priest); the diocese's own rows on the Data Acquisition page (node 9, script 166).
--   dbo.CircularCategory        the same shape. Seven system rows (Decree, Pastoral Letter, Liturgical, Collection / Finance, Clergy Assignment, Administrative, Education);
--                               the diocese's own rows on the Data Acquisition page (node 10, script 166).
--   dbo.Circular                one circular: DioceseId, ParishId (NULL = diocese circular), CircularNumber (50, unique per owner among the live rows: UX_Circular_Number),
--                               NumberSeq (the sequence part of a number the server assigned, NULL for a typed number), Title (200), IssueDate, IssuedById, CategoryId,
--                               LanguageId (dbo.Language, script 089, or NULL), ShortDescription (500, plain text), Content (rich text, sanitized by the service),
--                               EffectiveDate (not before IssueDate), ReadOutInstruction (300), IsAcknowledgmentRequired and AcknowledgmentDueDate (diocese circulars only;
--                               the date required with the flag, not before IssueDate, NULL otherwise), SupersedesId (an earlier circular of the same owner; at most one live
--                               circular supersedes a circular: UX_Circular_SupersedesId), Status (1 Draft, 2 Published, 3 Withdrawn), PublishAt and ExpiresAt (UTC; ExpiresAt
--                               after PublishAt), IsFeatured, AllParishes (diocese circular only), soft delete, audit.
--   dbo.CircularParish          (CircularId, ParishId): the target parishes of a diocese circular with AllParishes 0.
--   dbo.CircularRole            (CircularId, RoleId): the audience roles; no row = every user of the scope.
--   dbo.CircularFile            Kind 2 the circular file (one PDF per circular: a new upload replaces the previous one in the same transaction; UX_CircularFile_CircularFile is
--                               the backstop) and Kind 1 the attachments (PDF, PNG or JPEG, at most 10 per circular): names, content type, size; hard delete.
--   dbo.CircularAcknowledgment  (CircularId, ParishId) primary key: one acknowledgment per parish (AcknowledgedBy, AcknowledgedAt UTC); never removed.
--   The table type dbo.NewsIdListType (script 158) carries the parishes and the roles of a save.
-- dbo.usp_Circular_Manage: @DioceseId, @ParishId (NULL = Diocese portal, else the Parish portal user's parish), @CallerId (the signed-in user: audit, role match, the
-- acknowledging user) and @CanManage (1 when the caller's role holds Read/Write on the Circulars feature of the portal; computed by the service, never from the request) always
-- come from the token. @ActionId in ascending order with no gaps (DefaultNumber), an unknown value THROWs 50001:
--   1 = insert (One)        the circular columns, @ParishIds and @RoleIds (NewsIdListType). An empty @CircularNumber is assigned in the same transaction as {yyyy}/{NNN} (the
--                           issue year, the next sequence of the owner and year, 3 digits, more when needed; a number already used by a live row is skipped). Result: the
--                           new Id, or 0 the caller may not manage, -2 the issuer is not offered, -3 the language is not active, -4 the circular to supersede is not a live
--                           circular of the owner, is already superseded or would make a cycle, -5 the category is not offered, -6 a role is not offered, -7 (Diocese
--                           portal) a parish is not a live main parish of the diocese, or AllParishes 0 with no parish, -9 Published without the circular file (always on
--                           an insert: save as Draft, upload, then publish), -10 the number is used by a live circular of the owner. The Parish portal's AllParishes,
--                           parishes and acknowledgment are stored 0 / NULL; a due date without the flag is stored NULL.
--   2 = update (Two)        @Id and the same values; an empty @CircularNumber keeps the number. Result: 1, 0 (not a circular of the caller's scope, or no right), -2 to -7,
--                           -9, -10 as an insert. Parishes and roles replaced in the transaction; DioceseId, ParishId, CreatedBy never change.
--   3 = delete (Three)      @Id; soft delete (the files and the acknowledgments stay). Result: 1, 0.
--   4 = get by id (Four)    @Id; six result sets: the circular (all columns, IssuedByName, CategoryName, LanguageName, SupersedesNumber, SupersededById / SupersededByNumber
--                           (a live Published circular that supersedes it), IsSuperseded, IsDiocese, IsEditable, HasFile; dates yyyy-MM-dd, PublishAt and ExpiresAt ISO 8601
--                           UTC ending in Z), its parishes (Id, Name; Diocese portal only), its roles (Id, Name), its files (Id, Kind, OriginalName, ContentType, SizeBytes),
--                           the acknowledgment of the caller's parish (Parish portal: AcknowledgedAt, AcknowledgedByName; no row when none), the acknowledgment summary
--                           (Diocese portal manager, a circular that requires acknowledgment: Total, Acknowledged, Pending, Overdue). All empty when not visible.
--   5 = list (Five)         one page of the visible circulars (Id, CircularNumber, Title, CategoryName, IssuedByName, LanguageName, IssueDate, EffectiveDate, Status,
--                           PublishAt, IsFeatured, IsDiocese, IsEditable, IsSuperseded, IsAcknowledgmentRequired, AcknowledgmentDueDate, AcknowledgedAt (Parish portal: this
--                           parish's), AcknowledgmentStatus (Parish portal, a diocese circular that requires acknowledgment: 1 Acknowledged, 2 Pending, 3 Overdue = pending
--                           after the due date, on the server's UTC day as the report; 0 otherwise, also for a Withdrawn circular not acknowledged), AcknowledgedCount and TargetCount (Diocese portal, a circular that requires acknowledgment)), then TotalCount. Filters: @Search (prefix
--                           of the number or the title), @CategoryId, @IssuedById, @Year (IssueDate, a SARGable range), @Status, @LanguageId, @IsFeatured, @Source (Parish
--                           portal: 0 all, 1 own, 2 diocese), @PendingAcknowledgment (Parish portal: the Published diocese circulars that require acknowledgment and that
--                           this parish has not acknowledged). Sort whitelist issueDate (the default, latest first), number, title, status, publishAt; Id is the tie-breaker.
--   6 = options (Six)       five result sets: the categories and the issuers offered to the diocese (Id, Name, IsSystem), the active languages (Id, Name), the roles offered
--                           by the portal, the parishes (Diocese portal).
--   7 = add file (Seven)    @CircularId, @Kind (1 attachment, 2 the circular file), @OriginalName, @StoredName, @ContentType, @SizeBytes. One row: Result (the new file Id, 0
--                           not an editable circular of the scope, -8 already 10 attachments) and PreviousStoredName (the circular file it replaced, else NULL).
--   8 = remove file (Eight) @CircularId, @Kind, @FileId (an attachment). One row: Result 1 and the StoredName the service deletes, 0 (not editable or no such file) or -9 (the
--                           circular file of a Published or Withdrawn circular: it can be replaced, not removed).
--   9 = file info (Nine)    @CircularId, @Kind (2 the circular file, else the attachment @FileId). One row StoredName, OriginalName, ContentType of a VISIBLE circular, or none.
--   10 = set status (Ten)   @Id, @Status: 3 withdraws a Published circular, 2 republishes a Withdrawn one (it needs its circular file); the edit check of an update. Result:
--                           1, 0, -9 (no circular file), -13 (any other change).
--   11 = acknowledge        Parish portal, @CanManage 1, @CircularId: the parish acknowledges a VISIBLE diocese circular that requires acknowledgment and is Published (not
--        (Eleven)           Withdrawn, not expired). Result: 1, 0 (not visible, Diocese portal or no right), -11 already acknowledged by the parish, -12 the circular cannot
--                           be acknowledged (a parish circular, no acknowledgment required, or Withdrawn). An acknowledgment after the due date is accepted (reported late).
--   12 = report (Twelve)    Diocese portal, @CanManage 1, @CircularId (a live diocese circular of the diocese that requires acknowledgment): the summary (Total,
--                           Acknowledged, Pending, Overdue; no row when the circular is not one), one page of the target parishes (AllParishes: every live main parish of
--                           the diocese; otherwise the live parishes of dbo.CircularParish) with ParishId, ParishName, Status (1 Acknowledged, 2 Pending, 3 Overdue =
--                           pending after the due date), AcknowledgedByName, AcknowledgedAt, IsLate, then TotalCount. @Search (prefix of the parish name), @Status; sort
--                           parishName (the default) or acknowledgedAt, ParishId the tie-breaker.
--   13 = supersede options  @CanManage 1: at most 20 live circulars of the caller's owner that can be superseded (Id, CircularNumber, Title, IssueDate), latest issue first,
--        (Thirteen)         searched by a prefix of the number or the title; @ExcludeId (the circular being edited) is left out, and so are the circulars already superseded
--                           by another circular and those that supersede it (directly or through a chain: no cycle).
-- Visibility (actions 4, 5, 9, 11): Live = Status 2 or 3 (a Withdrawn circular stays visible with its badge) AND PublishAt <= now AND (ExpiresAt IS NULL OR ExpiresAt > now),
-- UTC. Role match = no CircularRole row, or the caller holds one of its roles (dbo.UserDetails.PrimaryRoleId or dbo.UserRole).
--   Diocese portal: the diocese circulars of the diocese; with @CanManage every status, without it the live ones.
--   Parish portal, own circulars: with @CanManage every status, without it live and role match.
--   Parish portal, diocese circulars of the same diocese: live, AllParishes 1 or a CircularParish row for @ParishId, and role match; never editable.
-- Menu (same script): Diocese.ModuleFeature 62 "Circulars" /circulars (a top item of the Communication section, right after 61 Newsletter; icon FileText, ScrollText is not
-- mapped in navIcons.ts): the next free id (62 to 69 free on 2026-11-24, 70 to 72 belong to another branch). Parish.ModuleFeature 116 "Circulars" /circulars under 17
-- Communication, SortOrder 54 (with 20 Newsletters; the menu orders by SortOrder, then Id). No Circulars item or placeholder existed in either ModuleFeature table or in
-- Doc/Frontend/MENUS.md. Rights as News: every row of Diocese.ModuleRight and ParishAcutis.DioceseDefaultRight on Announcements (5) is copied to 62, every row of
-- Parish.ModuleRight on Announcements (21, the defaults and the parish rows) to 116; a right that exists is never changed.
-- Depends on: 003, 004, 005, 013, 029, 054, 089 (dbo.Language), 142, 148, 158 (dbo.NewsIdListType). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: IX_Circular_List (DioceseId, ParishId, IsDeleted, IssueDate DESC, Id DESC) INCLUDE (the list columns and NumberSeq): the list of a diocese and of a parish, the Year
-- range, the supersede options and the number sequence. IX_Circular_AllParishes (DioceseId, IssueDate DESC, Id DESC) WHERE ParishId IS NULL AND AllParishes = 1 AND
-- IsDeleted = 0: the diocese circulars reaching every parish. UX_Circular_Number (DioceseId, ParishId, CircularNumber) WHERE IsDeleted = 0: the number per owner.
-- UX_Circular_SupersedesId (SupersedesId) WHERE SupersedesId IS NOT NULL AND IsDeleted = 0: one superseding circular, the foreign key and the Superseded flag.
-- IX_Circular_CategoryId, IX_Circular_IssuedById (the foreign keys and the in-use tests of nodes 9 and 10), IX_Circular_LanguageId, IX_Circular_ParishId: the other foreign
-- keys. IX_CircularParish_ParishId, IX_CircularRole_RoleId, IX_CircularFile_CircularId (CircularId, Kind), UX_CircularFile_CircularFile (CircularId) WHERE Kind = 2,
-- IX_CircularAcknowledgment_ParishId: every foreign key column of the child tables has an index.
-- Checked 2026-11-24 (Source/Tests/Database/Diocese/phase-11-communication-content/check_165.sql, one transaction rolled back): 23 cases PASS (every ActionId with its success
-- and refusal codes; the number per owner and year with a typed number skipped and a deleted number never reused, kept on update, -10 for a used one; publish without the
-- circular file refused on insert, update and republish, its removal refused once published; the circular file replaced in place; 10 attachments then -8; withdraw and
-- republish, -13 otherwise; supersede once, another owner, a direct and a longer cycle and itself refused; the supersede options; the visibility parish A role 7 yes /
-- parish B no / parish A role 1 no / a withdrawn circular still visible / a draft never for a reader; acknowledge once, -11 again, 0 for a reader, the Diocese portal or an
-- untargeted parish, -12 for a parish circular, a circular without acknowledgment and a withdrawn one, late after the due date; SupportData nodes 9 and 10 and node 8
-- unchanged; menu 62 and 116 and their rights), and the unknown ActionId THROWs 50001.
-- Plan check (100,000 circulars in one fictional diocese with 101 parishes: 40,000 diocese circulars, 20,000 for all parishes and 20,000 targeted; 30,000 of parish A,
-- 30,000 over the 99 others; a third with audience role 7; a third each Draft, Published, Withdrawn; a fifth of the diocese circulars requiring acknowledgment; issue dates
-- over 20 years; one all-parish circular acknowledged by 60 of the 101 parishes; steady-state call, ms / logical reads): list Diocese Read/Write page 1 47 / 1,101, this year
-- 62 / 592, page 2000 by number 193 / 1,588, Read Only search, featured and category 88 / 1,516; Parish A Read/Write all sources page 1 214 / 30,422, Read Only role 7 this
-- year 120 / 7,283, pending acknowledgment 125 / 12,222, another parish 120 / 29,574 (as for News, Events and Newsletter, the cost of a parish list is the diocese-wide
-- branch: the 20,000 all-parish circulars read through IX_Circular_AllParishes with the role probes); get by id 0 / 34, get by id of a Diocese manager with the summary over
-- the 101 parishes 0 / 448; acknowledgment report over the 101 parishes page 1 by parish name 0 / 617, overdue only page 2 by acknowledgedAt 0 / 422; supersede options 31 /
-- 595; acknowledge 0 / 63; insert with an assigned number 0 / 609; SupportData node 10 page 16 / 247. Applied twice to the shared development database on 2026-11-24.
-- Edited on the day it was written, before any other session used it (applied twice again, check_165 re-run): the list row of action 5 got AcknowledgmentStatus.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'dbo.CircularIssuer', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CircularIssuer
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        DioceseId int           NULL,
        Name      nvarchar(100) NOT NULL,
        IsSystem  bit           NOT NULL CONSTRAINT DF_CircularIssuer_IsSystem DEFAULT (0),
        IsDeleted bit           NOT NULL CONSTRAINT DF_CircularIssuer_IsDeleted DEFAULT (0),
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_CircularIssuer_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_CircularIssuer PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CircularIssuer_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT CK_CircularIssuer_System CHECK ((IsSystem = 1 AND DioceseId IS NULL) OR (IsSystem = 0 AND DioceseId IS NOT NULL))
    );
    CREATE UNIQUE INDEX UX_CircularIssuer_DioceseId_Name ON dbo.CircularIssuer (DioceseId, Name) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'dbo.CircularCategory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CircularCategory
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        DioceseId int           NULL,
        Name      nvarchar(100) NOT NULL,
        IsSystem  bit           NOT NULL CONSTRAINT DF_CircularCategory_IsSystem DEFAULT (0),
        IsDeleted bit           NOT NULL CONSTRAINT DF_CircularCategory_IsDeleted DEFAULT (0),
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_CircularCategory_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_CircularCategory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CircularCategory_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT CK_CircularCategory_System CHECK ((IsSystem = 1 AND DioceseId IS NULL) OR (IsSystem = 0 AND DioceseId IS NOT NULL))
    );
    CREATE UNIQUE INDEX UX_CircularCategory_DioceseId_Name ON dbo.CircularCategory (DioceseId, Name) WHERE IsDeleted = 0;
END
GO

-- The system issuers and categories (no diocese): matched by name, never renamed or removed by this script.
INSERT INTO dbo.CircularIssuer (DioceseId, Name, IsSystem)
SELECT NULL, s.Name, 1
FROM (VALUES (N'Bishop'), (N'Vicar General'), (N'Chancellor'), (N'Department'), (N'Parish Priest')) AS s (Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.CircularIssuer AS i WHERE i.DioceseId IS NULL AND i.Name = s.Name AND i.IsDeleted = 0);

INSERT INTO dbo.CircularCategory (DioceseId, Name, IsSystem)
SELECT NULL, s.Name, 1
FROM (VALUES (N'Decree'), (N'Pastoral Letter'), (N'Liturgical'), (N'Collection / Finance'), (N'Clergy Assignment'), (N'Administrative'), (N'Education')) AS s (Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.CircularCategory AS c WHERE c.DioceseId IS NULL AND c.Name = s.Name AND c.IsDeleted = 0);
GO

IF OBJECT_ID(N'dbo.Circular', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Circular
    (
        Id                       int            IDENTITY (1, 1) NOT NULL,
        DioceseId                int            NOT NULL,
        ParishId                 int            NULL,
        CircularNumber           nvarchar(50)   NOT NULL,
        NumberSeq                int            NULL,
        Title                    nvarchar(200)  NOT NULL,
        IssueDate                date           NOT NULL,
        IssuedById               int            NOT NULL,
        CategoryId               int            NOT NULL,
        LanguageId               int            NULL,
        ShortDescription         nvarchar(500)  NOT NULL,
        Content                  nvarchar(max)  NULL,
        EffectiveDate            date           NULL,
        ReadOutInstruction       nvarchar(300)  NULL,
        IsAcknowledgmentRequired bit            NOT NULL CONSTRAINT DF_Circular_IsAcknowledgmentRequired DEFAULT (0),
        AcknowledgmentDueDate    date           NULL,
        SupersedesId             int            NULL,
        Status                   tinyint        NOT NULL,
        PublishAt                datetime2(0)   NOT NULL,
        ExpiresAt                datetime2(0)   NULL,
        IsFeatured               bit            NOT NULL CONSTRAINT DF_Circular_IsFeatured DEFAULT (0),
        AllParishes              bit            NOT NULL CONSTRAINT DF_Circular_AllParishes DEFAULT (0),
        IsDeleted                bit            NOT NULL CONSTRAINT DF_Circular_IsDeleted DEFAULT (0),
        CreatedBy                int            NULL,
        CreatedAt                datetime2(3)   NOT NULL CONSTRAINT DF_Circular_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy                int            NULL,
        UpdatedAt                datetime2(3)   NULL,
        CONSTRAINT PK_Circular PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Circular_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Circular_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Circular_CircularIssuer FOREIGN KEY (IssuedById) REFERENCES dbo.CircularIssuer (Id),
        CONSTRAINT FK_Circular_CircularCategory FOREIGN KEY (CategoryId) REFERENCES dbo.CircularCategory (Id),
        CONSTRAINT FK_Circular_Language FOREIGN KEY (LanguageId) REFERENCES dbo.Language (Id),
        CONSTRAINT FK_Circular_Supersedes FOREIGN KEY (SupersedesId) REFERENCES dbo.Circular (Id),
        CONSTRAINT CK_Circular_Status CHECK (Status BETWEEN 1 AND 3),
        CONSTRAINT CK_Circular_Publish CHECK (ExpiresAt IS NULL OR ExpiresAt > PublishAt),
        CONSTRAINT CK_Circular_AllParishes CHECK (ParishId IS NULL OR AllParishes = 0),
        CONSTRAINT CK_Circular_EffectiveDate CHECK (EffectiveDate IS NULL OR EffectiveDate >= IssueDate),
        CONSTRAINT CK_Circular_Acknowledgment CHECK ((IsAcknowledgmentRequired = 0 AND AcknowledgmentDueDate IS NULL)
                                                     OR (IsAcknowledgmentRequired = 1 AND ParishId IS NULL AND AcknowledgmentDueDate >= IssueDate)),
        CONSTRAINT CK_Circular_SupersedesSelf CHECK (SupersedesId IS NULL OR SupersedesId <> Id)
    );
    CREATE INDEX IX_Circular_List ON dbo.Circular (DioceseId, ParishId, IsDeleted, IssueDate DESC, Id DESC)
        INCLUDE (CircularNumber, NumberSeq, Title, CategoryId, IssuedById, LanguageId, Status, PublishAt, ExpiresAt, IsFeatured, AllParishes, IsAcknowledgmentRequired);
    CREATE INDEX IX_Circular_AllParishes ON dbo.Circular (DioceseId, IssueDate DESC, Id DESC)
        INCLUDE (CircularNumber, Title, CategoryId, IssuedById, LanguageId, Status, PublishAt, ExpiresAt, IsFeatured, IsAcknowledgmentRequired)
        WHERE ParishId IS NULL AND AllParishes = 1 AND IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Circular_Number ON dbo.Circular (DioceseId, ParishId, CircularNumber) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Circular_SupersedesId ON dbo.Circular (SupersedesId) INCLUDE (Status, PublishAt, CircularNumber) WHERE SupersedesId IS NOT NULL AND IsDeleted = 0;
    CREATE INDEX IX_Circular_CategoryId ON dbo.Circular (CategoryId, DioceseId) WHERE IsDeleted = 0;
    CREATE INDEX IX_Circular_IssuedById ON dbo.Circular (IssuedById, DioceseId) WHERE IsDeleted = 0;
    CREATE INDEX IX_Circular_LanguageId ON dbo.Circular (LanguageId) WHERE LanguageId IS NOT NULL;
    CREATE INDEX IX_Circular_ParishId ON dbo.Circular (ParishId) WHERE ParishId IS NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.CircularParish', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CircularParish
    (
        CircularId int NOT NULL,
        ParishId   int NOT NULL,
        CONSTRAINT PK_CircularParish PRIMARY KEY CLUSTERED (CircularId, ParishId),
        CONSTRAINT FK_CircularParish_Circular FOREIGN KEY (CircularId) REFERENCES dbo.Circular (Id),
        CONSTRAINT FK_CircularParish_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE INDEX IX_CircularParish_ParishId ON dbo.CircularParish (ParishId);
END
GO

IF OBJECT_ID(N'dbo.CircularRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CircularRole
    (
        CircularId int NOT NULL,
        RoleId     int NOT NULL,
        CONSTRAINT PK_CircularRole PRIMARY KEY CLUSTERED (CircularId, RoleId),
        CONSTRAINT FK_CircularRole_Circular FOREIGN KEY (CircularId) REFERENCES dbo.Circular (Id),
        CONSTRAINT FK_CircularRole_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id)
    );
    CREATE INDEX IX_CircularRole_RoleId ON dbo.CircularRole (RoleId);
END
GO

IF OBJECT_ID(N'dbo.CircularFile', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CircularFile
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        CircularId   int           NOT NULL,
        Kind         tinyint       NOT NULL,
        OriginalName nvarchar(255) NOT NULL,
        StoredName   nvarchar(100) NOT NULL,
        ContentType  nvarchar(100) NOT NULL,
        SizeBytes    int           NOT NULL,
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_CircularFile_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_CircularFile PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CircularFile_Circular FOREIGN KEY (CircularId) REFERENCES dbo.Circular (Id),
        CONSTRAINT CK_CircularFile_Kind CHECK (Kind IN (1, 2)),
        CONSTRAINT CK_CircularFile_SizeBytes CHECK (SizeBytes > 0)
    );
    CREATE UNIQUE INDEX UX_CircularFile_StoredName ON dbo.CircularFile (StoredName);
    CREATE INDEX IX_CircularFile_CircularId ON dbo.CircularFile (CircularId, Kind);
    CREATE UNIQUE INDEX UX_CircularFile_CircularFile ON dbo.CircularFile (CircularId) WHERE Kind = 2;
END
GO

IF OBJECT_ID(N'dbo.CircularAcknowledgment', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CircularAcknowledgment
    (
        CircularId     int          NOT NULL,
        ParishId       int          NOT NULL,
        AcknowledgedBy int          NOT NULL,
        AcknowledgedAt datetime2(0) NOT NULL,
        CONSTRAINT PK_CircularAcknowledgment PRIMARY KEY CLUSTERED (CircularId, ParishId),
        CONSTRAINT FK_CircularAcknowledgment_Circular FOREIGN KEY (CircularId) REFERENCES dbo.Circular (Id),
        CONSTRAINT FK_CircularAcknowledgment_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE INDEX IX_CircularAcknowledgment_ParishId ON dbo.CircularAcknowledgment (ParishId) INCLUDE (AcknowledgedAt);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Circular_Manage
    @ActionId                 int,
    @DioceseId                int,
    @ParishId                 int                = NULL,
    @CallerId                 int,
    @CanManage                bit                = 0,
    @Id                       int                = NULL,
    @CircularNumber           nvarchar(50)       = NULL,
    @Title                    nvarchar(200)      = NULL,
    @IssueDate                date               = NULL,
    @IssuedById               int                = NULL,
    @CategoryId               int                = NULL,
    @LanguageId               int                = NULL,
    @ShortDescription         nvarchar(500)      = NULL,
    @Content                  nvarchar(max)      = NULL,
    @EffectiveDate            date               = NULL,
    @ReadOutInstruction       nvarchar(300)      = NULL,
    @IsAcknowledgmentRequired bit                = NULL,
    @AcknowledgmentDueDate    date               = NULL,
    @SupersedesId             int                = NULL,
    @Status                   tinyint            = NULL,
    @PublishAt                datetime2(0)       = NULL,
    @ExpiresAt                datetime2(0)       = NULL,
    @IsFeatured               bit                = NULL,
    @AllParishes              bit                = NULL,
    @ParishIds                dbo.NewsIdListType READONLY,
    @RoleIds                  dbo.NewsIdListType READONLY,
    @CircularId               int                = NULL,
    @FileId                   int                = NULL,
    @Kind                     tinyint            = NULL,
    @OriginalName             nvarchar(255)      = NULL,
    @StoredName               nvarchar(100)      = NULL,
    @ContentType              nvarchar(100)      = NULL,
    @SizeBytes                int                = NULL,
    @Source                   tinyint            = NULL,
    @Year                     int                = NULL,
    @PendingAcknowledgment    bit                = NULL,
    @ExcludeId                int                = NULL,
    @PageNumber               int                = 1,
    @PageSize                 int                = 10,
    @Search                   nvarchar(100)      = NULL,
    @SortBy                   nvarchar(50)       = NULL,
    @SortDescending           bit                = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 13
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Draft tinyint = 1, @Published tinyint = 2, @Withdrawn tinyint = 3, @GlobalRoleType tinyint = 0, @ParishRoleType tinyint = 2;
    DECLARE @AttachmentKind tinyint = 1, @CircularFileKind tinyint = 2, @MaxAttachments int = 10, @MaxOptions int = 20;
    DECLARE @AcknowledgedStatus tinyint = 1, @PendingStatus tinyint = 2, @OverdueStatus tinyint = 3;
    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @Today date = CAST(@Now AS date);
    DECLARE @IsDiocesePortal bit = CASE WHEN @ParishId IS NULL THEN 1 ELSE 0 END;
    DECLARE @Prefix nvarchar(101) = CASE WHEN @Search IS NULL THEN NULL ELSE @Search + N'%' END;

    -- The roles the portal offers (actions 1, 2 and 6).
    DECLARE @OfferedRoles TABLE (Id int NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL);
    IF @ActionId IN (1, 2, 6)
        INSERT INTO @OfferedRoles (Id, Name)
        SELECT r.Id, r.Name
        FROM dbo.Role AS r
        WHERE r.IsDeleted = 0
          AND ((r.RoleType = @GlobalRoleType AND r.DioceseId IS NULL AND r.ParishId IS NULL)
               OR (@IsDiocesePortal = 0 AND r.RoleType = @ParishRoleType AND r.ParishId = @ParishId));

    -- Options (6).
    IF @ActionId = 6
    BEGIN
        SELECT c.Id, c.Name, c.IsSystem
        FROM dbo.CircularCategory AS c
        WHERE c.IsDeleted = 0 AND (c.DioceseId IS NULL OR c.DioceseId = @DioceseId)
        ORDER BY c.Name, c.Id;

        SELECT i.Id, i.Name, i.IsSystem
        FROM dbo.CircularIssuer AS i
        WHERE i.IsDeleted = 0 AND (i.DioceseId IS NULL OR i.DioceseId = @DioceseId)
        ORDER BY i.Name, i.Id;

        SELECT l.Id, l.Name FROM dbo.Language AS l WHERE l.IsActive = 1 ORDER BY l.Name, l.Id;

        SELECT o.Id, o.Name FROM @OfferedRoles AS o ORDER BY o.Name, o.Id;

        SELECT p.Id, p.Name
        FROM dbo.Parish AS p
        WHERE @IsDiocesePortal = 1 AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;
        RETURN;
    END

    -- Supersede options (13): the circulars of the caller's owner that can be superseded by @ExcludeId (or by a new circular).
    IF @ActionId = 13
    BEGIN
        DECLARE @Above TABLE (Id int NOT NULL PRIMARY KEY);
        IF @ExcludeId IS NOT NULL AND @CanManage = 1
        BEGIN
            WITH Chain AS
            (
                SELECT s.Id FROM dbo.Circular AS s WHERE s.SupersedesId = @ExcludeId AND s.IsDeleted = 0
                UNION ALL
                SELECT s.Id FROM dbo.Circular AS s INNER JOIN Chain AS ch ON s.SupersedesId = ch.Id WHERE s.IsDeleted = 0 AND s.Id <> @ExcludeId
            )
            INSERT INTO @Above (Id) SELECT DISTINCT ch.Id FROM Chain AS ch OPTION (MAXRECURSION 1000);
        END

        SELECT TOP (@MaxOptions) c.Id, c.CircularNumber, c.Title, CONVERT(char(10), c.IssueDate, 23) AS IssueDate
        FROM dbo.Circular AS c
        WHERE @CanManage = 1 AND c.DioceseId = @DioceseId AND c.IsDeleted = 0
          AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR (@IsDiocesePortal = 0 AND c.ParishId = @ParishId))
          AND (@ExcludeId IS NULL OR c.Id <> @ExcludeId)
          AND (@Prefix IS NULL OR c.CircularNumber LIKE @Prefix OR c.Title LIKE @Prefix)
          AND NOT EXISTS (SELECT 1 FROM dbo.Circular AS s WHERE s.SupersedesId = c.Id AND s.IsDeleted = 0 AND (@ExcludeId IS NULL OR s.Id <> @ExcludeId))
          AND NOT EXISTS (SELECT 1 FROM @Above AS a WHERE a.Id = c.Id)
        ORDER BY c.IssueDate DESC, c.Id DESC
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The roles the caller holds (the role match of actions 4, 5, 9 and 11).
    DECLARE @Held TABLE (RoleId int NOT NULL PRIMARY KEY);
    IF @ActionId IN (4, 5, 9, 11)
        INSERT INTO @Held (RoleId)
        SELECT u.PrimaryRoleId FROM dbo.UserDetails AS u WHERE u.Id = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IS NOT NULL
        UNION
        SELECT ur.RoleId FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE ur.UserId = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0;

    -- The target parishes of a diocese circular with their acknowledgment (the summary of action 4 and the report of action 12, Diocese portal managers only).
    DECLARE @Targets TABLE (ParishId int NOT NULL PRIMARY KEY, ParishName nvarchar(250) NOT NULL, Status tinyint NOT NULL, AcknowledgedAt datetime2(0) NULL, AcknowledgedBy int NULL, IsLate bit NOT NULL);
    DECLARE @ReportId int = NULL, @ReportAll bit = 0, @ReportDue date = NULL;

    -- Get by id (4), file info (9) and acknowledge (11): the one circular, when the caller may see it.
    IF @ActionId IN (4, 9, 11)
    BEGIN
        DECLARE @VisibleId int = NULL, @Editable bit = 0;
        DECLARE @Target int = CASE WHEN @ActionId = 4 THEN @Id ELSE @CircularId END;

        SELECT @VisibleId = c.Id,
               @Editable = CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR c.ParishId = @ParishId) THEN 1 ELSE 0 END
        FROM dbo.Circular AS c
        WHERE c.Id = @Target AND c.DioceseId = @DioceseId AND c.IsDeleted = 0
          AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL
                AND (@CanManage = 1 OR (c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now))))
               OR (@IsDiocesePortal = 0 AND c.ParishId = @ParishId
                   AND (@CanManage = 1
                        OR (c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
                            AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                                 OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id)))))
               OR (@IsDiocesePortal = 0 AND c.ParishId IS NULL
                   AND c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
                   AND (c.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.CircularParish AS cp WHERE cp.CircularId = c.Id AND cp.ParishId = @ParishId))
                   AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                        OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))));

        IF @ActionId = 9
        BEGIN
            SELECT f.StoredName, f.OriginalName, f.ContentType
            FROM dbo.CircularFile AS f
            WHERE f.CircularId = @VisibleId
              AND ((ISNULL(@Kind, @AttachmentKind) = @CircularFileKind AND f.Kind = @CircularFileKind)
                   OR (ISNULL(@Kind, @AttachmentKind) = @AttachmentKind AND f.Kind = @AttachmentKind AND f.Id = @FileId));
            RETURN;
        END

        IF @ActionId = 11
        BEGIN
            IF @IsDiocesePortal = 1 OR @CanManage = 0 OR @VisibleId IS NULL
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM dbo.Circular WHERE Id = @VisibleId AND ParishId IS NULL AND IsAcknowledgmentRequired = 1 AND Status = @Published)
            BEGIN
                SELECT -12 AS Result;
                RETURN;
            END

            BEGIN TRY
                INSERT INTO dbo.CircularAcknowledgment (CircularId, ParishId, AcknowledgedBy, AcknowledgedAt)
                SELECT @VisibleId, @ParishId, @CallerId, @Now
                WHERE NOT EXISTS (SELECT 1 FROM dbo.CircularAcknowledgment WITH (UPDLOCK, HOLDLOCK) WHERE CircularId = @VisibleId AND ParishId = @ParishId);
                SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -11 END AS Result;
            END TRY
            BEGIN CATCH
                IF ERROR_NUMBER() IN (2601, 2627)
                BEGIN
                    SELECT -11 AS Result;
                    RETURN;
                END;

                THROW;
            END CATCH
            RETURN;
        END

        SELECT @ReportId = c.Id, @ReportAll = c.AllParishes, @ReportDue = c.AcknowledgmentDueDate
        FROM dbo.Circular AS c
        WHERE c.Id = @VisibleId AND @IsDiocesePortal = 1 AND @CanManage = 1 AND c.ParishId IS NULL AND c.IsAcknowledgmentRequired = 1;
    END

    -- Acknowledgment report (12): a live diocese circular of the diocese that requires acknowledgment, for a Diocese portal manager.
    IF @ActionId = 12
        SELECT @ReportId = c.Id, @ReportAll = c.AllParishes, @ReportDue = c.AcknowledgmentDueDate
        FROM dbo.Circular AS c
        WHERE c.Id = @CircularId AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.IsDeleted = 0 AND c.IsAcknowledgmentRequired = 1
          AND @IsDiocesePortal = 1 AND @CanManage = 1;

    IF @ReportId IS NOT NULL
        INSERT INTO @Targets (ParishId, ParishName, Status, AcknowledgedAt, AcknowledgedBy, IsLate)
        SELECT t.Id, t.Name,
               CASE WHEN a.CircularId IS NOT NULL THEN @AcknowledgedStatus WHEN @ReportDue < @Today THEN @OverdueStatus ELSE @PendingStatus END,
               a.AcknowledgedAt, a.AcknowledgedBy,
               CAST(CASE WHEN a.CircularId IS NOT NULL AND CAST(a.AcknowledgedAt AS date) > @ReportDue THEN 1 ELSE 0 END AS bit)
        FROM (SELECT p.Id, p.Name FROM dbo.Parish AS p WHERE @ReportAll = 1 AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
              UNION ALL
              SELECT p.Id, p.Name FROM dbo.CircularParish AS cp INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId WHERE @ReportAll = 0 AND cp.CircularId = @ReportId AND p.IsDeleted = 0) AS t
        LEFT JOIN dbo.CircularAcknowledgment AS a ON a.CircularId = @ReportId AND a.ParishId = t.Id;

    IF @ActionId = 4
    BEGIN
        SELECT c.Id, c.ParishId, c.CircularNumber, c.Title, CONVERT(char(10), c.IssueDate, 23) AS IssueDate, c.IssuedById, i.Name AS IssuedByName, c.CategoryId,
               g.Name AS CategoryName, c.LanguageId, l.Name AS LanguageName, c.ShortDescription, c.Content, CONVERT(char(10), c.EffectiveDate, 23) AS EffectiveDate,
               c.ReadOutInstruction, c.IsAcknowledgmentRequired, CONVERT(char(10), c.AcknowledgmentDueDate, 23) AS AcknowledgmentDueDate, c.SupersedesId,
               sp.CircularNumber AS SupersedesNumber, sb.Id AS SupersededById, sb.CircularNumber AS SupersededByNumber,
               CAST(CASE WHEN sb.Id IS NULL THEN 0 ELSE 1 END AS bit) AS IsSuperseded, c.Status, CONVERT(nvarchar(19), c.PublishAt, 126) + N'Z' AS PublishAt,
               CONVERT(nvarchar(19), c.ExpiresAt, 126) + N'Z' AS ExpiresAt, c.IsFeatured, c.AllParishes, CAST(CASE WHEN c.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               @Editable AS IsEditable,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.CircularFile AS f WHERE f.CircularId = c.Id AND f.Kind = @CircularFileKind) THEN 1 ELSE 0 END AS bit) AS HasFile
        FROM dbo.Circular AS c
        INNER JOIN dbo.CircularIssuer AS i ON i.Id = c.IssuedById
        INNER JOIN dbo.CircularCategory AS g ON g.Id = c.CategoryId
        LEFT JOIN dbo.Language AS l ON l.Id = c.LanguageId
        LEFT JOIN dbo.Circular AS sp ON sp.Id = c.SupersedesId AND sp.IsDeleted = 0
        OUTER APPLY (SELECT s.Id, s.CircularNumber FROM dbo.Circular AS s
                     WHERE s.SupersedesId = c.Id AND s.IsDeleted = 0 AND s.Status = @Published AND s.PublishAt <= @Now) AS sb
        WHERE c.Id = @VisibleId;

        SELECT p.Id, p.Name
        FROM dbo.CircularParish AS cp
        INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId
        WHERE cp.CircularId = @VisibleId AND @IsDiocesePortal = 1
        ORDER BY p.Name, p.Id;

        SELECT r.Id, r.Name
        FROM dbo.CircularRole AS cr
        INNER JOIN dbo.Role AS r ON r.Id = cr.RoleId
        WHERE cr.CircularId = @VisibleId
        ORDER BY r.Name, r.Id;

        SELECT f.Id, f.Kind, f.OriginalName, f.ContentType, f.SizeBytes
        FROM dbo.CircularFile AS f
        WHERE f.CircularId = @VisibleId
        ORDER BY f.Kind DESC, f.Id;

        SELECT CONVERT(nvarchar(19), a.AcknowledgedAt, 126) + N'Z' AS AcknowledgedAt,
               CASE WHEN u.Id IS NULL THEN NULL ELSE LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) END AS AcknowledgedByName
        FROM dbo.CircularAcknowledgment AS a
        LEFT JOIN dbo.UserDetails AS u ON u.Id = a.AcknowledgedBy
        WHERE a.CircularId = @VisibleId AND @IsDiocesePortal = 0 AND a.ParishId = @ParishId;

        SELECT COUNT(1) AS Total, ISNULL(SUM(CASE WHEN t.Status = @AcknowledgedStatus THEN 1 ELSE 0 END), 0) AS Acknowledged,
               ISNULL(SUM(CASE WHEN t.Status = @PendingStatus THEN 1 ELSE 0 END), 0) AS Pending, ISNULL(SUM(CASE WHEN t.Status = @OverdueStatus THEN 1 ELSE 0 END), 0) AS Overdue
        FROM @Targets AS t
        HAVING @ReportId IS NOT NULL;
        RETURN;
    END

    IF @ActionId = 12
    BEGIN
        DECLARE @ReportSort nvarchar(20) = CASE WHEN @SortBy = N'acknowledgedAt' THEN N'acknowledgedAt' ELSE N'parishName' END;

        SELECT COUNT(1) AS Total, ISNULL(SUM(CASE WHEN t.Status = @AcknowledgedStatus THEN 1 ELSE 0 END), 0) AS Acknowledged,
               ISNULL(SUM(CASE WHEN t.Status = @PendingStatus THEN 1 ELSE 0 END), 0) AS Pending, ISNULL(SUM(CASE WHEN t.Status = @OverdueStatus THEN 1 ELSE 0 END), 0) AS Overdue
        FROM @Targets AS t
        HAVING @ReportId IS NOT NULL;

        SELECT t.ParishId, t.ParishName, t.Status,
               CASE WHEN u.Id IS NULL THEN NULL ELSE LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) END AS AcknowledgedByName,
               CONVERT(nvarchar(19), t.AcknowledgedAt, 126) + N'Z' AS AcknowledgedAt, t.IsLate
        FROM @Targets AS t
        LEFT JOIN dbo.UserDetails AS u ON u.Id = t.AcknowledgedBy
        WHERE (@Prefix IS NULL OR t.ParishName LIKE @Prefix) AND (@Status IS NULL OR t.Status = @Status)
        ORDER BY CASE WHEN @ReportSort = N'parishName' AND @SortDescending = 0 THEN t.ParishName END ASC,
                 CASE WHEN @ReportSort = N'parishName' AND @SortDescending = 1 THEN t.ParishName END DESC,
                 CASE WHEN @ReportSort = N'acknowledgedAt' AND @SortDescending = 0 THEN t.AcknowledgedAt END ASC,
                 CASE WHEN @ReportSort = N'acknowledgedAt' AND @SortDescending = 1 THEN t.AcknowledgedAt END DESC,
                 t.ParishId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount
        FROM @Targets AS t
        WHERE (@Prefix IS NULL OR t.ParishName LIKE @Prefix) AND (@Status IS NULL OR t.Status = @Status);
        RETURN;
    END

    -- List (5): the visible set as four branches (each a seek on its own index; the branches the caller's portal and @Source do not need are pruned by RECOMPILE), the page
    -- of ids first, then the columns of the page rows, then the count.
    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @SortKey nvarchar(20) = CASE WHEN @SortBy IN (N'number', N'title', N'status', N'publishAt', N'issueDate') THEN @SortBy ELSE N'issueDate' END;
        DECLARE @Descending bit = CASE WHEN @SortBy IN (N'number', N'title', N'status', N'publishAt', N'issueDate') THEN @SortDescending ELSE 1 END;
        DECLARE @YearFrom date = CASE WHEN @Year IS NULL THEN NULL ELSE DATEFROMPARTS(@Year, 1, 1) END;
        DECLARE @YearTo date = CASE WHEN @Year IS NULL THEN NULL ELSE DATEADD(YEAR, 1, DATEFROMPARTS(@Year, 1, 1)) END;
        DECLARE @Pending bit = CASE WHEN @IsDiocesePortal = 0 AND @PendingAcknowledgment = 1 THEN 1 ELSE 0 END;
        DECLARE @LiveParishes int = CASE WHEN @IsDiocesePortal = 1
                                         THEN (SELECT COUNT(1) FROM dbo.Parish AS p WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0) END;

        WITH Visible AS
        (
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.PublishAt, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured
            FROM dbo.Circular AS c
            WHERE @IsDiocesePortal = 1 AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.IsDeleted = 0
              AND (@CanManage = 1 OR (c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)))
            UNION ALL
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.PublishAt, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured
            FROM dbo.Circular AS c
            WHERE @IsDiocesePortal = 0 AND @Pending = 0 AND ISNULL(@Source, 0) IN (0, 1) AND c.DioceseId = @DioceseId AND c.ParishId = @ParishId AND c.IsDeleted = 0
              AND (@CanManage = 1
                   OR (c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                            OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))))
            UNION ALL
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.PublishAt, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured
            FROM dbo.Circular AS c
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.AllParishes = 1 AND c.IsDeleted = 0
              AND c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
              AND (@Pending = 0 OR (c.IsAcknowledgmentRequired = 1 AND c.Status = @Published
                                    AND NOT EXISTS (SELECT 1 FROM dbo.CircularAcknowledgment AS a WHERE a.CircularId = c.Id AND a.ParishId = @ParishId)))
              AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                   OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))
            UNION ALL
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.PublishAt, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured
            FROM dbo.CircularParish AS cp
            INNER JOIN dbo.Circular AS c ON c.Id = cp.CircularId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND cp.ParishId = @ParishId
              AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.AllParishes = 0 AND c.IsDeleted = 0
              AND c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
              AND (@Pending = 0 OR (c.IsAcknowledgmentRequired = 1 AND c.Status = @Published
                                    AND NOT EXISTS (SELECT 1 FROM dbo.CircularAcknowledgment AS a WHERE a.CircularId = c.Id AND a.ParishId = @ParishId)))
              AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                   OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))
        )
        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM Visible AS v
        WHERE (@Prefix IS NULL OR v.CircularNumber LIKE @Prefix OR v.Title LIKE @Prefix)
          AND (@CategoryId IS NULL OR v.CategoryId = @CategoryId)
          AND (@IssuedById IS NULL OR v.IssuedById = @IssuedById)
          AND (@LanguageId IS NULL OR v.LanguageId = @LanguageId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (@YearFrom IS NULL OR (v.IssueDate >= @YearFrom AND v.IssueDate < @YearTo))
        ORDER BY CASE WHEN @SortKey = N'number' AND @Descending = 0 THEN v.CircularNumber END ASC,
                 CASE WHEN @SortKey = N'number' AND @Descending = 1 THEN v.CircularNumber END DESC,
                 CASE WHEN @SortKey = N'title' AND @Descending = 0 THEN v.Title END ASC,
                 CASE WHEN @SortKey = N'title' AND @Descending = 1 THEN v.Title END DESC,
                 CASE WHEN @SortKey = N'publishAt' AND @Descending = 0 THEN v.PublishAt END ASC,
                 CASE WHEN @SortKey = N'publishAt' AND @Descending = 1 THEN v.PublishAt END DESC,
                 CASE WHEN @SortKey = N'status' AND @Descending = 0 THEN v.Status END ASC,
                 CASE WHEN @SortKey = N'status' AND @Descending = 1 THEN v.Status END DESC,
                 CASE WHEN @SortKey = N'issueDate' AND @Descending = 0 THEN v.IssueDate END ASC,
                 CASE WHEN @SortKey = N'issueDate' AND @Descending = 1 THEN v.IssueDate END DESC,
                 CASE WHEN @Descending = 0 THEN v.Id END ASC,
                 v.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT c.Id, c.CircularNumber, c.Title, g.Name AS CategoryName, i.Name AS IssuedByName, l.Name AS LanguageName, CONVERT(char(10), c.IssueDate, 23) AS IssueDate,
               CONVERT(char(10), c.EffectiveDate, 23) AS EffectiveDate, c.Status, CONVERT(nvarchar(19), c.PublishAt, 126) + N'Z' AS PublishAt, c.IsFeatured,
               CAST(CASE WHEN c.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR c.ParishId = @ParishId) THEN 1 ELSE 0 END AS bit) AS IsEditable,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Circular AS s WHERE s.SupersedesId = c.Id AND s.IsDeleted = 0 AND s.Status = @Published AND s.PublishAt <= @Now)
                         THEN 1 ELSE 0 END AS bit) AS IsSuperseded,
               c.IsAcknowledgmentRequired, CONVERT(char(10), c.AcknowledgmentDueDate, 23) AS AcknowledgmentDueDate,
               pa.AcknowledgedAt,
               CAST(CASE WHEN @IsDiocesePortal = 1 OR c.ParishId IS NOT NULL OR c.IsAcknowledgmentRequired = 0 THEN 0
                         WHEN pa.AcknowledgedAt IS NOT NULL THEN @AcknowledgedStatus
                         WHEN c.Status <> @Published THEN 0
                         WHEN c.AcknowledgmentDueDate < @Today THEN @OverdueStatus
                         ELSE @PendingStatus END AS tinyint) AS AcknowledgmentStatus,
               CASE WHEN @IsDiocesePortal = 1 AND c.IsAcknowledgmentRequired = 1
                    THEN (SELECT COUNT(1) FROM dbo.CircularAcknowledgment AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId
                          WHERE a.CircularId = c.Id AND p.IsDeleted = 0
                            AND ((c.AllParishes = 1 AND p.MainParishId IS NULL) OR EXISTS (SELECT 1 FROM dbo.CircularParish AS cp WHERE cp.CircularId = c.Id AND cp.ParishId = p.Id))) END AS AcknowledgedCount,
               CASE WHEN @IsDiocesePortal = 1 AND c.IsAcknowledgmentRequired = 1
                    THEN CASE WHEN c.AllParishes = 1 THEN @LiveParishes
                              ELSE (SELECT COUNT(1) FROM dbo.CircularParish AS cp INNER JOIN dbo.Parish AS p ON p.Id = cp.ParishId WHERE cp.CircularId = c.Id AND p.IsDeleted = 0) END END AS TargetCount
        FROM @Page AS pg
        INNER JOIN dbo.Circular AS c ON c.Id = pg.Id
        INNER JOIN dbo.CircularIssuer AS i ON i.Id = c.IssuedById
        INNER JOIN dbo.CircularCategory AS g ON g.Id = c.CategoryId
        LEFT JOIN dbo.Language AS l ON l.Id = c.LanguageId
        OUTER APPLY (SELECT CONVERT(nvarchar(19), a.AcknowledgedAt, 126) + N'Z' AS AcknowledgedAt FROM dbo.CircularAcknowledgment AS a
                     WHERE @IsDiocesePortal = 0 AND a.CircularId = c.Id AND a.ParishId = @ParishId) AS pa
        ORDER BY pg.RowNo;

        WITH Visible AS
        (
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured
            FROM dbo.Circular AS c
            WHERE @IsDiocesePortal = 1 AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.IsDeleted = 0
              AND (@CanManage = 1 OR (c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)))
            UNION ALL
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured
            FROM dbo.Circular AS c
            WHERE @IsDiocesePortal = 0 AND @Pending = 0 AND ISNULL(@Source, 0) IN (0, 1) AND c.DioceseId = @DioceseId AND c.ParishId = @ParishId AND c.IsDeleted = 0
              AND (@CanManage = 1
                   OR (c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                            OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))))
            UNION ALL
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured
            FROM dbo.Circular AS c
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.AllParishes = 1 AND c.IsDeleted = 0
              AND c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
              AND (@Pending = 0 OR (c.IsAcknowledgmentRequired = 1 AND c.Status = @Published
                                    AND NOT EXISTS (SELECT 1 FROM dbo.CircularAcknowledgment AS a WHERE a.CircularId = c.Id AND a.ParishId = @ParishId)))
              AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                   OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))
            UNION ALL
            SELECT c.Id, c.CircularNumber, c.Title, c.IssueDate, c.Status, c.CategoryId, c.IssuedById, c.LanguageId, c.IsFeatured
            FROM dbo.CircularParish AS cp
            INNER JOIN dbo.Circular AS c ON c.Id = cp.CircularId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND cp.ParishId = @ParishId
              AND c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.AllParishes = 0 AND c.IsDeleted = 0
              AND c.Status IN (@Published, @Withdrawn) AND c.PublishAt <= @Now AND (c.ExpiresAt IS NULL OR c.ExpiresAt > @Now)
              AND (@Pending = 0 OR (c.IsAcknowledgmentRequired = 1 AND c.Status = @Published
                                    AND NOT EXISTS (SELECT 1 FROM dbo.CircularAcknowledgment AS a WHERE a.CircularId = c.Id AND a.ParishId = @ParishId)))
              AND (NOT EXISTS (SELECT 1 FROM dbo.CircularRole AS cr WHERE cr.CircularId = c.Id)
                   OR EXISTS (SELECT 1 FROM dbo.CircularRole AS cr INNER JOIN @Held AS h ON h.RoleId = cr.RoleId WHERE cr.CircularId = c.Id))
        )
        SELECT COUNT(1) AS TotalCount
        FROM Visible AS v
        WHERE (@Prefix IS NULL OR v.CircularNumber LIKE @Prefix OR v.Title LIKE @Prefix)
          AND (@CategoryId IS NULL OR v.CategoryId = @CategoryId)
          AND (@IssuedById IS NULL OR v.IssuedById = @IssuedById)
          AND (@LanguageId IS NULL OR v.LanguageId = @LanguageId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (@YearFrom IS NULL OR (v.IssueDate >= @YearFrom AND v.IssueDate < @YearTo))
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The actions that change an existing circular (2, 3, 7, 8, 10): the circular must be a live circular of the caller's scope, and the caller must manage the feature.
    DECLARE @Item int = CASE WHEN @ActionId IN (2, 3, 10) THEN @Id ELSE @CircularId END;
    IF @ActionId IN (2, 3, 7, 8, 10)
       AND (@CanManage = 0
            OR NOT EXISTS (SELECT 1 FROM dbo.Circular AS c
                           WHERE c.Id = @Item AND c.DioceseId = @DioceseId AND c.IsDeleted = 0
                             AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR c.ParishId = @ParishId)))
    BEGIN
        IF @ActionId = 8
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS StoredName;
        ELSE IF @ActionId = 7
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
        ELSE
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE dbo.Circular SET IsDeleted = 1, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        DECLARE @NewFileId int;
        DECLARE @Replaced TABLE (StoredName nvarchar(100) NOT NULL);
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The circular row is locked so two uploads at once cannot both pass the count or both keep a circular file.
            UPDATE dbo.Circular SET UpdatedAt = UpdatedAt WHERE Id = @CircularId;

            IF @Kind = @AttachmentKind AND (SELECT COUNT(1) FROM dbo.CircularFile WHERE CircularId = @CircularId AND Kind = @AttachmentKind) >= @MaxAttachments
            BEGIN
                COMMIT TRANSACTION;   -- nothing was changed; a COMMIT (not a ROLLBACK) keeps the procedure usable inside a caller's transaction
                SELECT -8 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
                RETURN;
            END

            IF @Kind = @CircularFileKind
                DELETE FROM dbo.CircularFile OUTPUT deleted.StoredName INTO @Replaced (StoredName) WHERE CircularId = @CircularId AND Kind = @CircularFileKind;

            INSERT INTO dbo.CircularFile (CircularId, Kind, OriginalName, StoredName, ContentType, SizeBytes, CreatedBy)
            VALUES (@CircularId, @Kind, @OriginalName, @StoredName, @ContentType, @SizeBytes, @CallerId);
            SET @NewFileId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewFileId AS Result, (SELECT TOP (1) StoredName FROM @Replaced) AS PreviousStoredName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        IF ISNULL(@Kind, @AttachmentKind) = @CircularFileKind AND EXISTS (SELECT 1 FROM dbo.Circular WHERE Id = @CircularId AND Status IN (@Published, @Withdrawn))
        BEGIN
            SELECT -9 AS Result, CAST(NULL AS nvarchar(100)) AS StoredName;
            RETURN;
        END

        DECLARE @Removed TABLE (StoredName nvarchar(100) NOT NULL);
        DELETE FROM dbo.CircularFile
        OUTPUT deleted.StoredName INTO @Removed (StoredName)
        WHERE CircularId = @CircularId
          AND ((ISNULL(@Kind, @AttachmentKind) = @CircularFileKind AND Kind = @CircularFileKind)
               OR (ISNULL(@Kind, @AttachmentKind) = @AttachmentKind AND Kind = @AttachmentKind AND Id = @FileId));
        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredName FROM @Removed) AS StoredName;
        RETURN;
    END

    -- Set status (10): withdraw a Published circular, or republish a Withdrawn one (with its circular file).
    IF @ActionId = 10
    BEGIN
        DECLARE @CurrentStatus tinyint = (SELECT Status FROM dbo.Circular WHERE Id = @Id);
        IF NOT ((@Status = @Withdrawn AND @CurrentStatus = @Published) OR (@Status = @Published AND @CurrentStatus = @Withdrawn))
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        IF @Status = @Published AND NOT EXISTS (SELECT 1 FROM dbo.CircularFile AS f WHERE f.CircularId = @Id AND f.Kind = @CircularFileKind)
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        UPDATE dbo.Circular SET Status = @Status, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND Status = @CurrentStatus;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    -- Insert (1) and update (2): an insert needs the right too.
    IF @ActionId = 1 AND @CanManage = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.CircularIssuer AS i WHERE i.Id = @IssuedById AND i.IsDeleted = 0 AND (i.DioceseId IS NULL OR i.DioceseId = @DioceseId))
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @LanguageId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Language AS l WHERE l.Id = @LanguageId AND l.IsActive = 1)
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.CircularCategory AS g WHERE g.Id = @CategoryId AND g.IsDeleted = 0 AND (g.DioceseId IS NULL OR g.DioceseId = @DioceseId))
    BEGIN
        SELECT -5 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM @RoleIds AS x WHERE NOT EXISTS (SELECT 1 FROM @OfferedRoles AS o WHERE o.Id = x.Id))
    BEGIN
        SELECT -6 AS Result;
        RETURN;
    END

    DECLARE @StoreAllParishes bit = CASE WHEN @IsDiocesePortal = 1 THEN ISNULL(@AllParishes, 0) ELSE 0 END;
    IF @IsDiocesePortal = 1
       AND ((@StoreAllParishes = 0 AND NOT EXISTS (SELECT 1 FROM @ParishIds))
            OR EXISTS (SELECT 1 FROM @ParishIds AS x
                       WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = x.Id AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0)))
    BEGIN
        SELECT -7 AS Result;
        RETURN;
    END

    -- The circular to supersede: a live circular of the same owner, not this one, not superseded by another live circular, and not one this circular already precedes
    -- (the chain of its predecessors must not reach this circular: no cycle).
    IF @SupersedesId IS NOT NULL
    BEGIN
        DECLARE @SupersedeValid bit = 0;
        IF EXISTS (SELECT 1 FROM dbo.Circular AS c
                   WHERE c.Id = @SupersedesId AND c.DioceseId = @DioceseId AND c.IsDeleted = 0 AND c.Id <> ISNULL(@Id, 0)
                     AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR (@IsDiocesePortal = 0 AND c.ParishId = @ParishId)))
           AND NOT EXISTS (SELECT 1 FROM dbo.Circular AS s WHERE s.SupersedesId = @SupersedesId AND s.IsDeleted = 0 AND s.Id <> ISNULL(@Id, 0))
            SET @SupersedeValid = 1;

        IF @SupersedeValid = 1 AND @Id IS NOT NULL
        BEGIN
            DECLARE @Below TABLE (Id int NOT NULL PRIMARY KEY);
            WITH Chain AS
            (
                SELECT c.SupersedesId AS Id FROM dbo.Circular AS c WHERE c.Id = @SupersedesId AND c.SupersedesId IS NOT NULL
                UNION ALL
                SELECT c.SupersedesId FROM dbo.Circular AS c INNER JOIN Chain AS ch ON c.Id = ch.Id WHERE c.SupersedesId IS NOT NULL AND c.Id <> @Id
            )
            INSERT INTO @Below (Id) SELECT DISTINCT ch.Id FROM Chain AS ch OPTION (MAXRECURSION 1000);
            IF EXISTS (SELECT 1 FROM @Below WHERE Id = @Id)
                SET @SupersedeValid = 0;
        END

        IF @SupersedeValid = 0
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END
    END

    -- A Published circular needs its circular file (never there on an insert).
    IF @Status = @Published
       AND (@ActionId = 1 OR NOT EXISTS (SELECT 1 FROM dbo.CircularFile AS f WHERE f.CircularId = @Id AND f.Kind = @CircularFileKind))
    BEGIN
        SELECT -9 AS Result;
        RETURN;
    END

    -- The values a choice switches off are stored NULL (the form may still carry them); an empty number is assigned (insert) or kept (update).
    SET @Title = LTRIM(RTRIM(@Title));
    SET @CircularNumber = NULLIF(LTRIM(RTRIM(@CircularNumber)), N'');
    SET @IsAcknowledgmentRequired = CASE WHEN @IsDiocesePortal = 1 THEN ISNULL(@IsAcknowledgmentRequired, 0) ELSE 0 END;
    IF @IsAcknowledgmentRequired = 0
        SET @AcknowledgmentDueDate = NULL;

    IF @CircularNumber IS NOT NULL
       AND EXISTS (SELECT 1 FROM dbo.Circular AS c
                   WHERE c.DioceseId = @DioceseId AND c.CircularNumber = @CircularNumber AND c.IsDeleted = 0 AND c.Id <> ISNULL(@Id, 0)
                     AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR (@IsDiocesePortal = 0 AND c.ParishId = @ParishId)))
    BEGIN
        SELECT -10 AS Result;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1
        BEGIN
            DECLARE @NumberSeq int = NULL;
            IF @CircularNumber IS NULL
            BEGIN
                DECLARE @NumberYearFrom date = DATEFROMPARTS(YEAR(@IssueDate), 1, 1);
                DECLARE @NumberYearTo date = DATEADD(YEAR, 1, DATEFROMPARTS(YEAR(@IssueDate), 1, 1));

                -- The next sequence of the owner and year; the range lock keeps two inserts of the same owner and year from taking the same one.
                IF @IsDiocesePortal = 1
                    SELECT @NumberSeq = ISNULL(MAX(c.NumberSeq), 0) + 1
                    FROM dbo.Circular AS c WITH (UPDLOCK, HOLDLOCK)
                    WHERE c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.IsDeleted IN (0, 1) AND c.IssueDate >= @NumberYearFrom AND c.IssueDate < @NumberYearTo;
                ELSE
                    SELECT @NumberSeq = ISNULL(MAX(c.NumberSeq), 0) + 1
                    FROM dbo.Circular AS c WITH (UPDLOCK, HOLDLOCK)
                    WHERE c.DioceseId = @DioceseId AND c.ParishId = @ParishId AND c.IsDeleted IN (0, 1) AND c.IssueDate >= @NumberYearFrom AND c.IssueDate < @NumberYearTo;

                SET @CircularNumber = CONCAT(YEAR(@IssueDate), N'/', CASE WHEN @NumberSeq < 1000 THEN RIGHT(CONCAT(N'00', @NumberSeq), 3) ELSE CAST(@NumberSeq AS nvarchar(10)) END);

                -- A number typed by a user may already hold the next value: skip it.
                WHILE EXISTS (SELECT 1 FROM dbo.Circular AS c
                              WHERE c.DioceseId = @DioceseId AND c.CircularNumber = @CircularNumber AND c.IsDeleted = 0
                                AND ((@IsDiocesePortal = 1 AND c.ParishId IS NULL) OR (@IsDiocesePortal = 0 AND c.ParishId = @ParishId)))
                BEGIN
                    SET @NumberSeq += 1;
                    SET @CircularNumber = CONCAT(YEAR(@IssueDate), N'/', CASE WHEN @NumberSeq < 1000 THEN RIGHT(CONCAT(N'00', @NumberSeq), 3) ELSE CAST(@NumberSeq AS nvarchar(10)) END);
                END
            END

            INSERT INTO dbo.Circular (DioceseId, ParishId, CircularNumber, NumberSeq, Title, IssueDate, IssuedById, CategoryId, LanguageId, ShortDescription, Content, EffectiveDate,
                                      ReadOutInstruction, IsAcknowledgmentRequired, AcknowledgmentDueDate, SupersedesId, Status, PublishAt, ExpiresAt, IsFeatured, AllParishes, CreatedBy)
            VALUES (@DioceseId, @ParishId, @CircularNumber, @NumberSeq, @Title, @IssueDate, @IssuedById, @CategoryId, @LanguageId, @ShortDescription, @Content, @EffectiveDate,
                    @ReadOutInstruction, @IsAcknowledgmentRequired, @AcknowledgmentDueDate, @SupersedesId, @Status, @PublishAt, @ExpiresAt, ISNULL(@IsFeatured, 0),
                    @StoreAllParishes, @CallerId);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE dbo.Circular
            SET NumberSeq = CASE WHEN @CircularNumber IS NULL OR @CircularNumber = CircularNumber THEN NumberSeq ELSE NULL END,
                CircularNumber = ISNULL(@CircularNumber, CircularNumber), Title = @Title, IssueDate = @IssueDate, IssuedById = @IssuedById, CategoryId = @CategoryId,
                LanguageId = @LanguageId, ShortDescription = @ShortDescription, Content = @Content, EffectiveDate = @EffectiveDate, ReadOutInstruction = @ReadOutInstruction,
                IsAcknowledgmentRequired = @IsAcknowledgmentRequired, AcknowledgmentDueDate = @AcknowledgmentDueDate, SupersedesId = @SupersedesId, Status = @Status,
                PublishAt = @PublishAt, ExpiresAt = @ExpiresAt, IsFeatured = ISNULL(@IsFeatured, 0), AllParishes = @StoreAllParishes, UpdatedBy = @CallerId,
                UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            DELETE FROM dbo.CircularParish WHERE CircularId = @Id;
            DELETE FROM dbo.CircularRole WHERE CircularId = @Id;
        END

        IF @IsDiocesePortal = 1 AND @StoreAllParishes = 0
            INSERT INTO dbo.CircularParish (CircularId, ParishId) SELECT @Id, x.Id FROM @ParishIds AS x;

        INSERT INTO dbo.CircularRole (CircularId, RoleId) SELECT @Id, x.Id FROM @RoleIds AS x;

        COMMIT TRANSACTION;
        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        -- The unique indexes are the backstop of the checks above when two saves run at once.
        IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Circular_Number%'
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END;

        IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Circular_SupersedesId%'
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO

-- The menu rows of Circulars in both portals and the rights copied from Announcements.
BEGIN TRANSACTION;

MERGE Diocese.ModuleFeature AS target
USING (VALUES (62, NULL, N'Circulars', 1, N'/circulars', N'FileText', 29, 1)) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

IF NOT EXISTS (SELECT 1 FROM Diocese.ModuleFeature WHERE Id = 62 AND Title = N'Circulars' AND RoutePath = N'/circulars')
    THROW 50004, 'Diocese.ModuleFeature 62 is used by another row: choose the next free id for Circulars.', 1;

MERGE Parish.ModuleFeature AS target
USING (VALUES (116, 17, N'Circulars', 2, N'/circulars', NULL, 54, 1)) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 116 AND Title = N'Circulars' AND RoutePath = N'/circulars')
    THROW 50005, 'Parish.ModuleFeature 116 is used by another row: choose the next free id for Circulars.', 1;

-- Diocese: every diocese right on 5 Announcements is copied to 62 Circulars.
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT a.DioceseId, a.RoleId, 62, a.AccessRight
FROM Diocese.ModuleRight AS a
WHERE a.FeatureId = 5
  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = a.DioceseId AND mr.RoleId = a.RoleId AND mr.FeatureId = 62);

-- New dioceses: the template ParishAcutis.DioceseDefaultRight.
INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
SELECT a.RoleId, 62, a.AccessRight
FROM ParishAcutis.DioceseDefaultRight AS a
WHERE a.FeatureId = 5
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS dr WHERE dr.RoleId = a.RoleId AND dr.FeatureId = 62);

-- Parish: the defaults (ParishId NULL) and the parish rows on 21 Announcements are copied to 116 Circulars.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT a.ParishId, a.RoleId, 116, a.AccessRight
FROM Parish.ModuleRight AS a
WHERE a.FeatureId = 21
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr
                  WHERE mr.FeatureId = 116 AND mr.RoleId = a.RoleId AND (mr.ParishId = a.ParishId OR (mr.ParishId IS NULL AND a.ParishId IS NULL)));

COMMIT TRANSACTION;
GO
