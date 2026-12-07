-- Seminary Portal, module 2 (Administration): Seminary Profile, Staff And Rights (with User Rights) and Settings. URD sections 3.3.1, 4.2, 7.11; Fields and Pages section 8.
-- Depends on 612 to 627 and on dbo.usp_Password_Encrypt, dbo.State, dbo.Country, dbo.Diocese, dbo.Congregation (read or called, never changed). Safe to run more than once.
-- Run against optionccom_parish with sqlcmd -C -I -b. Every object is in the Seminary schema. Every change writes a Seminary.AuditLog row (PermissionGroup 1 Administration).
-- The caller's seminary (@SeminaryId) and account (@UserId, a Seminary.UserAccount id) always come from the token; the API checks the Administration group before any change.
--
-- Seminary.usp_SeminaryProfile_Manage, @ActionId in order with no gap:
--   1 = get (One)        result 1 the seminary of @SeminaryId (the owner fields read only; CurrentAcademicYear = the name of the current Seminary.AcademicYear), result 2 its stage ids.
--   2 = update (Two)     the details the Admin may change (not the owner, the Administrator or the status): name, abbreviation, type, stages, address, contact, academic year start month,
--                         and the current academic year by name (@CurrentAcademicYear "2026-2027": created when missing, from @AcademicYearStartMonth, and made the only current one).
--                         Returns Result: 1, -1 name used by another active seminary, -3 stages do not fit the type, -4 not found.
--   Any other @ActionId: THROW 50001.
--
-- Seminary.usp_Staff_Manage, @ActionId in order with no gap:
--   1 = add (One)        the person's Seminary.UserAccount is found by @Email (a person may work in several seminaries) or created with @Password (required then, encrypted by
--                         dbo.usp_Password_Encrypt); the Staff row gets the roles, groups (Admin only), confidential right and dates, and the default User Rights of its roles.
--                         Returns Result: the new Staff.Id, -1 already staff of this seminary, -2 a new account needs a password.
--   2 = update (Two)     roles, groups, confidential right, dates and the account's name and mobile; a change of roles resets the User Rights to the defaults of the new roles.
--                         Returns Result: 1, -3 the caller would remove their own Administration group, -4 the Administrator keeps Admin with both groups, -6 not found.
--   3 = end access (Three) EndDate = today. Returns Result: 1, -4 the Administrator's access cannot end, -5 the caller's own access, -6 not found.
--   4 = get (Four)       one staff member with the account's name, e-mail and mobile.
--   5 = list (Five)      one page of the staff (Name, Email, Roles, StartDate, EndDate, Status 1 Active / 2 Ended / 3 Future); search on name and e-mail; sort Name, StartDate, Status
--                         with Id as tie-breaker; result 2 TotalCount.
--   6 = rights (Six)     every staff member that has not ended, with FeatureIds (comma separated, the ticks) and ReadOnlyFeatureIds; IsAdministrator rows have every staff menu.
--   7 = save rights (Seven) @RightsJson = [{"StaffId":1,"FeatureIds":[1,2],"ReadOnlyFeatureIds":[3],"Confidential":false}] (CommonMethods.SerializeObject of UserRightRowDTO, PascalCase): replaces the ticks of each listed staff member of
--                         this seminary (the Administrator's row is skipped) and its Confidential Documents right. Returns Result: the rows saved.
--   8 = set password (Eight) replaces the password of the staff member's account with @Password (the Admin types it and tells the person, owner decision 2026-11-30).
--                         Returns Result: 1, -6 not found.
--   Any other @ActionId: THROW 50001.
-- Default User Rights (the prototype role matrix, URD 4.2): Admin 1 to 9 Read/Write; Formator 1, 3, 4, 5, 8, 9 Read/Write and 7 Read Only; Faculty 1, 5, 6, 8 Read/Write
-- and 3 Read Only; a person with several roles gets the strongest right of each feature. Features 10 to 14 (Administration) follow the Administration group, not ticks.
--
-- Seminary.usp_Settings_Manage, @ActionId in order with no gap:
--   1 = get (One)        result 1 the year levels, result 2 the grade scale, result 3 the master values (every type), result 4 the settings row (defaults when none).
--   2 = save year level (Two)  @Id 0 adds at the end of the order, otherwise changes name and stage. Returns Result: the id, -1 the name is used, -6 not found.
--   3 = delete year level (Three) Returns Result: 1, -7 in use (kept), -6 not found.
--   4 = move year level (Four) @Step -1 up or 1 down. Returns Result: 1, -8 cannot move further, -6 not found.
--   5 = save grade (Five)      @Id 0 adds at the end; grade, description, passing. Returns Result: the id, -1 the grade is used, -6 not found.
--   6 = delete grade (Six)     Returns Result: 1, -7 in use, -6 not found.
--   7 = save master value (Seven) @MasterType 1 to 6, @Id 0 adds; value, credit category (course areas), required / confidential / expiry (checklist items), applies to
--                         (reasons), active. Returns Result: the id, -1 the value is used in this list, -6 not found.
--   8 = delete master value (Eight) Returns Result: 1, -7 in use or a value the system recognises (it has a Code; deactivate it instead), -6 not found.
--   9 = save settings (Nine)   theology prerequisite minimums and the retention years. Returns Result: 1.
--   Any other @ActionId: THROW 50001.
-- "In use" is the foreign key refusal (error 547) of the delete, so every table that points to a list counts without a list of them here.
-- Indexes relied on: PK_Seminary, UX_Seminary_Name_Active, UX_UserAccount_Email, UX_Staff_SeminaryUser, IX_Staff_Seminary, UX_SeminaryModuleRight_StaffFeature, UX_YearLevel_Name,
-- IX_YearLevel_Order, UX_GradeScale_Grade, IX_GradeScale_Order, UX_MasterValue_Value, IX_MasterValue_Order, UX_AcademicYear_Name, UX_AcademicYear_Current.

-- ===== Seminary Profile =====
CREATE OR ALTER PROCEDURE Seminary.usp_SeminaryProfile_Manage
    @ActionId               int,
    @UserId                 int           = NULL,
    @SeminaryId             int           = NULL,
    @Name                   nvarchar(200) = NULL,
    @Abbreviation           nvarchar(30)  = NULL,
    @SeminaryType           tinyint       = NULL,
    @StageIds               nvarchar(50)  = NULL,
    @EstablishedOn          date          = NULL,
    @AddressLine1           nvarchar(200) = NULL,
    @AddressLine2           nvarchar(200) = NULL,
    @City                   nvarchar(100) = NULL,
    @County                 nvarchar(100) = NULL,
    @StateId                int           = NULL,
    @ZipCode                nvarchar(20)  = NULL,
    @CountryId              int           = NULL,
    @Phone                  nvarchar(30)  = NULL,
    @Email                  nvarchar(256) = NULL,
    @Website                nvarchar(256) = NULL,
    @AcademicYearStartMonth tinyint       = NULL,
    @CurrentAcademicYear    nvarchar(20)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- get
    BEGIN
        SELECT sy.Id, sy.Name, sy.Abbreviation, sy.SeminaryType, sy.OwnerType, ISNULL(CASE WHEN sy.OwnerType = 1 THEN od.Name ELSE c.Name END, N'') AS OwnerName,
               p.Name AS OwnerProvinceName, ld.Name AS LocatedInDioceseName, sy.EstablishedOn, sy.AddressLine1, sy.AddressLine2, sy.City, sy.County, sy.StateId, st.Name AS StateName,
               sy.ZipCode, sy.CountryId, co.Name AS CountryName, sy.Phone, sy.Email, sy.Website, sy.AcademicYearStartMonth, sy.IsActive,
               (SELECT TOP (1) ay.Name FROM Seminary.AcademicYear AS ay WHERE ay.SeminaryId = sy.Id AND ay.IsCurrent = 1) AS CurrentAcademicYear
        FROM Seminary.Seminary AS sy
        LEFT JOIN dbo.Diocese AS od ON od.Id = sy.OwnerDioceseId
        LEFT JOIN dbo.Congregation AS c ON c.Id = sy.OwnerCongregationId
        LEFT JOIN dbo.CongregationProvince AS p ON p.Id = sy.OwnerProvinceId
        LEFT JOIN dbo.Diocese AS ld ON ld.Id = sy.LocatedInDioceseId
        LEFT JOIN dbo.State AS st ON st.Id = sy.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = sy.CountryId
        WHERE sy.Id = @SeminaryId AND sy.IsDeleted = 0;

        SELECT ss.StageId FROM Seminary.SeminaryStage AS ss WHERE ss.SeminaryId = @SeminaryId ORDER BY ss.StageId;
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        DECLARE @Stages TABLE (StageId tinyint PRIMARY KEY);
        INSERT INTO @Stages (StageId)
        SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(value)) AS tinyint) FROM STRING_SPLIT(ISNULL(@StageIds, N''), N',') WHERE TRY_CAST(LTRIM(RTRIM(value)) AS tinyint) IS NOT NULL;

        IF NOT EXISTS (SELECT 1 FROM Seminary.Seminary WHERE Id = @SeminaryId AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Seminary.Seminary WHERE Name = @Name AND Id <> @SeminaryId AND IsActive = 1 AND IsDeleted = 0)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Stages)
           OR (@SeminaryType = 1 AND EXISTS (SELECT 1 FROM @Stages WHERE StageId <> 5))
           OR (@SeminaryType <> 1 AND EXISTS (SELECT 1 FROM @Stages WHERE StageId NOT BETWEEN 1 AND 4))
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        DECLARE @StartYear int = TRY_CAST(LEFT(@CurrentAcademicYear, 4) AS int);

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Seminary
            SET Name = @Name, Abbreviation = @Abbreviation, SeminaryType = @SeminaryType, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2,
                City = @City, County = @County, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Phone = @Phone, Email = @Email, Website = @Website,
                AcademicYearStartMonth = @AcademicYearStartMonth, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @SeminaryId;

            DELETE FROM Seminary.SeminaryStage WHERE SeminaryId = @SeminaryId AND StageId NOT IN (SELECT StageId FROM @Stages);
            INSERT INTO Seminary.SeminaryStage (SeminaryId, StageId)
            SELECT @SeminaryId, s.StageId FROM @Stages AS s WHERE NOT EXISTS (SELECT 1 FROM Seminary.SeminaryStage AS x WHERE x.SeminaryId = @SeminaryId AND x.StageId = s.StageId);

            IF @StartYear IS NOT NULL
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Seminary.AcademicYear WHERE SeminaryId = @SeminaryId AND Name = @CurrentAcademicYear)
                    INSERT INTO Seminary.AcademicYear (SeminaryId, Name, StartDate, EndDate, CreatedBy)
                    VALUES (@SeminaryId, @CurrentAcademicYear, DATEFROMPARTS(@StartYear, @AcademicYearStartMonth, 1),
                            DATEADD(DAY, -1, DATEADD(YEAR, 1, DATEFROMPARTS(@StartYear, @AcademicYearStartMonth, 1))), @UserId);

                UPDATE Seminary.AcademicYear SET IsCurrent = 0, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE SeminaryId = @SeminaryId AND IsCurrent = 1 AND Name <> @CurrentAcademicYear;
                UPDATE Seminary.AcademicYear SET IsCurrent = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE SeminaryId = @SeminaryId AND Name = @CurrentAcademicYear AND IsCurrent = 0;
            END

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Seminary Profile', 8, @SeminaryId, 2, N'Seminary details changed.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO

