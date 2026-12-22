-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 011: the functions of the Job Portal (all but the account functions of 005).
-- Runs on: CFRSaaSApps. Depends on: 005, 008, 009. Phase: JP11 steps C2, C3, C4.
-- The bodies of optionccom_parish.JobPortal (latest versions), with the CFR places of 008, and these rule changes:
--   fn_PlaceOverlap, fn_AudiencePlaceAllowed, fn_VisibleJob: places 1 diocese, 3 parish, 4 school (no deanery); a Diocese Poster
--     may choose any live place, a Parish Poster Everyone, its diocese or its parish, a School Poster Everyone, its diocese, its
--     parish or its school. A seeker sees a job for Everyone or for the diocese, parish or school of the account (decision of
--     2026-12-18: the hierarchy decides who sees a job, not the purchase).
--   fn_AudienceGroupAllowed: role groups only (GroupId 0).
--   fn_PosterHiringUnit: the poster's own place only (no sponsored institutions).
--   fn_TalentAccount, fn_TalentReach, fn_TalentPoolReach: the CFR birth date; the school place; a Diocese Poster reaches every
--     listed person when no place is chosen.
--   fn_AccountBadge: one badge per audience group of the person at each of their places ("School Staff at ...").
-- In dependency order; CREATE OR ALTER.
-- =====================================================================================================================
SET NOCOUNT ON;

IF OBJECT_ID(N'JobPortal.Account', N'U') IS NULL OR OBJECT_ID(N'JobPortal.JobCategory', N'U') IS NULL
    THROW 50001, N'Run scripts 001 to 008 first.', 1;
GO

-- the places that overlap one place: itself, the places that contain it, and the live places inside it (JP11: 1 diocese, 3 parish, 4 school;
-- a school is inside its parish when it has one, and inside its diocese)
CREATE OR ALTER FUNCTION JobPortal.fn_PlaceOverlap(@PlaceKind tinyint, @PlaceId int)
RETURNS TABLE
AS
RETURN
(
    SELECT @PlaceKind AS PlaceKind, @PlaceId AS PlaceId
    UNION ALL        -- a parish: its diocese
    SELECT CAST(1 AS tinyint), p.DioceseId FROM JobPortal.PlaceParish AS p WHERE @PlaceKind = 3 AND p.Id = @PlaceId
    UNION ALL        -- a school: its diocese
    SELECT CAST(1 AS tinyint), s.DioceseId FROM JobPortal.PlaceSchool AS s WHERE @PlaceKind = 4 AND s.Id = @PlaceId AND s.DioceseId IS NOT NULL
    UNION ALL        -- a school: its parish
    SELECT CAST(3 AS tinyint), s.ParishId FROM JobPortal.PlaceSchool AS s WHERE @PlaceKind = 4 AND s.Id = @PlaceId AND s.ParishId IS NOT NULL
    UNION ALL        -- a diocese: its parishes
    SELECT CAST(3 AS tinyint), p.Id FROM JobPortal.PlaceParish AS p WHERE @PlaceKind = 1 AND p.DioceseId = @PlaceId AND p.IsDeleted = 0
    UNION ALL        -- a diocese: its schools
    SELECT CAST(4 AS tinyint), s.Id FROM JobPortal.PlaceSchool AS s WHERE @PlaceKind = 1 AND s.DioceseId = @PlaceId AND s.IsDeleted = 0
    UNION ALL        -- a parish: its schools
    SELECT CAST(4 AS tinyint), s.Id FROM JobPortal.PlaceSchool AS s WHERE @PlaceKind = 3 AND s.ParishId = @PlaceId AND s.IsDeleted = 0
);
GO

