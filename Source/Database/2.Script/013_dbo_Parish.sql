-- dbo.Parish: parishes and mission parishes of a diocese (one table, as the legacy dbo.ParishDetails): a row with MainParishId is a
-- mission parish of that parish. Master data common to all services (decision D2); the Parish portal adds its own settings later.
-- Only the fields the Diocese portal edits are kept; the legacy family-card, registration, zone and EDV columns belong to the Parish
-- portal and come with its migration. Code is unique among the diocese's rows that are not deleted; Email is unique among all rows that
-- are not deleted (the legacy rule). AdminUserId is the parish administrator account created with the parish.
-- dbo.ParishClergy: the associate (role 11) and assistant (role 12) pastors of a parish (the legacy Parish.AssociatePastorsXrefId and
-- Parish.AdministrativePastorsXrefId); the pastor is dbo.Parish.PastorId.
-- Also adds the foreign key of dbo.UserDetails.ParishId.
-- Depends on: 012_dbo_UserDetails_PortalAccess.sql, 006_dbo_Vicariate.sql. Safe to run more than once. Run against the CatholicConnect database.
-- Indexes used by Diocese.usp_Parish_Manage and Diocese.usp_MissionParish_Manage: UX_Parish_DioceseId_Code (duplicate check, sort by code),
-- IX_Parish_List (parish list by diocese and name), IX_Parish_MainParishId (mission parishes of a parish), UX_Parish_Email,
-- IX_Parish_VicariateId (parishes of a vicariate, vicariate delete check), and the foreign-key indexes.

IF OBJECT_ID(N'dbo.Parish', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Parish
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        DioceseId     int           NOT NULL,
        MainParishId  int           NULL,
        Code          nvarchar(20)  NOT NULL,
        Name          nvarchar(250) NOT NULL,
        Patron        nvarchar(250) NOT NULL,
        VicariateId   int           NULL,
        PastorId      int           NULL,
        AdminUserId   int           NULL,
        StartedOn     date          NOT NULL,
        EstablishedOn date          NOT NULL,
        AddressLine1  nvarchar(255) NOT NULL,
        AddressLine2  nvarchar(255) NULL,
        City          nvarchar(100) NOT NULL,
        StateId       int           NOT NULL,
        ZipCode       nvarchar(10)  NOT NULL,
        CountryId     int           NOT NULL,
        Mobile        nvarchar(20)  NOT NULL,
        Landline      nvarchar(20)  NULL,
        Email         nvarchar(255) NOT NULL,
        Website       nvarchar(255) NULL,
        Landmark      nvarchar(255) NULL,
        History       nvarchar(max) NULL,
        Notes         nvarchar(max) NULL,
        LogoFileName  nvarchar(255) NULL,
        IsDeleted     bit           NOT NULL CONSTRAINT DF_Parish_IsDeleted DEFAULT (0),
        CreatedBy     int           NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_Parish_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int           NULL,
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_Parish PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Parish_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Parish_MainParish FOREIGN KEY (MainParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Parish_Vicariate FOREIGN KEY (VicariateId) REFERENCES dbo.Vicariate (Id),
        CONSTRAINT FK_Parish_Pastor FOREIGN KEY (PastorId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_Parish_AdminUser FOREIGN KEY (AdminUserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_Parish_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Parish_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id)
    );
    CREATE UNIQUE INDEX UX_Parish_DioceseId_Code ON dbo.Parish (DioceseId, Code) INCLUDE (Name, MainParishId) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Parish_Email ON dbo.Parish (Email) WHERE IsDeleted = 0;
    CREATE INDEX IX_Parish_List ON dbo.Parish (DioceseId, Name) INCLUDE (Code, Patron, VicariateId, PastorId, EstablishedOn, City, Mobile) WHERE MainParishId IS NULL AND IsDeleted = 0;
    CREATE INDEX IX_Parish_MainParishId ON dbo.Parish (MainParishId) INCLUDE (Code, Name, Patron, EstablishedOn, Mobile, City) WHERE IsDeleted = 0;
    CREATE INDEX IX_Parish_VicariateId ON dbo.Parish (VicariateId) INCLUDE (Code, Name, PastorId, City) WHERE IsDeleted = 0;
    CREATE INDEX IX_Parish_PastorId ON dbo.Parish (PastorId);
    CREATE INDEX IX_Parish_AdminUserId ON dbo.Parish (AdminUserId);
    CREATE INDEX IX_Parish_StateId ON dbo.Parish (StateId);
    CREATE INDEX IX_Parish_CountryId ON dbo.Parish (CountryId);
END
GO

IF OBJECT_ID(N'dbo.ParishClergy', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ParishClergy
    (
        ParishId  int          NOT NULL,
        UserId    int          NOT NULL,
        RoleId    int          NOT NULL,
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_ParishClergy_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ParishClergy PRIMARY KEY CLUSTERED (ParishId, UserId, RoleId),
        CONSTRAINT FK_ParishClergy_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_ParishClergy_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_ParishClergy_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id),
        CONSTRAINT CK_ParishClergy_RoleId CHECK (RoleId IN (11, 12))
    );
    CREATE INDEX IX_ParishClergy_UserId ON dbo.ParishClergy (UserId);
    CREATE INDEX IX_ParishClergy_RoleId ON dbo.ParishClergy (RoleId);
END
GO

IF OBJECT_ID(N'dbo.FK_UserDetails_Parish', N'F') IS NULL
    ALTER TABLE dbo.UserDetails ADD CONSTRAINT FK_UserDetails_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserDetails_ParishId' AND object_id = OBJECT_ID(N'dbo.UserDetails'))
    CREATE INDEX IX_UserDetails_ParishId ON dbo.UserDetails (ParishId) WHERE IsDeleted = 0;
GO
