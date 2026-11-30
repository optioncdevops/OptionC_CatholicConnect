-- Institutions, phase IN0 (Doc/Migration/Institution/README.md decisions IN1, IN5, IN12, IN16, IN21, IN22, IN24, IN26 and section 5.2): the institution register and the
-- parishes that support an institution. Every object is in dbo (IN11).
--   dbo.Institution        one row per Catholic institution, whoever owns it. SponsorKind 1 Diocese, 2 Parish (SponsorParishId: a main or a mission parish of the diocese, IN24),
--                          3 Congregation (SponsorPresenceId: the congregation's presence in the diocese, IN5), 4 Independent Catholic (CatholicRecognitionOn, IN16); the CHECK
--                          keeps the sponsor columns in line with the kind. DioceseId is the territory and is always set. LocatedInParishId: the parish it lies in.
--                          Owner fields (IN22): Name, Code, InstitutionTypeId, the sponsor, DioceseId, LocatedInParishId, CatholicRecognitionOn, EstablishedOn, ClosedOn,
--                          ClosedReason, IsActive. Institution fields (kept from the portal, phase IN3): address, phone, e-mail, website, motto, vision, mission, logo.
--                          NameKey (persisted, computed): the name in lower case without spaces, punctuation (. , ' ’ - &) and with "saint" written "st", used by the
--                          similar-name check (IN26) and indexed with the diocese.
--   dbo.InstitutionParish  a supporting parish of a regional school (IN12): one open row (EndedOn NULL) per institution and parish among the live rows.
-- Common columns: IsDeleted, CreatedBy, CreatedAt (UTC default), UpdatedBy, UpdatedAt. Indexes: every foreign key, the list (diocese, kind) covering the list columns, the unique
-- name per diocese (live rows; the business rule "an exact duplicate name in the diocese is refused", IN26), the name key per diocese.
-- Depends on: 002_dbo_Reference.sql (dbo.Country, dbo.State), 003 (dbo.Diocese), 013_dbo_Parish.sql, 460_dbo_Congregation.sql (dbo.CongregationPresence), 582_dbo_InstitutionLookups.sql.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Institution', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Institution
    (
        Id                    int            IDENTITY (1, 1) NOT NULL,
        InstitutionTypeId     int            NOT NULL,
        Name                  nvarchar(200)  NOT NULL,
        Code                  nvarchar(20)   NULL,
        SponsorKind           tinyint        NOT NULL,
        DioceseId             int            NOT NULL,
        SponsorParishId       int            NULL,
        SponsorPresenceId     int            NULL,
        LocatedInParishId     int            NULL,
        CatholicRecognitionOn date           NULL,
        EstablishedOn         date           NULL,
        ClosedOn              date           NULL,
        ClosedReason          nvarchar(500)  NULL,
        AddressLine1          nvarchar(255)  NULL,
        AddressLine2          nvarchar(255)  NULL,
        City                  nvarchar(100)  NULL,
        StateId               int            NULL,
        ZipCode               nvarchar(10)   NULL,
        CountryId             int            NULL,
        Phone                 nvarchar(20)   NULL,
        Email                 nvarchar(255)  NULL,
        Website               nvarchar(255)  NULL,
        Motto                 nvarchar(250)  NULL,
        Vision                nvarchar(1000) NULL,
        Mission               nvarchar(1000) NULL,
        LogoFileName          nvarchar(255)  NULL,
        IsActive              bit            NOT NULL CONSTRAINT DF_Institution_IsActive DEFAULT (1),
        IsDeleted             bit            NOT NULL CONSTRAINT DF_Institution_IsDeleted DEFAULT (0),
        CreatedBy             int            NULL,
        CreatedAt             datetime2(3)   NOT NULL CONSTRAINT DF_Institution_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy             int            NULL,
        UpdatedAt             datetime2(3)   NULL,
        NameKey AS CAST(LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(N' ' + Name + N' ', N' saint ', N' st '), N'.', N''), N',', N''), N'''', N''),
                   NCHAR(8217), N''), N'-', N''), N'&', N''), N' ', N'')) AS nvarchar(200)) PERSISTED,
        CONSTRAINT PK_Institution PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Institution_InstitutionType FOREIGN KEY (InstitutionTypeId) REFERENCES dbo.InstitutionType (Id),
        CONSTRAINT FK_Institution_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Institution_SponsorParish FOREIGN KEY (SponsorParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Institution_SponsorPresence FOREIGN KEY (SponsorPresenceId) REFERENCES dbo.CongregationPresence (Id),
        CONSTRAINT FK_Institution_LocatedInParish FOREIGN KEY (LocatedInParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Institution_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Institution_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT CK_Institution_SponsorKind CHECK (SponsorKind BETWEEN 1 AND 4),
        CONSTRAINT CK_Institution_Sponsor CHECK ((SponsorKind IN (1, 4) AND SponsorParishId IS NULL AND SponsorPresenceId IS NULL)
                                              OR (SponsorKind = 2 AND SponsorParishId IS NOT NULL AND SponsorPresenceId IS NULL)
                                              OR (SponsorKind = 3 AND SponsorPresenceId IS NOT NULL AND SponsorParishId IS NULL)),
        CONSTRAINT CK_Institution_ClosedOn CHECK (ClosedOn IS NULL OR EstablishedOn IS NULL OR ClosedOn >= EstablishedOn)
    );
    CREATE UNIQUE INDEX UX_Institution_DioceseId_Name ON dbo.Institution (DioceseId, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_Institution_List ON dbo.Institution (DioceseId, SponsorKind) INCLUDE (Name, Code, InstitutionTypeId, SponsorParishId, SponsorPresenceId, LocatedInParishId,
        EstablishedOn, ClosedOn, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_Institution_DioceseId_NameKey ON dbo.Institution (DioceseId, NameKey) INCLUDE (Name, InstitutionTypeId, SponsorKind) WHERE IsDeleted = 0;
    CREATE INDEX IX_Institution_SponsorParishId ON dbo.Institution (SponsorParishId) WHERE SponsorParishId IS NOT NULL;
    CREATE INDEX IX_Institution_SponsorPresenceId ON dbo.Institution (SponsorPresenceId) WHERE SponsorPresenceId IS NOT NULL;
    CREATE INDEX IX_Institution_LocatedInParishId ON dbo.Institution (LocatedInParishId) WHERE LocatedInParishId IS NOT NULL;
    CREATE INDEX IX_Institution_InstitutionTypeId ON dbo.Institution (InstitutionTypeId);
    CREATE INDEX IX_Institution_StateId ON dbo.Institution (StateId) WHERE StateId IS NOT NULL;
    CREATE INDEX IX_Institution_CountryId ON dbo.Institution (CountryId) WHERE CountryId IS NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.InstitutionParish', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InstitutionParish
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        InstitutionId int           NOT NULL,
        ParishId      int           NOT NULL,
        StartedOn     date          NOT NULL,
        EndedOn       date          NULL,
        Notes         nvarchar(500) NULL,
        IsDeleted     bit           NOT NULL CONSTRAINT DF_InstitutionParish_IsDeleted DEFAULT (0),
        CreatedBy     int           NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_InstitutionParish_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int           NULL,
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_InstitutionParish PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_InstitutionParish_Institution FOREIGN KEY (InstitutionId) REFERENCES dbo.Institution (Id),
        CONSTRAINT FK_InstitutionParish_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_InstitutionParish_EndedOn CHECK (EndedOn IS NULL OR EndedOn >= StartedOn)
    );
    CREATE UNIQUE INDEX UX_InstitutionParish_Open ON dbo.InstitutionParish (InstitutionId, ParishId) WHERE EndedOn IS NULL AND IsDeleted = 0;
    CREATE INDEX IX_InstitutionParish_InstitutionId ON dbo.InstitutionParish (InstitutionId, StartedOn) INCLUDE (ParishId, EndedOn) WHERE IsDeleted = 0;
    CREATE INDEX IX_InstitutionParish_ParishId ON dbo.InstitutionParish (ParishId) INCLUDE (InstitutionId, EndedOn) WHERE IsDeleted = 0;
END
GO
