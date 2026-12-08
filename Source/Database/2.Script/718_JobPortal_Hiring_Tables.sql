-- 718_JobPortal_Hiring_Tables.sql
-- Job Portal, phase JP5 hiring (2026-12-07, .claude/phases/JobPortal/phase-5-hiring/PHASE.md decisions D5-1 to D5-16; Doc/Migration/JobPortal/README.md
-- JP-D10, JP-D13, JP-D16, section 4.1 rows ApplicationMessage, Interview, Notice): the tables of the poster's side of an application (applicants, notes,
-- messages, interviews) and of the in-app notices of both roles. The procedures are in 719 (applicants, poster side), 720 (messages, both sides), 721
-- (interviews), 722 (notices) and 723 (usp_Application_Manage re-created: the seeker side writes notices and cancels interviews).
--
--   JobPortal.Application.ApplicantName  computed and persisted: the first and last name of the profile snapshot (JSON_VALUE, deterministic), so the applicants
--                                        list sorts and searches by name on an index of the job and never parses JSON per row (D5-3).
--   JobPortal.ApplicationNote            the private notes of the posting unit on an application (D5-7): 1 to 1,000 characters of plain text, append-only, at most
--                                        200 per application (usp_Applicant_Manage under the Application row lock); HistoryId ties a note to the status change it was
--                                        written with (NULL for a standalone note). Never shown to the seeker.
--   JobPortal.ApplicationMessage         the thread of an application, both ways (D5-8): SenderSide 1 employer, 2 applicant; SenderAccountId (the poster colleague
--                                        or the seeker); Body 1 to 2,000 characters of plain text; SentAt; ReadAt (set when the other side opens the thread). Never
--                                        edited or deleted (safeguarding record).
--   JobPortal.Interview                  the interviews of an application (D5-9): Status 1 Proposed, 2 Accepted, 3 Another Time Asked, 4 Cancelled; StartsAt (UTC);
--                                        TimeZoneId (IANA); DurationMinutes 15 to 480; Mode 1 in person, 2 online, 3 phone with Location (1 and 3) or MeetingLink (2);
--                                        Note (the proposal), AnswerNote (the seeker's "times that suit me"), CancelNote (the poster's cancel note, ours: the contract
--                                        takes a cancel note and 4.1 had no column for it); ProposedBy / ProposedAt, AnsweredAt, CancelledBy / CancelledAt (the poster,
--                                        or the seeker whose withdraw cancelled it). UX_Interview_ApplicationId_Proposed: at most one Proposed per application (D5-10).
--   JobPortal.Notice                     the in-app notices (D5-11): one row per recipient account; Kind 1 new applications for a job (poster), 2 application
--                                        withdrawn (poster), 3 status changed (seeker), 4 new message (both), 5 interview proposed (seeker), 6 interview accepted
--                                        (poster), 7 another time asked (poster), 8 interview cancelled (seeker); JP6 widens the check with its alert kinds. No text is
--                                        stored: the API builds the sentence from the catalog. Count (kind 1 and 4 coalesce while unread); ReadAt; MailedAt (the JP6
--                                        mail switch, D5-12; NULL in JP5).
--   JobPortal.fn_UnitPosterAccount(@UnitKind, @UnitId)  the current Poster accounts of a posting unit (the inverse of fn_PosterUnit): the recipients of the poster
--                                        notices, written set-based in the transaction of the event.
--
-- Deletes. SQL Server refuses a second cascade path to the same row (error 1785), so exactly one path cascades into each table:
--   ApplicationNote, ApplicationMessage, Interview and Notice cascade from JobPortal.Application (ApplicationId); deleting an application removes its notes,
--   thread, interviews and notices in one statement (Source/Tests/Database/JobPortal/phase-5-hiring/db-test-718-tables.sql). Notice.AccountId does NOT cascade
--   (PHASE.md D5-14 asked for it, but Account -> Application -> Notice is already a cascade path to the same table): a clean-up that deletes an account deletes
--   its notices first, and a kind-1 notice (JobId, no application) is deleted before its job (Notice.JobId does not cascade either). HistoryId, InterviewId,
--   SenderAccountId, ProposedBy, CancelledBy, CreatedBy and JobId never cascade (the 708 pattern of ApplicationHistory.ChangedBy).
-- Indexes (rule 0.28.7): IX_Application_JobId_AppliedAt (the applicants list, newest or oldest first, its filters and the counts), IX_Application_JobId_ApplicantName
-- (the name sort, Id descending as the tie-breaker of D5-3); IX_ApplicationNote_ApplicationId_CreatedAt, IX_ApplicationNote_CreatedBy, IX_ApplicationNote_HistoryId
-- (filtered); IX_ApplicationMessage_ApplicationId_SentAt (the thread), IX_ApplicationMessage_Unread (filtered on ReadAt IS NULL: the unread counts),
-- IX_ApplicationMessage_SenderAccountId_SentAt (the per-account rate); UX_Interview_ApplicationId_Proposed, IX_Interview_ApplicationId_StartsAt,
-- IX_Interview_ProposedBy, IX_Interview_CancelledBy (filtered); IX_Notice_AccountId_CreatedAt (the notice list), IX_Notice_AccountId_Unread (filtered: the badge and
-- the coalescing look-up), IX_Notice_JobId, IX_Notice_ApplicationId, IX_Notice_InterviewId (filtered).
-- Depends on: 674 (Account), 675 (fn_AccountCurrent), 691 (Job), 708 (Application, ApplicationHistory).
-- Check: Source/Tests/Database/JobPortal/phase-5-hiring/. Safe to run more than once. Run with sqlcmd -C -I -b (computed and filtered indexes need
-- QUOTED_IDENTIFIER ON).

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'JobPortal.Application', N'ApplicantName') IS NULL
    ALTER TABLE JobPortal.Application
        ADD ApplicantName AS CAST(CONCAT_WS(N' ', JSON_VALUE(ProfileSnapshot, N'$.FirstName'), JSON_VALUE(ProfileSnapshot, N'$.LastName')) AS nvarchar(201)) PERSISTED;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Application') AND name = N'IX_Application_JobId_AppliedAt')
    CREATE INDEX IX_Application_JobId_AppliedAt ON JobPortal.Application (JobId, AppliedAt, Id) INCLUDE (Status, IsNotQualified, FirstViewedAt, ApplicantName, AccountId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Application') AND name = N'IX_Application_JobId_ApplicantName')
    CREATE INDEX IX_Application_JobId_ApplicantName ON JobPortal.Application (JobId, ApplicantName, Id DESC) INCLUDE (Status);
GO

IF OBJECT_ID(N'JobPortal.ApplicationNote', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.ApplicationNote
    (
        Id            int            IDENTITY(1, 1) NOT NULL,
        ApplicationId int            NOT NULL,
        HistoryId     int            NULL,
        Note          nvarchar(1000) NOT NULL,
        CreatedBy     int            NOT NULL,
        CreatedAt     datetime2(3)   NOT NULL CONSTRAINT DF_ApplicationNote_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ApplicationNote PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_ApplicationNote_Note CHECK (LEN(Note) BETWEEN 1 AND 1000),
        CONSTRAINT FK_ApplicationNote_Application FOREIGN KEY (ApplicationId) REFERENCES JobPortal.Application (Id) ON DELETE CASCADE,
        CONSTRAINT FK_ApplicationNote_ApplicationHistory FOREIGN KEY (HistoryId) REFERENCES JobPortal.ApplicationHistory (Id),
        CONSTRAINT FK_ApplicationNote_Account FOREIGN KEY (CreatedBy) REFERENCES JobPortal.Account (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationNote') AND name = N'IX_ApplicationNote_ApplicationId_CreatedAt')
    CREATE INDEX IX_ApplicationNote_ApplicationId_CreatedAt ON JobPortal.ApplicationNote (ApplicationId, CreatedAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationNote') AND name = N'IX_ApplicationNote_CreatedBy')
    CREATE INDEX IX_ApplicationNote_CreatedBy ON JobPortal.ApplicationNote (CreatedBy);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationNote') AND name = N'IX_ApplicationNote_HistoryId')
    CREATE INDEX IX_ApplicationNote_HistoryId ON JobPortal.ApplicationNote (HistoryId) WHERE HistoryId IS NOT NULL;
GO

IF OBJECT_ID(N'JobPortal.ApplicationMessage', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.ApplicationMessage
    (
        Id              int            IDENTITY(1, 1) NOT NULL,
        ApplicationId   int            NOT NULL,
        SenderSide      tinyint        NOT NULL,
        SenderAccountId int            NOT NULL,
        Body            nvarchar(2000) NOT NULL,
        SentAt          datetime2(3)   NOT NULL CONSTRAINT DF_ApplicationMessage_SentAt DEFAULT (SYSUTCDATETIME()),
        ReadAt          datetime2(3)   NULL,
        CONSTRAINT PK_ApplicationMessage PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_ApplicationMessage_SenderSide CHECK (SenderSide IN (1, 2)),
        CONSTRAINT CK_ApplicationMessage_Body CHECK (LEN(Body) BETWEEN 1 AND 2000),
        CONSTRAINT FK_ApplicationMessage_Application FOREIGN KEY (ApplicationId) REFERENCES JobPortal.Application (Id) ON DELETE CASCADE,
        CONSTRAINT FK_ApplicationMessage_Account FOREIGN KEY (SenderAccountId) REFERENCES JobPortal.Account (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationMessage') AND name = N'IX_ApplicationMessage_ApplicationId_SentAt')
    CREATE INDEX IX_ApplicationMessage_ApplicationId_SentAt ON JobPortal.ApplicationMessage (ApplicationId, SentAt, Id) INCLUDE (SenderSide, SenderAccountId, ReadAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationMessage') AND name = N'IX_ApplicationMessage_Unread')
    CREATE INDEX IX_ApplicationMessage_Unread ON JobPortal.ApplicationMessage (ApplicationId, SenderSide) WHERE ReadAt IS NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ApplicationMessage') AND name = N'IX_ApplicationMessage_SenderAccountId_SentAt')
    CREATE INDEX IX_ApplicationMessage_SenderAccountId_SentAt ON JobPortal.ApplicationMessage (SenderAccountId, SentAt) INCLUDE (ApplicationId);
GO

IF OBJECT_ID(N'JobPortal.Interview', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.Interview
    (
        Id              int            IDENTITY(1, 1) NOT NULL,
        ApplicationId   int            NOT NULL,
        Status          tinyint        NOT NULL CONSTRAINT DF_Interview_Status DEFAULT (1),
        StartsAt        datetime2(0)   NOT NULL,
        TimeZoneId      varchar(64)    NOT NULL,
        DurationMinutes smallint       NOT NULL,
        Mode            tinyint        NOT NULL,
        Location        nvarchar(300)  NULL,
        MeetingLink     nvarchar(500)  NULL,
        Note            nvarchar(1000) NULL,
        AnswerNote      nvarchar(500)  NULL,
        CancelNote      nvarchar(1000) NULL,
        ProposedBy      int            NOT NULL,
        ProposedAt      datetime2(3)   NOT NULL CONSTRAINT DF_Interview_ProposedAt DEFAULT (SYSUTCDATETIME()),
        AnsweredAt      datetime2(3)   NULL,
        CancelledBy     int            NULL,
        CancelledAt     datetime2(3)   NULL,
        CONSTRAINT PK_Interview PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_Interview_Status CHECK (Status BETWEEN 1 AND 4),
        CONSTRAINT CK_Interview_DurationMinutes CHECK (DurationMinutes BETWEEN 15 AND 480),
        CONSTRAINT CK_Interview_Mode CHECK (Mode BETWEEN 1 AND 3),
        CONSTRAINT CK_Interview_Place CHECK ((Mode IN (1, 3) AND Location IS NOT NULL AND MeetingLink IS NULL) OR (Mode = 2 AND MeetingLink IS NOT NULL AND Location IS NULL)),
        CONSTRAINT CK_Interview_TimeZoneId CHECK (LEN(TimeZoneId) >= 1),
        CONSTRAINT CK_Interview_Cancelled CHECK ((Status = 4 AND CancelledBy IS NOT NULL AND CancelledAt IS NOT NULL) OR (Status <> 4 AND CancelledBy IS NULL AND CancelledAt IS NULL)),
        CONSTRAINT FK_Interview_Application FOREIGN KEY (ApplicationId) REFERENCES JobPortal.Application (Id) ON DELETE CASCADE,
        CONSTRAINT FK_Interview_ProposedBy FOREIGN KEY (ProposedBy) REFERENCES JobPortal.Account (Id),
        CONSTRAINT FK_Interview_CancelledBy FOREIGN KEY (CancelledBy) REFERENCES JobPortal.Account (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Interview') AND name = N'UX_Interview_ApplicationId_Proposed')
    CREATE UNIQUE INDEX UX_Interview_ApplicationId_Proposed ON JobPortal.Interview (ApplicationId) WHERE Status = 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Interview') AND name = N'IX_Interview_ApplicationId_StartsAt')
    CREATE INDEX IX_Interview_ApplicationId_StartsAt ON JobPortal.Interview (ApplicationId, StartsAt) INCLUDE (Status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Interview') AND name = N'IX_Interview_ProposedBy')
    CREATE INDEX IX_Interview_ProposedBy ON JobPortal.Interview (ProposedBy);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Interview') AND name = N'IX_Interview_CancelledBy')
    CREATE INDEX IX_Interview_CancelledBy ON JobPortal.Interview (CancelledBy) WHERE CancelledBy IS NOT NULL;
GO

IF OBJECT_ID(N'JobPortal.Notice', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.Notice
    (
        Id            bigint       IDENTITY(1, 1) NOT NULL,
        AccountId     int          NOT NULL,
        Kind          tinyint      NOT NULL,
        JobId         int          NULL,
        ApplicationId int          NULL,
        InterviewId   int          NULL,
        Status        tinyint      NULL,
        [Count]       int          NOT NULL CONSTRAINT DF_Notice_Count DEFAULT (1),
        CreatedAt     datetime2(3) NOT NULL CONSTRAINT DF_Notice_CreatedAt DEFAULT (SYSUTCDATETIME()),
        ReadAt        datetime2(3) NULL,
        MailedAt      datetime2(3) NULL,
        CONSTRAINT PK_Notice PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_Notice_Kind CHECK (Kind BETWEEN 1 AND 8),
        CONSTRAINT CK_Notice_Count CHECK ([Count] >= 1),
        CONSTRAINT FK_Notice_Account FOREIGN KEY (AccountId) REFERENCES JobPortal.Account (Id),
        CONSTRAINT FK_Notice_Job FOREIGN KEY (JobId) REFERENCES JobPortal.Job (Id),
        CONSTRAINT FK_Notice_Application FOREIGN KEY (ApplicationId) REFERENCES JobPortal.Application (Id) ON DELETE CASCADE,
        CONSTRAINT FK_Notice_Interview FOREIGN KEY (InterviewId) REFERENCES JobPortal.Interview (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Notice') AND name = N'IX_Notice_AccountId_CreatedAt')
    CREATE INDEX IX_Notice_AccountId_CreatedAt ON JobPortal.Notice (AccountId, CreatedAt, Id) INCLUDE (Kind, ReadAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Notice') AND name = N'IX_Notice_AccountId_Unread')
    CREATE INDEX IX_Notice_AccountId_Unread ON JobPortal.Notice (AccountId, Kind, ApplicationId, JobId) WHERE ReadAt IS NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Notice') AND name = N'IX_Notice_JobId')
    CREATE INDEX IX_Notice_JobId ON JobPortal.Notice (JobId) WHERE JobId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Notice') AND name = N'IX_Notice_ApplicationId')
    CREATE INDEX IX_Notice_ApplicationId ON JobPortal.Notice (ApplicationId) WHERE ApplicationId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Notice') AND name = N'IX_Notice_InterviewId')
    CREATE INDEX IX_Notice_InterviewId ON JobPortal.Notice (InterviewId) WHERE InterviewId IS NOT NULL;
GO

-- the current Poster accounts of a posting unit (UnitKind 1 diocese = PortalRole 2, 2 parish = 3, 3 organization = 4), as fn_PosterUnit derives the unit
CREATE OR ALTER FUNCTION JobPortal.fn_UnitPosterAccount(@UnitKind tinyint, @UnitId int)
RETURNS TABLE
AS
RETURN
(
    SELECT a.AccountId
    FROM JobPortal.fn_AccountCurrent() AS a
    WHERE (@UnitKind = 1 AND a.PortalRole = 2 AND a.DioceseId = @UnitId)
       OR (@UnitKind = 2 AND a.PortalRole = 3 AND a.ParishId = @UnitId)
       OR (@UnitKind = 3 AND a.PortalRole = 4 AND a.OrganizationId = @UnitId)
);
GO
