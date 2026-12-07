-- Seminary Portal: the master lists each seminary keeps in Administration > Settings (Fields and Pages section 8): year levels, grade scale, the simple value lists, and the evaluation form
-- templates. Depends on 612 to 614. Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
--
-- Tables
--   Seminary.YearLevel           the US year levels (URD 5.4: Minor Seminary Grades 9-12, Propaedeutic Year, College I-IV, Pre-Theology I-II, Theology I-III, Pastoral Year, Theology IV),
--                                each tied to its stage. Seeded per seminary by the seminary procedure when the seminary is added.
--   Seminary.GradeScale          the seminary's grade scale: Order (SortOrder), Grade, Description, Passing. No GPA, no grade points.
--   Seminary.MasterValue         the simple lists, by MasterType: 1 Course Area, 2 Placement Type, 3 Status Change Reason, 4 Admissions Checklist Item, 5 Rating Scale, 6 Document Type.
--                                CreditCategory (course areas only) feeds the Theology prerequisite check: 1 Philosophy, 2 Undergraduate Theology, NULL = neither.
--                                Code marks a value the system recognises (checklist items: CONSENT, PSYCHOLOGICAL, MEDICAL, BAPTISM, CONFIRMATION, SAFE_ENVIRONMENT ...); seeded by
--                                script 625 and never changed by the Admin; NULL for a value the seminary added.
--                                AppliesTo (status change reasons only) lists the StatusChange.ChangeType values the reason is offered for, comma separated ("1,3,4"); NULL = every type.
--                                IsConfidential marks a checklist item or document type that needs the Confidential Documents right (psychological and medical reports).
--   Seminary.EvaluationTemplate  a form template. TemplateKind 1 Formator Evaluation, 2 Self-Evaluation.
--   Seminary.TemplateCriterion   the criteria / questions of a template, by Dimension: 1 Human, 2 Spiritual, 3 Intellectual, 4 Pastoral.
-- An inactive value is hidden from new entries; past records keep it (Fields and Pages section 18).

