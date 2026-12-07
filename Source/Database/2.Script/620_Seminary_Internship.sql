-- Seminary Portal: internships (pastoral placements). The site list, the placement, the seminarian's weekly log and the supervisor evaluations (mid-point and final) with their
-- ratings per pastoral skill. URD sections 7.8, 8.6; Fields and Pages section 6. Depends on 612 to 618 and on dbo.Parish, dbo.State, dbo.Country, dbo.UserDetails (read only).
-- Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
--
-- Codes
--   Placement.Status            1 Proposed, 2 Sponsor Approved, 3 Running, 4 Final Submitted, 5 Reviewed.
--   Placement.EvaluationMethod  1 Parish Portal, 2 Emailed Link, 3 External Evaluation (file or link attached by the Admin).
--   Placement.Term              1 Fall, 2 January Term, 3 Spring, 4 Summer (NULL = across terms).
--   SupervisorEvaluation.EvaluationType  1 Mid-Point, 2 Final. AccessTokenHash = SHA-256 of the emailed-link token (the token itself is never stored).
-- The supervisor confirms weekly hours, or the Admin confirms them when the supervisor has no login (ConfirmedByAdmin).

IF OBJECT_ID(N'Seminary.Site', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Site
    (
        Id                 int           IDENTITY (1, 1) NOT NULL,
        SeminaryId         int           NOT NULL,
        Name               nvarchar(200) NOT NULL,
        PlacementTypeId    int           NOT NULL,
        AddressLine1       nvarchar(200) NULL,
        AddressLine2       nvarchar(200) NULL,
        City               nvarchar(100) NULL,
        StateId            int           NULL,
        ZipCode            nvarchar(20)  NULL,
        CountryId          int           NULL,
        ParishId           int           NULL,
        SupervisorName     nvarchar(150) NULL,
        SupervisorEmail    nvarchar(256) NULL,
        SupervisorPhone    nvarchar(30)  NULL,
        IsActive           bit           NOT NULL CONSTRAINT DF_Site_IsActive DEFAULT (1),
        CreatedBy          int           NULL,
        CreatedAt          datetime2(3)  NOT NULL CONSTRAINT DF_Site_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy          int           NULL,
        UpdatedAt          datetime2(3)  NULL,
        CONSTRAINT PK_Site PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Site_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_Site_PlacementType FOREIGN KEY (PlacementTypeId) REFERENCES Seminary.MasterValue (Id),
        CONSTRAINT FK_Site_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Site_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT FK_Site_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Site') AND name = N'UX_Site_Name')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Site_Name ON Seminary.Site (SeminaryId, Name);
GO

IF OBJECT_ID(N'Seminary.Placement', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Placement
    (
        Id                   int            IDENTITY (1, 1) NOT NULL,
        SeminaryId           int            NOT NULL,
        SeminarianId         int            NOT NULL,
        PlacementTypeId      int            NOT NULL,
        SiteId               int            NOT NULL,
        SupervisorUserId     int            NULL,
        SupervisorName       nvarchar(150)  NULL,
        SupervisorEmail      nvarchar(256)  NULL,
        SupervisorPhone      nvarchar(30)   NULL,
        EvaluationMethod     tinyint        NOT NULL,
        StartDate            date           NOT NULL,
        EndDate              date           NOT NULL,
        Term                 tinyint        NULL,
        ExpectedHoursPerWeek decimal(4,1)   NULL,
        LearningGoals        nvarchar(2000) NULL,
        SponsorApprovedBy    nvarchar(150)  NULL,
        SponsorApprovedOn    date           NULL,
        Status               tinyint        NOT NULL CONSTRAINT DF_Placement_Status DEFAULT (1),
        CreatedBy            int            NULL,
        CreatedAt            datetime2(3)   NOT NULL CONSTRAINT DF_Placement_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy            int            NULL,
        UpdatedAt            datetime2(3)   NULL,
        CONSTRAINT PK_Placement PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Placement_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_Placement_Seminarian FOREIGN KEY (SeminarianId) REFERENCES Seminary.Seminarian (Id),
        CONSTRAINT FK_Placement_PlacementType FOREIGN KEY (PlacementTypeId) REFERENCES Seminary.MasterValue (Id),
        CONSTRAINT FK_Placement_Site FOREIGN KEY (SiteId) REFERENCES Seminary.Site (Id),
        CONSTRAINT FK_Placement_SupervisorUser FOREIGN KEY (SupervisorUserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_Placement_Method CHECK (EvaluationMethod BETWEEN 1 AND 3),
        CONSTRAINT CK_Placement_Term CHECK (Term IS NULL OR Term BETWEEN 1 AND 4),
        CONSTRAINT CK_Placement_Dates CHECK (EndDate >= StartDate),
        CONSTRAINT CK_Placement_Hours CHECK (ExpectedHoursPerWeek IS NULL OR ExpectedHoursPerWeek BETWEEN 0 AND 168),
        CONSTRAINT CK_Placement_Status CHECK (Status BETWEEN 1 AND 5 AND (Status = 1 OR SponsorApprovedOn IS NOT NULL)),
        CONSTRAINT CK_Placement_Supervisor CHECK (SupervisorUserId IS NOT NULL OR SupervisorName IS NOT NULL OR EvaluationMethod = 3)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Placement') AND name = N'IX_Placement_List')
    CREATE NONCLUSTERED INDEX IX_Placement_List ON Seminary.Placement (SeminaryId, Status, StartDate DESC, Id DESC) INCLUDE (SeminarianId, SiteId, PlacementTypeId, EndDate);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Placement') AND name = N'IX_Placement_Seminarian')
    CREATE NONCLUSTERED INDEX IX_Placement_Seminarian ON Seminary.Placement (SeminarianId, StartDate DESC, Id DESC) INCLUDE (Status, SiteId, EndDate);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Placement') AND name = N'IX_Placement_SupervisorUser')
    CREATE NONCLUSTERED INDEX IX_Placement_SupervisorUser ON Seminary.Placement (SupervisorUserId, Status) WHERE SupervisorUserId IS NOT NULL;
GO

IF OBJECT_ID(N'Seminary.WeeklyLog', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.WeeklyLog
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        PlacementId       int            NOT NULL,
        WeekStarting      date           NOT NULL,
        Hours             decimal(5,2)   NOT NULL,
        Activities        nvarchar(2000) NULL,
        IsConfirmed       bit            NOT NULL CONSTRAINT DF_WeeklyLog_IsConfirmed DEFAULT (0),
        ConfirmedAt       datetime2(3)   NULL,
        ConfirmedByUserId int            NULL,
        ConfirmedByAdmin  bit            NOT NULL CONSTRAINT DF_WeeklyLog_ByAdmin DEFAULT (0),
        CreatedBy         int            NULL,
        CreatedAt         datetime2(3)   NOT NULL CONSTRAINT DF_WeeklyLog_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int            NULL,
        UpdatedAt         datetime2(3)   NULL,
        CONSTRAINT PK_WeeklyLog PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_WeeklyLog_Placement FOREIGN KEY (PlacementId) REFERENCES Seminary.Placement (Id),
        CONSTRAINT FK_WeeklyLog_ConfirmedBy FOREIGN KEY (ConfirmedByUserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_WeeklyLog_Hours CHECK (Hours BETWEEN 0 AND 168),
        CONSTRAINT CK_WeeklyLog_Confirmed CHECK (IsConfirmed = 0 OR ConfirmedAt IS NOT NULL)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.WeeklyLog') AND name = N'UX_WeeklyLog_Week')
    CREATE UNIQUE NONCLUSTERED INDEX UX_WeeklyLog_Week ON Seminary.WeeklyLog (PlacementId, WeekStarting) INCLUDE (Hours, IsConfirmed);
GO

IF OBJECT_ID(N'Seminary.SupervisorEvaluation', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.SupervisorEvaluation
    (
        Id                   int            IDENTITY (1, 1) NOT NULL,
        PlacementId          int            NOT NULL,
        EvaluationType       tinyint        NOT NULL,
        Channel              tinyint        NOT NULL,
        AccessTokenHash      binary(32)     NULL,
        TokenExpiresAt       datetime2(3)   NULL,
        OverallComment       nvarchar(2000) NULL,
        SubmittedByName      nvarchar(150)  NULL,
        SubmittedAt          datetime2(3)   NULL,
        DocumentId           int            NULL,
        ReviewedBy           int            NULL,
        ReviewedAt           datetime2(3)   NULL,
        AttachedEvaluationId int            NULL,
        CreatedBy            int            NULL,
        CreatedAt            datetime2(3)   NOT NULL CONSTRAINT DF_SupervisorEvaluation_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy            int            NULL,
        UpdatedAt            datetime2(3)   NULL,
        CONSTRAINT PK_SupervisorEvaluation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SupervisorEvaluation_Placement FOREIGN KEY (PlacementId) REFERENCES Seminary.Placement (Id),
        CONSTRAINT FK_SupervisorEvaluation_Document FOREIGN KEY (DocumentId) REFERENCES Seminary.Document (Id),
        CONSTRAINT FK_SupervisorEvaluation_Evaluation FOREIGN KEY (AttachedEvaluationId) REFERENCES Seminary.Evaluation (Id),
        CONSTRAINT CK_SupervisorEvaluation_Type CHECK (EvaluationType IN (1, 2)),
        CONSTRAINT CK_SupervisorEvaluation_Channel CHECK (Channel BETWEEN 1 AND 3)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.SupervisorEvaluation') AND name = N'UX_SupervisorEvaluation_Type')
    CREATE UNIQUE NONCLUSTERED INDEX UX_SupervisorEvaluation_Type ON Seminary.SupervisorEvaluation (PlacementId, EvaluationType);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.SupervisorEvaluation') AND name = N'UX_SupervisorEvaluation_Token')
    CREATE UNIQUE NONCLUSTERED INDEX UX_SupervisorEvaluation_Token ON Seminary.SupervisorEvaluation (AccessTokenHash) WHERE AccessTokenHash IS NOT NULL;
GO

IF OBJECT_ID(N'Seminary.SupervisorEvaluationItem', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.SupervisorEvaluationItem
    (
        Id                     int            IDENTITY (1, 1) NOT NULL,
        SupervisorEvaluationId int            NOT NULL,
        Skill                  nvarchar(150)  NOT NULL,
        RatingId               int            NULL,
        Comment                nvarchar(1000) NULL,
        SortOrder              int            NOT NULL CONSTRAINT DF_SupervisorEvaluationItem_SortOrder DEFAULT (0),
        CONSTRAINT PK_SupervisorEvaluationItem PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SupervisorEvaluationItem_Evaluation FOREIGN KEY (SupervisorEvaluationId) REFERENCES Seminary.SupervisorEvaluation (Id),
        CONSTRAINT FK_SupervisorEvaluationItem_Rating FOREIGN KEY (RatingId) REFERENCES Seminary.MasterValue (Id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.SupervisorEvaluationItem') AND name = N'IX_SupervisorEvaluationItem_Evaluation')
    CREATE NONCLUSTERED INDEX IX_SupervisorEvaluationItem_Evaluation ON Seminary.SupervisorEvaluationItem (SupervisorEvaluationId, SortOrder, Id);
GO
