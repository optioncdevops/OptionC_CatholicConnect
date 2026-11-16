-- dbo.Event: the event core, shared by the Event service (owner) and the Donor service (reads it, rule 0.25 and decision EV4). Event phase 2.
-- Only what Donor needs lives here: the name, dates, location, category, status, cover, the fund-raising flags and the coordinator. Everything only the Event
-- portal needs is in Event.EventDetail, Event.EventSetting, Event.EventImage (script 083, decision P2-1).
-- Decisions (PHASE.md section 2.7):
--   P2-2  StartsAtUtc / EndsAtUtc are UTC (datetime2(0), minute precision in practice); TimeZoneId is a name of sys.time_zone_info; the procedures convert the local
--         date and time with AT TIME ZONE, so neither the client clock nor the browser zone decides anything.
--   P2-3  StatusId is a node-4 row of Event.SupportData; "Completed" is the row with SystemKey = 1 (script 081), never a name or an id.
--   P2-6  Delete is soft (IsDeleted = 1); every unique index is filtered on IsDeleted = 0, so the name of a deleted event is free again.
--   P2-7  CategoryId (node 2, required) and EventTypeId (node 3, optional); P2-8 LocationId (node 1); P2-9 CoordinatorUserId is a user of the parish.
--   P2-16 TargetAmount decimal(18,2) with CurrencyCode 'USD'.
-- The foreign keys point at Event.SupportData (Id): a foreign key cannot check the node or the parish, so Event.usp_Event_Manage (script 083) does (-2).
-- Indexes (all filtered on IsDeleted = 0, so run with sqlcmd -I):
--   UX_Event_ParishId_Name            (ParishId, Name): the duplicate check, the prefix search and the sort by name; unique.
--   IX_Event_ParishId_StartsAtUtc     (ParishId, StartsAtUtc, Id): the tabs Upcoming and All, the sort by start date.
--   IX_Event_ParishId_EndsAtUtc       (ParishId, EndsAtUtc, Id): the tabs Past and Ongoing, the sort by end date.
--   All three INCLUDE every column of a list row that lives in dbo.Event (Name / dates / status / location / category / time zone / coordinator), so a page is
--   read from the index alone, with no key lookup. (PHASE.md named fewer included columns; CategoryId and TimeZoneId were added because a list row shows them.)
--   One plain index per foreign key (LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId): the "in use" check of a lookup delete (error 547, phase 1)
--   and the coordinator check are seeks, not scans.
-- Depends on: 013_dbo_Parish.sql, 005_dbo_UserDetails (the accounts), 080_Event_SupportData.sql. Safe to run more than once. Run with sqlcmd -I.

IF OBJECT_ID(N'dbo.Event', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Event
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        ParishId          int            NOT NULL,
        Name              nvarchar(50)   NOT NULL,
        Description       nvarchar(500)  NOT NULL,
        ModeOfEvent       tinyint        NOT NULL CONSTRAINT DF_Event_ModeOfEvent DEFAULT (0),
        StartsAtUtc       datetime2(0)   NOT NULL,
        EndsAtUtc         datetime2(0)   NOT NULL,
        TimeZoneId        nvarchar(50)   NOT NULL,
        LocationId        int            NOT NULL,
        CategoryId        int            NOT NULL,
        EventTypeId       int            NULL,
        StatusId          int            NOT NULL,
        CoordinatorUserId int            NOT NULL,
        IsFundRaising     bit            NOT NULL CONSTRAINT DF_Event_IsFundRaising DEFAULT (0),
        TargetAmount      decimal(18, 2) NULL,
        CurrencyCode      char(3)        NOT NULL CONSTRAINT DF_Event_CurrencyCode DEFAULT ('USD'),
        IsGlobalShare     bit            NOT NULL CONSTRAINT DF_Event_IsGlobalShare DEFAULT (0),
        CoverFileName     nvarchar(255)  NULL,
        IsDeleted         bit            NOT NULL CONSTRAINT DF_Event_IsDeleted DEFAULT (0),
        CreatedBy         int            NULL,
        CreatedAt         datetime2(3)   NOT NULL CONSTRAINT DF_Event_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int            NULL,
        UpdatedAt         datetime2(3)   NULL,
        CONSTRAINT PK_Event PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Event_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Event_Location FOREIGN KEY (LocationId) REFERENCES Event.SupportData (Id),
        CONSTRAINT FK_Event_Category FOREIGN KEY (CategoryId) REFERENCES Event.SupportData (Id),
        CONSTRAINT FK_Event_EventType FOREIGN KEY (EventTypeId) REFERENCES Event.SupportData (Id),
        CONSTRAINT FK_Event_Status FOREIGN KEY (StatusId) REFERENCES Event.SupportData (Id),
        CONSTRAINT FK_Event_Coordinator FOREIGN KEY (CoordinatorUserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_Event_ModeOfEvent CHECK (ModeOfEvent IN (0, 1)),
        CONSTRAINT CK_Event_EndsAtUtc CHECK (EndsAtUtc >= StartsAtUtc),
        CONSTRAINT CK_Event_TargetAmount CHECK (IsFundRaising = 0 OR (TargetAmount IS NOT NULL AND TargetAmount > 0))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Event') AND name = N'UX_Event_ParishId_Name')
    CREATE UNIQUE INDEX UX_Event_ParishId_Name ON dbo.Event (ParishId, Name)
        INCLUDE (StartsAtUtc, EndsAtUtc, StatusId, LocationId, CategoryId, TimeZoneId, CoordinatorUserId)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Event') AND name = N'IX_Event_ParishId_StartsAtUtc')
    CREATE INDEX IX_Event_ParishId_StartsAtUtc ON dbo.Event (ParishId, StartsAtUtc, Id)
        INCLUDE (Name, EndsAtUtc, StatusId, LocationId, CategoryId, TimeZoneId, CoordinatorUserId)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Event') AND name = N'IX_Event_ParishId_EndsAtUtc')
    CREATE INDEX IX_Event_ParishId_EndsAtUtc ON dbo.Event (ParishId, EndsAtUtc, Id)
        INCLUDE (Name, StartsAtUtc, StatusId, LocationId, CategoryId, TimeZoneId, CoordinatorUserId)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Event') AND name = N'IX_Event_LocationId')
    CREATE INDEX IX_Event_LocationId ON dbo.Event (LocationId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Event') AND name = N'IX_Event_CategoryId')
    CREATE INDEX IX_Event_CategoryId ON dbo.Event (CategoryId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Event') AND name = N'IX_Event_EventTypeId')
    CREATE INDEX IX_Event_EventTypeId ON dbo.Event (EventTypeId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Event') AND name = N'IX_Event_StatusId')
    CREATE INDEX IX_Event_StatusId ON dbo.Event (StatusId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Event') AND name = N'IX_Event_CoordinatorUserId')
    CREATE INDEX IX_Event_CoordinatorUserId ON dbo.Event (CoordinatorUserId);
GO
