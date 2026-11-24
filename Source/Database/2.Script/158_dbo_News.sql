-- News of the Diocese and Parish portals (Diocese phase 11, Parish phase 15, step A; .claude/phases/Diocese/phase-11-communication-content/API-CONTRACT.md, owner decisions of
-- 2026-11-23). New, there is no legacy page. Shared by both portals through the DPCommon library, so the objects are in dbo (decision P28, owner decision 2026-11-12).
-- A diocese item (ParishId NULL) is written by the Diocese portal only and is TARGETED: all parishes (AllParishes 1) or the parishes of dbo.NewsParish, and the roles of
-- dbo.NewsRole (none = every user); it shows read only in the Parish portal of those parishes to the users holding one of those roles. A parish item (ParishId set) is written
-- and read in its own parish only. No public-website feature (no slug, no SEO text, no public visibility, no anonymous reader).
-- Tables:
--   dbo.NewsCategory  Id, DioceseId (NULL = a system category offered in every diocese, IsSystem 1, read only), Name (100; unique among the live rows of a diocese and among the
--                     live system rows: UX_NewsCategory_DioceseId_Name), IsSystem, soft delete, audit. Seven system rows are seeded. The diocese's own rows are kept on the Data
--                     Acquisition page (Diocese.usp_SupportData_Manage node 6, script 159).
--   dbo.News          the item: DioceseId, ParishId (NULL = diocese item), CategoryId, NewsType (1 Vatican, 2 Diocese, 3 Parish), Title (200), NewsDate, NewsTime (NULL = no time),
--                     Author (150), ShortDescription (500), Description (sanitized rich text, nvarchar(max); the API holds it to 100,000 characters), VideoUrl, SourceUrl (500),
--                     the banner (original and server-chosen stored name), Status (1 Draft, 2 Published, 3 Archived), PublishAt and ExpiresAt (UTC; ExpiresAt after PublishAt),
--                     IsFeatured, AllParishes (diocese item only), soft delete, audit.
--   dbo.NewsParish    (NewsId, ParishId): the target parishes of a diocese item with AllParishes 0.
--   dbo.NewsRole      (NewsId, RoleId): the audience roles; no row = every user of the scope.
--   dbo.NewsTag       (NewsId, Tag 50).
--   dbo.NewsFile      the gallery images (Kind 1, at most 20) and the PDF attachments (Kind 2, at most 10) of an item: names, content type, size, order; hard delete (the
--                     service deletes the file too). The files of a soft-deleted item stay.
--   dbo.NewsIdListType (Id int PRIMARY KEY) the parishes or the roles of a save; dbo.NewsTagType (Tag nvarchar(50) PRIMARY KEY) its tags.
-- dbo.usp_News_Manage: @DioceseId, @ParishId (NULL = Diocese portal, else the Parish portal user's parish), @CallerId (the signed-in user: audit and role match) and @CanManage
-- (1 when the caller's role holds Read/Write on the News feature of the portal; computed by the service from the menu right, never from the request) always come from the token.
-- @ActionId in ascending order with no gaps (DefaultNumber), an unknown value THROWs:
--   1 = insert (One)        @CategoryId, @NewsType, @Title, @NewsDate, @NewsTime, @Author, @ShortDescription, @Description, @VideoUrl, @SourceUrl, @Status, @PublishAt, @ExpiresAt,
--                           @IsFeatured, @AllParishes, @ParishIds, @RoleIds (NewsIdListType), @Tags (NewsTagType). Result: the new Id, or 0 the caller may not manage, -5 the category
--                           is not offered (not a live system category or one of the diocese), -2 the NewsType is not allowed for the portal (Diocese 1 or 2, Parish 1 or 3), -6 a
--                           role is not offered (action 6), -7 (Diocese portal) a parish is not a live main parish of the diocese, or AllParishes 0 with no parish. The Parish
--                           portal's AllParishes and parishes are ignored (a parish item has AllParishes 0 and no NewsParish row).
--   2 = update (Two)        @Id and the same values. Result: 1, 0 not an item of the caller's scope (Diocese portal: ParishId IS NULL of the diocese; Parish portal: ParishId =
--                           @ParishId) or the caller may not manage, -5, -2, -6, -7. Parishes, roles and tags replaced in the transaction; DioceseId, ParishId, CreatedBy never change.
--   3 = delete (Three)      @Id; soft delete (the files stay). Result: 1, 0.
--   4 = get by id (Four)    @Id; five result sets: the item (all columns, CategoryName, IsDiocese, IsEditable = in the caller's scope and @CanManage, HasBanner; NewsDate as
--                           yyyy-MM-dd, NewsTime as HH:mm, PublishAt and ExpiresAt as ISO 8601 UTC text ending in Z), its parishes (Id, Name; Diocese portal only), its roles
--                           (Id, Name), its tags (Tag), its files (Id, Kind, OriginalName, ContentType, SizeBytes, SortOrder). All empty when the item is not visible.
--   5 = list (Five)         one page of the visible items (Id, Title, CategoryName, NewsType, NewsDate, NewsTime, Status, PublishAt, ExpiresAt, IsFeatured, IsDiocese,
--                           IsEditable, HasBanner), then TotalCount. Filters: @Search (prefix of the title), @CategoryId, @Status, @NewsType, @IsFeatured, @Source (Parish portal:
--                           0 all, 1 own parish, 2 diocese). Sort whitelist newsDate (the default, latest first), title, publishAt, status; Id is the tie-breaker.
--   6 = options (Six)       three result sets: the categories offered to the diocese (Id, Name, IsSystem: the live system rows and the diocese's live rows, by name); the roles
--                           offered (Diocese portal: the global roles, RoleType 0, live, no diocese, no parish; Parish portal: those and the parish's own live roles, RoleType 2
--                           with ParishId = @ParishId); the parishes (Id, Name) of the diocese, live main parishes, Diocese portal only (empty for the Parish portal).
--   7 = add file (Seven)    @NewsId, @Kind (1 image, 2 attachment), @OriginalName, @StoredName, @ContentType, @SizeBytes. Result: the new file Id, 0 not an editable item of the
--                           scope, -8 too many files of the kind (20 images, 10 attachments).
--   8 = remove file (Eight) @NewsId, @FileId. One row: Result 1 and the StoredName the service deletes, or Result 0.
--   9 = file info (Nine)    @NewsId, @FileId (NULL = the banner). One row StoredName, OriginalName, ContentType of a file of a VISIBLE item, or no row.
--   10 = set banner (Ten)   @NewsId, @OriginalName, @StoredName (both NULL = remove). One row: Result 1 and PreviousStoredName (the service deletes it), or Result 0 (not an
--                           editable item of the scope, or a removal with no banner).
-- Visibility (actions 4, 5, 9). Live = Status 2 AND PublishAt <= SYSUTCDATETIME() AND (ExpiresAt IS NULL OR ExpiresAt > SYSUTCDATETIME()). Role match = the item has no NewsRole row,
-- or the caller holds one of its roles (dbo.UserDetails.PrimaryRoleId or dbo.UserRole of the caller in the diocese, as script 100 reads them).
--   Diocese portal: the diocese items of the diocese; with @CanManage every status, without it the live ones (no role match: diocese users are not the audience).
--   Parish portal, own items: with @CanManage every status, without it live and role match.
--   Parish portal, diocese items of the same diocese: live, AllParishes 1 or a NewsParish row for @ParishId, and role match; never editable.
-- Menu (same script): Diocese.ModuleFeature 59 "News" /news (a top item of the Communication section 4, sorted right after 5 Announcements; the Diocese menu has no group under
-- Communication, its items have no parent) and Parish.ModuleFeature 114 "News" /news (under 17 Communication, right after 21 Announcements). The contract expected 45 and 111,
-- which are taken (45 Diocese Directory, script 142; 111 Parish 360 View, script 148); 59 is the next id after the Diocese menu of script 142 (ids 70 to 72 seen on the
-- development database belong to another branch), 114 the next after the Parish rows seen on the development database (113). Rights (mirroring the copies of scripts 142 and
-- 148, a right that exists is never changed): every row of Diocese.ModuleRight, ParishAcutis.DioceseDefaultRight and Parish.ModuleRight (defaults and parish rows) on
-- Announcements (Diocese 5, Parish 21) is copied to News, so the roles that manage the announcements get Read/Write and those that read them Read Only.
-- Depends on: 003_dbo_Diocese.sql, 004_dbo_Role.sql, 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 029, 054, 142, 148 (menus and rights). Safe to run more than once.
-- Run with sqlcmd -C -I -b.
-- Indexes: IX_News_List (DioceseId, ParishId, IsDeleted, NewsDate DESC, Id DESC) INCLUDE (the list columns) serves the list of a diocese (ParishId NULL) AND the list of a parish
-- (the parish caller's diocese is always known, so the same index is sought on (DioceseId, ParishId)); a second index led by ParishId, as the contract suggested, would hold the
-- same rows twice and is not created. IX_News_AllParishes (DioceseId, NewsDate DESC, Id DESC) WHERE ParishId IS NULL AND AllParishes = 1 AND IsDeleted = 0: the diocese items
-- reaching every parish. IX_NewsParish_ParishId (ParishId) INCLUDE nothing (the key holds NewsId): the diocese items targeted at a parish. IX_News_CategoryId: the in-use test of
-- a category. PK_NewsRole (the role probes), PK_NewsTag, IX_NewsFile_NewsId.
-- Checked 2026-11-23 on the shared development database (Source/Tests/Database/Diocese/phase-11-communication-content/check_158.sql, one transaction rolled back): 38 cases PASS
-- (every ActionId with its success and refusal codes; the visibility probe: a diocese item for parish A and role 7 is seen by a parish-A user of role 7, not by a parish-A
-- user of role 1 holding Read/Write, not by a parish-B user of role 7, not as a draft; Diocese.usp_SupportData_Manage node 6), and the unknown ActionId THROWs 50001.
-- Plan check (same script, 100,000 news rows in one fictional diocese with 100 parishes: 20,000 diocese items for all parishes, 20,000 targeted to one parish each, 30,000
-- items of parish A, 30,000 over the 99 other parishes, a third with audience role 7; steady-state call, ms / logical reads): Diocese Read/Write page 1 47 / 692, page 2000
-- by title 130 / 1,031, Read Only search with the featured filter 32 / 795; Parish A Read/Write all sources page 1 94 / 15,731, Read Only role 7 page 1 104 / 35,880, page
-- 500 by publishAt 214 / 46,222, source diocese 124 / 15,454; another parish (303 own items) page 1 141 / 15,140 (the cost of a parish list is the diocese-wide branch: the
-- 20,000 all-parish items read through IX_News_AllParishes with the role probes, for the page and again for the count); get by id 0 / 36; SupportData node 6 page 16 / 163.
-- No scan of the clustered index of dbo.News; the rows were rolled back. Edited on the day it was written, before any other session used it (each edit applied twice):
-- the refusal row of actions 8 and 10 carries only its own columns, and a full kind (-8) ends its transaction with COMMIT so the procedure also runs inside a caller's
-- transaction.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'dbo.NewsCategory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NewsCategory
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        DioceseId int           NULL,
        Name      nvarchar(100) NOT NULL,
        IsSystem  bit           NOT NULL CONSTRAINT DF_NewsCategory_IsSystem DEFAULT (0),
        IsDeleted bit           NOT NULL CONSTRAINT DF_NewsCategory_IsDeleted DEFAULT (0),
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_NewsCategory_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_NewsCategory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_NewsCategory_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT CK_NewsCategory_System CHECK ((IsSystem = 1 AND DioceseId IS NULL) OR (IsSystem = 0 AND DioceseId IS NOT NULL))
    );
    CREATE UNIQUE INDEX UX_NewsCategory_DioceseId_Name ON dbo.NewsCategory (DioceseId, Name) WHERE IsDeleted = 0;
END
GO

-- The system categories (no diocese): matched by name, never renamed or removed by this script.
INSERT INTO dbo.NewsCategory (DioceseId, Name, IsSystem)
SELECT NULL, s.Name, 1
FROM (VALUES (N'Press Releases'), (N'In Memoriam'), (N'Clergy Assignments'), (N'From The Bishop'), (N'Education News'), (N'Conferences'), (N'Holy Days')) AS s (Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.NewsCategory AS c WHERE c.DioceseId IS NULL AND c.Name = s.Name AND c.IsDeleted = 0);
GO

IF OBJECT_ID(N'dbo.News', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.News
    (
        Id                 int            IDENTITY (1, 1) NOT NULL,
        DioceseId          int            NOT NULL,
        ParishId           int            NULL,
        CategoryId         int            NOT NULL,
        NewsType           tinyint        NOT NULL,
        Title              nvarchar(200)  NOT NULL,
        NewsDate           date           NOT NULL,
        NewsTime           time(0)        NULL,
        Author             nvarchar(150)  NULL,
        ShortDescription   nvarchar(500)  NOT NULL,
        Description        nvarchar(max)  NOT NULL,
        VideoUrl           nvarchar(500)  NULL,
        SourceUrl          nvarchar(500)  NULL,
        BannerOriginalName nvarchar(255)  NULL,
        BannerStoredName   nvarchar(100)  NULL,
        Status             tinyint        NOT NULL,
        PublishAt          datetime2(0)   NOT NULL,
        ExpiresAt          datetime2(0)   NULL,
        IsFeatured         bit            NOT NULL CONSTRAINT DF_News_IsFeatured DEFAULT (0),
        AllParishes        bit            NOT NULL CONSTRAINT DF_News_AllParishes DEFAULT (0),
        IsDeleted          bit            NOT NULL CONSTRAINT DF_News_IsDeleted DEFAULT (0),
        CreatedBy          int            NULL,
        CreatedAt          datetime2(3)   NOT NULL CONSTRAINT DF_News_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy          int            NULL,
        UpdatedAt          datetime2(3)   NULL,
        CONSTRAINT PK_News PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_News_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_News_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_News_NewsCategory FOREIGN KEY (CategoryId) REFERENCES dbo.NewsCategory (Id),
        CONSTRAINT CK_News_NewsType CHECK (NewsType BETWEEN 1 AND 3),
        CONSTRAINT CK_News_Status CHECK (Status BETWEEN 1 AND 3),
        CONSTRAINT CK_News_Dates CHECK (ExpiresAt IS NULL OR ExpiresAt > PublishAt),
        CONSTRAINT CK_News_AllParishes CHECK (ParishId IS NULL OR AllParishes = 0)
    );
    CREATE INDEX IX_News_List ON dbo.News (DioceseId, ParishId, IsDeleted, NewsDate DESC, Id DESC)
        INCLUDE (Title, CategoryId, NewsType, NewsTime, Status, PublishAt, ExpiresAt, IsFeatured, AllParishes, BannerStoredName);
    CREATE INDEX IX_News_AllParishes ON dbo.News (DioceseId, NewsDate DESC, Id DESC)
        INCLUDE (Title, CategoryId, NewsType, NewsTime, Status, PublishAt, ExpiresAt, IsFeatured, BannerStoredName)
        WHERE ParishId IS NULL AND AllParishes = 1 AND IsDeleted = 0;
    CREATE INDEX IX_News_CategoryId ON dbo.News (CategoryId) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'dbo.NewsParish', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NewsParish
    (
        NewsId   int NOT NULL,
        ParishId int NOT NULL,
        CONSTRAINT PK_NewsParish PRIMARY KEY CLUSTERED (NewsId, ParishId),
        CONSTRAINT FK_NewsParish_News FOREIGN KEY (NewsId) REFERENCES dbo.News (Id),
        CONSTRAINT FK_NewsParish_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE INDEX IX_NewsParish_ParishId ON dbo.NewsParish (ParishId);
END
GO

IF OBJECT_ID(N'dbo.NewsRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NewsRole
    (
        NewsId int NOT NULL,
        RoleId int NOT NULL,
        CONSTRAINT PK_NewsRole PRIMARY KEY CLUSTERED (NewsId, RoleId),
        CONSTRAINT FK_NewsRole_News FOREIGN KEY (NewsId) REFERENCES dbo.News (Id),
        CONSTRAINT FK_NewsRole_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id)
    );
END
GO

IF OBJECT_ID(N'dbo.NewsTag', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NewsTag
    (
        NewsId int          NOT NULL,
        Tag    nvarchar(50) NOT NULL,
        CONSTRAINT PK_NewsTag PRIMARY KEY CLUSTERED (NewsId, Tag),
        CONSTRAINT FK_NewsTag_News FOREIGN KEY (NewsId) REFERENCES dbo.News (Id)
    );
END
GO

IF OBJECT_ID(N'dbo.NewsFile', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NewsFile
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        NewsId       int           NOT NULL,
        Kind         tinyint       NOT NULL,
        OriginalName nvarchar(255) NOT NULL,
        StoredName   nvarchar(100) NOT NULL,
        ContentType  nvarchar(100) NOT NULL,
        SizeBytes    int           NOT NULL,
        SortOrder    int           NOT NULL,
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_NewsFile_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_NewsFile PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_NewsFile_News FOREIGN KEY (NewsId) REFERENCES dbo.News (Id),
        CONSTRAINT CK_NewsFile_Kind CHECK (Kind IN (1, 2)),
        CONSTRAINT CK_NewsFile_SizeBytes CHECK (SizeBytes > 0)
    );
    CREATE UNIQUE INDEX UX_NewsFile_StoredName ON dbo.NewsFile (StoredName);
    CREATE INDEX IX_NewsFile_NewsId ON dbo.NewsFile (NewsId, Kind, SortOrder);
END
GO

IF TYPE_ID(N'dbo.NewsIdListType') IS NULL
    CREATE TYPE dbo.NewsIdListType AS TABLE (Id int NOT NULL PRIMARY KEY);
GO

IF TYPE_ID(N'dbo.NewsTagType') IS NULL
    CREATE TYPE dbo.NewsTagType AS TABLE (Tag nvarchar(50) NOT NULL PRIMARY KEY);
GO

CREATE OR ALTER PROCEDURE dbo.usp_News_Manage
    @ActionId         int,
    @DioceseId        int,
    @ParishId         int                    = NULL,
    @CallerId         int,
    @CanManage        bit                    = 0,
    @Id               int                    = NULL,
    @CategoryId       int                    = NULL,
    @NewsType         tinyint                = NULL,
    @Title            nvarchar(200)          = NULL,
    @NewsDate         date                   = NULL,
    @NewsTime         time(0)                = NULL,
    @Author           nvarchar(150)          = NULL,
    @ShortDescription nvarchar(500)          = NULL,
    @Description      nvarchar(max)          = NULL,
    @VideoUrl         nvarchar(500)          = NULL,
    @SourceUrl        nvarchar(500)          = NULL,
    @Status           tinyint                = NULL,
    @PublishAt        datetime2(0)           = NULL,
    @ExpiresAt        datetime2(0)           = NULL,
    @IsFeatured       bit                    = NULL,
    @AllParishes      bit                    = NULL,
    @ParishIds        dbo.NewsIdListType     READONLY,
    @RoleIds          dbo.NewsIdListType     READONLY,
    @Tags             dbo.NewsTagType        READONLY,
    @NewsId           int                    = NULL,
    @FileId           int                    = NULL,
    @Kind             tinyint                = NULL,
    @OriginalName     nvarchar(255)          = NULL,
    @StoredName       nvarchar(100)          = NULL,
    @ContentType      nvarchar(100)          = NULL,
    @SizeBytes        int                    = NULL,
    @Source           tinyint                = NULL,
    @PageNumber       int                    = 1,
    @PageSize         int                    = 10,
    @Search           nvarchar(100)          = NULL,
    @SortBy           nvarchar(50)           = NULL,
    @SortDescending   bit                    = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 10
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Published tinyint = 2, @GlobalRoleType tinyint = 0, @ParishRoleType tinyint = 2, @ImageKind tinyint = 1, @AttachmentKind tinyint = 2;
    DECLARE @MaxImages int = 20, @MaxAttachments int = 10;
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
        SELECT c.Id, c.Name, c.IsSystem
        FROM dbo.NewsCategory AS c
        WHERE c.IsDeleted = 0 AND (c.DioceseId IS NULL OR c.DioceseId = @DioceseId)
        ORDER BY c.Name, c.Id;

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

    -- Get by id (4) and file info (9): the one item, when the caller may see it.
    IF @ActionId IN (4, 9)
    BEGIN
        DECLARE @VisibleId int = NULL, @Editable bit = 0;
        DECLARE @Target int = CASE WHEN @ActionId = 4 THEN @Id ELSE @NewsId END;

        SELECT @VisibleId = n.Id,
               @Editable = CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId) THEN 1 ELSE 0 END
        FROM dbo.News AS n
        WHERE n.Id = @Target AND n.DioceseId = @DioceseId AND n.IsDeleted = 0
          AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL
                AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now))))
               OR (@IsDiocesePortal = 0 AND n.ParishId = @ParishId
                   AND (@CanManage = 1
                        OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                            AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                                 OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id)))))
               OR (@IsDiocesePortal = 0 AND n.ParishId IS NULL
                   AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                   AND (n.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.NewsParish AS np WHERE np.NewsId = n.Id AND np.ParishId = @ParishId))
                   AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                        OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))));

        IF @ActionId = 9
        BEGIN
            IF @FileId IS NULL
                SELECT n.BannerStoredName AS StoredName, n.BannerOriginalName AS OriginalName,
                       CASE WHEN n.BannerStoredName LIKE N'%.png' THEN N'image/png' ELSE N'image/jpeg' END AS ContentType
                FROM dbo.News AS n
                WHERE n.Id = @VisibleId AND n.BannerStoredName IS NOT NULL;
            ELSE
                SELECT f.StoredName, f.OriginalName, f.ContentType
                FROM dbo.NewsFile AS f
                WHERE f.Id = @FileId AND f.NewsId = @VisibleId;
            RETURN;
        END

        SELECT n.Id, n.ParishId, n.CategoryId, c.Name AS CategoryName, n.NewsType, n.Title, CONVERT(char(10), n.NewsDate, 23) AS NewsDate,
               CONVERT(char(5), n.NewsTime, 108) AS NewsTime, n.Author, n.ShortDescription, n.Description, n.VideoUrl, n.SourceUrl, n.BannerOriginalName,
               n.Status, CONVERT(nvarchar(19), n.PublishAt, 126) + N'Z' AS PublishAt, CONVERT(nvarchar(19), n.ExpiresAt, 126) + N'Z' AS ExpiresAt, n.IsFeatured, n.AllParishes,
               CAST(CASE WHEN n.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese, @Editable AS IsEditable,
               CAST(CASE WHEN n.BannerStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasBanner
        FROM dbo.News AS n
        INNER JOIN dbo.NewsCategory AS c ON c.Id = n.CategoryId
        WHERE n.Id = @VisibleId;

        SELECT p.Id, p.Name
        FROM dbo.NewsParish AS np
        INNER JOIN dbo.Parish AS p ON p.Id = np.ParishId
        WHERE np.NewsId = @VisibleId AND @IsDiocesePortal = 1
        ORDER BY p.Name, p.Id;

        SELECT r.Id, r.Name
        FROM dbo.NewsRole AS nr
        INNER JOIN dbo.Role AS r ON r.Id = nr.RoleId
        WHERE nr.NewsId = @VisibleId
        ORDER BY r.Name, r.Id;

        SELECT t.Tag FROM dbo.NewsTag AS t WHERE t.NewsId = @VisibleId ORDER BY t.Tag;

        SELECT f.Id, f.Kind, f.OriginalName, f.ContentType, f.SizeBytes, f.SortOrder
        FROM dbo.NewsFile AS f
        WHERE f.NewsId = @VisibleId
        ORDER BY f.Kind, f.SortOrder, f.Id;
        RETURN;
    END

    -- List (5): the visible set as four branches (each a seek on its own index; the branches the caller's portal and @Source do not need are pruned by RECOMPILE), the page
    -- of ids first, then the columns of the ten rows, then the count.
    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @SearchPrefix nvarchar(101) = CASE WHEN @Search IS NULL THEN NULL ELSE @Search + N'%' END;

        WITH Visible AS
        (
            SELECT n.Id, n.Title, n.NewsDate, n.PublishAt, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.News AS n
            WHERE @IsDiocesePortal = 1 AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.IsDeleted = 0
              AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)))
            UNION ALL
            SELECT n.Id, n.Title, n.NewsDate, n.PublishAt, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.News AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND n.DioceseId = @DioceseId AND n.ParishId = @ParishId AND n.IsDeleted = 0
              AND (@CanManage = 1
                   OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                            OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))))
            UNION ALL
            SELECT n.Id, n.Title, n.NewsDate, n.PublishAt, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.News AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 1 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))
            UNION ALL
            SELECT n.Id, n.Title, n.NewsDate, n.PublishAt, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.NewsParish AS np
            INNER JOIN dbo.News AS n ON n.Id = np.NewsId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND np.ParishId = @ParishId
              AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 0 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))
        )
        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM Visible AS v
        WHERE (@SearchPrefix IS NULL OR v.Title LIKE @SearchPrefix)
          AND (@CategoryId IS NULL OR v.CategoryId = @CategoryId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@NewsType IS NULL OR v.NewsType = @NewsType)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN v.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN v.Title END DESC,
                 CASE WHEN @SortBy = N'publishAt' AND @SortDescending = 0 THEN v.PublishAt END ASC,
                 CASE WHEN @SortBy = N'publishAt' AND @SortDescending = 1 THEN v.PublishAt END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN v.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN v.Status END DESC,
                 CASE WHEN @SortBy = N'newsDate' AND @SortDescending = 0 THEN v.NewsDate END ASC,
                 CASE WHEN (@SortBy = N'newsDate' AND @SortDescending = 1) OR @SortBy IS NULL OR @SortBy NOT IN (N'title', N'publishAt', N'status', N'newsDate') THEN v.NewsDate END DESC,
                 CASE WHEN @SortDescending = 0 AND @SortBy IN (N'title', N'publishAt', N'status', N'newsDate') THEN v.Id END ASC,
                 v.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT n.Id, n.Title, c.Name AS CategoryName, n.NewsType, CONVERT(char(10), n.NewsDate, 23) AS NewsDate, CONVERT(char(5), n.NewsTime, 108) AS NewsTime, n.Status,
               CONVERT(nvarchar(19), n.PublishAt, 126) + N'Z' AS PublishAt, CONVERT(nvarchar(19), n.ExpiresAt, 126) + N'Z' AS ExpiresAt, n.IsFeatured,
               CAST(CASE WHEN n.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId) THEN 1 ELSE 0 END AS bit) AS IsEditable,
               CAST(CASE WHEN n.BannerStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasBanner
        FROM @Page AS pg
        INNER JOIN dbo.News AS n ON n.Id = pg.Id
        INNER JOIN dbo.NewsCategory AS c ON c.Id = n.CategoryId
        ORDER BY pg.RowNo;

        WITH Visible AS
        (
            SELECT n.Id, n.Title, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.News AS n
            WHERE @IsDiocesePortal = 1 AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.IsDeleted = 0
              AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)))
            UNION ALL
            SELECT n.Id, n.Title, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.News AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND n.DioceseId = @DioceseId AND n.ParishId = @ParishId AND n.IsDeleted = 0
              AND (@CanManage = 1
                   OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                            OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))))
            UNION ALL
            SELECT n.Id, n.Title, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.News AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 1 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))
            UNION ALL
            SELECT n.Id, n.Title, n.Status, n.CategoryId, n.NewsType, n.IsFeatured
            FROM dbo.NewsParish AS np
            INNER JOIN dbo.News AS n ON n.Id = np.NewsId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND np.ParishId = @ParishId
              AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 0 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsId = n.Id))
        )
        SELECT COUNT(1) AS TotalCount
        FROM Visible AS v
        WHERE (@SearchPrefix IS NULL OR v.Title LIKE @SearchPrefix)
          AND (@CategoryId IS NULL OR v.CategoryId = @CategoryId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@NewsType IS NULL OR v.NewsType = @NewsType)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The actions that change an existing item (2, 3, 7, 8, 10): the item must be a live item of the caller's scope, and the caller must manage the feature.
    DECLARE @Item int = CASE WHEN @ActionId IN (2, 3) THEN @Id ELSE @NewsId END;
    IF @ActionId IN (2, 3, 7, 8, 10)
       AND (@CanManage = 0
            OR NOT EXISTS (SELECT 1 FROM dbo.News AS n
                           WHERE n.Id = @Item AND n.DioceseId = @DioceseId AND n.IsDeleted = 0
                             AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId)))
    BEGIN
        IF @ActionId = 8
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS StoredName;
        ELSE IF @ActionId = 10
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
        ELSE
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE dbo.News SET IsDeleted = 1, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        DECLARE @NewFileId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The item row is locked so two uploads at once cannot both pass the count.
            UPDATE dbo.News SET UpdatedAt = UpdatedAt WHERE Id = @NewsId;

            IF (SELECT COUNT(1) FROM dbo.NewsFile WHERE NewsId = @NewsId AND Kind = @Kind) >= CASE WHEN @Kind = @ImageKind THEN @MaxImages ELSE @MaxAttachments END
            BEGIN
                COMMIT TRANSACTION;   -- nothing was changed; a COMMIT (not a ROLLBACK) keeps the procedure usable inside a caller's transaction
                SELECT -8 AS Result;
                RETURN;
            END

            INSERT INTO dbo.NewsFile (NewsId, Kind, OriginalName, StoredName, ContentType, SizeBytes, SortOrder, CreatedBy)
            SELECT @NewsId, @Kind, @OriginalName, @StoredName, @ContentType, @SizeBytes, ISNULL(MAX(f.SortOrder), 0) + 1, @CallerId
            FROM dbo.NewsFile AS f
            WHERE f.NewsId = @NewsId AND f.Kind = @Kind;
            SET @NewFileId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewFileId AS Result;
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
        DECLARE @Removed TABLE (StoredName nvarchar(100) NOT NULL);
        DELETE FROM dbo.NewsFile OUTPUT deleted.StoredName INTO @Removed (StoredName) WHERE Id = @FileId AND NewsId = @NewsId;
        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredName FROM @Removed) AS StoredName;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        DECLARE @Previous TABLE (PreviousStoredName nvarchar(100) NULL);
        IF @StoredName IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.News WHERE Id = @NewsId AND BannerStoredName IS NOT NULL)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
            RETURN;
        END

        UPDATE dbo.News
        SET BannerOriginalName = CASE WHEN @StoredName IS NULL THEN NULL ELSE @OriginalName END, BannerStoredName = @StoredName, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.BannerStoredName INTO @Previous (PreviousStoredName)
        WHERE Id = @NewsId;

        SELECT 1 AS Result, (SELECT TOP (1) PreviousStoredName FROM @Previous) AS PreviousStoredName;
        RETURN;
    END

    -- Insert (1) and update (2): an insert needs the right too.
    IF @ActionId = 1 AND @CanManage = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.NewsCategory AS c WHERE c.Id = @CategoryId AND c.IsDeleted = 0 AND (c.DioceseId IS NULL OR c.DioceseId = @DioceseId))
    BEGIN
        SELECT -5 AS Result;
        RETURN;
    END

    IF NOT ((@IsDiocesePortal = 1 AND @NewsType IN (1, 2)) OR (@IsDiocesePortal = 0 AND @NewsType IN (1, 3)))
    BEGIN
        SELECT -2 AS Result;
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

    SET @Title = LTRIM(RTRIM(@Title));

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1
        BEGIN
            INSERT INTO dbo.News (DioceseId, ParishId, CategoryId, NewsType, Title, NewsDate, NewsTime, Author, ShortDescription, Description, VideoUrl, SourceUrl, Status, PublishAt,
                                  ExpiresAt, IsFeatured, AllParishes, CreatedBy)
            VALUES (@DioceseId, @ParishId, @CategoryId, @NewsType, @Title, @NewsDate, @NewsTime, @Author, @ShortDescription, @Description, @VideoUrl, @SourceUrl, @Status, @PublishAt,
                    @ExpiresAt, ISNULL(@IsFeatured, 0), @StoreAllParishes, @CallerId);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE dbo.News
            SET CategoryId = @CategoryId, NewsType = @NewsType, Title = @Title, NewsDate = @NewsDate, NewsTime = @NewsTime, Author = @Author, ShortDescription = @ShortDescription,
                Description = @Description, VideoUrl = @VideoUrl, SourceUrl = @SourceUrl, Status = @Status, PublishAt = @PublishAt, ExpiresAt = @ExpiresAt,
                IsFeatured = ISNULL(@IsFeatured, 0), AllParishes = @StoreAllParishes, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            DELETE FROM dbo.NewsParish WHERE NewsId = @Id;
            DELETE FROM dbo.NewsRole WHERE NewsId = @Id;
            DELETE FROM dbo.NewsTag WHERE NewsId = @Id;
        END

        IF @IsDiocesePortal = 1 AND @StoreAllParishes = 0
            INSERT INTO dbo.NewsParish (NewsId, ParishId) SELECT @Id, x.Id FROM @ParishIds AS x;

        INSERT INTO dbo.NewsRole (NewsId, RoleId) SELECT @Id, x.Id FROM @RoleIds AS x;

        INSERT INTO dbo.NewsTag (NewsId, Tag)
        SELECT DISTINCT @Id, LTRIM(RTRIM(x.Tag)) FROM @Tags AS x WHERE LTRIM(RTRIM(x.Tag)) <> N'';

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

