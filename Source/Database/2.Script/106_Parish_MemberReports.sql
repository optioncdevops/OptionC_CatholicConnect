-- The member reports and the member directory of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 13.5, 13.7, 13.9, 13.10, 13.13 and 13.16, phase 13
-- step B, decisions P74 and P77). Replaces the legacy [Parish].[GetBirthdayReportDetails] (MONTH() * 100 + DAY() on the column, a range across the new year
-- returned nothing, the dates never reached it on the first load), [Parish].[GetMemberStatisticsReport] (any role counted as a member, a string sort of the
-- dates, @ParishId = -1 read every parish), [Parish].[GetMemberNotesReport] (HTML stripped of <p> only, the notes of the user row instead of dated notes),
-- [Parish].[GetCustomReportParishMember] ("all genders" sent as 0 = male, CASE-wrapped predicates) and [Parish].[GetMemberDirectories] (seven ActionIds as
-- literals, the family members of any parish by id, a CSV of ids split again); all of them were called by anonymous controllers with the parish of the browser.
--
-- Parish.Member.BirthMonthDay  persisted computed column MONTH * 100 + DAY of DateOfBirth (smallint), so the birthday range is a seek
--
-- Parish.usp_Report_Header (@ParishId, @UserId the token's): re-issued from script 105 with the PrintedBy column (the caller's name) for the "Printed On ... By ..."
--   line of a print or an export; no row when the parish is gone.
--
-- Parish.usp_Report_Member: @ActionId, in ascending order with no gaps; @ParishId is the token's. A member is a live row of Parish.Member (not deleted, not
--   archived, decision P77). Every action answers one page of rows (paged, searched by the prefix of the last name, first name, code or family name, sorted by a
--   whitelisted key with the id as the tie-breaker), then the total count. The service asks for at most 20,000 rows (the export cap, P74).
--   1 = birthdays (DefaultNumber.One)          active members whose month and day fall from @FromDate to @ToDate; the range may cross the new year and a range of a
--                                              year or more lists everyone; sort birthday (default: from the first day of the range on), name, familyName, code
--   2 = registered members (Two)               members added from @FromDate to @ToDate (CreatedAt, UTC days); sort registeredOn (default, latest first), name,
--                                              familyName, code, status
--   3 = parish members (Three)                 members filtered by the added range, the date of birth range, the gender and the marital status, each optional (NULL =
--                                              all); sort name (default), familyName, code, registeredOn, dateOfBirth, status
--   4 = member notes (Four)                    the live notes of the members dated from @FromDate to @ToDate (the search also matches the note title); sort noteDate
--                                              (default, latest first), name, code
--
-- Parish.usp_Report_Directory: @ActionId, in ascending order with no gaps; @ParishId is the token's.
--   1 = directory (DefaultNumber.One)          one page of a type (@DirectoryType): 1 active members, 2 inactive members, 3 religious men (dbo.ReligiousPerson role 8),
--                                              4 religious women (role 9), 5 clergy (the pastor of dbo.Parish and dbo.ParishClergy), 6 families (with the count of their
--                                              live members); one row shape for every type (a column a type does not have is NULL); sort name (default), code,
--                                              familyName, position, registeredOn; then the total count. An unknown type answers no row and 0
--   2 = family members (Two)                   the family of the parish (@FamilyId): the family row (none when it is not a live family of the parish), then its live
--                                              members, the head first, then by date of birth
--
-- Depends on: 013_dbo_Parish.sql, 060_Parish_UserProfile.sql, 063_dbo_PersonLookups.sql, 064_Parish_People.sql, 071_dbo_ReligiousLookups.sql,
--   072_dbo_ReligiousPerson.sql, 105_Parish_Dashboard.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: IX_Member_BirthMonthDay (ParishId, BirthMonthDay) for the birthdays, IX_Member_CreatedAt (ParishId, CreatedAt) for the registered members,
--   IX_MemberNote_NoteDate (NoteDate) for the notes; the others relied on: IX_Member_List, IX_Member_FamilyId, IX_Family_List, IX_MemberNote_MemberId,
--   IX_ReligiousPerson_Parish, PK_UserProfile.
-- Plan check (2026-11-15, on a scratch copy of the schema built from scripts 001 to 106 on a local SQL Server 2022, because the development server did not
--   answer; one parish with 20,000 families, 100,000 members and 100,000 notes inserted and rolled back, check_106; logical reads of Parish.Member, elapsed
--   time without the compile of OPTION (RECOMPILE)): birthdays of a month page 1 196 reads, across the new year 160 reads / 26 ms, one month at the export
--   size (about 8,300 rows) 24,424 reads / 336 ms; registered members of six months page 1 144 reads / 20 ms; parish members by gender and marital status
--   page 1 2,333 reads / 47 ms (a scan of the parish: the filters are not selective); a prefix search over the names, the code and the family name 2,305 +
--   5,644 (Family) reads / 284 ms (the shape of the members list of script 066); notes of a month page 1 2,268 + 39 reads / 66 ms; the active member
--   directory page 1 1,002 reads, page 5,000 1,689 reads / 53 ms; the families page 1 544 reads / 14 ms; one family 22 reads. The first version of
--   IX_Member_BirthMonthDay and IX_Member_CreatedAt did not include the names: the birthday and registered pages read 2,275 pages for the sort lookups.

