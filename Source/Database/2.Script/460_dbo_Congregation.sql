-- Religious Congregations, phase RC0 (Doc/Migration/ReligiousCongregation/README.md sections 5.2 and 5.3, decisions RC2 to RC4): the four tables of the module's first phase.
-- Every object is in dbo (RC4): the master is written by the ParishAcutis service, the presence and the requests by the Diocese portal (DPCommon), read later by the Parish portal.
--   dbo.Congregation          one row per congregation in the whole system (global master, RC2). CongregationType 1 Men, 2 Women (the values of Diocese.Institute.ManageBy);
--                             CanonicalRight 1 Pontifical, 2 Diocesan (HomeDioceseId required when Diocesan); InstituteForm 1 Religious Institute, 2 Society Of Apostolic Life;
--                             IsClerical only for men (NULL for women, by CHECK). Name unique per type among the live rows. LogoFileName is a server-chosen file name.
--   dbo.CongregationProvince  the provinces of a congregation (name unique per congregation among the live rows), with address and contact.
--   dbo.CongregationRequest   a diocese asks Acutis to add a congregation to the master. Status 1 Pending, 2 Approved, 3 Rejected, 4 Withdrawn; one pending request per
--                             diocese, type and name (filtered unique index). CongregationId is set on approval; ReviewNote is required on reject (CHECK); LegacyInstituteId
--                             carries the Diocese.Institute row a request was made from (RC10, phase RC1). RequestedBy is a dbo.UserDetails id (diocese user), ReviewedBy a
--                             ParishAcutis.UserDetails id (Acutis user): two account tables, so neither has a foreign key.
--   dbo.CongregationPresence  the congregation in one diocese (unique per diocese among the live rows). DioceseId always comes from the token, never from the request.
--                             Status 1 Active, 2 Withdrawn (WithdrawnOn required when Withdrawn); AgreementValidTo not before AgreementSignedOn.
-- Common columns: IsDeleted, CreatedBy, CreatedAt (UTC default), UpdatedBy, UpdatedAt (the request has RequestedBy / RequestedAt in place of CreatedBy / CreatedAt).
-- Indexes: every foreign key, every list filter and sort column, every unique business key (filtered on IsDeleted = 0). IX_Congregation_List of the design has the key of the
-- unique index UX_Congregation_CongregationType_Name, so the unique index carries its INCLUDE columns instead of a second index with the same key.
-- Depends on: 002_dbo_Reference.sql (dbo.Country, dbo.State), 003_dbo_Diocese.sql, 080_Diocese_Institute.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

