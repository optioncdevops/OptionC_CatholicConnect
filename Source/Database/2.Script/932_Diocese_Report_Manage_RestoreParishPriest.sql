-- Repair of a lost change (found 2026-12-17 while writing the data-flow notes): Diocese.usp_Report_Manage version 4 (version 3 is script 809; versions 1 and 2 are scripts 102 and 104;
-- the Parish Priest labels are script 614; all applied, not edited).
-- What went wrong: script 614 (more than one pastor in a parish, 2026-11-30) changed ActionIds 1, 6 and 8 of version 2 (text of 104) so that the parish priest reads "Parish Priest"
-- and a pastor of the clergy reads "Pastor". Script 809 (institutions register, IN1) re-created the procedure from the text of 104, not from 614, so on a database built in number
-- order the labels are gone again: the parish directory shows the name of the role ("Pastor") in brackets for the parish priest, and the institute members and the pastor transfer
-- report show the role name instead of "Parish Priest" (and sort by it).
-- Changed: the text of 809 plus the three changes of 614 (a three-way merge of 104 -> 614 onto 809, no conflict):
--   ActionId 1 (directory: parishes): the parish priest is labelled "(Parish Priest)" in Pastors (was "(" + the name of his role + ")"); the clergy rows keep their role name.
--   ActionId 6 (institute members): RoleName is "Parish Priest" for the parish priest of the parish shown.
--   ActionId 8 (pastor transfers): RoleName is "Parish Priest" for a posting with IsParishPriest 1, and the role sort orders by that text.
-- Unchanged: parameters, ActionIds 1 to 9, ActionId 7 (the institutions of the register, the text of 809), every result set and result code; any other value THROWs 50001.
-- Depends on: 613_dbo_ParishClergy_Pastors.sql (dbo.PriestHistory.IsParishPriest), 809_Diocese_Report_Manage_InstitutionRegister.sql (replaced). Safe to run more than once.
-- Run with sqlcmd -C -I -b.
-- Indexes relied on: those of 809 and 614 (IX_PriestHistory_DateFrom with IsParishPriest included).