-- The menu rows of News in both portals and the rights copied from Announcements.
BEGIN TRANSACTION;

MERGE Diocese.ModuleFeature AS target
USING (VALUES (59, NULL, N'News', 1, N'/news', N'FileText', 29, 1)) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

IF NOT EXISTS (SELECT 1 FROM Diocese.ModuleFeature WHERE Id = 59 AND Title = N'News' AND RoutePath = N'/news')
    THROW 50004, 'Diocese.ModuleFeature 59 is used by another row: choose the next free id for News.', 1;

MERGE Parish.ModuleFeature AS target
USING (VALUES (114, 17, N'News', 2, N'/news', NULL, 53, 1)) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 114 AND Title = N'News' AND RoutePath = N'/news')
    THROW 50005, 'Parish.ModuleFeature 114 is used by another row: choose the next free id for News.', 1;

-- Diocese: every diocese right on 5 Announcements is copied to 59 News.
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT a.DioceseId, a.RoleId, 59, a.AccessRight
FROM Diocese.ModuleRight AS a
WHERE a.FeatureId = 5
  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = a.DioceseId AND mr.RoleId = a.RoleId AND mr.FeatureId = 59);

-- New dioceses: the template ParishAcutis.DioceseDefaultRight.
INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
SELECT a.RoleId, 59, a.AccessRight
FROM ParishAcutis.DioceseDefaultRight AS a
WHERE a.FeatureId = 5
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS dr WHERE dr.RoleId = a.RoleId AND dr.FeatureId = 59);

-- Parish: the defaults (ParishId NULL) and the parish rows on 21 Announcements are copied to 114 News.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT a.ParishId, a.RoleId, 114, a.AccessRight
FROM Parish.ModuleRight AS a
WHERE a.FeatureId = 21
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr
                  WHERE mr.FeatureId = 114 AND mr.RoleId = a.RoleId AND (mr.ParishId = a.ParishId OR (mr.ParishId IS NULL AND a.ParishId IS NULL)));

COMMIT TRANSACTION;
GO
