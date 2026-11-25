-- Newsletters of the Diocese and Parish portals (Diocese phase 11, Parish phase 15, step C; .claude/phases/Diocese/phase-11-communication-content/API-CONTRACT-NEWSLETTER.md, owner
-- decisions of 2026-11-23 / 24, on top of steps A, News, script 158, and B, Events, script 161). Shared by both portals through the DPCommon library, so the objects are in dbo
-- (decision P28). It EXTENDS AND REPLACES the Parish "Newsletters" (Parish feature 20, Parish.Newsletter, script 093, decision P57): the Parish portal keeps feature 20, its
-- id, route and rights; the live Parish.Newsletter rows are migrated into dbo.Newsletter here (idempotent); Parish.Newsletter and Parish.usp_Newsletter_Manage stay untouched
-- (retired, never dropped). Everything not stated below works exactly as News and Events: the targeting (a diocese item, ParishId NULL, is written by the Diocese portal only and
-- reaches all parishes or the parishes of dbo.NewsletterParish, and the roles of dbo.NewsletterRole, none = every user), the visibility rule, status / publish / expiry /
-- featured, soft delete, the files (hard delete, the service deletes the file), the @CanManage right computed by the service from the menu right. No public-website feature.
-- Tables:
--   dbo.NewsletterPublication  as dbo.ChurchEventCategory: Id, DioceseId (NULL = a system publication, IsSystem 1, read only), Name (100), soft delete, audit. Five system rows
--                              are seeded (Magazine, Weekly Bulletin, Parish Newsletter, Guide, Other). The diocese's own rows are kept on the Data Acquisition page (node 8,
--                              script 164).
--   dbo.Newsletter             one issue: DioceseId, ParishId (NULL = diocese item), PublicationId, Title (200), IssuePeriod (100, "Summer/Fall 2026"), IssueDate, ShortDescription
--                              (500, plain text), SourceType (1 File, 2 External Link), ExternalUrl (500; required for a link, NULL for a file), the cover (original and stored
--                              name), IsCurrent (at most one current issue per publication and owner: the filtered unique index UX_Newsletter_Current is the backstop of the
--                              clearing done by actions 1, 2 and 11), Status (1 Draft, 2 Published, 3 Archived), PublishAt and ExpiresAt (UTC; ExpiresAt after PublishAt),
--                              IsFeatured, AllParishes (diocese item only), soft delete, audit, and LegacyNewsletterId (the migrated Parish.Newsletter row, unique).
--   dbo.NewsletterParish       (NewsletterId, ParishId): the target parishes of a diocese item with AllParishes 0.
--   dbo.NewsletterRole         (NewsletterId, RoleId): the audience roles; no row = every user of the scope.
--   dbo.NewsletterFile         the issue file (Kind 2, one per newsletter: a new upload replaces the previous one in the same transaction; UX_NewsletterFile_NewsletterId is the
--                              backstop): names, content type, size; hard delete. The file of a soft-deleted newsletter stays.
--   The table type dbo.NewsIdListType (script 158) carries the parishes and the roles of a save.
-- dbo.usp_Newsletter_Manage: @DioceseId, @ParishId (NULL = Diocese portal, else the Parish portal user's parish), @CallerId (the signed-in user: audit and role match) and
-- @CanManage (1 when the caller's role holds Read/Write on the Newsletter feature of the portal; computed by the service, never from the request) always come from the token.
-- @ActionId in ascending order with no gaps (DefaultNumber), an unknown value THROWs 50001:
--   1 = insert (One)        the newsletter columns, @ParishIds and @RoleIds (NewsIdListType). Result: the new Id, or 0 the caller may not manage, -5 the publication is not
--                           offered, -6 a role is not offered, -7 (Diocese portal) a parish is not a live main parish of the diocese, or AllParishes 0 with no parish, -9 a
--                           Published File newsletter has no file yet (always on an insert: save as Draft, upload, then publish). The Parish portal's AllParishes and
--                           parishes are ignored; the ExternalUrl of a File newsletter is stored NULL; IsCurrent 1 clears the current issue of the same publication and owner.
--   2 = update (Two)        @Id and the same values. Result: 1, 0 not a newsletter of the caller's scope or the caller may not manage, -5, -6, -7, -9 (Published, File, no
--                           file). Parishes and roles replaced in the transaction; DioceseId, ParishId, CreatedBy never change.
--   3 = delete (Three)      @Id; soft delete (the files stay). Result: 1, 0.
--   4 = get by id (Four)    @Id; four result sets: the newsletter (all columns, PublicationName, IsDiocese, IsEditable, HasCover, HasFile; IssueDate yyyy-MM-dd, PublishAt and
--                           ExpiresAt ISO 8601 UTC ending in Z), its parishes (Id, Name; Diocese portal only), its roles (Id, Name), its file (Id, Kind, OriginalName,
--                           ContentType, SizeBytes). All empty when the newsletter is not visible.
--   5 = list (Five)         one page of the visible newsletters (Id, Title, PublicationName, IssuePeriod, IssueDate, SourceType, ExternalUrl, HasFile, HasCover, IsCurrent,
--                           Status, PublishAt, IsFeatured, IsDiocese, IsEditable), then TotalCount. Filters: @Search (prefix of the title), @PublicationId, @Status,
--                           @IsFeatured, @IsCurrent, @Year (the IssueDate year, a SARGable date range), @Source (Parish portal: 0 all, 1 own parish, 2 diocese). Sort whitelist
--                           issueDate (the default, latest first), title, status, publishAt; Id is the tie-breaker.
--   6 = options (Six)       three result sets: the publications offered to the diocese (Id, Name, IsSystem), the roles offered by the portal, the parishes (Diocese portal).
--   7 = add file (Seven)    @NewsletterId, @OriginalName, @StoredName, @ContentType, @SizeBytes. One row: Result (the new file Id, or 0 not an editable newsletter of the scope)
--                           and PreviousStoredName (the issue file it replaced, the service deletes its file; else NULL).
--   8 = remove file (Eight) @NewsletterId. One row: Result 1 and the StoredName the service deletes, 0 (not editable or no file) or -9 (the newsletter is a Published File
--                           newsletter: its file can be replaced, not removed).
--   9 = file info (Nine)    @NewsletterId, @Kind (NULL = the cover, 2 = the issue file). One row StoredName, OriginalName, ContentType of a VISIBLE newsletter, or no row.
--   10 = set cover (Ten)    @NewsletterId, @OriginalName, @StoredName (both NULL = remove). One row: Result 1 and PreviousStoredName, or Result 0.
--   11 = set current        @Id, @IsCurrent; the edit check of an update. Result 1 (IsCurrent 1 also clears the current issue of the same publication and owner), or 0.
--        (Eleven)
-- Visibility (actions 4, 5, 9), as News: Live = Status 2 AND PublishAt <= now AND (ExpiresAt IS NULL OR ExpiresAt > now), UTC. Role match = no NewsletterRole row, or the
-- caller holds one of its roles (dbo.UserDetails.PrimaryRoleId or dbo.UserRole).
--   Diocese portal: the diocese items of the diocese; with @CanManage every status, without it the live ones.
--   Parish portal, own items: with @CanManage every status, without it live and role match.
--   Parish portal, diocese items of the same diocese: live, AllParishes 1 or a NewsletterParish row for @ParishId, and role match; never editable.
-- dbo.usp_Newsletter_MigrateLegacy (no ActionId, one purpose): copies every live Parish.Newsletter row that has no dbo.Newsletter row yet (LegacyNewsletterId) into
-- dbo.Newsletter (owner the parish and its diocese, the system publication "Parish Newsletter", Title = Name, IssueDate = DateFrom, IssuePeriod "yyyy-MM-dd - yyyy-MM-dd" when
-- DateTo is set, SourceType 1, Status Published, PublishAt = CreatedAt, IsCurrent 0, no roles, the audit columns copied) with one dbo.NewsletterFile row (Kind 2, the same
-- stored and original names, content type and size) for each row it copied, in one transaction. The bytes are not moved by SQL: they stay in the Parish service's
-- Doc_BasePath folder Newsletters and are copied once by Source/Tests/E2E/Diocese/phase-11-communication-content/copy-legacy-newsletters.ps1. One row: LegacyLive, Migrated,
-- FilesAdded, MigratedTotal. Run by this script; a re-run adds nothing.
-- Menu (same script): Diocese.ModuleFeature 61 "Newsletter" /newsletters (a top item of the Communication section, right after 60 Events; icon BookOpen): the next free id
-- (61 to 69 free on 2026-11-24, 70 to 72 belong to another branch). Rights as News and Events: every row of Diocese.ModuleRight and ParishAcutis.DioceseDefaultRight on
-- Announcements (5) is copied to 61; a right that exists is never changed. Parish.ModuleFeature 20 "Newsletters" keeps its id, title, route and rights; it sits under 17
-- Communication and only its SortOrder becomes 54 so it follows 115 Events (53; the menu orders by SortOrder, then Id).
-- Depends on: 003, 004, 005, 013, 029, 054, 093, 142, 148, 158 (dbo.NewsIdListType). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: IX_Newsletter_List (DioceseId, ParishId, IsDeleted, IssueDate DESC, Id DESC) INCLUDE (the list columns): the list of a diocese and of a parish, and the Year range.
-- IX_Newsletter_AllParishes (DioceseId, IssueDate DESC, Id DESC) WHERE ParishId IS NULL AND AllParishes = 1 AND IsDeleted = 0: the diocese items reaching every parish.
-- UX_Newsletter_Current (DioceseId, PublicationId, ParishId) WHERE IsCurrent = 1 AND IsDeleted = 0: one current issue per publication and owner, and the seek of the clearing.
-- IX_Newsletter_PublicationId (PublicationId, DioceseId) WHERE IsDeleted = 0: the foreign key and the in-use test of a publication. IX_Newsletter_ParishId (ParishId) WHERE ParishId
-- IS NOT NULL: the foreign key. UX_Newsletter_LegacyNewsletterId WHERE LegacyNewsletterId IS NOT NULL: one migrated row per legacy row. IX_NewsletterParish_ParishId,
-- IX_NewsletterRole_RoleId, UX_NewsletterFile_NewsletterId: every foreign key column of the child tables has an index.
-- Checked 2026-11-24 (Source/Tests/Database/Diocese/phase-11-communication-content/check_163.sql, one transaction rolled back): 33 cases PASS (every ActionId with its success
-- and refusal codes; publish without file refused on insert, update and file removal; the single current issue per publication and owner; the file replaced in place; the
-- visibility parish A role 7 yes / parish B role 7 no / parish A role 1 no; the migration: counts match, columns and file rows copied, a re-run adds nothing, a migrated row
-- is visible to its parish only; SupportData node 8; menu 61 and its rights), and the unknown ActionId THROWs 50001.
-- Plan check (100,000 newsletters in one fictional diocese with 100 parishes: 40,000 diocese items, 20,000 for all parishes and 20,000 targeted; 30,000 of parish A, 30,000
-- over the 99 others; a third with audience role 7; a third published; issue dates over 20 years; steady-state call, ms / logical reads): list Diocese Read/Write page 1
-- 62 / 711, this year 47 / 407, page 2000 by title 183 / 1,049, Read Only search, featured and publication 62 / 843; Parish A Read/Write all sources page 1 162 / 16,252,
-- Read Only role 7 this year 135 / 5,503, current issues only 157 / 1,191, another parish 156 / 15,610 (as for News and Events, the cost of a parish list is the
-- diocese-wide branch: the 20,000 all-parish items read through IX_Newsletter_AllParishes with the role probes); get by id 0 / 27; set current 15 / 49; SupportData node 8
-- page 16 / 173. Applied twice to the shared development database on 2026-11-24.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'dbo.NewsletterPublication', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NewsletterPublication
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        DioceseId int           NULL,
        Name      nvarchar(100) NOT NULL,
        IsSystem  bit           NOT NULL CONSTRAINT DF_NewsletterPublication_IsSystem DEFAULT (0),
        IsDeleted bit           NOT NULL CONSTRAINT DF_NewsletterPublication_IsDeleted DEFAULT (0),
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_NewsletterPublication_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_NewsletterPublication PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_NewsletterPublication_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT CK_NewsletterPublication_System CHECK ((IsSystem = 1 AND DioceseId IS NULL) OR (IsSystem = 0 AND DioceseId IS NOT NULL))
    );
    CREATE UNIQUE INDEX UX_NewsletterPublication_DioceseId_Name ON dbo.NewsletterPublication (DioceseId, Name) WHERE IsDeleted = 0;
