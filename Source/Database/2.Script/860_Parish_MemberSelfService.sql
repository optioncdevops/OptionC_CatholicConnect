-- Member self-service of the Parish portal (owner request 2026-12-10, after the static prototype https://demo.optionc.com/parish/: My Profile, Family Profile,
-- My Parish Profile, Sacramental Records). Builds on phase 16 (848 Member Portal, 852 Households). Owner choices of 2026-12-10: a General Settings flag lets the
-- Head of Family update the family's contact and address, a second flag lets a member update their own mobile and e-mail; with a flag off the page is read only
-- (no update-request workflow); names, dates of birth, relationships and sacraments stay with the parish office. The Add Family form gets "Create As Household"
-- (ticked: the new family also becomes a household of its own; unticked: the family joins an active household chosen from a list).
--
-- Parish.ParishSetting   + AllowFamilyHeadUpdate bit NOT NULL DEFAULT 0, + AllowMemberContactUpdate bit NOT NULL DEFAULT 0 (a parish without a row: both off).
-- Parish.usp_ParishSetting_Manage  re-created from 073: ActionId 1 answers the two flags; ActionId 2 takes @AllowFamilyHeadUpdate and @AllowMemberContactUpdate
--                        (NULL keeps the stored value, a new row stores 0). ActionIds 3 to 5 unchanged.
-- Parish.ModuleFeature   310 My Parish Profile (/my-parish-profile), Kind 2, child of 300 My Family; Parish.ModuleRight role 10 Member Read Only (2), ParishId NULL.
--                        The script stops when 310 belongs to another row (309 is the Virtual Store "Master" row of script 796).
-- Parish.usp_Family_Manage  re-created from 851 with:
--     ActionId 1 (add) @CreateAsHousehold bit = 0 and @HouseholdId int = NULL: both given, or @HouseholdId not an active, live household of the parish, is -14
--         (nothing written). Ticked: a household is created in the same transaction (code HH0001.. from Parish.CodeCounter kind 11 as in 852, the family's name
--         and physical address, Head of Household = the new Head of Family when that member meets rule F17 (active, 18 or older, head-eligible relationship),
--         else none) with one current association; @HouseholdId: one current association with that household. Neither: no household, as before (the defaults
--         keep every other caller unchanged).
--     ActionId 7 (new) households: one page of the active, live households of the parish (search anywhere in the code and name, sort name, then Id), then
--         the count; the list of the Add Family form.
--     An unknown ActionId now ends in THROW. ActionIds 2 to 6 unchanged.
-- Parish.usp_FamilyProfile_Get  re-created from 852: result set 1 adds the address ids and the mailing address (for the edit dialog) and CanEditFamily (the caller
--                        is the Head of Family and AllowFamilyHeadUpdate is on); result set 2 adds HasPhoto per member (the photo itself through
--                        usp_MemberProfile_Manage ActionId 3).
-- Parish.usp_FamilyProfile_Update (one job): the Head of Family updates the family's home phone, e-mail, physical and mailing address. Result 1 done, 0 the account
--                        has no live member, -1 AllowFamilyHeadUpdate is off, -2 the caller is not the Head of Family, -3 a state is not a state of its country,
--                        -4 a country has states and none was chosen, -5 the e-mail belongs to another live family.
-- Parish.usp_MemberProfile_Manage, @ActionId in ascending order with no gaps; @ParishId and @UserId are the token's:
--   1 = my member profile (One)   result set 1: the member linked to the account (personal details, contact, family, household, parish) and CanEditContact
--                                 (AllowMemberContactUpdate) and HasPhoto; no row when the account has no live member. Result set 2: the live members of the
--                                 family with the name, relationship, head flag, status and HasPhoto only (owner decision F16).
--   2 = update my contact (Two)   @Mobile, @Email (NULL or empty clears it): only Parish.Member.Mobile and Email change, never the sign-in e-mail. Result 1 done,
--                                 0 no live member, -1 AllowMemberContactUpdate is off.
--   3 = photo file (Three)        @MemberId NULL = the caller, else a live, not archived member of the caller's family: PhotoFileName (no row when none or not
--                                 in the family). Owner request 2026-12-10: every member's photo is shown on the member pages, never required.
--   4 = set my photo (Four)       @PhotoFileName (NULL removes it): the caller's own Parish.Member.PhotoFileName, the same column the Member form writes. Result
--                                 1 done with PreviousPhotoFileName (the service deletes that file), 0 no live member, -1 AllowMemberContactUpdate is off (a
--                                 read-only page offers no upload).
-- Parish.usp_SacramentalRecord_Manage  re-created from 848 with ActionId 3 (Three) sacrament status: per viewable member (rule F4 of ActionId 1) whether Baptism,
--                        Holy Eucharist, Confirmation and Matrimony are received: a live register entry linked to the member in any parish, or a date in the
--                        member's sacrament summary (Parish.MemberSacrament). ActionIds 1 and 2 unchanged.
-- Parish.usp_MyParishProfile_Get (@ParishId; one job): the caller's parish for the My Parish Profile page, read only. Result sets: 1 the parish (name, patron,
--                        diocese, vicariate, established, address, phones, e-mail, website, landmark, history); 2 the parish priest and the clergy (name, role);
--                        3 the mass schedule (weekly, daily and monthly schedules, and dated feasts and special services from today), one row per time;
--                        4 the active ministries (councils, associations, communities: Kind and name); 5 the active staff (name, designation = role, contact
--                        e-mail only, never the sign-in e-mail). Bounded per parish, not paged.
-- Depends on: 059, 073 (ParishSetting), 089 (mass schedule), 100 (vw_Ministry), 070 (Staff), 615 (ParishClergy roles), 748 (IsHeadEligible), 848, 851, 852.
-- Order rule: do not run 059, 073, 848, 851 or 852 after this script without running this script again (they re-create procedures it replaces).
-- Safe to run more than once. Run with sqlcmd -C -I -b (filtered indexes).
-- Indexes: none new. The member lookup uses UX_Member_UserId, the members IX_Member_FamilyId, the households UX_Household_ParishId_Code / IX_Household_List,
-- the registers the member indexes listed in 848, the parish profile PK_Parish, IX_MassSchedule_ParishId, IX_Association_List / IX_Council_List and the
-- community list index, IX_Staff_List.

