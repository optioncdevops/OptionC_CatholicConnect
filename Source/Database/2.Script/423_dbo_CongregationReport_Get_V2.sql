-- Version 2 of dbo.usp_CongregationReport_Get (version 1 is script 420, which stays as applied). Same parameters, actions, columns and rules; from the plan check at 100,000
-- members (RC9 TEST.md):
--   * summary: the house, member, status, away-now and overdue counts are now one grouped read per table for every row of the list (the away count of version 1 sought the open
--     absences once per member: 100,000 seeks, 319,157 reads, 0.7 s); only the in-formation, work and parish counts stay per page row;
--   * away members and assignments ending: the congregation and diocese names are kept in the work table, so the sort no longer reads the scope table once per row (40,000 reads).
-- Religious Congregations, phase RC9 (Doc/Migration/ReligiousCongregation/README.md sections 5.4, 6.2, 8 and 10): the congregation reports, read only.
-- One procedure for two callers, the scope always from the token, never from the request:
--   * the Diocese API (CongregationReport, feature 37): @DioceseId = the token's diocese; optional filters @CongregationType (1 Men, 2 Women) and @PresenceId (one congregation);
--   * the Congregation portal (PortalReport, decision RC17): @CongregationId, @ProvinceId (NULL = every presence of the congregation) and @HouseId (a Local Superior: the presence of
--     the house, the house itself and its current residents only, an open Residence assignment, kind 1); optional filter @PresenceId (one diocese).
--   Exactly one of @DioceseId and @CongregationId is given: otherwise THROW 50002.
-- "Today" is the database server's date (CAST(GETDATE() AS date)), as in RC4. Abroad = the absence's country differs from the country of the presence's diocese (dbo.Diocese.CountryId).
-- Every list answers one page, then the total count (TotalCount). @Search is a name prefix. Sort columns are a whitelist with a unique tie-breaker; an unknown @SortBy sorts by the default.
-- @ActionId, in order with no gap (DefaultNumber in C#):
--   1 = summary (One)              one row per presence in scope: PresenceId, CongregationId, CongregationName, Abbreviation, CongregationType, DioceseName, ProvinceName,
--                                  PresenceStatus (1 Present, 2 Withdrawn), HouseCount (active houses), MemberCount (status 1 to 5), StatusActiveCount (1), StatusInFormationCount (2),
--                                  StatusRetiredCount (3), StatusInfirmCount (4), StatusExclaustratedCount (5), StatusLeftCount (6), StatusDeceasedCount (7), InFormationCount (the RC3 rule:
--                                  a religious person with status 2, or status 1 not perpetually professed (date, or current stage 14 / 16) and not ordained), AwayNowCount (live members
--                                  with an absence started on or before today and not returned), OverdueCount (of those, the expected return date is before today), WorkCount (active
--                                  works), ParishCount (open parish links). A Local Superior: the house only (HouseCount 0 or 1) and its current residents. Filter @Status = presence status.
--                                  Search: congregation name, abbreviation or diocese name prefix. @SortBy congregation (default) | abbreviation | type | diocese | province | status |
--                                  houses | members | awayNow; tie-breaker congregation name, presence id. The in-formation, overdue, work and parish counts are computed for the page rows only.
--   2 = away members (Two)         the open absences started on or before today (Away and Overdue): Id (absence), MemberId, PresenceId, the congregation columns, FirstName, LastName,
--                                  AbsencePurposeName, CountryName, City, HostInstitution, ContactPhone, ContactEmail, StartDate, ExpectedReturnDate, DaysOverdue (days past the expected
--                                  return, NULL when not overdue), IsAbroad, AbsenceStatus (2 Away, 3 Overdue). Filters @Status (1 Away Now = both, the default; 2 Overdue only),
--                                  @IsAbroad. Search: member first or last name, city or host institution prefix. @SortBy member (default) | congregation | diocese | purpose | country |
--                                  city | startDate | expectedReturnDate | status; tie-breaker last name, first name, absence id.
--   3 = assignments ending (Three) the open temporary assignments whose expected end date is on or before today + @Days (1 to 365, default 30), the overdue ones included:
--                                  Id (assignment), MemberId, PresenceId, the congregation columns, FirstName, LastName, AssignmentKind (1 to 6), TargetName (house, work, institution,
--                                  parish or place name), RoleName, StartDate, ExpectedEndDate, DaysLeft (negative when overdue), AssignmentStatus (2 Ending Soon, 3 Overdue). Filter
--                                  @Status (1 Ending Soon: today or later; 2 Overdue: before today; NULL both). Search: member first or last name or place prefix. @SortBy expectedEndDate
--                                  (default) | member | congregation | diocese | kind | place | role | startDate | status; tie-breaker expected end, last name, first name, assignment id.
--   4 = houses (Four)              the houses of the presences in scope: Id, PresenceId, the congregation columns, Name, HouseTypeName, ParishName, City, LocalSuperiorName (the latest
--                                  open Residence with role 1 Local Superior), ResidentCount, EstablishedOn, IsActive. Filter @IsActive. Search: house or congregation name prefix.
--                                  @SortBy congregation (default) | name | type | parish | city | establishedOn | active; tie-breaker congregation, house name, house id.
--   5 = works (Five)               the works of the presences in scope: Id, PresenceId, the congregation columns, Name, WorkTypeName, ParishName, City, HeadName (the latest open kind 2
--                                  assignment with role 11 Principal or 13 Administrator), StartedOn, IsActive. Filter @IsActive. Search: work or congregation name prefix. @SortBy
--                                  congregation (default) | name | type | parish | city | startedOn | active; tie-breaker congregation, work name, work id. A Local Superior gets no row
--                                  (works belong to the presence, not to a house); the summary's WorkCount and ParishCount are 0 for a Local Superior for the same reason.
--   Unknown ActionId: THROW 50001.
-- The congregation columns of every row: PresenceId, CongregationId, CongregationName, Abbreviation, CongregationType, DioceseName, ProvinceName.
-- Indexes relied on: IX_CongregationPresence_List (DioceseId, Status), IX_CongregationPresence_CongregationId, IX_CongregationMember_List (PresenceId, MemberStatus),
-- IX_CongregationAbsence_Open (filtered: open absences), IX_CongregationAssignment_TemporaryOpen (filtered: open temporary, by ExpectedEndDate), UX_CongregationAssignment_CurrentResidence,
-- UX_CongregationHouse_PresenceId_Name, UX_CongregationWork_PresenceId_Name, IX_CongregationAssignment_HouseId / _WorkId, IX_CongregationParish_PresenceId.
-- Plan check at 100,000 members: Source/Tests/Database/ReligiousCongregation/phase-9-reports-and-dashboard/db-plan-420-congregation-report.sql (RC9 TEST.md).
-- Depends on: 460, 467, 471, 300, 302, 330, 420. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE dbo.usp_CongregationReport_Get
    @ActionId         int,
    @DioceseId        int           = NULL,
    @CongregationType tinyint       = NULL,
    @CongregationId   int           = NULL,
    @ProvinceId       int           = NULL,
    @HouseId          int           = NULL,
    @PresenceId       int           = NULL,
    @Status           tinyint       = NULL,
    @IsAbroad         bit           = NULL,
    @IsActive         bit           = NULL,
    @Days             int           = 30,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @Search           nvarchar(100) = NULL,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId NOT BETWEEN 1 AND 5
        THROW 50001, 'Unknown ActionId.', 1;

    IF (@DioceseId IS NULL AND @CongregationId IS NULL) OR (@DioceseId IS NOT NULL AND @CongregationId IS NOT NULL)
        THROW 50002, 'Exactly one of DioceseId and CongregationId is required.', 1;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Desc bit = ISNULL(@SortDescending, 0);
    DECLARE @HousePresenceId int;

    IF @HouseId IS NOT NULL
        SELECT @HousePresenceId = h.PresenceId FROM dbo.CongregationHouse AS h WHERE h.Id = @HouseId AND h.IsDeleted = 0;

    -- The presences in scope with their names: a diocese has a few hundred at most, a congregation one per diocese.
    DECLARE @Scope TABLE
    (
        Id               int           NOT NULL PRIMARY KEY,
        DioceseId        int           NOT NULL,
        DioceseCountryId int           NULL,
        CongregationId   int           NOT NULL,
        CongregationName nvarchar(250) NOT NULL,
        Abbreviation     nvarchar(20)  NULL,
        CongregationType tinyint       NOT NULL,
        DioceseName      nvarchar(250) NOT NULL,
        ProvinceName     nvarchar(150) NULL,
        Status           tinyint       NOT NULL
    );

    INSERT INTO @Scope (Id, DioceseId, DioceseCountryId, CongregationId, CongregationName, Abbreviation, CongregationType, DioceseName, ProvinceName, Status)
    SELECT p.Id, p.DioceseId, d.CountryId, c.Id, c.Name, c.Abbreviation, c.CongregationType, d.Name, v.Name, p.Status
    FROM dbo.CongregationPresence AS p
    INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
    INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
    LEFT JOIN dbo.CongregationProvince AS v ON v.Id = p.ProvinceId
    WHERE p.IsDeleted = 0
      AND ((@DioceseId IS NOT NULL AND p.DioceseId = @DioceseId AND (@CongregationType IS NULL OR c.CongregationType = @CongregationType))
        OR (@CongregationId IS NOT NULL AND p.CongregationId = @CongregationId AND (@ProvinceId IS NULL OR p.ProvinceId = @ProvinceId)
            AND (@HouseId IS NULL OR p.Id = @HousePresenceId)))
      AND (@PresenceId IS NULL OR p.Id = @PresenceId)
    OPTION (RECOMPILE);

    IF @ActionId = 1        -- summary
    BEGIN
        DECLARE @Summary TABLE
        (
            Id                       int NOT NULL PRIMARY KEY,
            HouseCount               int NOT NULL DEFAULT (0),
            MemberCount              int NOT NULL DEFAULT (0),
            StatusActiveCount        int NOT NULL DEFAULT (0),
            StatusInFormationCount   int NOT NULL DEFAULT (0),
            StatusRetiredCount       int NOT NULL DEFAULT (0),
            StatusInfirmCount        int NOT NULL DEFAULT (0),
            StatusExclaustratedCount int NOT NULL DEFAULT (0),
            StatusLeftCount          int NOT NULL DEFAULT (0),
            StatusDeceasedCount      int NOT NULL DEFAULT (0),
            AwayNowCount             int NOT NULL DEFAULT (0),
            OverdueCount             int NOT NULL DEFAULT (0)
        );
        DECLARE @SummaryPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Summary (Id)
        SELECT s.Id
        FROM @Scope AS s
        WHERE (@Status IS NULL OR s.Status = @Status)
          AND (@Search IS NULL OR s.CongregationName LIKE @Search + N'%' OR s.Abbreviation LIKE @Search + N'%' OR s.DioceseName LIKE @Search + N'%');

        UPDATE x
        SET HouseCount = hc.Cnt
        FROM @Summary AS x
        INNER JOIN (SELECT h.PresenceId, COUNT(1) AS Cnt
                    FROM @Summary AS y
                    INNER JOIN dbo.CongregationHouse AS h ON h.PresenceId = y.Id AND h.IsDeleted = 0 AND h.IsActive = 1
                    WHERE @HouseId IS NULL OR h.Id = @HouseId
                    GROUP BY h.PresenceId) AS hc ON hc.PresenceId = x.Id
        OPTION (RECOMPILE);

        UPDATE x
        SET MemberCount = mc.MemberCount, StatusActiveCount = mc.S1, StatusInFormationCount = mc.S2, StatusRetiredCount = mc.S3, StatusInfirmCount = mc.S4,
            StatusExclaustratedCount = mc.S5, StatusLeftCount = mc.S6, StatusDeceasedCount = mc.S7
        FROM @Summary AS x
        INNER JOIN (SELECT m.PresenceId,
                           SUM(CASE WHEN m.MemberStatus BETWEEN 1 AND 5 THEN 1 ELSE 0 END) AS MemberCount,
                           SUM(CASE WHEN m.MemberStatus = 1 THEN 1 ELSE 0 END) AS S1, SUM(CASE WHEN m.MemberStatus = 2 THEN 1 ELSE 0 END) AS S2,
                           SUM(CASE WHEN m.MemberStatus = 3 THEN 1 ELSE 0 END) AS S3, SUM(CASE WHEN m.MemberStatus = 4 THEN 1 ELSE 0 END) AS S4,
                           SUM(CASE WHEN m.MemberStatus = 5 THEN 1 ELSE 0 END) AS S5, SUM(CASE WHEN m.MemberStatus = 6 THEN 1 ELSE 0 END) AS S6,
                           SUM(CASE WHEN m.MemberStatus = 7 THEN 1 ELSE 0 END) AS S7
                    FROM @Summary AS y
                    INNER JOIN dbo.CongregationMember AS m ON m.PresenceId = y.Id AND m.IsDeleted = 0
                    WHERE @HouseId IS NULL
                       OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS a
                                  WHERE a.MemberId = m.Id AND a.AssignmentKind = 1 AND a.HouseId = @HouseId AND a.EndDate IS NULL AND a.IsDeleted = 0)
                    GROUP BY m.PresenceId) AS mc ON mc.PresenceId = x.Id
        OPTION (RECOMPILE);

        -- Away now and overdue: read from the open absences (the filtered index IX_CongregationAbsence_Open is small), one member at most once per presence.
        UPDATE x
        SET AwayNowCount = ac.AwayNow, OverdueCount = ac.Overdue
        FROM @Summary AS x
        INNER JOIN (SELECT m.PresenceId, COUNT(DISTINCT m.Id) AS AwayNow, COUNT(DISTINCT CASE WHEN ab.ExpectedReturnDate < @Today THEN m.Id END) AS Overdue
                    FROM dbo.CongregationAbsence AS ab
                    INNER JOIN dbo.CongregationMember AS m ON m.Id = ab.MemberId AND m.IsDeleted = 0
                    INNER JOIN @Summary AS y ON y.Id = m.PresenceId
                    WHERE ab.ReturnDate IS NULL AND ab.IsDeleted = 0 AND ab.StartDate <= @Today
                      AND (@HouseId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS a
                                                        WHERE a.MemberId = m.Id AND a.AssignmentKind = 1 AND a.HouseId = @HouseId AND a.EndDate IS NULL AND a.IsDeleted = 0))
                    GROUP BY m.PresenceId) AS ac ON ac.PresenceId = x.Id
        OPTION (RECOMPILE);

        INSERT INTO @SummaryPage (Id)
        SELECT x.Id
        FROM @Summary AS x
        INNER JOIN @Scope AS s ON s.Id = x.Id
        ORDER BY CASE WHEN @SortBy = N'abbreviation' AND @Desc = 0 THEN s.Abbreviation END ASC,
                 CASE WHEN @SortBy = N'abbreviation' AND @Desc = 1 THEN s.Abbreviation END DESC,
                 CASE WHEN @SortBy = N'type' AND @Desc = 0 THEN s.CongregationType END ASC,
                 CASE WHEN @SortBy = N'type' AND @Desc = 1 THEN s.CongregationType END DESC,
                 CASE WHEN @SortBy = N'diocese' AND @Desc = 0 THEN s.DioceseName END ASC,
                 CASE WHEN @SortBy = N'diocese' AND @Desc = 1 THEN s.DioceseName END DESC,
                 CASE WHEN @SortBy = N'province' AND @Desc = 0 THEN s.ProvinceName END ASC,
                 CASE WHEN @SortBy = N'province' AND @Desc = 1 THEN s.ProvinceName END DESC,
                 CASE WHEN @SortBy = N'status' AND @Desc = 0 THEN s.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @Desc = 1 THEN s.Status END DESC,
                 CASE WHEN @SortBy = N'houses' AND @Desc = 0 THEN x.HouseCount END ASC,
                 CASE WHEN @SortBy = N'houses' AND @Desc = 1 THEN x.HouseCount END DESC,
                 CASE WHEN @SortBy = N'members' AND @Desc = 0 THEN x.MemberCount END ASC,
                 CASE WHEN @SortBy = N'members' AND @Desc = 1 THEN x.MemberCount END DESC,
                 CASE WHEN @SortBy = N'awayNow' AND @Desc = 0 THEN x.AwayNowCount END ASC,
                 CASE WHEN @SortBy = N'awayNow' AND @Desc = 1 THEN x.AwayNowCount END DESC,
                 CASE WHEN @Desc = 1 AND ISNULL(@SortBy, N'congregation') NOT IN (N'abbreviation', N'type', N'diocese', N'province', N'status', N'houses', N'members', N'awayNow')
                      THEN s.CongregationName END DESC,
                 s.CongregationName ASC, s.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT s.Id AS PresenceId, s.CongregationId, s.CongregationName, s.Abbreviation, s.CongregationType, s.DioceseName, s.ProvinceName, s.Status AS PresenceStatus,
               x.HouseCount, x.MemberCount, x.StatusActiveCount, x.StatusInFormationCount, x.StatusRetiredCount, x.StatusInfirmCount, x.StatusExclaustratedCount, x.StatusLeftCount,
               x.StatusDeceasedCount,
               (SELECT COUNT(1) FROM dbo.CongregationMember AS m
                WHERE m.PresenceId = s.Id AND m.IsDeleted = 0 AND m.ReligiousPersonId IS NOT NULL AND m.MemberStatus = 2
                  AND (@HouseId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS a
                                                    WHERE a.MemberId = m.Id AND a.AssignmentKind = 1 AND a.HouseId = @HouseId AND a.EndDate IS NULL AND a.IsDeleted = 0)))
             + (SELECT COUNT(1) FROM dbo.CongregationMember AS m
                OUTER APPLY (SELECT TOP (1) f.FormationStageId
                             FROM dbo.ReligiousPersonFormation AS f
                             WHERE f.PersonId = m.ReligiousPersonId
                             ORDER BY f.DateFrom DESC, f.DateTo DESC, f.SortOrder DESC, f.Id DESC) AS cur
                WHERE m.PresenceId = s.Id AND m.IsDeleted = 0 AND m.ReligiousPersonId IS NOT NULL AND m.MemberStatus = 1 AND m.PerpetualProfessionDate IS NULL
                  AND ISNULL(cur.FormationStageId, 0) NOT IN (14, 16)
                  AND NOT EXISTS (SELECT 1 FROM dbo.ReligiousPersonSacrament AS sc WHERE sc.PersonId = m.ReligiousPersonId AND sc.OrdinationDate IS NOT NULL)
                  AND (@HouseId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS a
                                                    WHERE a.MemberId = m.Id AND a.AssignmentKind = 1 AND a.HouseId = @HouseId AND a.EndDate IS NULL AND a.IsDeleted = 0))) AS InFormationCount,
               x.AwayNowCount, x.OverdueCount,
               CASE WHEN @HouseId IS NULL THEN (SELECT COUNT(1) FROM dbo.CongregationWork AS w WHERE w.PresenceId = s.Id AND w.IsDeleted = 0 AND w.IsActive = 1) ELSE 0 END AS WorkCount,
               CASE WHEN @HouseId IS NULL THEN (SELECT COUNT(1) FROM dbo.CongregationParish AS l WHERE l.PresenceId = s.Id AND l.IsDeleted = 0 AND l.EndedOn IS NULL) ELSE 0 END AS ParishCount
        FROM @SummaryPage AS pg
        INNER JOIN @Summary AS x ON x.Id = pg.Id
        INNER JOIN @Scope AS s ON s.Id = pg.Id
        ORDER BY pg.RowNo
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM @Summary;
    END
    ELSE IF @ActionId = 2   -- away members
    BEGIN
        DECLARE @Away TABLE
        (
            Id                 int           NOT NULL PRIMARY KEY,
            MemberId           int           NOT NULL,
            PresenceId         int           NOT NULL,
            CongregationName   nvarchar(250) NOT NULL,
            DioceseName        nvarchar(250) NOT NULL,
            FirstName          nvarchar(100) NOT NULL,
            LastName           nvarchar(100) NOT NULL,
            PurposeName        nvarchar(100) NOT NULL,
            CountryName        nvarchar(60)  NOT NULL,
            City               nvarchar(100) NULL,
            StartDate          date          NOT NULL,
            ExpectedReturnDate date          NULL,
            RowStatus          tinyint       NOT NULL,
            IsAbroad           bit           NOT NULL
        );
        DECLARE @AwayPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Away (Id, MemberId, PresenceId, CongregationName, DioceseName, FirstName, LastName, PurposeName, CountryName, City, StartDate, ExpectedReturnDate, RowStatus, IsAbroad)
        SELECT ab.Id, m.Id, m.PresenceId, s.CongregationName, s.DioceseName, ISNULL(COALESCE(rp.FirstName, u.FirstName), N''), ISNULL(COALESCE(rp.LastName, u.LastName), N''), pu.Name, co.Name, ab.City,
               ab.StartDate, ab.ExpectedReturnDate,
               CASE WHEN ab.ExpectedReturnDate < @Today THEN 3 ELSE 2 END,
               CAST(CASE WHEN s.DioceseCountryId IS NOT NULL AND ab.CountryId <> s.DioceseCountryId THEN 1 ELSE 0 END AS bit)
        FROM dbo.CongregationAbsence AS ab
        INNER JOIN dbo.CongregationMember AS m ON m.Id = ab.MemberId AND m.IsDeleted = 0
        INNER JOIN @Scope AS s ON s.Id = m.PresenceId
        INNER JOIN dbo.AbsencePurpose AS pu ON pu.Id = ab.AbsencePurposeId
        INNER JOIN dbo.Country AS co ON co.Id = ab.CountryId
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE ab.ReturnDate IS NULL AND ab.IsDeleted = 0 AND ab.StartDate <= @Today
          AND (ISNULL(@Status, 1) = 1 OR ab.ExpectedReturnDate < @Today)
          AND (@IsAbroad IS NULL OR @IsAbroad = CASE WHEN s.DioceseCountryId IS NOT NULL AND ab.CountryId <> s.DioceseCountryId THEN 1 ELSE 0 END)
          AND (@HouseId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS a
                                            WHERE a.MemberId = m.Id AND a.AssignmentKind = 1 AND a.HouseId = @HouseId AND a.EndDate IS NULL AND a.IsDeleted = 0))
          AND (@Search IS NULL OR rp.FirstName LIKE @Search + N'%' OR rp.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%'
               OR ab.City LIKE @Search + N'%' OR ab.HostInstitution LIKE @Search + N'%')
        OPTION (RECOMPILE);

        INSERT INTO @AwayPage (Id)
        SELECT r.Id
        FROM @Away AS r
        ORDER BY CASE WHEN @SortBy = N'congregation' AND @Desc = 0 THEN r.CongregationName END ASC,
                 CASE WHEN @SortBy = N'congregation' AND @Desc = 1 THEN r.CongregationName END DESC,
                 CASE WHEN @SortBy = N'diocese' AND @Desc = 0 THEN r.DioceseName END ASC,
                 CASE WHEN @SortBy = N'diocese' AND @Desc = 1 THEN r.DioceseName END DESC,
                 CASE WHEN @SortBy = N'purpose' AND @Desc = 0 THEN r.PurposeName END ASC,
                 CASE WHEN @SortBy = N'purpose' AND @Desc = 1 THEN r.PurposeName END DESC,
                 CASE WHEN @SortBy = N'country' AND @Desc = 0 THEN r.CountryName END ASC,
                 CASE WHEN @SortBy = N'country' AND @Desc = 1 THEN r.CountryName END DESC,
                 CASE WHEN @SortBy = N'city' AND @Desc = 0 THEN r.City END ASC,
                 CASE WHEN @SortBy = N'city' AND @Desc = 1 THEN r.City END DESC,
                 CASE WHEN @SortBy = N'startDate' AND @Desc = 0 THEN r.StartDate END ASC,
                 CASE WHEN @SortBy = N'startDate' AND @Desc = 1 THEN r.StartDate END DESC,
                 CASE WHEN @SortBy = N'expectedReturnDate' AND @Desc = 0 THEN r.ExpectedReturnDate END ASC,
                 CASE WHEN @SortBy = N'expectedReturnDate' AND @Desc = 1 THEN r.ExpectedReturnDate END DESC,
                 CASE WHEN @SortBy = N'status' AND @Desc = 0 THEN r.RowStatus END ASC,
                 CASE WHEN @SortBy = N'status' AND @Desc = 1 THEN r.RowStatus END DESC,
                 CASE WHEN @Desc = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'congregation', N'diocese', N'purpose', N'country', N'city', N'startDate', N'expectedReturnDate', N'status')
                      THEN r.LastName END DESC,
                 CASE WHEN @Desc = 1 AND ISNULL(@SortBy, N'member') NOT IN (N'congregation', N'diocese', N'purpose', N'country', N'city', N'startDate', N'expectedReturnDate', N'status')
                      THEN r.FirstName END DESC,
                 r.LastName ASC, r.FirstName ASC, r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT r.Id, r.MemberId, r.PresenceId, s.CongregationId, s.CongregationName, s.Abbreviation, s.CongregationType, s.DioceseName, s.ProvinceName,
               r.FirstName, r.LastName, r.PurposeName AS AbsencePurposeName, r.CountryName, r.City, ab.HostInstitution, ab.ContactPhone, ab.ContactEmail,
               r.StartDate, r.ExpectedReturnDate, CASE WHEN r.RowStatus = 3 THEN DATEDIFF(DAY, r.ExpectedReturnDate, @Today) END AS DaysOverdue,
               r.IsAbroad, r.RowStatus AS AbsenceStatus
        FROM @AwayPage AS pg
        INNER JOIN @Away AS r ON r.Id = pg.Id
        INNER JOIN @Scope AS s ON s.Id = r.PresenceId
        INNER JOIN dbo.CongregationAbsence AS ab ON ab.Id = r.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Away;
    END
    ELSE IF @ActionId = 3   -- assignments ending
    BEGIN
        DECLARE @Until date = DATEADD(DAY, ISNULL(@Days, 30), @Today);
        DECLARE @Ending TABLE
        (
            Id              int           NOT NULL PRIMARY KEY,
            MemberId        int           NOT NULL,
            PresenceId      int           NOT NULL,
            CongregationName nvarchar(250) NOT NULL,
            DioceseName     nvarchar(250) NOT NULL,
            FirstName       nvarchar(100) NOT NULL,
            LastName        nvarchar(100) NOT NULL,
            AssignmentKind  tinyint       NOT NULL,
            TargetName      nvarchar(250) NULL,
            RoleName        nvarchar(100) NOT NULL,
            StartDate       date          NOT NULL,
            ExpectedEndDate date          NOT NULL,
            RowStatus       tinyint       NOT NULL
        );
        DECLARE @EndingPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Ending (Id, MemberId, PresenceId, CongregationName, DioceseName, FirstName, LastName, AssignmentKind, TargetName, RoleName, StartDate, ExpectedEndDate, RowStatus)
        SELECT a.Id, m.Id, m.PresenceId, s.CongregationName, s.DioceseName, ISNULL(COALESCE(rp.FirstName, u.FirstName), N''), ISNULL(COALESCE(rp.LastName, u.LastName), N''), a.AssignmentKind,
               CASE a.AssignmentKind WHEN 1 THEN h.Name WHEN 2 THEN w.Name WHEN 3 THEN i.Name WHEN 4 THEN pa.Name ELSE a.PlaceName END,
               ro.Name, a.StartDate, a.ExpectedEndDate,
               CASE WHEN a.ExpectedEndDate < @Today THEN 3 ELSE 2 END
        FROM dbo.CongregationAssignment AS a
        INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId AND m.IsDeleted = 0
        INNER JOIN @Scope AS s ON s.Id = m.PresenceId
        INNER JOIN dbo.CongregationRole AS ro ON ro.Id = a.RoleId
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        LEFT JOIN dbo.CongregationHouse AS h ON h.Id = a.HouseId
        LEFT JOIN dbo.CongregationWork AS w ON w.Id = a.WorkId
        LEFT JOIN Parish.Institution AS i ON i.Id = a.ParishInstitutionId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = a.ParishId
        WHERE a.IsTemporary = 1 AND a.EndDate IS NULL AND a.IsDeleted = 0 AND a.ExpectedEndDate <= @Until
          AND (@Status IS NULL OR (@Status = 1 AND a.ExpectedEndDate >= @Today) OR (@Status = 2 AND a.ExpectedEndDate < @Today))
          AND (@HouseId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS r
                                            WHERE r.MemberId = m.Id AND r.AssignmentKind = 1 AND r.HouseId = @HouseId AND r.EndDate IS NULL AND r.IsDeleted = 0))
          AND (@Search IS NULL OR rp.FirstName LIKE @Search + N'%' OR rp.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%'
               OR (CASE a.AssignmentKind WHEN 1 THEN h.Name WHEN 2 THEN w.Name WHEN 3 THEN i.Name WHEN 4 THEN pa.Name ELSE a.PlaceName END) LIKE @Search + N'%')
        OPTION (RECOMPILE);

        INSERT INTO @EndingPage (Id)
        SELECT r.Id
        FROM @Ending AS r
        ORDER BY CASE WHEN @SortBy = N'member' AND @Desc = 0 THEN r.LastName END ASC,
                 CASE WHEN @SortBy = N'member' AND @Desc = 1 THEN r.LastName END DESC,
                 CASE WHEN @SortBy = N'member' AND @Desc = 0 THEN r.FirstName END ASC,
                 CASE WHEN @SortBy = N'member' AND @Desc = 1 THEN r.FirstName END DESC,
                 CASE WHEN @SortBy = N'congregation' AND @Desc = 0 THEN r.CongregationName END ASC,
                 CASE WHEN @SortBy = N'congregation' AND @Desc = 1 THEN r.CongregationName END DESC,
                 CASE WHEN @SortBy = N'diocese' AND @Desc = 0 THEN r.DioceseName END ASC,
                 CASE WHEN @SortBy = N'diocese' AND @Desc = 1 THEN r.DioceseName END DESC,
                 CASE WHEN @SortBy = N'kind' AND @Desc = 0 THEN r.AssignmentKind END ASC,
                 CASE WHEN @SortBy = N'kind' AND @Desc = 1 THEN r.AssignmentKind END DESC,
                 CASE WHEN @SortBy = N'place' AND @Desc = 0 THEN r.TargetName END ASC,
                 CASE WHEN @SortBy = N'place' AND @Desc = 1 THEN r.TargetName END DESC,
                 CASE WHEN @SortBy = N'role' AND @Desc = 0 THEN r.RoleName END ASC,
                 CASE WHEN @SortBy = N'role' AND @Desc = 1 THEN r.RoleName END DESC,
                 CASE WHEN @SortBy = N'startDate' AND @Desc = 0 THEN r.StartDate END ASC,
                 CASE WHEN @SortBy = N'startDate' AND @Desc = 1 THEN r.StartDate END DESC,
                 CASE WHEN @SortBy = N'status' AND @Desc = 0 THEN r.RowStatus END ASC,
                 CASE WHEN @SortBy = N'status' AND @Desc = 1 THEN r.RowStatus END DESC,
                 CASE WHEN @Desc = 1 AND ISNULL(@SortBy, N'expectedEndDate') NOT IN (N'member', N'congregation', N'diocese', N'kind', N'place', N'role', N'startDate', N'status')
                      THEN r.ExpectedEndDate END DESC,
                 r.ExpectedEndDate ASC, r.LastName ASC, r.FirstName ASC, r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT r.Id, r.MemberId, r.PresenceId, s.CongregationId, s.CongregationName, s.Abbreviation, s.CongregationType, s.DioceseName, s.ProvinceName,
               r.FirstName, r.LastName, r.AssignmentKind, r.TargetName, r.RoleName, r.StartDate, r.ExpectedEndDate, DATEDIFF(DAY, @Today, r.ExpectedEndDate) AS DaysLeft,
               r.RowStatus AS AssignmentStatus
        FROM @EndingPage AS pg
        INNER JOIN @Ending AS r ON r.Id = pg.Id
        INNER JOIN @Scope AS s ON s.Id = r.PresenceId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Ending;
    END
    ELSE IF @ActionId = 4   -- houses
    BEGIN
        DECLARE @Houses TABLE
        (
            Id            int           NOT NULL PRIMARY KEY,
            PresenceId    int           NOT NULL,
            Name          nvarchar(200) NOT NULL,
            HouseTypeName nvarchar(100) NOT NULL,
            ParishName    nvarchar(250) NULL,
            City          nvarchar(100) NULL,
            EstablishedOn date          NULL,
            IsActive      bit           NOT NULL
        );
        DECLARE @HousePage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Houses (Id, PresenceId, Name, HouseTypeName, ParishName, City, EstablishedOn, IsActive)
        SELECT h.Id, h.PresenceId, h.Name, t.Name, pa.Name, h.City, h.EstablishedOn, h.IsActive
        FROM @Scope AS s
        INNER JOIN dbo.CongregationHouse AS h ON h.PresenceId = s.Id AND h.IsDeleted = 0
        INNER JOIN dbo.CongregationHouseType AS t ON t.Id = h.HouseTypeId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = h.ParishId
        WHERE (@HouseId IS NULL OR h.Id = @HouseId)
          AND (@IsActive IS NULL OR h.IsActive = @IsActive)
          AND (@Search IS NULL OR h.Name LIKE @Search + N'%' OR s.CongregationName LIKE @Search + N'%')
        OPTION (RECOMPILE);

        INSERT INTO @HousePage (Id)
        SELECT r.Id
        FROM @Houses AS r
        INNER JOIN @Scope AS s ON s.Id = r.PresenceId
        ORDER BY CASE WHEN @SortBy = N'name' AND @Desc = 0 THEN r.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @Desc = 1 THEN r.Name END DESC,
                 CASE WHEN @SortBy = N'type' AND @Desc = 0 THEN r.HouseTypeName END ASC,
                 CASE WHEN @SortBy = N'type' AND @Desc = 1 THEN r.HouseTypeName END DESC,
                 CASE WHEN @SortBy = N'parish' AND @Desc = 0 THEN r.ParishName END ASC,
                 CASE WHEN @SortBy = N'parish' AND @Desc = 1 THEN r.ParishName END DESC,
                 CASE WHEN @SortBy = N'city' AND @Desc = 0 THEN r.City END ASC,
                 CASE WHEN @SortBy = N'city' AND @Desc = 1 THEN r.City END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @Desc = 0 THEN r.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @Desc = 1 THEN r.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'active' AND @Desc = 0 THEN r.IsActive END ASC,
                 CASE WHEN @SortBy = N'active' AND @Desc = 1 THEN r.IsActive END DESC,
                 CASE WHEN @Desc = 1 AND ISNULL(@SortBy, N'congregation') NOT IN (N'name', N'type', N'parish', N'city', N'establishedOn', N'active') THEN s.CongregationName END DESC,
                 s.CongregationName ASC, r.Name ASC, r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT r.Id, r.PresenceId, s.CongregationId, s.CongregationName, s.Abbreviation, s.CongregationType, s.DioceseName, s.ProvinceName,
               r.Name, r.HouseTypeName, r.ParishName, r.City, ls.LocalSuperiorName,
               (SELECT COUNT(1) FROM dbo.CongregationAssignment AS a INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
                WHERE a.HouseId = r.Id AND a.AssignmentKind = 1 AND a.EndDate IS NULL AND a.IsDeleted = 0 AND m.IsDeleted = 0) AS ResidentCount,
               r.EstablishedOn, r.IsActive
        FROM @HousePage AS pg
        INNER JOIN @Houses AS r ON r.Id = pg.Id
        INNER JOIN @Scope AS s ON s.Id = r.PresenceId
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(CONCAT(COALESCE(rp.FirstName, u.FirstName), N' ', COALESCE(rp.LastName, u.LastName)))) AS LocalSuperiorName
                     FROM dbo.CongregationAssignment AS a
                     INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId AND m.IsDeleted = 0
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                     WHERE a.HouseId = r.Id AND a.AssignmentKind = 1 AND a.RoleId = 1 AND a.EndDate IS NULL AND a.IsDeleted = 0
                     ORDER BY a.StartDate DESC, a.Id DESC) AS ls
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Houses;
    END
    ELSE IF @ActionId = 5   -- works
    BEGIN
        DECLARE @Works TABLE
        (
            Id           int           NOT NULL PRIMARY KEY,
            PresenceId   int           NOT NULL,
            Name         nvarchar(200) NOT NULL,
            WorkTypeName nvarchar(100) NOT NULL,
            ParishName   nvarchar(250) NULL,
            City         nvarchar(100) NULL,
            StartedOn    date          NULL,
            IsActive     bit           NOT NULL
        );
        DECLARE @WorkPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Works (Id, PresenceId, Name, WorkTypeName, ParishName, City, StartedOn, IsActive)
        SELECT w.Id, w.PresenceId, w.Name, t.Name, pa.Name, w.City, w.StartedOn, w.IsActive
        FROM @Scope AS s
        INNER JOIN dbo.CongregationWork AS w ON w.PresenceId = s.Id AND w.IsDeleted = 0
        INNER JOIN dbo.CongregationWorkType AS t ON t.Id = w.WorkTypeId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = w.ParishId
        WHERE @HouseId IS NULL
          AND (@IsActive IS NULL OR w.IsActive = @IsActive)
          AND (@Search IS NULL OR w.Name LIKE @Search + N'%' OR s.CongregationName LIKE @Search + N'%')
        OPTION (RECOMPILE);

        INSERT INTO @WorkPage (Id)
        SELECT r.Id
        FROM @Works AS r
        INNER JOIN @Scope AS s ON s.Id = r.PresenceId
        ORDER BY CASE WHEN @SortBy = N'name' AND @Desc = 0 THEN r.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @Desc = 1 THEN r.Name END DESC,
                 CASE WHEN @SortBy = N'type' AND @Desc = 0 THEN r.WorkTypeName END ASC,
                 CASE WHEN @SortBy = N'type' AND @Desc = 1 THEN r.WorkTypeName END DESC,
                 CASE WHEN @SortBy = N'parish' AND @Desc = 0 THEN r.ParishName END ASC,
                 CASE WHEN @SortBy = N'parish' AND @Desc = 1 THEN r.ParishName END DESC,
                 CASE WHEN @SortBy = N'city' AND @Desc = 0 THEN r.City END ASC,
                 CASE WHEN @SortBy = N'city' AND @Desc = 1 THEN r.City END DESC,
                 CASE WHEN @SortBy = N'startedOn' AND @Desc = 0 THEN r.StartedOn END ASC,
                 CASE WHEN @SortBy = N'startedOn' AND @Desc = 1 THEN r.StartedOn END DESC,
                 CASE WHEN @SortBy = N'active' AND @Desc = 0 THEN r.IsActive END ASC,
                 CASE WHEN @SortBy = N'active' AND @Desc = 1 THEN r.IsActive END DESC,
                 CASE WHEN @Desc = 1 AND ISNULL(@SortBy, N'congregation') NOT IN (N'name', N'type', N'parish', N'city', N'startedOn', N'active') THEN s.CongregationName END DESC,
                 s.CongregationName ASC, r.Name ASC, r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT r.Id, r.PresenceId, s.CongregationId, s.CongregationName, s.Abbreviation, s.CongregationType, s.DioceseName, s.ProvinceName,
               r.Name, r.WorkTypeName, r.ParishName, r.City, hd.HeadName, r.StartedOn, r.IsActive
        FROM @WorkPage AS pg
        INNER JOIN @Works AS r ON r.Id = pg.Id
        INNER JOIN @Scope AS s ON s.Id = r.PresenceId
        OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(CONCAT(COALESCE(rp.FirstName, u.FirstName), N' ', COALESCE(rp.LastName, u.LastName)))) AS HeadName
                     FROM dbo.CongregationAssignment AS a
                     INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId AND m.IsDeleted = 0
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                     WHERE a.WorkId = r.Id AND a.AssignmentKind = 2 AND a.RoleId IN (11, 13) AND a.EndDate IS NULL AND a.IsDeleted = 0
                     ORDER BY a.StartDate DESC, a.Id DESC) AS hd
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Works;
    END
END
GO
