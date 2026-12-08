-- Job Portal, phase JP1a (2026-12-04, Doc/Migration/JobPortal/README.md decisions JP-D18, JP-D19, JP-D21; .claude/phases/JobPortal/phase-1a-job-post/PHASE.md):
-- the employer profile of a posting unit and the job post of README section 3.4 (the application form builder is JP1b, the audience JP2).
--
--   JobPortal.EmploymentType, WorkplaceType, ExperienceLevel, EducationLevel   lookups with fixed ids, seeded by MERGE (names may change, ids never)
--   JobPortal.Skill            skill names, added on use by a job (JP3 profiles use the same rows); unique by name (case-insensitive collation)
--   JobPortal.Employer         the about text, website and logo of a posting unit: UnitKind 1 diocese, 2 parish, 3 organization (optionccom_ed) + UnitId
--   JobPortal.Job              a job of a posting unit (OwnerKind + OwnerId, the same kinds as Employer): the unit owns the job, any poster of the unit manages it.
--                              HiringKind 1 diocese, 2 parish, 3 organization, 4 institution (sponsored by the posting diocese or parish, JP-Q3) + HiringId, and
--                              HiringName, a copy of the name taken at every save. Status 1 Draft, 2 Published, 3 Closed by hand; the state shown is read from the
--                              dates (1 Draft, 2 Scheduled: published with PublishAt in the future, 3 Open, 4 Closed: closed by hand or ClosingDate passed).
--                              "Today" is the earliest calendar date anywhere (UTC minus 12 hours), so a job stays open until its closing date has ended
--                              everywhere. ApplyMethod 1 in Job Portal, 2 on the employer's website (ApplyUrl, https, checked by the API); ResumeMode and
--                              CoverLetterMode 1 Required, 2 Optional, 3 Hidden (used by the form of JP1b and JP4); OpenToMovers is JP2 (JP-D12).
--                              Rich text columns hold HTML already sanitised by the API (ConversionHelper.ToSafeRichText). Soft delete (Drafts only).
--   JobPortal.JobSkill, JobLanguage, JobRequirement   the skills (by Skill id), languages and stated requirements of a job, in the poster's order
--   JobPortal.fn_PosterUnit(@AccountId)          the posting unit of a current Poster account (no row for a Job Seeker or an account no longer current)
--   JobPortal.fn_PosterHiringUnit(@AccountId)    what the Poster may hire for: the unit itself and the active institutions it sponsors, with a default location
--   JobPortal.usp_Job_SaveLists                  replaces the skills, languages and requirements of a job from JSON arrays (called inside the caller's transaction)
--
-- JobPortal.usp_Employer_Manage, @ActionId in ascending order with no gap (every action is scoped to fn_PosterUnit(@AccountId)):
--   1 (DefaultNumber.One)   get the employer profile of the poster's unit (a row even before the first save; no row = not a Poster)
--   2 (DefaultNumber.Two)   save the about text and website (insert or update); Result 1, or -2 not a Poster
--   3 (DefaultNumber.Three) set or remove the logo file name; Result 1 and OldFileName (the file the API removes), or -2
--
-- JobPortal.usp_Job_Manage, @ActionId in ascending order with no gap (every action is scoped to the jobs of fn_PosterUnit(@AccountId)):
--   1 (DefaultNumber.One)    insert a Draft with its lists; Result = the new id
--   2 (DefaultNumber.Two)    update a Draft, Scheduled or Open job with its lists; Result 1
--   3 (DefaultNumber.Three)  delete a Draft (soft); Result 1 with CoverFileName and DescriptionFileName (the files the API removes)
--   4 (DefaultNumber.Four)   get one job: the job, then its skills, languages and requirements (four result sets; no job row = not found)
--   5 (DefaultNumber.Five)   My Jobs: one page (title prefix search, state filter, sort whitelist Title, ClosingDate, State, CreatedAt (default), tie-breaker Id),
--                            then the total count
--   6 (DefaultNumber.Six)    publish a Draft or re-schedule a Scheduled job: now (@PublishAt NULL or past) or on @PublishAt; Result 1
--   7 (DefaultNumber.Seven)  close a Scheduled or Open job; Result 1
--   8 (DefaultNumber.Eight)  reopen a Closed job with a new @ClosingDate; Result 1
--   9 (DefaultNumber.Nine)   duplicate a job as a new Draft with its lists, without its files; Result = the new id with the source's CoverFileName,
--                            DescriptionFileName and DescriptionFileTitle (the API copies the files and sets them with 10 and 11)
--   10 (DefaultNumber.Ten)   set or remove the cover photo file name; Result 1 and OldFileName
--   11 (DefaultNumber.Eleven) set or remove the job-description file name and its shown title; Result 1 and OldFileName
--   12 (DefaultNumber.Twelve) the options of the job form: what the poster may hire for, then the categories (dbo.InstitutionRoleCategory), employment types,
--                            workplace types, experience levels and education levels (six result sets; no hiring row = not a Poster)
--   any other value: THROW 50001.
-- Result codes of the write actions (JobPortal Infrastructure enum JobManageStatus): -1 not found (or not of the poster's unit), -2 not a Poster, -3 the hiring
-- unit is not one the poster may hire for, -4 the job is not in a state that allows the action, -5 the closing date has passed (or is before the publish date),
-- -6 a category or lookup id does not exist.
--
-- Indexes relied on: PK_Account (fn_AccountCurrent by id), IX_Job_Owner (filtered on IsDeleted = 0: My Jobs and every scoped read), PK_Job, PK_JobSkill,
-- PK_JobLanguage, PK_JobRequirement, UX_Skill_Name, UX_Employer_UnitKind_UnitId, IX_Institution_List (dbo, DioceseId + SponsorKind).
-- Plan check (2026-12-04): action 5 seeks IX_Job_Owner for the poster's unit (a unit has tens to hundreds of jobs, never the whole table); the title search is a
-- prefix LIKE with the wildcards escaped; OPTION (RECOMPILE) for the optional filters. The 100,000-row check is in
-- Source/Tests/Database/JobPortal/phase-1a-job-post/db-plan-691-job-list.sql (rolled back).
-- Depends on: 672_JobPortal_Schema.sql, 674_JobPortal_Account.sql, 675_JobPortal_AccountSourceCheck.sql, dbo.Diocese, dbo.Parish, dbo.State, dbo.Institution,
-- dbo.InstitutionRoleCategory. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'JobPortal.EmploymentType', N'U') IS NULL
    CREATE TABLE JobPortal.EmploymentType (Id tinyint NOT NULL, Name nvarchar(50) NOT NULL, SortOrder tinyint NOT NULL, CONSTRAINT PK_EmploymentType PRIMARY KEY CLUSTERED (Id));
GO

MERGE JobPortal.EmploymentType AS t
USING (VALUES (CAST(1 AS tinyint), N'Full Time', CAST(1 AS tinyint)), (2, N'Part Time', 2), (3, N'Contract', 3), (4, N'Temporary', 4), (5, N'Volunteer', 5), (6, N'Internship', 6)) AS s (Id, Name, SortOrder)
ON t.Id = s.Id
WHEN MATCHED AND (t.Name <> s.Name OR t.SortOrder <> s.SortOrder) THEN UPDATE SET Name = s.Name, SortOrder = s.SortOrder
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (s.Id, s.Name, s.SortOrder);
GO

IF OBJECT_ID(N'JobPortal.WorkplaceType', N'U') IS NULL
    CREATE TABLE JobPortal.WorkplaceType (Id tinyint NOT NULL, Name nvarchar(50) NOT NULL, SortOrder tinyint NOT NULL, CONSTRAINT PK_WorkplaceType PRIMARY KEY CLUSTERED (Id));
GO

MERGE JobPortal.WorkplaceType AS t
USING (VALUES (CAST(1 AS tinyint), N'On-site', CAST(1 AS tinyint)), (2, N'Hybrid', 2), (3, N'Remote', 3)) AS s (Id, Name, SortOrder)
ON t.Id = s.Id
WHEN MATCHED AND (t.Name <> s.Name OR t.SortOrder <> s.SortOrder) THEN UPDATE SET Name = s.Name, SortOrder = s.SortOrder
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (s.Id, s.Name, s.SortOrder);
GO

IF OBJECT_ID(N'JobPortal.ExperienceLevel', N'U') IS NULL
    CREATE TABLE JobPortal.ExperienceLevel (Id tinyint NOT NULL, Name nvarchar(50) NOT NULL, SortOrder tinyint NOT NULL, CONSTRAINT PK_ExperienceLevel PRIMARY KEY CLUSTERED (Id));
GO

MERGE JobPortal.ExperienceLevel AS t
USING (VALUES (CAST(1 AS tinyint), N'Entry Level', CAST(1 AS tinyint)), (2, N'Mid Level', 2), (3, N'Senior Level', 3), (4, N'Director', 4)) AS s (Id, Name, SortOrder)
ON t.Id = s.Id
WHEN MATCHED AND (t.Name <> s.Name OR t.SortOrder <> s.SortOrder) THEN UPDATE SET Name = s.Name, SortOrder = s.SortOrder
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (s.Id, s.Name, s.SortOrder);
GO

IF OBJECT_ID(N'JobPortal.EducationLevel', N'U') IS NULL
    CREATE TABLE JobPortal.EducationLevel (Id tinyint NOT NULL, Name nvarchar(50) NOT NULL, SortOrder tinyint NOT NULL, CONSTRAINT PK_EducationLevel PRIMARY KEY CLUSTERED (Id));
GO

MERGE JobPortal.EducationLevel AS t
USING (VALUES (CAST(1 AS tinyint), N'No Formal Requirement', CAST(1 AS tinyint)), (2, N'High School', 2), (3, N'Diploma', 3), (4, N'Bachelor''s Degree', 4), (5, N'Master''s Degree', 5), (6, N'Doctorate', 6)) AS s (Id, Name, SortOrder)
ON t.Id = s.Id
WHEN MATCHED AND (t.Name <> s.Name OR t.SortOrder <> s.SortOrder) THEN UPDATE SET Name = s.Name, SortOrder = s.SortOrder
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (s.Id, s.Name, s.SortOrder);
GO

IF OBJECT_ID(N'JobPortal.Skill', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.Skill
    (
        Id        int           IDENTITY(1, 1) NOT NULL,
        Name      nvarchar(100) NOT NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_Skill_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Skill PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Skill') AND name = N'UX_Skill_Name')
    CREATE UNIQUE INDEX UX_Skill_Name ON JobPortal.Skill (Name);
GO

IF OBJECT_ID(N'JobPortal.Employer', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.Employer
    (
        Id           int            IDENTITY(1, 1) NOT NULL,
        UnitKind     tinyint        NOT NULL,
        UnitId       int            NOT NULL,
        About        nvarchar(max)  NULL,
        Website      nvarchar(255)  NULL,
        LogoFileName nvarchar(100)  NULL,
        CreatedBy    int            NOT NULL,
        CreatedAt    datetime2(3)   NOT NULL CONSTRAINT DF_Employer_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int            NULL,
        UpdatedAt    datetime2(3)   NULL,
        CONSTRAINT PK_Employer PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_Employer_UnitKind CHECK (UnitKind BETWEEN 1 AND 3),
        CONSTRAINT FK_Employer_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES JobPortal.Account (Id),
        CONSTRAINT FK_Employer_UpdatedBy FOREIGN KEY (UpdatedBy) REFERENCES JobPortal.Account (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Employer') AND name = N'UX_Employer_UnitKind_UnitId')
    CREATE UNIQUE INDEX UX_Employer_UnitKind_UnitId ON JobPortal.Employer (UnitKind, UnitId);
GO

IF OBJECT_ID(N'JobPortal.Job', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.Job
    (
        Id                      int            IDENTITY(1, 1) NOT NULL,
        OwnerKind               tinyint        NOT NULL,
        OwnerId                 int            NOT NULL,
        HiringKind              tinyint        NOT NULL,
        HiringId                int            NOT NULL,
        HiringName              nvarchar(250)  NOT NULL,
        CuriaOffice             nvarchar(150)  NULL,
        Title                   nvarchar(150)  NOT NULL,
        CategoryId              int            NOT NULL,
        EmploymentTypeId        tinyint        NOT NULL,
        Openings                smallint       NOT NULL CONSTRAINT DF_Job_Openings DEFAULT (1),
        AboutRole               nvarchar(max)  NOT NULL,
        Responsibilities        nvarchar(max)  NULL,
        RequiredQualifications  nvarchar(max)  NULL,
        PreferredQualifications nvarchar(max)  NULL,
        Benefits                nvarchar(max)  NULL,
        ExperienceLevelId       tinyint        NULL,
        EducationLevelId        tinyint        NULL,
        WorkplaceTypeId         tinyint        NOT NULL,
        Location                nvarchar(200)  NOT NULL,
        SalaryFrom              decimal(18, 2) NULL,
        SalaryTo                decimal(18, 2) NULL,
        CurrencyCode            char(3)        NOT NULL CONSTRAINT DF_Job_CurrencyCode DEFAULT ('USD'),
        SalaryPer               tinyint        NULL,
        ShowSalary              bit            NOT NULL CONSTRAINT DF_Job_ShowSalary DEFAULT (0),
        StartDate               date           NULL,
        ClosingDate             date           NOT NULL,
        PublishAt               datetime2(3)   NULL,
        Status                  tinyint        NOT NULL CONSTRAINT DF_Job_Status DEFAULT (1),
        ClosedAt                datetime2(3)   NULL,
        ContactName             nvarchar(100)  NULL,
        ContactEmail            nvarchar(255)  NULL,
        ContactPhone            nvarchar(20)   NULL,
        ApplyMethod             tinyint        NOT NULL CONSTRAINT DF_Job_ApplyMethod DEFAULT (1),
        ApplyUrl                nvarchar(500)  NULL,
        ResumeMode              tinyint        NOT NULL CONSTRAINT DF_Job_ResumeMode DEFAULT (1),
        CoverLetterMode         tinyint        NOT NULL CONSTRAINT DF_Job_CoverLetterMode DEFAULT (2),
        OpenToMovers            bit            NOT NULL CONSTRAINT DF_Job_OpenToMovers DEFAULT (0),
        ExternalClickCount      int            NOT NULL CONSTRAINT DF_Job_ExternalClickCount DEFAULT (0),
        CoverFileName           nvarchar(100)  NULL,
        DescriptionFileName     nvarchar(100)  NULL,
        DescriptionFileTitle    nvarchar(150)  NULL,
        IsDeleted               bit            NOT NULL CONSTRAINT DF_Job_IsDeleted DEFAULT (0),
        CreatedBy               int            NOT NULL,
        CreatedAt               datetime2(3)   NOT NULL CONSTRAINT DF_Job_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy               int            NULL,
        UpdatedAt               datetime2(3)   NULL,
        CONSTRAINT PK_Job PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_Job_OwnerKind CHECK (OwnerKind BETWEEN 1 AND 3),
        CONSTRAINT CK_Job_HiringKind CHECK (HiringKind BETWEEN 1 AND 4),
        CONSTRAINT CK_Job_Openings CHECK (Openings BETWEEN 1 AND 999),
        CONSTRAINT CK_Job_Salary CHECK (SalaryFrom IS NULL OR SalaryTo IS NULL OR SalaryTo >= SalaryFrom),
        CONSTRAINT CK_Job_SalaryPer CHECK (SalaryPer IS NULL OR SalaryPer BETWEEN 1 AND 3),
        CONSTRAINT CK_Job_Status CHECK (Status BETWEEN 1 AND 3),
        CONSTRAINT CK_Job_Published CHECK (Status = 1 OR PublishAt IS NOT NULL),
        CONSTRAINT CK_Job_ApplyMethod CHECK (ApplyMethod BETWEEN 1 AND 2),
        CONSTRAINT CK_Job_ApplyUrl CHECK (ApplyMethod = 1 OR ApplyUrl IS NOT NULL),
        CONSTRAINT CK_Job_ResumeMode CHECK (ResumeMode BETWEEN 1 AND 3),
        CONSTRAINT CK_Job_CoverLetterMode CHECK (CoverLetterMode BETWEEN 1 AND 3),
        CONSTRAINT FK_Job_Category FOREIGN KEY (CategoryId) REFERENCES dbo.InstitutionRoleCategory (Id),
        CONSTRAINT FK_Job_EmploymentType FOREIGN KEY (EmploymentTypeId) REFERENCES JobPortal.EmploymentType (Id),
        CONSTRAINT FK_Job_ExperienceLevel FOREIGN KEY (ExperienceLevelId) REFERENCES JobPortal.ExperienceLevel (Id),
        CONSTRAINT FK_Job_EducationLevel FOREIGN KEY (EducationLevelId) REFERENCES JobPortal.EducationLevel (Id),
        CONSTRAINT FK_Job_WorkplaceType FOREIGN KEY (WorkplaceTypeId) REFERENCES JobPortal.WorkplaceType (Id),
        CONSTRAINT FK_Job_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES JobPortal.Account (Id),
        CONSTRAINT FK_Job_UpdatedBy FOREIGN KEY (UpdatedBy) REFERENCES JobPortal.Account (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Job') AND name = N'IX_Job_Owner')
    CREATE INDEX IX_Job_Owner ON JobPortal.Job (OwnerKind, OwnerId)
        INCLUDE (Title, HiringName, EmploymentTypeId, Location, ApplyMethod, Status, ClosingDate, PublishAt, CoverFileName, CreatedAt)
        WHERE IsDeleted = 0;
GO

IF OBJECT_ID(N'JobPortal.JobSkill', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.JobSkill
    (
        JobId     int     NOT NULL,
        SkillId   int     NOT NULL,
        SortOrder tinyint NOT NULL,
        CONSTRAINT PK_JobSkill PRIMARY KEY CLUSTERED (JobId, SkillId),
        CONSTRAINT FK_JobSkill_Job FOREIGN KEY (JobId) REFERENCES JobPortal.Job (Id),
        CONSTRAINT FK_JobSkill_Skill FOREIGN KEY (SkillId) REFERENCES JobPortal.Skill (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.JobSkill') AND name = N'IX_JobSkill_SkillId')
    CREATE INDEX IX_JobSkill_SkillId ON JobPortal.JobSkill (SkillId);
GO

IF OBJECT_ID(N'JobPortal.JobLanguage', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.JobLanguage
    (
        JobId     int          NOT NULL,
        SortOrder tinyint      NOT NULL,
        Name      nvarchar(50) NOT NULL,
        CONSTRAINT PK_JobLanguage PRIMARY KEY CLUSTERED (JobId, SortOrder),
        CONSTRAINT FK_JobLanguage_Job FOREIGN KEY (JobId) REFERENCES JobPortal.Job (Id)
    );
END
GO

IF OBJECT_ID(N'JobPortal.JobRequirement', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.JobRequirement
    (
        JobId     int           NOT NULL,
        SortOrder tinyint       NOT NULL,
        Text      nvarchar(300) NOT NULL,
        CONSTRAINT PK_JobRequirement PRIMARY KEY CLUSTERED (JobId, SortOrder),
        CONSTRAINT FK_JobRequirement_Job FOREIGN KEY (JobId) REFERENCES JobPortal.Job (Id)
    );
END
GO

CREATE OR ALTER FUNCTION JobPortal.fn_PosterUnit(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT x.AccountId, x.UnitKind, x.UnitId, x.UnitName, a.DioceseId
    FROM JobPortal.fn_AccountCurrent() AS a
    CROSS APPLY (SELECT a.AccountId,
                        CAST(CASE a.PortalRole WHEN 2 THEN 1 WHEN 3 THEN 2 ELSE 3 END AS tinyint) AS UnitKind,
                        CASE a.PortalRole WHEN 2 THEN a.DioceseId WHEN 3 THEN a.ParishId ELSE a.OrganizationId END AS UnitId,
                        CAST(CASE a.PortalRole WHEN 2 THEN a.DioceseName WHEN 3 THEN a.ParishName ELSE a.OrganizationName END AS nvarchar(250)) AS UnitName) AS x
    WHERE a.AccountId = @AccountId AND a.PortalRole IN (2, 3, 4) AND x.UnitId IS NOT NULL
);
GO

CREATE OR ALTER FUNCTION JobPortal.fn_PosterHiringUnit(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    -- the posting unit itself (the diocese or parish address gives the default location; an organization has none here)
    SELECT u.UnitKind AS HiringKind, u.UnitId AS HiringId, ISNULL(u.UnitName, N'') AS HiringName,
           CAST(NULLIF(CONCAT_WS(N', ', NULLIF(COALESCE(d.City, p.City), N''), s.Name), N'') AS nvarchar(200)) AS DefaultLocation, CAST(0 AS tinyint) AS SortGroup
    FROM JobPortal.fn_PosterUnit(@AccountId) AS u
    LEFT JOIN dbo.Diocese AS d ON u.UnitKind = 1 AND d.Id = u.UnitId
    LEFT JOIN dbo.Parish AS p ON u.UnitKind = 2 AND p.Id = u.UnitId
    LEFT JOIN dbo.State AS s ON s.Id = COALESCE(d.StateId, p.StateId)
    UNION ALL
    -- the active institutions the diocese sponsors (SponsorKind 1)
    SELECT CAST(4 AS tinyint), i.Id, i.Name, CAST(NULLIF(CONCAT_WS(N', ', NULLIF(i.City, N''), s.Name), N'') AS nvarchar(200)), CAST(1 AS tinyint)
    FROM JobPortal.fn_PosterUnit(@AccountId) AS u
    JOIN dbo.Institution AS i ON i.DioceseId = u.UnitId AND i.SponsorKind = 1
    LEFT JOIN dbo.State AS s ON s.Id = i.StateId
    WHERE u.UnitKind = 1 AND i.IsDeleted = 0 AND i.IsActive = 1 AND (i.ClosedOn IS NULL OR i.ClosedOn > CAST(SYSUTCDATETIME() AS date))
    UNION ALL
    -- the active institutions the parish sponsors (SponsorKind 2), found through the parish's diocese
    SELECT CAST(4 AS tinyint), i.Id, i.Name, CAST(NULLIF(CONCAT_WS(N', ', NULLIF(i.City, N''), s.Name), N'') AS nvarchar(200)), CAST(1 AS tinyint)
    FROM JobPortal.fn_PosterUnit(@AccountId) AS u
    JOIN dbo.Parish AS p ON p.Id = u.UnitId
    JOIN dbo.Institution AS i ON i.DioceseId = p.DioceseId AND i.SponsorKind = 2 AND i.SponsorParishId = u.UnitId
    LEFT JOIN dbo.State AS s ON s.Id = i.StateId
    WHERE u.UnitKind = 2 AND i.IsDeleted = 0 AND i.IsActive = 1 AND (i.ClosedOn IS NULL OR i.ClosedOn > CAST(SYSUTCDATETIME() AS date))
);
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Job_SaveLists
    @Id           int,
    @Skills       nvarchar(max) = NULL,
    @Languages    nvarchar(max) = NULL,
    @Requirements nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Skill TABLE (Name nvarchar(100) NOT NULL PRIMARY KEY, SortOrder tinyint NOT NULL);
    INSERT INTO @Skill (Name, SortOrder)
    SELECT x.Name, CAST(MIN(x.Position) AS tinyint)
    FROM (SELECT LEFT(TRIM(j.value), 100) AS Name, CAST(j.[key] AS int) + 1 AS Position FROM OPENJSON(ISNULL(@Skills, N'[]')) AS j) AS x
    WHERE x.Name <> N''
    GROUP BY x.Name;

    -- new skill names are added on use; the lock keeps two saves of the same new name from colliding on UX_Skill_Name
    INSERT INTO JobPortal.Skill (Name)
    SELECT s.Name FROM @Skill AS s
    WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WITH (UPDLOCK, HOLDLOCK) WHERE k.Name = s.Name);

    DELETE FROM JobPortal.JobSkill WHERE JobId = @Id;
    INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder)
    SELECT @Id, k.Id, MIN(s.SortOrder) FROM @Skill AS s JOIN JobPortal.Skill AS k ON k.Name = s.Name GROUP BY k.Id;

    DELETE FROM JobPortal.JobLanguage WHERE JobId = @Id;
    INSERT INTO JobPortal.JobLanguage (JobId, SortOrder, Name)
    SELECT @Id, CAST(ROW_NUMBER() OVER (ORDER BY x.Position) AS tinyint), x.Name
    FROM (SELECT LEFT(TRIM(j.value), 50) AS Name, CAST(j.[key] AS int) AS Position FROM OPENJSON(ISNULL(@Languages, N'[]')) AS j) AS x
    WHERE x.Name <> N'';

    DELETE FROM JobPortal.JobRequirement WHERE JobId = @Id;
    INSERT INTO JobPortal.JobRequirement (JobId, SortOrder, Text)
    SELECT @Id, CAST(ROW_NUMBER() OVER (ORDER BY x.Position) AS tinyint), x.Text
    FROM (SELECT LEFT(TRIM(j.value), 300) AS Text, CAST(j.[key] AS int) AS Position FROM OPENJSON(ISNULL(@Requirements, N'[]')) AS j) AS x
    WHERE x.Text <> N'';
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Employer_Manage
    @ActionId     int,
    @AccountId    int,
    @About        nvarchar(max) = NULL,
    @Website      nvarchar(255) = NULL,
    @LogoFileName nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @Old nvarchar(100);
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);

    IF @ActionId = 1        -- the employer profile of the poster's unit
    BEGIN
        SELECT u.UnitKind, u.UnitId, u.UnitName, e.About, e.Website, e.LogoFileName, e.UpdatedAt
        FROM JobPortal.fn_PosterUnit(@AccountId) AS u
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = u.UnitKind AND e.UnitId = u.UnitId;
    END
    ELSE IF @ActionId IN (2, 3)        -- 2 about and website, 3 logo
    BEGIN
        IF @UnitId IS NULL
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Old = LogoFileName FROM JobPortal.Employer WITH (UPDLOCK, HOLDLOCK) WHERE UnitKind = @UnitKind AND UnitId = @UnitId;
            IF @@ROWCOUNT = 0
                INSERT INTO JobPortal.Employer (UnitKind, UnitId, About, Website, LogoFileName, CreatedBy)
                VALUES (@UnitKind, @UnitId, CASE WHEN @ActionId = 2 THEN @About END, CASE WHEN @ActionId = 2 THEN @Website END,
                        CASE WHEN @ActionId = 3 THEN @LogoFileName END, @AccountId);
            ELSE IF @ActionId = 2
                UPDATE JobPortal.Employer SET About = @About, Website = @Website, UpdatedBy = @AccountId, UpdatedAt = SYSUTCDATETIME()
                WHERE UnitKind = @UnitKind AND UnitId = @UnitId;
            ELSE
                UPDATE JobPortal.Employer SET LogoFileName = @LogoFileName, UpdatedBy = @AccountId, UpdatedAt = SYSUTCDATETIME()
                WHERE UnitKind = @UnitKind AND UnitId = @UnitId;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, CASE WHEN @ActionId = 3 THEN @Old END AS OldFileName;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Employer_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Job_Manage
    @ActionId                int,
    @AccountId               int,
    @Id                      int            = NULL,
    @HiringKind              tinyint        = NULL,
    @HiringId                int            = NULL,
    @CuriaOffice             nvarchar(150)  = NULL,
    @Title                   nvarchar(150)  = NULL,
    @CategoryId              int            = NULL,
    @EmploymentTypeId        tinyint        = NULL,
    @Openings                smallint       = NULL,
    @AboutRole               nvarchar(max)  = NULL,
    @Responsibilities        nvarchar(max)  = NULL,
    @RequiredQualifications  nvarchar(max)  = NULL,
    @PreferredQualifications nvarchar(max)  = NULL,
    @Benefits                nvarchar(max)  = NULL,
    @ExperienceLevelId       tinyint        = NULL,
    @EducationLevelId        tinyint        = NULL,
    @WorkplaceTypeId         tinyint        = NULL,
    @Location                nvarchar(200)  = NULL,
    @SalaryFrom              decimal(18, 2) = NULL,
    @SalaryTo                decimal(18, 2) = NULL,
    @CurrencyCode            char(3)        = NULL,
    @SalaryPer               tinyint        = NULL,
    @ShowSalary              bit            = NULL,
    @StartDate               date           = NULL,
    @ClosingDate             date           = NULL,
    @ContactName             nvarchar(100)  = NULL,
    @ContactEmail            nvarchar(255)  = NULL,
    @ContactPhone            nvarchar(20)   = NULL,
    @ApplyMethod             tinyint        = NULL,
    @ApplyUrl                nvarchar(500)  = NULL,
    @ResumeMode              tinyint        = NULL,
    @CoverLetterMode         tinyint        = NULL,
    @Skills                  nvarchar(max)  = NULL,
    @Languages               nvarchar(max)  = NULL,
    @Requirements            nvarchar(max)  = NULL,
    @PublishAt               datetime2(3)   = NULL,
    @FileName                nvarchar(100)  = NULL,
    @FileTitle               nvarchar(150)  = NULL,
    @State                   tinyint        = NULL,
    @PageNumber              int            = 1,
    @PageSize                int            = 10,
    @Search                  nvarchar(100)  = NULL,
    @SortBy                  varchar(50)    = NULL,
    @SortDescending          bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @HiringName nvarchar(250), @Status tinyint, @OldClosing date, @OldPublishAt datetime2(3), @NewId int,
            @OldFile nvarchar(100), @OldFile2 nvarchar(100), @OldTitle nvarchar(150),
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);

    IF @ActionId IN (1, 2, 3, 6, 7, 8, 9, 10, 11) AND @UnitId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)        -- insert or update: the hiring unit and the lookups are checked first
    BEGIN
        SELECT @HiringName = HiringName FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @HiringKind AND HiringId = @HiringId;
        IF @HiringName IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @CategoryId AND IsActive = 1)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType WHERE Id = @EmploymentTypeId)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType WHERE Id = @WorkplaceTypeId)
           OR (@ExperienceLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.ExperienceLevel WHERE Id = @ExperienceLevelId))
           OR (@EducationLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.EducationLevel WHERE Id = @EducationLevelId))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        SET @CuriaOffice = CASE WHEN @UnitKind = 1 THEN @CuriaOffice END;        -- a Curia office belongs to a diocese job only
        SET @ApplyUrl = CASE WHEN @ApplyMethod = 2 THEN @ApplyUrl END;
    END

    IF @ActionId = 1        -- insert a Draft
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                                       Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                                       Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                                       ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, CreatedBy)
            VALUES (@UnitKind, @UnitId, @HiringKind, @HiringId, @HiringName, @CuriaOffice, @Title, @CategoryId, @EmploymentTypeId, @Openings, @AboutRole,
                    @Responsibilities, @RequiredQualifications, @PreferredQualifications, @Benefits, @ExperienceLevelId, @EducationLevelId, @WorkplaceTypeId,
                    @Location, @SalaryFrom, @SalaryTo, ISNULL(@CurrencyCode, 'USD'), @SalaryPer, ISNULL(@ShowSalary, 0), @StartDate, @ClosingDate, @ContactName,
                    @ContactEmail, @ContactPhone, @ApplyMethod, @ApplyUrl, @ResumeMode, @CoverLetterMode, @AccountId);
            SET @NewId = SCOPE_IDENTITY();
            EXEC JobPortal.usp_Job_SaveLists @Id = @NewId, @Skills = @Skills, @Languages = @Languages, @Requirements = @Requirements;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- update a Draft, Scheduled or Open job
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL OR @Status = 3
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT CASE WHEN @Status IS NULL THEN -1 ELSE -4 END AS Result;
                RETURN;
            END

            UPDATE JobPortal.Job
            SET HiringKind = @HiringKind, HiringId = @HiringId, HiringName = @HiringName, CuriaOffice = @CuriaOffice, Title = @Title, CategoryId = @CategoryId,
                EmploymentTypeId = @EmploymentTypeId, Openings = @Openings, AboutRole = @AboutRole, Responsibilities = @Responsibilities,
                RequiredQualifications = @RequiredQualifications, PreferredQualifications = @PreferredQualifications, Benefits = @Benefits,
                ExperienceLevelId = @ExperienceLevelId, EducationLevelId = @EducationLevelId, WorkplaceTypeId = @WorkplaceTypeId, Location = @Location,
                SalaryFrom = @SalaryFrom, SalaryTo = @SalaryTo, CurrencyCode = ISNULL(@CurrencyCode, 'USD'), SalaryPer = @SalaryPer, ShowSalary = ISNULL(@ShowSalary, 0),
                StartDate = @StartDate, ClosingDate = @ClosingDate, ContactName = @ContactName, ContactEmail = @ContactEmail, ContactPhone = @ContactPhone,
                ApplyMethod = @ApplyMethod, ApplyUrl = @ApplyUrl, ResumeMode = @ResumeMode, CoverLetterMode = @CoverLetterMode, UpdatedBy = @AccountId, UpdatedAt = @Now
            WHERE Id = @Id;
            EXEC JobPortal.usp_Job_SaveLists @Id = @Id, @Skills = @Skills, @Languages = @Languages, @Requirements = @Requirements;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- delete a Draft (soft); the API removes its files
    BEGIN
        UPDATE JobPortal.Job
        SET IsDeleted = 1, UpdatedBy = @AccountId, UpdatedAt = @Now, @OldFile = CoverFileName, @OldFile2 = DescriptionFileName, @Status = Status
        WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0 AND Status = 1;

        IF @@ROWCOUNT = 1
            SELECT 1 AS Result, @OldFile AS CoverFileName, @OldFile2 AS DescriptionFileName;
        ELSE
            SELECT CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0) THEN -4 ELSE -1 END AS Result,
                   CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName;
    END
    ELSE IF @ActionId = 4        -- one job with its lists
    BEGIN
        SELECT @NewId = Id FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

        SELECT j.Id, j.HiringKind, j.HiringId, j.HiringName, j.CuriaOffice, j.Title, j.CategoryId, c.Name AS CategoryName, j.EmploymentTypeId,
               et.Name AS EmploymentTypeName, j.Openings, j.AboutRole, j.Responsibilities, j.RequiredQualifications, j.PreferredQualifications, j.Benefits,
               j.ExperienceLevelId, el.Name AS ExperienceLevelName, j.EducationLevelId, ed.Name AS EducationLevelName, j.WorkplaceTypeId, wt.Name AS WorkplaceTypeName,
               j.Location, j.SalaryFrom, j.SalaryTo, j.CurrencyCode, j.SalaryPer, j.ShowSalary, j.StartDate, j.ClosingDate, j.PublishAt, j.Status,
               CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State,
               j.ClosedAt, j.ContactName, j.ContactEmail, j.ContactPhone, j.ApplyMethod, j.ApplyUrl, j.ResumeMode, j.CoverLetterMode, j.ExternalClickCount,
               j.CoverFileName, j.DescriptionFileName, j.DescriptionFileTitle, e.LogoFileName AS EmployerLogoFileName,
               TRIM(CONCAT(a.FirstName, N' ', a.LastName)) AS PostedByName, j.CreatedAt, j.UpdatedAt
        FROM JobPortal.Job AS j
        JOIN dbo.InstitutionRoleCategory AS c ON c.Id = j.CategoryId
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        JOIN JobPortal.WorkplaceType AS wt ON wt.Id = j.WorkplaceTypeId
        JOIN JobPortal.Account AS a ON a.Id = j.CreatedBy
        LEFT JOIN JobPortal.ExperienceLevel AS el ON el.Id = j.ExperienceLevelId
        LEFT JOIN JobPortal.EducationLevel AS ed ON ed.Id = j.EducationLevelId
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = j.OwnerKind AND e.UnitId = j.OwnerId
        WHERE j.Id = @NewId;

        SELECT k.Name FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId WHERE s.JobId = @NewId ORDER BY s.SortOrder, k.Name;
        SELECT l.Name FROM JobPortal.JobLanguage AS l WHERE l.JobId = @NewId ORDER BY l.SortOrder;
        SELECT r.Text FROM JobPortal.JobRequirement AS r WHERE r.JobId = @NewId ORDER BY r.SortOrder;
    END
    ELSE IF @ActionId = 5        -- My Jobs: one page, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        SELECT j.Id, j.Title, j.HiringName, et.Name AS EmploymentTypeName, j.Location, j.ApplyMethod, st.State, j.ClosingDate, j.PublishAt, j.CreatedAt,
               CAST(CASE WHEN j.CoverFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover
        FROM JobPortal.Job AS j
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern)
          AND (@State IS NULL OR st.State = @State)
        ORDER BY CASE WHEN @SortBy = 'Title' AND @SortDescending = 0 THEN j.Title END ASC,
                 CASE WHEN @SortBy = 'Title' AND @SortDescending = 1 THEN j.Title END DESC,
                 CASE WHEN @SortBy = 'ClosingDate' AND @SortDescending = 0 THEN j.ClosingDate END ASC,
                 CASE WHEN @SortBy = 'ClosingDate' AND @SortDescending = 1 THEN j.ClosingDate END DESC,
                 CASE WHEN @SortBy = 'State' AND @SortDescending = 0 THEN st.State END ASC,
                 CASE WHEN @SortBy = 'State' AND @SortDescending = 1 THEN st.State END DESC,
                 CASE WHEN ISNULL(@SortBy, 'CreatedAt') NOT IN ('Title', 'ClosingDate', 'State') AND @SortDescending = 0 THEN j.CreatedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, 'CreatedAt') NOT IN ('Title', 'ClosingDate', 'State') AND @SortDescending = 1 THEN j.CreatedAt END DESC,
                 j.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1)
        FROM JobPortal.Job AS j
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern)
          AND (@State IS NULL OR st.State = @State)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (6, 7, 8)        -- 6 publish or re-schedule, 7 close, 8 reopen
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @OldClosing = ClosingDate, @OldPublishAt = PublishAt FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            SET @PublishAt = CASE WHEN @PublishAt IS NULL OR @PublishAt < @Now THEN @Now ELSE @PublishAt END;

            DECLARE @Refusal int =
                CASE WHEN @Status IS NULL THEN -1
                     -- publish: a Draft, or a Scheduled job (published, not yet live, not closed)
                     WHEN @ActionId = 6 AND NOT (@Status = 1 OR (@Status = 2 AND @OldPublishAt > @Now AND @OldClosing >= @Today)) THEN -4
                     WHEN @ActionId = 6 AND (@OldClosing < @Today OR @OldClosing < CAST(@PublishAt AS date)) THEN -5
                     -- close: a Scheduled or Open job
                     WHEN @ActionId = 7 AND NOT (@Status = 2 AND @OldClosing >= @Today) THEN -4
                     -- reopen: a Closed job (by hand or by its date), with a new closing date not passed
                     WHEN @ActionId = 8 AND NOT (@Status = 3 OR (@Status = 2 AND @OldClosing < @Today)) THEN -4
                     WHEN @ActionId = 8 AND (@ClosingDate IS NULL OR @ClosingDate < @Today) THEN -5
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            UPDATE JobPortal.Job
            SET Status = CASE WHEN @ActionId = 7 THEN 3 ELSE 2 END,
                PublishAt = CASE WHEN @ActionId = 6 THEN @PublishAt ELSE PublishAt END,
                ClosedAt = CASE WHEN @ActionId = 7 THEN @Now END,
                ClosingDate = CASE WHEN @ActionId = 8 THEN @ClosingDate ELSE ClosingDate END,
                UpdatedBy = @AccountId, UpdatedAt = @Now
            WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9        -- duplicate as a new Draft, without files
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                                       Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                                       Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                                       ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, CreatedBy)
            SELECT OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                   Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                   Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                   ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, @AccountId
            FROM JobPortal.Job
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -1 AS Result, CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName,
                       CAST(NULL AS nvarchar(150)) AS DescriptionFileTitle;
                RETURN;
            END

            SET @NewId = SCOPE_IDENTITY();
            INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder) SELECT @NewId, SkillId, SortOrder FROM JobPortal.JobSkill WHERE JobId = @Id;
            INSERT INTO JobPortal.JobLanguage (JobId, SortOrder, Name) SELECT @NewId, SortOrder, Name FROM JobPortal.JobLanguage WHERE JobId = @Id;
            INSERT INTO JobPortal.JobRequirement (JobId, SortOrder, Text) SELECT @NewId, SortOrder, Text FROM JobPortal.JobRequirement WHERE JobId = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result, CoverFileName, DescriptionFileName, DescriptionFileTitle FROM JobPortal.Job WHERE Id = @Id;
    END
    ELSE IF @ActionId IN (10, 11)        -- 10 cover photo, 11 job-description file
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @OldFile = CASE WHEN @ActionId = 10 THEN CoverFileName ELSE DescriptionFileName END, @Status = Status
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -1 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
                RETURN;
            END

            IF @ActionId = 10
                UPDATE JobPortal.Job SET CoverFileName = @FileName, UpdatedBy = @AccountId, UpdatedAt = @Now WHERE Id = @Id;
            ELSE
                UPDATE JobPortal.Job SET DescriptionFileName = @FileName, DescriptionFileTitle = CASE WHEN @FileName IS NULL THEN NULL ELSE @FileTitle END,
                                         UpdatedBy = @AccountId, UpdatedAt = @Now
                WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, @OldFile AS OldFileName;
    END
    ELSE IF @ActionId = 12        -- the options of the job form
    BEGIN
        SELECT HiringKind, HiringId, HiringName, DefaultLocation FROM JobPortal.fn_PosterHiringUnit(@AccountId) ORDER BY SortGroup, HiringName, HiringId;
        SELECT Id, Name FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY SortOrder, Name;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EmploymentType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.WorkplaceType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.ExperienceLevel ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EducationLevel ORDER BY SortOrder;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Job_Manage: unknown @ActionId.', 1;
END
GO