-- a place this poster unit may choose for an audience, and live: one row when allowed (the single rule of save, publish, reopen and duplicate).
-- JP11: a Diocese Poster (unit 1) may choose any live place; a Parish Poster (unit 2) Everyone, its diocese or its parish; a School Poster
-- (unit 3) Everyone, its diocese, its parish or its school. Place kinds 0 Everyone, 1 diocese, 3 parish, 4 school (2, the deanery, is retired).
CREATE OR ALTER FUNCTION JobPortal.fn_AudiencePlaceAllowed(@UnitKind tinyint, @UnitId int, @PlaceKind tinyint, @PlaceId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(1 AS bit) AS IsAllowed
    WHERE @UnitKind = 1
          -- a Parish Poster: its parish must be live; then the pair (kind, id) must be one of its own three (NULL ids match nothing)
       OR (@UnitKind = 2 AND EXISTS (SELECT 1
                                     FROM JobPortal.PlaceParish AS own
                                     CROSS APPLY (VALUES (CAST(0 AS tinyint), 0), (CAST(1 AS tinyint), own.DioceseId), (CAST(3 AS tinyint), own.Id)) AS o (PlaceKind, PlaceId)
                                     WHERE own.Id = @UnitId AND own.IsDeleted = 0 AND o.PlaceKind = @PlaceKind AND o.PlaceId = @PlaceId))
          -- a School Poster: its school must be live; then one of its own four
       OR (@UnitKind = 3 AND EXISTS (SELECT 1
                                     FROM JobPortal.PlaceSchool AS own
                                     CROSS APPLY (VALUES (CAST(0 AS tinyint), 0), (CAST(1 AS tinyint), own.DioceseId), (CAST(3 AS tinyint), own.ParishId),
                                                         (CAST(4 AS tinyint), own.Id)) AS o (PlaceKind, PlaceId)
                                     WHERE own.Id = @UnitId AND own.IsDeleted = 0 AND o.PlaceKind = @PlaceKind AND o.PlaceId = @PlaceId))
    INTERSECT
    SELECT CAST(1 AS bit)
    WHERE (@PlaceKind = 0 AND @PlaceId = 0)
       OR (@PlaceKind = 1 AND EXISTS (SELECT 1 FROM JobPortal.PlaceDiocese AS d WHERE d.Id = @PlaceId AND d.IsDeleted = 0))
       OR (@PlaceKind = 3 AND EXISTS (SELECT 1 FROM JobPortal.PlaceParish AS p JOIN JobPortal.PlaceDiocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
                                      WHERE p.Id = @PlaceId AND p.IsDeleted = 0 AND (p.MainParishId IS NULL OR (@UnitKind = 2 AND p.Id = @UnitId))))
       OR (@PlaceKind = 4 AND EXISTS (SELECT 1 FROM JobPortal.PlaceSchool AS s
                                      WHERE s.Id = @PlaceId AND s.IsDeleted = 0
                                        AND NOT EXISTS (SELECT 1 FROM JobPortal.PlaceDiocese AS d WHERE d.Id = s.DioceseId AND d.IsDeleted = 1)))
);
GO

-- a group this poster unit may choose for an audience, now: one row when allowed (the single rule of save, publish, reopen and duplicate, D8-4).
-- JP11: role groups only (AudienceGroupKind, GroupId always 0); a poster unit only (a Parish or School Poster only while its place is live).
CREATE OR ALTER FUNCTION JobPortal.fn_AudienceGroupAllowed(@UnitKind tinyint, @UnitId int, @GroupKind tinyint, @GroupId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(1 AS bit) AS IsAllowed
    FROM JobPortal.AudienceGroupKind AS k
    WHERE k.Id = @GroupKind AND k.IsActive = 1 AND @GroupId = 0
      AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, 0, 0))
);
GO

