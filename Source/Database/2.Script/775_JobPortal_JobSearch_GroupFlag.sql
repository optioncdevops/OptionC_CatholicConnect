-- 775_JobPortal_JobSearch_GroupFlag.sql
-- Job Portal, phase JP8 groups (2026-12-07, .claude/phases/JobPortal/phase-8-groups/PHASE.md D8-12: the seeker is told). 716 is applied and not edited.
--
--   JobPortal.usp_JobSearch_Manage  re-created from 716 with one column, nothing else: the first result set of ActionId 3 (the job page) adds LimitedToGroups (bit,
--                               1 when the job has any JobAudienceGroup row; the groups themselves are never named, as the places are not). Applying to such a job
--                               tells the employer the person belongs to one of its groups, so the app shows a hint before Apply. Visibility is unchanged here: every
--                               action still takes its jobs from fn_VisibleJob (772, which holds the group rule). Parameters, ActionIds 1 to 7 and the other result
--                               sets unchanged (the header of 709 describes them; recorded deviation in known-deviations.md).
-- Never re-run 709, 713, 714, 715 or 716 after this script. Indexes: PK_JobAudienceGroup (one seek). Check: db-test-772-visible-groups.sql (V9),
-- db-test-709-job-search.sql and db-plan-709-find-jobs.sql. Depends on: 716, 770, 772. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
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
        SELECT c.Id, c.Name FROM dbo.InstitutionRoleCategory AS c WHERE c.IsActive = 1 AND @SeekerId IS NOT NULL ORDER BY c.SortOrder, c.Name;
        SELECT CAST(t.Id AS int) AS Id, t.Name FROM JobPortal.EmploymentType AS t WHERE @SeekerId IS NOT NULL ORDER BY t.SortOrder;
        SELECT CAST(t.Id AS int) AS Id, t.Name FROM JobPortal.WorkplaceType AS t WHERE @SeekerId IS NOT NULL ORDER BY t.SortOrder;
        SELECT d.Id, d.Name
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0
          AND d.Id IN (SELECT CASE j.HiringKind WHEN 1 THEN j.HiringId
                                                WHEN 2 THEN (SELECT p.DioceseId FROM dbo.Parish AS p WHERE p.Id = j.HiringId)
                                                WHEN 4 THEN (SELECT i.DioceseId FROM dbo.Institution AS i WHERE i.Id = j.HiringId) END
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
                                  OR (j.HiringKind = 2 AND EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = j.HiringId AND p.DioceseId = @DioceseId))
                                  OR (j.HiringKind = 4 AND EXISTS (SELECT 1 FROM dbo.Institution AS i WHERE i.Id = j.HiringId AND i.DioceseId = @DioceseId)))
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
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied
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
        JOIN dbo.InstitutionRoleCategory AS c ON c.Id = j.CategoryId
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        JOIN JobPortal.WorkplaceType AS wt ON wt.Id = j.WorkplaceTypeId
        LEFT JOIN JobPortal.ExperienceLevel AS el ON el.Id = j.ExperienceLevelId
        LEFT JOIN JobPortal.EducationLevel AS ed ON ed.Id = j.EducationLevelId
        WHERE j.Id = @JobId;

        SELECT CAST(j.OwnerKind AS int) AS UnitKind, j.OwnerId AS UnitId,
               ISNULL(CASE j.OwnerKind WHEN 1 THEN d.Name WHEN 2 THEN p.Name ELSE j.HiringName END, j.HiringName) AS Name,
               e.About, e.Website, CAST(CASE WHEN e.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM JobPortal.Job AS j
        LEFT JOIN dbo.Diocese AS d ON j.OwnerKind = 1 AND d.Id = j.OwnerId
        LEFT JOIN dbo.Parish AS p ON j.OwnerKind = 2 AND p.Id = j.OwnerId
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
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied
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
               ISNULL(CASE @UnitKind WHEN 1 THEN d.Name WHEN 2 THEN p.Name END, @NewestName) AS Name,
               e.About, e.Website, CAST(CASE WHEN e.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM (SELECT 1 AS One) AS k
        LEFT JOIN dbo.Diocese AS d ON @UnitKind = 1 AND d.Id = @UnitId
        LEFT JOIN dbo.Parish AS p ON @UnitKind = 2 AND p.Id = @UnitId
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
               c.CurrencyCode, c.SalaryPer, c.PostedAt, c.ClosingDate, c.HasCover, c.IsSaved, c.HasApplied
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
