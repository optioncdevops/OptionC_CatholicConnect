-- Religious Congregations, phase RC3 (Doc/Migration/ReligiousCongregation/README.md decision RC9, sections 5.4, 6.2, 7.1): the Formation tab of Congregation Details and of
-- Member Details. Read only: formation rows are written by the person forms (dbo.usp_ReligiousPerson_Manage, Diocese.usp_Person_Manage), never here. The design names the
-- procedure dbo.usp_CongregationFormation_Get; it has three actions, so it is named _Manage (database rules: one procedure per feature selected by @ActionId).
-- Every call takes @DioceseId (the token's diocese) and @CongregationType (the controller's type, 1 Men, 2 Women); a presence or member of another diocese or type is not found.
-- @ActionId, in order with no gap (DefaultNumber in C#):
--   1 = formation list (One)    the members of one presence who are in formation, one page, then the total count. Rule (RC3): a live member who is a religious person
--                               (not a pastor: pastors are ordained diocesan-clergy accounts) with
--                                 MemberStatus 2 In Formation, or
--                                 MemberStatus 1 Active, not perpetually professed (no PerpetualProfessionDate and the current stage is not 14 Perpetually Professed Sister
--                                 or 16 Perpetually Professed) and not ordained (no OrdinationDate in dbo.ReligiousPersonSacrament).
--                               Retired, infirm, exclaustrated, departed and deceased members are not listed. Religious seminarians (RoleId 35) of a men's congregation
--                               are listed like every other member.
--                               Current stage = the latest dbo.ReligiousPersonFormation row of the person (DateFrom, then DateTo, SortOrder, Id, descending); Since = its
--                               DateFrom; NULL when the person has no row. Columns: Id (member), PresenceId, ReligiousPersonId, MemberKind (1 Priest, 2 Brother,
--                               3 Seminarian, 4 Sister, as dbo.usp_CongregationMember_Manage derives it), FirstName, LastName, MemberStatus, FormationStageId,
--                               FormationStageName, StageSince, EntryDate, FirstProfessionDate, PerpetualProfessionDate.
--                               @FormationStageId filters on the current stage; @Search is a first or last name prefix; @SortBy name (default), kind, stage, since,
--                               entryDate, firstProfessionDate, perpetualProfessionDate (unique tie-breaker: last name, first name, member id).
--   2 = member history (Two)    TWO result sets, always both: (1) the member (Id, ReligiousPersonId, UserId, MemberKind), no row when not found; (2) every formation row of
--                               the person in date order (Id, FormationStageId, FormationStageName, Institution, HeadOfInstitution, DateFrom, DateTo, Place): the rows of
--                               dbo.ReligiousPersonFormation for a religious person, of Diocese.PersonFormation for a pastor (Head as HeadOfInstitution).
--   3 = stage options (Three)   the active stages of the type: Men IsForWomen = 0 (1 to 7 and 15 to 17), Women IsForWomen = 1 (8 to 14), by id.
-- Unknown ActionId: THROW 50001.
-- Indexes relied on: IX_CongregationMember_List (PresenceId, MemberStatus), PK_CongregationMember, IX_ReligiousPersonFormation_PersonId, IX_PersonFormation_UserId,
-- the PKs of dbo.ReligiousPerson, dbo.ReligiousPersonSacrament (PersonId), dbo.FormationStage. Plan check at 100,000 members: db-plan-301-formation.sql (phase RC3 TEST.md).
-- Depends on: 471_dbo_CongregationMember.sql, 300_dbo_FormationStage_Men.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE dbo.usp_CongregationFormation_Manage
    @ActionId         int,
    @DioceseId        int,
    @CongregationType tinyint,
    @Id               int           = NULL,
    @PresenceId       int           = NULL,
    @FormationStageId int           = NULL,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @Search           nvarchar(100) = NULL,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 3
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1        -- formation list: one page, then the total count
    BEGIN
        IF NOT EXISTS (SELECT 1
                       FROM dbo.CongregationPresence AS p
                       INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
                       WHERE p.Id = @PresenceId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType)
        BEGIN
            SELECT TOP (0) CAST(0 AS int) AS Id;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        DECLARE @Rows TABLE (Id int NOT NULL PRIMARY KEY, ReligiousPersonId int NOT NULL, MemberKind tinyint NOT NULL, FirstName nvarchar(100) NOT NULL,
                             LastName nvarchar(100) NOT NULL, FormationStageId int NULL, FormationStageName nvarchar(100) NULL, StageSince date NULL);
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        -- The Active and In Formation members of one presence are few: read once by the list index, each with its latest formation row, then filtered, sorted and paged.
        INSERT INTO @Rows (Id, ReligiousPersonId, MemberKind, FirstName, LastName, FormationStageId, FormationStageName, StageSince)
        SELECT x.Id, x.ReligiousPersonId, x.MemberKind, x.FirstName, x.LastName, x.FormationStageId, st.Name, x.DateFrom
        FROM (
            SELECT m.Id, m.ReligiousPersonId, m.MemberStatus, m.PerpetualProfessionDate,
                   CAST(CASE WHEN rp.RoleId = 35 THEN 3 WHEN rp.RoleId = 9 THEN 4 WHEN o.IsOrdained = 1 THEN 1 ELSE 2 END AS tinyint) AS MemberKind,
                   o.IsOrdained, rp.FirstName, ISNULL(rp.LastName, N'') AS LastName, cur.FormationStageId, cur.DateFrom
            FROM dbo.CongregationMember AS m
            INNER JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
            CROSS APPLY (SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.ReligiousPersonSacrament AS s WHERE s.PersonId = rp.Id AND s.OrdinationDate IS NOT NULL) THEN 1 ELSE 0 END AS bit) AS IsOrdained) AS o
            OUTER APPLY (SELECT TOP (1) f.FormationStageId, f.DateFrom
                         FROM dbo.ReligiousPersonFormation AS f
                         WHERE f.PersonId = rp.Id
                         ORDER BY f.DateFrom DESC, f.DateTo DESC, f.SortOrder DESC, f.Id DESC) AS cur
            WHERE m.PresenceId = @PresenceId AND m.MemberStatus IN (1, 2) AND m.IsDeleted = 0 AND m.ReligiousPersonId IS NOT NULL
              AND (@Search IS NULL OR rp.FirstName LIKE @Search + N'%' OR rp.LastName LIKE @Search + N'%')
        ) AS x
        LEFT JOIN dbo.FormationStage AS st ON st.Id = x.FormationStageId
        WHERE (x.MemberStatus = 2
               OR (x.PerpetualProfessionDate IS NULL AND ISNULL(x.FormationStageId, 0) NOT IN (14, 16) AND x.IsOrdained = 0))
          AND (@FormationStageId IS NULL OR x.FormationStageId = @FormationStageId);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM @Rows AS r
        INNER JOIN dbo.CongregationMember AS m ON m.Id = r.Id
        ORDER BY CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN r.MemberKind END ASC,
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
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'kind', N'stage', N'since', N'entryDate', N'firstProfessionDate', N'perpetualProfessionDate') THEN r.LastName END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'kind', N'stage', N'since', N'entryDate', N'firstProfessionDate', N'perpetualProfessionDate') THEN r.FirstName END DESC,
                 r.LastName ASC, r.FirstName ASC, r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT m.Id, m.PresenceId, r.ReligiousPersonId, r.MemberKind, r.FirstName, r.LastName, m.MemberStatus, r.FormationStageId, r.FormationStageName, r.StageSince,
               m.EntryDate, m.FirstProfessionDate, m.PerpetualProfessionDate
        FROM @Page AS pg
        INNER JOIN @Rows AS r ON r.Id = pg.Id
        INNER JOIN dbo.CongregationMember AS m ON m.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 2   -- member history: the member, then every formation row of the person
    BEGIN
        DECLARE @MemberId int, @ReligiousPersonId int, @UserId int;

        SELECT @MemberId = m.Id, @ReligiousPersonId = m.ReligiousPersonId, @UserId = m.UserId
        FROM dbo.CongregationMember AS m
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE m.Id = @Id AND m.IsDeleted = 0 AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;

        SELECT m.Id, m.ReligiousPersonId, m.UserId,
               CAST(CASE WHEN m.UserId IS NOT NULL THEN 1 WHEN rp.RoleId = 35 THEN 3 WHEN rp.RoleId = 9 THEN 4
                         WHEN EXISTS (SELECT 1 FROM dbo.ReligiousPersonSacrament AS s WHERE s.PersonId = rp.Id AND s.OrdinationDate IS NOT NULL) THEN 1 ELSE 2 END AS tinyint) AS MemberKind
        FROM dbo.CongregationMember AS m
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        WHERE m.Id = @MemberId;

        IF @ReligiousPersonId IS NOT NULL
            SELECT f.Id, f.FormationStageId, st.Name AS FormationStageName, f.Institution, f.HeadOfInstitution, f.DateFrom, f.DateTo, f.Place
            FROM dbo.ReligiousPersonFormation AS f
            INNER JOIN dbo.FormationStage AS st ON st.Id = f.FormationStageId
            WHERE f.PersonId = @ReligiousPersonId
            ORDER BY f.DateFrom, f.DateTo, f.SortOrder, f.Id;
        ELSE
            SELECT f.Id, f.FormationStageId, st.Name AS FormationStageName, f.Institution, f.Head AS HeadOfInstitution, f.DateFrom, f.DateTo, f.Place
            FROM Diocese.PersonFormation AS f
            INNER JOIN dbo.FormationStage AS st ON st.Id = f.FormationStageId
            WHERE f.UserId = @UserId
            ORDER BY f.DateFrom, f.DateTo, f.Id;
    END
    ELSE IF @ActionId = 3   -- stage options of the type
    BEGIN
        SELECT s.Id, s.Name
        FROM dbo.FormationStage AS s
        WHERE s.IsActive = 1 AND s.IsForWomen = CASE WHEN @CongregationType = 2 THEN 1 ELSE 0 END
        ORDER BY s.Id;
    END
END
GO
