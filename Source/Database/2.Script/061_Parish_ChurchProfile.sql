-- The Church Profile pages of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 2.1 to 2.4 and 2.7, phase 2): the diocese and the
-- vicariate of the signed-in parish (read only), the parish profile with its clergy, logo and mission parishes, the edit of the profile, and the
-- current pastors. Two procedures over the shared dbo tables (no new table: dbo.Parish, dbo.ParishClergy, dbo.Diocese, dbo.Vicariate of script 013
-- and earlier hold everything the legacy pages showed, except the counters of the people, ministry and institute modules that come with their phases).
-- Replaces the legacy [Parish].[GetDioceseDetailsInChurchProfile] (counted the members of every diocese and the inactive councils, failed on two
-- bishop messages), [Parish].[GetvicariatesProfile] (threw when the parish had no vicariate), [dbo].[GetParishProfileById] (one XML document with a
-- scalar function per counter), [Diocese].[GetParishDetails] (5) and [Diocese].[SaveParishDetails] (@IsFromParish = 1: the diocese and the
-- settings editable from the parish, the pastor xref tables deleted and re-inserted from comma lists, no transaction), [Parish].[PastorHistory].
-- Parish.usp_ChurchProfile_Get: @ActionId
--   1 = the diocese of the parish (DefaultNumber.One): one row with the bishop and the parish, mission parish and vicariate counts; none when the parish is gone
--   2 = the vicariate of the parish (Two): one row with the vicar and the counts; none when the parish has no vicariate
-- Parish.usp_ParishProfile_Manage: @ActionId, in ascending order with no gaps; @ParishId is always the signed-in user's parish (from the token):
--   1 = get (One)                      three result sets: the parish with its names and HasLogo; the clergy (the pastor first, then dbo.ParishClergy by role);
--                                      the mission parishes (Id, Code, Name, Patron, City)
--   2 = update (Two)                   one row: Result 1 done, 0 parish gone, -2 pastor or clergy not valid, -5 vicariate not of the diocese, -6 state not in the
--                                      country, -8 state required, -97 e-mail used by another parish; PreviousLogoFileName (the file the service removes when a
--                                      new logo was stored or @RemoveLogo = 1). The code and the diocese are never changed; the clergy rows are replaced in the
--                                      transaction; the pastor's dbo.UserDetails.ParishId is set to the parish.
--   3 = options (Three)                vicariates of the diocese; pastor candidates (active Pastor-role users of the diocese without another parish, plus the
--                                      current pastor); clergy candidates (active Pastor, Associate Pastor and Assistant Pastor users of the diocese); countries
--                                      with HasStates; states
--   4 = logo file name (Four)          the LogoFileName of the parish, for the image answer
--   5 = pastors (Five)                 the current pastor and clergy with their role names and e-mail (the Our Pastors page; the history of past pastors comes
--                                      with the priest history of the Diocese portal)
-- Depends on: 013_dbo_Parish.sql, 033_dbo_Parish_AcutisAdmin.sql, 037_dbo_Parish_StateOptional.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: PK_Parish, IX_Parish_MainParishId (the mission parishes and the counts), IX_Parish_VicariateId, IX_Parish_PastorId, IX_UserDetails_* of the roles.
-- Plan check: see .claude/phases/Parish/phase-2-church-profile/TEST.md.

