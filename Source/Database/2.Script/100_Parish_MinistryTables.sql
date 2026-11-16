-- Councils, associations and communities in their own tables (Doc/Migration/ParishPortal/README.md, owner decision P63 of 2026-11-14 replacing P39, rework R5 of
-- .claude/phases/Parish/PHASES.md). Until now the three kinds shared Parish.Ministry and Parish.MinistryMember (script 083); the legacy kept three table pairs and
-- the owner asked for them again. The API, its ids and the pages do not change.
--
-- Tables
--   Parish.MinistryKey         one row per council, association or community (Id IDENTITY, Kind 1 association, 2 council, 4 community): the id of a ministry, so an
--                              id names one row of one of the three tables and the meetings and activity organisers keep one foreign key (to this table).
--   Parish.MinistryMemberKey   the same for the members of the three kinds.
--   Parish.Association / Parish.Council / Parish.Community          the columns of the former Parish.Ministry without Kind (a computed constant of the table);
--                              Id from Parish.MinistryKey (foreign key on Id and Kind); the name unique per parish among the live rows.
--   Parish.AssociationMember / Parish.CouncilMember / Parish.CommunityMember   the columns of the former Parish.MinistryMember with AssociationId / CouncilId /
--                              CommunityId; Id from Parish.MinistryMemberKey; one live row per ministry, role and person.
-- Views (the readers keep one shape; startup filters on the constant Kind read only the table of the kind asked)
--   Parish.vw_Ministry          the three ministry tables with their Kind.
--   Parish.vw_MinistryMember    the three member tables with MinistryId and Kind.
-- Foreign keys moved: FK_Meeting_MinistryKey (Parish.Meeting.MinistryId), FK_ActivityOrganizer_MinistryKey, FK_ActivityOrganizer_MinistryMemberKey,
--   FK_MeetingActionItem_MinistryMemberKey replace the keys to the dropped tables.
-- Procedures (new versions, same ActionIds, parameters and result shapes): Parish.usp_Ministry_Manage and Parish.usp_MinistryMember_Manage (first versions in
--   083) write to the table of @Kind and read the views; Parish.usp_Activity_Manage (085), Parish.usp_Meeting_Manage (086), Parish.usp_MyMinistry_Get (087) and
--   Parish.usp_Announcement_Manage (097) read the views instead of the dropped tables (their text is otherwise unchanged).
-- The former tables are dropped only while they hold no row (they held none on Development); with rows the script stops and the rows must be moved first.
-- Order: runs after 083 to 087 and 097; a re-run of one of those scripts restores its own procedure version and must be followed by this script (083 would also
--   re-create the empty former tables, which a re-run of this script drops again).
-- Depends on: 083 to 087, 092, 097. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_{Table}_Name and IX_{Table}_List on the three ministry tables, UX_{Table}_Live and IX_{Table}_{Parent}Id on the three member tables (the keys of
--   083 per table).
-- Plan check (2026-11-14, 100,000 councils of one parish with 300,000 members inserted and rolled back, check_100; the 083 figures in brackets): page 1 by name
--   3 reads plus 90 for the directors and the counts of the ten rows (and 40 on the empty tables of the two other kinds through the view) and 578 for the total
--   count (3 + 90 + 590), 1.8 s with the first compile; a prefix search 3 reads; page 2,500 by the establishment date 958 + 90 + 578 (958 + 90 + 590), 253 ms;
--   the associations of the same parish read only Parish.Association (2 reads): the constant Kind of each view branch keeps the other tables out of the plan.
-- Row checks (check_100): one row per kind with the same name in the three kinds, a duplicate name refused (-99), a council member, the council id refused as an
--   association (0), an update by kind, the delete of a council with its members leaving the association untouched.

-- The row counts are read from sys.partitions, so the batch does not name a table that a previous run dropped.
IF EXISTS (SELECT 1 FROM sys.partitions WHERE object_id IN (OBJECT_ID(N'Parish.Ministry', N'U'), OBJECT_ID(N'Parish.MinistryMember', N'U')) AND index_id IN (0, 1) AND rows > 0)
    THROW 50001, N'100_Parish_MinistryTables: Parish.Ministry or Parish.MinistryMember holds rows; move them to the tables of their kind before running this script.', 1;
GO

