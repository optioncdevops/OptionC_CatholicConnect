-- Institutions, phase IN1 (the switch-over, items IN1-4 and IN1-6; Doc/Migration/Institution/README.md decisions IN1, IN5, IN24): dbo.usp_CongregationParishView_Get version 4
-- (versions 1 to 3: scripts 334, 336 and 400, applied, not edited; the header of 334 describes every action, parameter and result). The Parish portal's view of the congregations
-- reads the register dbo.Institution instead of Parish.Institution and dbo.CongregationWork (both retired by IN1), and the assignment contract of IN1-4 (kind 2 Institution with
-- dbo.CongregationAssignment.InstitutionId; kind 3 Parish Institution retired; WorkId and ParishInstitutionId are no longer read).
-- "The institutions of the parish" = Parish.fn_ParishInstitutions (script 707, the parish rule of 699: owned by the parish or its missions, located in them, or supported through
-- an open dbo.InstitutionParish), read once into a table variable.
-- Changes:
--   serving (actions 1 and 2): the current assignments of kind 4 Parish Ministry (unchanged) and of kind 2 Institution whose institution is one of the parish's (before: kind 3 on
--     the parish's Parish.Institution rows and kind 2 on the works located in the parish). Kind 2 now follows the approval rule of RC19 too (ISNULL(ApprovalStatus, 2) = 2), as
--     kind 3 did.
--   related presences (actions 1 and 3): an open parish link, a house in the parish (both unchanged) or a congregation institution (kind 3, SponsorPresenceId) among the parish's
--     institutions (before: a work located in the parish).
--   action 1 WorkCount: the presence's kind 3 institutions among the parish's institutions.
--   action 2 PlaceName: kind 4 the parish name (unchanged), kind 2 the institution's name (dbo.Institution on a.InstitutionId).
--   action 2 RoleName: kind 2 the institution job role's name (Institution.JobRole on a.InstitutionJobRoleId, IN32) instead of the derived congregation role; kind 4 keeps
--     dbo.CongregationRole. The role sort uses the same name.
--   action 3 result 3 (the works): the presence's kind 3 institutions among the parish's institutions, same columns: Id, Name, WorkTypeName (dbo.InstitutionType.Name), ParishInstitutionName
--     (always NULL: a register institution is not tied to a second institution), City, StartedOn (EstablishedOn), IsActive; by name, then id.
-- Same parameters, ActionIds (1 congregations, 2 religious serving, 3 one congregation; any other value THROWs 50001), result sets, columns, sorts and paging; every other statement
-- is the text of version 3.
-- Depends on: 400_dbo_CongregationParishView_Get_V3.sql (replaced), 620_dbo_Institution.sql, 621_Institution_JobRole.sql, 707_Parish_Parish360_InstitutionRegister.sql (Parish.fn_ParishInstitutions), and
-- the IN1-4 column script of the assignments (dbo.CongregationAssignment.InstitutionId, written by the assignments work of IN1): this procedure does not compile before that column
-- exists. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of version 3 (except the CongregationWork and Parish.Institution ones), the indexes of Parish.fn_ParishInstitutions, IX_Institution_SponsorPresenceId,
-- the index of dbo.CongregationAssignment.InstitutionId created with the column (IN1-4).

