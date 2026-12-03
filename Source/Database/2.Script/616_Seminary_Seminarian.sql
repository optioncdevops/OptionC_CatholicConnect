-- Seminary Portal: the seminarian, his application (Admissions), the admissions checklist and the common document record. URD sections 1.2, 7.3, 7.4, 8.3, 9.2, 10.1;
-- Fields and Pages sections 1 and 2. Depends on 612 to 615 (Seminary.UserAccount) and on dbo.UserDetails, dbo.ReligiousPerson, dbo.Diocese, dbo.Congregation, dbo.CongregationProvince (read only: referenced,
-- never changed). Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b. No personal data is written by this script.
--
-- Codes
--   SponsorType          1 Diocese, 2 Congregation (one sponsor per seminarian; it sees only its own seminarians and only released records).
--   Path                 1 Minor Seminary, 2 College, 3 Pre-Theology.
--   Seminarian.Status    1 Active, 2 On Leave, 3 Withdrawn, 4 Dismissed, 5 Ordained Deacon, 6 Ordained Priest, 7 Closed (minor seminarian who did not continue, or record closed).
--   ConsentStatus        0 Not Signed, 1 Signed, 2 Revoked (no release without a signed consent; revoking stops new releases).
--   Application.Source   1 Sent From Sponsor (Send To Seminary), 2 Paper Application (entered by the Admin).
--   Application.Status   1 New, 2 Missing Items, 3 Ready, 4 Accepted, 5 Returned (a return needs a reason). StartYear is the intended academic year ("2027-2028"); EducationJson holds
--                        the previous education rows ([{"School","Program","Years"}]) as the form sent them; the activity of an application is its Seminary.AuditLog rows (RecordType 1).
--   ApplicationItem      Status 1 Missing, 2 Received, 3 Waived.
--   Document.RecordType  1 Application, 2 Seminarian, 3 Evaluation, 4 Placement, 5 Petition, 6 Status Change, 7 Supervisor Evaluation (also used by Seminary.AuditLog and Seminary.Notification).
--   VerificationStatus   1 Pending, 2 Verified, 3 Rejected (a rejection needs a reason). A new version keeps the earlier one (PreviousDocumentId); nothing is overwritten.
-- Sign-in and person link: UserId is the seminarian's Seminary.UserAccount login (My Home, My Formation ...). PersonUserId / ReligiousPersonId link him to his existing person record
-- (dbo.UserDetails for a diocesan seminarian, dbo.ReligiousPerson for a religious) when one exists, read only; the name, date of
-- birth and email are kept on the row for the lists, the duplicate check and the canonical age check. Which record is the master is still open (verification report item R15).

