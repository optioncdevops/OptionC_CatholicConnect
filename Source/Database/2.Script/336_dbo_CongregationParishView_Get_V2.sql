-- Religious Congregations, phase RC5: dbo.usp_CongregationParishView_Get version 2 (version 1 is in 334_dbo_CongregationParishView_Get.sql, applied, not edited; its header
-- describes every action, parameter and result). Found by the plan check of RC5 (db-plan-330-work-parish-view.sql: 10 dioceses, 1,000 presences, 100,000 works, 210,000
-- assignments, 1,000 parish institutions): the name step of action 2 hash-joined Parish.Institution, dbo.Congregation and dbo.CongregationPresence with a scan of every row of
-- every diocese (35 + 5 + 4 reads, growing with every institution and presence of the system), and the name step of action 1 scanned dbo.CongregationPresence (11 reads).
-- Version 2 reads the names of the few rows of the parish by seeks (CROSS / OUTER APPLY on the primary keys, OPTION (RECOMPILE, LOOP JOIN) on these two statements: the
-- rows come from the parish's own index seeks and are few, so a nested loop is always the cheaper join) and lets each step recompile with the real row count of its table
-- variable. Same parameters, columns, rows and order; every other statement is the text of version 1.
-- Depends on: 334_dbo_CongregationParishView_Get.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of version 1.

CREATE OR ALTER PROCEDURE dbo.usp_CongregationParishView_Get
    @ActionId         int,
    @DioceseId        int,
    @ParishId         int,
    @Id               int           = NULL,
    @CongregationType tinyint       = NULL,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @Search           nvarchar(100) = NULL,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId NOT BETWEEN 1 AND 3
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Found bit = CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND DioceseId = @DioceseId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    -- The current assignments serving in the parish (actions 1 and 2): by the parish, by its institutions, by the works located in it.
    DECLARE @Serving TABLE (Id int NOT NULL PRIMARY KEY, PresenceId int NOT NULL);

    IF @ActionId IN (1, 2) AND @Found = 1
        INSERT INTO @Serving (Id, PresenceId)
        SELECT s.Id, m.PresenceId
        FROM (SELECT a.Id, a.MemberId
              FROM dbo.CongregationAssignment AS a
              WHERE a.ParishId = @ParishId AND a.AssignmentKind = 4 AND a.EndDate IS NULL AND a.IsDeleted = 0
              UNION ALL
              SELECT a.Id, a.MemberId
              FROM Parish.Institution AS i
              INNER JOIN dbo.CongregationAssignment AS a ON a.ParishInstitutionId = i.Id
              WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND a.AssignmentKind = 3 AND a.EndDate IS NULL AND a.IsDeleted = 0
              UNION ALL
              SELECT a.Id, a.MemberId
              FROM dbo.CongregationWork AS w
              INNER JOIN dbo.CongregationAssignment AS a ON a.WorkId = w.Id
              WHERE w.ParishId = @ParishId AND w.IsDeleted = 0 AND a.AssignmentKind = 2 AND a.EndDate IS NULL AND a.IsDeleted = 0) AS s
        INNER JOIN dbo.CongregationMember AS m ON m.Id = s.MemberId AND m.IsDeleted = 0
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0
        OPTION (RECOMPILE);

    IF @ActionId IN (1, 3)
    BEGIN
        -- The presences related to the parish: an open parish link, a house or a work located in it.
        DECLARE @Related TABLE (PresenceId int NOT NULL PRIMARY KEY);

        IF @Found = 1
            INSERT INTO @Related (PresenceId)
            SELECT r.PresenceId
            FROM (SELECT l.PresenceId FROM dbo.CongregationParish AS l WHERE l.ParishId = @ParishId AND l.EndedOn IS NULL AND l.IsDeleted = 0
                  UNION
                  SELECT h.PresenceId FROM dbo.CongregationHouse AS h WHERE h.ParishId = @ParishId AND h.IsDeleted = 0
                  UNION
                  SELECT w.PresenceId FROM dbo.CongregationWork AS w WHERE w.ParishId = @ParishId AND w.IsDeleted = 0) AS r
            INNER JOIN dbo.CongregationPresence AS p ON p.Id = r.PresenceId
            WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND p.Status = 1
              AND (@ActionId = 1 OR p.Id = @Id)
            OPTION (RECOMPILE);
    END

    IF @ActionId = 1        -- congregations: one page, then the total count
    BEGIN
        DECLARE @Rows TABLE
        (
            PresenceId       int           NOT NULL PRIMARY KEY,
            CongregationName nvarchar(250) NOT NULL,
            CongregationType tinyint       NOT NULL,
            LinkKind         tinyint       NULL
        );

        INSERT INTO @Rows (PresenceId, CongregationName, CongregationType, LinkKind)
        SELECT r.PresenceId, c.Name, c.CongregationType,
               (SELECT MAX(l.LinkKind) FROM dbo.CongregationParish AS l WHERE l.PresenceId = r.PresenceId AND l.ParishId = @ParishId AND l.EndedOn IS NULL AND l.IsDeleted = 0)
        FROM @Related AS r
        CROSS APPLY (SELECT TOP (1) c1.Name, c1.Abbreviation, c1.CongregationType
                     FROM dbo.CongregationPresence AS p
                     INNER JOIN dbo.Congregation AS c1 ON c1.Id = p.CongregationId
                     WHERE p.Id = r.PresenceId) AS c
        WHERE (@CongregationType IS NULL OR c.CongregationType = @CongregationType)
          AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
        OPTION (RECOMPILE, LOOP JOIN);

        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, PresenceId int NOT NULL);

        INSERT INTO @Page (PresenceId)
        SELECT r.PresenceId
        FROM @Rows AS r
        ORDER BY CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN r.CongregationType END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN r.CongregationType END DESC,
                 CASE WHEN @SortBy = N'link' AND @SortDescending = 0 THEN ISNULL(r.LinkKind, 0) END ASC,
                 CASE WHEN @SortBy = N'link' AND @SortDescending = 1 THEN ISNULL(r.LinkKind, 0) END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'type', N'link') THEN r.CongregationName END DESC,
                 r.CongregationName ASC, r.PresenceId ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT p.Id, p.CongregationId, c.Name AS CongregationName, c.Abbreviation, c.CongregationType, r.LinkKind,
               (SELECT MIN(l.StartedOn) FROM dbo.CongregationParish AS l
                WHERE l.PresenceId = p.Id AND l.ParishId = @ParishId AND l.EndedOn IS NULL AND l.IsDeleted = 0 AND l.LinkKind = r.LinkKind) AS LinkStartedOn,
               (SELECT COUNT(1) FROM dbo.CongregationHouse AS h WHERE h.PresenceId = p.Id AND h.ParishId = @ParishId AND h.IsDeleted = 0) AS HouseCount,
               (SELECT COUNT(1) FROM dbo.CongregationWork AS w WHERE w.PresenceId = p.Id AND w.ParishId = @ParishId AND w.IsDeleted = 0) AS WorkCount,
               (SELECT COUNT(1) FROM @Serving AS s WHERE s.PresenceId = p.Id) AS ServingCount
        FROM @Page AS pg
        INNER JOIN @Rows AS r ON r.PresenceId = pg.PresenceId
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = pg.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 2   -- religious serving: one page, then the total count
    BEGIN
        DECLARE @Assignments TABLE
        (
            Id               int           NOT NULL PRIMARY KEY,
            FirstName        nvarchar(100) NOT NULL,
            LastName         nvarchar(100) NOT NULL,
            CongregationName nvarchar(250) NOT NULL,
            PlaceName        nvarchar(500) NULL,
            RoleName         nvarchar(100) NOT NULL
        );

        INSERT INTO @Assignments (Id, FirstName, LastName, CongregationName, PlaceName, RoleName)
        SELECT a.Id, ISNULL(COALESCE(rp.FirstName, u.FirstName), N''), ISNULL(COALESCE(rp.LastName, u.LastName), N''), c.Name, pl.PlaceName, ro.Name
        FROM @Serving AS s
        INNER JOIN dbo.CongregationAssignment AS a ON a.Id = s.Id
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
        INNER JOIN dbo.CongregationRole AS ro ON ro.Id = a.RoleId
        CROSS APPLY (SELECT TOP (1) c1.Name, c1.CongregationType
                     FROM dbo.CongregationPresence AS p
                     INNER JOIN dbo.Congregation AS c1 ON c1.Id = p.CongregationId
                     WHERE p.Id = s.PresenceId) AS c
        OUTER APPLY (SELECT TOP (1) pa.Name AS PlaceName FROM dbo.Parish AS pa WHERE a.AssignmentKind = 4 AND pa.Id = a.ParishId
                     UNION ALL
                     SELECT TOP (1) i.Name FROM Parish.Institution AS i WHERE a.AssignmentKind = 3 AND i.Id = a.ParishInstitutionId
                     UNION ALL
                     SELECT TOP (1) w.Name FROM dbo.CongregationWork AS w WHERE a.AssignmentKind = 2 AND w.Id = a.WorkId) AS pl
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE (@CongregationType IS NULL OR c.CongregationType = @CongregationType)
        OPTION (RECOMPILE, LOOP JOIN);

        IF @Search IS NOT NULL
            DELETE FROM @Assignments WHERE NOT (FirstName LIKE @Search + N'%' OR LastName LIKE @Search + N'%' OR CongregationName LIKE @Search + N'%');

        DECLARE @AssignmentPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @AssignmentPage (Id)
        SELECT r.Id
        FROM @Assignments AS r
        INNER JOIN dbo.CongregationAssignment AS a ON a.Id = r.Id
        ORDER BY CASE WHEN @SortBy = N'congregation' AND @SortDescending = 0 THEN r.CongregationName END ASC,
                 CASE WHEN @SortBy = N'congregation' AND @SortDescending = 1 THEN r.CongregationName END DESC,
                 CASE WHEN @SortBy = N'place' AND @SortDescending = 0 THEN r.PlaceName END ASC,
                 CASE WHEN @SortBy = N'place' AND @SortDescending = 1 THEN r.PlaceName END DESC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN r.RoleName END ASC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN r.RoleName END DESC,
                 CASE WHEN @SortBy = N'startDate' AND @SortDescending = 0 THEN a.StartDate END ASC,
                 CASE WHEN @SortBy = N'startDate' AND @SortDescending = 1 THEN a.StartDate END DESC,
                 CASE WHEN @SortBy = N'expectedEndDate' AND @SortDescending = 0 THEN a.ExpectedEndDate END ASC,
                 CASE WHEN @SortBy = N'expectedEndDate' AND @SortDescending = 1 THEN a.ExpectedEndDate END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'congregation', N'place', N'role', N'startDate', N'expectedEndDate') THEN r.LastName END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'congregation', N'place', N'role', N'startDate', N'expectedEndDate') THEN r.FirstName END DESC,
                 r.LastName ASC, r.FirstName ASC, a.StartDate DESC, r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT a.Id, r.FirstName, r.LastName, m.PresenceId, r.CongregationName, c.Abbreviation, c.CongregationType, a.AssignmentKind, r.PlaceName, r.RoleName, a.RoleNote,
               a.IsTemporary, a.StartDate, a.ExpectedEndDate,
               CAST(CASE WHEN a.ExpectedEndDate < @Today THEN 3 WHEN a.ExpectedEndDate <= DATEADD(DAY, 30, @Today) THEN 2 ELSE 1 END AS tinyint) AS AssignmentStatus
        FROM @AssignmentPage AS pg
        INNER JOIN @Assignments AS r ON r.Id = pg.Id
        INNER JOIN dbo.CongregationAssignment AS a ON a.Id = pg.Id
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Assignments;
    END
    ELSE IF @ActionId = 3   -- congregation: the profile, its houses in the parish, its works in the parish
    BEGIN
        SELECT p.Id, p.CongregationId, c.Name AS CongregationName, c.Abbreviation, c.CongregationType, c.CanonicalRight, c.InstituteForm, c.IsClerical, c.Founder, c.FoundedPlace,
               c.FoundedYear, c.Charism, c.FeastDay, c.Website, v.Name AS ProvinceName, c.GeneralateCity, gc.Name AS GeneralateCountryName, p.ArrivedOn, p.ContactName,
               p.ContactEmail, p.ContactPhone, lk.LinkKind, lk.StartedOn AS LinkStartedOn, lk.AgreementValidTo AS LinkAgreementValidTo
        FROM @Related AS r
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = r.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = p.ProvinceId
        LEFT JOIN dbo.Country AS gc ON gc.Id = c.GeneralateCountryId
        OUTER APPLY (SELECT TOP (1) l.LinkKind, l.StartedOn, l.AgreementValidTo
                     FROM dbo.CongregationParish AS l
                     WHERE l.PresenceId = p.Id AND l.ParishId = @ParishId AND l.EndedOn IS NULL AND l.IsDeleted = 0
                     ORDER BY l.LinkKind DESC, l.StartedOn, l.Id) AS lk;

        SELECT h.Id, h.Name, t.Name AS HouseTypeName, h.City, h.EstablishedOn, h.IsActive
        FROM @Related AS r
        INNER JOIN dbo.CongregationHouse AS h ON h.PresenceId = r.PresenceId AND h.ParishId = @ParishId AND h.IsDeleted = 0
        INNER JOIN dbo.CongregationHouseType AS t ON t.Id = h.HouseTypeId
        ORDER BY h.Name, h.Id;

        SELECT w.Id, w.Name, t.Name AS WorkTypeName, i.Name AS ParishInstitutionName, w.City, w.StartedOn, w.IsActive
        FROM @Related AS r
        INNER JOIN dbo.CongregationWork AS w ON w.PresenceId = r.PresenceId AND w.ParishId = @ParishId AND w.IsDeleted = 0
        INNER JOIN dbo.CongregationWorkType AS t ON t.Id = w.WorkTypeId
        LEFT JOIN Parish.Institution AS i ON i.Id = w.ParishInstitutionId
        ORDER BY w.Name, w.Id;
    END
END
GO
