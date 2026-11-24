-- Religious Congregations, phase RC10 (owner decision 2026-11-23, rule 0.25): Congregation.usp_Work_Manage, moved from dbo.usp_CongregationPortalWork_Manage because only the Congregation service
-- uses it. The body is the live definition of dbo.usp_CongregationPortalWork_Manage on 2026-11-23 (last script 398), unchanged except the schema and the names of the moved objects
-- (dbo.fn_CongregationPortalScope -> Congregation.fn_PortalScope, dbo.usp_CongregationPortal*_Manage -> Congregation.usp_*_Manage). The old dbo copy is dropped by
-- 454_dbo_CongregationPortal_Drop.sql once the Congregation API calls this one.
-- Depends on: 440_Congregation_Schema.sql, 443_Congregation_PortalScope.sql and the objects named in the original header below. Safe to run more than once. Run with sqlcmd -C -I -b.
--
-- Original header (dbo version):
-- Religious Congregations, phase RC7 (README section 10.2 PortalWork; PORTAL-FRONTEND-SHAPES.md item 9): Congregation.usp_Work_Manage, the works of the Congregation portal,
-- a Provincial's only: every action answers "not found" (0, no row, empty sets) for a Local Superior (@HouseId given); the API answers 403 before. Scope from the token (RC17):
-- @CongregationId, @ProvinceId (Congregation.fn_PortalScope). The writes and the get run dbo.usp_CongregationWork_Manage (script 331) with the presence's diocese and the
-- congregation's type, so every rule and answer code applies unchanged.
-- @ActionId, in order with no gap (DefaultNumber in C#; 1 to 4 are the Diocese procedure's numbers):
--   1 = insert (One)      @PresenceId (in scope), the work columns, @CreatedBy. Result: as the Diocese action 1 (new Id, 0, -5, -6, -7, -99).
--   2 = update (Two)      @Id, the work columns, @UpdatedBy. Result: as the Diocese action 2 (1, 0, -5, -6, -7, -99).
--   3 = delete (Three)    @Id, @UpdatedBy. Result: as the Diocese action 3 (1, 0, -4 current assignments).
--   4 = get (Four)        @Id: the Diocese detail row (action 4), or none.
--   5 = list (Five)       one page, then the total count: the works of every presence in scope (optional @PresenceId, @WorkTypeId, @IsActive). Columns: Id, PresenceId,
--                         DioceseName, Name, WorkTypeId, WorkTypeName, ParishId, ParishName, ParishInstitutionId, ParishInstitutionName, City, StartedOn, EndedOn, IsActive,
--                         HeadName. @Search: name prefix; @SortBy name (default), diocese, type, parish, city, startedOn, active.
--   6 = options (Six)     TWO result sets: the active work types; at most 20 parishes of @PresenceId's diocese whose name starts with @Search (Id, Name, City), none without a
--                         presence in scope.
--   Unknown ActionId: THROW 50001.
-- Indexes relied on: those of Congregation.fn_PortalScope, UX_CongregationWork_PresenceId_Name, IX_CongregationAssignment_WorkId, the parish search index (DioceseId, Name).
-- Depends on: 392_dbo_CongregationPortalScope.sql, 331_dbo_CongregationWork_Manage.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE Congregation.usp_Work_Manage
    @ActionId            int,
    @CongregationId      int,
    @ProvinceId          int            = NULL,
    @HouseId             int            = NULL,
    @Id                  int            = NULL,
    @PresenceId          int            = NULL,
    @Name                nvarchar(200)  = NULL,
    @WorkTypeId          int            = NULL,
    @ParishId            int            = NULL,
    @ParishInstitutionId int            = NULL,
    @StartedOn           date           = NULL,
    @EndedOn             date           = NULL,
    @AddressLine1        nvarchar(255)  = NULL,
    @AddressLine2        nvarchar(255)  = NULL,
    @City                nvarchar(100)  = NULL,
    @StateId             int            = NULL,
    @ZipCode             nvarchar(10)   = NULL,
    @CountryId           int            = NULL,
    @Phone               nvarchar(20)   = NULL,
    @Email               nvarchar(255)  = NULL,
    @Website             nvarchar(255)  = NULL,
    @Notes               nvarchar(1000) = NULL,
    @IsActive            bit            = NULL,
    @CreatedBy           int            = NULL,
    @UpdatedBy           int            = NULL,
    @PageNumber          int            = 1,
    @PageSize            int            = 10,
    @Search              nvarchar(100)  = NULL,
    @SortBy              nvarchar(50)   = NULL,
    @SortDescending      bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 6
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @DioceseId int, @CongregationType tinyint;

    IF @ActionId = 1
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType
        FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
        WHERE s.PresenceId = @PresenceId AND @HouseId IS NULL;
    ELSE IF @ActionId IN (2, 3, 4)
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType
        FROM dbo.CongregationWork AS w
        INNER JOIN Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s ON s.PresenceId = w.PresenceId
        WHERE w.Id = @Id AND w.IsDeleted = 0 AND @HouseId IS NULL;

    IF @ActionId IN (1, 2, 3, 4)
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            IF @ActionId = 4
                SELECT TOP (0) CAST(0 AS int) AS Id;
            ELSE
                SELECT 0 AS Result;
            RETURN;
        END

        EXEC dbo.usp_CongregationWork_Manage @ActionId = @ActionId, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @Id, @PresenceId = @PresenceId,
             @Name = @Name, @WorkTypeId = @WorkTypeId, @ParishId = @ParishId, @ParishInstitutionId = @ParishInstitutionId, @StartedOn = @StartedOn, @EndedOn = @EndedOn,
             @AddressLine1 = @AddressLine1, @AddressLine2 = @AddressLine2, @City = @City, @StateId = @StateId, @ZipCode = @ZipCode, @CountryId = @CountryId, @Phone = @Phone,
             @Email = @Email, @Website = @Website, @Notes = @Notes, @IsActive = @IsActive, @CreatedBy = @CreatedBy, @UpdatedBy = @UpdatedBy;
        RETURN;
    END

    IF @ActionId = 6        -- options: the work types, the parishes of the presence's diocese
    BEGIN
        SELECT Id, Name FROM dbo.CongregationWorkType WHERE IsActive = 1 ORDER BY Id;

        SELECT TOP (20) pa.Id, pa.Name, pa.City
        FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
        INNER JOIN dbo.Parish AS pa ON pa.DioceseId = s.DioceseId AND pa.IsDeleted = 0
        WHERE @HouseId IS NULL AND @PresenceId IS NOT NULL AND s.PresenceId = @PresenceId
          AND (@Search IS NULL OR pa.Name LIKE @Search + N'%')
        ORDER BY pa.Name, pa.Id
        OPTION (RECOMPILE);
        RETURN;
    END

    -- 5 = list
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL, DioceseName nvarchar(250) NOT NULL);

    INSERT INTO @Page (Id, DioceseName)
    SELECT w.Id, s.DioceseName
    FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
    INNER JOIN dbo.CongregationWork AS w ON w.PresenceId = s.PresenceId AND w.IsDeleted = 0
    INNER JOIN dbo.CongregationWorkType AS t ON t.Id = w.WorkTypeId
    LEFT JOIN dbo.Parish AS pa ON pa.Id = w.ParishId
    WHERE @HouseId IS NULL
      AND (@PresenceId IS NULL OR s.PresenceId = @PresenceId)
      AND (@IsActive IS NULL OR w.IsActive = @IsActive)
      AND (@WorkTypeId IS NULL OR w.WorkTypeId = @WorkTypeId)
      AND (@Search IS NULL OR w.Name LIKE @Search + N'%')
    ORDER BY CASE WHEN @SortBy = N'diocese' AND @SortDescending = 0 THEN s.DioceseName END ASC,
             CASE WHEN @SortBy = N'diocese' AND @SortDescending = 1 THEN s.DioceseName END DESC,
             CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN t.Name END ASC,
             CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN t.Name END DESC,
             CASE WHEN @SortBy = N'parish' AND @SortDescending = 0 THEN pa.Name END ASC,
             CASE WHEN @SortBy = N'parish' AND @SortDescending = 1 THEN pa.Name END DESC,
             CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN w.City END ASC,
             CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN w.City END DESC,
             CASE WHEN @SortBy = N'startedOn' AND @SortDescending = 0 THEN w.StartedOn END ASC,
             CASE WHEN @SortBy = N'startedOn' AND @SortDescending = 1 THEN w.StartedOn END DESC,
             CASE WHEN @SortBy = N'active' AND @SortDescending = 0 THEN w.IsActive END ASC,
             CASE WHEN @SortBy = N'active' AND @SortDescending = 1 THEN w.IsActive END DESC,
             CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'diocese', N'type', N'parish', N'city', N'startedOn', N'active') THEN w.Name END DESC,
             w.Name ASC, w.Id ASC
    OPTION (RECOMPILE);

    SELECT w.Id, w.PresenceId, pg.DioceseName, w.Name, w.WorkTypeId, t.Name AS WorkTypeName, w.ParishId, pa.Name AS ParishName, w.ParishInstitutionId,
           i.Name AS ParishInstitutionName, w.City, w.StartedOn, w.EndedOn, w.IsActive, hd.HeadName
    FROM @Page AS pg
    INNER JOIN dbo.CongregationWork AS w ON w.Id = pg.Id
    INNER JOIN dbo.CongregationWorkType AS t ON t.Id = w.WorkTypeId
    LEFT JOIN dbo.Parish AS pa ON pa.Id = w.ParishId
    LEFT JOIN Parish.Institution AS i ON i.Id = w.ParishInstitutionId
    OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(CONCAT(COALESCE(rp.FirstName, u.FirstName), N' ', COALESCE(rp.LastName, u.LastName)))) AS HeadName
                 FROM dbo.CongregationAssignment AS a
                 INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId AND m.IsDeleted = 0
                 LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                 WHERE a.WorkId = w.Id AND a.AssignmentKind = 2 AND a.RoleId IN (11, 13) AND a.EndDate IS NULL AND a.IsDeleted = 0
                 ORDER BY a.StartDate DESC, a.Id DESC) AS hd
    WHERE pg.RowNo > (@PageNumber - 1) * @PageSize AND pg.RowNo <= @PageNumber * @PageSize
    ORDER BY pg.RowNo;

    SELECT COUNT(1) AS TotalCount FROM @Page;
END
GO
