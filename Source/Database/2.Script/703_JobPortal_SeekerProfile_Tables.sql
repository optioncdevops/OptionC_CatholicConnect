-- 703_JobPortal_SeekerProfile_Tables.sql
-- Job Portal, phase JP3 seeker profile (2026-12-04, .claude/phases/JobPortal/phase-3-seeker-profile/PHASE.md decisions D3-1 to D3-9; Doc/Migration/JobPortal/README.md
-- JP-D11, JP-D12, JP-D13, JP-D14, JP-D16, JP-D17, JP-D21): the tables of My Profile, My Résumés and Job Preferences. The procedures are in 704 (profile), 705
-- (résumés) and 706 (preferences, with fn_VisibleJob re-created for the movers' rule).
--
--   JobPortal.LanguageLevel             lookup, seeded (MERGE on Id): 1 Basic, 2 Conversational, 3 Fluent, 4 Native.
--   JobPortal.Profile                   one row per Job Seeker account (AccountId = JobPortal.Account.Id), created on the first save of any section: Headline (up to
--                                       150), About (up to 2,000), plain text only (D3-4). ON DELETE CASCADE from Account: an account row is never deleted by the
--                                       application (it is set inactive), so the cascade only keeps a hand-made delete of an account from leaving its personal data.
--   JobPortal.ProfileExperience         up to 20 per profile (SortOrder 1 to 20): Title, Organization (1 to 150), Location (up to 150), StartMonth (the first of a
--                                       month), EndMonth (the first of a month not before StartMonth, or NULL = current), Description (up to 2,000).
--   JobPortal.ProfileEducation          up to 10: School (1 to 150), Qualification, Field (up to 150), EducationLevelId (JobPortal.EducationLevel, optional),
--                                       StartYear, EndYear (1950 to this year + 10, optional, end not before start).
--   JobPortal.ProfileCertification      up to 20: Name (1 to 150), Issuer (up to 150), IssuedMonth, ExpiresMonth (the first of a month, optional, expires not before
--                                       issued), Link (https only, up to 500), Description (up to 2,000).
--   JobPortal.ProfileSkill              up to 50 skills of the fixed list (JobPortal.Skill, JP1c), each once; SortOrder keeps the seeker's order.
--   JobPortal.ProfileLanguage           up to 10: Name (1 to 50, unique per profile), LevelId (JobPortal.LanguageLevel).
--   JobPortal.ProfileBadge              the seeker's choice per badge (D3-3: badges are opt-in): Kind (1 to 7, enum ProfileBadgeKind) + SourceId (the id of the
--                                       source row, see JobPortal.fn_AccountBadge in 704) + IsShown. No row = hidden. A row of a badge that no longer exists is
--                                       ignored when read and dropped by the next save of the badges.
--   JobPortal.Resume                    the résumé library (D3-7, JP-D11, JP-D21): up to 5 per account, at most one IsDefault (UX_Resume_Default), Name (the display
--                                       and download name, 1 to 100), FileName (the server-chosen stored name, GUID + extension; never leaves the API), FileType
--                                       ('pdf', 'doc', 'docx'), SizeBytes (1 to 5 MB), UploadedAt. Removed rows are deleted (the API removes the file).
--   JobPortal.Preference                one row per Job Seeker account, created on the first save: OpenToWork (adults only, D3-8, JP-D16).
--   JobPortal.PreferenceEmploymentType  the employment types the seeker wants (JobPortal.EmploymentType).
--   JobPortal.PreferenceWorkplaceType   the workplace types the seeker wants (JobPortal.WorkplaceType).
--   JobPortal.PreferencePlace           Places I Would Work (JP-D12): up to 5, PlaceKind 1 diocese, 2 vicariate (deanery), 3 parish + PlaceId (no foreign key: it
--                                       names one of three tables, as JobPortal.JobAudience). Read by fn_VisibleJob for the movers' rule (706).
--
-- Indexes (rule 0.28.7, every foreign-key column has one): the child tables are clustered on (AccountId, ...), which is also the index of their AccountId foreign
-- key and the seek of every read of a profile; IX_ProfileEducation_EducationLevelId (filtered), IX_ProfileSkill_SkillId, IX_ProfileLanguage_LevelId,
-- UX_ProfileLanguage_AccountId_Name, IX_Resume_AccountId (the list, covering), UX_Resume_Default (one default per account), IX_PreferenceEmploymentType_EmploymentTypeId,
-- IX_PreferenceWorkplaceType_WorkplaceTypeId, IX_PreferencePlace_Place (PlaceKind, PlaceId) INCLUDE (AccountId): the reverse lookup "who would work here" (JP6, JP7).
-- Depends on: 672_JobPortal_Schema.sql, 674_JobPortal_Account.sql, 691_JobPortal_Job.sql (EmploymentType, WorkplaceType, EducationLevel, Skill).
-- Check: Source/Tests/Database/JobPortal/phase-3-seeker-profile/. Safe to run more than once. Run with sqlcmd -C -I -b (filtered indexes need QUOTED_IDENTIFIER ON).

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'JobPortal.LanguageLevel', N'U') IS NULL
    CREATE TABLE JobPortal.LanguageLevel (Id tinyint NOT NULL, Name nvarchar(50) NOT NULL, SortOrder tinyint NOT NULL, CONSTRAINT PK_LanguageLevel PRIMARY KEY CLUSTERED (Id));
