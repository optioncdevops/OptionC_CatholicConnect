-- 708_JobPortal_FindApply_Tables.sql
-- Job Portal, phase JP4 find and apply (2026-12-07, .claude/phases/JobPortal/phase-4-find-and-apply/PHASE.md decisions D4-1 to D4-12; Doc/Migration/JobPortal/README.md
-- JP-D6, JP-D13, JP-D15, JP-D19, JP-D20, section 4.1 rows SavedJob to ExternalApply): the tables of Saved Jobs, Recently Viewed, Easy Apply, My Applications and
-- Apply on the employer's website. The procedures are in 709 (job search), 710 (saved jobs and recently viewed), 711 (applications, seeker side) and 712
-- (external applies).
--
--   JobPortal.SavedJob                one row per account and saved job (D4-5): SavedAt. At most 200 per account (checked by usp_SavedJob_Manage 1 under the account
--                                     row lock). A row whose job is hidden stays stored and is shown again when the job becomes visible again (JP-D15).
--   JobPortal.JobView                 Recently Viewed (D4-6): one row per account and job with the last view time; usp_JobSearch_Manage 3 keeps the newest 50 per
--                                     account in the same statement that records the view.
--   JobPortal.Application             an Easy Apply application (D4-8): one per job and account (UX_Application_JobId_AccountId: a second apply, also after a
--                                     withdrawal, is refused). Status 1 Applied, 2 Shortlisted, 3 Selected, 4 Not Selected, 5 Withdrawn (enum ApplicationStatus,
--                                     D4-12; JP5 adds the poster's changes); CoverLetter (plain text up to 4,000, NULL when Hidden or not given); IsNotQualified (an
--                                     answer chose a screen-out option; never answered to the seeker); ProfileSnapshot (JSON built by the procedure from the stored
--                                     profile and the shown badges at the moment of applying, never from the request); AppliedAt; FirstViewedAt (set by the poster's
--                                     side in JP5: "Viewed by employer"); StatusChangedAt.
--   JobPortal.ApplicationAnswer       one row per answered question (QuestionId = JobPortal.JobQuestion.Id of the job): TextValue (short text, long text, link),
--                                     NumberValue, DateValue; a choice or file answer has its row with no value (the options and the file are in the tables below).
--   JobPortal.ApplicationAnswerOption the options chosen for a Yes / No, single or multiple choice answer (JobPortal.JobQuestionOption.Id).
--   JobPortal.ApplicationFile         the files of an application: Kind 1 the résumé copy (one per application, QuestionId NULL), 2 a file answer (QuestionId of a
--                                     File question, one per question); FileName (server-chosen, under Doc_BasePath\Applications; never leaves the API),
--                                     DisplayName (the name shown, from the library résumé or the upload), FileType ('pdf', 'doc', 'docx'), SizeBytes (1 to 5 MB).
--   JobPortal.ApplicationHistory      the status changes of an application (Status, ChangedAt, ChangedBy = the account that changed it): the first row is 1 Applied by
--                                     the applicant, a withdrawal adds 5 by the applicant. Poster notes are not stored here (JP5).
--   JobPortal.ExternalApply           Apply on the employer's website (D4-9, JP-D19): one row per account and job with FirstClickAt, LastClickAt, ClickCount and
--                                     AppliedAt ("I applied", NULL when not marked). JobPortal.Job.ExternalClickCount counts these rows (people, not clicks).
--
-- Deletes: an account row is never deleted by the application (it is set inactive); the cascades from JobPortal.Account only keep a hand-made delete of an account
-- from leaving its personal data (as the JP3 profile tables). SavedJob, JobView and ExternalApply also cascade from JobPortal.Job (a job is never deleted by the
-- application, only soft-deleted; a test clean-up may delete one). Application does not cascade from JobPortal.Job: a job with applications keeps them, so a
-- clean-up deletes the applications first. The children of Application cascade from it; ApplicationAnswer and ApplicationFile refer to the job's questions and
-- options without a cascade (a locked form never deletes a question, 695).
-- Indexes (rule 0.28.7, every foreign-key column has one): PK_SavedJob (AccountId, JobId) and PK_JobView (AccountId, JobId) are the isSaved look-up and the seek of
-- every write; IX_SavedJob_AccountId_SavedAt and IX_JobView_AccountId_ViewedAt the lists (newest first); IX_SavedJob_JobId, IX_JobView_JobId the job foreign keys.
-- UX_Application_JobId_AccountId (JobId, AccountId) INCLUDE (Status): one application per job and account, hasApplied, the applicant count of a job;
-- IX_Application_AccountId_AppliedAt INCLUDE (JobId, Status, FirstViewedAt): My Applications. PK_ApplicationAnswer (ApplicationId, QuestionId),
-- IX_ApplicationAnswer_QuestionId, PK_ApplicationAnswerOption (ApplicationId, QuestionId, OptionId), IX_ApplicationAnswerOption_OptionId,
-- IX_ApplicationFile_ApplicationId, UX_ApplicationFile_Resume (one résumé per application), UX_ApplicationFile_Question (one file per question),
-- IX_ApplicationFile_QuestionId (filtered), IX_ApplicationHistory_ApplicationId (ApplicationId, ChangedAt), IX_ApplicationHistory_ChangedBy,
-- PK_ExternalApply (AccountId, JobId), IX_ExternalApply_JobId, IX_ExternalApply_AccountId_AppliedAt (filtered on AppliedAt IS NOT NULL: kind 2 of My Applications).
-- Depends on: 672_JobPortal_Schema.sql, 674_JobPortal_Account.sql, 691_JobPortal_Job.sql, 694_JobPortal_ApplicationForm.sql (JobQuestion, JobQuestionOption).
-- Check: Source/Tests/Database/JobPortal/phase-4-find-and-apply/. Safe to run more than once. Run with sqlcmd -C -I -b (filtered indexes need QUOTED_IDENTIFIER ON).

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'JobPortal.SavedJob', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.SavedJob
    (
        AccountId int          NOT NULL,
        JobId     int          NOT NULL,
        SavedAt   datetime2(3) NOT NULL CONSTRAINT DF_SavedJob_SavedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_SavedJob PRIMARY KEY CLUSTERED (AccountId, JobId),
        CONSTRAINT FK_SavedJob_Account FOREIGN KEY (AccountId) REFERENCES JobPortal.Account (Id) ON DELETE CASCADE,
        CONSTRAINT FK_SavedJob_Job FOREIGN KEY (JobId) REFERENCES JobPortal.Job (Id) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.SavedJob') AND name = N'IX_SavedJob_AccountId_SavedAt')
    CREATE INDEX IX_SavedJob_AccountId_SavedAt ON JobPortal.SavedJob (AccountId, SavedAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.SavedJob') AND name = N'IX_SavedJob_JobId')
    CREATE INDEX IX_SavedJob_JobId ON JobPortal.SavedJob (JobId);
GO

IF OBJECT_ID(N'JobPortal.JobView', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.JobView
    (
        AccountId int          NOT NULL,
        JobId     int          NOT NULL,
        ViewedAt  datetime2(3) NOT NULL,
        CONSTRAINT PK_JobView PRIMARY KEY CLUSTERED (AccountId, JobId),
        CONSTRAINT FK_JobView_Account FOREIGN KEY (AccountId) REFERENCES JobPortal.Account (Id) ON DELETE CASCADE,
        CONSTRAINT FK_JobView_Job FOREIGN KEY (JobId) REFERENCES JobPortal.Job (Id) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.JobView') AND name = N'IX_JobView_AccountId_ViewedAt')
    CREATE INDEX IX_JobView_AccountId_ViewedAt ON JobPortal.JobView (AccountId, ViewedAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.JobView') AND name = N'IX_JobView_JobId')
    CREATE INDEX IX_JobView_JobId ON JobPortal.JobView (JobId);
GO

IF OBJECT_ID(N'JobPortal.Application', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.Application
    (
        Id              int            IDENTITY(1, 1) NOT NULL,
        JobId           int            NOT NULL,
        AccountId       int            NOT NULL,
        Status          tinyint        NOT NULL CONSTRAINT DF_Application_Status DEFAULT (1),
        CoverLetter     nvarchar(4000) NULL,
        IsNotQualified  bit            NOT NULL CONSTRAINT DF_Application_IsNotQualified DEFAULT (0),
        ProfileSnapshot nvarchar(max)  NOT NULL,
        AppliedAt       datetime2(3)   NOT NULL CONSTRAINT DF_Application_AppliedAt DEFAULT (SYSUTCDATETIME()),
        FirstViewedAt   datetime2(3)   NULL,
        StatusChangedAt datetime2(3)   NOT NULL CONSTRAINT DF_Application_StatusChangedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Application PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_Application_Status CHECK (Status BETWEEN 1 AND 5),
        CONSTRAINT CK_Application_ProfileSnapshot CHECK (ISJSON(ProfileSnapshot) = 1),
        CONSTRAINT FK_Application_Job FOREIGN KEY (JobId) REFERENCES JobPortal.Job (Id),
        CONSTRAINT FK_Application_Account FOREIGN KEY (AccountId) REFERENCES JobPortal.Account (Id) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Application') AND name = N'UX_Application_JobId_AccountId')
    CREATE UNIQUE INDEX UX_Application_JobId_AccountId ON JobPortal.Application (JobId, AccountId) INCLUDE (Status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Application') AND name = N'IX_Application_AccountId_AppliedAt')
    CREATE INDEX IX_Application_AccountId_AppliedAt ON JobPortal.Application (AccountId, AppliedAt) INCLUDE (JobId, Status, FirstViewedAt);
GO

IF OBJECT_ID(N'JobPortal.ApplicationAnswer', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.ApplicationAnswer
    (
        ApplicationId int            NOT NULL,
        QuestionId    int            NOT NULL,
        TextValue     nvarchar(4000) NULL,
        NumberValue   decimal(19, 4) NULL,
        DateValue     date           NULL,
        CONSTRAINT PK_ApplicationAnswer PRIMARY KEY CLUSTERED (ApplicationId, QuestionId),
        CONSTRAINT FK_ApplicationAnswer_Application FOREIGN KEY (ApplicationId) REFERENCES JobPortal.Application (Id) ON DELETE CASCADE,
        CONSTRAINT FK_ApplicationAnswer_JobQuestion FOREIGN KEY (QuestionId) REFERENCES JobPortal.JobQuestion (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationAnswer') AND name = N'IX_ApplicationAnswer_QuestionId')
    CREATE INDEX IX_ApplicationAnswer_QuestionId ON JobPortal.ApplicationAnswer (QuestionId);
GO

IF OBJECT_ID(N'JobPortal.ApplicationAnswerOption', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.ApplicationAnswerOption
    (
        ApplicationId int NOT NULL,
        QuestionId    int NOT NULL,
        OptionId      int NOT NULL,
        CONSTRAINT PK_ApplicationAnswerOption PRIMARY KEY CLUSTERED (ApplicationId, QuestionId, OptionId),
        CONSTRAINT FK_ApplicationAnswerOption_ApplicationAnswer FOREIGN KEY (ApplicationId, QuestionId) REFERENCES JobPortal.ApplicationAnswer (ApplicationId, QuestionId) ON DELETE CASCADE,
        CONSTRAINT FK_ApplicationAnswerOption_JobQuestionOption FOREIGN KEY (OptionId) REFERENCES JobPortal.JobQuestionOption (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationAnswerOption') AND name = N'IX_ApplicationAnswerOption_OptionId')
    CREATE INDEX IX_ApplicationAnswerOption_OptionId ON JobPortal.ApplicationAnswerOption (OptionId);
GO

IF OBJECT_ID(N'JobPortal.ApplicationFile', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.ApplicationFile
    (
        Id            int           IDENTITY(1, 1) NOT NULL,
        ApplicationId int           NOT NULL,
        Kind          tinyint       NOT NULL,
        QuestionId    int           NULL,
        FileName      nvarchar(100) NOT NULL,
        DisplayName   nvarchar(255) NOT NULL,
        FileType      varchar(4)    NOT NULL,
        SizeBytes     int           NOT NULL,
        CONSTRAINT PK_ApplicationFile PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_ApplicationFile_Kind CHECK ((Kind = 1 AND QuestionId IS NULL) OR (Kind = 2 AND QuestionId IS NOT NULL)),
        CONSTRAINT CK_ApplicationFile_FileType CHECK (FileType IN ('pdf', 'doc', 'docx')),
        CONSTRAINT CK_ApplicationFile_SizeBytes CHECK (SizeBytes BETWEEN 1 AND 5242880),
        CONSTRAINT FK_ApplicationFile_Application FOREIGN KEY (ApplicationId) REFERENCES JobPortal.Application (Id) ON DELETE CASCADE,
        CONSTRAINT FK_ApplicationFile_JobQuestion FOREIGN KEY (QuestionId) REFERENCES JobPortal.JobQuestion (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationFile') AND name = N'IX_ApplicationFile_ApplicationId')
    CREATE INDEX IX_ApplicationFile_ApplicationId ON JobPortal.ApplicationFile (ApplicationId) INCLUDE (Kind, QuestionId, DisplayName);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationFile') AND name = N'UX_ApplicationFile_Resume')
    CREATE UNIQUE INDEX UX_ApplicationFile_Resume ON JobPortal.ApplicationFile (ApplicationId) WHERE Kind = 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationFile') AND name = N'UX_ApplicationFile_Question')
    CREATE UNIQUE INDEX UX_ApplicationFile_Question ON JobPortal.ApplicationFile (ApplicationId, QuestionId) WHERE QuestionId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationFile') AND name = N'IX_ApplicationFile_QuestionId')
    CREATE INDEX IX_ApplicationFile_QuestionId ON JobPortal.ApplicationFile (QuestionId) WHERE QuestionId IS NOT NULL;
GO

IF OBJECT_ID(N'JobPortal.ApplicationHistory', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.ApplicationHistory
    (
        Id            int          IDENTITY(1, 1) NOT NULL,
        ApplicationId int          NOT NULL,
        Status        tinyint      NOT NULL,
        ChangedAt     datetime2(3) NOT NULL CONSTRAINT DF_ApplicationHistory_ChangedAt DEFAULT (SYSUTCDATETIME()),
        ChangedBy     int          NOT NULL,
        CONSTRAINT PK_ApplicationHistory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_ApplicationHistory_Status CHECK (Status BETWEEN 1 AND 5),
        CONSTRAINT FK_ApplicationHistory_Application FOREIGN KEY (ApplicationId) REFERENCES JobPortal.Application (Id) ON DELETE CASCADE,
        CONSTRAINT FK_ApplicationHistory_ChangedBy FOREIGN KEY (ChangedBy) REFERENCES JobPortal.Account (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationHistory') AND name = N'IX_ApplicationHistory_ApplicationId')
    CREATE INDEX IX_ApplicationHistory_ApplicationId ON JobPortal.ApplicationHistory (ApplicationId, ChangedAt) INCLUDE (Status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationHistory') AND name = N'IX_ApplicationHistory_ChangedBy')
    CREATE INDEX IX_ApplicationHistory_ChangedBy ON JobPortal.ApplicationHistory (ChangedBy);
GO

IF OBJECT_ID(N'JobPortal.ExternalApply', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.ExternalApply
    (
        AccountId    int          NOT NULL,
        JobId        int          NOT NULL,
        FirstClickAt datetime2(3) NOT NULL,
        LastClickAt  datetime2(3) NOT NULL,
        ClickCount   int          NOT NULL CONSTRAINT DF_ExternalApply_ClickCount DEFAULT (1),
        AppliedAt    datetime2(3) NULL,
        CONSTRAINT PK_ExternalApply PRIMARY KEY CLUSTERED (AccountId, JobId),
        CONSTRAINT CK_ExternalApply_ClickCount CHECK (ClickCount >= 1),
        CONSTRAINT FK_ExternalApply_Account FOREIGN KEY (AccountId) REFERENCES JobPortal.Account (Id) ON DELETE CASCADE,
        CONSTRAINT FK_ExternalApply_Job FOREIGN KEY (JobId) REFERENCES JobPortal.Job (Id) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ExternalApply') AND name = N'IX_ExternalApply_JobId')
    CREATE INDEX IX_ExternalApply_JobId ON JobPortal.ExternalApply (JobId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ExternalApply') AND name = N'IX_ExternalApply_AccountId_AppliedAt')
    CREATE INDEX IX_ExternalApply_AccountId_AppliedAt ON JobPortal.ExternalApply (AccountId, AppliedAt) WHERE AppliedAt IS NOT NULL;
GO
