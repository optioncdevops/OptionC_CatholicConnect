-- Congregation.usp_Portal_Manage version 4 and Congregation.usp_House_Manage version 2: the Dioceses grid and the Houses grid of the Congregation portal are searched on every column they show.
-- Portal ActionId 2 (presence list, the Dioceses page): @Search matches the diocese, province, arrived-on and agreement-valid-to dates (MM/DD/YYYY as the grid shows them), the house, member and away-now counts
-- and the status text (Active / Withdrawn). ActionId 4 (parish picker of the house form): matches the parish name or city anywhere.
-- House ActionId 5 (list, the Houses page): @Search matches the name, diocese, house type, parish, local superior, resident count, established-on date (MM/DD/YYYY) and the status text (Active / Inactive).
-- The local superior is now looked up (the same OUTER APPLY the result rows use) in the page query, so it can be searched; the page and the count use the same predicate.
-- @Search matches anywhere in the text and in any case (the typed text is trimmed and its wildcards % _ [ are escaped, so they are ordinary characters). Nothing else changes: the same parameters,
-- result sets, sorting, paging and every other ActionId as in the scripts they replace.
-- Cost: a contains-match cannot use an index seek. Both lists are limited to the presences in the portal scope (one congregation, a province or one house) first, a few dozen presences and houses per
-- congregation, and the counts are evaluated per row of that small set only; check the plan on realistic volume (backend-api-standards 0.28).
-- Depends on: 446_Congregation_Portal_Manage.sql, 447_Congregation_House_Manage.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Congregation.usp_Portal_Manage
    @ActionId       int,
    @CongregationId int,
    @ProvinceId     int           = NULL,
    @HouseId        int           = NULL,
    @Id             int           = NULL,
    @PresenceId     int           = NULL,
    @Status         tinyint       = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Pattern nvarchar(202) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @HousePresenceId int;
    DECLARE @Scope TABLE (Id int NOT NULL PRIMARY KEY, DioceseId int NOT NULL, Status tinyint NOT NULL);

    IF @HouseId IS NOT NULL
        SELECT @HousePresenceId = h.PresenceId FROM dbo.CongregationHouse AS h WHERE h.Id = @HouseId AND h.IsDeleted = 0;

    -- The presences in scope: few per congregation (one per diocese), read by IX_CongregationPresence_CongregationId.
    INSERT INTO @Scope (Id, DioceseId, Status)
    SELECT p.Id, p.DioceseId, p.Status
    FROM dbo.CongregationPresence AS p
    WHERE p.CongregationId = @CongregationId AND p.IsDeleted = 0
      AND (@ProvinceId IS NULL OR p.ProvinceId = @ProvinceId)
      AND (@HouseId IS NULL OR p.Id = @HousePresenceId);

    IF @ActionId = 1        -- dashboard
    BEGIN
        DECLARE @Members TABLE (Id int NOT NULL PRIMARY KEY, ReligiousPersonId int NULL, MemberStatus tinyint NOT NULL, PerpetualProfessionDate date NULL);

        INSERT INTO @Members (Id, ReligiousPersonId, MemberStatus, PerpetualProfessionDate)
        SELECT m.Id, m.ReligiousPersonId, m.MemberStatus, m.PerpetualProfessionDate
        FROM @Scope AS s
        INNER JOIN dbo.CongregationMember AS m ON m.PresenceId = s.Id AND m.MemberStatus BETWEEN 1 AND 5 AND m.IsDeleted = 0
        WHERE @HouseId IS NULL
           OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS a
                      WHERE a.MemberId = m.Id AND a.AssignmentKind = 1 AND a.HouseId = @HouseId AND a.EndDate IS NULL AND a.IsDeleted = 0);

        SELECT (SELECT COUNT(DISTINCT s.DioceseId) FROM @Scope AS s WHERE s.Status = 1) AS DioceseCount,
               (SELECT COUNT(1) FROM @Scope AS s
                INNER JOIN dbo.CongregationHouse AS h ON h.PresenceId = s.Id AND h.IsDeleted = 0 AND h.IsActive = 1
                WHERE @HouseId IS NULL OR h.Id = @HouseId) AS HouseCount,
               (SELECT COUNT(1) FROM @Members) AS MemberCount,
               (SELECT COUNT(1)
                FROM @Members AS x
                CROSS APPLY (SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.ReligiousPersonSacrament AS sc WHERE sc.PersonId = x.ReligiousPersonId AND sc.OrdinationDate IS NOT NULL) THEN 1 ELSE 0 END AS bit) AS IsOrdained) AS o
                OUTER APPLY (SELECT TOP (1) f.FormationStageId
                             FROM dbo.ReligiousPersonFormation AS f
                             WHERE f.PersonId = x.ReligiousPersonId
                             ORDER BY f.DateFrom DESC, f.DateTo DESC, f.SortOrder DESC, f.Id DESC) AS cur
                WHERE x.ReligiousPersonId IS NOT NULL AND x.MemberStatus IN (1, 2)
                  AND (x.MemberStatus = 2 OR (x.PerpetualProfessionDate IS NULL AND ISNULL(cur.FormationStageId, 0) NOT IN (14, 16) AND o.IsOrdained = 0))) AS InFormationCount,
               (SELECT COUNT(1) FROM @Members AS x
                WHERE EXISTS (SELECT 1 FROM dbo.CongregationAbsence AS ab WHERE ab.MemberId = x.Id AND ab.ReturnDate IS NULL AND ab.IsDeleted = 0 AND ab.StartDate <= @Today)) AS AwayNowCount,
               (SELECT COUNT(1) FROM @Members AS x
                WHERE EXISTS (SELECT 1 FROM dbo.CongregationAbsence AS ab WHERE ab.MemberId = x.Id AND ab.ReturnDate IS NULL AND ab.IsDeleted = 0 AND ab.ExpectedReturnDate < @Today)) AS OverdueCount,
               (SELECT COUNT(1) FROM @Members AS x
                INNER JOIN dbo.CongregationAssignment AS a ON a.MemberId = x.Id AND a.ApprovalStatus = 1 AND a.IsDeleted = 0)
             + (SELECT COUNT(1) FROM @Scope AS s
                INNER JOIN dbo.CongregationParish AS l ON l.PresenceId = s.Id AND l.ApprovalStatus = 1 AND l.IsDeleted = 0
                WHERE @HouseId IS NULL) AS PendingApprovalCount;
    END
    ELSE IF @ActionId = 2   -- presence list
    BEGIN
        DECLARE @Rows TABLE (Id int NOT NULL PRIMARY KEY, DioceseName nvarchar(250) NOT NULL, ProvinceName nvarchar(150) NULL, ArrivedOn date NULL, Status tinyint NOT NULL, AgreementValidTo date NULL);
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Rows (Id, DioceseName, ProvinceName, ArrivedOn, Status, AgreementValidTo)
        SELECT p.Id, d.Name, v.Name, p.ArrivedOn, p.Status, p.AgreementValidTo
        FROM @Scope AS s
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = s.Id
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = p.ProvinceId
        WHERE (@Status IS NULL OR p.Status = @Status)
          AND (@Pattern IS NULL OR d.Name LIKE @Pattern OR v.Name LIKE @Pattern OR CONVERT(varchar(10), p.ArrivedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.AgreementValidTo, 101) LIKE @Pattern OR CONVERT(varchar(11), (SELECT COUNT(1) FROM dbo.CongregationHouse AS h WHERE h.PresenceId = p.Id AND h.IsDeleted = 0)) LIKE @Pattern OR CONVERT(varchar(11), (SELECT COUNT(1) FROM dbo.CongregationMember AS m WHERE m.PresenceId = p.Id AND m.IsDeleted = 0)) LIKE @Pattern OR CONVERT(varchar(11), (SELECT COUNT(1) FROM dbo.CongregationMember AS m WHERE m.PresenceId = p.Id AND m.IsDeleted = 0 AND EXISTS (SELECT 1 FROM dbo.CongregationAbsence AS ab WHERE ab.MemberId = m.Id AND ab.ReturnDate IS NULL AND ab.IsDeleted = 0 AND ab.StartDate <= @Today))) LIKE @Pattern OR CASE p.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Withdrawn' ELSE N'' END LIKE @Pattern);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM @Rows AS r
        ORDER BY CASE WHEN @SortBy = N'province' AND @SortDescending = 0 THEN r.ProvinceName END ASC,
                 CASE WHEN @SortBy = N'province' AND @SortDescending = 1 THEN r.ProvinceName END DESC,
                 CASE WHEN @SortBy = N'arrivedOn' AND @SortDescending = 0 THEN r.ArrivedOn END ASC,
                 CASE WHEN @SortBy = N'arrivedOn' AND @SortDescending = 1 THEN r.ArrivedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.Status END DESC,
                 CASE WHEN @SortBy = N'agreementValidTo' AND @SortDescending = 0 THEN r.AgreementValidTo END ASC,
                 CASE WHEN @SortBy = N'agreementValidTo' AND @SortDescending = 1 THEN r.AgreementValidTo END DESC,
                 CASE WHEN ISNULL(@SortBy, N'diocese') NOT IN (N'province', N'arrivedOn', N'status', N'agreementValidTo') AND @SortDescending = 1 THEN r.DioceseName END DESC,
                 r.DioceseName, r.Id;

        SELECT p.Id, p.DioceseId, r.DioceseName, p.ProvinceId, r.ProvinceName, p.ArrivedOn, p.Status, p.AgreementValidTo,
               (SELECT COUNT(1) FROM dbo.CongregationHouse AS h WHERE h.PresenceId = p.Id AND h.IsDeleted = 0) AS HouseCount,
               (SELECT COUNT(1) FROM dbo.CongregationMember AS m WHERE m.PresenceId = p.Id AND m.IsDeleted = 0) AS MemberCount,
               (SELECT COUNT(1) FROM dbo.CongregationMember AS m
                WHERE m.PresenceId = p.Id AND m.IsDeleted = 0
                  AND EXISTS (SELECT 1 FROM dbo.CongregationAbsence AS ab WHERE ab.MemberId = m.Id AND ab.ReturnDate IS NULL AND ab.IsDeleted = 0 AND ab.StartDate <= @Today)) AS AwayNowCount
        FROM @Page AS pg
        INNER JOIN @Rows AS r ON r.Id = pg.Id
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = pg.Id
        WHERE pg.RowNo > (@PageNumber - 1) * @PageSize AND pg.RowNo <= @PageNumber * @PageSize
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 3   -- presence get
    BEGIN
        SELECT p.Id, p.DioceseId, d.Name AS DioceseName, p.ProvinceId, v.Name AS ProvinceName, p.ArrivedOn, p.Status, p.AgreementValidTo,
               (SELECT COUNT(1) FROM dbo.CongregationHouse AS h WHERE h.PresenceId = p.Id AND h.IsDeleted = 0) AS HouseCount,
               (SELECT COUNT(1) FROM dbo.CongregationMember AS m WHERE m.PresenceId = p.Id AND m.IsDeleted = 0) AS MemberCount,
               (SELECT COUNT(1) FROM dbo.CongregationMember AS m
                WHERE m.PresenceId = p.Id AND m.IsDeleted = 0
                  AND EXISTS (SELECT 1 FROM dbo.CongregationAbsence AS ab WHERE ab.MemberId = m.Id AND ab.ReturnDate IS NULL AND ab.IsDeleted = 0 AND ab.StartDate <= @Today)) AS AwayNowCount,
               p.WithdrawnOn, p.AgreementSignedOn, p.ContactName, p.ContactEmail, p.ContactPhone, p.Notes,
               (SELECT COUNT(1) FROM dbo.CongregationParish AS l WHERE l.PresenceId = p.Id AND l.IsDeleted = 0 AND l.EndedOn IS NULL AND ISNULL(l.ApprovalStatus, 2) = 2) AS ParishCount
        FROM @Scope AS s
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = s.Id
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = p.ProvinceId
        WHERE s.Id = @Id;
    END
    ELSE IF @ActionId = 4   -- house options
    BEGIN
        SELECT t.Id, t.Name FROM dbo.CongregationHouseType AS t WHERE t.IsActive = 1 ORDER BY t.Id;

        SELECT h.Id, h.Name, h.PresenceId, d.Name AS DioceseName
        FROM @Scope AS s
        INNER JOIN dbo.CongregationHouse AS h ON h.PresenceId = s.Id AND h.IsDeleted = 0 AND h.IsActive = 1
        INNER JOIN dbo.Diocese AS d ON d.Id = s.DioceseId
        WHERE (@PresenceId IS NULL OR s.Id = @PresenceId)
          AND (@HouseId IS NULL OR h.Id = @HouseId)
        ORDER BY d.Name, h.Name, h.Id;

        SELECT TOP (20) pa.Id, pa.Name, pa.City
        FROM @Scope AS s
        INNER JOIN dbo.Parish AS pa ON pa.DioceseId = s.DioceseId AND pa.IsDeleted = 0
        WHERE @PresenceId IS NOT NULL AND s.Id = @PresenceId
          AND (@Pattern IS NULL OR pa.Name LIKE @Pattern OR pa.City LIKE @Pattern)
        ORDER BY pa.Name, pa.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Congregation.usp_House_Manage
    @ActionId        int,
    @CongregationId  int,
    @ProvinceId      int            = NULL,
    @HouseId         int            = NULL,
    @Id              int            = NULL,
    @PresenceId      int            = NULL,
    @Name            nvarchar(200)  = NULL,
    @HouseTypeId     int            = NULL,
    @ParishId        int            = NULL,
    @BishopConsentOn date           = NULL,
    @EstablishedOn   date           = NULL,
    @ClosedOn        date           = NULL,
    @AddressLine1    nvarchar(255)  = NULL,
    @AddressLine2    nvarchar(255)  = NULL,
    @City            nvarchar(100)  = NULL,
    @StateId         int            = NULL,
    @ZipCode         nvarchar(10)   = NULL,
    @CountryId       int            = NULL,
    @Phone           nvarchar(20)   = NULL,
    @Email           nvarchar(255)  = NULL,
    @Notes           nvarchar(1000) = NULL,
    @IsActive        bit            = NULL,
    @CreatedBy       int            = NULL,
    @UpdatedBy       int            = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Pattern nvarchar(202) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    IF @ActionId NOT BETWEEN 1 AND 5
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @DioceseId int, @CongregationType tinyint;

    IF @ActionId = 1
    BEGIN
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType
        FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
        WHERE s.PresenceId = @PresenceId AND @HouseId IS NULL;
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END
    END
    ELSE IF @ActionId IN (2, 3, 4)
    BEGIN
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType
        FROM dbo.CongregationHouse AS h
        INNER JOIN Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s ON s.PresenceId = h.PresenceId
        WHERE h.Id = @Id AND h.IsDeleted = 0 AND (@HouseId IS NULL OR (h.Id = @HouseId AND @ActionId <> 3));
        IF @DioceseId IS NULL
        BEGIN
            IF @ActionId = 4
                SELECT TOP (0) CAST(0 AS int) AS Id;
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId IN (1, 2, 3, 4)   -- the Diocese procedure's action of the same number, with the presence's diocese and the congregation's type
    BEGIN
        EXEC dbo.usp_CongregationHouse_Manage @ActionId = @ActionId, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @Id, @PresenceId = @PresenceId,
             @Name = @Name, @HouseTypeId = @HouseTypeId, @ParishId = @ParishId, @BishopConsentOn = @BishopConsentOn, @EstablishedOn = @EstablishedOn, @ClosedOn = @ClosedOn,
             @AddressLine1 = @AddressLine1, @AddressLine2 = @AddressLine2, @City = @City, @StateId = @StateId, @ZipCode = @ZipCode, @CountryId = @CountryId, @Phone = @Phone,
             @Email = @Email, @Notes = @Notes, @IsActive = @IsActive, @CreatedBy = @CreatedBy, @UpdatedBy = @UpdatedBy;
        RETURN;
    END

    -- 5 = list: the houses of the presences in scope (a few presences, a few houses each), searched, sorted and paged.
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL, DioceseName nvarchar(250) NOT NULL);

    INSERT INTO @Page (Id, DioceseName)
    SELECT h.Id, s.DioceseName
    FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
    INNER JOIN dbo.CongregationHouse AS h ON h.PresenceId = s.PresenceId AND h.IsDeleted = 0
    INNER JOIN dbo.CongregationHouseType AS t ON t.Id = h.HouseTypeId
    LEFT JOIN dbo.Parish AS pa ON pa.Id = h.ParishId
    OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(CONCAT(COALESCE(rp.FirstName, u.FirstName), N' ', COALESCE(rp.LastName, u.LastName)))) AS LocalSuperiorName
                 FROM dbo.CongregationAssignment AS a
                 INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId AND m.IsDeleted = 0
                 LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                 WHERE a.HouseId = h.Id AND a.AssignmentKind = 1 AND a.RoleId = 1 AND a.EndDate IS NULL AND a.IsDeleted = 0
                 ORDER BY a.StartDate DESC, a.Id DESC) AS ls
    WHERE (@PresenceId IS NULL OR s.PresenceId = @PresenceId)
      AND (@HouseId IS NULL OR h.Id = @HouseId)
      AND (@IsActive IS NULL OR h.IsActive = @IsActive)
      AND (@Pattern IS NULL OR h.Name LIKE @Pattern OR s.DioceseName LIKE @Pattern OR t.Name LIKE @Pattern OR pa.Name LIKE @Pattern OR ls.LocalSuperiorName LIKE @Pattern OR CONVERT(varchar(11), (SELECT COUNT(1) FROM dbo.CongregationAssignment AS a INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId WHERE a.HouseId = h.Id AND a.AssignmentKind = 1 AND a.EndDate IS NULL AND a.IsDeleted = 0 AND m.IsDeleted = 0)) LIKE @Pattern OR CONVERT(varchar(10), h.EstablishedOn, 101) LIKE @Pattern OR CASE WHEN h.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
    ORDER BY CASE WHEN @SortBy = N'diocese' AND @SortDescending = 0 THEN s.DioceseName END ASC,
             CASE WHEN @SortBy = N'diocese' AND @SortDescending = 1 THEN s.DioceseName END DESC,
             CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN t.Name END ASC,
             CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN t.Name END DESC,
             CASE WHEN @SortBy = N'parish' AND @SortDescending = 0 THEN pa.Name END ASC,
             CASE WHEN @SortBy = N'parish' AND @SortDescending = 1 THEN pa.Name END DESC,
             CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN h.City END ASC,
             CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN h.City END DESC,
             CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN h.EstablishedOn END ASC,
             CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN h.EstablishedOn END DESC,
             CASE WHEN @SortBy = N'active' AND @SortDescending = 0 THEN h.IsActive END ASC,
             CASE WHEN @SortBy = N'active' AND @SortDescending = 1 THEN h.IsActive END DESC,
             CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'diocese', N'type', N'parish', N'city', N'establishedOn', N'active') THEN h.Name END DESC,
             h.Name ASC, h.Id ASC
    OPTION (RECOMPILE);

    SELECT h.Id, h.PresenceId, pg.DioceseName, h.Name, h.HouseTypeId, t.Name AS HouseTypeName, h.ParishId, pa.Name AS ParishName, h.City, h.EstablishedOn, h.ClosedOn, h.IsActive,
           ls.LocalSuperiorName,
           (SELECT COUNT(1) FROM dbo.CongregationAssignment AS a INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
            WHERE a.HouseId = h.Id AND a.AssignmentKind = 1 AND a.EndDate IS NULL AND a.IsDeleted = 0 AND m.IsDeleted = 0) AS ResidentCount
    FROM @Page AS pg
    INNER JOIN dbo.CongregationHouse AS h ON h.Id = pg.Id
    INNER JOIN dbo.CongregationHouseType AS t ON t.Id = h.HouseTypeId
    LEFT JOIN dbo.Parish AS pa ON pa.Id = h.ParishId
    OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(CONCAT(COALESCE(rp.FirstName, u.FirstName), N' ', COALESCE(rp.LastName, u.LastName)))) AS LocalSuperiorName
                 FROM dbo.CongregationAssignment AS a
                 INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId AND m.IsDeleted = 0
                 LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                 WHERE a.HouseId = h.Id AND a.AssignmentKind = 1 AND a.RoleId = 1 AND a.EndDate IS NULL AND a.IsDeleted = 0
                 ORDER BY a.StartDate DESC, a.Id DESC) AS ls
    WHERE pg.RowNo > (@PageNumber - 1) * @PageSize AND pg.RowNo <= @PageNumber * @PageSize
    ORDER BY pg.RowNo;

    SELECT COUNT(1) AS TotalCount FROM @Page;
END
GO
