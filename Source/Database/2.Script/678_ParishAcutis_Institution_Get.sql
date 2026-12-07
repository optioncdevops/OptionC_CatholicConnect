-- =============================================================================================================
-- Script      : 678_ParishAcutis_Institution_Get.sql
-- Database    : optionccom_parish
-- Schema      : ParishAcutis
-- Purpose     : Institutions, phase IN4 (item IN4-4; Doc/Migration/Institution/README.md section 7 and decisions IN6, IN22, IN32): the platform admin's read-only
--               view of the institution register (dbo.Institution) across every diocese, for the Acutis portal (menu "Institutions", ParishAcutis.ModuleFeature 17,
--               script 679). No portal scope: like the Acutis Diocese and Parish lists, the reader is a signed-in Acutis user with the right on the menu (checked by
--               the ParishAcutis API before the call). Read only. No staff contact data (README section 9): the head of an institution is given by name and job
--               role only; staff are counted.
--               Head of an institution (IN32): the current staff row (dbo.InstitutionStaff, DateTo NULL, live) whose job role (Institution.JobRole) has the
--               category 1 Head of dbo.InstitutionRoleCategory; the earliest such row (DateFrom, then Id) when there are several. Its name is the row's own name, else
--               the linked religious person's, pastor's or member's (as Institution.usp_Staff_Manage, script 666).
--               Live rows only: dbo.Institution.IsDeleted = 0 in a live diocese (dbo.Diocese.IsDeleted = 0).
-- ActionIds   : (DefaultNumber One to Four; any other value: THROW 50001)
--   1 list      one page across every diocese, then the total count. Filters: @DioceseId, @SponsorKind (owner kind 1 Diocese, 2 Parish, 3 Congregation, 4 Independent
--               Catholic), @InstitutionTypeId, @IsActive (1 active, 0 closed); @Search = prefix of the name or of the code (SARGable LIKE N'x%'). Sort whitelist
--               (@SortBy, any other value = name): diocese, name, code, type, owner, parish (located in), establishedOn, status; @SortDescending; tie-breaker
--               name then Id. Columns: Id, Name, Code, DioceseId, DioceseName, InstitutionTypeId, InstitutionTypeName, SponsorKind, OwnerName, LocatedInParishId,
--               LocatedInParishName, HeadName, HeadJobRoleName, StaffCount (current staff rows), EstablishedOn, ClosedOn, IsActive.
--   2 get       @Id: the institution (owner fields and the institution's own fields of dbo.Institution: address, phone, e-mail, website, motto, vision, mission;
--               not the logo), the head, the counts (StaffCount, SupportingParishCount, DocumentCount); second result set: the open supporting parishes
--               (dbo.InstitutionParish, EndedOn NULL) with ParishId, ParishName, MainParishName (of a mission), StartedOn. An unknown or deleted id gives an empty
--               first result set (and an empty second one).
--   3 options   the live dioceses (Id, Name), the active institution types (Id, Name), the owner kinds (Id, Name: 1 Diocese, 2 Parish, 3 Congregation,
--               4 Independent Catholic).
--   4 summary   one row: TotalCount, ActiveCount, ClosedCount, DioceseCount (dioceses with at least one institution); then per owner kind (SponsorKind, Name,
--               InstitutionCount; all four kinds, 0 included); then the @TopCount (1 to 50, default 5) dioceses with the most institutions (DioceseId, DioceseName,
--               InstitutionCount; ties by name, then id).
-- Indexes     : IX_Institution_Name and IX_Institution_Code (script 677: the all-dioceses sort and the prefix searches), IX_Institution_List (620: the diocese filter),
--               IX_InstitutionStaff_List (622: the staff count and the head per institution), IX_JobRole_List (621), IX_InstitutionParish_InstitutionId (620).
-- Depends on  : 003 (dbo.Diocese), 013_dbo_Parish.sql, 064_Parish_People.sql (Parish.Member), 072_dbo_ReligiousPerson.sql, 460_dbo_Congregation.sql
--               (dbo.CongregationPresence, dbo.Congregation), 619_dbo_InstitutionLookups.sql, 620_dbo_Institution.sql, 621_Institution_JobRole.sql,
--               622_dbo_InstitutionStaff.sql, 677_dbo_Institution_AllDiocesesIndexes.sql. The ParishAcutis schema exists (script 020).
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Plan check  : to run on 100,000 institutions over 200 dioceses and 1,000,000 staff rows (Source/Tests/Database/Institution/phase-4-reports-and-dashboards, to
--               write): action 1 with no filter, with a name prefix, a code prefix and a diocese; action 4. Expected: seeks on 677 / 620 indexes, the head and the
--               staff count read only for the page's rows.
-- Status      : written 2026-12-02, NOT applied (no database in the session). No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_Institution_Get
    @ActionId          int,
    @Id                int           = NULL,
    @DioceseId         int           = NULL,
    @SponsorKind       tinyint       = NULL,
    @InstitutionTypeId int           = NULL,
    @IsActive          bit           = NULL,
    @TopCount          int           = 5,
    @PageNumber        int           = 1,
    @PageSize          int           = 10,
    @Search            nvarchar(100) = NULL,
    @SortBy            nvarchar(50)  = NULL,
    @SortDescending    bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId NOT BETWEEN 1 AND 4
        THROW 50001, 'Unknown ActionId.', 1;

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @SortDescending = ISNULL(@SortDescending, 0);

    IF @ActionId = 1        -- list: one page across every diocese, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT i.Id
        FROM dbo.Institution AS i
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId AND d.IsDeleted = 0
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.Parish AS lp ON lp.Id = i.LocatedInParishId
        WHERE i.IsDeleted = 0
          AND (@DioceseId IS NULL OR i.DioceseId = @DioceseId)
          AND (@SponsorKind IS NULL OR i.SponsorKind = @SponsorKind)
          AND (@InstitutionTypeId IS NULL OR i.InstitutionTypeId = @InstitutionTypeId)
          AND (@IsActive IS NULL OR i.IsActive = @IsActive)
          AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'diocese' AND @SortDescending = 0 THEN d.Name END ASC,
                 CASE WHEN @SortBy = N'diocese' AND @SortDescending = 1 THEN d.Name END DESC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN i.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN i.Code END DESC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN t.Name END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN t.Name END DESC,
                 CASE WHEN @SortBy = N'owner' AND @SortDescending = 0 THEN CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'Independent Catholic' END END ASC,
                 CASE WHEN @SortBy = N'owner' AND @SortDescending = 1 THEN CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'Independent Catholic' END END DESC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 0 THEN lp.Name END ASC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 1 THEN lp.Name END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN i.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN i.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN i.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN i.IsActive END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'diocese', N'code', N'type', N'owner', N'parish', N'establishedOn', N'status') THEN i.Name END DESC,
                 i.Name ASC, i.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT i.Id, i.Name, i.Code, i.DioceseId, d.Name AS DioceseName, i.InstitutionTypeId, t.Name AS InstitutionTypeName, i.SponsorKind,
               CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'Independent Catholic' END AS OwnerName,
               i.LocatedInParishId, lp.Name AS LocatedInParishName, hd.HeadName, hd.HeadJobRoleName,
               (SELECT COUNT(1) FROM dbo.InstitutionStaff AS st WHERE st.InstitutionId = i.Id AND st.IsDeleted = 0 AND st.DateTo IS NULL) AS StaffCount,
               i.EstablishedOn, i.ClosedOn, i.IsActive
        FROM @Page AS pg
        INNER JOIN dbo.Institution AS i ON i.Id = pg.Id
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.Parish AS lp ON lp.Id = i.LocatedInParishId
        OUTER APPLY (SELECT TOP (1)
                            LTRIM(RTRIM(CONCAT(COALESCE(st.FirstName, rp.FirstName, ud.FirstName, m.FirstName), N' ', COALESCE(st.LastName, rp.LastName, ud.LastName, m.LastName)))) AS HeadName,
                            jr.Name AS HeadJobRoleName
                     FROM dbo.InstitutionStaff AS st
                     INNER JOIN Institution.JobRole AS jr ON jr.Id = st.JobRoleId AND jr.RoleCategoryId = 1
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = st.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS ud ON ud.Id = st.UserId
                     LEFT JOIN Parish.Member AS m ON m.Id = st.MemberId
                     WHERE st.InstitutionId = i.Id AND st.IsDeleted = 0 AND st.DateTo IS NULL
                     ORDER BY st.DateFrom, st.Id) AS hd
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Institution AS i
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId AND d.IsDeleted = 0
        WHERE i.IsDeleted = 0
          AND (@DioceseId IS NULL OR i.DioceseId = @DioceseId)
          AND (@SponsorKind IS NULL OR i.SponsorKind = @SponsorKind)
          AND (@InstitutionTypeId IS NULL OR i.InstitutionTypeId = @InstitutionTypeId)
          AND (@IsActive IS NULL OR i.IsActive = @IsActive)
          AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- get: one institution (read only), then its open supporting parishes
    BEGIN
        SELECT i.Id, i.Name, i.Code, i.DioceseId, d.Name AS DioceseName, i.InstitutionTypeId, t.Name AS InstitutionTypeName, i.SponsorKind,
               CASE i.SponsorKind WHEN 1 THEN d.Name WHEN 2 THEN sp.Name WHEN 3 THEN c.Name ELSE N'Independent Catholic' END AS OwnerName,
               i.LocatedInParishId, lp.Name AS LocatedInParishName, hd.HeadName, hd.HeadJobRoleName,
               (SELECT COUNT(1) FROM dbo.InstitutionStaff AS st WHERE st.InstitutionId = i.Id AND st.IsDeleted = 0 AND st.DateTo IS NULL) AS StaffCount,
               i.EstablishedOn, i.ClosedOn, i.IsActive,
               i.CatholicRecognitionOn, i.ClosedReason,
               i.AddressLine1, i.AddressLine2, i.City, s.Name AS StateName, i.ZipCode, co.Name AS CountryName, i.Phone, i.Email, i.Website,
               i.Motto, i.Vision, i.Mission,
               (SELECT COUNT(1) FROM dbo.InstitutionParish AS ip WHERE ip.InstitutionId = i.Id AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL) AS SupportingParishCount,
               (SELECT COUNT(1) FROM dbo.InstitutionDocument AS doc WHERE doc.InstitutionId = i.Id AND doc.IsDeleted = 0) AS DocumentCount
        FROM dbo.Institution AS i
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId AND d.IsDeleted = 0
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        LEFT JOIN dbo.Parish AS sp ON sp.Id = i.SponsorParishId
        LEFT JOIN dbo.CongregationPresence AS p ON p.Id = i.SponsorPresenceId
        LEFT JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.Parish AS lp ON lp.Id = i.LocatedInParishId
        LEFT JOIN dbo.State AS s ON s.Id = i.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = i.CountryId
        OUTER APPLY (SELECT TOP (1)
                            LTRIM(RTRIM(CONCAT(COALESCE(st.FirstName, rp.FirstName, ud.FirstName, m.FirstName), N' ', COALESCE(st.LastName, rp.LastName, ud.LastName, m.LastName)))) AS HeadName,
                            jr.Name AS HeadJobRoleName
                     FROM dbo.InstitutionStaff AS st
                     INNER JOIN Institution.JobRole AS jr ON jr.Id = st.JobRoleId AND jr.RoleCategoryId = 1
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = st.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS ud ON ud.Id = st.UserId
                     LEFT JOIN Parish.Member AS m ON m.Id = st.MemberId
                     WHERE st.InstitutionId = i.Id AND st.IsDeleted = 0 AND st.DateTo IS NULL
                     ORDER BY st.DateFrom, st.Id) AS hd
        WHERE i.Id = @Id AND i.IsDeleted = 0;

        SELECT ip.ParishId, pa.Name AS ParishName, mp.Name AS MainParishName, ip.StartedOn
        FROM dbo.InstitutionParish AS ip
        INNER JOIN dbo.Institution AS i ON i.Id = ip.InstitutionId AND i.IsDeleted = 0
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId AND d.IsDeleted = 0
        INNER JOIN dbo.Parish AS pa ON pa.Id = ip.ParishId
        LEFT JOIN dbo.Parish AS mp ON mp.Id = pa.MainParishId
        WHERE ip.InstitutionId = @Id AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL
        ORDER BY pa.Name, ip.ParishId;
    END
    ELSE IF @ActionId = 3   -- options: dioceses, types, owner kinds
    BEGIN
        SELECT d.Id, d.Name FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 ORDER BY d.Name, d.Id;

        SELECT t.Id, t.Name FROM dbo.InstitutionType AS t WHERE t.IsActive = 1 ORDER BY t.SortOrder, t.Id;

        SELECT k.Id, k.Name
        FROM (VALUES (1, N'Diocese'), (2, N'Parish'), (3, N'Congregation'), (4, N'Independent Catholic')) AS k (Id, Name)
        ORDER BY k.Id;
    END
    ELSE IF @ActionId = 4   -- summary: totals, per owner kind, top dioceses
    BEGIN
        IF @TopCount IS NULL OR @TopCount < 1 SET @TopCount = 5;
        IF @TopCount > 50 SET @TopCount = 50;

        SELECT COUNT(1) AS TotalCount,
               ISNULL(SUM(CASE WHEN i.IsActive = 1 THEN 1 ELSE 0 END), 0) AS ActiveCount,
               ISNULL(SUM(CASE WHEN i.IsActive = 0 THEN 1 ELSE 0 END), 0) AS ClosedCount,
               COUNT(DISTINCT i.DioceseId) AS DioceseCount
        FROM dbo.Institution AS i
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId AND d.IsDeleted = 0
        WHERE i.IsDeleted = 0;

        SELECT k.Id AS SponsorKind, k.Name, ISNULL(n.InstitutionCount, 0) AS InstitutionCount
        FROM (VALUES (1, N'Diocese'), (2, N'Parish'), (3, N'Congregation'), (4, N'Independent Catholic')) AS k (Id, Name)
        LEFT JOIN (SELECT i.SponsorKind, COUNT(1) AS InstitutionCount
                   FROM dbo.Institution AS i
                   INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId AND d.IsDeleted = 0
                   WHERE i.IsDeleted = 0
                   GROUP BY i.SponsorKind) AS n ON n.SponsorKind = k.Id
        ORDER BY k.Id;

        SELECT TOP (@TopCount) d.Id AS DioceseId, d.Name AS DioceseName, COUNT(1) AS InstitutionCount
        FROM dbo.Institution AS i
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId AND d.IsDeleted = 0
        WHERE i.IsDeleted = 0
        GROUP BY d.Id, d.Name
        ORDER BY COUNT(1) DESC, d.Name, d.Id;
    END
END
GO
