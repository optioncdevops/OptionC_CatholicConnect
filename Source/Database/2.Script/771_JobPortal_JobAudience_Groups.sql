-- 771_JobPortal_JobAudience_Groups.sql
-- Job Portal, phase JP8 groups (2026-12-07, .claude/phases/JobPortal/phase-8-groups/PHASE.md D8-4, D8-5, D8-6, D8-10, D8-13 W1 / W2). 697 and 698 are applied
-- and not edited.
--
--   JobPortal.usp_JobAudience_Manage   re-created from 697; @ActionId in ascending order with no gap (not the default meanings of rule 0.25: recorded in
--                            backend-api-standards references/known-deviations.md, as before):
--     1 (DefaultNumber.One)   get: the job (JobId, OpenToMovers, AnyPlace), its places (unchanged), then (new) its groups (GroupKind, GroupId, Name, ParentName;
--                             sorted by the kind's SortOrder, Name, GroupId; a role kind: the kind's name and no parent; a ministry body: "{kind}, {diocese}"; a
--                             congregation: its abbreviation; a stored group no longer live keeps its name so it can be removed), then (new) the active kinds
--                             (GroupKind, Name, HasChoices = Source 2 or 3) in their order. The group and kind sets are empty when the job is not found.
--     2 (DefaultNumber.Two)   save: as 697 plus @Groups, a JSON array of {GroupKind, GroupId}: missing (NULL) or over @GroupsMaxLength (4,000) characters is
--                             refused (-6) in its own IF before ISJSON / OPENJSON; not an array of objects with whole numbers, over @GroupsMax (20), a repeated
--                             pair, GroupKind <= 0 or GroupId < 0: -6; a group the poster may not choose now (fn_AudienceGroupAllowed, 770): -11 (after -1, -4,
--                             -6). The places and groups are replaced in one transaction. Inside it the group rows are written FIRST, right after the Job row
--                             lock (UPDLOCK, HOLDLOCK), before JobAudience and the Job update, so the invite's HOLDLOCK read of the job's group rows (774, W2)
--                             never waits on this session while holding something this session needs (no deadlock). A changed set of places, groups or the
--                             flag of a Scheduled or Open job writes one JobAudienceHistory row with the old and new places, groups and flag (groups as sorted
--                             JSON). An empty group list removes the limit (logged while Open).
--     3 (DefaultNumber.Three) the place picker: unchanged.
--     4 (DefaultNumber.Four)  (new, D8-6) the group picker: one page of the live choices of one kind with choices (@GroupKind of Source 2 or 3, active) that the
--                             poster may choose now (the rule of fn_AudienceGroupAllowed written for a set: a ministry body of a diocese the poster may target, a
--                             congregation with an active presence in such a diocese; a Parish Poster: its own diocese only, while its parish is live), name
--                             prefix @Search with the wildcards escaped (a congregation also by its abbreviation prefix), optional @DioceseId (the ministry
--                             bodies of that diocese; the congregations present there), sorted by Name then GroupId; then the total. Result set 1 is Result: 1,
--                             or -6 for a role kind, an inactive or unknown kind (the page and total are then empty), -2 not a Poster.
--   JobPortal.usp_Job_Manage   re-created from 698 (ActionIds 1 to 12, parameters and result sets unchanged). 6 (publish) and 8 (reopen) answer -11 after -9 and
--                            -10 when a stored group no longer passes fn_AudienceGroupAllowed; 9 (duplicate) copies the groups that still pass. Both 2 above and
--                            6 / 8 take the Job row lock first, so a save of groups and a publish of the same job are serialised (W1).
-- Result codes (JobManageStatus): as before, plus -11 AudienceGroupNotAllowed (save: a group cannot be chosen; publish, reopen: a stored group can no longer be).
-- Supersedes for these two procedures: 696, 697 (usp_JobAudience_Manage); 691, 692, 694, 696, 697, 698 (usp_Job_Manage). Never re-run those after 771: each
-- would drop the group checks (PHASES.md "Rules in force").
-- Indexes relied on: PK_JobAudienceGroup (the job's groups), PK_AudienceGroupKind, IX_Ministry_DioceseId_Name (picker with a diocese), PK_Ministry,
-- IX_Congregation_Name / IX_Congregation_Abbreviation (picker search), IX_CongregationPresence_CongregationId, UX_CongregationPresence_DioceseId_CongregationId,
-- and those of 697 / 698. Plan check: db-plan-770-groups.sql (phase-8-groups; TEST.md Q6).
-- Depends on: 770, 697, 698. Check: db-test-771-audience-groups.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_JobAudience_Manage
    @ActionId       int,
    @AccountId      int,
    @Id             int           = NULL,
    @OpenToMovers   bit           = NULL,
    @Places         nvarchar(max) = NULL,
    @Groups         nvarchar(max) = NULL,
    @PlaceKind      tinyint       = NULL,
    @GroupKind      tinyint       = NULL,
    @DioceseId      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @OwnDioceseId int, @OwnVicariateId int, @OwnParishId int, @JobId int, @Status tinyint, @Closing date,
            @OldMovers bit, @Invalid bit = 0, @GroupRefused bit = 0, @Refusal int, @OldPlaces nvarchar(max), @NewPlaces nvarchar(max),
            @OldGroups nvarchar(max), @NewGroups nvarchar(max), @KindSource tinyint,
            @PlacesMax int = 50,                 -- places of one job (API AudienceLimits.PlacesMax)
            @PlacesMaxLength int = 10000,        -- characters of @Places: far above 50 places, refused before any OPENJSON
            @GroupsMax int = 20,                 -- groups of one job (API AudienceLimits.GroupsMax)
            @GroupsMaxLength int = 4000,         -- characters of @Groups (API AudienceLimits.GroupsJsonMaxLength): far above 20 groups, refused before any OPENJSON
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);
    IF @UnitKind = 2        -- a Parish Poster chooses only from its own parish, the parish's vicariate and its diocese
        SELECT @OwnParishId = p.Id, @OwnVicariateId = p.VicariateId, @OwnDioceseId = p.DioceseId FROM dbo.Parish AS p WHERE p.Id = @UnitId AND p.IsDeleted = 0;

    IF @ActionId = 1        -- the audience of a job: the job, its places, its groups, the active kinds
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

        -- the groups (770): names read as stored (a group no longer live is still named, so the poster can remove it)
        SELECT CAST(g.GroupKind AS int) AS GroupKind, g.GroupId,
               CAST(CASE k.Source WHEN 1 THEN k.Name WHEN 2 THEN ISNULL(mi.Name, k.Name) ELSE ISNULL(c.Name, k.Name) END AS nvarchar(250)) AS Name,
               CAST(CASE k.Source
                        WHEN 2 THEN NULLIF(CONCAT_WS(N', ', CASE mi.Kind WHEN 1 THEN N'Association' WHEN 2 THEN N'Council' WHEN 3 THEN N'Commission' WHEN 4 THEN N'Community' END,
                                                     md.Name), N'')
                        WHEN 3 THEN NULLIF(c.Abbreviation, N'') END AS nvarchar(500)) AS ParentName
        FROM JobPortal.JobAudienceGroup AS g
        JOIN JobPortal.AudienceGroupKind AS k ON k.Id = g.GroupKind
        LEFT JOIN Diocese.Ministry AS mi ON k.Source = 2 AND mi.Id = g.GroupId
        LEFT JOIN dbo.Diocese AS md ON md.Id = mi.DioceseId
        LEFT JOIN dbo.Congregation AS c ON k.Source = 3 AND c.Id = g.GroupId
        WHERE g.JobId = @JobId
        ORDER BY k.SortOrder, Name, g.GroupId;

        SELECT CAST(k.Id AS int) AS GroupKind, k.Name, CAST(CASE WHEN k.Source IN (2, 3) THEN 1 ELSE 0 END AS bit) AS HasChoices
        FROM JobPortal.AudienceGroupKind AS k
        WHERE k.IsActive = 1 AND @JobId IS NOT NULL
        ORDER BY k.SortOrder, k.Id;
    END
    ELSE IF @ActionId = 2        -- save the audience: places and groups replace the job's, OpenToMovers is stored, a live job's change is logged
    BEGIN
        IF @UnitId IS NULL OR (@UnitKind = 2 AND @OwnParishId IS NULL)        -- not a Poster, or a Parish Poster whose parish is no longer live (697)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        DECLARE @Raw TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, PlaceKind int NULL, PlaceId int NULL);
        DECLARE @Place TABLE (PlaceKind tinyint NOT NULL, PlaceId int NOT NULL, PRIMARY KEY (PlaceKind, PlaceId));
        DECLARE @RawGroup TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, GroupKind int NULL, GroupId int NULL);
        DECLARE @Group TABLE (GroupKind tinyint NOT NULL, GroupId int NOT NULL, PRIMARY KEY (GroupKind, GroupId));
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

        -- the groups (771): a missing list is refused, never read as "no groups" (a stale caller must not clear a limit and widen the audience)
        IF @Groups IS NULL OR DATALENGTH(@Groups) / 2 > @GroupsMaxLength
            SET @Invalid = 1;
        ELSE IF ISJSON(@Groups) = 0 OR LEFT(LTRIM(@Groups), 1) <> N'['
            SET @Invalid = 1;
        ELSE
            INSERT INTO @RawGroup (Position, IsObject, GroupKind, GroupId)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit), TRY_CONVERT(int, x.KindText), TRY_CONVERT(int, x.IdText)
            FROM OPENJSON(@Groups) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END) WITH (KindText nvarchar(max) N'$.GroupKind', IdText nvarchar(max) N'$.GroupId') AS x;

        SET @Invalid =
            CASE WHEN @Invalid = 1 THEN 1
                 WHEN (SELECT COUNT(1) FROM @Raw) > @PlacesMax THEN 1        -- an empty array is valid: no audience (publish and reopen answer -9)
                 WHEN EXISTS (SELECT 1 FROM @Raw WHERE IsObject = 0 OR PlaceKind IS NULL OR PlaceId IS NULL OR PlaceKind NOT BETWEEN 0 AND 3
                                                    OR (PlaceKind = 0 AND PlaceId <> 0) OR (PlaceKind > 0 AND PlaceId <= 0)) THEN 1
                 WHEN EXISTS (SELECT 1 FROM @Raw GROUP BY PlaceKind, PlaceId HAVING COUNT(1) > 1) THEN 1
                 WHEN EXISTS (SELECT 1 FROM @Raw WHERE PlaceKind = 0) AND (SELECT COUNT(1) FROM @Raw) > 1 THEN 1        -- Everyone is exclusive
                 WHEN (SELECT COUNT(1) FROM @RawGroup) > @GroupsMax THEN 1        -- an empty array is valid: no group limit
                 WHEN EXISTS (SELECT 1 FROM @RawGroup WHERE IsObject = 0 OR GroupKind IS NULL OR GroupId IS NULL OR GroupKind NOT BETWEEN 1 AND 255 OR GroupId < 0) THEN 1
                 WHEN EXISTS (SELECT 1 FROM @RawGroup GROUP BY GroupKind, GroupId HAVING COUNT(1) > 1) THEN 1
                 ELSE 0
            END;
        IF @Invalid = 0
        BEGIN
            INSERT INTO @Place (PlaceKind, PlaceId) SELECT CAST(PlaceKind AS tinyint), PlaceId FROM @Raw;
            INSERT INTO @Group (GroupKind, GroupId) SELECT CAST(GroupKind AS tinyint), GroupId FROM @RawGroup;
        END

        -- every place is one the poster may choose and is live: the one rule of JobPortal.fn_AudiencePlaceAllowed (697), which publish and reopen check again
        IF EXISTS (SELECT 1 FROM @Place AS pl WHERE NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, pl.PlaceKind, pl.PlaceId)))
            SET @Invalid = 1;
        -- every group is one the poster may choose now: the one rule of JobPortal.fn_AudienceGroupAllowed (770), which publish and reopen check again
        IF EXISTS (SELECT 1 FROM @Group AS gr WHERE NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudienceGroupAllowed(@UnitKind, @UnitId, gr.GroupKind, gr.GroupId)))
            SET @GroupRefused = 1;

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @Closing = ClosingDate, @OldMovers = OpenToMovers FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

            SET @Refusal =
                CASE WHEN @Status IS NULL THEN -1
                     WHEN @Status = 3 OR (@Status = 2 AND @Closing < @Today) THEN -4        -- a Closed job (by hand or by its date)
                     WHEN @Invalid = 1 THEN -6
                     WHEN @GroupRefused = 1 THEN -11
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            SET @OldPlaces = ISNULL((SELECT PlaceKind, PlaceId FROM JobPortal.JobAudience WHERE JobId = @Id ORDER BY PlaceKind, PlaceId FOR JSON PATH), N'[]');
            SET @NewPlaces = ISNULL((SELECT PlaceKind, PlaceId FROM @Place ORDER BY PlaceKind, PlaceId FOR JSON PATH), N'[]');
            SET @OldGroups = ISNULL((SELECT GroupKind, GroupId FROM JobPortal.JobAudienceGroup WHERE JobId = @Id ORDER BY GroupKind, GroupId FOR JSON PATH), N'[]');
            SET @NewGroups = ISNULL((SELECT GroupKind, GroupId FROM @Group ORDER BY GroupKind, GroupId FOR JSON PATH), N'[]');

            -- the group rows first (W2: before JobAudience and the Job update, see the header)
            DELETE g FROM JobPortal.JobAudienceGroup AS g
            WHERE g.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @Group AS gr WHERE gr.GroupKind = g.GroupKind AND gr.GroupId = g.GroupId);
            INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId)
            SELECT @Id, gr.GroupKind, gr.GroupId FROM @Group AS gr
            WHERE NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id AND g.GroupKind = gr.GroupKind AND g.GroupId = gr.GroupId);

            IF @Status = 2 AND (@OldPlaces <> @NewPlaces COLLATE Latin1_General_BIN2 OR @OldGroups <> @NewGroups COLLATE Latin1_General_BIN2 OR @OldMovers <> @OpenToMovers)
                INSERT INTO JobPortal.JobAudienceHistory (JobId, ChangedBy, ChangedAt, OldPlaces, NewPlaces, OldOpenToMovers, NewOpenToMovers, OldGroups, NewGroups)
                VALUES (@Id, @AccountId, @Now, @OldPlaces, @NewPlaces, @OldMovers, @OpenToMovers, @OldGroups, @NewGroups);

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
    ELSE IF @ActionId = 4        -- the group picker (771): Result, one page of the choices of one kind the poster may choose, then the total count
    BEGIN
        DECLARE @GroupPattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                                   THEN REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Scope TABLE (DioceseId int NOT NULL PRIMARY KEY, Name nvarchar(250) NOT NULL);        -- the dioceses whose groups the poster may choose
        DECLARE @Choice TABLE (GroupId int NOT NULL PRIMARY KEY, Name nvarchar(250) NOT NULL, ParentName nvarchar(500) NULL);
        SELECT @KindSource = k.Source FROM JobPortal.AudienceGroupKind AS k WHERE k.Id = @GroupKind AND k.IsActive = 1;

        SET @Refusal = CASE WHEN @UnitId IS NULL OR (@UnitKind = 2 AND @OwnParishId IS NULL) THEN -2
                            WHEN @KindSource IS NULL OR @KindSource NOT IN (2, 3) THEN -6 END;
        SELECT ISNULL(@Refusal, 1) AS Result;

        IF @Refusal IS NULL
        BEGIN
            -- the rule of fn_AudiencePlaceAllowed for dioceses, written for a set: a Parish Poster its own diocese, the other posters every live diocese
            INSERT INTO @Scope (DioceseId, Name)
            SELECT d.Id, d.Name FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@DioceseId IS NULL OR d.Id = @DioceseId) AND (@UnitKind IN (1, 3) OR d.Id = @OwnDioceseId);

            IF @KindSource = 2        -- ministry bodies: live and active, of a diocese in scope; "{kind}, {diocese}" as the parent
                INSERT INTO @Choice (GroupId, Name, ParentName)
                SELECT mi.Id, mi.Name,
                       CONCAT_WS(N', ', CASE mi.Kind WHEN 1 THEN N'Association' WHEN 2 THEN N'Council' WHEN 3 THEN N'Commission' WHEN 4 THEN N'Community' END, s.Name)
                FROM @Scope AS s
                JOIN Diocese.Ministry AS mi ON mi.DioceseId = s.DioceseId AND mi.IsDeleted = 0 AND mi.IsActive = 1
                WHERE @GroupPattern IS NULL OR mi.Name LIKE @GroupPattern
                OPTION (RECOMPILE);
            ELSE                      -- congregations: live and active, with an active presence in a diocese in scope; the abbreviation as the parent
                INSERT INTO @Choice (GroupId, Name, ParentName)
                SELECT c.Id, c.Name, NULLIF(c.Abbreviation, N'')
                FROM dbo.Congregation AS c
                WHERE c.IsDeleted = 0 AND c.IsActive = 1
                  AND (@GroupPattern IS NULL OR c.Name LIKE @GroupPattern OR c.Abbreviation LIKE @GroupPattern)
                  AND EXISTS (SELECT 1 FROM dbo.CongregationPresence AS cp JOIN @Scope AS s ON s.DioceseId = cp.DioceseId
                              WHERE cp.CongregationId = c.Id AND cp.IsDeleted = 0 AND cp.Status = 1)
                OPTION (RECOMPILE);
        END

        SELECT CAST(@GroupKind AS int) AS GroupKind, ch.GroupId, ch.Name, ch.ParentName
        FROM @Choice AS ch
        ORDER BY ch.Name, ch.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Choice;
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
    @SortDescending          bit            = 0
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

        IF NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @CategoryId AND IsActive = 1)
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
        JOIN dbo.InstitutionRoleCategory AS c ON c.Id = j.CategoryId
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
            -- the groups (771, JP8): only those the poster may still choose; a copy may start with fewer groups or none (a Draft: Who Can See It shows the rest)
            INSERT INTO JobPortal.JobAudienceGroup (JobId, GroupKind, GroupId)
            SELECT @NewId, g.GroupKind, g.GroupId FROM JobPortal.JobAudienceGroup AS g
            WHERE g.JobId = @Id AND EXISTS (SELECT 1 FROM JobPortal.fn_AudienceGroupAllowed(@UnitKind, @UnitId, g.GroupKind, g.GroupId));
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
        SELECT Id, Name FROM JobPortal.Skill WHERE IsActive = 1 ORDER BY Name, Id;        -- the fixed skill list (698), about 150 rows
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Job_Manage: unknown @ActionId.', 1;
END
GO
