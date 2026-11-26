-- Parish report lists: the search box of a report grid matches every column the grid shows, not only the start of a name or an id.
-- Procedures: usp_Report_Member (ActionId 1 birthdays, 2 registered members, 3 parish members, 4 member notes), usp_Report_Directory (ActionId 1: active and inactive members, religious persons, clergy, families),
-- usp_Report_Ministry (ActionId 2 ministry members, 3 ministries), usp_Report_Sacrament (ActionId 1 baptism, 2 holy eucharist, 3 confirmation, 4 matrimony, 5 funeral).
-- @Search now matches, anywhere in the text and in any case (same method as script 168, wildcards of the typed text escaped):
--   Birthdays: id, member name ("Last, First Middle" and "First Last"), family name, date of birth (MM/DD/YYYY), mobile number, email.
--   Registered and parish members: id, name, family name, email, mobile number, date of birth, registered date, city, status text (Active / Inactive); the parish member report (ActionId 3) also gender and marital status text but not the email (its grid has no email column).
--   Member notes: id, member name, mobile number, note date, title and the first 120 characters of the notes (the grid shows a 120 character preview).
--   Directory: members (id, name, family name, gender, marital status, mobile number, email, date of birth, status); religious persons (name, position, mobile number, email, date of birth); clergy (name, position, mobile number, email);
--   families (id, family name, head of the family, total members, home phone, registered date, status).
--   Ministry members: ministry name, member name, person type, role, date of joining, date of exit, status text (Active / Inactive / Exit). Ministries: type (Council / Association / Community), name, ministry head, date established,
--   status, active member count.
--   Sacrament reports: id, name (and the groom and bride of a matrimony), family name, the register-specific names, dates and places the report grid shows (father, mother, godparents, sponsor, witnesses, causes and places of death, burial),
--   minister, and the register reference as the grid prints it ("Book 3 Page 12 Entry 7").
-- The page and the count use the same predicate. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in scripts 106, 107 and 108. The parish scope, the date range, the filters and the
-- IsDeleted / IsArchived filters stay first, so the scan stays bounded to one parish and one period.
-- Cost: a contains-match cannot use an index seek (the earlier prefix match could on last name and code); the member reports read some thousands of members of one parish, the sacrament reports some thousands of entries per register, so
-- check the plan on realistic volume. The report print and the export read the same procedure, so they follow the same search.
-- Depends on: 106_Parish_MemberReports.sql, 107_Parish_FamilyMinistryReports.sql, 108_Parish_SacramentReports.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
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
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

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
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) LIKE @SearchPattern OR m.FirstName + N' ' + m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR CONVERT(varchar(10), m.DateOfBirth, 101) LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR m.Email LIKE @SearchPattern)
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
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) LIKE @SearchPattern OR m.FirstName + N' ' + m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR CONVERT(varchar(10), m.DateOfBirth, 101) LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR m.Email LIKE @SearchPattern)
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
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) LIKE @SearchPattern OR m.FirstName + N' ' + m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR (@Registered = 1 AND m.Email LIKE @SearchPattern) OR m.Mobile LIKE @SearchPattern OR CONVERT(varchar(10), m.DateOfBirth, 101) LIKE @SearchPattern OR CONVERT(varchar(10), m.CreatedAt, 101) LIKE @SearchPattern OR f.City LIKE @SearchPattern OR CASE WHEN m.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR (@Registered = 0 AND (CASE m.Gender WHEN 0 THEN N'Male' WHEN 1 THEN N'Female' END LIKE @SearchPattern OR CASE m.MaritalStatus WHEN 1 THEN N'Single' WHEN 2 THEN N'Married' END LIKE @SearchPattern)))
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
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) LIKE @SearchPattern OR m.FirstName + N' ' + m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR (@Registered = 1 AND m.Email LIKE @SearchPattern) OR m.Mobile LIKE @SearchPattern OR CONVERT(varchar(10), m.DateOfBirth, 101) LIKE @SearchPattern OR CONVERT(varchar(10), m.CreatedAt, 101) LIKE @SearchPattern OR f.City LIKE @SearchPattern OR CASE WHEN m.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR (@Registered = 0 AND (CASE m.Gender WHEN 0 THEN N'Male' WHEN 1 THEN N'Female' END LIKE @SearchPattern OR CASE m.MaritalStatus WHEN 1 THEN N'Single' WHEN 2 THEN N'Married' END LIKE @SearchPattern)))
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
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) LIKE @SearchPattern OR m.FirstName + N' ' + m.LastName LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR CONVERT(varchar(10), n.NoteDate, 101) LIKE @SearchPattern OR n.Title LIKE @SearchPattern OR LEFT(n.Notes, 120) LIKE @SearchPattern)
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
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) LIKE @SearchPattern OR m.FirstName + N' ' + m.LastName LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR CONVERT(varchar(10), n.NoteDate, 101) LIKE @SearchPattern OR n.Title LIKE @SearchPattern OR LEFT(n.Notes, 120) LIKE @SearchPattern)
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
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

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
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) LIKE @SearchPattern OR m.FirstName + N' ' + m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR CASE m.Gender WHEN 0 THEN N'Male' WHEN 1 THEN N'Female' END LIKE @SearchPattern OR CASE m.MaritalStatus WHEN 1 THEN N'Single' WHEN 2 THEN N'Married' END LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR m.Email LIKE @SearchPattern OR CONVERT(varchar(10), m.DateOfBirth, 101) LIKE @SearchPattern OR CASE WHEN m.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern)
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
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) LIKE @SearchPattern OR m.FirstName + N' ' + m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR CASE m.Gender WHEN 0 THEN N'Male' WHEN 1 THEN N'Female' END LIKE @SearchPattern OR CASE m.MaritalStatus WHEN 1 THEN N'Single' WHEN 2 THEN N'Married' END LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR m.Email LIKE @SearchPattern OR CONVERT(varchar(10), m.DateOfBirth, 101) LIKE @SearchPattern OR CASE WHEN m.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern)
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
          AND (@SearchPattern IS NULL OR LTRIM(RTRIM(r.LastName + N', ' + r.FirstName + N' ' + ISNULL(r.MiddleName, N''))) LIKE @SearchPattern OR r.FirstName + N' ' + r.LastName LIKE @SearchPattern OR dg.Name LIKE @SearchPattern OR r.Mobile LIKE @SearchPattern OR r.Email LIKE @SearchPattern OR CONVERT(varchar(10), r.DateOfBirth, 101) LIKE @SearchPattern)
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
             INNER JOIN dbo.Designation AS dg ON dg.Id = r.DesignationId
        WHERE r.ParishId = @ParishId AND r.RoleId = @ReligiousRoleId AND r.IsDeleted = 0
          AND (@SearchPattern IS NULL OR LTRIM(RTRIM(r.LastName + N', ' + r.FirstName + N' ' + ISNULL(r.MiddleName, N''))) LIKE @SearchPattern OR r.FirstName + N' ' + r.LastName LIKE @SearchPattern OR dg.Name LIKE @SearchPattern OR r.Mobile LIKE @SearchPattern OR r.Email LIKE @SearchPattern OR CONVERT(varchar(10), r.DateOfBirth, 101) LIKE @SearchPattern)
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
             LEFT JOIN Parish.UserProfile AS up ON up.UserId = u.Id
             INNER JOIN dbo.Role AS cr ON cr.Id = c.RoleId
        WHERE @SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR LTRIM(RTRIM(u.LastName + N', ' + u.FirstName)) LIKE @SearchPattern OR u.FirstName + N' ' + u.LastName LIKE @SearchPattern OR cr.Name LIKE @SearchPattern OR up.Mobile LIKE @SearchPattern OR u.Email LIKE @SearchPattern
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
             LEFT JOIN Parish.UserProfile AS up ON up.UserId = u.Id
             INNER JOIN dbo.Role AS cr ON cr.Id = c.RoleId
        WHERE @SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR LTRIM(RTRIM(u.LastName + N', ' + u.FirstName)) LIKE @SearchPattern OR u.FirstName + N' ' + u.LastName LIKE @SearchPattern OR cr.Name LIKE @SearchPattern OR up.Mobile LIKE @SearchPattern OR u.Email LIKE @SearchPattern;
        RETURN;
    END

    IF @ActionId = 1 AND @DirectoryType = 6
    BEGIN
        INSERT INTO @Page (Id)
        SELECT f.Id
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR CASE WHEN f.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern OR f.HomePhone LIKE @SearchPattern OR CONVERT(varchar(10), f.RegisteredOn, 101) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.Member AS sh WHERE sh.Id = f.HeadMemberId AND sh.IsDeleted = 0 AND LTRIM(RTRIM(sh.LastName + N', ' + sh.FirstName + N' ' + ISNULL(sh.MiddleName, N''))) LIKE @SearchPattern OR sh.FirstName + N' ' + sh.LastName LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.Member AS sx WHERE sx.FamilyId = f.Id AND sx.IsDeleted = 0 AND sx.IsArchived = 0) AS nvarchar(20)) LIKE @SearchPattern)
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
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR CASE WHEN f.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern OR f.HomePhone LIKE @SearchPattern OR CONVERT(varchar(10), f.RegisteredOn, 101) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.Member AS sh WHERE sh.Id = f.HeadMemberId AND sh.IsDeleted = 0 AND LTRIM(RTRIM(sh.LastName + N', ' + sh.FirstName + N' ' + ISNULL(sh.MiddleName, N''))) LIKE @SearchPattern OR sh.FirstName + N' ' + sh.LastName LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.Member AS sx WHERE sx.FamilyId = f.Id AND sx.IsDeleted = 0 AND sx.IsArchived = 0) AS nvarchar(20)) LIKE @SearchPattern)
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

