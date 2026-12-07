-- Seminary Portal: the seminary, its owner, the stages it offers, its academic years, settings and number counters, its staff (roles, permission groups, User Rights) and its menu.
-- URD sections 1, 3.3.1, 4.2, 7.1, 7.11; Fields and Pages sections 0 and 8. Depends on 612, 613 and on dbo.Diocese, dbo.Congregation, dbo.CongregationProvince, dbo.Country, dbo.State,
-- dbo.UserDetails (all read only: referenced by foreign keys, never changed). Seminary.UserAccount holds the logins of the portal; AdminUserId and Staff.UserId point to it. Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
--
-- Codes
--   SeminaryType      1 Minor Seminary, 2 Major Seminary, 3 Religious Seminary (only these three).
--   OwnerType         1 Diocese, 2 Congregation (the province is optional for a congregation). Exactly one owner; only Acutis changes it (Seminary.OwnershipTransfer).
--   Staff roles       IsAdmin, IsFormator, IsFaculty (one or more; a Formator may also teach). The permission groups (Administration, Formation Decisions) exist only for an Admin. IsAdministrator = the first Admin created with the
--                     seminary ("Administrator With Full Permissions", always keeps Staff And Rights). Access ends on EndDate.
--   ModuleRight       AccessRight 1 Read/Write, 2 Read Only (the values of Diocese / Parish / Congregation .ModuleRight): one row per staff member and menu (the User Rights tick matrix);
--                     no row = no access. Changes apply at the next sign-in.
--   CodeCounter       CodeType 1 Seminarian (SEM-00000), 2 Application (APP-yyyy-00000); the procedures add the next types.
--   InstitutionId     the dbo.Institution row (institution type 4 Seminary) of the same seminary, decision IN18 of Doc/Migration/Institution/README.md (owner, 2026-11-30: the
--                     Seminary Portal keeps its own table in the Seminary schema and links to the institution record). NULL until the institution is recorded; one seminary per
--                     institution (UX_Seminary_Institution). The foreign key FK_Seminary_Institution is added by script 624 once dbo.Institution exists.
-- Name rule: the name is unique among the active seminaries (URD 7.1); the warning "same name in the same city" is checked by the procedure (IX_Seminary_NameCity).
--   ModuleFeature     Kind 0 section header, 1 top item, 2 child of a group (the menu shape of the other portals). Audience 1 Staff, 2 Seminarian. RequiresAdministration = the menu
--                     belongs to the Administration permission group (Administration and its pages). The menu rows are seeded by script 623.

