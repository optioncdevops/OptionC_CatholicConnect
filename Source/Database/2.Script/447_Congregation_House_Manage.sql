-- Religious Congregations, phase RC10 (owner decision 2026-11-23, rule 0.25): Congregation.usp_House_Manage, moved from dbo.usp_CongregationPortalHouse_Manage because only the Congregation service
-- uses it. The body is the live definition of dbo.usp_CongregationPortalHouse_Manage on 2026-11-23 (last script 393), unchanged except the schema and the names of the moved objects
-- (dbo.fn_CongregationPortalScope -> Congregation.fn_PortalScope, dbo.usp_CongregationPortal*_Manage -> Congregation.usp_*_Manage). The old dbo copy is dropped by
-- 454_dbo_CongregationPortal_Drop.sql once the Congregation API calls this one.
-- Depends on: 440_Congregation_Schema.sql, 443_Congregation_PortalScope.sql and the objects named in the original header below. Safe to run more than once. Run with sqlcmd -C -I -b.
--
-- Original header (dbo version):
-- Religious Congregations, phase RC7 (README section 10.2 PortalHouse; PORTAL-FRONTEND-SHAPES.md item 4): Congregation.usp_House_Manage, the houses of the Congregation
-- portal. Scope from the token (RC17): @CongregationId, @ProvinceId, @HouseId (Congregation.fn_PortalScope). The writes and the get resolve the presence in scope, take its
-- diocese and the congregation's type, and run dbo.usp_CongregationHouse_Manage (script 304) with them, so every rule and answer code of the Diocese procedure applies unchanged.
-- A Local Superior (@HouseId given) reaches only that house and may only update it; the insert and the delete answer 0 for a Local Superior (the API answers 403 before).
-- @ActionId, in order with no gap (DefaultNumber in C#):
--   1 = insert (One)       @PresenceId (in scope), the house columns, @CreatedBy. Result: as dbo.usp_CongregationHouse_Manage action 1 (new Id, 0, -5, -6, -7, -99); 0 outside the scope.
--   2 = update (Two)       @Id (a house in scope), the house columns, @UpdatedBy. Result: as action 2 of the Diocese procedure (1, 0, -5, -6, -7, -99).
--   3 = delete (Three)     @Id, @UpdatedBy. Result: as action 3 (1, 0, -4 current residents).
--   4 = get (Four)         @Id: the Diocese detail row (action 4), or no row outside the scope.
--   5 = list (Five)        one page, then the total count: the houses of every presence in scope (optional @PresenceId, @IsActive), the Diocese list columns (Id, PresenceId, Name,
--                          HouseTypeId, HouseTypeName, ParishId, ParishName, City, EstablishedOn, ClosedOn, IsActive, LocalSuperiorName, ResidentCount) plus DioceseName.
--                          @Search: prefix of the name; @SortBy name (default), diocese, type, parish, city, establishedOn, active (tie-breaker name, id).
--   Unknown ActionId: THROW 50001.
-- Indexes relied on: those of Congregation.fn_PortalScope, UX_CongregationHouse_PresenceId_Name, IX_CongregationAssignment_HouseId.
-- Depends on: 392_dbo_CongregationPortalScope.sql, 304_dbo_CongregationHouse_Manage_V2.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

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
    WHERE (@PresenceId IS NULL OR s.PresenceId = @PresenceId)
      AND (@HouseId IS NULL OR h.Id = @HouseId)
      AND (@IsActive IS NULL OR h.IsActive = @IsActive)
      AND (@Search IS NULL OR h.Name LIKE @Search + N'%')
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
