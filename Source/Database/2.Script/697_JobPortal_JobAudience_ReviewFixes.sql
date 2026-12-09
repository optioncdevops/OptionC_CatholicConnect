-- 697_JobPortal_JobAudience_ReviewFixes.sql
-- Job Portal, phase JP2 security and standards review fixes of 696 (2026-12-04, .claude/phases/JobPortal/phase-2-visibility/). 696 is applied and stays as it is.
--
--   JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, @PlaceKind, @PlaceId)   (new, inline) the one rule of "a place this poster may choose, and live": one row
--                            when allowed, none otherwise. NULL-safe: an own id that is NULL (a parish without a vicariate, a deleted own parish) matches nothing.
--                            - a Parish Poster (UnitKind 2) only while its parish (dbo.Parish of the unit) is live, and then only Everyone {0, 0}, its diocese, its
--                              vicariate and its parish, as pairs of (kind, id) from a VALUES list (fixes 696, where a NULL own id let any place through);
--                            - a Diocese (1) or Organization (3) Poster: Everyone and any live place;
--                            - live: a diocese not deleted; a vicariate not deleted in a live diocese; a parish not deleted in a live diocese and a main parish
--                              (MainParishId IS NULL, as the picker lists), except the Parish Poster's own parish, which may be a mission parish.
--                            Used by usp_JobAudience_Manage 2 (save), and by usp_Job_Manage 6 and 8 (publish, reopen) and 9 (duplicate) on the stored rows.
--   JobPortal.usp_JobAudience_Manage   re-created from the 696 text; parameters, ActionIds 1 get, 2 save, 3 picker (not the default meanings of rule 0.25, see
--                            known-deviations.md) and result shapes unchanged. Changes: 2 answers -2 for a Parish Poster whose parish is no longer live; the
--                            DATALENGTH refusal of @Places has its own IF before ISJSON and OPENJSON (T-SQL does not promise to short-circuit an OR); the
--                            places are checked with fn_AudiencePlaceAllowed. 3: the own vicariate and parish of a Parish Poster are listed only in a live
--                            diocese; its comparisons with the own ids give no row when an id is NULL (reviewed, no other change). 1: no own-id comparison.
--   JobPortal.usp_Job_Manage   re-created from the 696 text; parameters, ActionIds 1 to 12 and result shapes unchanged. Changes: 6 (publish) and 8 (reopen)
--                            answer -10 (new, AudienceNotAllowed) when a stored place is no longer allowed or live, after -9; 9 (duplicate) copies only the
--                            places that still pass (a copy may start with fewer places, or none: it is a Draft, publish then asks for an audience).
-- Result codes (JobPortal Infrastructure enum JobManageStatus): as 696, plus -10 a stored place of the audience can no longer be chosen (publish, reopen).
-- Not changed (review finding, by decision): the default audience 696 wrote for existing live jobs wrote no JobAudienceHistory row. That data exists only in the
-- development database: Pilot, Staging and Live have no Job Portal jobs, so there is nothing to log.
-- No table or index change. Depends on 696_JobPortal_JobAudience.sql (and through it 672, 674, 675, 691, 692, 694, 695), dbo.Diocese, dbo.Vicariate, dbo.Parish.
-- Check: Source/Tests/Database/JobPortal/phase-2-visibility/db-test-697-review-fixes.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- a place this poster unit may choose for an audience, and live: one row when allowed (the single rule of save, publish, reopen and duplicate)
CREATE OR ALTER FUNCTION JobPortal.fn_AudiencePlaceAllowed(@UnitKind tinyint, @UnitId int, @PlaceKind tinyint, @PlaceId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(1 AS bit) AS IsAllowed
    WHERE @UnitKind IN (1, 3)
          -- a Parish Poster: its parish must be live; then the pair (kind, id) must be one of its own four (NULL ids match nothing)
       OR (@UnitKind = 2 AND EXISTS (SELECT 1
                                     FROM dbo.Parish AS own
                                     CROSS APPLY (VALUES (CAST(0 AS tinyint), 0), (CAST(1 AS tinyint), own.DioceseId), (CAST(2 AS tinyint), own.VicariateId), (CAST(3 AS tinyint), own.Id)) AS o (PlaceKind, PlaceId)
                                     WHERE own.Id = @UnitId AND own.IsDeleted = 0 AND o.PlaceKind = @PlaceKind AND o.PlaceId = @PlaceId))
    INTERSECT
    SELECT CAST(1 AS bit)
    WHERE (@PlaceKind = 0 AND @PlaceId = 0)
       OR (@PlaceKind = 1 AND EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.Id = @PlaceId AND d.IsDeleted = 0))
       OR (@PlaceKind = 2 AND EXISTS (SELECT 1 FROM dbo.Vicariate AS v JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0
                                      WHERE v.Id = @PlaceId AND v.IsDeleted = 0))
       OR (@PlaceKind = 3 AND EXISTS (SELECT 1 FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
                                      WHERE p.Id = @PlaceId AND p.IsDeleted = 0 AND (p.MainParishId IS NULL OR (@UnitKind = 2 AND p.Id = @UnitId))))
);
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_JobAudience_Manage
    @ActionId       int,
    @AccountId      int,
    @Id             int           = NULL,
    @OpenToMovers   bit           = NULL,
    @Places         nvarchar(max) = NULL,
    @PlaceKind      tinyint       = NULL,
    @DioceseId      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @OwnDioceseId int, @OwnVicariateId int, @OwnParishId int, @JobId int, @Status tinyint, @Closing date,
            @OldMovers bit, @Invalid bit = 0, @Refusal int, @OldPlaces nvarchar(max), @NewPlaces nvarchar(max),
            @PlacesMax int = 50,                 -- places of one job (API AudienceLimits.PlacesMax)
            @PlacesMaxLength int = 10000,        -- characters of @Places: far above 50 places, refused before any OPENJSON
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);
    IF @UnitKind = 2        -- a Parish Poster chooses only from its own parish, the parish's vicariate and its diocese
        SELECT @OwnParishId = p.Id, @OwnVicariateId = p.VicariateId, @OwnDioceseId = p.DioceseId FROM dbo.Parish AS p WHERE p.Id = @UnitId AND p.IsDeleted = 0;

    IF @ActionId = 1        -- the audience of a job: the job, then its places
    BEGIN
        SELECT @JobId = Id FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

        SELECT j.Id AS JobId, j.OpenToMovers, CAST(CASE WHEN @UnitKind = 2 THEN 0 ELSE 1 END AS bit) AS AnyPlace FROM JobPortal.Job AS j WHERE j.Id = @JobId;
        SELECT CAST(au.PlaceKind AS int) AS PlaceKind, au.PlaceId,
               CAST(CASE au.PlaceKind WHEN 0 THEN N'Everyone' WHEN 1 THEN d.Name WHEN 2 THEN v.Name ELSE p.Name END AS nvarchar(250)) AS Name,
               CAST(CASE au.PlaceKind WHEN 2 THEN vd.Name WHEN 3 THEN NULLIF(CONCAT_WS(N', ', pv.Name, vd.Name), N'') END AS nvarchar(500)) AS ParentName
        FROM JobPortal.JobAudience AS au
        LEFT JOIN dbo.Diocese AS d ON au.PlaceKind = 1 AND d.Id = au.PlaceId
        LEFT JOIN dbo.Vicariate AS v ON au.PlaceKind = 2 AND v.Id = au.PlaceId
        LEFT JOIN dbo.Parish AS p ON au.PlaceKind = 3 AND p.Id = au.PlaceId
        LEFT JOIN dbo.Vicariate AS pv ON pv.Id = p.VicariateId
        LEFT JOIN dbo.Diocese AS vd ON vd.Id = COALESCE(v.DioceseId, p.DioceseId)
        WHERE au.JobId = @JobId
        ORDER BY au.PlaceKind, Name, au.PlaceId;
    END
    ELSE IF @ActionId = 2        -- save the audience: the set replaces the job's places, OpenToMovers is stored, a live job's change is logged
    BEGIN
        IF @UnitId IS NULL OR (@UnitKind = 2 AND @OwnParishId IS NULL)        -- not a Poster, or a Parish Poster whose parish is no longer live (697)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        DECLARE @Raw TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, PlaceKind int NULL, PlaceId int NULL);
        DECLARE @Place TABLE (PlaceKind tinyint NOT NULL, PlaceId int NOT NULL, PRIMARY KEY (PlaceKind, PlaceId));
        SET @OpenToMovers = ISNULL(@OpenToMovers, 0);

        IF @Places IS NULL OR DATALENGTH(@Places) / 2 > @PlacesMaxLength
            SET @Invalid = 1;        -- missing, or too long to be a valid set: refused here, before ISJSON or OPENJSON reads it (697)
        ELSE IF ISJSON(@Places) = 0 OR LEFT(LTRIM(@Places), 1) <> N'['
            SET @Invalid = 1;        -- not a JSON array
        ELSE
            INSERT INTO @Raw (Position, IsObject, PlaceKind, PlaceId)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit), TRY_CONVERT(int, x.KindText), TRY_CONVERT(int, x.IdText)
            FROM OPENJSON(@Places) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END) WITH (KindText nvarchar(max) N'$.PlaceKind', IdText nvarchar(max) N'$.PlaceId') AS x;

        SET @Invalid =
            CASE WHEN @Invalid = 1 THEN 1
                 WHEN (SELECT COUNT(1) FROM @Raw) > @PlacesMax THEN 1        -- an empty array is valid: no audience (publish and reopen answer -9)
                 WHEN EXISTS (SELECT 1 FROM @Raw WHERE IsObject = 0 OR PlaceKind IS NULL OR PlaceId IS NULL OR PlaceKind NOT BETWEEN 0 AND 3
                                                    OR (PlaceKind = 0 AND PlaceId <> 0) OR (PlaceKind > 0 AND PlaceId <= 0)) THEN 1
                 WHEN EXISTS (SELECT 1 FROM @Raw GROUP BY PlaceKind, PlaceId HAVING COUNT(1) > 1) THEN 1
                 WHEN EXISTS (SELECT 1 FROM @Raw WHERE PlaceKind = 0) AND (SELECT COUNT(1) FROM @Raw) > 1 THEN 1        -- Everyone is exclusive
                 ELSE 0
            END;
        IF @Invalid = 0
            INSERT INTO @Place (PlaceKind, PlaceId) SELECT CAST(PlaceKind AS tinyint), PlaceId FROM @Raw;

        -- every place is one the poster may choose and is live: the one rule of JobPortal.fn_AudiencePlaceAllowed (697), which publish and reopen check again
        IF EXISTS (SELECT 1 FROM @Place AS pl WHERE NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, pl.PlaceKind, pl.PlaceId)))
            SET @Invalid = 1;

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @Closing = ClosingDate, @OldMovers = OpenToMovers FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

            SET @Refusal =
                CASE WHEN @Status IS NULL THEN -1
                     WHEN @Status = 3 OR (@Status = 2 AND @Closing < @Today) THEN -4        -- a Closed job (by hand or by its date)
                     WHEN @Invalid = 1 THEN -6
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            SET @OldPlaces = ISNULL((SELECT PlaceKind, PlaceId FROM JobPortal.JobAudience WHERE JobId = @Id ORDER BY PlaceKind, PlaceId FOR JSON PATH), N'[]');
            SET @NewPlaces = ISNULL((SELECT PlaceKind, PlaceId FROM @Place ORDER BY PlaceKind, PlaceId FOR JSON PATH), N'[]');
            IF @Status = 2 AND (@OldPlaces <> @NewPlaces COLLATE Latin1_General_BIN2 OR @OldMovers <> @OpenToMovers)        -- Scheduled or Open: logged
                INSERT INTO JobPortal.JobAudienceHistory (JobId, ChangedBy, ChangedAt, OldPlaces, NewPlaces, OldOpenToMovers, NewOpenToMovers)
                VALUES (@Id, @AccountId, @Now, @OldPlaces, @NewPlaces, @OldMovers, @OpenToMovers);

            DELETE au FROM JobPortal.JobAudience AS au
            WHERE au.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @Place AS pl WHERE pl.PlaceKind = au.PlaceKind AND pl.PlaceId = au.PlaceId);
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @Id, pl.PlaceKind, pl.PlaceId FROM @Place AS pl
            WHERE NOT EXISTS (SELECT 1 FROM JobPortal.JobAudience AS au WHERE au.JobId = @Id AND au.PlaceKind = pl.PlaceKind AND au.PlaceId = pl.PlaceId);
            UPDATE JobPortal.Job SET OpenToMovers = @OpenToMovers, UpdatedBy = @AccountId, UpdatedAt = @Now WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- the place picker: one page of the places the poster may choose, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        IF @UnitKind = 2        -- a Parish Poster: its own diocese, vicariate and parish only (at most one row of each kind)
        BEGIN
            DECLARE @Own TABLE (PlaceKind int NOT NULL, PlaceId int NOT NULL, Name nvarchar(250) NOT NULL, ParentName nvarchar(500) NULL, DioceseId int NOT NULL);
            INSERT INTO @Own (PlaceKind, PlaceId, Name, ParentName, DioceseId)
            SELECT 1, d.Id, d.Name, NULL, d.Id FROM dbo.Diocese AS d WHERE d.Id = @OwnDioceseId AND d.IsDeleted = 0
            UNION ALL
            SELECT 2, v.Id, v.Name, d.Name, v.DioceseId FROM dbo.Vicariate AS v JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0 WHERE v.Id = @OwnVicariateId AND v.IsDeleted = 0
            UNION ALL
            SELECT 3, p.Id, p.Name, NULLIF(CONCAT_WS(N', ', v.Name, d.Name), N''), p.DioceseId
            FROM dbo.Parish AS p
            JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
            LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
            WHERE p.Id = @OwnParishId AND p.IsDeleted = 0;

            SELECT o.PlaceKind, o.PlaceId, o.Name, o.ParentName
            FROM @Own AS o
            WHERE o.PlaceKind = @PlaceKind AND (@Pattern IS NULL OR o.Name LIKE @Pattern) AND (@DioceseId IS NULL OR @PlaceKind = 1 OR o.DioceseId = @DioceseId)
            ORDER BY o.Name, o.PlaceId
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

            SELECT COUNT(1)
            FROM @Own AS o
            WHERE o.PlaceKind = @PlaceKind AND (@Pattern IS NULL OR o.Name LIKE @Pattern) AND (@DioceseId IS NULL OR @PlaceKind = 1 OR o.DioceseId = @DioceseId);
        END
        ELSE IF @UnitKind IS NOT NULL AND @PlaceKind = 1        -- dioceses (UX_Diocese_Name)
        BEGIN
            SELECT CAST(1 AS int) AS PlaceKind, d.Id AS PlaceId, d.Name, CAST(NULL AS nvarchar(500)) AS ParentName
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Name LIKE @Pattern)
            ORDER BY d.Name, d.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Name LIKE @Pattern) OPTION (RECOMPILE);
        END
        ELSE IF @UnitKind IS NOT NULL AND @PlaceKind = 2        -- vicariates (UX_Vicariate_DioceseId_Name), the diocese as the parent
        BEGIN
            SELECT CAST(2 AS int) AS PlaceKind, v.Id AS PlaceId, v.Name, CAST(d.Name AS nvarchar(500)) AS ParentName
            FROM dbo.Vicariate AS v
            JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0
            WHERE v.IsDeleted = 0 AND (@DioceseId IS NULL OR v.DioceseId = @DioceseId) AND (@Pattern IS NULL OR v.Name LIKE @Pattern)
            ORDER BY v.Name, v.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1)
            FROM dbo.Vicariate AS v
            JOIN dbo.Diocese AS d ON d.Id = v.DioceseId AND d.IsDeleted = 0
            WHERE v.IsDeleted = 0 AND (@DioceseId IS NULL OR v.DioceseId = @DioceseId) AND (@Pattern IS NULL OR v.Name LIKE @Pattern)
            OPTION (RECOMPILE);
        END
        ELSE IF @UnitKind IS NOT NULL AND @PlaceKind = 3        -- main parishes (IX_Parish_AcutisListName), "vicariate, diocese" as the parent
        BEGIN
            WITH Page AS
            (
                SELECT p.Id, p.Name, p.DioceseId
                FROM dbo.Parish AS p
                WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@Pattern IS NULL OR p.Name LIKE @Pattern)
                  AND EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.Id = p.DioceseId AND d.IsDeleted = 0)
                ORDER BY p.Name, p.Id
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            )
            SELECT CAST(3 AS int) AS PlaceKind, pg.Id AS PlaceId, pg.Name, CAST(NULLIF(CONCAT_WS(N', ', v.Name, d.Name), N'') AS nvarchar(500)) AS ParentName
            FROM Page AS pg
            JOIN dbo.Parish AS p ON p.Id = pg.Id
            JOIN dbo.Diocese AS d ON d.Id = pg.DioceseId
            LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
            ORDER BY pg.Name, pg.Id
            OPTION (RECOMPILE);

            SELECT COUNT(1)
            FROM dbo.Parish AS p
            WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId) AND (@Pattern IS NULL OR p.Name LIKE @Pattern)
              AND EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.Id = p.DioceseId AND d.IsDeleted = 0)
            OPTION (RECOMPILE);
        END
        ELSE        -- not a Poster, or a kind outside 1 to 3: an empty page
        BEGIN
            SELECT CAST(NULL AS int) AS PlaceKind, CAST(NULL AS int) AS PlaceId, CAST(NULL AS nvarchar(250)) AS Name, CAST(NULL AS nvarchar(500)) AS ParentName WHERE 1 = 0;
            SELECT 0;
        END
    END
    ELSE
        THROW 50001, N'JobPortal.usp_JobAudience_Manage: unknown @ActionId.', 1;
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
            @OldFile nvarchar(100), @OldFile2 nvarchar(100), @OldTitle nvarchar(150), @JobHiringKind tinyint, @JobHiringId int, @JobCategoryId int,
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
            -- the default audience (JP2, 696): a diocese job its diocese, a parish job its parish; an organization has no place
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @NewId, CAST(CASE @UnitKind WHEN 1 THEN 1 ELSE 3 END AS tinyint), @UnitId WHERE @UnitKind IN (1, 2);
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
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
                     -- publish and reopen need an audience (JP2, 696): nobody would see a job without one
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.JobAudience WHERE JobId = @Id) THEN -9
                     -- and every stored place must still be one the poster may choose and live (697): a place deleted, or a parish moved, since the save
                     WHEN @ActionId IN (6, 8) AND EXISTS (SELECT 1 FROM JobPortal.JobAudience AS au WHERE au.JobId = @Id
                                                          AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, au.PlaceKind, au.PlaceId))) THEN -10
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
    ELSE IF @ActionId = 9        -- duplicate as a new Draft with its form (unlocked), without files
    BEGIN
        DECLARE @QuestionMap TABLE (OldId int NOT NULL PRIMARY KEY, NewId int NOT NULL);
        SELECT @JobHiringKind = HiringKind, @JobHiringId = HiringId, @JobCategoryId = CategoryId
        FROM JobPortal.Job
        WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
        SELECT @HiringName = HiringName FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @JobHiringKind AND HiringId = @JobHiringId;
        DECLARE @CopyRefusal int =
            CASE WHEN @JobHiringKind IS NULL THEN -1
                 WHEN @HiringName IS NULL THEN -3        -- the copy may only hire for a unit the poster may still act for
                 WHEN NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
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
            SELECT OwnerKind, OwnerId, HiringKind, HiringId, @HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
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
            INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder) SELECT @NewId, SkillId, SortOrder FROM JobPortal.JobSkill WHERE JobId = @Id;
            INSERT INTO JobPortal.JobLanguage (JobId, SortOrder, Name) SELECT @NewId, SortOrder, Name FROM JobPortal.JobLanguage WHERE JobId = @Id;
            INSERT INTO JobPortal.JobRequirement (JobId, SortOrder, Text) SELECT @NewId, SortOrder, Text FROM JobPortal.JobRequirement WHERE JobId = @Id;
            -- the audience (JP2, 696): the places that are still allowed and live (697); OpenToMovers was copied with the job row
            INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId)
            SELECT @NewId, au.PlaceKind, au.PlaceId FROM JobPortal.JobAudience AS au
            WHERE au.JobId = @Id AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, au.PlaceKind, au.PlaceId));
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
