-- Events of the Diocese and Parish portals (Diocese phase 11, Parish phase 15, step B; .claude/phases/Diocese/phase-11-communication-content/API-CONTRACT-EVENTS.md, owner
-- decisions of 2026-11-23, on top of step A, News, script 158). New, there is no legacy page. Shared by both portals through the DPCommon library, so the objects are in dbo
-- (decision P28). The objects are named ChurchEvent: the separate Event service owns the schema Event (the ticketed events of the ED products) and is not touched here.
-- Everything not stated below works exactly as News (script 158): the targeting (a diocese item, ParishId NULL, is written by the Diocese portal only and reaches all parishes
-- or the parishes of dbo.ChurchEventParish, and the roles of dbo.ChurchEventRole, none = every user), the visibility rule, status / publish / expiry / featured, soft delete,
-- the files (hard delete, the service deletes the file), the @CanManage right computed by the service from the menu right. No public-website feature, no .ics.
-- Tables:
--   dbo.ChurchEventCategory  as dbo.NewsCategory: Id, DioceseId (NULL = a system category, IsSystem 1, read only), Name (100), soft delete, audit. Six system rows are seeded
--                            (Diocesan, Parish, Liturgical, Charities, Youth, Other). The diocese's own rows are kept on the Data Acquisition page (node 7, script 162).
--   dbo.ChurchEvent          the event: DioceseId, ParishId (NULL = diocese item), CategoryId, Title (200), StartDate, EndDate (EndDate >= StartDate, at most 31 days after it),
--                            IsAllDay (1: TimeFrom and TimeTo NULL), TimeFrom, TimeTo (time(0); TimeTo after TimeFrom on a one-day event), ScheduleNote (200), VenueName (200),
--                            Address (500), MapUrl (500), OnlineMeetingUrl (500), Recurrence (0 none, 1 weekly on the weekday of StartDate, 2 monthly on the day of month of
--                            StartDate, a month without that day skipped), RecurrenceUntil (required when Recurrence > 0: after StartDate and at most one year after it; NULL when
--                            0), ShortDescription (500), Description (sanitized rich text, nvarchar(max); the API holds it to 100,000 characters), IsRegistrationRequired,
--                            RegistrationUrl (500), RegistrationDeadline (not after StartDate; both only when registration is required), CostInfo (500), ContactName (150),
--                            ContactEmail (256), ContactPhone (30), the banner (original and stored name), Status (1 Draft, 2 Published, 3 Archived), PublishAt and ExpiresAt
--                            (UTC; ExpiresAt after PublishAt), IsFeatured, AllParishes (diocese item only), soft delete, audit, and the persisted computed LastDate (the later of
--                            EndDate and, for a recurring event, RecurrenceUntil: the "upcoming" test of the list and the seek of the calendar).
--   dbo.ChurchEventParish    (ChurchEventId, ParishId): the target parishes of a diocese item with AllParishes 0.
--   dbo.ChurchEventRole      (ChurchEventId, RoleId): the audience roles; no row = every user of the scope.
--   dbo.ChurchEventFile      the gallery images (Kind 1, at most 20) and the flyer (Kind 2, one: a new flyer replaces the previous one in the same transaction): names,
--                            content type, size, order; hard delete. The files of a soft-deleted event stay.
--   The table type dbo.NewsIdListType (script 158) carries the parishes and the roles of a save (the contract allows its reuse; no second identical type is created).
-- dbo.usp_ChurchEvent_Manage: @DioceseId, @ParishId (NULL = Diocese portal, else the Parish portal user's parish), @CallerId (the signed-in user: audit and role match) and
-- @CanManage (1 when the caller's role holds Read/Write on the Events feature of the portal; computed by the service, never from the request) always come from the token.
-- @ActionId in ascending order with no gaps (DefaultNumber), an unknown value THROWs 50001:
--   1 = insert (One)        the event columns, @ParishIds and @RoleIds (NewsIdListType). Result: the new Id, or 0 the caller may not manage, -5 the category is not offered, -6 a
--                           role is not offered, -7 (Diocese portal) a parish is not a live main parish of the diocese, or AllParishes 0 with no parish. The Parish portal's
--                           AllParishes and parishes are ignored. The times of an all-day event, the RecurrenceUntil of a one-off event and the registration link and deadline
--                           of an event without registration are stored NULL.
--   2 = update (Two)        @Id and the same values. Result: 1, 0 not an event of the caller's scope or the caller may not manage, -5, -6, -7. Parishes and roles replaced in the
--                           transaction; DioceseId, ParishId, CreatedBy never change.
--   3 = delete (Three)      @Id; soft delete (the files stay). Result: 1, 0.
--   4 = get by id (Four)    @Id; five result sets: the event (all columns, CategoryName, IsDiocese, IsEditable, HasBanner; dates yyyy-MM-dd, times HH:mm, PublishAt and ExpiresAt
--                           ISO 8601 UTC ending in Z), its parishes (Id, Name; Diocese portal only), its roles (Id, Name), its files (Id, Kind, OriginalName, ContentType,
--                           SizeBytes, SortOrder), and the RELATED events: up to 5 other visible, live, upcoming (LastDate >= today, UTC) events of the same category, nearest
--                           first by StartDate (Id, Title, StartDate, EndDate). All empty when the event is not visible.
--   5 = list (Five)         one page of the visible events (Id, Title, CategoryName, StartDate, EndDate, IsAllDay, TimeFrom, TimeTo, Recurrence, VenueName, Status, PublishAt,
--                           IsFeatured, IsDiocese, IsEditable, HasBanner), then TotalCount. Filters: @Search (prefix of the title), @CategoryId, @Status, @IsFeatured, @Source (Parish
--                           portal: 0 all, 1 own parish, 2 diocese), @When (0 all, 1 upcoming: EndDate or RecurrenceUntil on or after today, that is LastDate >= today; 2 past).
--                           Sort whitelist startDate (the default: ascending for @When 1, latest first otherwise), title, status, publishAt; Id is the tie-breaker.
--   6 = options (Six)       three result sets as News: the categories offered to the diocese (Id, Name, IsSystem), the roles offered by the portal, the parishes (Diocese portal).
--   7 = add file (Seven)    @EventId, @Kind (1 image, 2 flyer), @OriginalName, @StoredName, @ContentType, @SizeBytes. One row: Result (the new file Id, 0 not an editable event
--                           of the scope, -8 the event has 20 gallery images) and PreviousStoredName (the flyer it replaced, the service deletes its file; else NULL).
--   8 = remove file (Eight) @EventId, @FileId. One row: Result 1 and the StoredName the service deletes, or Result 0.
--   9 = file info (Nine)    @EventId, @FileId (NULL = the banner). One row StoredName, OriginalName, ContentType of a file of a VISIBLE event, or no row.
--   10 = set banner (Ten)   @EventId, @OriginalName, @StoredName (both NULL = remove). One row: Result 1 and PreviousStoredName, or Result 0.
--   11 = calendar (Eleven)  @FromDate, @ToDate (at most 62 days after @FromDate; a wrong range THROWs 50003), optional @CategoryId. One row per OCCURRENCE inside the range of every
--                           visible event whose Status is Published (without @CanManage also inside the publish window): EventId, Title, CategoryId, CategoryName,
--                           OccurrenceStart, OccurrenceEnd (yyyy-MM-dd), IsAllDay, TimeFrom, TimeTo, IsDiocese. The occurrences of a recurring event are generated set-based from
--                           a 20-row number list (no loop): weekly StartDate + 7k days, monthly StartDate + k months kept only when the day of month is the day of StartDate
--                           (31 January repeats on 31 March, not in February), each up to RecurrenceUntil and with the event's length. Only the k that can reach the range are
--                           generated (at most 14 weekly, 6 monthly). Order: OccurrenceStart, TimeFrom, Title, EventId.
-- Visibility (actions 4, 5, 9, and 11 with Status Published only), as News: Live = Status 2 AND PublishAt <= now AND (ExpiresAt IS NULL OR ExpiresAt > now), UTC. Role match = no
-- ChurchEventRole row, or the caller holds one of its roles (dbo.UserDetails.PrimaryRoleId or dbo.UserRole).
--   Diocese portal: the diocese items of the diocese; with @CanManage every status, without it the live ones. A Diocese Calendar user (feature 40, Read only) reaches the
--   calendar, the detail and the files with @CanManage 0, so sees live items only.
--   Parish portal, own items: with @CanManage every status, without it live and role match.
--   Parish portal, diocese items of the same diocese: live, AllParishes 1 or a ChurchEventParish row for @ParishId, and role match; never editable.
-- Menu (same script): Diocese.ModuleFeature 60 "Events" /events (a top item of the Communication section, right after 59 News; icon CalendarDays) and Parish.ModuleFeature
-- 115 "Events" /events (under 17 Communication, right after 114 News): the next free ids in every script and on the development database on 2026-11-23 (Diocese 60 to 69
-- free, 70 to 72 belong to another branch; Parish 114 the highest). Rights as News: every row of Diocese.ModuleRight, ParishAcutis.DioceseDefaultRight and Parish.ModuleRight on
-- Announcements (Diocese 5, Parish 21) is copied to Events; a right that exists is never changed. Diocese feature 40 Diocese Calendar keeps its id, route and rights.
-- Depends on: 003, 004, 005, 013, 029, 054, 142, 148, 158 (dbo.NewsIdListType). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: IX_ChurchEvent_List (DioceseId, ParishId, IsDeleted, StartDate DESC, Id DESC) INCLUDE (the list columns): the list of a diocese and of a parish. IX_ChurchEvent_AllParishes
-- (DioceseId, StartDate DESC, Id DESC) WHERE ParishId IS NULL AND AllParishes = 1 AND IsDeleted = 0: the diocese items reaching every parish. IX_ChurchEvent_Calendar (DioceseId,
-- ParishId, LastDate) WHERE IsDeleted = 0 AND Status = 2: the calendar seek (the events whose last date reaches the range). IX_ChurchEvent_CategoryId (CategoryId, DioceseId, LastDate)
-- WHERE IsDeleted = 0: the foreign key, the in-use test of a category and the related events. IX_ChurchEvent_ParishId (ParishId) WHERE ParishId IS NOT NULL: the foreign key.
-- IX_ChurchEventParish_ParishId, IX_ChurchEventRole_RoleId, IX_ChurchEventFile_ChurchEventId: every foreign key column of the child tables has an index (review of script 158).
-- Checked 2026-11-24 (Source/Tests/Database/Diocese/phase-11-communication-content/check_161.sql, one transaction rolled back): 32 cases PASS (every ActionId with its success
-- and refusal codes; the values a choice switches off stored NULL; a second flyer replaces the first; the calendar: one row per Wednesday of a weekly event, a monthly event on
-- the 31st skipping November, a three-day weekly event overlapping the range edge kept with its length, drafts never and not-yet-published events only for a manager, the
-- targeting parish A role 7 yes / parish B role 7 no / parish A role 1 no, the category filter; SupportData node 7), the unknown ActionId THROWs 50001 and a 63-day range 50003.
-- Plan check (100,000 events in one fictional diocese with 100 parishes: 40,000 diocese events, 20,000 for all parishes and 20,000 targeted; 30,000 of parish A, 30,000 over
-- the 99 others; 13,336 recurring; a third with audience role 7; a third published; steady-state call, ms / logical reads / calendar rows): list Diocese Read/Write page 1
-- 57 / 709, upcoming 78 / 934, page 2000 by title 172 / 1,056, Read Only search and featured 78 / 894; Parish A Read/Write all sources page 1 521 / 100,809, Read Only role 7
-- upcoming 464 / 51,774, another parish 292 / 42,707 (as for News, the cost of a parish list is the diocese-wide branch: the 20,000 all-parish events read through
-- IX_ChurchEvent_AllParishes with the role probes, for the page and again for the count); calendar Diocese month grid (42 days) Read/Write 214 / 4,002 / 572 rows, Diocese
-- Calendar reader 219 / 3,876 / 572, 62 days 250 / 5,325 / 860, Parish A Read Only role 7 month grid 438 / 9,000 / 703, Parish A one category 282 / 5,479 / 356; get by id
-- with related 136 / 1,234; SupportData node 7 page 16 / 162. Applied twice to the shared development database on 2026-11-23.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'dbo.ChurchEventCategory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChurchEventCategory
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        DioceseId int           NULL,
        Name      nvarchar(100) NOT NULL,
        IsSystem  bit           NOT NULL CONSTRAINT DF_ChurchEventCategory_IsSystem DEFAULT (0),
        IsDeleted bit           NOT NULL CONSTRAINT DF_ChurchEventCategory_IsDeleted DEFAULT (0),
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_ChurchEventCategory_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_ChurchEventCategory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ChurchEventCategory_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT CK_ChurchEventCategory_System CHECK ((IsSystem = 1 AND DioceseId IS NULL) OR (IsSystem = 0 AND DioceseId IS NOT NULL))
    );
    CREATE UNIQUE INDEX UX_ChurchEventCategory_DioceseId_Name ON dbo.ChurchEventCategory (DioceseId, Name) WHERE IsDeleted = 0;
END
GO

-- The system categories (no diocese): matched by name, never renamed or removed by this script.
INSERT INTO dbo.ChurchEventCategory (DioceseId, Name, IsSystem)
SELECT NULL, s.Name, 1
FROM (VALUES (N'Diocesan'), (N'Parish'), (N'Liturgical'), (N'Charities'), (N'Youth'), (N'Other')) AS s (Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ChurchEventCategory AS c WHERE c.DioceseId IS NULL AND c.Name = s.Name AND c.IsDeleted = 0);
GO

IF OBJECT_ID(N'dbo.ChurchEvent', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChurchEvent
    (
        Id                     int            IDENTITY (1, 1) NOT NULL,
        DioceseId              int            NOT NULL,
        ParishId               int            NULL,
        CategoryId             int            NOT NULL,
        Title                  nvarchar(200)  NOT NULL,
        StartDate              date           NOT NULL,
        EndDate                date           NOT NULL,
        IsAllDay               bit            NOT NULL CONSTRAINT DF_ChurchEvent_IsAllDay DEFAULT (0),
        TimeFrom               time(0)        NULL,
        TimeTo                 time(0)        NULL,
        ScheduleNote           nvarchar(200)  NULL,
        VenueName              nvarchar(200)  NULL,
        Address                nvarchar(500)  NULL,
        MapUrl                 nvarchar(500)  NULL,
        OnlineMeetingUrl       nvarchar(500)  NULL,
        Recurrence             tinyint        NOT NULL CONSTRAINT DF_ChurchEvent_Recurrence DEFAULT (0),
        RecurrenceUntil        date           NULL,
        ShortDescription       nvarchar(500)  NOT NULL,
        Description            nvarchar(max)  NOT NULL,
        IsRegistrationRequired bit            NOT NULL CONSTRAINT DF_ChurchEvent_IsRegistrationRequired DEFAULT (0),
        RegistrationUrl        nvarchar(500)  NULL,
        RegistrationDeadline   date           NULL,
        CostInfo               nvarchar(500)  NULL,
        ContactName            nvarchar(150)  NULL,
        ContactEmail           nvarchar(256)  NULL,
        ContactPhone           nvarchar(30)   NULL,
        BannerOriginalName     nvarchar(255)  NULL,
        BannerStoredName       nvarchar(100)  NULL,
        Status                 tinyint        NOT NULL,
        PublishAt              datetime2(0)   NOT NULL,
        ExpiresAt              datetime2(0)   NULL,
        IsFeatured             bit            NOT NULL CONSTRAINT DF_ChurchEvent_IsFeatured DEFAULT (0),
        AllParishes            bit            NOT NULL CONSTRAINT DF_ChurchEvent_AllParishes DEFAULT (0),
        IsDeleted              bit            NOT NULL CONSTRAINT DF_ChurchEvent_IsDeleted DEFAULT (0),
        CreatedBy              int            NULL,
        CreatedAt              datetime2(3)   NOT NULL CONSTRAINT DF_ChurchEvent_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy              int            NULL,
        UpdatedAt              datetime2(3)   NULL,
        LastDate               AS (CASE WHEN Recurrence > 0 AND RecurrenceUntil > EndDate THEN RecurrenceUntil ELSE EndDate END) PERSISTED,
        CONSTRAINT PK_ChurchEvent PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ChurchEvent_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_ChurchEvent_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_ChurchEvent_ChurchEventCategory FOREIGN KEY (CategoryId) REFERENCES dbo.ChurchEventCategory (Id),
        CONSTRAINT CK_ChurchEvent_Status CHECK (Status BETWEEN 1 AND 3),
        CONSTRAINT CK_ChurchEvent_Recurrence CHECK (Recurrence BETWEEN 0 AND 2),
        CONSTRAINT CK_ChurchEvent_Dates CHECK (EndDate >= StartDate AND DATEDIFF(DAY, StartDate, EndDate) <= 31),
        CONSTRAINT CK_ChurchEvent_RecurrenceUntil CHECK ((Recurrence = 0 AND RecurrenceUntil IS NULL)
                                                         OR (Recurrence > 0 AND RecurrenceUntil > StartDate AND RecurrenceUntil <= DATEADD(YEAR, 1, StartDate))),
        CONSTRAINT CK_ChurchEvent_AllDay CHECK (IsAllDay = 0 OR (TimeFrom IS NULL AND TimeTo IS NULL)),
        CONSTRAINT CK_ChurchEvent_Times CHECK (EndDate > StartDate OR TimeFrom IS NULL OR TimeTo IS NULL OR TimeTo > TimeFrom),
        CONSTRAINT CK_ChurchEvent_Registration CHECK ((IsRegistrationRequired = 1 OR (RegistrationUrl IS NULL AND RegistrationDeadline IS NULL))
                                                      AND (RegistrationDeadline IS NULL OR RegistrationDeadline <= StartDate)),
        CONSTRAINT CK_ChurchEvent_Publish CHECK (ExpiresAt IS NULL OR ExpiresAt > PublishAt),
        CONSTRAINT CK_ChurchEvent_AllParishes CHECK (ParishId IS NULL OR AllParishes = 0)
    );
    CREATE INDEX IX_ChurchEvent_List ON dbo.ChurchEvent (DioceseId, ParishId, IsDeleted, StartDate DESC, Id DESC)
        INCLUDE (Title, CategoryId, LastDate, Status, PublishAt, ExpiresAt, IsFeatured, AllParishes);
    CREATE INDEX IX_ChurchEvent_AllParishes ON dbo.ChurchEvent (DioceseId, StartDate DESC, Id DESC)
        INCLUDE (Title, CategoryId, LastDate, Status, PublishAt, ExpiresAt, IsFeatured)
        WHERE ParishId IS NULL AND AllParishes = 1 AND IsDeleted = 0;
    CREATE INDEX IX_ChurchEvent_Calendar ON dbo.ChurchEvent (DioceseId, ParishId, LastDate)
        INCLUDE (StartDate, EndDate, Recurrence, RecurrenceUntil, CategoryId, PublishAt, ExpiresAt, AllParishes)
        WHERE IsDeleted = 0 AND Status = 2;
    CREATE INDEX IX_ChurchEvent_CategoryId ON dbo.ChurchEvent (CategoryId, DioceseId, LastDate)
        INCLUDE (ParishId, StartDate, Status, PublishAt, ExpiresAt, AllParishes)
        WHERE IsDeleted = 0;
    CREATE INDEX IX_ChurchEvent_ParishId ON dbo.ChurchEvent (ParishId) WHERE ParishId IS NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.ChurchEventParish', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChurchEventParish
    (
        ChurchEventId int NOT NULL,
        ParishId      int NOT NULL,
        CONSTRAINT PK_ChurchEventParish PRIMARY KEY CLUSTERED (ChurchEventId, ParishId),
        CONSTRAINT FK_ChurchEventParish_ChurchEvent FOREIGN KEY (ChurchEventId) REFERENCES dbo.ChurchEvent (Id),
        CONSTRAINT FK_ChurchEventParish_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE INDEX IX_ChurchEventParish_ParishId ON dbo.ChurchEventParish (ParishId);
END
GO

IF OBJECT_ID(N'dbo.ChurchEventRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChurchEventRole
    (
        ChurchEventId int NOT NULL,
        RoleId        int NOT NULL,
        CONSTRAINT PK_ChurchEventRole PRIMARY KEY CLUSTERED (ChurchEventId, RoleId),
        CONSTRAINT FK_ChurchEventRole_ChurchEvent FOREIGN KEY (ChurchEventId) REFERENCES dbo.ChurchEvent (Id),
        CONSTRAINT FK_ChurchEventRole_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id)
    );
    CREATE INDEX IX_ChurchEventRole_RoleId ON dbo.ChurchEventRole (RoleId);
END
GO

IF OBJECT_ID(N'dbo.ChurchEventFile', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChurchEventFile
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        ChurchEventId int           NOT NULL,
        Kind          tinyint       NOT NULL,
        OriginalName  nvarchar(255) NOT NULL,
        StoredName    nvarchar(100) NOT NULL,
        ContentType   nvarchar(100) NOT NULL,
        SizeBytes     int           NOT NULL,
        SortOrder     int           NOT NULL,
        CreatedBy     int           NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_ChurchEventFile_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ChurchEventFile PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ChurchEventFile_ChurchEvent FOREIGN KEY (ChurchEventId) REFERENCES dbo.ChurchEvent (Id),
        CONSTRAINT CK_ChurchEventFile_Kind CHECK (Kind IN (1, 2)),
        CONSTRAINT CK_ChurchEventFile_SizeBytes CHECK (SizeBytes > 0)
    );
    CREATE UNIQUE INDEX UX_ChurchEventFile_StoredName ON dbo.ChurchEventFile (StoredName);
    CREATE INDEX IX_ChurchEventFile_ChurchEventId ON dbo.ChurchEventFile (ChurchEventId, Kind, SortOrder);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_ChurchEvent_Manage
    @ActionId               int,
    @DioceseId              int,
    @ParishId               int                = NULL,
    @CallerId               int,
    @CanManage              bit                = 0,
    @Id                     int                = NULL,
    @CategoryId             int                = NULL,
    @Title                  nvarchar(200)      = NULL,
    @StartDate              date               = NULL,
    @EndDate                date               = NULL,
    @IsAllDay               bit                = NULL,
    @TimeFrom               time(0)            = NULL,
    @TimeTo                 time(0)            = NULL,
    @ScheduleNote           nvarchar(200)      = NULL,
    @VenueName              nvarchar(200)      = NULL,
    @Address                nvarchar(500)      = NULL,
    @MapUrl                 nvarchar(500)      = NULL,
    @OnlineMeetingUrl       nvarchar(500)      = NULL,
    @Recurrence             tinyint            = NULL,
    @RecurrenceUntil        date               = NULL,
    @ShortDescription       nvarchar(500)      = NULL,
    @Description            nvarchar(max)      = NULL,
    @IsRegistrationRequired bit                = NULL,
    @RegistrationUrl        nvarchar(500)      = NULL,
    @RegistrationDeadline   date               = NULL,
    @CostInfo               nvarchar(500)      = NULL,
    @ContactName            nvarchar(150)      = NULL,
    @ContactEmail           nvarchar(256)      = NULL,
    @ContactPhone           nvarchar(30)       = NULL,
    @Status                 tinyint            = NULL,
    @PublishAt              datetime2(0)       = NULL,
    @ExpiresAt              datetime2(0)       = NULL,
    @IsFeatured             bit                = NULL,
    @AllParishes            bit                = NULL,
    @ParishIds              dbo.NewsIdListType READONLY,
    @RoleIds                dbo.NewsIdListType READONLY,
    @EventId                int                = NULL,
    @FileId                 int                = NULL,
    @Kind                   tinyint            = NULL,
    @OriginalName           nvarchar(255)      = NULL,
    @StoredName             nvarchar(100)      = NULL,
    @ContentType            nvarchar(100)      = NULL,
    @SizeBytes              int                = NULL,
    @Source                 tinyint            = NULL,
    @When                   tinyint            = NULL,
    @FromDate               date               = NULL,
    @ToDate                 date               = NULL,
    @PageNumber             int                = 1,
    @PageSize               int                = 10,
    @Search                 nvarchar(100)      = NULL,
    @SortBy                 nvarchar(50)       = NULL,
    @SortDescending         bit                = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 11
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Published tinyint = 2, @GlobalRoleType tinyint = 0, @ParishRoleType tinyint = 2, @ImageKind tinyint = 1, @FlyerKind tinyint = 2;
    DECLARE @MaxImages int = 20, @MaxCalendarDays int = 62, @MaxEventDays int = 31;
    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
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
        FROM dbo.ChurchEventCategory AS c
        WHERE c.IsDeleted = 0 AND (c.DioceseId IS NULL OR c.DioceseId = @DioceseId)
        ORDER BY c.Name, c.Id;

        SELECT o.Id, o.Name FROM @OfferedRoles AS o ORDER BY o.Name, o.Id;

        SELECT p.Id, p.Name
        FROM dbo.Parish AS p
        WHERE @IsDiocesePortal = 1 AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;
        RETURN;
    END

    -- The roles the caller holds (the role match of actions 4, 5, 9 and 11).
    DECLARE @Held TABLE (RoleId int NOT NULL PRIMARY KEY);
    IF @ActionId IN (4, 5, 9, 11)
        INSERT INTO @Held (RoleId)
        SELECT u.PrimaryRoleId FROM dbo.UserDetails AS u WHERE u.Id = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IS NOT NULL
        UNION
        SELECT ur.RoleId FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE ur.UserId = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0;

    -- Get by id (4) and file info (9): the one event, when the caller may see it.
    IF @ActionId IN (4, 9)
    BEGIN
        DECLARE @VisibleId int = NULL, @Editable bit = 0, @VisibleCategoryId int = NULL;
        DECLARE @Target int = CASE WHEN @ActionId = 4 THEN @Id ELSE @EventId END;

        SELECT @VisibleId = e.Id, @VisibleCategoryId = e.CategoryId,
               @Editable = CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND e.ParishId IS NULL) OR e.ParishId = @ParishId) THEN 1 ELSE 0 END
        FROM dbo.ChurchEvent AS e
        WHERE e.Id = @Target AND e.DioceseId = @DioceseId AND e.IsDeleted = 0
          AND ((@IsDiocesePortal = 1 AND e.ParishId IS NULL
                AND (@CanManage = 1 OR (e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now))))
               OR (@IsDiocesePortal = 0 AND e.ParishId = @ParishId
                   AND (@CanManage = 1
                        OR (e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
                            AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                                 OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id)))))
               OR (@IsDiocesePortal = 0 AND e.ParishId IS NULL
                   AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
                   AND (e.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.ChurchEventParish AS ep WHERE ep.ChurchEventId = e.Id AND ep.ParishId = @ParishId))
                   AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                        OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))));

        IF @ActionId = 9
        BEGIN
            IF @FileId IS NULL
                SELECT e.BannerStoredName AS StoredName, e.BannerOriginalName AS OriginalName,
                       CASE WHEN e.BannerStoredName LIKE N'%.png' THEN N'image/png' ELSE N'image/jpeg' END AS ContentType
                FROM dbo.ChurchEvent AS e
                WHERE e.Id = @VisibleId AND e.BannerStoredName IS NOT NULL;
            ELSE
                SELECT f.StoredName, f.OriginalName, f.ContentType
                FROM dbo.ChurchEventFile AS f
                WHERE f.Id = @FileId AND f.ChurchEventId = @VisibleId;
            RETURN;
        END

        SELECT e.Id, e.ParishId, e.CategoryId, c.Name AS CategoryName, e.Title, CONVERT(char(10), e.StartDate, 23) AS StartDate, CONVERT(char(10), e.EndDate, 23) AS EndDate,
               e.IsAllDay, CONVERT(char(5), e.TimeFrom, 108) AS TimeFrom, CONVERT(char(5), e.TimeTo, 108) AS TimeTo, e.ScheduleNote, e.VenueName, e.Address, e.MapUrl,
               e.OnlineMeetingUrl, e.Recurrence, CONVERT(char(10), e.RecurrenceUntil, 23) AS RecurrenceUntil, e.ShortDescription, e.Description, e.IsRegistrationRequired,
               e.RegistrationUrl, CONVERT(char(10), e.RegistrationDeadline, 23) AS RegistrationDeadline, e.CostInfo, e.ContactName, e.ContactEmail, e.ContactPhone,
               e.BannerOriginalName, e.Status, CONVERT(nvarchar(19), e.PublishAt, 126) + N'Z' AS PublishAt, CONVERT(nvarchar(19), e.ExpiresAt, 126) + N'Z' AS ExpiresAt,
               e.IsFeatured, e.AllParishes, CAST(CASE WHEN e.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese, @Editable AS IsEditable,
               CAST(CASE WHEN e.BannerStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasBanner
        FROM dbo.ChurchEvent AS e
        INNER JOIN dbo.ChurchEventCategory AS c ON c.Id = e.CategoryId
        WHERE e.Id = @VisibleId;

        SELECT p.Id, p.Name
        FROM dbo.ChurchEventParish AS ep
        INNER JOIN dbo.Parish AS p ON p.Id = ep.ParishId
        WHERE ep.ChurchEventId = @VisibleId AND @IsDiocesePortal = 1
        ORDER BY p.Name, p.Id;

        SELECT r.Id, r.Name
        FROM dbo.ChurchEventRole AS er
        INNER JOIN dbo.Role AS r ON r.Id = er.RoleId
        WHERE er.ChurchEventId = @VisibleId
        ORDER BY r.Name, r.Id;

        SELECT f.Id, f.Kind, f.OriginalName, f.ContentType, f.SizeBytes, f.SortOrder
        FROM dbo.ChurchEventFile AS f
        WHERE f.ChurchEventId = @VisibleId
        ORDER BY f.Kind, f.SortOrder, f.Id;

        -- Related: other visible, live, upcoming events of the same category (each branch a seek on IX_ChurchEvent_CategoryId).
        WITH Related AS
        (
            SELECT e.Id, e.Title, e.StartDate, e.EndDate
            FROM dbo.ChurchEvent AS e
            WHERE @VisibleId IS NOT NULL AND e.CategoryId = @VisibleCategoryId AND e.DioceseId = @DioceseId AND e.LastDate >= @Today AND e.IsDeleted = 0
              AND e.Id <> @VisibleId AND @IsDiocesePortal = 1 AND e.ParishId IS NULL
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
            UNION ALL
            SELECT e.Id, e.Title, e.StartDate, e.EndDate
            FROM dbo.ChurchEvent AS e
            WHERE @VisibleId IS NOT NULL AND e.CategoryId = @VisibleCategoryId AND e.DioceseId = @DioceseId AND e.LastDate >= @Today AND e.IsDeleted = 0
              AND e.Id <> @VisibleId AND @IsDiocesePortal = 0 AND e.ParishId = @ParishId
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (@CanManage = 1
                   OR NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
            UNION ALL
            SELECT e.Id, e.Title, e.StartDate, e.EndDate
            FROM dbo.ChurchEvent AS e
            WHERE @VisibleId IS NOT NULL AND e.CategoryId = @VisibleCategoryId AND e.DioceseId = @DioceseId AND e.LastDate >= @Today AND e.IsDeleted = 0
              AND e.Id <> @VisibleId AND @IsDiocesePortal = 0 AND e.ParishId IS NULL
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (e.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.ChurchEventParish AS ep WHERE ep.ChurchEventId = e.Id AND ep.ParishId = @ParishId))
              AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
        )
        SELECT TOP (5) r.Id, r.Title, CONVERT(char(10), r.StartDate, 23) AS StartDate, CONVERT(char(10), r.EndDate, 23) AS EndDate
        FROM Related AS r
        ORDER BY r.StartDate, r.Id
        OPTION (RECOMPILE);
        RETURN;
    END

    -- List (5): the visible set as four branches (each a seek on its own index; the branches the caller's portal and @Source do not need are pruned by RECOMPILE), the page
    -- of ids first, then the columns of the page rows, then the count.
    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @SearchPrefix nvarchar(101) = CASE WHEN @Search IS NULL THEN NULL ELSE @Search + N'%' END;
        DECLARE @SortKey nvarchar(20) = CASE WHEN @SortBy IN (N'title', N'status', N'publishAt', N'startDate') THEN @SortBy ELSE N'startDate' END;
        DECLARE @Descending bit = CASE WHEN @SortBy IN (N'title', N'status', N'publishAt', N'startDate') THEN @SortDescending WHEN @When = 1 THEN 0 ELSE 1 END;

        WITH Visible AS
        (
            SELECT e.Id, e.Title, e.StartDate, e.PublishAt, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 1 AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.IsDeleted = 0
              AND (@CanManage = 1 OR (e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)))
            UNION ALL
            SELECT e.Id, e.Title, e.StartDate, e.PublishAt, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND e.DioceseId = @DioceseId AND e.ParishId = @ParishId AND e.IsDeleted = 0
              AND (@CanManage = 1
                   OR (e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                            OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))))
            UNION ALL
            SELECT e.Id, e.Title, e.StartDate, e.PublishAt, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.AllParishes = 1 AND e.IsDeleted = 0
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
            UNION ALL
            SELECT e.Id, e.Title, e.StartDate, e.PublishAt, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEventParish AS ep
            INNER JOIN dbo.ChurchEvent AS e ON e.Id = ep.ChurchEventId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND ep.ParishId = @ParishId
              AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.AllParishes = 0 AND e.IsDeleted = 0
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
        )
        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM Visible AS v
        WHERE (@SearchPrefix IS NULL OR v.Title LIKE @SearchPrefix)
          AND (@CategoryId IS NULL OR v.CategoryId = @CategoryId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (ISNULL(@When, 0) = 0 OR (@When = 1 AND v.LastDate >= @Today) OR (@When = 2 AND v.LastDate < @Today))
        ORDER BY CASE WHEN @SortKey = N'title' AND @Descending = 0 THEN v.Title END ASC,
                 CASE WHEN @SortKey = N'title' AND @Descending = 1 THEN v.Title END DESC,
                 CASE WHEN @SortKey = N'publishAt' AND @Descending = 0 THEN v.PublishAt END ASC,
                 CASE WHEN @SortKey = N'publishAt' AND @Descending = 1 THEN v.PublishAt END DESC,
                 CASE WHEN @SortKey = N'status' AND @Descending = 0 THEN v.Status END ASC,
                 CASE WHEN @SortKey = N'status' AND @Descending = 1 THEN v.Status END DESC,
                 CASE WHEN @SortKey = N'startDate' AND @Descending = 0 THEN v.StartDate END ASC,
                 CASE WHEN @SortKey = N'startDate' AND @Descending = 1 THEN v.StartDate END DESC,
                 CASE WHEN @Descending = 0 THEN v.Id END ASC,
                 v.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT e.Id, e.Title, c.Name AS CategoryName, CONVERT(char(10), e.StartDate, 23) AS StartDate, CONVERT(char(10), e.EndDate, 23) AS EndDate, e.IsAllDay,
               CONVERT(char(5), e.TimeFrom, 108) AS TimeFrom, CONVERT(char(5), e.TimeTo, 108) AS TimeTo, e.Recurrence, e.VenueName, e.Status,
               CONVERT(nvarchar(19), e.PublishAt, 126) + N'Z' AS PublishAt, e.IsFeatured,
               CAST(CASE WHEN e.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND e.ParishId IS NULL) OR e.ParishId = @ParishId) THEN 1 ELSE 0 END AS bit) AS IsEditable,
               CAST(CASE WHEN e.BannerStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasBanner
        FROM @Page AS pg
        INNER JOIN dbo.ChurchEvent AS e ON e.Id = pg.Id
        INNER JOIN dbo.ChurchEventCategory AS c ON c.Id = e.CategoryId
        ORDER BY pg.RowNo;

        WITH Visible AS
        (
            SELECT e.Id, e.Title, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 1 AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.IsDeleted = 0
              AND (@CanManage = 1 OR (e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)))
            UNION ALL
            SELECT e.Id, e.Title, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND e.DioceseId = @DioceseId AND e.ParishId = @ParishId AND e.IsDeleted = 0
              AND (@CanManage = 1
                   OR (e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                            OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))))
            UNION ALL
            SELECT e.Id, e.Title, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.AllParishes = 1 AND e.IsDeleted = 0
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
            UNION ALL
            SELECT e.Id, e.Title, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEventParish AS ep
            INNER JOIN dbo.ChurchEvent AS e ON e.Id = ep.ChurchEventId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND ep.ParishId = @ParishId
              AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.AllParishes = 0 AND e.IsDeleted = 0
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
        )
        SELECT COUNT(1) AS TotalCount
        FROM Visible AS v
        WHERE (@SearchPrefix IS NULL OR v.Title LIKE @SearchPrefix)
          AND (@CategoryId IS NULL OR v.CategoryId = @CategoryId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (ISNULL(@When, 0) = 0 OR (@When = 1 AND v.LastDate >= @Today) OR (@When = 2 AND v.LastDate < @Today))
        OPTION (RECOMPILE);
        RETURN;
    END

    -- Calendar (11): the published events that can reach the range (LastDate seek on IX_ChurchEvent_Calendar, StartDate <= @ToDate), then their occurrences generated
    -- set-based from a number list, kept when they overlap the range.
    IF @ActionId = 11
    BEGIN
        IF @FromDate IS NULL OR @ToDate IS NULL OR @ToDate < @FromDate OR DATEDIFF(DAY, @FromDate, @ToDate) > @MaxCalendarDays
            THROW 50003, 'The calendar range must be 0 to 62 days.', 1;

        DECLARE @ReachFrom date = DATEADD(DAY, -@MaxEventDays, @FromDate);

        WITH Candidate AS
        (
            SELECT e.Id, e.ParishId, e.CategoryId, e.StartDate, e.EndDate, e.Recurrence, e.RecurrenceUntil
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 1 AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.IsDeleted = 0 AND e.Status = 2
              AND e.LastDate >= @ReachFrom AND e.StartDate <= @ToDate
              AND (@CanManage = 1 OR (e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)))
            UNION ALL
            SELECT e.Id, e.ParishId, e.CategoryId, e.StartDate, e.EndDate, e.Recurrence, e.RecurrenceUntil
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 0 AND e.DioceseId = @DioceseId AND e.ParishId = @ParishId AND e.IsDeleted = 0 AND e.Status = 2
              AND e.LastDate >= @ReachFrom AND e.StartDate <= @ToDate
              AND (@CanManage = 1
                   OR (e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                            OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))))
            UNION ALL
            SELECT e.Id, e.ParishId, e.CategoryId, e.StartDate, e.EndDate, e.Recurrence, e.RecurrenceUntil
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 0 AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.IsDeleted = 0 AND e.Status = 2
              AND e.LastDate >= @ReachFrom AND e.StartDate <= @ToDate
              AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (e.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.ChurchEventParish AS ep WHERE ep.ChurchEventId = e.Id AND ep.ParishId = @ParishId))
              AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
        ),
        Ranged AS
        (
            -- The first and last repetition k that can overlap the range: weekly from ceiling((days to @FromDate - length) / 7), monthly from two months before @FromDate
            -- (an event lasts at most 31 days); a one-off event only k = 0.
            SELECT c.Id, c.ParishId, c.CategoryId, c.StartDate, c.Recurrence, c.RecurrenceUntil, x.Length,
                   CASE WHEN c.Recurrence = 1 AND DATEDIFF(DAY, c.StartDate, @FromDate) - x.Length > 0 THEN (DATEDIFF(DAY, c.StartDate, @FromDate) - x.Length + 6) / 7
                        WHEN c.Recurrence = 2 AND DATEDIFF(MONTH, c.StartDate, @FromDate) > 2 THEN DATEDIFF(MONTH, c.StartDate, @FromDate) - 2
                        ELSE 0 END AS FirstK,
                   CASE WHEN c.Recurrence = 1 THEN DATEDIFF(DAY, c.StartDate, @ToDate) / 7
                        WHEN c.Recurrence = 2 THEN DATEDIFF(MONTH, c.StartDate, @ToDate)
                        ELSE 0 END AS LastK
            FROM Candidate AS c
            CROSS APPLY (SELECT DATEDIFF(DAY, c.StartDate, c.EndDate) AS Length) AS x
        ),
        Occurrence AS
        (
            SELECT r.Id, r.ParishId, r.CategoryId, r.StartDate, r.Recurrence, r.RecurrenceUntil, r.Length,
                   CASE r.Recurrence WHEN 1 THEN DATEADD(DAY, 7 * (r.FirstK + t.N), r.StartDate) WHEN 2 THEN DATEADD(MONTH, r.FirstK + t.N, r.StartDate) ELSE r.StartDate END AS OccurrenceStart
            FROM Ranged AS r
            INNER JOIN (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9), (10), (11), (12), (13), (14), (15), (16), (17), (18), (19)) AS t (N) ON t.N <= r.LastK - r.FirstK
        )
        SELECT o.Id AS EventId, e.Title, o.CategoryId, c.Name AS CategoryName, CONVERT(char(10), o.OccurrenceStart, 23) AS OccurrenceStart,
               CONVERT(char(10), DATEADD(DAY, o.Length, o.OccurrenceStart), 23) AS OccurrenceEnd, e.IsAllDay, CONVERT(char(5), e.TimeFrom, 108) AS TimeFrom,
               CONVERT(char(5), e.TimeTo, 108) AS TimeTo, CAST(CASE WHEN o.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese
        FROM Occurrence AS o
        INNER JOIN dbo.ChurchEvent AS e ON e.Id = o.Id
        INNER JOIN dbo.ChurchEventCategory AS c ON c.Id = o.CategoryId
        WHERE o.OccurrenceStart <= @ToDate AND DATEADD(DAY, o.Length, o.OccurrenceStart) >= @FromDate
          AND (o.Recurrence = 0 OR o.OccurrenceStart <= o.RecurrenceUntil)
          AND (o.Recurrence <> 2 OR DAY(o.OccurrenceStart) = DAY(o.StartDate))
          AND (@CategoryId IS NULL OR o.CategoryId = @CategoryId)
        ORDER BY o.OccurrenceStart, e.TimeFrom, e.Title, o.Id
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The actions that change an existing event (2, 3, 7, 8, 10): the event must be a live event of the caller's scope, and the caller must manage the feature.
    DECLARE @Item int = CASE WHEN @ActionId IN (2, 3) THEN @Id ELSE @EventId END;
    IF @ActionId IN (2, 3, 7, 8, 10)
       AND (@CanManage = 0
            OR NOT EXISTS (SELECT 1 FROM dbo.ChurchEvent AS e
                           WHERE e.Id = @Item AND e.DioceseId = @DioceseId AND e.IsDeleted = 0
                             AND ((@IsDiocesePortal = 1 AND e.ParishId IS NULL) OR e.ParishId = @ParishId)))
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
        UPDATE dbo.ChurchEvent SET IsDeleted = 1, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        DECLARE @NewFileId int;
        DECLARE @ReplacedFlyer TABLE (StoredName nvarchar(100) NOT NULL);
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The event row is locked so two uploads at once cannot both pass the count or both keep a flyer.
            UPDATE dbo.ChurchEvent SET UpdatedAt = UpdatedAt WHERE Id = @EventId;

            IF @Kind = @ImageKind AND (SELECT COUNT(1) FROM dbo.ChurchEventFile WHERE ChurchEventId = @EventId AND Kind = @ImageKind) >= @MaxImages
            BEGIN
                COMMIT TRANSACTION;   -- nothing was changed; a COMMIT (not a ROLLBACK) keeps the procedure usable inside a caller's transaction
                SELECT -8 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
                RETURN;
            END

            IF @Kind = @FlyerKind
                DELETE FROM dbo.ChurchEventFile OUTPUT deleted.StoredName INTO @ReplacedFlyer (StoredName) WHERE ChurchEventId = @EventId AND Kind = @FlyerKind;

            INSERT INTO dbo.ChurchEventFile (ChurchEventId, Kind, OriginalName, StoredName, ContentType, SizeBytes, SortOrder, CreatedBy)
            SELECT @EventId, @Kind, @OriginalName, @StoredName, @ContentType, @SizeBytes, ISNULL(MAX(f.SortOrder), 0) + 1, @CallerId
            FROM dbo.ChurchEventFile AS f
            WHERE f.ChurchEventId = @EventId AND f.Kind = @Kind;
            SET @NewFileId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewFileId AS Result, (SELECT TOP (1) StoredName FROM @ReplacedFlyer) AS PreviousStoredName;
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
        DELETE FROM dbo.ChurchEventFile OUTPUT deleted.StoredName INTO @Removed (StoredName) WHERE Id = @FileId AND ChurchEventId = @EventId;
        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredName FROM @Removed) AS StoredName;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        DECLARE @Previous TABLE (PreviousStoredName nvarchar(100) NULL);
        IF @StoredName IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.ChurchEvent WHERE Id = @EventId AND BannerStoredName IS NOT NULL)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
            RETURN;
        END

        UPDATE dbo.ChurchEvent
        SET BannerOriginalName = CASE WHEN @StoredName IS NULL THEN NULL ELSE @OriginalName END, BannerStoredName = @StoredName, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.BannerStoredName INTO @Previous (PreviousStoredName)
        WHERE Id = @EventId;

        SELECT 1 AS Result, (SELECT TOP (1) PreviousStoredName FROM @Previous) AS PreviousStoredName;
        RETURN;
    END

    -- Insert (1) and update (2): an insert needs the right too.
    IF @ActionId = 1 AND @CanManage = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.ChurchEventCategory AS c WHERE c.Id = @CategoryId AND c.IsDeleted = 0 AND (c.DioceseId IS NULL OR c.DioceseId = @DioceseId))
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

    -- The values a choice switches off are stored NULL (the form may still carry them).
    SET @Title = LTRIM(RTRIM(@Title));
    SET @IsAllDay = ISNULL(@IsAllDay, 0);
    SET @Recurrence = ISNULL(@Recurrence, 0);
    SET @IsRegistrationRequired = ISNULL(@IsRegistrationRequired, 0);
    IF @IsAllDay = 1
        SELECT @TimeFrom = NULL, @TimeTo = NULL;
    IF @Recurrence = 0
        SET @RecurrenceUntil = NULL;
    IF @IsRegistrationRequired = 0
        SELECT @RegistrationUrl = NULL, @RegistrationDeadline = NULL;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1
        BEGIN
            INSERT INTO dbo.ChurchEvent (DioceseId, ParishId, CategoryId, Title, StartDate, EndDate, IsAllDay, TimeFrom, TimeTo, ScheduleNote, VenueName, Address, MapUrl,
                                         OnlineMeetingUrl, Recurrence, RecurrenceUntil, ShortDescription, Description, IsRegistrationRequired, RegistrationUrl, RegistrationDeadline,
                                         CostInfo, ContactName, ContactEmail, ContactPhone, Status, PublishAt, ExpiresAt, IsFeatured, AllParishes, CreatedBy)
            VALUES (@DioceseId, @ParishId, @CategoryId, @Title, @StartDate, @EndDate, @IsAllDay, @TimeFrom, @TimeTo, @ScheduleNote, @VenueName, @Address, @MapUrl,
                    @OnlineMeetingUrl, @Recurrence, @RecurrenceUntil, @ShortDescription, @Description, @IsRegistrationRequired, @RegistrationUrl, @RegistrationDeadline,
                    @CostInfo, @ContactName, @ContactEmail, @ContactPhone, @Status, @PublishAt, @ExpiresAt, ISNULL(@IsFeatured, 0), @StoreAllParishes, @CallerId);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE dbo.ChurchEvent
            SET CategoryId = @CategoryId, Title = @Title, StartDate = @StartDate, EndDate = @EndDate, IsAllDay = @IsAllDay, TimeFrom = @TimeFrom, TimeTo = @TimeTo,
                ScheduleNote = @ScheduleNote, VenueName = @VenueName, Address = @Address, MapUrl = @MapUrl, OnlineMeetingUrl = @OnlineMeetingUrl, Recurrence = @Recurrence,
                RecurrenceUntil = @RecurrenceUntil, ShortDescription = @ShortDescription, Description = @Description, IsRegistrationRequired = @IsRegistrationRequired,
                RegistrationUrl = @RegistrationUrl, RegistrationDeadline = @RegistrationDeadline, CostInfo = @CostInfo, ContactName = @ContactName, ContactEmail = @ContactEmail,
                ContactPhone = @ContactPhone, Status = @Status, PublishAt = @PublishAt, ExpiresAt = @ExpiresAt, IsFeatured = ISNULL(@IsFeatured, 0), AllParishes = @StoreAllParishes,
                UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            DELETE FROM dbo.ChurchEventParish WHERE ChurchEventId = @Id;
            DELETE FROM dbo.ChurchEventRole WHERE ChurchEventId = @Id;
        END

        IF @IsDiocesePortal = 1 AND @StoreAllParishes = 0
            INSERT INTO dbo.ChurchEventParish (ChurchEventId, ParishId) SELECT @Id, x.Id FROM @ParishIds AS x;

        INSERT INTO dbo.ChurchEventRole (ChurchEventId, RoleId) SELECT @Id, x.Id FROM @RoleIds AS x;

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