GO

MERGE JobPortal.LanguageLevel AS t
USING (VALUES (CAST(1 AS tinyint), N'Basic', CAST(1 AS tinyint)), (2, N'Conversational', 2), (3, N'Fluent', 3), (4, N'Native', 4)) AS s (Id, Name, SortOrder)
ON t.Id = s.Id
WHEN MATCHED AND (t.Name <> s.Name OR t.SortOrder <> s.SortOrder) THEN UPDATE SET Name = s.Name, SortOrder = s.SortOrder
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (s.Id, s.Name, s.SortOrder);
GO

IF OBJECT_ID(N'JobPortal.Profile', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.Profile
    (
        AccountId int            NOT NULL,
        Headline  nvarchar(150)  NULL,
        About     nvarchar(2000) NULL,
        CreatedAt datetime2(3)   NOT NULL CONSTRAINT DF_Profile_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt datetime2(3)   NULL,
        CONSTRAINT PK_Profile PRIMARY KEY CLUSTERED (AccountId),
        CONSTRAINT FK_Profile_Account FOREIGN KEY (AccountId) REFERENCES JobPortal.Account (Id) ON DELETE CASCADE
    );
END
GO

IF OBJECT_ID(N'JobPortal.ProfileExperience', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.ProfileExperience
    (
        AccountId    int            NOT NULL,
        SortOrder    tinyint        NOT NULL,
        Title        nvarchar(150)  NOT NULL,
        Organization nvarchar(150)  NOT NULL,
        Location     nvarchar(150)  NULL,
        StartMonth   date           NOT NULL,
        EndMonth     date           NULL,
        Description  nvarchar(2000) NULL,
        CONSTRAINT PK_ProfileExperience PRIMARY KEY CLUSTERED (AccountId, SortOrder),
        CONSTRAINT FK_ProfileExperience_Profile FOREIGN KEY (AccountId) REFERENCES JobPortal.Profile (AccountId) ON DELETE CASCADE,
        CONSTRAINT CK_ProfileExperience_Months CHECK (DAY(StartMonth) = 1 AND (EndMonth IS NULL OR (DAY(EndMonth) = 1 AND EndMonth >= StartMonth)))
    );
END
GO

IF OBJECT_ID(N'JobPortal.ProfileEducation', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.ProfileEducation
    (
        AccountId        int           NOT NULL,
        SortOrder        tinyint       NOT NULL,
        School           nvarchar(150) NOT NULL,
        Qualification    nvarchar(150) NULL,
        Field            nvarchar(150) NULL,
        EducationLevelId tinyint       NULL,
        StartYear        smallint      NULL,
        EndYear          smallint      NULL,
        CONSTRAINT PK_ProfileEducation PRIMARY KEY CLUSTERED (AccountId, SortOrder),
        CONSTRAINT FK_ProfileEducation_Profile FOREIGN KEY (AccountId) REFERENCES JobPortal.Profile (AccountId) ON DELETE CASCADE,
        CONSTRAINT FK_ProfileEducation_EducationLevel FOREIGN KEY (EducationLevelId) REFERENCES JobPortal.EducationLevel (Id),
        CONSTRAINT CK_ProfileEducation_Years CHECK ((StartYear IS NULL OR StartYear >= 1950) AND (EndYear IS NULL OR EndYear >= 1950)
                                                    AND (StartYear IS NULL OR EndYear IS NULL OR EndYear >= StartYear))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ProfileEducation') AND name = N'IX_ProfileEducation_EducationLevelId')
    CREATE INDEX IX_ProfileEducation_EducationLevelId ON JobPortal.ProfileEducation (EducationLevelId) WHERE EducationLevelId IS NOT NULL;
GO

IF OBJECT_ID(N'JobPortal.ProfileCertification', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.ProfileCertification
    (
        AccountId    int            NOT NULL,
        SortOrder    tinyint        NOT NULL,
        Name         nvarchar(150)  NOT NULL,
        Issuer       nvarchar(150)  NULL,
        IssuedMonth  date           NULL,
        ExpiresMonth date           NULL,
        Link         nvarchar(500)  NULL,
        Description  nvarchar(2000) NULL,
        CONSTRAINT PK_ProfileCertification PRIMARY KEY CLUSTERED (AccountId, SortOrder),
        CONSTRAINT FK_ProfileCertification_Profile FOREIGN KEY (AccountId) REFERENCES JobPortal.Profile (AccountId) ON DELETE CASCADE,
        CONSTRAINT CK_ProfileCertification_Months CHECK ((IssuedMonth IS NULL OR DAY(IssuedMonth) = 1) AND (ExpiresMonth IS NULL OR DAY(ExpiresMonth) = 1)
                                                         AND (IssuedMonth IS NULL OR ExpiresMonth IS NULL OR ExpiresMonth >= IssuedMonth)),
        CONSTRAINT CK_ProfileCertification_Link CHECK (Link IS NULL OR Link LIKE N'https://_%')
    );
END
GO

IF OBJECT_ID(N'JobPortal.ProfileSkill', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.ProfileSkill
    (
        AccountId int     NOT NULL,
        SkillId   int     NOT NULL,
        SortOrder tinyint NOT NULL,
        CONSTRAINT PK_ProfileSkill PRIMARY KEY CLUSTERED (AccountId, SkillId),
        CONSTRAINT FK_ProfileSkill_Profile FOREIGN KEY (AccountId) REFERENCES JobPortal.Profile (AccountId) ON DELETE CASCADE,
        CONSTRAINT FK_ProfileSkill_Skill FOREIGN KEY (SkillId) REFERENCES JobPortal.Skill (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ProfileSkill') AND name = N'IX_ProfileSkill_SkillId')
    CREATE INDEX IX_ProfileSkill_SkillId ON JobPortal.ProfileSkill (SkillId);
GO

IF OBJECT_ID(N'JobPortal.ProfileLanguage', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.ProfileLanguage
    (
        AccountId int          NOT NULL,
        SortOrder tinyint      NOT NULL,
        Name      nvarchar(50) NOT NULL,
        LevelId   tinyint      NOT NULL,
        CONSTRAINT PK_ProfileLanguage PRIMARY KEY CLUSTERED (AccountId, SortOrder),
        CONSTRAINT FK_ProfileLanguage_Profile FOREIGN KEY (AccountId) REFERENCES JobPortal.Profile (AccountId) ON DELETE CASCADE,
        CONSTRAINT FK_ProfileLanguage_LanguageLevel FOREIGN KEY (LevelId) REFERENCES JobPortal.LanguageLevel (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ProfileLanguage') AND name = N'UX_ProfileLanguage_AccountId_Name')
    CREATE UNIQUE INDEX UX_ProfileLanguage_AccountId_Name ON JobPortal.ProfileLanguage (AccountId, Name);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.ProfileLanguage') AND name = N'IX_ProfileLanguage_LevelId')
    CREATE INDEX IX_ProfileLanguage_LevelId ON JobPortal.ProfileLanguage (LevelId);
GO

IF OBJECT_ID(N'JobPortal.ProfileBadge', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.ProfileBadge
    (
        AccountId int     NOT NULL,
        Kind      tinyint NOT NULL,
        SourceId  int     NOT NULL,
        IsShown   bit     NOT NULL,
        CONSTRAINT PK_ProfileBadge PRIMARY KEY CLUSTERED (AccountId, Kind, SourceId),
        CONSTRAINT FK_ProfileBadge_Profile FOREIGN KEY (AccountId) REFERENCES JobPortal.Profile (AccountId) ON DELETE CASCADE,
        CONSTRAINT CK_ProfileBadge_Kind CHECK (Kind BETWEEN 1 AND 7)
    );
END
GO

IF OBJECT_ID(N'JobPortal.Resume', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.Resume
    (
        Id         int           IDENTITY(1, 1) NOT NULL,
        AccountId  int           NOT NULL,
        Name       nvarchar(100) NOT NULL,
        FileName   nvarchar(100) NOT NULL,
        FileType   varchar(4)    NOT NULL,
        SizeBytes  int           NOT NULL,
        IsDefault  bit           NOT NULL CONSTRAINT DF_Resume_IsDefault DEFAULT (0),
        UploadedAt datetime2(3)  NOT NULL CONSTRAINT DF_Resume_UploadedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt  datetime2(3)  NULL,
        CONSTRAINT PK_Resume PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Resume_Account FOREIGN KEY (AccountId) REFERENCES JobPortal.Account (Id) ON DELETE CASCADE,
        CONSTRAINT CK_Resume_FileType CHECK (FileType IN ('pdf', 'doc', 'docx')),
        CONSTRAINT CK_Resume_SizeBytes CHECK (SizeBytes BETWEEN 1 AND 5242880)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Resume') AND name = N'IX_Resume_AccountId')
    CREATE INDEX IX_Resume_AccountId ON JobPortal.Resume (AccountId) INCLUDE (Name, FileType, SizeBytes, IsDefault, UploadedAt);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Resume') AND name = N'UX_Resume_Default')
    CREATE UNIQUE INDEX UX_Resume_Default ON JobPortal.Resume (AccountId) WHERE IsDefault = 1;
GO

IF OBJECT_ID(N'JobPortal.Preference', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.Preference
    (
        AccountId  int          NOT NULL,
        OpenToWork bit          NOT NULL CONSTRAINT DF_Preference_OpenToWork DEFAULT (0),
        CreatedAt  datetime2(3) NOT NULL CONSTRAINT DF_Preference_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt  datetime2(3) NULL,
        CONSTRAINT PK_Preference PRIMARY KEY CLUSTERED (AccountId),
        CONSTRAINT FK_Preference_Account FOREIGN KEY (AccountId) REFERENCES JobPortal.Account (Id) ON DELETE CASCADE
    );
END
GO

IF OBJECT_ID(N'JobPortal.PreferenceEmploymentType', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.PreferenceEmploymentType
    (
        AccountId        int     NOT NULL,
        EmploymentTypeId tinyint NOT NULL,
        CONSTRAINT PK_PreferenceEmploymentType PRIMARY KEY CLUSTERED (AccountId, EmploymentTypeId),
        CONSTRAINT FK_PreferenceEmploymentType_Preference FOREIGN KEY (AccountId) REFERENCES JobPortal.Preference (AccountId) ON DELETE CASCADE,
        CONSTRAINT FK_PreferenceEmploymentType_EmploymentType FOREIGN KEY (EmploymentTypeId) REFERENCES JobPortal.EmploymentType (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.PreferenceEmploymentType') AND name = N'IX_PreferenceEmploymentType_EmploymentTypeId')
    CREATE INDEX IX_PreferenceEmploymentType_EmploymentTypeId ON JobPortal.PreferenceEmploymentType (EmploymentTypeId);
GO

IF OBJECT_ID(N'JobPortal.PreferenceWorkplaceType', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.PreferenceWorkplaceType
    (
        AccountId       int     NOT NULL,
        WorkplaceTypeId tinyint NOT NULL,
        CONSTRAINT PK_PreferenceWorkplaceType PRIMARY KEY CLUSTERED (AccountId, WorkplaceTypeId),
        CONSTRAINT FK_PreferenceWorkplaceType_Preference FOREIGN KEY (AccountId) REFERENCES JobPortal.Preference (AccountId) ON DELETE CASCADE,
        CONSTRAINT FK_PreferenceWorkplaceType_WorkplaceType FOREIGN KEY (WorkplaceTypeId) REFERENCES JobPortal.WorkplaceType (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.PreferenceWorkplaceType') AND name = N'IX_PreferenceWorkplaceType_WorkplaceTypeId')
    CREATE INDEX IX_PreferenceWorkplaceType_WorkplaceTypeId ON JobPortal.PreferenceWorkplaceType (WorkplaceTypeId);
GO

IF OBJECT_ID(N'JobPortal.PreferencePlace', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.PreferencePlace
    (
        AccountId int     NOT NULL,
        PlaceKind tinyint NOT NULL,
        PlaceId   int     NOT NULL,
        CONSTRAINT PK_PreferencePlace PRIMARY KEY CLUSTERED (AccountId, PlaceKind, PlaceId),
        CONSTRAINT FK_PreferencePlace_Preference FOREIGN KEY (AccountId) REFERENCES JobPortal.Preference (AccountId) ON DELETE CASCADE,
        CONSTRAINT CK_PreferencePlace_PlaceKind CHECK (PlaceKind BETWEEN 1 AND 3),
        CONSTRAINT CK_PreferencePlace_PlaceId CHECK (PlaceId > 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.PreferencePlace') AND name = N'IX_PreferencePlace_Place')
    CREATE INDEX IX_PreferencePlace_Place ON JobPortal.PreferencePlace (PlaceKind, PlaceId) INCLUDE (AccountId);
GO
