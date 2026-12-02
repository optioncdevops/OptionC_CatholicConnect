-- More than one pastor in a parish, only one parish priest (owner decision 2026-11-30): the Parish service side of script 613.
--   dbo.Parish.PastorId is the PARISH PRIEST (one, may be empty); dbo.ParishClergy holds the other clergy: RoleId 6 Pastor (new), 11 Associate Pastor,
--   12 Assistant Pastor, any number per parish. A person serves at most one parish (as parish priest or one clergy row) and appears in one list only.
--   Every reader below shows the parish priest as "Parish Priest" (RoleId 6 with IsParishPriest 1) and a role-6 clergy row as "Pastor" (dbo.Role.Name).
--
-- 1 Parish.usp_ParishProfile_Manage (CREATE OR ALTER, the text of script 061 with these changes):
--   new parameter @PastorIds nvarchar(max) = NULL: the pastors who are not the parish priest, a JSON array of user ids (like @AssociatePastorIds).
--     NULL (a caller written before this script) keeps today's behaviour: the role-6 clergy rows of the parish are left as they are (except the person chosen as
--     parish priest, whose role-6 row is removed), only the associate and assistant rows are replaced. '[]' removes every role-6 row.
--   1 = get (One)      result set 2 (the clergy) has a new column IsParishPriest (1 for the dbo.Parish.PastorId row) and RoleName 'Parish Priest' for that row;
--                      the role-6 clergy rows were already returned (RoleName 'Pastor'). Result sets 1 and 3 unchanged.
--   2 = update (Two)   new result codes, checked before the existing ones: -3 a person is chosen in two lists (Pastors, Associate Pastors, Assistant Pastors);
--                      -4 the parish priest is also chosen in one of those lists (before this script that case answered -2). -2 now also covers a chosen
--                      pastor (role 6) who is not an active Pastor-role user of the diocese, or who is the parish priest or clergy of another parish (the same
--                      "free" rule as the parish priest). The clergy rows are replaced in the transaction, role 6 included. Codes 1, 0, -2, -5, -6, -8, -97 unchanged.
--                      The profile save does not write dbo.PriestHistory (it never did); the posting history is kept by the Diocese portal.
--   3 = options (Three) unchanged: result set 2 (pastor candidates: active Pastor-role users of the diocese who are not the parish priest or clergy of another
--                      parish) now feeds both the Parish Priest and the Pastors pickers.
--   4 = logo file name (Four) unchanged.
--   5 = pastors (Five) the Our Pastors page: the same new IsParishPriest column and 'Parish Priest' label as ActionId 1 result set 2.
--   An unknown ActionId now ends in THROW 50001.
-- 2 Parish.usp_Parish360_Get (CREATE OR ALTER, the text of script 151 with one change): result set 4 (the clergy) has the new IsParishPriest column and
--   RoleName 'Parish Priest' for the parish priest; every other result set unchanged.
-- 3 Parish.usp_Report_Directory (CREATE OR ALTER, the text of script 517 with one change): ActionId 1, @DirectoryType 5 (clergy) shows Position 'Parish
--   Priest' for the parish priest (was 'Pastor'), lists him first on the position sort and matches the search on that label; a role-6 clergy row shows
--   'Pastor'. Every other directory type, parameter and result set unchanged.
-- Readers checked and left as they are: Parish.usp_Report_MailingLabel (109; the clergy target reads dbo.Parish.PastorId and every dbo.ParishClergy row, no
--   role filter and no label), Parish.usp_Report_Header (106; the parish priest's name only), Parish.usp_Dashboard_Get (105/150; the parish priest's name,
--   e-mail and mobile, labelled by the page), the register procedures (076 to 079, 510; the parish priest's name on the certificate) and the registration
--   procedures (082, 099, 516; the parish priest's name and his notification). No Parish procedure reads dbo.PriestHistory.
-- Depends on: 061_Parish_ChurchProfile.sql, 151_Parish_Phase14_ReviewFixes.sql, 517_Parish_Reports_SearchAllColumns.sql, 613_dbo_ParishClergy_Pastors.sql.
-- Indexes relied on (no new index): PK_Parish, IX_Parish_PastorId, PK_ParishClergy (ParishId first), IX_ParishClergy_UserId, IX_UserDetails_* of the roles.
-- Safe to run more than once. Run with sqlcmd -C -I -b. Check: Source/Tests/Database/Parish/parish-pastors/db-test-615-parish-pastors.ps1 (SqlClient: several result sets of different shapes).

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishProfile_Manage
    @ActionId           int,
    @ParishId           int,
    @Name               nvarchar(250) = NULL,
    @Patron             nvarchar(250) = NULL,
    @VicariateId        int           = NULL,
    @PastorId           int           = NULL,
    @AssociatePastorIds nvarchar(max) = NULL,
    @AssistantPastorIds nvarchar(max) = NULL,
    @StartedOn          date          = NULL,
    @EstablishedOn      date          = NULL,
    @AddressLine1       nvarchar(255) = NULL,
    @AddressLine2       nvarchar(255) = NULL,
    @City               nvarchar(100) = NULL,
    @StateId            int           = NULL,
    @ZipCode            nvarchar(10)  = NULL,
    @CountryId          int           = NULL,
    @Mobile             nvarchar(20)  = NULL,
    @Landline           nvarchar(20)  = NULL,
    @Email              nvarchar(255) = NULL,
    @Website            nvarchar(255) = NULL,
    @Landmark           nvarchar(255) = NULL,
    @History            nvarchar(max) = NULL,
    @Notes              nvarchar(max) = NULL,
    @LogoFileName       nvarchar(255) = NULL,
    @RemoveLogo         bit           = 0,
    @UpdatedBy          int           = NULL,
    @PastorIds          nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12;
    DECLARE @ParishPriestLabel nvarchar(50) = N'Parish Priest';
    DECLARE @DioceseId int, @PreviousLogo nvarchar(255);

    SELECT @DioceseId = DioceseId, @PreviousLogo = LogoFileName
    FROM dbo.Parish
    WHERE Id = @ParishId AND MainParishId IS NULL AND IsDeleted = 0;

    IF @ActionId = 1
    BEGIN
        SELECT p.Id, p.Code, p.Name, p.Patron, p.DioceseId, d.Name AS DioceseName, p.VicariateId, v.Name AS VicariateName, p.PastorId,
               LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS PastorName, p.StartedOn, p.EstablishedOn, p.AddressLine1, p.AddressLine2,
               p.City, p.StateId, s.Name AS StateName, p.ZipCode, p.CountryId, c.Name AS CountryName, p.Mobile, p.Landline, p.Email, p.Website, p.Landmark,
               p.History, p.Notes, CAST(CASE WHEN p.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo,
               (SELECT COUNT(1) FROM dbo.Parish AS x WHERE x.MainParishId = p.Id AND x.IsDeleted = 0) AS MissionParishCount
        FROM dbo.Parish AS p
             INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
             LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId AND v.IsDeleted = 0
             LEFT JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0
             LEFT JOIN dbo.State AS s ON s.Id = p.StateId
             INNER JOIN dbo.Country AS c ON c.Id = p.CountryId
        WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        SELECT x.UserId, x.Name, x.Email, x.RoleId, CASE WHEN x.IsParishPriest = 1 THEN @ParishPriestLabel ELSE r.Name END AS RoleName, x.IsParishPriest
        FROM (SELECT pa.Id AS UserId, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS Name, pa.Email, @PastorRoleId AS RoleId, CAST(1 AS bit) AS IsParishPriest
              FROM dbo.Parish AS p
                   INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0
              WHERE p.Id = @ParishId
              UNION ALL
              SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), u.Email, pc.RoleId, CAST(0 AS bit)
              FROM dbo.ParishClergy AS pc
                   INNER JOIN dbo.UserDetails AS u ON u.Id = pc.UserId AND u.IsDeleted = 0
              WHERE pc.ParishId = @ParishId) AS x
             INNER JOIN dbo.Role AS r ON r.Id = x.RoleId
        ORDER BY x.IsParishPriest DESC, x.RoleId, x.Name;

        SELECT m.Id, m.Code, m.Name, m.Patron, m.City
        FROM dbo.Parish AS m
        WHERE m.MainParishId = @ParishId AND m.IsDeleted = 0
        ORDER BY m.Name, m.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        -- The chosen clergy (IsChosen 1). A caller without @PastorIds keeps the role-6 rows of the parish (IsChosen 0), except the new parish priest's own row.
        DECLARE @Clergy TABLE (UserId int NULL, RoleId int NOT NULL, IsChosen bit NOT NULL);
        INSERT INTO @Clergy (UserId, RoleId, IsChosen)
        SELECT TRY_CAST(j.value AS int), @PastorRoleId, 1 FROM OPENJSON(ISNULL(@PastorIds, N'[]')) AS j
        UNION
        SELECT TRY_CAST(j.value AS int), @AssociatePastorRoleId, 1 FROM OPENJSON(ISNULL(@AssociatePastorIds, N'[]')) AS j
        UNION
        SELECT TRY_CAST(j.value AS int), @AssistantPastorRoleId, 1 FROM OPENJSON(ISNULL(@AssistantPastorIds, N'[]')) AS j
        UNION
        SELECT pc.UserId, pc.RoleId, 0
        FROM dbo.ParishClergy AS pc
        WHERE @PastorIds IS NULL AND pc.ParishId = @ParishId AND pc.RoleId = @PastorRoleId AND pc.UserId <> ISNULL(@PastorId, 0);

        -- A person in two lists.
        IF EXISTS (SELECT 1 FROM @Clergy WHERE UserId IS NOT NULL GROUP BY UserId HAVING COUNT(1) > 1)
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        -- The parish priest also in a clergy list.
        IF @PastorId IS NOT NULL AND EXISTS (SELECT 1 FROM @Clergy WHERE UserId = @PastorId)
        BEGIN
            SELECT -4 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        -- The parish priest: an active Pastor-role user of the diocese who is not the parish priest or clergy of another parish.
        IF @PastorId IS NOT NULL
           AND (NOT EXISTS (SELECT 1
                            FROM dbo.UserDetails AS u
                            WHERE u.Id = @PastorId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                              AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId)))
                OR EXISTS (SELECT 1 FROM dbo.Parish WHERE PastorId = @PastorId AND Id <> @ParishId AND IsDeleted = 0)
                OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = @PastorId AND pc.ParishId <> @ParishId))
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        -- The chosen clergy: active Pastor, Associate Pastor or Assistant Pastor users of the diocese; a pastor (role 6) must hold the Pastor role and be free
        -- like the parish priest.
        IF EXISTS (SELECT 1
                   FROM @Clergy AS c
                   WHERE c.IsChosen = 1
                     AND (c.UserId IS NULL
                          OR NOT EXISTS (SELECT 1
                                         FROM dbo.UserDetails AS u
                                         WHERE u.Id = c.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                           AND (u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
                                                OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId))))
                          OR (c.RoleId = @PastorRoleId
                              AND (NOT EXISTS (SELECT 1
                                               FROM dbo.UserDetails AS u
                                               WHERE u.Id = c.UserId
                                                 AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId)))
                                   OR EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.PastorId = c.UserId AND p.Id <> @ParishId AND p.IsDeleted = 0)
                                   OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0
                                              WHERE pc.UserId = c.UserId AND pc.ParishId <> @ParishId)))))
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @VicariateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Vicariate WHERE Id = @VicariateId AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Parish WHERE Email = @Email AND IsDeleted = 0 AND Id <> @ParishId)
        BEGIN
            SELECT -97 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE dbo.Parish
            SET Name = @Name, Patron = @Patron, VicariateId = @VicariateId, PastorId = @PastorId, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn,
                AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId,
                Mobile = @Mobile, Landline = @Landline, Email = @Email, Website = @Website, Landmark = @Landmark, History = @History, Notes = @Notes,
                LogoFileName = CASE WHEN @RemoveLogo = 1 THEN NULL ELSE ISNULL(@LogoFileName, LogoFileName) END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @ParishId;

            -- Every clergy row is replaced, except the kept role-6 rows of a caller without @PastorIds.
            DELETE pc
            FROM dbo.ParishClergy AS pc
            WHERE pc.ParishId = @ParishId
              AND NOT EXISTS (SELECT 1 FROM @Clergy AS c WHERE c.IsChosen = 0 AND c.UserId = pc.UserId AND c.RoleId = pc.RoleId);
            INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy)
            SELECT @ParishId, c.UserId, c.RoleId, @UpdatedBy FROM @Clergy AS c WHERE c.IsChosen = 1;

            IF @PastorId IS NOT NULL
                UPDATE dbo.UserDetails SET ParishId = @ParishId, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @PastorId AND ISNULL(ParishId, 0) <> @ParishId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CASE WHEN @RemoveLogo = 1 OR @LogoFileName IS NOT NULL THEN @PreviousLogo END AS PreviousLogoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        SELECT v.Id, v.Name FROM dbo.Vicariate AS v WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0 ORDER BY v.Name, v.Id;

        -- The Parish Priest and the Pastors pickers: active Pastor-role users of the diocese who serve no other parish.
        SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId))
          AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.PastorId = u.Id AND p.Id <> @ParishId AND p.IsDeleted = 0)
          AND NOT EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = u.Id AND pc.ParishId <> @ParishId)
        ORDER BY Name, u.Id;

        SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
               OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)))
        ORDER BY Name, u.Id;

        SELECT c.Id AS CountryId, c.Name AS CountryName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT p.LogoFileName FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0 AND p.LogoFileName IS NOT NULL;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT x.UserId, x.Name, x.Email, x.RoleId, CASE WHEN x.IsParishPriest = 1 THEN @ParishPriestLabel ELSE r.Name END AS RoleName, x.IsParishPriest
        FROM (SELECT pa.Id AS UserId, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS Name, pa.Email, @PastorRoleId AS RoleId, CAST(1 AS bit) AS IsParishPriest
              FROM dbo.Parish AS p
                   INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0
              WHERE p.Id = @ParishId AND p.IsDeleted = 0
              UNION ALL
              SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), u.Email, pc.RoleId, CAST(0 AS bit)
              FROM dbo.ParishClergy AS pc
                   INNER JOIN dbo.UserDetails AS u ON u.Id = pc.UserId AND u.IsDeleted = 0
              WHERE pc.ParishId = @ParishId) AS x
             INNER JOIN dbo.Role AS r ON r.Id = x.RoleId
        ORDER BY x.IsParishPriest DESC, x.RoleId, x.Name;
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Parish360_Get
    @ParishId int,
    @UserId   int,
    @RoleId   int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today datetime2(0) = CAST(CAST(SYSDATETIME() AS date) AS datetime2(0));
    DECLARE @Found bit = CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0) THEN 1 ELSE 0 END;
    DECLARE @MemberRoleId int = 10, @PastorRoleId int = 6;
    DECLARE @MaxClergy int = 20, @MaxClusters int = 10, @MaxSacraments int = 5, @MaxActivities int = 5;
    -- A caller of role 10 sees only the register entries of the members of the own family (-1: no live member row in this parish, so none), as the register
    -- procedures. Two seeks: the member id from the filtered UX_Member_UserId (it covers Id; its IS NOT NULL is written out because a parameter alone does not
    -- match the filter), then the row by the key; the parish and the soft delete are checked on that one row.
    DECLARE @OwnFamilyId int;
    IF @RoleId = @MemberRoleId
    BEGIN
        DECLARE @OwnMemberId int, @OwnParishId int, @OwnDeleted bit;
        SELECT @OwnMemberId = m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.UserId IS NOT NULL;

        SELECT @OwnFamilyId = m.FamilyId, @OwnParishId = m.ParishId, @OwnDeleted = m.IsDeleted FROM Parish.Member AS m WHERE m.Id = @OwnMemberId;

        IF @OwnMemberId IS NULL OR @OwnParishId <> @ParishId OR @OwnDeleted = 1
            SET @OwnFamilyId = -1;
    END

    -- The features the role may read among those the page shows, then one flag per section (each list statement runs only when its flag is set).
    DECLARE @Readable TABLE (FeatureId int NOT NULL PRIMARY KEY);
    INSERT INTO @Readable (FeatureId)
    SELECT f.Id
    FROM Parish.ModuleFeature AS f
         LEFT JOIN Parish.ModuleRight AS pr ON pr.FeatureId = f.Id AND pr.ParishId = @ParishId AND pr.RoleId = @RoleId
         LEFT JOIN Parish.ModuleRight AS dr ON dr.FeatureId = f.Id AND dr.ParishId IS NULL AND dr.RoleId = @RoleId
    WHERE @Found = 1
      AND f.Id IN (9, 10, 11, 12, 14, 15, 34, 98, 101)
      AND f.IsActive = 1
      AND COALESCE(pr.AccessRight, dr.AccessRight) IN (1, 2);

    DECLARE @CanReadClergy bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 101) THEN 1 ELSE 0 END,
            @CanReadClusters bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 34) THEN 1 ELSE 0 END,
            @CanReadActivities bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 98) THEN 1 ELSE 0 END,
            @CanReadBaptisms bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 9) THEN 1 ELSE 0 END,
            @CanReadEucharists bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 10) THEN 1 ELSE 0 END,
            @CanReadConfirmations bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 11) THEN 1 ELSE 0 END,
            @CanReadMatrimonies bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 12) THEN 1 ELSE 0 END,
            @CanReadAnointings bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 14) THEN 1 ELSE 0 END,
            @CanReadFunerals bit = CASE WHEN EXISTS (SELECT 1 FROM @Readable WHERE FeatureId = 15) THEN 1 ELSE 0 END;

    -- 1 the parish header (the columns of the dashboard header)
    SELECT p.Name AS ParishName, p.Patron, p.AddressLine1, p.AddressLine2, p.City, st.Name AS StateName, p.ZipCode, c.Name AS CountryName,
           d.Name AS DioceseName, v.Name AS VicariateName, p.StartedOn, p.EstablishedOn, p.Mobile, p.Email,
           NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName, u.Email AS PastorEmail, up.Mobile AS PastorMobile,
           p.LogoFileName
    FROM dbo.Parish AS p
         INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
         LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId AND v.IsDeleted = 0
         LEFT JOIN dbo.State AS st ON st.Id = p.StateId
         LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
         LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId AND u.IsDeleted = 0
         LEFT JOIN Parish.UserProfile AS up ON up.UserId = u.Id
    WHERE @Found = 1 AND p.Id = @ParishId;

    -- 2 the access row
    SELECT @CanReadClergy AS CanReadClergy, @CanReadClusters AS CanReadClusters, @CanReadActivities AS CanReadActivities, @CanReadBaptisms AS CanReadBaptisms,
           @CanReadEucharists AS CanReadEucharists, @CanReadConfirmations AS CanReadConfirmations, @CanReadMatrimonies AS CanReadMatrimonies,
           @CanReadAnointings AS CanReadAnointings, @CanReadFunerals AS CanReadFunerals
    WHERE @Found = 1;

    -- 3 the counts (every caller of the page)
    SELECT n.MissionParishes, n.Families, n.Members, n.Councils, n.Associations, n.Communities, n.BaseCommunities, n.Programs, n.Institutions
    FROM Parish.fn_ParishCounts(@ParishId) AS n
    WHERE @Found = 1;

    -- 4 the clergy: the parish priest first ('Parish Priest', IsParishPriest 1), then the clergy (pastors, associate and assistant pastors) by role and name
    SELECT TOP (@MaxClergy) x.UserId, x.Name, x.Email, x.RoleId, CASE WHEN x.IsParishPriest = 1 THEN N'Parish Priest' ELSE r.Name END AS RoleName, x.IsParishPriest
    FROM (SELECT pa.Id AS UserId, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS Name, pa.Email, @PastorRoleId AS RoleId, CAST(1 AS bit) AS IsParishPriest
          FROM dbo.Parish AS p
               INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0
          WHERE p.Id = @ParishId AND p.IsDeleted = 0
          UNION ALL
          SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), u.Email, pc.RoleId, CAST(0 AS bit)
          FROM dbo.ParishClergy AS pc
               INNER JOIN dbo.UserDetails AS u ON u.Id = pc.UserId AND u.IsDeleted = 0
          WHERE pc.ParishId = @ParishId) AS x
         INNER JOIN dbo.Role AS r ON r.Id = x.RoleId
    WHERE @CanReadClergy = 1
    ORDER BY x.IsParishPriest DESC, x.RoleId, x.Name, x.UserId;

    -- 5 the clusters: the mission parishes
    SELECT TOP (@MaxClusters) m.Id, m.Code, m.Name, m.Patron, m.City
    FROM dbo.Parish AS m
    WHERE @CanReadClusters = 1 AND m.MainParishId = @ParishId AND m.IsDeleted = 0
    ORDER BY m.Name, m.Id;

    -- 6 the recent sacraments. A staff caller (@OwnFamilyId NULL): the latest entries of the register by its list index. A caller of role 10: the latest
    --   entries of the live members of the own family, found through the member indexes of the registers (a handful of rows), never by reading the register.
    DECLARE @Sacraments TABLE (FeatureId int NOT NULL, Id int NOT NULL, Name nvarchar(250) NOT NULL, SacramentDate date NOT NULL, PRIMARY KEY (FeatureId, Id));
    DECLARE @OwnMembers TABLE (Id int NOT NULL PRIMARY KEY);
    IF @OwnFamilyId IS NOT NULL
        INSERT INTO @OwnMembers (Id) SELECT m.Id FROM Parish.Member AS m WHERE m.FamilyId = @OwnFamilyId AND m.IsDeleted = 0;

    IF @CanReadBaptisms = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 9, b.Id, LTRIM(RTRIM(b.FirstName + N' ' + b.LastName)), b.BaptismDate
        FROM Parish.Baptism AS b WHERE b.ParishId = @ParishId AND b.IsDeleted = 0 ORDER BY b.BaptismDate DESC, b.Id DESC;
    IF @CanReadBaptisms = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 9, b.Id, LTRIM(RTRIM(b.FirstName + N' ' + b.LastName)), b.BaptismDate
        FROM @OwnMembers AS o INNER JOIN Parish.Baptism AS b ON b.MemberId = o.Id AND b.MemberId IS NOT NULL AND b.IsDeleted = 0
        WHERE b.ParishId = @ParishId ORDER BY b.BaptismDate DESC, b.Id DESC;

    IF @CanReadEucharists = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 10, e.Id, LTRIM(RTRIM(e.FirstName + N' ' + e.LastName)), e.EucharistDate
        FROM Parish.Eucharist AS e WHERE e.ParishId = @ParishId AND e.IsDeleted = 0 ORDER BY e.EucharistDate DESC, e.Id DESC;
    IF @CanReadEucharists = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 10, e.Id, LTRIM(RTRIM(e.FirstName + N' ' + e.LastName)), e.EucharistDate
        FROM @OwnMembers AS o INNER JOIN Parish.Eucharist AS e ON e.MemberId = o.Id AND e.MemberId IS NOT NULL AND e.IsDeleted = 0
        WHERE e.ParishId = @ParishId ORDER BY e.EucharistDate DESC, e.Id DESC;

    IF @CanReadConfirmations = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 11, c.Id, LTRIM(RTRIM(c.FirstName + N' ' + c.LastName)), c.ConfirmationDate
        FROM Parish.Confirmation AS c WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 ORDER BY c.ConfirmationDate DESC, c.Id DESC;
    IF @CanReadConfirmations = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 11, c.Id, LTRIM(RTRIM(c.FirstName + N' ' + c.LastName)), c.ConfirmationDate
        FROM @OwnMembers AS o INNER JOIN Parish.Confirmation AS c ON c.MemberId = o.Id AND c.MemberId IS NOT NULL AND c.IsDeleted = 0
        WHERE c.ParishId = @ParishId ORDER BY c.ConfirmationDate DESC, c.Id DESC;

    IF @CanReadMatrimonies = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 12, x.Id,
               LTRIM(RTRIM(x.GroomFirstName + N' ' + x.GroomLastName)) + N' & ' + LTRIM(RTRIM(x.BrideFirstName + N' ' + x.BrideLastName)), x.MarriageDate
        FROM Parish.Matrimony AS x WHERE x.ParishId = @ParishId AND x.IsDeleted = 0 ORDER BY x.MarriageDate DESC, x.Id DESC;
    IF @CanReadMatrimonies = 1 AND @OwnFamilyId IS NOT NULL
    BEGIN
        -- the marriages whose groom or bride is of the own family, first (two seeks per member), then their rows
        DECLARE @OwnMarriages TABLE (Id int NOT NULL PRIMARY KEY);
        INSERT INTO @OwnMarriages (Id)
        SELECT g.Id FROM @OwnMembers AS o INNER JOIN Parish.Matrimony AS g ON g.GroomMemberId = o.Id AND g.GroomMemberId IS NOT NULL AND g.IsDeleted = 0
        UNION
        SELECT w.Id FROM @OwnMembers AS o INNER JOIN Parish.Matrimony AS w ON w.BrideMemberId = o.Id AND w.BrideMemberId IS NOT NULL AND w.IsDeleted = 0;

        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 12, x.Id,
               LTRIM(RTRIM(x.GroomFirstName + N' ' + x.GroomLastName)) + N' & ' + LTRIM(RTRIM(x.BrideFirstName + N' ' + x.BrideLastName)), x.MarriageDate
        FROM @OwnMarriages AS k INNER JOIN Parish.Matrimony AS x ON x.Id = k.Id
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
        ORDER BY x.MarriageDate DESC, x.Id DESC;
    END

    IF @CanReadAnointings = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 14, a.Id, LTRIM(RTRIM(a.FirstName + N' ' + a.LastName)), a.AnointingDate
        FROM Parish.AnointingOfTheSick AS a WHERE a.ParishId = @ParishId AND a.IsDeleted = 0 ORDER BY a.AnointingDate DESC, a.Id DESC;
    IF @CanReadAnointings = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 14, a.Id, LTRIM(RTRIM(a.FirstName + N' ' + a.LastName)), a.AnointingDate
        FROM @OwnMembers AS o INNER JOIN Parish.AnointingOfTheSick AS a ON a.MemberId = o.Id AND a.MemberId IS NOT NULL AND a.IsDeleted = 0
        WHERE a.ParishId = @ParishId ORDER BY a.AnointingDate DESC, a.Id DESC;

    IF @CanReadFunerals = 1 AND @OwnFamilyId IS NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 15, fu.Id, LTRIM(RTRIM(fu.FirstName + N' ' + fu.LastName)), fu.DateOfDeath
        FROM Parish.Funeral AS fu WHERE fu.ParishId = @ParishId AND fu.IsDeleted = 0 ORDER BY fu.DateOfDeath DESC, fu.Id DESC;
    IF @CanReadFunerals = 1 AND @OwnFamilyId IS NOT NULL
        INSERT INTO @Sacraments (FeatureId, Id, Name, SacramentDate)
        SELECT TOP (@MaxSacraments) 15, fu.Id, LTRIM(RTRIM(fu.FirstName + N' ' + fu.LastName)), fu.DateOfDeath
        FROM @OwnMembers AS o INNER JOIN Parish.Funeral AS fu ON fu.MemberId = o.Id AND fu.MemberId IS NOT NULL AND fu.IsDeleted = 0
        WHERE fu.ParishId = @ParishId ORDER BY fu.DateOfDeath DESC, fu.Id DESC;

    SELECT s.FeatureId, s.Id, s.Name, s.SacramentDate
    FROM @Sacraments AS s
    ORDER BY s.FeatureId, s.SacramentDate DESC, s.Id DESC;

    -- 7 the upcoming activities of every kind
    SELECT TOP (@MaxActivities) a.Id, a.ParentKind, a.ParentId,
           CASE a.ParentKind WHEN 0 THEN p.Name WHEN 5 THEN b.Name WHEN 6 THEN g.Name ELSE mi.Name END AS ParentName,
           a.Title, a.StartsAt, a.Status
    FROM Parish.Activity AS a
         INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId
         LEFT JOIN Parish.vw_Ministry AS mi ON a.ParentKind IN (1, 2, 4) AND mi.Id = a.ParentId AND mi.IsDeleted = 0
         LEFT JOIN Parish.BaseCommunity AS b ON a.ParentKind = 5 AND b.Id = a.ParentId AND b.IsDeleted = 0
         LEFT JOIN Parish.ParishProgram AS g ON a.ParentKind = 6 AND g.Id = a.ParentId AND g.IsDeleted = 0
    WHERE @CanReadActivities = 1 AND a.ParishId = @ParishId AND a.IsDeleted = 0 AND a.StartsAt >= @Today
      AND (a.ParentKind = 0 OR mi.Id IS NOT NULL OR b.Id IS NOT NULL OR g.Id IS NOT NULL)
    ORDER BY a.StartsAt, a.Id;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Report_Directory
    @ActionId       int,
    @ParishId       int,
    @DirectoryType  tinyint       = NULL,
    @FamilyId       int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
    DECLARE @PastorRoleId int = 6;

    IF @ActionId = 1 AND @DirectoryType IN (1, 2)
    BEGIN
        DECLARE @Active bit = CASE WHEN @DirectoryType = 1 THEN 1 ELSE 0 END;

        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0 AND m.IsActive = @Active
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) LIKE @SearchPattern OR m.FirstName + N' ' + m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR CASE m.Gender WHEN 0 THEN N'Male' WHEN 1 THEN N'Female' END LIKE @SearchPattern OR CASE m.MaritalStatus WHEN 1 THEN N'Single' WHEN 2 THEN N'Married' END LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR m.Email LIKE @SearchPattern OR CONVERT(varchar(10), m.DateOfBirth, 101) LIKE @SearchPattern OR CASE WHEN m.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'familyName' AND @SortDescending = 0 THEN f.Name END ASC,
                 CASE WHEN @SortBy = N'familyName' AND @SortDescending = 1 THEN f.Name END DESC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN m.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN m.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.FirstName END DESC,
                 m.LastName ASC,
                 m.FirstName ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) AS Name, f.Name AS FamilyName,
               CAST(NULL AS nvarchar(250)) AS HeadName, m.Gender, m.MaritalStatus, CAST(NULL AS nvarchar(50)) AS Position, m.Mobile, m.Email, m.DateOfBirth,
               CAST(NULL AS int) AS MemberCount, m.CreatedAt AS RegisteredOn, m.IsActive
        FROM @Page AS pg
             INNER JOIN Parish.Member AS m ON m.Id = pg.Id
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0 AND m.IsActive = @Active
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) LIKE @SearchPattern OR m.FirstName + N' ' + m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR CASE m.Gender WHEN 0 THEN N'Male' WHEN 1 THEN N'Female' END LIKE @SearchPattern OR CASE m.MaritalStatus WHEN 1 THEN N'Single' WHEN 2 THEN N'Married' END LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR m.Email LIKE @SearchPattern OR CONVERT(varchar(10), m.DateOfBirth, 101) LIKE @SearchPattern OR CASE WHEN m.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 1 AND @DirectoryType IN (3, 4)
    BEGIN
        DECLARE @ReligiousRoleId int = CASE WHEN @DirectoryType = 3 THEN 8 ELSE 9 END;

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM dbo.ReligiousPerson AS r
             INNER JOIN dbo.Designation AS dg ON dg.Id = r.DesignationId
        WHERE r.ParishId = @ParishId AND r.RoleId = @ReligiousRoleId AND r.IsDeleted = 0
          AND (@SearchPattern IS NULL OR LTRIM(RTRIM(r.LastName + N', ' + r.FirstName + N' ' + ISNULL(r.MiddleName, N''))) LIKE @SearchPattern OR r.FirstName + N' ' + r.LastName LIKE @SearchPattern OR dg.Name LIKE @SearchPattern OR r.Mobile LIKE @SearchPattern OR r.Email LIKE @SearchPattern OR CONVERT(varchar(10), r.DateOfBirth, 101) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'position' AND @SortDescending = 0 THEN dg.Name END ASC,
                 CASE WHEN @SortBy = N'position' AND @SortDescending = 1 THEN dg.Name END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.FirstName END DESC,
                 r.LastName ASC,
                 r.FirstName ASC,
                 r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, CAST(NULL AS nvarchar(20)) AS Code, LTRIM(RTRIM(r.LastName + N', ' + r.FirstName + N' ' + ISNULL(r.MiddleName, N''))) AS Name,
               CAST(NULL AS nvarchar(100)) AS FamilyName, CAST(NULL AS nvarchar(250)) AS HeadName, CAST(NULL AS tinyint) AS Gender, CAST(NULL AS tinyint) AS MaritalStatus,
               dg.Name AS Position, r.Mobile, r.Email, r.DateOfBirth, CAST(NULL AS int) AS MemberCount, r.CreatedAt AS RegisteredOn, CAST(1 AS bit) AS IsActive
        FROM @Page AS pg
             INNER JOIN dbo.ReligiousPerson AS r ON r.Id = pg.Id
             INNER JOIN dbo.Designation AS dg ON dg.Id = r.DesignationId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.ReligiousPerson AS r
             INNER JOIN dbo.Designation AS dg ON dg.Id = r.DesignationId
        WHERE r.ParishId = @ParishId AND r.RoleId = @ReligiousRoleId AND r.IsDeleted = 0
          AND (@SearchPattern IS NULL OR LTRIM(RTRIM(r.LastName + N', ' + r.FirstName + N' ' + ISNULL(r.MiddleName, N''))) LIKE @SearchPattern OR r.FirstName + N' ' + r.LastName LIKE @SearchPattern OR dg.Name LIKE @SearchPattern OR r.Mobile LIKE @SearchPattern OR r.Email LIKE @SearchPattern OR CONVERT(varchar(10), r.DateOfBirth, 101) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 1 AND @DirectoryType = 5
    BEGIN
        -- The parish priest is shown as 'Parish Priest' and sorted first (SortRank 0); a clergy row by its role name (a role-6 row 'Pastor') and role id.
        DECLARE @Clergy TABLE (UserId int NOT NULL PRIMARY KEY, RoleId int NOT NULL, SortRank int NOT NULL, Position nvarchar(50) NOT NULL);
        INSERT INTO @Clergy (UserId, RoleId, SortRank, Position)
        SELECT p.PastorId, @PastorRoleId, 0, N'Parish Priest' FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0 AND p.PastorId IS NOT NULL;
        INSERT INTO @Clergy (UserId, RoleId, SortRank, Position)
        SELECT g.UserId, g.RoleId, g.RoleId, r.Name
        FROM (SELECT pc.UserId, MIN(pc.RoleId) AS RoleId
              FROM dbo.ParishClergy AS pc
                   INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0
              WHERE pc.ParishId = @ParishId AND NOT EXISTS (SELECT 1 FROM @Clergy AS c WHERE c.UserId = pc.UserId)
              GROUP BY pc.UserId) AS g
             INNER JOIN dbo.Role AS r ON r.Id = g.RoleId;

        INSERT INTO @Page (Id)
        SELECT u.Id
        FROM @Clergy AS c
             INNER JOIN dbo.UserDetails AS u ON u.Id = c.UserId AND u.IsDeleted = 0
             LEFT JOIN Parish.UserProfile AS up ON up.UserId = u.Id
        WHERE @SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR LTRIM(RTRIM(u.LastName + N', ' + u.FirstName)) LIKE @SearchPattern OR u.FirstName + N' ' + u.LastName LIKE @SearchPattern OR c.Position LIKE @SearchPattern OR up.Mobile LIKE @SearchPattern OR u.Email LIKE @SearchPattern
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN u.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN u.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN u.FirstName END DESC,
                 CASE WHEN @SortBy = N'position' AND @SortDescending = 1 THEN c.SortRank END DESC,
                 c.SortRank ASC,
                 u.LastName ASC,
                 u.FirstName ASC,
                 u.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT u.Id, CAST(NULL AS nvarchar(20)) AS Code,
               CASE WHEN NULLIF(LTRIM(RTRIM(u.LastName)), N'') IS NULL THEN u.FirstName ELSE u.LastName + N', ' + u.FirstName END AS Name, CAST(NULL AS nvarchar(100)) AS FamilyName,
               CAST(NULL AS nvarchar(250)) AS HeadName, CAST(NULL AS tinyint) AS Gender, CAST(NULL AS tinyint) AS MaritalStatus, c.Position, up.Mobile, u.Email,
               CAST(NULL AS date) AS DateOfBirth, CAST(NULL AS int) AS MemberCount, CAST(NULL AS datetime2(3)) AS RegisteredOn, CAST(1 AS bit) AS IsActive
        FROM @Page AS pg
             INNER JOIN @Clergy AS c ON c.UserId = pg.Id
             INNER JOIN dbo.UserDetails AS u ON u.Id = c.UserId
             LEFT JOIN Parish.UserProfile AS up ON up.UserId = u.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM @Clergy AS c
             INNER JOIN dbo.UserDetails AS u ON u.Id = c.UserId AND u.IsDeleted = 0
             LEFT JOIN Parish.UserProfile AS up ON up.UserId = u.Id
        WHERE @SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR LTRIM(RTRIM(u.LastName + N', ' + u.FirstName)) LIKE @SearchPattern OR u.FirstName + N' ' + u.LastName LIKE @SearchPattern OR c.Position LIKE @SearchPattern OR up.Mobile LIKE @SearchPattern OR u.Email LIKE @SearchPattern;
        RETURN;
    END

    IF @ActionId = 1 AND @DirectoryType = 6
    BEGIN
        INSERT INTO @Page (Id)
        SELECT f.Id
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR CASE WHEN f.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern OR f.HomePhone LIKE @SearchPattern OR CONVERT(varchar(10), f.RegisteredOn, 101) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.Member AS sh WHERE sh.Id = f.HeadMemberId AND sh.IsDeleted = 0 AND LTRIM(RTRIM(sh.LastName + N', ' + sh.FirstName + N' ' + ISNULL(sh.MiddleName, N''))) LIKE @SearchPattern OR sh.FirstName + N' ' + sh.LastName LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.Member AS sx WHERE sx.FamilyId = f.Id AND sx.IsDeleted = 0 AND sx.IsArchived = 0) AS nvarchar(20)) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN f.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN f.Code END DESC,
                 CASE WHEN @SortBy = N'registeredOn' AND @SortDescending = 0 THEN f.RegisteredOn END ASC,
                 CASE WHEN @SortBy = N'registeredOn' AND @SortDescending = 1 THEN f.RegisteredOn END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN f.Name END DESC,
                 f.Name ASC,
                 f.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT f.Id, f.Code, f.Name, CAST(NULL AS nvarchar(100)) AS FamilyName,
               LTRIM(RTRIM(h.LastName + N', ' + h.FirstName + N' ' + ISNULL(h.MiddleName, N''))) AS HeadName, CAST(NULL AS tinyint) AS Gender,
               CAST(NULL AS tinyint) AS MaritalStatus, CAST(NULL AS nvarchar(50)) AS Position, f.HomePhone AS Mobile, f.Email, CAST(NULL AS date) AS DateOfBirth,
               (SELECT COUNT(1) FROM Parish.Member AS x WHERE x.FamilyId = f.Id AND x.IsDeleted = 0 AND x.IsArchived = 0) AS MemberCount,
               CAST(f.RegisteredOn AS datetime2(3)) AS RegisteredOn, f.IsActive
        FROM @Page AS pg
             INNER JOIN Parish.Family AS f ON f.Id = pg.Id
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId AND h.IsDeleted = 0
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR CASE WHEN f.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern OR f.HomePhone LIKE @SearchPattern OR CONVERT(varchar(10), f.RegisteredOn, 101) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.Member AS sh WHERE sh.Id = f.HeadMemberId AND sh.IsDeleted = 0 AND LTRIM(RTRIM(sh.LastName + N', ' + sh.FirstName + N' ' + ISNULL(sh.MiddleName, N''))) LIKE @SearchPattern OR sh.FirstName + N' ' + sh.LastName LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.Member AS sx WHERE sx.FamilyId = f.Id AND sx.IsDeleted = 0 AND sx.IsArchived = 0) AS nvarchar(20)) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 1
    BEGIN
        -- An unknown type: an empty page and a zero count (the validator refuses it first).
        SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
        SELECT 0 AS TotalCount;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        SELECT f.Id, f.Code, f.Name, LTRIM(RTRIM(h.LastName + N', ' + h.FirstName + N' ' + ISNULL(h.MiddleName, N''))) AS HeadName, f.HomePhone, f.Email,
               f.RegisteredOn, f.IsActive
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId AND h.IsDeleted = 0
        WHERE f.Id = @FamilyId AND f.ParishId = @ParishId AND f.IsDeleted = 0;

        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) AS Name, m.DateOfBirth, m.Gender,
               rt.Name AS Relationship, m.Mobile, m.Email, m.IsActive, CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead
        FROM Parish.Family AS f
             INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0
             INNER JOIN Parish.RelationshipType AS rt ON rt.Id = m.RelationshipTypeId
        WHERE f.Id = @FamilyId AND f.ParishId = @ParishId AND f.IsDeleted = 0
        ORDER BY CASE WHEN f.HeadMemberId = m.Id THEN 0 ELSE 1 END, m.DateOfBirth, m.Id;
        RETURN;
    END
END
GO