SET NOCOUNT ON;
GO

IF COL_LENGTH(N'Parish.ParishSetting', N'AllowFamilyHeadUpdate') IS NULL
    ALTER TABLE Parish.ParishSetting ADD AllowFamilyHeadUpdate bit NOT NULL CONSTRAINT DF_ParishSetting_AllowFamilyHeadUpdate DEFAULT (0);
GO
IF COL_LENGTH(N'Parish.ParishSetting', N'AllowMemberContactUpdate') IS NULL
    ALTER TABLE Parish.ParishSetting ADD AllowMemberContactUpdate bit NOT NULL CONSTRAINT DF_ParishSetting_AllowMemberContactUpdate DEFAULT (0);
GO

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 310)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (310, 300, N'My Parish Profile', 2, N'/my-parish-profile', NULL, 12, 1);
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 310 AND Title = N'My Parish Profile' AND RoutePath = N'/my-parish-profile')
    THROW 50004, 'Parish.ModuleFeature 310 is used by another row: choose the next free id for My Parish Profile.', 1;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, 10, 310, 2
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = 10 AND mr.FeatureId = 310);
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishSetting_Manage
    @ActionId                    int,
    @ParishId                    int,
    @IsAutomaticCode             bit          = NULL,
    @FamilyCodePrefix            nvarchar(15) = NULL,
    @MemberCodePrefix            nvarchar(15) = NULL,
    @StaffCodePrefix             nvarchar(15) = NULL,
    @BaptismCodePrefix           nvarchar(5)  = NULL,
    @EucharistCodePrefix         nvarchar(5)  = NULL,
    @ConfirmationCodePrefix      nvarchar(5)  = NULL,
    @MatrimonyCodePrefix         nvarchar(5)  = NULL,
    @AnointingCodePrefix         nvarchar(5)  = NULL,
    @BereavementCodePrefix       nvarchar(5)  = NULL,
    @IsMemberRegistrationEnabled bit          = NULL,
    @AllowFamilyHeadUpdate       bit          = NULL,
    @AllowMemberContactUpdate    bit          = NULL,
    @BannerId                    int          = NULL,
    @OriginalFileName            nvarchar(255) = NULL,
    @StoredFileName              nvarchar(100) = NULL,
    @CreatedBy                   int          = NULL,
    @UpdatedBy                   int          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT IN (1, 2, 3, 4, 5)
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @MaxBanners int = 10;

    IF @ActionId = 1
    BEGIN
        -- The settings of the parish (a parish without a row has automatic codes, no prefix and both self-service flags off), then its banners.
        SELECT p.Id AS ParishId,
               p.Code AS ParishCode,
               p.Name AS ParishName,
               ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode,
               s.FamilyCodePrefix,
               s.MemberCodePrefix,
               s.StaffCodePrefix,
               s.BaptismCodePrefix,
               s.EucharistCodePrefix,
               s.ConfirmationCodePrefix,
               s.MatrimonyCodePrefix,
               s.AnointingCodePrefix,
               s.BereavementCodePrefix,
               p.IsMemberRegistrationEnabled,
               ISNULL(s.AllowFamilyHeadUpdate, CAST(0 AS bit)) AS AllowFamilyHeadUpdate,
               ISNULL(s.AllowMemberContactUpdate, CAST(0 AS bit)) AS AllowMemberContactUpdate
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;

        SELECT b.Id, b.OriginalFileName, b.SortOrder
        FROM Parish.BannerImage AS b
        WHERE b.ParishId = @ParishId
        ORDER BY b.SortOrder, b.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;

        -- The prefixes are kept only for automatic codes (a manual parish has none to apply).
        UPDATE Parish.ParishSetting
        SET IsAutomaticCode = @IsAutomaticCode,
            FamilyCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @FamilyCodePrefix END,
            MemberCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @MemberCodePrefix END,
            StaffCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @StaffCodePrefix END,
            BaptismCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @BaptismCodePrefix END,
            EucharistCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @EucharistCodePrefix END,
            ConfirmationCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @ConfirmationCodePrefix END,
            MatrimonyCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @MatrimonyCodePrefix END,
            AnointingCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @AnointingCodePrefix END,
            BereavementCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @BereavementCodePrefix END,
            AllowFamilyHeadUpdate = ISNULL(@AllowFamilyHeadUpdate, AllowFamilyHeadUpdate),
            AllowMemberContactUpdate = ISNULL(@AllowMemberContactUpdate, AllowMemberContactUpdate),
            UpdatedBy = @UpdatedBy,
            UpdatedAt = SYSUTCDATETIME()
        WHERE ParishId = @ParishId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode, FamilyCodePrefix, MemberCodePrefix, StaffCodePrefix, BaptismCodePrefix, EucharistCodePrefix,
                                              ConfirmationCodePrefix, MatrimonyCodePrefix, AnointingCodePrefix, BereavementCodePrefix, AllowFamilyHeadUpdate,
                                              AllowMemberContactUpdate, CreatedBy)
            SELECT @ParishId, @IsAutomaticCode,
                   CASE WHEN @IsAutomaticCode = 1 THEN @FamilyCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @MemberCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @StaffCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @BaptismCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @EucharistCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @ConfirmationCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @MatrimonyCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @AnointingCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @BereavementCodePrefix END,
                   ISNULL(@AllowFamilyHeadUpdate, 0),
                   ISNULL(@AllowMemberContactUpdate, 0),
                   @UpdatedBy;
        END

        UPDATE dbo.Parish
        SET IsMemberRegistrationEnabled = @IsMemberRegistrationEnabled,
            UpdatedBy = @UpdatedBy,
            UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @ParishId;

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;

        IF (SELECT COUNT(*) FROM Parish.BannerImage WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId) >= @MaxBanners
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -3 AS Result;
            RETURN;
        END

        INSERT INTO Parish.BannerImage (ParishId, OriginalFileName, StoredFileName, SortOrder, CreatedBy)
        SELECT @ParishId, @OriginalFileName, @StoredFileName, ISNULL(MAX(SortOrder), 0) + 1, @CreatedBy
        FROM Parish.BannerImage
        WHERE ParishId = @ParishId;

        COMMIT TRANSACTION;
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        DECLARE @Removed TABLE (StoredFileName nvarchar(100) NOT NULL);

        DELETE FROM Parish.BannerImage
        OUTPUT DELETED.StoredFileName INTO @Removed (StoredFileName)
        WHERE Id = @BannerId AND ParishId = @ParishId;

        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result,
               (SELECT TOP (1) StoredFileName FROM @Removed) AS StoredFileName;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT b.StoredFileName, b.OriginalFileName
        FROM Parish.BannerImage AS b
        WHERE b.Id = @BannerId AND b.ParishId = @ParishId;
        RETURN;
    END
