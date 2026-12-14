-- Blood Group optional for parish members (owner request 2026-12-11): a member, a member of a new family, a member of a registration and a member of the
-- family import may be saved without a blood group. A given blood group must still be an active row of dbo.BloodGroup. Staff and religious keep their rule.
--
-- Parish.Member.BloodGroupId              NOT NULL -> NULL (FK_Member_BloodGroup kept; no index or default on the column).
-- Parish.RegistrationMember.BloodGroupId  NOT NULL -> NULL (FK_RegistrationMember_BloodGroup kept).
-- Parish.FamilyMemberType                 re-created with BloodGroupId NULL (a table type cannot be altered: Parish.usp_Family_Manage is dropped first and
--                                         re-created below, text of 885 unchanged).
-- Parish.RegistrationMemberType           re-created with BloodGroupId NULL (Parish.usp_Registration_Manage dropped first and re-created below).
-- Parish.usp_Registration_Manage          re-created from 516: ActionId 1 (submit) checks the blood group only when one is given (else unchanged).
-- Parish.usp_Member_Manage                re-created from 511: the member get (ActionId 4) joins dbo.BloodGroup with a LEFT JOIN, so a member without a blood
--                                         group is still found (BloodGroupId and BloodGroupName NULL); else unchanged.
-- Parish.usp_FamilyImport_Manage          re-created from 518: an empty Blood Group cell is no longer an error (flag 2097152 no longer set); a value that is
--                                         not in the list is still 4194304; else unchanged.
-- Depends on: 064, 066, 075, 082, 099, 511, 516, 518, 885.
-- Order rule: do not run 064, 065, 066, 075, 082, 084, 099, 118, 511, 516, 518, 851 or 885 after this script without running this script again (they re-create
-- these procedures or types with the blood group required).
-- Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: none new; no list query changes.

SET NOCOUNT ON;
GO

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Parish.Member') AND name = N'BloodGroupId' AND is_nullable = 0)
    ALTER TABLE Parish.Member ALTER COLUMN BloodGroupId int NULL;
GO

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Parish.RegistrationMember') AND name = N'BloodGroupId' AND is_nullable = 0)
    ALTER TABLE Parish.RegistrationMember ALTER COLUMN BloodGroupId int NULL;
GO

IF EXISTS (SELECT 1 FROM sys.table_types AS tt INNER JOIN sys.columns AS c ON c.object_id = tt.type_table_object_id
           WHERE tt.name = N'FamilyMemberType' AND SCHEMA_NAME(tt.schema_id) = N'Parish' AND c.name = N'BloodGroupId' AND c.is_nullable = 0)
BEGIN
    IF OBJECT_ID(N'Parish.usp_Family_Manage', N'P') IS NOT NULL
        DROP PROCEDURE Parish.usp_Family_Manage;
    DROP TYPE Parish.FamilyMemberType;
END
GO

IF TYPE_ID(N'Parish.FamilyMemberType') IS NULL
    CREATE TYPE Parish.FamilyMemberType AS TABLE
    (
        RowNo              int           NOT NULL PRIMARY KEY,
        Code               nvarchar(20)  NULL,
        PrefixId           int           NULL,
        FirstName          nvarchar(100) NOT NULL,
        MiddleName         nvarchar(100) NULL,
        LastName           nvarchar(100) NOT NULL,
        DateOfBirth        date          NOT NULL,
        Gender             tinyint       NOT NULL,
        IsHispanic         bit           NULL,
        EthnicityId        int           NOT NULL,
        RelationshipTypeId int           NOT NULL,
        Email              nvarchar(255) NULL,
        Mobile             nvarchar(20)  NOT NULL,
        BloodGroupId       int           NULL,
        MaritalStatus      tinyint       NULL,
        IsHead             bit           NOT NULL,
        HasPortalAccess    bit           NOT NULL,
        LoginEmail         nvarchar(255) NULL,
        Password           nvarchar(40)  NULL
    );
GO

IF EXISTS (SELECT 1 FROM sys.table_types AS tt INNER JOIN sys.columns AS c ON c.object_id = tt.type_table_object_id
           WHERE tt.name = N'RegistrationMemberType' AND SCHEMA_NAME(tt.schema_id) = N'Parish' AND c.name = N'BloodGroupId' AND c.is_nullable = 0)
