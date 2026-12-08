-- 751_JobPortal_TalentSearch_Manage.sql
-- Job Portal, phase JP7 Talent Search (2026-12-07, .claude/phases/JobPortal/phase-7-talent-search/PHASE.md D7-2 to D7-5, D7-8, D7-9; items T1, T2, T6).
--
--   JobPortal.usp_TalentSearch_Manage   the poster side of Talent Search. Every action starts with JobPortal.fn_PosterUnit(@AccountId) (never the request) and
--   answers -2 when the account is not a current Poster. @ActionId in ascending order with no gap (not the default meanings of rule 0.25: no insert, update or
--   delete exist here, the usp_JobSearch_Manage case; recorded in backend-api-standards references/known-deviations.md):
--     1 (DefaultNumber.One)    the filters: Result, then AnyPlace (0 for a Parish Poster), the own places of a Parish Poster (Kind, Id, Name: its diocese,
--                              deanery and parish while the parish is live), the active skills (Id, Name), the employment types, the workplace types.
--     2 (DefaultNumber.Two)    the search (D7-4): Result (-3 a place the poster may not choose, a place kind without an id or the other way round, an unknown or
--                              malformed skill or type list, more than 5 skills, 6 employment types or 3 workplace types), then one page (Id, FirstName, LastName,
--                              Headline, PlaceName, Reach, MatchedSkills, VerifiedCount, ProfileUpdatedAt, InvitedCount), the skills of the page (AccountId, Name:
--                              up to 5 a person, the chosen ones first), the wanted employment types (AccountId, Name), the wanted workplace types (AccountId,
--                              Name), the total. The driving set is the most selective input, kept in a table variable (the 713 lesson): the chosen skills
--                              (IX_ProfileSkill_SkillId, with the count of matched skills), else the place (the filter, or the diocese of a Parish Poster:
--                              IX_Account_DioceseId / VicariateId / ParishId and IX_PreferencePlace_Place through fn_PlaceOverlap), else every Open to Work
--                              person (IX_Preference_OpenToWork). Then the eligibility, reach and blocks (fn_TalentReach) on that set only, then the keyword match
--                              (first name, last name, headline; upper-cased, Latin1_General_BIN2, wildcards escaped, the 715 / 724 lesson) and the wanted types
--                              (a person with no type preference matches any type), then the page and the total. @SortBy '1' best match (matched skills, then
--                              Open to Work since, newest), '2' recently updated (the profile's UpdatedAt, else CreatedAt), '3' name (first, last); tie-breaker
--                              the account id descending; any other value sorts as '1'.
--     3 (DefaultNumber.Three)  one profile (D7-5, D7-9): under the poster's Account row lock (UPDLOCK, HOLDLOCK) the reach of the person (fn_TalentReach) is checked
--                              (-1 for every person who is not reachable: no such account, not a Job Seeker, not current, a minor, Open to Work off, out of
--                              reach, blocking the unit, D7-8), then the cap: a poster account opens at most @ViewsMax different people in @ViewWindowHours
--                              (re-opening one whose last opening is inside the window is free) else -10; the TalentView row is written (first, last, count),
--                              and up to @ViewCleanupBatch of the poster's own rows older than @ViewRetentionDays are deleted. Result 1, then the person (Id,
--                              Reach, ProfileUpdatedAt, Profile: the JSON of the 723 snapshot WITHOUT Email: the same keys, the badges the person shows only),
--                              the wanted employment types (Name), workplace types (Name), the Places I Would Work (Kind, Name, ParentName as usp_Preference_Manage
--                              1), and the unit's invitations to the person (Id, JobId, JobTitle, Status shown: 1 Pending, 2 Applied, 3 Not Interested, 4
--                              Withdrawn, 5 Closed, SentAt), newest first. A refusal answers the Result only.
--   Any other @ActionId: THROW 50001.
-- The profile SELECT is a copy of the 723 snapshot SELECT without c.Email (723 is applied and not edited): a change to the snapshot keys is made in both.
-- Result codes (TalentStatus): -1 not found, -2 not a current Poster, -3 a value breaks a rule, -10 profile openings in the window, 1 done.
-- Plans (100,000 rows, rolled back, D7-15): db-plan-751-talent-search.sql; the figures are in TEST.md (Q1 to Q4).
-- Depends on: 750 (fn_TalentReach, TalentView, Invitation), 675, 691, 697, 703, 704 (fn_AccountBadge), 706, 708 (Application, ExternalApply), 734 (fn_VisibleJob).
-- Check: db-test-751-talent-search.sql (Source/Tests/Database/JobPortal/phase-7-talent-search/). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_TalentSearch_Manage
    @ActionId           int,
    @AccountId          int,
    @Id                 int           = NULL,
    @Search             nvarchar(100) = NULL,
    @PlaceKind          tinyint       = NULL,
    @PlaceId            int           = NULL,
    @SkillIds           nvarchar(max) = NULL,
    @EmploymentTypeIds  nvarchar(max) = NULL,
    @WorkplaceTypeIds   nvarchar(max) = NULL,
    @SortBy             varchar(50)   = NULL,
    @PageNumber         int           = 1,
    @PageSize           int           = 20,
    @SkillsMax          int           = 5,          -- InvitationLimits.SearchSkillsMax
    @ViewsMax           int           = 200,        -- InvitationLimits.ProfileViewsMax
    @ViewWindowHours    int           = 24,         -- InvitationLimits.ProfileViewWindowHours
    @ViewRetentionDays  int           = 180,        -- InvitationLimits.ProfileViewRetentionDays
    @ViewCleanupBatch   int           = 50          -- InvitationLimits.ProfileViewCleanupBatch
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @OwnParish int, @OwnDiocese int, @OwnVicariate int, @OKind tinyint, @OId int, @NoReach bit = 0, @Bad bit = 0,
            @Like nvarchar(320), @HasSkills bit = 0, @HasEt bit = 0, @HasWt bit = 0, @Reach tinyint, @Locked int, @Seen datetime2, @Refusal int,
            @ListMaxLength int = 200,             -- characters of an id list: far above 6 ids
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Skill TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @Et TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @Wt TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @Set TABLE (AccountId int NOT NULL PRIMARY KEY, Matched int NOT NULL);
    DECLARE @Match TABLE (AccountId int NOT NULL PRIMARY KEY, Matched int NOT NULL, Reach tinyint NOT NULL, FirstName nvarchar(100) NOT NULL, LastName nvarchar(100) NOT NULL,
                          PlaceName nvarchar(250) NULL, OpenToWorkSince datetime2 NOT NULL, ProfileAt datetime2 NULL, Headline nvarchar(150) NULL);
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, AccountId int NOT NULL);

    SELECT @UnitKind = u.UnitKind, @UnitId = u.UnitId FROM JobPortal.fn_PosterUnit(@AccountId) AS u;
    IF @UnitKind IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @UnitKind = 2
        SELECT @OwnParish = p.Id, @OwnDiocese = p.DioceseId, @OwnVicariate = p.VicariateId FROM dbo.Parish AS p WHERE p.Id = @UnitId AND p.IsDeleted = 0;

    IF @ActionId = 1        -- the filters
    BEGIN
        SELECT 1 AS Result;
        SELECT CAST(CASE WHEN @UnitKind = 2 THEN 0 ELSE 1 END AS bit) AS AnyPlace;
        SELECT o.Kind, o.Id, o.Name
        FROM (SELECT 1 AS Kind, d.Id, d.Name FROM dbo.Diocese AS d WHERE @OwnParish IS NOT NULL AND d.Id = @OwnDiocese AND d.IsDeleted = 0
              UNION ALL
              SELECT 2, v.Id, v.Name FROM dbo.Vicariate AS v WHERE @OwnParish IS NOT NULL AND v.Id = @OwnVicariate AND v.IsDeleted = 0
              UNION ALL
              SELECT 3, p.Id, p.Name FROM dbo.Parish AS p WHERE p.Id = @OwnParish) AS o
        ORDER BY o.Kind;
        SELECT s.Id, s.Name FROM JobPortal.Skill AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EmploymentType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.WorkplaceType ORDER BY SortOrder;
    END
    ELSE IF @ActionId = 2        -- the search: Result, the page, its skills, its wanted types, the total
    BEGIN
        -- the id lists: the length first, in its own IF, before ISJSON or OPENJSON read the text
        IF DATALENGTH(@SkillIds) / 2 > @ListMaxLength OR DATALENGTH(@EmploymentTypeIds) / 2 > @ListMaxLength OR DATALENGTH(@WorkplaceTypeIds) / 2 > @ListMaxLength
            SET @Bad = 1;
        ELSE IF (@SkillIds IS NOT NULL AND (ISJSON(@SkillIds) = 0 OR LEFT(LTRIM(@SkillIds), 1) <> N'['))
             OR (@EmploymentTypeIds IS NOT NULL AND (ISJSON(@EmploymentTypeIds) = 0 OR LEFT(LTRIM(@EmploymentTypeIds), 1) <> N'['))
             OR (@WorkplaceTypeIds IS NOT NULL AND (ISJSON(@WorkplaceTypeIds) = 0 OR LEFT(LTRIM(@WorkplaceTypeIds), 1) <> N'['))
            SET @Bad = 1;
        ELSE IF EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@SkillIds, N'[]')) AS j WHERE j.type <> 2 OR TRY_CONVERT(int, j.value) IS NULL OR TRY_CONVERT(int, j.value) <= 0)
             OR EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@EmploymentTypeIds, N'[]')) AS j WHERE j.type <> 2 OR TRY_CONVERT(int, j.value) IS NULL OR TRY_CONVERT(int, j.value) <= 0)
             OR EXISTS (SELECT 1 FROM OPENJSON(ISNULL(@WorkplaceTypeIds, N'[]')) AS j WHERE j.type <> 2 OR TRY_CONVERT(int, j.value) IS NULL OR TRY_CONVERT(int, j.value) <= 0)
            SET @Bad = 1;
        ELSE
        BEGIN
            INSERT INTO @Skill (Id) SELECT DISTINCT TRY_CONVERT(int, j.value) FROM OPENJSON(ISNULL(@SkillIds, N'[]')) AS j;
            INSERT INTO @Et (Id) SELECT DISTINCT TRY_CONVERT(int, j.value) FROM OPENJSON(ISNULL(@EmploymentTypeIds, N'[]')) AS j;
            INSERT INTO @Wt (Id) SELECT DISTINCT TRY_CONVERT(int, j.value) FROM OPENJSON(ISNULL(@WorkplaceTypeIds, N'[]')) AS j;
            IF (SELECT COUNT(1) FROM @Skill) > @SkillsMax
               OR (SELECT COUNT(1) FROM @Et) > (SELECT COUNT(1) FROM JobPortal.EmploymentType)
               OR (SELECT COUNT(1) FROM @Wt) > (SELECT COUNT(1) FROM JobPortal.WorkplaceType)
               OR EXISTS (SELECT 1 FROM @Skill AS s WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = s.Id))
               OR EXISTS (SELECT 1 FROM @Et AS s WHERE NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType AS k WHERE k.Id = s.Id))
               OR EXISTS (SELECT 1 FROM @Wt AS s WHERE NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType AS k WHERE k.Id = s.Id))
                SET @Bad = 1;
        END

        -- the place filter: both or neither, a kind of 1 to 3, a place the unit may choose (fn_AudiencePlaceAllowed: a Parish Poster only its own three)
        IF (@PlaceKind IS NULL AND @PlaceId IS NOT NULL) OR (@PlaceKind IS NOT NULL AND @PlaceId IS NULL)
            SET @Bad = 1;
        ELSE IF @PlaceKind IS NOT NULL AND (@PlaceKind NOT IN (1, 2, 3)
                                            OR NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, @PlaceKind, @PlaceId)))
            SET @Bad = 1;

        IF @Bad = 1
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        SELECT 1 AS Result;
        SET @HasSkills = CASE WHEN EXISTS (SELECT 1 FROM @Skill) THEN 1 ELSE 0 END;
        SET @HasEt = CASE WHEN EXISTS (SELECT 1 FROM @Et) THEN 1 ELSE 0 END;
        SET @HasWt = CASE WHEN EXISTS (SELECT 1 FROM @Wt) THEN 1 ELSE 0 END;
        SET @OKind = COALESCE(@PlaceKind, CASE WHEN @UnitKind = 2 THEN 1 END);
        SET @OId = COALESCE(@PlaceId, CASE WHEN @UnitKind = 2 THEN @OwnDiocese END);
        SET @NoReach = CASE WHEN @UnitKind = 2 AND @OwnParish IS NULL THEN 1 ELSE 0 END;        -- a Parish Poster whose parish is not live reaches no one
        SET @Search = NULLIF(TRIM(@Ws FROM @Search), N'');
        SET @Like = CASE WHEN @Search IS NOT NULL THEN UPPER(N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%') END;

        -- the driving set: the most selective input first
        IF @NoReach = 0 AND @HasSkills = 1
            INSERT INTO @Set (AccountId, Matched)
            SELECT ps.AccountId, COUNT(1) FROM JobPortal.ProfileSkill AS ps JOIN @Skill AS s ON s.Id = ps.SkillId GROUP BY ps.AccountId;
        ELSE IF @NoReach = 0 AND @OKind IS NOT NULL
            INSERT INTO @Set (AccountId, Matched)
            SELECT x.AccountId, 0
            FROM (SELECT a.Id AS AccountId FROM JobPortal.Account AS a WHERE @OKind = 1 AND a.DioceseId = @OId
                  UNION
                  SELECT a.Id FROM JobPortal.Account AS a WHERE @OKind = 2 AND a.VicariateId = @OId
                  UNION
                  SELECT a.Id FROM JobPortal.Account AS a WHERE @OKind = 3 AND a.ParishId = @OId
                  UNION
                  SELECT pp.AccountId FROM JobPortal.fn_PlaceOverlap(@OKind, @OId) AS o
                  JOIN JobPortal.PreferencePlace AS pp ON pp.PlaceKind = o.PlaceKind AND pp.PlaceId = o.PlaceId) AS x;
        ELSE IF @NoReach = 0
            INSERT INTO @Set (AccountId, Matched)
            SELECT p.AccountId, 0 FROM JobPortal.Preference AS p WHERE p.OpenToWork = 1;

        -- the eligibility, the reach and the blocks on that set only; then the keywords and the wanted types
        INSERT INTO @Match (AccountId, Matched, Reach, FirstName, LastName, PlaceName, OpenToWorkSince, ProfileAt, Headline)
        SELECT r.AccountId, s.Matched, r.Reach, r.FirstName, r.LastName, CAST(COALESCE(r.ParishName, r.VicariateName, r.DioceseName, r.OrganizationName) AS nvarchar(250)),
               r.OpenToWorkSince, ISNULL(pf.UpdatedAt, pf.CreatedAt), pf.Headline
        FROM @Set AS s
        JOIN JobPortal.fn_TalentReach(@AccountId, @PlaceKind, @PlaceId) AS r ON r.AccountId = s.AccountId
        LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = r.AccountId
        WHERE (@Like IS NULL
               OR UPPER(r.FirstName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
               OR UPPER(r.LastName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
               OR UPPER(pf.Headline) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
          AND (@HasEt = 0
               OR NOT EXISTS (SELECT 1 FROM JobPortal.PreferenceEmploymentType AS e WHERE e.AccountId = r.AccountId)
               OR EXISTS (SELECT 1 FROM JobPortal.PreferenceEmploymentType AS e JOIN @Et AS x ON x.Id = e.EmploymentTypeId WHERE e.AccountId = r.AccountId))
          AND (@HasWt = 0
               OR NOT EXISTS (SELECT 1 FROM JobPortal.PreferenceWorkplaceType AS w WHERE w.AccountId = r.AccountId)
               OR EXISTS (SELECT 1 FROM JobPortal.PreferenceWorkplaceType AS w JOIN @Wt AS x ON x.Id = w.WorkplaceTypeId WHERE w.AccountId = r.AccountId));

        INSERT INTO @Page (AccountId)
        SELECT m.AccountId FROM @Match AS m
        ORDER BY CASE WHEN @SortBy = '3' THEN m.FirstName END, CASE WHEN @SortBy = '3' THEN m.LastName END,
                 CASE WHEN @SortBy = '2' THEN m.ProfileAt END DESC,
                 CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN m.Matched END DESC,
                 CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN m.OpenToWorkSince END DESC,
                 m.AccountId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT m.AccountId AS Id, m.FirstName, m.LastName, m.Headline, m.PlaceName, CAST(m.Reach AS int) AS Reach, m.Matched AS MatchedSkills,
               ISNULL(vb.N, 0) AS VerifiedCount, m.ProfileAt AS ProfileUpdatedAt, ic.N AS InvitedCount
        FROM @Page AS p
        JOIN @Match AS m ON m.AccountId = p.AccountId
        OUTER APPLY (SELECT COUNT(1) AS N FROM JobPortal.fn_AccountBadge(m.AccountId) AS b
                     JOIN JobPortal.ProfileBadge AS pb ON pb.AccountId = m.AccountId AND pb.Kind = b.Kind AND pb.SourceId = b.SourceId AND pb.IsShown = 1
                     WHERE EXISTS (SELECT 1 FROM JobPortal.ProfileBadge AS sb WHERE sb.AccountId = m.AccountId AND sb.IsShown = 1)) AS vb
        OUTER APPLY (SELECT COUNT(1) AS N FROM JobPortal.Invitation AS i
                     WHERE i.SeekerAccountId = m.AccountId AND i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND i.Status = 1) AS ic
        ORDER BY p.RowNo;

        SELECT x.AccountId, x.Name
        FROM (SELECT ps.AccountId, k.Name, ROW_NUMBER() OVER (PARTITION BY ps.AccountId ORDER BY CASE WHEN sk.Id IS NULL THEN 1 ELSE 0 END, ps.SortOrder) AS RowNo
              FROM @Page AS p
              JOIN JobPortal.ProfileSkill AS ps ON ps.AccountId = p.AccountId
              JOIN JobPortal.Skill AS k ON k.Id = ps.SkillId
              LEFT JOIN @Skill AS sk ON sk.Id = ps.SkillId) AS x
        WHERE x.RowNo <= 5
        ORDER BY x.AccountId, x.RowNo;

        SELECT e.AccountId, t.Name
        FROM @Page AS p JOIN JobPortal.PreferenceEmploymentType AS e ON e.AccountId = p.AccountId JOIN JobPortal.EmploymentType AS t ON t.Id = e.EmploymentTypeId
        ORDER BY e.AccountId, t.SortOrder;

        SELECT w.AccountId, t.Name
        FROM @Page AS p JOIN JobPortal.PreferenceWorkplaceType AS w ON w.AccountId = p.AccountId JOIN JobPortal.WorkplaceType AS t ON t.Id = w.WorkplaceTypeId
        ORDER BY w.AccountId, t.SortOrder;

        SELECT COUNT(1) AS TotalCount FROM @Match;
    END
    ELSE IF @ActionId = 3        -- one profile: the reach check, the cap and the record under the poster's row lock, then the profile
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = ac.Id FROM JobPortal.Account AS ac WITH (UPDLOCK, HOLDLOCK) WHERE ac.Id = @AccountId;
            SELECT @Reach = r.Reach FROM JobPortal.fn_TalentReach(@AccountId, NULL, NULL) AS r WHERE r.AccountId = @Id;
            SELECT @Seen = v.LastViewedAt FROM JobPortal.TalentView AS v WHERE v.PosterAccountId = @AccountId AND v.SeekerAccountId = @Id;

            SET @Refusal =
                CASE WHEN @Reach IS NULL THEN -1
                     WHEN (@Seen IS NULL OR @Seen <= DATEADD(HOUR, -@ViewWindowHours, @Now))
                          AND (SELECT COUNT(1) FROM JobPortal.TalentView AS v
                               WHERE v.PosterAccountId = @AccountId AND v.LastViewedAt > DATEADD(HOUR, -@ViewWindowHours, @Now)) >= @ViewsMax THEN -10
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT @Refusal AS Result;
                RETURN;
            END

            IF @Seen IS NULL
                INSERT INTO JobPortal.TalentView (PosterAccountId, SeekerAccountId, FirstViewedAt, LastViewedAt, ViewCount) VALUES (@AccountId, @Id, @Now, @Now, 1);
            ELSE
                UPDATE JobPortal.TalentView SET LastViewedAt = @Now, ViewCount = ViewCount + 1 WHERE PosterAccountId = @AccountId AND SeekerAccountId = @Id;

            -- the bounded clean-up of the poster's own old rows (D7-9)
            DELETE v
            FROM (SELECT TOP (@ViewCleanupBatch) t.PosterAccountId, t.SeekerAccountId FROM JobPortal.TalentView AS t
                  WHERE t.PosterAccountId = @AccountId AND t.LastViewedAt < DATEADD(DAY, -@ViewRetentionDays, @Now)) AS o
            JOIN JobPortal.TalentView AS v ON v.PosterAccountId = o.PosterAccountId AND v.SeekerAccountId = o.SeekerAccountId;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;

        -- the copy of the 723 snapshot SELECT without Email (the same keys otherwise; the badges the person chose to show only)
        SELECT c.AccountId AS Id, CAST(@Reach AS int) AS Reach, ISNULL(pf.UpdatedAt, pf.CreatedAt) AS ProfileUpdatedAt,
               (SELECT c.FirstName, c.LastName, c.DioceseName, c.VicariateName, c.ParishName, c.OrganizationName, p.Headline, p.About,
                       (SELECT e.Title, e.Organization, e.Location, CONVERT(char(10), e.StartMonth, 23) AS StartMonth, CONVERT(char(10), e.EndMonth, 23) AS EndMonth, e.Description
                        FROM JobPortal.ProfileExperience AS e WHERE e.AccountId = c.AccountId ORDER BY e.SortOrder FOR JSON PATH) AS Experiences,
                       (SELECT ed.School, ed.Qualification, ed.Field, l.Name AS EducationLevel, CAST(ed.StartYear AS int) AS StartYear, CAST(ed.EndYear AS int) AS EndYear
                        FROM JobPortal.ProfileEducation AS ed LEFT JOIN JobPortal.EducationLevel AS l ON l.Id = ed.EducationLevelId
                        WHERE ed.AccountId = c.AccountId ORDER BY ed.SortOrder FOR JSON PATH) AS Education,
                       (SELECT ce.Name, ce.Issuer, CONVERT(char(10), ce.IssuedMonth, 23) AS IssuedMonth, CONVERT(char(10), ce.ExpiresMonth, 23) AS ExpiresMonth, ce.Link, ce.Description
                        FROM JobPortal.ProfileCertification AS ce WHERE ce.AccountId = c.AccountId ORDER BY ce.SortOrder FOR JSON PATH) AS Certifications,
                       (SELECT k.Name FROM JobPortal.ProfileSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId WHERE s.AccountId = c.AccountId ORDER BY s.SortOrder FOR JSON PATH) AS Skills,
                       (SELECT pl.Name, ll.Name AS Level FROM JobPortal.ProfileLanguage AS pl JOIN JobPortal.LanguageLevel AS ll ON ll.Id = pl.LevelId
                        WHERE pl.AccountId = c.AccountId ORDER BY pl.SortOrder FOR JSON PATH) AS Languages,
                       (SELECT CAST(b.Kind AS int) AS Kind, b.Label FROM JobPortal.fn_AccountBadge(c.AccountId) AS b
                        JOIN JobPortal.ProfileBadge AS pb ON pb.AccountId = c.AccountId AND pb.Kind = b.Kind AND pb.SourceId = b.SourceId AND pb.IsShown = 1
                        ORDER BY b.Kind, b.Label FOR JSON PATH) AS Badges
                FROM JobPortal.fn_AccountCurrent() AS c
                LEFT JOIN JobPortal.Profile AS p ON p.AccountId = c.AccountId
                WHERE c.AccountId = @Id
                FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES) AS Profile
        FROM JobPortal.fn_AccountCurrent() AS c
        LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = c.AccountId
        WHERE c.AccountId = @Id;

        SELECT t.Name FROM JobPortal.PreferenceEmploymentType AS e JOIN JobPortal.EmploymentType AS t ON t.Id = e.EmploymentTypeId WHERE e.AccountId = @Id ORDER BY t.SortOrder;
        SELECT t.Name FROM JobPortal.PreferenceWorkplaceType AS w JOIN JobPortal.WorkplaceType AS t ON t.Id = w.WorkplaceTypeId WHERE w.AccountId = @Id ORDER BY t.SortOrder;

        SELECT CAST(pp.PlaceKind AS int) AS Kind,
               CAST(CASE pp.PlaceKind WHEN 1 THEN d.Name WHEN 2 THEN v.Name ELSE p.Name END AS nvarchar(250)) AS Name,
               CAST(CASE pp.PlaceKind WHEN 2 THEN vd.Name WHEN 3 THEN NULLIF(CONCAT_WS(N', ', pv.Name, vd.Name), N'') END AS nvarchar(500)) AS ParentName
        FROM JobPortal.PreferencePlace AS pp
        LEFT JOIN dbo.Diocese AS d ON pp.PlaceKind = 1 AND d.Id = pp.PlaceId
        LEFT JOIN dbo.Vicariate AS v ON pp.PlaceKind = 2 AND v.Id = pp.PlaceId
        LEFT JOIN dbo.Parish AS p ON pp.PlaceKind = 3 AND p.Id = pp.PlaceId
        LEFT JOIN dbo.Vicariate AS pv ON pv.Id = p.VicariateId
        LEFT JOIN dbo.Diocese AS vd ON vd.Id = COALESCE(v.DioceseId, p.DioceseId)
        WHERE pp.AccountId = @Id
        ORDER BY pp.PlaceKind, Name, pp.PlaceId;

        -- the unit's invitations to the person, with the shown status (D7-6, D7-12)
        SELECT i.Id, i.JobId, j.Title AS JobTitle,
               CASE WHEN i.Status = 3 THEN 4
                    WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = i.JobId AND a.AccountId = i.SeekerAccountId)
                      OR EXISTS (SELECT 1 FROM JobPortal.ExternalApply AS x WHERE x.AccountId = i.SeekerAccountId AND x.JobId = i.JobId AND x.AppliedAt IS NOT NULL) THEN 2
                    WHEN i.Status = 2 THEN 3
                    WHEN j.Status = 2 AND j.IsDeleted = 0 AND j.PublishAt <= @Now AND j.ClosingDate >= CAST(DATEADD(HOUR, -12, @Now) AS date) THEN 1
                    ELSE 5 END AS Status,
               i.SentAt
        FROM JobPortal.Invitation AS i
        JOIN JobPortal.Job AS j ON j.Id = i.JobId
        WHERE i.SeekerAccountId = @Id AND i.UnitKind = @UnitKind AND i.UnitId = @UnitId
        ORDER BY i.SentAt DESC, i.Id DESC;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_TalentSearch_Manage: unknown @ActionId.', 1;
END
GO
