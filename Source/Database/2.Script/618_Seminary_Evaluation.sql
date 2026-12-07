-- Seminary Portal: evaluations. The cycle (opened by the Admin), the evaluation of each seminarian (self-evaluation, Formator draft, faculty review, Admin signature, seminarian read,
-- release, sponsor acknowledgment, versions), its narratives per dimension, its ratings and answers per criterion, and the faculty review votes and comments.
-- URD section 6, 7.6, 8.4, 9.2; Fields and Pages section 4. Depends on 612 to 617. Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
--
-- Codes
--   EvaluationCycle.CycleType      1 Annual, 2 Mid-Year. Status 1 Open, 2 Closed.
--   Evaluation.Status              1 Draft, 2 Faculty Review, 3 Sent Back, 4 Admin Signed, 5 Seminarian Read, 6 Released, 7 Acknowledged.
--   Evaluation.SelfEvaluationStatus 1 Pending, 2 Submitted, 3 Waived (a waiver needs a reason). The Formator cannot submit while it is Pending.
--   Evaluation.Recommendation      1 Advance, 2 Advance With Conditions (needs Conditions), 3 Repeat Or Extend, 4 Recommend For A Milestone, 5 Leave Of Absence, 6 Withdrawal.
--   AuthorKind                     1 Seminarian (self-evaluation), 2 Formator.
--   Dimension                      1 Human, 2 Spiritual (observable practice only), 3 Intellectual, 4 Pastoral.
--   ReviewVote.Vote                1 Advance, 2 Advance With Conditions, 3 Do Not Advance, 4 Abstain. The comment is never shown to the seminarian or the sponsor.
-- Rules held by the table: the staff member who wrote the draft cannot sign it as Admin (CK_Evaluation_Signer); a released evaluation is locked, a correction is a new version
-- (UX_Evaluation_Version, PreviousEvaluationId); one vote per staff member per evaluation. The other rules (consent, signatures before release, spiritual director exclusion) are checked
-- by the procedures.