IF OBJECT_ID(N'Seminary.YearLevel', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.YearLevel
    (
        Id         int          IDENTITY (1, 1) NOT NULL,
        SeminaryId int          NOT NULL,
        Name       nvarchar(60) NOT NULL,
        StageId    tinyint      NOT NULL,
        SortOrder  int          NOT NULL,
        IsActive   bit          NOT NULL CONSTRAINT DF_YearLevel_IsActive DEFAULT (1),
        CreatedBy  int          NULL,
        CreatedAt  datetime2(3) NOT NULL CONSTRAINT DF_YearLevel_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy  int          NULL,
        UpdatedAt  datetime2(3) NULL,
        CONSTRAINT PK_YearLevel PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_YearLevel_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_YearLevel_Stage FOREIGN KEY (StageId) REFERENCES Seminary.Stage (Id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.YearLevel') AND name = N'UX_YearLevel_Name')
    CREATE UNIQUE NONCLUSTERED INDEX UX_YearLevel_Name ON Seminary.YearLevel (SeminaryId, Name);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.YearLevel') AND name = N'IX_YearLevel_Order')
    CREATE NONCLUSTERED INDEX IX_YearLevel_Order ON Seminary.YearLevel (SeminaryId, SortOrder, Id) INCLUDE (Name, StageId, IsActive);
GO

IF OBJECT_ID(N'Seminary.GradeScale', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.GradeScale
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        SeminaryId  int           NOT NULL,
        SortOrder   int           NOT NULL,
        Grade       nvarchar(10)  NOT NULL,
        Description nvarchar(100) NULL,
        IsPassing   bit           NOT NULL,
        IsActive    bit           NOT NULL CONSTRAINT DF_GradeScale_IsActive DEFAULT (1),
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_GradeScale_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_GradeScale PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_GradeScale_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.GradeScale') AND name = N'UX_GradeScale_Grade')
    CREATE UNIQUE NONCLUSTERED INDEX UX_GradeScale_Grade ON Seminary.GradeScale (SeminaryId, Grade);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.GradeScale') AND name = N'IX_GradeScale_Order')
    CREATE NONCLUSTERED INDEX IX_GradeScale_Order ON Seminary.GradeScale (SeminaryId, SortOrder, Id) INCLUDE (Grade, Description, IsPassing, IsActive);
GO

IF OBJECT_ID(N'Seminary.MasterValue', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.MasterValue
    (
        Id             int           IDENTITY (1, 1) NOT NULL,
        SeminaryId     int           NOT NULL,
        MasterType     tinyint       NOT NULL,
        Value          nvarchar(150) NOT NULL,
        Code           nvarchar(30)  NULL,
        SortOrder      int           NOT NULL CONSTRAINT DF_MasterValue_SortOrder DEFAULT (0),
        CreditCategory tinyint       NULL,
        IsRequired     bit           NOT NULL CONSTRAINT DF_MasterValue_IsRequired DEFAULT (0),
        IsConfidential bit           NOT NULL CONSTRAINT DF_MasterValue_IsConfidential DEFAULT (0),
        HasExpiry      bit           NOT NULL CONSTRAINT DF_MasterValue_HasExpiry DEFAULT (0),
        AppliesTo      nvarchar(20)  NULL,
        IsActive       bit           NOT NULL CONSTRAINT DF_MasterValue_IsActive DEFAULT (1),
        CreatedBy      int           NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_MasterValue_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int           NULL,
        UpdatedAt      datetime2(3)  NULL,
        CONSTRAINT PK_MasterValue PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MasterValue_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT CK_MasterValue_Type CHECK (MasterType BETWEEN 1 AND 6),
        CONSTRAINT CK_MasterValue_CreditCategory CHECK (CreditCategory IS NULL OR (MasterType = 1 AND CreditCategory IN (1, 2)))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.MasterValue') AND name = N'UX_MasterValue_Value')
    CREATE UNIQUE NONCLUSTERED INDEX UX_MasterValue_Value ON Seminary.MasterValue (SeminaryId, MasterType, Value);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.MasterValue') AND name = N'UX_MasterValue_Code')
    CREATE UNIQUE NONCLUSTERED INDEX UX_MasterValue_Code ON Seminary.MasterValue (SeminaryId, MasterType, Code) WHERE Code IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.MasterValue') AND name = N'IX_MasterValue_Order')
    CREATE NONCLUSTERED INDEX IX_MasterValue_Order ON Seminary.MasterValue (SeminaryId, MasterType, SortOrder, Id) INCLUDE (Value, IsActive, CreditCategory, IsRequired, IsConfidential);
GO

IF OBJECT_ID(N'Seminary.EvaluationTemplate', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.EvaluationTemplate
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        SeminaryId   int           NOT NULL,
        Name         nvarchar(150) NOT NULL,
        TemplateKind tinyint       NOT NULL,
        IsActive     bit           NOT NULL CONSTRAINT DF_EvaluationTemplate_IsActive DEFAULT (1),
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_EvaluationTemplate_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int           NULL,
        UpdatedAt    datetime2(3)  NULL,
        CONSTRAINT PK_EvaluationTemplate PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_EvaluationTemplate_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT CK_EvaluationTemplate_Kind CHECK (TemplateKind IN (1, 2))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.EvaluationTemplate') AND name = N'UX_EvaluationTemplate_Name')
    CREATE UNIQUE NONCLUSTERED INDEX UX_EvaluationTemplate_Name ON Seminary.EvaluationTemplate (SeminaryId, Name);
GO

IF OBJECT_ID(N'Seminary.TemplateCriterion', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.TemplateCriterion
    (
        Id         int           IDENTITY (1, 1) NOT NULL,
        TemplateId int           NOT NULL,
        Dimension  tinyint       NOT NULL,
        Prompt     nvarchar(500) NOT NULL,
        SortOrder  int           NOT NULL CONSTRAINT DF_TemplateCriterion_SortOrder DEFAULT (0),
        IsActive   bit           NOT NULL CONSTRAINT DF_TemplateCriterion_IsActive DEFAULT (1),
        CreatedBy  int           NULL,
        CreatedAt  datetime2(3)  NOT NULL CONSTRAINT DF_TemplateCriterion_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy  int           NULL,
        UpdatedAt  datetime2(3)  NULL,
        CONSTRAINT PK_TemplateCriterion PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_TemplateCriterion_Template FOREIGN KEY (TemplateId) REFERENCES Seminary.EvaluationTemplate (Id),
        CONSTRAINT CK_TemplateCriterion_Dimension CHECK (Dimension BETWEEN 1 AND 4)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.TemplateCriterion') AND name = N'IX_TemplateCriterion_Template')
    CREATE NONCLUSTERED INDEX IX_TemplateCriterion_Template ON Seminary.TemplateCriterion (TemplateId, Dimension, SortOrder, Id) INCLUDE (Prompt, IsActive);
GO
