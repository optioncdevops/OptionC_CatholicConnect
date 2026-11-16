-- The Staff screens of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md rows 3.7 and 3.8, phase 4): the staff of a diocese, managed by Diocese.usp_Staff_Manage. Replaces the legacy
-- [Diocese].[GetStaffDetails], [GetStaffDetailsById], [SaveStaffDetails] and [Parish].[DeleteUserProfileDetails]. Fixed against the legacy: state and country were swapped on insert, the photo was
-- erased on every edit, every save returned the whole user table (a trailing SELECT *), parish ids were passed as Int16, the "same as physical address" flag was inverted, the automatic code was
-- StaffPrefix + (count of every user + 1) with no uniqueness check, the list showed Admin accounts and hid staff with a diocese role of their own, and the delete took any user id of any diocese.
-- A staff member is a sign-in account of the diocese portal: the login, names, gender, primary role and flags are in dbo.UserDetails (HasDiocesePortalAccess = 1, ParishId stays NULL so the account is
-- a diocese user), every role in dbo.UserRole, the profile (prefix, middle name, birth date, blood group, contact e-mail, mobile, addresses, photo, notes, mission parish) in Diocese.Person
-- (script 082), and the staff record itself (the code, the parish the person works at) in the new Diocese.Staff. The password is encrypted in SQL Server (dbo.usp_Password_Encrypt, as 044 and 083).
-- Diocese.Staff: UserId (PK, the account), DioceseId, Code (nvarchar(15), unique per diocese among the live rows: UX_Staff_DioceseId_Code), ParishId (the parish the staff member works at,
-- informational: it does NOT make the account a parish user), IsDeleted, audit columns.
-- Roles a staff member may be given: the global Staff role (Id 7) and the roles this diocese added itself (dbo.Role RoleType 1 with DioceseId = the diocese, not deleted). Role 1 (Admin) is
-- never offered here (administrators are managed from User Rights, phase 7). The primary role must be one of the selected roles.
-- Diocese.usp_Staff_Manage: @ActionId, in ascending order with no gaps; every action is limited to @DioceseId (the signed-in user's, from the token, never the browser); @CallerId is the signed-in user:
--   1 = insert (DefaultNumber.One)    Result (one row, one column): the new UserId, or a code below. Code: typed (required) when Diocese.DioceseSetting.IsAutoCode = 0, else StaffPrefix + the
--                                     next number of Diocese.CodeCounter (CodeKind 4, never reused).
--   2 = update (Two)                  the account, the roles (replaced), the profile and the staff row; never the code, never the photo. Result 1, 0 not found (or not a staff member of
--                                     the diocese), or a code. A NULL @Password keeps the current one.
--   3 = delete (Three)                soft delete of Diocese.Staff, Diocese.Person and the account (IsDeleted = 1, IsActive = 0, audit user). Result 1, 0 not found, -2 own account.
--   4 = get by id (Four)              TWO result sets: (1) the staff member with the account and profile columns (no password), (2) the role ids. Empty when not found.
--   5 = get list (Five)               two result sets: the page, then TotalCount. Search: prefix of first name, last name, code or login e-mail. Sort: code, firstName, lastName, mobile,
--                                     email, isActive; default firstName, then Id.
--   6 = options (Six)                 eight result sets, in this order: roles offered (Id, Name), prefixes (1, 2, 3, 7 - the legacy default set), blood groups, parishes (Id, Name, City),
--                                     mission parishes (Id, ParishId, Name, City), countries, states, the code setting (IsAutoCode, Prefix).
--   7 = set photo (Seven)             one row Result / PreviousFileName: Result 1 with the file the API removes after the replacement (NULL when none), or 0 not found
--   8 = clear photo (Eight)           the same: Result 1 with the removed file, or 0 not found
--   9 = get photo name (Nine)         one row PhotoFileName (no row when the staff member is not found), for the image answer
-- Result codes of actions 1 and 2 (the Result column): -2 own account (the caller cannot lock or disable their own account), -3 code required (typed codes), -5 parish or mission parish not
-- valid (the mission parish must belong to the chosen parish), -6 a role is not offered to staff (or the list is empty, or the primary role is not in it), -7 state / country mismatch, -10 no login
-- e-mail, -11 a password is required (insert), -97 contact e-mail used by a live person of the diocese, -98 code already used in the diocese, -99 login e-mail used by a live account.
-- JSON parameter @RoleIds = [1, 2, ...] (role ids). @FileName of actions 7 and 8 is the stored name (a GUID plus the extension, chosen by the server).
-- Depends on: 005_dbo_UserDetails.sql, 007_Diocese_Setting.sql, 013_dbo_Parish.sql, 042_dbo_PasswordEncryption.sql, 082_Diocese_Person.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_Staff_DioceseId_Code (the code check and the sort by code), IX_Staff_DioceseId (the list scope), PK_UserDetails, UX_UserDetails_Email (the login check), UX_Person_ContactEmail,
-- IX_Role_DioceseId (the roles offered), PK_UserRole.
-- Plan check 2026-11-14 (db-plan-086-staff.sql, 100,000 rolled-back staff of one diocese, local SQL Express): list first page 211 ms (includes the compile), page 5000 111 ms, sort code 11 ms, lastName desc 128 ms,
-- email 61 ms, isActive 47 ms, mobile 68 ms, prefix search 137 ms, search with no match 380 ms, get by id 1 ms, options 3 ms. No index was added.

IF OBJECT_ID(N'Diocese.Staff', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.Staff
    (
        UserId    int          NOT NULL,
        DioceseId int          NOT NULL,
        Code      nvarchar(15) NOT NULL,
        ParishId  int          NULL,
        IsDeleted bit          NOT NULL CONSTRAINT DF_Staff_IsDeleted DEFAULT (0),
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_Staff_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int          NULL,
        UpdatedAt datetime2(3) NULL,
        CONSTRAINT PK_Staff PRIMARY KEY CLUSTERED (UserId),
        CONSTRAINT FK_Staff_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_Staff_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Staff_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_Staff_DioceseId_Code ON Diocese.Staff (DioceseId, Code) WHERE IsDeleted = 0;
    CREATE INDEX IX_Staff_DioceseId ON Diocese.Staff (DioceseId) INCLUDE (Code) WHERE IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Staff_Manage
    @ActionId             int,
    @DioceseId            int,
    @Id                   int           = NULL,
    @CallerId             int           = NULL,
    @Code                 nvarchar(15)  = NULL,
    @FirstName            nvarchar(100) = NULL,
    @LastName             nvarchar(100) = NULL,
    @Gender               tinyint       = NULL,
    @LoginEmail           nvarchar(255) = NULL,
    @Password             nvarchar(40)  = NULL,
    @IsLocked             bit           = NULL,
    @IsActive             bit           = NULL,
    @PrimaryRoleId        int           = NULL,
    @RoleIds              nvarchar(max) = NULL,
    @ParishId             int           = NULL,
    @MissionParishId      int           = NULL,
    @PrefixId             int           = NULL,
    @MiddleName           nvarchar(50)  = NULL,
    @BirthDate            date          = NULL,
    @BloodGroupId         int           = NULL,
    @ContactEmail         nvarchar(255) = NULL,
    @Mobile               nvarchar(20)  = NULL,
    @AddressLine1         nvarchar(255) = NULL,
    @AddressLine2         nvarchar(255) = NULL,
    @City                 nvarchar(100) = NULL,
    @StateId              int           = NULL,
    @ZipCode              nvarchar(10)  = NULL,
    @CountryId            int           = NULL,
    @MailingSameAsAddress bit           = NULL,
    @MailingAddressLine1  nvarchar(255) = NULL,
    @MailingAddressLine2  nvarchar(255) = NULL,
    @MailingCity          nvarchar(100) = NULL,
    @MailingStateId       int           = NULL,
    @MailingZipCode       nvarchar(10)  = NULL,
    @MailingCountryId     int           = NULL,
    @Notes                nvarchar(max) = NULL,
    @FileName             nvarchar(260) = NULL,
    @CreatedBy            int           = NULL,
    @UpdatedBy            int           = NULL,
    @PageNumber           int           = 1,
    @PageSize             int           = 10,
    @Search               nvarchar(100) = NULL,
    @SortBy               nvarchar(50)  = NULL,
    @SortDescending       bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 9
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @StaffRoleId int = 7, @DioceseRoleType tinyint = 1, @StaffCodeKind tinyint = 4, @Now datetime2(3) = SYSUTCDATETIME();

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @RoleIds IS NOT NULL AND ISJSON(@RoleIds) = 0
            THROW 50003, 'A JSON parameter is not valid JSON.', 1;

        DECLARE @Email nvarchar(255) = NULLIF(LTRIM(RTRIM(@LoginEmail)), N''), @CleanContactEmail nvarchar(255) = NULLIF(LTRIM(RTRIM(@ContactEmail)), N''),
                @CurrentUserId int, @CurrentEmail nvarchar(255), @HasPersonRow bit = 0, @IsAutoCode bit = 0, @Prefix nvarchar(15), @FinalCode nvarchar(15) = NULLIF(LTRIM(RTRIM(@Code)), N'');

        IF @ActionId = 2
        BEGIN
            SELECT @CurrentUserId = u.Id, @CurrentEmail = u.Email
            FROM Diocese.Staff AS s
            INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId AND u.IsDeleted = 0
            WHERE s.UserId = @Id AND s.DioceseId = @DioceseId AND s.IsDeleted = 0 AND u.DioceseId = @DioceseId;
            IF @@ROWCOUNT = 0
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END

            -- A caller cannot lock or disable their own account.
            IF @Id = @CallerId AND (ISNULL(@IsActive, 1) = 0 OR ISNULL(@IsLocked, 0) = 1)
            BEGIN
                SELECT -2 AS Result;
                RETURN;
            END
        END

        -- The roles: the staff role and the roles this diocese added; at least one; the primary one among them.
        DECLARE @Roles TABLE (RoleId int NOT NULL PRIMARY KEY);
        INSERT INTO @Roles (RoleId)
        SELECT DISTINCT TRY_CAST(j.value AS int) FROM OPENJSON(ISNULL(@RoleIds, N'[]')) AS j WHERE TRY_CAST(j.value AS int) IS NOT NULL;

        IF NOT EXISTS (SELECT 1 FROM @Roles)
           OR (SELECT COUNT(*) FROM OPENJSON(@RoleIds)) <> (SELECT COUNT(*) FROM @Roles)
           OR EXISTS (SELECT 1 FROM @Roles AS x
                      WHERE NOT EXISTS (SELECT 1 FROM dbo.Role AS r
                                        WHERE r.Id = x.RoleId AND r.IsDeleted = 0 AND (r.Id = @StaffRoleId OR (r.DioceseId = @DioceseId AND r.RoleType = @DioceseRoleType))))
           OR @PrimaryRoleId IS NULL OR @PrimaryRoleId NOT IN (SELECT RoleId FROM @Roles)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @ActionId = 1
        BEGIN
            SELECT @IsAutoCode = IsAutoCode, @Prefix = StaffPrefix FROM Diocese.DioceseSetting WHERE DioceseId = @DioceseId;
            IF @IsAutoCode = 0 AND @FinalCode IS NULL
            BEGIN
                SELECT -3 AS Result;
                RETURN;
            END

            IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Diocese.Staff WHERE DioceseId = @DioceseId AND Code = @FinalCode AND IsDeleted = 0)
            BEGIN
                SELECT -98 AS Result;
                RETURN;
            END
        END

        IF @Email IS NULL
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        IF @ActionId = 1 AND NULLIF(@Password, N'') IS NULL
        BEGIN
            SELECT -11 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = @Email AND IsDeleted = 0 AND (@CurrentUserId IS NULL OR Id <> @CurrentUserId))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @CleanContactEmail IS NOT NULL
           AND EXISTS (SELECT 1 FROM Diocese.Person WHERE DioceseId = @DioceseId AND ContactEmail = @CleanContactEmail AND IsDeleted = 0 AND (@CurrentUserId IS NULL OR UserId <> @CurrentUserId))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        IF (@ParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND DioceseId = @DioceseId AND MainParishId IS NULL AND IsDeleted = 0))
           OR (@MissionParishId IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @MissionParishId AND DioceseId = @DioceseId AND MainParishId IS NOT NULL AND IsDeleted = 0
                                                              AND (@ParishId IS NULL OR MainParishId = @ParishId)))
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @CountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId)
           OR @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId)
           OR ISNULL(@MailingSameAsAddress, 1) = 0
              AND (@MailingCountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @MailingCountryId)
                   OR @MailingStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @MailingStateId AND CountryId = @MailingCountryId))
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        DECLARE @PasswordEncrypted varbinary(512);
        IF NULLIF(@Password, N'') IS NOT NULL
            EXEC dbo.usp_Password_Encrypt @Password = @Password, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        IF @ActionId = 2 AND EXISTS (SELECT 1 FROM Diocese.Person WHERE UserId = @Id)
            SET @HasPersonRow = 1;
    END

    IF @ActionId = 1        -- insert
    BEGIN
        DECLARE @NewId int, @NextNumber int;

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Diocese.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE DioceseId = @DioceseId AND CodeKind = @StaffCodeKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Diocese.CodeCounter (DioceseId, CodeKind, LastNumber) VALUES (@DioceseId, @StaffCodeKind, @NextNumber);
                END

                SET @FinalCode = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));
            END

            -- A generated code that equals a code typed earlier is refused (the number stays used); nothing else is written then.
            IF EXISTS (SELECT 1 FROM Diocese.Staff WHERE DioceseId = @DioceseId AND Code = @FinalCode AND IsDeleted = 0)
                SET @NewId = -98;
            ELSE
            BEGIN
                INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, Gender, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, CreatedBy)
                VALUES (@DioceseId, NULL, @Email, @PasswordEncrypted, @FirstName, @LastName, @Gender, @PrimaryRoleId, ISNULL(@IsActive, 1), ISNULL(@IsLocked, 0), 1, @CreatedBy);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);

                INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy) SELECT @NewId, r.RoleId, @CreatedBy FROM @Roles AS r;

                INSERT INTO Diocese.Person (UserId, DioceseId, PrefixId, MiddleName, BirthDate, BloodGroupId, ContactEmail, Mobile, MissionParishId, AddressLine1, AddressLine2, City, StateId, ZipCode,
                                            CountryId, MailingSameAsAddress, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId, Notes, CreatedBy)
                VALUES (@NewId, @DioceseId, @PrefixId, @MiddleName, @BirthDate, @BloodGroupId, @CleanContactEmail, @Mobile, @MissionParishId, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode,
                        @CountryId, ISNULL(@MailingSameAsAddress, 1),
                        CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine1 END, CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine2 END,
                        CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCity END, CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingStateId END,
                        CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingZipCode END, CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCountryId END, @Notes, @CreatedBy);

                INSERT INTO Diocese.Staff (UserId, DioceseId, Code, ParishId, CreatedBy) VALUES (@NewId, @DioceseId, @FinalCode, @ParishId, @CreatedBy);
            END

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            -- A unique index refused a row that appeared after the check (a parallel writer).
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Person_ContactEmail%' THEN -97 WHEN ERROR_MESSAGE() LIKE N'%UX_Staff_DioceseId_Code%' THEN -98 ELSE -99 END AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE dbo.UserDetails
            SET FirstName = ISNULL(@FirstName, FirstName), LastName = @LastName, Gender = @Gender, Email = @Email, PrimaryRoleId = @PrimaryRoleId, IsActive = ISNULL(@IsActive, IsActive),
                IsLocked = ISNULL(@IsLocked, IsLocked), HasDiocesePortalAccess = 1, PasswordEncrypted = ISNULL(@PasswordEncrypted, PasswordEncrypted), UpdatedBy = @UpdatedBy, UpdatedAt = @Now
            WHERE Id = @Id;

            DELETE FROM dbo.UserRole WHERE UserId = @Id AND RoleId NOT IN (SELECT RoleId FROM @Roles);
            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy)
            SELECT @Id, r.RoleId, @UpdatedBy FROM @Roles AS r WHERE NOT EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = @Id AND ur.RoleId = r.RoleId);

            IF @HasPersonRow = 0
                INSERT INTO Diocese.Person (UserId, DioceseId, CreatedBy) VALUES (@Id, @DioceseId, @UpdatedBy);

            UPDATE Diocese.Person
            SET PrefixId = @PrefixId, MiddleName = @MiddleName, BirthDate = @BirthDate, BloodGroupId = @BloodGroupId, ContactEmail = @CleanContactEmail, Mobile = @Mobile,
                MissionParishId = @MissionParishId, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId,
                MailingSameAsAddress = ISNULL(@MailingSameAsAddress, 1),
                MailingAddressLine1 = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine1 END,
                MailingAddressLine2 = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine2 END,
                MailingCity = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCity END,
                MailingStateId = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingStateId END,
                MailingZipCode = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingZipCode END,
                MailingCountryId = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCountryId END,
                Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = @Now
            WHERE UserId = @Id;

            UPDATE Diocese.Staff SET ParishId = @ParishId, UpdatedBy = @UpdatedBy, UpdatedAt = @Now WHERE UserId = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Person_ContactEmail%' THEN -97 ELSE -99 END AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Diocese.Staff WHERE UserId = @Id AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @Id = @CallerId
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            UPDATE Diocese.Staff SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = @Now WHERE UserId = @Id;
            UPDATE Diocese.Person SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = @Now WHERE UserId = @Id;
            UPDATE dbo.UserDetails SET IsDeleted = 1, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = @Now WHERE Id = @Id;
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id: the staff member, then the role ids
    BEGIN
        SELECT u.Id, s.Code, u.FirstName, u.LastName, u.Gender, u.Email, u.PrimaryRoleId, u.IsActive, u.IsLocked, s.ParishId,
               pe.PrefixId, pe.MiddleName, pe.BirthDate, pe.BloodGroupId, pe.ContactEmail, pe.Mobile, pe.MissionParishId,
               pe.AddressLine1, pe.AddressLine2, pe.City, pe.StateId, pe.ZipCode, pe.CountryId, ISNULL(pe.MailingSameAsAddress, CAST(1 AS bit)) AS MailingSameAsAddress,
               pe.MailingAddressLine1, pe.MailingAddressLine2, pe.MailingCity, pe.MailingStateId, pe.MailingZipCode, pe.MailingCountryId,
               pe.PhotoFileName, pe.Notes
        FROM Diocese.Staff AS s
        INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId AND u.IsDeleted = 0 AND u.DioceseId = @DioceseId
        LEFT JOIN Diocese.Person AS pe ON pe.UserId = s.UserId
        WHERE s.UserId = @Id AND s.DioceseId = @DioceseId AND s.IsDeleted = 0;

        SELECT ur.RoleId
        FROM dbo.UserRole AS ur
        INNER JOIN Diocese.Staff AS s ON s.UserId = ur.UserId AND s.DioceseId = @DioceseId AND s.IsDeleted = 0
        WHERE ur.UserId = @Id
        ORDER BY ur.RoleId;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'code'
            INSERT INTO @Page (Id)
            SELECT s.UserId
            FROM Diocese.Staff AS s
            INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
            WHERE s.DioceseId = @DioceseId AND s.IsDeleted = 0
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR s.Code LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN s.Code END ASC, CASE WHEN @SortDescending = 1 THEN s.Code END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'mobile'
            INSERT INTO @Page (Id)
            SELECT s.UserId
            FROM Diocese.Staff AS s
            INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
            LEFT JOIN Diocese.Person AS pe ON pe.UserId = s.UserId
            WHERE s.DioceseId = @DioceseId AND s.IsDeleted = 0
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR s.Code LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN pe.Mobile END ASC, CASE WHEN @SortDescending = 1 THEN pe.Mobile END DESC, s.UserId ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy IN (N'lastName', N'email', N'isActive')
            INSERT INTO @Page (Id)
            SELECT s.UserId
            FROM Diocese.Staff AS s
            INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
            WHERE s.DioceseId = @DioceseId AND s.IsDeleted = 0
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR s.Code LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'lastName' AND @SortDescending = 0 THEN u.LastName END ASC,
                     CASE WHEN @SortBy = N'lastName' AND @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
                     CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
                     CASE WHEN @SortBy = N'isActive' AND @SortDescending = 0 THEN u.IsActive END ASC,
                     CASE WHEN @SortBy = N'isActive' AND @SortDescending = 1 THEN u.IsActive END DESC,
                     s.UserId ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT s.UserId
            FROM Diocese.Staff AS s
            INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
            WHERE s.DioceseId = @DioceseId AND s.IsDeleted = 0
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR s.Code LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC, s.UserId ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT u.Id, s.Code, u.FirstName, u.LastName, pe.Mobile, u.Email, u.IsActive
        FROM @Page AS pg
        INNER JOIN Diocese.Staff AS s ON s.UserId = pg.Id
        INNER JOIN dbo.UserDetails AS u ON u.Id = pg.Id
        LEFT JOIN Diocese.Person AS pe ON pe.UserId = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Staff AS s
        INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
        WHERE s.DioceseId = @DioceseId AND s.IsDeleted = 0
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR s.Code LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options, eight result sets in a fixed order
    BEGIN
        SELECT r.Id, r.Name FROM dbo.Role AS r
        WHERE r.IsDeleted = 0 AND (r.Id = @StaffRoleId OR (r.DioceseId = @DioceseId AND r.RoleType = @DioceseRoleType))
        ORDER BY r.Name, r.Id;

        SELECT p.Id, p.Name FROM dbo.Prefix AS p WHERE p.IsActive = 1 AND p.Id IN (1, 2, 3, 7) ORDER BY p.Name, p.Id;

        SELECT b.Id, b.Name FROM dbo.BloodGroup AS b WHERE b.IsActive = 1 ORDER BY b.Id;

        SELECT p.Id, p.Name, p.City FROM dbo.Parish AS p WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0 ORDER BY p.Name, p.Id;

        SELECT m.Id, m.MainParishId AS ParishId, m.Name, m.City
        FROM dbo.Parish AS m
        WHERE m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0
        ORDER BY m.Name, m.Id;

        SELECT c.Id, c.Name FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Name, c.Id;

        SELECT s.Id, s.CountryId, s.Name FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;

        SELECT ISNULL(st.IsAutoCode, CAST(0 AS bit)) AS IsAutoCode, st.StaffPrefix AS Prefix
        FROM (SELECT @DioceseId AS DioceseId) AS d
        LEFT JOIN Diocese.DioceseSetting AS st ON st.DioceseId = d.DioceseId;
    END
    ELSE IF @ActionId = 7 OR @ActionId = 8   -- set / clear the photo
    BEGIN
        DECLARE @Previous nvarchar(260), @Rows int;

        UPDATE pe
        SET @Previous = pe.PhotoFileName, pe.PhotoFileName = CASE WHEN @ActionId = 7 THEN @FileName ELSE NULL END, pe.UpdatedBy = @UpdatedBy, pe.UpdatedAt = @Now
        FROM Diocese.Person AS pe
        INNER JOIN Diocese.Staff AS s ON s.UserId = pe.UserId AND s.DioceseId = @DioceseId AND s.IsDeleted = 0
        WHERE pe.UserId = @Id AND pe.IsDeleted = 0;
        SET @Rows = @@ROWCOUNT;

        SELECT @Rows AS Result, CASE WHEN @Rows = 0 THEN NULL ELSE @Previous END AS PreviousFileName;
    END
    ELSE IF @ActionId = 9   -- photo name
    BEGIN
        SELECT pe.PhotoFileName
        FROM Diocese.Person AS pe
        INNER JOIN Diocese.Staff AS s ON s.UserId = pe.UserId AND s.DioceseId = @DioceseId AND s.IsDeleted = 0
        WHERE pe.UserId = @Id AND pe.IsDeleted = 0;
    END
END
GO
