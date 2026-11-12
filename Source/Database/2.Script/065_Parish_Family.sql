-- The Families screens of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 3.1 to 3.5, phase 3): the list, the add with the first
-- members, the edit, the delete, the bulk edit and the transfer with its history, over the tables of script 064. Replaces the legacy
-- [Parish].[GetParishFamilyDetails], [GetParishFamilyDetailsbyId] (returned the decrypted passwords), [SaveFamilyandMemberDetails] (the members as
-- U+25C6-joined strings popped in a WHILE loop, no transaction, truncated two-digit ids, the mailing address copied wrong), [DeleteFamilyDetails]
-- (deleted every member's account), [GetFamilySupportData], [BulkUpdate] (emptied the mailing address), [BulkUpdateSupportData],
-- [SaveParishFamilyHistory] (any parish of any diocese, no transaction), [ViewFamilyHistory], [GetFamilySwitchSupportData], [GetFamilyParishSupportData],
-- [GetFamilySubParishSupportData]. @ParishId is always the signed-in user's parish; @UserId / @RoleId are the caller (a Member sees the own family only).
-- Parish.usp_Family_Manage: @ActionId, in ascending order with no gaps
--   1 = insert (DefaultNumber.One)   the family and its members (@Members, at least one) in one transaction; Result = the new family id, or -3 family code
--                                    required (typed codes), -99 family code exists, -97 e-mail used by a live family, -5 mission parish not of the parish, -6 state
--                                    not in the country, -8 state required, -10 no member, -12 member code required, -13 member code exists (in the request or the
--                                    parish), -11 sign-in access without a login e-mail or password, -98 login e-mail used (in the request or by a live account),
--                                    0 parish gone. The sign-in rows are created set-based with the password key (role 10, HasParishPortalAccess = 1); the codes come
--                                    from Parish.CodeCounter (kind 1 family, 2 member) and the prefixes of Parish.ParishSetting when IsAutomaticCode = 1
--   2 = update (Two)                 Result 1, 0 not found, -97, -5, -6, -8, -2 head not a live member of the family; the code never changes; the status cascades to the
--                                    members (IsActive) and their sign-in rows (IsActive = family active and member not archived)
--   3 = delete (Three)               soft delete; Result 1, 0 not found, -4 live members exist
--   4 = get by id (Four)             two result sets: the family with its names; the members (archived included)
--   5 = get list (Five)              one page (search: prefix of the code or name; sort code, headName, registeredOn, status, default name), then the total count;
--                                    a caller of role 10 sees the own family only
--   6 = options (Six)                mission parishes of the parish; countries with HasStates; states; the setting row (IsAutoCode, FamilyCodePrefix, MemberCodePrefix,
--                                    the parish's CountryId and StateId as the defaults); prefixes; ethnicities; blood groups; relationship types
-- Parish.usp_Family_BulkUpdate: the filled fields only over the families of @Ids (home phone, mission parish, status, mailing city / state / zip / country, or
--                                    @CopyPhysicalToMailing); Result = the number of families changed, -5, -6; the status cascades as in ActionId 2
-- Parish.usp_FamilyTransfer_Manage: @ActionId
--   1 = transfer (One)               to a main parish of the same diocese (and one of its mission parishes); Result 1, 0 family not found, -7 target parish not of the
--                                    diocese, -5 mission parish not of the target, -99 the family code exists in the target parish, -13 a member code exists there; the
--                                    family, its members and their sign-in rows move in one transaction and a Parish.FamilyTransfer row is written
--   2 = options (Two)                the main parishes of the diocese (the own one excluded) and their mission parishes in one list (Id, Name, MainParishId)
--   3 = history (Three)              the transfers of a family of the parish, latest first
-- Depends on: 064_Parish_People.sql, 059_Parish_ParishSetting.sql, 042_dbo_PasswordEncryption.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_Family_ParishId_Code, UX_Family_Email, IX_Family_List, IX_Member_FamilyId, UX_Member_ParishId_Code, UX_UserDetails_Email.
-- Plan check: see .claude/phases/Parish/phase-3-people/TEST.md.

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

            INSERT INTO Parish.Family (ParishId, MissionParishId, Code, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                                       IsMailingSameAsPhysical, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId,
                                       IsActive, InactiveOn, CreatedBy)
            VALUES (@ParishId, @MissionParishId, @Code, @Name, @HomePhone, @Email, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId,
                    @IsMailingSameAsPhysical, @MailingAddressLine1, @MailingAddressLine2, @MailingCity, @MailingStateId, @MailingZipCode, @MailingCountryId,
                    @IsActive, CASE WHEN @IsActive = 0 THEN CAST(SYSUTCDATETIME() AS date) END, @CreatedBy);
            SET @FamilyId = CAST(SCOPE_IDENTITY() AS int);

            OPEN SYMMETRIC KEY PasswordKey DECRYPTION BY CERTIFICATE PasswordCertificate;
            MERGE dbo.UserDetails AS target
            USING (SELECT RowNo, LoginEmail, Password, FirstName, LastName FROM @Members WHERE HasPortalAccess = 1) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasParishPortalAccess, CreatedBy)
                VALUES (@DioceseId, @ParishId, source.LoginEmail, ENCRYPTBYKEY(KEY_GUID(N'PasswordKey'), source.Password), source.FirstName, source.LastName, @MemberRoleId, @IsActive, 0, 0, 1, @CreatedBy)
            OUTPUT source.RowNo, inserted.Id INTO @Logins (RowNo, UserId);
            CLOSE SYMMETRIC KEY PasswordKey;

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

            UPDATE Parish.Family
            SET MissionParishId = @MissionParishId, Name = @Name, HomePhone = @HomePhone, Email = @Email, HeadMemberId = ISNULL(@HeadMemberId, HeadMemberId),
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
               f.MissionParishId, mp.Name AS MissionParishName, f.RegisteredOn, f.AddressLine1, f.AddressLine2, f.City, f.StateId, s.Name AS StateName, f.ZipCode,
               f.CountryId, c.Name AS CountryName, f.IsMailingSameAsPhysical, f.MailingAddressLine1, f.MailingAddressLine2, f.MailingCity, f.MailingStateId,
               ms.Name AS MailingStateName, f.MailingZipCode, f.MailingCountryId, mc.Name AS MailingCountryName, f.IsActive, f.InactiveOn
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
             LEFT JOIN dbo.Parish AS mp ON mp.Id = f.MissionParishId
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
        RETURN;
    END
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Family_BulkUpdate
    @ParishId              int,
    @Ids                   Parish.IdType READONLY,
    @HomePhone             nvarchar(20)  = NULL,
    @MissionParishId       int           = NULL,
    @IsActive              bit           = NULL,
    @MailingCity           nvarchar(100) = NULL,
    @MailingStateId        int           = NULL,
    @MailingZipCode        nvarchar(10)  = NULL,
    @MailingCountryId      int           = NULL,
    @CopyPhysicalToMailing bit           = 0,
    @UpdatedBy             int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @MissionParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @MissionParishId AND MainParishId = @ParishId AND IsDeleted = 0)
    BEGIN
        SELECT -5 AS Result;
        RETURN;
    END

    IF @MailingStateId IS NOT NULL AND @MailingCountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @MailingStateId AND CountryId = @MailingCountryId AND IsActive = 1)
    BEGIN
        SELECT -6 AS Result;
        RETURN;
    END

    DECLARE @Changed int;
    DECLARE @MailingGiven bit = CASE WHEN @MailingCity IS NOT NULL OR @MailingStateId IS NOT NULL OR @MailingZipCode IS NOT NULL OR @MailingCountryId IS NOT NULL THEN 1 ELSE 0 END;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE f
        SET HomePhone = ISNULL(@HomePhone, HomePhone),
            MissionParishId = ISNULL(@MissionParishId, MissionParishId),
            InactiveOn = CASE WHEN @IsActive IS NULL THEN InactiveOn WHEN @IsActive = 1 THEN NULL WHEN IsActive = 1 THEN CAST(SYSUTCDATETIME() AS date) ELSE InactiveOn END,
            IsActive = ISNULL(@IsActive, IsActive),
            IsMailingSameAsPhysical = CASE WHEN @CopyPhysicalToMailing = 1 THEN 1 WHEN @MailingGiven = 1 THEN 0 ELSE IsMailingSameAsPhysical END,
            MailingAddressLine1 = CASE WHEN @CopyPhysicalToMailing = 1 THEN NULL WHEN @MailingGiven = 1 THEN ISNULL(MailingAddressLine1, AddressLine1) ELSE MailingAddressLine1 END,
            MailingAddressLine2 = CASE WHEN @CopyPhysicalToMailing = 1 THEN NULL WHEN @MailingGiven = 1 THEN ISNULL(MailingAddressLine2, AddressLine2) ELSE MailingAddressLine2 END,
            MailingCity = CASE WHEN @CopyPhysicalToMailing = 1 THEN NULL WHEN @MailingGiven = 1 THEN ISNULL(@MailingCity, ISNULL(MailingCity, City)) ELSE MailingCity END,
            MailingStateId = CASE WHEN @CopyPhysicalToMailing = 1 THEN NULL WHEN @MailingCountryId IS NOT NULL THEN @MailingStateId WHEN @MailingGiven = 1 THEN ISNULL(@MailingStateId, ISNULL(MailingStateId, StateId)) ELSE MailingStateId END,
            MailingZipCode = CASE WHEN @CopyPhysicalToMailing = 1 THEN NULL WHEN @MailingGiven = 1 THEN ISNULL(@MailingZipCode, ISNULL(MailingZipCode, ZipCode)) ELSE MailingZipCode END,
            MailingCountryId = CASE WHEN @CopyPhysicalToMailing = 1 THEN NULL WHEN @MailingGiven = 1 THEN ISNULL(@MailingCountryId, ISNULL(MailingCountryId, CountryId)) ELSE MailingCountryId END,
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        FROM Parish.Family AS f
             INNER JOIN @Ids AS i ON i.Id = f.Id
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0;
        SET @Changed = @@ROWCOUNT;

        IF @IsActive IS NOT NULL
        BEGIN
            UPDATE m
            SET m.IsActive = @IsActive, m.UpdatedBy = @UpdatedBy, m.UpdatedAt = SYSUTCDATETIME()
            FROM Parish.Member AS m
                 INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
                 INNER JOIN @Ids AS i ON i.Id = f.Id
            WHERE f.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive <> @IsActive;

            UPDATE u
            SET u.IsActive = CASE WHEN @IsActive = 1 AND m.IsArchived = 0 THEN 1 ELSE 0 END, u.UpdatedBy = @UpdatedBy, u.UpdatedAt = SYSUTCDATETIME()
            FROM dbo.UserDetails AS u
                 INNER JOIN Parish.Member AS m ON m.UserId = u.Id
                 INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
                 INNER JOIN @Ids AS i ON i.Id = f.Id
            WHERE f.ParishId = @ParishId AND m.IsDeleted = 0 AND u.IsDeleted = 0;
        END

        COMMIT TRANSACTION;
        SELECT @Changed AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_FamilyTransfer_Manage
    @ActionId          int,
    @ParishId          int,
    @FamilyId          int           = NULL,
    @ToParishId        int           = NULL,
    @ToMissionParishId int           = NULL,
    @PastorFeedback    nvarchar(max) = NULL,
    @CreatedBy         int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId AND MainParishId IS NULL AND IsDeleted = 0);

    IF @ActionId = 1
    BEGIN
        DECLARE @FromMissionParishId int;
        SELECT @FromMissionParishId = MissionParishId FROM Parish.Family WHERE Id = @FamilyId AND ParishId = @ParishId AND IsDeleted = 0;
        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ToParishId AND DioceseId = @DioceseId AND MainParishId IS NULL AND IsDeleted = 0)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF @ToMissionParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ToMissionParishId AND MainParishId = @ToParishId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @ToParishId <> @ParishId AND EXISTS (SELECT 1 FROM Parish.Family AS f INNER JOIN Parish.Family AS t ON t.ParishId = @ToParishId AND t.Code = f.Code AND t.IsDeleted = 0 WHERE f.Id = @FamilyId)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @ToParishId <> @ParishId AND EXISTS (SELECT 1 FROM Parish.Member AS m INNER JOIN Parish.Member AS t ON t.ParishId = @ToParishId AND t.Code = m.Code AND t.IsDeleted = 0 WHERE m.FamilyId = @FamilyId AND m.IsDeleted = 0)
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Parish.FamilyTransfer (FamilyId, FromParishId, FromMissionParishId, ToParishId, ToMissionParishId, PastorFeedback, CreatedBy)
            VALUES (@FamilyId, @ParishId, @FromMissionParishId, @ToParishId, @ToMissionParishId, @PastorFeedback, @CreatedBy);

            UPDATE Parish.Family
            SET ParishId = @ToParishId, MissionParishId = @ToMissionParishId, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @FamilyId;

            UPDATE Parish.Member
            SET ParishId = @ToParishId, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE FamilyId = @FamilyId AND IsDeleted = 0;

            UPDATE u
            SET u.ParishId = @ToParishId, u.UpdatedBy = @CreatedBy, u.UpdatedAt = SYSUTCDATETIME()
            FROM dbo.UserDetails AS u
                 INNER JOIN Parish.Member AS m ON m.UserId = u.Id
            WHERE m.FamilyId = @FamilyId AND m.IsDeleted = 0;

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

    IF @ActionId = 2
    BEGIN
        SELECT p.Id, p.Name, p.MainParishId
        FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND (p.MainParishId IS NULL OR p.MainParishId <> @ParishId)
        ORDER BY p.MainParishId, p.Name, p.Id;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        SELECT t.Id, f.Name AS FamilyName, fp.Name AS FromParishName, fm.Name AS FromMissionParishName, tp.Name AS ToParishName, tm.Name AS ToMissionParishName,
               t.TransferredAt, t.PastorFeedback
        FROM Parish.FamilyTransfer AS t
             INNER JOIN Parish.Family AS f ON f.Id = t.FamilyId
             INNER JOIN dbo.Parish AS fp ON fp.Id = t.FromParishId
             LEFT JOIN dbo.Parish AS fm ON fm.Id = t.FromMissionParishId
             INNER JOIN dbo.Parish AS tp ON tp.Id = t.ToParishId
             LEFT JOIN dbo.Parish AS tm ON tm.Id = t.ToMissionParishId
        WHERE t.FamilyId = @FamilyId AND f.ParishId = @ParishId AND f.IsDeleted = 0
        ORDER BY t.TransferredAt DESC, t.Id DESC;
        RETURN;
    END
END
GO
