-- Parish family, member and staff lists: the search box matches every column the grid shows, not only the start of the name or the id.
-- Procedures (ActionId 5 and 9, list): usp_Family_Manage, usp_Member_Manage (active and archived grids), usp_Staff_Manage (active and archived grids).
-- @Search now matches, anywhere in the text and in any case (same method as script 168, wildcards of the typed text escaped):
--   Family: id (code), family name, head ("Last, First" as the grid prints it), the number of members, home phone, registered-on date (MM/DD/YYYY), status text (Active / Inactive).
--   Member (active): id, name as the grid shows it ("Last, First Middle"), family id, family name, mobile number, registered-on date, status text (Active / Inactive).
--   Member (archived): id, name, family id, family name, role ("Member"), date of birth, mobile number, archived-on date.
--   Staff (active): id, name, mobile number, email (the contact email, else the sign-in email, as the grid shows), primary role, created date, status text (Active / Disabled).
--   Staff (archived): id, name, role, mobile number, archived-on date.
-- The page and the count use the same predicate. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in scripts 065, 066, 070 and 118.
-- The parish scope, the archive flag and the own-family filter stay first, so the scan stays bounded to one parish.
-- Cost: a contains-match cannot use an index seek; a parish holds some thousands of members, so check the plan on realistic volume (the member list is the biggest one).
-- Depends on: 118_Parish_PasswordEncryption_Passphrase.sql (family), 066_Parish_Member.sql, 070_Parish_Staff.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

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
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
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
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR f.HomePhone LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.Member AS sh WHERE sh.Id = f.HeadMemberId AND LTRIM(RTRIM(ISNULL(sh.LastName, N'') + N', ' + ISNULL(sh.FirstName, N''))) LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.Member AS sc WHERE sc.FamilyId = f.Id AND sc.IsDeleted = 0) AS nvarchar(20)) LIKE @SearchPattern
               OR CONVERT(varchar(10), f.RegisteredOn, 101) LIKE @SearchPattern OR CASE WHEN f.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern)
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
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR f.HomePhone LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.Member AS sh WHERE sh.Id = f.HeadMemberId AND LTRIM(RTRIM(ISNULL(sh.LastName, N'') + N', ' + ISNULL(sh.FirstName, N''))) LIKE @SearchPattern)
               OR CAST((SELECT COUNT(1) FROM Parish.Member AS sc WHERE sc.FamilyId = f.Id AND sc.IsDeleted = 0) AS nvarchar(20)) LIKE @SearchPattern
               OR CONVERT(varchar(10), f.RegisteredOn, 101) LIKE @SearchPattern OR CASE WHEN f.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern)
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

CREATE OR ALTER PROCEDURE Parish.usp_Member_Manage
    @ActionId            int,
    @ParishId            int,
    @UserId              int           = NULL,
    @RoleId              int           = NULL,
    @Id                  int           = NULL,
    @FamilyId            int           = NULL,
    @Code                nvarchar(20)  = NULL,
    @PrefixId            int           = NULL,
    @FirstName           nvarchar(100) = NULL,
    @MiddleName          nvarchar(100) = NULL,
    @LastName            nvarchar(100) = NULL,
    @DateOfBirth         date          = NULL,
    @Gender              tinyint       = NULL,
    @IsHispanic          bit           = NULL,
    @EthnicityId         int           = NULL,
    @RelationshipTypeId  int           = NULL,
    @Email               nvarchar(255) = NULL,
    @Mobile              nvarchar(20)  = NULL,
    @BloodGroupId        int           = NULL,
    @MaritalStatus       tinyint       = NULL,
    @StudyLevelId        int           = NULL,
    @ProgramId           int           = NULL,
    @OccupationId        int           = NULL,
    @AnnualIncome        decimal(18,2) = NULL,
    @IsActive            bit           = 1,
    @HasPortalAccess     bit           = 0,
    @LoginEmail          nvarchar(255) = NULL,
    @Password            nvarchar(40)  = NULL,
    @PhotoFileName       nvarchar(255) = NULL,
    @RemovePhoto         bit           = 0,
    @BaptismDate         date          = NULL,
    @BaptismGodfather    nvarchar(50)  = NULL,
    @BaptismGodmother    nvarchar(50)  = NULL,
    @BaptismParish       nvarchar(150) = NULL,
    @BaptismPastor       nvarchar(50)  = NULL,
    @BaptismPlace        nvarchar(150) = NULL,
    @EucharistDate       date          = NULL,
    @EucharistParish     nvarchar(150) = NULL,
    @EucharistPastor     nvarchar(50)  = NULL,
    @EucharistPlace      nvarchar(150) = NULL,
    @ConfirmationDate    date          = NULL,
    @ConfirmationParish  nvarchar(150) = NULL,
    @ConfirmationPastor  nvarchar(50)  = NULL,
    @ConfirmationPlace   nvarchar(150) = NULL,
    @ConfirmationSponsor nvarchar(150) = NULL,
    @MatrimonyDate       date          = NULL,
    @MatrimonyHusband    nvarchar(150) = NULL,
    @MatrimonyWife       nvarchar(150) = NULL,
    @MatrimonyParish     nvarchar(150) = NULL,
    @MatrimonyPastor     nvarchar(50)  = NULL,
    @MatrimonyPlace      nvarchar(150) = NULL,
    @MatrimonyWitness1   nvarchar(30)  = NULL,
    @MatrimonyWitness2   nvarchar(30)  = NULL,
    @AnointingDate       date          = NULL,
    @AnointingPlace      nvarchar(100) = NULL,
    @AnointingParish     nvarchar(100) = NULL,
    @AnointingPastor     nvarchar(50)  = NULL,
    @BurialPlace         nvarchar(150) = NULL,
    @BurialRites         nvarchar(150) = NULL,
    @CreatedBy           int           = NULL,
    @UpdatedBy           int           = NULL,
    @PageNumber          int           = 1,
    @PageSize            int           = 10,
    @Search              nvarchar(100) = NULL,
    @SortBy              nvarchar(50)  = NULL,
    @SortDescending      bit           = 0
