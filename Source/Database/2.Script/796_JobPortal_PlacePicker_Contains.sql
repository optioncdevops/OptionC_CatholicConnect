-- 796_JobPortal_PlacePicker_Contains.sql
-- Job Portal, pilot fix (2026-12-10): the place pickers matched the name prefix only, so "Birmingham" did not find "Diocese of Birmingham"
-- and a diocese past the first page could not be reached. 706 and 778 are applied and not edited.
--
--   JobPortal.usp_JobAudience_Manage   re-created from 778 unchanged except ActionId 3 (the poster's place picker): @Search matches anywhere in the name.
--   JobPortal.usp_Preference_Manage    re-created from 706 unchanged except ActionId 3 (the seeker's place picker): the same.
-- Wildcards typed by the user stay escaped. The pickers read dbo.Diocese / dbo.Vicariate / dbo.Parish (thousands of rows), so the scan of a
-- contains search is accepted (owner volume ~10,000, jobportal-expected-volume).
-- Supersedes 778 for usp_JobAudience_Manage and 706 for usp_Preference_Manage. Safe to run more than once. Run with sqlcmd -C -I -b.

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
    @Version        bigint        = NULL,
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
            @OldGroups nvarchar(max), @NewGroups nvarchar(max), @KindSource tinyint, @CurrentVersion bigint,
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

        -- Version (778): the job's last change in milliseconds since 1970 (UpdatedAt, or CreatedAt before any change); the save sends it back and is refused
        -- (-12) when the job changed since this read
        SELECT j.Id AS JobId, j.OpenToMovers, CAST(CASE WHEN @UnitKind = 2 THEN 0 ELSE 1 END AS bit) AS AnyPlace,
               DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(j.UpdatedAt, j.CreatedAt)) AS Version
        FROM JobPortal.Job AS j WHERE j.Id = @JobId;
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

        IF @Version IS NULL
            SET @Invalid = 1;        -- (778) the version read by GetJobAudience is required
        ELSE IF @Places IS NULL OR DATALENGTH(@Places) / 2 > @PlacesMaxLength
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
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @Closing = ClosingDate, @OldMovers = OpenToMovers,
                   @CurrentVersion = DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt))
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

            -- (778) only a group the poster ADDS must be one it may choose now (fn_AudienceGroupAllowed, 770); a stored group the poster kept may stay,
            -- so a poster is never pushed to widen the audience; publish and reopen still refuse a stored group that no longer passes (-11). Read under
            -- the Job row lock: every writer of the job's group rows takes it first
            IF @Status IS NOT NULL
               AND EXISTS (SELECT 1 FROM @Group AS gr
                           WHERE NOT EXISTS (SELECT 1 FROM JobPortal.JobAudienceGroup AS g WHERE g.JobId = @Id AND g.GroupKind = gr.GroupKind AND g.GroupId = gr.GroupId)
                             AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_AudienceGroupAllowed(@UnitKind, @UnitId, gr.GroupKind, gr.GroupId)))
                SET @GroupRefused = 1;

            SET @Refusal =
                CASE WHEN @Status IS NULL THEN -1
                     WHEN @Status = 3 OR (@Status = 2 AND @Closing < @Today) THEN -4        -- a Closed job (by hand or by its date)
                     WHEN @Invalid = 1 THEN -6
                     WHEN @Version <> @CurrentVersion THEN -12        -- (778) the job changed since GetJobAudience read it: a stale save never replaces the audience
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
                                              THEN N'%' + REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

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
                                              THEN N'%' + REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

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
