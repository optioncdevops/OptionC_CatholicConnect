-- =============================================================================================================
-- Script      : 739_Institution_StaffTracking.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN5 items IN5-1, IN5-3 to IN5-7, IN5-9 (Doc/Migration/Institution/README.md decisions IN11, IN14, IN25, IN29, IN30, section 5.5): the
--               staff tracking tables only the Institution portal reads (IN11: schema Institution). Every record keeps InstitutionId and the StaffId (dbo.InstitutionStaff)
--               it was entered on and belongs to the person of that row (PersonKey, phase decision T2), so a role change keeps it. Record keeping only (IN14): dates,
--               statuses and copies; no payroll, medical or performance data.
--   Institution.StaffCredential       a licence or certification (5.5): CredentialKind 1 Licence, 2 Certification, 3 Catechist / Religion Teacher Certification;
--                                     CredentialTypeId (737, a type of the same kind or Other: checked by 742), Number, IssuedBy (authority / issuing state), Level and
--                                     Hours (catechist), IssuedOn, ExpiresOn (NULL = does not expire), Notes, the copy (as dbo.InstitutionDocument: all four file columns
--                                     or none, at most 5 MB). Many per person.
--   Institution.StaffRecognition      an award (5.5): Title, AwardedBy, AwardedOn, MilestoneYears (5, 10 or 25 when the award confirms a suggested milestone, decision T10;
--                                     one live award per person and milestone, checked by 743), Note.
--   Institution.StaffExit             the leaving of a person (5.5): ExitOn, ExitReasonId (737), EligibleToRehire, Note. Saving it ends the person's current staff rows and
--                                     switches the login off in one transaction (744). One live row per staff row it was recorded on (a person rehired and leaving again
--                                     gets a second row on the new staff row).
--   Institution.ComplianceReminderLog the reminders sent by the daily job (746, decision T9): one row per item (ItemKind 1 safe environment, 2 credential; ItemId), due
--                                     date and threshold (90, 60, 30, 0 days left), so a threshold is never mailed twice and a new due date starts again.
-- Indexes     : every foreign key; IX_StaffCredential_InstitutionId (InstitutionId) INCLUDE (StaffId, CredentialKind, ExpiresOn) (Compliance Renewals of one institution);
--               IX_StaffCredential_ExpiresOn (ExpiresOn) INCLUDE (InstitutionId, StaffId) (the reminder job); UX_ComplianceReminderLog_Item (ItemKind, ItemId, DueOn, Threshold).
--               The person reads (741 to 744) go through IX_InstitutionStaff_PersonKey (738) and the StaffId indexes.
-- Depends on  : 620, 622, 737, 738.
-- Re-runnable : yes (IF OBJECT_ID ... IS NULL). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Institution.StaffCredential', N'U') IS NULL
BEGIN
    CREATE TABLE Institution.StaffCredential
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        InstitutionId    int           NOT NULL,
        StaffId          int           NOT NULL,
        CredentialKind   tinyint       NOT NULL,
        CredentialTypeId int           NOT NULL,
        Number           nvarchar(50)  NULL,
        IssuedBy         nvarchar(150) NULL,
        Level            nvarchar(50)  NULL,
        Hours            decimal(6, 1) NULL,
        IssuedOn         date          NULL,
        ExpiresOn        date          NULL,
        Notes            nvarchar(500) NULL,
        FileName         nvarchar(255) NULL,
        OriginalFileName nvarchar(255) NULL,
        ContentType      nvarchar(100) NULL,
        SizeBytes        int           NULL,
        IsDeleted        bit           NOT NULL CONSTRAINT DF_StaffCredential_IsDeleted DEFAULT (0),
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_StaffCredential_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy        int           NULL,
        UpdatedAt        datetime2(3)  NULL,
        CONSTRAINT PK_StaffCredential PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StaffCredential_Institution FOREIGN KEY (InstitutionId) REFERENCES dbo.Institution (Id),
        CONSTRAINT FK_StaffCredential_InstitutionStaff FOREIGN KEY (StaffId) REFERENCES dbo.InstitutionStaff (Id),
        CONSTRAINT FK_StaffCredential_CredentialType FOREIGN KEY (CredentialTypeId) REFERENCES Institution.CredentialType (Id),
        CONSTRAINT CK_StaffCredential_CredentialKind CHECK (CredentialKind IN (1, 2, 3)),
        CONSTRAINT CK_StaffCredential_Hours CHECK (Hours IS NULL OR Hours >= 0),
        CONSTRAINT CK_StaffCredential_ExpiresOn CHECK (ExpiresOn IS NULL OR IssuedOn IS NULL OR ExpiresOn >= IssuedOn),
        CONSTRAINT CK_StaffCredential_File CHECK ((FileName IS NULL AND OriginalFileName IS NULL AND ContentType IS NULL AND SizeBytes IS NULL)
                                               OR (FileName IS NOT NULL AND OriginalFileName IS NOT NULL AND ContentType IS NOT NULL AND SizeBytes > 0 AND SizeBytes <= 5242880))
    );
    CREATE INDEX IX_StaffCredential_StaffId ON Institution.StaffCredential (StaffId) WHERE IsDeleted = 0;
    CREATE INDEX IX_StaffCredential_InstitutionId ON Institution.StaffCredential (InstitutionId) INCLUDE (StaffId, CredentialKind, ExpiresOn) WHERE IsDeleted = 0;
    CREATE INDEX IX_StaffCredential_ExpiresOn ON Institution.StaffCredential (ExpiresOn) INCLUDE (InstitutionId, StaffId) WHERE IsDeleted = 0 AND ExpiresOn IS NOT NULL;
    CREATE INDEX IX_StaffCredential_CredentialTypeId ON Institution.StaffCredential (CredentialTypeId);
