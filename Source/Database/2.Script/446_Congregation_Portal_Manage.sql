-- Religious Congregations, phase RC10 (owner decision 2026-11-23, rule 0.25): Congregation.usp_Portal_Manage, moved from dbo.usp_CongregationPortal_Manage because only the Congregation service
-- uses it. The body is the live definition of dbo.usp_CongregationPortal_Manage on 2026-11-23 (last script 378 (v3 of 354)), unchanged except the schema and the names of the moved objects
-- (dbo.fn_CongregationPortalScope -> Congregation.fn_PortalScope, dbo.usp_CongregationPortal*_Manage -> Congregation.usp_*_Manage). The old dbo copy is dropped by
-- 454_dbo_CongregationPortal_Drop.sql once the Congregation API calls this one.
-- Depends on: 440_Congregation_Schema.sql, 443_Congregation_PortalScope.sql and the objects named in the original header below. Safe to run more than once. Run with sqlcmd -C -I -b.
--
-- Original header (dbo version):
-- Religious Congregations, phase RC8: Congregation.usp_Portal_Manage version 3 (version 1 in script 354, version 2 in script 372; applied, not edited; the header of 354
-- describes every action, parameter and column). Built from the live definition of version 2 (read with OBJECT_DEFINITION 2026-11-23; identical to script 372; RC7 and RC9 did
-- not version it). Agreed with RC7 (approval-column contract items 2 and 5): 3 = presence get counts in ParishCount only the open links that are current
-- (ISNULL(ApprovalStatus, 2) = 2): a Pending or Declined proposal is not a parish the congregation serves. PendingApprovalCount stays as in version 2.
-- Every other action, parameter and column is the text of version 2.
-- Depends on: 372_dbo_CongregationPortal_Manage_V2.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

-- Religious Congregations, phase RC8: Congregation.usp_Portal_Manage version 2 (version 1 is in 354_dbo_CongregationPortal_Manage.sql, applied, not edited; its header describes
-- every action, parameter and column). Built from the live definition of version 1 (modify date 2026-11-20 12:09, unchanged by RC7 and RC9). Only the dashboard (action 1) changes:
--   PendingApprovalCount (0 in version 1) = the Pending (ApprovalStatus 1) assignments of the members counted by the dashboard (a Local Superior: the current residents of the house)
--   plus, for an account without a house (a Provincial), the Pending parish links of the presences in scope (decision RC19).
-- Every other action, parameter and column is the text of version 1.
-- Depends on: 354_dbo_CongregationPortal_Manage.sql, 390_dbo_CongregationApproval.sql (phase RC7), 370_dbo_CongregationApproval_Manage.sql (IX_CongregationAssignment_Approval,
-- IX_CongregationParish_Approval). Safe to run more than once. Run with sqlcmd -C -I -b.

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
          AND (@Search IS NULL OR pa.Name LIKE @Search + N'%')
        ORDER BY pa.Name, pa.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