END
GO

-- The system publications (no diocese): matched by name, never renamed or removed by this script.
INSERT INTO dbo.NewsletterPublication (DioceseId, Name, IsSystem)
SELECT NULL, s.Name, 1
FROM (VALUES (N'Magazine'), (N'Weekly Bulletin'), (N'Parish Newsletter'), (N'Guide'), (N'Other')) AS s (Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.NewsletterPublication AS p WHERE p.DioceseId IS NULL AND p.Name = s.Name AND p.IsDeleted = 0);
GO

IF OBJECT_ID(N'dbo.Newsletter', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Newsletter
    (
        Id                 int            IDENTITY (1, 1) NOT NULL,
        DioceseId          int            NOT NULL,
        ParishId           int            NULL,
        PublicationId      int            NOT NULL,
        Title              nvarchar(200)  NOT NULL,
        IssuePeriod        nvarchar(100)  NULL,
        IssueDate          date           NOT NULL,
        ShortDescription   nvarchar(500)  NULL,
        SourceType         tinyint        NOT NULL,
        ExternalUrl        nvarchar(500)  NULL,
        CoverOriginalName  nvarchar(255)  NULL,
        CoverStoredName    nvarchar(100)  NULL,
        IsCurrent          bit            NOT NULL CONSTRAINT DF_Newsletter_IsCurrent DEFAULT (0),
        Status             tinyint        NOT NULL,
        PublishAt          datetime2(0)   NOT NULL,
        ExpiresAt          datetime2(0)   NULL,
        IsFeatured         bit            NOT NULL CONSTRAINT DF_Newsletter_IsFeatured DEFAULT (0),
        AllParishes        bit            NOT NULL CONSTRAINT DF_Newsletter_AllParishes DEFAULT (0),
        IsDeleted          bit            NOT NULL CONSTRAINT DF_Newsletter_IsDeleted DEFAULT (0),
        CreatedBy          int            NULL,
        CreatedAt          datetime2(3)   NOT NULL CONSTRAINT DF_Newsletter_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy          int            NULL,
        UpdatedAt          datetime2(3)   NULL,
        LegacyNewsletterId int            NULL,
        CONSTRAINT PK_Newsletter PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Newsletter_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Newsletter_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Newsletter_NewsletterPublication FOREIGN KEY (PublicationId) REFERENCES dbo.NewsletterPublication (Id),
        CONSTRAINT CK_Newsletter_Status CHECK (Status BETWEEN 1 AND 3),
        CONSTRAINT CK_Newsletter_SourceType CHECK ((SourceType = 1 AND ExternalUrl IS NULL) OR (SourceType = 2 AND ExternalUrl IS NOT NULL)),
        CONSTRAINT CK_Newsletter_Publish CHECK (ExpiresAt IS NULL OR ExpiresAt > PublishAt),
        CONSTRAINT CK_Newsletter_AllParishes CHECK (ParishId IS NULL OR AllParishes = 0)
    );
    CREATE INDEX IX_Newsletter_List ON dbo.Newsletter (DioceseId, ParishId, IsDeleted, IssueDate DESC, Id DESC)
        INCLUDE (Title, PublicationId, Status, PublishAt, ExpiresAt, IsFeatured, IsCurrent, AllParishes);
    CREATE INDEX IX_Newsletter_AllParishes ON dbo.Newsletter (DioceseId, IssueDate DESC, Id DESC)
        INCLUDE (Title, PublicationId, Status, PublishAt, ExpiresAt, IsFeatured, IsCurrent)
        WHERE ParishId IS NULL AND AllParishes = 1 AND IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Newsletter_Current ON dbo.Newsletter (DioceseId, PublicationId, ParishId) WHERE IsCurrent = 1 AND IsDeleted = 0;
    CREATE INDEX IX_Newsletter_PublicationId ON dbo.Newsletter (PublicationId, DioceseId) WHERE IsDeleted = 0;
    CREATE INDEX IX_Newsletter_ParishId ON dbo.Newsletter (ParishId) WHERE ParishId IS NOT NULL;
    CREATE UNIQUE INDEX UX_Newsletter_LegacyNewsletterId ON dbo.Newsletter (LegacyNewsletterId) WHERE LegacyNewsletterId IS NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.NewsletterParish', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NewsletterParish
    (
        NewsletterId int NOT NULL,
        ParishId     int NOT NULL,
        CONSTRAINT PK_NewsletterParish PRIMARY KEY CLUSTERED (NewsletterId, ParishId),
        CONSTRAINT FK_NewsletterParish_Newsletter FOREIGN KEY (NewsletterId) REFERENCES dbo.Newsletter (Id),
        CONSTRAINT FK_NewsletterParish_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE INDEX IX_NewsletterParish_ParishId ON dbo.NewsletterParish (ParishId);
END
GO

IF OBJECT_ID(N'dbo.NewsletterRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NewsletterRole
    (
        NewsletterId int NOT NULL,
        RoleId       int NOT NULL,
        CONSTRAINT PK_NewsletterRole PRIMARY KEY CLUSTERED (NewsletterId, RoleId),
        CONSTRAINT FK_NewsletterRole_Newsletter FOREIGN KEY (NewsletterId) REFERENCES dbo.Newsletter (Id),
        CONSTRAINT FK_NewsletterRole_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id)
    );
    CREATE INDEX IX_NewsletterRole_RoleId ON dbo.NewsletterRole (RoleId);
END
GO

IF OBJECT_ID(N'dbo.NewsletterFile', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NewsletterFile
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        NewsletterId int           NOT NULL,
        Kind         tinyint       NOT NULL,
        OriginalName nvarchar(255) NOT NULL,
        StoredName   nvarchar(100) NOT NULL,
        ContentType  nvarchar(100) NOT NULL,
        SizeBytes    int           NOT NULL,
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_NewsletterFile_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_NewsletterFile PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_NewsletterFile_Newsletter FOREIGN KEY (NewsletterId) REFERENCES dbo.Newsletter (Id),
        CONSTRAINT CK_NewsletterFile_Kind CHECK (Kind = 2),
        CONSTRAINT CK_NewsletterFile_SizeBytes CHECK (SizeBytes > 0)
    );
    CREATE UNIQUE INDEX UX_NewsletterFile_StoredName ON dbo.NewsletterFile (StoredName);
    CREATE UNIQUE INDEX UX_NewsletterFile_NewsletterId ON dbo.NewsletterFile (NewsletterId, Kind);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Newsletter_Manage
    @ActionId         int,
    @DioceseId        int,
    @ParishId         int                = NULL,
    @CallerId         int,
    @CanManage        bit                = 0,
    @Id               int                = NULL,
    @PublicationId    int                = NULL,
    @Title            nvarchar(200)      = NULL,
    @IssuePeriod      nvarchar(100)      = NULL,
    @IssueDate        date               = NULL,
    @ShortDescription nvarchar(500)      = NULL,
    @SourceType       tinyint            = NULL,
    @ExternalUrl      nvarchar(500)      = NULL,
    @IsCurrent        bit                = NULL,
    @Status           tinyint            = NULL,
    @PublishAt        datetime2(0)       = NULL,
    @ExpiresAt        datetime2(0)       = NULL,
    @IsFeatured       bit                = NULL,
    @AllParishes      bit                = NULL,
    @ParishIds        dbo.NewsIdListType READONLY,
    @RoleIds          dbo.NewsIdListType READONLY,
    @NewsletterId     int                = NULL,
    @Kind             tinyint            = NULL,
    @OriginalName     nvarchar(255)      = NULL,
    @StoredName       nvarchar(100)      = NULL,
    @ContentType      nvarchar(100)      = NULL,
    @SizeBytes        int                = NULL,
    @Source           tinyint            = NULL,
    @Year             int                = NULL,
    @PageNumber       int                = 1,
    @PageSize         int                = 10,
    @Search           nvarchar(100)      = NULL,
    @SortBy           nvarchar(50)       = NULL,
    @SortDescending   bit                = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 11
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Published tinyint = 2, @GlobalRoleType tinyint = 0, @ParishRoleType tinyint = 2, @IssueFileKind tinyint = 2, @FileSource tinyint = 1;
    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @IsDiocesePortal bit = CASE WHEN @ParishId IS NULL THEN 1 ELSE 0 END;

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
        SELECT p.Id, p.Name, p.IsSystem
        FROM dbo.NewsletterPublication AS p
        WHERE p.IsDeleted = 0 AND (p.DioceseId IS NULL OR p.DioceseId = @DioceseId)
        ORDER BY p.Name, p.Id;

        SELECT o.Id, o.Name FROM @OfferedRoles AS o ORDER BY o.Name, o.Id;

        SELECT p.Id, p.Name
        FROM dbo.Parish AS p
        WHERE @IsDiocesePortal = 1 AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;
        RETURN;
    END

    -- The roles the caller holds (the role match of actions 4, 5 and 9).
    DECLARE @Held TABLE (RoleId int NOT NULL PRIMARY KEY);
    IF @ActionId IN (4, 5, 9)
        INSERT INTO @Held (RoleId)
        SELECT u.PrimaryRoleId FROM dbo.UserDetails AS u WHERE u.Id = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IS NOT NULL
        UNION
        SELECT ur.RoleId FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE ur.UserId = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0;

    -- Get by id (4) and file info (9): the one newsletter, when the caller may see it.
    IF @ActionId IN (4, 9)
    BEGIN
        DECLARE @VisibleId int = NULL, @Editable bit = 0;
        DECLARE @Target int = CASE WHEN @ActionId = 4 THEN @Id ELSE @NewsletterId END;

        SELECT @VisibleId = n.Id,
               @Editable = CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId) THEN 1 ELSE 0 END
        FROM dbo.Newsletter AS n
        WHERE n.Id = @Target AND n.DioceseId = @DioceseId AND n.IsDeleted = 0
          AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL
                AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now))))
               OR (@IsDiocesePortal = 0 AND n.ParishId = @ParishId
                   AND (@CanManage = 1
                        OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                            AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                                 OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id)))))
               OR (@IsDiocesePortal = 0 AND n.ParishId IS NULL
                   AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                   AND (n.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.NewsletterParish AS np WHERE np.NewsletterId = n.Id AND np.ParishId = @ParishId))
                   AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                        OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))));

        IF @ActionId = 9
        BEGIN
            IF @Kind IS NULL
                SELECT n.CoverStoredName AS StoredName, n.CoverOriginalName AS OriginalName,
                       CASE WHEN n.CoverStoredName LIKE N'%.png' THEN N'image/png' ELSE N'image/jpeg' END AS ContentType
                FROM dbo.Newsletter AS n
                WHERE n.Id = @VisibleId AND n.CoverStoredName IS NOT NULL;
            ELSE
                SELECT f.StoredName, f.OriginalName, f.ContentType
                FROM dbo.NewsletterFile AS f
                WHERE f.NewsletterId = @VisibleId AND f.Kind = @Kind;
            RETURN;
        END

        SELECT n.Id, n.ParishId, n.PublicationId, p.Name AS PublicationName, n.Title, n.IssuePeriod, CONVERT(char(10), n.IssueDate, 23) AS IssueDate, n.ShortDescription,
               n.SourceType, n.ExternalUrl, n.CoverOriginalName, n.IsCurrent, n.Status, CONVERT(nvarchar(19), n.PublishAt, 126) + N'Z' AS PublishAt,
               CONVERT(nvarchar(19), n.ExpiresAt, 126) + N'Z' AS ExpiresAt, n.IsFeatured, n.AllParishes, CAST(CASE WHEN n.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               @Editable AS IsEditable, CAST(CASE WHEN n.CoverStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.NewsletterFile AS f WHERE f.NewsletterId = n.Id) THEN 1 ELSE 0 END AS bit) AS HasFile
        FROM dbo.Newsletter AS n
        INNER JOIN dbo.NewsletterPublication AS p ON p.Id = n.PublicationId
        WHERE n.Id = @VisibleId;

        SELECT p.Id, p.Name
        FROM dbo.NewsletterParish AS np
        INNER JOIN dbo.Parish AS p ON p.Id = np.ParishId
        WHERE np.NewsletterId = @VisibleId AND @IsDiocesePortal = 1
        ORDER BY p.Name, p.Id;

        SELECT r.Id, r.Name
        FROM dbo.NewsletterRole AS nr
        INNER JOIN dbo.Role AS r ON r.Id = nr.RoleId
        WHERE nr.NewsletterId = @VisibleId
        ORDER BY r.Name, r.Id;

        SELECT f.Id, f.Kind, f.OriginalName, f.ContentType, f.SizeBytes
        FROM dbo.NewsletterFile AS f
        WHERE f.NewsletterId = @VisibleId
        ORDER BY f.Kind, f.Id;
        RETURN;
    END

    -- List (5): the visible set as four branches (each a seek on its own index; the branches the caller's portal and @Source do not need are pruned by RECOMPILE), the page
    -- of ids first, then the columns of the page rows, then the count.
    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @SearchPrefix nvarchar(101) = CASE WHEN @Search IS NULL THEN NULL ELSE @Search + N'%' END;
        DECLARE @SortKey nvarchar(20) = CASE WHEN @SortBy IN (N'title', N'status', N'publishAt', N'issueDate') THEN @SortBy ELSE N'issueDate' END;
        DECLARE @Descending bit = CASE WHEN @SortBy IN (N'title', N'status', N'publishAt', N'issueDate') THEN @SortDescending ELSE 1 END;
        DECLARE @YearFrom date = CASE WHEN @Year IS NULL THEN NULL ELSE DATEFROMPARTS(@Year, 1, 1) END;
        DECLARE @YearTo date = CASE WHEN @Year IS NULL THEN NULL ELSE DATEADD(YEAR, 1, DATEFROMPARTS(@Year, 1, 1)) END;

        WITH Visible AS
        (
            SELECT n.Id, n.Title, n.IssueDate, n.PublishAt, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 1 AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.IsDeleted = 0
              AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)))
            UNION ALL
            SELECT n.Id, n.Title, n.IssueDate, n.PublishAt, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND n.DioceseId = @DioceseId AND n.ParishId = @ParishId AND n.IsDeleted = 0
              AND (@CanManage = 1
                   OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                            OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))))
            UNION ALL
            SELECT n.Id, n.Title, n.IssueDate, n.PublishAt, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 1 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))
            UNION ALL
            SELECT n.Id, n.Title, n.IssueDate, n.PublishAt, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.NewsletterParish AS np
            INNER JOIN dbo.Newsletter AS n ON n.Id = np.NewsletterId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND np.ParishId = @ParishId
              AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 0 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))
        )
        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM Visible AS v
        WHERE (@SearchPrefix IS NULL OR v.Title LIKE @SearchPrefix)
          AND (@PublicationId IS NULL OR v.PublicationId = @PublicationId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (@IsCurrent IS NULL OR v.IsCurrent = @IsCurrent)
          AND (@YearFrom IS NULL OR (v.IssueDate >= @YearFrom AND v.IssueDate < @YearTo))
        ORDER BY CASE WHEN @SortKey = N'title' AND @Descending = 0 THEN v.Title END ASC,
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

        SELECT n.Id, n.Title, p.Name AS PublicationName, n.IssuePeriod, CONVERT(char(10), n.IssueDate, 23) AS IssueDate, n.SourceType, n.ExternalUrl,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.NewsletterFile AS f WHERE f.NewsletterId = n.Id) THEN 1 ELSE 0 END AS bit) AS HasFile,
               CAST(CASE WHEN n.CoverStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover, n.IsCurrent, n.Status,
               CONVERT(nvarchar(19), n.PublishAt, 126) + N'Z' AS PublishAt, n.IsFeatured,
               CAST(CASE WHEN n.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId) THEN 1 ELSE 0 END AS bit) AS IsEditable
        FROM @Page AS pg
        INNER JOIN dbo.Newsletter AS n ON n.Id = pg.Id
        INNER JOIN dbo.NewsletterPublication AS p ON p.Id = n.PublicationId
        ORDER BY pg.RowNo;

        WITH Visible AS
        (
            SELECT n.Id, n.Title, n.IssueDate, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 1 AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.IsDeleted = 0
              AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)))
            UNION ALL
            SELECT n.Id, n.Title, n.IssueDate, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND n.DioceseId = @DioceseId AND n.ParishId = @ParishId AND n.IsDeleted = 0
              AND (@CanManage = 1
                   OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                            OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))))
            UNION ALL
            SELECT n.Id, n.Title, n.IssueDate, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 1 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))
            UNION ALL
            SELECT n.Id, n.Title, n.IssueDate, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.NewsletterParish AS np
            INNER JOIN dbo.Newsletter AS n ON n.Id = np.NewsletterId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND np.ParishId = @ParishId
              AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 0 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))
        )
        SELECT COUNT(1) AS TotalCount
        FROM Visible AS v
        WHERE (@SearchPrefix IS NULL OR v.Title LIKE @SearchPrefix)
          AND (@PublicationId IS NULL OR v.PublicationId = @PublicationId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (@IsCurrent IS NULL OR v.IsCurrent = @IsCurrent)
          AND (@YearFrom IS NULL OR (v.IssueDate >= @YearFrom AND v.IssueDate < @YearTo))
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The actions that change an existing newsletter (2, 3, 7, 8, 10, 11): the newsletter must be a live newsletter of the caller's scope, and the caller must manage the feature.
    DECLARE @Item int = CASE WHEN @ActionId IN (2, 3, 11) THEN @Id ELSE @NewsletterId END;
    IF @ActionId IN (2, 3, 7, 8, 10, 11)
       AND (@CanManage = 0
            OR NOT EXISTS (SELECT 1 FROM dbo.Newsletter AS n
                           WHERE n.Id = @Item AND n.DioceseId = @DioceseId AND n.IsDeleted = 0
                             AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId)))
    BEGIN
        IF @ActionId = 8
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS StoredName;
        ELSE IF @ActionId IN (7, 10)
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
        ELSE
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE dbo.Newsletter SET IsDeleted = 1, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        DECLARE @NewFileId int;
        DECLARE @Replaced TABLE (StoredName nvarchar(100) NOT NULL);
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The newsletter row is locked so two uploads at once cannot both keep a file.
            UPDATE dbo.Newsletter SET UpdatedAt = UpdatedAt WHERE Id = @NewsletterId;

            DELETE FROM dbo.NewsletterFile OUTPUT deleted.StoredName INTO @Replaced (StoredName) WHERE NewsletterId = @NewsletterId AND Kind = @IssueFileKind;

            INSERT INTO dbo.NewsletterFile (NewsletterId, Kind, OriginalName, StoredName, ContentType, SizeBytes, CreatedBy)
            VALUES (@NewsletterId, @IssueFileKind, @OriginalName, @StoredName, @ContentType, @SizeBytes, @CallerId);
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
        IF EXISTS (SELECT 1 FROM dbo.Newsletter WHERE Id = @NewsletterId AND Status = @Published AND SourceType = @FileSource)
        BEGIN
            SELECT -9 AS Result, CAST(NULL AS nvarchar(100)) AS StoredName;
            RETURN;
        END

        DECLARE @Removed TABLE (StoredName nvarchar(100) NOT NULL);
        DELETE FROM dbo.NewsletterFile OUTPUT deleted.StoredName INTO @Removed (StoredName) WHERE NewsletterId = @NewsletterId AND Kind = @IssueFileKind;
        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredName FROM @Removed) AS StoredName;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        DECLARE @Previous TABLE (PreviousStoredName nvarchar(100) NULL);
        IF @StoredName IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.Newsletter WHERE Id = @NewsletterId AND CoverStoredName IS NOT NULL)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
            RETURN;
        END

        UPDATE dbo.Newsletter
        SET CoverOriginalName = CASE WHEN @StoredName IS NULL THEN NULL ELSE @OriginalName END, CoverStoredName = @StoredName, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.CoverStoredName INTO @Previous (PreviousStoredName)
        WHERE Id = @NewsletterId;

        SELECT 1 AS Result, (SELECT TOP (1) PreviousStoredName FROM @Previous) AS PreviousStoredName;
        RETURN;
    END

    -- Set current (11): the other current issue of the same publication and owner (the caller's scope: the diocese, or the parish) is cleared in the same transaction.
    IF @ActionId = 11
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @CurrentPublicationId int = (SELECT PublicationId FROM dbo.Newsletter WITH (UPDLOCK) WHERE Id = @Id);
            IF ISNULL(@IsCurrent, 0) = 1
            BEGIN
                IF @IsDiocesePortal = 1
                    UPDATE dbo.Newsletter SET IsCurrent = 0, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
                    WHERE DioceseId = @DioceseId AND PublicationId = @CurrentPublicationId AND ParishId IS NULL AND IsCurrent = 1 AND IsDeleted = 0 AND Id <> @Id;
                ELSE
                    UPDATE dbo.Newsletter SET IsCurrent = 0, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
                    WHERE DioceseId = @DioceseId AND PublicationId = @CurrentPublicationId AND ParishId = @ParishId AND IsCurrent = 1 AND IsDeleted = 0 AND Id <> @Id;
            END

            UPDATE dbo.Newsletter SET IsCurrent = ISNULL(@IsCurrent, 0), UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    -- Insert (1) and update (2): an insert needs the right too.
    IF @ActionId = 1 AND @CanManage = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.NewsletterPublication AS p WHERE p.Id = @PublicationId AND p.IsDeleted = 0 AND (p.DioceseId IS NULL OR p.DioceseId = @DioceseId))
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

    -- A Published File newsletter needs its file (never there on an insert).
    IF @Status = @Published AND @SourceType = @FileSource
       AND (@ActionId = 1 OR NOT EXISTS (SELECT 1 FROM dbo.NewsletterFile AS f WHERE f.NewsletterId = @Id AND f.Kind = @IssueFileKind))
    BEGIN
        SELECT -9 AS Result;
        RETURN;
    END

    -- The values a choice switches off are stored NULL (the form may still carry them).
    SET @Title = LTRIM(RTRIM(@Title));
    SET @IsCurrent = ISNULL(@IsCurrent, 0);
    IF @SourceType = @FileSource
        SET @ExternalUrl = NULL;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- At most one current issue per publication and owner: the other one is cleared first (UX_Newsletter_Current is the backstop).
        IF @IsCurrent = 1 AND @IsDiocesePortal = 1
            UPDATE dbo.Newsletter SET IsCurrent = 0, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
            WHERE DioceseId = @DioceseId AND PublicationId = @PublicationId AND ParishId IS NULL AND IsCurrent = 1 AND IsDeleted = 0 AND Id <> ISNULL(@Id, 0);
        ELSE IF @IsCurrent = 1
            UPDATE dbo.Newsletter SET IsCurrent = 0, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
            WHERE DioceseId = @DioceseId AND PublicationId = @PublicationId AND ParishId = @ParishId AND IsCurrent = 1 AND IsDeleted = 0 AND Id <> ISNULL(@Id, 0);

        IF @ActionId = 1
        BEGIN
            INSERT INTO dbo.Newsletter (DioceseId, ParishId, PublicationId, Title, IssuePeriod, IssueDate, ShortDescription, SourceType, ExternalUrl, IsCurrent, Status, PublishAt,
                                        ExpiresAt, IsFeatured, AllParishes, CreatedBy)
            VALUES (@DioceseId, @ParishId, @PublicationId, @Title, @IssuePeriod, @IssueDate, @ShortDescription, @SourceType, @ExternalUrl, @IsCurrent, @Status, @PublishAt,
                    @ExpiresAt, ISNULL(@IsFeatured, 0), @StoreAllParishes, @CallerId);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE dbo.Newsletter
            SET PublicationId = @PublicationId, Title = @Title, IssuePeriod = @IssuePeriod, IssueDate = @IssueDate, ShortDescription = @ShortDescription, SourceType = @SourceType,
                ExternalUrl = @ExternalUrl, IsCurrent = @IsCurrent, Status = @Status, PublishAt = @PublishAt, ExpiresAt = @ExpiresAt, IsFeatured = ISNULL(@IsFeatured, 0),
                AllParishes = @StoreAllParishes, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            DELETE FROM dbo.NewsletterParish WHERE NewsletterId = @Id;
            DELETE FROM dbo.NewsletterRole WHERE NewsletterId = @Id;
        END

        IF @IsDiocesePortal = 1 AND @StoreAllParishes = 0
            INSERT INTO dbo.NewsletterParish (NewsletterId, ParishId) SELECT @Id, x.Id FROM @ParishIds AS x;

        INSERT INTO dbo.NewsletterRole (NewsletterId, RoleId) SELECT @Id, x.Id FROM @RoleIds AS x;

        COMMIT TRANSACTION;
        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Newsletter_MigrateLegacy
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Published tinyint = 2, @FileSource tinyint = 1, @IssueFileKind tinyint = 2;
    DECLARE @PublicationId int = (SELECT Id FROM dbo.NewsletterPublication WHERE DioceseId IS NULL AND Name = N'Parish Newsletter' AND IsDeleted = 0);
    DECLARE @New TABLE (Id int NOT NULL PRIMARY KEY, LegacyNewsletterId int NOT NULL);
    DECLARE @FilesAdded int = 0;

    IF @PublicationId IS NULL
        THROW 50006, 'The system publication Parish Newsletter is missing: run 163_dbo_Newsletter.sql first.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.Newsletter (DioceseId, ParishId, PublicationId, Title, IssuePeriod, IssueDate, ShortDescription, SourceType, ExternalUrl, IsCurrent, Status, PublishAt,
                                    ExpiresAt, IsFeatured, AllParishes, IsDeleted, CreatedBy, CreatedAt, UpdatedBy, UpdatedAt, LegacyNewsletterId)
        OUTPUT inserted.Id, inserted.LegacyNewsletterId INTO @New (Id, LegacyNewsletterId)
        SELECT p.DioceseId, l.ParishId, @PublicationId, l.Name,
               CASE WHEN l.DateTo IS NULL THEN NULL ELSE CONCAT(CONVERT(char(10), l.DateFrom, 23), N' - ', CONVERT(char(10), l.DateTo, 23)) END,
               l.DateFrom, NULL, @FileSource, NULL, 0, @Published, CAST(l.CreatedAt AS datetime2(0)), NULL, 0, 0, 0, l.CreatedBy, l.CreatedAt, l.UpdatedBy, l.UpdatedAt, l.Id
        FROM Parish.Newsletter AS l WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.Parish AS p ON p.Id = l.ParishId
        WHERE l.IsDeleted = 0
          AND NOT EXISTS (SELECT 1 FROM dbo.Newsletter AS n WHERE n.LegacyNewsletterId = l.Id);

        INSERT INTO dbo.NewsletterFile (NewsletterId, Kind, OriginalName, StoredName, ContentType, SizeBytes, CreatedBy, CreatedAt)
        SELECT x.Id, @IssueFileKind, l.OriginalFileName, l.StoredFileName, l.ContentType, l.SizeBytes, l.CreatedBy, l.CreatedAt
        FROM @New AS x
        INNER JOIN Parish.Newsletter AS l ON l.Id = x.LegacyNewsletterId;
        SET @FilesAdded = @@ROWCOUNT;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH

    SELECT (SELECT COUNT(*) FROM Parish.Newsletter WHERE IsDeleted = 0) AS LegacyLive, (SELECT COUNT(*) FROM @New) AS Migrated, @FilesAdded AS FilesAdded,
           (SELECT COUNT(*) FROM dbo.Newsletter WHERE LegacyNewsletterId IS NOT NULL) AS MigratedTotal;