END
GO

IF OBJECT_ID(N'Institution.StaffRecognition', N'U') IS NULL
BEGIN
    CREATE TABLE Institution.StaffRecognition
    (
        Id             int           IDENTITY (1, 1) NOT NULL,
        InstitutionId  int           NOT NULL,
        StaffId        int           NOT NULL,
        Title          nvarchar(150) NOT NULL,
        AwardedBy      nvarchar(150) NULL,
        AwardedOn      date          NOT NULL,
        MilestoneYears tinyint       NULL,
        Note           nvarchar(500) NULL,
        IsDeleted      bit           NOT NULL CONSTRAINT DF_StaffRecognition_IsDeleted DEFAULT (0),
        CreatedBy      int           NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_StaffRecognition_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int           NULL,
        UpdatedAt      datetime2(3)  NULL,
        CONSTRAINT PK_StaffRecognition PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StaffRecognition_Institution FOREIGN KEY (InstitutionId) REFERENCES dbo.Institution (Id),
        CONSTRAINT FK_StaffRecognition_InstitutionStaff FOREIGN KEY (StaffId) REFERENCES dbo.InstitutionStaff (Id),
        CONSTRAINT CK_StaffRecognition_MilestoneYears CHECK (MilestoneYears IS NULL OR MilestoneYears IN (5, 10, 25))
    );
    CREATE INDEX IX_StaffRecognition_StaffId ON Institution.StaffRecognition (StaffId) WHERE IsDeleted = 0;
    CREATE INDEX IX_StaffRecognition_InstitutionId ON Institution.StaffRecognition (InstitutionId);
END
GO

IF OBJECT_ID(N'Institution.StaffExit', N'U') IS NULL
BEGIN
    CREATE TABLE Institution.StaffExit
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        InstitutionId    int           NOT NULL,
        StaffId          int           NOT NULL,
        ExitOn           date          NOT NULL,
        ExitReasonId     int           NOT NULL,
        EligibleToRehire bit           NOT NULL,
        Note             nvarchar(500) NULL,
        IsDeleted        bit           NOT NULL CONSTRAINT DF_StaffExit_IsDeleted DEFAULT (0),
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_StaffExit_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy        int           NULL,
        UpdatedAt        datetime2(3)  NULL,
        CONSTRAINT PK_StaffExit PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StaffExit_Institution FOREIGN KEY (InstitutionId) REFERENCES dbo.Institution (Id),
        CONSTRAINT FK_StaffExit_InstitutionStaff FOREIGN KEY (StaffId) REFERENCES dbo.InstitutionStaff (Id),
        CONSTRAINT FK_StaffExit_ExitReason FOREIGN KEY (ExitReasonId) REFERENCES Institution.ExitReason (Id)
    );
    CREATE UNIQUE INDEX UX_StaffExit_StaffId ON Institution.StaffExit (StaffId) WHERE IsDeleted = 0;
    CREATE INDEX IX_StaffExit_InstitutionId ON Institution.StaffExit (InstitutionId);
    CREATE INDEX IX_StaffExit_ExitReasonId ON Institution.StaffExit (ExitReasonId);
END
GO

IF OBJECT_ID(N'Institution.ComplianceReminderLog', N'U') IS NULL
BEGIN
    CREATE TABLE Institution.ComplianceReminderLog
    (
        Id            int          IDENTITY (1, 1) NOT NULL,
        InstitutionId int          NOT NULL,
        ItemKind      tinyint      NOT NULL,
        ItemId        int          NOT NULL,
        DueOn         date         NOT NULL,
        Threshold     smallint     NOT NULL,
        SentAt        datetime2(3) NOT NULL CONSTRAINT DF_ComplianceReminderLog_SentAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ComplianceReminderLog PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ComplianceReminderLog_Institution FOREIGN KEY (InstitutionId) REFERENCES dbo.Institution (Id),
        CONSTRAINT CK_ComplianceReminderLog_ItemKind CHECK (ItemKind IN (1, 2)),
        CONSTRAINT CK_ComplianceReminderLog_Threshold CHECK (Threshold IN (90, 60, 30, 0))
    );
    CREATE UNIQUE INDEX UX_ComplianceReminderLog_Item ON Institution.ComplianceReminderLog (ItemKind, ItemId, DueOn, Threshold);
    CREATE INDEX IX_ComplianceReminderLog_InstitutionId ON Institution.ComplianceReminderLog (InstitutionId);
END
GO
