-- The Staff screens of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 4.1 and 4.2, phase 4 step A; decisions P24 and P25 of the module README).
-- A staff member is a sign-in account of the parish: the login identity, names, gender, primary role and the account flags stay in dbo.UserDetails (every role in
-- dbo.UserRole), the contact details and the photo in Parish.UserProfile (the data of My Profile, script 060), the staff profile in the new Parish.Staff, the notes in
-- the new Parish.StaffNote. Replaces the legacy [Parish].[GetUserProfileDetails] (every parish for other types, seven correlated sub-queries per row),
-- [GetUserProfileDetailsById], [SaveUserProfileDetails] (roles and parish chosen by the browser, @Email VARCHAR(50), count + 1 codes, no transaction),
-- [DeleteUserProfileDetails] (any user of any parish, self included), [ArchiveUserDetails] and the staff part of [ManageUserNotesDetails].
--   Parish.Staff      UserId = the key (-> dbo.UserDetails); code unique per parish among the live rows; prefix, middle name, date of birth, blood group, mission
--                     parish, contact e-mail; archive and soft delete
--   Parish.StaffNote  the dated notes of a staff member
-- @ParishId is always the signed-in user's parish; @UserId / @RoleId are the caller.
-- Parish.usp_Staff_Manage: @ActionId, in ascending order with no gaps; actions 1, 2 and 3 answer one row Result / PreviousPhotoFileName
--   1 = insert (DefaultNumber.One)   Result = the new UserId, or 0 parish gone, -1 a role outside the roles the caller may give (P24: Staff 7, the parish's own roles,
--                                    Admin 1 only for an Admin caller), -3 mailing country unknown, -4 mailing state not of the country, -5 mailing state required,
--                                    -6 / -7 / -8 the same for the physical address, -9 code required (typed codes), -11 password required, -12 mission parish not
--                                    of the parish, -98 login e-mail used by a live account, -99 code exists; login row (HasParishPortalAccess = 1, the password key),
--                                    roles, profile and staff rows in one transaction; the code from Parish.CodeCounter kind 3 and StaffCodePrefix when generated
--   2 = update (Two)                 Result 1, 0 not found (or archived), -1, -2 own account: the caller's own roles or status cannot change, -3 to -8, -10 an
--                                    Admin account changed by a caller who is not Admin, -12, -98; the password only when given; the roles replaced; the code never
--                                    changes; PreviousPhotoFileName = the file the service removes after a replacement or @RemovePhoto
--   3 = delete (Three)               soft delete of the staff and login rows; Result 1, 0 not found, -2 own account, -10; PreviousPhotoFileName = the photo to remove
--   4 = get by id (Four)             two result sets: the staff member with the names of the lookups and HasPhoto; the role ids
--   5 = get list (Five)              one page of the live, not archived staff (search: prefix of the last name, first name, code or login e-mail; sort code, name,
--                                    role, createdOn, status; default name), then the total count
--   6 = options (Six)                the roles the caller may give; prefixes; blood groups; mission parishes of the parish; countries with HasStates; states; the
--                                    setting row (IsAutoCode, StaffCodePrefix)
--   7 = archive (Seven)              Result 1, 0 not found, -2 own account, -10; the account inactive
--   8 = restore (Eight)              Result 1, 0 not found among the archived, -10; the account active again
--   9 = archived list (Nine)         one page of the archived staff (search as 5; sort name, archivedOn; default archivedOn descending), then the total count
--  10 = photo file name (Ten)        the photo of a staff member of the parish, for the image answer
-- Parish.usp_StaffNote_Manage: @ActionId 1 insert (Result = the new id, -1 staff not of the parish, -99 the same note on the same date exists), 2 update (1, 0, -99),
--                                    3 soft delete (1, 0), 4 get by id, 5 the notes of a staff member of the parish, latest first (bounded per person)
-- Depends on: 005_dbo_UserDetails.sql, 056_dbo_Role_ParishId.sql, 059_Parish_ParishSetting.sql, 060_Parish_UserProfile.sql, 063_dbo_PersonLookups.sql,
-- 064_Parish_People.sql (Parish.CodeCounter, Parish.IdType), 042_dbo_PasswordEncryption.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_Staff_ParishId_Code, IX_Staff_List (the list and the count), PK_UserDetails, PK_UserProfile, PK_UserRole, UX_UserDetails_Email (the login check),
-- IX_StaffNote_StaffId. Plan check: see .claude/phases/Parish/phase-4-people-institutes/TEST.md.