-- the hiring unit a poster may name on a job: its own diocese, parish or school (JP11: the sponsored institutions of the parish database, hiring
-- kind 4, are gone; CFR has no institution list). The city and state of the place give the default location.
CREATE OR ALTER FUNCTION JobPortal.fn_PosterHiringUnit(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT u.UnitKind AS HiringKind, u.UnitId AS HiringId, ISNULL(u.UnitName, N'') AS HiringName,
           CAST(NULLIF(CONCAT_WS(N', ', NULLIF(COALESCE(d.City, p.City, s.City), N''), NULLIF(COALESCE(st.Name, s.StateName), N'')), N'') AS nvarchar(200)) AS DefaultLocation,
           CAST(0 AS tinyint) AS SortGroup
    FROM JobPortal.fn_PosterUnit(@AccountId) AS u
    LEFT JOIN JobPortal.PlaceDiocese AS d ON u.UnitKind = 1 AND d.Id = u.UnitId
    LEFT JOIN JobPortal.PlaceParish AS p ON u.UnitKind = 2 AND p.Id = u.UnitId
    LEFT JOIN JobPortal.PlaceSchool AS s ON u.UnitKind = 3 AND s.Id = u.UnitId
    LEFT JOIN JobPortal.PlaceState AS st ON st.Id = COALESCE(d.StateId, p.StateId)
);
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
           CAST(CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Application AS a WHERE a.JobId = j.Id AND a.AccountId = @AccountId) THEN 1 ELSE 0 END AS bit) AS HasApplied
    FROM JobPortal.Job AS j
    JOIN JobPortal.JobCategory AS c ON c.Id = j.CategoryId
    JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
    JOIN JobPortal.WorkplaceType AS wt ON wt.Id = j.WorkplaceTypeId
);
GO

