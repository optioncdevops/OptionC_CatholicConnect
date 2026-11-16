-- The worship planner of a parish (Doc/Migration/ParishPortal/MAPPING.md rows 8.3 to 8.8, phase 8 step D, decisions P48, P50, P52, P53): worship services
-- and templates, the default times, the teams with their members and the worship roles, the schedule items with their songs, the rehearsals. Replaces
-- [Parish].[ManageWorkshipService] (the title and date checks across every parish and the clone without a transaction), [ManageWorshipTemplateDetails],
-- [ManageWorshipSettings] (values read by nothing), [ManageWorkshipServiceItems] (songs as a comma list), [GetTeamsandRolesDetails],
-- [GetTeamsandRolesMembersDetails], [SaveTeamsandRolesDetails] (members re-inserted in a WHILE loop), [GetRolesDetails], [SaveRolesDetails] (the role name
-- checked across every parish, T-1), [GetTeamsandRolesSupportData] and [ManageRehearsal]. Also redefines Parish.usp_Song_Manage (script 088) so a song a live
-- schedule item uses cannot be deleted.
--
-- Tables
--   Parish.WorshipSetting         one row per parish: the twelve default times (week days, Sunday, special or festival days; the mass start and end, the
--                                 rehearsal start and end); they prefill a new service and a new rehearsal (P48).
--   Parish.WorshipService         a service of the parish: the title (unique per parish among the live rows), the date, the start and end times, the place, the
--                                 schedule memo, IsTemplate with TemplatedAt (P50: a template is a flagged service); no two live services of the parish start at
--                                 the same date and time (P52); soft delete, audit.
--   Parish.WorshipRole            a worship role of the parish (unique per parish, T-1 fixed); unrelated to the sign-in roles of dbo.Role.
--   Parish.WorshipTeam            a team of the parish (ServiceId NULL) or of one service; the name unique in its scope.
--   Parish.WorshipTeamMember      a user of the parish (dbo.UserDetails) in a team with a worship role, active or not; one row per user and team.
--   Parish.WorshipServiceItem     a schedule item of a service: the title, the duration (free text), the order number (unique in the service), the team (of the
--                                 service), led by, the status (1 Active, 2 In Progress, 3 Completed, 4 Cancelled).
--   Parish.WorshipServiceItemSong the songs of an item (Parish.Song of the parish).
--   Parish.Rehearsal              a rehearsal of a service: the title, the schedule item, the date, the start and end times, the status (1 Not Started,
--                                 2 In Progress, 3 Completed, 4 Cancelled), the description.
--   Parish.WorshipTeamMemberType, Parish.WorshipItemSongType  the table types of the members and the songs.
--
-- Parish.usp_WorshipSetting_Manage, @ActionId in ascending order with no gaps:
--   1 = save (DefaultNumber.One)     insert or update the row of the parish; Result: 1, or 0 the parish is gone
--   2 = get (Two)                    the row of the parish, or no row
-- Parish.usp_WorshipService_Manage, @ActionId in ascending order with no gaps:
--   1 = insert (One)                 Result: the new Id, or 0 the parish is gone, -99 the title exists in the parish, -98 a live service of the parish starts at the
--                                    same date and time
--   2 = update (Two)                 Result: 1, 0 (not a live service of the parish), -99, -98 (the row itself excluded); @IsTemplate sets or clears the flag
--   3 = delete (Three)               soft delete; Result: 1, 0
--   4 = get by id (Four)             the service, or no row
--   5 = list (Five)                  one page (@IsTemplate 1 = the templates only; search: prefix of the title; sort serviceDate (default, latest first) / title /
--                                    templatedAt), then the count
--   6 = clone (Six)                  @Id is the source; a new service from the given columns with copies of the source's teams and members, schedule items and
--                                    their songs, and rehearsals (dates shifted by the days between the two services; items Active, rehearsals Not Started, P53),
--                                    in one transaction; Result: the new Id, or 0 (the source is not a live service of the parish), -99, -98
--   7 = remove template (Seven)      clears IsTemplate; Result: 1, or 0 (not a live template of the parish)
-- Parish.usp_WorshipServiceItem_Manage, @ActionId in ascending order with no gaps (the service of 2 to 4 is the item's, never the request's):
--   1 = insert (One)                 Result: the new Id, or 0 the service is not a live service of the parish, -5 the team is not a live team of that service,
--                                    -7 a song is not a live song of the parish, -99 the order number exists in the service
--   2 = update (Two)                 Result: 1, 0, -5, -7, -99 (the row itself excluded); the songs are replaced in the transaction
--   3 = delete (Three)               soft delete; Result: 1, 0, -4 a live rehearsal uses the item
--   4 = get by id (Four)             two result sets: the item, its song ids
--   5 = list (Five)                  the live items of a service with the team name and the song titles, by order number (a few dozen, unpaged)
--   6 = options (Six)                two result sets: the live teams of the service, the live songs of the parish (Id, Title)
-- Parish.usp_Rehearsal_Manage, @ActionId in ascending order with no gaps (the service of 2 to 4 is the rehearsal's):
--   1 = insert (One)                 Result: the new Id, or 0 the service is not a live service of the parish, -5 the item is not a live item of that service
--   2 = update (Two)                 Result: 1, 0, -5
--   3 = delete (Three)               soft delete; Result: 1, 0
--   4 = get by id (Four)             the rehearsal, or no row
--   5 = list (Five)                  the live rehearsals of a service with the item title, by date and start (a few dozen, unpaged)
--   6 = options (Six)                the live items of the service (Id, OrderNo, Title)
-- Parish.usp_WorshipTeam_Manage, @ActionId in ascending order with no gaps; @ServiceId NULL is the parish-level teams, else the teams of that live service:
--   1 = insert (One)                 Result: the new Id, or 0 the service is not a live service of the parish (or the parish is gone), -5 a member is not an
--                                    active user of the parish, -6 a role is not a live worship role of the parish, -99 the name exists in the scope
--   2 = update (Two)                 Result: 1, 0 (not a live team of the parish in that scope), -5, -6, -99; the members are replaced in the transaction
--   3 = delete (Three)               soft delete; Result: 1, 0, -4 a live item of a live service uses the team
--   4 = get by id (Four)             two result sets: the team, its members with the user and role names
--   5 = list (Five)                  the live teams of the scope with their active and inactive member counts, by name (a handful, unpaged)
--   6 = options (Six)                two result sets: the live worship roles of the parish, the sign-in roles held by active users of the parish
--   7 = users (Seven)                the active users of the parish (Id, Name), only those holding the sign-in role @RoleId when it is given, by name
-- Parish.usp_WorshipRole_Manage, @ActionId in ascending order with no gaps:
--   1 = insert (One)                 Result: the new Id, or 0 the parish is gone, -99 the name exists in the parish
--   2 = update (Two)                 Result: 1, 0, -99 (the row itself excluded)
--   3 = delete (Three)               soft delete; Result: 1, 0, -4 a member of a live team (parish-level or of a live service) uses the role
--   4 = get by id (Four)             the role, or no row
--   5 = list (Five)                  the live roles of the parish with InUse, by name (a handful, unpaged)
-- Parish.usp_Song_Manage (redefined from script 088, the same actions): 3 = delete now answers -4 when a live schedule item of a live service uses the song.
-- Depends on: 005_dbo_UserDetails.sql, 088_Parish_DailyReadingSong.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_WorshipService_Title, UX_WorshipService_StartsAt, IX_WorshipService_List, IX_WorshipService_Template, UX_WorshipRole_Name, UX_WorshipTeam_Name,
-- UX_WorshipTeamMember_User, IX_WorshipTeamMember_RoleId, UX_WorshipServiceItem_OrderNo, IX_WorshipServiceItem_TeamId, IX_WorshipServiceItemSong_SongId,
-- IX_Rehearsal_ServiceId, IX_Rehearsal_ItemId.
-- Plan check (2026-11-13, one parish with 100,000 services (every 10th a template), 50 items and 20 rehearsals on one service, 100,000 songs, inserted and
-- rolled back): services page 1 (latest first) 3 reads plus 30 for the page rows and 250 for the total (271 ms with the first compile), a prefix search 6 + 30
-- + 5, page 5,000 by title 1,415 + 30 + 250; templates page 1 (latest first) 109 + 30 + 109; the items of a service 2 + 100 (teams) + 100 (songs) + 30;
-- the rehearsals of a service 2 + 40; the in-use check of a song delete 2 + 9. The items, rehearsals and teams of a service and the roles of a parish are a
-- few dozen rows, so their lists are not paged.

IF OBJECT_ID(N'Parish.WorshipSetting', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.WorshipSetting
    (
        ParishId                 int          NOT NULL,
        WeekdayMassStartsAt      time(0)      NULL,
        WeekdayMassEndsAt        time(0)      NULL,
        WeekdayRehearsalStartsAt time(0)      NULL,
        WeekdayRehearsalEndsAt   time(0)      NULL,
        SundayMassStartsAt       time(0)      NULL,
        SundayMassEndsAt         time(0)      NULL,
        SundayRehearsalStartsAt  time(0)      NULL,
        SundayRehearsalEndsAt    time(0)      NULL,
        SpecialMassStartsAt      time(0)      NULL,
        SpecialMassEndsAt        time(0)      NULL,
        SpecialRehearsalStartsAt time(0)      NULL,
        SpecialRehearsalEndsAt   time(0)      NULL,
        CreatedBy                int          NULL,
        CreatedAt                datetime2(3) NOT NULL CONSTRAINT DF_WorshipSetting_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy                int          NULL,
        UpdatedAt                datetime2(3) NULL,
        CONSTRAINT PK_WorshipSetting PRIMARY KEY CLUSTERED (ParishId),
        CONSTRAINT FK_WorshipSetting_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
END
GO

IF OBJECT_ID(N'Parish.WorshipService', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.WorshipService
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        ParishId     int           NOT NULL,
        Title        nvarchar(50)  NOT NULL,
        ServiceDate  date          NOT NULL,
        StartsAt     time(0)       NOT NULL,
        EndsAt       time(0)       NOT NULL,
        Place        nvarchar(50)  NOT NULL,
        ScheduleMemo nvarchar(max) NULL,
        IsTemplate   bit           NOT NULL CONSTRAINT DF_WorshipService_IsTemplate DEFAULT (0),
        TemplatedAt  datetime2(3)  NULL,
        IsDeleted    bit           NOT NULL CONSTRAINT DF_WorshipService_IsDeleted DEFAULT (0),
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_WorshipService_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int           NULL,
        UpdatedAt    datetime2(3)  NULL,
        CONSTRAINT PK_WorshipService PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_WorshipService_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_WorshipService_Times CHECK (EndsAt > StartsAt)
    );
    CREATE UNIQUE INDEX UX_WorshipService_Title ON Parish.WorshipService (ParishId, Title) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_WorshipService_StartsAt ON Parish.WorshipService (ParishId, ServiceDate, StartsAt) WHERE IsDeleted = 0;
    CREATE INDEX IX_WorshipService_List ON Parish.WorshipService (ParishId, ServiceDate DESC, Id DESC) INCLUDE (Title, StartsAt, EndsAt, Place, IsTemplate, TemplatedAt)
        WHERE IsDeleted = 0;
    CREATE INDEX IX_WorshipService_Template ON Parish.WorshipService (ParishId, TemplatedAt DESC, Id DESC) INCLUDE (Title, ServiceDate, StartsAt, EndsAt, Place)
        WHERE IsDeleted = 0 AND IsTemplate = 1;
END
GO

IF OBJECT_ID(N'Parish.WorshipRole', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.WorshipRole
    (
        Id        int          IDENTITY (1, 1) NOT NULL,
        ParishId  int          NOT NULL,
        Name      nvarchar(50) NOT NULL,
        IsDeleted bit          NOT NULL CONSTRAINT DF_WorshipRole_IsDeleted DEFAULT (0),
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_WorshipRole_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int          NULL,
        UpdatedAt datetime2(3) NULL,
        CONSTRAINT PK_WorshipRole PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_WorshipRole_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_WorshipRole_Name ON Parish.WorshipRole (ParishId, Name) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.WorshipTeam', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.WorshipTeam
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        ParishId    int           NOT NULL,
        ServiceId   int           NULL,
        Name        nvarchar(100) NOT NULL,
        Description nvarchar(500) NULL,
        IsDeleted   bit           NOT NULL CONSTRAINT DF_WorshipTeam_IsDeleted DEFAULT (0),
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_WorshipTeam_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_WorshipTeam PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_WorshipTeam_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_WorshipTeam_WorshipService FOREIGN KEY (ServiceId) REFERENCES Parish.WorshipService (Id)
    );
    CREATE UNIQUE INDEX UX_WorshipTeam_Name ON Parish.WorshipTeam (ParishId, ServiceId, Name) INCLUDE (Description) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.WorshipTeamMember', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.WorshipTeamMember
    (
        Id       int NOT NULL IDENTITY (1, 1),
        TeamId   int NOT NULL,
        UserId   int NOT NULL,
        RoleId   int NOT NULL,
        IsActive bit NOT NULL,
        CONSTRAINT PK_WorshipTeamMember PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_WorshipTeamMember_WorshipTeam FOREIGN KEY (TeamId) REFERENCES Parish.WorshipTeam (Id),
        CONSTRAINT FK_WorshipTeamMember_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_WorshipTeamMember_WorshipRole FOREIGN KEY (RoleId) REFERENCES Parish.WorshipRole (Id)
    );
    CREATE UNIQUE INDEX UX_WorshipTeamMember_User ON Parish.WorshipTeamMember (TeamId, UserId) INCLUDE (RoleId, IsActive);
    CREATE INDEX IX_WorshipTeamMember_RoleId ON Parish.WorshipTeamMember (RoleId) INCLUDE (TeamId);
END
GO

IF OBJECT_ID(N'Parish.WorshipServiceItem', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.WorshipServiceItem
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        ServiceId int           NOT NULL,
        Title     nvarchar(100) NOT NULL,
        Duration  nvarchar(50)  NOT NULL,
        OrderNo   smallint      NOT NULL,
        TeamId    int           NOT NULL,
        LedBy     nvarchar(100) NOT NULL,
        StatusId  tinyint       NOT NULL,
        IsDeleted bit           NOT NULL CONSTRAINT DF_WorshipServiceItem_IsDeleted DEFAULT (0),
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_WorshipServiceItem_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_WorshipServiceItem PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_WorshipServiceItem_WorshipService FOREIGN KEY (ServiceId) REFERENCES Parish.WorshipService (Id),
        CONSTRAINT FK_WorshipServiceItem_WorshipTeam FOREIGN KEY (TeamId) REFERENCES Parish.WorshipTeam (Id),
        CONSTRAINT CK_WorshipServiceItem_OrderNo CHECK (OrderNo BETWEEN 1 AND 999),
        CONSTRAINT CK_WorshipServiceItem_Status CHECK (StatusId BETWEEN 1 AND 4)
    );
    CREATE UNIQUE INDEX UX_WorshipServiceItem_OrderNo ON Parish.WorshipServiceItem (ServiceId, OrderNo) INCLUDE (Title, Duration, TeamId, LedBy, StatusId)
        WHERE IsDeleted = 0;
    CREATE INDEX IX_WorshipServiceItem_TeamId ON Parish.WorshipServiceItem (TeamId) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.WorshipServiceItemSong', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.WorshipServiceItemSong
    (
        ItemId int NOT NULL,
        SongId int NOT NULL,
        CONSTRAINT PK_WorshipServiceItemSong PRIMARY KEY CLUSTERED (ItemId, SongId),
        CONSTRAINT FK_WorshipServiceItemSong_WorshipServiceItem FOREIGN KEY (ItemId) REFERENCES Parish.WorshipServiceItem (Id),
        CONSTRAINT FK_WorshipServiceItemSong_Song FOREIGN KEY (SongId) REFERENCES Parish.Song (Id)
    );
    CREATE INDEX IX_WorshipServiceItemSong_SongId ON Parish.WorshipServiceItemSong (SongId);
END
GO

IF OBJECT_ID(N'Parish.Rehearsal', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Rehearsal
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        ServiceId     int           NOT NULL,
        ItemId        int           NOT NULL,
        Title         nvarchar(100) NOT NULL,
        RehearsalDate date          NOT NULL,
        StartsAt      time(0)       NULL,
        EndsAt        time(0)       NULL,
        StatusId      tinyint       NOT NULL,
        Description   nvarchar(500) NULL,
        IsDeleted     bit           NOT NULL CONSTRAINT DF_Rehearsal_IsDeleted DEFAULT (0),
        CreatedBy     int           NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_Rehearsal_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int           NULL,
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_Rehearsal PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Rehearsal_WorshipService FOREIGN KEY (ServiceId) REFERENCES Parish.WorshipService (Id),
        CONSTRAINT FK_Rehearsal_WorshipServiceItem FOREIGN KEY (ItemId) REFERENCES Parish.WorshipServiceItem (Id),
        CONSTRAINT CK_Rehearsal_Status CHECK (StatusId BETWEEN 1 AND 4),
        CONSTRAINT CK_Rehearsal_Times CHECK (StartsAt IS NULL OR EndsAt IS NULL OR EndsAt > StartsAt)
    );
    CREATE INDEX IX_Rehearsal_ServiceId ON Parish.Rehearsal (ServiceId, RehearsalDate, StartsAt, Id) INCLUDE (ItemId, Title, EndsAt, StatusId, Description)
        WHERE IsDeleted = 0;
    CREATE INDEX IX_Rehearsal_ItemId ON Parish.Rehearsal (ItemId) WHERE IsDeleted = 0;
END
GO

IF TYPE_ID(N'Parish.WorshipTeamMemberType') IS NULL
BEGIN
    CREATE TYPE Parish.WorshipTeamMemberType AS TABLE (UserId int NOT NULL PRIMARY KEY, RoleId int NOT NULL, IsActive bit NOT NULL);
END
GO

IF TYPE_ID(N'Parish.WorshipItemSongType') IS NULL
BEGIN
    CREATE TYPE Parish.WorshipItemSongType AS TABLE (SongId int NOT NULL PRIMARY KEY);
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_WorshipSetting_Manage
    @ActionId                 int,
    @ParishId                 int,
    @WeekdayMassStartsAt      time(0) = NULL,
    @WeekdayMassEndsAt        time(0) = NULL,
    @WeekdayRehearsalStartsAt time(0) = NULL,
    @WeekdayRehearsalEndsAt   time(0) = NULL,
    @SundayMassStartsAt       time(0) = NULL,
    @SundayMassEndsAt         time(0) = NULL,
    @SundayRehearsalStartsAt  time(0) = NULL,
    @SundayRehearsalEndsAt    time(0) = NULL,
    @SpecialMassStartsAt      time(0) = NULL,
    @SpecialMassEndsAt        time(0) = NULL,
    @SpecialRehearsalStartsAt time(0) = NULL,
    @SpecialRehearsalEndsAt   time(0) = NULL,
    @UpdatedBy                int     = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        UPDATE Parish.WorshipSetting WITH (UPDLOCK, HOLDLOCK)
        SET WeekdayMassStartsAt = @WeekdayMassStartsAt, WeekdayMassEndsAt = @WeekdayMassEndsAt,
            WeekdayRehearsalStartsAt = @WeekdayRehearsalStartsAt, WeekdayRehearsalEndsAt = @WeekdayRehearsalEndsAt,
            SundayMassStartsAt = @SundayMassStartsAt, SundayMassEndsAt = @SundayMassEndsAt,
            SundayRehearsalStartsAt = @SundayRehearsalStartsAt, SundayRehearsalEndsAt = @SundayRehearsalEndsAt,
            SpecialMassStartsAt = @SpecialMassStartsAt, SpecialMassEndsAt = @SpecialMassEndsAt,
            SpecialRehearsalStartsAt = @SpecialRehearsalStartsAt, SpecialRehearsalEndsAt = @SpecialRehearsalEndsAt,
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE ParishId = @ParishId;

        IF @@ROWCOUNT = 0
            INSERT INTO Parish.WorshipSetting (ParishId, WeekdayMassStartsAt, WeekdayMassEndsAt, WeekdayRehearsalStartsAt, WeekdayRehearsalEndsAt,
                                               SundayMassStartsAt, SundayMassEndsAt, SundayRehearsalStartsAt, SundayRehearsalEndsAt,
                                               SpecialMassStartsAt, SpecialMassEndsAt, SpecialRehearsalStartsAt, SpecialRehearsalEndsAt, CreatedBy)
            VALUES (@ParishId, @WeekdayMassStartsAt, @WeekdayMassEndsAt, @WeekdayRehearsalStartsAt, @WeekdayRehearsalEndsAt,
                    @SundayMassStartsAt, @SundayMassEndsAt, @SundayRehearsalStartsAt, @SundayRehearsalEndsAt,
                    @SpecialMassStartsAt, @SpecialMassEndsAt, @SpecialRehearsalStartsAt, @SpecialRehearsalEndsAt, @UpdatedBy);

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        SELECT ws.WeekdayMassStartsAt, ws.WeekdayMassEndsAt, ws.WeekdayRehearsalStartsAt, ws.WeekdayRehearsalEndsAt,
               ws.SundayMassStartsAt, ws.SundayMassEndsAt, ws.SundayRehearsalStartsAt, ws.SundayRehearsalEndsAt,
               ws.SpecialMassStartsAt, ws.SpecialMassEndsAt, ws.SpecialRehearsalStartsAt, ws.SpecialRehearsalEndsAt
        FROM Parish.WorshipSetting AS ws
        WHERE ws.ParishId = @ParishId;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_WorshipSetting_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_WorshipService_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int           = NULL,
    @Title          nvarchar(50)  = NULL,
    @ServiceDate    date          = NULL,
    @StartsAt       time(0)       = NULL,
    @EndsAt         time(0)       = NULL,
    @Place          nvarchar(50)  = NULL,
    @ScheduleMemo   nvarchar(max) = NULL,
    @IsTemplate     bit           = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SourceDate date;

    IF @ActionId IN (2, 3, 6, 7)
    BEGIN
        SELECT @SourceDate = ws.ServiceDate
        FROM Parish.WorshipService AS ws
        WHERE ws.Id = @Id AND ws.ParishId = @ParishId AND ws.IsDeleted = 0 AND (@ActionId <> 7 OR ws.IsTemplate = 1);

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId IN (1, 2, 6)
    BEGIN
        IF @ActionId = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.WorshipService WITH (UPDLOCK, HOLDLOCK)
                   WHERE ParishId = @ParishId AND Title = @Title AND IsDeleted = 0 AND (@ActionId <> 2 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.WorshipService WITH (UPDLOCK, HOLDLOCK)
                   WHERE ParishId = @ParishId AND ServiceDate = @ServiceDate AND StartsAt = @StartsAt AND IsDeleted = 0 AND (@ActionId <> 2 OR Id <> @Id))
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END

        IF @ActionId = 1
        BEGIN
            INSERT INTO Parish.WorshipService (ParishId, Title, ServiceDate, StartsAt, EndsAt, Place, ScheduleMemo, CreatedBy)
            VALUES (@ParishId, @Title, @ServiceDate, @StartsAt, @EndsAt, @Place, @ScheduleMemo, @CreatedBy);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        IF @ActionId = 2
        BEGIN
            UPDATE Parish.WorshipService
            SET Title = @Title, ServiceDate = @ServiceDate, StartsAt = @StartsAt, EndsAt = @EndsAt, Place = @Place, ScheduleMemo = @ScheduleMemo,
                TemplatedAt = CASE WHEN ISNULL(@IsTemplate, 0) = 0 THEN NULL WHEN IsTemplate = 1 THEN TemplatedAt ELSE SYSUTCDATETIME() END,
                IsTemplate = ISNULL(@IsTemplate, 0), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            SELECT 1 AS Result;
            RETURN;
        END

        DECLARE @NewId int;
        DECLARE @TeamMap TABLE (OldId int PRIMARY KEY, NewId int NOT NULL);
        DECLARE @ItemMap TABLE (OldId int PRIMARY KEY, NewId int NOT NULL);

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Parish.WorshipService (ParishId, Title, ServiceDate, StartsAt, EndsAt, Place, ScheduleMemo, CreatedBy)
            VALUES (@ParishId, @Title, @ServiceDate, @StartsAt, @EndsAt, @Place, @ScheduleMemo, @CreatedBy);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            MERGE Parish.WorshipTeam AS target
            USING (SELECT t.Id, t.Name, t.Description FROM Parish.WorshipTeam AS t WHERE t.ServiceId = @Id AND t.IsDeleted = 0) AS source
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (ParishId, ServiceId, Name, Description, CreatedBy) VALUES (@ParishId, @NewId, source.Name, source.Description, @CreatedBy)
            OUTPUT source.Id, inserted.Id INTO @TeamMap (OldId, NewId);

            INSERT INTO Parish.WorshipTeamMember (TeamId, UserId, RoleId, IsActive)
            SELECT tm.NewId, m.UserId, m.RoleId, m.IsActive
            FROM Parish.WorshipTeamMember AS m
                 INNER JOIN @TeamMap AS tm ON tm.OldId = m.TeamId;

            MERGE Parish.WorshipServiceItem AS target
            USING (SELECT i.Id, i.Title, i.Duration, i.OrderNo, tm.NewId AS TeamId, i.LedBy
                   FROM Parish.WorshipServiceItem AS i
                        INNER JOIN @TeamMap AS tm ON tm.OldId = i.TeamId
                   WHERE i.ServiceId = @Id AND i.IsDeleted = 0) AS source
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (ServiceId, Title, Duration, OrderNo, TeamId, LedBy, StatusId, CreatedBy)
                                  VALUES (@NewId, source.Title, source.Duration, source.OrderNo, source.TeamId, source.LedBy, 1, @CreatedBy)
            OUTPUT source.Id, inserted.Id INTO @ItemMap (OldId, NewId);

            INSERT INTO Parish.WorshipServiceItemSong (ItemId, SongId)
            SELECT im.NewId, s.SongId
            FROM Parish.WorshipServiceItemSong AS s
                 INNER JOIN @ItemMap AS im ON im.OldId = s.ItemId
                 INNER JOIN Parish.Song AS song ON song.Id = s.SongId
            WHERE song.IsDeleted = 0;

            INSERT INTO Parish.Rehearsal (ServiceId, ItemId, Title, RehearsalDate, StartsAt, EndsAt, StatusId, Description, CreatedBy)
            SELECT @NewId, im.NewId, r.Title, DATEADD(DAY, DATEDIFF(DAY, @SourceDate, @ServiceDate), r.RehearsalDate), r.StartsAt, r.EndsAt, 1, r.Description, @CreatedBy
            FROM Parish.Rehearsal AS r
                 INNER JOIN @ItemMap AS im ON im.OldId = r.ItemId
            WHERE r.ServiceId = @Id AND r.IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.WorshipService SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT ws.Id, ws.Title, ws.ServiceDate, ws.StartsAt, ws.EndsAt, ws.Place, ws.ScheduleMemo, ws.IsTemplate, ws.TemplatedAt
        FROM Parish.WorshipService AS ws
        WHERE ws.Id = @Id AND ws.ParishId = @ParishId AND ws.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @TemplatesOnly bit = ISNULL(@IsTemplate, 0);

        INSERT INTO @Page (Id)
        SELECT ws.Id
        FROM Parish.WorshipService AS ws
        WHERE ws.ParishId = @ParishId AND ws.IsDeleted = 0
          AND (@TemplatesOnly = 0 OR ws.IsTemplate = 1)
          AND (@Search IS NULL OR ws.Title LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN ws.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN ws.Title END DESC,
                 CASE WHEN @SortBy = N'templatedAt' AND @SortDescending = 0 THEN ws.TemplatedAt END ASC,
                 CASE WHEN @SortBy = N'templatedAt' AND @SortDescending = 1 THEN ws.TemplatedAt END DESC,
                 CASE WHEN @SortBy = N'serviceDate' AND @SortDescending = 0 THEN ws.ServiceDate END ASC,
                 CASE WHEN @SortBy = N'serviceDate' AND @SortDescending = 0 THEN ws.Id END ASC,
                 ws.ServiceDate DESC, ws.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT ws.Id, ws.Title, ws.ServiceDate, ws.StartsAt, ws.EndsAt, ws.Place, ws.IsTemplate, ws.TemplatedAt
        FROM @Page AS pg
             INNER JOIN Parish.WorshipService AS ws ON ws.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.WorshipService AS ws
        WHERE ws.ParishId = @ParishId AND ws.IsDeleted = 0
          AND (@TemplatesOnly = 0 OR ws.IsTemplate = 1)
          AND (@Search IS NULL OR ws.Title LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        UPDATE Parish.WorshipService SET IsTemplate = 0, TemplatedAt = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_WorshipService_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_WorshipServiceItem_Manage
    @ActionId  int,
    @ParishId  int,
    @ServiceId int                        = NULL,
    @Id        int                        = NULL,
    @Title     nvarchar(100)              = NULL,
    @Duration  nvarchar(50)               = NULL,
    @OrderNo   smallint                   = NULL,
    @TeamId    int                        = NULL,
    @LedBy     nvarchar(100)              = NULL,
    @StatusId  tinyint                    = NULL,
    @Songs     Parish.WorshipItemSongType READONLY,
    @CreatedBy int                        = NULL,
    @UpdatedBy int                        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The item's service for every action on an existing item (never the request's).
    IF @ActionId IN (2, 3, 4)
    BEGIN
        SELECT @ServiceId = i.ServiceId
        FROM Parish.WorshipServiceItem AS i
             INNER JOIN Parish.WorshipService AS ws ON ws.Id = i.ServiceId
        WHERE i.Id = @Id AND i.IsDeleted = 0 AND ws.ParishId = @ParishId AND ws.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId IN (2, 3)
                SELECT 0 AS Result;
            RETURN;
        END
    END
    ELSE IF NOT EXISTS (SELECT 1 FROM Parish.WorshipService WHERE Id = @ServiceId AND ParishId = @ParishId AND IsDeleted = 0)
    BEGIN
        IF @ActionId = 1
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.WorshipTeam WHERE Id = @TeamId AND ServiceId = @ServiceId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Songs AS s WHERE NOT EXISTS (SELECT 1 FROM Parish.Song AS song WHERE song.Id = s.SongId AND song.ParishId = @ParishId AND song.IsDeleted = 0))
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.WorshipServiceItem WITH (UPDLOCK, HOLDLOCK)
                   WHERE ServiceId = @ServiceId AND OrderNo = @OrderNo AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                INSERT INTO Parish.WorshipServiceItem (ServiceId, Title, Duration, OrderNo, TeamId, LedBy, StatusId, CreatedBy)
                VALUES (@ServiceId, @Title, @Duration, @OrderNo, @TeamId, @LedBy, @StatusId, @CreatedBy);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.WorshipServiceItem
                SET Title = @Title, Duration = @Duration, OrderNo = @OrderNo, TeamId = @TeamId, LedBy = @LedBy, StatusId = @StatusId,
                    UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                DELETE FROM Parish.WorshipServiceItemSong WHERE ItemId = @Id;
            END

            INSERT INTO Parish.WorshipServiceItemSong (ItemId, SongId) SELECT @Id, s.SongId FROM @Songs AS s;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF EXISTS (SELECT 1 FROM Parish.Rehearsal WHERE ItemId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE Parish.WorshipServiceItem SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT i.Id, i.ServiceId, i.Title, i.Duration, i.OrderNo, i.TeamId, i.LedBy, i.StatusId
        FROM Parish.WorshipServiceItem AS i
        WHERE i.Id = @Id;

        SELECT s.SongId FROM Parish.WorshipServiceItemSong AS s WHERE s.ItemId = @Id ORDER BY s.SongId;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT i.Id, i.Title, i.Duration, i.OrderNo, i.TeamId, t.Name AS TeamName, i.LedBy, i.StatusId,
               (SELECT STRING_AGG(song.Title, N', ') WITHIN GROUP (ORDER BY song.Title)
                FROM Parish.WorshipServiceItemSong AS s INNER JOIN Parish.Song AS song ON song.Id = s.SongId
                WHERE s.ItemId = i.Id AND song.IsDeleted = 0) AS Songs
        FROM Parish.WorshipServiceItem AS i
             INNER JOIN Parish.WorshipTeam AS t ON t.Id = i.TeamId
        WHERE i.ServiceId = @ServiceId AND i.IsDeleted = 0
        ORDER BY i.OrderNo;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT t.Id, t.Name FROM Parish.WorshipTeam AS t WHERE t.ParishId = @ParishId AND t.ServiceId = @ServiceId AND t.IsDeleted = 0 ORDER BY t.Name;
        SELECT song.Id, song.Title AS Name FROM Parish.Song AS song WHERE song.ParishId = @ParishId AND song.IsDeleted = 0 ORDER BY song.Title;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_WorshipServiceItem_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Rehearsal_Manage
    @ActionId      int,
    @ParishId      int,
    @ServiceId     int           = NULL,
    @Id            int           = NULL,
    @ItemId        int           = NULL,
    @Title         nvarchar(100) = NULL,
    @RehearsalDate date          = NULL,
    @StartsAt      time(0)       = NULL,
    @EndsAt        time(0)       = NULL,
    @StatusId      tinyint       = NULL,
    @Description   nvarchar(500) = NULL,
    @CreatedBy     int           = NULL,
    @UpdatedBy     int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The rehearsal's service for every action on an existing rehearsal (never the request's).
    IF @ActionId IN (2, 3, 4)
    BEGIN
        SELECT @ServiceId = r.ServiceId
        FROM Parish.Rehearsal AS r
             INNER JOIN Parish.WorshipService AS ws ON ws.Id = r.ServiceId
        WHERE r.Id = @Id AND r.IsDeleted = 0 AND ws.ParishId = @ParishId AND ws.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId IN (2, 3)
                SELECT 0 AS Result;
            RETURN;
        END
    END
    ELSE IF NOT EXISTS (SELECT 1 FROM Parish.WorshipService WHERE Id = @ServiceId AND ParishId = @ParishId AND IsDeleted = 0)
    BEGIN
        IF @ActionId = 1
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.WorshipServiceItem WHERE Id = @ItemId AND ServiceId = @ServiceId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @ActionId = 1
        BEGIN
            INSERT INTO Parish.Rehearsal (ServiceId, ItemId, Title, RehearsalDate, StartsAt, EndsAt, StatusId, Description, CreatedBy)
            VALUES (@ServiceId, @ItemId, @Title, @RehearsalDate, @StartsAt, @EndsAt, @StatusId, @Description, @CreatedBy);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END
        ELSE
        BEGIN
            UPDATE Parish.Rehearsal
            SET ItemId = @ItemId, Title = @Title, RehearsalDate = @RehearsalDate, StartsAt = @StartsAt, EndsAt = @EndsAt, StatusId = @StatusId,
                Description = @Description, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            SELECT 1 AS Result;
        END
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.Rehearsal SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT r.Id, r.ServiceId, r.ItemId, r.Title, r.RehearsalDate, r.StartsAt, r.EndsAt, r.StatusId, r.Description
        FROM Parish.Rehearsal AS r
        WHERE r.Id = @Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT r.Id, r.ItemId, i.Title AS ItemTitle, r.Title, r.RehearsalDate, r.StartsAt, r.EndsAt, r.StatusId, r.Description
        FROM Parish.Rehearsal AS r
             INNER JOIN Parish.WorshipServiceItem AS i ON i.Id = r.ItemId
        WHERE r.ServiceId = @ServiceId AND r.IsDeleted = 0
        ORDER BY r.RehearsalDate, r.StartsAt, r.Id;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT i.Id, i.OrderNo, i.Title FROM Parish.WorshipServiceItem AS i WHERE i.ServiceId = @ServiceId AND i.IsDeleted = 0 ORDER BY i.OrderNo;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Rehearsal_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_WorshipTeam_Manage
    @ActionId    int,
    @ParishId    int,
    @ServiceId   int                          = NULL,
    @Id          int                          = NULL,
    @Name        nvarchar(100)                = NULL,
    @Description nvarchar(500)                = NULL,
    @RoleId      int                          = NULL,
    @Members     Parish.WorshipTeamMemberType READONLY,
    @CreatedBy   int                          = NULL,
    @UpdatedBy   int                          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId IN (1, 5, 6, 7)
       AND (NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
            OR (@ServiceId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.WorshipService WHERE Id = @ServiceId AND ParishId = @ParishId AND IsDeleted = 0)))
    BEGIN
        IF @ActionId = 1
            SELECT 0 AS Result;
        RETURN;
    END

    -- A team is read or changed only in its own scope: the parish-level teams (@ServiceId NULL) or the teams of one live service.
    IF @ActionId IN (2, 3, 4)
       AND NOT EXISTS (SELECT 1
                       FROM Parish.WorshipTeam AS t
                            LEFT JOIN Parish.WorshipService AS ws ON ws.Id = t.ServiceId
                       WHERE t.Id = @Id AND t.ParishId = @ParishId AND t.IsDeleted = 0
                         AND ((@ServiceId IS NULL AND t.ServiceId IS NULL) OR (t.ServiceId = @ServiceId AND ws.IsDeleted = 0)))
    BEGIN
        IF @ActionId IN (2, 3)
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)
    BEGIN
        IF EXISTS (SELECT 1 FROM @Members AS m
                   WHERE NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Id = m.UserId AND u.ParishId = @ParishId AND u.IsActive = 1 AND u.IsDeleted = 0))
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Members AS m
                   WHERE NOT EXISTS (SELECT 1 FROM Parish.WorshipRole AS r WHERE r.Id = m.RoleId AND r.ParishId = @ParishId AND r.IsDeleted = 0))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.WorshipTeam WITH (UPDLOCK, HOLDLOCK)
                   WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (ServiceId = @ServiceId OR (ServiceId IS NULL AND @ServiceId IS NULL))
                     AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                INSERT INTO Parish.WorshipTeam (ParishId, ServiceId, Name, Description, CreatedBy) VALUES (@ParishId, @ServiceId, @Name, @Description, @CreatedBy);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.WorshipTeam SET Name = @Name, Description = @Description, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
                DELETE FROM Parish.WorshipTeamMember WHERE TeamId = @Id;
            END

            INSERT INTO Parish.WorshipTeamMember (TeamId, UserId, RoleId, IsActive) SELECT @Id, m.UserId, m.RoleId, m.IsActive FROM @Members AS m;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF EXISTS (SELECT 1 FROM Parish.WorshipServiceItem AS i INNER JOIN Parish.WorshipService AS ws ON ws.Id = i.ServiceId
                   WHERE i.TeamId = @Id AND i.IsDeleted = 0 AND ws.IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE Parish.WorshipTeam SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT t.Id, t.ServiceId, t.Name, t.Description FROM Parish.WorshipTeam AS t WHERE t.Id = @Id;

        SELECT m.UserId, CONCAT_WS(N' ', u.FirstName, u.LastName) AS UserName, m.RoleId, r.Name AS RoleName, m.IsActive
        FROM Parish.WorshipTeamMember AS m
             INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
             INNER JOIN Parish.WorshipRole AS r ON r.Id = m.RoleId
        WHERE m.TeamId = @Id
        ORDER BY u.FirstName, u.LastName, m.UserId;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT t.Id, t.Name, t.Description,
               (SELECT COUNT(1) FROM Parish.WorshipTeamMember AS m WHERE m.TeamId = t.Id AND m.IsActive = 1) AS ActiveCount,
               (SELECT COUNT(1) FROM Parish.WorshipTeamMember AS m WHERE m.TeamId = t.Id AND m.IsActive = 0) AS InactiveCount
        FROM Parish.WorshipTeam AS t
        WHERE t.ParishId = @ParishId AND t.IsDeleted = 0 AND (t.ServiceId = @ServiceId OR (t.ServiceId IS NULL AND @ServiceId IS NULL))
        ORDER BY t.Name;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT r.Id, r.Name FROM Parish.WorshipRole AS r WHERE r.ParishId = @ParishId AND r.IsDeleted = 0 ORDER BY r.Name;

        SELECT ro.Id, ro.Name
        FROM dbo.Role AS ro
        WHERE ro.IsDeleted = 0
          AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                      WHERE u.ParishId = @ParishId AND u.IsActive = 1 AND u.IsDeleted = 0
                        AND (u.PrimaryRoleId = ro.Id OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = ro.Id)))
        ORDER BY ro.Name;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        SELECT u.Id, CONCAT_WS(N' ', u.FirstName, u.LastName) AS Name
        FROM dbo.UserDetails AS u
        WHERE u.ParishId = @ParishId AND u.IsActive = 1 AND u.IsDeleted = 0
          AND (@RoleId IS NULL OR u.PrimaryRoleId = @RoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @RoleId))
        ORDER BY u.FirstName, u.LastName, u.Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_WorshipTeam_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_WorshipRole_Manage
    @ActionId  int,
    @ParishId  int,
    @Id        int          = NULL,
    @Name      nvarchar(50) = NULL,
    @CreatedBy int          = NULL,
    @UpdatedBy int          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.WorshipRole WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        INSERT INTO Parish.WorshipRole (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId IN (2, 3) AND NOT EXISTS (SELECT 1 FROM Parish.WorshipRole WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF EXISTS (SELECT 1 FROM Parish.WorshipRole WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        UPDATE Parish.WorshipRole SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF EXISTS (SELECT 1 FROM Parish.WorshipTeamMember AS m INNER JOIN Parish.WorshipTeam AS t ON t.Id = m.TeamId LEFT JOIN Parish.WorshipService AS ws ON ws.Id = t.ServiceId
                   WHERE m.RoleId = @Id AND t.IsDeleted = 0 AND (t.ServiceId IS NULL OR ws.IsDeleted = 0))
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE Parish.WorshipRole SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT r.Id, r.Name FROM Parish.WorshipRole AS r WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT r.Id, r.Name,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.WorshipTeamMember AS m INNER JOIN Parish.WorshipTeam AS t ON t.Id = m.TeamId
                                      LEFT JOIN Parish.WorshipService AS ws ON ws.Id = t.ServiceId
                                      WHERE m.RoleId = r.Id AND t.IsDeleted = 0 AND (t.ServiceId IS NULL OR ws.IsDeleted = 0)) THEN 1 ELSE 0 END AS bit) AS InUse
        FROM Parish.WorshipRole AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
        ORDER BY r.Name;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_WorshipRole_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Song_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int            = NULL,
    @CategoryId     int            = NULL,
    @Title          nvarchar(50)   = NULL,
    @Link           nvarchar(1000) = NULL,
    @Lyrics         nvarchar(max)  = NULL,
    @Name           nvarchar(100)  = NULL,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId IN (1, 2)
    BEGIN
        IF @ActionId = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Song WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Parish.SongCategory WHERE Id = @CategoryId AND ParishId = @ParishId)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Song WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Title = @Title AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @ActionId = 1
        BEGIN
            INSERT INTO Parish.Song (ParishId, CategoryId, Title, Link, Lyrics, CreatedBy)
            VALUES (@ParishId, @CategoryId, @Title, @Link, @Lyrics, @CreatedBy);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END
        ELSE
        BEGIN
            UPDATE Parish.Song
            SET CategoryId = @CategoryId, Title = @Title, Link = @Link, Lyrics = @Lyrics, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            SELECT 1 AS Result;
        END
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Song WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1
                   FROM Parish.WorshipServiceItemSong AS s
                        INNER JOIN Parish.WorshipServiceItem AS i ON i.Id = s.ItemId
                        INNER JOIN Parish.WorshipService AS ws ON ws.Id = i.ServiceId
                   WHERE s.SongId = @Id AND i.IsDeleted = 0 AND ws.IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE Parish.Song SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT s.Id, s.CategoryId, c.Name AS CategoryName, s.Title, s.Link, s.Lyrics
        FROM Parish.Song AS s
             INNER JOIN Parish.SongCategory AS c ON c.Id = s.CategoryId
        WHERE s.Id = @Id AND s.ParishId = @ParishId AND s.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT s.Id
        FROM Parish.Song AS s
             INNER JOIN Parish.SongCategory AS c ON c.Id = s.CategoryId
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0
          AND (@CategoryId IS NULL OR s.CategoryId = @CategoryId)
          AND (@Search IS NULL OR s.Title LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'category' AND @SortDescending = 0 THEN c.Name END ASC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 1 THEN c.Name END DESC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN s.Title END DESC,
                 s.Title ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT s.Id, s.CategoryId, c.Name AS CategoryName, s.Title, s.Link
        FROM @Page AS pg
             INNER JOIN Parish.Song AS s ON s.Id = pg.Id
             INNER JOIN Parish.SongCategory AS c ON c.Id = s.CategoryId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Song AS s
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0
          AND (@CategoryId IS NULL OR s.CategoryId = @CategoryId)
          AND (@Search IS NULL OR s.Title LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT c.Id, c.Name FROM Parish.SongCategory AS c WHERE c.ParishId = @ParishId ORDER BY c.Name;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        IF EXISTS (SELECT 1 FROM Parish.SongCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        INSERT INTO Parish.SongCategory (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Song_Manage: unknown @ActionId.', 1;
END
GO