-- ===== Staff And Rights =====
CREATE OR ALTER PROCEDURE Seminary.usp_Staff_Manage
    @ActionId                 int,
    @UserId                   int            = NULL,
    @SeminaryId               int            = NULL,
    @Id                       int            = NULL,
    @FirstName                nvarchar(100)  = NULL,
    @LastName                 nvarchar(100)  = NULL,
    @Email                    nvarchar(255)  = NULL,
    @Mobile                   nvarchar(30)   = NULL,
    @Password                 nvarchar(40)   = NULL,
    @IsAdmin                  bit            = NULL,
    @IsFormator               bit            = NULL,
    @IsFaculty                bit            = NULL,
    @HasAdministration        bit            = NULL,
    @HasFormationDecisions    bit            = NULL,
    @HasConfidentialDocuments bit            = NULL,
    @StartDate                date           = NULL,
    @EndDate                  date           = NULL,
    @RightsJson               nvarchar(max)  = NULL,
    @PageNumber               int            = 1,
    @PageSize                 int            = 20,
    @Search                   nvarchar(100)  = NULL,
    @SortBy                   nvarchar(50)   = NULL,
    @SortDescending           bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @GivenPassword nvarchar(40) = @Password;
    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @PasswordEncrypted varbinary(512);
    DECLARE @Defaults TABLE (Role tinyint, FeatureId int, AccessRight tinyint);
    INSERT INTO @Defaults (Role, FeatureId, AccessRight)
    VALUES (1, 1, 1), (1, 2, 1), (1, 3, 1), (1, 4, 1), (1, 5, 1), (1, 6, 1), (1, 7, 1), (1, 8, 1), (1, 9, 1),
           (2, 1, 1), (2, 3, 1), (2, 4, 1), (2, 5, 1), (2, 7, 2), (2, 8, 1), (2, 9, 1),
           (3, 1, 1), (3, 3, 2), (3, 5, 1), (3, 6, 1), (3, 8, 1);

    IF @ActionId = 1        -- add
    BEGIN
        DECLARE @AccountId int = (SELECT Id FROM Seminary.UserAccount WHERE Email = @Email AND IsDeleted = 0);

        IF @AccountId IS NOT NULL AND EXISTS (SELECT 1 FROM Seminary.Staff WHERE SeminaryId = @SeminaryId AND UserId = @AccountId AND IsDeleted = 0)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF @AccountId IS NULL AND NULLIF(@GivenPassword, N'') IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @AccountId IS NULL
            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        DECLARE @NewStaffId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @AccountId IS NULL
            BEGIN
                INSERT INTO Seminary.UserAccount (Email, PasswordEncrypted, FirstName, LastName, Mobile, CreatedBy)
                VALUES (@Email, @PasswordEncrypted, @FirstName, @LastName, @Mobile, @UserId);
                SET @AccountId = SCOPE_IDENTITY();
            END

            INSERT INTO Seminary.Staff (SeminaryId, UserId, IsAdmin, IsFormator, IsFaculty, HasAdministration, HasFormationDecisions, HasConfidentialDocuments, StartDate, EndDate, CreatedBy)
            VALUES (@SeminaryId, @AccountId, @IsAdmin, @IsFormator, @IsFaculty, CASE WHEN @IsAdmin = 1 THEN @HasAdministration ELSE 0 END,
                    CASE WHEN @IsAdmin = 1 THEN @HasFormationDecisions ELSE 0 END, @HasConfidentialDocuments, @StartDate, @EndDate, @UserId);
            SET @NewStaffId = SCOPE_IDENTITY();

            INSERT INTO Seminary.ModuleRight (StaffId, FeatureId, AccessRight, CreatedBy)
            SELECT @NewStaffId, d.FeatureId, MIN(d.AccessRight), @UserId
            FROM @Defaults AS d
            WHERE (d.Role = 1 AND @IsAdmin = 1) OR (d.Role = 2 AND @IsFormator = 1) OR (d.Role = 3 AND @IsFaculty = 1)
            GROUP BY d.FeatureId;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @NewStaffId, 1, N'Staff member added.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewStaffId AS Result;
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        DECLARE @Old TABLE (UserId int, IsAdmin bit, IsFormator bit, IsFaculty bit, IsAdministrator bit);
        INSERT INTO @Old SELECT UserId, IsAdmin, IsFormator, IsFaculty, IsAdministrator FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @Old)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Old WHERE IsAdministrator = 1) AND (@IsAdmin = 0 OR @HasAdministration = 0 OR @HasFormationDecisions = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Old WHERE UserId = @UserId) AND (@IsAdmin = 0 OR @HasAdministration = 0)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        DECLARE @RolesChanged bit = CASE WHEN EXISTS (SELECT 1 FROM @Old WHERE IsAdmin = @IsAdmin AND IsFormator = @IsFormator AND IsFaculty = @IsFaculty) THEN 0 ELSE 1 END;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Staff
            SET IsAdmin = @IsAdmin, IsFormator = @IsFormator, IsFaculty = @IsFaculty, HasAdministration = CASE WHEN @IsAdmin = 1 THEN @HasAdministration ELSE 0 END,
                HasFormationDecisions = CASE WHEN @IsAdmin = 1 THEN @HasFormationDecisions ELSE 0 END, HasConfidentialDocuments = @HasConfidentialDocuments,
                StartDate = @StartDate, EndDate = @EndDate, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            UPDATE ua
            SET FirstName = @FirstName, LastName = @LastName, Mobile = @Mobile, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Seminary.UserAccount AS ua
            JOIN @Old AS o ON o.UserId = ua.Id;

            IF @RolesChanged = 1
            BEGIN
                DELETE FROM Seminary.ModuleRight WHERE StaffId = @Id;
                INSERT INTO Seminary.ModuleRight (StaffId, FeatureId, AccessRight, CreatedBy)
                SELECT @Id, d.FeatureId, MIN(d.AccessRight), @UserId
                FROM @Defaults AS d
                WHERE (d.Role = 1 AND @IsAdmin = 1) OR (d.Role = 2 AND @IsFormator = 1) OR (d.Role = 3 AND @IsFaculty = 1)
                GROUP BY d.FeatureId;
            END

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, CASE WHEN @RolesChanged = 1 THEN N'Roles changed; User Rights reset to the defaults of the roles.' ELSE N'Staff details changed.' END);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3   -- end access
    BEGIN
        DECLARE @Target TABLE (UserId int, IsAdministrator bit);
        INSERT INTO @Target SELECT UserId, IsAdministrator FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @Target)
            SELECT -6 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM @Target WHERE IsAdministrator = 1)
            SELECT -4 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM @Target WHERE UserId = @UserId)
            SELECT -5 AS Result;
        ELSE
        BEGIN
            UPDATE Seminary.Staff SET EndDate = @Today, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, N'Access ended today.');
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 4   -- get
    BEGIN
        SELECT s.Id, ua.FirstName, ISNULL(ua.LastName, N'') AS LastName, ua.Email, ua.Mobile, s.IsAdmin, s.IsFormator, s.IsFaculty, s.HasAdministration, s.HasFormationDecisions,
               s.HasConfidentialDocuments, s.IsAdministrator, s.StartDate, s.EndDate, s.IsActive
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.Id = @Id AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- list
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Rows TABLE (Id int PRIMARY KEY, Name nvarchar(201), Email nvarchar(255), IsAdmin bit, IsFormator bit, IsFaculty bit, HasAdministration bit, HasFormationDecisions bit,
                             IsAdministrator bit, StartDate date, EndDate date, Status tinyint);

        INSERT INTO @Rows
        SELECT s.Id, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')), ua.Email, s.IsAdmin, s.IsFormator, s.IsFaculty, s.HasAdministration, s.HasFormationDecisions,
               s.IsAdministrator, s.StartDate, s.EndDate,
               CAST(CASE WHEN s.StartDate > @Today THEN 3 WHEN s.EndDate IS NOT NULL AND s.EndDate < @Today THEN 2 ELSE 1 END AS tinyint)
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0
          AND (@Like IS NULL OR ua.FirstName LIKE @Like OR ua.LastName LIKE @Like OR ua.Email LIKE @Like);

        SELECT r.Id, r.Name, r.Email, r.IsAdmin, r.IsFormator, r.IsFaculty, r.HasAdministration, r.HasFormationDecisions, r.IsAdministrator, r.StartDate, r.EndDate, r.Status
        FROM @Rows AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'StartDate' THEN r.StartDate END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'StartDate' THEN r.StartDate END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Status' THEN r.Status END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Status' THEN r.Status END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Name') NOT IN (N'StartDate', N'Status') THEN r.Name END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Name') NOT IN (N'StartDate', N'Status') THEN r.Name END DESC,
            r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 6   -- rights
    BEGIN
        SELECT s.Id AS StaffId, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')) AS Name, s.IsAdmin, s.IsFormator, s.IsFaculty, s.IsAdministrator, s.HasConfidentialDocuments,
               CASE WHEN s.IsAdministrator = 1 THEN N'1,2,3,4,5,6,7,8,9'
                    ELSE ISNULL((SELECT STRING_AGG(CAST(r.FeatureId AS nvarchar(10)), N',') WITHIN GROUP (ORDER BY r.FeatureId) FROM Seminary.ModuleRight AS r WHERE r.StaffId = s.Id), N'') END AS FeatureIds,
               CASE WHEN s.IsAdministrator = 1 THEN N''
                    ELSE ISNULL((SELECT STRING_AGG(CAST(r.FeatureId AS nvarchar(10)), N',') WITHIN GROUP (ORDER BY r.FeatureId) FROM Seminary.ModuleRight AS r WHERE r.StaffId = s.Id AND r.AccessRight = 2), N'') END AS ReadOnlyFeatureIds
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND (s.EndDate IS NULL OR s.EndDate >= @Today)
        ORDER BY ua.LastName, ua.FirstName, s.Id;
    END
    ELSE IF @ActionId = 7   -- save rights
    BEGIN
        DECLARE @Input TABLE (StaffId int PRIMARY KEY, Confidential bit, FeatureIds nvarchar(max), ReadOnlyFeatureIds nvarchar(max));
        INSERT INTO @Input (StaffId, Confidential, FeatureIds, ReadOnlyFeatureIds)
        SELECT j.StaffId, ISNULL(j.Confidential, 0), j.FeatureIds, j.ReadOnlyFeatureIds
        FROM OPENJSON(@RightsJson) WITH (StaffId int '$.StaffId', Confidential bit '$.Confidential', FeatureIds nvarchar(max) '$.FeatureIds' AS JSON, ReadOnlyFeatureIds nvarchar(max) '$.ReadOnlyFeatureIds' AS JSON) AS j
        JOIN Seminary.Staff AS s ON s.Id = j.StaffId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsAdministrator = 0;

        DECLARE @NewRights TABLE (StaffId int, FeatureId int, AccessRight tinyint, PRIMARY KEY (StaffId, FeatureId));
        INSERT INTO @NewRights (StaffId, FeatureId, AccessRight)
        SELECT DISTINCT i.StaffId, CAST(f.value AS int), CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(i.ReadOnlyFeatureIds) AS ro WHERE CAST(ro.value AS int) = CAST(f.value AS int)) THEN 2 ELSE 1 END
        FROM @Input AS i
        CROSS APPLY OPENJSON(i.FeatureIds) AS f
        WHERE CAST(f.value AS int) BETWEEN 1 AND 9;

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE r FROM Seminary.ModuleRight AS r JOIN @Input AS i ON i.StaffId = r.StaffId;
            INSERT INTO Seminary.ModuleRight (StaffId, FeatureId, AccessRight, CreatedBy) SELECT StaffId, FeatureId, AccessRight, @UserId FROM @NewRights;
            UPDATE s SET HasConfidentialDocuments = i.Confidential, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() FROM Seminary.Staff AS s JOIN @Input AS i ON i.StaffId = s.Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, NULL, 2, N'User Rights saved; they apply at the next sign-in.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT COUNT(*) AS Result FROM @Input;
    END
    ELSE IF @ActionId = 8   -- set password
    BEGIN
        DECLARE @Account int = (SELECT UserId FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0);
        IF @Account IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
        UPDATE Seminary.UserAccount SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Account;
        INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
        VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, N'Password set by the Admin.');
        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO

