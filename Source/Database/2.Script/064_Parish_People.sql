-- The families and members of a parish (Doc/Migration/ParishPortal/MAPPING.md section 3, phase 3; decisions P12 to P20 of the module README).
-- Replaces the legacy Parish.Families (no key but the identity, 37 never-written columns), the heap Parish.FamilyUsers (merged into the member
-- row: one family per member), the member columns of dbo.UserDetails (the profile moves to Parish.Member; dbo.UserDetails keeps the sign-in
-- identity and exists only for a member given sign-in access), dbo.FamilyHistory (snapshot of every family column: replaced by the transfer
-- row), dbo.UserNotesDetails (heap) and dbo.MemberSacramentsDetails.
--   Parish.CodeCounter      the last number given per parish and kind (1 family, 2 member, 3 staff); the code is Parish.ParishSetting prefix + number (P19)
--   Parish.Family           the household: code unique per parish among live rows, e-mail unique among live families (the legacy rule), the physical
--                           address, the mailing address or IsMailingSameAsPhysical, the head (a member of the family), the mission parish, the status
--   Parish.Member           the parishioner: parish, family, the optional sign-in row (UserId), code unique per parish, profile, photo, HasPortalAccess,
--                           IsActive, IsArchived (the legacy IsDeleted = 2), soft delete
--   Parish.MemberSacrament  the free-text sacrament summary of a member (baptism, eucharist, confirmation, matrimony, anointing), one row per member (P16)
--   Parish.MemberNote       the dated notes of a member
--   Parish.FamilyTransfer   a move of a family to another parish or mission parish of the diocese (P13)
--   Parish.FamilyMemberType the members of a new family, one row each (the password travels in the row and is encrypted by the procedure)
--   Parish.IdType           a list of ids (the families of a bulk update)
-- Depends on: 013_dbo_Parish.sql, 058_Parish_SupportData.sql, 059_Parish_ParishSetting.sql, 063_dbo_PersonLookups.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_Family_ParishId_Code, UX_Family_Email, IX_Family_List (the list), IX_Member_FamilyId (the members of a family, the counts), UX_Member_ParishId_Code,
-- UX_Member_UserId, IX_Member_List (the list), IX_Member_Archived (the archived list), IX_MemberNote_MemberId, IX_FamilyTransfer_FamilyId.
-- Plan check: see .claude/phases/Parish/phase-3-people/TEST.md.

