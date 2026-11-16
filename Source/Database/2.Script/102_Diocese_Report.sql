-- The general reports of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md rows 6.2, 6.3, 6.4 and 6.6, phase 9, decision D19). Replace the legacy [Diocese].[GetDirectoryReportDetails]
-- (five result sets), [Diocese].[GetInstituteReportDetails] (four) and [Diocese].[GetPriestTransferReportDetails], which fed three RDLC / MaterialReactTable pages. The legacy defects are not
-- reproduced: the RDLC controller was [AllowAnonymous] and saved the PDF in the public wwwroot under a predictable name for any DioceseId (now nothing is written anywhere: each report is a paged
-- read of the signed-in user's diocese, the page exports and prints it); the whole result went to the browser (now every list is paged, sorted and searched in SQL); the institute report joined
-- Parish.InstituteDetails on InstituteId in one set and DioceseInstituteId in the others and institution members on InstituteId = InstitutionID (wrong joins: now by the real keys); the transfer
-- report compared DateTo <= the end of the range, so a CURRENT posting (no DateTo) was never listed, and sorted FORMAT-ed dates as text (now a posting is listed when its period OVERLAPS the range,
-- a current posting has no end date, and the sort is on the date).
-- Diocese.usp_Report_Manage (rule 0.25.3, one procedure for the reports; every action is limited to @DioceseId of the token). @ActionId in ascending order with no gaps; every list answers one page
-- (search = prefix of the name, sort by a whitelist with the id as the tie-breaker) and then the total count (TotalCount), except 9, which is a bounded list returned whole:
--   1 = directory: parishes (One)            Id, Code, Name, City, StateName, Phone, Email, VicariateName, Pastors (the parish's pastor and its associate and assistant pastors as one text,
--                                            "Name (Role); ..."). Sort name (default), code, city, vicariate. The main parishes only.
--   2 = directory: mission parishes (Two)    Id, Code, Name, ParishName (the main parish), City. Sort name (default), parish, city.
--   3 = directory: associations (Three)      the ACTIVE associations (Diocese.Ministry Kind 1): Id, Name, OfficeBearers (Director, President, Vice President, Secretary and Treasurer of the
--                                            ACTIVE members as "Role: Name, Name; ..."), MemberCount (active members). Sort name (default).
--   4 = directory: communities (Four)        the ACTIVE communities (Kind 4): Id, Name, President (the active President(s), names joined), MemberCount. Sort name (default).
--   5 = institutes (Five)                    Id, Code, Name, ManageByName (Religious Men / Religious Women), IsActive, MemberCount (the live pastors whose institute it is: Diocese.Person.InstituteId).
--                                            Sort name (default), code, manageBy, isActive.
--   6 = institute members (Six)              the live pastors who belong to an institute: Id (the account), Name, RoleName, InstituteName, ParishName ("Name, City" or NULL), Mobile, Email;
--                                            @InstituteId filters one institute. Sort name (default), institute.
--   7 = institutions (Seven)                 the institutions of the diocese's parishes (Parish.Institution of the Parish portal; empty when that table does not exist): Id, Code, Name,
--                                            ParishName ("Name, City"), City, IsManagedByParish, Mobile, MemberCount (active members). Sort name (default), parish.
--   8 = pastor transfers (Eight)             the postings of dbo.PriestHistory of the diocese: Id, PastorName, RoleName, ParishName ("Name, City"), DateFrom, DateTo (NULL = the current posting).
--                                            @ParishId, @FromDate, @ToDate filter; a posting is listed when its period overlaps [@FromDate, @ToDate] (DateFrom before the end of @ToDate and no DateTo or a DateTo not before
--                                            @FromDate); both dates NULL = the last 12 months ending @Today. Sort dateFrom (default, newest first), pastor, role, parish, dateTo.
--   9 = pastor transfer filters (Nine)       Id, Name ("Name, City"): the diocese's main parishes by name, the Parish filter of action 8 (a bounded list, returned whole).
-- @Today is for the database tests only (the API never sends it; NULL = the UTC date). An unknown ActionId throws 50001.
-- Depends on: 004_dbo_Role.sql, 005_dbo_UserDetails.sql, 006_dbo_Vicariate.sql, 013_dbo_Parish.sql, 080_Diocese_Institute.sql, 082_Diocese_Person.sql, 073_dbo_ManagementRole.sql, 089_Diocese_Ministry.sql,
-- 101_Diocese_Dashboard.sql (IX_Parish_MissionList). Parish.Institution / Parish.InstitutionMember (Parish portal) are read only when they exist. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: IX_Parish_List (directory parishes), IX_Parish_MissionList (mission parishes), UX_Ministry_DioceseId_Kind_Name and IX_MinistryMember_MinistryId (associations, communities),
-- UX_Institute_DioceseId_Name / _Code and IX_Person_InstituteId (institutes and their members), IX_Institution_List and IX_InstitutionMember_InstitutionId (institutions),
-- IX_PriestHistory_ParishId_DateFrom (the transfers, driven from the diocese's parishes), IX_UserDetails_DioceseId_PrimaryRoleId.
-- Plan check (2026-11-16, shared development database, rolled back; db-plan-101-103.sql, the same 100,000-people diocese; ms of one steady-state call, page of 10, scripts through 108): directory
-- parishes page 1 30, deep page 1,500 31, sort city 62, sort vicariate 77, search 31; mission parishes 15, sort parish page 500 77; associations 46; communities deep page 25;
-- institutes 16 and 31; institute members 234 (30,000 members sorted by name) and 51 for one institute; institutions 31; pastor transfers (100,000 postings) newest first 88, page 5,000
-- 296, default last 12 months 93, sort pastor 359, one parish 31; the parish filter (20,000 parishes returned whole) 47. Version 1 (this script) measured the transfers at 588 ms (page 1),
-- 933 (page 5,000), 422 (12 months), 2,167 (sort pastor) because the page joined dbo.Parish, dbo.UserDetails and dbo.Role for all 100,000 postings before the sort: fixed by script 104
-- (this one stays as applied). No scan of a large table in the other lists; the rows were rolled back and the counts return to the baseline.

CREATE OR ALTER PROCEDURE Diocese.usp_Report_Manage
    @ActionId       int,
    @DioceseId      int,
    @ParishId       int           = NULL,
    @InstituteId    int           = NULL,
    @FromDate       date          = NULL,
    @ToDate         date          = NULL,
    @Today          date          = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 9
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
    DECLARE @AssociationKind tinyint = 1, @CommunityKind tinyint = 4;
    DECLARE @DirectorId int = 1, @PresidentId int = 2, @VicePresidentId int = 3, @SecretaryId int = 5, @TreasurerId int = 7;
    DECLARE @ActiveMember tinyint = 1;

    IF @ActionId = 1        -- directory: parishes
    BEGIN
        IF @SortBy = N'vicariate'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
            WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@Search IS NULL OR p.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN v.Name END ASC, CASE WHEN @SortDescending = 1 THEN v.Name END DESC, p.Name ASC, p.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@Search IS NULL OR p.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN p.Code END ASC,
                     CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN p.Code END DESC,
                     CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN p.City END ASC,
                     CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN p.City END DESC,
                     CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'code', N'city')) AND @SortDescending = 1 THEN p.Name END DESC,
                     p.Name ASC, p.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT p.Id, p.Code, p.Name, p.City, st.Name AS StateName, p.Mobile AS Phone, p.Email, v.Name AS VicariateName,
               (SELECT STRING_AGG(c.Label, N'; ') WITHIN GROUP (ORDER BY c.Ranking, c.Label)
                FROM (SELECT 1 AS Ranking, pu.FirstName + CASE WHEN pu.LastName IS NULL THEN N'' ELSE N' ' + pu.LastName END + N' (' + pr.Name + N')' AS Label
                      FROM dbo.UserDetails AS pu
                      INNER JOIN dbo.Role AS pr ON pr.Id = pu.PrimaryRoleId
                      WHERE pu.Id = p.PastorId AND pu.IsDeleted = 0
                      UNION ALL
                      SELECT 2, cu.FirstName + CASE WHEN cu.LastName IS NULL THEN N'' ELSE N' ' + cu.LastName END + N' (' + cr.Name + N')'
                      FROM dbo.ParishClergy AS pc
                      INNER JOIN dbo.UserDetails AS cu ON cu.Id = pc.UserId AND cu.IsDeleted = 0
                      INNER JOIN dbo.Role AS cr ON cr.Id = pc.RoleId
                      WHERE pc.ParishId = p.Id) AS c) AS Pastors
        FROM @Page AS pg
        INNER JOIN dbo.Parish AS p ON p.Id = pg.Id
        LEFT JOIN dbo.State AS st ON st.Id = p.StateId
        LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@Search IS NULL OR p.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- directory: mission parishes
    BEGIN
        IF @SortBy = N'parish'
            INSERT INTO @Page (Id)
            SELECT m.Id
            FROM dbo.Parish AS m
            INNER JOIN dbo.Parish AS mp ON mp.Id = m.MainParishId
            WHERE m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0 AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN mp.Name END ASC, CASE WHEN @SortDescending = 1 THEN mp.Name END DESC, m.Name ASC, m.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT m.Id
            FROM dbo.Parish AS m
            WHERE m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0 AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN m.City END ASC,
                     CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN m.City END DESC,
                     CASE WHEN (@SortBy IS NULL OR @SortBy <> N'city') AND @SortDescending = 1 THEN m.Name END DESC,
                     m.Name ASC, m.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT m.Id, m.Code, m.Name, mp.Name AS ParishName, m.City
        FROM @Page AS pg
        INNER JOIN dbo.Parish AS m ON m.Id = pg.Id
        INNER JOIN dbo.Parish AS mp ON mp.Id = m.MainParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS m
        WHERE m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0 AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (3, 4)   -- directory: associations (3) and communities (4)
    BEGIN
        DECLARE @Kind tinyint = CASE WHEN @ActionId = 3 THEN @AssociationKind ELSE @CommunityKind END;

        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Diocese.Ministry AS m
        WHERE m.DioceseId = @DioceseId AND m.Kind = @Kind AND m.IsDeleted = 0 AND m.IsActive = 1 AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortDescending = 1 THEN m.Name END DESC, m.Name ASC, m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        IF @ActionId = 3
            SELECT m.Id, m.Name,
                   (SELECT STRING_AGG(g.Label, N'; ') WITHIN GROUP (ORDER BY g.SortOrder)
                    FROM (SELECT mr.SortOrder, mr.Name + N': ' + STRING_AGG(u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END, N', ') WITHIN GROUP (ORDER BY u.FirstName, u.Id) AS Label
                          FROM Diocese.MinistryMember AS mm
                          INNER JOIN dbo.ManagementRole AS mr ON mr.Id = mm.ManagementRoleId
                          INNER JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
                          WHERE mm.MinistryId = m.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember
                            AND mm.ManagementRoleId IN (@DirectorId, @PresidentId, @VicePresidentId, @SecretaryId, @TreasurerId)
                          GROUP BY mr.SortOrder, mr.Name) AS g) AS OfficeBearers,
                   (SELECT COUNT(1) FROM Diocese.MinistryMember AS mm WHERE mm.MinistryId = m.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember) AS MemberCount
            FROM @Page AS pg
            INNER JOIN Diocese.Ministry AS m ON m.Id = pg.Id
            ORDER BY pg.RowNo;
        ELSE
            SELECT m.Id, m.Name,
                   (SELECT STRING_AGG(u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END, N', ') WITHIN GROUP (ORDER BY u.FirstName, u.Id)
                    FROM Diocese.MinistryMember AS mm
                    INNER JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
                    WHERE mm.MinistryId = m.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember AND mm.ManagementRoleId = @PresidentId) AS President,
                   (SELECT COUNT(1) FROM Diocese.MinistryMember AS mm WHERE mm.MinistryId = m.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember) AS MemberCount
            FROM @Page AS pg
            INNER JOIN Diocese.Ministry AS m ON m.Id = pg.Id
            ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Ministry AS m
        WHERE m.DioceseId = @DioceseId AND m.Kind = @Kind AND m.IsDeleted = 0 AND m.IsActive = 1 AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- institutes
    BEGIN
        INSERT INTO @Page (Id)
        SELECT i.Id
        FROM Diocese.Institute AS i
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0 AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN i.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN i.Code END DESC,
                 CASE WHEN @SortBy = N'manageBy' AND @SortDescending = 0 THEN i.ManageBy END ASC,
                 CASE WHEN @SortBy = N'manageBy' AND @SortDescending = 1 THEN i.ManageBy END DESC,
                 CASE WHEN @SortBy = N'isActive' AND @SortDescending = 0 THEN i.IsActive END ASC,
                 CASE WHEN @SortBy = N'isActive' AND @SortDescending = 1 THEN i.IsActive END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'code', N'manageBy', N'isActive')) AND @SortDescending = 1 THEN i.Name END DESC,
                 i.Name ASC, i.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT i.Id, i.Code, i.Name, CASE i.ManageBy WHEN 1 THEN N'Religious Men' ELSE N'Religious Women' END AS ManageByName, i.IsActive,
               (SELECT COUNT(1) FROM Diocese.Person AS pe WHERE pe.InstituteId = i.Id AND pe.DioceseId = @DioceseId AND pe.IsDeleted = 0) AS MemberCount
        FROM @Page AS pg
        INNER JOIN Diocese.Institute AS i ON i.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Institute AS i
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0 AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- institute members: the live pastors who belong to an institute
    BEGIN
        INSERT INTO @Page (Id)
        SELECT pe.UserId
        FROM Diocese.Institute AS i
        INNER JOIN Diocese.Person AS pe ON pe.InstituteId = i.Id AND pe.DioceseId = @DioceseId AND pe.IsDeleted = 0
        INNER JOIN dbo.UserDetails AS u ON u.Id = pe.UserId AND u.IsDeleted = 0
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0 AND (@InstituteId IS NULL OR i.Id = @InstituteId)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'institute' AND @SortDescending = 0 THEN i.Name END ASC,
                 CASE WHEN @SortBy = N'institute' AND @SortDescending = 1 THEN i.Name END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy <> N'institute') AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy <> N'institute') AND @SortDescending = 1 THEN u.FirstName END DESC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'institute' THEN u.LastName END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'institute' THEN u.FirstName END ASC,
                 u.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT u.Id, u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END AS Name, r.Name AS RoleName, i.Name AS InstituteName,
               CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END AS ParishName, pe.Mobile, COALESCE(pe.ContactEmail, u.Email) AS Email
        FROM @Page AS pg
        INNER JOIN dbo.UserDetails AS u ON u.Id = pg.Id
        INNER JOIN Diocese.Person AS pe ON pe.UserId = u.Id
        INNER JOIN Diocese.Institute AS i ON i.Id = pe.InstituteId
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Institute AS i
        INNER JOIN Diocese.Person AS pe ON pe.InstituteId = i.Id AND pe.DioceseId = @DioceseId AND pe.IsDeleted = 0
        INNER JOIN dbo.UserDetails AS u ON u.Id = pe.UserId AND u.IsDeleted = 0
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0 AND (@InstituteId IS NULL OR i.Id = @InstituteId)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- institutions of the parishes (Parish portal table)
    BEGIN
        IF OBJECT_ID(N'Parish.Institution', N'U') IS NULL
        BEGIN
            SELECT CAST(NULL AS int) AS Id, CAST(NULL AS nvarchar(20)) AS Code, CAST(NULL AS nvarchar(200)) AS Name, CAST(NULL AS nvarchar(400)) AS ParishName, CAST(NULL AS nvarchar(100)) AS City,
                   CAST(NULL AS bit) AS IsManagedByParish, CAST(NULL AS nvarchar(20)) AS Mobile, CAST(NULL AS int) AS MemberCount
            WHERE 1 = 0;

            SELECT 0 AS TotalCount;
            RETURN;
        END

        IF @SortBy = N'parish'
            INSERT INTO @Page (Id)
            SELECT x.Id
            FROM dbo.Parish AS pa
            INNER JOIN Parish.Institution AS x ON x.ParishId = pa.Id AND x.IsDeleted = 0
            WHERE pa.DioceseId = @DioceseId AND pa.MainParishId IS NULL AND pa.IsDeleted = 0 AND (@Search IS NULL OR x.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN pa.Name END ASC, CASE WHEN @SortDescending = 1 THEN pa.Name END DESC, x.Name ASC, x.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT x.Id
            FROM dbo.Parish AS pa
            INNER JOIN Parish.Institution AS x ON x.ParishId = pa.Id AND x.IsDeleted = 0
            WHERE pa.DioceseId = @DioceseId AND pa.MainParishId IS NULL AND pa.IsDeleted = 0 AND (@Search IS NULL OR x.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 1 THEN x.Name END DESC, x.Name ASC, x.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT x.Id, x.Code, x.Name, pa.Name + N', ' + pa.City AS ParishName, x.City, x.IsManagedByParish, x.Mobile,
               (SELECT COUNT(1) FROM Parish.InstitutionMember AS im WHERE im.InstitutionId = x.Id AND im.IsDeleted = 0 AND im.IsActive = 1) AS MemberCount
        FROM @Page AS pg
        INNER JOIN Parish.Institution AS x ON x.Id = pg.Id
        INNER JOIN dbo.Parish AS pa ON pa.Id = x.ParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS pa
        INNER JOIN Parish.Institution AS x ON x.ParishId = pa.Id AND x.IsDeleted = 0
        WHERE pa.DioceseId = @DioceseId AND pa.MainParishId IS NULL AND pa.IsDeleted = 0 AND (@Search IS NULL OR x.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- pastor transfers: the postings that overlap the range
    BEGIN
        DECLARE @Date date = ISNULL(@Today, CAST(SYSUTCDATETIME() AS date));
        DECLARE @Start date = CASE WHEN @FromDate IS NULL AND @ToDate IS NULL THEN DATEADD(month, -12, @Date) ELSE ISNULL(@FromDate, CONVERT(date, '0001-01-01')) END;
        DECLARE @End date = CASE WHEN @FromDate IS NULL AND @ToDate IS NULL THEN @Date ELSE ISNULL(@ToDate, CONVERT(date, '9998-12-31')) END;
        DECLARE @EndExclusive datetime2(3) = DATEADD(day, 1, CAST(@End AS datetime2(3)));
        DECLARE @StartAt datetime2(3) = CAST(@Start AS datetime2(3));

        INSERT INTO @Page (Id)
        SELECT h.Id
        FROM dbo.Parish AS pa
        INNER JOIN dbo.PriestHistory AS h ON h.ParishId = pa.Id AND h.DateFrom < @EndExclusive AND (h.DateTo IS NULL OR h.DateTo >= @StartAt)
        INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
        INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
        WHERE pa.DioceseId = @DioceseId AND pa.IsDeleted = 0 AND (@ParishId IS NULL OR pa.Id = @ParishId)
        ORDER BY CASE WHEN @SortBy = N'pastor' AND @SortDescending = 0 THEN u.LastName END ASC,
                 CASE WHEN @SortBy = N'pastor' AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN @SortBy = N'pastor' AND @SortDescending = 0 THEN u.FirstName END ASC,
                 CASE WHEN @SortBy = N'pastor' AND @SortDescending = 1 THEN u.FirstName END DESC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN r.Name END ASC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN r.Name END DESC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 0 THEN pa.Name END ASC,
                 CASE WHEN @SortBy = N'parish' AND @SortDescending = 1 THEN pa.Name END DESC,
                 CASE WHEN @SortBy = N'dateTo' AND @SortDescending = 0 THEN h.DateTo END ASC,
                 CASE WHEN @SortBy = N'dateTo' AND @SortDescending = 1 THEN h.DateTo END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'pastor', N'role', N'parish', N'dateTo')) AND @SortDescending = 1 THEN h.DateFrom END ASC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'pastor', N'role', N'parish', N'dateTo')) AND @SortDescending = 0 THEN h.DateFrom END DESC,
                 h.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT h.Id, u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END AS PastorName, r.Name AS RoleName, pa.Name + N', ' + pa.City AS ParishName, h.DateFrom, h.DateTo
        FROM @Page AS pg
        INNER JOIN dbo.PriestHistory AS h ON h.Id = pg.Id
        INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId
        INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
        INNER JOIN dbo.Parish AS pa ON pa.Id = h.ParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS pa
        INNER JOIN dbo.PriestHistory AS h ON h.ParishId = pa.Id AND h.DateFrom < @EndExclusive AND (h.DateTo IS NULL OR h.DateTo >= @StartAt)
        INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
        WHERE pa.DioceseId = @DioceseId AND pa.IsDeleted = 0 AND (@ParishId IS NULL OR pa.Id = @ParishId)
        OPTION (RECOMPILE);
    END
    ELSE                    -- 9: the Parish filter of the transfer report
    BEGIN
        SELECT p.Id, p.Name + N', ' + p.City AS Name
        FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;
    END
END
GO
