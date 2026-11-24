-- Religious Congregations, phase RC10 (owner decision 2026-11-23, rule 0.25): Congregation.usp_Absence_Manage, moved from dbo.usp_CongregationPortalAbsence_Manage because only the Congregation service
-- uses it. The body is the live definition of dbo.usp_CongregationPortalAbsence_Manage on 2026-11-23 (last script 397), unchanged except the schema and the names of the moved objects
-- (dbo.fn_CongregationPortalScope -> Congregation.fn_PortalScope, dbo.usp_CongregationPortal*_Manage -> Congregation.usp_*_Manage). The old dbo copy is dropped by
-- 454_dbo_CongregationPortal_Drop.sql once the Congregation API calls this one.
-- Depends on: 440_Congregation_Schema.sql, 443_Congregation_PortalScope.sql and the objects named in the original header below. Safe to run more than once. Run with sqlcmd -C -I -b.
--
-- Original header (dbo version):
-- Religious Congregations, phase RC7 (README section 10.2 PortalAbsence; PORTAL-FRONTEND-SHAPES.md item 8): Congregation.usp_Absence_Manage, the away and abroad records of
-- the Congregation portal. Scope from the token (RC17): @CongregationId, @ProvinceId, @HouseId (Congregation.fn_PortalScope); a Local Superior reaches (reads and writes) the
-- absences of the current residents of the house. The writes run dbo.usp_CongregationAbsence_Manage (script 303) with the member's diocese and the congregation's type, so every rule
-- (overlap, dates, purposes, countries) and answer code applies unchanged. No approval (RC19).
-- @ActionId, in order with no gap (DefaultNumber in C#; the same numbers as the Diocese procedure):
--   1 = insert (One)          @MemberId (in scope), the absence columns, @CreatedBy. Result: as the Diocese action 1 (new Id, 0, -5, -6, -7, -98).
--   2 = update (Two)          @Id, the absence columns, @UpdatedBy. Result: as the Diocese action 2 (1, 0, -5, -6, -7, -98).
--   3 = record return (Three) @Id, @ReturnDate, @UpdatedBy. Result: as the Diocese action 3 (1, 0, -7, -97, -98).
--   4 = delete (Four)         @Id, @UpdatedBy. Result: as the Diocese action 4 (1, 0).
--   5 = get (Five)            @Id: one row with the list columns, or none.
--   6 = list (Six)            one page, then the total count: the absences of one member (@MemberId) or of every member of the presences in scope (optional @PresenceId); @Status
--                             1 planned, 2 away now (away and overdue), 3 overdue, 4 returned. Columns: the Diocese list columns plus DioceseName; IsAbroad compares the country
--                             with the country of the member's own diocese. @Search: member name, city or host institution prefix; @SortBy member (default), diocese, purpose,
--                             country, city, startDate, expectedReturnDate, returnDate, status.
--   7 = options (Seven)       THREE result sets: the active purposes, the active countries, and DioceseCountryId (the country of @PresenceId's diocese when it is in scope, else NULL).
--   Unknown ActionId: THROW 50001.
-- Indexes relied on: those of Congregation.fn_PortalScope, IX_CongregationMember_List, IX_CongregationAbsence (MemberId, StartDate), UX_CongregationAssignment_CurrentResidence.
-- Depends on: 392_dbo_CongregationPortalScope.sql, 303_dbo_CongregationAssignment_Manage.sql (dbo.usp_CongregationAbsence_Manage). Safe to run more than once.
-- Run with sqlcmd -C -I -b.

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
            AND (@Search IS NULL OR rp.FirstName LIKE @Search + N'%' OR rp.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%'
                 OR ab.City LIKE @Search + N'%' OR ab.HostInstitution LIKE @Search + N'%')))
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