IF OBJECT_ID(N'Parish.MinistryKey', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MinistryKey
    (
        Id   int     IDENTITY (1, 1) NOT NULL,
        Kind tinyint NOT NULL,
        CONSTRAINT PK_MinistryKey PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UX_MinistryKey_Id_Kind UNIQUE (Id, Kind),
        CONSTRAINT CK_MinistryKey_Kind CHECK (Kind IN (1, 2, 4))
    );
END

IF OBJECT_ID(N'Parish.MinistryMemberKey', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MinistryMemberKey
    (
        Id   int     IDENTITY (1, 1) NOT NULL,
        Kind tinyint NOT NULL,
        CONSTRAINT PK_MinistryMemberKey PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UX_MinistryMemberKey_Id_Kind UNIQUE (Id, Kind),
        CONSTRAINT CK_MinistryMemberKey_Kind CHECK (Kind IN (1, 2, 4))
    );
END
GO

IF OBJECT_ID(N'Parish.Association', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Association
    (
        Id            int           NOT NULL,
        Kind          AS CAST(1 AS tinyint) PERSISTED,
        ParishId      int           NOT NULL,
        Name          nvarchar(100) NOT NULL,
        EstablishedOn date          NOT NULL,
        IsActive      bit           NOT NULL CONSTRAINT DF_Association_IsActive DEFAULT (1),
        Vision        nvarchar(500) NULL,
        Mission       nvarchar(500) NULL,
        Description   nvarchar(500) NULL,
        IsDeleted     bit           NOT NULL CONSTRAINT DF_Association_IsDeleted DEFAULT (0),
        CreatedBy     int           NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_Association_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int           NULL,
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_Association PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Association_MinistryKey FOREIGN KEY (Id, Kind) REFERENCES Parish.MinistryKey (Id, Kind),
        CONSTRAINT FK_Association_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_Association_Name ON Parish.Association (ParishId, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_Association_List ON Parish.Association (ParishId, Name) INCLUDE (EstablishedOn, IsActive) WHERE IsDeleted = 0;
END

IF OBJECT_ID(N'Parish.Council', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Council
    (
        Id            int           NOT NULL,
        Kind          AS CAST(2 AS tinyint) PERSISTED,
        ParishId      int           NOT NULL,
        Name          nvarchar(100) NOT NULL,
        EstablishedOn date          NOT NULL,
        IsActive      bit           NOT NULL CONSTRAINT DF_Council_IsActive DEFAULT (1),
        Vision        nvarchar(500) NULL,
        Mission       nvarchar(500) NULL,
        Description   nvarchar(500) NULL,
        IsDeleted     bit           NOT NULL CONSTRAINT DF_Council_IsDeleted DEFAULT (0),
        CreatedBy     int           NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_Council_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int           NULL,
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_Council PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Council_MinistryKey FOREIGN KEY (Id, Kind) REFERENCES Parish.MinistryKey (Id, Kind),
        CONSTRAINT FK_Council_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_Council_Name ON Parish.Council (ParishId, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_Council_List ON Parish.Council (ParishId, Name) INCLUDE (EstablishedOn, IsActive) WHERE IsDeleted = 0;
END

IF OBJECT_ID(N'Parish.Community', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Community
    (
        Id            int           NOT NULL,
        Kind          AS CAST(4 AS tinyint) PERSISTED,
        ParishId      int           NOT NULL,
        Name          nvarchar(100) NOT NULL,
        EstablishedOn date          NOT NULL,
        IsActive      bit           NOT NULL CONSTRAINT DF_Community_IsActive DEFAULT (1),
        Vision        nvarchar(500) NULL,
        Mission       nvarchar(500) NULL,
        Description   nvarchar(500) NULL,
        IsDeleted     bit           NOT NULL CONSTRAINT DF_Community_IsDeleted DEFAULT (0),
        CreatedBy     int           NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_Community_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int           NULL,
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_Community PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Community_MinistryKey FOREIGN KEY (Id, Kind) REFERENCES Parish.MinistryKey (Id, Kind),
        CONSTRAINT FK_Community_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_Community_Name ON Parish.Community (ParishId, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_Community_List ON Parish.Community (ParishId, Name) INCLUDE (EstablishedOn, IsActive) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.AssociationMember', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.AssociationMember
    (
        Id                int          NOT NULL,
        Kind              AS CAST(1 AS tinyint) PERSISTED,
        AssociationId     int          NOT NULL,
        PersonType        int          NOT NULL,
        MemberId          int          NULL,
        UserId            int          NULL,
        ReligiousPersonId int          NULL,
        PersonId          AS COALESCE(MemberId, UserId, ReligiousPersonId) PERSISTED,
        ManagementRoleId  int          NOT NULL,
        DateFrom          date         NOT NULL,
        DateTo            date         NULL,
        Status            tinyint      NOT NULL CONSTRAINT DF_AssociationMember_Status DEFAULT (1),
        IsDeleted         bit          NOT NULL CONSTRAINT DF_AssociationMember_IsDeleted DEFAULT (0),
        CreatedBy         int          NULL,
        CreatedAt         datetime2(3) NOT NULL CONSTRAINT DF_AssociationMember_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int          NULL,
        UpdatedAt         datetime2(3) NULL,
        CONSTRAINT PK_AssociationMember PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_AssociationMember_MinistryMemberKey FOREIGN KEY (Id, Kind) REFERENCES Parish.MinistryMemberKey (Id, Kind),
        CONSTRAINT FK_AssociationMember_Association FOREIGN KEY (AssociationId) REFERENCES Parish.Association (Id),
        CONSTRAINT FK_AssociationMember_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT FK_AssociationMember_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_AssociationMember_ReligiousPerson FOREIGN KEY (ReligiousPersonId) REFERENCES dbo.ReligiousPerson (Id),
        CONSTRAINT FK_AssociationMember_ManagementRole FOREIGN KEY (ManagementRoleId) REFERENCES dbo.ManagementRole (Id),
        CONSTRAINT CK_AssociationMember_Person CHECK ((PersonType = 10 AND MemberId IS NOT NULL AND UserId IS NULL AND ReligiousPersonId IS NULL)
                                                   OR (PersonType = 6 AND UserId IS NOT NULL AND MemberId IS NULL AND ReligiousPersonId IS NULL)
                                                   OR (PersonType IN (8, 9) AND ReligiousPersonId IS NOT NULL AND MemberId IS NULL AND UserId IS NULL)),
        CONSTRAINT CK_AssociationMember_Status CHECK (Status IN (1, 2, 3)),
        CONSTRAINT CK_AssociationMember_Exit CHECK ((Status = 3 AND DateTo IS NOT NULL AND DateTo >= DateFrom) OR (Status <> 3 AND DateTo IS NULL))
    );
    CREATE UNIQUE INDEX UX_AssociationMember_Live ON Parish.AssociationMember (AssociationId, ManagementRoleId, PersonType, PersonId) WHERE IsDeleted = 0;
    CREATE INDEX IX_AssociationMember_AssociationId ON Parish.AssociationMember (AssociationId)
        INCLUDE (PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status) WHERE IsDeleted = 0;
END

IF OBJECT_ID(N'Parish.CouncilMember', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.CouncilMember
    (
        Id                int          NOT NULL,
        Kind              AS CAST(2 AS tinyint) PERSISTED,
        CouncilId         int          NOT NULL,
        PersonType        int          NOT NULL,
        MemberId          int          NULL,
        UserId            int          NULL,
        ReligiousPersonId int          NULL,
        PersonId          AS COALESCE(MemberId, UserId, ReligiousPersonId) PERSISTED,
        ManagementRoleId  int          NOT NULL,
        DateFrom          date         NOT NULL,
        DateTo            date         NULL,
        Status            tinyint      NOT NULL CONSTRAINT DF_CouncilMember_Status DEFAULT (1),
        IsDeleted         bit          NOT NULL CONSTRAINT DF_CouncilMember_IsDeleted DEFAULT (0),
        CreatedBy         int          NULL,
        CreatedAt         datetime2(3) NOT NULL CONSTRAINT DF_CouncilMember_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int          NULL,
        UpdatedAt         datetime2(3) NULL,
        CONSTRAINT PK_CouncilMember PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CouncilMember_MinistryMemberKey FOREIGN KEY (Id, Kind) REFERENCES Parish.MinistryMemberKey (Id, Kind),
        CONSTRAINT FK_CouncilMember_Council FOREIGN KEY (CouncilId) REFERENCES Parish.Council (Id),
        CONSTRAINT FK_CouncilMember_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT FK_CouncilMember_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_CouncilMember_ReligiousPerson FOREIGN KEY (ReligiousPersonId) REFERENCES dbo.ReligiousPerson (Id),
        CONSTRAINT FK_CouncilMember_ManagementRole FOREIGN KEY (ManagementRoleId) REFERENCES dbo.ManagementRole (Id),
        CONSTRAINT CK_CouncilMember_Person CHECK ((PersonType = 10 AND MemberId IS NOT NULL AND UserId IS NULL AND ReligiousPersonId IS NULL)
                                               OR (PersonType = 6 AND UserId IS NOT NULL AND MemberId IS NULL AND ReligiousPersonId IS NULL)
                                               OR (PersonType IN (8, 9) AND ReligiousPersonId IS NOT NULL AND MemberId IS NULL AND UserId IS NULL)),
        CONSTRAINT CK_CouncilMember_Status CHECK (Status IN (1, 2, 3)),
        CONSTRAINT CK_CouncilMember_Exit CHECK ((Status = 3 AND DateTo IS NOT NULL AND DateTo >= DateFrom) OR (Status <> 3 AND DateTo IS NULL))
    );
    CREATE UNIQUE INDEX UX_CouncilMember_Live ON Parish.CouncilMember (CouncilId, ManagementRoleId, PersonType, PersonId) WHERE IsDeleted = 0;
    CREATE INDEX IX_CouncilMember_CouncilId ON Parish.CouncilMember (CouncilId)
        INCLUDE (PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status) WHERE IsDeleted = 0;
END

IF OBJECT_ID(N'Parish.CommunityMember', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.CommunityMember
    (
        Id                int          NOT NULL,
        Kind              AS CAST(4 AS tinyint) PERSISTED,
        CommunityId       int          NOT NULL,
        PersonType        int          NOT NULL,
        MemberId          int          NULL,
        UserId            int          NULL,
        ReligiousPersonId int          NULL,
        PersonId          AS COALESCE(MemberId, UserId, ReligiousPersonId) PERSISTED,
        ManagementRoleId  int          NOT NULL,
        DateFrom          date         NOT NULL,
        DateTo            date         NULL,
        Status            tinyint      NOT NULL CONSTRAINT DF_CommunityMember_Status DEFAULT (1),
        IsDeleted         bit          NOT NULL CONSTRAINT DF_CommunityMember_IsDeleted DEFAULT (0),
        CreatedBy         int          NULL,
        CreatedAt         datetime2(3) NOT NULL CONSTRAINT DF_CommunityMember_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int          NULL,
        UpdatedAt         datetime2(3) NULL,
        CONSTRAINT PK_CommunityMember PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CommunityMember_MinistryMemberKey FOREIGN KEY (Id, Kind) REFERENCES Parish.MinistryMemberKey (Id, Kind),
        CONSTRAINT FK_CommunityMember_Community FOREIGN KEY (CommunityId) REFERENCES Parish.Community (Id),
        CONSTRAINT FK_CommunityMember_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT FK_CommunityMember_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_CommunityMember_ReligiousPerson FOREIGN KEY (ReligiousPersonId) REFERENCES dbo.ReligiousPerson (Id),
        CONSTRAINT FK_CommunityMember_ManagementRole FOREIGN KEY (ManagementRoleId) REFERENCES dbo.ManagementRole (Id),
        CONSTRAINT CK_CommunityMember_Person CHECK ((PersonType = 10 AND MemberId IS NOT NULL AND UserId IS NULL AND ReligiousPersonId IS NULL)
                                                 OR (PersonType = 6 AND UserId IS NOT NULL AND MemberId IS NULL AND ReligiousPersonId IS NULL)
                                                 OR (PersonType IN (8, 9) AND ReligiousPersonId IS NOT NULL AND MemberId IS NULL AND UserId IS NULL)),
        CONSTRAINT CK_CommunityMember_Status CHECK (Status IN (1, 2, 3)),
        CONSTRAINT CK_CommunityMember_Exit CHECK ((Status = 3 AND DateTo IS NOT NULL AND DateTo >= DateFrom) OR (Status <> 3 AND DateTo IS NULL))
    );
    CREATE UNIQUE INDEX UX_CommunityMember_Live ON Parish.CommunityMember (CommunityId, ManagementRoleId, PersonType, PersonId) WHERE IsDeleted = 0;
    CREATE INDEX IX_CommunityMember_CommunityId ON Parish.CommunityMember (CommunityId)
        INCLUDE (PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status) WHERE IsDeleted = 0;
END
GO

-- The index of 087 (IX_MinistryMember_Person) on each member table: the caller's membership rows for My Ministries, the announcements and the organisers.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AssociationMember_Person' AND object_id = OBJECT_ID(N'Parish.AssociationMember'))
    CREATE INDEX IX_AssociationMember_Person ON Parish.AssociationMember (PersonType, PersonId) INCLUDE (AssociationId, ManagementRoleId, Status) WHERE IsDeleted = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CouncilMember_Person' AND object_id = OBJECT_ID(N'Parish.CouncilMember'))
    CREATE INDEX IX_CouncilMember_Person ON Parish.CouncilMember (PersonType, PersonId) INCLUDE (CouncilId, ManagementRoleId, Status) WHERE IsDeleted = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CommunityMember_Person' AND object_id = OBJECT_ID(N'Parish.CommunityMember'))
    CREATE INDEX IX_CommunityMember_Person ON Parish.CommunityMember (PersonType, PersonId) INCLUDE (CommunityId, ManagementRoleId, Status) WHERE IsDeleted = 0;
GO

-- The keys of the dependants move to the key tables; then the former tables go (empty, checked above).
IF OBJECT_ID(N'Parish.FK_Meeting_Ministry', N'F') IS NOT NULL ALTER TABLE Parish.Meeting DROP CONSTRAINT FK_Meeting_Ministry;
IF OBJECT_ID(N'Parish.FK_ActivityOrganizer_Ministry', N'F') IS NOT NULL ALTER TABLE Parish.ActivityOrganizer DROP CONSTRAINT FK_ActivityOrganizer_Ministry;
IF OBJECT_ID(N'Parish.FK_ActivityOrganizer_MinistryMember', N'F') IS NOT NULL ALTER TABLE Parish.ActivityOrganizer DROP CONSTRAINT FK_ActivityOrganizer_MinistryMember;
IF OBJECT_ID(N'Parish.FK_MeetingActionItem_MinistryMember', N'F') IS NOT NULL ALTER TABLE Parish.MeetingActionItem DROP CONSTRAINT FK_MeetingActionItem_MinistryMember;
IF OBJECT_ID(N'Parish.MinistryMember', N'U') IS NOT NULL DROP TABLE Parish.MinistryMember;
IF OBJECT_ID(N'Parish.Ministry', N'U') IS NOT NULL DROP TABLE Parish.Ministry;

IF OBJECT_ID(N'Parish.FK_Meeting_MinistryKey', N'F') IS NULL
    ALTER TABLE Parish.Meeting ADD CONSTRAINT FK_Meeting_MinistryKey FOREIGN KEY (MinistryId) REFERENCES Parish.MinistryKey (Id);
IF OBJECT_ID(N'Parish.FK_ActivityOrganizer_MinistryKey', N'F') IS NULL
    ALTER TABLE Parish.ActivityOrganizer ADD CONSTRAINT FK_ActivityOrganizer_MinistryKey FOREIGN KEY (MinistryId) REFERENCES Parish.MinistryKey (Id);
IF OBJECT_ID(N'Parish.FK_ActivityOrganizer_MinistryMemberKey', N'F') IS NULL
    ALTER TABLE Parish.ActivityOrganizer ADD CONSTRAINT FK_ActivityOrganizer_MinistryMemberKey FOREIGN KEY (MinistryMemberId) REFERENCES Parish.MinistryMemberKey (Id);
IF OBJECT_ID(N'Parish.FK_MeetingActionItem_MinistryMemberKey', N'F') IS NULL
    ALTER TABLE Parish.MeetingActionItem ADD CONSTRAINT FK_MeetingActionItem_MinistryMemberKey FOREIGN KEY (ResponsibleMinistryMemberId) REFERENCES Parish.MinistryMemberKey (Id);
GO

CREATE OR ALTER VIEW Parish.vw_Ministry
AS
SELECT a.Id, a.ParishId, a.Kind, a.Name, a.EstablishedOn, a.IsActive, a.Vision, a.Mission, a.Description, a.IsDeleted, a.CreatedBy, a.CreatedAt, a.UpdatedBy, a.UpdatedAt
FROM Parish.Association AS a
UNION ALL
SELECT c.Id, c.ParishId, c.Kind, c.Name, c.EstablishedOn, c.IsActive, c.Vision, c.Mission, c.Description, c.IsDeleted, c.CreatedBy, c.CreatedAt, c.UpdatedBy, c.UpdatedAt
FROM Parish.Council AS c
UNION ALL
SELECT m.Id, m.ParishId, m.Kind, m.Name, m.EstablishedOn, m.IsActive, m.Vision, m.Mission, m.Description, m.IsDeleted, m.CreatedBy, m.CreatedAt, m.UpdatedBy, m.UpdatedAt
FROM Parish.Community AS m;
GO

CREATE OR ALTER VIEW Parish.vw_MinistryMember
AS
SELECT a.Id, a.AssociationId AS MinistryId, a.Kind, a.PersonType, a.MemberId, a.UserId, a.ReligiousPersonId, a.PersonId, a.ManagementRoleId, a.DateFrom, a.DateTo,
       a.Status, a.IsDeleted, a.CreatedBy, a.CreatedAt, a.UpdatedBy, a.UpdatedAt
FROM Parish.AssociationMember AS a
UNION ALL
SELECT c.Id, c.CouncilId, c.Kind, c.PersonType, c.MemberId, c.UserId, c.ReligiousPersonId, c.PersonId, c.ManagementRoleId, c.DateFrom, c.DateTo,
       c.Status, c.IsDeleted, c.CreatedBy, c.CreatedAt, c.UpdatedBy, c.UpdatedAt
FROM Parish.CouncilMember AS c
UNION ALL
SELECT m.Id, m.CommunityId, m.Kind, m.PersonType, m.MemberId, m.UserId, m.ReligiousPersonId, m.PersonId, m.ManagementRoleId, m.DateFrom, m.DateTo,
       m.Status, m.IsDeleted, m.CreatedBy, m.CreatedAt, m.UpdatedBy, m.UpdatedAt
FROM Parish.CommunityMember AS m;
GO

CREATE OR ALTER PROCEDURE Parish.usp_Ministry_Manage
    @ActionId       int,
    @ParishId       int,
    @Kind           tinyint,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @EstablishedOn  date          = NULL,
    @IsActive       bit           = 1,
    @Vision         nvarchar(500) = NULL,
    @Mission        nvarchar(500) = NULL,
    @Description    nvarchar(500) = NULL,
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

    DECLARE @DirectorRoleId int = 1;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.vw_Ministry WHERE Id = @Id AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.vw_Ministry WHERE ParishId = @ParishId AND Kind = @Kind AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @NewId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The id comes from the key table of the three kinds, so a ministry id names one council, association or community.
            INSERT INTO Parish.MinistryKey (Kind) VALUES (@Kind);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            IF @Kind = 1
                INSERT INTO Parish.Association (Id, ParishId, Name, EstablishedOn, IsActive, Vision, Mission, Description, CreatedBy)
                VALUES (@NewId, @ParishId, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, @CreatedBy);
            ELSE IF @Kind = 2
                INSERT INTO Parish.Council (Id, ParishId, Name, EstablishedOn, IsActive, Vision, Mission, Description, CreatedBy)
                VALUES (@NewId, @ParishId, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, @CreatedBy);
            ELSE
                INSERT INTO Parish.Community (Id, ParishId, Name, EstablishedOn, IsActive, Vision, Mission, Description, CreatedBy)
                VALUES (@NewId, @ParishId, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, @CreatedBy);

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

    IF @ActionId = 2
    BEGIN
        DECLARE @Updated int = 0;
        IF @Kind = 1
        BEGIN
            UPDATE Parish.Association
            SET Name = @Name, EstablishedOn = @EstablishedOn, IsActive = @IsActive, Vision = @Vision, Mission = @Mission, Description = @Description,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            SET @Updated = @@ROWCOUNT;
        END
        ELSE IF @Kind = 2
        BEGIN
            UPDATE Parish.Council
            SET Name = @Name, EstablishedOn = @EstablishedOn, IsActive = @IsActive, Vision = @Vision, Mission = @Mission, Description = @Description,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            SET @Updated = @@ROWCOUNT;
        END
        ELSE IF @Kind = 4
        BEGIN
            UPDATE Parish.Community
            SET Name = @Name, EstablishedOn = @EstablishedOn, IsActive = @IsActive, Vision = @Vision, Mission = @Mission, Description = @Description,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            SET @Updated = @@ROWCOUNT;
        END

        SELECT @Updated AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.vw_Ministry WHERE Id = @Id AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @Kind = 1
            BEGIN
                UPDATE Parish.AssociationMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE AssociationId = @Id AND IsDeleted = 0;
                UPDATE Parish.Association SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            END
            ELSE IF @Kind = 2
            BEGIN
                UPDATE Parish.CouncilMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE CouncilId = @Id AND IsDeleted = 0;
                UPDATE Parish.Council SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            END
            ELSE
            BEGIN
                UPDATE Parish.CommunityMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE CommunityId = @Id AND IsDeleted = 0;
                UPDATE Parish.Community SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            END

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

    IF @ActionId = 4
    BEGIN
        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive, g.Vision, g.Mission, g.Description,
               (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
        FROM Parish.vw_Ministry AS g
        WHERE g.Id = @Id AND g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT g.Id
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0
          AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN g.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN g.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 g.Name ASC,
                 g.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive,
               (SELECT STRING_AGG(COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName), N'; ')
                FROM Parish.vw_MinistryMember AS m
                     LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = @DirectorRoleId) AS DirectorNames,
               (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS m WHERE m.MinistryId = g.Id AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
        FROM @Page AS pg
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0
          AND (@Search IS NULL OR g.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT Id, Name FROM dbo.ManagementRole WHERE IsActive = 1 ORDER BY SortOrder, Id;
        SELECT r.Id, r.Name FROM dbo.Role AS r WHERE r.Id IN (6, 8, 9, 10) ORDER BY CASE r.Id WHEN 10 THEN 1 WHEN 6 THEN 2 WHEN 8 THEN 3 ELSE 4 END;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Ministry_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_MinistryMember_Manage
    @ActionId         int,
    @ParishId         int,
    @Kind             tinyint,
    @MinistryId       int     = NULL,
    @Id               int     = NULL,
    @PersonType       int     = NULL,
    @PersonId         int     = NULL,
    @ManagementRoleId int     = NULL,
    @DateFrom         date    = NULL,
    @DateTo           date    = NULL,
    @Status           tinyint = 1,
    @CreatedBy        int     = NULL,
    @UpdatedBy        int     = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0);

    IF @ActionId = 2 OR @ActionId = 3 OR @ActionId = 4
    BEGIN
        -- The row must belong to a live ministry of the parish and the kind; its ministry is taken from the row, never from the request.
        SELECT @MinistryId = m.MinistryId
        FROM Parish.vw_MinistryMember AS m
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId
        WHERE m.Id = @Id AND m.IsDeleted = 0 AND g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId <> 4
                SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2 OR @ActionId = 3
    BEGIN
        DECLARE @EstablishedOn date, @MinistryActive bit;
        SELECT @EstablishedOn = EstablishedOn, @MinistryActive = IsActive
        FROM Parish.vw_Ministry
        WHERE Id = @MinistryId AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MinistryActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT (   (@PersonType = 10 AND EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @PersonId AND ParishId = @ParishId AND IsDeleted = 0 AND IsArchived = 0))
                OR (@PersonType IN (8, 9) AND EXISTS (SELECT 1 FROM dbo.ReligiousPerson WHERE Id = @PersonId AND RoleId = @PersonType AND ParishId = @ParishId AND IsDeleted = 0))
                OR (@PersonType = 6 AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                                                WHERE u.Id = @PersonId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                                  AND (u.PrimaryRoleId = 6 OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = 6)))))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.ManagementRole WHERE Id = @ManagementRoleId AND IsActive = 1)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @DateFrom < @EstablishedOn
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF @DateTo IS NOT NULL AND @DateTo < @DateFrom
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF (@Status = 3 AND @DateTo IS NULL) OR (@Status <> 3 AND @DateTo IS NOT NULL) OR @Status NOT IN (1, 2, 3)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.vw_MinistryMember
                   WHERE MinistryId = @MinistryId AND ManagementRoleId = @ManagementRoleId AND PersonType = @PersonType AND PersonId = @PersonId AND IsDeleted = 0
                     AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @NewMemberId int;
        DECLARE @Member int = CASE WHEN @PersonType = 10 THEN @PersonId END, @User int = CASE WHEN @PersonType = 6 THEN @PersonId END,
                @Religious int = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END;
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The id comes from the key table of the three member tables, so a ministry member id names one row.
            INSERT INTO Parish.MinistryMemberKey (Kind) VALUES (@Kind);
            SET @NewMemberId = CAST(SCOPE_IDENTITY() AS int);

            IF @Kind = 1
                INSERT INTO Parish.AssociationMember (Id, AssociationId, PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
                VALUES (@NewMemberId, @MinistryId, @PersonType, @Member, @User, @Religious, @ManagementRoleId, @DateFrom, @DateTo, @Status, @CreatedBy);
            ELSE IF @Kind = 2
                INSERT INTO Parish.CouncilMember (Id, CouncilId, PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
                VALUES (@NewMemberId, @MinistryId, @PersonType, @Member, @User, @Religious, @ManagementRoleId, @DateFrom, @DateTo, @Status, @CreatedBy);
            ELSE
                INSERT INTO Parish.CommunityMember (Id, CommunityId, PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
                VALUES (@NewMemberId, @MinistryId, @PersonType, @Member, @User, @Religious, @ManagementRoleId, @DateFrom, @DateTo, @Status, @CreatedBy);

            COMMIT TRANSACTION;
            SELECT @NewMemberId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @Changed int = 0;
        IF @Kind = 1
        BEGIN
            UPDATE Parish.AssociationMember
            SET PersonType = @PersonType, MemberId = CASE WHEN @PersonType = 10 THEN @PersonId END, UserId = CASE WHEN @PersonType = 6 THEN @PersonId END,
                ReligiousPersonId = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END, ManagementRoleId = @ManagementRoleId, DateFrom = @DateFrom, DateTo = @DateTo,
                Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND IsDeleted = 0;
            SET @Changed = @@ROWCOUNT;
        END
        ELSE IF @Kind = 2
        BEGIN
            UPDATE Parish.CouncilMember
            SET PersonType = @PersonType, MemberId = CASE WHEN @PersonType = 10 THEN @PersonId END, UserId = CASE WHEN @PersonType = 6 THEN @PersonId END,
                ReligiousPersonId = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END, ManagementRoleId = @ManagementRoleId, DateFrom = @DateFrom, DateTo = @DateTo,
                Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND IsDeleted = 0;
            SET @Changed = @@ROWCOUNT;
        END
        ELSE IF @Kind = 4
        BEGIN
            UPDATE Parish.CommunityMember
            SET PersonType = @PersonType, MemberId = CASE WHEN @PersonType = 10 THEN @PersonId END, UserId = CASE WHEN @PersonType = 6 THEN @PersonId END,
                ReligiousPersonId = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END, ManagementRoleId = @ManagementRoleId, DateFrom = @DateFrom, DateTo = @DateTo,
                Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND IsDeleted = 0;
            SET @Changed = @@ROWCOUNT;
        END

        SELECT @Changed AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DECLARE @Removed int = 0;
        IF @Kind = 1
        BEGIN
            UPDATE Parish.AssociationMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
            SET @Removed = @@ROWCOUNT;
        END
        ELSE IF @Kind = 2
        BEGIN
            UPDATE Parish.CouncilMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
            SET @Removed = @@ROWCOUNT;
        END
        ELSE IF @Kind = 4
        BEGIN
            UPDATE Parish.CommunityMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
            SET @Removed = @@ROWCOUNT;
        END

        SELECT @Removed AS Result;
        RETURN;
    END

    IF @ActionId = 4 OR @ActionId = 5
    BEGIN
        IF @ActionId = 5 AND NOT EXISTS (SELECT 1 FROM Parish.vw_Ministry WHERE Id = @MinistryId AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0)
            RETURN;

        SELECT m.Id, m.MinistryId, m.PersonType, r.Name AS PersonTypeName, m.PersonId,
               COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS PersonName,
               m.ManagementRoleId, mr.Name AS ManagementRoleName, m.DateFrom, m.DateTo, m.Status
        FROM Parish.vw_MinistryMember AS m
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             INNER JOIN dbo.Role AS r ON r.Id = m.PersonType
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE m.IsDeleted = 0
          AND ((@ActionId = 4 AND m.Id = @Id) OR (@ActionId = 5 AND m.MinistryId = @MinistryId))
        ORDER BY CASE m.Status WHEN 1 THEN 1 WHEN 2 THEN 2 ELSE 3 END, mr.SortOrder, PersonName, m.Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_MinistryMember_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Activity_Manage
    @ActionId             int,
    @ParishId             int,
    @ParentKind           tinyint,
    @ParentId             int             = NULL,
    @Id                   int             = NULL,
    @Title                nvarchar(100)   = NULL,
    @StartsAt             datetime2(0)    = NULL,
    @Status               tinyint         = NULL,
    @Scope                nvarchar(2000)  = NULL,
    @SponsoredBy          nvarchar(50)    = NULL,
    @ParticipantsMen      smallint        = NULL,
    @ParticipantsWomen    smallint        = NULL,
    @ParticipantsChildren smallint        = NULL,
    @Expenses             decimal(16, 2)  = NULL,
    @Results              nvarchar(2000)  = NULL,
    @Organizers           Parish.IdType   READONLY,
    @FromDate             date            = NULL,
    @ToDate               date            = NULL,
    @CreatedBy            int             = NULL,
    @UpdatedBy            int             = NULL,
    @PageNumber           int             = 1,
    @PageSize             int             = 10,
    @Search               nvarchar(100)   = NULL,
    @SortBy               nvarchar(50)    = NULL,
    @SortDescending       bit             = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Church tinyint = 0, @BaseCommunityKind tinyint = 5, @ProgramKind tinyint = 6, @ActiveMember tinyint = 1;

    IF @ActionId = 7
    BEGIN
        SELECT a.Id, a.ParentKind, a.ParentId,
               CASE a.ParentKind WHEN 0 THEN p.Name WHEN 5 THEN b.Name WHEN 6 THEN g.Name ELSE m.Name END AS ParentName,
               a.Title, a.StartsAt, a.Status
        FROM Parish.Activity AS a
             INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId
             LEFT JOIN Parish.vw_Ministry AS m ON a.ParentKind IN (1, 2, 4) AND m.Id = a.ParentId AND m.IsDeleted = 0
             LEFT JOIN Parish.BaseCommunity AS b ON a.ParentKind = 5 AND b.Id = a.ParentId AND b.IsDeleted = 0
             LEFT JOIN Parish.ParishProgram AS g ON a.ParentKind = 6 AND g.Id = a.ParentId AND g.IsDeleted = 0
        WHERE a.ParishId = @ParishId AND a.IsDeleted = 0
          AND a.StartsAt >= CAST(@FromDate AS datetime2(0)) AND a.StartsAt < DATEADD(DAY, 1, CAST(@ToDate AS datetime2(0)))
          AND (a.ParentKind = 0 OR m.Id IS NOT NULL OR b.Id IS NOT NULL OR g.Id IS NOT NULL)
        ORDER BY a.StartsAt, a.Id;
        RETURN;
    END

    -- The row's parent for an update, a delete and a get (never the request's).
    IF @ActionId IN (2, 3, 4)
    BEGIN
        SELECT @ParentId = ParentId FROM Parish.Activity WHERE Id = @Id AND ParishId = @ParishId AND ParentKind = @ParentKind AND IsDeleted = 0;
        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId <> 4
                SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ParentKind = @Church
        SET @ParentId = NULL;

    -- The parent: its name, establishment date and status; NULL name when it is not a live one of the parish and kind.
    DECLARE @ParentName nvarchar(200), @ParentEstablishedOn date, @ParentActive bit;
    IF @ParentKind = @Church
        SELECT @ParentName = Name, @ParentEstablishedOn = NULL, @ParentActive = 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0;
    ELSE IF @ParentKind = @BaseCommunityKind
        SELECT @ParentName = Name, @ParentEstablishedOn = EstablishedOn, @ParentActive = IsActive FROM Parish.BaseCommunity WHERE Id = @ParentId AND ParishId = @ParishId AND IsDeleted = 0;
    ELSE IF @ParentKind = @ProgramKind
        SELECT @ParentName = Name, @ParentEstablishedOn = EstablishedOn, @ParentActive = 1 FROM Parish.ParishProgram WHERE Id = @ParentId AND ParishId = @ParishId AND IsDeleted = 0;
    ELSE
        SELECT @ParentName = Name, @ParentEstablishedOn = EstablishedOn, @ParentActive = IsActive FROM Parish.vw_Ministry WHERE Id = @ParentId AND ParishId = @ParishId AND Kind = @ParentKind AND IsDeleted = 0;

    IF @ActionId IN (1, 2, 3)
    BEGIN
        IF @ParentName IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ParentActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @ParentEstablishedOn IS NOT NULL AND CAST(@StartsAt AS date) < @ParentEstablishedOn
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Organizers)
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        -- Every organiser belongs to the parent: active ministries of the parish (church, program), active member rows of the ministry, members of its families.
        IF EXISTS (SELECT 1
                   FROM @Organizers AS o
                   WHERE NOT ((@ParentKind IN (0, 6) AND EXISTS (SELECT 1 FROM Parish.vw_Ministry AS m WHERE m.Id = o.Id AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1))
                              OR (@ParentKind IN (1, 2, 4) AND EXISTS (SELECT 1 FROM Parish.vw_MinistryMember AS mm WHERE mm.Id = o.Id AND mm.MinistryId = @ParentId AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember))
                              OR (@ParentKind = 5 AND EXISTS (SELECT 1 FROM Parish.Member AS pm INNER JOIN Parish.Family AS f ON f.Id = pm.FamilyId
                                                              WHERE pm.Id = o.Id AND pm.IsDeleted = 0 AND pm.IsArchived = 0 AND f.BaseCommunityId = @ParentId AND f.IsDeleted = 0))))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Activity
                   WHERE ParishId = @ParishId AND ParentKind = @ParentKind AND (ParentId = @ParentId OR (ParentId IS NULL AND @ParentId IS NULL))
                     AND StartDate = CAST(@StartsAt AS date) AND Title = @Title AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                INSERT INTO Parish.Activity (ParishId, ParentKind, ParentId, Title, StartsAt, Status, Scope, SponsoredBy, ParticipantsMen, ParticipantsWomen, ParticipantsChildren,
                                             Expenses, Results, CreatedBy)
                VALUES (@ParishId, @ParentKind, @ParentId, @Title, @StartsAt, @Status, @Scope, @SponsoredBy, @ParticipantsMen, @ParticipantsWomen, @ParticipantsChildren,
                        @Expenses, @Results, @CreatedBy);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.Activity
                SET Title = @Title, StartsAt = @StartsAt, Status = @Status, Scope = @Scope, SponsoredBy = @SponsoredBy, ParticipantsMen = @ParticipantsMen,
                    ParticipantsWomen = @ParticipantsWomen, ParticipantsChildren = @ParticipantsChildren, Expenses = @Expenses, Results = @Results,
                    UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                DELETE FROM Parish.ActivityOrganizer WHERE ActivityId = @Id;
            END

            INSERT INTO Parish.ActivityOrganizer (ActivityId, MinistryId, MinistryMemberId, MemberId)
            SELECT @Id,
                   CASE WHEN @ParentKind IN (0, 6) THEN o.Id END,
                   CASE WHEN @ParentKind IN (1, 2, 4) THEN o.Id END,
                   CASE WHEN @ParentKind = 5 THEN o.Id END
            FROM @Organizers AS o;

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
        UPDATE Parish.Activity
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND ParentKind = @ParentKind AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        IF @ParentName IS NULL
            RETURN;

        SELECT a.Id, a.ParentKind, a.ParentId, @ParentName AS ParentName, @ParentActive AS ParentIsActive, a.Title, a.StartsAt, a.Status, a.Scope, a.SponsoredBy,
               a.ParticipantsMen, a.ParticipantsWomen, a.ParticipantsChildren, a.Expenses, a.Results
        FROM Parish.Activity AS a
        WHERE a.Id = @Id;

        SELECT o.Id AS RowId,
               COALESCE(o.MinistryId, o.MinistryMemberId, o.MemberId) AS Id,
               COALESCE(m.Name, mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName, pm.LastName + N', ' + pm.FirstName) AS Name
        FROM Parish.ActivityOrganizer AS o
             LEFT JOIN Parish.vw_Ministry AS m ON m.Id = o.MinistryId
             LEFT JOIN Parish.vw_MinistryMember AS mm ON mm.Id = o.MinistryMemberId
             LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
             LEFT JOIN Parish.Member AS pm ON pm.Id = o.MemberId
        WHERE o.ActivityId = @Id
        ORDER BY o.Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        IF @ParentName IS NULL
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(100)) AS Title, CAST(NULL AS datetime2(0)) AS StartsAt, CAST(NULL AS tinyint) AS Status,
                   CAST(NULL AS nvarchar(max)) AS HeadedBy;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT a.Id
        FROM Parish.Activity AS a
        WHERE a.ParishId = @ParishId AND a.ParentKind = @ParentKind AND (a.ParentId = @ParentId OR (a.ParentId IS NULL AND @ParentId IS NULL)) AND a.IsDeleted = 0
          AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN a.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN a.Title END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN a.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN a.Status END DESC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN a.StartsAt END ASC,
                 a.StartsAt DESC,
                 a.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT a.Id, a.Title, a.StartsAt, a.Status,
               (SELECT STRING_AGG(COALESCE(m.Name, mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName,
                                           pm.LastName + N', ' + pm.FirstName), N'; ')
                FROM Parish.ActivityOrganizer AS o
                     LEFT JOIN Parish.vw_Ministry AS m ON m.Id = o.MinistryId
                     LEFT JOIN Parish.vw_MinistryMember AS mm ON mm.Id = o.MinistryMemberId
                     LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
                     LEFT JOIN Parish.Member AS pm ON pm.Id = o.MemberId
                WHERE o.ActivityId = a.Id) AS HeadedBy
        FROM @Page AS pg
             INNER JOIN Parish.Activity AS a ON a.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Activity AS a
        WHERE a.ParishId = @ParishId AND a.ParentKind = @ParentKind AND (a.ParentId = @ParentId OR (a.ParentId IS NULL AND @ParentId IS NULL)) AND a.IsDeleted = 0
          AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT @ParentName AS Name, @ParentEstablishedOn AS EstablishedOn, @ParentActive AS IsActive WHERE @ParentName IS NOT NULL;

        IF @ParentName IS NULL
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(210)) AS Name;
        ELSE IF @ParentKind IN (0, 6)
            SELECT m.Id, m.Name FROM Parish.vw_Ministry AS m WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 ORDER BY m.Name, m.Id;
        ELSE IF @ParentKind = 5
            SELECT pm.Id, pm.LastName + N', ' + pm.FirstName AS Name
            FROM Parish.Family AS f
                 INNER JOIN Parish.Member AS pm ON pm.FamilyId = f.Id
            WHERE f.BaseCommunityId = @ParentId AND f.IsDeleted = 0 AND pm.IsDeleted = 0 AND pm.IsArchived = 0
            ORDER BY pm.LastName, pm.FirstName, pm.Id;
        ELSE
            SELECT mm.Id, COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) + N' (' + r.Name + N')' AS Name
            FROM Parish.vw_MinistryMember AS mm
                 INNER JOIN dbo.ManagementRole AS r ON r.Id = mm.ManagementRoleId
                 LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
                 LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
            WHERE mm.MinistryId = @ParentId AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember
            ORDER BY r.SortOrder, Name, mm.Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Activity_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Meeting_Manage
    @ActionId         int,
    @ParishId         int,
    @Kind             tinyint,
    @MinistryId       int                          = NULL,
    @Id               int                          = NULL,
    @Name             nvarchar(100)                = NULL,
    @Venue            nvarchar(100)                = NULL,
    @Attendees        smallint                     = NULL,
    @StartsAt         datetime2(0)                 = NULL,
    @EndsAt           datetime2(0)                 = NULL,
    @Agenda           nvarchar(max)                = NULL,
    @Proceedings      nvarchar(max)                = NULL,
    @Remarks          nvarchar(max)                = NULL,
    @ActionItems      Parish.MeetingActionItemType READONLY,
    @AttachmentId     int                          = NULL,
    @OriginalFileName nvarchar(255)                = NULL,
    @StoredFileName   nvarchar(100)                = NULL,
    @SizeBytes        int                          = NULL,
    @CreatedBy        int                          = NULL,
    @UpdatedBy        int                          = NULL,
    @PageNumber       int                          = 1,
    @PageSize         int                          = 10,
    @Search           nvarchar(100)                = NULL,
    @SortBy           nvarchar(50)                 = NULL,
    @SortDescending   bit                          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MaxAttachments int = 5, @ActiveMember tinyint = 1;

    -- The meeting's ministry for every action on an existing meeting (never the request's).
    IF @ActionId IN (2, 3, 4, 7, 8, 9)
    BEGIN
        SELECT @MinistryId = m.MinistryId
        FROM Parish.Meeting AS m
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId
        WHERE m.Id = @Id AND m.IsDeleted = 0 AND g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId IN (2, 3, 7, 8)
                SELECT 0 AS Result;
            RETURN;
        END
    END

    DECLARE @MinistryName nvarchar(100), @EstablishedOn date, @MinistryActive bit;
    SELECT @MinistryName = Name, @EstablishedOn = EstablishedOn, @MinistryActive = IsActive
    FROM Parish.vw_Ministry
    WHERE Id = @MinistryId AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0;

    IF @ActionId IN (1, 2, 3, 7, 8)
    BEGIN
        IF @MinistryName IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MinistryActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF CAST(@StartsAt AS date) < @EstablishedOn
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @ActionItems AS i
                   WHERE NOT EXISTS (SELECT 1 FROM Parish.vw_MinistryMember AS mm
                                     WHERE mm.Id = i.ResponsibleMinistryMemberId AND mm.MinistryId = @MinistryId AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Meeting WHERE MinistryId = @MinistryId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                INSERT INTO Parish.Meeting (MinistryId, Name, Venue, Attendees, StartsAt, EndsAt, Agenda, Proceedings, Remarks, CreatedBy)
                VALUES (@MinistryId, @Name, @Venue, @Attendees, @StartsAt, @EndsAt, @Agenda, @Proceedings, @Remarks, @CreatedBy);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.Meeting
                SET Name = @Name, Venue = @Venue, Attendees = @Attendees, StartsAt = @StartsAt, EndsAt = @EndsAt, Agenda = @Agenda, Proceedings = @Proceedings,
                    Remarks = @Remarks, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                DELETE FROM Parish.MeetingActionItem WHERE MeetingId = @Id;
            END

            INSERT INTO Parish.MeetingActionItem (MeetingId, RowNo, Item, ResponsibleMinistryMemberId, Deadline)
            SELECT @Id, i.RowNo, i.Item, i.ResponsibleMinistryMemberId, i.Deadline FROM @ActionItems AS i;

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
        UPDATE Parish.Meeting SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        IF @MinistryName IS NULL
            RETURN;

        SELECT m.Id, m.MinistryId, @MinistryName AS MinistryName, @MinistryActive AS MinistryIsActive, m.Name, m.Venue, m.Attendees, m.StartsAt, m.EndsAt, m.Agenda,
               m.Proceedings, m.Remarks
        FROM Parish.Meeting AS m
        WHERE m.Id = @Id;

        SELECT i.RowNo, i.Item, i.ResponsibleMinistryMemberId,
               COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS ResponsibleName, i.Deadline
        FROM Parish.MeetingActionItem AS i
             INNER JOIN Parish.vw_MinistryMember AS mm ON mm.Id = i.ResponsibleMinistryMemberId
             LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
        WHERE i.MeetingId = @Id
        ORDER BY i.RowNo;

        SELECT a.Id, a.OriginalFileName, a.SizeBytes FROM Parish.MeetingAttachment AS a WHERE a.MeetingId = @Id ORDER BY a.Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        IF @MinistryName IS NULL
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(100)) AS Name, CAST(NULL AS nvarchar(100)) AS Venue, CAST(0 AS smallint) AS Attendees,
                   CAST(NULL AS datetime2(0)) AS StartsAt, CAST(NULL AS datetime2(0)) AS EndsAt, 0 AS ActionItemCount, 0 AS AttachmentCount;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Parish.Meeting AS m
        WHERE m.MinistryId = @MinistryId AND m.IsDeleted = 0
          AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN m.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.Name END DESC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN m.StartsAt END ASC,
                 m.StartsAt DESC,
                 m.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.Name, m.Venue, m.Attendees, m.StartsAt, m.EndsAt,
               (SELECT COUNT(1) FROM Parish.MeetingActionItem AS i WHERE i.MeetingId = m.Id) AS ActionItemCount,
               (SELECT COUNT(1) FROM Parish.MeetingAttachment AS a WHERE a.MeetingId = m.Id) AS AttachmentCount
        FROM @Page AS pg
             INNER JOIN Parish.Meeting AS m ON m.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Meeting AS m
        WHERE m.MinistryId = @MinistryId AND m.IsDeleted = 0
          AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT @MinistryName AS Name, @EstablishedOn AS EstablishedOn, @MinistryActive AS IsActive WHERE @MinistryName IS NOT NULL;

        SELECT mm.Id, COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) + N' (' + r.Name + N')' AS Name
        FROM Parish.vw_MinistryMember AS mm
             INNER JOIN dbo.ManagementRole AS r ON r.Id = mm.ManagementRoleId
             LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
        WHERE mm.MinistryId = @MinistryId AND @MinistryName IS NOT NULL AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember
        ORDER BY r.SortOrder, Name, mm.Id;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        IF (SELECT COUNT(1) FROM Parish.MeetingAttachment WITH (UPDLOCK, HOLDLOCK) WHERE MeetingId = @Id) >= @MaxAttachments
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        INSERT INTO Parish.MeetingAttachment (MeetingId, OriginalFileName, StoredFileName, SizeBytes, CreatedBy)
        VALUES (@Id, @OriginalFileName, @StoredFileName, @SizeBytes, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @Removed TABLE (StoredFileName nvarchar(100) NOT NULL);
        DELETE FROM Parish.MeetingAttachment OUTPUT deleted.StoredFileName INTO @Removed WHERE Id = @AttachmentId AND MeetingId = @Id;

        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredFileName FROM @Removed) AS StoredFileName;
        RETURN;
    END

    IF @ActionId = 9
    BEGIN
        SELECT a.StoredFileName, a.OriginalFileName FROM Parish.MeetingAttachment AS a WHERE a.Id = @AttachmentId AND a.MeetingId = @Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Meeting_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_MyMinistry_Get
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int           = NULL,
    @MeetingId      int           = NULL,
    @AttachmentId   int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ActiveMember tinyint = 1, @ParishionerType tinyint = 10, @PastorType tinyint = 6;
    DECLARE @MemberId int = (SELECT m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0);

    DECLARE @Mine TABLE (MinistryId int NOT NULL PRIMARY KEY);
    INSERT INTO @Mine (MinistryId)
    SELECT DISTINCT mm.MinistryId
    FROM Parish.vw_MinistryMember AS mm
    WHERE mm.IsDeleted = 0 AND mm.Status = @ActiveMember
      AND ((mm.PersonType = @ParishionerType AND mm.PersonId = @MemberId) OR (mm.PersonType = @PastorType AND mm.PersonId = @UserId));

    IF @ActionId = 1
    BEGIN
        SELECT g.Id, g.Kind, g.Name, g.Description, g.IsActive,
               (SELECT STRING_AGG(r.Name, N', ')
                FROM Parish.vw_MinistryMember AS mm
                     INNER JOIN dbo.ManagementRole AS r ON r.Id = mm.ManagementRoleId
                WHERE mm.MinistryId = g.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember
                  AND ((mm.PersonType = @ParishionerType AND mm.PersonId = @MemberId) OR (mm.PersonType = @PastorType AND mm.PersonId = @UserId))) AS MyRoles,
               (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS mm WHERE mm.MinistryId = g.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember) AS MemberCount,
               (SELECT COUNT(1) FROM Parish.Activity AS a WHERE a.ParishId = @ParishId AND a.ParentKind = g.Kind AND a.ParentId = g.Id AND a.IsDeleted = 0) AS ActivityCount,
               (SELECT COUNT(1) FROM Parish.Meeting AS t WHERE t.MinistryId = g.Id AND t.IsDeleted = 0) AS MeetingCount
        FROM @Mine AS x
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = x.MinistryId
        WHERE g.ParishId = @ParishId AND g.IsDeleted = 0
        ORDER BY g.Kind, g.Name;
        RETURN;
    END

    -- Every other action reads one ministry, and only when it is the caller's.
    DECLARE @Kind tinyint;
    SELECT @Kind = g.Kind
    FROM @Mine AS x
         INNER JOIN Parish.vw_Ministry AS g ON g.Id = x.MinistryId
    WHERE x.MinistryId = @Id AND g.ParishId = @ParishId AND g.IsDeleted = 0;

    IF @ActionId = 2
    BEGIN
        IF @Kind IS NULL
            RETURN;

        SELECT g.Id, g.Kind, g.Name, g.EstablishedOn, g.IsActive, g.Vision, g.Mission, g.Description
        FROM Parish.vw_Ministry AS g
        WHERE g.Id = @Id;

        SELECT mm.Id, COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS Name,
               r.Name AS RoleName, mm.DateFrom, mm.DateTo, mm.Status
        FROM Parish.vw_MinistryMember AS mm
             INNER JOIN dbo.ManagementRole AS r ON r.Id = mm.ManagementRoleId
             LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
        WHERE mm.MinistryId = @Id AND mm.IsDeleted = 0
        ORDER BY mm.Status, r.Id, Name;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF @Kind IS NULL
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(100)) AS Title, CAST(NULL AS datetime2(0)) AS StartsAt, CAST(NULL AS tinyint) AS Status,
                   CAST(NULL AS nvarchar(max)) AS HeadedBy, CAST(NULL AS nvarchar(50)) AS SponsoredBy, CAST(NULL AS decimal(16, 2)) AS Expenses;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        DECLARE @Activities TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Activities (Id)
        SELECT a.Id
        FROM Parish.Activity AS a
        WHERE a.ParishId = @ParishId AND a.ParentKind = @Kind AND a.ParentId = @Id AND a.IsDeleted = 0
          AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN a.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN a.Title END DESC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN a.StartsAt END ASC,
                 a.StartsAt DESC,
                 a.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT a.Id, a.Title, a.StartsAt, a.Status,
               (SELECT STRING_AGG(COALESCE(m.Name, mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName,
                                           pm.LastName + N', ' + pm.FirstName), N'; ')
                FROM Parish.ActivityOrganizer AS o
                     LEFT JOIN Parish.vw_Ministry AS m ON m.Id = o.MinistryId
                     LEFT JOIN Parish.vw_MinistryMember AS mm ON mm.Id = o.MinistryMemberId
                     LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
                     LEFT JOIN Parish.Member AS pm ON pm.Id = o.MemberId
                WHERE o.ActivityId = a.Id) AS HeadedBy,
               a.SponsoredBy, a.Expenses
        FROM @Activities AS pg
             INNER JOIN Parish.Activity AS a ON a.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Activity AS a
        WHERE a.ParishId = @ParishId AND a.ParentKind = @Kind AND a.ParentId = @Id AND a.IsDeleted = 0
          AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        IF @Kind IS NULL
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(N'' AS nvarchar(100)) AS Name, CAST(NULL AS nvarchar(100)) AS Venue, CAST(0 AS smallint) AS Attendees,
                   CAST(NULL AS datetime2(0)) AS StartsAt, CAST(NULL AS datetime2(0)) AS EndsAt;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        DECLARE @Meetings TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Meetings (Id)
        SELECT t.Id
        FROM Parish.Meeting AS t
        WHERE t.MinistryId = @Id AND t.IsDeleted = 0
          AND (@Search IS NULL OR t.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN t.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN t.Name END DESC,
                 CASE WHEN @SortBy = N'startsAt' AND @SortDescending = 0 THEN t.StartsAt END ASC,
                 t.StartsAt DESC,
                 t.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT t.Id, t.Name, t.Venue, t.Attendees, t.StartsAt, t.EndsAt
        FROM @Meetings AS pg
             INNER JOIN Parish.Meeting AS t ON t.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Meeting AS t
        WHERE t.MinistryId = @Id AND t.IsDeleted = 0
          AND (@Search IS NULL OR t.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        IF @Kind IS NULL OR NOT EXISTS (SELECT 1 FROM Parish.Meeting AS t WHERE t.Id = @MeetingId AND t.MinistryId = @Id AND t.IsDeleted = 0)
            RETURN;

        SELECT t.Id, t.MinistryId, g.Name AS MinistryName, g.IsActive AS MinistryIsActive, t.Name, t.Venue, t.Attendees, t.StartsAt, t.EndsAt, t.Agenda,
               t.Proceedings, t.Remarks
        FROM Parish.Meeting AS t
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = t.MinistryId
        WHERE t.Id = @MeetingId;

        SELECT i.RowNo, i.Item, i.ResponsibleMinistryMemberId,
               COALESCE(mp.LastName + N', ' + mp.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS ResponsibleName, i.Deadline
        FROM Parish.MeetingActionItem AS i
             INNER JOIN Parish.vw_MinistryMember AS mm ON mm.Id = i.ResponsibleMinistryMemberId
             LEFT JOIN Parish.Member AS mp ON mp.Id = mm.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = mm.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
        WHERE i.MeetingId = @MeetingId
        ORDER BY i.RowNo;

        SELECT a.Id, a.OriginalFileName, a.SizeBytes FROM Parish.MeetingAttachment AS a WHERE a.MeetingId = @MeetingId ORDER BY a.Id;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT a.StoredFileName, a.OriginalFileName
        FROM Parish.MeetingAttachment AS a
             INNER JOIN Parish.Meeting AS t ON t.Id = a.MeetingId
        WHERE @Kind IS NOT NULL AND a.Id = @AttachmentId AND a.MeetingId = @MeetingId AND t.MinistryId = @Id AND t.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_MyMinistry_Get: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Announcement_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int                          = NULL,
    @RoleId         int                          = NULL,
    @Id             int                          = NULL,
    @Title          nvarchar(200)                = NULL,
    @Content        nvarchar(max)                = NULL,
    @DateFrom       date                         = NULL,
    @DateTo         date                         = NULL,
    @Audiences      dbo.AnnouncementAudienceType READONLY,
    @FromDate       date                         = NULL,
    @ToDate         date                         = NULL,
    @PageNumber     int                          = 1,
    @PageSize       int                          = 10,
    @Search         nvarchar(100)                = NULL,
    @SortBy         nvarchar(50)                 = NULL,
    @SortDescending bit                          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DioceseId int = (SELECT p.DioceseId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0);
    -- The author, and the Pastor (role 6) for every announcement of the parish (owner decision P66), may change or delete an announcement.
    DECLARE @CanChangeAny bit = CASE WHEN @RoleId = 6 THEN 1 ELSE 0 END;

    -- The roles a parish may address (the Admin and the pastors see every parish announcement anyway), with the three legacy codes.
    DECLARE @Offered TABLE (AudienceId int NOT NULL PRIMARY KEY, Name nvarchar(50) NOT NULL, SortOrder int NOT NULL);
    IF @ActionId IN (1, 2, 6)
    BEGIN
        INSERT INTO @Offered (AudienceId, Name, SortOrder) VALUES (-1, N'All', 1), (-4, N'Family Head', 2), (-6, N'Ministries Head', 3);
        INSERT INTO @Offered (AudienceId, Name, SortOrder)
        SELECT r.Id, r.Name, 4
        FROM dbo.Role AS r
        WHERE r.IsDeleted = 0 AND r.RoleType IN (0, 2) AND (r.ParishId IS NULL OR r.ParishId = @ParishId) AND r.Id NOT IN (1, 6, 11, 12);
    END

    IF @ActionId IN (1, 2)
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND @CanChangeAny = 0 AND NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND CreatedBy = @UserId)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Audiences) OR EXISTS (SELECT 1 FROM @Audiences AS a WHERE NOT EXISTS (SELECT 1 FROM @Offered AS o WHERE o.AudienceId = a.AudienceId))
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Announcement WITH (UPDLOCK, HOLDLOCK)
                   WHERE DioceseId = @DioceseId AND ParishId = @ParishId AND Title = @Title AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, DateTo, CreatedBy)
                VALUES (@DioceseId, @ParishId, @Title, @Content, @DateFrom, @DateTo, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE dbo.Announcement
                SET Title = @Title, Content = @Content, DateFrom = @DateFrom, DateTo = @DateTo, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                DELETE FROM dbo.AnnouncementAudience WHERE AnnouncementId = @Id;
            END

            INSERT INTO dbo.AnnouncementAudience (AnnouncementId, AudienceId) SELECT @Id, a.AudienceId FROM @Audiences AS a;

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
        IF NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @CanChangeAny = 0 AND NOT EXISTS (SELECT 1 FROM dbo.Announcement WHERE Id = @Id AND CreatedBy = @UserId)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        UPDATE dbo.Announcement SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT o.AudienceId AS Id, o.Name FROM @Offered AS o ORDER BY o.SortOrder, o.Name;
        RETURN;
    END

    -- The audiences the caller matches (actions 4 and 5).
    DECLARE @SeesAll bit = CASE WHEN @RoleId IN (1, 6) THEN 1 ELSE 0 END;
    DECLARE @MemberId int = (SELECT m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0);
    DECLARE @Mine TABLE (AudienceId int NOT NULL PRIMARY KEY);
    INSERT INTO @Mine (AudienceId) VALUES (-1);
    IF @RoleId > 0
        INSERT INTO @Mine (AudienceId) VALUES (@RoleId);
    IF EXISTS (SELECT 1 FROM Parish.Family AS f WHERE f.HeadMemberId = @MemberId AND f.ParishId = @ParishId AND f.IsDeleted = 0)
        INSERT INTO @Mine (AudienceId) VALUES (-4);
    IF EXISTS (SELECT 1
               FROM Parish.vw_MinistryMember AS mm
                    INNER JOIN Parish.vw_Ministry AS mi ON mi.Id = mm.MinistryId
               WHERE mi.ParishId = @ParishId AND mi.IsDeleted = 0 AND mm.IsDeleted = 0 AND mm.Status = 1 AND mm.ManagementRoleId IN (1, 2)
                 AND ((mm.PersonType = 10 AND mm.MemberId = @MemberId) OR (mm.PersonType = 6 AND mm.UserId = @UserId)))
        INSERT INTO @Mine (AudienceId) VALUES (-6);
    DECLARE @MineDiocese TABLE (AudienceId int NOT NULL PRIMARY KEY);
    INSERT INTO @MineDiocese (AudienceId) VALUES (-1), (-3);
    IF @RoleId > 0
        INSERT INTO @MineDiocese (AudienceId) VALUES (@RoleId);

    DECLARE @Today date = CAST(SYSDATETIME() AS date);
    DECLARE @Visible TABLE (Id int NOT NULL PRIMARY KEY, DateFrom date NOT NULL, Title nvarchar(200) NOT NULL);

    -- Three set-based branches (a UNION removes the overlaps): the parish rows the caller sees by role or authorship; the parish rows whose audience the caller
    -- matches, driven from IX_AnnouncementAudience_AudienceId; the diocese rows addressed to the parish level.
    INSERT INTO @Visible (Id, DateFrom, Title)
    SELECT a.Id, a.DateFrom, a.Title
    FROM dbo.Announcement AS a
    WHERE a.ParishId = @ParishId AND a.IsDeleted = 0
      AND (@ActionId <> 4 OR a.Id = @Id)
      AND (@ActionId = 4 OR (@FromDate IS NULL AND a.DateFrom <= @Today AND (a.DateTo IS NULL OR a.DateTo >= @Today))
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate)))
      AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
      AND (@SeesAll = 1 OR a.CreatedBy = @UserId)
    UNION
    SELECT a.Id, a.DateFrom, a.Title
    FROM (SELECT DISTINCT aa.AnnouncementId FROM dbo.AnnouncementAudience AS aa INNER JOIN @Mine AS m ON m.AudienceId = aa.AudienceId) AS x
         INNER JOIN dbo.Announcement AS a ON a.Id = x.AnnouncementId
    WHERE @SeesAll = 0 AND a.ParishId = @ParishId AND a.IsDeleted = 0
      AND (@ActionId <> 4 OR a.Id = @Id)
      AND (@ActionId = 4 OR (@FromDate IS NULL AND a.DateFrom <= @Today AND (a.DateTo IS NULL OR a.DateTo >= @Today))
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate)))
      AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
    UNION
    SELECT a.Id, a.DateFrom, a.Title
    FROM dbo.Announcement AS a
    WHERE a.DioceseId = @DioceseId AND a.ParishId IS NULL AND a.IsDeleted = 0
      AND (@ActionId <> 4 OR a.Id = @Id)
      AND (@ActionId = 4 OR (@FromDate IS NULL AND a.DateFrom <= @Today AND (a.DateTo IS NULL OR a.DateTo >= @Today))
                         OR (@FromDate IS NOT NULL AND a.DateFrom >= @FromDate AND a.DateFrom <= @ToDate AND (a.DateTo IS NULL OR a.DateTo <= @ToDate)))
      AND (@Search IS NULL OR a.Title LIKE @Search + N'%')
      AND ((@SeesAll = 1 AND EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa WHERE aa.AnnouncementId = a.Id AND aa.AudienceId <> -5))
           OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa INNER JOIN @MineDiocese AS m ON m.AudienceId = aa.AudienceId WHERE aa.AnnouncementId = a.Id))
    OPTION (RECOMPILE);
    IF @ActionId = 4
    BEGIN
        SELECT a.Id, a.Title, a.Content, a.DateFrom, a.DateTo, CAST(CASE WHEN a.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN a.ParishId = @ParishId AND (a.CreatedBy = @UserId OR @CanChangeAny = 1) THEN 1 ELSE 0 END AS bit) AS CanEdit,
               CONCAT_WS(N' ', u.FirstName, u.LastName) AS AuthorName
        FROM @Visible AS v
             INNER JOIN dbo.Announcement AS a ON a.Id = v.Id
             LEFT JOIN dbo.UserDetails AS u ON u.Id = a.CreatedBy;

        SELECT aa.AudienceId AS Id, COALESCE(r.Name, codes.Name) AS Name
        FROM @Visible AS v
             INNER JOIN dbo.AnnouncementAudience AS aa ON aa.AnnouncementId = v.Id
             LEFT JOIN dbo.Role AS r ON r.Id = aa.AudienceId
             LEFT JOIN (VALUES (-1, N'All'), (-2, N'Diocese'), (-3, N'Parish'), (-4, N'Family Head'), (-5, N'Diocese Ministries Head'), (-6, N'Ministries Head'))
                       AS codes (Id, Name) ON codes.Id = aa.AudienceId
        ORDER BY CASE aa.AudienceId WHEN -1 THEN 1 WHEN -4 THEN 2 WHEN -6 THEN 3 WHEN -3 THEN 4 WHEN -2 THEN 5 WHEN -5 THEN 6 ELSE 7 END, COALESCE(r.Name, codes.Name);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM @Visible AS v
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN v.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN v.Title END DESC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN v.DateFrom END ASC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN v.Id END ASC,
                 v.DateFrom DESC, v.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT a.Id, a.Title, a.DateFrom, a.DateTo, CAST(CASE WHEN a.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN a.ParishId = @ParishId AND (a.CreatedBy = @UserId OR @CanChangeAny = 1) THEN 1 ELSE 0 END AS bit) AS CanEdit,
               (SELECT STRING_AGG(COALESCE(r.Name, codes.Name), N', ') WITHIN GROUP (ORDER BY CASE aa.AudienceId WHEN -1 THEN 1 WHEN -4 THEN 2 WHEN -6 THEN 3 WHEN -3 THEN 4 WHEN -2 THEN 5 WHEN -5 THEN 6 ELSE 7 END, COALESCE(r.Name, codes.Name))
                FROM dbo.AnnouncementAudience AS aa
                     LEFT JOIN dbo.Role AS r ON r.Id = aa.AudienceId
                     LEFT JOIN (VALUES (-1, N'All'), (-2, N'Diocese'), (-3, N'Parish'), (-4, N'Family Head'), (-5, N'Diocese Ministries Head'), (-6, N'Ministries Head'))
                               AS codes (Id, Name) ON codes.Id = aa.AudienceId
                WHERE aa.AnnouncementId = a.Id) AS PostTo
        FROM @Page AS pg
             INNER JOIN dbo.Announcement AS a ON a.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Visible;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Announcement_Manage: unknown @ActionId.', 1;
END
GO
