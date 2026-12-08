-- 706_JobPortal_Preference_Manage.sql
-- Job Portal, phase JP3 seeker profile (2026-12-04, .claude/phases/JobPortal/phase-3-seeker-profile/PHASE.md D3-2, D3-8, D3-9; README JP-D12, JP-D16): Job
-- Preferences, and the movers' part of the visibility rule.
--
--   JobPortal.fn_PlaceOverlap(@PlaceKind, @PlaceId)   (new, inline) the places that overlap one place (D3-9): the place itself, the places that contain it (a parish:
--                            its vicariate and its diocese; a vicariate: its diocese) and the places inside it (a diocese: its vicariates and its parishes; a
--                            vicariate: its parishes); the places inside are the live ones (IsDeleted 0), the filtered indexes UX_Vicariate_DioceseId_Name,
--                            UX_Parish_DioceseId_Code and IX_Parish_VicariateId are their seeks. Columns PlaceKind, PlaceId.
--   JobPortal.fn_VisibleJob(@AccountId)   re-created from 696 (D3-9, P4): the JP2 rule unchanged (an Open job with an audience row that is Everyone, or the
--                            account's diocese, vicariate or parish), OR the job has OpenToMovers = 1 and one of the account's Places I Would Work
--                            (JobPortal.PreferencePlace) overlaps one of its audience places (fn_PlaceOverlap: the same place, or one contains the other). Still only
--                            Open jobs (Status 2, PublishAt reached, ClosingDate today or later in the earliest time zone, not deleted), and an account that is not
--                            current (fn_AccountCurrent) sees nothing. Only Job Seekers have PreferencePlace rows (usp_Preference_Manage 2 checks it), so the movers'
--                            part never adds a job for a Poster.
--   JobPortal.usp_Preference_Manage   Job Preferences.
--
-- JobPortal.usp_Preference_Manage, @ActionId in ascending order with no gap. Not the default meanings of rule 0.25 (as usp_JobAudience_Manage: 1 get, 2 save,
-- 3 picker): there is one preference set per account, created by its first save and saved whole, so there is no insert, delete or list of its own; the "no gap"
-- rule wins (recorded in backend-api-standards references/known-deviations.md). Every action starts with JobPortal.fn_SeekerAccount (704).
--   1 (DefaultNumber.One)    get: six result sets, the first five empty when the account is not a current Job Seeker: (1) OpenToWork (answered 0 whenever the
--                            account is not adult, D3-8: a changed birthday never leaves a minor listed), IsAdult, (2) the employment type ids, (3) the workplace
--                            type ids, (4) the places (Kind, Id, Name, ParentName: a vicariate its diocese, a parish "vicariate, diocese"), (5) the employment types
--                            (Id, Name), (6) the workplace types (Id, Name); (5) and (6) are the options, by SortOrder
--   2 (DefaultNumber.Two)    save: @EmploymentTypeIds and @WorkplaceTypeIds (JSON arrays of distinct ids of JobPortal.EmploymentType / WorkplaceType), @Places (a JSON
--                            array of at most 5 distinct {"Kind","Id"}, Kind 1 diocese, 2 vicariate, 3 parish, each live by the JP2 rule of a place any poster may
--                            choose, JobPortal.fn_AudiencePlaceAllowed with UnitKind 3, script 697), @OpenToWork (1 only for an adult account). The set replaces the
--                            stored one in one transaction after a lock on the preference row (UPDLOCK, HOLDLOCK). Result 1
--   3 (DefaultNumber.Three)  the place picker (D3-8, the JP2 picker rules of a Diocese or Organization Poster, usp_JobAudience_Manage 3): one page of the live places
--                            of @PlaceKind (1 dioceses, 2 vicariates of live dioceses, 3 main parishes of live dioceses) by name prefix (@Search, wildcards escaped)
--                            and an optional @DioceseId, sorted by name then id, then the total count. Each row: Kind, Id, Name, ParentName. An account that is not
--                            a current Job Seeker, or a kind outside 1 to 3, gets an empty page
--   any other value: THROW 50001.
-- Result codes (JobPortal Infrastructure enum SeekerStatus): 1 done, -2 not a current Job Seeker, -3 the set breaks a rule (a malformed list, more than 5 places,
-- a place twice, a kind outside 1 to 3), -4 an id is unknown or a place is not live, -6 Open to Work for an account that is not adult. @EmploymentTypeIds and
-- @WorkplaceTypeIds over 1,000 characters and @Places over 2,000 characters are refused with -3 (DATALENGTH in its own IF before ISJSON and OPENJSON). Every
-- refusal happens before the transaction; nothing is written.
-- Indexes: PK_Preference (the lock and the row), the clustered (AccountId, ...) keys of PreferenceEmploymentType, PreferenceWorkplaceType and PreferencePlace,
-- IX_JobAudience_Place (the seek of fn_VisibleJob for the overlapping places), UX_Vicariate_DioceseId_Name, UX_Parish_DioceseId_Code, IX_Parish_VicariateId,
-- PK_Diocese, PK_Vicariate, PK_Parish, and for the picker UX_Diocese_Name, UX_Vicariate_DioceseId_Name and IX_Parish_AcutisListName (as JP2).
-- Plan check (100,000 rows, rolled back): Source/Tests/Database/JobPortal/phase-3-seeker-profile/db-plan-706-visibility.sql.
-- Depends on: 703, 704 (fn_SeekerAccount), 696 and 697 (JobAudience, fn_AudiencePlaceAllowed), 675 (fn_AccountCurrent), 691, dbo.Diocese, dbo.Vicariate,
-- dbo.Parish. Check: db-test-706-preference.sql in the same folder. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- the places that overlap one place: itself, the places that contain it, and the live places inside it
CREATE OR ALTER FUNCTION JobPortal.fn_PlaceOverlap(@PlaceKind tinyint, @PlaceId int)
RETURNS TABLE
AS
RETURN
(
    SELECT @PlaceKind AS PlaceKind, @PlaceId AS PlaceId
    UNION ALL        -- a vicariate: its diocese
    SELECT CAST(1 AS tinyint), v.DioceseId FROM dbo.Vicariate AS v WHERE @PlaceKind = 2 AND v.Id = @PlaceId
    UNION ALL        -- a parish: its diocese
    SELECT CAST(1 AS tinyint), p.DioceseId FROM dbo.Parish AS p WHERE @PlaceKind = 3 AND p.Id = @PlaceId
    UNION ALL        -- a parish: its vicariate
    SELECT CAST(2 AS tinyint), p.VicariateId FROM dbo.Parish AS p WHERE @PlaceKind = 3 AND p.Id = @PlaceId AND p.VicariateId IS NOT NULL
    UNION ALL        -- a diocese: its vicariates
    SELECT CAST(2 AS tinyint), v.Id FROM dbo.Vicariate AS v WHERE @PlaceKind = 1 AND v.DioceseId = @PlaceId AND v.IsDeleted = 0
    UNION ALL        -- a diocese: its parishes
    SELECT CAST(3 AS tinyint), p.Id FROM dbo.Parish AS p WHERE @PlaceKind = 1 AND p.DioceseId = @PlaceId AND p.IsDeleted = 0
    UNION ALL        -- a vicariate: its parishes
    SELECT CAST(3 AS tinyint), p.Id FROM dbo.Parish AS p WHERE @PlaceKind = 2 AND p.VicariateId = @PlaceId AND p.IsDeleted = 0
);
GO

-- the rule (JP-D6, JP-D12): the Open jobs an account may see; the movers' part (OpenToMovers and the seeker's Places I Would Work) added by JP3 (D3-9)
CREATE OR ALTER FUNCTION JobPortal.fn_VisibleJob(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT j.Id AS JobId
    FROM JobPortal.Job AS j
    WHERE (j.Id IN (SELECT au.JobId
                    FROM JobPortal.fn_AccountCurrent() AS a
                    CROSS APPLY (VALUES (CAST(0 AS tinyint), 0), (CAST(1 AS tinyint), a.DioceseId), (CAST(2 AS tinyint), a.VicariateId), (CAST(3 AS tinyint), a.ParishId)) AS p (PlaceKind, PlaceId)
                    JOIN JobPortal.JobAudience AS au ON au.PlaceKind = p.PlaceKind AND au.PlaceId = p.PlaceId
                    WHERE a.AccountId = @AccountId)
           OR (j.OpenToMovers = 1
               AND j.Id IN (SELECT au.JobId
                            FROM JobPortal.fn_AccountCurrent() AS a
                            JOIN JobPortal.PreferencePlace AS pp ON pp.AccountId = a.AccountId
                            CROSS APPLY JobPortal.fn_PlaceOverlap(pp.PlaceKind, pp.PlaceId) AS o
                            JOIN JobPortal.JobAudience AS au ON au.PlaceKind = o.PlaceKind AND au.PlaceId = o.PlaceId
                            WHERE a.AccountId = @AccountId)))
      AND j.Status = 2
      AND j.IsDeleted = 0
      AND j.PublishAt <= SYSUTCDATETIME()
      AND j.ClosingDate >= CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date)        -- the earliest calendar date anywhere, the same "today" as usp_Job_Manage
);
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Preference_Manage
    @ActionId          int,
    @AccountId         int,
    @EmploymentTypeIds nvarchar(max) = NULL,
    @WorkplaceTypeIds  nvarchar(max) = NULL,
    @Places            nvarchar(max) = NULL,
    @OpenToWork        bit           = NULL,
    @PlaceKind         tinyint       = NULL,
    @DioceseId         int           = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 10,
    @Search            nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @IsAdult bit, @Invalid bit = 0, @Lookup bit = 0, @Locked int,
            @IdsMaxLength int = 1000,            -- characters of each id list: far above the 6 employment and 3 workplace types
            @PlacesMaxLength int = 2000,         -- characters of @Places: far above 5 places of the longest form
            @PlacesMax int = 5,                  -- API PreferenceLimits.PlacesMax (JP-D12)
            @Now datetime2(3) = SYSUTCDATETIME();
    SELECT @SeekerId = AccountId, @IsAdult = IsAdult FROM JobPortal.fn_SeekerAccount(@AccountId);

    DECLARE @EmploymentType TABLE (Position int NOT NULL PRIMARY KEY, TypeId int NULL);
    DECLARE @WorkplaceType TABLE (Position int NOT NULL PRIMARY KEY, TypeId int NULL);
    DECLARE @Place TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, Kind int NULL, PlaceId int NULL);

    IF @ActionId = 1        -- the preferences and their options
    BEGIN
        SELECT CAST(CASE WHEN p.OpenToWork = 1 AND s.IsAdult = 1 THEN 1 ELSE 0 END AS bit) AS OpenToWork, s.IsAdult
        FROM JobPortal.fn_SeekerAccount(@SeekerId) AS s
        LEFT JOIN JobPortal.Preference AS p ON p.AccountId = s.AccountId;

        SELECT CAST(e.EmploymentTypeId AS int) AS Id FROM JobPortal.PreferenceEmploymentType AS e WHERE e.AccountId = @SeekerId ORDER BY e.EmploymentTypeId;
        SELECT CAST(w.WorkplaceTypeId AS int) AS Id FROM JobPortal.PreferenceWorkplaceType AS w WHERE w.AccountId = @SeekerId ORDER BY w.WorkplaceTypeId;

        SELECT CAST(pp.PlaceKind AS int) AS Kind, pp.PlaceId AS Id,
               CAST(CASE pp.PlaceKind WHEN 1 THEN d.Name WHEN 2 THEN v.Name ELSE p.Name END AS nvarchar(250)) AS Name,
               CAST(CASE pp.PlaceKind WHEN 2 THEN vd.Name WHEN 3 THEN NULLIF(CONCAT_WS(N', ', pv.Name, vd.Name), N'') END AS nvarchar(500)) AS ParentName
        FROM JobPortal.PreferencePlace AS pp
        LEFT JOIN dbo.Diocese AS d ON pp.PlaceKind = 1 AND d.Id = pp.PlaceId
        LEFT JOIN dbo.Vicariate AS v ON pp.PlaceKind = 2 AND v.Id = pp.PlaceId
        LEFT JOIN dbo.Parish AS p ON pp.PlaceKind = 3 AND p.Id = pp.PlaceId
        LEFT JOIN dbo.Vicariate AS pv ON pv.Id = p.VicariateId
        LEFT JOIN dbo.Diocese AS vd ON vd.Id = COALESCE(v.DioceseId, p.DioceseId)
        WHERE pp.AccountId = @SeekerId
        ORDER BY pp.PlaceKind, Name, pp.PlaceId;

        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EmploymentType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.WorkplaceType ORDER BY SortOrder;
    END
    ELSE IF @ActionId = 2        -- save the whole set
    BEGIN
        IF @SeekerId IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        -- the lengths first, each in its own IF, before ISJSON or OPENJSON read the text
        IF @EmploymentTypeIds IS NULL OR @WorkplaceTypeIds IS NULL OR @Places IS NULL
            SET @Invalid = 1;
        ELSE IF DATALENGTH(@EmploymentTypeIds) / 2 > @IdsMaxLength OR DATALENGTH(@WorkplaceTypeIds) / 2 > @IdsMaxLength OR DATALENGTH(@Places) / 2 > @PlacesMaxLength
            SET @Invalid = 1;
        ELSE IF ISJSON(@EmploymentTypeIds) = 0 OR LEFT(LTRIM(@EmploymentTypeIds), 1) <> N'[' OR ISJSON(@WorkplaceTypeIds) = 0 OR LEFT(LTRIM(@WorkplaceTypeIds), 1) <> N'['
                OR ISJSON(@Places) = 0 OR LEFT(LTRIM(@Places), 1) <> N'['
            SET @Invalid = 1;

        IF @Invalid = 0
        BEGIN
            INSERT INTO @EmploymentType (Position, TypeId)
            SELECT CAST(j.[key] AS int), CASE WHEN j.type = 2 THEN TRY_CONVERT(int, j.value) END FROM OPENJSON(@EmploymentTypeIds) AS j;
            INSERT INTO @WorkplaceType (Position, TypeId)
            SELECT CAST(j.[key] AS int), CASE WHEN j.type = 2 THEN TRY_CONVERT(int, j.value) END FROM OPENJSON(@WorkplaceTypeIds) AS j;
            INSERT INTO @Place (Position, IsObject, Kind, PlaceId)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit), TRY_CONVERT(int, x.KindText), TRY_CONVERT(int, x.IdText)
            FROM OPENJSON(@Places) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END) WITH (KindText nvarchar(max) N'$.Kind', IdText nvarchar(max) N'$.Id') AS x;

            IF EXISTS (SELECT 1 FROM @EmploymentType WHERE TypeId IS NULL) OR EXISTS (SELECT 1 FROM @EmploymentType GROUP BY TypeId HAVING COUNT(1) > 1)
               OR EXISTS (SELECT 1 FROM @WorkplaceType WHERE TypeId IS NULL) OR EXISTS (SELECT 1 FROM @WorkplaceType GROUP BY TypeId HAVING COUNT(1) > 1)
               OR (SELECT COUNT(1) FROM @Place) > @PlacesMax
               OR EXISTS (SELECT 1 FROM @Place WHERE IsObject = 0 OR Kind IS NULL OR Kind NOT BETWEEN 1 AND 3 OR PlaceId IS NULL OR PlaceId <= 0)
               OR EXISTS (SELECT 1 FROM @Place GROUP BY Kind, PlaceId HAVING COUNT(1) > 1)
                SET @Invalid = 1;
            ELSE IF EXISTS (SELECT 1 FROM @EmploymentType AS t WHERE NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType AS e WHERE e.Id = t.TypeId))
                 OR EXISTS (SELECT 1 FROM @WorkplaceType AS t WHERE NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType AS w WHERE w.Id = t.TypeId))
                 -- every place is live: the JP2 rule of a place any poster may choose (UnitKind 3, an Organization Poster: any live place), script 697
                 OR EXISTS (SELECT 1 FROM @Place AS pl WHERE NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(3, NULL, CAST(pl.Kind AS tinyint), pl.PlaceId)))
                SET @Lookup = 1;
        END

        IF @Invalid = 1 OR @Lookup = 1 OR (ISNULL(@OpenToWork, 0) = 1 AND @IsAdult = 0)
        BEGIN
            SELECT CASE WHEN @Invalid = 1 THEN -3 WHEN @Lookup = 1 THEN -4 ELSE -6 END AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = AccountId FROM JobPortal.Preference WITH (UPDLOCK, HOLDLOCK) WHERE AccountId = @SeekerId;        -- one save of a set at a time
            IF @Locked IS NULL
                INSERT INTO JobPortal.Preference (AccountId, OpenToWork) VALUES (@SeekerId, ISNULL(@OpenToWork, 0));
            ELSE
                UPDATE JobPortal.Preference SET OpenToWork = ISNULL(@OpenToWork, 0), UpdatedAt = @Now WHERE AccountId = @SeekerId;

            DELETE FROM JobPortal.PreferenceEmploymentType WHERE AccountId = @SeekerId;
            INSERT INTO JobPortal.PreferenceEmploymentType (AccountId, EmploymentTypeId) SELECT @SeekerId, CAST(TypeId AS tinyint) FROM @EmploymentType;
            DELETE FROM JobPortal.PreferenceWorkplaceType WHERE AccountId = @SeekerId;
            INSERT INTO JobPortal.PreferenceWorkplaceType (AccountId, WorkplaceTypeId) SELECT @SeekerId, CAST(TypeId AS tinyint) FROM @WorkplaceType;
            DELETE FROM JobPortal.PreferencePlace WHERE AccountId = @SeekerId;
            INSERT INTO JobPortal.PreferencePlace (AccountId, PlaceKind, PlaceId) SELECT @SeekerId, CAST(Kind AS tinyint), PlaceId FROM @Place;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- the place picker: one page of live places, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        IF @SeekerId IS NOT NULL AND @PlaceKind = 1        -- dioceses (UX_Diocese_Name)
        BEGIN
            SELECT CAST(1 AS int) AS Kind, d.Id, d.Name, CAST(NULL AS nvarchar(500)) AS ParentName
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Name LIKE @Pattern)
            ORDER BY d.Name, d.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND (@Pattern IS NULL OR d.Name LIKE @Pattern) OPTION (RECOMPILE);
        END
        ELSE IF @SeekerId IS NOT NULL AND @PlaceKind = 2        -- vicariates of live dioceses (UX_Vicariate_DioceseId_Name), the diocese as the parent
        BEGIN
            SELECT CAST(2 AS int) AS Kind, v.Id, v.Name, CAST(d.Name AS nvarchar(500)) AS ParentName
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
        ELSE IF @SeekerId IS NOT NULL AND @PlaceKind = 3        -- main parishes of live dioceses (IX_Parish_AcutisListName), "vicariate, diocese" as the parent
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
            SELECT CAST(3 AS int) AS Kind, pg.Id, pg.Name, CAST(NULLIF(CONCAT_WS(N', ', v.Name, d.Name), N'') AS nvarchar(500)) AS ParentName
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
        ELSE        -- not a current Job Seeker, or a kind outside 1 to 3: an empty page
        BEGIN
            SELECT CAST(NULL AS int) AS Kind, CAST(NULL AS int) AS Id, CAST(NULL AS nvarchar(250)) AS Name, CAST(NULL AS nvarchar(500)) AS ParentName WHERE 1 = 0;
            SELECT 0;
        END
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Preference_Manage: unknown @ActionId.', 1;
END
GO