-- the questions of a JSON question set: Position 0, 1, 2 ... (array order); a set that is not a JSON array reads as empty (fn_FormQuestionsInvalid refuses it);
-- texts trimmed of tab, line feed, carriage return and space (695: the same characters the API trims)
CREATE OR ALTER FUNCTION JobPortal.fn_FormQuestion(@Questions nvarchar(max))
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(j.[key] AS int) AS Position,
           CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit) AS IsObject,
           q.IdText,
           TRY_CONVERT(int, q.IdText) AS Id,
           TRY_CONVERT(int, q.KindText) AS Kind,
           TRIM(NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ' FROM q.Text) AS Text,
           NULLIF(TRIM(NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ' FROM q.HelpText), N'') AS HelpText,
           ISNULL(TRY_CONVERT(bit, q.IsRequiredText), 0) AS IsRequired,
           q.Options,
           q.OptionsText
    FROM OPENJSON(CASE WHEN ISJSON(@Questions) = 1 AND LEFT(LTRIM(@Questions), 1) = N'[' THEN @Questions ELSE N'[]' END) AS j
    OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END)
        WITH (IdText nvarchar(max) N'$.Id', KindText nvarchar(max) N'$.Kind', Text nvarchar(max) N'$.Text', HelpText nvarchar(max) N'$.HelpText',
              IsRequiredText nvarchar(max) N'$.IsRequired', Options nvarchar(max) N'$.Options' AS JSON, OptionsText nvarchar(max) N'$.Options') AS q
);
GO

-- the options of a JSON question set: QuestionPosition and Position 0, 1, 2 ...; a Yes / No question's options are "Yes" then "No" whatever was sent
CREATE OR ALTER FUNCTION JobPortal.fn_FormQuestionOption(@Questions nvarchar(max))
RETURNS TABLE
AS
RETURN
(
    SELECT q.Position AS QuestionPosition,
           q.Kind,
           TRY_CAST(o.[key] AS int) AS Position,
           CAST(CASE WHEN o.type = 5 THEN 1 ELSE 0 END AS bit) AS IsObject,
           x.IdText,
           TRY_CONVERT(int, x.IdText) AS Id,
           CASE WHEN q.Kind = 3 THEN CASE WHEN o.[key] = N'0' THEN N'Yes' ELSE N'No' END ELSE TRIM(NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ' FROM x.Text) END AS Text,
           ISNULL(TRY_CONVERT(bit, x.IsScreenOutText), 0) AS IsScreenOut
    FROM JobPortal.fn_FormQuestion(@Questions) AS q
    CROSS APPLY OPENJSON(ISNULL(q.Options, N'[]')) AS o
    OUTER APPLY OPENJSON(CASE WHEN o.type = 5 THEN o.value ELSE N'{}' END)
        WITH (IdText nvarchar(max) N'$.Id', Text nvarchar(max) N'$.Text', IsScreenOutText nvarchar(max) N'$.IsScreenOut') AS x
);
GO

-- one row: Invalid = 1 when the question set breaks a rule (the header lists them)
CREATE OR ALTER FUNCTION JobPortal.fn_FormQuestionsInvalid(@Questions nvarchar(max))
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(CASE
               WHEN ISNULL(ISJSON(@Questions), 0) = 0 OR LEFT(LTRIM(@Questions), 1) <> N'[' THEN 1
               WHEN (SELECT COUNT(1) FROM JobPortal.fn_FormQuestion(@Questions)) > 20 THEN 1
               WHEN EXISTS (SELECT 1 FROM JobPortal.fn_FormQuestion(@Questions) AS q
                            WHERE q.IsObject = 0 OR q.Kind IS NULL OR q.Kind NOT BETWEEN 1 AND 9 OR q.Text IS NULL OR LEN(q.Text) NOT BETWEEN 1 AND 300
                               OR LEN(ISNULL(q.HelpText, N'')) > 500 OR (q.IdText IS NOT NULL AND ISNULL(q.Id, 0) < 1)
                               OR (q.Options IS NULL AND q.OptionsText IS NOT NULL) OR LEFT(q.Options, 1) = N'{') THEN 1
               WHEN EXISTS (SELECT 1 FROM JobPortal.fn_FormQuestion(@Questions) AS q WHERE q.Id IS NOT NULL GROUP BY q.Id HAVING COUNT(1) > 1) THEN 1
               WHEN EXISTS (SELECT 1
                            FROM JobPortal.fn_FormQuestion(@Questions) AS q
                            LEFT JOIN (SELECT o.QuestionPosition, COUNT(1) AS OptionCount, SUM(CASE WHEN o.IsScreenOut = 0 THEN 1 ELSE 0 END) AS KeepCount
                                       FROM JobPortal.fn_FormQuestionOption(@Questions) AS o
                                       GROUP BY o.QuestionPosition) AS c ON c.QuestionPosition = q.Position
                            WHERE (q.Kind NOT IN (3, 4, 5) AND ISNULL(c.OptionCount, 0) > 0)
                               OR (q.Kind = 3 AND ISNULL(c.OptionCount, 0) <> 2)
                               OR (q.Kind IN (4, 5) AND ISNULL(c.OptionCount, 0) NOT BETWEEN 2 AND 20)
                               OR (q.Kind IN (3, 4, 5) AND ISNULL(c.KeepCount, 0) = 0)) THEN 1
               WHEN EXISTS (SELECT 1 FROM JobPortal.fn_FormQuestionOption(@Questions) AS o
                            WHERE o.IsObject = 0 OR (o.IdText IS NOT NULL AND ISNULL(o.Id, 0) < 1)
                               OR (o.Kind IN (4, 5) AND (o.Text IS NULL OR LEN(o.Text) NOT BETWEEN 1 AND 150))) THEN 1
               WHEN EXISTS (SELECT 1 FROM JobPortal.fn_FormQuestionOption(@Questions) AS o WHERE o.Kind IN (4, 5) GROUP BY o.QuestionPosition, o.Text HAVING COUNT(1) > 1) THEN 1
               WHEN EXISTS (SELECT 1 FROM JobPortal.fn_FormQuestionOption(@Questions) AS o WHERE o.Id IS NOT NULL GROUP BY o.Id HAVING COUNT(1) > 1) THEN 1
               ELSE 0
           END AS bit) AS Invalid
);
GO

-- the completeness items of a profile (the 704 SELECT, D3-6)
CREATE OR ALTER FUNCTION JobPortal.fn_ProfileCompleteness(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT c.SortOrder, c.Code, CAST(c.IsDone AS bit) AS IsDone
    FROM (SELECT @AccountId AS AccountId) AS s
    CROSS APPLY (VALUES
        (1, N'headline', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Profile AS p WHERE p.AccountId = s.AccountId AND p.Headline IS NOT NULL) THEN 1 ELSE 0 END),
        (2, N'about', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Profile AS p WHERE p.AccountId = s.AccountId AND p.About IS NOT NULL) THEN 1 ELSE 0 END),
        (3, N'experience', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileExperience AS e WHERE e.AccountId = s.AccountId) THEN 1 ELSE 0 END),
        (4, N'education', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileEducation AS e WHERE e.AccountId = s.AccountId) THEN 1 ELSE 0 END),
        (5, N'skills', CASE WHEN (SELECT COUNT(1) FROM JobPortal.ProfileSkill AS k WHERE k.AccountId = s.AccountId) >= 3 THEN 1 ELSE 0 END),
        (6, N'languages', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileLanguage AS l WHERE l.AccountId = s.AccountId) THEN 1 ELSE 0 END),
        (7, N'resume', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Resume AS r WHERE r.AccountId = s.AccountId) THEN 1 ELSE 0 END),
        (8, N'preferences', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Preference AS p WHERE p.AccountId = s.AccountId) THEN 1 ELSE 0 END)
    ) AS c (SortOrder, Code, IsDone)
    WHERE s.AccountId IS NOT NULL
);
GO