-- ===== the sign-in accounts of the Seminary Portal (owner decision 2026-11-30: own table, nothing is written to dbo.UserDetails) =====
-- One row per person who signs in to the Seminary Portal (Admins, Formators, Faculty, seminarians). The password is encrypted in SQL Server with dbo.fn_PasswordEncrypt / dbo.usp_Password_Encrypt
-- and compared with dbo.fn_PasswordMatches (Source/Database/README.md rules 9 to 11; the functions are called, never changed); NULL = no password yet (the person cannot sign in until one is
-- set). PersonUserId optionally links the account to the person's existing dbo.UserDetails record (a diocesan seminarian or a religious who already has a Catholic Connect record); it is
-- only read. The e-mail is unique among accounts that are not deleted.
IF OBJECT_ID(N'Seminary.UserAccount', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.UserAccount
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        Email             nvarchar(255)  NOT NULL,
        PasswordEncrypted varbinary(512) NULL,
        FirstName         nvarchar(100)  NOT NULL,
        LastName          nvarchar(100)  NULL,
        Mobile            nvarchar(30)   NULL,
        PersonUserId      int            NULL,
        IsActive          bit            NOT NULL CONSTRAINT DF_UserAccount_IsActive DEFAULT (1),
        IsLocked          bit            NOT NULL CONSTRAINT DF_UserAccount_IsLocked DEFAULT (0),
        LastSignInAt      datetime2(3)   NULL,
        IsDeleted         bit            NOT NULL CONSTRAINT DF_UserAccount_IsDeleted DEFAULT (0),
        CreatedBy         int            NULL,
        CreatedAt         datetime2(3)   NOT NULL CONSTRAINT DF_UserAccount_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int            NULL,
        UpdatedAt         datetime2(3)   NULL,
        CONSTRAINT PK_UserAccount PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_UserAccount_PersonUser FOREIGN KEY (PersonUserId) REFERENCES dbo.UserDetails (Id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.UserAccount') AND name = N'UX_UserAccount_Email')
    CREATE UNIQUE NONCLUSTERED INDEX UX_UserAccount_Email ON Seminary.UserAccount (Email) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.UserAccount') AND name = N'IX_UserAccount_PersonUser')
    CREATE NONCLUSTERED INDEX IX_UserAccount_PersonUser ON Seminary.UserAccount (PersonUserId) WHERE PersonUserId IS NOT NULL AND IsDeleted = 0;
GO

-- ===== the seminary =====
IF OBJECT_ID(N'Seminary.Seminary', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Seminary
    (
        Id                     int           IDENTITY (1, 1) NOT NULL,
        InstitutionId          int           NULL,
        Name                   nvarchar(200) NOT NULL,
        Abbreviation           nvarchar(30)  NULL,
        SeminaryType           tinyint       NOT NULL,
        OwnerType              tinyint       NOT NULL,
        OwnerDioceseId         int           NULL,
        OwnerCongregationId    int           NULL,
        OwnerProvinceId        int           NULL,
        LocatedInDioceseId     int           NOT NULL,
        EstablishedOn          date          NULL,
        AddressLine1           nvarchar(200) NULL,
        AddressLine2           nvarchar(200) NULL,
        City                   nvarchar(100) NOT NULL,
        County                 nvarchar(100) NULL,
        StateId                int           NULL,
        ZipCode                nvarchar(20)  NULL,
        CountryId              int           NOT NULL,
        Phone                  nvarchar(30)  NULL,
        Email                  nvarchar(256) NOT NULL,
        Website                nvarchar(256) NULL,
        LogoFileName           nvarchar(260) NULL,
        AcademicYearStartMonth tinyint       NOT NULL CONSTRAINT DF_Seminary_StartMonth DEFAULT (8),
        AdminUserId            int           NULL,
        MergedIntoSeminaryId   int           NULL,
        IsActive               bit           NOT NULL CONSTRAINT DF_Seminary_IsActive DEFAULT (1),
        IsDeleted              bit           NOT NULL CONSTRAINT DF_Seminary_IsDeleted DEFAULT (0),
        CreatedBy              int           NULL,
        CreatedAt              datetime2(3)  NOT NULL CONSTRAINT DF_Seminary_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy              int           NULL,
        UpdatedAt              datetime2(3)  NULL,
        CONSTRAINT PK_Seminary PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Seminary_OwnerDiocese FOREIGN KEY (OwnerDioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Seminary_OwnerCongregation FOREIGN KEY (OwnerCongregationId) REFERENCES dbo.Congregation (Id),
        CONSTRAINT FK_Seminary_OwnerProvince FOREIGN KEY (OwnerProvinceId) REFERENCES dbo.CongregationProvince (Id),
        CONSTRAINT FK_Seminary_LocatedInDiocese FOREIGN KEY (LocatedInDioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Seminary_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Seminary_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT FK_Seminary_AdminUser FOREIGN KEY (AdminUserId) REFERENCES Seminary.UserAccount (Id),
        CONSTRAINT FK_Seminary_MergedInto FOREIGN KEY (MergedIntoSeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT CK_Seminary_Type CHECK (SeminaryType BETWEEN 1 AND 3),
        CONSTRAINT CK_Seminary_Owner CHECK ((OwnerType = 1 AND OwnerDioceseId IS NOT NULL AND OwnerCongregationId IS NULL AND OwnerProvinceId IS NULL)
                                         OR (OwnerType = 2 AND OwnerCongregationId IS NOT NULL AND OwnerDioceseId IS NULL)),
        CONSTRAINT CK_Seminary_StartMonth CHECK (AcademicYearStartMonth BETWEEN 1 AND 12)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Seminary') AND name = N'UX_Seminary_Name_Active')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Seminary_Name_Active ON Seminary.Seminary (Name) WHERE IsActive = 1 AND IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Seminary') AND name = N'UX_Seminary_Institution')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Seminary_Institution ON Seminary.Seminary (InstitutionId) WHERE InstitutionId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Seminary') AND name = N'IX_Seminary_NameCity')
    CREATE NONCLUSTERED INDEX IX_Seminary_NameCity ON Seminary.Seminary (Name, City) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Seminary') AND name = N'IX_Seminary_OwnerDiocese')
    CREATE NONCLUSTERED INDEX IX_Seminary_OwnerDiocese ON Seminary.Seminary (OwnerDioceseId, Name, Id) INCLUDE (SeminaryType, City, IsActive) WHERE IsDeleted = 0 AND OwnerDioceseId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Seminary') AND name = N'IX_Seminary_OwnerCongregation')
    CREATE NONCLUSTERED INDEX IX_Seminary_OwnerCongregation ON Seminary.Seminary (OwnerCongregationId, Name, Id) INCLUDE (SeminaryType, City, IsActive) WHERE IsDeleted = 0 AND OwnerCongregationId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Seminary') AND name = N'IX_Seminary_LocatedInDiocese')
    CREATE NONCLUSTERED INDEX IX_Seminary_LocatedInDiocese ON Seminary.Seminary (LocatedInDioceseId, Name, Id) WHERE IsDeleted = 0;
GO

-- The stages a seminary offers (one or more PPF stages; a Minor Seminary offers stage 5, the Minor Seminary pathway).
IF OBJECT_ID(N'Seminary.SeminaryStage', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.SeminaryStage
    (
        SeminaryId int     NOT NULL,
        StageId    tinyint NOT NULL,
        CONSTRAINT PK_SeminaryStage PRIMARY KEY CLUSTERED (SeminaryId, StageId),
        CONSTRAINT FK_SeminaryStage_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_SeminaryStage_Stage FOREIGN KEY (StageId) REFERENCES Seminary.Stage (Id)
    );
END
GO

-- Acutis Transfer Ownership (reason and effective date are required); the history of every owner change.
IF OBJECT_ID(N'Seminary.OwnershipTransfer', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.OwnershipTransfer
    (
        Id                   int           IDENTITY (1, 1) NOT NULL,
        SeminaryId           int           NOT NULL,
        FromOwnerType        tinyint       NOT NULL,
        FromDioceseId        int           NULL,
        FromCongregationId   int           NULL,
        FromProvinceId       int           NULL,
        ToOwnerType          tinyint       NOT NULL,
        ToDioceseId          int           NULL,
        ToCongregationId     int           NULL,
        ToProvinceId         int           NULL,
        Reason               nvarchar(500) NOT NULL,
        EffectiveDate        date          NOT NULL,
        CreatedBy            int           NULL,
        CreatedAt            datetime2(3)  NOT NULL CONSTRAINT DF_OwnershipTransfer_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_OwnershipTransfer PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_OwnershipTransfer_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_OwnershipTransfer_FromDiocese FOREIGN KEY (FromDioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_OwnershipTransfer_FromCongregation FOREIGN KEY (FromCongregationId) REFERENCES dbo.Congregation (Id),
        CONSTRAINT FK_OwnershipTransfer_FromProvince FOREIGN KEY (FromProvinceId) REFERENCES dbo.CongregationProvince (Id),
        CONSTRAINT FK_OwnershipTransfer_ToDiocese FOREIGN KEY (ToDioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_OwnershipTransfer_ToCongregation FOREIGN KEY (ToCongregationId) REFERENCES dbo.Congregation (Id),
        CONSTRAINT FK_OwnershipTransfer_ToProvince FOREIGN KEY (ToProvinceId) REFERENCES dbo.CongregationProvince (Id),
        CONSTRAINT CK_OwnershipTransfer_Type CHECK (FromOwnerType IN (1, 2) AND ToOwnerType IN (1, 2))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.OwnershipTransfer') AND name = N'IX_OwnershipTransfer_Seminary')
    CREATE NONCLUSTERED INDEX IX_OwnershipTransfer_Seminary ON Seminary.OwnershipTransfer (SeminaryId, EffectiveDate DESC, Id DESC);
GO

-- ===== academic years, settings, number counters =====
IF OBJECT_ID(N'Seminary.AcademicYear', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.AcademicYear
    (
        Id         int          IDENTITY (1, 1) NOT NULL,
        SeminaryId int          NOT NULL,
        Name       nvarchar(20) NOT NULL,
        StartDate  date         NOT NULL,
        EndDate    date         NOT NULL,
        IsCurrent  bit          NOT NULL CONSTRAINT DF_AcademicYear_IsCurrent DEFAULT (0),
        CreatedBy  int          NULL,
        CreatedAt  datetime2(3) NOT NULL CONSTRAINT DF_AcademicYear_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy  int          NULL,
        UpdatedAt  datetime2(3) NULL,
        CONSTRAINT PK_AcademicYear PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_AcademicYear_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT CK_AcademicYear_Dates CHECK (EndDate > StartDate)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.AcademicYear') AND name = N'UX_AcademicYear_Name')
    CREATE UNIQUE NONCLUSTERED INDEX UX_AcademicYear_Name ON Seminary.AcademicYear (SeminaryId, Name);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.AcademicYear') AND name = N'UX_AcademicYear_Current')
    CREATE UNIQUE NONCLUSTERED INDEX UX_AcademicYear_Current ON Seminary.AcademicYear (SeminaryId) WHERE IsCurrent = 1;
GO

-- One row per seminary; no row = the defaults (PPF prerequisites before Theology I: 30 philosophy and 12 undergraduate theology credit hours; closed records kept 2 years, URD 9.1).
IF OBJECT_ID(N'Seminary.Setting', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Setting
    (
        SeminaryId              int          NOT NULL,
        PhilosophyCreditMinimum decimal(5,1) NOT NULL CONSTRAINT DF_Setting_Philosophy DEFAULT (30),
        TheologyCreditMinimum   decimal(5,1) NOT NULL CONSTRAINT DF_Setting_Theology DEFAULT (12),
        RetentionYears          tinyint      NOT NULL CONSTRAINT DF_Setting_RetentionYears DEFAULT (2),
        UpdatedBy               int          NULL,
        UpdatedAt               datetime2(3) NULL,
        CONSTRAINT PK_Setting PRIMARY KEY CLUSTERED (SeminaryId),
        CONSTRAINT FK_Setting_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT CK_Setting_Credits CHECK (PhilosophyCreditMinimum >= 0 AND TheologyCreditMinimum >= 0),
        CONSTRAINT CK_Setting_Retention CHECK (RetentionYears BETWEEN 1 AND 50)
    );
END
GO

IF OBJECT_ID(N'Seminary.CodeCounter', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.CodeCounter
    (
        SeminaryId int      NOT NULL,
        CodeType   tinyint  NOT NULL,
        CodeYear   smallint NOT NULL,
        LastNumber int      NOT NULL CONSTRAINT DF_CodeCounter_LastNumber DEFAULT (0),
        CONSTRAINT PK_CodeCounter PRIMARY KEY CLUSTERED (SeminaryId, CodeType, CodeYear),
        CONSTRAINT FK_CodeCounter_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT CK_CodeCounter_LastNumber CHECK (LastNumber >= 0)
    );
END
GO

-- ===== staff and rights =====
IF OBJECT_ID(N'Seminary.Staff', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Staff
    (
        Id                       int          IDENTITY (1, 1) NOT NULL,
        SeminaryId               int          NOT NULL,
        UserId                   int          NOT NULL,
        IsAdmin                  bit          NOT NULL CONSTRAINT DF_Staff_IsAdmin DEFAULT (0),
        IsFormator               bit          NOT NULL CONSTRAINT DF_Staff_IsFormator DEFAULT (0),
        IsFaculty                bit          NOT NULL CONSTRAINT DF_Staff_IsFaculty DEFAULT (0),
        HasAdministration        bit          NOT NULL CONSTRAINT DF_Staff_Administration DEFAULT (0),
        HasFormationDecisions    bit          NOT NULL CONSTRAINT DF_Staff_FormationDecisions DEFAULT (0),
        HasConfidentialDocuments bit          NOT NULL CONSTRAINT DF_Staff_Confidential DEFAULT (0),
        IsAdministrator          bit          NOT NULL CONSTRAINT DF_Staff_IsAdministrator DEFAULT (0),
        StartDate                date         NOT NULL,
        EndDate                  date         NULL,
        IsActive                 bit          NOT NULL CONSTRAINT DF_Staff_IsActive DEFAULT (1),
        IsDeleted                bit          NOT NULL CONSTRAINT DF_Staff_IsDeleted DEFAULT (0),
        CreatedBy                int          NULL,
        CreatedAt                datetime2(3) NOT NULL CONSTRAINT DF_Staff_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy                int          NULL,
        UpdatedAt                datetime2(3) NULL,
        CONSTRAINT PK_Staff PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Staff_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_Staff_User FOREIGN KEY (UserId) REFERENCES Seminary.UserAccount (Id),
        CONSTRAINT CK_Staff_Role CHECK (IsAdmin = 1 OR IsFormator = 1 OR IsFaculty = 1),
        CONSTRAINT CK_Staff_Groups CHECK (IsAdmin = 1 OR (HasAdministration = 0 AND HasFormationDecisions = 0 AND IsAdministrator = 0)),
        CONSTRAINT CK_Staff_Administrator CHECK (IsAdministrator = 0 OR (HasAdministration = 1 AND HasFormationDecisions = 1)),
        CONSTRAINT CK_Staff_Dates CHECK (EndDate IS NULL OR EndDate >= StartDate)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Staff') AND name = N'UX_Staff_SeminaryUser')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Staff_SeminaryUser ON Seminary.Staff (SeminaryId, UserId) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Staff') AND name = N'IX_Staff_User')
    CREATE NONCLUSTERED INDEX IX_Staff_User ON Seminary.Staff (UserId, SeminaryId) INCLUDE (IsAdmin, IsFormator, IsFaculty, StartDate, EndDate, IsActive) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Staff') AND name = N'IX_Staff_Seminary')
    CREATE NONCLUSTERED INDEX IX_Staff_Seminary ON Seminary.Staff (SeminaryId, Id) INCLUDE (UserId, IsAdmin, IsFormator, IsFaculty, IsActive, EndDate) WHERE IsDeleted = 0;
GO

-- The menu of the Seminary Portal (same shape as Diocese.ModuleFeature).
IF OBJECT_ID(N'Seminary.ModuleFeature', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.ModuleFeature
    (
        Id        int           NOT NULL,
        ParentId  int           NULL,
        Title     nvarchar(100) NOT NULL,
        Kind      tinyint       NOT NULL,
        RoutePath nvarchar(200) NULL,
        Icon      nvarchar(50)  NULL,
        SortOrder int           NOT NULL CONSTRAINT DF_SeminaryModuleFeature_SortOrder DEFAULT (0),
        Audience  tinyint       NOT NULL CONSTRAINT DF_SeminaryModuleFeature_Audience DEFAULT (1),
        RequiresAdministration bit NOT NULL CONSTRAINT DF_SeminaryModuleFeature_RequiresAdministration DEFAULT (0),
        IsActive  bit           NOT NULL CONSTRAINT DF_SeminaryModuleFeature_IsActive DEFAULT (1),
        CONSTRAINT PK_SeminaryModuleFeature PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SeminaryModuleFeature_Parent FOREIGN KEY (ParentId) REFERENCES Seminary.ModuleFeature (Id),
        CONSTRAINT CK_SeminaryModuleFeature_Kind CHECK (Kind BETWEEN 0 AND 2),
        CONSTRAINT CK_SeminaryModuleFeature_Audience CHECK (Audience IN (1, 2))
    );
END
GO

-- The User Rights tick matrix: one row per staff member and menu.
IF OBJECT_ID(N'Seminary.ModuleRight', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.ModuleRight
    (
        Id          int          IDENTITY (1, 1) NOT NULL,
        StaffId     int          NOT NULL,
        FeatureId   int          NOT NULL,
        AccessRight tinyint      NOT NULL,
        CreatedBy   int          NULL,
        CreatedAt   datetime2(3) NOT NULL CONSTRAINT DF_SeminaryModuleRight_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int          NULL,
        UpdatedAt   datetime2(3) NULL,
        CONSTRAINT PK_SeminaryModuleRight PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SeminaryModuleRight_Staff FOREIGN KEY (StaffId) REFERENCES Seminary.Staff (Id),
        CONSTRAINT FK_SeminaryModuleRight_Feature FOREIGN KEY (FeatureId) REFERENCES Seminary.ModuleFeature (Id),
        CONSTRAINT CK_SeminaryModuleRight_Access CHECK (AccessRight IN (1, 2))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.ModuleRight') AND name = N'UX_SeminaryModuleRight_StaffFeature')
    CREATE UNIQUE NONCLUSTERED INDEX UX_SeminaryModuleRight_StaffFeature ON Seminary.ModuleRight (StaffId, FeatureId) INCLUDE (AccessRight);
GO