SET NOCOUNT ON;
GO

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

    -- The institutions of the parish (the register, IN1): owned by the parish or its missions, located in them, or supported (Parish.fn_ParishInstitutions, the rule of 699).
    DECLARE @Institutions TABLE (Id int NOT NULL PRIMARY KEY);

    IF @Found = 1
        INSERT INTO @Institutions (Id)
        SELECT ri.InstitutionId FROM Parish.fn_ParishInstitutions(@ParishId) AS ri;

    -- The current assignments serving in the parish (actions 1 and 2): by the parish (kind 4), by its institutions (kind 2 Institution, IN1-4).
    DECLARE @Serving TABLE (Id int NOT NULL PRIMARY KEY, PresenceId int NOT NULL);

    IF @ActionId IN (1, 2) AND @Found = 1
        INSERT INTO @Serving (Id, PresenceId)
        SELECT s.Id, m.PresenceId
        FROM (SELECT a.Id, a.MemberId
              FROM dbo.CongregationAssignment AS a
              WHERE a.ParishId = @ParishId AND a.AssignmentKind = 4 AND a.EndDate IS NULL AND a.IsDeleted = 0 AND ISNULL(a.ApprovalStatus, 2) = 2
              UNION ALL
              SELECT a.Id, a.MemberId
              FROM @Institutions AS i
              INNER JOIN dbo.CongregationAssignment AS a ON a.InstitutionId = i.Id
              WHERE a.AssignmentKind = 2 AND a.EndDate IS NULL AND a.IsDeleted = 0 AND ISNULL(a.ApprovalStatus, 2) = 2) AS s
        INNER JOIN dbo.CongregationMember AS m ON m.Id = s.MemberId AND m.IsDeleted = 0
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0
        OPTION (RECOMPILE);

    IF @ActionId IN (1, 3)
    BEGIN
        -- The presences related to the parish: an open parish link, a house located in it, or a congregation institution (kind 3) among the parish's institutions.
        DECLARE @Related TABLE (PresenceId int NOT NULL PRIMARY KEY);

        IF @Found = 1
            INSERT INTO @Related (PresenceId)
            SELECT r.PresenceId
            FROM (SELECT l.PresenceId FROM dbo.CongregationParish AS l WHERE l.ParishId = @ParishId AND l.EndedOn IS NULL AND l.IsDeleted = 0 AND ISNULL(l.ApprovalStatus, 2) = 2
                  UNION
                  SELECT h.PresenceId FROM dbo.CongregationHouse AS h WHERE h.ParishId = @ParishId AND h.IsDeleted = 0
                  UNION
                  SELECT i.SponsorPresenceId FROM @Institutions AS x INNER JOIN dbo.Institution AS i ON i.Id = x.Id WHERE i.SponsorKind = 3) AS r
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
               (SELECT MAX(l.LinkKind) FROM dbo.CongregationParish AS l WHERE l.PresenceId = r.PresenceId AND l.ParishId = @ParishId AND l.EndedOn IS NULL AND l.IsDeleted = 0 AND ISNULL(l.ApprovalStatus, 2) = 2)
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
                WHERE l.PresenceId = p.Id AND l.ParishId = @ParishId AND l.EndedOn IS NULL AND l.IsDeleted = 0 AND ISNULL(l.ApprovalStatus, 2) = 2 AND l.LinkKind = r.LinkKind) AS LinkStartedOn,
               (SELECT COUNT(1) FROM dbo.CongregationHouse AS h WHERE h.PresenceId = p.Id AND h.ParishId = @ParishId AND h.IsDeleted = 0) AS HouseCount,
               (SELECT COUNT(1) FROM @Institutions AS x INNER JOIN dbo.Institution AS i ON i.Id = x.Id WHERE i.SponsorKind = 3 AND i.SponsorPresenceId = p.Id) AS WorkCount,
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
        SELECT a.Id, ISNULL(COALESCE(rp.FirstName, u.FirstName), N''), ISNULL(COALESCE(rp.LastName, u.LastName), N''), c.Name, pl.PlaceName,
               CASE WHEN a.AssignmentKind = 2 AND jr.Id IS NOT NULL THEN jr.Name ELSE ro.Name END
        FROM @Serving AS s
        INNER JOIN dbo.CongregationAssignment AS a ON a.Id = s.Id
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
        INNER JOIN dbo.CongregationRole AS ro ON ro.Id = a.RoleId
        LEFT JOIN Institution.JobRole AS jr ON a.AssignmentKind = 2 AND jr.Id = a.InstitutionJobRoleId
        CROSS APPLY (SELECT TOP (1) c1.Name, c1.CongregationType
                     FROM dbo.CongregationPresence AS p
                     INNER JOIN dbo.Congregation AS c1 ON c1.Id = p.CongregationId
                     WHERE p.Id = s.PresenceId) AS c
        OUTER APPLY (SELECT TOP (1) pa.Name AS PlaceName FROM dbo.Parish AS pa WHERE a.AssignmentKind = 4 AND pa.Id = a.ParishId
                     UNION ALL
                     SELECT TOP (1) i.Name FROM dbo.Institution AS i WHERE a.AssignmentKind = 2 AND i.Id = a.InstitutionId) AS pl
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
    ELSE IF @ActionId = 3   -- congregation: the profile, its houses in the parish, its institutions (kind 3) among the parish's institutions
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
                     WHERE l.PresenceId = p.Id AND l.ParishId = @ParishId AND l.EndedOn IS NULL AND l.IsDeleted = 0 AND ISNULL(l.ApprovalStatus, 2) = 2
                     ORDER BY l.LinkKind DESC, l.StartedOn, l.Id) AS lk;

        SELECT h.Id, h.Name, t.Name AS HouseTypeName, h.City, h.EstablishedOn, h.IsActive
        FROM @Related AS r
        INNER JOIN dbo.CongregationHouse AS h ON h.PresenceId = r.PresenceId AND h.ParishId = @ParishId AND h.IsDeleted = 0
        INNER JOIN dbo.CongregationHouseType AS t ON t.Id = h.HouseTypeId
        ORDER BY h.Name, h.Id;

        SELECT i.Id, i.Name, t.Name AS WorkTypeName, CAST(NULL AS nvarchar(200)) AS ParishInstitutionName, i.City, i.EstablishedOn AS StartedOn, i.IsActive
        FROM @Related AS r
        INNER JOIN dbo.Institution AS i ON i.SponsorPresenceId = r.PresenceId AND i.SponsorKind = 3 AND i.IsDeleted = 0
        INNER JOIN @Institutions AS x ON x.Id = i.Id
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        ORDER BY i.Name, i.Id;
    END
END
GO