-- the accounts that may be listed in Talent Search (D7-1), with the live minor check (D7-3; JP11: the CFR date of birth)
CREATE OR ALTER FUNCTION JobPortal.fn_TalentAccount()
RETURNS TABLE
AS
RETURN
(
    SELECT a.AccountId, a.FirstName, a.LastName, a.DioceseId, a.DioceseName, a.ParishId, a.ParishName, a.OrganizationId, a.OrganizationName,
           ISNULL(pr.UpdatedAt, pr.CreatedAt) AS OpenToWorkSince
    FROM JobPortal.fn_AccountCurrent() AS a
    JOIN JobPortal.Preference AS pr ON pr.AccountId = a.AccountId AND pr.OpenToWork = 1
    WHERE a.PortalRole = 1
      AND a.IsAdult = 1
      AND NOT EXISTS (SELECT 1 FROM auth.[User] AS u
                      WHERE u.CFRUserId = a.CFRUserId AND u.DateOfBirth > DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date)))
);
GO

-- the listed accounts in reach of the poster's unit (D7-2), candidates first. JP11: places 1 diocese, 3 parish, 4 school. With no place chosen a
-- Parish Poster reaches its diocese and a School Poster its diocese (its school when CFR gives it no diocese); a Diocese Poster reaches every
-- listed account (reach 1) and every Place I Would Work (reach 2).
CREATE OR ALTER FUNCTION JobPortal.fn_TalentReach(@AccountId int, @PlaceKind tinyint, @PlaceId int)
RETURNS TABLE
AS
RETURN
(
    WITH U AS
    (
        SELECT u.UnitKind, u.UnitId,
               CAST(COALESCE(@PlaceKind, CASE u.UnitKind WHEN 2 THEN 1 WHEN 3 THEN CASE WHEN sc.DioceseId IS NOT NULL THEN 1 ELSE 4 END END) AS tinyint) AS OKind,
               COALESCE(@PlaceId, CASE u.UnitKind WHEN 2 THEN own.DioceseId WHEN 3 THEN COALESCE(sc.DioceseId, sc.Id) END) AS OId
        FROM JobPortal.fn_PosterUnit(@AccountId) AS u
        LEFT JOIN JobPortal.PlaceParish AS own ON u.UnitKind = 2 AND own.Id = u.UnitId AND own.IsDeleted = 0
        LEFT JOIN JobPortal.PlaceSchool AS sc ON u.UnitKind = 3 AND sc.Id = u.UnitId AND sc.IsDeleted = 0
        WHERE (u.UnitKind = 1 OR own.Id IS NOT NULL OR sc.Id IS NOT NULL)
          AND (@PlaceKind IS NULL
               OR (@PlaceKind IN (1, 3, 4) AND @PlaceId IS NOT NULL
                   AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(u.UnitKind, u.UnitId, @PlaceKind, @PlaceId))))
    ),
    C AS
    (
        SELECT a.Id AS AccountId, CAST(1 AS tinyint) AS Reach FROM U JOIN JobPortal.Account AS a ON U.OKind = 1 AND a.DioceseId = U.OId
        UNION ALL
        SELECT a.Id, CAST(1 AS tinyint) FROM U JOIN JobPortal.Account AS a ON U.OKind = 3 AND a.ParishId = U.OId
        UNION ALL
        SELECT a.Id, CAST(1 AS tinyint) FROM U JOIN JobPortal.Account AS a ON U.OKind = 4 AND a.OrganizationId = U.OId
        UNION ALL
        SELECT a.Id, CAST(1 AS tinyint) FROM U JOIN JobPortal.Account AS a ON U.OKind IS NULL AND a.IsActive = 1
        UNION ALL
        SELECT pp.AccountId, CAST(2 AS tinyint) FROM U CROSS APPLY JobPortal.fn_PlaceOverlap(U.OKind, U.OId) AS o
        JOIN JobPortal.PreferencePlace AS pp ON pp.PlaceKind = o.PlaceKind AND pp.PlaceId = o.PlaceId
        WHERE U.OKind IS NOT NULL
        UNION ALL
        SELECT pp.AccountId, CAST(2 AS tinyint) FROM U JOIN JobPortal.PreferencePlace AS pp ON U.OKind IS NULL
    ),
    R AS (SELECT c.AccountId, MIN(c.Reach) AS Reach FROM C AS c GROUP BY c.AccountId)
    SELECT t.AccountId, t.FirstName, t.LastName, t.DioceseId, t.DioceseName, t.ParishId, t.ParishName, t.OrganizationId, t.OrganizationName,
           t.OpenToWorkSince, R.Reach
    FROM R
    JOIN JobPortal.fn_TalentAccount() AS t ON t.AccountId = R.AccountId
    WHERE NOT EXISTS (SELECT 1 FROM U JOIN JobPortal.InvitationBlock AS b ON b.UnitKind = U.UnitKind AND b.UnitId = U.UnitId WHERE b.SeekerAccountId = t.AccountId)
);
GO

