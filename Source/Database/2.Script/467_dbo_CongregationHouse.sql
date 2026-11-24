-- Religious Congregations, phase RC1 (Doc/Migration/ReligiousCongregation/README.md sections 5.1 and 5.3, decisions RC4 and RC13): the houses, the parish links and the
-- documents of a congregation present in a diocese, and the two lookups they use. Every object is in dbo (RC4); the rows are written by the Diocese portal through DPCommon.
--   dbo.CongregationHouseType     lookup (fixed ids, MERGE): 1 Convent, 2 Friary, 3 Monastery, 4 Residence, 5 Formation House, 6 Novitiate, 7 Retirement / Infirmary House,
--                                 8 Provincial House, 9 Other.
--   dbo.CongregationDocumentType  lookup (fixed ids, MERGE): 1 Agreement With The Diocese, 2 Bishop's Consent For A House, 3 Decree, 4 Constitutions, 5 Other.
--   dbo.CongregationHouse         a house of a presence: name unique per presence among the live rows, a house type, the parish it lies in (same diocese, checked by the
--                                 procedure), the bishop's consent, establishment and closing dates (ClosedOn not before EstablishedOn), address and contact. The local superior
--                                 is not stored: it is the current Residence assignment with the role Local Superior (phase RC4).
--   dbo.CongregationParish        a direct link of a presence to a parish of the same diocese (RC13): LinkKind 1 Serves In, 2 Entrusted (Entrusted only for a men's congregation,
--                                 checked by the procedure; AgreementValidTo only for Entrusted, by CHECK). One live open link per presence and parish, and one live open Entrusted
--                                 link per parish (two filtered unique indexes). EndedOn and AgreementValidTo are not before StartedOn.
--   dbo.CongregationDocument      a file of a presence (agreement, consent, decree, ...), optionally of one of its houses (a bishop's consent). FileName is the server-chosen
--                                 name under Doc_BasePath/Congregations/Documents; OriginalFileName is only shown; ContentType is set by the server from the checked file type.
-- Common columns: IsDeleted, CreatedBy, CreatedAt (UTC default), UpdatedBy, UpdatedAt. Indexes: every foreign key, every list filter and sort column, every unique business key
-- (filtered on IsDeleted = 0).
-- Depends on: 002_dbo_Reference.sql (dbo.Country, dbo.State), 013_dbo_Parish.sql, 460_dbo_Congregation.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

IF OBJECT_ID(N'dbo.CongregationHouseType', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationHouseType
    (
        Id       int           NOT NULL,
        Name     nvarchar(100) NOT NULL,
        IsActive bit           NOT NULL CONSTRAINT DF_CongregationHouseType_IsActive DEFAULT (1),
        CONSTRAINT PK_CongregationHouseType PRIMARY KEY CLUSTERED (Id)
    );
END
GO

MERGE dbo.CongregationHouseType AS target
USING (VALUES
    (1, N'Convent'), (2, N'Friary'), (3, N'Monastery'), (4, N'Residence'), (5, N'Formation House'), (6, N'Novitiate'), (7, N'Retirement / Infirmary House'),
    (8, N'Provincial House'), (9, N'Other')
) AS source (Id, Name)
ON target.Id = source.Id
WHEN MATCHED AND target.Name <> source.Name THEN UPDATE SET Name = source.Name
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name) VALUES (source.Id, source.Name);
GO

IF OBJECT_ID(N'dbo.CongregationDocumentType', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationDocumentType
    (
        Id       int           NOT NULL,
        Name     nvarchar(100) NOT NULL,
        IsActive bit           NOT NULL CONSTRAINT DF_CongregationDocumentType_IsActive DEFAULT (1),
        CONSTRAINT PK_CongregationDocumentType PRIMARY KEY CLUSTERED (Id)
    );
END
GO

MERGE dbo.CongregationDocumentType AS target
USING (VALUES
    (1, N'Agreement With The Diocese'), (2, N'Bishop''s Consent For A House'), (3, N'Decree'), (4, N'Constitutions'), (5, N'Other')
) AS source (Id, Name)
ON target.Id = source.Id
WHEN MATCHED AND target.Name <> source.Name THEN UPDATE SET Name = source.Name
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name) VALUES (source.Id, source.Name);
GO

IF OBJECT_ID(N'dbo.CongregationHouse', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationHouse
    (
        Id              int            IDENTITY (1, 1) NOT NULL,
        PresenceId      int            NOT NULL,
        Name            nvarchar(200)  NOT NULL,
        HouseTypeId     int            NOT NULL,
        ParishId        int            NULL,
        BishopConsentOn date           NULL,
        EstablishedOn   date           NULL,
        ClosedOn        date           NULL,
        AddressLine1    nvarchar(255)  NULL,
        AddressLine2    nvarchar(255)  NULL,
        City            nvarchar(100)  NULL,
        StateId         int            NULL,
        ZipCode         nvarchar(10)   NULL,
        CountryId       int            NULL,
        Phone           nvarchar(20)   NULL,
        Email           nvarchar(255)  NULL,
        Notes           nvarchar(1000) NULL,
        IsActive        bit            NOT NULL CONSTRAINT DF_CongregationHouse_IsActive DEFAULT (1),
        IsDeleted       bit            NOT NULL CONSTRAINT DF_CongregationHouse_IsDeleted DEFAULT (0),
        CreatedBy       int            NULL,
        CreatedAt       datetime2(3)   NOT NULL CONSTRAINT DF_CongregationHouse_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy       int            NULL,
        UpdatedAt       datetime2(3)   NULL,
        CONSTRAINT PK_CongregationHouse PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationHouse_CongregationPresence FOREIGN KEY (PresenceId) REFERENCES dbo.CongregationPresence (Id),
        CONSTRAINT FK_CongregationHouse_CongregationHouseType FOREIGN KEY (HouseTypeId) REFERENCES dbo.CongregationHouseType (Id),
        CONSTRAINT FK_CongregationHouse_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_CongregationHouse_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_CongregationHouse_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT CK_CongregationHouse_ClosedOn CHECK (ClosedOn IS NULL OR EstablishedOn IS NULL OR ClosedOn >= EstablishedOn)
    );
    CREATE UNIQUE INDEX UX_CongregationHouse_PresenceId_Name ON dbo.CongregationHouse (PresenceId, Name) INCLUDE (HouseTypeId, ParishId, City, EstablishedOn, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_CongregationHouse_ParishId ON dbo.CongregationHouse (ParishId) INCLUDE (PresenceId, IsDeleted) WHERE ParishId IS NOT NULL;
    CREATE INDEX IX_CongregationHouse_HouseTypeId ON dbo.CongregationHouse (HouseTypeId);
    CREATE INDEX IX_CongregationHouse_StateId ON dbo.CongregationHouse (StateId);
    CREATE INDEX IX_CongregationHouse_CountryId ON dbo.CongregationHouse (CountryId);
END
GO

IF OBJECT_ID(N'dbo.CongregationParish', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationParish
    (
        Id               int            IDENTITY (1, 1) NOT NULL,
        PresenceId       int            NOT NULL,
        ParishId         int            NOT NULL,
        LinkKind         tinyint        NOT NULL,
        StartedOn        date           NOT NULL,
        AgreementValidTo date           NULL,
        EndedOn          date           NULL,
        Notes            nvarchar(1000) NULL,
        IsDeleted        bit            NOT NULL CONSTRAINT DF_CongregationParish_IsDeleted DEFAULT (0),
        CreatedBy        int            NULL,
        CreatedAt        datetime2(3)   NOT NULL CONSTRAINT DF_CongregationParish_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy        int            NULL,
        UpdatedAt        datetime2(3)   NULL,
        CONSTRAINT PK_CongregationParish PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationParish_CongregationPresence FOREIGN KEY (PresenceId) REFERENCES dbo.CongregationPresence (Id),
        CONSTRAINT FK_CongregationParish_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_CongregationParish_LinkKind CHECK (LinkKind IN (1, 2)),
        CONSTRAINT CK_CongregationParish_AgreementValidTo CHECK (AgreementValidTo IS NULL OR (LinkKind = 2 AND AgreementValidTo >= StartedOn)),
        CONSTRAINT CK_CongregationParish_EndedOn CHECK (EndedOn IS NULL OR EndedOn >= StartedOn)
    );
    CREATE UNIQUE INDEX UX_CongregationParish_Open ON dbo.CongregationParish (PresenceId, ParishId) WHERE EndedOn IS NULL AND IsDeleted = 0;
    CREATE UNIQUE INDEX UX_CongregationParish_Entrusted ON dbo.CongregationParish (ParishId) INCLUDE (PresenceId) WHERE LinkKind = 2 AND EndedOn IS NULL AND IsDeleted = 0;
    CREATE INDEX IX_CongregationParish_PresenceId ON dbo.CongregationParish (PresenceId) INCLUDE (ParishId, LinkKind, StartedOn, AgreementValidTo, EndedOn) WHERE IsDeleted = 0;
    CREATE INDEX IX_CongregationParish_ParishId ON dbo.CongregationParish (ParishId) INCLUDE (PresenceId, LinkKind, EndedOn) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'dbo.CongregationDocument', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationDocument
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        PresenceId       int           NOT NULL,
        HouseId          int           NULL,
        DocumentTypeId   int           NOT NULL,
        Title            nvarchar(200) NOT NULL,
        DocumentDate     date          NULL,
        ValidTo          date          NULL,
        FileName         nvarchar(255) NOT NULL,
        OriginalFileName nvarchar(255) NOT NULL,
        ContentType      nvarchar(100) NOT NULL,
        SizeBytes        int           NOT NULL,
        IsDeleted        bit           NOT NULL CONSTRAINT DF_CongregationDocument_IsDeleted DEFAULT (0),
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_CongregationDocument_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy        int           NULL,
        UpdatedAt        datetime2(3)  NULL,
        CONSTRAINT PK_CongregationDocument PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationDocument_CongregationPresence FOREIGN KEY (PresenceId) REFERENCES dbo.CongregationPresence (Id),
        CONSTRAINT FK_CongregationDocument_CongregationHouse FOREIGN KEY (HouseId) REFERENCES dbo.CongregationHouse (Id),
        CONSTRAINT FK_CongregationDocument_CongregationDocumentType FOREIGN KEY (DocumentTypeId) REFERENCES dbo.CongregationDocumentType (Id),
        CONSTRAINT CK_CongregationDocument_ValidTo CHECK (ValidTo IS NULL OR DocumentDate IS NULL OR ValidTo >= DocumentDate),
        CONSTRAINT CK_CongregationDocument_SizeBytes CHECK (SizeBytes > 0)
    );
    CREATE INDEX IX_CongregationDocument_PresenceId ON dbo.CongregationDocument (PresenceId) INCLUDE (DocumentTypeId, HouseId, Title, DocumentDate, ValidTo) WHERE IsDeleted = 0;
    CREATE INDEX IX_CongregationDocument_HouseId ON dbo.CongregationDocument (HouseId) INCLUDE (IsDeleted) WHERE HouseId IS NOT NULL;
    CREATE INDEX IX_CongregationDocument_DocumentTypeId ON dbo.CongregationDocument (DocumentTypeId);
END
GO