AS
BEGIN
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MemberRoleId int = 10, @MemberKind tinyint = 2;
    DECLARE @DioceseId int, @IsAutoCode bit, @MemberPrefix nvarchar(15), @CurrentFamilyId int, @CurrentUserId int, @CurrentPhoto nvarchar(255), @FamilyActive bit;

    SELECT @DioceseId = p.DioceseId, @IsAutoCode = ISNULL(ps.IsAutomaticCode, 1), @MemberPrefix = ps.MemberCodePrefix
    FROM dbo.Parish AS p
         LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
    WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

    IF @ActionId IN (2, 3, 7, 8)
    BEGIN
        SELECT @CurrentFamilyId = FamilyId, @CurrentUserId = UserId, @CurrentPhoto = PhotoFileName
        FROM Parish.Member
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0 AND (@ActionId <> 8 OR IsArchived = 1);
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @DioceseId IS NULL OR (@ActionId = 2 AND @CurrentFamilyId IS NULL)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        SELECT @FamilyActive = IsActive FROM Parish.Family WHERE Id = @FamilyId AND ParishId = @ParishId AND IsDeleted = 0;
        IF @FamilyActive IS NULL
        BEGIN
            SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @FamilyActive = 0 AND (@ActionId = 1 OR @FamilyId <> @CurrentFamilyId)
        BEGIN
            SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF (@StudyLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.StudyLevel WHERE Id = @StudyLevelId AND ParishId = @ParishId))
           OR (@ProgramId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Program WHERE Id = @ProgramId AND ParishId = @ParishId))
           OR (@OccupationId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Occupation WHERE Id = @OccupationId AND ParishId = @ParishId))
        BEGIN
            SELECT -15 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @HasPortalAccess = 1 AND (@LoginEmail IS NULL OR LTRIM(RTRIM(@LoginEmail)) = N'' OR ((@ActionId = 1 OR @CurrentUserId IS NULL) AND (@Password IS NULL OR LTRIM(RTRIM(@Password)) = N'')))
        BEGIN
            SELECT -11 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @HasPortalAccess = 1 AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = @LoginEmail AND IsDeleted = 0 AND (@CurrentUserId IS NULL OR Id <> @CurrentUserId))
        BEGIN
            SELECT -98 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        IF @IsAutoCode = 0 AND (@Code IS NULL OR LTRIM(RTRIM(@Code)) = N'')
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Member WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        DECLARE @NewUserId int, @NewId int, @NextNumber int, @PasswordEncrypted varbinary(512);
        DECLARE @MemberActive bit = CASE WHEN @IsActive = 1 AND @FamilyActive = 1 THEN 1 ELSE 0 END;

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @MemberKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @MemberKind, @NextNumber);
                END

                SET @Code = ISNULL(@MemberPrefix, N'') + CAST(@NextNumber AS nvarchar(10));
            END

            IF @HasPortalAccess = 1
            BEGIN
                EXEC dbo.usp_Password_Encrypt @Password = @Password, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
                INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasParishPortalAccess, CreatedBy)
                VALUES (@DioceseId, @ParishId, @LoginEmail, @PasswordEncrypted, @FirstName, @LastName, @MemberRoleId, @MemberActive, 0, 0, 1, @CreatedBy);
                SET @NewUserId = CAST(SCOPE_IDENTITY() AS int);
                INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy) VALUES (@NewUserId, @MemberRoleId, @CreatedBy);
            END

            INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, Gender, IsHispanic, EthnicityId, RelationshipTypeId,
                                       Email, Mobile, BloodGroupId, MaritalStatus, StudyLevelId, ProgramId, OccupationId, AnnualIncome, PhotoFileName, HasPortalAccess, IsActive, CreatedBy)
            VALUES (@ParishId, @FamilyId, @NewUserId, @Code, @PrefixId, @FirstName, NULLIF(@MiddleName, N''), @LastName, @DateOfBirth, @Gender, @IsHispanic, @EthnicityId, @RelationshipTypeId,
                    NULLIF(@Email, N''), @Mobile, @BloodGroupId, @MaritalStatus, @StudyLevelId, @ProgramId, @OccupationId, @AnnualIncome, @PhotoFileName, @HasPortalAccess, @MemberActive, @CreatedBy);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Parish.MemberSacrament (MemberId, BaptismDate, BaptismGodfather, BaptismGodmother, BaptismParish, BaptismPastor, BaptismPlace, EucharistDate, EucharistParish, EucharistPastor,
                                                EucharistPlace, ConfirmationDate, ConfirmationParish, ConfirmationPastor, ConfirmationPlace, ConfirmationSponsor, MatrimonyDate, MatrimonyHusband,
                                                MatrimonyWife, MatrimonyParish, MatrimonyPastor, MatrimonyPlace, MatrimonyWitness1, MatrimonyWitness2, AnointingDate, AnointingPlace, AnointingParish,
                                                AnointingPastor, BurialPlace, BurialRites, UpdatedBy)
            VALUES (@NewId, @BaptismDate, @BaptismGodfather, @BaptismGodmother, @BaptismParish, @BaptismPastor, @BaptismPlace, @EucharistDate, @EucharistParish, @EucharistPastor, @EucharistPlace,
                    @ConfirmationDate, @ConfirmationParish, @ConfirmationPastor, @ConfirmationPlace, @ConfirmationSponsor, @MatrimonyDate, @MatrimonyHusband, @MatrimonyWife, @MatrimonyParish,
                    @MatrimonyPastor, @MatrimonyPlace, @MatrimonyWitness1, @MatrimonyWitness2, @AnointingDate, @AnointingPlace, @AnointingParish, @AnointingPastor, @BurialPlace, @BurialRites, @CreatedBy);

            UPDATE Parish.Family SET HeadMemberId = @NewId, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @FamilyId AND HeadMemberId IS NULL;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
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
        DECLARE @IsArchived bit = (SELECT IsArchived FROM Parish.Member WHERE Id = @Id);
        DECLARE @ActiveNow bit = CASE WHEN @IsActive = 1 AND @FamilyActive = 1 THEN 1 ELSE 0 END;
        DECLARE @LoginActive bit = CASE WHEN @ActiveNow = 1 AND @IsArchived = 0 THEN 1 ELSE 0 END;
        DECLARE @PasswordEncrypted2 varbinary(512), @UpdatedUserId int = @CurrentUserId;

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @HasPortalAccess = 1 AND @Password IS NOT NULL AND LTRIM(RTRIM(@Password)) <> N''
                EXEC dbo.usp_Password_Encrypt @Password = @Password, @PasswordEncrypted = @PasswordEncrypted2 OUTPUT;

            IF @HasPortalAccess = 1 AND @CurrentUserId IS NULL
            BEGIN
                INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasParishPortalAccess, CreatedBy)
                VALUES (@DioceseId, @ParishId, @LoginEmail, @PasswordEncrypted2, @FirstName, @LastName, @MemberRoleId, @LoginActive, 0, 0, 1, @UpdatedBy);
                SET @UpdatedUserId = CAST(SCOPE_IDENTITY() AS int);
                INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy) VALUES (@UpdatedUserId, @MemberRoleId, @UpdatedBy);
            END
            ELSE IF @CurrentUserId IS NOT NULL
            BEGIN
                UPDATE dbo.UserDetails
                SET Email = CASE WHEN @HasPortalAccess = 1 THEN @LoginEmail ELSE Email END,
                    PasswordEncrypted = ISNULL(@PasswordEncrypted2, PasswordEncrypted),
                    FirstName = @FirstName, LastName = @LastName, HasParishPortalAccess = @HasPortalAccess, IsActive = @LoginActive,
                    UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @CurrentUserId;
            END

            UPDATE Parish.Member
            SET FamilyId = @FamilyId, UserId = @UpdatedUserId, PrefixId = @PrefixId, FirstName = @FirstName, MiddleName = NULLIF(@MiddleName, N''), LastName = @LastName,
                DateOfBirth = @DateOfBirth, Gender = @Gender, IsHispanic = @IsHispanic, EthnicityId = @EthnicityId, RelationshipTypeId = @RelationshipTypeId, Email = NULLIF(@Email, N''),
                Mobile = @Mobile, BloodGroupId = @BloodGroupId, MaritalStatus = @MaritalStatus, StudyLevelId = @StudyLevelId, ProgramId = @ProgramId, OccupationId = @OccupationId,
                AnnualIncome = @AnnualIncome, PhotoFileName = CASE WHEN @RemovePhoto = 1 THEN NULL ELSE ISNULL(@PhotoFileName, PhotoFileName) END,
                HasPortalAccess = @HasPortalAccess, IsActive = @ActiveNow, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            UPDATE Parish.MemberSacrament
            SET BaptismDate = @BaptismDate, BaptismGodfather = @BaptismGodfather, BaptismGodmother = @BaptismGodmother, BaptismParish = @BaptismParish, BaptismPastor = @BaptismPastor,
                BaptismPlace = @BaptismPlace, EucharistDate = @EucharistDate, EucharistParish = @EucharistParish, EucharistPastor = @EucharistPastor, EucharistPlace = @EucharistPlace,
                ConfirmationDate = @ConfirmationDate, ConfirmationParish = @ConfirmationParish, ConfirmationPastor = @ConfirmationPastor, ConfirmationPlace = @ConfirmationPlace,
                ConfirmationSponsor = @ConfirmationSponsor, MatrimonyDate = @MatrimonyDate, MatrimonyHusband = @MatrimonyHusband, MatrimonyWife = @MatrimonyWife, MatrimonyParish = @MatrimonyParish,
                MatrimonyPastor = @MatrimonyPastor, MatrimonyPlace = @MatrimonyPlace, MatrimonyWitness1 = @MatrimonyWitness1, MatrimonyWitness2 = @MatrimonyWitness2, AnointingDate = @AnointingDate,
                AnointingPlace = @AnointingPlace, AnointingParish = @AnointingParish, AnointingPastor = @AnointingPastor, BurialPlace = @BurialPlace, BurialRites = @BurialRites,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE MemberId = @Id;

            IF @@ROWCOUNT = 0
                INSERT INTO Parish.MemberSacrament (MemberId, UpdatedBy) VALUES (@Id, @UpdatedBy);

            IF @FamilyId <> @CurrentFamilyId
            BEGIN
                UPDATE Parish.Family SET HeadMemberId = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @CurrentFamilyId AND HeadMemberId = @Id;
                UPDATE Parish.Family SET HeadMemberId = @Id, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @FamilyId AND HeadMemberId IS NULL;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CASE WHEN @RemovePhoto = 1 OR @PhotoFileName IS NOT NULL THEN @CurrentPhoto END AS PreviousPhotoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3 OR @ActionId = 7
    BEGIN
        IF @CurrentFamilyId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @CurrentFamilyId AND HeadMemberId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 3
            BEGIN
                UPDATE Parish.Member SET IsDeleted = 1, DeletedAt = SYSUTCDATETIME(), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
                UPDATE dbo.UserDetails SET IsDeleted = 1, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @CurrentUserId;
            END
            ELSE
            BEGIN
                UPDATE Parish.Member SET IsArchived = 1, ArchivedAt = ISNULL(ArchivedAt, SYSUTCDATETIME()), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
                UPDATE dbo.UserDetails SET IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @CurrentUserId;
            END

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

    IF @ActionId = 8
    BEGIN
        IF @CurrentFamilyId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Parish.Member SET IsArchived = 0, ArchivedAt = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            UPDATE u
            SET u.IsActive = CASE WHEN m.IsActive = 1 AND f.IsActive = 1 THEN 1 ELSE 0 END, u.UpdatedBy = @UpdatedBy, u.UpdatedAt = SYSUTCDATETIME()
            FROM dbo.UserDetails AS u
                 INNER JOIN Parish.Member AS m ON m.UserId = u.Id
                 INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
            WHERE m.Id = @Id;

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

    IF @ActionId = 4
    BEGIN
        SELECT m.Id, m.Code, m.FamilyId, f.Code AS FamilyCode, f.Name AS FamilyName, CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead, m.PrefixId, px.Name AS PrefixName,
               m.FirstName, m.MiddleName, m.LastName, m.DateOfBirth, m.Gender, m.IsHispanic, m.EthnicityId, e.Name AS EthnicityName, m.RelationshipTypeId, r.Name AS RelationshipName,
               m.Email, m.Mobile, m.BloodGroupId, b.Name AS BloodGroupName, m.MaritalStatus, m.StudyLevelId, sl.Name AS StudyLevelName, m.ProgramId, pr.Name AS ProgramName,
               m.OccupationId, o.Name AS OccupationName, m.AnnualIncome, m.HasPortalAccess, u.Email AS LoginEmail, m.IsActive, m.IsArchived,
               CAST(CASE WHEN m.PhotoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasPhoto, m.CreatedAt AS RegisteredOn
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             LEFT JOIN dbo.Prefix AS px ON px.Id = m.PrefixId
             INNER JOIN dbo.Ethnicity AS e ON e.Id = m.EthnicityId
             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
             INNER JOIN dbo.BloodGroup AS b ON b.Id = m.BloodGroupId
             LEFT JOIN Parish.StudyLevel AS sl ON sl.Id = m.StudyLevelId
             LEFT JOIN Parish.Program AS pr ON pr.Id = m.ProgramId
             LEFT JOIN Parish.Occupation AS o ON o.Id = m.OccupationId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
        WHERE m.Id = @Id AND m.ParishId = @ParishId AND m.IsDeleted = 0;

        SELECT s.MemberId, s.BaptismDate, s.BaptismGodfather, s.BaptismGodmother, s.BaptismParish, s.BaptismPastor, s.BaptismPlace, s.EucharistDate, s.EucharistParish, s.EucharistPastor,
               s.EucharistPlace, s.ConfirmationDate, s.ConfirmationParish, s.ConfirmationPastor, s.ConfirmationPlace, s.ConfirmationSponsor, s.MatrimonyDate, s.MatrimonyHusband,
               s.MatrimonyWife, s.MatrimonyParish, s.MatrimonyPastor, s.MatrimonyPlace, s.MatrimonyWitness1, s.MatrimonyWitness2, s.AnointingDate, s.AnointingPlace, s.AnointingParish,
               s.AnointingPastor, s.BurialPlace, s.BurialRites
        FROM Parish.MemberSacrament AS s
             INNER JOIN Parish.Member AS m ON m.Id = s.MemberId
        WHERE s.MemberId = @Id AND m.ParishId = @ParishId AND m.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5 OR @ActionId = 9
    BEGIN
        DECLARE @Archived bit = CASE WHEN @ActionId = 9 THEN 1 ELSE 0 END;
        DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = @Archived
          AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId)
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR CASE WHEN @Archived = 0 THEN LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) ELSE m.LastName + N', ' + m.FirstName END LIKE @SearchPattern
               OR (@Archived = 0 AND (CONVERT(varchar(10), m.CreatedAt, 101) LIKE @SearchPattern OR CASE WHEN m.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern))
               OR (@Archived = 1 AND (CONVERT(varchar(10), m.DateOfBirth, 101) LIKE @SearchPattern OR CONVERT(varchar(10), m.ArchivedAt, 101) LIKE @SearchPattern OR N'Member' LIKE @SearchPattern)))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN m.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN m.Code END DESC,
                 CASE WHEN @SortBy = N'familyName' AND @SortDescending = 0 THEN f.Name END ASC,
                 CASE WHEN @SortBy = N'familyName' AND @SortDescending = 1 THEN f.Name END DESC,
                 CASE WHEN @SortBy = N'familyCode' AND @SortDescending = 0 THEN f.Code END ASC,
                 CASE WHEN @SortBy = N'familyCode' AND @SortDescending = 1 THEN f.Code END DESC,
                 CASE WHEN @SortBy = N'registeredOn' AND @SortDescending = 0 THEN m.CreatedAt END ASC,
                 CASE WHEN @SortBy = N'registeredOn' AND @SortDescending = 1 THEN m.CreatedAt END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN m.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN m.IsActive END DESC,
                 CASE WHEN @SortBy = N'archivedOn' AND @SortDescending = 0 THEN m.ArchivedAt END ASC,
                 CASE WHEN (@SortBy = N'archivedOn' AND @SortDescending = 1) OR (@SortBy IS NULL AND @Archived = 1) THEN m.ArchivedAt END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.FirstName END DESC,
                 m.LastName ASC,
                 m.FirstName ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        IF @Archived = 0
            SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) AS FullName, m.FamilyId, f.Code AS FamilyCode, f.Name AS FamilyName,
                   m.Mobile, m.CreatedAt AS RegisteredOn, m.IsActive, m.HasPortalAccess, CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead
            FROM @Page AS pg
                 INNER JOIN Parish.Member AS m ON m.Id = pg.Id
                 INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
            ORDER BY pg.RowNo;
        ELSE
            SELECT m.Id, m.Code, m.FamilyId, f.Code AS FamilyCode, f.Name AS FamilyName, m.FirstName, m.LastName, N'Member' AS RoleName, m.DateOfBirth, m.Mobile, m.ArchivedAt
            FROM @Page AS pg
                 INNER JOIN Parish.Member AS m ON m.Id = pg.Id
                 INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
            ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = @Archived
          AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId)
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR m.Mobile LIKE @SearchPattern OR CASE WHEN @Archived = 0 THEN LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) ELSE m.LastName + N', ' + m.FirstName END LIKE @SearchPattern
               OR (@Archived = 0 AND (CONVERT(varchar(10), m.CreatedAt, 101) LIKE @SearchPattern OR CASE WHEN m.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern))
               OR (@Archived = 1 AND (CONVERT(varchar(10), m.DateOfBirth, 101) LIKE @SearchPattern OR CONVERT(varchar(10), m.ArchivedAt, 101) LIKE @SearchPattern OR N'Member' LIKE @SearchPattern)))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT f.Id, f.Code, f.Name, f.IsActive FROM Parish.Family AS f WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 ORDER BY f.Name, f.Id;
        SELECT Id, Name FROM dbo.Prefix WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM dbo.Ethnicity WHERE IsActive = 1 ORDER BY Name, Id;
        SELECT Id, Code, Name FROM dbo.BloodGroup WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM Parish.RelationshipType WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM Parish.StudyLevel WHERE ParishId = @ParishId ORDER BY Name, Id;
        SELECT Id, Name, StudyLevelId FROM Parish.Program WHERE ParishId = @ParishId ORDER BY Name, Id;
        SELECT Id, Name FROM Parish.Occupation WHERE ParishId = @ParishId ORDER BY Name, Id;
        SELECT ISNULL(@IsAutoCode, CAST(1 AS bit)) AS IsAutoCode, @MemberPrefix AS MemberCodePrefix;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        SELECT m.PhotoFileName FROM Parish.Member AS m WHERE m.Id = @Id AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.PhotoFileName IS NOT NULL;
        RETURN;
    END
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Staff_Manage
    @ActionId               int,
    @ParishId               int,
    @UserId                 int            = NULL,
    @RoleId                 int            = NULL,
    @Id                     int            = NULL,
    @Code                   nvarchar(20)   = NULL,
    @PrefixId               int            = NULL,
    @FirstName              nvarchar(100)  = NULL,
    @MiddleName             nvarchar(100)  = NULL,
    @LastName               nvarchar(100)  = NULL,
    @Gender                 tinyint        = NULL,
    @DateOfBirth            date           = NULL,
    @BloodGroupId           int            = NULL,
    @MissionParishId        int            = NULL,
    @PrimaryRoleId          int            = NULL,
    @Roles                  Parish.IdType  READONLY,
    @Mobile                 nvarchar(20)   = NULL,
    @Email                  nvarchar(255)  = NULL,
    @MailingAddressLine1    nvarchar(150)  = NULL,
    @MailingAddressLine2    nvarchar(150)  = NULL,
    @MailingCity            nvarchar(50)   = NULL,
    @MailingStateId         int            = NULL,
    @MailingCountryId       int            = NULL,
    @MailingZipCode         nvarchar(20)   = NULL,
    @IsPhysicalSameAsMailing bit           = 1,
    @PhysicalAddressLine1   nvarchar(150)  = NULL,
    @PhysicalAddressLine2   nvarchar(150)  = NULL,
    @PhysicalCity           nvarchar(50)   = NULL,
    @PhysicalStateId        int            = NULL,
    @PhysicalCountryId      int            = NULL,
    @PhysicalZipCode        nvarchar(20)   = NULL,
    @LoginEmail             nvarchar(255)  = NULL,
    @Password               nvarchar(40)   = NULL,
    @IsActive               bit            = 1,
    @IsLocked               bit            = 0,
    @PhotoFileName          nvarchar(255)  = NULL,
    @RemovePhoto            bit            = 0,
    @CreatedBy              int            = NULL,
    @UpdatedBy              int            = NULL,
    @PageNumber             int            = 1,
    @PageSize               int            = 10,
    @Search                 nvarchar(100)  = NULL,
    @SortBy                 nvarchar(50)   = NULL,
    @SortDescending         bit            = 0