-- the reach rule of fn_TalentReach over the pool (the candidates of the search; every shown row is checked again live by fn_TalentReach).
-- JP11: places 1 diocese, 3 parish, 4 school, the same defaults as fn_TalentReach.
CREATE OR ALTER FUNCTION JobPortal.fn_TalentPoolReach(@AccountId int, @PlaceKind tinyint, @PlaceId int)
RETURNS TABLE
AS
RETURN
(
    WITH U AS
    (
        SELECT u.UnitKind, u.UnitId,
               CAST(COALESCE(@PlaceKind, CASE u.UnitKind WHEN 2 THEN 1 WHEN 3 THEN CASE WHEN sc.DioceseId IS NOT NULL THEN 1 ELSE 4 END END) AS tinyint) AS OKind,
               COALESCE(@PlaceId, CASE u.UnitKind WHEN 2 THEN own.DioceseId WHEN 3 THEN COALESCE(sc.DioceseId, sc.Id) END) AS OId
        FROM JobPortal.fn_PosterUnit(@AccountId) AS u
        LEFT JOIN JobPortal.PlaceParish AS own ON u.UnitKind = 2 AND own.Id = u.UnitId AND own.IsDeleted = 0
        LEFT JOIN JobPortal.PlaceSchool AS sc ON u.UnitKind = 3 AND sc.Id = u.UnitId AND sc.IsDeleted = 0
        WHERE (u.UnitKind = 1 OR own.Id IS NOT NULL OR sc.Id IS NOT NULL)
          AND (@PlaceKind IS NULL
               OR (@PlaceKind IN (1, 3, 4) AND @PlaceId IS NOT NULL
                   AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(u.UnitKind, u.UnitId, @PlaceKind, @PlaceId))))
    ),
    C AS        -- with a place: the candidates from the pool's home-place indexes and the Places I Would Work that overlap the place
    (
        SELECT p.AccountId, CAST(1 AS tinyint) AS Reach FROM U JOIN JobPortal.TalentPool AS p ON U.OKind = 1 AND p.DioceseId = U.OId AND p.IsSeekerOk = 1 AND p.OpenToWork = 1
        UNION ALL
        SELECT p.AccountId, CAST(1 AS tinyint) FROM U JOIN JobPortal.TalentPool AS p ON U.OKind = 3 AND p.ParishId = U.OId AND p.IsSeekerOk = 1 AND p.OpenToWork = 1
        UNION ALL
        SELECT p.AccountId, CAST(1 AS tinyint) FROM U JOIN JobPortal.TalentPool AS p ON U.OKind = 4 AND p.OrganizationId = U.OId AND p.IsSeekerOk = 1 AND p.OpenToWork = 1
        UNION ALL
        SELECT pp.AccountId, CAST(2 AS tinyint) FROM U CROSS APPLY JobPortal.fn_PlaceOverlap(U.OKind, U.OId) AS o
        JOIN JobPortal.PreferencePlace AS pp ON pp.PlaceKind = o.PlaceKind AND pp.PlaceId = o.PlaceId
        WHERE U.OKind IS NOT NULL
    ),
    R AS (SELECT c.AccountId, MIN(c.Reach) AS Reach FROM C AS c GROUP BY c.AccountId)
    SELECT p.AccountId, p.FirstName, p.LastName, p.OpenToWorkSince, R.Reach
    FROM U
    CROSS JOIN R
    JOIN JobPortal.TalentPool AS p ON p.AccountId = R.AccountId AND p.IsSeekerOk = 1 AND p.OpenToWork = 1
    WHERE U.OKind IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM JobPortal.InvitationBlock AS b WHERE b.SeekerAccountId = p.AccountId AND b.UnitKind = U.UnitKind AND b.UnitId = U.UnitId)
    UNION ALL
    -- no place (a Diocese Poster): every listed account; a home place first (reach 1), else only a Place I Would Work (reach 2)
    SELECT p.AccountId, p.FirstName, p.LastName, p.OpenToWorkSince,
           CAST(CASE WHEN p.DioceseId IS NOT NULL OR p.ParishId IS NOT NULL OR p.OrganizationId IS NOT NULL THEN 1 ELSE 2 END AS tinyint)
    FROM U
    CROSS JOIN JobPortal.TalentPool AS p
    WHERE U.OKind IS NULL AND p.IsSeekerOk = 1 AND p.OpenToWork = 1
      AND NOT EXISTS (SELECT 1 FROM JobPortal.InvitationBlock AS b WHERE b.SeekerAccountId = p.AccountId AND b.UnitKind = U.UnitKind AND b.UnitId = U.UnitId)
);
GO

