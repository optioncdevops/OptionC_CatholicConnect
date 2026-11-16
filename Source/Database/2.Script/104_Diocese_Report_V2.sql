-- Version 2 of Diocese.usp_Dashboard_Get (script 101) and Diocese.usp_Report_Manage (script 102), found by the plan check at 100,000 rows of phase 9 (db-plan-101-103.sql, 2026-11-16; 101 and
-- 102 stay as applied). Defects found in version 1 and fixed here:
--   * Dashboard birthdays: the people query asked "pastor role OR a Diocese.Staff row" and ordered by date and NAME, so for 200,000 people of one diocese it read every birthday of the 31-day
--     window (about 17,000 rows) and probed Diocese.Staff for each (25,572 reads of Staff, the dashboard 844 ms). Now three sources (pastors, staff who are not pastors, religious people), each
--     ordered by the date and then the key, so the read starts at the first day of the window and stops after ten rows; the final list is still shown by date and name.
--   * Pastor transfers (action 8): the page joined dbo.Parish, dbo.UserDetails and dbo.Role for every one of 100,000 postings before the sort (588 to 2,167 ms). A posting belongs to the diocese
--     through its pastor's account, so the page is cut from dbo.PriestHistory and dbo.UserDetails only; the role and the parish are joined only for the sort that needs them. A posting at a parish
--     that was deleted since is still listed (it is history). New index IX_PriestHistory_DateFrom (DateFrom) INCLUDE (UserId, ParishId, RoleId, DateTo) for the newest-first order.
-- Same signatures, same result sets, same ActionIds as versions 1. Depends on 101 and 102, 082_Diocese_Person.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Plan check: see TEST.md of phase 9 (and the end of this header, filled in after the check).

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.PriestHistory') AND name = N'IX_PriestHistory_DateFrom')
    CREATE INDEX IX_PriestHistory_DateFrom ON dbo.PriestHistory (DateFrom) INCLUDE (UserId, ParishId, RoleId, DateTo);
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Dashboard_Get
    @DioceseId       int,
    @RoleId          int,
    @AnnouncementIds nvarchar(max) = NULL,
    @Today           date          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @AnnouncementIds IS NOT NULL AND (ISJSON(@AnnouncementIds) = 0 OR LEFT(LTRIM(@AnnouncementIds), 1) <> N'[')
        THROW 50003, 'AnnouncementIds is not a JSON array.', 1;

    DECLARE @Date date = ISNULL(@Today, CAST(SYSUTCDATETIME() AS date));
    DECLARE @BishopRoleId int = 4, @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12, @ReligiousMenRoleId int = 8, @ReligiousWomenRoleId int = 9, @SeminarianRoleId int = 35;
    DECLARE @PastorsFeature int = 14, @ReligiousMenFeature int = 15, @ReligiousWomenFeature int = 16, @StaffFeature int = 17, @SeminariansFeature int = 43;
    DECLARE @ReadWrite tinyint = 1, @ReadOnly tinyint = 2;
    DECLARE @BirthdayDays int = 30, @BirthdayRows int = 10, @JubileeRows int = 50;

    -- 1. The counts. Parish portal tables are counted only when they exist (a diocese without the Parish portal shows no family and member count).
    DECLARE @Families int = NULL, @Members int = NULL;
    IF OBJECT_ID(N'Parish.Family', N'U') IS NOT NULL
        SELECT @Families = COUNT(1)
        FROM dbo.Parish AS pa
        INNER JOIN Parish.Family AS f ON f.ParishId = pa.Id AND f.IsDeleted = 0 AND f.IsActive = 1
        WHERE pa.DioceseId = @DioceseId AND pa.MainParishId IS NULL AND pa.IsDeleted = 0;

    IF OBJECT_ID(N'Parish.Member', N'U') IS NOT NULL
        SELECT @Members = COUNT(1)
        FROM dbo.Parish AS pa
        INNER JOIN Parish.Member AS m ON m.ParishId = pa.Id AND m.IsDeleted = 0 AND m.IsArchived = 0 AND m.IsActive = 1
        WHERE pa.DioceseId = @DioceseId AND pa.MainParishId IS NULL AND pa.IsDeleted = 0;

    SELECT (SELECT COUNT(1) FROM dbo.Parish AS p WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0) AS Parishes,
           (SELECT COUNT(1) FROM dbo.Parish AS p WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NOT NULL AND p.IsDeleted = 0) AS MissionParishes,
           (SELECT COUNT(1) FROM dbo.Vicariate AS v WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0) AS Vicariates,
           (SELECT COUNT(1) FROM dbo.UserDetails AS u
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)) AS Pastors,
           (SELECT COUNT(1) FROM Diocese.Staff AS s WHERE s.DioceseId = @DioceseId AND s.IsDeleted = 0) AS Staff,
           (SELECT COUNT(1) FROM dbo.ReligiousPerson AS r WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND r.RoleId = @ReligiousMenRoleId) AS ReligiousMen,
           (SELECT COUNT(1) FROM dbo.ReligiousPerson AS r WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND r.RoleId = @ReligiousWomenRoleId) AS ReligiousWomen,
           (SELECT COUNT(1) FROM dbo.ReligiousPerson AS r WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND r.RoleId = @SeminarianRoleId) AS Seminarians,
           (SELECT COUNT(1) FROM Diocese.Institute AS i WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0) AS Institutes,
           (SELECT COUNT(1) FROM Diocese.Ministry AS m WHERE m.DioceseId = @DioceseId AND m.IsDeleted = 0 AND m.IsActive = 1) AS MinistryBodies,
           (SELECT COUNT(1) FROM Diocese.Program AS g WHERE g.DioceseId = @DioceseId AND g.IsDeleted = 0) AS Programs,
           @Families AS Families,
           @Members AS Members;

    -- 2. May the role see person data? (the pages of the people, in Diocese.ModuleRight of the token's role)
    DECLARE @CanSeePeople bit = CASE WHEN EXISTS (SELECT 1
                                                  FROM Diocese.ModuleRight AS mr
                                                  WHERE mr.DioceseId = @DioceseId AND mr.RoleId = @RoleId
                                                    AND mr.FeatureId IN (@PastorsFeature, @ReligiousMenFeature, @ReligiousWomenFeature, @StaffFeature, @SeminariansFeature)
                                                    AND mr.AccessRight IN (@ReadWrite, @ReadOnly)) THEN 1 ELSE 0 END;
    SELECT @CanSeePeople AS CanSeePeople;

    -- 3. Birthdays: the window is today and the next @BirthdayDays days, as (date, month-day code) rows, so each code is an index seek. In a non-leap year 29 February (code 229) is
    --    celebrated on 28 February.
    DECLARE @Window TABLE (Occurs date NOT NULL, MonthDay smallint NOT NULL, PRIMARY KEY (Occurs, MonthDay));
    DECLARE @People TABLE (Name nvarchar(201) NOT NULL, RoleName nvarchar(50) NOT NULL, BirthDate date NOT NULL, NextBirthday date NOT NULL, TurningAge int NOT NULL, SortName nvarchar(201) NOT NULL, SortId int NOT NULL);

    IF @CanSeePeople = 1
    BEGIN
        INSERT INTO @Window (Occurs, MonthDay)
        SELECT d.Occurs, CONVERT(smallint, DATEPART(month, d.Occurs) * 100 + DATEPART(day, d.Occurs))
        FROM (SELECT TOP (@BirthdayDays + 1) DATEADD(day, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1, @Date) AS Occurs FROM sys.all_objects) AS d;

        INSERT INTO @Window (Occurs, MonthDay)
        SELECT w.Occurs, 229
        FROM @Window AS w
        WHERE DATEPART(month, w.Occurs) = 2 AND DATEPART(day, w.Occurs) = 28 AND DATEPART(day, EOMONTH(w.Occurs)) = 28;

        INSERT INTO @People (Name, RoleName, BirthDate, NextBirthday, TurningAge, SortName, SortId)
        SELECT x.Name, x.RoleName, x.BirthDate, x.Occurs, DATEPART(year, x.Occurs) - DATEPART(year, x.BirthDate), x.SortName, x.SortId
        FROM (SELECT TOP (@BirthdayRows) u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END AS Name, r.Name AS RoleName, p.BirthDate, w.Occurs,
                     ISNULL(u.LastName, N'') + N' ' + u.FirstName AS SortName, u.Id AS SortId
              FROM @Window AS w
              INNER JOIN Diocese.Person AS p ON p.DioceseId = @DioceseId AND p.BirthMonthDay = w.MonthDay AND p.IsDeleted = 0
              INNER JOIN dbo.UserDetails AS u ON u.Id = p.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
              INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
              WHERE p.BirthDate <= w.Occurs AND u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
              ORDER BY w.Occurs, p.UserId) AS x
        UNION ALL
        SELECT z.Name, z.RoleName, z.BirthDate, z.Occurs, DATEPART(year, z.Occurs) - DATEPART(year, z.BirthDate), z.SortName, z.SortId
        FROM (SELECT TOP (@BirthdayRows) u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END AS Name, r.Name AS RoleName, p.BirthDate, w.Occurs,
                     ISNULL(u.LastName, N'') + N' ' + u.FirstName AS SortName, u.Id AS SortId
              FROM @Window AS w
              INNER JOIN Diocese.Person AS p ON p.DioceseId = @DioceseId AND p.BirthMonthDay = w.MonthDay AND p.IsDeleted = 0
              INNER JOIN Diocese.Staff AS s ON s.UserId = p.UserId AND s.IsDeleted = 0
              INNER JOIN dbo.UserDetails AS u ON u.Id = p.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
              INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
              WHERE p.BirthDate <= w.Occurs AND u.PrimaryRoleId NOT IN (@BishopRoleId, @PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
              ORDER BY w.Occurs, p.UserId) AS z
        UNION ALL
        SELECT y.Name, y.RoleName, y.BirthDate, y.Occurs, DATEPART(year, y.Occurs) - DATEPART(year, y.BirthDate), y.SortName, y.SortId
        FROM (SELECT TOP (@BirthdayRows) rp.FirstName + N' ' + rp.LastName AS Name, r.Name AS RoleName, rp.DateOfBirth AS BirthDate, w.Occurs,
                     rp.LastName + N' ' + rp.FirstName AS SortName, rp.Id AS SortId
              FROM @Window AS w
              INNER JOIN dbo.ReligiousPerson AS rp ON rp.DioceseId = @DioceseId AND rp.BirthMonthDay = w.MonthDay AND rp.IsDeleted = 0
              INNER JOIN dbo.Role AS r ON r.Id = rp.RoleId
              WHERE rp.DateOfBirth <= w.Occurs
              ORDER BY w.Occurs, rp.Id) AS y;
    END

    SELECT TOP (@BirthdayRows) pe.Name, pe.RoleName, pe.BirthDate, pe.NextBirthday, pe.TurningAge
    FROM @People AS pe
    ORDER BY pe.NextBirthday, pe.SortName, pe.SortId;

    -- 4. Jubilees: the ordination anniversaries of the calendar year at exactly 25, 40 and 50 years: one range seek of IX_PersonSacrament_OrdinationDate per year.
    DECLARE @Year int = DATEPART(year, @Date);
    DECLARE @LeapYear bit = CASE WHEN DATEPART(day, EOMONTH(DATEFROMPARTS(@Year, 2, 1))) = 29 THEN 1 ELSE 0 END;

    IF @CanSeePeople = 1
        SELECT TOP (@JubileeRows) u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END AS Name, r.Name AS RoleName, j.OrdinationDate,
               DATEFROMPARTS(@Year, DATEPART(month, j.OrdinationDate),
                             CASE WHEN DATEPART(month, j.OrdinationDate) = 2 AND DATEPART(day, j.OrdinationDate) = 29 AND @LeapYear = 0 THEN 28 ELSE DATEPART(day, j.OrdinationDate) END) AS AnniversaryDate,
               j.Years, CASE j.Years WHEN 25 THEN N'Silver' WHEN 40 THEN N'Ruby' ELSE N'Golden' END AS JubileeName
        FROM (SELECT ps.UserId, ps.OrdinationDate, 25 AS Years FROM Diocese.PersonSacrament AS ps
              WHERE ps.OrdinationDate >= DATEFROMPARTS(@Year - 25, 1, 1) AND ps.OrdinationDate < DATEFROMPARTS(@Year - 24, 1, 1)
              UNION ALL
              SELECT ps.UserId, ps.OrdinationDate, 40 FROM Diocese.PersonSacrament AS ps
              WHERE ps.OrdinationDate >= DATEFROMPARTS(@Year - 40, 1, 1) AND ps.OrdinationDate < DATEFROMPARTS(@Year - 39, 1, 1)
              UNION ALL
              SELECT ps.UserId, ps.OrdinationDate, 50 FROM Diocese.PersonSacrament AS ps
              WHERE ps.OrdinationDate >= DATEFROMPARTS(@Year - 50, 1, 1) AND ps.OrdinationDate < DATEFROMPARTS(@Year - 49, 1, 1)) AS j
        INNER JOIN Diocese.Person AS p ON p.UserId = j.UserId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0
        INNER JOIN dbo.UserDetails AS u ON u.Id = j.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
                                       AND u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        ORDER BY DATEFROMPARTS(@Year, DATEPART(month, j.OrdinationDate),
                               CASE WHEN DATEPART(month, j.OrdinationDate) = 2 AND DATEPART(day, j.OrdinationDate) = 29 AND @LeapYear = 0 THEN 28 ELSE DATEPART(day, j.OrdinationDate) END),
                 ISNULL(u.LastName, N''), u.FirstName, u.Id;
    ELSE
        SELECT CAST(NULL AS nvarchar(201)) AS Name, CAST(NULL AS nvarchar(50)) AS RoleName, CAST(NULL AS date) AS OrdinationDate, CAST(NULL AS date) AS AnniversaryDate, CAST(NULL AS int) AS Years,
               CAST(NULL AS nvarchar(10)) AS JubileeName
        WHERE 1 = 0;

    -- 5. The Bishop's message of the diocese.
    SELECT b.Message, COALESCE(b.UpdatedAt, b.CreatedAt) AS PostedOn FROM Diocese.BishopMessage AS b WHERE b.DioceseId = @DioceseId;

    -- 6. The text of the announcements the service chose (by the visibility rule of Diocese.usp_Announcement_Manage): a primary-key read of live diocese announcements of this diocese only.
    SELECT a.Id, a.Content
    FROM OPENJSON(ISNULL(@AnnouncementIds, N'[]')) WITH (Id int '$') AS ids
    INNER JOIN dbo.Announcement AS a ON a.Id = ids.Id
    WHERE a.DioceseId = @DioceseId AND a.ParishId IS NULL AND a.IsDeleted = 0;
END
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

        -- A posting belongs to the diocese through its pastor's account (a pastor is posted to parishes of his own diocese), so the page is cut from the postings and the pastor only; the role
        -- and the parish are joined only when the sort needs them (one branch per kind of sort, as the other lists do). Index: IX_PriestHistory_DateFrom (script 104) for the date order.
        IF @SortBy = N'role'
            INSERT INTO @Page (Id)
            SELECT h.Id
            FROM dbo.PriestHistory AS h
            INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
            INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
            WHERE h.DateFrom < @EndExclusive AND (h.DateTo IS NULL OR h.DateTo >= @StartAt) AND (@ParishId IS NULL OR h.ParishId = @ParishId)
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC, h.Id DESC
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

        SELECT h.Id, u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END AS PastorName, r.Name AS RoleName, pa.Name + N', ' + pa.City AS ParishName, h.DateFrom, h.DateTo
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
