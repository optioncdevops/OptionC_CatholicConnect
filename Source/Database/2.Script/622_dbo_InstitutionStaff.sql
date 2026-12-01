-- Institutions, phase IN0 (Doc/Migration/Institution/README.md decisions IN8, IN10, IN25, IN32 and section 5.2): who works in an institution, and its documents. Both are in dbo
-- (IN11): the Diocese, Parish and Congregation services read them; the Institution portal writes them from phase IN3 (staff, documents) and the congregation assignment procedure
-- adds the rows of assigned religious in phase IN1 (IN25).
--   dbo.InstitutionStaff      a person with a job role in one institution. The person is one of: a parish member (MemberId, Parish.Member), a pastor (UserId), a religious person
--                             (ReligiousPersonId) or a person entered by the institution (FirstName, LastName, Email, Phone, address). PersonKey (persisted, computed) names the
--                             person whatever the source, so "one live current row per institution, person and job role" is a unique index. JobRoleId is a role of the same
--                             institution (Institution.JobRole, IN32; checked by the procedures). IsPortalAdmin marks the institution's Admin named by the owner on the create
--                             form (IN8; PHASES.md open item 1): its account and invitation are created in phase IN2. AccountUserId is the portal account once Can Sign In is on
--                             (IN10, phase IN2). CongregationAssignmentId marks a row added by a congregation assignment (IN25): one live row per assignment.
--                             A role change ends the row (DateTo) and adds a new one, so the history is never overwritten (IN29 Role And Position History).
--   dbo.InstitutionDocument   charter, recognition decree, agreements, licences (PDF, JPEG, PNG up to 5 MB, server-named under the service's own Doc_BasePath).
-- Indexes: every foreign key; the staff list by institution; the unique person / role / current row; the unique assignment; the documents by institution.
-- Depends on: 064_Parish_People.sql (Parish.Member), 072_dbo_ReligiousPerson.sql, 302_dbo_CongregationAssignment.sql, 619, 620, 621. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.InstitutionStaff', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InstitutionStaff
    (
        Id                       int           IDENTITY (1, 1) NOT NULL,
        InstitutionId            int           NOT NULL,
        MemberId                 int           NULL,
        UserId                   int           NULL,
        ReligiousPersonId        int           NULL,
        FirstName                nvarchar(100) NULL,
        LastName                 nvarchar(100) NULL,
        Email                    nvarchar(255) NULL,
        Phone                    nvarchar(20)  NULL,
        AddressLine1             nvarchar(255) NULL,
        AddressLine2             nvarchar(255) NULL,
        City                     nvarchar(100) NULL,
        StateId                  int           NULL,
        ZipCode                  nvarchar(10)  NULL,
        CountryId                int           NULL,
        JobRoleId                int           NOT NULL,
        RoleNote                 nvarchar(100) NULL,
        DateFrom                 date          NOT NULL,
        DateTo                   date          NULL,
        IsActive                 bit           NOT NULL CONSTRAINT DF_InstitutionStaff_IsActive DEFAULT (1),
        IsPortalAdmin            bit           NOT NULL CONSTRAINT DF_InstitutionStaff_IsPortalAdmin DEFAULT (0),
        AccountUserId            int           NULL,
        CongregationAssignmentId int           NULL,
        Notes                    nvarchar(1000) NULL,
        IsDeleted                bit           NOT NULL CONSTRAINT DF_InstitutionStaff_IsDeleted DEFAULT (0),
        CreatedBy                int           NULL,
        CreatedAt                datetime2(3)  NOT NULL CONSTRAINT DF_InstitutionStaff_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy                int           NULL,
        UpdatedAt                datetime2(3)  NULL,
        PersonKey AS CAST(CASE WHEN MemberId IS NOT NULL THEN N'M' + CAST(MemberId AS nvarchar(12))
                               WHEN UserId IS NOT NULL THEN N'U' + CAST(UserId AS nvarchar(12))
                               WHEN ReligiousPersonId IS NOT NULL THEN N'R' + CAST(ReligiousPersonId AS nvarchar(12))
                               WHEN Email IS NOT NULL THEN N'E' + LOWER(Email)
                               ELSE N'N' + LOWER(CONCAT(FirstName, N' ', LastName)) END AS nvarchar(260)) PERSISTED,
        CONSTRAINT PK_InstitutionStaff PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_InstitutionStaff_Institution FOREIGN KEY (InstitutionId) REFERENCES dbo.Institution (Id),
        CONSTRAINT FK_InstitutionStaff_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT FK_InstitutionStaff_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_InstitutionStaff_ReligiousPerson FOREIGN KEY (ReligiousPersonId) REFERENCES dbo.ReligiousPerson (Id),
        CONSTRAINT FK_InstitutionStaff_JobRole FOREIGN KEY (JobRoleId) REFERENCES Institution.JobRole (Id),
        CONSTRAINT FK_InstitutionStaff_AccountUser FOREIGN KEY (AccountUserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_InstitutionStaff_CongregationAssignment FOREIGN KEY (CongregationAssignmentId) REFERENCES dbo.CongregationAssignment (Id),
        CONSTRAINT FK_InstitutionStaff_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_InstitutionStaff_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT CK_InstitutionStaff_OnePerson CHECK ((CASE WHEN MemberId IS NULL THEN 0 ELSE 1 END) + (CASE WHEN UserId IS NULL THEN 0 ELSE 1 END)
                                                      + (CASE WHEN ReligiousPersonId IS NULL THEN 0 ELSE 1 END) <= 1),
        CONSTRAINT CK_InstitutionStaff_EnteredPerson CHECK (MemberId IS NOT NULL OR UserId IS NOT NULL OR ReligiousPersonId IS NOT NULL
                                                         OR (FirstName IS NOT NULL AND LastName IS NOT NULL)),
        CONSTRAINT CK_InstitutionStaff_DateTo CHECK (DateTo IS NULL OR DateTo >= DateFrom)
    );
    CREATE UNIQUE INDEX UX_InstitutionStaff_Current ON dbo.InstitutionStaff (InstitutionId, PersonKey, JobRoleId) WHERE DateTo IS NULL AND IsDeleted = 0;
    CREATE UNIQUE INDEX UX_InstitutionStaff_CongregationAssignmentId ON dbo.InstitutionStaff (CongregationAssignmentId) WHERE CongregationAssignmentId IS NOT NULL AND IsDeleted = 0;
    CREATE INDEX IX_InstitutionStaff_List ON dbo.InstitutionStaff (InstitutionId, LastName, FirstName) INCLUDE (JobRoleId, DateFrom, DateTo, IsActive, IsPortalAdmin, AccountUserId)
        WHERE IsDeleted = 0;
    CREATE INDEX IX_InstitutionStaff_MemberId ON dbo.InstitutionStaff (MemberId) WHERE MemberId IS NOT NULL;
    CREATE INDEX IX_InstitutionStaff_UserId ON dbo.InstitutionStaff (UserId) WHERE UserId IS NOT NULL;
    CREATE INDEX IX_InstitutionStaff_ReligiousPersonId ON dbo.InstitutionStaff (ReligiousPersonId) WHERE ReligiousPersonId IS NOT NULL;
    CREATE INDEX IX_InstitutionStaff_JobRoleId ON dbo.InstitutionStaff (JobRoleId);
    CREATE INDEX IX_InstitutionStaff_AccountUserId ON dbo.InstitutionStaff (AccountUserId) WHERE AccountUserId IS NOT NULL;
    CREATE INDEX IX_InstitutionStaff_StateId ON dbo.InstitutionStaff (StateId) WHERE StateId IS NOT NULL;
    CREATE INDEX IX_InstitutionStaff_CountryId ON dbo.InstitutionStaff (CountryId) WHERE CountryId IS NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.InstitutionDocument', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InstitutionDocument
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        InstitutionId    int           NOT NULL,
        DocumentTypeId   int           NOT NULL,
        Title            nvarchar(200) NOT NULL,
        DocumentDate     date          NULL,
        ValidTo          date          NULL,
        FileName         nvarchar(255) NOT NULL,
        OriginalFileName nvarchar(255) NOT NULL,
        ContentType      nvarchar(100) NOT NULL,
        SizeBytes        int           NOT NULL,
        Notes            nvarchar(500) NULL,
        IsDeleted        bit           NOT NULL CONSTRAINT DF_InstitutionDocument_IsDeleted DEFAULT (0),
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_InstitutionDocument_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy        int           NULL,
        UpdatedAt        datetime2(3)  NULL,
        CONSTRAINT PK_InstitutionDocument PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_InstitutionDocument_Institution FOREIGN KEY (InstitutionId) REFERENCES dbo.Institution (Id),
        CONSTRAINT FK_InstitutionDocument_DocumentType FOREIGN KEY (DocumentTypeId) REFERENCES dbo.InstitutionDocumentType (Id),
        CONSTRAINT CK_InstitutionDocument_ValidTo CHECK (ValidTo IS NULL OR DocumentDate IS NULL OR ValidTo >= DocumentDate),
        CONSTRAINT CK_InstitutionDocument_SizeBytes CHECK (SizeBytes > 0 AND SizeBytes <= 5242880)
    );
    CREATE INDEX IX_InstitutionDocument_List ON dbo.InstitutionDocument (InstitutionId, DocumentDate) INCLUDE (DocumentTypeId, Title, ValidTo) WHERE IsDeleted = 0;
    CREATE INDEX IX_InstitutionDocument_ValidTo ON dbo.InstitutionDocument (ValidTo) INCLUDE (InstitutionId) WHERE ValidTo IS NOT NULL AND IsDeleted = 0;
    CREATE INDEX IX_InstitutionDocument_DocumentTypeId ON dbo.InstitutionDocument (DocumentTypeId);
END
GO