CREATE OR ALTER FUNCTION JobPortal.fn_VisibleJob(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT j.Id AS JobId, j.PublishAt, j.EmploymentTypeId, j.WorkplaceTypeId
    FROM JobPortal.Job AS j
    WHERE j.Id IN (-- the JP2 rule: Everyone, or the account's own diocese, parish or school (JP11: the school replaces the deanery)
                   SELECT au.JobId
                   FROM JobPortal.fn_AccountCurrent() AS a
                   CROSS APPLY (VALUES (CAST(0 AS tinyint), 0), (CAST(1 AS tinyint), a.DioceseId), (CAST(3 AS tinyint), a.ParishId), (CAST(4 AS tinyint), a.OrganizationId)) AS p (PlaceKind, PlaceId)
                   JOIN JobPortal.JobAudience AS au ON au.PlaceKind = p.PlaceKind AND au.PlaceId = p.PlaceId
                   WHERE a.AccountId = @AccountId
                   UNION ALL
                   -- the movers' part (D3-9): a job open to movers whose audience overlaps a place the seeker would work in
                   SELECT au.JobId
                   FROM JobPortal.fn_AccountCurrent() AS a
                   JOIN JobPortal.PreferencePlace AS pp ON pp.AccountId = a.AccountId
                   CROSS APPLY JobPortal.fn_PlaceOverlap(pp.PlaceKind, pp.PlaceId) AS o
                   JOIN JobPortal.JobAudience AS au ON au.PlaceKind = o.PlaceKind AND au.PlaceId = o.PlaceId
                   JOIN JobPortal.Job AS m ON m.Id = au.JobId AND m.OpenToMovers = 1
                   WHERE a.AccountId = @AccountId)
      -- the groups (772, D8-1): a job without groups as before; a job with groups only for a member of one of them now
      AND (   j.Id NOT IN (SELECT g.JobId FROM JobPortal.JobAudienceGroup AS g)
           OR j.Id IN (SELECT g.JobId
                       FROM JobPortal.fn_AccountGroup(@AccountId) AS ag
                       JOIN JobPortal.JobAudienceGroup AS g ON g.GroupKind = ag.GroupKind AND g.GroupId = ag.GroupId))
      AND j.Status = 2
      AND j.IsDeleted = 0
      AND j.PublishAt <= CAST(SYSUTCDATETIME() AS datetime2(3))        -- rounded as every stored time is (usp_Job_Manage: @Now datetime2(3)), 734
      AND j.ClosingDate >= CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date)        -- the earliest calendar date anywhere, the same "today" as usp_Job_Manage
);
GO