IF OBJECT_ID(N'Parish.Staff', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Staff
    (
        UserId          int           NOT NULL,
        ParishId        int           NOT NULL,
        Code            nvarchar(20)  NOT NULL,
        PrefixId        int           NULL,
        MiddleName      nvarchar(100) NULL,
        DateOfBirth     date          NOT NULL,
        BloodGroupId    int           NOT NULL,
        MissionParishId int           NULL,
        ContactEmail    nvarchar(255) NULL,
        IsArchived      bit           NOT NULL CONSTRAINT DF_Staff_IsArchived DEFAULT (0),
        ArchivedAt      datetime2(3)  NULL,
        IsDeleted       bit           NOT NULL CONSTRAINT DF_Staff_IsDeleted DEFAULT (0),
        DeletedAt       datetime2(3)  NULL,
        CreatedBy       int           NULL,
        CreatedAt       datetime2(3)  NOT NULL CONSTRAINT DF_Staff_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy       int           NULL,
        UpdatedAt       datetime2(3)  NULL,
        CONSTRAINT PK_Staff PRIMARY KEY CLUSTERED (UserId),
        CONSTRAINT FK_Staff_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_Staff_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Staff_Prefix FOREIGN KEY (PrefixId) REFERENCES dbo.Prefix (Id),
        CONSTRAINT FK_Staff_BloodGroup FOREIGN KEY (BloodGroupId) REFERENCES dbo.BloodGroup (Id),
        CONSTRAINT FK_Staff_MissionParish FOREIGN KEY (MissionParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_Staff_ParishId_Code ON Parish.Staff (ParishId, Code) WHERE IsDeleted = 0;
    CREATE INDEX IX_Staff_List ON Parish.Staff (ParishId, IsArchived) INCLUDE (Code, CreatedAt, ArchivedAt) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.StaffNote', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StaffNote
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        StaffId   int           NOT NULL,
        NoteDate  date          NOT NULL,
        Title     nvarchar(100) NULL,
        Notes     nvarchar(max) NOT NULL,
        IsDeleted bit           NOT NULL CONSTRAINT DF_StaffNote_IsDeleted DEFAULT (0),
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_StaffNote_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_StaffNote PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StaffNote_Staff FOREIGN KEY (StaffId) REFERENCES Parish.Staff (UserId)
    );
    CREATE INDEX IX_StaffNote_StaffId ON Parish.StaffNote (StaffId, NoteDate DESC) INCLUDE (Title) WHERE IsDeleted = 0;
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
          AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR s.Code LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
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
          AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR s.Code LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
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

CREATE OR ALTER PROCEDURE Parish.usp_StaffNote_Manage
    @ActionId  int,
    @ParishId  int,
    @StaffId   int           = NULL,
    @Id        int           = NULL,
    @NoteDate  date          = NULL,
    @Title     nvarchar(100) = NULL,
    @Notes     nvarchar(max) = NULL,
    @CreatedBy int           = NULL,
    @UpdatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Staff WHERE UserId = @StaffId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.StaffNote WHERE StaffId = @StaffId AND NoteDate = @NoteDate AND Notes = @Notes AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        INSERT INTO Parish.StaffNote (StaffId, NoteDate, Title, Notes, CreatedBy)
        VALUES (@StaffId, @NoteDate, NULLIF(@Title, N''), @Notes, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2 OR @ActionId = 3
    BEGIN
        SELECT @StaffId = n.StaffId
        FROM Parish.StaffNote AS n
             INNER JOIN Parish.Staff AS s ON s.UserId = n.StaffId
        WHERE n.Id = @Id AND s.ParishId = @ParishId AND n.IsDeleted = 0 AND s.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND EXISTS (SELECT 1 FROM Parish.StaffNote WHERE StaffId = @StaffId AND NoteDate = @NoteDate AND Notes = @Notes AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @ActionId = 2
            UPDATE Parish.StaffNote SET NoteDate = @NoteDate, Title = NULLIF(@Title, N''), Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        ELSE
            UPDATE Parish.StaffNote SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT n.Id, n.StaffId, n.NoteDate, n.Title, n.Notes, n.CreatedAt
        FROM Parish.StaffNote AS n
             INNER JOIN Parish.Staff AS s ON s.UserId = n.StaffId
        WHERE n.Id = @Id AND s.ParishId = @ParishId AND n.IsDeleted = 0 AND s.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT n.Id, n.StaffId, n.NoteDate, n.Title, n.Notes, n.CreatedAt
        FROM Parish.StaffNote AS n
             INNER JOIN Parish.Staff AS s ON s.UserId = n.StaffId
        WHERE n.StaffId = @StaffId AND s.ParishId = @ParishId AND n.IsDeleted = 0 AND s.IsDeleted = 0
        ORDER BY n.NoteDate DESC, n.Id DESC;
        RETURN;
    END
END
GO