SET NOCOUNT ON;
GO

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
                FROM (SELECT 1 AS Ranking, pu.FirstName + CASE WHEN pu.LastName IS NULL THEN N'' ELSE N' ' + pu.LastName END + N' (Parish Priest)' AS Label
                      FROM dbo.UserDetails AS pu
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

        SELECT u.Id, u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END AS Name, CASE WHEN pa.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END AS RoleName, i.Name AS InstituteName,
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
    ELSE IF @ActionId = 7   -- institutions owned by the parishes and mission parishes (the register dbo.Institution, kind 2; IN1)
    BEGIN
        DECLARE @ParishOwned tinyint = 2;

        IF @SortBy = N'parish'
            INSERT INTO @Page (Id)
            SELECT x.Id
            FROM dbo.Institution AS x
            INNER JOIN dbo.Parish AS pa ON pa.Id = x.SponsorParishId AND pa.IsDeleted = 0
            WHERE x.DioceseId = @DioceseId AND x.SponsorKind = @ParishOwned AND x.IsDeleted = 0 AND (@Search IS NULL OR x.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN pa.Name END ASC, CASE WHEN @SortDescending = 1 THEN pa.Name END DESC, x.Name ASC, x.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT x.Id
            FROM dbo.Institution AS x
            INNER JOIN dbo.Parish AS pa ON pa.Id = x.SponsorParishId AND pa.IsDeleted = 0
            WHERE x.DioceseId = @DioceseId AND x.SponsorKind = @ParishOwned AND x.IsDeleted = 0 AND (@Search IS NULL OR x.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 1 THEN x.Name END DESC, x.Name ASC, x.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT x.Id, x.Code, x.Name, pa.Name + N', ' + pa.City AS ParishName, x.City, CAST(1 AS bit) AS IsManagedByParish, x.Phone AS Mobile,
               (SELECT COUNT(1) FROM dbo.InstitutionStaff AS st
                WHERE st.InstitutionId = x.Id AND st.IsDeleted = 0 AND st.IsActive = 1 AND st.DateTo IS NULL) AS MemberCount
        FROM @Page AS pg
        INNER JOIN dbo.Institution AS x ON x.Id = pg.Id
        INNER JOIN dbo.Parish AS pa ON pa.Id = x.SponsorParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Institution AS x
        INNER JOIN dbo.Parish AS pa ON pa.Id = x.SponsorParishId AND pa.IsDeleted = 0
        WHERE x.DioceseId = @DioceseId AND x.SponsorKind = @ParishOwned AND x.IsDeleted = 0 AND (@Search IS NULL OR x.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- pastor transfers: the postings that overlap the range
    BEGIN
        DECLARE @Date date = ISNULL(@Today, CAST(SYSUTCDATETIME() AS date));
        DECLARE @Start date = CASE WHEN @FromDate IS NULL AND @ToDate IS NULL THEN DATEADD(month, -12, @Date) ELSE ISNULL(@FromDate, CONVERT(date, '0001-01-01')) END;
        DECLARE @End date = CASE WHEN @FromDate IS NULL AND @ToDate IS NULL THEN @Date ELSE ISNULL(@ToDate, CONVERT(date, '9998-12-31')) END;
        DECLARE @EndExclusive datetime2(3) = DATEADD(day, 1, CAST(@End AS datetime2(3)));
        DECLARE @StartAt datetime2(3) = CAST(@Start AS datetime2(3));

        -- A posting belongs to the diocese through its pastor's account (a pastor is posted to parishes of his own diocese), so the page is cut from the postings and the pastor only; the role
        -- and the parish are joined only when the sort needs them (one branch per kind of sort, as the other lists do). Index: IX_PriestHistory_DateFrom (script 104) for the date order.
        IF @SortBy = N'role'
            INSERT INTO @Page (Id)
            SELECT h.Id
            FROM dbo.PriestHistory AS h
            INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
            INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
            WHERE h.DateFrom < @EndExclusive AND (h.DateTo IS NULL OR h.DateTo >= @StartAt) AND (@ParishId IS NULL OR h.ParishId = @ParishId)
            ORDER BY CASE WHEN @SortDescending = 0 THEN CASE WHEN h.IsParishPriest = 1 THEN N'Parish Priest' ELSE r.Name END END ASC, CASE WHEN @SortDescending = 1 THEN CASE WHEN h.IsParishPriest = 1 THEN N'Parish Priest' ELSE r.Name END END DESC, h.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'parish'
            INSERT INTO @Page (Id)
            SELECT h.Id
            FROM dbo.PriestHistory AS h
            INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
            INNER JOIN dbo.Parish AS pa ON pa.Id = h.ParishId
            WHERE h.DateFrom < @EndExclusive AND (h.DateTo IS NULL OR h.DateTo >= @StartAt) AND (@ParishId IS NULL OR h.ParishId = @ParishId)
            ORDER BY CASE WHEN @SortDescending = 0 THEN pa.Name END ASC, CASE WHEN @SortDescending = 1 THEN pa.Name END DESC, h.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT h.Id
            FROM dbo.PriestHistory AS h
            INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
            WHERE h.DateFrom < @EndExclusive AND (h.DateTo IS NULL OR h.DateTo >= @StartAt) AND (@ParishId IS NULL OR h.ParishId = @ParishId)
            ORDER BY CASE WHEN @SortBy = N'pastor' AND @SortDescending = 0 THEN u.LastName END ASC,
                     CASE WHEN @SortBy = N'pastor' AND @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortBy = N'pastor' AND @SortDescending = 0 THEN u.FirstName END ASC,
                     CASE WHEN @SortBy = N'pastor' AND @SortDescending = 1 THEN u.FirstName END DESC,
                     CASE WHEN @SortBy = N'dateTo' AND @SortDescending = 0 THEN h.DateTo END ASC,
                     CASE WHEN @SortBy = N'dateTo' AND @SortDescending = 1 THEN h.DateTo END DESC,
                     CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'pastor', N'dateTo')) AND @SortDescending = 1 THEN h.DateFrom END ASC,
                     CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'pastor', N'dateTo')) AND @SortDescending = 0 THEN h.DateFrom END DESC,
                     h.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT h.Id, u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END AS PastorName, CASE WHEN h.IsParishPriest = 1 THEN N'Parish Priest' ELSE r.Name END AS RoleName, pa.Name + N', ' + pa.City AS ParishName, h.DateFrom, h.DateTo
        FROM @Page AS pg
        INNER JOIN dbo.PriestHistory AS h ON h.Id = pg.Id
        INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId
        INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
        INNER JOIN dbo.Parish AS pa ON pa.Id = h.ParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.PriestHistory AS h
        INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
        WHERE h.DateFrom < @EndExclusive AND (h.DateTo IS NULL OR h.DateTo >= @StartAt) AND (@ParishId IS NULL OR h.ParishId = @ParishId)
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
