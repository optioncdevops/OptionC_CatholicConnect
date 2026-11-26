-- Congregation.usp_Absence_Manage version 2: the Away & Abroad grid of the Congregation portal (and the Absences tab of Member Details) is searched on every column it shows, not only the member name, city and host institution prefix.
-- ActionId 6 (list): @Search matches the member ("Last, First" and "First Last"), diocese, purpose, country (and the word Abroad when the country differs from the diocese's), city, host institution,
-- the start, expected-return and return dates (MM/DD/YYYY as the grid shows them) and the status text (Planned, Away, Overdue, Returned). ActionId 5 (get by id) is not searched.
-- @Search matches anywhere in the text and in any case (the typed text is trimmed and its wildcards % _ [ are escaped, so they are ordinary characters). The page and the count (the rows of @Rows)
-- use the same predicate. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in script 451.
-- Cost: a contains-match cannot use an index seek. The scope (presences in scope, members, house residents, status filter) is applied in the same statement and the absences of one congregation are
-- a few thousand at most; check the plan on realistic volume (backend-api-standards 0.28).
-- Depends on: 451_Congregation_Absence_Manage.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE Congregation.usp_Absence_Manage
    @ActionId           int,
    @CongregationId     int,
    @ProvinceId         int            = NULL,
    @HouseId            int            = NULL,
    @Id                 int            = NULL,
    @PresenceId         int            = NULL,
    @MemberId           int            = NULL,
    @AbsencePurposeId   int            = NULL,
    @CountryId          int            = NULL,
    @City               nvarchar(100)  = NULL,
    @HostInstitution    nvarchar(200)  = NULL,
    @AddressAbroad      nvarchar(255)  = NULL,
    @ContactPhone       nvarchar(20)   = NULL,
    @ContactEmail       nvarchar(255)  = NULL,
    @StartDate          date           = NULL,
    @ExpectedReturnDate date           = NULL,
    @ReturnDate         date           = NULL,
    @Notes              nvarchar(1000) = NULL,
    @Status             tinyint        = NULL,
    @CreatedBy          int            = NULL,
    @UpdatedBy          int            = NULL,
    @PageNumber         int            = 1,
    @PageSize           int            = 10,
    @Search             nvarchar(100)  = NULL,
    @SortBy             nvarchar(50)   = NULL,
    @SortDescending     bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 7
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Pattern nvarchar(202) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    DECLARE @DioceseId int, @CongregationType tinyint;

    IF @ActionId = 7        -- options
    BEGIN
        SELECT Id, Name FROM dbo.AbsencePurpose WHERE IsActive = 1 ORDER BY Id;

        SELECT Id, Name FROM dbo.Country WHERE IsActive = 1 ORDER BY Name, Id;

        SELECT (SELECT s.DioceseCountryId FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s WHERE s.PresenceId = @PresenceId) AS DioceseCountryId;
        RETURN;
    END

    IF @ActionId = 1        -- the member must be in scope (a Local Superior: a current resident)
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType
        FROM dbo.CongregationMember AS m
        INNER JOIN Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s ON s.PresenceId = m.PresenceId
        WHERE m.Id = @MemberId AND m.IsDeleted = 0
          AND (@HouseId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS cr
                                           WHERE cr.MemberId = m.Id AND cr.AssignmentKind = 1 AND cr.HouseId = @HouseId AND cr.EndDate IS NULL AND cr.IsDeleted = 0));
    ELSE IF @ActionId IN (2, 3, 4)   -- the row's member must be in scope
        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType
        FROM dbo.CongregationAbsence AS ab
        INNER JOIN dbo.CongregationMember AS m ON m.Id = ab.MemberId AND m.IsDeleted = 0
        INNER JOIN Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s ON s.PresenceId = m.PresenceId
        WHERE ab.Id = @Id AND ab.IsDeleted = 0
          AND (@HouseId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS cr
                                           WHERE cr.MemberId = m.Id AND cr.AssignmentKind = 1 AND cr.HouseId = @HouseId AND cr.EndDate IS NULL AND cr.IsDeleted = 0));

    IF @ActionId IN (1, 2, 3, 4)
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        EXEC dbo.usp_CongregationAbsence_Manage @ActionId = @ActionId, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @Id, @MemberId = @MemberId,
             @AbsencePurposeId = @AbsencePurposeId, @CountryId = @CountryId, @City = @City, @HostInstitution = @HostInstitution, @AddressAbroad = @AddressAbroad,
             @ContactPhone = @ContactPhone, @ContactEmail = @ContactEmail, @StartDate = @StartDate, @ExpectedReturnDate = @ExpectedReturnDate, @ReturnDate = @ReturnDate,
             @Notes = @Notes, @CreatedBy = @CreatedBy, @UpdatedBy = @UpdatedBy;
        RETURN;
    END

    -- 5 = get, 6 = list
    DECLARE @Rows TABLE
    (
        Id               int           NOT NULL PRIMARY KEY,
        DioceseName      nvarchar(250) NOT NULL,
        DioceseCountryId int           NULL,
        FirstName        nvarchar(100) NOT NULL,
        LastName         nvarchar(100) NOT NULL,
        PurposeName      nvarchar(100) NOT NULL,
        CountryName      nvarchar(200) NOT NULL,
        RowStatus        tinyint       NOT NULL
    );

    INSERT INTO @Rows (Id, DioceseName, DioceseCountryId, FirstName, LastName, PurposeName, CountryName, RowStatus)
    SELECT ab.Id, s.DioceseName, s.DioceseCountryId, ISNULL(COALESCE(rp.FirstName, u.FirstName), N''), ISNULL(COALESCE(rp.LastName, u.LastName), N''), pu.Name, co.Name,
           CASE WHEN ab.ReturnDate IS NOT NULL THEN 4 WHEN ab.StartDate > @Today THEN 1 WHEN ab.ExpectedReturnDate < @Today THEN 3 ELSE 2 END
    FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
    INNER JOIN dbo.CongregationMember AS m ON m.PresenceId = s.PresenceId AND m.IsDeleted = 0
    INNER JOIN dbo.CongregationAbsence AS ab ON ab.MemberId = m.Id AND ab.IsDeleted = 0
    INNER JOIN dbo.AbsencePurpose AS pu ON pu.Id = ab.AbsencePurposeId
    INNER JOIN dbo.Country AS co ON co.Id = ab.CountryId
    LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
    LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
    WHERE ((@ActionId = 5 AND ab.Id = @Id)
        OR (@ActionId = 6 AND (@MemberId IS NULL OR m.Id = @MemberId) AND (@PresenceId IS NULL OR s.PresenceId = @PresenceId)
            AND (@Status IS NULL
                 OR (@Status = 1 AND ab.ReturnDate IS NULL AND ab.StartDate > @Today)
                 OR (@Status = 2 AND ab.ReturnDate IS NULL AND ab.StartDate <= @Today)
                 OR (@Status = 3 AND ab.ReturnDate IS NULL AND ab.StartDate <= @Today AND ab.ExpectedReturnDate < @Today)
                 OR (@Status = 4 AND ab.ReturnDate IS NOT NULL))
            AND (@Pattern IS NULL
                 OR (@MemberId IS NULL AND (LTRIM(RTRIM(CONCAT(COALESCE(rp.LastName, u.LastName), N', ', COALESCE(rp.FirstName, u.FirstName)))) LIKE @Pattern
                                         OR LTRIM(RTRIM(CONCAT(COALESCE(rp.FirstName, u.FirstName), N' ', COALESCE(rp.LastName, u.LastName)))) LIKE @Pattern
                                         OR s.DioceseName LIKE @Pattern))
                 OR pu.Name LIKE @Pattern OR co.Name LIKE @Pattern
                 OR (s.DioceseCountryId IS NOT NULL AND ab.CountryId <> s.DioceseCountryId AND N'Abroad' LIKE @Pattern)
                 OR ab.City LIKE @Pattern OR ab.HostInstitution LIKE @Pattern
                 OR CONVERT(varchar(10), ab.StartDate, 101) LIKE @Pattern OR CONVERT(varchar(10), ab.ExpectedReturnDate, 101) LIKE @Pattern OR CONVERT(varchar(10), ab.ReturnDate, 101) LIKE @Pattern
                 OR CASE WHEN ab.ReturnDate IS NOT NULL THEN N'Returned' WHEN ab.StartDate > @Today THEN N'Planned' WHEN ab.ExpectedReturnDate < @Today THEN N'Overdue' ELSE N'Away' END LIKE @Pattern)))
      AND (@HouseId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS cr
                                       WHERE cr.MemberId = m.Id AND cr.AssignmentKind = 1 AND cr.HouseId = @HouseId AND cr.EndDate IS NULL AND cr.IsDeleted = 0))
    OPTION (RECOMPILE);

    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

    INSERT INTO @Page (Id)
    SELECT r.Id
    FROM @Rows AS r
    INNER JOIN dbo.CongregationAbsence AS ab ON ab.Id = r.Id
    ORDER BY CASE WHEN @SortBy = N'diocese' AND @SortDescending = 0 THEN r.DioceseName END ASC,
             CASE WHEN @SortBy = N'diocese' AND @SortDescending = 1 THEN r.DioceseName END DESC,
             CASE WHEN @SortBy = N'purpose' AND @SortDescending = 0 THEN r.PurposeName END ASC,
             CASE WHEN @SortBy = N'purpose' AND @SortDescending = 1 THEN r.PurposeName END DESC,
             CASE WHEN @SortBy = N'country' AND @SortDescending = 0 THEN r.CountryName END ASC,
             CASE WHEN @SortBy = N'country' AND @SortDescending = 1 THEN r.CountryName END DESC,
             CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN ab.City END ASC,
             CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN ab.City END DESC,
             CASE WHEN @SortBy = N'startDate' AND @SortDescending = 0 THEN ab.StartDate END ASC,
             CASE WHEN @SortBy = N'startDate' AND @SortDescending = 1 THEN ab.StartDate END DESC,
             CASE WHEN @SortBy = N'expectedReturnDate' AND @SortDescending = 0 THEN ab.ExpectedReturnDate END ASC,
             CASE WHEN @SortBy = N'expectedReturnDate' AND @SortDescending = 1 THEN ab.ExpectedReturnDate END DESC,
             CASE WHEN @SortBy = N'returnDate' AND @SortDescending = 0 THEN ab.ReturnDate END ASC,
             CASE WHEN @SortBy = N'returnDate' AND @SortDescending = 1 THEN ab.ReturnDate END DESC,
             CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.RowStatus END ASC,
             CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.RowStatus END DESC,
             CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'diocese', N'purpose', N'country', N'city', N'startDate', N'expectedReturnDate', N'returnDate', N'status') THEN r.LastName END DESC,
             CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'diocese', N'purpose', N'country', N'city', N'startDate', N'expectedReturnDate', N'returnDate', N'status') THEN r.FirstName END DESC,
             r.LastName ASC, r.FirstName ASC, ab.StartDate DESC, r.Id ASC
    OFFSET (CASE WHEN @ActionId = 5 THEN 0 ELSE (@PageNumber - 1) * @PageSize END) ROWS FETCH NEXT (CASE WHEN @ActionId = 5 THEN 1 ELSE @PageSize END) ROWS ONLY;

    SELECT ab.Id, ab.MemberId, m.PresenceId, r.DioceseName, r.FirstName, r.LastName, ab.AbsencePurposeId, r.PurposeName AS AbsencePurposeName, ab.CountryId, r.CountryName,
           ab.City, ab.HostInstitution, ab.AddressAbroad, ab.ContactPhone, ab.ContactEmail, ab.StartDate, ab.ExpectedReturnDate, ab.ReturnDate, ab.Notes, r.RowStatus AS AbsenceStatus,
           CAST(CASE WHEN r.DioceseCountryId IS NOT NULL AND ab.CountryId <> r.DioceseCountryId THEN 1 ELSE 0 END AS bit) AS IsAbroad
    FROM @Page AS pg
    INNER JOIN @Rows AS r ON r.Id = pg.Id
    INNER JOIN dbo.CongregationAbsence AS ab ON ab.Id = pg.Id
    INNER JOIN dbo.CongregationMember AS m ON m.Id = ab.MemberId
    ORDER BY pg.RowNo;

    IF @ActionId = 6
        SELECT COUNT(1) AS TotalCount FROM @Rows;
END
GO
