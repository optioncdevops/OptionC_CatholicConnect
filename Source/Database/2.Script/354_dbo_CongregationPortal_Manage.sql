-- Religious Congregations, phase RC6 (Doc/Migration/ReligiousCongregation/README.md section 10.2; Doc/Migration/ReligiousCongregation/PORTAL-FRONTEND-SHAPES.md items 2, 3, 4): the read-only
-- screens of the Congregation portal that are not a DPCommon feature: the dashboard, the presences (the dioceses where the congregation is present) and the house picker.
-- Scope (decision RC17), always from the token, never from the request: @CongregationId; @ProvinceId (a Provincial of a province, or a Local Superior: the province of the house's
-- presence; NULL = every presence of the congregation); @HouseId (a Local Superior only: the presence of the house, and only that house). A presence, house or member outside the scope is
-- not found / not counted.
-- "Today" is the database server's date (CAST(GETDATE() AS date)), as in RC4.
-- @ActionId, in order with no gap (DefaultNumber in C#):
--   1 = dashboard (One)         one row: DioceseCount (distinct dioceses of the active presences in scope), HouseCount (active houses), MemberCount (live members, status 1 to 5, not
--                               deleted; a Local Superior: the current residents of the house), InFormationCount (the RC3 rule: status 2 In Formation, or Active and neither perpetually
--                               professed (date, or current stage 14 / 16) nor ordained; religious persons only), AwayNowCount (an absence started on or before today and not returned),
--                               OverdueCount (an absence not returned whose expected return date is before today), PendingApprovalCount (0 until RC8).
--   2 = presence list (Two)     one page, then the total count. Columns: Id, DioceseId, DioceseName, ProvinceId, ProvinceName, ArrivedOn, Status, AgreementValidTo, HouseCount, MemberCount,
--                               AwayNowCount (counts for the page rows only). Filter @Status (1 Present, 2 Withdrawn); @Search is a diocese name prefix; @SortBy diocese (default),
--                               province, arrivedOn, status, agreementValidTo (tie-breaker diocese name, id).
--   3 = presence get (Three)    one row (none when not found or outside the scope): the list columns plus WithdrawnOn, AgreementSignedOn, ContactName, ContactEmail, ContactPhone, Notes,
--                               ParishCount (open parish links).
--   4 = house options (Four)    THREE result sets, always all: (1) the active house types (Id, Name); (2) the active houses in scope (Id, Name, PresenceId, DioceseName), of @PresenceId
--                               when given; (3) when @PresenceId is given and in scope: at most 20 parishes (not deleted) of the presence's diocese whose name starts with @Search (Id, Name,
--                               City), otherwise none.
--   Unknown ActionId: THROW 50001.
-- Indexes relied on: IX_CongregationPresence_CongregationId, PK_CongregationPresence, UX_CongregationHouse_PresenceId_Name, IX_CongregationMember_List (PresenceId, MemberStatus),
-- UX_CongregationAssignment_CurrentResidence / IX_CongregationAssignment_HouseId, IX_CongregationAbsence_Open, IX_CongregationParish_PresenceId, the parish search index of dbo.Parish
-- (DioceseId, Name). Plan check at 100,000 members: db-plan-354-congregation-portal.sql (RC6 TEST.md).
-- Depends on: 302_dbo_CongregationAssignment.sql, 300_dbo_FormationStage_Men.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE dbo.usp_CongregationPortal_Manage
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
               CAST(0 AS int) AS PendingApprovalCount;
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
          AND (@Search IS NULL OR d.Name LIKE @Search + N'%');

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
               (SELECT COUNT(1) FROM dbo.CongregationParish AS l WHERE l.PresenceId = p.Id AND l.IsDeleted = 0 AND l.EndedOn IS NULL) AS ParishCount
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
          AND (@Search IS NULL OR pa.Name LIKE @Search + N'%')
        ORDER BY pa.Name, pa.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
