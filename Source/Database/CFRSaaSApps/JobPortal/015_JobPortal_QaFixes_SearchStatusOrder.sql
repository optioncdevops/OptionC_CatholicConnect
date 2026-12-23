-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 015: QA defects of 2026-12-16 to 2026-12-18 (My Jobs search, sorted options, application status on the job lists).
-- Runs on: CFRSaaSApps. Depends on: 011, 012, 014.
--   * JobPortal.fn_JobCard: new column ApplicationStatus (1 Applied to 5 Withdrawn, NULL without an application); HasApplied stays.
--   * JobPortal.usp_JobSearch_Manage (2, 3, 5), usp_SavedJob_Manage (3, 4), usp_JobAlert_Manage (the jobs of an alert): answer ApplicationStatus too.
--     usp_JobForYou_Manage is unchanged: it never lists a job the seeker applied to.
--   * JobPortal.usp_Job_Manage: ActionId 5 also searches the state name, the closing date and the created date, as the list shows them (MM/dd/yyyy; the created
--     date in the poster's time zone through the new @UtcOffsetMinutes, default 0); ActionId 12 lists categories and employment types by name.
-- Everything else is the text of 011, 012 and 014. ActionIds are unchanged. No index: the search is a residual predicate on the jobs of one unit (IX_Job_Owner seek).
-- Apply it BEFORE the API of the same change (the API sends @UtcOffsetMinutes). Re-runnable: CREATE OR ALTER only. Run with sqlcmd -C -I -b -d CFRSaaSApps.
-- =====================================================================================================================
SET NOCOUNT ON;

IF OBJECT_ID(N'JobPortal.fn_JobCard', N'IF') IS NULL OR OBJECT_ID(N'JobPortal.usp_Job_Manage', N'P') IS NULL
    THROW 50001, N'Run scripts 011, 012 and 014 first.', 1;
GO

CREATE OR ALTER FUNCTION JobPortal.fn_JobCard(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT j.Id, j.Title, j.HiringName, CAST(j.HiringKind AS int) AS HiringKind, c.Name AS CategoryName, et.Name AS EmploymentTypeName, wt.Name AS WorkplaceTypeName,
           j.Location,
           CASE WHEN j.ShowSalary = 1 THEN j.SalaryFrom END AS SalaryFrom,
           CASE WHEN j.ShowSalary = 1 THEN j.SalaryTo END AS SalaryTo,
           CASE WHEN j.ShowSalary = 1 THEN j.CurrencyCode END AS CurrencyCode,
           CASE WHEN j.ShowSalary = 1 THEN CAST(j.SalaryPer AS int) END AS SalaryPer,
           j.PublishAt AS PostedAt, j.ClosingDate,
           CAST(CASE WHEN j.CoverFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover,
           CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.SavedJob AS s WHERE s.AccountId = @AccountId AND s.JobId = j.Id) THEN 1 ELSE 0 END AS bit) AS IsSaved,
           CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = j.Id AND a.AccountId = @AccountId) THEN 1 ELSE 0 END AS bit) AS HasApplied,
           (SELECT CAST(a.Status AS int) FROM JobPortal.Application AS a WHERE a.JobId = j.Id AND a.AccountId = @AccountId) AS ApplicationStatus        -- 015
    FROM JobPortal.Job AS j
    JOIN JobPortal.JobCategory AS c ON c.Id = j.CategoryId
    JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
    JOIN JobPortal.WorkplaceType AS wt ON wt.Id = j.WorkplaceTypeId
);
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
    @SkillIds                nvarchar(max)  = NULL,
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
    @SortDescending          bit            = 0,
    @UtcOffsetMinutes        int            = 0        -- minutes the poster's clock is ahead of UTC (created-date search, 015)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @HiringName nvarchar(250), @Status tinyint, @OldClosing date, @OldPublishAt datetime2(3), @NewId int,
            @OldFile nvarchar(100), @OldFile2 nvarchar(100), @OldTitle nvarchar(150), @JobHiringKind tinyint, @JobHiringId int, @JobCategoryId int,
            @SkillsMax int = 20,                 -- skills of one job (API JobLimits.SkillsMax)
            @SkillIdsMaxLength int = 1000,       -- characters of @SkillIds: far above 20 ids, refused before any ISJSON or OPENJSON (698)
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere
    DECLARE @SkillId TABLE (Position int NOT NULL PRIMARY KEY, SkillId int NULL);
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

        IF NOT EXISTS (SELECT 1 FROM JobPortal.JobCategory WHERE Id = @CategoryId AND IsActive = 1)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType WHERE Id = @EmploymentTypeId)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType WHERE Id = @WorkplaceTypeId)
           OR (@ExperienceLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.ExperienceLevel WHERE Id = @ExperienceLevelId))
           OR (@EducationLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.EducationLevel WHERE Id = @EducationLevelId))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        -- the skill ids (698): the length first, in its own IF, before ISJSON or OPENJSON read the text
        IF DATALENGTH(@SkillIds) / 2 > @SkillIdsMaxLength
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
        IF @SkillIds IS NOT NULL AND (ISJSON(@SkillIds) = 0 OR LEFT(LTRIM(@SkillIds), 1) <> N'[')        -- not a JSON array
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
        INSERT INTO @SkillId (Position, SkillId)
        SELECT CAST(j.[key] AS int), CASE WHEN j.type = 2 THEN TRY_CONVERT(int, j.value) END FROM OPENJSON(ISNULL(@SkillIds, N'[]')) AS j;
        IF (SELECT COUNT(1) FROM @SkillId) > @SkillsMax
           OR EXISTS (SELECT 1 FROM @SkillId WHERE SkillId IS NULL OR SkillId <= 0)        -- not a whole number above 0
           OR EXISTS (SELECT 1 FROM @SkillId GROUP BY SkillId HAVING COUNT(1) > 1)          -- a repeat
           -- an insert takes active skills only; an update may also keep an inactive skill the job already has (checked under the Job row lock below)
           OR (@ActionId = 1 AND EXISTS (SELECT 1 FROM @SkillId AS x WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = x.SkillId AND k.IsActive = 1)))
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
            EXEC JobPortal.usp_Job_SaveLists @Id = @NewId, @SkillIds = @SkillIds, @Languages = @Languages, @Requirements = @Requirements;
            -- the default audience (JP2, 696): a diocese job its diocese, a parish job its parish, a school job its school (JP11, 014)
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @NewId, CAST(CASE @UnitKind WHEN 1 THEN 1 WHEN 2 THEN 3 ELSE 4 END AS tinyint), @UnitId WHERE @UnitKind IN (1, 2, 3);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- update a Draft, Scheduled or Open job (915: a Scheduled job's closing date not before its publish date, else -5)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @OldPublishAt = PublishAt FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL OR @Status = 3
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT CASE WHEN @Status IS NULL THEN -1 ELSE -4 END AS Result;
                RETURN;
            END
            -- 915: a Scheduled job (published, not yet live) may not close before the day it goes live, the same rule as publish (6, -5)
            IF @Status = 2 AND @OldPublishAt > @Now AND @ClosingDate < CAST(@OldPublishAt AS date)
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -5 AS Result;
                RETURN;
            END
            -- every skill is active, or one the job already has (an inactive skill is kept on edit, never added) (698)
            IF EXISTS (SELECT 1 FROM @SkillId AS x
                       WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = x.SkillId AND k.IsActive = 1)
                         AND NOT EXISTS (SELECT 1 FROM JobPortal.JobSkill AS s WHERE s.JobId = @Id AND s.SkillId = x.SkillId))
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -6 AS Result;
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
            EXEC JobPortal.usp_Job_SaveLists @Id = @Id, @SkillIds = @SkillIds, @Languages = @Languages, @Requirements = @Requirements;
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
        JOIN JobPortal.JobCategory AS c ON c.Id = j.CategoryId
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        JOIN JobPortal.WorkplaceType AS wt ON wt.Id = j.WorkplaceTypeId
        JOIN JobPortal.Account AS a ON a.Id = j.CreatedBy
        LEFT JOIN JobPortal.ExperienceLevel AS el ON el.Id = j.ExperienceLevelId
        LEFT JOIN JobPortal.EducationLevel AS ed ON ed.Id = j.EducationLevelId
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = j.OwnerKind AND e.UnitId = j.OwnerId
        WHERE j.Id = @NewId;

        SELECT k.Id, k.Name, k.IsActive FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId WHERE s.JobId = @NewId ORDER BY s.SortOrder, k.Name;
        SELECT l.Name FROM JobPortal.JobLanguage AS l WHERE l.JobId = @NewId ORDER BY l.SortOrder;
        SELECT r.Text FROM JobPortal.JobRequirement AS r WHERE r.JobId = @NewId ORDER BY r.SortOrder;
    END
    ELSE IF @ActionId = 5        -- My Jobs: one page, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN N'%' + REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;        -- anywhere in the text (914)

        SELECT j.Id, j.Title, j.HiringName, et.Name AS EmploymentTypeName, j.Location, j.ApplyMethod, st.State, j.ClosingDate, j.PublishAt, j.CreatedAt,
               CAST(CASE WHEN j.CoverFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover
        FROM JobPortal.Job AS j
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern OR j.HiringName LIKE @Pattern OR j.Location LIKE @Pattern OR et.Name LIKE @Pattern
               OR CASE st.State WHEN 1 THEN N'Draft' WHEN 2 THEN N'Scheduled' WHEN 3 THEN N'Open' ELSE N'Closed' END LIKE @Pattern
               OR CONVERT(nvarchar(10), j.ClosingDate, 101) LIKE @Pattern
               OR CONVERT(nvarchar(10), DATEADD(MINUTE, @UtcOffsetMinutes, j.CreatedAt), 101) LIKE @Pattern)        -- 914, 015: state and dates as the list shows them (MM/dd/yyyy)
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
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern OR j.HiringName LIKE @Pattern OR j.Location LIKE @Pattern OR et.Name LIKE @Pattern
               OR CASE st.State WHEN 1 THEN N'Draft' WHEN 2 THEN N'Scheduled' WHEN 3 THEN N'Open' ELSE N'Closed' END LIKE @Pattern
               OR CONVERT(nvarchar(10), j.ClosingDate, 101) LIKE @Pattern
               OR CONVERT(nvarchar(10), DATEADD(MINUTE, @UtcOffsetMinutes, j.CreatedAt), 101) LIKE @Pattern)        -- 914, 015: state and dates as the list shows them (MM/dd/yyyy)
          AND (@State IS NULL OR st.State = @State)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (6, 7, 8)        -- 6 publish or re-schedule, 7 close, 8 reopen
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @OldClosing = ClosingDate, @OldPublishAt = PublishAt, @JobHiringKind = HiringKind, @JobHiringId = HiringId,
                   @JobCategoryId = CategoryId
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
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
                     -- publish and reopen make the job live: the hiring unit must still be the poster's (a sponsorship may have ended) and the category active
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @JobHiringKind AND HiringId = @JobHiringId) THEN -3
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.JobCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
                     -- publish and reopen need an audience (JP2, 696): nobody would see a job without one
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudience WHERE JobId = @Id) THEN -9
                     -- and every stored place must still be one the poster may choose and live (697): a place deleted, or a parish moved, since the save
                     WHEN @ActionId IN (6, 8) AND EXISTS (SELECT 1 FROM JobPortal.JobAudience AS au WHERE au.JobId = @Id
                                                          AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, au.PlaceKind, au.PlaceId))) THEN -10
                     -- and every stored group must still be one the poster may choose (771, JP8 D8-4): a kind switched off, a ministry or congregation no longer live
                     WHEN @ActionId IN (6, 8) AND EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id
                                                          AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudienceGroupAllowed(@UnitKind, @UnitId, g.GroupKind, g.GroupId))) THEN -11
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
                -- 914: a job closed by hand before its closing date gets today as its closing date (My Jobs shows when it closed; Reopen asks for a new one)
                ClosingDate = CASE WHEN @ActionId = 8 THEN @ClosingDate WHEN @ActionId = 7 AND ClosingDate > @Today THEN @Today ELSE ClosingDate END,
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
    ELSE IF @ActionId = 9        -- duplicate as a new Draft with its form (unlocked), without files; the title gets " (Copy)" (913)
    BEGIN
        DECLARE @QuestionMap TABLE (OldId int NOT NULL PRIMARY KEY, NewId int NOT NULL);
        SELECT @JobHiringKind = HiringKind, @JobHiringId = HiringId, @JobCategoryId = CategoryId
        FROM JobPortal.Job
        WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
        SELECT @HiringName = HiringName FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @JobHiringKind AND HiringId = @JobHiringId;
        DECLARE @CopyRefusal int =
            CASE WHEN @JobHiringKind IS NULL THEN -1
                 WHEN @HiringName IS NULL THEN -3        -- the copy may only hire for a unit the poster may still act for
                 WHEN NOT EXISTS (SELECT 1 FROM JobPortal.JobCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
            END;
        IF @CopyRefusal IS NOT NULL
        BEGIN
            SELECT @CopyRefusal AS Result, CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName,
                   CAST(NULL AS nvarchar(150)) AS DescriptionFileTitle;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                                       Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                                       Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                                       ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, OpenToMovers, CreatedBy)
            SELECT OwnerKind, OwnerId, HiringKind, HiringId, @HiringName, CuriaOffice, CONCAT(LEFT(Title, 143), N' (Copy)'), CategoryId, EmploymentTypeId, Openings, AboutRole,
                   Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                   Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                   ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, OpenToMovers, @AccountId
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
            -- the active skills only (698): a skill no longer listed stays on the source job but is not copied
            INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder)
            SELECT @NewId, s.SkillId, CAST(ROW_NUMBER() OVER (ORDER BY s.SortOrder, s.SkillId) AS tinyint)
            FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId AND k.IsActive = 1
            WHERE s.JobId = @Id;
            INSERT INTO JobPortal.JobLanguage (JobId, SortOrder, Name) SELECT @NewId, SortOrder, Name FROM JobPortal.JobLanguage WHERE JobId = @Id;
            INSERT INTO JobPortal.JobRequirement (JobId, SortOrder, Text) SELECT @NewId, SortOrder, Text FROM JobPortal.JobRequirement WHERE JobId = @Id;
            -- the audience (JP2, 696): the places that are still allowed and live (697); OpenToMovers was copied with the job row
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @NewId, au.PlaceKind, au.PlaceId FROM JobPortal.JobAudience AS au
            WHERE au.JobId = @Id AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, au.PlaceKind, au.PlaceId));
            -- the groups (778): EVERY group of the source, unchanged. Groups only narrow, so a copy that lost a group would be seen by more people than the
            -- source (one that lost all would go to everyone in its places). A group that no longer passes fn_AudienceGroupAllowed stays on the Draft; publish
            -- refuses it (-11) until the poster changes Who Can See It
            INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId)
            SELECT @NewId, g.GroupKind, g.GroupId FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id;
            -- the application form (JP1b): the questions, then their options through the old-to-new question map; FormLockedAt stays NULL on the copy
            MERGE INTO JobPortal.JobQuestion AS t
            USING (SELECT Id, SortOrder, Kind, Text, HelpText, IsRequired FROM JobPortal.JobQuestion WHERE JobId = @Id) AS s
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (JobId, SortOrder, Kind, Text, HelpText, IsRequired) VALUES (@NewId, s.SortOrder, s.Kind, s.Text, s.HelpText, s.IsRequired)
            OUTPUT s.Id, inserted.Id INTO @QuestionMap (OldId, NewId);
            INSERT INTO JobPortal.JobQuestionOption (QuestionId, SortOrder, Text, IsScreenOut)
            SELECT m.NewId, o.SortOrder, o.Text, o.IsScreenOut FROM JobPortal.JobQuestionOption AS o JOIN @QuestionMap AS m ON m.OldId = o.QuestionId;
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
            SELECT @OldFile = CASE WHEN @ActionId = 10 THEN CoverFileName ELSE DescriptionFileName END, @Status = Status, @OldClosing = ClosingDate
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL OR @Status = 3 OR (@Status = 2 AND @OldClosing < @Today)        -- a Closed job (by hand or by its date) keeps its files
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT CASE WHEN @Status IS NULL THEN -1 ELSE -4 END AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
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
        SELECT Id, Name FROM JobPortal.JobCategory WHERE IsActive = 1 ORDER BY Name, Id;        -- by name (015)
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EmploymentType ORDER BY Name;        -- by name (015)
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.WorkplaceType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.ExperienceLevel ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EducationLevel ORDER BY SortOrder;
        SELECT Id, Name FROM JobPortal.Skill WHERE IsActive = 1 ORDER BY Name, Id;        -- the fixed skill list (698), about 150 rows
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Job_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_JobSearch_Manage
    @ActionId          int,
    @AccountId         int,
    @Id                int           = NULL,
    @Search            nvarchar(100) = NULL,
    @CategoryId        int           = NULL,
    @EmploymentTypeIds nvarchar(max) = NULL,
    @WorkplaceTypeIds  nvarchar(max) = NULL,
    @HiringKind        tinyint       = NULL,
    @DioceseId         int           = NULL,
    @PostedWithinDays  int           = NULL,
    @ClosingWithinDays int           = NULL,
    @UnitKind          tinyint       = NULL,
    @UnitId            int           = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 20,
    @SortBy            varchar(50)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @JobId int, @Bad bit = 0, @Pattern nvarchar(400),
            @ListMaxLength int = 200,            -- characters of an id list: far above 6 employment or 3 workplace type ids, refused before ISJSON or OPENJSON
            @RecentMax int = 50,                 -- Recently Viewed rows kept per account (D4-6)
            @SimilarMax int = 4,                 -- Similar Jobs on the job page (D4-3)
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere, as usp_Job_Manage
    DECLARE @Visible TABLE (JobId int NOT NULL PRIMARY KEY, Title nvarchar(150) NOT NULL, HiringName nvarchar(250) NOT NULL);
    DECLARE @Hit TABLE (JobId int NOT NULL PRIMARY KEY, PublishAt datetime2(3) NOT NULL, ClosingDate date NOT NULL, Title nvarchar(150) NOT NULL);
    DECLARE @Page TABLE (Seq int NOT NULL PRIMARY KEY, JobId int NOT NULL);
    DECLARE @EmploymentType TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @WorkplaceType TABLE (Id int NOT NULL PRIMARY KEY);
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    IF @ActionId = 1        -- the filters of Find Jobs
    BEGIN
        SELECT c.Id, c.Name FROM JobPortal.JobCategory AS c WHERE c.IsActive = 1 AND @SeekerId IS NOT NULL ORDER BY c.SortOrder, c.Name;
        SELECT CAST(t.Id AS int) AS Id, t.Name FROM JobPortal.EmploymentType AS t WHERE @SeekerId IS NOT NULL ORDER BY t.SortOrder;
        SELECT CAST(t.Id AS int) AS Id, t.Name FROM JobPortal.WorkplaceType AS t WHERE @SeekerId IS NOT NULL ORDER BY t.SortOrder;
        SELECT d.Id, d.Name
        FROM JobPortal.PlaceDiocese AS d
        WHERE d.IsDeleted = 0
          AND d.Id IN (SELECT CASE j.HiringKind WHEN 1 THEN j.HiringId
                                                WHEN 2 THEN (SELECT p.DioceseId FROM JobPortal.PlaceParish AS p WHERE p.Id = j.HiringId)
                                                WHEN 3 THEN (SELECT sc.DioceseId FROM JobPortal.PlaceSchool AS sc WHERE sc.Id = j.HiringId) END
                       FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
                       JOIN JobPortal.Job AS j ON j.Id = v.JobId)
        ORDER BY d.Name, d.Id;
    END
    ELSE IF @ActionId = 2        -- Find Jobs: one page, then the total count
    BEGIN
        -- the id lists: the length first, in its own IF, before ISJSON or OPENJSON read the text; a list that is not an array of whole numbers matches nothing
        IF DATALENGTH(@EmploymentTypeIds) / 2 > @ListMaxLength OR DATALENGTH(@WorkplaceTypeIds) / 2 > @ListMaxLength
            SET @Bad = 1;
        ELSE IF (@EmploymentTypeIds IS NOT NULL AND (ISJSON(@EmploymentTypeIds) = 0 OR LEFT(LTRIM(@EmploymentTypeIds), 1) <> N'['))
             OR (@WorkplaceTypeIds IS NOT NULL AND (ISJSON(@WorkplaceTypeIds) = 0 OR LEFT(LTRIM(@WorkplaceTypeIds), 1) <> N'['))
            SET @Bad = 1;
        ELSE
        BEGIN
            INSERT INTO @EmploymentType (Id)
            SELECT DISTINCT TRY_CONVERT(int, j.value) FROM OPENJSON(ISNULL(@EmploymentTypeIds, N'[]')) AS j WHERE j.type = 2 AND TRY_CONVERT(int, j.value) IS NOT NULL;
            INSERT INTO @WorkplaceType (Id)
            SELECT DISTINCT TRY_CONVERT(int, j.value) FROM OPENJSON(ISNULL(@WorkplaceTypeIds, N'[]')) AS j WHERE j.type = 2 AND TRY_CONVERT(int, j.value) IS NOT NULL;
        END

        SET @Pattern = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                            THEN N'%' + REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        -- the visible set first, in its own statement (its plan is cached: the OPTION (RECOMPILE) below then compiles a small join only, and the filters run on
        -- the visible jobs alone, never on the whole Job table)
        INSERT INTO @Visible (JobId, Title, HiringName)
        SELECT j.Id, j.Title, j.HiringName FROM JobPortal.fn_VisibleJob(@SeekerId) AS v JOIN JobPortal.Job AS j ON j.Id = v.JobId WHERE @Bad = 0;
        -- the search on the visible jobs only, on the names stored above (a LIKE '%...%' joined to JobPortal.Job was evaluated on every job, 713 and 714)
        IF @Pattern IS NOT NULL
            DELETE FROM @Visible WHERE NOT (Title LIKE @Pattern OR HiringName LIKE @Pattern);

        INSERT INTO @Hit (JobId, PublishAt, ClosingDate, Title)
        SELECT j.Id, j.PublishAt, j.ClosingDate, j.Title
        FROM @Visible AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE @Bad = 0
          AND (@CategoryId IS NULL OR j.CategoryId = @CategoryId)
          AND (NOT EXISTS (SELECT 1 FROM @EmploymentType) OR j.EmploymentTypeId IN (SELECT Id FROM @EmploymentType))
          AND (NOT EXISTS (SELECT 1 FROM @WorkplaceType) OR j.WorkplaceTypeId IN (SELECT Id FROM @WorkplaceType))
          AND (@HiringKind IS NULL OR j.HiringKind = @HiringKind)
          AND (@DioceseId IS NULL OR (j.HiringKind = 1 AND j.HiringId = @DioceseId)
                                  OR (j.HiringKind = 2 AND EXISTS (SELECT 1 FROM JobPortal.PlaceParish AS p WHERE p.Id = j.HiringId AND p.DioceseId = @DioceseId))
                                  OR (j.HiringKind = 3 AND EXISTS (SELECT 1 FROM JobPortal.PlaceSchool AS sc WHERE sc.Id = j.HiringId AND sc.DioceseId = @DioceseId)))
          AND (@PostedWithinDays IS NULL OR j.PublishAt >= DATEADD(DAY, -@PostedWithinDays, @Now))
          AND (@ClosingWithinDays IS NULL OR j.ClosingDate <= DATEADD(DAY, @ClosingWithinDays, @Today))
        OPTION (RECOMPILE);

        INSERT INTO @Page (Seq, JobId)
        SELECT x.Seq, x.JobId
        FROM (SELECT h.JobId,
                     ROW_NUMBER() OVER (ORDER BY CASE WHEN @SortBy = '2' THEN h.ClosingDate END ASC,
                                                 CASE WHEN @SortBy = '3' THEN h.Title END ASC,
                                                 CASE WHEN ISNULL(@SortBy, '1') <> '3' THEN h.PublishAt END DESC,
                                                 h.JobId DESC) AS Seq
              FROM @Hit AS h) AS x
        ORDER BY x.Seq
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied, c.ApplicationStatus
        FROM @Page AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Seq;

        SELECT COUNT(1) AS TotalCount FROM @Hit;
    END
    ELSE IF @ActionId = 3        -- the job page; records Recently Viewed
    BEGIN
        SELECT @JobId = v.JobId FROM JobPortal.fn_VisibleJob(@SeekerId) AS v WHERE v.JobId = @Id;

        SELECT j.Id, j.Title, CAST(j.HiringKind AS int) AS HiringKind, j.HiringName, j.CuriaOffice, c.Name AS CategoryName, et.Name AS EmploymentTypeName,
               CAST(j.Openings AS int) AS Openings, j.AboutRole, j.Responsibilities, j.RequiredQualifications, j.PreferredQualifications, j.Benefits,
               el.Name AS ExperienceLevelName, ed.Name AS EducationLevelName, wt.Name AS WorkplaceTypeName, j.Location,
               CASE WHEN j.ShowSalary = 1 THEN j.SalaryFrom END AS SalaryFrom, CASE WHEN j.ShowSalary = 1 THEN j.SalaryTo END AS SalaryTo,
               CASE WHEN j.ShowSalary = 1 THEN j.CurrencyCode END AS CurrencyCode, CASE WHEN j.ShowSalary = 1 THEN CAST(j.SalaryPer AS int) END AS SalaryPer,
               j.StartDate, j.ClosingDate, j.PublishAt AS PostedAt, j.ContactName, j.ContactEmail, j.ContactPhone,
               CAST(CASE WHEN j.CoverFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover,
               CASE WHEN j.DescriptionFileName IS NOT NULL THEN ISNULL(j.DescriptionFileTitle, N'') END AS DescriptionFileTitle,
               (SELECT COUNT(1) FROM JobPortal.Application AS a WHERE a.JobId = j.Id AND a.Status <> 5) AS ApplicantCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = j.Id) THEN 1 ELSE 0 END AS bit) AS LimitedToGroups        -- 775
        FROM JobPortal.Job AS j
        JOIN JobPortal.JobCategory AS c ON c.Id = j.CategoryId
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        JOIN JobPortal.WorkplaceType AS wt ON wt.Id = j.WorkplaceTypeId
        LEFT JOIN JobPortal.ExperienceLevel AS el ON el.Id = j.ExperienceLevelId
        LEFT JOIN JobPortal.EducationLevel AS ed ON ed.Id = j.EducationLevelId
        WHERE j.Id = @JobId;

        SELECT CAST(j.OwnerKind AS int) AS UnitKind, j.OwnerId AS UnitId,
               ISNULL(CASE j.OwnerKind WHEN 1 THEN d.Name WHEN 2 THEN p.Name ELSE sc.Name END, j.HiringName) AS Name,
               e.About, e.Website, CAST(CASE WHEN e.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM JobPortal.Job AS j
        LEFT JOIN JobPortal.PlaceDiocese AS d ON j.OwnerKind = 1 AND d.Id = j.OwnerId
        LEFT JOIN JobPortal.PlaceParish AS p ON j.OwnerKind = 2 AND p.Id = j.OwnerId
        LEFT JOIN JobPortal.PlaceSchool AS sc ON j.OwnerKind = 3 AND sc.Id = j.OwnerId
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = j.OwnerKind AND e.UnitId = j.OwnerId
        WHERE j.Id = @JobId;

        SELECT CAST(j.ApplyMethod AS int) AS Method, CAST(j.ResumeMode AS int) AS ResumeMode, CAST(j.CoverLetterMode AS int) AS CoverLetterMode,
               CASE WHEN j.ApplyMethod = 1 THEN (SELECT COUNT(1) FROM JobPortal.JobQuestion AS q WHERE q.JobId = j.Id) ELSE 0 END AS QuestionCount
        FROM JobPortal.Job AS j
        WHERE j.Id = @JobId;

        SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.SavedJob AS s WHERE s.AccountId = @SeekerId AND s.JobId = @JobId) THEN 1 ELSE 0 END AS bit) AS IsSaved,
               a.Id AS ApplicationId, CAST(a.Status AS int) AS ApplicationStatus,
               CAST(CASE WHEN x.JobId IS NULL THEN 0 ELSE 1 END AS bit) AS ExternalClicked,
               CAST(CASE WHEN x.AppliedAt IS NULL THEN 0 ELSE 1 END AS bit) AS ExternalApplied
        FROM (SELECT @JobId AS JobId) AS k
        LEFT JOIN JobPortal.Application AS a ON a.JobId = k.JobId AND a.AccountId = @SeekerId
        LEFT JOIN JobPortal.ExternalApply AS x ON x.AccountId = @SeekerId AND x.JobId = k.JobId
        WHERE k.JobId IS NOT NULL;

        SELECT k.Id, k.Name FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId WHERE s.JobId = @JobId ORDER BY s.SortOrder, k.Name;
        SELECT l.Name FROM JobPortal.JobLanguage AS l WHERE l.JobId = @JobId ORDER BY l.SortOrder;
        SELECT r.Text FROM JobPortal.JobRequirement AS r WHERE r.JobId = @JobId ORDER BY r.SortOrder;

        INSERT INTO @Page (Seq, JobId)
        SELECT ROW_NUMBER() OVER (ORDER BY j.PublishAt DESC, j.Id DESC), j.Id
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE @JobId IS NOT NULL AND j.Id <> @JobId AND j.CategoryId = (SELECT o.CategoryId FROM JobPortal.Job AS o WHERE o.Id = @JobId)
        ORDER BY j.PublishAt DESC, j.Id DESC
        OFFSET 0 ROWS FETCH NEXT @SimilarMax ROWS ONLY;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied, c.ApplicationStatus
        FROM @Page AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Seq;

        IF @JobId IS NOT NULL        -- Recently Viewed: this job becomes the newest; rows beyond the newest @RecentMax are deleted in the same statement
            MERGE JobPortal.JobView WITH (HOLDLOCK) AS t
            USING (SELECT r.JobId, r.ViewedAt, ROW_NUMBER() OVER (ORDER BY r.ViewedAt DESC, r.JobId DESC) AS Rn
                   FROM (SELECT w.JobId, w.ViewedAt FROM JobPortal.JobView AS w WHERE w.AccountId = @SeekerId AND w.JobId <> @JobId
                         UNION ALL
                         SELECT @JobId, @Now) AS r) AS s
            ON t.AccountId = @SeekerId AND t.JobId = s.JobId
            WHEN MATCHED AND s.Rn > @RecentMax THEN DELETE
            WHEN MATCHED AND s.JobId = @JobId THEN UPDATE SET ViewedAt = @Now
            WHEN NOT MATCHED BY TARGET THEN INSERT (AccountId, JobId, ViewedAt) VALUES (@SeekerId, s.JobId, s.ViewedAt);
    END
    ELSE IF @ActionId = 4        -- the employer page: only while the unit has a job the seeker may see
    BEGIN
        DECLARE @NewestName nvarchar(250);
        SELECT TOP (1) @NewestName = j.HiringName
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId
        ORDER BY CASE WHEN j.HiringKind = j.OwnerKind AND j.HiringId = j.OwnerId THEN 0 ELSE 1 END, j.PublishAt DESC, j.Id DESC;

        SELECT CAST(@UnitKind AS int) AS UnitKind, @UnitId AS UnitId,
               ISNULL(CASE @UnitKind WHEN 1 THEN d.Name WHEN 2 THEN p.Name WHEN 3 THEN sc.Name END, @NewestName) AS Name,
               e.About, e.Website, CAST(CASE WHEN e.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM (SELECT 1 AS One) AS k
        LEFT JOIN JobPortal.PlaceDiocese AS d ON @UnitKind = 1 AND d.Id = @UnitId
        LEFT JOIN JobPortal.PlaceParish AS p ON @UnitKind = 2 AND p.Id = @UnitId
        LEFT JOIN JobPortal.PlaceSchool AS sc ON @UnitKind = 3 AND sc.Id = @UnitId
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = @UnitKind AND e.UnitId = @UnitId
        WHERE @NewestName IS NOT NULL;
    END
    ELSE IF @ActionId = 5        -- the jobs of an employer the seeker may see: one page, newest first, then the total count
    BEGIN
        INSERT INTO @Hit (JobId, PublishAt, ClosingDate, Title)
        SELECT j.Id, j.PublishAt, j.ClosingDate, j.Title
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId;

        INSERT INTO @Page (Seq, JobId)
        SELECT x.Seq, x.JobId
        FROM (SELECT h.JobId, ROW_NUMBER() OVER (ORDER BY h.PublishAt DESC, h.JobId DESC) AS Seq FROM @Hit AS h) AS x
        ORDER BY x.Seq
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied, c.ApplicationStatus
        FROM @Page AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Seq;

        SELECT COUNT(1) AS TotalCount FROM @Hit;
    END
    ELSE IF @ActionId = 6        -- the stored files of a visible job
    BEGIN
        SELECT j.CoverFileName, j.DescriptionFileName, j.DescriptionFileTitle
        FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
        JOIN JobPortal.Job AS j ON j.Id = v.JobId
        WHERE v.JobId = @Id;
    END
    ELSE IF @ActionId = 7        -- the employer's logo: only while the unit has a job the seeker may see
    BEGIN
        SELECT e.LogoFileName
        FROM (SELECT 1 AS One) AS k
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = @UnitKind AND e.UnitId = @UnitId
        WHERE EXISTS (SELECT 1
                      FROM JobPortal.fn_VisibleJob(@SeekerId) AS v
                      JOIN JobPortal.Job AS j ON j.Id = v.JobId
                      WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId);
    END
    ELSE
        THROW 50001, N'JobPortal.usp_JobSearch_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_SavedJob_Manage
    @ActionId   int,
    @AccountId  int,
    @Id         int = NULL,
    @PageNumber int = 1,
    @PageSize   int = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Locked int,
            @SavedMax int = 200,                 -- API SavedJobLimits.SavedMax
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Hit TABLE (JobId int NOT NULL PRIMARY KEY, At datetime2(3) NOT NULL);
    DECLARE @Page TABLE (Seq int NOT NULL PRIMARY KEY, JobId int NOT NULL, At datetime2(3) NOT NULL);
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    IF @ActionId IN (1, 2) AND @SeekerId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId = 1        -- save, idempotent, at most @SavedMax
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM JobPortal.fn_VisibleJob(@SeekerId) AS v WHERE v.JobId = @Id)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;        -- one saved-job write of an account at a time
            IF EXISTS (SELECT 1 FROM JobPortal.SavedJob WHERE AccountId = @SeekerId AND JobId = @Id)
            BEGIN
                COMMIT TRANSACTION;        -- saved already: nothing to write
                SELECT 1 AS Result;
                RETURN;
            END
            IF (SELECT COUNT(1) FROM JobPortal.SavedJob WHERE AccountId = @SeekerId) >= @SavedMax
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -8 AS Result;
                RETURN;
            END

            INSERT INTO JobPortal.SavedJob (AccountId, JobId, SavedAt) VALUES (@SeekerId, @Id, @Now);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 2        -- unsave, idempotent
    BEGIN
        DELETE FROM JobPortal.SavedJob WHERE AccountId = @SeekerId AND JobId = @Id;
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId IN (3, 4)        -- 3 Saved Jobs, 4 Recently Viewed: one page of the visible ones, then the total count
    BEGIN
        IF @ActionId = 3
            INSERT INTO @Hit (JobId, At)
            SELECT s.JobId, s.SavedAt
            FROM JobPortal.SavedJob AS s
            WHERE s.AccountId = @SeekerId AND s.JobId IN (SELECT v.JobId FROM JobPortal.fn_VisibleJob(@SeekerId) AS v);
        ELSE
            INSERT INTO @Hit (JobId, At)
            SELECT w.JobId, w.ViewedAt
            FROM JobPortal.JobView AS w
            WHERE w.AccountId = @SeekerId AND w.JobId IN (SELECT v.JobId FROM JobPortal.fn_VisibleJob(@SeekerId) AS v);

        INSERT INTO @Page (Seq, JobId, At)
        SELECT x.Seq, x.JobId, x.At
        FROM (SELECT h.JobId, h.At, ROW_NUMBER() OVER (ORDER BY h.At DESC, h.JobId DESC) AS Seq FROM @Hit AS h) AS x
        ORDER BY x.Seq
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied, c.ApplicationStatus,
               CASE WHEN @ActionId = 3 THEN p.At END AS SavedAt, CASE WHEN @ActionId = 4 THEN p.At END AS ViewedAt
        FROM @Page AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Seq;

        SELECT COUNT(1) AS TotalCount FROM @Hit;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_SavedJob_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_JobAlert_Manage
    @ActionId          int,
    @AccountId         int,
    @Id                int           = NULL,
    @Name              nvarchar(100) = NULL,
    @Search            nvarchar(100) = NULL,
    @CategoryId        int           = NULL,
    @EmploymentTypeIds nvarchar(max) = NULL,
    @WorkplaceTypeIds  nvarchar(max) = NULL,
    @HiringKind        tinyint       = NULL,
    @DioceseId         int           = NULL,
    @Frequency         tinyint       = NULL,
    @IsPaused          bit           = NULL,
    @AlertsMax         int           = 10,
    @PageNumber        int           = 1,
    @PageSize          int           = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Locked int, @NewId int, @Found int, @OldFrequency tinyint, @Bad bit = 0,
            @ListMaxLength int = 200,            -- characters of an id list: far above 6 employment or 3 workplace type ids, refused before ISJSON or OPENJSON
            @Now datetime2(3) = SYSUTCDATETIME(),
            @CleanName nvarchar(100) = NULLIF(TRIM(@Name), N''),
            @CleanSearch nvarchar(100) = NULLIF(TRIM(@Search), N'');
    DECLARE @EmploymentType TABLE (Id tinyint NOT NULL PRIMARY KEY);
    DECLARE @WorkplaceType TABLE (Id tinyint NOT NULL PRIMARY KEY);
    DECLARE @Hit TABLE (JobId int NOT NULL PRIMARY KEY, SentAt datetime2(3) NOT NULL);
    DECLARE @Page TABLE (Seq int NOT NULL PRIMARY KEY, JobId int NOT NULL, SentAt datetime2(3) NOT NULL);
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    IF @ActionId IN (1, 2, 3, 6) AND @SeekerId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)        -- the filters, checked live (D6-2); the id lists: the length first, in its own IF, before ISJSON or OPENJSON read the text
    BEGIN
        IF @CleanName IS NULL OR @Frequency IS NULL OR @Frequency NOT IN (1, 2) OR (@HiringKind IS NOT NULL AND @HiringKind NOT BETWEEN 1 AND 4)
            SET @Bad = 1;
        ELSE IF DATALENGTH(@EmploymentTypeIds) / 2 > @ListMaxLength OR DATALENGTH(@WorkplaceTypeIds) / 2 > @ListMaxLength
            SET @Bad = 1;
        ELSE IF (@EmploymentTypeIds IS NOT NULL AND (ISJSON(@EmploymentTypeIds) = 0 OR LEFT(LTRIM(@EmploymentTypeIds), 1) <> N'['))
             OR (@WorkplaceTypeIds IS NOT NULL AND (ISJSON(@WorkplaceTypeIds) = 0 OR LEFT(LTRIM(@WorkplaceTypeIds), 1) <> N'['))
            SET @Bad = 1;
        ELSE IF EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@EmploymentTypeIds, N'[]')) AS j
                        WHERE j.type <> 2 OR NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType AS t WHERE t.Id = TRY_CONVERT(tinyint, j.value)))
             OR EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@WorkplaceTypeIds, N'[]')) AS j
                        WHERE j.type <> 2 OR NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType AS t WHERE t.Id = TRY_CONVERT(tinyint, j.value)))
             OR (@CategoryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.JobCategory AS c WHERE c.Id = @CategoryId AND c.IsActive = 1))
             OR (@DioceseId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.PlaceDiocese AS d WHERE d.Id = @DioceseId AND d.IsDeleted = 0))
            SET @Bad = 1;
        ELSE
        BEGIN
            INSERT INTO @EmploymentType (Id) SELECT DISTINCT TRY_CONVERT(tinyint, j.value) FROM OPENJSON(ISNULL(@EmploymentTypeIds, N'[]')) AS j;
            INSERT INTO @WorkplaceType (Id) SELECT DISTINCT TRY_CONVERT(tinyint, j.value) FROM OPENJSON(ISNULL(@WorkplaceTypeIds, N'[]')) AS j;
        END

        IF @Bad = 1
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;        -- one alert write of an account at a time
            IF (SELECT COUNT(1) FROM JobPortal.JobAlert WHERE AccountId = @SeekerId) >= @AlertsMax
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT -8 AS Result;
                RETURN;
            END
            IF EXISTS (SELECT 1 FROM JobPortal.JobAlert WHERE AccountId = @SeekerId AND Name = @CleanName)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            INSERT INTO JobPortal.JobAlert (AccountId, Name, Search, CategoryId, HiringKind, DioceseId, Frequency, WatermarkAt, NextRunAt, CreatedAt)
            VALUES (@SeekerId, @CleanName, @CleanSearch, @CategoryId, @HiringKind, @DioceseId, @Frequency, @Now,
                    DATEADD(DAY, CASE @Frequency WHEN 1 THEN 1 ELSE 7 END, @Now), @Now);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            INSERT INTO JobPortal.JobAlertEmploymentType (JobAlertId, EmploymentTypeId) SELECT @NewId, Id FROM @EmploymentType;
            INSERT INTO JobPortal.JobAlertWorkplaceType (JobAlertId, WorkplaceTypeId) SELECT @NewId, Id FROM @WorkplaceType;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;
            SELECT @OldFrequency = Frequency FROM JobPortal.JobAlert WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND AccountId = @SeekerId;
            IF @OldFrequency IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END
            IF EXISTS (SELECT 1 FROM JobPortal.JobAlert WHERE AccountId = @SeekerId AND Name = @CleanName AND Id <> @Id)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            UPDATE JobPortal.JobAlert
            SET Name = @CleanName, Search = @CleanSearch, CategoryId = @CategoryId, HiringKind = @HiringKind, DioceseId = @DioceseId, Frequency = @Frequency,
                NextRunAt = CASE WHEN @Frequency <> @OldFrequency THEN DATEADD(DAY, CASE @Frequency WHEN 1 THEN 1 ELSE 7 END, ISNULL(LastRunAt, CreatedAt)) ELSE NextRunAt END,
                UpdatedAt = @Now
            WHERE Id = @Id;
            DELETE FROM JobPortal.JobAlertEmploymentType WHERE JobAlertId = @Id;
            DELETE FROM JobPortal.JobAlertWorkplaceType WHERE JobAlertId = @Id;
            INSERT INTO JobPortal.JobAlertEmploymentType (JobAlertId, EmploymentTypeId) SELECT @Id, Id FROM @EmploymentType;
            INSERT INTO JobPortal.JobAlertWorkplaceType (JobAlertId, WorkplaceTypeId) SELECT @Id, Id FROM @WorkplaceType;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- delete: the notices first, then the alert (types and sent rows cascade)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;
            SELECT @Found = Id FROM JobPortal.JobAlert WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND AccountId = @SeekerId;        -- waits for an open run of the alert
            IF @Found IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            DELETE FROM JobPortal.Notice WHERE JobAlertId = @Found;
            DELETE FROM JobPortal.JobAlert WHERE Id = @Found;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 4        -- get one alert with its type ids
    BEGIN
        SELECT a.Id, a.Name, CAST(a.Frequency AS int) AS Frequency, a.IsPaused, a.Search, a.CategoryId, CAST(a.HiringKind AS int) AS HiringKind, a.DioceseId
        FROM JobPortal.JobAlert AS a
        WHERE a.Id = @Id AND a.AccountId = @SeekerId;

        SELECT CAST(t.EmploymentTypeId AS int) AS Id
        FROM JobPortal.JobAlertEmploymentType AS t
        JOIN JobPortal.JobAlert AS a ON a.Id = t.JobAlertId
        WHERE a.Id = @Id AND a.AccountId = @SeekerId
        ORDER BY t.EmploymentTypeId;

        SELECT CAST(t.WorkplaceTypeId AS int) AS Id
        FROM JobPortal.JobAlertWorkplaceType AS t
        JOIN JobPortal.JobAlert AS a ON a.Id = t.JobAlertId
        WHERE a.Id = @Id AND a.AccountId = @SeekerId
        ORDER BY t.WorkplaceTypeId;
    END
    ELSE IF @ActionId = 5        -- the list of the account, newest first, with the names of the types
    BEGIN
        SELECT a.Id, a.Name, CAST(a.Frequency AS int) AS Frequency, a.IsPaused, a.PausedBySystem, a.Search, c.Name AS CategoryName,
               CAST(a.HiringKind AS int) AS HiringKind, d.Name AS DioceseName, a.LastRunAt,
               CASE WHEN a.IsPaused = 1 THEN NULL ELSE a.NextRunAt END AS NextRunAt,
               ISNULL((SELECT SUM(n.[Count]) FROM JobPortal.Notice AS n WHERE n.JobAlertId = a.Id AND n.Kind = 9 AND n.ReadAt IS NULL), 0) AS UnreadCount
        FROM JobPortal.JobAlert AS a
        LEFT JOIN JobPortal.JobCategory AS c ON c.Id = a.CategoryId
        LEFT JOIN JobPortal.PlaceDiocese AS d ON d.Id = a.DioceseId
        WHERE a.AccountId = @SeekerId
        ORDER BY a.CreatedAt DESC, a.Id DESC;

        SELECT t.JobAlertId, et.Name
        FROM JobPortal.JobAlert AS a
        JOIN JobPortal.JobAlertEmploymentType AS t ON t.JobAlertId = a.Id
        JOIN JobPortal.EmploymentType AS et ON et.Id = t.EmploymentTypeId
        WHERE a.AccountId = @SeekerId
        ORDER BY t.JobAlertId, et.SortOrder;

        SELECT t.JobAlertId, wt.Name
        FROM JobPortal.JobAlert AS a
        JOIN JobPortal.JobAlertWorkplaceType AS t ON t.JobAlertId = a.Id
        JOIN JobPortal.WorkplaceType AS wt ON wt.Id = t.WorkplaceTypeId
        WHERE a.AccountId = @SeekerId
        ORDER BY t.JobAlertId, wt.SortOrder;
    END
    ELSE IF @ActionId = 6        -- pause or resume
    BEGIN
        IF @IsPaused IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;
            SELECT @Found = Id FROM JobPortal.JobAlert WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND AccountId = @SeekerId;
            IF @Found IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @IsPaused = 1
                UPDATE JobPortal.JobAlert SET IsPaused = 1, UpdatedAt = @Now WHERE Id = @Found AND IsPaused = 0;
            ELSE        -- a resume starts the alert again from now: no burst of the jobs of the pause (D6-4)
                UPDATE JobPortal.JobAlert
                SET IsPaused = 0, PausedBySystem = 0, FailCount = 0, WatermarkAt = @Now,
                    NextRunAt = DATEADD(DAY, CASE Frequency WHEN 1 THEN 1 ELSE 7 END, @Now), UpdatedAt = @Now
                WHERE Id = @Found AND IsPaused = 1;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 7        -- Alert Jobs: the alert, one page of the jobs it sent that are visible now, the total; marks its notices read
    BEGIN
        SELECT @Found = a.Id FROM JobPortal.JobAlert AS a WHERE a.Id = @Id AND a.AccountId = @SeekerId;
        SELECT a.Id, a.Name FROM JobPortal.JobAlert AS a WHERE a.Id = @Found;

        INSERT INTO @Hit (JobId, SentAt)
        SELECT s.JobId, s.SentAt
        FROM JobPortal.JobAlertSent AS s
        WHERE s.JobAlertId = @Found AND s.JobId IN (SELECT v.JobId FROM JobPortal.fn_VisibleJob(@SeekerId) AS v);

        INSERT INTO @Page (Seq, JobId, SentAt)
        SELECT x.Seq, x.JobId, x.SentAt
        FROM (SELECT h.JobId, h.SentAt, ROW_NUMBER() OVER (ORDER BY h.SentAt DESC, h.JobId DESC) AS Seq FROM @Hit AS h) AS x
        ORDER BY x.Seq
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT c.Id, c.Title, c.HiringName, c.HiringKind, c.CategoryName, c.EmploymentTypeName, c.WorkplaceTypeName, c.Location, c.SalaryFrom, c.SalaryTo,
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied, c.ApplicationStatus, p.SentAt
        FROM @Page AS p
        JOIN JobPortal.fn_JobCard(@SeekerId) AS c ON c.Id = p.JobId
        ORDER BY p.Seq;

        SELECT COUNT(1) AS TotalCount FROM @Hit;

        IF @Found IS NOT NULL        -- the notice's target is this page (D6-7)
            UPDATE JobPortal.Notice SET ReadAt = @Now WHERE JobAlertId = @Found AND Kind = 9 AND ReadAt IS NULL AND AccountId = @SeekerId;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_JobAlert_Manage: unknown @ActionId.', 1;
END
GO
