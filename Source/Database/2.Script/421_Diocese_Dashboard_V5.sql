-- Version 5 of Diocese.usp_Dashboard_Get (Religious Congregations, phase RC9; versions 1 to 4 are scripts 101, 104, 105 and 106, which stay as applied). Built from the live definition on the
-- development database (2026-11-20, equal to script 106). Only two counts are added to the first result set, for the Dashboard cards of the design (README section 7.1):
--   Congregations     the presences of the diocese with status 1 Present (dbo.CongregationPresence, both types; IX_CongregationPresence_List);
--   ReligiousAwayNow  the live members of the diocese's presences (any member status, as the Away Now column of the congregation list) with an absence started on or before today and
--                     not returned (IX_CongregationAbsence_Open). "Today" of this count is the database server's date (RC4 open item 16), or @Today when the caller gives one.
-- Nothing else changes. Depends on 106, 460, 471, 302. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Plan check: Source/Tests/Database/ReligiousCongregation/phase-9-reports-and-dashboard/db-plan-420-congregation-report.sql (RC9 TEST.md).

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
    DECLARE @CongregationToday date = ISNULL(@Today, CAST(GETDATE() AS date));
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
           @Members AS Members,
           (SELECT COUNT(1) FROM dbo.CongregationPresence AS cp WHERE cp.DioceseId = @DioceseId AND cp.Status = 1 AND cp.IsDeleted = 0) AS Congregations,
           (SELECT COUNT(DISTINCT cm.Id)
            FROM dbo.CongregationPresence AS cp
            INNER JOIN dbo.CongregationMember AS cm ON cm.PresenceId = cp.Id AND cm.IsDeleted = 0
            INNER JOIN dbo.CongregationAbsence AS ca ON ca.MemberId = cm.Id AND ca.ReturnDate IS NULL AND ca.IsDeleted = 0 AND ca.StartDate <= @CongregationToday
            WHERE cp.DioceseId = @DioceseId AND cp.IsDeleted = 0) AS ReligiousAwayNow;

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
              ORDER BY w.Occurs, rp.Id) AS y
        OPTION (RECOMPILE, FORCE ORDER, LOOP JOIN);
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
                 ISNULL(u.LastName, N''), u.FirstName, u.Id
        OPTION (RECOMPILE);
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

