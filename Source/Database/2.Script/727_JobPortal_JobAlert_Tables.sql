-- 727_JobPortal_JobAlert_Tables.sql
-- Job Portal, phase JP6 job alerts and Jobs for You (2026-12-07, .claude/phases/JobPortal/phase-6-alerts/PHASE.md D6-2 to D6-10, D6-13, D6-15, D6-17;
-- Doc/Migration/JobPortal/README.md section 4.1 row JobAlert): the tables of the job alerts and the background worker, the alert column and indexes of Notice,
-- and the index of the alert run on JobPortal.Job. The procedures are in 728 (alerts, seeker side), 729 (the alert run, the mail claim and the clean-up of the
-- worker), 730 (Jobs for You) and 731 (usp_Notice_Manage with the alert name).
--
--   JobPortal.JobAlert                 a saved search of a Job Seeker (D6-2): the Find Jobs filters stored typed (not as JSON): Name (1 to 100, unique per account,
--                                      the case-insensitive collation of the database), Search (NULL or 1 to 100: a contained part of the title or the hiring
--                                      name, as Find Jobs), CategoryId (dbo.InstitutionRoleCategory), HiringKind 1 to 4, DioceseId (the hiring diocese; no
--                                      foreign key across schemas, checked live by the procedure), Frequency 1 Daily, 2 Weekly; IsPaused, PausedBySystem (five
--                                      failed runs in a row, D6-9), FailCount; WatermarkAt (UTC: jobs published after it are new to the alert; CreatedAt on insert,
--                                      the run's @Now after each run, the resume time after a resume), NextRunAt (UTC: when the alert is due; while a run has it
--                                      claimed, the claim's expiry), LastRunAt; CreatedAt, UpdatedAt. At most 10 per account (usp_JobAlert_Manage under the
--                                      account row lock).
--   JobPortal.JobAlertEmploymentType   the employment types of an alert (up to 6); none = every type
--   JobPortal.JobAlertWorkplaceType    the workplace types of an alert (up to 3); none = every type
--   JobPortal.JobAlertSent             the jobs an alert has sent (D6-5): PK (JobAlertId, JobId), so a job is never sent twice to the same alert, even when a run
--                                      is repeated or two runs overlap; SentAt (the Found On of Alert Jobs). The clean-up deletes rows older than the retention
--                                      whose job is no longer Open (they can never be sent again: the watermark has passed them).
--   JobPortal.JobLease                 the lease of the background worker (D6-8): one row per job name (seeded 'JobPortalWorker'): Holder (machine name, process
--                                      id and a GUID of the instance; no secret, no user data), LeaseUntil, AcquiredAt. A round runs only while its instance holds
--                                      the lease.
--   JobPortal.Notice (changed)         + JobAlertId (the alert of a kind-9 notice "new jobs for your alert"); CK_Notice_Kind widened to 1 to 9.
--
-- Deletes: JobAlert cascades from JobPortal.Account (a hand-made delete of an account leaves no alert); its types and sent rows cascade from JobAlert.
-- JobAlertSent.JobId does not cascade from JobPortal.Job (a job is only soft-deleted by the application; a test clean-up deletes the sent rows first).
-- Notice.JobAlertId does NOT cascade: Account -> JobAlert -> Notice would be a second cascade path to Notice (Account -> Application -> Notice exists, error 1785,
-- the 718 lesson); usp_JobAlert_Manage 3 deletes the alert's notices before the alert, and a clean-up deletes kind-9 notices before alerts and accounts.
-- Indexes (rule 0.28.7): UX_JobAlert_AccountId_Name (the name rule and the account's list), IX_JobAlert_Due (NextRunAt, Id) INCLUDE (AccountId) WHERE IsPaused = 0
-- (the claim of the run reads the oldest due alerts in order), IX_JobAlert_CategoryId (filtered: the category foreign key); PK and IX_..._TypeId of both type
-- tables; PK_JobAlertSent (the de-duplication and Alert Jobs of one alert), IX_JobAlertSent_JobAlertId_SentAt (JobAlertId, SentAt, JobId: Alert Jobs newest
-- sent first), IX_JobAlertSent_JobId (the job foreign key), IX_JobAlertSent_SentAt (SentAt) INCLUDE (JobId) (the clean-up; added to the design's list so the
-- clean-up seeks instead of scanning every sent row); IX_Notice_JobAlertId (filtered, INCLUDE Kind, ReadAt: the coalescing look-up of a run, the alert delete
-- and the read mark of Alert Jobs), IX_Notice_ReadAt (filtered on ReadAt IS NOT NULL: the 180-day clean-up, D6-15), IX_Notice_Unmailed (CreatedAt, AccountId)
-- filtered on MailedAt IS NULL AND ReadAt IS NULL (the mail claim, D6-13); IX_Job_PublishAt (PublishAt, Id) filtered on Status = 2 AND IsDeleted = 0 with the
-- filter columns of the alerts as stored in 691 (CategoryId, EmploymentTypeId, WorkplaceTypeId, HiringKind, HiringId, ClosingDate) and the Title and
-- HiringName the search runs on (the 715 lesson: the search runs on the few new jobs, never on Job): the candidate jobs of a run (D6-10).
-- Depends on: 672, 674 (Account), 691 (Job, EmploymentType, WorkplaceType, dbo.InstitutionRoleCategory), 718 (Notice). Check: Source/Tests/Database/JobPortal/
-- phase-6-alerts/db-test-727-tables.sql. Safe to run more than once. Run with sqlcmd -C -I -b (filtered indexes need QUOTED_IDENTIFIER ON).

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'JobPortal.JobAlert', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.JobAlert
    (
        Id             int           IDENTITY(1, 1) NOT NULL,
        AccountId      int           NOT NULL,
        Name           nvarchar(100) NOT NULL,
        Search         nvarchar(100) NULL,
        CategoryId     int           NULL,
        HiringKind     tinyint       NULL,
        DioceseId      int           NULL,
        Frequency      tinyint       NOT NULL,
        IsPaused       bit           NOT NULL CONSTRAINT DF_JobAlert_IsPaused DEFAULT (0),
        PausedBySystem bit           NOT NULL CONSTRAINT DF_JobAlert_PausedBySystem DEFAULT (0),
        FailCount      tinyint       NOT NULL CONSTRAINT DF_JobAlert_FailCount DEFAULT (0),
        WatermarkAt    datetime2(3)  NOT NULL,
        NextRunAt      datetime2(3)  NOT NULL,
        LastRunAt      datetime2(3)  NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_JobAlert_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt      datetime2(3)  NULL,
        CONSTRAINT PK_JobAlert PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_JobAlert_Name CHECK (LEN(Name) >= 1),
        CONSTRAINT CK_JobAlert_HiringKind CHECK (HiringKind IS NULL OR HiringKind BETWEEN 1 AND 4),
        CONSTRAINT CK_JobAlert_Frequency CHECK (Frequency BETWEEN 1 AND 2),
        CONSTRAINT CK_JobAlert_PausedBySystem CHECK (PausedBySystem = 0 OR IsPaused = 1),
        CONSTRAINT FK_JobAlert_Account FOREIGN KEY (AccountId) REFERENCES JobPortal.Account (Id) ON DELETE CASCADE,
        CONSTRAINT FK_JobAlert_Category FOREIGN KEY (CategoryId) REFERENCES dbo.InstitutionRoleCategory (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.JobAlert') AND name = N'UX_JobAlert_AccountId_Name')
    CREATE UNIQUE INDEX UX_JobAlert_AccountId_Name ON JobPortal.JobAlert (AccountId, Name);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.JobAlert') AND name = N'IX_JobAlert_Due')
    CREATE INDEX IX_JobAlert_Due ON JobPortal.JobAlert (NextRunAt, Id) INCLUDE (AccountId) WHERE IsPaused = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.JobAlert') AND name = N'IX_JobAlert_CategoryId')
    CREATE INDEX IX_JobAlert_CategoryId ON JobPortal.JobAlert (CategoryId) WHERE CategoryId IS NOT NULL;
GO

IF OBJECT_ID(N'JobPortal.JobAlertEmploymentType', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.JobAlertEmploymentType
    (
        JobAlertId       int     NOT NULL,
        EmploymentTypeId tinyint NOT NULL,
        CONSTRAINT PK_JobAlertEmploymentType PRIMARY KEY CLUSTERED (JobAlertId, EmploymentTypeId),
        CONSTRAINT FK_JobAlertEmploymentType_JobAlert FOREIGN KEY (JobAlertId) REFERENCES JobPortal.JobAlert (Id) ON DELETE CASCADE,
        CONSTRAINT FK_JobAlertEmploymentType_EmploymentType FOREIGN KEY (EmploymentTypeId) REFERENCES JobPortal.EmploymentType (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.JobAlertEmploymentType') AND name = N'IX_JobAlertEmploymentType_EmploymentTypeId')
    CREATE INDEX IX_JobAlertEmploymentType_EmploymentTypeId ON JobPortal.JobAlertEmploymentType (EmploymentTypeId);
GO

IF OBJECT_ID(N'JobPortal.JobAlertWorkplaceType', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.JobAlertWorkplaceType
    (
        JobAlertId      int     NOT NULL,
        WorkplaceTypeId tinyint NOT NULL,
        CONSTRAINT PK_JobAlertWorkplaceType PRIMARY KEY CLUSTERED (JobAlertId, WorkplaceTypeId),
        CONSTRAINT FK_JobAlertWorkplaceType_JobAlert FOREIGN KEY (JobAlertId) REFERENCES JobPortal.JobAlert (Id) ON DELETE CASCADE,
        CONSTRAINT FK_JobAlertWorkplaceType_WorkplaceType FOREIGN KEY (WorkplaceTypeId) REFERENCES JobPortal.WorkplaceType (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.JobAlertWorkplaceType') AND name = N'IX_JobAlertWorkplaceType_WorkplaceTypeId')
    CREATE INDEX IX_JobAlertWorkplaceType_WorkplaceTypeId ON JobPortal.JobAlertWorkplaceType (WorkplaceTypeId);
GO

IF OBJECT_ID(N'JobPortal.JobAlertSent', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.JobAlertSent
    (
        JobAlertId int          NOT NULL,
        JobId      int          NOT NULL,
        SentAt     datetime2(3) NOT NULL,
        CONSTRAINT PK_JobAlertSent PRIMARY KEY CLUSTERED (JobAlertId, JobId),
        CONSTRAINT FK_JobAlertSent_JobAlert FOREIGN KEY (JobAlertId) REFERENCES JobPortal.JobAlert (Id) ON DELETE CASCADE,
        CONSTRAINT FK_JobAlertSent_Job FOREIGN KEY (JobId) REFERENCES JobPortal.Job (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.JobAlertSent') AND name = N'IX_JobAlertSent_JobAlertId_SentAt')
    CREATE INDEX IX_JobAlertSent_JobAlertId_SentAt ON JobPortal.JobAlertSent (JobAlertId, SentAt, JobId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.JobAlertSent') AND name = N'IX_JobAlertSent_JobId')
    CREATE INDEX IX_JobAlertSent_JobId ON JobPortal.JobAlertSent (JobId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.JobAlertSent') AND name = N'IX_JobAlertSent_SentAt')
    CREATE INDEX IX_JobAlertSent_SentAt ON JobPortal.JobAlertSent (SentAt) INCLUDE (JobId);
GO

IF OBJECT_ID(N'JobPortal.JobLease', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.JobLease
    (
        Name       varchar(50)  NOT NULL,
        Holder     varchar(100) NULL,
        LeaseUntil datetime2(3) NOT NULL,
        AcquiredAt datetime2(3) NULL,
        CONSTRAINT PK_JobLease PRIMARY KEY CLUSTERED (Name)
    );
END
GO

MERGE JobPortal.JobLease AS t
USING (VALUES ('JobPortalWorker')) AS s (Name)
ON t.Name = s.Name
WHEN NOT MATCHED BY TARGET THEN INSERT (Name, Holder, LeaseUntil, AcquiredAt) VALUES (s.Name, NULL, '2000-01-01', NULL);
GO

IF COL_LENGTH(N'JobPortal.Notice', N'JobAlertId') IS NULL
    ALTER TABLE JobPortal.Notice ADD JobAlertId int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Notice_JobAlert')
    ALTER TABLE JobPortal.Notice ADD CONSTRAINT FK_Notice_JobAlert FOREIGN KEY (JobAlertId) REFERENCES JobPortal.JobAlert (Id);
GO

-- kind 9 "new jobs for your alert": the check is widened from 1 to 8 (718) to 1 to 9
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Notice_Kind' AND parent_object_id = OBJECT_ID(N'JobPortal.Notice') AND definition NOT LIKE N'%(9)%')
    ALTER TABLE JobPortal.Notice DROP CONSTRAINT CK_Notice_Kind;
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Notice_Kind' AND parent_object_id = OBJECT_ID(N'JobPortal.Notice'))
    ALTER TABLE JobPortal.Notice ADD CONSTRAINT CK_Notice_Kind CHECK (Kind BETWEEN 1 AND 9);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Notice') AND name = N'IX_Notice_JobAlertId')
    CREATE INDEX IX_Notice_JobAlertId ON JobPortal.Notice (JobAlertId) INCLUDE (Kind, ReadAt, AccountId) WHERE JobAlertId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Notice') AND name = N'IX_Notice_ReadAt')
    CREATE INDEX IX_Notice_ReadAt ON JobPortal.Notice (ReadAt) WHERE ReadAt IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Notice') AND name = N'IX_Notice_Unmailed')
    CREATE INDEX IX_Notice_Unmailed ON JobPortal.Notice (CreatedAt, AccountId) WHERE MailedAt IS NULL AND ReadAt IS NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Job') AND name = N'IX_Job_PublishAt')
    CREATE INDEX IX_Job_PublishAt ON JobPortal.Job (PublishAt, Id)
        INCLUDE (ClosingDate, CategoryId, EmploymentTypeId, WorkplaceTypeId, HiringKind, HiringId, Title, HiringName)
        WHERE Status = 2 AND IsDeleted = 0;
GO
