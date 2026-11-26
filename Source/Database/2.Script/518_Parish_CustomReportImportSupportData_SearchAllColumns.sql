-- Parish custom report, person lookup, import preview and support data lists: the search box matches every column the grid shows, not only the start of a name.
-- Procedures: usp_CustomReport_Manage (ActionId 5), usp_Person_Search (the member, religious person and pastor picker of the ministry forms), usp_FamilyImport_Manage, usp_StaffImport_Manage and usp_SacramentImport_Manage
-- (ActionId 5 and 7, the rows of the pending upload), usp_SupportData_Manage (ActionId 5, the lookup lists of Data Acquisition: roles, song categories, study levels, programs, occupations, post categories, post tags).
-- @Search now matches, anywhere in the text and in any case (same method as script 168, wildcards of the typed text escaped):
--   Custom report: code, report name, report type text (Family / Member / Staff / Religious Men / Religious Women), description, number of columns, created-on date (MM/DD/YYYY).
--   Person lookup: the name ("Last, First" and "First Last") and the detail the picker shows (member id, or email).
--   Family import: row, family ref, family id, family name, home phone, email, "City, State, Country" as the grid prints it; members: row, family ref, member id, name, head flag, date of birth, relationship, mobile number, sign-in email.
--   Staff import: row, staff id, name, gender, date of birth, mobile number, sign-in email, city and country. Sacrament import: row, entry id, member id, name, bride or groom member id and name, date, place, minister.
--   The Errors column of an import grid is built by the application from the error flags and is not searched.
--   Support data: name; roles also System and In Use, study levels also In Use, programs also the study level name (the grid shows System and In Use as badges).
-- The page and the count use the same predicate. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in scripts 485, 074, 118, 080 and 058.
-- Cost: a contains-match cannot use an index seek; these lists are some tens to some thousands of rows of one parish or one pending upload (bounded by the batch id), so the cost is small.
-- Depends on: 485_Parish_CustomReport_Manage_V2.sql, 074_Parish_Institution.sql, 118_Parish_PasswordEncryption_Passphrase.sql, 080_Parish_SacramentImport.sql, 058_Parish_SupportData.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_CustomReport_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int                                    = NULL,
    @ReportType     tinyint                                = NULL,
    @Name           nvarchar(50)                           = NULL,
    @Description    nvarchar(500)                          = NULL,
    @Columns        Parish.CustomReportColumnType READONLY,
    @UserId         int                                    = NULL,
    @PageNumber     int                                    = 1,
    @PageSize       int                                    = 10,
    @Search         nvarchar(100)                          = NULL,
    @SortBy         nvarchar(50)                           = NULL,
    @SortDescending bit                                    = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @CustomReportKind tinyint = 10;

    IF @ActionId IN (1, 2)
    BEGIN
        IF @ActionId = 2
            SELECT @ReportType = ReportType FROM Parish.CustomReport WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.CustomReport WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Columns)
           OR EXISTS (SELECT 1 FROM @Columns AS x WHERE NOT EXISTS (SELECT 1 FROM Parish.CustomReportColumn AS c WHERE c.Id = x.ColumnId AND c.ReportType = @ReportType))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.CustomReport WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            -- The authoritative check: inside the transaction, with the key range locked until the commit.
            IF EXISTS (SELECT 1 FROM Parish.CustomReport WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -99 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                DECLARE @NextNumber int;
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @CustomReportKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @CustomReportKind, @NextNumber);
                END

                INSERT INTO Parish.CustomReport (ParishId, Code, ReportType, Name, Description, CreatedBy)
                VALUES (@ParishId,
                        N'CR/' + CASE @ReportType WHEN 1 THEN N'MR' WHEN 2 THEN N'SR' WHEN 3 THEN N'FR' WHEN 6 THEN N'RMR' ELSE N'RWR' END + N'/' + RIGHT(N'000' + CAST(@NextNumber AS nvarchar(10)), 4),
                        @ReportType, @Name, @Description, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.CustomReport
                SET Name = @Name, Description = @Description, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

                DELETE FROM Parish.CustomReportColumnRef WHERE ReportId = @Id;
            END

            INSERT INTO Parish.CustomReportColumnRef (ReportId, ColumnId, SortOrder)
            SELECT @Id, x.ColumnId, ROW_NUMBER() OVER (ORDER BY x.SortOrder, x.ColumnId)
            FROM @Columns AS x;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            DECLARE @ErrorNumber int = ERROR_NUMBER();
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

            -- A racing writer won the unique index UX_CustomReport_ParishId_Name: the same answer as the name check.
            IF @ErrorNumber IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END

            ;THROW;
        END CATCH

        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.CustomReport
        SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT r.Id, r.Code, r.ReportType, r.Name, r.Description, r.CreatedAt
        FROM Parish.CustomReport AS r
        WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0;

        SELECT c.Id, c.Category, c.Label, c.ColumnName, c.ValueKind
        FROM Parish.CustomReportColumnRef AS x
             INNER JOIN Parish.CustomReport AS r ON r.Id = x.ReportId AND r.ParishId = @ParishId AND r.IsDeleted = 0
             INNER JOIN Parish.CustomReportColumn AS c ON c.Id = x.ColumnId
        WHERE x.ReportId = @Id
        ORDER BY x.SortOrder;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM Parish.CustomReport AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@SearchPattern IS NULL OR r.Code LIKE @SearchPattern OR r.Name LIKE @SearchPattern OR CASE r.ReportType WHEN 3 THEN N'Family' WHEN 1 THEN N'Member' WHEN 2 THEN N'Staff' WHEN 6 THEN N'Religious Men' WHEN 7 THEN N'Religious Women' END LIKE @SearchPattern OR r.Description LIKE @SearchPattern
               OR CAST((SELECT COUNT(1) FROM Parish.CustomReportColumnRef AS sx WHERE sx.ReportId = r.Id) AS nvarchar(20)) LIKE @SearchPattern OR CONVERT(varchar(10), r.CreatedAt, 101) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN r.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN r.Code END DESC,
                 CASE WHEN @SortBy = N'reportType' AND @SortDescending = 0 THEN r.ReportType END ASC,
                 CASE WHEN @SortBy = N'reportType' AND @SortDescending = 1 THEN r.ReportType END DESC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 0 THEN r.CreatedAt END ASC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 1 THEN r.CreatedAt END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.Name END DESC,
                 r.Name ASC,
                 r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.Code, r.ReportType, r.Name, r.Description, r.CreatedAt,
               (SELECT COUNT(1) FROM Parish.CustomReportColumnRef AS x WHERE x.ReportId = r.Id) AS ColumnCount
        FROM @Page AS pg
             INNER JOIN Parish.CustomReport AS r ON r.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.CustomReport AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@SearchPattern IS NULL OR r.Code LIKE @SearchPattern OR r.Name LIKE @SearchPattern OR CASE r.ReportType WHEN 3 THEN N'Family' WHEN 1 THEN N'Member' WHEN 2 THEN N'Staff' WHEN 6 THEN N'Religious Men' WHEN 7 THEN N'Religious Women' END LIKE @SearchPattern OR r.Description LIKE @SearchPattern
               OR CAST((SELECT COUNT(1) FROM Parish.CustomReportColumnRef AS sx WHERE sx.ReportId = r.Id) AS nvarchar(20)) LIKE @SearchPattern OR CONVERT(varchar(10), r.CreatedAt, 101) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT c.Id, c.Category, c.Label, c.ColumnName, c.ValueKind
        FROM Parish.CustomReportColumn AS c
        WHERE c.ReportType = @ReportType
        ORDER BY c.CategoryOrder, c.SortOrder;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_CustomReport_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Person_Search
    @ParishId   int,
    @PersonType int,
    @Search     nvarchar(100) = NULL,
    @PageNumber int           = 1,
    @PageSize   int           = 20
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0);

    IF @PersonType = 10
    BEGIN
        SELECT m.Id, m.LastName + N', ' + m.FirstName AS Name, m.Code AS Detail
        FROM Parish.Member AS m
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR m.LastName + N', ' + m.FirstName LIKE @SearchPattern OR m.FirstName + N' ' + m.LastName LIKE @SearchPattern)
        ORDER BY m.LastName, m.FirstName, m.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Member AS m
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR m.LastName + N', ' + m.FirstName LIKE @SearchPattern OR m.FirstName + N' ' + m.LastName LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @PersonType IN (8, 9)
    BEGIN
        SELECT p.Id, p.LastName + N', ' + p.FirstName AS Name, p.Email AS Detail
        FROM dbo.ReligiousPerson AS p
        WHERE p.ParishId = @ParishId AND p.RoleId = @PersonType AND p.IsDeleted = 0
          AND (@SearchPattern IS NULL OR p.Email LIKE @SearchPattern OR p.LastName + N', ' + p.FirstName LIKE @SearchPattern OR p.FirstName + N' ' + p.LastName LIKE @SearchPattern)
        ORDER BY p.LastName, p.FirstName, p.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.ReligiousPerson AS p
        WHERE p.ParishId = @ParishId AND p.RoleId = @PersonType AND p.IsDeleted = 0
          AND (@SearchPattern IS NULL OR p.Email LIKE @SearchPattern OR p.LastName + N', ' + p.FirstName LIKE @SearchPattern OR p.FirstName + N' ' + p.LastName LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @PersonType = 6
    BEGIN
        SELECT u.Id, u.LastName + N', ' + u.FirstName AS Name, u.Email AS Detail
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId = 6 OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = 6))
          AND (@SearchPattern IS NULL OR u.Email LIKE @SearchPattern OR u.LastName + N', ' + u.FirstName LIKE @SearchPattern OR u.FirstName + N' ' + u.LastName LIKE @SearchPattern)
        ORDER BY u.LastName, u.FirstName, u.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId = 6 OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = 6))
          AND (@SearchPattern IS NULL OR u.Email LIKE @SearchPattern OR u.LastName + N', ' + u.FirstName LIKE @SearchPattern OR u.FirstName + N' ' + u.LastName LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    -- An unknown type finds nobody: an empty page and a zero count.
    SELECT CAST(NULL AS int) AS Id, CAST(NULL AS nvarchar(202)) AS Name, CAST(NULL AS nvarchar(255)) AS Detail WHERE 1 = 0;
    SELECT 0 AS TotalCount;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_FamilyImport_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int                            = NULL,
    @BatchId        int                            = NULL,
    @FileName       nvarchar(255)                  = NULL,
    @Families       Parish.FamilyImportFamilyType  READONLY,
    @Members        Parish.FamilyImportMemberType  READONLY,
    @HasErrors      bit                            = NULL,
    @PageNumber     int                            = 1,
    @PageSize       int                            = 10,
    @Search         nvarchar(100)                  = NULL,
    @SortBy         nvarchar(50)                   = NULL,
    @SortDescending bit                            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Kind tinyint = 2, @MemberRoleId int = 10, @FamilyKind tinyint = 1, @MemberKind tinyint = 2, @UnitedStatesId int = 1, @MaxMembers int = 50;
    DECLARE @MemberHasError bigint = 268435456, @FamilyHasError bigint = 268435456;
    DECLARE @DioceseId int, @IsAutoCode bit, @FamilyPrefix nvarchar(30), @MemberPrefix nvarchar(30), @Today date = CAST(DATEADD(HOUR, 14, SYSUTCDATETIME()) AS date);

    SELECT @DioceseId = p.DioceseId, @IsAutoCode = ISNULL(ps.IsAutomaticCode, 1), @FamilyPrefix = ps.FamilyCodePrefix, @MemberPrefix = ps.MemberCodePrefix
    FROM dbo.Parish AS p
         LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
    WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

    IF @ActionId = 1
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS BatchId;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE b
            FROM Parish.ImportBatch AS b WITH (UPDLOCK, HOLDLOCK)
            WHERE b.ParishId = @ParishId AND b.Kind = @Kind;

            INSERT INTO Parish.ImportBatch (ParishId, Kind, FileName, CreatedBy) VALUES (@ParishId, @Kind, @FileName, @UserId);
            SET @BatchId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Parish.FamilyImportFamily (BatchId, RowNo, FamilyRef, Code, Name, HomePhone, Email, MissionParish, AddressLine1, AddressLine2, City, State, ZipCode, Country,
                                                   MissionParishId, StateId, CountryId, ErrorFlags)
            SELECT @BatchId, f.RowNo, LEFT(f.FamilyRef, 50), LEFT(f.Code, 20), LEFT(f.Name, 100), LEFT(f.HomePhone, 20), LEFT(f.Email, 255), LEFT(f.MissionParish, 250),
                   LEFT(f.AddressLine1, 255), LEFT(f.AddressLine2, 255), LEFT(f.City, 100), LEFT(f.State, 120), LEFT(f.ZipCode, 10), LEFT(f.Country, 120),
                   mp.Id, st.Id, co.Id,
                   CAST(0 AS bigint)
                   + CASE WHEN f.FamilyRef IS NULL THEN 1 WHEN LEN(f.FamilyRef) > 50 THEN 2 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND f.Code IS NULL THEN 8 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND LEN(f.Code) > 20 THEN 16 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Family AS x WHERE x.ParishId = @ParishId AND x.Code = f.Code AND x.IsDeleted = 0) THEN 32 ELSE 0 END
                   + CASE WHEN f.Name IS NULL THEN 64 WHEN LEN(f.Name) > 100 THEN 128 ELSE 0 END
                   + CASE WHEN f.HomePhone IS NULL THEN 256 WHEN ph.IsValid = 0 THEN 512 ELSE 0 END
                   + CASE WHEN f.Email IS NULL THEN 1024
                          WHEN LEN(f.Email) > 255 OR f.Email NOT LIKE N'_%@%_' OR f.Email LIKE N'%@%@%' THEN 2048
                          WHEN EXISTS (SELECT 1 FROM Parish.Family AS x WHERE x.Email = f.Email AND x.IsDeleted = 0) THEN 4096 ELSE 0 END
                   + CASE WHEN f.MissionParish IS NOT NULL AND mp.Id IS NULL THEN 8192 ELSE 0 END
                   + CASE WHEN f.AddressLine1 IS NULL THEN 16384 ELSE 0 END
                   + CASE WHEN LEN(f.AddressLine1) > 255 OR LEN(f.AddressLine2) > 255 THEN 32768 ELSE 0 END
                   + CASE WHEN f.City IS NULL THEN 65536 WHEN LEN(f.City) > 100 THEN 131072 ELSE 0 END
                   + CASE WHEN f.Country IS NULL THEN 262144 WHEN co.Id IS NULL THEN 524288 ELSE 0 END
                   + CASE WHEN co.Id IS NULL THEN 0 WHEN f.State IS NULL AND co.HasStates = 1 THEN 1048576 WHEN f.State IS NOT NULL AND st.Id IS NULL THEN 2097152 ELSE 0 END
                   + CASE WHEN f.ZipCode IS NULL THEN 4194304 WHEN LEN(f.ZipCode) > 10 THEN 8388608
                          WHEN co.Id = @UnitedStatesId AND f.ZipCode NOT LIKE N'[0-9][0-9][0-9][0-9][0-9]' AND f.ZipCode NOT LIKE N'[0-9][0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9]' THEN 16777216 ELSE 0 END
            FROM @Families AS f
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.Parish AS x WHERE x.MainParishId = @ParishId AND x.IsDeleted = 0 AND x.Name = f.MissionParish ORDER BY x.Id) AS mp
                 OUTER APPLY (SELECT TOP (1) x.Id, CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS y WHERE y.CountryId = x.Id AND y.IsActive = 1) THEN 1 ELSE 0 END AS HasStates
                              FROM dbo.Country AS x WHERE x.Name = f.Country AND x.IsActive = 1 ORDER BY x.Id) AS co
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.State AS x WHERE x.CountryId = co.Id AND (x.Name = f.State OR x.Code = f.State) AND x.IsActive = 1 ORDER BY x.Id) AS st
                 CROSS APPLY (SELECT CASE WHEN LEN(f.HomePhone) <= 20 AND f.HomePhone NOT LIKE N'%[^0-9+(). -]%'
                                           AND DATALENGTH(TRANSLATE(f.HomePhone, N'0123456789', N'##########')) - DATALENGTH(REPLACE(TRANSLATE(f.HomePhone, N'0123456789', N'##########'), N'#', N'')) >= 20
                                          THEN 1 ELSE 0 END AS IsValid) AS ph;

            INSERT INTO Parish.FamilyImportMember (BatchId, RowNo, FamilyRef, Code, IsHead, Prefix, FirstName, MiddleName, LastName, DateOfBirth, Gender, Hispanic, Ethnicity,
                                                   Relationship, Email, Mobile, BloodGroup, MaritalStatus, SignInAccess, LoginEmail, FamilyRowNo, IsHeadValue, PrefixId,
                                                   DateOfBirthValue, GenderValue, IsHispanicValue, EthnicityId, RelationshipTypeId, BloodGroupId, MaritalStatusValue,
                                                   HasPortalAccess, PasswordEncrypted, ErrorFlags)
            SELECT @BatchId, m.RowNo, LEFT(m.FamilyRef, 50), LEFT(m.Code, 20), LEFT(m.IsHead, 10), LEFT(m.Prefix, 100), LEFT(m.FirstName, 100), LEFT(m.MiddleName, 100),
                   LEFT(m.LastName, 100), LEFT(m.DateOfBirth, 20), LEFT(m.Gender, 20), LEFT(m.Hispanic, 10), LEFT(m.Ethnicity, 100), LEFT(m.Relationship, 100),
                   LEFT(m.Email, 255), LEFT(m.Mobile, 20), LEFT(m.BloodGroup, 40), LEFT(m.MaritalStatus, 20), LEFT(m.SignInAccess, 10), LEFT(m.LoginEmail, 255),
                   fam.RowNo, ISNULL(hd.Value, 0), px.Id, d.Value, g.Value, hs.Value, et.Id, rt.Id, bg.Id, ms.Value, ISNULL(sa.Value, 0),
                   CASE WHEN sa.Value = 1 AND pw.IsValid = 1 THEN dbo.fn_PasswordEncrypt(CAST(m.Password AS nvarchar(40))) END,
                   CAST(0 AS bigint)
                   + CASE WHEN m.FamilyRef IS NULL THEN 1 WHEN fam.RowNo IS NULL THEN 2 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND m.Code IS NULL THEN 4 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND LEN(m.Code) > 20 THEN 8 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Member AS x WHERE x.ParishId = @ParishId AND x.Code = m.Code AND x.IsDeleted = 0) THEN 16 ELSE 0 END
                   + CASE WHEN (m.IsHead IS NOT NULL AND hd.Value IS NULL) OR (m.Hispanic IS NOT NULL AND hs.Value IS NULL) OR (m.SignInAccess IS NOT NULL AND sa.Value IS NULL) THEN 32 ELSE 0 END
                   + CASE WHEN m.Prefix IS NOT NULL AND px.Id IS NULL THEN 64 ELSE 0 END
                   + CASE WHEN m.FirstName IS NULL THEN 128 ELSE 0 END
                   + CASE WHEN m.LastName IS NULL THEN 256 ELSE 0 END
                   + CASE WHEN LEN(m.FirstName) > 100 OR LEN(m.MiddleName) > 100 OR LEN(m.LastName) > 100 THEN 512 ELSE 0 END
                   + CASE WHEN m.DateOfBirth IS NULL THEN 1024 WHEN d.Value IS NULL THEN 2048 WHEN d.Value > @Today THEN 4096 ELSE 0 END
                   + CASE WHEN g.Value IS NULL THEN 8192 ELSE 0 END
                   + CASE WHEN m.Ethnicity IS NULL THEN 16384 WHEN et.Id IS NULL THEN 32768 ELSE 0 END
                   + CASE WHEN m.Relationship IS NULL THEN 65536 WHEN rt.Id IS NULL THEN 131072 ELSE 0 END
                   + CASE WHEN m.Email IS NOT NULL AND (LEN(m.Email) > 255 OR m.Email NOT LIKE N'_%@%_' OR m.Email LIKE N'%@%@%') THEN 262144 ELSE 0 END
                   + CASE WHEN m.Mobile IS NULL THEN 524288 WHEN ph.IsValid = 0 THEN 1048576 ELSE 0 END
                   + CASE WHEN m.BloodGroup IS NULL THEN 2097152 WHEN bg.Id IS NULL THEN 4194304 ELSE 0 END
                   + CASE WHEN m.MaritalStatus IS NOT NULL AND ms.Value IS NULL THEN 8388608 ELSE 0 END
                   + CASE WHEN sa.Value = 1 AND (m.LoginEmail IS NULL OR m.Password IS NULL) THEN 16777216 ELSE 0 END
                   + CASE WHEN sa.Value = 1 AND m.LoginEmail IS NOT NULL AND (LEN(m.LoginEmail) > 255 OR m.LoginEmail NOT LIKE N'_%@%_' OR m.LoginEmail LIKE N'%@%@%') THEN 33554432
                          WHEN sa.Value = 1 AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Email = m.LoginEmail AND u.IsDeleted = 0) THEN 67108864 ELSE 0 END
                   + CASE WHEN sa.Value = 1 AND m.Password IS NOT NULL AND pw.IsValid = 0 THEN 134217728 ELSE 0 END
            FROM @Members AS m
                 OUTER APPLY (SELECT MIN(x.RowNo) AS RowNo FROM Parish.FamilyImportFamily AS x WHERE x.BatchId = @BatchId AND x.FamilyRef = m.FamilyRef) AS fam
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.Prefix AS x WHERE x.Name = m.Prefix AND x.IsActive = 1 ORDER BY x.Id) AS px
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.Ethnicity AS x WHERE x.Name = m.Ethnicity AND x.IsActive = 1 ORDER BY x.Id) AS et
                 OUTER APPLY (SELECT TOP (1) x.Id FROM Parish.RelationshipType AS x WHERE x.Name = m.Relationship AND x.IsActive = 1 ORDER BY x.Id) AS rt
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.BloodGroup AS x WHERE (x.Name = m.BloodGroup OR x.Code = m.BloodGroup) AND x.IsActive = 1 ORDER BY x.Id) AS bg
                 CROSS APPLY (SELECT CAST(CASE m.IsHead WHEN N'Yes' THEN 1 WHEN N'No' THEN 0 END AS bit) AS Value) AS hd
                 CROSS APPLY (SELECT CAST(CASE m.Hispanic WHEN N'Yes' THEN 1 WHEN N'No' THEN 0 END AS bit) AS Value) AS hs
                 CROSS APPLY (SELECT CAST(CASE WHEN m.SignInAccess IS NULL THEN 0 WHEN m.SignInAccess = N'Yes' THEN 1 WHEN m.SignInAccess = N'No' THEN 0 END AS bit) AS Value) AS sa
                 CROSS APPLY (SELECT CAST(CASE m.Gender WHEN N'Male' THEN 0 WHEN N'Female' THEN 1 END AS tinyint) AS Value) AS g
                 CROSS APPLY (SELECT CAST(CASE m.MaritalStatus WHEN N'Single' THEN 1 WHEN N'Married' THEN 2 END AS tinyint) AS Value) AS ms
                 CROSS APPLY (SELECT CASE WHEN m.DateOfBirth LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, m.DateOfBirth, 23) END AS Value) AS d
                 CROSS APPLY (SELECT CASE WHEN LEN(m.Mobile) <= 20 AND m.Mobile NOT LIKE N'%[^0-9+(). -]%'
                                           AND DATALENGTH(TRANSLATE(m.Mobile, N'0123456789', N'##########')) - DATALENGTH(REPLACE(TRANSLATE(m.Mobile, N'0123456789', N'##########'), N'#', N'')) >= 20
                                          THEN 1 ELSE 0 END AS IsValid) AS ph
                 CROSS APPLY (SELECT CASE WHEN DATALENGTH(m.Password) BETWEEN 16 AND 80
                                           AND m.Password COLLATE Latin1_General_BIN LIKE N'%[A-Z]%' AND m.Password COLLATE Latin1_General_BIN LIKE N'%[a-z]%'
                                           AND m.Password COLLATE Latin1_General_BIN LIKE N'%[0-9]%' AND m.Password COLLATE Latin1_General_BIN LIKE N'%[^A-Za-z0-9]%'
                                          THEN 1 ELSE 0 END AS IsValid) AS pw;

            -- Values that must be unique in the file.
            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY FamilyRef) AS Uses FROM Parish.FamilyImportFamily WHERE BatchId = @BatchId AND FamilyRef IS NOT NULL)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 4 WHERE Uses > 1;

            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY Code) AS Uses FROM Parish.FamilyImportFamily WHERE BatchId = @BatchId AND Code IS NOT NULL AND @IsAutoCode = 0)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 32 WHERE Uses > 1;

            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY Email) AS Uses FROM Parish.FamilyImportFamily WHERE BatchId = @BatchId AND Email IS NOT NULL)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 4096 WHERE Uses > 1;

            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY Code) AS Uses FROM Parish.FamilyImportMember WHERE BatchId = @BatchId AND Code IS NOT NULL AND @IsAutoCode = 0)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 16 WHERE Uses > 1;

            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY LoginEmail) AS Uses FROM Parish.FamilyImportMember WHERE BatchId = @BatchId AND HasPortalAccess = 1 AND LoginEmail IS NOT NULL)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 67108864 WHERE Uses > 1;

            -- The members of each family: at least one, at most fifty, at most one head.
            UPDATE f
            SET f.ErrorFlags = f.ErrorFlags
                               | CASE WHEN c.Members = 0 THEN 33554432 ELSE 0 END
                               | CASE WHEN c.Members > @MaxMembers THEN 67108864 ELSE 0 END
                               | CASE WHEN c.Heads > 1 THEN 134217728 ELSE 0 END
            FROM Parish.FamilyImportFamily AS f
                 CROSS APPLY (SELECT COUNT(1) AS Members, ISNULL(SUM(CAST(m.IsHeadValue AS int)), 0) AS Heads
                              FROM Parish.FamilyImportMember AS m WHERE m.BatchId = @BatchId AND m.FamilyRowNo = f.RowNo) AS c
            WHERE f.BatchId = @BatchId;

            -- A family is imported whole: a family row without an error of its own is marked when a member has one, then a member row without an error of its own
            -- is marked when its family is not imported (its own error or another member's).
            UPDATE f SET f.ErrorFlags = f.ErrorFlags | @MemberHasError
            FROM Parish.FamilyImportFamily AS f
            WHERE f.BatchId = @BatchId AND f.ErrorFlags = 0
              AND EXISTS (SELECT 1 FROM Parish.FamilyImportMember AS m WHERE m.BatchId = @BatchId AND m.FamilyRowNo = f.RowNo AND m.ErrorFlags <> 0);

            UPDATE m SET m.ErrorFlags = m.ErrorFlags | @FamilyHasError
            FROM Parish.FamilyImportMember AS m
                 INNER JOIN Parish.FamilyImportFamily AS f ON f.BatchId = m.BatchId AND f.RowNo = m.FamilyRowNo
            WHERE m.BatchId = @BatchId AND m.ErrorFlags = 0 AND f.ErrorFlags <> 0;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SET @ActionId = 4;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @TotalFamilies int, @TotalMembers int, @ValidFamilies int, @ValidMembers int, @LastFamily int, @LastMember int;
        DECLARE @FamilyMap TABLE (RowNo int NOT NULL PRIMARY KEY, FamilyId int NOT NULL);
        DECLARE @Logins TABLE (RowNo int NOT NULL PRIMARY KEY, UserId int NOT NULL);
        DECLARE @Saved TABLE (RowNo int NOT NULL PRIMARY KEY, MemberId int NOT NULL, FamilyId int NOT NULL, IsHead bit NOT NULL);

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @DioceseId IS NULL OR NOT EXISTS (SELECT 1 FROM Parish.ImportBatch WITH (UPDLOCK, HOLDLOCK) WHERE Id = @BatchId AND ParishId = @ParishId AND Kind = @Kind)
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result, 0 AS ImportedFamilies, 0 AS ImportedMembers, 0 AS SkippedFamilies, 0 AS SkippedMembers;
                RETURN;
            END

            -- Saves made since the upload: a code or an e-mail taken in the meantime skips the row and, with it, its whole family.
            UPDATE f
            SET f.ErrorFlags = f.ErrorFlags
                               | CASE WHEN @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Family AS x WHERE x.ParishId = @ParishId AND x.Code = f.Code AND x.IsDeleted = 0) THEN 32 ELSE 0 END
                               | CASE WHEN EXISTS (SELECT 1 FROM Parish.Family AS x WHERE x.Email = f.Email AND x.IsDeleted = 0) THEN 4096 ELSE 0 END
            FROM Parish.FamilyImportFamily AS f WITH (UPDLOCK)
            WHERE f.BatchId = @BatchId AND f.ErrorFlags = 0;

            UPDATE m
            SET m.ErrorFlags = m.ErrorFlags
                               | CASE WHEN @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Member AS x WHERE x.ParishId = @ParishId AND x.Code = m.Code AND x.IsDeleted = 0) THEN 16 ELSE 0 END
                               | CASE WHEN m.HasPortalAccess = 1 AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Email = m.LoginEmail AND u.IsDeleted = 0) THEN 67108864 ELSE 0 END
            FROM Parish.FamilyImportMember AS m WITH (UPDLOCK)
            WHERE m.BatchId = @BatchId AND m.ErrorFlags = 0;

            UPDATE f SET f.ErrorFlags = f.ErrorFlags | @MemberHasError
            FROM Parish.FamilyImportFamily AS f
            WHERE f.BatchId = @BatchId AND f.ErrorFlags = 0
              AND EXISTS (SELECT 1 FROM Parish.FamilyImportMember AS m WHERE m.BatchId = @BatchId AND m.FamilyRowNo = f.RowNo AND m.ErrorFlags <> 0);

            UPDATE m SET m.ErrorFlags = m.ErrorFlags | @FamilyHasError
            FROM Parish.FamilyImportMember AS m
                 INNER JOIN Parish.FamilyImportFamily AS f ON f.BatchId = m.BatchId AND f.RowNo = m.FamilyRowNo
            WHERE m.BatchId = @BatchId AND m.ErrorFlags = 0 AND f.ErrorFlags <> 0;

            SELECT @TotalFamilies = COUNT(1), @ValidFamilies = ISNULL(SUM(CASE WHEN ErrorFlags = 0 THEN 1 ELSE 0 END), 0) FROM Parish.FamilyImportFamily WHERE BatchId = @BatchId;
            SELECT @TotalMembers = COUNT(1), @ValidMembers = ISNULL(SUM(CASE WHEN ErrorFlags = 0 THEN 1 ELSE 0 END), 0) FROM Parish.FamilyImportMember WHERE BatchId = @BatchId;

            IF @ValidFamilies = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result, 0 AS ImportedFamilies, 0 AS ImportedMembers, @TotalFamilies AS SkippedFamilies, @TotalMembers AS SkippedMembers;
                RETURN;
            END

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @LastFamily = LastNumber = LastNumber + @ValidFamilies
                WHERE ParishId = @ParishId AND CodeKind = @FamilyKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @LastFamily = @ValidFamilies;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @FamilyKind, @LastFamily);
                END

                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @LastMember = LastNumber = LastNumber + @ValidMembers
                WHERE ParishId = @ParishId AND CodeKind = @MemberKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @LastMember = @ValidMembers;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @MemberKind, @LastMember);
                END
            END

            MERGE Parish.Family AS target
            USING (SELECT f.RowNo, f.Name, f.HomePhone, f.Email, f.MissionParishId, f.AddressLine1, f.AddressLine2, f.City, f.StateId, f.ZipCode, f.CountryId,
                          CASE WHEN @IsAutoCode = 1 THEN ISNULL(@FamilyPrefix, N'') + CAST(@LastFamily - @ValidFamilies + ROW_NUMBER() OVER (ORDER BY f.RowNo) AS nvarchar(10)) ELSE f.Code END AS Code
                   FROM Parish.FamilyImportFamily AS f
                   WHERE f.BatchId = @BatchId AND f.ErrorFlags = 0) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (ParishId, MissionParishId, Code, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical, IsActive, CreatedBy)
                VALUES (@ParishId, source.MissionParishId, source.Code, source.Name, source.HomePhone, source.Email, source.AddressLine1, source.AddressLine2, source.City,
                        source.StateId, source.ZipCode, source.CountryId, 1, 1, @UserId)
            OUTPUT source.RowNo, inserted.Id INTO @FamilyMap (RowNo, FamilyId);

            MERGE dbo.UserDetails AS target
            USING (SELECT m.RowNo, m.LoginEmail, m.PasswordEncrypted, m.FirstName, m.LastName, m.GenderValue
                   FROM Parish.FamilyImportMember AS m
                   WHERE m.BatchId = @BatchId AND m.ErrorFlags = 0 AND m.HasPortalAccess = 1) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasParishPortalAccess, Gender, CreatedBy)
                VALUES (@DioceseId, @ParishId, source.LoginEmail, source.PasswordEncrypted, source.FirstName, source.LastName, @MemberRoleId, 1, 0, 0, 1, source.GenderValue, @UserId)
            OUTPUT source.RowNo, inserted.Id INTO @Logins (RowNo, UserId);

            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy)
            SELECT UserId, @MemberRoleId, @UserId FROM @Logins;

            MERGE Parish.Member AS target
            USING (SELECT m.RowNo, fm.FamilyId, l.UserId, m.IsHeadValue, m.PrefixId, m.FirstName, m.MiddleName, m.LastName, m.DateOfBirthValue, m.GenderValue, m.IsHispanicValue,
                          m.EthnicityId, m.RelationshipTypeId, m.Email, m.Mobile, m.BloodGroupId, m.MaritalStatusValue, m.HasPortalAccess,
                          CASE WHEN @IsAutoCode = 1 THEN ISNULL(@MemberPrefix, N'') + CAST(@LastMember - @ValidMembers + ROW_NUMBER() OVER (ORDER BY m.FamilyRowNo, m.RowNo) AS nvarchar(10)) ELSE m.Code END AS Code
                   FROM Parish.FamilyImportMember AS m
                        INNER JOIN @FamilyMap AS fm ON fm.RowNo = m.FamilyRowNo
                        LEFT JOIN @Logins AS l ON l.RowNo = m.RowNo
                   WHERE m.BatchId = @BatchId AND m.ErrorFlags = 0) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (ParishId, FamilyId, UserId, Code, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, Gender, IsHispanic, EthnicityId, RelationshipTypeId, Email, Mobile,
                        BloodGroupId, MaritalStatus, HasPortalAccess, IsActive, CreatedBy)
                VALUES (@ParishId, source.FamilyId, source.UserId, source.Code, source.PrefixId, source.FirstName, source.MiddleName, source.LastName, source.DateOfBirthValue,
                        source.GenderValue, source.IsHispanicValue, source.EthnicityId, source.RelationshipTypeId, source.Email, source.Mobile, source.BloodGroupId,
                        source.MaritalStatusValue, source.HasPortalAccess, 1, @UserId)
            OUTPUT source.RowNo, inserted.Id, source.FamilyId, source.IsHeadValue INTO @Saved (RowNo, MemberId, FamilyId, IsHead);

            INSERT INTO Parish.MemberSacrament (MemberId, UpdatedBy)
            SELECT MemberId, @UserId FROM @Saved;

            UPDATE f
            SET f.HeadMemberId = h.MemberId
            FROM Parish.Family AS f
                 INNER JOIN (SELECT FamilyId, MemberId, ROW_NUMBER() OVER (PARTITION BY FamilyId ORDER BY IsHead DESC, RowNo) AS Position FROM @Saved) AS h
                         ON h.FamilyId = f.Id AND h.Position = 1;

            DELETE FROM Parish.ImportBatch WHERE Id = @BatchId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @ValidFamilies AS ImportedFamilies, @ValidMembers AS ImportedMembers, @TotalFamilies - @ValidFamilies AS SkippedFamilies,
                   @TotalMembers - @ValidMembers AS SkippedMembers;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DELETE FROM Parish.ImportBatch WHERE ParishId = @ParishId AND Kind = @Kind;
        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT b.Id AS BatchId, b.FileName, b.CreatedAt AS UploadedAt, CONCAT_WS(N' ', u.FirstName, u.LastName) AS UploadedBy, ISNULL(@IsAutoCode, 1) AS IsAutoCode,
               (SELECT COUNT(1) FROM Parish.FamilyImportFamily AS f WHERE f.BatchId = b.Id) AS TotalFamilies,
               (SELECT COUNT(1) FROM Parish.FamilyImportFamily AS f WHERE f.BatchId = b.Id AND f.HasError = 1) AS FamilyErrorRows,
               (SELECT COUNT(1) FROM Parish.FamilyImportMember AS m WHERE m.BatchId = b.Id) AS TotalMembers,
               (SELECT COUNT(1) FROM Parish.FamilyImportMember AS m WHERE m.BatchId = b.Id AND m.HasError = 1) AS MemberErrorRows
        FROM Parish.ImportBatch AS b
             LEFT JOIN dbo.UserDetails AS u ON u.Id = b.CreatedBy
        WHERE b.ParishId = @ParishId AND b.Kind = @Kind;
        RETURN;
    END

    IF @ActionId = 5 OR @ActionId = 7
    BEGIN
        DECLARE @PendingId int = (SELECT Id FROM Parish.ImportBatch WHERE ParishId = @ParishId AND Kind = @Kind);

        IF @ActionId = 5
        BEGIN
            SELECT f.RowNo, f.FamilyRef, f.Code, f.Name, f.HomePhone, f.Email, f.MissionParish, f.AddressLine1, f.AddressLine2, f.City, f.State, f.ZipCode, f.Country, f.ErrorFlags
            FROM Parish.FamilyImportFamily AS f
            WHERE f.BatchId = @PendingId
              AND (@HasErrors IS NULL OR f.HasError = @HasErrors)
              AND (@SearchPattern IS NULL OR CAST(f.RowNo AS nvarchar(20)) LIKE @SearchPattern OR f.FamilyRef LIKE @SearchPattern OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR f.HomePhone LIKE @SearchPattern OR f.Email LIKE @SearchPattern
                   OR CONCAT_WS(N', ', NULLIF(f.City, N''), NULLIF(f.State, N''), NULLIF(f.Country, N'')) LIKE @SearchPattern)
            ORDER BY CASE WHEN @SortDescending = 1 THEN f.RowNo END DESC, f.RowNo
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount
            FROM Parish.FamilyImportFamily AS f
            WHERE f.BatchId = @PendingId
              AND (@HasErrors IS NULL OR f.HasError = @HasErrors)
              AND (@SearchPattern IS NULL OR CAST(f.RowNo AS nvarchar(20)) LIKE @SearchPattern OR f.FamilyRef LIKE @SearchPattern OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR f.HomePhone LIKE @SearchPattern OR f.Email LIKE @SearchPattern
                   OR CONCAT_WS(N', ', NULLIF(f.City, N''), NULLIF(f.State, N''), NULLIF(f.Country, N'')) LIKE @SearchPattern)
            OPTION (RECOMPILE);
            RETURN;
        END

        SELECT m.RowNo, m.FamilyRef, m.Code, m.IsHead, m.Prefix, m.FirstName, m.MiddleName, m.LastName, m.DateOfBirth, m.Gender, m.Hispanic, m.Ethnicity, m.Relationship,
               m.Email, m.Mobile, m.BloodGroup, m.MaritalStatus, m.SignInAccess, m.LoginEmail, m.ErrorFlags
        FROM Parish.FamilyImportMember AS m
        WHERE m.BatchId = @PendingId
          AND (@HasErrors IS NULL OR m.HasError = @HasErrors)
          AND (@SearchPattern IS NULL OR CAST(m.RowNo AS nvarchar(20)) LIKE @SearchPattern OR m.FamilyRef LIKE @SearchPattern OR m.Code LIKE @SearchPattern OR m.LastName + N', ' + m.FirstName LIKE @SearchPattern OR m.FirstName LIKE @SearchPattern OR m.LastName LIKE @SearchPattern OR m.IsHead LIKE @SearchPattern OR m.DateOfBirth LIKE @SearchPattern
                   OR m.Relationship LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR m.LoginEmail LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortDescending = 1 THEN m.RowNo END DESC, m.RowNo
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.FamilyImportMember AS m
        WHERE m.BatchId = @PendingId
          AND (@HasErrors IS NULL OR m.HasError = @HasErrors)
          AND (@SearchPattern IS NULL OR CAST(m.RowNo AS nvarchar(20)) LIKE @SearchPattern OR m.FamilyRef LIKE @SearchPattern OR m.Code LIKE @SearchPattern OR m.LastName + N', ' + m.FirstName LIKE @SearchPattern OR m.FirstName LIKE @SearchPattern OR m.LastName LIKE @SearchPattern OR m.IsHead LIKE @SearchPattern OR m.DateOfBirth LIKE @SearchPattern
                   OR m.Relationship LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR m.LoginEmail LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT Id, Name FROM dbo.Prefix WHERE IsActive = 1 ORDER BY Name;
        SELECT Id, Name FROM dbo.BloodGroup WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM dbo.Parish WHERE MainParishId = @ParishId AND IsDeleted = 0 ORDER BY Name;
        SELECT Id, Name FROM dbo.Country WHERE IsActive = 1 ORDER BY Name;
        SELECT s.Id, s.Name FROM dbo.State AS s INNER JOIN dbo.Country AS c ON c.Id = s.CountryId AND c.IsActive = 1 WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
        SELECT Id, Name FROM dbo.Ethnicity WHERE IsActive = 1 ORDER BY Name;
        SELECT Id, Name FROM Parish.RelationshipType WHERE IsActive = 1 ORDER BY Name;
        SELECT ISNULL(@IsAutoCode, 1) AS IsAutoCode;
        RETURN;
    END
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_StaffImport_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int                       = NULL,
    @BatchId        int                       = NULL,
    @FileName       nvarchar(255)             = NULL,
    @Rows           Parish.StaffImportRowType READONLY,
    @HasErrors      bit                       = NULL,
    @PageNumber     int                       = 1,
    @PageSize       int                       = 10,
    @Search         nvarchar(100)             = NULL,
    @SortBy         nvarchar(50)              = NULL,
    @SortDescending bit                       = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Kind tinyint = 1, @StaffRoleId int = 7, @StaffKind tinyint = 3, @UnitedStatesId int = 1;
    DECLARE @DioceseId int, @IsAutoCode bit, @StaffPrefix nvarchar(30), @Today date = CAST(DATEADD(HOUR, 14, SYSUTCDATETIME()) AS date);

    SELECT @DioceseId = p.DioceseId, @IsAutoCode = ISNULL(ps.IsAutomaticCode, 1), @StaffPrefix = ps.StaffCodePrefix
    FROM dbo.Parish AS p
         LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
    WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

    IF @ActionId = 1
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS BatchId;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            -- One pending upload per parish and kind: the key-range lock makes a second upload of the same parish wait.
            DELETE b
            FROM Parish.ImportBatch AS b WITH (UPDLOCK, HOLDLOCK)
            WHERE b.ParishId = @ParishId AND b.Kind = @Kind;

            INSERT INTO Parish.ImportBatch (ParishId, Kind, FileName, CreatedBy) VALUES (@ParishId, @Kind, @FileName, @UserId);
            SET @BatchId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Parish.StaffImportRow (BatchId, RowNo, Code, Prefix, FirstName, MiddleName, LastName, Gender, DateOfBirth, BloodGroup, MissionParish, Mobile, Email,
                                               AddressLine1, AddressLine2, City, State, ZipCode, Country, LoginEmail, PrefixId, GenderValue, DateOfBirthValue,
                                               BloodGroupId, MissionParishId, StateId, CountryId, PasswordEncrypted, ErrorFlags)
            SELECT @BatchId, r.RowNo, LEFT(r.Code, 20), LEFT(r.Prefix, 100), LEFT(r.FirstName, 100), LEFT(r.MiddleName, 100), LEFT(r.LastName, 100), LEFT(r.Gender, 20),
                   LEFT(r.DateOfBirth, 20), LEFT(r.BloodGroup, 40), LEFT(r.MissionParish, 250), LEFT(r.Mobile, 20), LEFT(r.Email, 255), LEFT(r.AddressLine1, 150),
                   LEFT(r.AddressLine2, 150), LEFT(r.City, 50), LEFT(r.State, 120), LEFT(r.ZipCode, 20), LEFT(r.Country, 120), LEFT(r.LoginEmail, 255),
                   px.Id, g.Value, d.Value, bg.Id, mp.Id, st.Id, co.Id,
                   CASE WHEN pw.IsValid = 1 THEN dbo.fn_PasswordEncrypt(CAST(r.Password AS nvarchar(40))) END,
                   CAST(0 AS bigint)
                   + CASE WHEN @IsAutoCode = 0 AND r.Code IS NULL THEN 1 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND LEN(r.Code) > 20 THEN 2 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Staff AS s WHERE s.ParishId = @ParishId AND s.Code = r.Code AND s.IsDeleted = 0) THEN 4 ELSE 0 END
                   + CASE WHEN r.FirstName IS NULL THEN 8 ELSE 0 END
                   + CASE WHEN r.LastName IS NULL THEN 16 ELSE 0 END
                   + CASE WHEN LEN(r.FirstName) > 100 OR LEN(r.MiddleName) > 100 OR LEN(r.LastName) > 100 THEN 32 ELSE 0 END
                   + CASE WHEN r.Prefix IS NOT NULL AND px.Id IS NULL THEN 64 ELSE 0 END
                   + CASE WHEN g.Value IS NULL THEN 128 ELSE 0 END
                   + CASE WHEN r.DateOfBirth IS NULL THEN 256 WHEN d.Value IS NULL THEN 512 WHEN d.Value > @Today THEN 1024 ELSE 0 END
                   + CASE WHEN r.BloodGroup IS NULL THEN 2048 WHEN bg.Id IS NULL THEN 4096 ELSE 0 END
                   + CASE WHEN r.MissionParish IS NOT NULL AND mp.Id IS NULL THEN 8192 ELSE 0 END
                   + CASE WHEN r.Mobile IS NULL THEN 16384 WHEN ph.IsValid = 0 THEN 32768 ELSE 0 END
                   + CASE WHEN r.Email IS NOT NULL AND (LEN(r.Email) > 255 OR r.Email NOT LIKE N'_%@%_' OR r.Email LIKE N'%@%@%') THEN 65536 ELSE 0 END
                   + CASE WHEN r.AddressLine1 IS NULL THEN 131072 ELSE 0 END
                   + CASE WHEN LEN(r.AddressLine1) > 150 OR LEN(r.AddressLine2) > 150 THEN 262144 ELSE 0 END
                   + CASE WHEN r.City IS NULL THEN 524288 WHEN LEN(r.City) > 50 THEN 1048576 ELSE 0 END
                   + CASE WHEN r.Country IS NULL THEN 2097152 WHEN co.Id IS NULL THEN 4194304 ELSE 0 END
                   + CASE WHEN co.Id IS NULL THEN 0 WHEN r.State IS NULL AND co.HasStates = 1 THEN 8388608 WHEN r.State IS NOT NULL AND st.Id IS NULL THEN 16777216 ELSE 0 END
                   + CASE WHEN r.ZipCode IS NULL THEN 33554432 WHEN LEN(r.ZipCode) > 20 THEN 67108864
                          WHEN co.Id = @UnitedStatesId AND r.ZipCode NOT LIKE N'[0-9][0-9][0-9][0-9][0-9]' AND r.ZipCode NOT LIKE N'[0-9][0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9]' THEN 134217728 ELSE 0 END
                   + CASE WHEN r.LoginEmail IS NULL THEN 268435456
                          WHEN LEN(r.LoginEmail) > 255 OR r.LoginEmail NOT LIKE N'_%@%_' OR r.LoginEmail LIKE N'%@%@%' THEN 536870912
                          WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Email = r.LoginEmail AND u.IsDeleted = 0) THEN 1073741824 ELSE 0 END
                   + CASE WHEN r.Password IS NULL THEN CAST(2147483648 AS bigint) WHEN pw.IsValid = 0 THEN CAST(4294967296 AS bigint) ELSE 0 END
            FROM @Rows AS r
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.Prefix AS x WHERE x.Name = r.Prefix AND x.IsActive = 1 ORDER BY x.Id) AS px
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.BloodGroup AS x WHERE (x.Name = r.BloodGroup OR x.Code = r.BloodGroup) AND x.IsActive = 1 ORDER BY x.Id) AS bg
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.Parish AS x WHERE x.MainParishId = @ParishId AND x.IsDeleted = 0 AND x.Name = r.MissionParish ORDER BY x.Id) AS mp
                 OUTER APPLY (SELECT TOP (1) x.Id, CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS y WHERE y.CountryId = x.Id AND y.IsActive = 1) THEN 1 ELSE 0 END AS HasStates
                              FROM dbo.Country AS x WHERE x.Name = r.Country AND x.IsActive = 1 ORDER BY x.Id) AS co
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.State AS x WHERE x.CountryId = co.Id AND (x.Name = r.State OR x.Code = r.State) AND x.IsActive = 1 ORDER BY x.Id) AS st
                 CROSS APPLY (SELECT CAST(CASE r.Gender WHEN N'Male' THEN 0 WHEN N'Female' THEN 1 END AS tinyint) AS Value) AS g
                 CROSS APPLY (SELECT CASE WHEN r.DateOfBirth LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, r.DateOfBirth, 23) END AS Value) AS d
                 CROSS APPLY (SELECT CASE WHEN LEN(r.Mobile) <= 20 AND r.Mobile NOT LIKE N'%[^0-9+(). -]%'
                                           AND DATALENGTH(TRANSLATE(r.Mobile, N'0123456789', N'##########')) - DATALENGTH(REPLACE(TRANSLATE(r.Mobile, N'0123456789', N'##########'), N'#', N'')) >= 20
                                          THEN 1 ELSE 0 END AS IsValid) AS ph
                 CROSS APPLY (SELECT CASE WHEN DATALENGTH(r.Password) BETWEEN 16 AND 80
                                           AND r.Password COLLATE Latin1_General_BIN LIKE N'%[A-Z]%' AND r.Password COLLATE Latin1_General_BIN LIKE N'%[a-z]%'
                                           AND r.Password COLLATE Latin1_General_BIN LIKE N'%[0-9]%' AND r.Password COLLATE Latin1_General_BIN LIKE N'%[^A-Za-z0-9]%'
                                          THEN 1 ELSE 0 END AS IsValid) AS pw;

            -- A code or a sign-in e-mail typed on two rows of the file.
            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY Code) AS Uses FROM Parish.StaffImportRow WHERE BatchId = @BatchId AND Code IS NOT NULL AND @IsAutoCode = 0)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 4 WHERE Uses > 1;

            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY LoginEmail) AS Uses FROM Parish.StaffImportRow WHERE BatchId = @BatchId AND LoginEmail IS NOT NULL)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 1073741824 WHERE Uses > 1;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SET @ActionId = 4;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @Total int, @Valid int, @LastNumber int;
        DECLARE @Logins TABLE (RowNo int NOT NULL PRIMARY KEY, UserId int NOT NULL);

        BEGIN TRY
            BEGIN TRANSACTION;

            -- The pending upload, locked: a new upload of the parish waits until this confirm ends.
            IF @DioceseId IS NULL OR NOT EXISTS (SELECT 1 FROM Parish.ImportBatch WITH (UPDLOCK, HOLDLOCK) WHERE Id = @BatchId AND ParishId = @ParishId AND Kind = @Kind)
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result, 0 AS Imported, 0 AS Skipped;
                RETURN;
            END

            -- Saves made since the upload: a code or a sign-in e-mail taken in the meantime skips the row.
            UPDATE r
            SET r.ErrorFlags = r.ErrorFlags
                               | CASE WHEN @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Staff AS s WHERE s.ParishId = @ParishId AND s.Code = r.Code AND s.IsDeleted = 0) THEN 4 ELSE 0 END
                               | CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Email = r.LoginEmail AND u.IsDeleted = 0) THEN 1073741824 ELSE 0 END
            FROM Parish.StaffImportRow AS r WITH (UPDLOCK)
            WHERE r.BatchId = @BatchId AND r.ErrorFlags = 0;

            SELECT @Total = COUNT(1), @Valid = ISNULL(SUM(CASE WHEN ErrorFlags = 0 THEN 1 ELSE 0 END), 0) FROM Parish.StaffImportRow WHERE BatchId = @BatchId;

            IF @Valid = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result, 0 AS Imported, @Total AS Skipped;
                RETURN;
            END

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @LastNumber = LastNumber = LastNumber + @Valid
                WHERE ParishId = @ParishId AND CodeKind = @StaffKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @LastNumber = @Valid;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @StaffKind, @LastNumber);
                END
            END

            MERGE dbo.UserDetails AS target
            USING (SELECT RowNo, LoginEmail, PasswordEncrypted, FirstName, LastName, GenderValue FROM Parish.StaffImportRow WHERE BatchId = @BatchId AND ErrorFlags = 0) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasParishPortalAccess, Gender, CreatedBy)
                VALUES (@DioceseId, @ParishId, source.LoginEmail, source.PasswordEncrypted, source.FirstName, source.LastName, @StaffRoleId, 1, 0, 0, 1, source.GenderValue, @UserId)
            OUTPUT source.RowNo, inserted.Id INTO @Logins (RowNo, UserId);

            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy)
            SELECT UserId, @StaffRoleId, @UserId FROM @Logins;

            INSERT INTO Parish.UserProfile (UserId, Mobile, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingCountryId, MailingZipCode, IsPhysicalSameAsMailing,
                                            PhysicalAddressLine1, PhysicalAddressLine2, PhysicalCity, PhysicalStateId, PhysicalCountryId, PhysicalZipCode, CreatedBy)
            SELECT l.UserId, r.Mobile, r.AddressLine1, r.AddressLine2, r.City, r.StateId, r.CountryId, r.ZipCode, 1,
                   r.AddressLine1, r.AddressLine2, r.City, r.StateId, r.CountryId, r.ZipCode, @UserId
            FROM @Logins AS l
                 INNER JOIN Parish.StaffImportRow AS r ON r.BatchId = @BatchId AND r.RowNo = l.RowNo;

            INSERT INTO Parish.Staff (UserId, ParishId, Code, PrefixId, MiddleName, DateOfBirth, BloodGroupId, MissionParishId, ContactEmail, CreatedBy)
            SELECT l.UserId, @ParishId,
                   CASE WHEN @IsAutoCode = 1 THEN ISNULL(@StaffPrefix, N'') + CAST(@LastNumber - @Valid + ROW_NUMBER() OVER (ORDER BY l.RowNo) AS nvarchar(10)) ELSE r.Code END,
                   r.PrefixId, r.MiddleName, r.DateOfBirthValue, r.BloodGroupId, r.MissionParishId, r.Email, @UserId
            FROM @Logins AS l
                 INNER JOIN Parish.StaffImportRow AS r ON r.BatchId = @BatchId AND r.RowNo = l.RowNo;

            DELETE FROM Parish.ImportBatch WHERE Id = @BatchId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Valid AS Imported, @Total - @Valid AS Skipped;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DELETE FROM Parish.ImportBatch WHERE ParishId = @ParishId AND Kind = @Kind;
        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT b.Id AS BatchId, b.FileName, b.CreatedAt AS UploadedAt, CONCAT_WS(N' ', u.FirstName, u.LastName) AS UploadedBy, ISNULL(@IsAutoCode, 1) AS IsAutoCode,
               (SELECT COUNT(1) FROM Parish.StaffImportRow AS r WHERE r.BatchId = b.Id) AS TotalRows,
               (SELECT COUNT(1) FROM Parish.StaffImportRow AS r WHERE r.BatchId = b.Id AND r.HasError = 1) AS ErrorRows
        FROM Parish.ImportBatch AS b
             LEFT JOIN dbo.UserDetails AS u ON u.Id = b.CreatedBy
        WHERE b.ParishId = @ParishId AND b.Kind = @Kind;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @PendingId int = (SELECT Id FROM Parish.ImportBatch WHERE ParishId = @ParishId AND Kind = @Kind);

        SELECT r.RowNo, r.Code, r.Prefix, r.FirstName, r.MiddleName, r.LastName, r.Gender, r.DateOfBirth, r.BloodGroup, r.MissionParish, r.Mobile, r.Email,
               r.AddressLine1, r.AddressLine2, r.City, r.State, r.ZipCode, r.Country, r.LoginEmail, r.ErrorFlags
        FROM Parish.StaffImportRow AS r
        WHERE r.BatchId = @PendingId
          AND (@HasErrors IS NULL OR r.HasError = @HasErrors)
          AND (@SearchPattern IS NULL OR CAST(r.RowNo AS nvarchar(20)) LIKE @SearchPattern OR r.Code LIKE @SearchPattern OR r.LastName + N', ' + r.FirstName LIKE @SearchPattern OR r.FirstName LIKE @SearchPattern OR r.LastName LIKE @SearchPattern OR r.Gender LIKE @SearchPattern OR r.DateOfBirth LIKE @SearchPattern OR r.Mobile LIKE @SearchPattern OR r.LoginEmail LIKE @SearchPattern
                   OR CONCAT_WS(N', ', NULLIF(r.City, N''), NULLIF(r.State, N''), NULLIF(r.Country, N'')) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortDescending = 1 THEN r.RowNo END DESC, r.RowNo
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StaffImportRow AS r
        WHERE r.BatchId = @PendingId
          AND (@HasErrors IS NULL OR r.HasError = @HasErrors)
          AND (@SearchPattern IS NULL OR CAST(r.RowNo AS nvarchar(20)) LIKE @SearchPattern OR r.Code LIKE @SearchPattern OR r.LastName + N', ' + r.FirstName LIKE @SearchPattern OR r.FirstName LIKE @SearchPattern OR r.LastName LIKE @SearchPattern OR r.Gender LIKE @SearchPattern OR r.DateOfBirth LIKE @SearchPattern OR r.Mobile LIKE @SearchPattern OR r.LoginEmail LIKE @SearchPattern
                   OR CONCAT_WS(N', ', NULLIF(r.City, N''), NULLIF(r.State, N''), NULLIF(r.Country, N'')) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT Id, Name FROM dbo.Prefix WHERE IsActive = 1 ORDER BY Name;
        SELECT Id, Name FROM dbo.BloodGroup WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM dbo.Parish WHERE MainParishId = @ParishId AND IsDeleted = 0 ORDER BY Name;
        SELECT Id, Name FROM dbo.Country WHERE IsActive = 1 ORDER BY Name;
        SELECT s.Id, s.Name FROM dbo.State AS s INNER JOIN dbo.Country AS c ON c.Id = s.CountryId AND c.IsActive = 1 WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
        SELECT ISNULL(@IsAutoCode, 1) AS IsAutoCode;
        RETURN;
    END
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_SacramentImport_Manage
    @ActionId       int,
    @Kind           tinyint,
    @ParishId       int,
    @UserId         int                            = NULL,
    @BatchId        int                            = NULL,
    @FileName       nvarchar(255)                  = NULL,
    @Rows           Parish.SacramentImportRowType READONLY,
    @HasErrors      bit                            = NULL,
    @PageNumber     int                            = 1,
    @PageSize       int                            = 10,
    @Search         nvarchar(100)                  = NULL,
    @SortBy         nvarchar(50)                   = NULL,
    @SortDescending bit                            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    IF @Kind NOT BETWEEN 3 AND 6
        THROW 50001, N'Parish.usp_SacramentImport_Manage: unknown @Kind.', 1;

    DECLARE @Baptism tinyint = 3, @Eucharist tinyint = 4, @Confirmation tinyint = 5, @Matrimony tinyint = 6;
    -- The code counter kinds of the registers are the import kinds + 1 (Parish.CodeCounter 4 baptism to 7 matrimony).
    DECLARE @CounterKind tinyint = @Kind + 1;
    DECLARE @DioceseId int, @IsAutoCode bit, @Prefix nvarchar(5), @Today date = CAST(DATEADD(HOUR, 14, SYSUTCDATETIME()) AS date);

    SELECT @DioceseId = p.DioceseId, @IsAutoCode = ISNULL(ps.IsAutomaticCode, 1),
           @Prefix = CASE @Kind WHEN @Baptism THEN ps.BaptismCodePrefix WHEN @Eucharist THEN ps.EucharistCodePrefix WHEN @Confirmation THEN ps.ConfirmationCodePrefix
                                ELSE ps.MatrimonyCodePrefix END
    FROM dbo.Parish AS p
         LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
    WHERE p.Id = @ParishId AND p.IsDeleted = 0;

    IF @ActionId = 1
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS BatchId;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            -- One pending upload per parish and kind: the key-range lock makes a second upload of the same parish wait.
            DELETE b
            FROM Parish.ImportBatch AS b WITH (UPDLOCK, HOLDLOCK)
            WHERE b.ParishId = @ParishId AND b.Kind = @Kind;

            INSERT INTO Parish.ImportBatch (ParishId, Kind, FileName, CreatedBy) VALUES (@ParishId, @Kind, @FileName, @UserId);
            SET @BatchId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Parish.SacramentImportRow (BatchId, RowNo, Code, MemberCode, FirstName, MiddleName, LastName, Gender, DateOfBirth, PlaceOfBirth, FatherName,
                                                   MotherName, ChristianName, SacramentDate, OtherDate, Place, MinisterName, FirstPerson, SecondPerson, SpouseMemberCode,
                                                   SpouseFirstName, SpouseMiddleName, SpouseLastName, SpouseDateOfBirth, SpouseFatherName, SpouseMotherName, BookNumber,
                                                   BookPage, EntryNumber, Notations, Remarks, MemberId, SpouseMemberId, GenderValue, DateOfBirthValue,
                                                   SpouseDateOfBirthValue, SacramentDateValue, OtherDateValue, ErrorFlags)
            SELECT @BatchId, r.RowNo, LEFT(r.Code, 20), LEFT(r.MemberCode, 20), LEFT(r.FirstName, 100), LEFT(r.MiddleName, 100), LEFT(r.LastName, 100), LEFT(r.Gender, 20),
                   LEFT(r.DateOfBirth, 20), LEFT(r.PlaceOfBirth, 150), LEFT(r.FatherName, 150), LEFT(r.MotherName, 150), LEFT(r.ChristianName, 100),
                   LEFT(r.SacramentDate, 20), LEFT(r.OtherDate, 20), LEFT(r.Place, 150), LEFT(r.MinisterName, 150), LEFT(r.FirstPerson, 150), LEFT(r.SecondPerson, 150),
                   LEFT(r.SpouseMemberCode, 20), LEFT(r.SpouseFirstName, 100), LEFT(r.SpouseMiddleName, 100), LEFT(r.SpouseLastName, 100), LEFT(r.SpouseDateOfBirth, 20),
                   LEFT(r.SpouseFatherName, 150), LEFT(r.SpouseMotherName, 150), LEFT(r.BookNumber, 20), LEFT(r.BookPage, 20), LEFT(r.EntryNumber, 20),
                   LEFT(r.Notations, 1000), LEFT(r.Remarks, 500), m.Id, sm.Id, g.Value, db.Value, sdb.Value, sd.Value, od.Value,
                   CAST(0 AS bigint)
                   + CASE WHEN @IsAutoCode = 0 AND r.Code IS NULL THEN 1 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND LEN(r.Code) > 20 THEN 2 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND r.Code IS NOT NULL AND CASE @Kind
                              WHEN @Baptism THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Eucharist THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Eucharist AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Confirmation THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Confirmation AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              ELSE CASE WHEN EXISTS (SELECT 1 FROM Parish.Matrimony AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END END = 1 THEN 4 ELSE 0 END
                   + CASE WHEN r.MemberCode IS NOT NULL AND m.Id IS NULL THEN 8 ELSE 0 END
                   + CASE WHEN m.Id IS NOT NULL AND CASE @Kind
                              WHEN @Baptism THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.MemberId = m.Id AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Eucharist THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Eucharist AS x WHERE x.MemberId = m.Id AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Confirmation THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Confirmation AS x WHERE x.MemberId = m.Id AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              ELSE CASE WHEN EXISTS (SELECT 1 FROM Parish.Matrimony AS x WHERE x.IsDeleted = 0 AND x.MarriageDate = sd.Value
                                                                AND (x.GroomMemberId IN (m.Id, sm.Id) OR x.BrideMemberId IN (m.Id, sm.Id))) THEN 1 ELSE 0 END END = 1 THEN 16 ELSE 0 END
                   + CASE WHEN @Kind <> @Baptism
                           AND ((m.Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.MemberId = m.Id AND x.IsDeleted = 0)
                                                  AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament AS x WHERE x.MemberId = m.Id AND x.BaptismDate IS NOT NULL))
                                OR (@Kind = @Matrimony AND sm.Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.MemberId = sm.Id AND x.IsDeleted = 0)
                                                                            AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament AS x WHERE x.MemberId = sm.Id AND x.BaptismDate IS NOT NULL)))
                          THEN 32 ELSE 0 END
                   + CASE WHEN r.FirstName IS NULL THEN 64 ELSE 0 END
                   + CASE WHEN r.LastName IS NULL THEN 128 ELSE 0 END
                   + CASE WHEN LEN(r.FirstName) > 100 OR LEN(r.MiddleName) > 100 OR LEN(r.LastName) > 100
                               OR (@Kind = @Matrimony AND (LEN(r.SpouseFirstName) > 100 OR LEN(r.SpouseMiddleName) > 100 OR LEN(r.SpouseLastName) > 100)) THEN 256 ELSE 0 END
                   + CASE WHEN @Kind = @Baptism AND g.Value IS NULL THEN 512 ELSE 0 END
                   + CASE WHEN (@Kind IN (@Baptism, @Matrimony) AND r.DateOfBirth IS NOT NULL AND (db.Value IS NULL OR db.Value > @Today))
                               OR (@Kind = @Matrimony AND r.SpouseDateOfBirth IS NOT NULL AND (sdb.Value IS NULL OR sdb.Value > @Today)) THEN 1024 ELSE 0 END
                   + CASE WHEN r.SacramentDate IS NULL THEN 2048 WHEN sd.Value IS NULL THEN 4096 WHEN sd.Value > @Today THEN 8192 ELSE 0 END
                   + CASE WHEN @Kind = @Eucharist AND r.OtherDate IS NOT NULL AND (od.Value IS NULL OR (sd.Value IS NOT NULL AND od.Value > sd.Value)) THEN 16384 ELSE 0 END
                   + CASE WHEN @Kind = @Baptism AND (r.FatherName IS NULL OR r.MotherName IS NULL) THEN 32768 ELSE 0 END
                   + CASE WHEN @Kind = @Baptism AND r.ChristianName IS NULL THEN 65536 ELSE 0 END
                   + CASE WHEN @Kind = @Baptism AND r.FirstPerson IS NULL AND r.SecondPerson IS NULL THEN 131072 ELSE 0 END
                   + CASE WHEN r.Place IS NULL THEN 262144 ELSE 0 END
                   + CASE WHEN r.MinisterName IS NULL THEN 524288 ELSE 0 END
                   + CASE WHEN LEN(r.Place) > 150 OR LEN(r.MinisterName) > 150 OR LEN(r.PlaceOfBirth) > 150 OR LEN(r.FatherName) > 150 OR LEN(r.MotherName) > 150
                               OR LEN(r.FirstPerson) > 150 OR LEN(r.SecondPerson) > 150 OR LEN(r.SpouseFatherName) > 150 OR LEN(r.SpouseMotherName) > 150
                               OR LEN(r.ChristianName) > 100 OR LEN(r.BookNumber) > 20 OR LEN(r.BookPage) > 20 OR LEN(r.EntryNumber) > 20 OR LEN(r.Notations) > 1000
                               OR LEN(r.Remarks) > 500 OR LEN(r.MemberCode) > 20 OR LEN(r.SpouseMemberCode) > 20 THEN 1048576 ELSE 0 END
                   + CASE WHEN @Kind = @Matrimony AND (r.FirstPerson IS NULL OR r.SecondPerson IS NULL) THEN 2097152 ELSE 0 END
                   + CASE WHEN @Kind = @Matrimony AND (r.SpouseFirstName IS NULL OR r.SpouseLastName IS NULL) THEN 4194304 ELSE 0 END
                   + CASE WHEN @Kind = @Matrimony AND r.SpouseMemberCode IS NOT NULL AND sm.Id IS NULL THEN 8388608 ELSE 0 END
                   + CASE WHEN @Kind = @Matrimony AND m.Id = sm.Id THEN 16777216 ELSE 0 END
                   + CASE WHEN @Kind = @Baptism AND db.Value > sd.Value THEN 33554432
                          WHEN @Kind = @Matrimony AND (db.Value >= sd.Value OR sdb.Value >= sd.Value) THEN 33554432 ELSE 0 END
            FROM @Rows AS r
                 OUTER APPLY (SELECT TOP (1) x.Id FROM Parish.Member AS x WHERE x.ParishId = @ParishId AND x.Code = r.MemberCode AND x.IsDeleted = 0 ORDER BY x.Id) AS m
                 OUTER APPLY (SELECT TOP (1) x.Id FROM Parish.Member AS x
                              WHERE @Kind = @Matrimony AND x.ParishId = @ParishId AND x.Code = r.SpouseMemberCode AND x.IsDeleted = 0 ORDER BY x.Id) AS sm
                 CROSS APPLY (SELECT CAST(CASE r.Gender WHEN N'Male' THEN 0 WHEN N'Female' THEN 1 END AS tinyint) AS Value) AS g
                 CROSS APPLY (SELECT CASE WHEN r.DateOfBirth LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, r.DateOfBirth, 23) END AS Value) AS db
                 CROSS APPLY (SELECT CASE WHEN r.SpouseDateOfBirth LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, r.SpouseDateOfBirth, 23) END AS Value) AS sdb
                 CROSS APPLY (SELECT CASE WHEN r.SacramentDate LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, r.SacramentDate, 23) END AS Value) AS sd
                 CROSS APPLY (SELECT CASE WHEN r.OtherDate LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, r.OtherDate, 23) END AS Value) AS od;

            -- A typed code on two rows of the file.
            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY Code) AS Uses FROM Parish.SacramentImportRow WHERE BatchId = @BatchId AND Code IS NOT NULL AND @IsAutoCode = 0)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 4 WHERE Uses > 1;

            -- A member on two rows of the file (matrimony: the same member on two rows of the same date, as groom or bride).
            WITH People AS (SELECT BatchId, RowNo, MemberId AS PersonId, SacramentDateValue FROM Parish.SacramentImportRow WHERE BatchId = @BatchId AND MemberId IS NOT NULL
                            UNION ALL
                            SELECT BatchId, RowNo, SpouseMemberId, SacramentDateValue FROM Parish.SacramentImportRow WHERE BatchId = @BatchId AND SpouseMemberId IS NOT NULL),
                 Twice AS (SELECT DISTINCT p.RowNo
                           FROM People AS p
                           WHERE EXISTS (SELECT 1 FROM People AS q
                                         WHERE q.PersonId = p.PersonId AND q.RowNo <> p.RowNo
                                           AND (@Kind <> @Matrimony OR q.SacramentDateValue = p.SacramentDateValue)))
            UPDATE r SET r.ErrorFlags = r.ErrorFlags | 16
            FROM Parish.SacramentImportRow AS r
                 INNER JOIN Twice AS t ON t.RowNo = r.RowNo
            WHERE r.BatchId = @BatchId;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SET @ActionId = 4;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @Total int, @Valid int, @LastNumber int;
        DECLARE @Codes TABLE (RowNo int NOT NULL PRIMARY KEY, Code nvarchar(20) NOT NULL);

        BEGIN TRY
            BEGIN TRANSACTION;

            -- The pending upload, locked: a new upload of the parish waits until this confirm ends.
            IF @DioceseId IS NULL OR NOT EXISTS (SELECT 1 FROM Parish.ImportBatch WITH (UPDLOCK, HOLDLOCK) WHERE Id = @BatchId AND ParishId = @ParishId AND Kind = @Kind)
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result, 0 AS Imported, 0 AS Skipped;
                RETURN;
            END

            -- Saves made since the upload: a code or a member taken in the meantime, or a baptism removed, skips the row.
            UPDATE r
            SET r.ErrorFlags = r.ErrorFlags
                   | CASE WHEN @IsAutoCode = 0 AND CASE @Kind
                              WHEN @Baptism THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Eucharist THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Eucharist AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Confirmation THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Confirmation AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              ELSE CASE WHEN EXISTS (SELECT 1 FROM Parish.Matrimony AS x WHERE x.ParishId = @ParishId AND x.Code = r.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END END = 1 THEN 4 ELSE 0 END
                   | CASE WHEN (r.MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member AS x WHERE x.Id = r.MemberId AND x.IsDeleted = 0))
                               OR (r.SpouseMemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member AS x WHERE x.Id = r.SpouseMemberId AND x.IsDeleted = 0)) THEN 8 ELSE 0 END
                   | CASE WHEN r.MemberId IS NOT NULL AND CASE @Kind
                              WHEN @Baptism THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.MemberId = r.MemberId AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Eucharist THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Eucharist AS x WHERE x.MemberId = r.MemberId AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              WHEN @Confirmation THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Confirmation AS x WHERE x.MemberId = r.MemberId AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                              ELSE CASE WHEN EXISTS (SELECT 1 FROM Parish.Matrimony AS x WHERE x.IsDeleted = 0 AND x.MarriageDate = r.SacramentDateValue
                                                                AND (x.GroomMemberId IN (r.MemberId, r.SpouseMemberId) OR x.BrideMemberId IN (r.MemberId, r.SpouseMemberId))) THEN 1 ELSE 0 END END = 1 THEN 16 ELSE 0 END
                   | CASE WHEN @Kind <> @Baptism
                           AND ((r.MemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.MemberId = r.MemberId AND x.IsDeleted = 0)
                                                       AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament AS x WHERE x.MemberId = r.MemberId AND x.BaptismDate IS NOT NULL))
                                OR (r.SpouseMemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.MemberId = r.SpouseMemberId AND x.IsDeleted = 0)
                                                             AND NOT EXISTS (SELECT 1 FROM Parish.MemberSacrament AS x WHERE x.MemberId = r.SpouseMemberId AND x.BaptismDate IS NOT NULL)))
                          THEN 32 ELSE 0 END
            FROM Parish.SacramentImportRow AS r WITH (UPDLOCK)
            WHERE r.BatchId = @BatchId AND r.ErrorFlags = 0;

            SELECT @Valid = COUNT(1) FROM Parish.SacramentImportRow WHERE BatchId = @BatchId AND ErrorFlags = 0;

            IF @Valid > 0 AND @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @LastNumber = LastNumber = LastNumber + @Valid
                WHERE ParishId = @ParishId AND CodeKind = @CounterKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @LastNumber = @Valid;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @CounterKind, @LastNumber);
                END

                INSERT INTO @Codes (RowNo, Code)
                SELECT RowNo, ISNULL(@Prefix, N'') + CAST(@LastNumber - @Valid + ROW_NUMBER() OVER (ORDER BY RowNo) AS nvarchar(10))
                FROM Parish.SacramentImportRow WHERE BatchId = @BatchId AND ErrorFlags = 0;

                -- A code typed while the parish used manual codes can hold a generated number: that row is skipped, the number stays used.
                UPDATE r SET r.ErrorFlags = r.ErrorFlags | 4
                FROM Parish.SacramentImportRow AS r
                     INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                WHERE r.BatchId = @BatchId
                  AND CASE @Kind
                          WHEN @Baptism THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Baptism AS x WHERE x.ParishId = @ParishId AND x.Code = c.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                          WHEN @Eucharist THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Eucharist AS x WHERE x.ParishId = @ParishId AND x.Code = c.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                          WHEN @Confirmation THEN CASE WHEN EXISTS (SELECT 1 FROM Parish.Confirmation AS x WHERE x.ParishId = @ParishId AND x.Code = c.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END
                          ELSE CASE WHEN EXISTS (SELECT 1 FROM Parish.Matrimony AS x WHERE x.ParishId = @ParishId AND x.Code = c.Code AND x.IsDeleted = 0) THEN 1 ELSE 0 END END = 1;
            END
            ELSE
                INSERT INTO @Codes (RowNo, Code) SELECT RowNo, Code FROM Parish.SacramentImportRow WHERE BatchId = @BatchId AND ErrorFlags = 0;

            SELECT @Total = COUNT(1), @Valid = ISNULL(SUM(CASE WHEN ErrorFlags = 0 THEN 1 ELSE 0 END), 0) FROM Parish.SacramentImportRow WHERE BatchId = @BatchId;

            IF @Valid = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result, 0 AS Imported, @Total AS Skipped;
                RETURN;
            END

            IF @Kind = @Baptism
                INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, MiddleName, LastName, Gender, DateOfBirth, PlaceOfBirth, FatherName, MotherName, BaptismName,
                                            BaptismDate, Place, MinisterName, GodfatherName, GodmotherName, BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
                SELECT @ParishId, c.Code, r.MemberId, r.FirstName, r.MiddleName, r.LastName, r.GenderValue, r.DateOfBirthValue, r.PlaceOfBirth, r.FatherName, r.MotherName,
                       r.ChristianName, r.SacramentDateValue, r.Place, r.MinisterName, r.FirstPerson, r.SecondPerson, r.BookNumber, r.BookPage, r.EntryNumber, r.Notations,
                       r.Remarks, @UserId
                FROM Parish.SacramentImportRow AS r INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                WHERE r.BatchId = @BatchId AND r.ErrorFlags = 0;
            ELSE IF @Kind = @Eucharist
                INSERT INTO Parish.Eucharist (ParishId, Code, MemberId, FirstName, MiddleName, LastName, FatherName, MotherName, EucharistDate, ReconciliationDate, Place,
                                              MinisterName, BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
                SELECT @ParishId, c.Code, r.MemberId, r.FirstName, r.MiddleName, r.LastName, r.FatherName, r.MotherName, r.SacramentDateValue, r.OtherDateValue, r.Place,
                       r.MinisterName, r.BookNumber, r.BookPage, r.EntryNumber, r.Notations, r.Remarks, @UserId
                FROM Parish.SacramentImportRow AS r INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                WHERE r.BatchId = @BatchId AND r.ErrorFlags = 0;
            ELSE IF @Kind = @Confirmation
                INSERT INTO Parish.Confirmation (ParishId, Code, MemberId, FirstName, MiddleName, LastName, FatherName, MotherName, ConfirmationName, ConfirmationDate,
                                                 SponsorName, Place, MinisterName, BookNumber, BookPage, EntryNumber, Notations, Remarks, CreatedBy)
                SELECT @ParishId, c.Code, r.MemberId, r.FirstName, r.MiddleName, r.LastName, r.FatherName, r.MotherName, r.ChristianName, r.SacramentDateValue,
                       r.FirstPerson, r.Place, r.MinisterName, r.BookNumber, r.BookPage, r.EntryNumber, r.Notations, r.Remarks, @UserId
                FROM Parish.SacramentImportRow AS r INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                WHERE r.BatchId = @BatchId AND r.ErrorFlags = 0;
            ELSE
                INSERT INTO Parish.Matrimony (ParishId, Code, GroomMemberId, GroomFirstName, GroomMiddleName, GroomLastName, GroomDateOfBirth, GroomFatherName,
                                              GroomMotherName, BrideMemberId, BrideFirstName, BrideMiddleName, BrideLastName, BrideDateOfBirth, BrideFatherName,
                                              BrideMotherName, MarriageDate, FirstWitnessName, SecondWitnessName, Place, MinisterName, BookNumber, BookPage, EntryNumber,
                                              Notations, Remarks, CreatedBy)
                SELECT @ParishId, c.Code, r.MemberId, r.FirstName, r.MiddleName, r.LastName, r.DateOfBirthValue, r.FatherName, r.MotherName, r.SpouseMemberId,
                       r.SpouseFirstName, r.SpouseMiddleName, r.SpouseLastName, r.SpouseDateOfBirthValue, r.SpouseFatherName, r.SpouseMotherName, r.SacramentDateValue,
                       r.FirstPerson, r.SecondPerson, r.Place, r.MinisterName, r.BookNumber, r.BookPage, r.EntryNumber, r.Notations, r.Remarks, @UserId
                FROM Parish.SacramentImportRow AS r INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                WHERE r.BatchId = @BatchId AND r.ErrorFlags = 0;

            DELETE FROM Parish.ImportBatch WHERE Id = @BatchId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Valid AS Imported, @Total - @Valid AS Skipped;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DELETE FROM Parish.ImportBatch WHERE ParishId = @ParishId AND Kind = @Kind;
        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT b.Id AS BatchId, b.FileName, b.CreatedAt AS UploadedAt, CONCAT_WS(N' ', u.FirstName, u.LastName) AS UploadedBy, ISNULL(@IsAutoCode, 1) AS IsAutoCode,
               (SELECT COUNT(1) FROM Parish.SacramentImportRow AS r WHERE r.BatchId = b.Id) AS TotalRows,
               (SELECT COUNT(1) FROM Parish.SacramentImportRow AS r WHERE r.BatchId = b.Id AND r.HasError = 1) AS ErrorRows
        FROM Parish.ImportBatch AS b
             LEFT JOIN dbo.UserDetails AS u ON u.Id = b.CreatedBy
        WHERE b.ParishId = @ParishId AND b.Kind = @Kind;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @PendingId int = (SELECT Id FROM Parish.ImportBatch WHERE ParishId = @ParishId AND Kind = @Kind);

        SELECT r.RowNo, r.Code, r.MemberCode, r.FirstName, r.MiddleName, r.LastName, r.SacramentDate, r.SpouseMemberCode, r.SpouseFirstName, r.SpouseLastName,
               r.Place, r.MinisterName, r.ErrorFlags
        FROM Parish.SacramentImportRow AS r
        WHERE r.BatchId = @PendingId
          AND (@HasErrors IS NULL OR r.HasError = @HasErrors)
          AND (@SearchPattern IS NULL OR CAST(r.RowNo AS nvarchar(20)) LIKE @SearchPattern OR r.Code LIKE @SearchPattern OR r.MemberCode LIKE @SearchPattern OR r.LastName + N', ' + r.FirstName LIKE @SearchPattern OR r.FirstName LIKE @SearchPattern OR r.LastName LIKE @SearchPattern OR (@Kind = @Matrimony AND (r.SpouseMemberCode LIKE @SearchPattern
                   OR r.SpouseLastName + N', ' + r.SpouseFirstName LIKE @SearchPattern OR r.SpouseFirstName LIKE @SearchPattern OR r.SpouseLastName LIKE @SearchPattern)) OR r.SacramentDate LIKE @SearchPattern OR r.Place LIKE @SearchPattern OR r.MinisterName LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortDescending = 1 THEN r.RowNo END DESC, r.RowNo
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.SacramentImportRow AS r
        WHERE r.BatchId = @PendingId
          AND (@HasErrors IS NULL OR r.HasError = @HasErrors)
          AND (@SearchPattern IS NULL OR CAST(r.RowNo AS nvarchar(20)) LIKE @SearchPattern OR r.Code LIKE @SearchPattern OR r.MemberCode LIKE @SearchPattern OR r.LastName + N', ' + r.FirstName LIKE @SearchPattern OR r.FirstName LIKE @SearchPattern OR r.LastName LIKE @SearchPattern OR (@Kind = @Matrimony AND (r.SpouseMemberCode LIKE @SearchPattern
                   OR r.SpouseLastName + N', ' + r.SpouseFirstName LIKE @SearchPattern OR r.SpouseFirstName LIKE @SearchPattern OR r.SpouseLastName LIKE @SearchPattern)) OR r.SacramentDate LIKE @SearchPattern OR r.Place LIKE @SearchPattern OR r.MinisterName LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_SacramentImport_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_SupportData_Manage
    @ActionId       int,
    @ParishId       int,
    @SupportDataId  int           = NULL,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @StudyLevelId   int           = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @ParishRoleType tinyint = 2, @NewId int, @CurrentIsSystem bit;
    SET @Name = LTRIM(RTRIM(@Name));

    IF @ActionId <> 6 AND (@SupportDataId IS NULL OR @SupportDataId NOT IN (1, 2, 3, 4, 5, 6, 7))
        THROW 50002, 'Unknown SupportDataId.', 1;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @SupportDataId = 4 AND NOT EXISTS (SELECT 1 FROM Parish.StudyLevel WHERE Id = @StudyLevelId AND ParishId = @ParishId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF (@SupportDataId = 1 AND EXISTS (SELECT 1 FROM Parish.SongCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name))
               OR (@SupportDataId = 2 AND EXISTS (SELECT 1 FROM dbo.Role WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND IsDeleted = 0 AND ((RoleType = 0 AND DioceseId IS NULL AND ParishId IS NULL) OR ParishId = @ParishId)))
               OR (@SupportDataId = 3 AND EXISTS (SELECT 1 FROM Parish.StudyLevel WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name))
               OR (@SupportDataId = 4 AND EXISTS (SELECT 1 FROM Parish.Program WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name))
               OR (@SupportDataId = 5 AND EXISTS (SELECT 1 FROM Parish.Occupation WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name))
               OR (@SupportDataId = 6 AND EXISTS (SELECT 1 FROM Parish.PostCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name))
               OR (@SupportDataId = 7 AND EXISTS (SELECT 1 FROM Parish.PostTag WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @SupportDataId = 1
                INSERT INTO Parish.SongCategory (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);
            ELSE IF @SupportDataId = 2
                INSERT INTO dbo.Role (Name, RoleType, ParishId, IsSystem, CreatedBy) VALUES (@Name, @ParishRoleType, @ParishId, 0, @CreatedBy);
            ELSE IF @SupportDataId = 3
                INSERT INTO Parish.StudyLevel (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);
            ELSE IF @SupportDataId = 4
                INSERT INTO Parish.Program (ParishId, StudyLevelId, Name, CreatedBy) VALUES (@ParishId, @StudyLevelId, @Name, @CreatedBy);
            ELSE IF @SupportDataId = 5
                INSERT INTO Parish.Occupation (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);
            ELSE IF @SupportDataId = 6
                INSERT INTO Parish.PostCategory (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);
            ELSE
                INSERT INTO Parish.PostTag (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @SupportDataId = 2
            BEGIN
                SELECT @CurrentIsSystem = CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END
                FROM dbo.Role AS r WITH (UPDLOCK)
                WHERE r.Id = @Id AND r.IsDeleted = 0 AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @ParishRoleType AND r.ParishId = @ParishId));

                IF @@ROWCOUNT = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF @CurrentIsSystem = 1
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -2 AS Result;
                    RETURN;
                END
            END
            ELSE IF NOT EXISTS (SELECT 1 FROM Parish.SongCategory WITH (UPDLOCK) WHERE @SupportDataId = 1 AND Id = @Id AND ParishId = @ParishId)
                AND NOT EXISTS (SELECT 1 FROM Parish.StudyLevel WITH (UPDLOCK) WHERE @SupportDataId = 3 AND Id = @Id AND ParishId = @ParishId)
                AND NOT EXISTS (SELECT 1 FROM Parish.Program WITH (UPDLOCK) WHERE @SupportDataId = 4 AND Id = @Id AND ParishId = @ParishId)
                AND NOT EXISTS (SELECT 1 FROM Parish.Occupation WITH (UPDLOCK) WHERE @SupportDataId = 5 AND Id = @Id AND ParishId = @ParishId)
                AND NOT EXISTS (SELECT 1 FROM Parish.PostCategory WITH (UPDLOCK) WHERE @SupportDataId = 6 AND Id = @Id AND ParishId = @ParishId)
                AND NOT EXISTS (SELECT 1 FROM Parish.PostTag WITH (UPDLOCK) WHERE @SupportDataId = 7 AND Id = @Id AND ParishId = @ParishId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @SupportDataId = 4 AND NOT EXISTS (SELECT 1 FROM Parish.StudyLevel WHERE Id = @StudyLevelId AND ParishId = @ParishId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF (@SupportDataId = 1 AND EXISTS (SELECT 1 FROM Parish.SongCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND Id <> @Id))
               OR (@SupportDataId = 2 AND EXISTS (SELECT 1 FROM dbo.Role WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND Id <> @Id AND IsDeleted = 0 AND ((RoleType = 0 AND DioceseId IS NULL AND ParishId IS NULL) OR ParishId = @ParishId)))
               OR (@SupportDataId = 3 AND EXISTS (SELECT 1 FROM Parish.StudyLevel WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND Id <> @Id))
               OR (@SupportDataId = 4 AND EXISTS (SELECT 1 FROM Parish.Program WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND Id <> @Id))
               OR (@SupportDataId = 5 AND EXISTS (SELECT 1 FROM Parish.Occupation WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND Id <> @Id))
               OR (@SupportDataId = 6 AND EXISTS (SELECT 1 FROM Parish.PostCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND Id <> @Id))
               OR (@SupportDataId = 7 AND EXISTS (SELECT 1 FROM Parish.PostTag WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @SupportDataId = 1
                UPDATE Parish.SongCategory SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            ELSE IF @SupportDataId = 2
                UPDATE dbo.Role SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            ELSE IF @SupportDataId = 3
                UPDATE Parish.StudyLevel SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            ELSE IF @SupportDataId = 4
                UPDATE Parish.Program SET Name = @Name, StudyLevelId = @StudyLevelId, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            ELSE IF @SupportDataId = 5
                UPDATE Parish.Occupation SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            ELSE IF @SupportDataId = 6
                UPDATE Parish.PostCategory SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            ELSE
                UPDATE Parish.PostTag SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @SupportDataId = 2
            BEGIN
                SELECT @CurrentIsSystem = CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END
                FROM dbo.Role AS r WITH (UPDLOCK)
                WHERE r.Id = @Id AND r.IsDeleted = 0 AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @ParishRoleType AND r.ParishId = @ParishId));

                IF @@ROWCOUNT = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF @CurrentIsSystem = 1
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -2 AS Result;
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE PrimaryRoleId = @Id) OR EXISTS (SELECT 1 FROM dbo.UserRole WHERE RoleId = @Id)
                   OR EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE RoleId = @Id)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -4 AS Result;
                    RETURN;
                END

                UPDATE dbo.Role SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            END
            ELSE
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Parish.SongCategory WITH (UPDLOCK) WHERE @SupportDataId = 1 AND Id = @Id AND ParishId = @ParishId)
                   AND NOT EXISTS (SELECT 1 FROM Parish.StudyLevel WITH (UPDLOCK) WHERE @SupportDataId = 3 AND Id = @Id AND ParishId = @ParishId)
                   AND NOT EXISTS (SELECT 1 FROM Parish.Program WITH (UPDLOCK) WHERE @SupportDataId = 4 AND Id = @Id AND ParishId = @ParishId)
                   AND NOT EXISTS (SELECT 1 FROM Parish.Occupation WITH (UPDLOCK) WHERE @SupportDataId = 5 AND Id = @Id AND ParishId = @ParishId)
                   AND NOT EXISTS (SELECT 1 FROM Parish.PostCategory WITH (UPDLOCK) WHERE @SupportDataId = 6 AND Id = @Id AND ParishId = @ParishId)
                   AND NOT EXISTS (SELECT 1 FROM Parish.PostTag WITH (UPDLOCK) WHERE @SupportDataId = 7 AND Id = @Id AND ParishId = @ParishId)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF @SupportDataId = 3 AND EXISTS (SELECT 1 FROM Parish.Program WHERE StudyLevelId = @Id)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -4 AS Result;
                    RETURN;
                END

                IF @SupportDataId = 1
                    DELETE FROM Parish.SongCategory WHERE Id = @Id AND ParishId = @ParishId;
                ELSE IF @SupportDataId = 3
                    DELETE FROM Parish.StudyLevel WHERE Id = @Id AND ParishId = @ParishId;
                ELSE IF @SupportDataId = 4
                    DELETE FROM Parish.Program WHERE Id = @Id AND ParishId = @ParishId;
                ELSE IF @SupportDataId = 5
                    DELETE FROM Parish.Occupation WHERE Id = @Id AND ParishId = @ParishId;
                ELSE IF @SupportDataId = 6
                    DELETE FROM Parish.PostCategory WHERE Id = @Id AND ParishId = @ParishId;
                ELSE
                    DELETE FROM Parish.PostTag WHERE Id = @Id AND ParishId = @ParishId;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            -- A foreign key added by a later phase (a song, a member, a post) answers 547: the row is in use.
            IF ERROR_NUMBER() = 547
            BEGIN
                SELECT -4 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        IF @SupportDataId = 2
            SELECT r.Id, r.Name, CAST(NULL AS int) AS StudyLevelId, CAST(NULL AS nvarchar(100)) AS StudyLevelName,
                   CAST(CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsSystem,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.PrimaryRoleId = r.Id) OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.RoleId = r.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.Role AS r
            WHERE r.Id = @Id AND r.IsDeleted = 0 AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @ParishRoleType AND r.ParishId = @ParishId));
        ELSE IF @SupportDataId = 4
            SELECT p.Id, p.Name, p.StudyLevelId, sl.Name AS StudyLevelName, CAST(0 AS bit) AS IsSystem, CAST(0 AS bit) AS InUse
            FROM Parish.Program AS p
            INNER JOIN Parish.StudyLevel AS sl ON sl.Id = p.StudyLevelId
            WHERE p.Id = @Id AND p.ParishId = @ParishId;
        ELSE
            SELECT x.Id, x.Name, CAST(NULL AS int) AS StudyLevelId, CAST(NULL AS nvarchar(100)) AS StudyLevelName, CAST(0 AS bit) AS IsSystem, x.InUse
            FROM (SELECT Id, Name, CAST(0 AS bit) AS InUse FROM Parish.SongCategory WHERE @SupportDataId = 1 AND Id = @Id AND ParishId = @ParishId
                  UNION ALL
                  SELECT sl.Id, sl.Name, CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.Program AS p WHERE p.StudyLevelId = sl.Id) THEN 1 ELSE 0 END AS bit)
                  FROM Parish.StudyLevel AS sl WHERE @SupportDataId = 3 AND sl.Id = @Id AND sl.ParishId = @ParishId
                  UNION ALL
                  SELECT Id, Name, CAST(0 AS bit) FROM Parish.Occupation WHERE @SupportDataId = 5 AND Id = @Id AND ParishId = @ParishId
                  UNION ALL
                  SELECT Id, Name, CAST(0 AS bit) FROM Parish.PostCategory WHERE @SupportDataId = 6 AND Id = @Id AND ParishId = @ParishId
                  UNION ALL
                  SELECT Id, Name, CAST(0 AS bit) FROM Parish.PostTag WHERE @SupportDataId = 7 AND Id = @Id AND ParishId = @ParishId) AS x;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- Every list of a parish is read through its (ParishId, Name) index; the Program list can be filtered by study level and sorted by it.
        IF @SupportDataId = 2
        BEGIN
            SELECT r.Id, r.Name, CAST(NULL AS int) AS StudyLevelId, CAST(NULL AS nvarchar(100)) AS StudyLevelName,
                   CAST(CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsSystem,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.PrimaryRoleId = r.Id) OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.RoleId = r.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.Role AS r
            WHERE r.IsDeleted = 0 AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @ParishRoleType AND r.ParishId = @ParishId))
              AND (@SearchPattern IS NULL OR r.Name LIKE @SearchPattern OR (r.ParishId IS NULL AND N'System' LIKE @SearchPattern) OR (N'In Use' LIKE @SearchPattern AND (EXISTS (SELECT 1 FROM dbo.UserDetails AS su WHERE su.PrimaryRoleId = r.Id) OR EXISTS (SELECT 1 FROM dbo.UserRole AS sur WHERE sur.RoleId = r.Id) OR EXISTS (SELECT 1 FROM Parish.ModuleRight AS smr WHERE smr.RoleId = r.Id))))
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN r.Id END ASC, CASE WHEN @SortDescending = 1 THEN r.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount
            FROM dbo.Role AS r
            WHERE r.IsDeleted = 0 AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @ParishRoleType AND r.ParishId = @ParishId))
              AND (@SearchPattern IS NULL OR r.Name LIKE @SearchPattern OR (r.ParishId IS NULL AND N'System' LIKE @SearchPattern) OR (N'In Use' LIKE @SearchPattern AND (EXISTS (SELECT 1 FROM dbo.UserDetails AS su WHERE su.PrimaryRoleId = r.Id) OR EXISTS (SELECT 1 FROM dbo.UserRole AS sur WHERE sur.RoleId = r.Id) OR EXISTS (SELECT 1 FROM Parish.ModuleRight AS smr WHERE smr.RoleId = r.Id))))
            OPTION (RECOMPILE);
        END
        ELSE IF @SupportDataId = 4
        BEGIN
            SELECT p.Id, p.Name, p.StudyLevelId, sl.Name AS StudyLevelName, CAST(0 AS bit) AS IsSystem, CAST(0 AS bit) AS InUse
            FROM Parish.Program AS p
            INNER JOIN Parish.StudyLevel AS sl ON sl.Id = p.StudyLevelId
            WHERE p.ParishId = @ParishId AND (@StudyLevelId IS NULL OR p.StudyLevelId = @StudyLevelId) AND (@SearchPattern IS NULL OR p.Name LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.StudyLevel AS ssl WHERE ssl.Id = p.StudyLevelId AND ssl.Name LIKE @SearchPattern))
            ORDER BY CASE WHEN @SortBy = N'studyLevel' AND @SortDescending = 0 THEN sl.Name END ASC, CASE WHEN @SortBy = N'studyLevel' AND @SortDescending = 1 THEN sl.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Name END ASC, CASE WHEN @SortDescending = 1 THEN p.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount
            FROM Parish.Program AS p
            WHERE p.ParishId = @ParishId AND (@StudyLevelId IS NULL OR p.StudyLevelId = @StudyLevelId) AND (@SearchPattern IS NULL OR p.Name LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.StudyLevel AS ssl WHERE ssl.Id = p.StudyLevelId AND ssl.Name LIKE @SearchPattern))
            OPTION (RECOMPILE);
        END
        ELSE
        BEGIN
            WITH Rows AS
            (
                SELECT Id, Name, CAST(0 AS bit) AS InUse FROM Parish.SongCategory WHERE @SupportDataId = 1 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern)
                UNION ALL
                SELECT sl.Id, sl.Name, CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.Program AS p WHERE p.StudyLevelId = sl.Id) THEN 1 ELSE 0 END AS bit)
                FROM Parish.StudyLevel AS sl WHERE @SupportDataId = 3 AND sl.ParishId = @ParishId AND (@SearchPattern IS NULL OR sl.Name LIKE @SearchPattern OR (N'In Use' LIKE @SearchPattern AND EXISTS (SELECT 1 FROM Parish.Program AS sp WHERE sp.StudyLevelId = sl.Id)))
                UNION ALL
                SELECT Id, Name, CAST(0 AS bit) FROM Parish.Occupation WHERE @SupportDataId = 5 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern)
                UNION ALL
                SELECT Id, Name, CAST(0 AS bit) FROM Parish.PostCategory WHERE @SupportDataId = 6 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern)
                UNION ALL
                SELECT Id, Name, CAST(0 AS bit) FROM Parish.PostTag WHERE @SupportDataId = 7 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern)
            )
            SELECT x.Id, x.Name, CAST(NULL AS int) AS StudyLevelId, CAST(NULL AS nvarchar(100)) AS StudyLevelName, CAST(0 AS bit) AS IsSystem, x.InUse
            FROM Rows AS x
            ORDER BY CASE WHEN @SortDescending = 0 THEN x.Name END ASC, CASE WHEN @SortDescending = 1 THEN x.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN x.Id END ASC, CASE WHEN @SortDescending = 1 THEN x.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT (SELECT COUNT(1) FROM Parish.SongCategory WHERE @SupportDataId = 1 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern))
                 + (SELECT COUNT(1) FROM Parish.StudyLevel AS sl WHERE @SupportDataId = 3 AND sl.ParishId = @ParishId AND (@SearchPattern IS NULL OR sl.Name LIKE @SearchPattern OR (N'In Use' LIKE @SearchPattern AND EXISTS (SELECT 1 FROM Parish.Program AS sp WHERE sp.StudyLevelId = sl.Id))))
                 + (SELECT COUNT(1) FROM Parish.Occupation WHERE @SupportDataId = 5 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern))
                 + (SELECT COUNT(1) FROM Parish.PostCategory WHERE @SupportDataId = 6 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern))
                 + (SELECT COUNT(1) FROM Parish.PostTag WHERE @SupportDataId = 7 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern)) AS TotalCount
            OPTION (RECOMPILE);
        END
    END
    ELSE IF @ActionId = 6   -- study level options of the parish for the Program form (bounded list, returned whole)
    BEGIN
        SELECT sl.Id, sl.Name
        FROM Parish.StudyLevel AS sl
        WHERE sl.ParishId = @ParishId
        ORDER BY sl.Name, sl.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