CREATE OR ALTER PROCEDURE Parish.usp_Report_Ministry
    @ActionId       int,
    @ParishId       int,
    @Kind           tinyint       = NULL,
    @MinistryId     int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @DirectorRoleId int = 1;
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

    IF @ActionId = 1
    BEGIN
        SELECT g.Id, g.Name
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0
        ORDER BY g.Name, g.Id
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Parish.vw_MinistryMember AS m
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND m.Kind = @Kind AND g.IsDeleted = 0 AND m.IsDeleted = 0
          AND (@MinistryId IS NULL OR (g.Id = @MinistryId AND m.MinistryId = @MinistryId))
          AND (@SearchPattern IS NULL OR g.Name LIKE @SearchPattern OR COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) LIKE @SearchPattern OR pm.FirstName + N' ' + pm.LastName LIKE @SearchPattern OR rp.FirstName + N' ' + rp.LastName LIKE @SearchPattern OR u.FirstName + N' ' + u.LastName LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM dbo.Role AS sr WHERE sr.Id = m.PersonType AND sr.Name LIKE @SearchPattern) OR mr.Name LIKE @SearchPattern OR CONVERT(varchar(10), m.DateFrom, 101) LIKE @SearchPattern OR CONVERT(varchar(10), m.DateTo, 101) LIKE @SearchPattern OR CASE m.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Inactive' ELSE N'Exit' END LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) END DESC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN mr.SortOrder END ASC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN mr.SortOrder END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN m.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN m.Status END DESC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN m.DateFrom END ASC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 1 THEN m.DateFrom END DESC,
                 CASE WHEN @SortBy = N'ministryName' AND @SortDescending = 1 THEN g.Name END DESC,
                 g.Name ASC,
                 g.Id ASC,
                 mr.SortOrder ASC,
                 COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, g.Id AS MinistryId, g.Name AS MinistryName,
               COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS PersonName,
               r.Name AS PersonTypeName, mr.Name AS ManagementRoleName, m.DateFrom, m.DateTo, m.Status
        FROM @Page AS pg
             INNER JOIN Parish.vw_MinistryMember AS m ON m.Id = pg.Id AND m.Kind = @Kind
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId AND g.Kind = @Kind
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             INNER JOIN dbo.Role AS r ON r.Id = m.PersonType
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        ORDER BY pg.RowNo
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.vw_MinistryMember AS m
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND m.Kind = @Kind AND g.IsDeleted = 0 AND m.IsDeleted = 0
          AND (@MinistryId IS NULL OR (g.Id = @MinistryId AND m.MinistryId = @MinistryId))
          AND (@SearchPattern IS NULL OR g.Name LIKE @SearchPattern OR COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) LIKE @SearchPattern OR pm.FirstName + N' ' + pm.LastName LIKE @SearchPattern OR rp.FirstName + N' ' + rp.LastName LIKE @SearchPattern OR u.FirstName + N' ' + u.LastName LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM dbo.Role AS sr WHERE sr.Id = m.PersonType AND sr.Name LIKE @SearchPattern) OR mr.Name LIKE @SearchPattern OR CONVERT(varchar(10), m.DateFrom, 101) LIKE @SearchPattern OR CONVERT(varchar(10), m.DateTo, 101) LIKE @SearchPattern OR CASE m.Status WHEN 1 THEN N'Active' WHEN 2 THEN N'Inactive' ELSE N'Exit' END LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        INSERT INTO @Page (Id)
        SELECT g.Id
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.IsDeleted = 0
          AND (@Kind IS NULL OR g.Kind = @Kind)
          AND (@SearchPattern IS NULL OR g.Name LIKE @SearchPattern OR CASE g.Kind WHEN 2 THEN N'Council' WHEN 1 THEN N'Association' WHEN 4 THEN N'Community' END LIKE @SearchPattern OR CONVERT(varchar(10), g.EstablishedOn, 101) LIKE @SearchPattern OR CASE WHEN g.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.vw_MinistryMember AS sm LEFT JOIN Parish.Member AS pm ON pm.Id = sm.MemberId LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = sm.ReligiousPersonId LEFT JOIN dbo.UserDetails AS u ON u.Id = sm.UserId WHERE sm.MinistryId = g.Id AND sm.Kind = g.Kind AND sm.IsDeleted = 0 AND sm.Status = 1 AND sm.ManagementRoleId = @DirectorRoleId AND COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.vw_MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.Kind = g.Kind AND sm.IsDeleted = 0 AND sm.Status = 1) AS nvarchar(20)) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN g.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.Name END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN g.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN g.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN g.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN g.IsActive END DESC,
                 CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN g.Kind END DESC,
                 g.Kind ASC,
                 g.Name ASC,
                 g.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT g.Id, g.Kind, g.Name,
               (SELECT STRING_AGG(CAST(COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS nvarchar(max)), N'; ')
                FROM Parish.vw_MinistryMember AS m
                     LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
                     LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                     LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                WHERE m.MinistryId = g.Id AND m.Kind = g.Kind AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = @DirectorRoleId) AS DirectorNames,
               g.EstablishedOn, g.IsActive,
               (SELECT COUNT(1) FROM Parish.vw_MinistryMember AS m WHERE m.MinistryId = g.Id AND m.Kind = g.Kind AND m.IsDeleted = 0 AND m.Status = 1) AS ActiveMemberCount
        FROM @Page AS pg
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.vw_Ministry AS g
        WHERE g.ParishId = @ParishId AND g.IsDeleted = 0
          AND (@Kind IS NULL OR g.Kind = @Kind)
          AND (@SearchPattern IS NULL OR g.Name LIKE @SearchPattern OR CASE g.Kind WHEN 2 THEN N'Council' WHEN 1 THEN N'Association' WHEN 4 THEN N'Community' END LIKE @SearchPattern OR CONVERT(varchar(10), g.EstablishedOn, 101) LIKE @SearchPattern OR CASE WHEN g.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.vw_MinistryMember AS sm LEFT JOIN Parish.Member AS pm ON pm.Id = sm.MemberId LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = sm.ReligiousPersonId LEFT JOIN dbo.UserDetails AS u ON u.Id = sm.UserId WHERE sm.MinistryId = g.Id AND sm.Kind = g.Kind AND sm.IsDeleted = 0 AND sm.Status = 1 AND sm.ManagementRoleId = @DirectorRoleId AND COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.vw_MinistryMember AS sm WHERE sm.MinistryId = g.Id AND sm.Kind = g.Kind AND sm.IsDeleted = 0 AND sm.Status = 1) AS nvarchar(20)) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Report_Ministry: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Report_Sacrament
    @ActionId       int,
    @ParishId       int,
    @FromDate       date          = NULL,
    @ToDate         date          = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

    IF @ActionId = 1
    BEGIN
        INSERT INTO @Page (Id)
        SELECT b.Id
        FROM Parish.Baptism AS b
        WHERE b.ParishId = @ParishId AND b.IsDeleted = 0
          AND (@FromDate IS NULL OR b.BaptismDate >= @FromDate)
          AND (@ToDate IS NULL OR b.BaptismDate <= @ToDate)
          AND (@SearchPattern IS NULL OR b.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = b.MemberId AND sf.Name LIKE @SearchPattern) OR b.FirstName LIKE @SearchPattern OR b.MiddleName LIKE @SearchPattern OR b.LastName LIKE @SearchPattern OR ISNULL(b.FirstName, N'') + N' ' + ISNULL(b.LastName, N'') LIKE @SearchPattern OR ISNULL(b.LastName, N'') + N', ' + ISNULL(b.FirstName, N'') LIKE @SearchPattern OR b.BaptismName LIKE @SearchPattern OR b.FatherName LIKE @SearchPattern OR b.MotherName LIKE @SearchPattern OR b.GodfatherName LIKE @SearchPattern OR b.GodmotherName LIKE @SearchPattern OR ISNULL(b.GodfatherName, N'') + N' / ' + ISNULL(b.GodmotherName, N'') LIKE @SearchPattern OR CONVERT(varchar(10), b.DateOfBirth, 101) LIKE @SearchPattern OR CONVERT(varchar(10), b.BaptismDate, 101) LIKE @SearchPattern OR b.Place LIKE @SearchPattern OR b.MinisterName LIKE @SearchPattern OR CONCAT_WS(N' ', CASE WHEN NULLIF(b.BookNumber, N'') IS NOT NULL THEN N'Book ' + b.BookNumber END, CASE WHEN NULLIF(b.BookPage, N'') IS NOT NULL THEN N'Page ' + b.BookPage END, CASE WHEN NULLIF(b.EntryNumber, N'') IS NOT NULL THEN N'Entry ' + b.EntryNumber END) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN b.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN b.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN b.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN b.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN b.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN b.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN b.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN b.MinisterName END DESC,
                 CASE WHEN @SortBy = N'baptismDate' AND @SortDescending = 1 THEN b.BaptismDate END DESC,
                 b.BaptismDate ASC,
                 b.Code ASC,
                 b.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT b.Id, b.Code, f.Name AS FamilyName, b.LastName + N', ' + b.FirstName + ISNULL(N' ' + b.MiddleName, N'') AS PersonName, b.BaptismName,
               b.FatherName, b.MotherName, b.GodfatherName, b.GodmotherName, b.DateOfBirth, b.BaptismDate, b.Place, b.MinisterName, b.BookNumber, b.BookPage,
               b.EntryNumber
        FROM @Page AS pg
             INNER JOIN Parish.Baptism AS b ON b.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = b.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Baptism AS b
        WHERE b.ParishId = @ParishId AND b.IsDeleted = 0
          AND (@FromDate IS NULL OR b.BaptismDate >= @FromDate)
          AND (@ToDate IS NULL OR b.BaptismDate <= @ToDate)
          AND (@SearchPattern IS NULL OR b.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = b.MemberId AND sf.Name LIKE @SearchPattern) OR b.FirstName LIKE @SearchPattern OR b.MiddleName LIKE @SearchPattern OR b.LastName LIKE @SearchPattern OR ISNULL(b.FirstName, N'') + N' ' + ISNULL(b.LastName, N'') LIKE @SearchPattern OR ISNULL(b.LastName, N'') + N', ' + ISNULL(b.FirstName, N'') LIKE @SearchPattern OR b.BaptismName LIKE @SearchPattern OR b.FatherName LIKE @SearchPattern OR b.MotherName LIKE @SearchPattern OR b.GodfatherName LIKE @SearchPattern OR b.GodmotherName LIKE @SearchPattern OR ISNULL(b.GodfatherName, N'') + N' / ' + ISNULL(b.GodmotherName, N'') LIKE @SearchPattern OR CONVERT(varchar(10), b.DateOfBirth, 101) LIKE @SearchPattern OR CONVERT(varchar(10), b.BaptismDate, 101) LIKE @SearchPattern OR b.Place LIKE @SearchPattern OR b.MinisterName LIKE @SearchPattern OR CONCAT_WS(N' ', CASE WHEN NULLIF(b.BookNumber, N'') IS NOT NULL THEN N'Book ' + b.BookNumber END, CASE WHEN NULLIF(b.BookPage, N'') IS NOT NULL THEN N'Page ' + b.BookPage END, CASE WHEN NULLIF(b.EntryNumber, N'') IS NOT NULL THEN N'Entry ' + b.EntryNumber END) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        INSERT INTO @Page (Id)
        SELECT e.Id
        FROM Parish.Eucharist AS e
        WHERE e.ParishId = @ParishId AND e.IsDeleted = 0
          AND (@FromDate IS NULL OR e.EucharistDate >= @FromDate)
          AND (@ToDate IS NULL OR e.EucharistDate <= @ToDate)
          AND (@SearchPattern IS NULL OR e.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = e.MemberId AND sf.Name LIKE @SearchPattern) OR e.FirstName LIKE @SearchPattern OR e.MiddleName LIKE @SearchPattern OR e.LastName LIKE @SearchPattern OR ISNULL(e.FirstName, N'') + N' ' + ISNULL(e.LastName, N'') LIKE @SearchPattern OR ISNULL(e.LastName, N'') + N', ' + ISNULL(e.FirstName, N'') LIKE @SearchPattern OR e.FatherName LIKE @SearchPattern OR e.MotherName LIKE @SearchPattern OR CONVERT(varchar(10), e.EucharistDate, 101) LIKE @SearchPattern OR CONVERT(varchar(10), e.ReconciliationDate, 101) LIKE @SearchPattern OR e.Place LIKE @SearchPattern OR e.MinisterName LIKE @SearchPattern OR CONCAT_WS(N' ', CASE WHEN NULLIF(e.BookNumber, N'') IS NOT NULL THEN N'Book ' + e.BookNumber END, CASE WHEN NULLIF(e.BookPage, N'') IS NOT NULL THEN N'Page ' + e.BookPage END, CASE WHEN NULLIF(e.EntryNumber, N'') IS NOT NULL THEN N'Entry ' + e.EntryNumber END) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN e.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN e.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN e.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN e.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN e.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN e.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN e.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN e.MinisterName END DESC,
                 CASE WHEN @SortBy = N'eucharistDate' AND @SortDescending = 1 THEN e.EucharistDate END DESC,
                 e.EucharistDate ASC,
                 e.Code ASC,
                 e.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT e.Id, e.Code, f.Name AS FamilyName, e.LastName + N', ' + e.FirstName + ISNULL(N' ' + e.MiddleName, N'') AS PersonName, e.FatherName, e.MotherName,
               e.EucharistDate, e.ReconciliationDate, e.Place, e.MinisterName, e.BookNumber, e.BookPage, e.EntryNumber
        FROM @Page AS pg
             INNER JOIN Parish.Eucharist AS e ON e.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = e.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Eucharist AS e
        WHERE e.ParishId = @ParishId AND e.IsDeleted = 0
          AND (@FromDate IS NULL OR e.EucharistDate >= @FromDate)
          AND (@ToDate IS NULL OR e.EucharistDate <= @ToDate)
          AND (@SearchPattern IS NULL OR e.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = e.MemberId AND sf.Name LIKE @SearchPattern) OR e.FirstName LIKE @SearchPattern OR e.MiddleName LIKE @SearchPattern OR e.LastName LIKE @SearchPattern OR ISNULL(e.FirstName, N'') + N' ' + ISNULL(e.LastName, N'') LIKE @SearchPattern OR ISNULL(e.LastName, N'') + N', ' + ISNULL(e.FirstName, N'') LIKE @SearchPattern OR e.FatherName LIKE @SearchPattern OR e.MotherName LIKE @SearchPattern OR CONVERT(varchar(10), e.EucharistDate, 101) LIKE @SearchPattern OR CONVERT(varchar(10), e.ReconciliationDate, 101) LIKE @SearchPattern OR e.Place LIKE @SearchPattern OR e.MinisterName LIKE @SearchPattern OR CONCAT_WS(N' ', CASE WHEN NULLIF(e.BookNumber, N'') IS NOT NULL THEN N'Book ' + e.BookNumber END, CASE WHEN NULLIF(e.BookPage, N'') IS NOT NULL THEN N'Page ' + e.BookPage END, CASE WHEN NULLIF(e.EntryNumber, N'') IS NOT NULL THEN N'Entry ' + e.EntryNumber END) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        INSERT INTO @Page (Id)
        SELECT c.Id
        FROM Parish.Confirmation AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0
          AND (@FromDate IS NULL OR c.ConfirmationDate >= @FromDate)
          AND (@ToDate IS NULL OR c.ConfirmationDate <= @ToDate)
          AND (@SearchPattern IS NULL OR c.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = c.MemberId AND sf.Name LIKE @SearchPattern) OR c.FirstName LIKE @SearchPattern OR c.MiddleName LIKE @SearchPattern OR c.LastName LIKE @SearchPattern OR ISNULL(c.FirstName, N'') + N' ' + ISNULL(c.LastName, N'') LIKE @SearchPattern OR ISNULL(c.LastName, N'') + N', ' + ISNULL(c.FirstName, N'') LIKE @SearchPattern OR c.ConfirmationName LIKE @SearchPattern OR c.SponsorName LIKE @SearchPattern OR CONVERT(varchar(10), c.ConfirmationDate, 101) LIKE @SearchPattern OR c.Place LIKE @SearchPattern OR c.MinisterName LIKE @SearchPattern OR CONCAT_WS(N' ', CASE WHEN NULLIF(c.BookNumber, N'') IS NOT NULL THEN N'Book ' + c.BookNumber END, CASE WHEN NULLIF(c.BookPage, N'') IS NOT NULL THEN N'Page ' + c.BookPage END, CASE WHEN NULLIF(c.EntryNumber, N'') IS NOT NULL THEN N'Entry ' + c.EntryNumber END) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN c.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN c.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN c.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN c.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN c.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN c.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN c.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN c.MinisterName END DESC,
                 CASE WHEN @SortBy = N'confirmationDate' AND @SortDescending = 1 THEN c.ConfirmationDate END DESC,
                 c.ConfirmationDate ASC,
                 c.Code ASC,
                 c.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT c.Id, c.Code, f.Name AS FamilyName, c.LastName + N', ' + c.FirstName + ISNULL(N' ' + c.MiddleName, N'') AS PersonName, c.ConfirmationName,
               c.FatherName, c.MotherName, c.SponsorName, c.ConfirmationDate, c.Place, c.MinisterName, c.BookNumber, c.BookPage, c.EntryNumber
        FROM @Page AS pg
             INNER JOIN Parish.Confirmation AS c ON c.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = c.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Confirmation AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0
          AND (@FromDate IS NULL OR c.ConfirmationDate >= @FromDate)
          AND (@ToDate IS NULL OR c.ConfirmationDate <= @ToDate)
          AND (@SearchPattern IS NULL OR c.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = c.MemberId AND sf.Name LIKE @SearchPattern) OR c.FirstName LIKE @SearchPattern OR c.MiddleName LIKE @SearchPattern OR c.LastName LIKE @SearchPattern OR ISNULL(c.FirstName, N'') + N' ' + ISNULL(c.LastName, N'') LIKE @SearchPattern OR ISNULL(c.LastName, N'') + N', ' + ISNULL(c.FirstName, N'') LIKE @SearchPattern OR c.ConfirmationName LIKE @SearchPattern OR c.SponsorName LIKE @SearchPattern OR CONVERT(varchar(10), c.ConfirmationDate, 101) LIKE @SearchPattern OR c.Place LIKE @SearchPattern OR c.MinisterName LIKE @SearchPattern OR CONCAT_WS(N' ', CASE WHEN NULLIF(c.BookNumber, N'') IS NOT NULL THEN N'Book ' + c.BookNumber END, CASE WHEN NULLIF(c.BookPage, N'') IS NOT NULL THEN N'Page ' + c.BookPage END, CASE WHEN NULLIF(c.EntryNumber, N'') IS NOT NULL THEN N'Entry ' + c.EntryNumber END) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        INSERT INTO @Page (Id)
        SELECT x.Id
        FROM Parish.Matrimony AS x
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@FromDate IS NULL OR x.MarriageDate >= @FromDate)
          AND (@ToDate IS NULL OR x.MarriageDate <= @ToDate)
          AND (@SearchPattern IS NULL OR x.Code LIKE @SearchPattern OR x.GroomFirstName LIKE @SearchPattern OR x.GroomMiddleName LIKE @SearchPattern OR x.GroomLastName LIKE @SearchPattern OR ISNULL(x.GroomFirstName, N'') + N' ' + ISNULL(x.GroomLastName, N'') LIKE @SearchPattern OR ISNULL(x.GroomLastName, N'') + N', ' + ISNULL(x.GroomFirstName, N'') LIKE @SearchPattern OR x.BrideFirstName LIKE @SearchPattern OR x.BrideMiddleName LIKE @SearchPattern OR x.BrideLastName LIKE @SearchPattern OR ISNULL(x.BrideFirstName, N'') + N' ' + ISNULL(x.BrideLastName, N'') LIKE @SearchPattern OR ISNULL(x.BrideLastName, N'') + N', ' + ISNULL(x.BrideFirstName, N'') LIKE @SearchPattern OR CONVERT(varchar(10), x.MarriageDate, 101) LIKE @SearchPattern OR x.FirstWitnessName LIKE @SearchPattern OR x.SecondWitnessName LIKE @SearchPattern OR x.Place LIKE @SearchPattern OR x.MinisterName LIKE @SearchPattern OR CONCAT_WS(N' ', CASE WHEN NULLIF(x.BookNumber, N'') IS NOT NULL THEN N'Book ' + x.BookNumber END, CASE WHEN NULLIF(x.BookPage, N'') IS NOT NULL THEN N'Page ' + x.BookPage END, CASE WHEN NULLIF(x.EntryNumber, N'') IS NOT NULL THEN N'Entry ' + x.EntryNumber END) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN x.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN x.Code END DESC,
                 CASE WHEN @SortBy = N'groomName' AND @SortDescending = 0 THEN x.GroomLastName END ASC,
                 CASE WHEN @SortBy = N'groomName' AND @SortDescending = 0 THEN x.GroomFirstName END ASC,
                 CASE WHEN @SortBy = N'groomName' AND @SortDescending = 1 THEN x.GroomLastName END DESC,
                 CASE WHEN @SortBy = N'groomName' AND @SortDescending = 1 THEN x.GroomFirstName END DESC,
                 CASE WHEN @SortBy = N'brideName' AND @SortDescending = 0 THEN x.BrideLastName END ASC,
                 CASE WHEN @SortBy = N'brideName' AND @SortDescending = 0 THEN x.BrideFirstName END ASC,
                 CASE WHEN @SortBy = N'brideName' AND @SortDescending = 1 THEN x.BrideLastName END DESC,
                 CASE WHEN @SortBy = N'brideName' AND @SortDescending = 1 THEN x.BrideFirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN x.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN x.MinisterName END DESC,
                 CASE WHEN @SortBy = N'marriageDate' AND @SortDescending = 1 THEN x.MarriageDate END DESC,
                 x.MarriageDate ASC,
                 x.Code ASC,
                 x.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT x.Id, x.Code, x.GroomLastName + N', ' + x.GroomFirstName + ISNULL(N' ' + x.GroomMiddleName, N'') AS GroomName, x.GroomFatherName, x.GroomMotherName,
               x.BrideLastName + N', ' + x.BrideFirstName + ISNULL(N' ' + x.BrideMiddleName, N'') AS BrideName, x.BrideFatherName, x.BrideMotherName,
               x.MarriageDate, x.FirstWitnessName, x.SecondWitnessName, x.Place, x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber
        FROM @Page AS pg
             INNER JOIN Parish.Matrimony AS x ON x.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Matrimony AS x
        WHERE x.ParishId = @ParishId AND x.IsDeleted = 0
          AND (@FromDate IS NULL OR x.MarriageDate >= @FromDate)
          AND (@ToDate IS NULL OR x.MarriageDate <= @ToDate)
          AND (@SearchPattern IS NULL OR x.Code LIKE @SearchPattern OR x.GroomFirstName LIKE @SearchPattern OR x.GroomMiddleName LIKE @SearchPattern OR x.GroomLastName LIKE @SearchPattern OR ISNULL(x.GroomFirstName, N'') + N' ' + ISNULL(x.GroomLastName, N'') LIKE @SearchPattern OR ISNULL(x.GroomLastName, N'') + N', ' + ISNULL(x.GroomFirstName, N'') LIKE @SearchPattern OR x.BrideFirstName LIKE @SearchPattern OR x.BrideMiddleName LIKE @SearchPattern OR x.BrideLastName LIKE @SearchPattern OR ISNULL(x.BrideFirstName, N'') + N' ' + ISNULL(x.BrideLastName, N'') LIKE @SearchPattern OR ISNULL(x.BrideLastName, N'') + N', ' + ISNULL(x.BrideFirstName, N'') LIKE @SearchPattern OR CONVERT(varchar(10), x.MarriageDate, 101) LIKE @SearchPattern OR x.FirstWitnessName LIKE @SearchPattern OR x.SecondWitnessName LIKE @SearchPattern OR x.Place LIKE @SearchPattern OR x.MinisterName LIKE @SearchPattern OR CONCAT_WS(N' ', CASE WHEN NULLIF(x.BookNumber, N'') IS NOT NULL THEN N'Book ' + x.BookNumber END, CASE WHEN NULLIF(x.BookPage, N'') IS NOT NULL THEN N'Page ' + x.BookPage END, CASE WHEN NULLIF(x.EntryNumber, N'') IS NOT NULL THEN N'Entry ' + x.EntryNumber END) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        INSERT INTO @Page (Id)
        SELECT d.Id
        FROM Parish.Funeral AS d
        WHERE d.ParishId = @ParishId AND d.IsDeleted = 0
          AND (@FromDate IS NULL OR d.DateOfDeath >= @FromDate)
          AND (@ToDate IS NULL OR d.DateOfDeath <= @ToDate)
          AND (@SearchPattern IS NULL OR d.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = d.MemberId AND sf.Name LIKE @SearchPattern) OR d.FirstName LIKE @SearchPattern OR d.MiddleName LIKE @SearchPattern OR d.LastName LIKE @SearchPattern OR ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N'') LIKE @SearchPattern OR ISNULL(d.LastName, N'') + N', ' + ISNULL(d.FirstName, N'') LIKE @SearchPattern OR CONVERT(varchar(10), d.DateOfDeath, 101) LIKE @SearchPattern OR d.PlaceOfDeath LIKE @SearchPattern OR d.CauseOfDeath LIKE @SearchPattern OR CONVERT(varchar(10), d.BurialDate, 101) LIKE @SearchPattern OR d.BurialPlace LIKE @SearchPattern OR d.MinisterName LIKE @SearchPattern OR CONCAT_WS(N' ', CASE WHEN NULLIF(d.BookNumber, N'') IS NOT NULL THEN N'Book ' + d.BookNumber END, CASE WHEN NULLIF(d.BookPage, N'') IS NOT NULL THEN N'Page ' + d.BookPage END, CASE WHEN NULLIF(d.EntryNumber, N'') IS NOT NULL THEN N'Entry ' + d.EntryNumber END) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN d.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN d.Code END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN d.LastName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN d.FirstName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN d.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN d.FirstName END DESC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 0 THEN d.MinisterName END ASC,
                 CASE WHEN @SortBy = N'ministerName' AND @SortDescending = 1 THEN d.MinisterName END DESC,
                 CASE WHEN @SortBy = N'burialDate' AND @SortDescending = 0 THEN d.BurialDate END ASC,
                 CASE WHEN @SortBy = N'burialDate' AND @SortDescending = 1 THEN d.BurialDate END DESC,
                 CASE WHEN @SortBy = N'dateOfDeath' AND @SortDescending = 1 THEN d.DateOfDeath END DESC,
                 d.DateOfDeath ASC,
                 d.Code ASC,
                 d.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT d.Id, d.Code, f.Name AS FamilyName, d.LastName + N', ' + d.FirstName + ISNULL(N' ' + d.MiddleName, N'') AS PersonName, d.DateOfDeath, d.PlaceOfDeath,
               d.CauseOfDeath, d.SpouseName, d.BurialDate, d.BurialPlace, d.Place, d.MinisterName, d.BookNumber, d.BookPage, d.EntryNumber
        FROM @Page AS pg
             INNER JOIN Parish.Funeral AS d ON d.Id = pg.Id
             LEFT JOIN Parish.Member AS m ON m.Id = d.MemberId
             LEFT JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Funeral AS d
        WHERE d.ParishId = @ParishId AND d.IsDeleted = 0
          AND (@FromDate IS NULL OR d.DateOfDeath >= @FromDate)
          AND (@ToDate IS NULL OR d.DateOfDeath <= @ToDate)
          AND (@SearchPattern IS NULL OR d.Code LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.Member AS sm INNER JOIN Parish.Family AS sf ON sf.Id = sm.FamilyId WHERE sm.Id = d.MemberId AND sf.Name LIKE @SearchPattern) OR d.FirstName LIKE @SearchPattern OR d.MiddleName LIKE @SearchPattern OR d.LastName LIKE @SearchPattern OR ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N'') LIKE @SearchPattern OR ISNULL(d.LastName, N'') + N', ' + ISNULL(d.FirstName, N'') LIKE @SearchPattern OR CONVERT(varchar(10), d.DateOfDeath, 101) LIKE @SearchPattern OR d.PlaceOfDeath LIKE @SearchPattern OR d.CauseOfDeath LIKE @SearchPattern OR CONVERT(varchar(10), d.BurialDate, 101) LIKE @SearchPattern OR d.BurialPlace LIKE @SearchPattern OR d.MinisterName LIKE @SearchPattern OR CONCAT_WS(N' ', CASE WHEN NULLIF(d.BookNumber, N'') IS NOT NULL THEN N'Book ' + d.BookNumber END, CASE WHEN NULLIF(d.BookPage, N'') IS NOT NULL THEN N'Page ' + d.BookPage END, CASE WHEN NULLIF(d.EntryNumber, N'') IS NOT NULL THEN N'Entry ' + d.EntryNumber END) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Report_Sacrament: unknown @ActionId.', 1;
END
GO

