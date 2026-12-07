-- Seminary Portal: formation records. The stage record (propose, approve, skip, time in stage), the Formator assignment, the spiritual director (name and dates only), the status changes
-- (leave and departure) and the Minor Seminary transition. URD sections 5, 7.5, 8.5, 8.8, 9.2; Fields and Pages section 3. Depends on 612 to 616. Safe to run more than once.
-- Run against optionccom_parish with sqlcmd -C -I -b.
--
-- Codes
--   StageRecord.Status        1 Proposed, 2 Current (approved, open), 3 Completed, 4 Rejected. One open Current row per seminarian (UX_StageRecord_Current).
--                             A skipped stage (IsSkip) needs a reason and the sponsor's approval; a start stage other than Propaedeutic needs a reason. BasedOnEvaluationId (the released "Advance"
--                             evaluation) gets its foreign key in script 618. PausedDays = days of approved leave, subtracted from the time in stage.
--   StatusChange.ChangeType   1 Leave Of Absence, 2 Return From Leave, 3 Withdrawal, 4 Dismissal, 5 Readmission.
--   StatusChange.SponsorApproval  0 Not Needed, 1 Pending, 2 Approved, 3 Not Approved (a leave needs the sponsor's approval).
--   MinorTransition.NewPath   2 College, 3 Pre-Theology (then he starts in Propaedeutic). Outcome 1 Continued, 2 Not Continued (needs a reason; the record closes).
-- Nothing from the internal forum is ever stored: the spiritual director row holds the name and dates only; StaffId is set when the director is a staff member, so that he is excluded from
-- drafting, commenting and voting about his directee.

IF OBJECT_ID(N'Seminary.StageRecord', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.StageRecord
    (
        Id                  int            IDENTITY (1, 1) NOT NULL,
        SeminarianId        int            NOT NULL,
        StageId             tinyint        NOT NULL,
        YearLevelId         int            NULL,
        StartDate           date           NULL,
        EndDate             date           NULL,
        Status              tinyint        NOT NULL CONSTRAINT DF_StageRecord_Status DEFAULT (1),
        ProposedBy          int            NULL,
        ProposedAt          datetime2(3)   NULL,
        ApprovedBy          int            NULL,
        ApprovedAt          datetime2(3)   NULL,
        BasedOnEvaluationId int            NULL,
        IsSkip              bit            NOT NULL CONSTRAINT DF_StageRecord_IsSkip DEFAULT (0),
        Reason              nvarchar(500)  NULL,
        SponsorApprovedBy   nvarchar(150)  NULL,
        SponsorApprovedOn   date           NULL,
        PausedDays          int            NOT NULL CONSTRAINT DF_StageRecord_PausedDays DEFAULT (0),
        Notes               nvarchar(1000) NULL,
        CreatedBy           int            NULL,
        CreatedAt           datetime2(3)   NOT NULL CONSTRAINT DF_StageRecord_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy           int            NULL,
        UpdatedAt           datetime2(3)   NULL,
        CONSTRAINT PK_StageRecord PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StageRecord_Seminarian FOREIGN KEY (SeminarianId) REFERENCES Seminary.Seminarian (Id),
        CONSTRAINT FK_StageRecord_Stage FOREIGN KEY (StageId) REFERENCES Seminary.Stage (Id),
        CONSTRAINT FK_StageRecord_YearLevel FOREIGN KEY (YearLevelId) REFERENCES Seminary.YearLevel (Id),
        CONSTRAINT CK_StageRecord_Status CHECK (Status BETWEEN 1 AND 4),
        CONSTRAINT CK_StageRecord_Dates CHECK (EndDate IS NULL OR (StartDate IS NOT NULL AND EndDate >= StartDate)),
        CONSTRAINT CK_StageRecord_Current CHECK (Status NOT IN (2, 3) OR StartDate IS NOT NULL),
        CONSTRAINT CK_StageRecord_Skip CHECK (IsSkip = 0 OR Reason IS NOT NULL),
        CONSTRAINT CK_StageRecord_PausedDays CHECK (PausedDays >= 0)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.StageRecord') AND name = N'UX_StageRecord_Current')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StageRecord_Current ON Seminary.StageRecord (SeminarianId) WHERE Status = 2;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.StageRecord') AND name = N'UX_StageRecord_Proposed')
    CREATE UNIQUE NONCLUSTERED INDEX UX_StageRecord_Proposed ON Seminary.StageRecord (SeminarianId) WHERE Status = 1;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.StageRecord') AND name = N'IX_StageRecord_Seminarian')
    CREATE NONCLUSTERED INDEX IX_StageRecord_Seminarian ON Seminary.StageRecord (SeminarianId, StartDate, Id) INCLUDE (StageId, YearLevelId, EndDate, Status);
GO

IF OBJECT_ID(N'Seminary.FormatorAssignment', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.FormatorAssignment
    (
        Id           int          IDENTITY (1, 1) NOT NULL,
        SeminarianId int          NOT NULL,
        StaffId      int          NOT NULL,
        FromDate     date         NOT NULL,
        ToDate       date         NULL,
        CreatedBy    int          NULL,
        CreatedAt    datetime2(3) NOT NULL CONSTRAINT DF_FormatorAssignment_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int          NULL,
        UpdatedAt    datetime2(3) NULL,
        CONSTRAINT PK_FormatorAssignment PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_FormatorAssignment_Seminarian FOREIGN KEY (SeminarianId) REFERENCES Seminary.Seminarian (Id),
        CONSTRAINT FK_FormatorAssignment_Staff FOREIGN KEY (StaffId) REFERENCES Seminary.Staff (Id),
        CONSTRAINT CK_FormatorAssignment_Dates CHECK (ToDate IS NULL OR ToDate >= FromDate)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.FormatorAssignment') AND name = N'UX_FormatorAssignment_Current')
    CREATE UNIQUE NONCLUSTERED INDEX UX_FormatorAssignment_Current ON Seminary.FormatorAssignment (SeminarianId) INCLUDE (StaffId, FromDate) WHERE ToDate IS NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.FormatorAssignment') AND name = N'IX_FormatorAssignment_Staff')
    CREATE NONCLUSTERED INDEX IX_FormatorAssignment_Staff ON Seminary.FormatorAssignment (StaffId, SeminarianId) INCLUDE (FromDate, ToDate);
GO

IF OBJECT_ID(N'Seminary.SpiritualDirector', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.SpiritualDirector
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        SeminarianId int           NOT NULL,
        DirectorName nvarchar(150) NOT NULL,
        StaffId      int           NULL,
        FromDate     date          NOT NULL,
        ToDate       date          NULL,
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_SpiritualDirector_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int           NULL,
        UpdatedAt    datetime2(3)  NULL,
        CONSTRAINT PK_SpiritualDirector PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SpiritualDirector_Seminarian FOREIGN KEY (SeminarianId) REFERENCES Seminary.Seminarian (Id),
        CONSTRAINT FK_SpiritualDirector_Staff FOREIGN KEY (StaffId) REFERENCES Seminary.Staff (Id),
        CONSTRAINT CK_SpiritualDirector_Dates CHECK (ToDate IS NULL OR ToDate >= FromDate)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.SpiritualDirector') AND name = N'IX_SpiritualDirector_Seminarian')
    CREATE NONCLUSTERED INDEX IX_SpiritualDirector_Seminarian ON Seminary.SpiritualDirector (SeminarianId, FromDate DESC, Id DESC) INCLUDE (DirectorName, StaffId, ToDate);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.SpiritualDirector') AND name = N'IX_SpiritualDirector_Staff')
    CREATE NONCLUSTERED INDEX IX_SpiritualDirector_Staff ON Seminary.SpiritualDirector (StaffId, SeminarianId) INCLUDE (FromDate, ToDate) WHERE StaffId IS NOT NULL;
GO

IF OBJECT_ID(N'Seminary.StatusChange', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.StatusChange
    (
        Id                 int            IDENTITY (1, 1) NOT NULL,
        SeminarianId       int            NOT NULL,
        ChangeType         tinyint        NOT NULL,
        EffectiveDate      date           NOT NULL,
        ExpectedReturnDate date           NULL,
        ActualReturnDate   date           NULL,
        ReasonCategoryId   int            NULL,
        Summary            nvarchar(1000) NULL,
        SponsorNotifiedAt  datetime2(3)   NULL,
        SponsorApproval    tinyint        NOT NULL CONSTRAINT DF_StatusChange_SponsorApproval DEFAULT (0),
        SponsorApprovedBy  nvarchar(150)  NULL,
        SponsorApprovedOn  date           NULL,
        CreatedBy          int            NULL,
        CreatedAt          datetime2(3)   NOT NULL CONSTRAINT DF_StatusChange_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy          int            NULL,
        UpdatedAt          datetime2(3)   NULL,
        CONSTRAINT PK_StatusChange PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StatusChange_Seminarian FOREIGN KEY (SeminarianId) REFERENCES Seminary.Seminarian (Id),
        CONSTRAINT FK_StatusChange_Reason FOREIGN KEY (ReasonCategoryId) REFERENCES Seminary.MasterValue (Id),
        CONSTRAINT CK_StatusChange_Type CHECK (ChangeType BETWEEN 1 AND 5),
        CONSTRAINT CK_StatusChange_Approval CHECK (SponsorApproval BETWEEN 0 AND 3),
        CONSTRAINT CK_StatusChange_Return CHECK ((ExpectedReturnDate IS NULL OR (ChangeType = 1 AND ExpectedReturnDate >= EffectiveDate))
                                             AND (ActualReturnDate IS NULL OR (ChangeType = 1 AND ActualReturnDate >= EffectiveDate))),
        CONSTRAINT CK_StatusChange_Reason CHECK (ChangeType IN (2, 5) OR ReasonCategoryId IS NOT NULL)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.StatusChange') AND name = N'IX_StatusChange_Seminarian')
    CREATE NONCLUSTERED INDEX IX_StatusChange_Seminarian ON Seminary.StatusChange (SeminarianId, EffectiveDate DESC, Id DESC) INCLUDE (ChangeType, ExpectedReturnDate, ActualReturnDate, SponsorApproval);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.StatusChange') AND name = N'IX_StatusChange_OpenLeave')
    CREATE NONCLUSTERED INDEX IX_StatusChange_OpenLeave ON Seminary.StatusChange (SeminarianId, EffectiveDate) INCLUDE (ExpectedReturnDate, SponsorApproval) WHERE ChangeType = 1 AND ActualReturnDate IS NULL;
GO

IF OBJECT_ID(N'Seminary.MinorTransition', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.MinorTransition
    (
        Id                 int            IDENTITY (1, 1) NOT NULL,
        SeminarianId       int            NOT NULL,
        FromSeminaryId     int            NOT NULL,
        ToSeminaryId       int            NULL,
        ToSeminaryName     nvarchar(200)  NULL,
        TransitionDate     date           NOT NULL,
        IsCompleted        bit            NOT NULL,
        CompletionDate     date           NULL,
        Recommendation     nvarchar(1000) NULL,
        NewPath            tinyint        NULL,
        Outcome            tinyint        NOT NULL,
        NotContinuedReason nvarchar(500)  NULL,
        CreatedBy          int            NULL,
        CreatedAt          datetime2(3)   NOT NULL CONSTRAINT DF_MinorTransition_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy          int            NULL,
        UpdatedAt          datetime2(3)   NULL,
        CONSTRAINT PK_MinorTransition PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MinorTransition_Seminarian FOREIGN KEY (SeminarianId) REFERENCES Seminary.Seminarian (Id),
        CONSTRAINT FK_MinorTransition_FromSeminary FOREIGN KEY (FromSeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_MinorTransition_ToSeminary FOREIGN KEY (ToSeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT CK_MinorTransition_Outcome CHECK ((Outcome = 1 AND NewPath IN (2, 3) AND (ToSeminaryId IS NOT NULL OR ToSeminaryName IS NOT NULL))
                                                  OR (Outcome = 2 AND NotContinuedReason IS NOT NULL)),
        CONSTRAINT CK_MinorTransition_Completed CHECK (IsCompleted = 0 OR CompletionDate IS NOT NULL)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.MinorTransition') AND name = N'IX_MinorTransition_Seminarian')
    CREATE NONCLUSTERED INDEX IX_MinorTransition_Seminarian ON Seminary.MinorTransition (SeminarianId, TransitionDate DESC, Id DESC);
GO
