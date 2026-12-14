-- Parish page redesign (owner request 2026-12-10, after the prototype https://demo.optionc.com/parish/parish-profile.html): the Parish page (feature 33,
-- ParishProfile/GetParishProfile) now shows, besides the parish, its clergy and its office timings, the mass schedule, the active ministries and the staff
-- directory, as the prototype does.
--
-- Parish.usp_ParishProfile_Manage  re-created from 863 (the text of 863 unchanged) with ActionId 1 (get): + result set 5 the mass schedule of the parish
--                                  church (recurring schedules and dated ones from today, one row per time: type, days, date, description, time, place,
--                                  language, note), 6 the active ministries (Kind, name), 7 the active staff (name, designation = the primary role, the
--                                  contact e-mail only, never the sign-in e-mail): the reads of Parish.usp_MyParishProfile_Get result sets 3 to 5 (script 862).
--                                  Result sets 1 to 4 and ActionIds 2 to 5 unchanged.
-- Depends on: 089 (mass schedule), 100 (vw_Ministry), 070 (Staff), 863.
-- Order rule: do not run 061, 615 or 863 after this script without running this script again (they re-create the procedure without these result sets).
-- Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: none new; the reads use IX_MassSchedule_ParishId, IX_Association_List / IX_Council_List and the community list index, IX_Staff_List (as
-- script 860); each list is one parish's, bounded, not paged.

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

        -- The office periods of the parish (script 862, kept on Worship Settings), by day and time; a day without a period is closed.
        SELECT ot.DayId, md.Name AS DayName, ot.OpensAt, ot.ClosesAt
        FROM Parish.ParishOfficeTiming AS ot
             INNER JOIN Parish.MassDay AS md ON md.Id = ot.DayId
        WHERE ot.ParishId = @ParishId
        ORDER BY ot.DayId, ot.OpensAt;

        -- Script 865: the mass schedule of the parish church (the recurring schedules and the dated ones from today; one row per time), the active
        -- ministries (Kind 1 association, 2 council, 4 community) and the active staff (the role as the designation, the contact e-mail only, never the
        -- sign-in e-mail); the same reads as Parish.usp_MyParishProfile_Get result sets 3 to 5.
        DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);

        SELECT mt.Id, s.TypeId, t.Name AS TypeName,
               (SELECT STRING_AGG(md.Name, N', ') WITHIN GROUP (ORDER BY md.Id) FROM Parish.MassScheduleDay AS sd INNER JOIN Parish.MassDay AS md ON md.Id = sd.DayId
                WHERE sd.ScheduleId = s.Id) AS Days,
               s.ScheduleDate, s.Description, mt.StartsAt, mp.Name AS PlaceName, l.Name AS LanguageName, mt.Note
        FROM Parish.MassSchedule AS s
             INNER JOIN Parish.MassType AS t ON t.Id = s.TypeId
             INNER JOIN Parish.MassScheduleTime AS mt ON mt.ScheduleId = s.Id
             INNER JOIN Parish.MassPlace AS mp ON mp.Id = mt.PlaceId
             INNER JOIN dbo.Language AS l ON l.Id = mt.LanguageId
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND (s.ScheduleDate IS NULL OR s.ScheduleDate >= @Today)
        ORDER BY s.TypeId, (SELECT MIN(sd.DayId) FROM Parish.MassScheduleDay AS sd WHERE sd.ScheduleId = s.Id), s.ScheduleDate, mt.StartsAt, s.Id, mt.RowNo;

        SELECT mi.Id, mi.Kind, mi.Name
        FROM Parish.vw_Ministry AS mi
        WHERE mi.ParishId = @ParishId AND mi.IsActive = 1 AND mi.IsDeleted = 0
        ORDER BY mi.Name, mi.Kind, mi.Id;

        SELECT st.UserId AS Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, r.Name AS Designation, st.ContactEmail AS Email
        FROM Parish.Staff AS st
             INNER JOIN dbo.UserDetails AS u ON u.Id = st.UserId AND u.IsDeleted = 0 AND u.IsActive = 1
             LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        WHERE st.ParishId = @ParishId AND st.IsArchived = 0 AND st.IsDeleted = 0
        ORDER BY u.FirstName, u.LastName, st.UserId;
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