IF COL_LENGTH(N'Parish.Member', N'BirthMonthDay') IS NULL
BEGIN
    ALTER TABLE Parish.Member ADD BirthMonthDay AS CAST(MONTH(DateOfBirth) * 100 + DAY(DateOfBirth) AS smallint) PERSISTED;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.Member') AND name = N'IX_Member_BirthMonthDay')
BEGIN
    CREATE INDEX IX_Member_BirthMonthDay ON Parish.Member (ParishId, BirthMonthDay) INCLUDE (FamilyId, LastName, FirstName, Code, IsActive, IsArchived) WHERE IsDeleted = 0;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.Member') AND name = N'IX_Member_CreatedAt')
BEGIN
    CREATE INDEX IX_Member_CreatedAt ON Parish.Member (ParishId, CreatedAt) INCLUDE (FamilyId, LastName, FirstName, Code, IsActive, IsArchived) WHERE IsDeleted = 0;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.MemberNote') AND name = N'IX_MemberNote_NoteDate')
BEGIN
    CREATE INDEX IX_MemberNote_NoteDate ON Parish.MemberNote (NoteDate) INCLUDE (MemberId) WHERE IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Report_Header
    @ParishId int,
    @UserId   int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT p.Name AS ParishName, p.AddressLine1, p.AddressLine2, p.City, st.Name AS StateName, p.ZipCode, c.Name AS CountryName, d.Name AS DioceseName,
           NULLIF(LTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N'')), N'') AS PastorName, p.LogoFileName,
           (SELECT NULLIF(LTRIM(ISNULL(b.FirstName, N'') + N' ' + ISNULL(b.LastName, N'')), N'') FROM dbo.UserDetails AS b WHERE b.Id = @UserId) AS PrintedBy
    FROM dbo.Parish AS p
         INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
         LEFT JOIN dbo.State AS st ON st.Id = p.StateId
         LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
         LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId
    WHERE p.Id = @ParishId AND p.IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Report_Member
    @ActionId       int,
    @ParishId       int,
    @FromDate       date          = NULL,
    @ToDate         date          = NULL,
    @BirthFromDate  date          = NULL,
    @BirthToDate    date          = NULL,
    @Gender         tinyint       = NULL,
    @MaritalStatus  tinyint       = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
    DECLARE @FromStart datetime2(3) = CAST(@FromDate AS datetime2(3));
    DECLARE @ToEnd datetime2(3) = DATEADD(DAY, 1, CAST(@ToDate AS datetime2(3)));

    IF @ActionId = 1
    BEGIN
        DECLARE @FromKey smallint = CAST(MONTH(@FromDate) * 100 + DAY(@FromDate) AS smallint);
        DECLARE @ToKey smallint = CAST(MONTH(@ToDate) * 100 + DAY(@ToDate) AS smallint);
        DECLARE @Everyone bit = CASE WHEN @FromDate IS NULL OR @ToDate IS NULL OR @ToDate >= DATEADD(YEAR, 1, @FromDate) THEN 1 ELSE 0 END;
        DECLARE @Wraps bit = CASE WHEN @FromKey > @ToKey THEN 1 ELSE 0 END;

        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0 AND m.IsActive = 1
          AND (@Everyone = 1
               OR (@Wraps = 0 AND m.BirthMonthDay BETWEEN @FromKey AND @ToKey)
               OR (@Wraps = 1 AND (m.BirthMonthDay >= @FromKey OR m.BirthMonthDay <= @ToKey)))
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%' OR m.Code LIKE @Search + N'%' OR f.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN m.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN m.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.FirstName END DESC,
                 CASE WHEN @SortBy = N'familyName' AND @SortDescending = 0 THEN f.Name END ASC,
                 CASE WHEN @SortBy = N'familyName' AND @SortDescending = 1 THEN f.Name END DESC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN m.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN m.Code END DESC,
                 CASE WHEN @SortDescending = 0 THEN CASE WHEN m.BirthMonthDay < ISNULL(@FromKey, 0) THEN 1 ELSE 0 END END ASC,
                 CASE WHEN @SortDescending = 0 THEN m.BirthMonthDay END ASC,
                 CASE WHEN @SortDescending = 1 THEN CASE WHEN m.BirthMonthDay < ISNULL(@FromKey, 0) THEN 1 ELSE 0 END END DESC,
                 CASE WHEN @SortDescending = 1 THEN m.BirthMonthDay END DESC,
                 m.LastName ASC,
                 m.FirstName ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) AS FullName, m.FamilyId, f.Code AS FamilyCode,
               f.Name AS FamilyName, m.DateOfBirth, m.Mobile, m.Email
        FROM @Page AS pg
             INNER JOIN Parish.Member AS m ON m.Id = pg.Id
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0 AND m.IsActive = 1
          AND (@Everyone = 1
               OR (@Wraps = 0 AND m.BirthMonthDay BETWEEN @FromKey AND @ToKey)
               OR (@Wraps = 1 AND (m.BirthMonthDay >= @FromKey OR m.BirthMonthDay <= @ToKey)))
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%' OR m.Code LIKE @Search + N'%' OR f.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2 OR @ActionId = 3
    BEGIN
        DECLARE @Registered bit = CASE WHEN @ActionId = 2 THEN 1 ELSE 0 END;

        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
          AND (@FromDate IS NULL OR m.CreatedAt >= @FromStart)
          AND (@ToDate IS NULL OR m.CreatedAt < @ToEnd)
          AND (@Registered = 1 OR @BirthFromDate IS NULL OR m.DateOfBirth >= @BirthFromDate)
          AND (@Registered = 1 OR @BirthToDate IS NULL OR m.DateOfBirth <= @BirthToDate)
          AND (@Registered = 1 OR @Gender IS NULL OR m.Gender = @Gender)
          AND (@Registered = 1 OR @MaritalStatus IS NULL OR m.MaritalStatus = @MaritalStatus)
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%' OR m.Code LIKE @Search + N'%' OR f.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'familyName' AND @SortDescending = 0 THEN f.Name END ASC,
                 CASE WHEN @SortBy = N'familyName' AND @SortDescending = 1 THEN f.Name END DESC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN m.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN m.Code END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN m.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN m.IsActive END DESC,
                 CASE WHEN @SortBy = N'dateOfBirth' AND @SortDescending = 0 THEN m.DateOfBirth END ASC,
                 CASE WHEN @SortBy = N'dateOfBirth' AND @SortDescending = 1 THEN m.DateOfBirth END DESC,
                 CASE WHEN @SortBy = N'registeredOn' AND @SortDescending = 0 THEN m.CreatedAt END ASC,
                 CASE WHEN (@SortBy = N'registeredOn' AND @SortDescending = 1) OR (@SortBy IS NULL AND @Registered = 1) THEN m.CreatedAt END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.FirstName END DESC,
                 m.LastName ASC,
                 m.FirstName ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) AS FullName, m.FamilyId, f.Code AS FamilyCode,
               f.Name AS FamilyName, m.DateOfBirth, m.Mobile, m.Email, m.CreatedAt AS RegisteredOn, f.City, m.IsActive, m.Gender, m.MaritalStatus
        FROM @Page AS pg
             INNER JOIN Parish.Member AS m ON m.Id = pg.Id
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
          AND (@FromDate IS NULL OR m.CreatedAt >= @FromStart)
          AND (@ToDate IS NULL OR m.CreatedAt < @ToEnd)
          AND (@Registered = 1 OR @BirthFromDate IS NULL OR m.DateOfBirth >= @BirthFromDate)
          AND (@Registered = 1 OR @BirthToDate IS NULL OR m.DateOfBirth <= @BirthToDate)
          AND (@Registered = 1 OR @Gender IS NULL OR m.Gender = @Gender)
          AND (@Registered = 1 OR @MaritalStatus IS NULL OR m.MaritalStatus = @MaritalStatus)
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%' OR m.Code LIKE @Search + N'%' OR f.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        INSERT INTO @Page (Id)
        SELECT n.Id
        FROM Parish.MemberNote AS n
             INNER JOIN Parish.Member AS m ON m.Id = n.MemberId
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0 AND n.IsDeleted = 0
          AND n.NoteDate >= @FromDate AND n.NoteDate <= @ToDate
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%' OR m.Code LIKE @Search + N'%' OR f.Name LIKE @Search + N'%'
               OR n.Title LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN m.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN m.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.FirstName END DESC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN m.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN m.Code END DESC,
                 CASE WHEN @SortBy = N'noteDate' AND @SortDescending = 0 THEN n.NoteDate END ASC,
                 n.NoteDate DESC,
                 n.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) AS FullName, m.FamilyId, f.Code AS FamilyCode,
               f.Name AS FamilyName, m.DateOfBirth, m.Mobile, m.Email, n.Id AS NoteId, n.NoteDate, n.Title, n.Notes
        FROM @Page AS pg
             INNER JOIN Parish.MemberNote AS n ON n.Id = pg.Id
             INNER JOIN Parish.Member AS m ON m.Id = n.MemberId
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.MemberNote AS n
             INNER JOIN Parish.Member AS m ON m.Id = n.MemberId
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0 AND n.IsDeleted = 0
          AND n.NoteDate >= @FromDate AND n.NoteDate <= @ToDate
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%' OR m.Code LIKE @Search + N'%' OR f.Name LIKE @Search + N'%'
               OR n.Title LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Report_Directory
    @ActionId       int,
    @ParishId       int,
    @DirectoryType  tinyint       = NULL,
    @FamilyId       int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
    DECLARE @PastorRoleId int = 6;

    IF @ActionId = 1 AND @DirectoryType IN (1, 2)
    BEGIN
        DECLARE @Active bit = CASE WHEN @DirectoryType = 1 THEN 1 ELSE 0 END;

        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0 AND m.IsActive = @Active
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%' OR m.Code LIKE @Search + N'%' OR f.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'familyName' AND @SortDescending = 0 THEN f.Name END ASC,
                 CASE WHEN @SortBy = N'familyName' AND @SortDescending = 1 THEN f.Name END DESC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN m.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN m.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.FirstName END DESC,
                 m.LastName ASC,
                 m.FirstName ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) AS Name, f.Name AS FamilyName,
               CAST(NULL AS nvarchar(250)) AS HeadName, m.Gender, m.MaritalStatus, CAST(NULL AS nvarchar(50)) AS Position, m.Mobile, m.Email, m.DateOfBirth,
               CAST(NULL AS int) AS MemberCount, m.CreatedAt AS RegisteredOn, m.IsActive
        FROM @Page AS pg
             INNER JOIN Parish.Member AS m ON m.Id = pg.Id
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0 AND m.IsActive = @Active
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%' OR m.Code LIKE @Search + N'%' OR f.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 1 AND @DirectoryType IN (3, 4)
    BEGIN
        DECLARE @ReligiousRoleId int = CASE WHEN @DirectoryType = 3 THEN 8 ELSE 9 END;

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM dbo.ReligiousPerson AS r
             INNER JOIN dbo.Designation AS dg ON dg.Id = r.DesignationId
        WHERE r.ParishId = @ParishId AND r.RoleId = @ReligiousRoleId AND r.IsDeleted = 0
          AND (@Search IS NULL OR r.LastName LIKE @Search + N'%' OR r.FirstName LIKE @Search + N'%' OR r.Email LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'position' AND @SortDescending = 0 THEN dg.Name END ASC,
                 CASE WHEN @SortBy = N'position' AND @SortDescending = 1 THEN dg.Name END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.FirstName END DESC,
                 r.LastName ASC,
                 r.FirstName ASC,
                 r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, CAST(NULL AS nvarchar(20)) AS Code, LTRIM(RTRIM(r.LastName + N', ' + r.FirstName + N' ' + ISNULL(r.MiddleName, N''))) AS Name,
               CAST(NULL AS nvarchar(100)) AS FamilyName, CAST(NULL AS nvarchar(250)) AS HeadName, CAST(NULL AS tinyint) AS Gender, CAST(NULL AS tinyint) AS MaritalStatus,
               dg.Name AS Position, r.Mobile, r.Email, r.DateOfBirth, CAST(NULL AS int) AS MemberCount, r.CreatedAt AS RegisteredOn, CAST(1 AS bit) AS IsActive
        FROM @Page AS pg
             INNER JOIN dbo.ReligiousPerson AS r ON r.Id = pg.Id
             INNER JOIN dbo.Designation AS dg ON dg.Id = r.DesignationId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.ReligiousPerson AS r
        WHERE r.ParishId = @ParishId AND r.RoleId = @ReligiousRoleId AND r.IsDeleted = 0
          AND (@Search IS NULL OR r.LastName LIKE @Search + N'%' OR r.FirstName LIKE @Search + N'%' OR r.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 1 AND @DirectoryType = 5
    BEGIN
        DECLARE @Clergy TABLE (UserId int NOT NULL PRIMARY KEY, RoleId int NOT NULL);
        INSERT INTO @Clergy (UserId, RoleId)
        SELECT p.PastorId, @PastorRoleId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0 AND p.PastorId IS NOT NULL;
        INSERT INTO @Clergy (UserId, RoleId)
        SELECT pc.UserId, MIN(pc.RoleId)
        FROM dbo.ParishClergy AS pc
             INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0
        WHERE pc.ParishId = @ParishId AND NOT EXISTS (SELECT 1 FROM @Clergy AS c WHERE c.UserId = pc.UserId)
        GROUP BY pc.UserId;

        INSERT INTO @Page (Id)
        SELECT u.Id
        FROM @Clergy AS c
             INNER JOIN dbo.UserDetails AS u ON u.Id = c.UserId AND u.IsDeleted = 0
        WHERE @Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%'
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN u.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN u.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN u.FirstName END DESC,
                 CASE WHEN @SortBy = N'position' AND @SortDescending = 1 THEN c.RoleId END DESC,
                 c.RoleId ASC,
                 u.LastName ASC,
                 u.FirstName ASC,
                 u.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT u.Id, CAST(NULL AS nvarchar(20)) AS Code,
               CASE WHEN NULLIF(LTRIM(RTRIM(u.LastName)), N'') IS NULL THEN u.FirstName ELSE u.LastName + N', ' + u.FirstName END AS Name, CAST(NULL AS nvarchar(100)) AS FamilyName,
               CAST(NULL AS nvarchar(250)) AS HeadName, CAST(NULL AS tinyint) AS Gender, CAST(NULL AS tinyint) AS MaritalStatus, r.Name AS Position, up.Mobile, u.Email,
               CAST(NULL AS date) AS DateOfBirth, CAST(NULL AS int) AS MemberCount, CAST(NULL AS datetime2(3)) AS RegisteredOn, CAST(1 AS bit) AS IsActive
        FROM @Page AS pg
             INNER JOIN @Clergy AS c ON c.UserId = pg.Id
             INNER JOIN dbo.UserDetails AS u ON u.Id = c.UserId
             INNER JOIN dbo.Role AS r ON r.Id = c.RoleId
             LEFT JOIN Parish.UserProfile AS up ON up.UserId = u.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM @Clergy AS c
             INNER JOIN dbo.UserDetails AS u ON u.Id = c.UserId AND u.IsDeleted = 0
        WHERE @Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%';
        RETURN;
    END

    IF @ActionId = 1 AND @DirectoryType = 6
    BEGIN
        INSERT INTO @Page (Id)
        SELECT f.Id
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@Search IS NULL OR f.Name LIKE @Search + N'%' OR f.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN f.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN f.Code END DESC,
                 CASE WHEN @SortBy = N'registeredOn' AND @SortDescending = 0 THEN f.RegisteredOn END ASC,
                 CASE WHEN @SortBy = N'registeredOn' AND @SortDescending = 1 THEN f.RegisteredOn END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN f.Name END DESC,
                 f.Name ASC,
                 f.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT f.Id, f.Code, f.Name, CAST(NULL AS nvarchar(100)) AS FamilyName,
               LTRIM(RTRIM(h.LastName + N', ' + h.FirstName + N' ' + ISNULL(h.MiddleName, N''))) AS HeadName, CAST(NULL AS tinyint) AS Gender,
               CAST(NULL AS tinyint) AS MaritalStatus, CAST(NULL AS nvarchar(50)) AS Position, f.HomePhone AS Mobile, f.Email, CAST(NULL AS date) AS DateOfBirth,
               (SELECT COUNT(1) FROM Parish.Member AS x WHERE x.FamilyId = f.Id AND x.IsDeleted = 0 AND x.IsArchived = 0) AS MemberCount,
               CAST(f.RegisteredOn AS datetime2(3)) AS RegisteredOn, f.IsActive
        FROM @Page AS pg
             INNER JOIN Parish.Family AS f ON f.Id = pg.Id
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId AND h.IsDeleted = 0
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@Search IS NULL OR f.Name LIKE @Search + N'%' OR f.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 1
    BEGIN
        -- An unknown type: an empty page and a zero count (the validator refuses it first).
        SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
        SELECT 0 AS TotalCount;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        SELECT f.Id, f.Code, f.Name, LTRIM(RTRIM(h.LastName + N', ' + h.FirstName + N' ' + ISNULL(h.MiddleName, N''))) AS HeadName, f.HomePhone, f.Email,
               f.RegisteredOn, f.IsActive
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId AND h.IsDeleted = 0
        WHERE f.Id = @FamilyId AND f.ParishId = @ParishId AND f.IsDeleted = 0;

        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) AS Name, m.DateOfBirth, m.Gender,
               rt.Name AS Relationship, m.Mobile, m.Email, m.IsActive, CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead
        FROM Parish.Family AS f
             INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0
             INNER JOIN Parish.RelationshipType AS rt ON rt.Id = m.RelationshipTypeId
        WHERE f.Id = @FamilyId AND f.ParishId = @ParishId AND f.IsDeleted = 0
        ORDER BY CASE WHEN f.HeadMemberId = m.Id THEN 0 ELSE 1 END, m.DateOfBirth, m.Id;
        RETURN;
    END
END
GO
