-- Congregation.usp_Work_Manage version 2 and Congregation.usp_Parish_Manage version 2: the Works grid and the Parishes grid of the Congregation portal are searched on every column they show.
-- Work ActionId 5 (list): @Search matches the name, work type, diocese, parish, head (the same OUTER APPLY the result rows use, now also in the page query), started-on date (MM/DD/YYYY) and the status text (Active / Inactive).
-- Work ActionId 6 (parish picker): matches the parish name or city anywhere.
-- Parish ActionId 1 (list): @Search matches the parish (name, city), diocese, link (Serves In / Entrusted), started-on, agreement-valid-to and ended-on dates (MM/DD/YYYY), the approval text (Pending / Approved / Declined) and the diocese note.
-- @Search matches anywhere in the text and in any case (the typed text is trimmed and its wildcards % _ [ are escaped, so they are ordinary characters). The page and the count use the same predicate.
-- Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in the scripts they replace.
-- Cost: a contains-match cannot use an index seek. The scope (presences of the congregation, province or house) is applied first, so only the works and parish links of one congregation are scanned (hundreds);
-- the parish pickers are bounded by the one diocese of the presence (a few thousand parishes at most) and return TOP 20. Check the plans on realistic volume (backend-api-standards 0.28).
-- Depends on: 452_Congregation_Work_Manage.sql, 453_Congregation_Parish_Manage.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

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

    DECLARE @Pattern nvarchar(202) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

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
          AND (@Pattern IS NULL OR pa.Name LIKE @Pattern OR pa.City LIKE @Pattern)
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
    OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(CONCAT(COALESCE(rp.FirstName, u.FirstName), N' ', COALESCE(rp.LastName, u.LastName)))) AS HeadName
                 FROM dbo.CongregationAssignment AS a
                 INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId AND m.IsDeleted = 0
                 LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                 WHERE a.WorkId = w.Id AND a.AssignmentKind = 2 AND a.RoleId IN (11, 13) AND a.EndDate IS NULL AND a.IsDeleted = 0
                 ORDER BY a.StartDate DESC, a.Id DESC) AS hd
    WHERE @HouseId IS NULL
      AND (@PresenceId IS NULL OR s.PresenceId = @PresenceId)
      AND (@IsActive IS NULL OR w.IsActive = @IsActive)
      AND (@WorkTypeId IS NULL OR w.WorkTypeId = @WorkTypeId)
      AND (@Pattern IS NULL OR w.Name LIKE @Pattern OR t.Name LIKE @Pattern OR s.DioceseName LIKE @Pattern OR pa.Name LIKE @Pattern OR hd.HeadName LIKE @Pattern OR CONVERT(varchar(10), w.StartedOn, 101) LIKE @Pattern OR CASE WHEN w.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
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

CREATE OR ALTER PROCEDURE Congregation.usp_Parish_Manage
    @ActionId       int,
    @CongregationId int,
    @ProvinceId     int            = NULL,
    @HouseId        int            = NULL,
    @PresenceId     int            = NULL,
    @ParishId       int            = NULL,
    @LinkKind       tinyint        = NULL,
    @StartedOn      date           = NULL,
    @Notes          nvarchar(1000) = NULL,
    @Status         tinyint        = NULL,
    @ApprovalStatus tinyint        = NULL,
    @CreatedBy      int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Pattern nvarchar(202) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    IF @ActionId NOT BETWEEN 1 AND 2
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 2        -- propose: the Diocese insert, then Pending, one transaction
    BEGIN
        DECLARE @DioceseId int, @CongregationType tinyint, @Result int, @OwnTransaction bit;
        DECLARE @Out TABLE (Result int NOT NULL);

        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType
        FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
        WHERE s.PresenceId = @PresenceId AND @HouseId IS NULL;
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        SET @OwnTransaction = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
        IF @OwnTransaction = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION PortalParishPropose;

        INSERT INTO @Out (Result)
        EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @PresenceId = @PresenceId, @ParishId = @ParishId,
             @LinkKind = @LinkKind, @StartedOn = @StartedOn, @Notes = @Notes, @CreatedBy = @CreatedBy;
        SELECT @Result = Result FROM @Out;

        IF @Result > 0
            UPDATE dbo.CongregationParish SET ApprovalStatus = 1 WHERE Id = @Result;

        IF @OwnTransaction = 1
            COMMIT TRANSACTION;

        SELECT ISNULL(@Result, 0) AS Result;
        RETURN;
    END

    -- 1 = list
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL, DioceseName nvarchar(250) NOT NULL);

    INSERT INTO @Page (Id, DioceseName)
    SELECT l.Id, s.DioceseName
    FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
    INNER JOIN dbo.CongregationParish AS l ON l.PresenceId = s.PresenceId AND l.IsDeleted = 0
    INNER JOIN dbo.Parish AS pa ON pa.Id = l.ParishId
    WHERE @HouseId IS NULL
      AND (@PresenceId IS NULL OR s.PresenceId = @PresenceId)
      AND (@LinkKind IS NULL OR l.LinkKind = @LinkKind)
      AND (@Status IS NULL OR (@Status = 1 AND l.EndedOn IS NULL) OR (@Status = 2 AND l.EndedOn IS NOT NULL))
      AND (@ApprovalStatus IS NULL OR l.ApprovalStatus = @ApprovalStatus)
      AND (@Pattern IS NULL OR CONCAT_WS(N', ', NULLIF(pa.Name, N''), NULLIF(pa.City, N'')) LIKE @Pattern OR s.DioceseName LIKE @Pattern OR CASE l.LinkKind WHEN 1 THEN N'Serves In' WHEN 2 THEN N'Entrusted' ELSE N'' END LIKE @Pattern OR CONVERT(varchar(10), l.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), l.AgreementValidTo, 101) LIKE @Pattern OR CONVERT(varchar(10), l.EndedOn, 101) LIKE @Pattern OR CASE l.ApprovalStatus WHEN 1 THEN N'Pending' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Declined' ELSE N'' END LIKE @Pattern OR l.ApprovalNote LIKE @Pattern)
    ORDER BY CASE WHEN @SortBy = N'diocese' AND @SortDescending = 0 THEN s.DioceseName END ASC,
             CASE WHEN @SortBy = N'diocese' AND @SortDescending = 1 THEN s.DioceseName END DESC,
             CASE WHEN @SortBy = N'linkKind' AND @SortDescending = 0 THEN l.LinkKind END ASC,
             CASE WHEN @SortBy = N'linkKind' AND @SortDescending = 1 THEN l.LinkKind END DESC,
             CASE WHEN @SortBy = N'startedOn' AND @SortDescending = 0 THEN l.StartedOn END ASC,
             CASE WHEN @SortBy = N'startedOn' AND @SortDescending = 1 THEN l.StartedOn END DESC,
             CASE WHEN @SortBy = N'agreementValidTo' AND @SortDescending = 0 THEN l.AgreementValidTo END ASC,
             CASE WHEN @SortBy = N'agreementValidTo' AND @SortDescending = 1 THEN l.AgreementValidTo END DESC,
             CASE WHEN @SortBy = N'endedOn' AND @SortDescending = 0 THEN l.EndedOn END ASC,
             CASE WHEN @SortBy = N'endedOn' AND @SortDescending = 1 THEN l.EndedOn END DESC,
             CASE WHEN @SortBy = N'approval' AND @SortDescending = 0 THEN l.ApprovalStatus END ASC,
             CASE WHEN @SortBy = N'approval' AND @SortDescending = 1 THEN l.ApprovalStatus END DESC,
             CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'parish') NOT IN (N'diocese', N'linkKind', N'startedOn', N'agreementValidTo', N'endedOn', N'approval') THEN pa.Name END DESC,
             pa.Name ASC, l.Id ASC
    OPTION (RECOMPILE);

    SELECT l.Id, l.PresenceId, pg.DioceseName, l.ParishId, pa.Name AS ParishName, pa.City AS ParishCity, l.LinkKind, l.StartedOn, l.AgreementValidTo, l.EndedOn, l.Notes,
           l.ApprovalStatus, l.ApprovalNote
    FROM @Page AS pg
    INNER JOIN dbo.CongregationParish AS l ON l.Id = pg.Id
    INNER JOIN dbo.Parish AS pa ON pa.Id = l.ParishId
    WHERE pg.RowNo > (@PageNumber - 1) * @PageSize AND pg.RowNo <= @PageNumber * @PageSize
    ORDER BY pg.RowNo;

    SELECT COUNT(1) AS TotalCount FROM @Page;
END
GO