END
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

CREATE OR ALTER PROCEDURE Parish.usp_FamilyProfile_Get
    @ParishId int,
    @UserId   int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnMemberId int, @FamilyId int;
    SELECT TOP (1) @OwnMemberId = m.Id, @FamilyId = m.FamilyId
    FROM Parish.Member AS m
         INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.IsDeleted = 0
    WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0;

    DECLARE @AllowHeadUpdate bit = ISNULL((SELECT AllowFamilyHeadUpdate FROM Parish.ParishSetting WHERE ParishId = @ParishId), 0);

    SELECT f.Id, f.Code, f.Name, p.Name AS ParishName, d.Name AS DioceseName, mp.Name AS MissionParishName,
           f.AddressLine1, f.AddressLine2, f.City, f.StateId, s.Name AS StateName, f.ZipCode, f.CountryId, c.Name AS CountryName,
           f.IsMailingSameAsPhysical, f.MailingAddressLine1, f.MailingAddressLine2, f.MailingCity, f.MailingStateId, ms.Name AS MailingStateName, f.MailingZipCode,
           f.MailingCountryId, mc.Name AS MailingCountryName,
           f.HomePhone, f.Email, f.RegisteredOn, f.IsActive,
           f.HeadMemberId, CASE WHEN h.Id IS NOT NULL AND h.IsDeleted = 0 AND h.FamilyId = f.Id THEN LTRIM(RTRIM(h.LastName + N', ' + h.FirstName)) END AS HeadName,
           @OwnMemberId AS OwnMemberId, CAST(CASE WHEN f.HeadMemberId = @OwnMemberId THEN 1 ELSE 0 END AS bit) AS IsOwnHead,
           CAST(CASE WHEN f.HeadMemberId = @OwnMemberId AND @AllowHeadUpdate = 1 THEN 1 ELSE 0 END AS bit) AS CanEditFamily,
           hh.HouseholdCode, hh.HouseholdName, hh.HouseholdHeadName
    FROM Parish.Family AS f
         INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId
         LEFT JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
         LEFT JOIN dbo.Parish AS mp ON mp.Id = f.MissionParishId
         LEFT JOIN dbo.State AS s ON s.Id = f.StateId
         LEFT JOIN dbo.Country AS c ON c.Id = f.CountryId
         LEFT JOIN dbo.State AS ms ON ms.Id = f.MailingStateId
         LEFT JOIN dbo.Country AS mc ON mc.Id = f.MailingCountryId
         LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
         OUTER APPLY (SELECT TOP (1) ho.Code AS HouseholdCode, ho.Name AS HouseholdName,
                             (SELECT TOP (1) LTRIM(RTRIM(hm.LastName + N', ' + hm.FirstName))
                              FROM Parish.Member AS hm
                                   INNER JOIN Parish.HouseholdFamily AS hmf ON hmf.FamilyId = hm.FamilyId AND hmf.HouseholdId = ho.Id AND hmf.EndedOn IS NULL
                              WHERE hm.Id = ho.HeadMemberId AND hm.IsDeleted = 0 AND hm.IsArchived = 0) AS HouseholdHeadName
                      FROM Parish.HouseholdFamily AS hf
                           INNER JOIN Parish.Household AS ho ON ho.Id = hf.HouseholdId AND ho.IsDeleted = 0
                      WHERE hf.FamilyId = f.Id AND hf.EndedOn IS NULL) AS hh
    WHERE f.Id = @FamilyId;

    SELECT m.Id, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, r.Name AS RelationshipName,
           CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead,
           CAST(CASE WHEN m.Id = @OwnMemberId THEN 1 ELSE 0 END AS bit) AS IsSelf,
           m.IsActive,
           CAST(CASE WHEN m.PhotoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasPhoto,
           CASE WHEN m.Id = @OwnMemberId THEN m.Email END AS Email,
           CASE WHEN m.Id = @OwnMemberId THEN m.Mobile END AS Mobile,
           CASE WHEN m.Id = @OwnMemberId THEN m.DateOfBirth END AS DateOfBirth
    FROM Parish.Member AS m
         INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
         INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
    WHERE m.FamilyId = @FamilyId AND m.IsDeleted = 0 AND m.IsArchived = 0
    ORDER BY CASE WHEN f.HeadMemberId = m.Id THEN 0 ELSE 1 END, m.LastName, m.FirstName, m.Id;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_FamilyProfile_Update
    @ParishId                int,
    @UserId                  int,
    @HomePhone               nvarchar(20),
    @Email                   nvarchar(255),
    @AddressLine1            nvarchar(255),
    @AddressLine2            nvarchar(255) = NULL,
    @City                    nvarchar(100),
    @StateId                 int           = NULL,
    @ZipCode                 nvarchar(10),
    @CountryId               int,
    @IsMailingSameAsPhysical bit           = 1,
    @MailingAddressLine1     nvarchar(255) = NULL,
    @MailingAddressLine2     nvarchar(255) = NULL,
    @MailingCity             nvarchar(100) = NULL,
    @MailingStateId          int           = NULL,
    @MailingZipCode          nvarchar(10)  = NULL,
    @MailingCountryId        int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnMemberId int, @FamilyId int, @HeadMemberId int;
    SELECT TOP (1) @OwnMemberId = m.Id, @FamilyId = m.FamilyId, @HeadMemberId = f.HeadMemberId
    FROM Parish.Member AS m
         INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.IsDeleted = 0
    WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0;

    IF @OwnMemberId IS NULL
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF ISNULL((SELECT AllowFamilyHeadUpdate FROM Parish.ParishSetting WHERE ParishId = @ParishId), 0) = 0
    BEGIN
        SELECT -1 AS Result;
        RETURN;
    END

    IF @HeadMemberId IS NULL OR @HeadMemberId <> @OwnMemberId
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF (@StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1))
       OR (@IsMailingSameAsPhysical = 0 AND @MailingStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @MailingStateId AND CountryId = @MailingCountryId AND IsActive = 1))
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    IF (@StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1))
       OR (@IsMailingSameAsPhysical = 0 AND @MailingStateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @MailingCountryId AND IsActive = 1))
    BEGIN
        SELECT -4 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM Parish.Family WHERE Email = @Email AND IsDeleted = 0 AND Id <> @FamilyId)
    BEGIN
        SELECT -5 AS Result;
        RETURN;
    END

    IF @IsMailingSameAsPhysical = 1
        SELECT @MailingAddressLine1 = NULL, @MailingAddressLine2 = NULL, @MailingCity = NULL, @MailingStateId = NULL, @MailingZipCode = NULL, @MailingCountryId = NULL;

    -- Only the contact and address columns: the name, code, status, head and mission parish stay with the parish office.
    UPDATE Parish.Family
    SET HomePhone = @HomePhone, Email = @Email, AddressLine1 = @AddressLine1, AddressLine2 = NULLIF(@AddressLine2, N''), City = @City, StateId = @StateId,
        ZipCode = @ZipCode, CountryId = @CountryId, IsMailingSameAsPhysical = @IsMailingSameAsPhysical, MailingAddressLine1 = @MailingAddressLine1,
        MailingAddressLine2 = NULLIF(@MailingAddressLine2, N''), MailingCity = @MailingCity, MailingStateId = @MailingStateId, MailingZipCode = @MailingZipCode,
        MailingCountryId = @MailingCountryId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
    WHERE Id = @FamilyId;

    SELECT 1 AS Result;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_MemberProfile_Manage
    @ActionId int,
    @ParishId int,
    @UserId   int,
    @Mobile        nvarchar(20)  = NULL,
    @Email         nvarchar(255) = NULL,
    @MemberId      int           = NULL,
    @PhotoFileName nvarchar(255) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnMemberId int, @FamilyId int;
    SELECT TOP (1) @OwnMemberId = m.Id, @FamilyId = m.FamilyId
    FROM Parish.Member AS m
         INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.IsDeleted = 0
    WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0;

    DECLARE @AllowContactUpdate bit = ISNULL((SELECT AllowMemberContactUpdate FROM Parish.ParishSetting WHERE ParishId = @ParishId), 0);

    IF @ActionId = 1
    BEGIN
        SELECT m.Id, m.Code, px.Name AS PrefixName, m.FirstName, m.MiddleName, m.LastName, m.DateOfBirth, m.Gender, m.MaritalStatus, bg.Name AS BloodGroupName,
               e.Name AS EthnicityName, r.Name AS RelationshipName, m.Email, m.Mobile, m.IsActive, CAST(m.CreatedAt AS date) AS MemberSince,
               f.Code AS FamilyCode, f.Name AS FamilyName, f.RegisteredOn AS FamilyRegisteredOn, CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead,
               p.Name AS ParishName, mp.Name AS MissionParishName, hh.HouseholdCode, hh.HouseholdName, @AllowContactUpdate AS CanEditContact,
               CAST(CASE WHEN m.PhotoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasPhoto
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId
             LEFT JOIN dbo.Parish AS mp ON mp.Id = f.MissionParishId
             LEFT JOIN dbo.Prefix AS px ON px.Id = m.PrefixId
             LEFT JOIN dbo.BloodGroup AS bg ON bg.Id = m.BloodGroupId
             LEFT JOIN dbo.Ethnicity AS e ON e.Id = m.EthnicityId
             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
             OUTER APPLY (SELECT TOP (1) ho.Code AS HouseholdCode, ho.Name AS HouseholdName
                          FROM Parish.HouseholdFamily AS hf
                               INNER JOIN Parish.Household AS ho ON ho.Id = hf.HouseholdId AND ho.IsDeleted = 0
                          WHERE hf.FamilyId = f.Id AND hf.EndedOn IS NULL) AS hh
        WHERE m.Id = @OwnMemberId;

        -- The family members with the name, relationship, head flag and status only (owner decision F16).
        SELECT m.Id, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, r.Name AS RelationshipName,
               CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead,
               CAST(CASE WHEN m.Id = @OwnMemberId THEN 1 ELSE 0 END AS bit) AS IsSelf,
               m.IsActive,
               CAST(CASE WHEN m.PhotoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasPhoto
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
        WHERE m.FamilyId = @FamilyId AND m.IsDeleted = 0 AND m.IsArchived = 0
        ORDER BY CASE WHEN f.HeadMemberId = m.Id THEN 0 ELSE 1 END, m.LastName, m.FirstName, m.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF @OwnMemberId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @AllowContactUpdate = 0
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        -- Only the member's own contact: the sign-in e-mail (dbo.UserDetails) never changes here.
        UPDATE Parish.Member
        SET Mobile = @Mobile, Email = NULLIF(LTRIM(RTRIM(@Email)), N''), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @OwnMemberId;

        SELECT 1 AS Result;
        RETURN;
    END;

    IF @ActionId = 3
    BEGIN
        SELECT m.PhotoFileName
        FROM Parish.Member AS m
        WHERE @OwnMemberId IS NOT NULL AND m.Id = ISNULL(@MemberId, @OwnMemberId) AND m.FamilyId = @FamilyId AND m.IsDeleted = 0
          AND (m.Id = @OwnMemberId OR m.IsArchived = 0) AND m.PhotoFileName IS NOT NULL;
        RETURN;
    END;

    IF @ActionId = 4
    BEGIN
        IF @OwnMemberId IS NULL
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @AllowContactUpdate = 0
        BEGIN
            SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        DECLARE @Previous TABLE (PhotoFileName nvarchar(255) NULL);
        UPDATE Parish.Member
        SET PhotoFileName = @PhotoFileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT DELETED.PhotoFileName INTO @Previous (PhotoFileName)
        WHERE Id = @OwnMemberId;

        SELECT 1 AS Result, (SELECT TOP (1) PhotoFileName FROM @Previous) AS PreviousPhotoFileName;
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_SacramentalRecord_Manage
    @ActionId int,
    @ParishId int,
    @UserId   int,
    @MemberId int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnMemberId int, @FamilyId int, @IsHead bit = 0;
    SELECT TOP (1) @OwnMemberId = m.Id, @FamilyId = m.FamilyId, @IsHead = CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END
    FROM Parish.Member AS m
         INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.IsDeleted = 0
    WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0;

    -- The members whose records the caller may see (F4): the caller, or the whole family for its head.
    DECLARE @Viewable TABLE (MemberId int PRIMARY KEY, FullName nvarchar(210) NOT NULL, RelationshipName nvarchar(50) NOT NULL, IsSelf bit NOT NULL);
    INSERT INTO @Viewable (MemberId, FullName, RelationshipName, IsSelf)
    SELECT m.Id, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)), r.Name, CAST(CASE WHEN m.Id = @OwnMemberId THEN 1 ELSE 0 END AS bit)
    FROM Parish.Member AS m
         INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
    WHERE @OwnMemberId IS NOT NULL AND m.FamilyId = @FamilyId AND m.IsDeleted = 0
      AND (m.Id = @OwnMemberId OR (@IsHead = 1 AND m.IsArchived = 0));

    IF @ActionId = 1
    BEGIN
        SELECT MemberId AS Id, FullName, RelationshipName, IsSelf FROM @Viewable ORDER BY CASE WHEN IsSelf = 1 THEN 0 ELSE 1 END, FullName, MemberId;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        DELETE FROM @Viewable WHERE @MemberId IS NOT NULL AND MemberId <> @MemberId;

        SELECT x.Kind, x.EntryId, x.MemberId, v.FullName AS MemberName, x.SacramentDate, x.Code, x.Place, x.MinisterName, p.Name AS ParishName,
               x.BookNumber, x.BookPage, x.EntryNumber, x.SpouseName
        FROM (
            SELECT CAST(1 AS tinyint) AS Kind, b.Id AS EntryId, b.MemberId, b.BaptismDate AS SacramentDate, b.Code, b.Place, b.MinisterName, b.ParishId,
                   b.BookNumber, b.BookPage, b.EntryNumber, CAST(NULL AS nvarchar(250)) AS SpouseName
            FROM Parish.Baptism AS b INNER JOIN @Viewable AS v ON v.MemberId = b.MemberId WHERE b.IsDeleted = 0
            UNION ALL
            SELECT 2, e.Id, e.MemberId, e.EucharistDate, e.Code, e.Place, e.MinisterName, e.ParishId, e.BookNumber, e.BookPage, e.EntryNumber, NULL
            FROM Parish.Eucharist AS e INNER JOIN @Viewable AS v ON v.MemberId = e.MemberId WHERE e.IsDeleted = 0
            UNION ALL
            SELECT 3, c.Id, c.MemberId, c.ConfirmationDate, c.Code, c.Place, c.MinisterName, c.ParishId, c.BookNumber, c.BookPage, c.EntryNumber, NULL
            FROM Parish.Confirmation AS c INNER JOIN @Viewable AS v ON v.MemberId = c.MemberId WHERE c.IsDeleted = 0
            UNION ALL
            SELECT 4, mt.Id, mt.GroomMemberId, mt.MarriageDate, mt.Code, mt.Place, mt.MinisterName, mt.ParishId, mt.BookNumber, mt.BookPage, mt.EntryNumber,
                   LTRIM(RTRIM(mt.BrideLastName + N', ' + mt.BrideFirstName))
            FROM Parish.Matrimony AS mt INNER JOIN @Viewable AS v ON v.MemberId = mt.GroomMemberId WHERE mt.IsDeleted = 0
            UNION ALL
            SELECT 4, mt.Id, mt.BrideMemberId, mt.MarriageDate, mt.Code, mt.Place, mt.MinisterName, mt.ParishId, mt.BookNumber, mt.BookPage, mt.EntryNumber,
                   LTRIM(RTRIM(mt.GroomLastName + N', ' + mt.GroomFirstName))
            FROM Parish.Matrimony AS mt INNER JOIN @Viewable AS v ON v.MemberId = mt.BrideMemberId WHERE mt.IsDeleted = 0
            UNION ALL
            SELECT 5, fu.Id, fu.MemberId, fu.BurialDate, fu.Code, fu.Place, fu.MinisterName, fu.ParishId, fu.BookNumber, fu.BookPage, fu.EntryNumber, NULL
            FROM Parish.Funeral AS fu INNER JOIN @Viewable AS v ON v.MemberId = fu.MemberId WHERE fu.IsDeleted = 0
            UNION ALL
            SELECT 6, a.Id, a.MemberId, a.AnointingDate, a.Code, a.Place, a.MinisterName, a.ParishId, a.BookNumber, a.BookPage, a.EntryNumber, NULL
            FROM Parish.AnointingOfTheSick AS a INNER JOIN @Viewable AS v ON v.MemberId = a.MemberId WHERE a.IsDeleted = 0
        ) AS x
             INNER JOIN @Viewable AS v ON v.MemberId = x.MemberId
             INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId
        ORDER BY x.SacramentDate, x.Kind, x.EntryId, x.MemberId;
        RETURN;
    END;

    IF @ActionId = 3
    BEGIN
        -- Received = a live register entry linked to the member (any parish) or a date in the member's sacrament summary.
        SELECT v.MemberId AS Id, v.FullName, v.RelationshipName, v.IsSelf,
               CAST(CASE WHEN ms.BaptismDate IS NOT NULL OR EXISTS (SELECT 1 FROM Parish.Baptism AS b WHERE b.MemberId = v.MemberId AND b.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS HasBaptism,
               CAST(CASE WHEN ms.EucharistDate IS NOT NULL OR EXISTS (SELECT 1 FROM Parish.Eucharist AS e WHERE e.MemberId = v.MemberId AND e.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS HasEucharist,
               CAST(CASE WHEN ms.ConfirmationDate IS NOT NULL OR EXISTS (SELECT 1 FROM Parish.Confirmation AS c WHERE c.MemberId = v.MemberId AND c.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS HasConfirmation,
               CAST(CASE WHEN ms.MatrimonyDate IS NOT NULL
                              OR EXISTS (SELECT 1 FROM Parish.Matrimony AS mt WHERE mt.GroomMemberId = v.MemberId AND mt.IsDeleted = 0)
                              OR EXISTS (SELECT 1 FROM Parish.Matrimony AS mt WHERE mt.BrideMemberId = v.MemberId AND mt.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS HasMatrimony
        FROM @Viewable AS v
             LEFT JOIN Parish.MemberSacrament AS ms ON ms.MemberId = v.MemberId
        ORDER BY CASE WHEN v.IsSelf = 1 THEN 0 ELSE 1 END, v.FullName, v.MemberId;
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_MyParishProfile_Get
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PastorRoleId int = 6, @ParishPriestLabel nvarchar(50) = N'Parish Priest', @Today date = CAST(SYSUTCDATETIME() AS date);

    SELECT p.Id, p.Code, p.Name, p.Patron, d.Name AS DioceseName, v.Name AS VicariateName, p.EstablishedOn, p.AddressLine1, p.AddressLine2, p.City,
           s.Name AS StateName, p.ZipCode, c.Name AS CountryName, p.Mobile, p.Landline, p.Email, p.Website, p.Landmark, p.History
    FROM dbo.Parish AS p
         INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
         LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId AND v.IsDeleted = 0
         LEFT JOIN dbo.State AS s ON s.Id = p.StateId
         LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
    WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

    -- The parish priest first, then the clergy by role and name; names and roles only.
    SELECT x.UserId AS Id, x.Name, CASE WHEN x.IsParishPriest = 1 THEN @ParishPriestLabel ELSE r.Name END AS RoleName
    FROM (SELECT pa.Id AS UserId, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS Name, @PastorRoleId AS RoleId, CAST(1 AS bit) AS IsParishPriest
          FROM dbo.Parish AS p
               INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0
          WHERE p.Id = @ParishId AND p.IsDeleted = 0
          UNION ALL
          SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), pc.RoleId, CAST(0 AS bit)
          FROM dbo.ParishClergy AS pc
               INNER JOIN dbo.UserDetails AS u ON u.Id = pc.UserId AND u.IsDeleted = 0
          WHERE pc.ParishId = @ParishId) AS x
         INNER JOIN dbo.Role AS r ON r.Id = x.RoleId
    ORDER BY x.IsParishPriest DESC, x.RoleId, x.Name, x.UserId;

    -- The mass schedule of the parish church: the recurring schedules and the dated ones from today; one row per time.
    SELECT mt.Id, s.TypeId, t.Name AS TypeName,
           (SELECT STRING_AGG(md.Name, N', ') WITHIN GROUP (ORDER BY md.Id) FROM Parish.MassScheduleDay AS sd INNER JOIN Parish.MassDay AS md ON md.Id = sd.DayId
            WHERE sd.ScheduleId = s.Id) AS Days,
           s.ScheduleDate, s.Description, mt.StartsAt, mp.Name AS PlaceName, l.Name AS LanguageName, mt.Note
    FROM Parish.MassSchedule AS s
         INNER JOIN Parish.MassType AS t ON t.Id = s.TypeId
         INNER JOIN Parish.MassScheduleTime AS mt ON mt.ScheduleId = s.Id
         INNER JOIN Parish.MassPlace AS mp ON mp.Id = mt.PlaceId
         INNER JOIN dbo.Language AS l ON l.Id = mt.LanguageId
    WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND (s.ScheduleDate IS NULL OR s.ScheduleDate >= @Today)
    ORDER BY s.TypeId, (SELECT MIN(sd.DayId) FROM Parish.MassScheduleDay AS sd WHERE sd.ScheduleId = s.Id), s.ScheduleDate, mt.StartsAt, s.Id, mt.RowNo;

    -- The active ministries: Kind 1 association, 2 council, 4 community.
    SELECT mi.Id, mi.Kind, mi.Name
    FROM Parish.vw_Ministry AS mi
    WHERE mi.ParishId = @ParishId AND mi.IsActive = 1 AND mi.IsDeleted = 0
    ORDER BY mi.Name, mi.Kind, mi.Id;

    -- The active staff: the role as the designation and the contact e-mail only (never the sign-in e-mail).
    SELECT st.UserId AS Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, r.Name AS Designation, st.ContactEmail AS Email
    FROM Parish.Staff AS st
         INNER JOIN dbo.UserDetails AS u ON u.Id = st.UserId AND u.IsDeleted = 0 AND u.IsActive = 1
         LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
    WHERE st.ParishId = @ParishId AND st.IsArchived = 0 AND st.IsDeleted = 0
    ORDER BY u.FirstName, u.LastName, st.UserId;
END
GO