IF OBJECT_ID(N'Seminary.EvaluationCycle', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.EvaluationCycle
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        SeminaryId       int           NOT NULL,
        Name             nvarchar(150) NOT NULL,
        AcademicYearId   int           NOT NULL,
        CycleType        tinyint       NOT NULL,
        TemplateId       int           NOT NULL,
        SelfTemplateId   int           NULL,
        SelfEvaluationDue date         NULL,
        DraftDue         date          NULL,
        FacultyReviewDue date          NULL,
        ReleaseDue       date          NULL,
        Status           tinyint       NOT NULL CONSTRAINT DF_EvaluationCycle_Status DEFAULT (1),
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_EvaluationCycle_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy        int           NULL,
        UpdatedAt        datetime2(3)  NULL,
        CONSTRAINT PK_EvaluationCycle PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_EvaluationCycle_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_EvaluationCycle_AcademicYear FOREIGN KEY (AcademicYearId) REFERENCES Seminary.AcademicYear (Id),
        CONSTRAINT FK_EvaluationCycle_Template FOREIGN KEY (TemplateId) REFERENCES Seminary.EvaluationTemplate (Id),
        CONSTRAINT FK_EvaluationCycle_SelfTemplate FOREIGN KEY (SelfTemplateId) REFERENCES Seminary.EvaluationTemplate (Id),
        CONSTRAINT CK_EvaluationCycle_Type CHECK (CycleType IN (1, 2)),
        CONSTRAINT CK_EvaluationCycle_Status CHECK (Status IN (1, 2))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.EvaluationCycle') AND name = N'UX_EvaluationCycle_Name')
    CREATE UNIQUE NONCLUSTERED INDEX UX_EvaluationCycle_Name ON Seminary.EvaluationCycle (SeminaryId, Name);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.EvaluationCycle') AND name = N'IX_EvaluationCycle_Year')
    CREATE NONCLUSTERED INDEX IX_EvaluationCycle_Year ON Seminary.EvaluationCycle (SeminaryId, AcademicYearId, Id DESC) INCLUDE (Name, CycleType, Status);
GO

IF OBJECT_ID(N'Seminary.Evaluation', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Evaluation
    (
        Id                   int            IDENTITY (1, 1) NOT NULL,
        CycleId              int            NOT NULL,
        SeminarianId         int            NOT NULL,
        VersionNumber        int            NOT NULL CONSTRAINT DF_Evaluation_Version DEFAULT (1),
        PreviousEvaluationId int            NULL,
        FormatorStaffId      int            NULL,
        Status               tinyint        NOT NULL CONSTRAINT DF_Evaluation_Status DEFAULT (1),
        SelfEvaluationStatus tinyint        NOT NULL CONSTRAINT DF_Evaluation_SelfStatus DEFAULT (1),
        SelfWaiveReason      nvarchar(500)  NULL,
        SelfSubmittedAt      datetime2(3)   NULL,
        DevelopmentGoals     nvarchar(max)  NULL,
        SubmittedAt          datetime2(3)   NULL,
        ReviewClosedBy       int            NULL,
        ReviewClosedAt       datetime2(3)   NULL,
        SendBackNote         nvarchar(1000) NULL,
        Recommendation       tinyint        NULL,
        Conditions           nvarchar(1000) NULL,
        AdminSignedStaffId   int            NULL,
        AdminSignedAt        datetime2(3)   NULL,
        SeminarianReadAt     datetime2(3)   NULL,
        SeminarianRefused    bit            NOT NULL CONSTRAINT DF_Evaluation_Refused DEFAULT (0),
        SeminarianResponse   nvarchar(2000) NULL,
        ReleasedBy           int            NULL,
        ReleasedAt           datetime2(3)   NULL,
        AcknowledgedByUserId int            NULL,
        AcknowledgedByName   nvarchar(150)  NULL,
        AcknowledgedAt       datetime2(3)   NULL,
        SponsorReply         nvarchar(2000) NULL,
        IsLocked             bit            NOT NULL CONSTRAINT DF_Evaluation_IsLocked DEFAULT (0),
        CreatedBy            int            NULL,
        CreatedAt            datetime2(3)   NOT NULL CONSTRAINT DF_Evaluation_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy            int            NULL,
        UpdatedAt            datetime2(3)   NULL,
        CONSTRAINT PK_Evaluation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Evaluation_Cycle FOREIGN KEY (CycleId) REFERENCES Seminary.EvaluationCycle (Id),
        CONSTRAINT FK_Evaluation_Seminarian FOREIGN KEY (SeminarianId) REFERENCES Seminary.Seminarian (Id),
        CONSTRAINT FK_Evaluation_Previous FOREIGN KEY (PreviousEvaluationId) REFERENCES Seminary.Evaluation (Id),
        CONSTRAINT FK_Evaluation_Formator FOREIGN KEY (FormatorStaffId) REFERENCES Seminary.Staff (Id),
        CONSTRAINT FK_Evaluation_AdminSigned FOREIGN KEY (AdminSignedStaffId) REFERENCES Seminary.Staff (Id),
        CONSTRAINT FK_Evaluation_AcknowledgedBy FOREIGN KEY (AcknowledgedByUserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_Evaluation_Status CHECK (Status BETWEEN 1 AND 7),
        CONSTRAINT CK_Evaluation_SelfStatus CHECK (SelfEvaluationStatus BETWEEN 1 AND 3 AND (SelfEvaluationStatus <> 3 OR SelfWaiveReason IS NOT NULL)),
        CONSTRAINT CK_Evaluation_Recommendation CHECK (Recommendation IS NULL OR (Recommendation BETWEEN 1 AND 6 AND (Recommendation <> 2 OR Conditions IS NOT NULL))),
        CONSTRAINT CK_Evaluation_Signer CHECK (AdminSignedStaffId IS NULL OR FormatorStaffId IS NULL OR AdminSignedStaffId <> FormatorStaffId),
        CONSTRAINT CK_Evaluation_Signed CHECK (Status < 4 OR Status = 3 OR (AdminSignedStaffId IS NOT NULL AND Recommendation IS NOT NULL)),
        CONSTRAINT CK_Evaluation_Released CHECK (Status < 6 OR (ReleasedAt IS NOT NULL AND IsLocked = 1)),
        CONSTRAINT CK_Evaluation_Version CHECK (VersionNumber >= 1)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Evaluation') AND name = N'UX_Evaluation_Version')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Evaluation_Version ON Seminary.Evaluation (CycleId, SeminarianId, VersionNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Evaluation') AND name = N'IX_Evaluation_Cycle')
    CREATE NONCLUSTERED INDEX IX_Evaluation_Cycle ON Seminary.Evaluation (CycleId, Status, Id) INCLUDE (SeminarianId, FormatorStaffId, SelfEvaluationStatus, ReleasedAt, AcknowledgedAt);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Evaluation') AND name = N'IX_Evaluation_Seminarian')
    CREATE NONCLUSTERED INDEX IX_Evaluation_Seminarian ON Seminary.Evaluation (SeminarianId, Id DESC) INCLUDE (CycleId, Status, Recommendation, ReleasedAt, VersionNumber);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Evaluation') AND name = N'IX_Evaluation_Formator')
    CREATE NONCLUSTERED INDEX IX_Evaluation_Formator ON Seminary.Evaluation (FormatorStaffId, Status, Id) INCLUDE (CycleId, SeminarianId) WHERE FormatorStaffId IS NOT NULL;
GO

-- The released "Advance" evaluation a stage change is based on (column created by script 617).
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_StageRecord_Evaluation' AND parent_object_id = OBJECT_ID(N'Seminary.StageRecord'))
    ALTER TABLE Seminary.StageRecord ADD CONSTRAINT FK_StageRecord_Evaluation FOREIGN KEY (BasedOnEvaluationId) REFERENCES Seminary.Evaluation (Id);
GO

-- Narratives per dimension: strengths and areas for growth (Formator), or the seminarian's own text (self-evaluation).
IF OBJECT_ID(N'Seminary.EvaluationDimension', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.EvaluationDimension
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        EvaluationId int           NOT NULL,
        AuthorKind   tinyint       NOT NULL,
        Dimension    tinyint       NOT NULL,
        Strengths    nvarchar(max) NULL,
        GrowthAreas  nvarchar(max) NULL,
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_EvaluationDimension_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int           NULL,
        UpdatedAt    datetime2(3)  NULL,
        CONSTRAINT PK_EvaluationDimension PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_EvaluationDimension_Evaluation FOREIGN KEY (EvaluationId) REFERENCES Seminary.Evaluation (Id),
        CONSTRAINT CK_EvaluationDimension_Author CHECK (AuthorKind IN (1, 2)),
        CONSTRAINT CK_EvaluationDimension_Dimension CHECK (Dimension BETWEEN 1 AND 4)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.EvaluationDimension') AND name = N'UX_EvaluationDimension_Key')
    CREATE UNIQUE NONCLUSTERED INDEX UX_EvaluationDimension_Key ON Seminary.EvaluationDimension (EvaluationId, AuthorKind, Dimension);
GO

-- The answer or rating per template criterion.
IF OBJECT_ID(N'Seminary.EvaluationAnswer', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.EvaluationAnswer
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        EvaluationId int           NOT NULL,
        AuthorKind   tinyint       NOT NULL,
        CriterionId  int           NOT NULL,
        RatingId     int           NULL,
        AnswerText   nvarchar(max) NULL,
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_EvaluationAnswer_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int           NULL,
        UpdatedAt    datetime2(3)  NULL,
        CONSTRAINT PK_EvaluationAnswer PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_EvaluationAnswer_Evaluation FOREIGN KEY (EvaluationId) REFERENCES Seminary.Evaluation (Id),
        CONSTRAINT FK_EvaluationAnswer_Criterion FOREIGN KEY (CriterionId) REFERENCES Seminary.TemplateCriterion (Id),
        CONSTRAINT FK_EvaluationAnswer_Rating FOREIGN KEY (RatingId) REFERENCES Seminary.MasterValue (Id),
        CONSTRAINT CK_EvaluationAnswer_Author CHECK (AuthorKind IN (1, 2))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.EvaluationAnswer') AND name = N'UX_EvaluationAnswer_Key')
    CREATE UNIQUE NONCLUSTERED INDEX UX_EvaluationAnswer_Key ON Seminary.EvaluationAnswer (EvaluationId, AuthorKind, CriterionId) INCLUDE (RatingId);
GO

IF OBJECT_ID(N'Seminary.ReviewVote', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.ReviewVote
    (
        Id           int            IDENTITY (1, 1) NOT NULL,
        EvaluationId int            NOT NULL,
        StaffId      int            NOT NULL,
        Vote         tinyint        NOT NULL,
        Comment      nvarchar(2000) NULL,
        CreatedBy    int            NULL,
        CreatedAt    datetime2(3)   NOT NULL CONSTRAINT DF_ReviewVote_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int            NULL,
        UpdatedAt    datetime2(3)   NULL,
        CONSTRAINT PK_ReviewVote PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ReviewVote_Evaluation FOREIGN KEY (EvaluationId) REFERENCES Seminary.Evaluation (Id),
        CONSTRAINT FK_ReviewVote_Staff FOREIGN KEY (StaffId) REFERENCES Seminary.Staff (Id),
        CONSTRAINT CK_ReviewVote_Vote CHECK (Vote BETWEEN 1 AND 4)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.ReviewVote') AND name = N'UX_ReviewVote_Staff')
    CREATE UNIQUE NONCLUSTERED INDEX UX_ReviewVote_Staff ON Seminary.ReviewVote (EvaluationId, StaffId) INCLUDE (Vote);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.ReviewVote') AND name = N'IX_ReviewVote_Staff')
    CREATE NONCLUSTERED INDEX IX_ReviewVote_Staff ON Seminary.ReviewVote (StaffId, EvaluationId);
GO