-- The menu rows of Events in both portals and the rights copied from Announcements.
BEGIN TRANSACTION;

MERGE Diocese.ModuleFeature AS target
USING (VALUES (60, NULL, N'Events', 1, N'/events', N'CalendarDays', 29, 1)) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

IF NOT EXISTS (SELECT 1 FROM Diocese.ModuleFeature WHERE Id = 60 AND Title = N'Events' AND RoutePath = N'/events')
    THROW 50004, 'Diocese.ModuleFeature 60 is used by another row: choose the next free id for Events.', 1;

MERGE Parish.ModuleFeature AS target
USING (VALUES (115, 17, N'Events', 2, N'/events', NULL, 53, 1)) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 115 AND Title = N'Events' AND RoutePath = N'/events')
    THROW 50005, 'Parish.ModuleFeature 115 is used by another row: choose the next free id for Events.', 1;

-- Diocese: every diocese right on 5 Announcements is copied to 60 Events.
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT a.DioceseId, a.RoleId, 60, a.AccessRight
FROM Diocese.ModuleRight AS a
WHERE a.FeatureId = 5
  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = a.DioceseId AND mr.RoleId = a.RoleId AND mr.FeatureId = 60);

-- New dioceses: the template ParishAcutis.DioceseDefaultRight.
INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
SELECT a.RoleId, 60, a.AccessRight
FROM ParishAcutis.DioceseDefaultRight AS a
WHERE a.FeatureId = 5
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS dr WHERE dr.RoleId = a.RoleId AND dr.FeatureId = 60);

-- Parish: the defaults (ParishId NULL) and the parish rows on 21 Announcements are copied to 115 Events.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT a.ParishId, a.RoleId, 115, a.AccessRight
FROM Parish.ModuleRight AS a
WHERE a.FeatureId = 21
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr
                  WHERE mr.FeatureId = 115 AND mr.RoleId = a.RoleId AND (mr.ParishId = a.ParishId OR (mr.ParishId IS NULL AND a.ParishId IS NULL)));

COMMIT TRANSACTION;
GO