CREATE OR ALTER PROCEDURE Parish.usp_ChurchProfile_Get
    @ActionId int,
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId = 1
    BEGIN
        SELECT d.Id AS DioceseId,
               d.Code,
               d.Name,
               d.Motto,
               d.StartedOn,
               d.EstablishedOn,
               d.AddressLine1,
               d.AddressLine2,
               d.City,
               s.Name AS StateName,
               d.ZipCode,
               c.Name AS CountryName,
               d.Email,
               d.Mobile,
               d.Phone,
               d.Fax,
               d.Website,
               d.History,
               LTRIM(RTRIM(ISNULL(b.FirstName, N'') + N' ' + ISNULL(b.LastName, N''))) AS BishopName,
               b.Email AS BishopEmail,
               (SELECT COUNT(1) FROM dbo.Parish AS x WHERE x.DioceseId = d.Id AND x.MainParishId IS NULL AND x.IsDeleted = 0) AS ParishCount,
               (SELECT COUNT(1) FROM dbo.Parish AS x WHERE x.DioceseId = d.Id AND x.MainParishId IS NOT NULL AND x.IsDeleted = 0) AS MissionParishCount,
               (SELECT COUNT(1) FROM dbo.Vicariate AS x WHERE x.DioceseId = d.Id AND x.IsDeleted = 0) AS VicariateCount
        FROM dbo.Parish AS p
             INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
             LEFT JOIN dbo.State AS s ON s.Id = d.StateId
             LEFT JOIN dbo.Country AS c ON c.Id = d.CountryId
             LEFT JOIN dbo.UserDetails AS b ON b.Id = d.BishopId AND b.IsDeleted = 0
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        SELECT v.Id AS VicariateId,
               v.Code,
               v.Name,
               d.Name AS DioceseName,
               LTRIM(RTRIM(ISNULL(vc.FirstName, N'') + N' ' + ISNULL(vc.LastName, N''))) AS VicarName,
               vc.Email AS VicarEmail,
               v.StartedOn,
               v.EstablishedOn,
               v.Mobile,
               v.Landline,
               v.Email,
               v.Notes,
               (SELECT COUNT(1) FROM dbo.Parish AS x WHERE x.VicariateId = v.Id AND x.MainParishId IS NULL AND x.IsDeleted = 0) AS ParishCount,
               (SELECT COUNT(1) FROM dbo.Parish AS x WHERE x.VicariateId = v.Id AND x.MainParishId IS NOT NULL AND x.IsDeleted = 0) AS MissionParishCount
        FROM dbo.Parish AS p
             INNER JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId AND v.IsDeleted = 0
             INNER JOIN dbo.Diocese AS d ON d.Id = v.DioceseId
             LEFT JOIN dbo.UserDetails AS vc ON vc.Id = v.VicarId AND vc.IsDeleted = 0
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END
END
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
    @UpdatedBy          int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12;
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

        SELECT x.UserId, x.Name, x.Email, x.RoleId, r.Name AS RoleName
        FROM (SELECT pa.Id AS UserId, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS Name, pa.Email, @PastorRoleId AS RoleId, 0 AS SortKey
              FROM dbo.Parish AS p
                   INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0
              WHERE p.Id = @ParishId
              UNION ALL
              SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), u.Email, pc.RoleId, 1
              FROM dbo.ParishClergy AS pc
                   INNER JOIN dbo.UserDetails AS u ON u.Id = pc.UserId AND u.IsDeleted = 0
              WHERE pc.ParishId = @ParishId) AS x
             INNER JOIN dbo.Role AS r ON r.Id = x.RoleId
        ORDER BY x.SortKey, x.RoleId, x.Name;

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

        DECLARE @Clergy TABLE (UserId int NOT NULL, RoleId int NOT NULL, PRIMARY KEY (UserId, RoleId));
        INSERT INTO @Clergy (UserId, RoleId)
        SELECT DISTINCT TRY_CAST(j.value AS int), @AssociatePastorRoleId FROM OPENJSON(ISNULL(@AssociatePastorIds, N'[]')) AS j
        UNION
        SELECT DISTINCT TRY_CAST(j.value AS int), @AssistantPastorRoleId FROM OPENJSON(ISNULL(@AssistantPastorIds, N'[]')) AS j;

        -- The pastor: an active Pastor-role user of the diocese who is not the pastor or clergy of another parish, and not also chosen as clergy.
        IF @PastorId IS NOT NULL
           AND (NOT EXISTS (SELECT 1
                            FROM dbo.UserDetails AS u
                            WHERE u.Id = @PastorId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                              AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId)))
                OR EXISTS (SELECT 1 FROM dbo.Parish WHERE PastorId = @PastorId AND Id <> @ParishId AND IsDeleted = 0)
                OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = @PastorId AND pc.ParishId <> @ParishId)
                OR EXISTS (SELECT 1 FROM @Clergy WHERE UserId = @PastorId))
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        -- The clergy: active Pastor, Associate Pastor or Assistant Pastor users of the diocese.
        IF EXISTS (SELECT 1
                   FROM @Clergy AS c
                   WHERE c.UserId IS NULL
                      OR NOT EXISTS (SELECT 1
                                     FROM dbo.UserDetails AS u
                                     WHERE u.Id = c.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                       AND (u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
                                            OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)))))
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

            DELETE FROM dbo.ParishClergy WHERE ParishId = @ParishId;
            INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy)
            SELECT @ParishId, c.UserId, c.RoleId, @UpdatedBy FROM @Clergy AS c;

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
        SELECT x.UserId, x.Name, x.Email, x.RoleId, r.Name AS RoleName
        FROM (SELECT pa.Id AS UserId, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS Name, pa.Email, @PastorRoleId AS RoleId, 0 AS SortKey
              FROM dbo.Parish AS p
                   INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0
              WHERE p.Id = @ParishId AND p.IsDeleted = 0
              UNION ALL
              SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), u.Email, pc.RoleId, 1
              FROM dbo.ParishClergy AS pc
                   INNER JOIN dbo.UserDetails AS u ON u.Id = pc.UserId AND u.IsDeleted = 0
              WHERE pc.ParishId = @ParishId) AS x
             INNER JOIN dbo.Role AS r ON r.Id = x.RoleId
        ORDER BY x.SortKey, x.RoleId, x.Name;
        RETURN;
    END
END
GO
