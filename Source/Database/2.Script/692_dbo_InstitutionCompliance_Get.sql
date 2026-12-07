-- =============================================================================================================
-- Script      : 692_dbo_InstitutionCompliance_Get.sql
-- Database    : optionccom_parish
-- Schema      : dbo
-- Purpose     : Institutions, phase IN5 item IN5-10 (Doc/Migration/Institution/README.md decisions IN29, IN30, section 5.5; phase decisions T1, T3):
--               dbo.usp_InstitutionCompliance_Get, the Safe Environment Compliance report of the three owner portals (Diocese, Parish and Congregation services, through
--               DPCommon). Read only. Counts only: no person's name, date or contact data leaves the institution (IN30).
--               The caller's scope is the scope of dbo.usp_InstitutionReport_Get (670), itself the scope of dbo.usp_Institution_Manage v3 (662), copied exactly: from the
--               token, never from the request:
--                 diocese      @DioceseId: every live institution of the diocese (all owner kinds, IN6);
--                 parish       @DioceseId + @ParishId: the parish and its missions (IN24): the institutions they own (kind 2), are located in, or support (an open,
--                              live dbo.InstitutionParish row);
--                 congregation @CongregationId (+ @ProvinceId / @HouseId): the institutions of kind 3 owned by a presence of Congregation.fn_PortalScope.
--               Only active institutions are reported (a closed one has no current staff to keep compliant).
--               The status of each current person is dbo.fn_InstitutionSafeEnvironmentStatus (683, T3): 1 Compliant, 2 Due Soon (renewal within 90 days), 3 Expired,
--               4 Not Cleared (no record, a check that is not Cleared, or no training date).
-- ActionIds   : 1 the report (one page, then the total count): filters @SponsorKind, @InstitutionTypeId, @ComplianceStatus (1 every person compliant, 2 at least one
--                 due soon, 3 at least one expired or not cleared); @Search = a prefix of the name or the code; @SortBy whitelist name (default), code, type, owner,
--                 staff, compliance (the compliant share), attention (expired + not cleared); tie-breakers Name, Id.
--                 Columns: Id, Name, Code, InstitutionTypeName, SponsorKind, OwnerName, CurrentStaff, Compliant, DueSoon, Expired, NotCleared, CompliantPercent
--                 (whole number, 100 when there is no current staff).
--               2 the totals of the whole scope (no filter): one row Institutions, CurrentStaff, Compliant, DueSoon, Expired, NotCleared, InstitutionsNeedingAttention.
--               Any other value: THROW 50001.
-- Indexes     : as 670 (IX_Institution_List, IX_Institution_SponsorParishId, IX_Institution_LocatedInParishId, IX_Institution_SponsorPresenceId,
--               IX_InstitutionParish_ParishId), then per institution IX_InstitutionStaff_PersonKey (683) and IX_InstitutionSafeEnvironment_StaffId through the function.
--               No new index.
-- Plan check  : TO RUN on 100,000 institutions (with staff rows and records) before the phase closes: action 1 for each caller and each sort, action 2.
-- Depends on  : 620, 622, 662 / 670 (scope rule), 683, Congregation.fn_PortalScope.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-04, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_InstitutionCompliance_Get
    @ActionId          int,
    @DioceseId         int           = NULL,
    @ParishId          int           = NULL,
    @CongregationId    int           = NULL,
    @ProvinceId        int           = NULL,
    @HouseId           int           = NULL,
    @SponsorKind       tinyint       = NULL,
    @InstitutionTypeId int           = NULL,
    @ComplianceStatus  tinyint       = NULL,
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

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);

    -- The caller's portal (from the token), as scripts 662 and 670: 1 diocese, 2 parish (with its missions, IN24), 3 congregation (its presences).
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

    -- The active institutions the caller reads (the scope of 670), then the counts of their current persons by status.
    DECLARE @Scope TABLE (Id int NOT NULL PRIMARY KEY);

    INSERT INTO @Scope (Id)
    SELECT i.Id
    FROM dbo.Institution AS i
    WHERE i.IsDeleted = 0 AND i.IsActive = 1
      AND (   (@Caller = 1 AND i.DioceseId = @DioceseId)
           OR (@Caller = 2 AND i.DioceseId = @DioceseId
               AND (   (i.SponsorKind = 2 AND EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.SponsorParishId))
                    OR EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.LocatedInParishId)
                    OR EXISTS (SELECT 1 FROM dbo.InstitutionParish AS ip INNER JOIN @Parishes AS x ON x.Id = ip.ParishId
                               WHERE ip.InstitutionId = i.Id AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL)))
           OR (@Caller = 3 AND i.SponsorKind = 3 AND EXISTS (SELECT 1 FROM @Presences AS x WHERE x.Id = i.SponsorPresenceId)))
    OPTION (RECOMPILE);

    DECLARE @Counts TABLE (Id int NOT NULL PRIMARY KEY, CurrentStaff int NOT NULL, Compliant int NOT NULL, DueSoon int NOT NULL, Expired int NOT NULL, NotCleared int NOT NULL);

    INSERT INTO @Counts (Id, CurrentStaff, Compliant, DueSoon, Expired, NotCleared)
    SELECT s.Id, COUNT(f.PersonKey),
           ISNULL(SUM(CASE WHEN f.Status = 1 THEN 1 ELSE 0 END), 0), ISNULL(SUM(CASE WHEN f.Status = 2 THEN 1 ELSE 0 END), 0),
           ISNULL(SUM(CASE WHEN f.Status = 3 THEN 1 ELSE 0 END), 0), ISNULL(SUM(CASE WHEN f.Status = 4 THEN 1 ELSE 0 END), 0)
    FROM @Scope AS s
    LEFT JOIN dbo.fn_InstitutionSafeEnvironmentStatus(@Today) AS f ON f.InstitutionId = s.Id
    GROUP BY s.Id
    OPTION (RECOMPILE);

    IF @ActionId = 1        -- the report: one page, then the total count
    BEGIN
        DECLARE @Matches TABLE (Id int NOT NULL PRIMARY KEY);
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Matches (Id)
        SELECT c.Id
        FROM @Counts AS c
        INNER JOIN dbo.Institution AS i ON i.Id = c.Id
        WHERE (@SponsorKind IS NULL OR i.SponsorKind = @SponsorKind)
          AND (@InstitutionTypeId IS NULL OR i.InstitutionTypeId = @InstitutionTypeId)
          AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
          AND (@ComplianceStatus IS NULL
               OR (@ComplianceStatus = 1 AND c.DueSoon + c.Expired + c.NotCleared = 0)
               OR (@ComplianceStatus = 2 AND c.DueSoon > 0)
               OR (@ComplianceStatus = 3 AND c.Expired + c.NotCleared > 0))
        OPTION (RECOMPILE);

        INSERT INTO @Page (Id)
        SELECT i.Id
        FROM @Matches AS m
        INNER JOIN @Counts AS c ON c.Id = m.Id
        INNER JOIN dbo.Institution AS i ON i.Id = m.Id
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS cg ON cg.Id = p.CongregationId
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN i.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN i.Code END DESC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN t.Name END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN t.Name END DESC,
                 CASE WHEN @SortBy = N'owner' AND @SortDescending = 0 THEN CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN cg.Name ELSE N'~' END END ASC,
                 CASE WHEN @SortBy = N'owner' AND @SortDescending = 1 THEN CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN cg.Name ELSE N'~' END END DESC,
                 CASE WHEN @SortBy = N'staff' AND @SortDescending = 0 THEN c.CurrentStaff END ASC,
                 CASE WHEN @SortBy = N'staff' AND @SortDescending = 1 THEN c.CurrentStaff END DESC,
                 CASE WHEN @SortBy = N'compliance' AND @SortDescending = 0 THEN CASE WHEN c.CurrentStaff = 0 THEN 100 ELSE c.Compliant * 100 / c.CurrentStaff END END ASC,
                 CASE WHEN @SortBy = N'compliance' AND @SortDescending = 1 THEN CASE WHEN c.CurrentStaff = 0 THEN 100 ELSE c.Compliant * 100 / c.CurrentStaff END END DESC,
                 CASE WHEN @SortBy = N'attention' AND @SortDescending = 0 THEN c.Expired + c.NotCleared END ASC,
                 CASE WHEN @SortBy = N'attention' AND @SortDescending = 1 THEN c.Expired + c.NotCleared END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'code', N'type', N'owner', N'staff', N'compliance', N'attention') THEN i.Name END DESC,
                 i.Name ASC, i.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT i.Id, i.Name, i.Code, t.Name AS InstitutionTypeName, i.SponsorKind,
               CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN cg.Name ELSE N'Independent Catholic' END AS OwnerName,
               c.CurrentStaff, c.Compliant, c.DueSoon, c.Expired, c.NotCleared,
               CASE WHEN c.CurrentStaff = 0 THEN 100 ELSE c.Compliant * 100 / c.CurrentStaff END AS CompliantPercent
        FROM @Page AS pg
        INNER JOIN @Counts AS c ON c.Id = pg.Id
        INNER JOIN dbo.Institution AS i ON i.Id = pg.Id
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS cg ON cg.Id = p.CongregationId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Matches;
    END
    ELSE IF @ActionId = 2   -- the totals of the whole scope
    BEGIN
        SELECT COUNT(1) AS Institutions,
               ISNULL(SUM(CurrentStaff), 0) AS CurrentStaff,
               ISNULL(SUM(Compliant), 0) AS Compliant,
               ISNULL(SUM(DueSoon), 0) AS DueSoon,
               ISNULL(SUM(Expired), 0) AS Expired,
               ISNULL(SUM(NotCleared), 0) AS NotCleared,
               ISNULL(SUM(CASE WHEN Expired + NotCleared > 0 THEN 1 ELSE 0 END), 0) AS InstitutionsNeedingAttention
        FROM @Counts;
    END
END
GO