END
GO

-- The migration of the live Parish.Newsletter rows (idempotent: a re-run adds nothing).
EXEC dbo.usp_Newsletter_MigrateLegacy;
GO

-- The menu row of Newsletter in the Diocese portal, the rights copied from Announcements, and the place of Parish feature 20.
BEGIN TRANSACTION;

MERGE Diocese.ModuleFeature AS target
USING (VALUES (61, NULL, N'Newsletter', 1, N'/newsletters', N'BookOpen', 29, 1)) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

IF NOT EXISTS (SELECT 1 FROM Diocese.ModuleFeature WHERE Id = 61 AND Title = N'Newsletter' AND RoutePath = N'/newsletters')
    THROW 50004, 'Diocese.ModuleFeature 61 is used by another row: choose the next free id for Newsletter.', 1;

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 20 AND ParentId = 17 AND RoutePath = N'/newsletters')
    THROW 50005, 'Parish.ModuleFeature 20 is not the Newsletters item under 17 Communication: check the Parish menu before running this script.', 1;

UPDATE Parish.ModuleFeature SET SortOrder = 54 WHERE Id = 20 AND SortOrder <> 54;

-- Diocese: every diocese right on 5 Announcements is copied to 61 Newsletter.
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT a.DioceseId, a.RoleId, 61, a.AccessRight
FROM Diocese.ModuleRight AS a
WHERE a.FeatureId = 5
  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = a.DioceseId AND mr.RoleId = a.RoleId AND mr.FeatureId = 61);

-- New dioceses: the template ParishAcutis.DioceseDefaultRight.
INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
SELECT a.RoleId, 61, a.AccessRight
FROM ParishAcutis.DioceseDefaultRight AS a
WHERE a.FeatureId = 5
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS dr WHERE dr.RoleId = a.RoleId AND dr.FeatureId = 61);

COMMIT TRANSACTION;
GO
