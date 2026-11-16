-- The detail tables of the people the Diocese portal manages (Doc/Migration/DiocesePortal/MAPPING.md rows 3.1 to 3.6 and, in phase 4, 4.x staff): pastors, religious men and
-- women, seminarians. The login (e-mail, password, role, active, locked, portal access) stays in dbo.UserDetails; everything else about the person is here, one row per person,
-- written together with the account in one transaction. Replaces the legacy dbo.UserDetails columns (120 fields on one table), dbo.MemberSacramentsDetails,
-- Diocese.EducationDetails, Diocese.PriestFormationDetailsXrefId and Diocese.PriestHistoryDetailsXref (Diocese.PriestHolyOrderDetailsXrefId was never filled by any page: dropped).
-- Tables:
--   Diocese.Person            UserId (PK, the account), the profile: prefix, middle name, birth date, blood group, designation, contact e-mail (the legacy MemberEmail), mobile,
--                             consecrators, mission parish, institute, physical and mailing address (MailingSameAsAddress), photo and signature file names (never paths), notes
--   Diocese.PersonSacrament   UserId (PK): the five sacrament blocks of the Sacraments tab (baptism, eucharist, confirmation, holy orders, anointing of the sick) as columns
--   Diocese.PersonEducation   the rows of the Education tab (level, program when the level has programs, institution, year of passing, notes)
--   Diocese.PersonFormation   the rows of the Formation tab (stage, institution, from, to, place, head)
--   dbo.PriestHistory         the postings of a pastor, associate or assistant pastor: parish, role, from, to (NULL = current), who transferred. Common to all services
--                             (decision Q4): the Parish portal's Our Pastors page reads it. One open posting per person (filtered unique index).
-- Account rules kept in code, not here: the e-mail is unique among live accounts (UX_UserDetails); the contact e-mail is unique among the live people of a diocese
-- (filtered unique index below on live people, IsDeleted mirrors the account's soft delete; the legacy -97 rule without its blank and deleted-user holes); sign-in access = dbo.UserDetails.HasDiocesePortalAccess, locked out = IsLocked,
-- disabled = IsActive 0.
-- Depends on: 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 063_dbo_PersonLookups.sql, 080_Diocese_Institute.sql, 081_dbo_ClergyLookups.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: PK on UserId (profile and sacraments), UX_Person_ContactEmail (DioceseId is kept on the person so the unique index can scope by it),
-- IX_Person_InstituteId, IX_Person_MissionParishId, IX_PersonEducation_UserId, IX_PersonFormation_UserId, UX_PriestHistory_UserId_Open, IX_PriestHistory_ParishId_DateFrom,
-- IX_PriestHistory_UserId_DateFrom.

IF OBJECT_ID(N'Diocese.Person', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.Person
    (
        UserId                 int           NOT NULL,
        DioceseId              int           NOT NULL,
        PrefixId               int           NULL,
        MiddleName             nvarchar(50)  NULL,
        BirthDate              date          NULL,
        BloodGroupId           int           NULL,
        DesignationId          int           NULL,
        ContactEmail           nvarchar(255) NULL,
        Mobile                 nvarchar(20)  NULL,
        Consecrators           nvarchar(150) NULL,
        MissionParishId        int           NULL,
        InstituteId            int           NULL,
        AddressLine1           nvarchar(255) NULL,
        AddressLine2           nvarchar(255) NULL,
        City                   nvarchar(100) NULL,
        StateId                int           NULL,
        ZipCode                nvarchar(10)  NULL,
        CountryId              int           NULL,
        MailingSameAsAddress   bit           NOT NULL CONSTRAINT DF_Person_MailingSameAsAddress DEFAULT (1),
        MailingAddressLine1    nvarchar(255) NULL,
        MailingAddressLine2    nvarchar(255) NULL,
        MailingCity            nvarchar(100) NULL,
        MailingStateId         int           NULL,
        MailingZipCode         nvarchar(10)  NULL,
        MailingCountryId       int           NULL,
        PhotoFileName          nvarchar(260) NULL,
        SignatureFileName      nvarchar(260) NULL,
        Notes                  nvarchar(max) NULL,
        IsDeleted              bit           NOT NULL CONSTRAINT DF_Person_IsDeleted DEFAULT (0),
        CreatedBy              int           NULL,
        CreatedAt              datetime2(3)  NOT NULL CONSTRAINT DF_Person_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy              int           NULL,
        UpdatedAt              datetime2(3)  NULL,
        CONSTRAINT PK_Person PRIMARY KEY CLUSTERED (UserId),
        CONSTRAINT FK_Person_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_Person_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Person_Prefix FOREIGN KEY (PrefixId) REFERENCES dbo.Prefix (Id),
        CONSTRAINT FK_Person_BloodGroup FOREIGN KEY (BloodGroupId) REFERENCES dbo.BloodGroup (Id),
        CONSTRAINT FK_Person_Designation FOREIGN KEY (DesignationId) REFERENCES dbo.Designation (Id),
        CONSTRAINT FK_Person_MissionParish FOREIGN KEY (MissionParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Person_Institute FOREIGN KEY (InstituteId) REFERENCES Diocese.Institute (Id),
        CONSTRAINT FK_Person_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Person_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT FK_Person_MailingState FOREIGN KEY (MailingStateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Person_MailingCountry FOREIGN KEY (MailingCountryId) REFERENCES dbo.Country (Id)
    );
    CREATE UNIQUE INDEX UX_Person_ContactEmail ON Diocese.Person (DioceseId, ContactEmail) WHERE ContactEmail IS NOT NULL AND IsDeleted = 0;
    CREATE INDEX IX_Person_InstituteId ON Diocese.Person (InstituteId) WHERE InstituteId IS NOT NULL;
    CREATE INDEX IX_Person_MissionParishId ON Diocese.Person (MissionParishId) WHERE MissionParishId IS NOT NULL;
END
GO

IF OBJECT_ID(N'Diocese.PersonSacrament', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.PersonSacrament
    (
        UserId               int           NOT NULL,
        BaptismDate          date          NULL,
        BaptismGodFather     nvarchar(50)  NULL,
        BaptismGodMother     nvarchar(50)  NULL,
        BaptismParish        nvarchar(150) NULL,
        BaptismPastor        nvarchar(50)  NULL,
        BaptismPlace         nvarchar(150) NULL,
        EucharistDate        date          NULL,
        EucharistParish      nvarchar(150) NULL,
        EucharistPastor      nvarchar(50)  NULL,
        EucharistPlace       nvarchar(150) NULL,
        ConfirmationDate     date          NULL,
        ConfirmationParish   nvarchar(150) NULL,
        ConfirmationPastor   nvarchar(50)  NULL,
        ConfirmationPlace    nvarchar(150) NULL,
        OrdinationDate       date          NULL,
        OrdinationParish     nvarchar(150) NULL,
        OrdinationBishop     nvarchar(50)  NULL,
        OrdinationPlace      nvarchar(150) NULL,
        AnointingDate        date          NULL,
        AnointingPlace       nvarchar(100) NULL,
        AnointingParish      nvarchar(150) NULL,
        AnointingPastor      nvarchar(50)  NULL,
        BurialPlace          nvarchar(150) NULL,
        BurialRites          nvarchar(150) NULL,
        UpdatedBy            int           NULL,
        UpdatedAt            datetime2(3)  NULL,
        CONSTRAINT PK_PersonSacrament PRIMARY KEY CLUSTERED (UserId),
        CONSTRAINT FK_PersonSacrament_Person FOREIGN KEY (UserId) REFERENCES Diocese.Person (UserId)
    );
END
GO

IF OBJECT_ID(N'Diocese.PersonEducation', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.PersonEducation
    (
        Id                 int           IDENTITY (1, 1) NOT NULL,
        UserId             int           NOT NULL,
        EducationLevelId   int           NOT NULL,
        EducationProgramId int           NULL,
        Institution        nvarchar(200) NOT NULL,
        YearOfPassing      smallint      NOT NULL,
        Notes              nvarchar(max) NULL,
        CONSTRAINT PK_PersonEducation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PersonEducation_Person FOREIGN KEY (UserId) REFERENCES Diocese.Person (UserId),
        CONSTRAINT FK_PersonEducation_EducationLevel FOREIGN KEY (EducationLevelId) REFERENCES dbo.EducationLevel (Id),
        CONSTRAINT FK_PersonEducation_EducationProgram FOREIGN KEY (EducationProgramId) REFERENCES dbo.EducationProgram (Id)
    );
    CREATE INDEX IX_PersonEducation_UserId ON Diocese.PersonEducation (UserId);
END
GO

IF OBJECT_ID(N'Diocese.PersonFormation', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.PersonFormation
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        UserId           int           NOT NULL,
        FormationStageId int           NOT NULL,
        Institution      nvarchar(200) NOT NULL,
        DateFrom         date          NOT NULL,
        DateTo           date          NOT NULL,
        Place            nvarchar(150) NULL,
        Head             nvarchar(50)  NOT NULL,
        CONSTRAINT PK_PersonFormation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PersonFormation_Person FOREIGN KEY (UserId) REFERENCES Diocese.Person (UserId),
        CONSTRAINT FK_PersonFormation_FormationStage FOREIGN KEY (FormationStageId) REFERENCES dbo.FormationStage (Id),
        CONSTRAINT CK_PersonFormation_Dates CHECK (DateTo >= DateFrom)
    );
    CREATE INDEX IX_PersonFormation_UserId ON Diocese.PersonFormation (UserId);
END
GO

IF OBJECT_ID(N'dbo.PriestHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PriestHistory
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        UserId        int           NOT NULL,
        ParishId      int           NOT NULL,
        RoleId        int           NOT NULL,
        DateFrom      datetime2(3)  NOT NULL CONSTRAINT DF_PriestHistory_DateFrom DEFAULT (SYSUTCDATETIME()),
        DateTo        datetime2(3)  NULL,
        TransferredBy int           NULL,
        CONSTRAINT PK_PriestHistory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PriestHistory_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_PriestHistory_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_PriestHistory_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id),
        CONSTRAINT CK_PriestHistory_Dates CHECK (DateTo IS NULL OR DateTo >= DateFrom)
    );
    CREATE UNIQUE INDEX UX_PriestHistory_UserId_Open ON dbo.PriestHistory (UserId) WHERE DateTo IS NULL;
    CREATE INDEX IX_PriestHistory_ParishId_DateFrom ON dbo.PriestHistory (ParishId, DateFrom) INCLUDE (UserId, RoleId, DateTo);
    CREATE INDEX IX_PriestHistory_UserId_DateFrom ON dbo.PriestHistory (UserId, DateFrom) INCLUDE (ParishId, RoleId, DateTo);
END
GO
