-- Religious Congregations, phase RC4 (Doc/Migration/ReligiousCongregation/README.md sections 5.1 and 5.3, decisions RC4, RC7, RC8, owner answers Q1 and Q2): where a member lives
-- and works, and when a member is away. Every object is in dbo (RC4); the rows are written by the Diocese portal through DPCommon (procedures in script 303).
--   dbo.CongregationRole          lookup (fixed ids, MERGE), AppliesTo 1 House / 2 Ministry. House: 1 Local Superior, 2 Assistant Superior, 3 Bursar, 4 Formator, 5 Novice Director,
--                                 6 Vocation Director, 7 Member. Ministry: 8 Pastor, 9 Associate Pastor, 10 Chaplain, 11 Principal, 12 Teacher, 13 Administrator, 14 Nurse,
--                                 15 Pastoral Associate, 16 Director Of Religious Education, 17 Youth Minister, 18 Parish Secretary, 19 Other (the assignment then needs a RoleNote).
--   dbo.AbsencePurpose            lookup (fixed ids, MERGE): 1 Higher Studies, 2 Mission Assignment, 3 Official / Congregation Business, 4 Sabbatical / Renewal, 5 Medical Treatment,
--                                 6 Home Leave / Family Visit, 7 Retreat / Chapter Meeting, 8 Other.
--   dbo.CongregationAssignment    (RC7) one assignment of a member. AssignmentKind 1 Residence (HouseId: a house of the member's own presence), 2 Congregation Work (WorkId: a
--                                 work of any presence of the diocese; dbo.CongregationWork comes with phase RC5, so WorkId has NO foreign key yet and the procedure refuses kind 2
--                                 until RC5 adds the table, the foreign key FK_CongregationAssignment_CongregationWork and a new procedure version), 3 Parish Institution
--                                 (ParishInstitutionId: Parish.Institution of a parish of the diocese), 4 Parish Ministry (ParishId: a parish of the diocese), 5 Diocesan
--                                 Institution Or Office (PlaceName, optional PlaceCity; owner answer Q1: free text), 6 Other / External (PlaceName, optional PlaceCity and
--                                 PlaceCountryId). CK_CongregationAssignment_Target: exactly the target columns of the kind are filled. RoleId: a House role for kind 1, a
--                                 Ministry role otherwise (checked by the procedure); RoleNote is required for the role Other (procedure). IsTemporary with ExpectedEndDate
--                                 (required when temporary, none otherwise, not before StartDate; CHECK). EndDate null = current; not before StartDate (CHECK). One current
--                                 residence per member: UX_CongregationAssignment_CurrentResidence (filtered unique index). The diocese of the targets is checked by the
--                                 procedure (the house must be a live house of the member's own presence).
--   dbo.CongregationAbsence       (RC8, owner answer Q2: record only, no approval) one stay away of a member: purpose, country (dbo.Country, required), city, host institution,
--                                 address abroad, contact phone and e-mail, StartDate, ExpectedReturnDate, ReturnDate, notes. The return dates are not before the start (CHECK).
--                                 Absences of one member do not overlap (procedure). The status (Planned, Away, Overdue, Returned) and "abroad" (the country differs from the
--                                 diocese's dbo.Diocese.CountryId) are computed on read against the server date, never stored. The member keeps the residence while away.
-- Common columns: IsDeleted, CreatedBy, CreatedAt (UTC default), UpdatedBy, UpdatedAt. Indexes: every foreign key (and WorkId, ready for RC5), every list filter and sort column.
-- Depends on: 002_dbo_Reference.sql (dbo.Country), 013_dbo_Parish.sql, the Parish.Institution script, 149_dbo_CongregationHouse.sql, 153_dbo_CongregationMember.sql.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

IF OBJECT_ID(N'dbo.CongregationRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationRole
    (
        Id        int           NOT NULL,
        Name      nvarchar(100) NOT NULL,
        AppliesTo tinyint       NOT NULL,
        IsActive  bit           NOT NULL CONSTRAINT DF_CongregationRole_IsActive DEFAULT (1),
        CONSTRAINT PK_CongregationRole PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_CongregationRole_AppliesTo CHECK (AppliesTo IN (1, 2))
    );
END
GO

MERGE dbo.CongregationRole AS target
USING (VALUES
    (1, N'Local Superior', 1), (2, N'Assistant Superior', 1), (3, N'Bursar', 1), (4, N'Formator', 1), (5, N'Novice Director', 1), (6, N'Vocation Director', 1), (7, N'Member', 1),
    (8, N'Pastor', 2), (9, N'Associate Pastor', 2), (10, N'Chaplain', 2), (11, N'Principal', 2), (12, N'Teacher', 2), (13, N'Administrator', 2), (14, N'Nurse', 2),
    (15, N'Pastoral Associate', 2), (16, N'Director Of Religious Education', 2), (17, N'Youth Minister', 2), (18, N'Parish Secretary', 2), (19, N'Other', 2)
) AS source (Id, Name, AppliesTo)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.AppliesTo <> source.AppliesTo) THEN UPDATE SET Name = source.Name, AppliesTo = source.AppliesTo
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, AppliesTo) VALUES (source.Id, source.Name, source.AppliesTo);
GO

IF OBJECT_ID(N'dbo.AbsencePurpose', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AbsencePurpose
    (
        Id       int           NOT NULL,
        Name     nvarchar(100) NOT NULL,
        IsActive bit           NOT NULL CONSTRAINT DF_AbsencePurpose_IsActive DEFAULT (1),
        CONSTRAINT PK_AbsencePurpose PRIMARY KEY CLUSTERED (Id)
    );
END
GO

MERGE dbo.AbsencePurpose AS target
USING (VALUES
    (1, N'Higher Studies'), (2, N'Mission Assignment'), (3, N'Official / Congregation Business'), (4, N'Sabbatical / Renewal'), (5, N'Medical Treatment'),
    (6, N'Home Leave / Family Visit'), (7, N'Retreat / Chapter Meeting'), (8, N'Other')
) AS source (Id, Name)
ON target.Id = source.Id
WHEN MATCHED AND target.Name <> source.Name THEN UPDATE SET Name = source.Name
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name) VALUES (source.Id, source.Name);
GO

IF OBJECT_ID(N'dbo.CongregationAssignment', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationAssignment
    (
        Id                  int            IDENTITY (1, 1) NOT NULL,
        MemberId            int            NOT NULL,
        AssignmentKind      tinyint        NOT NULL,
        HouseId             int            NULL,
        WorkId              int            NULL,
        ParishInstitutionId int            NULL,
        ParishId            int            NULL,
        PlaceName           nvarchar(200)  NULL,
        PlaceCity           nvarchar(100)  NULL,
        PlaceCountryId      int            NULL,
        RoleId              int            NOT NULL,
        RoleNote            nvarchar(100)  NULL,
        IsTemporary         bit            NOT NULL CONSTRAINT DF_CongregationAssignment_IsTemporary DEFAULT (0),
        ExpectedEndDate     date           NULL,
        StartDate           date           NOT NULL,
        EndDate             date           NULL,
        Notes               nvarchar(1000) NULL,
        IsDeleted           bit            NOT NULL CONSTRAINT DF_CongregationAssignment_IsDeleted DEFAULT (0),
        CreatedBy           int            NULL,
        CreatedAt           datetime2(3)   NOT NULL CONSTRAINT DF_CongregationAssignment_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy           int            NULL,
        UpdatedAt           datetime2(3)   NULL,
        CONSTRAINT PK_CongregationAssignment PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationAssignment_CongregationMember FOREIGN KEY (MemberId) REFERENCES dbo.CongregationMember (Id),
        CONSTRAINT FK_CongregationAssignment_CongregationHouse FOREIGN KEY (HouseId) REFERENCES dbo.CongregationHouse (Id),
        CONSTRAINT FK_CongregationAssignment_Institution FOREIGN KEY (ParishInstitutionId) REFERENCES Parish.Institution (Id),
        CONSTRAINT FK_CongregationAssignment_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_CongregationAssignment_Country FOREIGN KEY (PlaceCountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT FK_CongregationAssignment_CongregationRole FOREIGN KEY (RoleId) REFERENCES dbo.CongregationRole (Id),
        CONSTRAINT CK_CongregationAssignment_Kind CHECK (AssignmentKind BETWEEN 1 AND 6),
        CONSTRAINT CK_CongregationAssignment_Target CHECK (
               (AssignmentKind = 1 AND HouseId IS NOT NULL AND WorkId IS NULL AND ParishInstitutionId IS NULL AND ParishId IS NULL AND PlaceName IS NULL AND PlaceCity IS NULL AND PlaceCountryId IS NULL)
            OR (AssignmentKind = 2 AND HouseId IS NULL AND WorkId IS NOT NULL AND ParishInstitutionId IS NULL AND ParishId IS NULL AND PlaceName IS NULL AND PlaceCity IS NULL AND PlaceCountryId IS NULL)
            OR (AssignmentKind = 3 AND HouseId IS NULL AND WorkId IS NULL AND ParishInstitutionId IS NOT NULL AND ParishId IS NULL AND PlaceName IS NULL AND PlaceCity IS NULL AND PlaceCountryId IS NULL)
            OR (AssignmentKind = 4 AND HouseId IS NULL AND WorkId IS NULL AND ParishInstitutionId IS NULL AND ParishId IS NOT NULL AND PlaceName IS NULL AND PlaceCity IS NULL AND PlaceCountryId IS NULL)
            OR (AssignmentKind = 5 AND HouseId IS NULL AND WorkId IS NULL AND ParishInstitutionId IS NULL AND ParishId IS NULL AND PlaceName IS NOT NULL AND PlaceCountryId IS NULL)
            OR (AssignmentKind = 6 AND HouseId IS NULL AND WorkId IS NULL AND ParishInstitutionId IS NULL AND ParishId IS NULL AND PlaceName IS NOT NULL)),
        CONSTRAINT CK_CongregationAssignment_Temporary CHECK ((IsTemporary = 1 AND ExpectedEndDate IS NOT NULL AND ExpectedEndDate >= StartDate) OR (IsTemporary = 0 AND ExpectedEndDate IS NULL)),
        CONSTRAINT CK_CongregationAssignment_EndDate CHECK (EndDate IS NULL OR EndDate >= StartDate)
    );
    CREATE UNIQUE INDEX UX_CongregationAssignment_CurrentResidence ON dbo.CongregationAssignment (MemberId) INCLUDE (HouseId, RoleId, StartDate)
        WHERE AssignmentKind = 1 AND EndDate IS NULL AND IsDeleted = 0;
    CREATE INDEX IX_CongregationAssignment_MemberId ON dbo.CongregationAssignment (MemberId, StartDate)
        INCLUDE (AssignmentKind, RoleId, IsTemporary, ExpectedEndDate, EndDate) WHERE IsDeleted = 0;
    CREATE INDEX IX_CongregationAssignment_HouseId ON dbo.CongregationAssignment (HouseId) INCLUDE (MemberId, RoleId, EndDate, IsDeleted) WHERE HouseId IS NOT NULL;
    CREATE INDEX IX_CongregationAssignment_WorkId ON dbo.CongregationAssignment (WorkId) INCLUDE (MemberId, EndDate, IsDeleted) WHERE WorkId IS NOT NULL;
    CREATE INDEX IX_CongregationAssignment_ParishInstitutionId ON dbo.CongregationAssignment (ParishInstitutionId) INCLUDE (MemberId, EndDate, IsDeleted) WHERE ParishInstitutionId IS NOT NULL;
    CREATE INDEX IX_CongregationAssignment_ParishId ON dbo.CongregationAssignment (ParishId) INCLUDE (MemberId, EndDate, IsDeleted) WHERE ParishId IS NOT NULL;
    CREATE INDEX IX_CongregationAssignment_PlaceCountryId ON dbo.CongregationAssignment (PlaceCountryId) WHERE PlaceCountryId IS NOT NULL;
    CREATE INDEX IX_CongregationAssignment_RoleId ON dbo.CongregationAssignment (RoleId);
    CREATE INDEX IX_CongregationAssignment_TemporaryOpen ON dbo.CongregationAssignment (ExpectedEndDate) INCLUDE (MemberId)
        WHERE IsTemporary = 1 AND EndDate IS NULL AND IsDeleted = 0;
END
GO

IF OBJECT_ID(N'dbo.CongregationAbsence', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationAbsence
    (
        Id                 int            IDENTITY (1, 1) NOT NULL,
        MemberId           int            NOT NULL,
        AbsencePurposeId   int            NOT NULL,
        CountryId          int            NOT NULL,
        City               nvarchar(100)  NOT NULL,
        HostInstitution    nvarchar(200)  NULL,
        AddressAbroad      nvarchar(255)  NULL,
        ContactPhone       nvarchar(20)   NULL,
        ContactEmail       nvarchar(255)  NULL,
        StartDate          date           NOT NULL,
        ExpectedReturnDate date           NULL,
        ReturnDate         date           NULL,
        Notes              nvarchar(1000) NULL,
        IsDeleted          bit            NOT NULL CONSTRAINT DF_CongregationAbsence_IsDeleted DEFAULT (0),
        CreatedBy          int            NULL,
        CreatedAt          datetime2(3)   NOT NULL CONSTRAINT DF_CongregationAbsence_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy          int            NULL,
        UpdatedAt          datetime2(3)   NULL,
        CONSTRAINT PK_CongregationAbsence PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationAbsence_CongregationMember FOREIGN KEY (MemberId) REFERENCES dbo.CongregationMember (Id),
        CONSTRAINT FK_CongregationAbsence_AbsencePurpose FOREIGN KEY (AbsencePurposeId) REFERENCES dbo.AbsencePurpose (Id),
        CONSTRAINT FK_CongregationAbsence_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT CK_CongregationAbsence_ExpectedReturnDate CHECK (ExpectedReturnDate IS NULL OR ExpectedReturnDate >= StartDate),
        CONSTRAINT CK_CongregationAbsence_ReturnDate CHECK (ReturnDate IS NULL OR ReturnDate >= StartDate)
    );
    CREATE INDEX IX_CongregationAbsence_MemberId ON dbo.CongregationAbsence (MemberId, StartDate)
        INCLUDE (AbsencePurposeId, CountryId, ExpectedReturnDate, ReturnDate) WHERE IsDeleted = 0;
    CREATE INDEX IX_CongregationAbsence_Open ON dbo.CongregationAbsence (MemberId) INCLUDE (StartDate, ExpectedReturnDate, CountryId) WHERE ReturnDate IS NULL AND IsDeleted = 0;
    CREATE INDEX IX_CongregationAbsence_AbsencePurposeId ON dbo.CongregationAbsence (AbsencePurposeId);
    CREATE INDEX IX_CongregationAbsence_CountryId ON dbo.CongregationAbsence (CountryId);
END
GO
