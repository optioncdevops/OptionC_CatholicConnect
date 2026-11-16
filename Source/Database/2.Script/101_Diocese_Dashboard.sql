-- The dashboard of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md rows 1.1 and 1.4, phase 9, decision D19). Replaces the legacy [Diocese].[GetDashboardDetails] (seven result sets,
-- one wide procedure with unbounded scans). The legacy defects are not reproduced: no [Authorize] (any caller read any diocese's dashboard by changing dioceseId; now the diocese and the role come
-- from the token); the jubilee CASE tested ">= 25" first so Ruby and Golden were unreachable and every priest of 25 years or more got "Silver Jubilee" every year (now exactly 25 Silver, 40 Ruby,
-- 50 Golden, in the calendar year of the ordination anniversary); DATEFROMPARTS(YEAR(GETDATE()), MONTH(DOB), DAY(DOB)) raised for 29 February in a non-leap year, the CATCH returned an empty
-- dashboard (now 29 February is celebrated on 28 February in a non-leap year); the upcoming events were a hard-coded row (the Diocese Calendar is Blocked, item 4.11, so the card is not built);
-- the announcements filter used the role and user sent by the browser and FORMAT-ed dates back to date (now the visibility rule of script 100, in one place, called by the service); the message was
-- rendered as raw HTML (plain text now).
-- Objects:
--   Diocese.Person.BirthMonthDay        persisted computed column (month * 100 + day of BirthDate; NULL without a birth date), the way Parish.Member.BirthMonthDay is, so the birthdays of the next 30
--                                       days are index seeks on (DioceseId, BirthMonthDay) and not a scan of the diocese's people.
--   dbo.ReligiousPerson.BirthMonthDay   the same persisted computed column over DateOfBirth (the table is the DPCommon table of the Parish portal, script 072 of origin/rea_diocese; adding a computed
--                                       column does not change what that script or its procedure read or write).
--   IX_Person_BirthMonthDay, IX_ReligiousPerson_BirthMonthDay   (DioceseId, BirthMonthDay) filtered on IsDeleted = 0 (the person's own filter), covering the birth date and the name.
--   IX_PersonSacrament_OrdinationDate   (OrdinationDate) filtered on a date being present: the jubilees of the calendar year are three index range seeks (a year of 25, 40 and 50 years ago).
--   IX_Parish_MissionList               (DioceseId, Name) INCLUDE (Code, City, MainParishId) WHERE MainParishId IS NOT NULL AND IsDeleted = 0: the count of mission parishes and the mission parish
--                                       directory (script 102) are index seeks; the existing IX_Parish_List covers only the main parishes.
-- Diocese.usp_Dashboard_Get: one purpose procedure (no @ActionId, rule 0.25.3): @DioceseId and @RoleId come from the token, @AnnouncementIds is the JSON array of the ids the service got from
-- Diocese.usp_Announcement_Manage ActionId 5 (so the visibility rule is NOT written a second time: this procedure only reads the text of those ids, scoped to the diocese), @Today is for the
-- database tests only (the API never sends it; NULL = the UTC date). Six result sets in a fixed order:
--   1  counts (one row): Parishes (main), MissionParishes, Vicariates, Pastors (live accounts of roles 4 Bishop, 6 Pastor, 11 Associate Pastor, 12 Assistant Pastor), Staff, ReligiousMen (role 8),
--      ReligiousWomen (9), Seminarians (35), Institutes, MinistryBodies (ACTIVE councils, commissions, associations and communities), Programs, Families and Members of the parishes (NULL when the
--      Parish portal tables do not exist: the count is skipped, never an error). Every count is a seek on an index that covers it.
--   2  the personal-data flag (one row, CanSeePeople): 1 when the role of the token has Read/Write or Read Only on at least one of Pastors (14), Religious Men (15), Religious Women (16),
--      Staff (17) or Seminarians (43) in Diocese.ModuleRight. The counts are shown to every role (the legacy did); the birthdays and the jubilees are person data and come back EMPTY without it.
--   3  birthdays: the next 10 birthdays within the next 30 days (today included) of the live pastors, staff, religious men, religious women and seminarians of the diocese: Name, RoleName, BirthDate,
--      NextBirthday (the date of the next occurrence), TurningAge. 29 February is celebrated on 28 February in a non-leap year.
--   4  jubilees: the ordination anniversaries of the pastors in the calendar year of @Today at 25 (Silver), 40 (Ruby) and 50 (Golden) years, at most 50 rows, by the anniversary date: Name, RoleName,
--      OrdinationDate, AnniversaryDate, Years, JubileeName.
--   5  the Bishop's message of the diocese (0 or 1 row: Message, PostedOn)
--   6  the text of the announcements named by @AnnouncementIds (Id, Content; 0 rows when none)
-- So six result sets in all: 1 counts, 2 flag, 3 birthdays, 4 jubilees, 5 message, 6 announcement texts.
-- Depends on: 003_dbo_Diocese.sql, 004_dbo_Role.sql, 005_dbo_UserDetails.sql, 006_dbo_Vicariate.sql, 008_Diocese_ModuleFeature.sql, 013_dbo_Parish.sql, 080_Diocese_Institute.sql,
-- 082_Diocese_Person.sql, 086_Diocese_Staff.sql, 089_Diocese_Ministry.sql, 090_Diocese_Activity.sql, 100_dbo_Announcement.sql and, from the Parish portal (origin/rea_diocese), 072 (dbo.ReligiousPerson):
-- the script stops with an error at the top when that table is missing. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Plan check (2026-11-16, shared development database, rolled back; .claude/phases/Diocese/phase-9-dashboard-and-reports/db-plan-101-103.sql: ONE fictional diocese with 100,000 pastors, 100,000
-- staff, 100,000 religious men and women, 20,000 parishes and 10,000 mission parishes; ms of one steady-state call). Version 1 (this script) measured 844 ms with people and 93 ms without:
-- the birthday query read every birthday of the 31-day window (about 17,000 rows) and probed Diocese.Staff for each (25,572 reads). Fixed in new scripts, this one stays as applied: 104 (three
-- sources ordered by date and key), 105 (OPTION RECOMPILE), 106 (FORCE ORDER, LOOP JOIN). Final (scripts through 106): dashboard with people 463 ms, for a role without people pages 88 ms;
-- the counts are index seeks (pastors 3,593 reads and 110 ms is the count of 100,000 accounts, staff 1,794, religious 4,185, parishes 351), the birthdays 35 + 265 + 299 reads, the
-- jubilees seek IX_PersonSacrament_OrdinationDate (6 reads) and then read the 1,800 ordinations of a year (about 5,000 for the three jubilee years in this fixture; a real diocese has
-- a few dozen). Rows rolled back, counts back to the baseline.

IF OBJECT_ID(N'dbo.ReligiousPerson', N'U') IS NULL
    THROW 50000, 'dbo.ReligiousPerson is missing: apply script 072_dbo_ReligiousPerson.sql of branch origin/rea_diocese first.', 1;
GO

IF COL_LENGTH(N'Diocese.Person', N'BirthMonthDay') IS NULL
    ALTER TABLE Diocese.Person ADD BirthMonthDay AS CONVERT(smallint, DATEPART(month, BirthDate) * 100 + DATEPART(day, BirthDate)) PERSISTED;
GO

IF COL_LENGTH(N'dbo.ReligiousPerson', N'BirthMonthDay') IS NULL
    ALTER TABLE dbo.ReligiousPerson ADD BirthMonthDay AS CONVERT(smallint, DATEPART(month, DateOfBirth) * 100 + DATEPART(day, DateOfBirth)) PERSISTED;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Diocese.Person') AND name = N'IX_Person_BirthMonthDay')
    CREATE INDEX IX_Person_BirthMonthDay ON Diocese.Person (DioceseId, BirthMonthDay) INCLUDE (BirthDate) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ReligiousPerson') AND name = N'IX_ReligiousPerson_BirthMonthDay')
    CREATE INDEX IX_ReligiousPerson_BirthMonthDay ON dbo.ReligiousPerson (DioceseId, BirthMonthDay) INCLUDE (RoleId, FirstName, LastName, DateOfBirth) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Diocese.PersonSacrament') AND name = N'IX_PersonSacrament_OrdinationDate')
    CREATE INDEX IX_PersonSacrament_OrdinationDate ON Diocese.PersonSacrament (OrdinationDate) WHERE OrdinationDate IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Parish') AND name = N'IX_Parish_MissionList')
    CREATE INDEX IX_Parish_MissionList ON dbo.Parish (DioceseId, Name) INCLUDE (Code, City, MainParishId) WHERE MainParishId IS NOT NULL AND IsDeleted = 0;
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
        SELECT TOP (@BirthdayRows) x.Name, x.RoleName, x.BirthDate, x.Occurs, DATEPART(year, x.Occurs) - DATEPART(year, x.BirthDate), x.SortName, x.SortId
        FROM (SELECT TOP (@BirthdayRows) u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END AS Name, r.Name AS RoleName, p.BirthDate, w.Occurs,
                     ISNULL(u.LastName, N'') + N' ' + u.FirstName AS SortName, u.Id AS SortId
              FROM @Window AS w
              INNER JOIN Diocese.Person AS p ON p.DioceseId = @DioceseId AND p.BirthMonthDay = w.MonthDay AND p.IsDeleted = 0
              INNER JOIN dbo.UserDetails AS u ON u.Id = p.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
              INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
              WHERE p.BirthDate <= w.Occurs
                AND (u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
                     OR EXISTS (SELECT 1 FROM Diocese.Staff AS s WHERE s.UserId = u.Id AND s.IsDeleted = 0))
              ORDER BY w.Occurs, ISNULL(u.LastName, N''), u.FirstName, u.Id) AS x
        UNION ALL
        SELECT TOP (@BirthdayRows) y.Name, y.RoleName, y.BirthDate, y.Occurs, DATEPART(year, y.Occurs) - DATEPART(year, y.BirthDate), y.SortName, y.SortId
        FROM (SELECT TOP (@BirthdayRows) rp.FirstName + N' ' + rp.LastName AS Name, r.Name AS RoleName, rp.DateOfBirth AS BirthDate, w.Occurs,
                     rp.LastName + N' ' + rp.FirstName AS SortName, rp.Id AS SortId
              FROM @Window AS w
              INNER JOIN dbo.ReligiousPerson AS rp ON rp.DioceseId = @DioceseId AND rp.BirthMonthDay = w.MonthDay AND rp.IsDeleted = 0
              INNER JOIN dbo.Role AS r ON r.Id = rp.RoleId
              WHERE rp.DateOfBirth <= w.Occurs
              ORDER BY w.Occurs, rp.LastName, rp.FirstName, rp.Id) AS y;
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