IF OBJECT_ID(N'Parish.CodeCounter', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.CodeCounter
    (
        ParishId   int     NOT NULL,
        CodeKind   tinyint NOT NULL,
        LastNumber int     NOT NULL CONSTRAINT DF_ParishCodeCounter_LastNumber DEFAULT (0),
        CONSTRAINT PK_ParishCodeCounter PRIMARY KEY CLUSTERED (ParishId, CodeKind),
        CONSTRAINT FK_ParishCodeCounter_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_ParishCodeCounter_CodeKind CHECK (CodeKind BETWEEN 1 AND 3)
    );
END
GO

IF OBJECT_ID(N'Parish.Family', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Family
    (
        Id                       int           IDENTITY (1, 1) NOT NULL,
        ParishId                 int           NOT NULL,
        MissionParishId          int           NULL,
        Code                     nvarchar(20)  NOT NULL,
        Name                     nvarchar(100) NOT NULL,
        HomePhone                nvarchar(20)  NOT NULL,
        Email                    nvarchar(255) NOT NULL,
        HeadMemberId             int           NULL,
        RegisteredOn             date          NOT NULL CONSTRAINT DF_Family_RegisteredOn DEFAULT (CAST(SYSUTCDATETIME() AS date)),
        AddressLine1             nvarchar(255) NOT NULL,
        AddressLine2             nvarchar(255) NULL,
        City                     nvarchar(100) NOT NULL,
        StateId                  int           NULL,
        ZipCode                  nvarchar(10)  NOT NULL,
        CountryId                int           NOT NULL,
        IsMailingSameAsPhysical  bit           NOT NULL CONSTRAINT DF_Family_IsMailingSameAsPhysical DEFAULT (1),
        MailingAddressLine1      nvarchar(255) NULL,
        MailingAddressLine2      nvarchar(255) NULL,
        MailingCity              nvarchar(100) NULL,
        MailingStateId           int           NULL,
        MailingZipCode           nvarchar(10)  NULL,
        MailingCountryId         int           NULL,
        IsActive                 bit           NOT NULL CONSTRAINT DF_Family_IsActive DEFAULT (1),
        InactiveOn               date          NULL,
        IsDeleted                bit           NOT NULL CONSTRAINT DF_Family_IsDeleted DEFAULT (0),
        DeletedAt                datetime2(3)  NULL,
        CreatedBy                int           NULL,
        CreatedAt                datetime2(3)  NOT NULL CONSTRAINT DF_Family_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy                int           NULL,
        UpdatedAt                datetime2(3)  NULL,
        CONSTRAINT PK_Family PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Family_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Family_MissionParish FOREIGN KEY (MissionParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Family_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Family_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT FK_Family_MailingState FOREIGN KEY (MailingStateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Family_MailingCountry FOREIGN KEY (MailingCountryId) REFERENCES dbo.Country (Id)
    );
    CREATE UNIQUE INDEX UX_Family_ParishId_Code ON Parish.Family (ParishId, Code) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Family_Email ON Parish.Family (Email) WHERE IsDeleted = 0;
    CREATE INDEX IX_Family_List ON Parish.Family (ParishId, Name) INCLUDE (Code, HomePhone, HeadMemberId, RegisteredOn, IsActive, MissionParishId) WHERE IsDeleted = 0;
    CREATE INDEX IX_Family_MissionParishId ON Parish.Family (MissionParishId) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.Member', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Member
    (
        Id                 int           IDENTITY (1, 1) NOT NULL,
        ParishId           int           NOT NULL,
        FamilyId           int           NOT NULL,
        UserId             int           NULL,
        Code               nvarchar(20)  NOT NULL,
        PrefixId           int           NULL,
        FirstName          nvarchar(100) NOT NULL,
        MiddleName         nvarchar(100) NULL,
        LastName           nvarchar(100) NOT NULL,
        DateOfBirth        date          NOT NULL,
        Gender             tinyint       NOT NULL,
        IsHispanic         bit           NULL,
        EthnicityId        int           NOT NULL,
        RelationshipTypeId int           NOT NULL,
        Email              nvarchar(255) NULL,
        Mobile             nvarchar(20)  NOT NULL,
        BloodGroupId       int           NOT NULL,
        MaritalStatus      tinyint       NULL,
        StudyLevelId       int           NULL,
        ProgramId          int           NULL,
        OccupationId       int           NULL,
        AnnualIncome       decimal(18,2) NULL,
        PhotoFileName      nvarchar(255) NULL,
        HasPortalAccess    bit           NOT NULL CONSTRAINT DF_Member_HasPortalAccess DEFAULT (0),
        IsActive           bit           NOT NULL CONSTRAINT DF_Member_IsActive DEFAULT (1),
        IsArchived         bit           NOT NULL CONSTRAINT DF_Member_IsArchived DEFAULT (0),
        ArchivedAt         datetime2(3)  NULL,
        IsDeleted          bit           NOT NULL CONSTRAINT DF_Member_IsDeleted DEFAULT (0),
        DeletedAt          datetime2(3)  NULL,
        CreatedBy          int           NULL,
        CreatedAt          datetime2(3)  NOT NULL CONSTRAINT DF_Member_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy          int           NULL,
        UpdatedAt          datetime2(3)  NULL,
        CONSTRAINT PK_Member PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Member_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Member_Family FOREIGN KEY (FamilyId) REFERENCES Parish.Family (Id),
        CONSTRAINT FK_Member_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_Member_Prefix FOREIGN KEY (PrefixId) REFERENCES dbo.Prefix (Id),
        CONSTRAINT FK_Member_Ethnicity FOREIGN KEY (EthnicityId) REFERENCES dbo.Ethnicity (Id),
        CONSTRAINT FK_Member_RelationshipType FOREIGN KEY (RelationshipTypeId) REFERENCES Parish.RelationshipType (Id),
        CONSTRAINT FK_Member_BloodGroup FOREIGN KEY (BloodGroupId) REFERENCES dbo.BloodGroup (Id),
        CONSTRAINT FK_Member_StudyLevel FOREIGN KEY (StudyLevelId) REFERENCES Parish.StudyLevel (Id),
        CONSTRAINT FK_Member_Program FOREIGN KEY (ProgramId) REFERENCES Parish.Program (Id),
        CONSTRAINT FK_Member_Occupation FOREIGN KEY (OccupationId) REFERENCES Parish.Occupation (Id),
        CONSTRAINT CK_Member_Gender CHECK (Gender IN (0, 1))
    );
    CREATE UNIQUE INDEX UX_Member_ParishId_Code ON Parish.Member (ParishId, Code) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Member_UserId ON Parish.Member (UserId) WHERE UserId IS NOT NULL;
    CREATE INDEX IX_Member_FamilyId ON Parish.Member (FamilyId) INCLUDE (Code, FirstName, MiddleName, LastName, DateOfBirth, RelationshipTypeId, Mobile, IsActive, IsArchived, HasPortalAccess, UserId) WHERE IsDeleted = 0;
    CREATE INDEX IX_Member_List ON Parish.Member (ParishId, LastName, FirstName) INCLUDE (Code, FamilyId, MiddleName, Mobile, CreatedAt, IsActive, IsArchived, HasPortalAccess, DateOfBirth, ArchivedAt) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.FK_Family_HeadMember', N'F') IS NULL
    ALTER TABLE Parish.Family ADD CONSTRAINT FK_Family_HeadMember FOREIGN KEY (HeadMemberId) REFERENCES Parish.Member (Id);
GO

IF OBJECT_ID(N'Parish.MemberSacrament', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MemberSacrament
    (
        MemberId             int           NOT NULL,
        BaptismDate          date          NULL,
        BaptismGodfather     nvarchar(50)  NULL,
        BaptismGodmother     nvarchar(50)  NULL,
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
        ConfirmationSponsor  nvarchar(150) NULL,
        MatrimonyDate        date          NULL,
        MatrimonyHusband     nvarchar(150) NULL,
        MatrimonyWife        nvarchar(150) NULL,
        MatrimonyParish      nvarchar(150) NULL,
        MatrimonyPastor      nvarchar(50)  NULL,
        MatrimonyPlace       nvarchar(150) NULL,
        MatrimonyWitness1    nvarchar(30)  NULL,
        MatrimonyWitness2    nvarchar(30)  NULL,
        AnointingDate        date          NULL,
        AnointingPlace       nvarchar(100) NULL,
        AnointingParish      nvarchar(100) NULL,
        AnointingPastor      nvarchar(50)  NULL,
        BurialPlace          nvarchar(150) NULL,
        BurialRites          nvarchar(150) NULL,
        UpdatedBy            int           NULL,
        UpdatedAt            datetime2(3)  NOT NULL CONSTRAINT DF_MemberSacrament_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_MemberSacrament PRIMARY KEY CLUSTERED (MemberId),
        CONSTRAINT FK_MemberSacrament_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id)
    );
END
GO

IF OBJECT_ID(N'Parish.MemberNote', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MemberNote
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        MemberId  int           NOT NULL,
        NoteDate  date          NOT NULL,
        Title     nvarchar(100) NULL,
        Notes     nvarchar(max) NOT NULL,
        IsDeleted bit           NOT NULL CONSTRAINT DF_MemberNote_IsDeleted DEFAULT (0),
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_MemberNote_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_MemberNote PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MemberNote_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id)
    );
    CREATE INDEX IX_MemberNote_MemberId ON Parish.MemberNote (MemberId, NoteDate DESC) INCLUDE (Title) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.FamilyTransfer', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.FamilyTransfer
    (
        Id                  int           IDENTITY (1, 1) NOT NULL,
        FamilyId            int           NOT NULL,
        FromParishId        int           NOT NULL,
        FromMissionParishId int           NULL,
        ToParishId          int           NOT NULL,
        ToMissionParishId   int           NULL,
        PastorFeedback      nvarchar(max) NOT NULL,
        TransferredAt       datetime2(3)  NOT NULL CONSTRAINT DF_FamilyTransfer_TransferredAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy           int           NULL,
        CONSTRAINT PK_FamilyTransfer PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_FamilyTransfer_Family FOREIGN KEY (FamilyId) REFERENCES Parish.Family (Id),
        CONSTRAINT FK_FamilyTransfer_FromParish FOREIGN KEY (FromParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_FamilyTransfer_ToParish FOREIGN KEY (ToParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE INDEX IX_FamilyTransfer_FamilyId ON Parish.FamilyTransfer (FamilyId, TransferredAt DESC);
END
GO

IF TYPE_ID(N'Parish.FamilyMemberType') IS NULL
    CREATE TYPE Parish.FamilyMemberType AS TABLE
    (
        RowNo              int           NOT NULL PRIMARY KEY,
        Code               nvarchar(20)  NULL,
        PrefixId           int           NULL,
        FirstName          nvarchar(100) NOT NULL,
        MiddleName         nvarchar(100) NULL,
        LastName           nvarchar(100) NOT NULL,
        DateOfBirth        date          NOT NULL,
        Gender             tinyint       NOT NULL,
        IsHispanic         bit           NULL,
        EthnicityId        int           NOT NULL,
        RelationshipTypeId int           NOT NULL,
        Email              nvarchar(255) NULL,
        Mobile             nvarchar(20)  NOT NULL,
        BloodGroupId       int           NOT NULL,
        MaritalStatus      tinyint       NULL,
        IsHead             bit           NOT NULL,
        HasPortalAccess    bit           NOT NULL,
        LoginEmail         nvarchar(255) NULL,
        Password           nvarchar(40)  NULL
    );
GO

IF TYPE_ID(N'Parish.IdType') IS NULL
    CREATE TYPE Parish.IdType AS TABLE (Id int NOT NULL PRIMARY KEY);
GO