-- the Verified badges of a current account, live from CFR (JP11): one badge per audience group the person belongs to at each of their places,
-- "{group} at {place}" (School Staff at St. Isabella School, Parish Staff at St. Ann). Kind = JobPortal.AudienceGroupKind.Id (1 to 7),
-- SourceId = the place id. Only for a current account; a place that is deleted gives no badge.
CREATE OR ALTER FUNCTION JobPortal.fn_AccountBadge(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT DISTINCT k.Id AS Kind, CAST(up.OrgId AS int) AS SourceId,
           CAST(k.Name + N' at ' + COALESCE(d.Name, p.Name, s.Name) AS nvarchar(400)) AS Label
    FROM JobPortal.fn_AccountCurrent() AS a
    JOIN auth.UserProduct AS up ON up.CFRUserId = a.CFRUserId AND up.IsDeleted = 0 AND up.IsActive = 1 AND up.IsLoginDisabled = 0
                               AND up.OrgId BETWEEN 1 AND 2147483647
    JOIN JobPortal.AudienceGroupRole AS r ON r.ProductId = up.ProductId AND r.RoleId = up.RoleId
    JOIN JobPortal.AudienceGroupKind AS k ON k.Id = r.GroupKindId AND k.IsActive = 1
    LEFT JOIN JobPortal.PlaceDiocese AS d ON up.OrgEntityType = 2 AND d.Id = up.OrgId AND d.IsDeleted = 0
    LEFT JOIN JobPortal.PlaceParish AS p ON up.OrgEntityType = 3 AND p.Id = up.OrgId AND p.IsDeleted = 0
    LEFT JOIN JobPortal.PlaceSchool AS s ON up.OrgEntityType = 1 AND s.Id = up.OrgId AND s.IsDeleted = 0
    WHERE a.AccountId = @AccountId AND COALESCE(d.Name, p.Name, s.Name) IS NOT NULL
);
GO
