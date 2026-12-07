-- =============================================================================================================
-- Script      : 733_dbo_InstitutionReport_Get.sql
-- Database    : optionccom_parish
-- Schema      : dbo
-- Purpose     : Institutions, phase IN4 items IN4-1 to IN4-3 (Doc/Migration/Institution/README.md section 8, IN4 row; decisions IN6, IN24, IN32): dbo.usp_InstitutionReport_Get,
--               the Institutions report and the dashboard counts of the three owner portals (Diocese, Parish and Congregation services, through DPCommon). Read only.
--               The caller's scope is the scope of dbo.usp_Institution_Manage v3 (script 725), copied exactly: from the token, never from the request:
--                 diocese      @DioceseId: every live institution of the diocese (all owner kinds, IN6);
--                 parish       @DioceseId + @ParishId: the parish and its missions (IN24): the institutions they own (kind 2), are located in, or support (an open,
--                              live dbo.InstitutionParish row);
--                 congregation @CongregationId (+ @ProvinceId / @HouseId): the institutions of kind 3 owned by a presence of Congregation.fn_PortalScope.
-- ActionIds   : 1 the report (one page, then the total count): filters @SponsorKind, @InstitutionTypeId, @LocatedInParishId, @IsActive (1 active, 0 closed),
--                 @ParishRelation (parish caller only: 1 owned, 2 located in, 3 supported; ignored for the other callers); @Search = a prefix of the name or the code;
--                 @SortBy whitelist name (default), code, type, owner, diocese, parish, establishedOn, closedOn, status; tie-breakers Name, Id.
--                 Columns: Id, Name, Code, InstitutionTypeId, InstitutionTypeName, SponsorKind, OwnerName, DioceseId, DioceseName, LocatedInParishId, LocatedInParishName,
--                 HeadName and HeadJobRole (the current staff row whose job role has category Head, dbo.InstitutionRoleCategory 1, IN32; several: the earliest DateFrom,
--                 then Id; the name is the staff row's own, else that of the linked religious person, user or parish member, as in 737), StaffCount (current staff rows), SignInCount (current staff rows whose login is active in Institution.InstitutionUser), EstablishedOn,
--                 ClosedOn, IsActive, and for the parish caller IsOwned / IsLocatedIn / IsSupported (0 for the other callers). Names and roles only: no contact data.
--               2 the dashboard counts of the whole scope (no filter): one row Total, Active, Closed, DioceseOwned, ParishOwned, CongregationOwned, IndependentOwned,
--                 Owned, LocatedIn, Supported (the last three for the parish caller, 0 otherwise); then the types: the 5 types with the most institutions (count desc,
--                 then name) and one "Other" row (InstitutionTypeId NULL) with the rest when there is any.
--               Any other value: THROW 50001.
-- Indexes     : IX_Institution_List (DioceseId, SponsorKind), IX_Institution_SponsorParishId, IX_Institution_LocatedInParishId, IX_Institution_SponsorPresenceId,
--               IX_InstitutionParish_ParishId, IX_InstitutionStaff_List (InstitutionId first: head, staff and sign-in counts of the page only),
--               UX_InstitutionUser_UserId_InstitutionId, PK of Institution.JobRole. No new index (every one is created by 620, 622 and 718).
-- Plan check  : TO RUN on 100,000 institutions (with staff rows) before the phase closes: action 1 for each caller and each sort, action 2.
-- Depends on  : 620, 621, 622, 718, 725 (scope rule), Congregation.fn_PortalScope.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_InstitutionReport_Get
    @ActionId          int,
    @DioceseId         int           = NULL,
    @ParishId          int           = NULL,
    @CongregationId    int           = NULL,
    @ProvinceId        int           = NULL,
    @HouseId           int           = NULL,
    @SponsorKind       tinyint       = NULL,
    @InstitutionTypeId int           = NULL,
    @LocatedInParishId int           = NULL,
    @IsActive          bit           = NULL,
    @ParishRelation    tinyint       = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 10,
    @Search            nvarchar(100) = NULL,
    @SortBy            nvarchar(50)  = NULL,
    @SortDescending    bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId NOT BETWEEN 1 AND 2
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @HeadCategoryId int = 1, @TopTypes int = 5;

    -- The caller's portal (from the token), as script 725: 1 diocese, 2 parish (with its missions, IN24), 3 congregation (its presences).
    DECLARE @Caller tinyint = CASE WHEN @CongregationId > 0 THEN 3 WHEN @ParishId > 0 THEN 2 ELSE 1 END;
    DECLARE @Parishes TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @Presences TABLE (Id int NOT NULL PRIMARY KEY);

    IF @Caller = 2
        INSERT INTO @Parishes (Id)
        SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId AND IsDeleted = 0 AND (Id = @ParishId OR MainParishId = @ParishId);
    ELSE IF @Caller = 3
    BEGIN
        SET @DioceseId = NULL;
        INSERT INTO @Presences (Id)
        SELECT s.PresenceId FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s;
    END

    -- The institutions the caller reads, with the parish relations (one row each, so the filters and the counts read it once).
    DECLARE @Scope TABLE (Id int NOT NULL PRIMARY KEY, IsOwned bit NOT NULL, IsLocatedIn bit NOT NULL, IsSupported bit NOT NULL);

    INSERT INTO @Scope (Id, IsOwned, IsLocatedIn, IsSupported)
    SELECT r.Id, r.IsOwned, r.IsLocatedIn, r.IsSupported
    FROM (SELECT i.Id,
                 CAST(CASE WHEN @Caller = 2 AND i.SponsorKind = 2 AND EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.SponsorParishId) THEN 1 ELSE 0 END AS bit) AS IsOwned,
                 CAST(CASE WHEN @Caller = 2 AND EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.LocatedInParishId) THEN 1 ELSE 0 END AS bit) AS IsLocatedIn,
                 CAST(CASE WHEN @Caller = 2 AND EXISTS (SELECT 1 FROM dbo.InstitutionParish AS ip INNER JOIN @Parishes AS x ON x.Id = ip.ParishId
                                                         WHERE ip.InstitutionId = i.Id AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL) THEN 1 ELSE 0 END AS bit) AS IsSupported
          FROM dbo.Institution AS i
          WHERE i.IsDeleted = 0
            AND (   (@Caller IN (1, 2) AND i.DioceseId = @DioceseId)
                 OR (@Caller = 3 AND i.SponsorKind = 3 AND EXISTS (SELECT 1 FROM @Presences AS x WHERE x.Id = i.SponsorPresenceId)))) AS r
    WHERE @Caller <> 2 OR r.IsOwned = 1 OR r.IsLocatedIn = 1 OR r.IsSupported = 1
    OPTION (RECOMPILE);

    IF @ActionId = 1        -- the report: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @Matches TABLE (Id int NOT NULL PRIMARY KEY);

        INSERT INTO @Matches (Id)
        SELECT s.Id
        FROM @Scope AS s
        INNER JOIN dbo.Institution AS i ON i.Id = s.Id
        WHERE (@SponsorKind IS NULL OR i.SponsorKind = @SponsorKind)
          AND (@InstitutionTypeId IS NULL OR i.InstitutionTypeId = @InstitutionTypeId)
          AND (@LocatedInParishId IS NULL OR i.LocatedInParishId = @LocatedInParishId)
          AND (@IsActive IS NULL OR i.IsActive = @IsActive)
          AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
          AND (@ParishRelation IS NULL OR @Caller <> 2
               OR (@ParishRelation = 1 AND s.IsOwned = 1)
               OR (@ParishRelation = 2 AND s.IsLocatedIn = 1)
               OR (@ParishRelation = 3 AND s.IsSupported = 1))
        OPTION (RECOMPILE);

        INSERT INTO @Page (Id)
        SELECT i.Id
        FROM @Matches AS m
        INNER JOIN dbo.Institution AS i ON i.Id = m.Id
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.Parish AS lp ON lp.Id = i.LocatedInParishId
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN i.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN i.Code END DESC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN t.Name END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN t.Name END DESC,
                 CASE WHEN @SortBy = N'owner' AND @SortDescending = 0 THEN CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'~' END END ASC,
                 CASE WHEN @SortBy = N'owner' AND @SortDescending = 1 THEN CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'~' END END DESC,
                 CASE WHEN @SortBy = N'diocese' AND @SortDescending = 0 THEN d.Name END ASC,
                 CASE WHEN @SortBy = N'diocese' AND @SortDescending = 1 THEN d.Name END DESC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 0 THEN lp.Name END ASC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 1 THEN lp.Name END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN i.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN i.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'closedOn' AND @SortDescending = 0 THEN i.ClosedOn END ASC,
                 CASE WHEN @SortBy = N'closedOn' AND @SortDescending = 1 THEN i.ClosedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN i.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN i.IsActive END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'code', N'type', N'owner', N'diocese', N'parish', N'establishedOn', N'closedOn', N'status') THEN i.Name END DESC,
                 i.Name ASC, i.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT i.Id, i.Name, i.Code, i.InstitutionTypeId, t.Name AS InstitutionTypeName, i.SponsorKind,
               CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'Independent Catholic' END AS OwnerName,
               i.DioceseId, d.Name AS DioceseName, i.LocatedInParishId, lp.Name AS LocatedInParishName,
               hd.HeadName, hd.HeadJobRole,
               (SELECT COUNT(1) FROM dbo.InstitutionStaff AS st WHERE st.InstitutionId = i.Id AND st.IsDeleted = 0 AND st.DateTo IS NULL) AS StaffCount,
               (SELECT COUNT(1) FROM dbo.InstitutionStaff AS st
                INNER JOIN Institution.InstitutionUser AS iu ON iu.UserId = st.AccountUserId AND iu.InstitutionId = st.InstitutionId AND iu.IsActive = 1
                WHERE st.InstitutionId = i.Id AND st.IsDeleted = 0 AND st.DateTo IS NULL) AS SignInCount,
               i.EstablishedOn, i.ClosedOn, i.IsActive, s.IsOwned, s.IsLocatedIn, s.IsSupported
        FROM @Page AS pg
        INNER JOIN @Scope AS s ON s.Id = pg.Id
        INNER JOIN dbo.Institution AS i ON i.Id = pg.Id
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.Parish AS lp ON lp.Id = i.LocatedInParishId
        OUTER APPLY (SELECT TOP (1)
                            LTRIM(RTRIM(CONCAT(COALESCE(st.FirstName, rp.FirstName, ud.FirstName, m.FirstName), N' ', COALESCE(st.LastName, rp.LastName, ud.LastName, m.LastName)))) AS HeadName,
                            jr.Name AS HeadJobRole
                     FROM dbo.InstitutionStaff AS st
                     INNER JOIN Institution.JobRole AS jr ON jr.Id = st.JobRoleId
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = st.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS ud ON ud.Id = st.UserId
                     LEFT JOIN Parish.Member AS m ON m.Id = st.MemberId
                     WHERE st.InstitutionId = i.Id AND st.IsDeleted = 0 AND st.DateTo IS NULL AND jr.RoleCategoryId = @HeadCategoryId
                     ORDER BY st.DateFrom, st.Id) AS hd
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Matches;
    END
    ELSE IF @ActionId = 2   -- the dashboard counts of the whole scope
    BEGIN
        SELECT COUNT(1) AS Total,
               ISNULL(SUM(CASE WHEN i.IsActive = 1 THEN 1 ELSE 0 END), 0) AS Active,
               ISNULL(SUM(CASE WHEN i.IsActive = 0 THEN 1 ELSE 0 END), 0) AS Closed,
               ISNULL(SUM(CASE WHEN i.SponsorKind = 1 THEN 1 ELSE 0 END), 0) AS DioceseOwned,
               ISNULL(SUM(CASE WHEN i.SponsorKind = 2 THEN 1 ELSE 0 END), 0) AS ParishOwned,
               ISNULL(SUM(CASE WHEN i.SponsorKind = 3 THEN 1 ELSE 0 END), 0) AS CongregationOwned,
               ISNULL(SUM(CASE WHEN i.SponsorKind = 4 THEN 1 ELSE 0 END), 0) AS IndependentOwned,
               ISNULL(SUM(CAST(s.IsOwned AS int)), 0) AS Owned,
               ISNULL(SUM(CAST(s.IsLocatedIn AS int)), 0) AS LocatedIn,
               ISNULL(SUM(CAST(s.IsSupported AS int)), 0) AS Supported
        FROM @Scope AS s
        INNER JOIN dbo.Institution AS i ON i.Id = s.Id;

        DECLARE @Types TABLE (InstitutionTypeId int NOT NULL PRIMARY KEY, InstitutionTypeName nvarchar(100) NOT NULL, InstitutionCount int NOT NULL, RowNo int NOT NULL);

        INSERT INTO @Types (InstitutionTypeId, InstitutionTypeName, InstitutionCount, RowNo)
        SELECT g.InstitutionTypeId, t.Name, g.InstitutionCount, ROW_NUMBER() OVER (ORDER BY g.InstitutionCount DESC, t.Name ASC, g.InstitutionTypeId ASC)
        FROM (SELECT i.InstitutionTypeId, COUNT(1) AS InstitutionCount
              FROM @Scope AS s
              INNER JOIN dbo.Institution AS i ON i.Id = s.Id
              GROUP BY i.InstitutionTypeId) AS g
        INNER JOIN dbo.InstitutionType AS t ON t.Id = g.InstitutionTypeId;

        SELECT r.InstitutionTypeId, r.InstitutionTypeName, r.InstitutionCount
        FROM (SELECT InstitutionTypeId, InstitutionTypeName, InstitutionCount, RowNo FROM @Types WHERE RowNo <= @TopTypes
              UNION ALL
              SELECT NULL, N'Other', SUM(InstitutionCount), @TopTypes + 1 FROM @Types WHERE RowNo > @TopTypes HAVING COUNT(1) > 0) AS r
        ORDER BY r.RowNo;
    END
END
GO