BEGIN
    IF OBJECT_ID(N'Parish.usp_Registration_Manage', N'P') IS NOT NULL
        DROP PROCEDURE Parish.usp_Registration_Manage;
    DROP TYPE Parish.RegistrationMemberType;
END
GO

IF TYPE_ID(N'Parish.RegistrationMemberType') IS NULL
    CREATE TYPE Parish.RegistrationMemberType AS TABLE
    (
        RowNo              int            NOT NULL PRIMARY KEY,
        PrefixId           int            NULL,
        FirstName          nvarchar(100)  NOT NULL,
        MiddleName         nvarchar(100)  NULL,
        LastName           nvarchar(100)  NOT NULL,
        DateOfBirth        date           NOT NULL,
        Gender             tinyint        NOT NULL,
        IsHispanic         bit            NULL,
        EthnicityId        int            NOT NULL,
        RelationshipTypeId int            NOT NULL,
        Email              nvarchar(255)  NULL,
        Mobile             nvarchar(20)   NOT NULL,
        BloodGroupId       int            NULL,
        MaritalStatus      tinyint        NULL,
        IsHead             bit            NOT NULL,
        StudyLevelId       int            NULL,
        ProgramId          int            NULL,
        OccupationId       int            NULL,
        AnnualIncome       decimal(18, 2) NULL
    );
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
    @CreateAsHousehold       bit                     = 0,
    @HouseholdId             int                     = NULL,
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

    DECLARE @MemberRoleId int = 10, @FamilyKind tinyint = 1, @MemberKind tinyint = 2, @HouseholdKind tinyint = 11;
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

        IF ISNULL(@CreateAsHousehold, 0) = 1 AND @HouseholdId IS NOT NULL
        BEGIN
            SELECT -14 AS Result;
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
        DECLARE @NewHouseholdId int, @HouseholdNumber int, @FamilyHeadId int, @Today date = CAST(SYSUTCDATETIME() AS date);

        BEGIN TRY
            BEGIN TRANSACTION;

            -- The chosen household must be an active, live household of the parish (locked until the commit, so it cannot be deactivated meanwhile).
            IF @HouseholdId IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM Parish.Household WITH (UPDLOCK, HOLDLOCK) WHERE Id = @HouseholdId AND ParishId = @ParishId AND IsActive = 1 AND IsDeleted = 0)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -14 AS Result;
                RETURN;
            END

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

            SET @FamilyHeadId = (SELECT TOP (1) MemberId FROM @Inserted ORDER BY IsHead DESC, RowNo);

            UPDATE Parish.Family
            SET HeadMemberId = @FamilyHeadId
            WHERE Id = @FamilyId;

            -- Create As Household: a household of its own from the family's name and physical address, headed by the Head of Family when that member
            -- meets rule F17 (script 852), else without a head until Change Head Of Household picks one.
            IF ISNULL(@CreateAsHousehold, 0) = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @HouseholdNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @HouseholdKind;
                IF @@ROWCOUNT = 0
                BEGIN
                    SET @HouseholdNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @HouseholdKind, @HouseholdNumber);
                END

                INSERT INTO Parish.Household (ParishId, Code, Name, HeadMemberId, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, CreatedBy)
                SELECT @ParishId,
                       N'HH' + CASE WHEN @HouseholdNumber < 10000 THEN RIGHT(N'000' + CAST(@HouseholdNumber AS nvarchar(10)), 4) ELSE CAST(@HouseholdNumber AS nvarchar(10)) END,
                       @Name,
                       (SELECT m.Id
                        FROM Parish.Member AS m
                             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
                        WHERE m.Id = @FamilyHeadId AND m.IsActive = 1 AND m.IsArchived = 0 AND m.IsDeleted = 0 AND r.IsHeadEligible = 1
                          AND m.DateOfBirth <= DATEADD(YEAR, -18, @Today)),
                       @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @CreatedBy;
                SET @NewHouseholdId = CAST(SCOPE_IDENTITY() AS int);

                INSERT INTO Parish.HouseholdFamily (HouseholdId, FamilyId, StartedOn, CreatedBy) VALUES (@NewHouseholdId, @FamilyId, @Today, @CreatedBy);
            END
            ELSE IF @HouseholdId IS NOT NULL
                INSERT INTO Parish.HouseholdFamily (HouseholdId, FamilyId, StartedOn, CreatedBy) VALUES (@HouseholdId, @FamilyId, @Today, @CreatedBy);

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
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        SELECT h.Id, h.Code, h.Name
        FROM Parish.Household AS h
        WHERE h.ParishId = @ParishId AND h.IsActive = 1 AND h.IsDeleted = 0
          AND (@SearchPattern IS NULL OR h.Code LIKE @SearchPattern OR h.Name LIKE @SearchPattern)
        ORDER BY h.Name, h.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Household AS h
        WHERE h.ParishId = @ParishId AND h.IsActive = 1 AND h.IsDeleted = 0
          AND (@SearchPattern IS NULL OR h.Code LIKE @SearchPattern OR h.Name LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Registration_Manage
    @ActionId                int,
    @ParishId                int                           = NULL,
    @UserId                  int                           = NULL,
    @RegistrationKey         uniqueidentifier              = NULL,
    @Id                      int                           = NULL,
    @Kind                    tinyint                       = NULL,
    @Status                  tinyint                       = NULL,
    @Name                    nvarchar(100)                 = NULL,
    @HomePhone               nvarchar(20)                  = NULL,
    @Email                   nvarchar(255)                 = NULL,
    @AddressLine1            nvarchar(255)                 = NULL,
    @AddressLine2            nvarchar(255)                 = NULL,
    @City                    nvarchar(100)                 = NULL,
    @StateId                 int                           = NULL,
    @ZipCode                 nvarchar(10)                  = NULL,
    @CountryId               int                           = NULL,
    @IsMailingSameAsPhysical bit                           = 1,
    @MailingAddressLine1     nvarchar(255)                 = NULL,
    @MailingAddressLine2     nvarchar(255)                 = NULL,
    @MailingCity             nvarchar(100)                 = NULL,
    @MailingStateId          int                           = NULL,
    @MailingZipCode          nvarchar(10)                  = NULL,
    @MailingCountryId        int                           = NULL,
    @Members                 Parish.RegistrationMemberType READONLY,
    @FamilyId                int                           = NULL,
    @Reason                  nvarchar(500)                 = NULL,
    @PageNumber              int                           = 1,
    @PageSize                int                           = 10,
    @Search                  nvarchar(100)                 = NULL,
    @SortBy                  nvarchar(50)                  = NULL,
    @SortDescending          bit                           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @FamilyKind tinyint = 1, @MemberKind tinyint = 2, @MaxMembers int = 50;

    IF @ActionId = 1
    BEGIN
        DECLARE @IsOpen bit, @PastorId int;
        SELECT @ParishId = p.Id, @IsOpen = p.IsMemberRegistrationEnabled, @PastorId = p.PastorId
        FROM Parish.ParishSetting AS ps
             INNER JOIN dbo.Parish AS p ON p.Id = ps.ParishId
        WHERE ps.RegistrationKey = @RegistrationKey AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        IF @ParishId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @IsOpen = 0
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        DECLARE @MemberCount int = (SELECT COUNT(1) FROM @Members);
        IF @Kind IS NULL OR @Kind NOT IN (1, 2) OR @MemberCount = 0 OR @MemberCount > @MaxMembers OR (@Kind = @MemberKind AND @MemberCount <> 1)
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Members AS m
                   WHERE (m.PrefixId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Prefix WHERE Id = m.PrefixId AND IsActive = 1))
                      OR NOT EXISTS (SELECT 1 FROM dbo.Ethnicity WHERE Id = m.EthnicityId AND IsActive = 1)
                      OR NOT EXISTS (SELECT 1 FROM Parish.RelationshipType WHERE Id = m.RelationshipTypeId AND IsActive = 1)
                      OR (m.BloodGroupId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.BloodGroup WHERE Id = m.BloodGroupId AND IsActive = 1))
                      OR (m.StudyLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.StudyLevel WHERE Id = m.StudyLevelId AND ParishId = @ParishId))
                      OR (m.ProgramId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Program WHERE Id = m.ProgramId AND ParishId = @ParishId
                                                                   AND (m.StudyLevelId IS NULL OR StudyLevelId IS NULL OR StudyLevelId = m.StudyLevelId)))
                      OR (m.OccupationId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Occupation WHERE Id = m.OccupationId AND ParishId = @ParishId))
                      OR m.AnnualIncome < 0)
        BEGIN
            SELECT -15 AS Result;
            RETURN;
        END

        IF @Kind = @FamilyKind
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
               OR (@IsMailingSameAsPhysical = 0 AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @MailingCountryId AND IsActive = 1))
            BEGIN
                SELECT -15 AS Result;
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

            IF @IsMailingSameAsPhysical = 1
            BEGIN
                SELECT @MailingAddressLine1 = NULL, @MailingAddressLine2 = NULL, @MailingCity = NULL, @MailingStateId = NULL, @MailingZipCode = NULL, @MailingCountryId = NULL;
            END
        END
        ELSE
        BEGIN
            -- A member registration keeps the member's name, e-mail and mobile in the registration row (the grid and the search read one column) and, since script
            -- 099 (P62), the member's own address: one address, no mailing address, checked like a family's; it is the address of the one-person family (P61).
            SELECT @Name = LEFT(m.LastName + N', ' + m.FirstName, 210), @Email = NULLIF(m.Email, N''), @HomePhone = m.Mobile FROM @Members AS m;

            IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
            BEGIN
                SELECT -15 AS Result;
                RETURN;
            END

            IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
            BEGIN
                SELECT -6 AS Result;
                RETURN;
            END

            IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
            BEGIN
                SELECT -8 AS Result;
                RETURN;
            END

            SELECT @IsMailingSameAsPhysical = 1, @MailingAddressLine1 = NULL, @MailingAddressLine2 = NULL, @MailingCity = NULL, @MailingStateId = NULL,
                   @MailingZipCode = NULL, @MailingCountryId = NULL;
        END

        IF @Email IS NOT NULL
           AND ((@Kind = @FamilyKind AND EXISTS (SELECT 1 FROM Parish.Family WHERE Email = @Email AND IsDeleted = 0))
                OR EXISTS (SELECT 1 FROM Parish.Registration WHERE ParishId = @ParishId AND Email = @Email AND Kind = @Kind AND Status = 1))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        DECLARE @NewId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Parish.Registration (ParishId, Kind, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical,
                                             MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId)
            VALUES (@ParishId, @Kind, @Name, NULLIF(@HomePhone, N''), @Email, @AddressLine1, NULLIF(@AddressLine2, N''), @City, @StateId, @ZipCode, @CountryId, @IsMailingSameAsPhysical,
                    @MailingAddressLine1, NULLIF(@MailingAddressLine2, N''), @MailingCity, @MailingStateId, @MailingZipCode, @MailingCountryId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            -- The head is the member marked head, else the first row (the rule of the family form).
            INSERT INTO Parish.RegistrationMember (RegistrationId, RowNo, IsHead, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, Gender, IsHispanic, EthnicityId,
                                                   RelationshipTypeId, Email, Mobile, BloodGroupId, MaritalStatus, StudyLevelId, ProgramId, OccupationId, AnnualIncome)
            SELECT @NewId, m.RowNo,
                   CASE WHEN @Kind = @FamilyKind AND m.RowNo = (SELECT TOP (1) h.RowNo FROM @Members AS h ORDER BY h.IsHead DESC, h.RowNo) THEN 1 ELSE 0 END,
                   m.PrefixId, m.FirstName, NULLIF(m.MiddleName, N''), m.LastName, m.DateOfBirth, m.Gender, m.IsHispanic, m.EthnicityId, m.RelationshipTypeId,
                   NULLIF(m.Email, N''), m.Mobile, m.BloodGroupId, m.MaritalStatus, m.StudyLevelId, m.ProgramId, m.OccupationId, m.AnnualIncome
            FROM @Members AS m;

            IF @PastorId IS NOT NULL
            BEGIN
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                VALUES (@ParishId, @PastorId, NULL, LEFT(CASE @Kind WHEN @FamilyKind THEN N'New Family Registration: ' ELSE N'New Member Registration: ' END + @Name, 200), NULL, N'/registrations');
            END

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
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
        DECLARE @RegKind tinyint, @RegStatus tinyint, @RegEmail nvarchar(255), @DioceseId int, @FamilyPrefix nvarchar(15), @MemberPrefix nvarchar(15);
        DECLARE @FamilyCode nvarchar(20), @NextNumber int, @People int, @LastMemberNumber int, @NewFamilyId int;
        DECLARE @Inserted TABLE (RowNo int NOT NULL PRIMARY KEY, MemberId int NOT NULL, IsHead bit NOT NULL);

        SELECT @DioceseId = p.DioceseId, @FamilyPrefix = ps.FamilyCodePrefix, @MemberPrefix = ps.MemberCodePrefix
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
        WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @RegKind = Kind, @RegStatus = Status, @RegEmail = Email
            FROM Parish.Registration WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND ParishId = @ParishId;

            IF @RegKind IS NULL OR @DioceseId IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @RegStatus <> 1
            BEGIN
                COMMIT TRANSACTION;
                SELECT -98 AS Result;
                RETURN;
            END

            SET @People = (SELECT COUNT(1) FROM Parish.RegistrationMember WHERE RegistrationId = @Id);

            -- A member approved without a family (P61) needs the address the member gave (registrations sent before script 099 have none).
            IF @RegKind = @MemberKind AND @FamilyId IS NULL
               AND NOT EXISTS (SELECT 1 FROM Parish.Registration WHERE Id = @Id AND AddressLine1 IS NOT NULL AND City IS NOT NULL AND ZipCode IS NOT NULL AND CountryId IS NOT NULL)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -16 AS Result;
                RETURN;
            END

            IF @RegKind = @FamilyKind OR @FamilyId IS NULL
            BEGIN
                IF @RegEmail IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.Family WHERE Email = @RegEmail AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -97 AS Result;
                    RETURN;
                END

                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @FamilyKind;
                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @FamilyKind, @NextNumber);
                END
                SET @FamilyCode = ISNULL(@FamilyPrefix, N'') + CAST(@NextNumber AS nvarchar(10));

                IF EXISTS (SELECT 1 FROM Parish.Family WHERE ParishId = @ParishId AND Code = @FamilyCode AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END
            ELSE
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @FamilyId AND ParishId = @ParishId AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @FamilyId AND IsActive = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -9 AS Result;
                    RETURN;
                END
            END

            UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
            SET @LastMemberNumber = LastNumber = LastNumber + @People
            WHERE ParishId = @ParishId AND CodeKind = @MemberKind;
            IF @@ROWCOUNT = 0
            BEGIN
                SET @LastMemberNumber = @People;
                INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @MemberKind, @LastMemberNumber);
            END

            DECLARE @Codes TABLE (RowNo int NOT NULL PRIMARY KEY, Code nvarchar(20) NOT NULL);
            INSERT INTO @Codes (RowNo, Code)
            SELECT r.RowNo, ISNULL(@MemberPrefix, N'') + CAST(@LastMemberNumber - @People + ROW_NUMBER() OVER (ORDER BY r.RowNo) AS nvarchar(10))
            FROM Parish.RegistrationMember AS r
            WHERE r.RegistrationId = @Id;

            IF EXISTS (SELECT 1 FROM @Codes AS c INNER JOIN Parish.Member AS x ON x.ParishId = @ParishId AND x.Code = c.Code AND x.IsDeleted = 0)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -13 AS Result;
                RETURN;
            END

            IF @RegKind = @FamilyKind OR @FamilyId IS NULL
            BEGIN
                -- A family registration's family, or the one-person family of a member (named after the member's last name, the member's mobile and e-mail).
                INSERT INTO Parish.Family (ParishId, MissionParishId, Code, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                                           IsMailingSameAsPhysical, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId,
                                           IsActive, CreatedBy)
                SELECT ParishId, NULL, @FamilyCode,
                       CASE WHEN Kind = @MemberKind THEN (SELECT TOP (1) rm.LastName FROM Parish.RegistrationMember AS rm WHERE rm.RegistrationId = @Id ORDER BY rm.RowNo) ELSE Name END,
                       ISNULL(HomePhone, N''), Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                       IsMailingSameAsPhysical, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId, 1, @UserId
                FROM Parish.Registration
                WHERE Id = @Id;
                SET @NewFamilyId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                SET @NewFamilyId = @FamilyId;
            END

            MERGE Parish.Member AS target
            USING (SELECT r.RowNo, r.IsHead, c.Code, r.PrefixId, r.FirstName, r.MiddleName, r.LastName, r.DateOfBirth, r.Gender, r.IsHispanic, r.EthnicityId,
                          r.RelationshipTypeId, r.Email, r.Mobile, r.BloodGroupId, r.MaritalStatus, r.StudyLevelId, r.ProgramId, r.OccupationId, r.AnnualIncome
                   FROM Parish.RegistrationMember AS r
                        INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                   WHERE r.RegistrationId = @Id) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (ParishId, FamilyId, UserId, Code, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, Gender, IsHispanic, EthnicityId, RelationshipTypeId, Email, Mobile,
                        BloodGroupId, MaritalStatus, StudyLevelId, ProgramId, OccupationId, AnnualIncome, HasPortalAccess, IsActive, CreatedBy)
                VALUES (@ParishId, @NewFamilyId, NULL, source.Code, source.PrefixId, source.FirstName, source.MiddleName, source.LastName, source.DateOfBirth, source.Gender,
                        source.IsHispanic, source.EthnicityId, source.RelationshipTypeId, source.Email, source.Mobile, source.BloodGroupId, source.MaritalStatus,
                        source.StudyLevelId, source.ProgramId, source.OccupationId, source.AnnualIncome, 0, 1, @UserId)
            OUTPUT source.RowNo, inserted.Id, source.IsHead INTO @Inserted (RowNo, MemberId, IsHead);

            INSERT INTO Parish.MemberSacrament (MemberId, UpdatedBy)
            SELECT MemberId, @UserId FROM @Inserted;

            UPDATE r
            SET r.MemberId = i.MemberId
            FROM Parish.RegistrationMember AS r
                 INNER JOIN @Inserted AS i ON i.RowNo = r.RowNo
            WHERE r.RegistrationId = @Id;

            IF @RegKind = @FamilyKind OR @FamilyId IS NULL
            BEGIN
                UPDATE Parish.Family
                SET HeadMemberId = (SELECT TOP (1) MemberId FROM @Inserted ORDER BY IsHead DESC, RowNo)
                WHERE Id = @NewFamilyId;
            END

            UPDATE Parish.Registration
            SET Status = 2, DecidedBy = @UserId, DecidedAt = SYSUTCDATETIME(), FamilyId = @NewFamilyId
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT @NewFamilyId AS Result;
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
        DECLARE @Current tinyint;
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Current = Status FROM Parish.Registration WITH (UPDLOCK) WHERE Id = @Id AND ParishId = @ParishId;

            IF @Current IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @Current <> 1
            BEGIN
                COMMIT TRANSACTION;
                SELECT -98 AS Result;
                RETURN;
            END

            UPDATE Parish.Registration
            SET Status = 3, Reason = @Reason, DecidedBy = @UserId, DecidedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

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
        SELECT r.Id, r.Kind, r.Status, r.Name, r.HomePhone, r.Email, r.AddressLine1, r.AddressLine2, r.City, r.StateId, s.Name AS StateName, r.ZipCode, r.CountryId,
               c.Name AS CountryName, r.IsMailingSameAsPhysical, r.MailingAddressLine1, r.MailingAddressLine2, r.MailingCity, r.MailingStateId, ms.Name AS MailingStateName,
               r.MailingZipCode, r.MailingCountryId, mc.Name AS MailingCountryName, r.SubmittedAt, r.DecidedAt,
               NULLIF(LTRIM(RTRIM(ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N''))), N'') AS DecidedByName, r.Reason, r.FamilyId, f.Code AS FamilyCode,
               f.Name AS FamilyName
        FROM Parish.Registration AS r
             LEFT JOIN dbo.State AS s ON s.Id = r.StateId
             LEFT JOIN dbo.Country AS c ON c.Id = r.CountryId
             LEFT JOIN dbo.State AS ms ON ms.Id = r.MailingStateId
             LEFT JOIN dbo.Country AS mc ON mc.Id = r.MailingCountryId
             LEFT JOIN dbo.UserDetails AS d ON d.Id = r.DecidedBy
             LEFT JOIN Parish.Family AS f ON f.Id = r.FamilyId
        WHERE r.Id = @Id AND r.ParishId = @ParishId;

        SELECT m.RowNo, m.IsHead, p.Name AS PrefixName, m.FirstName, m.MiddleName, m.LastName, m.DateOfBirth, m.Gender, m.IsHispanic, e.Name AS EthnicityName,
               t.Name AS RelationshipName, m.Email, m.Mobile, b.Code AS BloodGroupCode, m.MaritalStatus, m.MemberId, x.Code AS MemberCode,
               sl.Name AS StudyLevelName, pg.Name AS ProgramName, oc.Name AS OccupationName, m.AnnualIncome
        FROM Parish.RegistrationMember AS m
             INNER JOIN Parish.Registration AS r ON r.Id = m.RegistrationId
             LEFT JOIN dbo.Prefix AS p ON p.Id = m.PrefixId
             LEFT JOIN dbo.Ethnicity AS e ON e.Id = m.EthnicityId
             LEFT JOIN Parish.RelationshipType AS t ON t.Id = m.RelationshipTypeId
             LEFT JOIN dbo.BloodGroup AS b ON b.Id = m.BloodGroupId
             LEFT JOIN Parish.Member AS x ON x.Id = m.MemberId
             LEFT JOIN Parish.StudyLevel AS sl ON sl.Id = m.StudyLevelId
             LEFT JOIN Parish.Program AS pg ON pg.Id = m.ProgramId
             LEFT JOIN Parish.Occupation AS oc ON oc.Id = m.OccupationId
        WHERE m.RegistrationId = @Id AND r.ParishId = @ParishId
        ORDER BY m.IsHead DESC, m.RowNo;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @SortKey nvarchar(50) = CASE WHEN @SortBy = N'name' THEN N'name' ELSE N'submittedAt' END;
        -- The default order is the newest first: submittedAt ascending on request reverses it.
        DECLARE @Descending bit = CASE WHEN @SortKey = N'submittedAt' THEN CASE WHEN @SortBy = N'submittedAt' THEN ISNULL(@SortDescending, 0) ELSE 1 END ELSE ISNULL(@SortDescending, 0) END;

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM Parish.Registration AS r
        WHERE r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR r.Name LIKE @SearchPattern OR r.Email LIKE @SearchPattern OR r.HomePhone LIKE @SearchPattern OR CONVERT(varchar(10), r.SubmittedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.SubmittedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.SubmittedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.SubmittedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.SubmittedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern
               OR CASE r.Status WHEN 1 THEN N'Waiting' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern
               OR (r.Kind = 1 AND ((SELECT TOP (1) m.LastName + N', ' + m.FirstName FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id ORDER BY m.IsHead DESC, m.RowNo) LIKE @SearchPattern
                                   OR CAST((SELECT COUNT(1) FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id) AS nvarchar(20)) LIKE @SearchPattern))
               OR EXISTS (SELECT 1 FROM Parish.Family AS sf WHERE sf.Id = r.FamilyId AND sf.Code LIKE @SearchPattern))
        ORDER BY
            CASE WHEN @SortKey = N'name' AND @Descending = 0 THEN r.Name END ASC,
            CASE WHEN @SortKey = N'name' AND @Descending = 1 THEN r.Name END DESC,
            CASE WHEN @SortKey = N'submittedAt' AND @Descending = 0 THEN r.SubmittedAt END ASC,
            CASE WHEN @SortKey = N'submittedAt' AND @Descending = 1 THEN r.SubmittedAt END DESC,
            CASE WHEN @Descending = 0 THEN r.Id END ASC,
            CASE WHEN @Descending = 1 THEN r.Id END DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT r.Id, r.Kind, r.Status, r.Name, r.Email, r.HomePhone,
               (SELECT COUNT(1) FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id) AS MemberCount,
               (SELECT TOP (1) m.LastName + N', ' + m.FirstName FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id ORDER BY m.IsHead DESC, m.RowNo) AS HeadName,
               r.SubmittedAt, r.DecidedAt, NULLIF(LTRIM(RTRIM(ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N''))), N'') AS DecidedByName, r.Reason, r.FamilyId,
               f.Code AS FamilyCode
        FROM @Page AS pg
             INNER JOIN Parish.Registration AS r ON r.Id = pg.Id
             LEFT JOIN dbo.UserDetails AS d ON d.Id = r.DecidedBy
             LEFT JOIN Parish.Family AS f ON f.Id = r.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1)
        FROM Parish.Registration AS r
        WHERE r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR r.Name LIKE @SearchPattern OR r.Email LIKE @SearchPattern OR r.HomePhone LIKE @SearchPattern OR CONVERT(varchar(10), r.SubmittedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.SubmittedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.SubmittedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.SubmittedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.SubmittedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern
               OR CASE r.Status WHEN 1 THEN N'Waiting' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern
               OR (r.Kind = 1 AND ((SELECT TOP (1) m.LastName + N', ' + m.FirstName FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id ORDER BY m.IsHead DESC, m.RowNo) LIKE @SearchPattern
                                   OR CAST((SELECT COUNT(1) FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id) AS nvarchar(20)) LIKE @SearchPattern))
               OR EXISTS (SELECT 1 FROM Parish.Family AS sf WHERE sf.Id = r.FamilyId AND sf.Code LIKE @SearchPattern));
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        DECLARE @FormParishId int, @FormCountryId int, @FormStateId int;
        SELECT @FormParishId = p.Id, @FormCountryId = p.CountryId, @FormStateId = p.StateId
        FROM Parish.ParishSetting AS ps
             INNER JOIN dbo.Parish AS p ON p.Id = ps.ParishId
        WHERE ps.RegistrationKey = @RegistrationKey AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        SELECT p.Name AS ParishName, p.AddressLine1, p.AddressLine2, p.City, s.Name AS StateName, p.ZipCode, c.Name AS CountryName,
               NULLIF(LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))), N'') AS PastorName, p.IsMemberRegistrationEnabled AS IsOpen,
               p.CountryId AS ParishCountryId, p.StateId AS ParishStateId
        FROM dbo.Parish AS p
             LEFT JOIN dbo.State AS s ON s.Id = p.StateId
             LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId AND u.IsDeleted = 0
        WHERE p.Id = @FormParishId;

        IF @FormParishId IS NULL
            RETURN;

        SELECT c.Id AS CountryId, c.Name AS CountryName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
        SELECT Id, Name FROM dbo.Prefix WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM dbo.Ethnicity WHERE IsActive = 1 ORDER BY Name, Id;
        SELECT Id, Code, Name FROM dbo.BloodGroup WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM Parish.RelationshipType WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM Parish.StudyLevel WHERE ParishId = @FormParishId ORDER BY Name, Id;
        SELECT Id, Name, StudyLevelId FROM Parish.Program WHERE ParishId = @FormParishId ORDER BY Name, Id;
        SELECT Id, Name FROM Parish.Occupation WHERE ParishId = @FormParishId ORDER BY Name, Id;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND MainParishId IS NULL AND IsDeleted = 0)
            RETURN;

        IF NOT EXISTS (SELECT 1 FROM Parish.ParishSetting WHERE ParishId = @ParishId)
        BEGIN
            BEGIN TRY
                INSERT INTO Parish.ParishSetting (ParishId, CreatedBy) VALUES (@ParishId, @UserId);
            END TRY
            BEGIN CATCH
                -- Another caller created the row first (2627 / 2601): its key is read below.
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        SELECT ps.RegistrationKey, p.IsMemberRegistrationEnabled AS IsOpen
        FROM Parish.ParishSetting AS ps
             INNER JOIN dbo.Parish AS p ON p.Id = ps.ParishId
        WHERE ps.ParishId = @ParishId;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @Families TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Families (Id)
        SELECT f.Id
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@SearchPattern IS NULL OR f.Name + N' (' + f.Code + CASE WHEN f.IsActive = 1 THEN N'' ELSE N', Inactive' END + N')' LIKE @SearchPattern)
        ORDER BY f.Name, f.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT f.Id, f.Code, f.Name, f.IsActive
        FROM @Families AS x
             INNER JOIN Parish.Family AS f ON f.Id = x.Id
        ORDER BY x.RowNo;

        SELECT COUNT(1)
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@SearchPattern IS NULL OR f.Name + N' (' + f.Code + CASE WHEN f.IsActive = 1 THEN N'' ELSE N', Inactive' END + N')' LIKE @SearchPattern);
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
             LEFT JOIN dbo.BloodGroup AS b ON b.Id = m.BloodGroupId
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
                   + CASE WHEN m.BloodGroup IS NOT NULL AND bg.Id IS NULL THEN 4194304 ELSE 0 END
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