AS
BEGIN
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @StaffRoleId int = 7, @AdminRoleId int = 1, @StaffKind tinyint = 3;
    DECLARE @DioceseId int, @IsAutoCode bit, @StaffPrefix nvarchar(15), @Found bit = 0, @TargetIsAdmin bit = 0, @CurrentPhoto nvarchar(255);
    DECLARE @Allowed TABLE (Id int NOT NULL PRIMARY KEY);
    DECLARE @Wanted TABLE (Id int NOT NULL PRIMARY KEY);

    SELECT @DioceseId = p.DioceseId, @IsAutoCode = ISNULL(ps.IsAutomaticCode, 1), @StaffPrefix = ps.StaffCodePrefix
    FROM dbo.Parish AS p
         LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
    WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

    -- The roles the caller may give (P24): Staff, the parish's own roles, and Admin only when the caller is Admin.
    INSERT INTO @Allowed (Id)
    SELECT r.Id
    FROM dbo.Role AS r
    WHERE r.IsDeleted = 0
      AND (r.Id = @StaffRoleId OR (r.Id = @AdminRoleId AND @RoleId = @AdminRoleId) OR (r.RoleType = 2 AND r.ParishId = @ParishId));

    IF @ActionId IN (2, 3, 7, 8)
    BEGIN
        SELECT @Found = 1, @CurrentPhoto = up.PhotoFileName,
               @TargetIsAdmin = CASE WHEN u.PrimaryRoleId = @AdminRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = s.UserId AND ur.RoleId = @AdminRoleId) THEN 1 ELSE 0 END
        FROM Parish.Staff AS s
             INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
             LEFT JOIN Parish.UserProfile AS up ON up.UserId = s.UserId
        WHERE s.UserId = @Id AND s.ParishId = @ParishId AND s.IsDeleted = 0 AND u.IsDeleted = 0 AND s.IsArchived = CASE WHEN @ActionId = 8 THEN 1 ELSE 0 END;

        IF @Found = 0 OR @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @TargetIsAdmin = 1 AND ISNULL(@RoleId, 0) <> @AdminRoleId
        BEGIN
            SELECT -10 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @ActionId IN (3, 7) AND @Id = @UserId
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        INSERT INTO @Wanted (Id) SELECT DISTINCT Id FROM @Roles;
        IF @PrimaryRoleId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM @Wanted WHERE Id = @PrimaryRoleId)
            INSERT INTO @Wanted (Id) VALUES (@PrimaryRoleId);

        IF @PrimaryRoleId IS NULL OR EXISTS (SELECT 1 FROM @Wanted AS w WHERE NOT EXISTS (SELECT 1 FROM @Allowed AS a WHERE a.Id = w.Id))
        BEGIN
            SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        -- The caller's own account: the roles and the status stay as they are.
        IF @ActionId = 2 AND @Id = @UserId
           AND (@IsActive = 0 OR @IsLocked = 1
                OR EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @Id AND PrimaryRoleId <> @PrimaryRoleId)
                OR EXISTS (SELECT Id FROM @Wanted EXCEPT SELECT RoleId FROM dbo.UserRole WHERE UserId = @Id)
                OR EXISTS (SELECT RoleId FROM dbo.UserRole WHERE UserId = @Id EXCEPT SELECT Id FROM @Wanted))
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @MissionParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @MissionParishId AND MainParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -12 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        -- The mailing address, then the physical one (the rules of My Profile, script 060).
        IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @MailingCountryId AND IsActive = 1)
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @MailingStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @MailingStateId AND CountryId = @MailingCountryId AND IsActive = 1)
        BEGIN
            SELECT -4 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @MailingStateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @MailingCountryId AND IsActive = 1)
        BEGIN
            SELECT -5 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @IsPhysicalSameAsMailing = 1
        BEGIN
            SELECT @PhysicalAddressLine1 = @MailingAddressLine1, @PhysicalAddressLine2 = @MailingAddressLine2, @PhysicalCity = @MailingCity,
                   @PhysicalStateId = @MailingStateId, @PhysicalCountryId = @MailingCountryId, @PhysicalZipCode = @MailingZipCode;
        END
        ELSE
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @PhysicalCountryId AND IsActive = 1)
            BEGIN
                SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @PhysicalStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @PhysicalStateId AND CountryId = @PhysicalCountryId AND IsActive = 1)
            BEGIN
                SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END

            IF @PhysicalStateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @PhysicalCountryId AND IsActive = 1)
            BEGIN
                SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
                RETURN;
            END
        END

        IF @ActionId = 1 AND (@Password IS NULL OR LTRIM(RTRIM(@Password)) = N'')
        BEGIN
            SELECT -11 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = @LoginEmail AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -98 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        IF @IsAutoCode = 0 AND (@Code IS NULL OR LTRIM(RTRIM(@Code)) = N'')
        BEGIN
            SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Staff WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        DECLARE @NewId int, @NextNumber int, @PasswordEncrypted varbinary(512);

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @StaffKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @StaffKind, @NextNumber);
                END

                SET @Code = ISNULL(@StaffPrefix, N'') + CAST(@NextNumber AS nvarchar(10));
            END

            EXEC dbo.usp_Password_Encrypt @Password = @Password, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

            INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasParishPortalAccess, Gender, CreatedBy)
            VALUES (@DioceseId, @ParishId, @LoginEmail, @PasswordEncrypted, @FirstName, @LastName, @PrimaryRoleId, @IsActive, @IsLocked, 0, 1, @Gender, @CreatedBy);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy) SELECT @NewId, Id, @CreatedBy FROM @Wanted;

            INSERT INTO Parish.UserProfile (UserId, Mobile, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingCountryId, MailingZipCode, IsPhysicalSameAsMailing,
                                            PhysicalAddressLine1, PhysicalAddressLine2, PhysicalCity, PhysicalStateId, PhysicalCountryId, PhysicalZipCode, PhotoFileName, CreatedBy)
            VALUES (@NewId, @Mobile, @MailingAddressLine1, NULLIF(@MailingAddressLine2, N''), @MailingCity, @MailingStateId, @MailingCountryId, @MailingZipCode, @IsPhysicalSameAsMailing,
                    @PhysicalAddressLine1, NULLIF(@PhysicalAddressLine2, N''), @PhysicalCity, @PhysicalStateId, @PhysicalCountryId, @PhysicalZipCode, @PhotoFileName, @CreatedBy);

            INSERT INTO Parish.Staff (UserId, ParishId, Code, PrefixId, MiddleName, DateOfBirth, BloodGroupId, MissionParishId, ContactEmail, CreatedBy)
            VALUES (@NewId, @ParishId, @Code, @PrefixId, NULLIF(@MiddleName, N''), @DateOfBirth, @BloodGroupId, @MissionParishId, NULLIF(@Email, N''), @CreatedBy);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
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
        DECLARE @PasswordEncrypted2 varbinary(512);

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @Password IS NOT NULL AND LTRIM(RTRIM(@Password)) <> N''
                EXEC dbo.usp_Password_Encrypt @Password = @Password, @PasswordEncrypted = @PasswordEncrypted2 OUTPUT;

            UPDATE dbo.UserDetails
            SET Email = @LoginEmail, PasswordEncrypted = ISNULL(@PasswordEncrypted2, PasswordEncrypted), FirstName = @FirstName, LastName = @LastName, Gender = @Gender,
                PrimaryRoleId = @PrimaryRoleId, IsActive = @IsActive, IsLocked = @IsLocked, HasParishPortalAccess = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            DELETE ur FROM dbo.UserRole AS ur WHERE ur.UserId = @Id AND NOT EXISTS (SELECT 1 FROM @Wanted AS w WHERE w.Id = ur.RoleId);
            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy)
            SELECT @Id, w.Id, @UpdatedBy FROM @Wanted AS w WHERE NOT EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = @Id AND ur.RoleId = w.Id);

            UPDATE Parish.UserProfile
            SET Mobile = @Mobile, MailingAddressLine1 = @MailingAddressLine1, MailingAddressLine2 = NULLIF(@MailingAddressLine2, N''), MailingCity = @MailingCity,
                MailingStateId = @MailingStateId, MailingCountryId = @MailingCountryId, MailingZipCode = @MailingZipCode, IsPhysicalSameAsMailing = @IsPhysicalSameAsMailing,
                PhysicalAddressLine1 = @PhysicalAddressLine1, PhysicalAddressLine2 = NULLIF(@PhysicalAddressLine2, N''), PhysicalCity = @PhysicalCity, PhysicalStateId = @PhysicalStateId,
                PhysicalCountryId = @PhysicalCountryId, PhysicalZipCode = @PhysicalZipCode,
                PhotoFileName = CASE WHEN @RemovePhoto = 1 THEN NULL ELSE ISNULL(@PhotoFileName, PhotoFileName) END, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE UserId = @Id;

            IF @@ROWCOUNT = 0
                INSERT INTO Parish.UserProfile (UserId, Mobile, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingCountryId, MailingZipCode, IsPhysicalSameAsMailing,
                                                PhysicalAddressLine1, PhysicalAddressLine2, PhysicalCity, PhysicalStateId, PhysicalCountryId, PhysicalZipCode, PhotoFileName, CreatedBy)
                VALUES (@Id, @Mobile, @MailingAddressLine1, NULLIF(@MailingAddressLine2, N''), @MailingCity, @MailingStateId, @MailingCountryId, @MailingZipCode, @IsPhysicalSameAsMailing,
                        @PhysicalAddressLine1, NULLIF(@PhysicalAddressLine2, N''), @PhysicalCity, @PhysicalStateId, @PhysicalCountryId, @PhysicalZipCode,
                        CASE WHEN @RemovePhoto = 1 THEN NULL ELSE @PhotoFileName END, @UpdatedBy);

            UPDATE Parish.Staff
            SET PrefixId = @PrefixId, MiddleName = NULLIF(@MiddleName, N''), DateOfBirth = @DateOfBirth, BloodGroupId = @BloodGroupId, MissionParishId = @MissionParishId,
                ContactEmail = NULLIF(@Email, N''), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE UserId = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CASE WHEN @RemovePhoto = 1 OR @PhotoFileName IS NOT NULL THEN @CurrentPhoto END AS PreviousPhotoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3 OR @ActionId = 7 OR @ActionId = 8
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 3
            BEGIN
                UPDATE Parish.Staff SET IsDeleted = 1, DeletedAt = SYSUTCDATETIME(), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @Id;
                UPDATE Parish.UserProfile SET PhotoFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @Id;
                UPDATE dbo.UserDetails SET IsDeleted = 1, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            END
            ELSE IF @ActionId = 7
            BEGIN
                UPDATE Parish.Staff SET IsArchived = 1, ArchivedAt = SYSUTCDATETIME(), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @Id;
                UPDATE dbo.UserDetails SET IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            END
            ELSE
            BEGIN
                UPDATE Parish.Staff SET IsArchived = 0, ArchivedAt = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @Id;
                UPDATE dbo.UserDetails SET IsActive = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CASE WHEN @ActionId = 3 THEN @CurrentPhoto END AS PreviousPhotoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT s.UserId AS Id, s.Code, s.PrefixId, px.Name AS PrefixName, u.FirstName, s.MiddleName, u.LastName, u.Gender, s.DateOfBirth, s.BloodGroupId, b.Name AS BloodGroupName,
               s.MissionParishId, mp.Name AS MissionParishName, u.PrimaryRoleId, r.Name AS PrimaryRoleName, up.Mobile, s.ContactEmail AS Email,
               up.MailingAddressLine1, up.MailingAddressLine2, up.MailingCity, up.MailingStateId, ms.Name AS MailingStateName, up.MailingCountryId, mc.Name AS MailingCountryName,
               up.MailingZipCode, ISNULL(up.IsPhysicalSameAsMailing, CAST(1 AS bit)) AS IsPhysicalSameAsMailing, up.PhysicalAddressLine1, up.PhysicalAddressLine2, up.PhysicalCity,
               up.PhysicalStateId, ps2.Name AS PhysicalStateName, up.PhysicalCountryId, pc.Name AS PhysicalCountryName, up.PhysicalZipCode, u.Email AS LoginEmail, u.IsActive, u.IsLocked,
               CAST(CASE WHEN up.PhotoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasPhoto, s.CreatedAt
        FROM Parish.Staff AS s
             INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
             INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
             INNER JOIN dbo.BloodGroup AS b ON b.Id = s.BloodGroupId
             LEFT JOIN dbo.Prefix AS px ON px.Id = s.PrefixId
             LEFT JOIN dbo.Parish AS mp ON mp.Id = s.MissionParishId
             LEFT JOIN Parish.UserProfile AS up ON up.UserId = s.UserId
             LEFT JOIN dbo.State AS ms ON ms.Id = up.MailingStateId
             LEFT JOIN dbo.Country AS mc ON mc.Id = up.MailingCountryId
             LEFT JOIN dbo.State AS ps2 ON ps2.Id = up.PhysicalStateId
             LEFT JOIN dbo.Country AS pc ON pc.Id = up.PhysicalCountryId
        WHERE s.UserId = @Id AND s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = 0 AND u.IsDeleted = 0;

        SELECT ur.RoleId
        FROM dbo.UserRole AS ur
             INNER JOIN Parish.Staff AS s ON s.UserId = ur.UserId
        WHERE ur.UserId = @Id AND s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = 0
        ORDER BY ur.RoleId;
        RETURN;
    END

    IF @ActionId = 5 OR @ActionId = 9
    BEGIN
        DECLARE @Archived bit = CASE WHEN @ActionId = 9 THEN 1 ELSE 0 END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT s.UserId
        FROM Parish.Staff AS s
             INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
             INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = @Archived AND u.IsDeleted = 0
          AND (@SearchPattern IS NULL OR s.Code LIKE @SearchPattern OR ISNULL(u.LastName, N'') + N', ' + ISNULL(u.FirstName, N'') LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.UserProfile AS sp WHERE sp.UserId = s.UserId AND sp.Mobile LIKE @SearchPattern)
               OR EXISTS (SELECT 1 FROM dbo.Role AS sr WHERE sr.Id = u.PrimaryRoleId AND sr.Name LIKE @SearchPattern)
               OR (@Archived = 0 AND (ISNULL(s.ContactEmail, u.Email) LIKE @SearchPattern OR CONVERT(varchar(10), s.CreatedAt, 101) LIKE @SearchPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Disabled' END LIKE @SearchPattern))
               OR (@Archived = 1 AND CONVERT(varchar(10), s.ArchivedAt, 101) LIKE @SearchPattern))
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN s.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN s.Code END DESC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN r.Name END ASC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN r.Name END DESC,
                 CASE WHEN @SortBy = N'createdOn' AND @SortDescending = 0 THEN s.CreatedAt END ASC,
                 CASE WHEN @SortBy = N'createdOn' AND @SortDescending = 1 THEN s.CreatedAt END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN u.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN u.IsActive END DESC,
                 CASE WHEN @SortBy = N'archivedOn' AND @SortDescending = 0 THEN s.ArchivedAt END ASC,
                 CASE WHEN (@SortBy = N'archivedOn' AND @SortDescending = 1) OR (@SortBy IS NULL AND @Archived = 1) THEN s.ArchivedAt END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN u.FirstName END DESC,
                 u.LastName ASC,
                 u.FirstName ASC,
                 s.UserId ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        IF @Archived = 0
            SELECT s.UserId AS Id, s.Code, u.FirstName, u.LastName, up.Mobile, s.ContactEmail AS Email, u.Email AS LoginEmail, r.Name AS PrimaryRoleName, s.CreatedAt, u.IsActive, u.IsLocked
            FROM @Page AS pg
                 INNER JOIN Parish.Staff AS s ON s.UserId = pg.Id
                 INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
                 INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
                 LEFT JOIN Parish.UserProfile AS up ON up.UserId = s.UserId
            ORDER BY pg.RowNo;
        ELSE
            SELECT s.UserId AS Id, s.Code, u.FirstName, u.LastName, r.Name AS RoleName, up.Mobile, s.ArchivedAt
            FROM @Page AS pg
                 INNER JOIN Parish.Staff AS s ON s.UserId = pg.Id
                 INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
                 INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
                 LEFT JOIN Parish.UserProfile AS up ON up.UserId = s.UserId
            ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Staff AS s
             INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = @Archived AND u.IsDeleted = 0
          AND (@SearchPattern IS NULL OR s.Code LIKE @SearchPattern OR ISNULL(u.LastName, N'') + N', ' + ISNULL(u.FirstName, N'') LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Parish.UserProfile AS sp WHERE sp.UserId = s.UserId AND sp.Mobile LIKE @SearchPattern)
               OR EXISTS (SELECT 1 FROM dbo.Role AS sr WHERE sr.Id = u.PrimaryRoleId AND sr.Name LIKE @SearchPattern)
               OR (@Archived = 0 AND (ISNULL(s.ContactEmail, u.Email) LIKE @SearchPattern OR CONVERT(varchar(10), s.CreatedAt, 101) LIKE @SearchPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Disabled' END LIKE @SearchPattern))
               OR (@Archived = 1 AND CONVERT(varchar(10), s.ArchivedAt, 101) LIKE @SearchPattern))
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT r.Id, r.Name FROM dbo.Role AS r INNER JOIN @Allowed AS a ON a.Id = r.Id ORDER BY r.Name, r.Id;
        SELECT Id, Name FROM dbo.Prefix WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Code, Name FROM dbo.BloodGroup WHERE IsActive = 1 ORDER BY Id;
        SELECT p.Id, p.Name FROM dbo.Parish AS p WHERE p.MainParishId = @ParishId AND p.IsDeleted = 0 ORDER BY p.Name, p.Id;
        SELECT c.Id AS CountryId, c.Name AS CountryName, CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Name, c.Id;
        SELECT st.Id AS StateId, st.CountryId, st.Name AS StateName FROM dbo.State AS st WHERE st.IsActive = 1 ORDER BY st.Name, st.Id;
        SELECT ISNULL(@IsAutoCode, CAST(1 AS bit)) AS IsAutoCode, @StaffPrefix AS StaffCodePrefix;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        SELECT up.PhotoFileName
        FROM Parish.Staff AS s
             INNER JOIN Parish.UserProfile AS up ON up.UserId = s.UserId
        WHERE s.UserId = @Id AND s.ParishId = @ParishId AND s.IsDeleted = 0 AND up.PhotoFileName IS NOT NULL;
        RETURN;
    END
END
GO