-- ===== Settings =====
CREATE OR ALTER PROCEDURE Seminary.usp_Settings_Manage
    @ActionId                int,
    @UserId                  int            = NULL,
    @SeminaryId              int            = NULL,
    @Id                      int            = NULL,
    @Name                    nvarchar(150)  = NULL,
    @StageId                 tinyint        = NULL,
    @Step                    int            = NULL,
    @Grade                   nvarchar(10)   = NULL,
    @Description             nvarchar(100)  = NULL,
    @IsPassing               bit            = NULL,
    @MasterType              tinyint        = NULL,
    @CreditCategory          tinyint        = NULL,
    @IsRequired              bit            = NULL,
    @IsConfidential          bit            = NULL,
    @HasExpiry               bit            = NULL,
    @AppliesTo               nvarchar(20)   = NULL,
    @IsActive                bit            = NULL,
    @PhilosophyCreditMinimum decimal(5,1)   = NULL,
    @TheologyCreditMinimum   decimal(5,1)   = NULL,
    @RetentionYears          tinyint        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- get
    BEGIN
        SELECT y.Id, y.Name, y.StageId, y.SortOrder, y.IsActive FROM Seminary.YearLevel AS y WHERE y.SeminaryId = @SeminaryId ORDER BY y.SortOrder, y.Id;
        SELECT g.Id, g.SortOrder, g.Grade, g.Description, g.IsPassing, g.IsActive FROM Seminary.GradeScale AS g WHERE g.SeminaryId = @SeminaryId ORDER BY g.SortOrder, g.Id;
        SELECT m.Id, m.MasterType, m.Value, m.Code, m.SortOrder, m.CreditCategory, m.IsRequired, m.IsConfidential, m.HasExpiry, m.AppliesTo, m.IsActive
        FROM Seminary.MasterValue AS m WHERE m.SeminaryId = @SeminaryId ORDER BY m.MasterType, m.SortOrder, m.Id;
        SELECT ISNULL(s.PhilosophyCreditMinimum, 30) AS PhilosophyCreditMinimum, ISNULL(s.TheologyCreditMinimum, 12) AS TheologyCreditMinimum, ISNULL(s.RetentionYears, 2) AS RetentionYears
        FROM (SELECT 1 AS One) AS d LEFT JOIN Seminary.Setting AS s ON s.SeminaryId = @SeminaryId;
    END
    ELSE IF @ActionId = 2   -- save year level
    BEGIN
        IF EXISTS (SELECT 1 FROM Seminary.YearLevel WHERE SeminaryId = @SeminaryId AND Name = @Name AND Id <> ISNULL(@Id, 0))
            SELECT -1 AS Result;
        ELSE IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Seminary.YearLevel (SeminaryId, Name, StageId, SortOrder, CreatedBy)
            SELECT @SeminaryId, @Name, @StageId, ISNULL(MAX(SortOrder), 0) + 1, @UserId FROM Seminary.YearLevel WHERE SeminaryId = @SeminaryId;
            DECLARE @NewYearLevel int = SCOPE_IDENTITY();
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 1, N'Year level added.');
            SELECT @NewYearLevel AS Result;
        END
        ELSE
        BEGIN
            UPDATE Seminary.YearLevel SET Name = @Name, StageId = @StageId, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND SeminaryId = @SeminaryId;
            IF @@ROWCOUNT = 0
                SELECT -6 AS Result;
            ELSE
            BEGIN
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 2, N'Year level changed.');
                SELECT @Id AS Result;
            END
        END
    END
    ELSE IF @ActionId = 3   -- delete year level
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Seminary.YearLevel WHERE Id = @Id AND SeminaryId = @SeminaryId)
            SELECT -6 AS Result;
        ELSE
        BEGIN
            BEGIN TRY
                DELETE FROM Seminary.YearLevel WHERE Id = @Id AND SeminaryId = @SeminaryId;
                ;WITH Ordered AS (SELECT SortOrder, ROW_NUMBER() OVER (ORDER BY SortOrder, Id) AS Position FROM Seminary.YearLevel WHERE SeminaryId = @SeminaryId)
                UPDATE Ordered SET SortOrder = Position WHERE SortOrder <> Position;
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 3, N'Year level deleted.');
                SELECT 1 AS Result;
            END TRY
            BEGIN CATCH
                IF ERROR_NUMBER() = 547 SELECT -7 AS Result; ELSE THROW;
            END CATCH
        END
    END
    ELSE IF @ActionId = 4   -- move year level
    BEGIN
        DECLARE @Current int = (SELECT SortOrder FROM Seminary.YearLevel WHERE Id = @Id AND SeminaryId = @SeminaryId);
        DECLARE @OtherId int = (SELECT TOP (1) Id FROM Seminary.YearLevel WHERE SeminaryId = @SeminaryId AND SortOrder = @Current + @Step);
        IF @Current IS NULL
            SELECT -6 AS Result;
        ELSE IF @OtherId IS NULL
            SELECT -8 AS Result;
        ELSE
        BEGIN
            BEGIN TRANSACTION;
            UPDATE Seminary.YearLevel SET SortOrder = @Current, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @OtherId;
            UPDATE Seminary.YearLevel SET SortOrder = @Current + @Step, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 5   -- save grade
    BEGIN
        IF EXISTS (SELECT 1 FROM Seminary.GradeScale WHERE SeminaryId = @SeminaryId AND Grade = @Grade AND Id <> ISNULL(@Id, 0))
            SELECT -1 AS Result;
        ELSE IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Seminary.GradeScale (SeminaryId, SortOrder, Grade, Description, IsPassing, CreatedBy)
            SELECT @SeminaryId, ISNULL(MAX(SortOrder), 0) + 1, @Grade, @Description, @IsPassing, @UserId FROM Seminary.GradeScale WHERE SeminaryId = @SeminaryId;
            DECLARE @NewGrade int = SCOPE_IDENTITY();
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 1, N'Grade added.');
            SELECT @NewGrade AS Result;
        END
        ELSE
        BEGIN
            UPDATE Seminary.GradeScale SET Grade = @Grade, Description = @Description, IsPassing = @IsPassing, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND SeminaryId = @SeminaryId;
            IF @@ROWCOUNT = 0
                SELECT -6 AS Result;
            ELSE
            BEGIN
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 2, N'Grade changed.');
                SELECT @Id AS Result;
            END
        END
    END
    ELSE IF @ActionId = 6   -- delete grade
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Seminary.GradeScale WHERE Id = @Id AND SeminaryId = @SeminaryId)
            SELECT -6 AS Result;
        ELSE
        BEGIN
            BEGIN TRY
                DELETE FROM Seminary.GradeScale WHERE Id = @Id AND SeminaryId = @SeminaryId;
                ;WITH Ordered AS (SELECT SortOrder, ROW_NUMBER() OVER (ORDER BY SortOrder, Id) AS Position FROM Seminary.GradeScale WHERE SeminaryId = @SeminaryId)
                UPDATE Ordered SET SortOrder = Position WHERE SortOrder <> Position;
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 3, N'Grade deleted.');
                SELECT 1 AS Result;
            END TRY
            BEGIN CATCH
                IF ERROR_NUMBER() = 547 SELECT -7 AS Result; ELSE THROW;
            END CATCH
        END
    END
    ELSE IF @ActionId = 7   -- save master value
    BEGIN
        IF EXISTS (SELECT 1 FROM Seminary.MasterValue WHERE SeminaryId = @SeminaryId AND MasterType = @MasterType AND Value = @Name AND Id <> ISNULL(@Id, 0))
            SELECT -1 AS Result;
        ELSE IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Seminary.MasterValue (SeminaryId, MasterType, Value, SortOrder, CreditCategory, IsRequired, IsConfidential, HasExpiry, AppliesTo, IsActive, CreatedBy)
            SELECT @SeminaryId, @MasterType, @Name, ISNULL(MAX(SortOrder), 0) + 1, CASE WHEN @MasterType = 1 THEN @CreditCategory END, ISNULL(@IsRequired, 0), ISNULL(@IsConfidential, 0),
                   ISNULL(@HasExpiry, 0), CASE WHEN @MasterType = 3 THEN @AppliesTo END, ISNULL(@IsActive, 1), @UserId
            FROM Seminary.MasterValue WHERE SeminaryId = @SeminaryId AND MasterType = @MasterType;
            DECLARE @NewValue int = SCOPE_IDENTITY();
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 1, N'List value added.');
            SELECT @NewValue AS Result;
        END
        ELSE
        BEGIN
            UPDATE Seminary.MasterValue
            SET Value = @Name, CreditCategory = CASE WHEN MasterType = 1 THEN @CreditCategory END, IsRequired = ISNULL(@IsRequired, 0), IsConfidential = ISNULL(@IsConfidential, 0),
                HasExpiry = ISNULL(@HasExpiry, 0), AppliesTo = CASE WHEN MasterType = 3 THEN @AppliesTo END, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND SeminaryId = @SeminaryId AND MasterType = @MasterType;
            IF @@ROWCOUNT = 0
                SELECT -6 AS Result;
            ELSE
            BEGIN
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 2, N'List value changed.');
                SELECT @Id AS Result;
            END
        END
    END
    ELSE IF @ActionId = 8   -- delete master value
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Seminary.MasterValue WHERE Id = @Id AND SeminaryId = @SeminaryId)
            SELECT -6 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM Seminary.MasterValue WHERE Id = @Id AND Code IS NOT NULL)
            SELECT -7 AS Result;
        ELSE
        BEGIN
            BEGIN TRY
                DELETE FROM Seminary.MasterValue WHERE Id = @Id AND SeminaryId = @SeminaryId;
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 3, N'List value deleted.');
                SELECT 1 AS Result;
            END TRY
            BEGIN CATCH
                IF ERROR_NUMBER() = 547 SELECT -7 AS Result; ELSE THROW;
            END CATCH
        END
    END
    ELSE IF @ActionId = 9   -- save settings
    BEGIN
        MERGE Seminary.Setting AS t
        USING (SELECT @SeminaryId AS SeminaryId) AS s ON t.SeminaryId = s.SeminaryId
        WHEN MATCHED THEN UPDATE SET PhilosophyCreditMinimum = @PhilosophyCreditMinimum, TheologyCreditMinimum = @TheologyCreditMinimum, RetentionYears = @RetentionYears,
                                     UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHEN NOT MATCHED THEN INSERT (SeminaryId, PhilosophyCreditMinimum, TheologyCreditMinimum, RetentionYears, UpdatedBy, UpdatedAt)
                              VALUES (@SeminaryId, @PhilosophyCreditMinimum, @TheologyCreditMinimum, @RetentionYears, @UserId, SYSUTCDATETIME());
        INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 2, N'Prerequisites and retention saved.');
        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
