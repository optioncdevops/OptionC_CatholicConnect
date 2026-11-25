-- Religious Congregations, phase RC5: dbo.usp_CongregationParishView_Get, the read-only view of the Parish portal (decision RC12, README sections 5.4, 6.3 and 7.3: page
-- /religious-congregations). The Parish portal reads, never writes. @DioceseId and @ParishId always come from the token; a parish that is not a live parish of the diocese
-- gets empty answers. The procedure keeps the _Get name of the design and serves the three reads of the page by @ActionId (DefaultNumber in C#).
-- "Related to the parish": a live, active presence (Status 1) of the diocese with an open live parish link to it (dbo.CongregationParish, EndedOn null: 1 Serves In or
-- 2 Entrusted, RC13), or with a live house located in it (dbo.CongregationHouse.ParishId), or with a live work located in it (dbo.CongregationWork.ParishId).
-- Actions:
--   1 = congregations (One)           @CongregationType (null both, 1 Men, 2 Women), @Search (prefix of the name or abbreviation), @SortBy name (default) | type | link,
--                                     @SortDescending, @PageNumber, @PageSize. Result 1: the page of the related presences: Id (presence), CongregationId, CongregationName,
--                                     Abbreviation, CongregationType, LinkKind (2 Entrusted before 1 Serves In, null without a link), LinkStartedOn, HouseCount and WorkCount
--                                     (live, in the parish), ServingCount (the religious serving here of action 2 from the presence). Result 2: TotalCount.
--   2 = religious serving (Two)       the current assignments (EndDate null, live, of a live member of a live presence of the diocese) of kind 4 to the parish, of kind 3 to a
--                                     live institution of the parish (Parish.Institution) and of kind 2 to a live work located in the parish. @CongregationType, @Search (prefix
--                                     of the member's first or last name, or of the congregation name), @SortBy member (default) | congregation | place | role | startDate |
--                                     expectedEndDate, @SortDescending, @PageNumber, @PageSize. Result 1: Id (assignment), FirstName, LastName, PresenceId, CongregationName,
--                                     Abbreviation, CongregationType, AssignmentKind, PlaceName, RoleName, RoleNote, IsTemporary, StartDate, ExpectedEndDate, AssignmentStatus
--                                     (1 Current, 2 Ending Soon: expected end within 30 days, 3 Overdue: temporary past the expected end; on the server date). Result 2:
--                                     TotalCount.
--   3 = congregation (Three)          @Id (presence). Result 1: the profile of a related presence (master card, province, arrival, the diocese's contact, the open link with
--                                     its agreement end), or no row when the presence is not related to the parish. Result 2: its live houses in the parish. Result 3: its live
--                                     works in the parish.
-- Unknown ActionId: THROW 50001.
-- Depends on: 467_dbo_CongregationHouse.sql (houses, parish links), 302_dbo_CongregationAssignment.sql, 330_dbo_CongregationWork.sql, the Parish.Institution script (074).
-- Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: IX_CongregationParish_ParishId, IX_CongregationHouse_ParishId, IX_CongregationWork_ParishId (the related presences), IX_CongregationAssignment_ParishId,
-- IX_CongregationAssignment_ParishInstitutionId, IX_CongregationAssignment_WorkId, IX_Institution_List (the serving rows), PK seeks for the names.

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
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = r.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE (@CongregationType IS NULL OR c.CongregationType = @CongregationType)
          AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%');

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
        SELECT a.Id, ISNULL(COALESCE(rp.FirstName, u.FirstName), N''), ISNULL(COALESCE(rp.LastName, u.LastName), N''), c.Name,
               CASE a.AssignmentKind WHEN 4 THEN pa.Name WHEN 3 THEN i.Name WHEN 2 THEN w.Name END, ro.Name
        FROM @Serving AS s
        INNER JOIN dbo.CongregationAssignment AS a ON a.Id = s.Id
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = s.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        INNER JOIN dbo.CongregationRole AS ro ON ro.Id = a.RoleId
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = a.ParishId
        LEFT JOIN Parish.Institution AS i ON i.Id = a.ParishInstitutionId
        LEFT JOIN dbo.CongregationWork AS w ON w.Id = a.WorkId
        WHERE (@CongregationType IS NULL OR c.CongregationType = @CongregationType)
        OPTION (RECOMPILE);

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
