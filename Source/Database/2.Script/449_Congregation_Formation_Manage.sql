-- Religious Congregations, phase RC10 (owner decision 2026-11-23, rule 0.25): Congregation.usp_Formation_Manage, moved from dbo.usp_CongregationPortalFormation_Manage because only the Congregation service
-- uses it. The body is the live definition of dbo.usp_CongregationPortalFormation_Manage on 2026-11-23 (last script 395), unchanged except the schema and the names of the moved objects
-- (dbo.fn_CongregationPortalScope -> Congregation.fn_PortalScope, dbo.usp_CongregationPortal*_Manage -> Congregation.usp_*_Manage). The old dbo copy is dropped by
-- 454_dbo_CongregationPortal_Drop.sql once the Congregation API calls this one.
-- Depends on: 440_Congregation_Schema.sql, 443_Congregation_PortalScope.sql and the objects named in the original header below. Safe to run more than once. Run with sqlcmd -C -I -b.
--
-- Original header (dbo version):
-- Religious Congregations, phase RC7 (README section 10.2 PortalFormation; PORTAL-FRONTEND-SHAPES.md item 6): Congregation.usp_Formation_Manage, the formation of the
-- Congregation portal. Scope from the token (RC17): @CongregationId, @ProvinceId, @HouseId (Congregation.fn_PortalScope); a Local Superior reaches the current residents of the
-- house only. The portal writes the formation rows itself (dbo.ReligiousPersonFormation of the member's religious person); a pastor member's formation (Diocese.PersonFormation) is
-- read only. The in-formation rule and the member history are those of dbo.usp_CongregationFormation_Manage (script 301, RC3).
-- @ActionId, in order with no gap (DefaultNumber in C#):
--   1 = list (One)            one page, then the total count: the members in formation (RC3 rule) of every presence in scope (optional @PresenceId, @FormationStageId on the
--                             current stage). Columns: the Diocese list columns (Id, PresenceId, ReligiousPersonId, MemberKind, FirstName, LastName, MemberStatus,
--                             FormationStageId, FormationStageName, StageSince, EntryDate, FirstProfessionDate, PerpetualProfessionDate) plus DioceseName. @Search: first or last
--                             name prefix; @SortBy name (default), diocese, kind, stage, since, entryDate, firstProfessionDate, perpetualProfessionDate.
--   2 = member history (Two)  @Id (a member in scope): the TWO result sets of dbo.usp_CongregationFormation_Manage action 2 (the member, then its formation rows); outside the scope
--                             both sets are empty.
--   3 = stage options (Three) the active stages of the congregation's type (Men IsForWomen 0, Women 1), by id.
--   4 = save row (Four)       @MemberId (in scope, a religious person), @Id (NULL = a new row, else a row of that person), @FormationStageId, @Institution, @HeadOfInstitution,
--                             @DateFrom, @DateTo, @Place. Result: the row Id, or 0 the member or the row is not found, -5 the member is a pastor (read only here), -6 the stage is
--                             not an active stage of the type, -7 DateTo before DateFrom. A new row takes the next SortOrder of the person.
--   5 = delete row (Five)     @Id (a formation row of a member in scope). Result: 1 deleted (the row is removed, as the person forms do), 0 not found.
--   Unknown ActionId: THROW 50001.
-- Indexes relied on: those of Congregation.fn_PortalScope, IX_CongregationMember_List, IX_ReligiousPersonFormation_PersonId, UX_CongregationAssignment_CurrentResidence.
-- Depends on: 392_dbo_CongregationPortalScope.sql, 301_dbo_CongregationFormation_Manage.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE Congregation.usp_Formation_Manage
    @ActionId          int,
    @CongregationId    int,
    @ProvinceId        int           = NULL,
    @HouseId           int           = NULL,
    @Id                int           = NULL,
    @PresenceId        int           = NULL,
    @MemberId          int           = NULL,
    @FormationStageId  int           = NULL,
    @Institution       nvarchar(200) = NULL,
    @HeadOfInstitution nvarchar(50)  = NULL,
    @DateFrom          date          = NULL,
    @DateTo            date          = NULL,
    @Place             nvarchar(150) = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 10,
    @Search            nvarchar(100) = NULL,
    @SortBy            nvarchar(50)  = NULL,
    @SortDescending    bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 5
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @DioceseId int, @CongregationType tinyint, @PersonId int, @IsPastor bit;

    IF @ActionId = 1        -- list: one page, then the total count
    BEGIN
        DECLARE @Rows TABLE (Id int NOT NULL PRIMARY KEY, DioceseName nvarchar(250) NOT NULL, ReligiousPersonId int NOT NULL, MemberKind tinyint NOT NULL,
                             FirstName nvarchar(100) NOT NULL, LastName nvarchar(100) NOT NULL, FormationStageId int NULL, FormationStageName nvarchar(100) NULL, StageSince date NULL);
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Rows (Id, DioceseName, ReligiousPersonId, MemberKind, FirstName, LastName, FormationStageId, FormationStageName, StageSince)
        SELECT x.Id, x.DioceseName, x.ReligiousPersonId, x.MemberKind, x.FirstName, x.LastName, x.FormationStageId, st.Name, x.DateFrom
        FROM (
            SELECT m.Id, s.DioceseName, m.ReligiousPersonId, m.MemberStatus, m.PerpetualProfessionDate,
                   CAST(CASE WHEN rp.RoleId = 35 THEN 3 WHEN rp.RoleId = 9 THEN 4 WHEN o.IsOrdained = 1 THEN 1 ELSE 2 END AS tinyint) AS MemberKind,
                   o.IsOrdained, rp.FirstName, ISNULL(rp.LastName, N'') AS LastName, cur.FormationStageId, cur.DateFrom
            FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
            INNER JOIN dbo.CongregationMember AS m ON m.PresenceId = s.PresenceId AND m.MemberStatus IN (1, 2) AND m.IsDeleted = 0 AND m.ReligiousPersonId IS NOT NULL
            INNER JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
            CROSS APPLY (SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.ReligiousPersonSacrament AS sc WHERE sc.PersonId = rp.Id AND sc.OrdinationDate IS NOT NULL) THEN 1 ELSE 0 END AS bit) AS IsOrdained) AS o
            OUTER APPLY (SELECT TOP (1) f.FormationStageId, f.DateFrom
                         FROM dbo.ReligiousPersonFormation AS f
                         WHERE f.PersonId = rp.Id
                         ORDER BY f.DateFrom DESC, f.DateTo DESC, f.SortOrder DESC, f.Id DESC) AS cur
            WHERE (@PresenceId IS NULL OR s.PresenceId = @PresenceId)
              AND (@Search IS NULL OR rp.FirstName LIKE @Search + N'%' OR rp.LastName LIKE @Search + N'%')
              AND (@HouseId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS a
                                               WHERE a.MemberId = m.Id AND a.AssignmentKind = 1 AND a.HouseId = @HouseId AND a.EndDate IS NULL AND a.IsDeleted = 0))
        ) AS x
        LEFT JOIN dbo.FormationStage AS st ON st.Id = x.FormationStageId
        WHERE (x.MemberStatus = 2
               OR (x.PerpetualProfessionDate IS NULL AND ISNULL(x.FormationStageId, 0) NOT IN (14, 16) AND x.IsOrdained = 0))
          AND (@FormationStageId IS NULL OR x.FormationStageId = @FormationStageId)
        OPTION (RECOMPILE);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM @Rows AS r
        INNER JOIN dbo.CongregationMember AS m ON m.Id = r.Id
        ORDER BY CASE WHEN @SortBy = N'diocese' AND @SortDescending = 0 THEN r.DioceseName END ASC,
                 CASE WHEN @SortBy = N'diocese' AND @SortDescending = 1 THEN r.DioceseName END DESC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN r.MemberKind END ASC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN r.MemberKind END DESC,
                 CASE WHEN @SortBy = N'stage' AND @SortDescending = 0 THEN r.FormationStageName END ASC,
                 CASE WHEN @SortBy = N'stage' AND @SortDescending = 1 THEN r.FormationStageName END DESC,
                 CASE WHEN @SortBy = N'since' AND @SortDescending = 0 THEN r.StageSince END ASC,
                 CASE WHEN @SortBy = N'since' AND @SortDescending = 1 THEN r.StageSince END DESC,
                 CASE WHEN @SortBy = N'entryDate' AND @SortDescending = 0 THEN m.EntryDate END ASC,
                 CASE WHEN @SortBy = N'entryDate' AND @SortDescending = 1 THEN m.EntryDate END DESC,
                 CASE WHEN @SortBy = N'firstProfessionDate' AND @SortDescending = 0 THEN m.FirstProfessionDate END ASC,
                 CASE WHEN @SortBy = N'firstProfessionDate' AND @SortDescending = 1 THEN m.FirstProfessionDate END DESC,
                 CASE WHEN @SortBy = N'perpetualProfessionDate' AND @SortDescending = 0 THEN m.PerpetualProfessionDate END ASC,
                 CASE WHEN @SortBy = N'perpetualProfessionDate' AND @SortDescending = 1 THEN m.PerpetualProfessionDate END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'diocese', N'kind', N'stage', N'since', N'entryDate', N'firstProfessionDate', N'perpetualProfessionDate') THEN r.LastName END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'diocese', N'kind', N'stage', N'since', N'entryDate', N'firstProfessionDate', N'perpetualProfessionDate') THEN r.FirstName END DESC,
                 r.LastName ASC, r.FirstName ASC, r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT m.Id, m.PresenceId, r.DioceseName, r.ReligiousPersonId, r.MemberKind, r.FirstName, r.LastName, m.MemberStatus, r.FormationStageId, r.FormationStageName, r.StageSince,
               m.EntryDate, m.FirstProfessionDate, m.PerpetualProfessionDate
        FROM @Page AS pg
        INNER JOIN @Rows AS r ON r.Id = pg.Id
        INNER JOIN dbo.CongregationMember AS m ON m.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Rows;
        RETURN;
    END

    IF @ActionId = 3        -- stage options of the congregation's type
    BEGIN
        SELECT st.Id, st.Name
        FROM dbo.FormationStage AS st
        INNER JOIN dbo.Congregation AS c ON c.Id = @CongregationId
        WHERE st.IsActive = 1 AND st.IsForWomen = CASE WHEN c.CongregationType = 2 THEN 1 ELSE 0 END
        ORDER BY st.Id;
        RETURN;
    END

    -- The member of a history or a row save (the member of the row for a delete) must be in scope; a Local Superior: a current resident of the house.
    IF @ActionId = 5
        SELECT @MemberId = m.Id
        FROM dbo.ReligiousPersonFormation AS f
        INNER JOIN dbo.CongregationMember AS m ON m.ReligiousPersonId = f.PersonId AND m.IsDeleted = 0
        WHERE f.Id = @Id;
    ELSE IF @ActionId = 2
        SET @MemberId = @Id;

    SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType, @PersonId = m.ReligiousPersonId,
           @IsPastor = CASE WHEN m.UserId IS NOT NULL THEN 1 ELSE 0 END
    FROM dbo.CongregationMember AS m
    INNER JOIN Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s ON s.PresenceId = m.PresenceId
    WHERE m.Id = @MemberId AND m.IsDeleted = 0
      AND (@HouseId IS NULL OR EXISTS (SELECT 1 FROM dbo.CongregationAssignment AS a
                                       WHERE a.MemberId = m.Id AND a.AssignmentKind = 1 AND a.HouseId = @HouseId AND a.EndDate IS NULL AND a.IsDeleted = 0));

    IF @ActionId = 2        -- member history: the Diocese action 2 (two result sets)
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(NULL AS int) AS ReligiousPersonId, CAST(NULL AS int) AS UserId, CAST(0 AS tinyint) AS MemberKind;
            SELECT TOP (0) CAST(0 AS int) AS Id, CAST(0 AS int) AS FormationStageId, CAST(N'' AS nvarchar(100)) AS FormationStageName, CAST(N'' AS nvarchar(200)) AS Institution,
                   CAST(N'' AS nvarchar(50)) AS HeadOfInstitution, CAST(NULL AS date) AS DateFrom, CAST(NULL AS date) AS DateTo, CAST(NULL AS nvarchar(150)) AS Place;
            RETURN;
        END

        EXEC dbo.usp_CongregationFormation_Manage @ActionId = 2, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @Id = @MemberId;
        RETURN;
    END

    IF @DioceseId IS NULL
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 4        -- save a formation row of the member's religious person
    BEGIN
        IF @IsPastor = 1
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.FormationStage WHERE Id = @FormationStageId AND IsActive = 1 AND IsForWomen = CASE WHEN @CongregationType = 2 THEN 1 ELSE 0 END)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @DateFrom IS NULL OR @DateTo IS NULL OR @DateTo < @DateFrom
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF @Id IS NULL
        BEGIN
            INSERT INTO dbo.ReligiousPersonFormation (PersonId, FormationStageId, Institution, HeadOfInstitution, DateFrom, DateTo, Place, SortOrder)
            SELECT @PersonId, @FormationStageId, @Institution, @HeadOfInstitution, @DateFrom, @DateTo, NULLIF(@Place, N''),
                   ISNULL((SELECT MAX(f.SortOrder) FROM dbo.ReligiousPersonFormation AS f WHERE f.PersonId = @PersonId), 0) + 1;

            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END
        ELSE
        BEGIN
            UPDATE dbo.ReligiousPersonFormation
            SET FormationStageId = @FormationStageId, Institution = @Institution, HeadOfInstitution = @HeadOfInstitution, DateFrom = @DateFrom, DateTo = @DateTo,
                Place = NULLIF(@Place, N'')
            WHERE Id = @Id AND PersonId = @PersonId;

            SELECT CASE WHEN @@ROWCOUNT = 1 THEN @Id ELSE 0 END AS Result;
        END
    END
    ELSE                    -- 5 = delete a formation row
    BEGIN
        DELETE FROM dbo.ReligiousPersonFormation WHERE Id = @Id AND PersonId = @PersonId;

        SELECT @@ROWCOUNT AS Result;
    END
END
GO
