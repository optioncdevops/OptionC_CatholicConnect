-- 759_JobPortal_TalentSearch_LiveCount.sql
-- Job Portal, phase JP7 Talent Search (2026-12-07, .claude/phases/JobPortal/phase-7-talent-search/PHASE.md D7-1, D7-4, D7-8, D7-9; security review of the speed
-- pass). 751 and 753 to 758 are applied and not edited.
--
-- Why (High): 758 counted the total, and the page past the end, from the stored flags of JobPortal.TalentPool and checked only the page's rows live, so a total
-- of 1 with no row told the poster that a hidden person (a minor still flagged adult, a removed or locked source user, an archived member) was in reach.
--   JobPortal.usp_TalentSearch_Manage  re-created from 758; parameters as 758 plus @SearchMaxRows; ActionIds 1 to 3 and result sets unchanged:
--     2  every candidate of fn_TalentPoolReach is joined to fn_TalentAccount() (the live rule) inside the statement that filters, counts (COUNT(1) OVER ()),
--        sorts and pages, and in the count of a page past the end: no row and no total includes anyone the live rule drops. The pool only narrows the
--        candidates; the reach rule, the blocks, the place check and the parish poster's live parish are those of 758. New refusal -13: a page that would
--        reach past @SearchMaxRows (1,000) rows of a search (PageNumber x PageSize), the scraping guard.
--     3  the 200-a-day cap is checked before the reach, so once it is reached every id answers -10.
-- Result codes: those of 751 and -13 (TalentStatus.PageTooFar). Figures: TEST.md Q1 to Q4 (db-plan-751-talent-search.sql). Check: db-test-750 (M4),
-- db-test-751 (S2b, S3c), db-test-757. Depends on: 757, 758. Safe to run more than once. Run with sqlcmd -C -I -b.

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
    @ViewCleanupBatch   int           = 50,         -- InvitationLimits.ProfileViewCleanupBatch
    @SearchMaxRows      int           = 1000        -- InvitationLimits.SearchMaxRows: the deepest row a search page may reach (759)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @OwnParish int, @OwnDiocese int, @OwnVicariate int, @Bad bit = 0,
            @Like nvarchar(320), @Total int, @HasSkills bit = 0, @HasEt bit = 0, @HasWt bit = 0, @Reach tinyint, @Locked int, @Seen datetime2, @Refusal int,
            @ListMaxLength int = 200,             -- characters of an id list: far above 6 ids
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Skill TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @Et TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @Wt TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @Set TABLE (AccountId int NOT NULL PRIMARY KEY, Matched int NOT NULL);
    DECLARE @NoType TABLE (AccountId int NOT NULL PRIMARY KEY);
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, AccountId int NOT NULL, Matched int NOT NULL, Reach tinyint NOT NULL, Total int NOT NULL);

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

        -- (759) the scraping guard: a page may not reach past the first @SearchMaxRows rows of a search (narrow it with a filter instead)
        IF CAST(@PageNumber AS bigint) * @PageSize > @SearchMaxRows
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        SELECT 1 AS Result;
        SET @HasSkills = CASE WHEN EXISTS (SELECT 1 FROM @Skill) THEN 1 ELSE 0 END;
        SET @HasEt = CASE WHEN EXISTS (SELECT 1 FROM @Et) THEN 1 ELSE 0 END;
        SET @HasWt = CASE WHEN EXISTS (SELECT 1 FROM @Wt) THEN 1 ELSE 0 END;
        SET @Search = NULLIF(TRIM(@Ws FROM @Search), N'');
        SET @Like = CASE WHEN @Search IS NOT NULL THEN UPPER(N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%') END;

        -- (753) the skills set, when skills are chosen (IX_ProfileSkill_SkillId, with the count of matched skills)
        IF @HasSkills = 1
            INSERT INTO @Set (AccountId, Matched)
            SELECT ps.AccountId, COUNT(1) FROM JobPortal.ProfileSkill AS ps JOIN @Skill AS s ON s.Id = ps.SkillId GROUP BY ps.AccountId;

        -- (755) the wanted types as one set: the people who chose types and none of the chosen ones are left out (a person with no type preference matches)
        IF @HasEt = 1
            INSERT INTO @NoType (AccountId)
            SELECT e.AccountId FROM JobPortal.PreferenceEmploymentType AS e LEFT JOIN @Et AS x ON x.Id = e.EmploymentTypeId GROUP BY e.AccountId HAVING COUNT(x.Id) = 0;
        IF @HasWt = 1
            INSERT INTO @NoType (AccountId)
            SELECT w.AccountId FROM JobPortal.PreferenceWorkplaceType AS w LEFT JOIN @Wt AS x ON x.Id = w.WorkplaceTypeId
            GROUP BY w.AccountId HAVING COUNT(x.Id) = 0 AND NOT EXISTS (SELECT 1 FROM @NoType AS n WHERE n.AccountId = w.AccountId);

        -- (759) every candidate of the pool reach is joined to the live rule (fn_TalentAccount: the current account, Open to Work, adult by the parish birth
        -- date now) before it is counted, sorted or shown: no row and no total includes anyone the live rule drops (the pool only narrows the candidates).
        -- (756) the reach, the keywords and the types, the sort, the page and the total in one statement (the total is COUNT(1) OVER () of the matches, so no
        -- set of every match is written), by one of three statements so that each keeps the plan of its shape: with skills, the skills set drives; with a
        -- place (the filter, or the diocese of a Parish Poster), fn_TalentPoolReach (758) builds its candidates from the place indexes; else every live home and Place
        -- I Would Work (the worst case). The place names are read for the page only.
        IF @HasSkills = 1
            INSERT INTO @Page (AccountId, Matched, Reach, Total)
            SELECT x.AccountId, x.Matched, x.Reach, x.Total
            FROM (SELECT r.AccountId, s.Matched AS Matched, r.Reach, r.FirstName, r.LastName, r.OpenToWorkSince, ISNULL(pf.UpdatedAt, pf.CreatedAt) AS ProfileAt,
                         COUNT(1) OVER () AS Total
                  FROM @Set AS s
                  JOIN JobPortal.fn_TalentPoolReach(@AccountId, @PlaceKind, @PlaceId) AS r ON r.AccountId = s.AccountId
                  JOIN JobPortal.fn_TalentAccount() AS live ON live.AccountId = r.AccountId
                  LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = r.AccountId
                  WHERE (@Like IS NULL
                         OR UPPER(r.FirstName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                         OR UPPER(r.LastName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                         OR UPPER(pf.Headline) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
                    AND NOT EXISTS (SELECT 1 FROM @NoType AS n WHERE n.AccountId = r.AccountId)) AS x
            ORDER BY CASE WHEN @SortBy = '3' THEN x.FirstName END, CASE WHEN @SortBy = '3' THEN x.LastName END,
                     CASE WHEN @SortBy = '2' THEN x.ProfileAt END DESC,
                     CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN x.Matched END DESC,
                     CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN x.OpenToWorkSince END DESC,
                     x.AccountId DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE IF @PlaceKind IS NOT NULL OR @UnitKind = 2
            INSERT INTO @Page (AccountId, Matched, Reach, Total)
            SELECT x.AccountId, x.Matched, x.Reach, x.Total
            FROM (SELECT r.AccountId, 0 AS Matched, r.Reach, r.FirstName, r.LastName, r.OpenToWorkSince, ISNULL(pf.UpdatedAt, pf.CreatedAt) AS ProfileAt,
                         COUNT(1) OVER () AS Total
                  FROM JobPortal.fn_TalentPoolReach(@AccountId, @PlaceKind, @PlaceId) AS r
                  JOIN JobPortal.fn_TalentAccount() AS live ON live.AccountId = r.AccountId
                  LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = r.AccountId
                  WHERE (@Like IS NULL
                         OR UPPER(r.FirstName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                         OR UPPER(r.LastName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                         OR UPPER(pf.Headline) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
                    AND NOT EXISTS (SELECT 1 FROM @NoType AS n WHERE n.AccountId = r.AccountId)) AS x
            ORDER BY CASE WHEN @SortBy = '3' THEN x.FirstName END, CASE WHEN @SortBy = '3' THEN x.LastName END,
                     CASE WHEN @SortBy = '2' THEN x.ProfileAt END DESC,
                     CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN x.Matched END DESC,
                     CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN x.OpenToWorkSince END DESC,
                     x.AccountId DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE
            INSERT INTO @Page (AccountId, Matched, Reach, Total)
            SELECT x.AccountId, x.Matched, x.Reach, x.Total
            FROM (SELECT r.AccountId, 0 AS Matched, r.Reach, r.FirstName, r.LastName, r.OpenToWorkSince, ISNULL(pf.UpdatedAt, pf.CreatedAt) AS ProfileAt,
                         COUNT(1) OVER () AS Total
                  FROM JobPortal.fn_TalentPoolReach(@AccountId, NULL, NULL) AS r
                  JOIN JobPortal.fn_TalentAccount() AS live ON live.AccountId = r.AccountId
                  LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = r.AccountId
                  WHERE (@Like IS NULL
                         OR UPPER(r.FirstName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                         OR UPPER(r.LastName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                         OR UPPER(pf.Headline) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
                    AND NOT EXISTS (SELECT 1 FROM @NoType AS n WHERE n.AccountId = r.AccountId)) AS x
            ORDER BY CASE WHEN @SortBy = '3' THEN x.FirstName END, CASE WHEN @SortBy = '3' THEN x.LastName END,
                     CASE WHEN @SortBy = '2' THEN x.ProfileAt END DESC,
                     CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN x.Matched END DESC,
                     CASE WHEN ISNULL(@SortBy, '1') NOT IN ('2', '3') THEN x.OpenToWorkSince END DESC,
                     x.AccountId DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        -- the total: from the page, or, for a page past the end, counted again (rare: the page numbers come from the total)
        SET @Total = (SELECT MAX(p.Total) FROM @Page AS p);

        IF @Total IS NULL AND @PageNumber > 1
        BEGIN
            IF @HasSkills = 1
                SET @Total = (SELECT COUNT(1) FROM @Set AS s JOIN JobPortal.fn_TalentPoolReach(@AccountId, @PlaceKind, @PlaceId) AS r ON r.AccountId = s.AccountId
                              JOIN JobPortal.fn_TalentAccount() AS live ON live.AccountId = r.AccountId
                              LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = r.AccountId
                              WHERE (@Like IS NULL OR UPPER(r.FirstName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                                     OR UPPER(r.LastName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                                     OR UPPER(pf.Headline) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
                                AND NOT EXISTS (SELECT 1 FROM @NoType AS n WHERE n.AccountId = r.AccountId));
            ELSE
                SET @Total = (SELECT COUNT(1) FROM JobPortal.fn_TalentPoolReach(@AccountId, @PlaceKind, @PlaceId) AS r
                              JOIN JobPortal.fn_TalentAccount() AS live ON live.AccountId = r.AccountId
                              LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = r.AccountId
                              WHERE (@Like IS NULL OR UPPER(r.FirstName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                                     OR UPPER(r.LastName) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2
                                     OR UPPER(pf.Headline) COLLATE Latin1_General_BIN2 LIKE @Like COLLATE Latin1_General_BIN2)
                                AND NOT EXISTS (SELECT 1 FROM @NoType AS n WHERE n.AccountId = r.AccountId));
        END

        -- (754) the place name of the page's people only; VerifiedCount counts the badges the person chose to show (ProfileBadge.IsShown, each checked
        -- against fn_AccountBadge when it was saved, 704): the live check of fn_AccountBadge costs about 90 ms a person, so it runs on the profile (3) only
        SELECT p.AccountId AS Id, a.FirstName, a.LastName, pf.Headline,
               CAST(COALESCE(pa.Name, v.Name, d.Name, a.OrganizationName) AS nvarchar(250)) AS PlaceName, CAST(p.Reach AS int) AS Reach, p.Matched AS MatchedSkills,
               vb.N AS VerifiedCount, ISNULL(pf.UpdatedAt, pf.CreatedAt) AS ProfileUpdatedAt, ic.N AS InvitedCount
        FROM @Page AS p
        JOIN JobPortal.Account AS a ON a.Id = p.AccountId
        LEFT JOIN JobPortal.Profile AS pf ON pf.AccountId = p.AccountId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = a.ParishId
        LEFT JOIN dbo.Vicariate AS v ON v.Id = a.VicariateId
        LEFT JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
        OUTER APPLY (SELECT COUNT(1) AS N FROM JobPortal.ProfileBadge AS pb WHERE pb.AccountId = p.AccountId AND pb.IsShown = 1) AS vb
        OUTER APPLY (SELECT COUNT(1) AS N FROM JobPortal.Invitation AS i
                     WHERE i.SeekerAccountId = p.AccountId AND i.UnitKind = @UnitKind AND i.UnitId = @UnitId AND i.Status = 1) AS ic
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

        SELECT ISNULL(@Total, 0) AS TotalCount;
    END
    ELSE IF @ActionId = 3        -- one profile: the reach check, the cap and the record under the poster's row lock, then the profile
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = ac.Id FROM JobPortal.Account AS ac WITH (UPDLOCK, HOLDLOCK) WHERE ac.Id = @AccountId;
            SELECT @Reach = r.Reach FROM JobPortal.fn_TalentReach(@AccountId, NULL, NULL) AS r WHERE r.AccountId = @Id;
            SELECT @Seen = v.LastViewedAt FROM JobPortal.TalentView AS v WHERE v.PosterAccountId = @AccountId AND v.SeekerAccountId = @Id;

            -- (759) the cap first: once it is reached every id answers -10 (429), so the answer tells nothing about who is in reach
            SET @Refusal =
                CASE WHEN (@Seen IS NULL OR @Seen <= DATEADD(HOUR, -@ViewWindowHours, @Now))
                          AND (SELECT COUNT(1) FROM JobPortal.TalentView AS v
                               WHERE v.PosterAccountId = @AccountId AND v.LastViewedAt > DATEADD(HOUR, -@ViewWindowHours, @Now)) >= @ViewsMax THEN -10
                     WHEN @Reach IS NULL THEN -1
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