IF OBJECT_ID(N'dbo.Congregation', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Congregation
    (
        Id                  int            IDENTITY (1, 1) NOT NULL,
        CongregationType    tinyint        NOT NULL,
        Name                nvarchar(250)  NOT NULL,
        Abbreviation        nvarchar(20)   NULL,
        CanonicalRight      tinyint        NOT NULL,
        InstituteForm       tinyint        NOT NULL,
        IsClerical          bit            NULL,
        HomeDioceseId       int            NULL,
        Founder             nvarchar(150)  NULL,
        FoundedPlace        nvarchar(150)  NULL,
        FoundedYear         smallint       NULL,
        Charism             nvarchar(1000) NULL,
        FeastDay            nvarchar(100)  NULL,
        GeneralateAddress   nvarchar(255)  NULL,
        GeneralateCity      nvarchar(100)  NULL,
        GeneralateCountryId int            NULL,
        Website             nvarchar(255)  NULL,
        LogoFileName        nvarchar(255)  NULL,
        IsActive            bit            NOT NULL CONSTRAINT DF_Congregation_IsActive DEFAULT (1),
        IsDeleted           bit            NOT NULL CONSTRAINT DF_Congregation_IsDeleted DEFAULT (0),
        CreatedBy           int            NULL,
        CreatedAt           datetime2(3)   NOT NULL CONSTRAINT DF_Congregation_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy           int            NULL,
        UpdatedAt           datetime2(3)   NULL,
        CONSTRAINT PK_Congregation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Congregation_Diocese FOREIGN KEY (HomeDioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Congregation_Country FOREIGN KEY (GeneralateCountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT CK_Congregation_CongregationType CHECK (CongregationType IN (1, 2)),
        CONSTRAINT CK_Congregation_CanonicalRight CHECK (CanonicalRight IN (1, 2)),
        CONSTRAINT CK_Congregation_InstituteForm CHECK (InstituteForm IN (1, 2)),
        CONSTRAINT CK_Congregation_IsClerical CHECK (CongregationType = 1 OR IsClerical IS NULL),
        CONSTRAINT CK_Congregation_HomeDiocese CHECK (CanonicalRight = 1 OR HomeDioceseId IS NOT NULL),
        CONSTRAINT CK_Congregation_FoundedYear CHECK (FoundedYear IS NULL OR FoundedYear >= 1000)
    );
    CREATE UNIQUE INDEX UX_Congregation_CongregationType_Name ON dbo.Congregation (CongregationType, Name) INCLUDE (Abbreviation, CanonicalRight, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_Congregation_Name ON dbo.Congregation (Name) INCLUDE (CongregationType, Abbreviation, CanonicalRight, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_Congregation_Abbreviation ON dbo.Congregation (Abbreviation) INCLUDE (CongregationType, Name, CanonicalRight, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_Congregation_HomeDioceseId ON dbo.Congregation (HomeDioceseId);
    CREATE INDEX IX_Congregation_GeneralateCountryId ON dbo.Congregation (GeneralateCountryId);
END
GO

IF OBJECT_ID(N'dbo.CongregationProvince', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationProvince
    (
        Id                 int           IDENTITY (1, 1) NOT NULL,
        CongregationId     int           NOT NULL,
        Name               nvarchar(150) NOT NULL,
        AddressLine1       nvarchar(255) NULL,
        AddressLine2       nvarchar(255) NULL,
        City               nvarchar(100) NULL,
        StateId            int           NULL,
        ZipCode            nvarchar(10)  NULL,
        CountryId          int           NULL,
        ProvincialSuperior nvarchar(150) NULL,
        Email              nvarchar(255) NULL,
        Phone              nvarchar(20)  NULL,
        Website            nvarchar(255) NULL,
        IsActive           bit           NOT NULL CONSTRAINT DF_CongregationProvince_IsActive DEFAULT (1),
        IsDeleted          bit           NOT NULL CONSTRAINT DF_CongregationProvince_IsDeleted DEFAULT (0),
        CreatedBy          int           NULL,
        CreatedAt          datetime2(3)  NOT NULL CONSTRAINT DF_CongregationProvince_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy          int           NULL,
        UpdatedAt          datetime2(3)  NULL,
        CONSTRAINT PK_CongregationProvince PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationProvince_Congregation FOREIGN KEY (CongregationId) REFERENCES dbo.Congregation (Id),
        CONSTRAINT FK_CongregationProvince_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_CongregationProvince_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id)
    );
    CREATE UNIQUE INDEX UX_CongregationProvince_CongregationId_Name ON dbo.CongregationProvince (CongregationId, Name) INCLUDE (City, ProvincialSuperior, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_CongregationProvince_CongregationId ON dbo.CongregationProvince (CongregationId) INCLUDE (IsDeleted);
    CREATE INDEX IX_CongregationProvince_StateId ON dbo.CongregationProvince (StateId);
    CREATE INDEX IX_CongregationProvince_CountryId ON dbo.CongregationProvince (CountryId);
END
GO

IF OBJECT_ID(N'dbo.CongregationRequest', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationRequest
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        DioceseId         int            NOT NULL,
        CongregationType  tinyint        NOT NULL,
        Name              nvarchar(250)  NOT NULL,
        Abbreviation      nvarchar(20)   NULL,
        ProvinceName      nvarchar(150)  NULL,
        Website           nvarchar(255)  NULL,
        Notes             nvarchar(1000) NULL,
        Status            tinyint        NOT NULL CONSTRAINT DF_CongregationRequest_Status DEFAULT (1),
        CongregationId    int            NULL,
        LegacyInstituteId int            NULL,
        ReviewNote        nvarchar(500)  NULL,
        IsDeleted         bit            NOT NULL CONSTRAINT DF_CongregationRequest_IsDeleted DEFAULT (0),
        RequestedBy       int            NULL,
        RequestedAt       datetime2(3)   NOT NULL CONSTRAINT DF_CongregationRequest_RequestedAt DEFAULT (SYSUTCDATETIME()),
        ReviewedBy        int            NULL,
        ReviewedAt        datetime2(3)   NULL,
        UpdatedBy         int            NULL,
        UpdatedAt         datetime2(3)   NULL,
        CONSTRAINT PK_CongregationRequest PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationRequest_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_CongregationRequest_Congregation FOREIGN KEY (CongregationId) REFERENCES dbo.Congregation (Id),
        CONSTRAINT FK_CongregationRequest_Institute FOREIGN KEY (LegacyInstituteId) REFERENCES Diocese.Institute (Id),
        CONSTRAINT CK_CongregationRequest_CongregationType CHECK (CongregationType IN (1, 2)),
        CONSTRAINT CK_CongregationRequest_Status CHECK (Status IN (1, 2, 3, 4)),
        CONSTRAINT CK_CongregationRequest_Approved CHECK (Status <> 2 OR CongregationId IS NOT NULL),
        CONSTRAINT CK_CongregationRequest_Rejected CHECK (Status <> 3 OR ReviewNote IS NOT NULL)
    );
    CREATE UNIQUE INDEX UX_CongregationRequest_Pending ON dbo.CongregationRequest (DioceseId, CongregationType, Name) WHERE Status = 1 AND IsDeleted = 0;
    CREATE INDEX IX_CongregationRequest_Status_RequestedAt ON dbo.CongregationRequest (Status, RequestedAt) INCLUDE (DioceseId, CongregationType, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_CongregationRequest_DioceseId_Status ON dbo.CongregationRequest (DioceseId, Status) INCLUDE (CongregationType, Name, RequestedAt) WHERE IsDeleted = 0;
    CREATE INDEX IX_CongregationRequest_CongregationId ON dbo.CongregationRequest (CongregationId);
    CREATE INDEX IX_CongregationRequest_LegacyInstituteId ON dbo.CongregationRequest (LegacyInstituteId) WHERE LegacyInstituteId IS NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.CongregationPresence', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationPresence
    (
        Id                int           IDENTITY (1, 1) NOT NULL,
        DioceseId         int           NOT NULL,
        CongregationId    int           NOT NULL,
        ProvinceId        int           NULL,
        ArrivedOn         date          NULL,
        Status            tinyint       NOT NULL CONSTRAINT DF_CongregationPresence_Status DEFAULT (1),
        WithdrawnOn       date          NULL,
        AgreementSignedOn date          NULL,
        AgreementValidTo  date          NULL,
        ContactName       nvarchar(150) NULL,
        ContactEmail      nvarchar(255) NULL,
        ContactPhone      nvarchar(20)  NULL,
        Notes             nvarchar(max) NULL,
        IsDeleted         bit           NOT NULL CONSTRAINT DF_CongregationPresence_IsDeleted DEFAULT (0),
        CreatedBy         int           NULL,
        CreatedAt         datetime2(3)  NOT NULL CONSTRAINT DF_CongregationPresence_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int           NULL,
        UpdatedAt         datetime2(3)  NULL,
        CONSTRAINT PK_CongregationPresence PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationPresence_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_CongregationPresence_Congregation FOREIGN KEY (CongregationId) REFERENCES dbo.Congregation (Id),
        CONSTRAINT FK_CongregationPresence_CongregationProvince FOREIGN KEY (ProvinceId) REFERENCES dbo.CongregationProvince (Id),
        CONSTRAINT CK_CongregationPresence_Status CHECK (Status IN (1, 2)),
        CONSTRAINT CK_CongregationPresence_WithdrawnOn CHECK (Status <> 2 OR WithdrawnOn IS NOT NULL),
        CONSTRAINT CK_CongregationPresence_Agreement CHECK (AgreementValidTo IS NULL OR AgreementSignedOn IS NULL OR AgreementValidTo >= AgreementSignedOn)
    );
    CREATE UNIQUE INDEX UX_CongregationPresence_DioceseId_CongregationId ON dbo.CongregationPresence (DioceseId, CongregationId) INCLUDE (ProvinceId, Status) WHERE IsDeleted = 0;
    CREATE INDEX IX_CongregationPresence_List ON dbo.CongregationPresence (DioceseId, Status) INCLUDE (CongregationId, ProvinceId, ArrivedOn) WHERE IsDeleted = 0;
    CREATE INDEX IX_CongregationPresence_CongregationId ON dbo.CongregationPresence (CongregationId) INCLUDE (IsDeleted);
    CREATE INDEX IX_CongregationPresence_ProvinceId ON dbo.CongregationPresence (ProvinceId) INCLUDE (IsDeleted);
END
GO
