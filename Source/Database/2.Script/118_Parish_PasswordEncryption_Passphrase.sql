-- Re-creates the three Parish procedures that opened PasswordKey themselves, so they encrypt with dbo.fn_PasswordEncrypt (the key kept
-- inside the function, script 042 rewritten and script 117, owner request 2026-11-17). The only change in each body: the lines
-- OPEN SYMMETRIC KEY PasswordKey ... / CLOSE SYMMETRIC KEY PasswordKey are gone and ENCRYPTBYKEY(KEY_GUID(N'PasswordKey'), x) is now
-- dbo.fn_PasswordEncrypt(x). Everything else is the text of the latest version:
--   Parish.usp_Family_Manage        084_Parish_BaseCommunityProgram.sql (ActionId 1 adds the family with its members and their sign-ins)
--   Parish.usp_StaffImport_Manage   075_Parish_Import.sql (ActionId 1 stores the uploaded rows with the encrypted passwords)
--   Parish.usp_FamilyImport_Manage  075_Parish_Import.sql (ActionId 1 stores the uploaded members with the encrypted passwords)
-- ActionIds, indexes and plan checks: unchanged, as in those scripts (a scalar function per row in place of a built-in per row).
-- Depends on: 042 / 117 (dbo.fn_PasswordEncrypt), 075, 084. Safe to run more than once. Run with sqlcmd -C -I -b, right after 117.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_Family_Manage
    @ActionId                int,
    @ParishId                int,
    @UserId                  int                     = NULL,
    @RoleId                  int                     = NULL,
    @Id                      int                     = NULL,
    @Code                    nvarchar(20)            = NULL,
    @Name                    nvarchar(100)           = NULL,
    @HomePhone               nvarchar(20)            = NULL,
    @Email                   nvarchar(255)           = NULL,
    @HeadMemberId            int                     = NULL,
    @MissionParishId         int                     = NULL,
    @BaseCommunityId         int                     = NULL,
    @AddressLine1            nvarchar(255)           = NULL,
    @AddressLine2            nvarchar(255)           = NULL,
    @City                    nvarchar(100)           = NULL,
    @StateId                 int                     = NULL,
    @ZipCode                 nvarchar(10)            = NULL,
    @CountryId               int                     = NULL,
    @IsMailingSameAsPhysical bit                     = 1,
    @MailingAddressLine1     nvarchar(255)           = NULL,
    @MailingAddressLine2     nvarchar(255)           = NULL,
    @MailingCity             nvarchar(100)           = NULL,
    @MailingStateId          int                     = NULL,
    @MailingZipCode          nvarchar(10)            = NULL,
    @MailingCountryId        int                     = NULL,
    @IsActive                bit                     = 1,
    @Members                 Parish.FamilyMemberType READONLY,
    @CreatedBy               int                     = NULL,
    @UpdatedBy               int                     = NULL,
    @PageNumber              int                     = 1,
    @PageSize                int                     = 10,
    @Search                  nvarchar(100)           = NULL,
    @SortBy                  nvarchar(50)            = NULL,
    @SortDescending          bit                     = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MemberRoleId int = 10, @FamilyKind tinyint = 1, @MemberKind tinyint = 2;
    DECLARE @DioceseId int, @ParishCountryId int, @ParishStateId int, @IsAutoCode bit, @FamilyPrefix nvarchar(15), @MemberPrefix nvarchar(15);

    SELECT @DioceseId = p.DioceseId, @ParishCountryId = p.CountryId, @ParishStateId = p.StateId, @IsAutoCode = ISNULL(ps.IsAutomaticCode, 1),
           @FamilyPrefix = ps.FamilyCodePrefix, @MemberPrefix = ps.MemberCodePrefix
    FROM dbo.Parish AS p
         LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
    WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MissionParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @MissionParishId AND MainParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        -- A live base community of the parish; an inactive one only when the family already belongs to it.
        IF @BaseCommunityId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.BaseCommunity AS b
                                                        WHERE b.Id = @BaseCommunityId AND b.ParishId = @ParishId AND b.IsDeleted = 0
                                                          AND (b.IsActive = 1 OR EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @Id AND BaseCommunityId = @BaseCommunityId)))
        BEGIN
            SELECT -16 AS Result;
            RETURN;
        END

        IF (@StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1))
           OR (@IsMailingSameAsPhysical = 0 AND @MailingStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @MailingStateId AND CountryId = @MailingCountryId AND IsActive = 1))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF (@StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1))
           OR (@IsMailingSameAsPhysical = 0 AND @MailingStateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @MailingCountryId AND IsActive = 1))
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Family WHERE Email = @Email AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        IF @IsMailingSameAsPhysical = 1
        BEGIN
            SELECT @MailingAddressLine1 = NULL, @MailingAddressLine2 = NULL, @MailingCity = NULL, @MailingStateId = NULL, @MailingZipCode = NULL, @MailingCountryId = NULL;
        END
    END

    IF @ActionId = 1
    BEGIN
        IF @IsAutoCode = 0 AND (@Code IS NULL OR LTRIM(RTRIM(@Code)) = N'')
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Family WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Members)
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM @Members WHERE Code IS NULL OR LTRIM(RTRIM(Code)) = N'')
        BEGIN
            SELECT -12 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND (EXISTS (SELECT 1 FROM @Members GROUP BY Code HAVING COUNT(1) > 1)
                                OR EXISTS (SELECT 1 FROM @Members AS m INNER JOIN Parish.Member AS x ON x.ParishId = @ParishId AND x.Code = m.Code AND x.IsDeleted = 0))
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Members WHERE HasPortalAccess = 1 AND (LoginEmail IS NULL OR LTRIM(RTRIM(LoginEmail)) = N'' OR Password IS NULL OR LTRIM(RTRIM(Password)) = N''))
        BEGIN
            SELECT -11 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Members WHERE HasPortalAccess = 1 GROUP BY LoginEmail HAVING COUNT(1) > 1)
           OR EXISTS (SELECT 1 FROM @Members AS m INNER JOIN dbo.UserDetails AS u ON u.Email = m.LoginEmail AND u.IsDeleted = 0 WHERE m.HasPortalAccess = 1)
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END

        DECLARE @Logins TABLE (RowNo int NOT NULL PRIMARY KEY, UserId int NOT NULL);
        DECLARE @Inserted TABLE (RowNo int NOT NULL PRIMARY KEY, MemberId int NOT NULL, IsHead bit NOT NULL);
        DECLARE @FamilyId int, @NextNumber int, @MemberCount int = (SELECT COUNT(1) FROM @Members), @LastMemberNumber int;

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @FamilyKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @FamilyKind, @NextNumber);
                END

                SET @Code = ISNULL(@FamilyPrefix, N'') + CAST(@NextNumber AS nvarchar(10));

                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @LastMemberNumber = LastNumber = LastNumber + @MemberCount
                WHERE ParishId = @ParishId AND CodeKind = @MemberKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @LastMemberNumber = @MemberCount;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @MemberKind, @LastMemberNumber);
                END
            END

            INSERT INTO Parish.Family (ParishId, MissionParishId, BaseCommunityId, Code, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                                       IsMailingSameAsPhysical, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId,
                                       IsActive, InactiveOn, CreatedBy)
            VALUES (@ParishId, @MissionParishId, @BaseCommunityId, @Code, @Name, @HomePhone, @Email, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId,
                    @IsMailingSameAsPhysical, @MailingAddressLine1, @MailingAddressLine2, @MailingCity, @MailingStateId, @MailingZipCode, @MailingCountryId,
                    @IsActive, CASE WHEN @IsActive = 0 THEN CAST(SYSUTCDATETIME() AS date) END, @CreatedBy);
            SET @FamilyId = CAST(SCOPE_IDENTITY() AS int);

            MERGE dbo.UserDetails AS target
            USING (SELECT RowNo, LoginEmail, Password, FirstName, LastName FROM @Members WHERE HasPortalAccess = 1) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasParishPortalAccess, CreatedBy)
                VALUES (@DioceseId, @ParishId, source.LoginEmail, dbo.fn_PasswordEncrypt(source.Password), source.FirstName, source.LastName, @MemberRoleId, @IsActive, 0, 0, 1, @CreatedBy)
            OUTPUT source.RowNo, inserted.Id INTO @Logins (RowNo, UserId);

            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy)
            SELECT UserId, @MemberRoleId, @CreatedBy FROM @Logins;

            MERGE Parish.Member AS target
            USING (SELECT m.RowNo, m.IsHead, l.UserId,
                          CASE WHEN @IsAutoCode = 1 THEN ISNULL(@MemberPrefix, N'') + CAST(@LastMemberNumber - @MemberCount + ROW_NUMBER() OVER (ORDER BY m.RowNo) AS nvarchar(10)) ELSE m.Code END AS Code,
                          m.PrefixId, m.FirstName, m.MiddleName, m.LastName, m.DateOfBirth, m.Gender, m.IsHispanic, m.EthnicityId, m.RelationshipTypeId, m.Email, m.Mobile,
                          m.BloodGroupId, m.MaritalStatus, m.HasPortalAccess
                   FROM @Members AS m
                        LEFT JOIN @Logins AS l ON l.RowNo = m.RowNo) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (ParishId, FamilyId, UserId, Code, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, Gender, IsHispanic, EthnicityId, RelationshipTypeId, Email, Mobile,
                        BloodGroupId, MaritalStatus, HasPortalAccess, IsActive, CreatedBy)
                VALUES (@ParishId, @FamilyId, source.UserId, source.Code, source.PrefixId, source.FirstName, NULLIF(source.MiddleName, N''), source.LastName, source.DateOfBirth, source.Gender,
                        source.IsHispanic, source.EthnicityId, source.RelationshipTypeId, NULLIF(source.Email, N''), source.Mobile, source.BloodGroupId, source.MaritalStatus,
                        source.HasPortalAccess, @IsActive, @CreatedBy)
            OUTPUT source.RowNo, inserted.Id, source.IsHead INTO @Inserted (RowNo, MemberId, IsHead);

            INSERT INTO Parish.MemberSacrament (MemberId, UpdatedBy)
            SELECT MemberId, @CreatedBy FROM @Inserted;

            UPDATE Parish.Family
            SET HeadMemberId = (SELECT TOP (1) MemberId FROM @Inserted ORDER BY IsHead DESC, RowNo)
            WHERE Id = @FamilyId;

            COMMIT TRANSACTION;
            SELECT @FamilyId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF @HeadMemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @HeadMemberId AND FamilyId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            -- A family that leaves its base community gives up the presidency there.
            UPDATE b
            SET b.PresidentMemberId = NULL, b.UpdatedBy = @UpdatedBy, b.UpdatedAt = SYSUTCDATETIME()
            FROM Parish.BaseCommunity AS b
                 INNER JOIN Parish.Family AS f ON f.Id = @Id AND f.BaseCommunityId = b.Id
                 INNER JOIN Parish.Member AS m ON m.Id = b.PresidentMemberId AND m.FamilyId = f.Id
            WHERE b.Id <> ISNULL(@BaseCommunityId, 0);

            UPDATE Parish.Family
            SET MissionParishId = @MissionParishId, BaseCommunityId = @BaseCommunityId, Name = @Name, HomePhone = @HomePhone, Email = @Email, HeadMemberId = ISNULL(@HeadMemberId, HeadMemberId),
                AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId,
                IsMailingSameAsPhysical = @IsMailingSameAsPhysical, MailingAddressLine1 = @MailingAddressLine1, MailingAddressLine2 = @MailingAddressLine2,
                MailingCity = @MailingCity, MailingStateId = @MailingStateId, MailingZipCode = @MailingZipCode, MailingCountryId = @MailingCountryId,
                InactiveOn = CASE WHEN @IsActive = 1 THEN NULL WHEN IsActive = 1 THEN CAST(SYSUTCDATETIME() AS date) ELSE InactiveOn END,
                IsActive = @IsActive, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            UPDATE Parish.Member
            SET IsActive = @IsActive, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE FamilyId = @Id AND IsDeleted = 0 AND IsActive <> @IsActive;

            UPDATE u
            SET u.IsActive = CASE WHEN @IsActive = 1 AND m.IsArchived = 0 THEN 1 ELSE 0 END, u.UpdatedBy = @UpdatedBy, u.UpdatedAt = SYSUTCDATETIME()
            FROM dbo.UserDetails AS u
                 INNER JOIN Parish.Member AS m ON m.UserId = u.Id
            WHERE m.FamilyId = @Id AND m.IsDeleted = 0 AND u.IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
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
        IF NOT EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Member WHERE FamilyId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE Parish.Family
        SET IsDeleted = 1, DeletedAt = SYSUTCDATETIME(), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id;

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT f.Id, f.Code, f.Name, f.HomePhone, f.Email, f.HeadMemberId, LTRIM(RTRIM(ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N''))) AS HeadName,
               f.MissionParishId, mp.Name AS MissionParishName, f.BaseCommunityId, bc.Name AS BaseCommunityName, f.RegisteredOn, f.AddressLine1, f.AddressLine2, f.City, f.StateId, s.Name AS StateName, f.ZipCode,
               f.CountryId, c.Name AS CountryName, f.IsMailingSameAsPhysical, f.MailingAddressLine1, f.MailingAddressLine2, f.MailingCity, f.MailingStateId,
               ms.Name AS MailingStateName, f.MailingZipCode, f.MailingCountryId, mc.Name AS MailingCountryName, f.IsActive, f.InactiveOn
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
             LEFT JOIN dbo.Parish AS mp ON mp.Id = f.MissionParishId
             LEFT JOIN Parish.BaseCommunity AS bc ON bc.Id = f.BaseCommunityId
             LEFT JOIN dbo.State AS s ON s.Id = f.StateId
             INNER JOIN dbo.Country AS c ON c.Id = f.CountryId
             LEFT JOIN dbo.State AS ms ON ms.Id = f.MailingStateId
             LEFT JOIN dbo.Country AS mc ON mc.Id = f.MailingCountryId
        WHERE f.Id = @Id AND f.ParishId = @ParishId AND f.IsDeleted = 0;

        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) AS FullName, m.DateOfBirth, m.RelationshipTypeId,
               r.Name AS RelationshipName, m.Mobile, m.IsActive, m.IsArchived, m.HasPortalAccess, CAST(CASE WHEN m.Id = f.HeadMemberId THEN 1 ELSE 0 END AS bit) AS IsHead
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
        WHERE m.FamilyId = @Id AND f.ParishId = @ParishId AND m.IsDeleted = 0
        ORDER BY IsHead DESC, m.LastName, m.FirstName, m.Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT f.Id
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR f.Id = @OwnFamilyId)
          AND (@Search IS NULL OR f.Name LIKE @Search + N'%' OR f.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN f.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN f.Code END DESC,
                 CASE WHEN @SortBy = N'headName' AND @SortDescending = 0 THEN h.LastName END ASC,
                 CASE WHEN @SortBy = N'headName' AND @SortDescending = 1 THEN h.LastName END DESC,
                 CASE WHEN @SortBy = N'registeredOn' AND @SortDescending = 0 THEN f.RegisteredOn END ASC,
                 CASE WHEN @SortBy = N'registeredOn' AND @SortDescending = 1 THEN f.RegisteredOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN f.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN f.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN f.Name END DESC,
                 f.Name ASC,
                 f.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT f.Id, f.Code, f.Name, f.HomePhone, LTRIM(RTRIM(ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N''))) AS HeadName,
               (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0) AS MemberCount, f.RegisteredOn, f.IsActive, mp.Name AS MissionParishName
        FROM @Page AS pg
             INNER JOIN Parish.Family AS f ON f.Id = pg.Id
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
             LEFT JOIN dbo.Parish AS mp ON mp.Id = f.MissionParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR f.Id = @OwnFamilyId)
          AND (@Search IS NULL OR f.Name LIKE @Search + N'%' OR f.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT mp.Id, mp.Name FROM dbo.Parish AS mp WHERE mp.MainParishId = @ParishId AND mp.IsDeleted = 0 ORDER BY mp.Name, mp.Id;

        SELECT c.Id AS CountryId, c.Name AS CountryName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;

        SELECT ISNULL(@IsAutoCode, CAST(1 AS bit)) AS IsAutoCode, @FamilyPrefix AS FamilyCodePrefix, @MemberPrefix AS MemberCodePrefix, @ParishCountryId AS ParishCountryId, @ParishStateId AS ParishStateId;

        SELECT Id, Name FROM dbo.Prefix WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM dbo.Ethnicity WHERE IsActive = 1 ORDER BY Name, Id;
        SELECT Id, Code, Name FROM dbo.BloodGroup WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM Parish.RelationshipType WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM Parish.BaseCommunity WHERE ParishId = @ParishId AND IsDeleted = 0 AND IsActive = 1 ORDER BY Name, Id;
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
        DECLARE @Prefix nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        SELECT r.RowNo, r.Code, r.Prefix, r.FirstName, r.MiddleName, r.LastName, r.Gender, r.DateOfBirth, r.BloodGroup, r.MissionParish, r.Mobile, r.Email,
               r.AddressLine1, r.AddressLine2, r.City, r.State, r.ZipCode, r.Country, r.LoginEmail, r.ErrorFlags
        FROM Parish.StaffImportRow AS r
        WHERE r.BatchId = @PendingId
          AND (@HasErrors IS NULL OR r.HasError = @HasErrors)
          AND (@Prefix IS NULL OR r.LastName LIKE @Prefix OR r.FirstName LIKE @Prefix OR r.LoginEmail LIKE @Prefix)
        ORDER BY CASE WHEN @SortDescending = 1 THEN r.RowNo END DESC, r.RowNo
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StaffImportRow AS r
        WHERE r.BatchId = @PendingId
          AND (@HasErrors IS NULL OR r.HasError = @HasErrors)
          AND (@Prefix IS NULL OR r.LastName LIKE @Prefix OR r.FirstName LIKE @Prefix OR r.LoginEmail LIKE @Prefix)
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
        DECLARE @Prefix nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        IF @ActionId = 5
        BEGIN
            SELECT f.RowNo, f.FamilyRef, f.Code, f.Name, f.HomePhone, f.Email, f.MissionParish, f.AddressLine1, f.AddressLine2, f.City, f.State, f.ZipCode, f.Country, f.ErrorFlags
            FROM Parish.FamilyImportFamily AS f
            WHERE f.BatchId = @PendingId
              AND (@HasErrors IS NULL OR f.HasError = @HasErrors)
              AND (@Prefix IS NULL OR f.Name LIKE @Prefix OR f.FamilyRef LIKE @Prefix)
            ORDER BY CASE WHEN @SortDescending = 1 THEN f.RowNo END DESC, f.RowNo
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount
            FROM Parish.FamilyImportFamily AS f
            WHERE f.BatchId = @PendingId
              AND (@HasErrors IS NULL OR f.HasError = @HasErrors)
              AND (@Prefix IS NULL OR f.Name LIKE @Prefix OR f.FamilyRef LIKE @Prefix)
            OPTION (RECOMPILE);
            RETURN;
        END

        SELECT m.RowNo, m.FamilyRef, m.Code, m.IsHead, m.Prefix, m.FirstName, m.MiddleName, m.LastName, m.DateOfBirth, m.Gender, m.Hispanic, m.Ethnicity, m.Relationship,
               m.Email, m.Mobile, m.BloodGroup, m.MaritalStatus, m.SignInAccess, m.LoginEmail, m.ErrorFlags
        FROM Parish.FamilyImportMember AS m
        WHERE m.BatchId = @PendingId
          AND (@HasErrors IS NULL OR m.HasError = @HasErrors)
          AND (@Prefix IS NULL OR m.LastName LIKE @Prefix OR m.FirstName LIKE @Prefix OR m.FamilyRef LIKE @Prefix)
        ORDER BY CASE WHEN @SortDescending = 1 THEN m.RowNo END DESC, m.RowNo
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.FamilyImportMember AS m
        WHERE m.BatchId = @PendingId
          AND (@HasErrors IS NULL OR m.HasError = @HasErrors)
          AND (@Prefix IS NULL OR m.LastName LIKE @Prefix OR m.FirstName LIKE @Prefix OR m.FamilyRef LIKE @Prefix)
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