-- ===== the seminarian =====
IF OBJECT_ID(N'Seminary.Seminarian', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Seminarian
    (
        Id                    int           IDENTITY (1, 1) NOT NULL,
        SeminaryId            int           NOT NULL,
        SeminarianNumber      nvarchar(20)  NOT NULL,
        UserId                int           NULL,
        PersonUserId          int           NULL,
        ReligiousPersonId     int           NULL,
        FirstName             nvarchar(100) NOT NULL,
        MiddleName            nvarchar(100) NULL,
        LastName              nvarchar(100) NOT NULL,
        ReligiousName         nvarchar(100) NULL,
        DateOfBirth           date          NOT NULL,
        Email                 nvarchar(256) NULL,
        Mobile                nvarchar(30)  NULL,
        SponsorType           tinyint       NOT NULL,
        SponsorDioceseId      int           NULL,
        SponsorCongregationId int           NULL,
        SponsorProvinceId     int           NULL,
        SponsorContactName    nvarchar(150) NULL,
        IsProfessedReligious  bit           NOT NULL CONSTRAINT DF_Seminarian_Professed DEFAULT (0),
        Path                  tinyint       NOT NULL,
        EntryDate             date          NOT NULL,
        CurrentStageId        tinyint       NULL,
        CurrentYearLevelId    int           NULL,
        Status                tinyint       NOT NULL CONSTRAINT DF_Seminarian_Status DEFAULT (1),
        ConsentStatus         tinyint       NOT NULL CONSTRAINT DF_Seminarian_Consent DEFAULT (0),
        ConsentSignedOn       date          NULL,
        ConsentRevokedOn      date          NULL,
        IsDeleted             bit           NOT NULL CONSTRAINT DF_Seminarian_IsDeleted DEFAULT (0),
        CreatedBy             int           NULL,
        CreatedAt             datetime2(3)  NOT NULL CONSTRAINT DF_Seminarian_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy             int           NULL,
        UpdatedAt             datetime2(3)  NULL,
        CONSTRAINT PK_Seminarian PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Seminarian_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_Seminarian_User FOREIGN KEY (UserId) REFERENCES Seminary.UserAccount (Id),
        CONSTRAINT FK_Seminarian_PersonUser FOREIGN KEY (PersonUserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_Seminarian_ReligiousPerson FOREIGN KEY (ReligiousPersonId) REFERENCES dbo.ReligiousPerson (Id),
        CONSTRAINT FK_Seminarian_SponsorDiocese FOREIGN KEY (SponsorDioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Seminarian_SponsorCongregation FOREIGN KEY (SponsorCongregationId) REFERENCES dbo.Congregation (Id),
        CONSTRAINT FK_Seminarian_SponsorProvince FOREIGN KEY (SponsorProvinceId) REFERENCES dbo.CongregationProvince (Id),
        CONSTRAINT FK_Seminarian_Stage FOREIGN KEY (CurrentStageId) REFERENCES Seminary.Stage (Id),
        CONSTRAINT FK_Seminarian_YearLevel FOREIGN KEY (CurrentYearLevelId) REFERENCES Seminary.YearLevel (Id),
        CONSTRAINT CK_Seminarian_Sponsor CHECK ((SponsorType = 1 AND SponsorDioceseId IS NOT NULL AND SponsorCongregationId IS NULL AND SponsorProvinceId IS NULL)
                                             OR (SponsorType = 2 AND SponsorCongregationId IS NOT NULL AND SponsorDioceseId IS NULL)),
        CONSTRAINT CK_Seminarian_Path CHECK (Path BETWEEN 1 AND 3),
        CONSTRAINT CK_Seminarian_Status CHECK (Status BETWEEN 1 AND 7),
        CONSTRAINT CK_Seminarian_Consent CHECK (ConsentStatus BETWEEN 0 AND 2 AND (ConsentStatus <> 1 OR ConsentSignedOn IS NOT NULL) AND (ConsentStatus <> 2 OR ConsentRevokedOn IS NOT NULL))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Seminarian') AND name = N'UX_Seminarian_Number')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Seminarian_Number ON Seminary.Seminarian (SeminaryId, SeminarianNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Seminarian') AND name = N'IX_Seminarian_List')
    CREATE NONCLUSTERED INDEX IX_Seminarian_List ON Seminary.Seminarian (SeminaryId, Status, LastName, FirstName, Id)
        INCLUDE (SeminarianNumber, CurrentStageId, CurrentYearLevelId, SponsorType, SponsorDioceseId, SponsorCongregationId, EntryDate) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Seminarian') AND name = N'IX_Seminarian_Stage')
    CREATE NONCLUSTERED INDEX IX_Seminarian_Stage ON Seminary.Seminarian (SeminaryId, CurrentStageId, Id) INCLUDE (Status, CurrentYearLevelId) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Seminarian') AND name = N'IX_Seminarian_SponsorDiocese')
    CREATE NONCLUSTERED INDEX IX_Seminarian_SponsorDiocese ON Seminary.Seminarian (SponsorDioceseId, Id) INCLUDE (SeminaryId, Status, CurrentStageId) WHERE IsDeleted = 0 AND SponsorDioceseId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Seminarian') AND name = N'IX_Seminarian_SponsorCongregation')
    CREATE NONCLUSTERED INDEX IX_Seminarian_SponsorCongregation ON Seminary.Seminarian (SponsorCongregationId, Id) INCLUDE (SeminaryId, Status, CurrentStageId) WHERE IsDeleted = 0 AND SponsorCongregationId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Seminarian') AND name = N'IX_Seminarian_User')
    CREATE NONCLUSTERED INDEX IX_Seminarian_User ON Seminary.Seminarian (UserId) INCLUDE (SeminaryId, Status) WHERE UserId IS NOT NULL AND IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Seminarian') AND name = N'IX_Seminarian_Identity')
    CREATE NONCLUSTERED INDEX IX_Seminarian_Identity ON Seminary.Seminarian (LastName, FirstName, DateOfBirth) INCLUDE (SeminaryId, Email, Status) WHERE IsDeleted = 0;
GO

-- The year level of each seminarian in each academic year (Start New Academic Year; reports by year level).
IF OBJECT_ID(N'Seminary.SeminarianYearLevel', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.SeminarianYearLevel
    (
        SeminarianId   int          NOT NULL,
        AcademicYearId int          NOT NULL,
        YearLevelId    int          NOT NULL,
        CreatedBy      int          NULL,
        CreatedAt      datetime2(3) NOT NULL CONSTRAINT DF_SeminarianYearLevel_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int          NULL,
        UpdatedAt      datetime2(3) NULL,
        CONSTRAINT PK_SeminarianYearLevel PRIMARY KEY CLUSTERED (SeminarianId, AcademicYearId),
        CONSTRAINT FK_SeminarianYearLevel_Seminarian FOREIGN KEY (SeminarianId) REFERENCES Seminary.Seminarian (Id),
        CONSTRAINT FK_SeminarianYearLevel_AcademicYear FOREIGN KEY (AcademicYearId) REFERENCES Seminary.AcademicYear (Id),
        CONSTRAINT FK_SeminarianYearLevel_YearLevel FOREIGN KEY (YearLevelId) REFERENCES Seminary.YearLevel (Id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.SeminarianYearLevel') AND name = N'IX_SeminarianYearLevel_Year')
    CREATE NONCLUSTERED INDEX IX_SeminarianYearLevel_Year ON Seminary.SeminarianYearLevel (AcademicYearId, YearLevelId, SeminarianId);
GO

-- ===== the application (Admissions) =====
IF OBJECT_ID(N'Seminary.Application', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Application
    (
        Id                     int            IDENTITY (1, 1) NOT NULL,
        SeminaryId             int            NOT NULL,
        ApplicationNumber      nvarchar(20)   NOT NULL,
        Source                 tinyint        NOT NULL,
        SentByName             nvarchar(150)  NULL,
        SentOn                 date           NULL,
        SeminarianId           int            NULL,
        PersonUserId           int            NULL,
        ReligiousPersonId      int            NULL,
        FirstName              nvarchar(100)  NOT NULL,
        MiddleName             nvarchar(100)  NULL,
        LastName               nvarchar(100)  NOT NULL,
        DateOfBirth            date           NOT NULL,
        Email                  nvarchar(256)  NULL,
        Mobile                 nvarchar(30)   NULL,
        AddressLine            nvarchar(200)  NULL,
        City                   nvarchar(100)  NULL,
        StateName              nvarchar(100)  NULL,
        HomeParish             nvarchar(200)  NULL,
        SponsorType            tinyint        NOT NULL,
        SponsorDioceseId       int            NULL,
        SponsorCongregationId  int            NULL,
        SponsorProvinceId      int            NULL,
        SponsorContact         nvarchar(150)  NULL,
        StartYear              nvarchar(20)   NOT NULL,
        IntendedStageId        tinyint        NOT NULL CONSTRAINT DF_Application_Stage DEFAULT (1),
        StartStageReason       nvarchar(500)  NULL,
        Path                   tinyint        NOT NULL,
        PriorFormation         nvarchar(1000) NULL,
        EducationJson          nvarchar(max)  NULL,
        GuardianName           nvarchar(150)  NULL,
        GuardianEmail          nvarchar(256)  NULL,
        GuardianPhone          nvarchar(30)   NULL,
        GuardianConsentOn      date           NULL,
        ApplicationDate        date           NOT NULL,
        Status                 tinyint        NOT NULL CONSTRAINT DF_Application_Status DEFAULT (1),
        ReturnReason           nvarchar(1000) NULL,
        DecidedBy              int            NULL,
        DecidedAt              datetime2(3)   NULL,
        IsDeleted              bit            NOT NULL CONSTRAINT DF_Application_IsDeleted DEFAULT (0),
        CreatedBy              int            NULL,
        CreatedAt              datetime2(3)   NOT NULL CONSTRAINT DF_Application_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy              int            NULL,
        UpdatedAt              datetime2(3)   NULL,
        CONSTRAINT PK_Application PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Application_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_Application_Seminarian FOREIGN KEY (SeminarianId) REFERENCES Seminary.Seminarian (Id),
        CONSTRAINT FK_Application_PersonUser FOREIGN KEY (PersonUserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_Application_ReligiousPerson FOREIGN KEY (ReligiousPersonId) REFERENCES dbo.ReligiousPerson (Id),
        CONSTRAINT FK_Application_SponsorDiocese FOREIGN KEY (SponsorDioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Application_SponsorCongregation FOREIGN KEY (SponsorCongregationId) REFERENCES dbo.Congregation (Id),
        CONSTRAINT FK_Application_SponsorProvince FOREIGN KEY (SponsorProvinceId) REFERENCES dbo.CongregationProvince (Id),
        CONSTRAINT FK_Application_Stage FOREIGN KEY (IntendedStageId) REFERENCES Seminary.Stage (Id),
        CONSTRAINT CK_Application_Source CHECK (Source IN (1, 2)),
        CONSTRAINT CK_Application_Sponsor CHECK ((SponsorType = 1 AND SponsorDioceseId IS NOT NULL AND SponsorCongregationId IS NULL AND SponsorProvinceId IS NULL)
                                              OR (SponsorType = 2 AND SponsorCongregationId IS NOT NULL AND SponsorDioceseId IS NULL)),
        CONSTRAINT CK_Application_Path CHECK (Path BETWEEN 1 AND 3),
        CONSTRAINT CK_Application_Status CHECK (Status BETWEEN 1 AND 5),
        CONSTRAINT CK_Application_Return CHECK (Status <> 5 OR ReturnReason IS NOT NULL),
        CONSTRAINT CK_Application_StartStage CHECK (IntendedStageId IN (1, 5) OR StartStageReason IS NOT NULL)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Application') AND name = N'UX_Application_Number')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Application_Number ON Seminary.Application (SeminaryId, ApplicationNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Application') AND name = N'IX_Application_List')
    CREATE NONCLUSTERED INDEX IX_Application_List ON Seminary.Application (SeminaryId, Status, ApplicationDate DESC, Id DESC)
        INCLUDE (ApplicationNumber, FirstName, LastName, SponsorType, SponsorDioceseId, SponsorCongregationId, Path) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Application') AND name = N'IX_Application_Identity')
    CREATE NONCLUSTERED INDEX IX_Application_Identity ON Seminary.Application (LastName, FirstName, DateOfBirth) INCLUDE (SeminaryId, Email, Status) WHERE IsDeleted = 0;
GO

-- ===== the common document record =====
IF OBJECT_ID(N'Seminary.Document', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Document
    (
        Id                 int            IDENTITY (1, 1) NOT NULL,
        SeminaryId         int            NOT NULL,
        SeminarianId       int            NULL,
        ApplicationId      int            NULL,
        RecordType         tinyint        NOT NULL,
        RecordId           int            NOT NULL,
        DocumentTypeId     int            NULL,
        DocumentName       nvarchar(200)  NOT NULL,
        StoredFileName     nvarchar(260)  NOT NULL,
        OriginalFileName   nvarchar(260)  NOT NULL,
        ContentType        nvarchar(100)  NOT NULL,
        FileSize           bigint         NOT NULL,
        VersionNumber      int            NOT NULL CONSTRAINT DF_Document_Version DEFAULT (1),
        PreviousDocumentId int            NULL,
        VerificationStatus tinyint        NOT NULL CONSTRAINT DF_Document_Verification DEFAULT (1),
        VerifiedBy         int            NULL,
        VerifiedAt         datetime2(3)   NULL,
        RejectionReason    nvarchar(500)  NULL,
        IsConfidential     bit            NOT NULL CONSTRAINT DF_Document_IsConfidential DEFAULT (0),
        IsDeleted          bit            NOT NULL CONSTRAINT DF_Document_IsDeleted DEFAULT (0),
        CreatedBy          int            NULL,
        CreatedAt          datetime2(3)   NOT NULL CONSTRAINT DF_Document_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy          int            NULL,
        UpdatedAt          datetime2(3)   NULL,
        CONSTRAINT PK_Document PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Document_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_Document_Seminarian FOREIGN KEY (SeminarianId) REFERENCES Seminary.Seminarian (Id),
        CONSTRAINT FK_Document_Application FOREIGN KEY (ApplicationId) REFERENCES Seminary.Application (Id),
        CONSTRAINT FK_Document_Type FOREIGN KEY (DocumentTypeId) REFERENCES Seminary.MasterValue (Id),
        CONSTRAINT FK_Document_Previous FOREIGN KEY (PreviousDocumentId) REFERENCES Seminary.Document (Id),
        CONSTRAINT CK_Document_RecordType CHECK (RecordType BETWEEN 1 AND 7),
        CONSTRAINT CK_Document_Verification CHECK (VerificationStatus BETWEEN 1 AND 3 AND (VerificationStatus <> 3 OR RejectionReason IS NOT NULL)),
        CONSTRAINT CK_Document_Size CHECK (FileSize > 0 AND VersionNumber >= 1)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Document') AND name = N'IX_Document_Record')
    CREATE NONCLUSTERED INDEX IX_Document_Record ON Seminary.Document (RecordType, RecordId, Id DESC) INCLUDE (DocumentTypeId, DocumentName, VersionNumber, VerificationStatus, IsConfidential) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Document') AND name = N'IX_Document_Seminarian')
    CREATE NONCLUSTERED INDEX IX_Document_Seminarian ON Seminary.Document (SeminarianId, Id DESC) WHERE SeminarianId IS NOT NULL AND IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Document') AND name = N'IX_Document_Application')
    CREATE NONCLUSTERED INDEX IX_Document_Application ON Seminary.Document (ApplicationId, Id DESC) WHERE ApplicationId IS NOT NULL AND IsDeleted = 0;
GO

-- ===== the admissions checklist =====
IF OBJECT_ID(N'Seminary.ApplicationItem', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.ApplicationItem
    (
        Id              int           IDENTITY (1, 1) NOT NULL,
        ApplicationId   int           NOT NULL,
        ChecklistItemId int           NOT NULL,
        Status          tinyint       NOT NULL CONSTRAINT DF_ApplicationItem_Status DEFAULT (1),
        ReceivedOn      date          NULL,
        ExpiresOn       date          NULL,
        DocumentId      int           NULL,
        Note            nvarchar(500) NULL,
        CreatedBy       int           NULL,
        CreatedAt       datetime2(3)  NOT NULL CONSTRAINT DF_ApplicationItem_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy       int           NULL,
        UpdatedAt       datetime2(3)  NULL,
        CONSTRAINT PK_ApplicationItem PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ApplicationItem_Application FOREIGN KEY (ApplicationId) REFERENCES Seminary.Application (Id),
        CONSTRAINT FK_ApplicationItem_Checklist FOREIGN KEY (ChecklistItemId) REFERENCES Seminary.MasterValue (Id),
        CONSTRAINT FK_ApplicationItem_Document FOREIGN KEY (DocumentId) REFERENCES Seminary.Document (Id),
        CONSTRAINT CK_ApplicationItem_Status CHECK (Status BETWEEN 1 AND 3 AND (Status <> 2 OR ReceivedOn IS NOT NULL))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.ApplicationItem') AND name = N'UX_ApplicationItem_Item')
    CREATE UNIQUE NONCLUSTERED INDEX UX_ApplicationItem_Item ON Seminary.ApplicationItem (ApplicationId, ChecklistItemId) INCLUDE (Status, ReceivedOn, ExpiresOn, DocumentId);
GO
