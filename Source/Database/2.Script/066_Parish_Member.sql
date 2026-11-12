-- The Members screens of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 3.6 to 3.9, phase 3): the list, the add and edit with the photo,
-- the sign-in access and the sacrament summary, the delete, the archive and restore with the archived list, and the member notes, over the tables of
-- script 064. Replaces the legacy [parish].[GetMemberDetails] (eight correlated EXISTS per row, a hard-coded user id), [Parish].[GetMemberDetailsbyId]
-- (returned the decrypted password), [SaveParishMemberDetails] (two branches, the password overwritten by an empty field, role 10 whatever was chosen, a
-- new id returned instead of 200), [DeleteMemberDetails], [ArchiveUserDetails] (any IsDeleted value for any user), [GetMemberSupportData],
-- [CheckMailExists], [ManageUserNotesDetails]. @ParishId is always the signed-in user's parish; @UserId / @RoleId are the caller (a Member sees the own
-- family only). The password travels only in @Password and is encrypted by dbo.usp_Password_Encrypt; no result carries it.
-- Parish.usp_Member_Manage: @ActionId, in ascending order with no gaps
--   1 = insert (DefaultNumber.One)   Result = the new member id, or -1 family not of the parish, -9 family inactive, -3 code required (typed codes), -99 code exists,
--                                    -15 study level, program or occupation not of the parish, -11 sign-in access without a login e-mail or password, -98 login e-mail
--                                    used by a live account, 0 parish gone; a sign-in row (role 10, HasParishPortalAccess = 1) is created when access is given; the
--                                    sacrament row is always written; the code comes from Parish.CodeCounter kind 2 when the parish generates codes
--   2 = update (Two)                 one row: Result 1, 0 not found, -1, -9 (a new inactive family), -15, -11 (access given to a member without a sign-in row and no
--                                    password), -98; PreviousPhotoFileName (the file the service removes when a new photo was stored or @RemovePhoto = 1). The code never
--                                    changes; the sign-in row is created, changed (e-mail, password when given, access flag, active flag) or switched off
--   3 = delete (Three)               soft delete; Result 1, 0 not found, -4 the member is the head of a live family; the sign-in row is deleted with it
--   4 = get by id (Four)             two result sets: the member with its names, LoginEmail and HasPhoto; the sacrament summary
--   5 = get list (Five)              one page of the live, not archived members (search: prefix of the last name, first name, code or family name; sort code, name,
--                                    familyName, familyCode, registeredOn, status; default name), then the total count; a caller of role 10 sees the own family only
--   6 = options (Six)                families of the parish (Id, Code, Name, IsActive); prefixes; ethnicities; blood groups; relationship types; study levels; programs
--                                    with their study level; occupations; the setting row (IsAutoCode, MemberCodePrefix)
--   7 = archive (Seven)              Result 1, 0 not found, -4 the head of a live family; IsArchived = 1 and the sign-in row inactive
--   8 = restore (Eight)              Result 1, 0 not found among the archived; the sign-in row active again when the member and the family are active
--   9 = archived list (Nine)         one page of the archived members (search: prefix of the names, code or family name; sort name, familyName, archivedOn; default
--                                    archivedOn desc), then the total count
--  10 = photo file name (Ten)        the PhotoFileName of a member of the parish, for the image answer
-- Parish.usp_MemberNote_Manage: @ActionId 1 insert (Result = the new id, -1 member not of the parish, -99 the same note on the same date exists), 2 update (1, 0, -99),
--                                    3 soft delete (1, 0), 4 get by id, 5 the notes of a member of the parish, latest first (bounded)
-- Depends on: 064_Parish_People.sql, 058_Parish_SupportData.sql, 059_Parish_ParishSetting.sql, 042_dbo_PasswordEncryption.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: IX_Member_List, IX_Member_FamilyId, UX_Member_ParishId_Code, UX_Member_UserId, UX_UserDetails_Email, IX_MemberNote_MemberId.
-- Plan check: see .claude/phases/Parish/phase-3-people/TEST.md.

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
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%' OR m.Code LIKE @Search + N'%' OR f.Name LIKE @Search + N'%')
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
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%' OR m.Code LIKE @Search + N'%' OR f.Name LIKE @Search + N'%')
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

CREATE OR ALTER PROCEDURE Parish.usp_MemberNote_Manage
    @ActionId  int,
    @ParishId  int,
    @MemberId  int           = NULL,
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
        IF NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.MemberNote WHERE MemberId = @MemberId AND NoteDate = @NoteDate AND Notes = @Notes AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        INSERT INTO Parish.MemberNote (MemberId, NoteDate, Title, Notes, CreatedBy)
        VALUES (@MemberId, @NoteDate, NULLIF(@Title, N''), @Notes, @CreatedBy);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2 OR @ActionId = 3
    BEGIN
        SELECT @MemberId = n.MemberId
        FROM Parish.MemberNote AS n
             INNER JOIN Parish.Member AS m ON m.Id = n.MemberId
        WHERE n.Id = @Id AND m.ParishId = @ParishId AND n.IsDeleted = 0 AND m.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND EXISTS (SELECT 1 FROM Parish.MemberNote WHERE MemberId = @MemberId AND NoteDate = @NoteDate AND Notes = @Notes AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @ActionId = 2
            UPDATE Parish.MemberNote SET NoteDate = @NoteDate, Title = NULLIF(@Title, N''), Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
        ELSE
            UPDATE Parish.MemberNote SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT n.Id, n.MemberId, n.NoteDate, n.Title, n.Notes, n.CreatedAt
        FROM Parish.MemberNote AS n
             INNER JOIN Parish.Member AS m ON m.Id = n.MemberId
        WHERE n.Id = @Id AND m.ParishId = @ParishId AND n.IsDeleted = 0 AND m.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT n.Id, n.MemberId, n.NoteDate, n.Title, n.Notes, n.CreatedAt
        FROM Parish.MemberNote AS n
             INNER JOIN Parish.Member AS m ON m.Id = n.MemberId
        WHERE n.MemberId = @MemberId AND m.ParishId = @ParishId AND n.IsDeleted = 0 AND m.IsDeleted = 0
        ORDER BY n.NoteDate DESC, n.Id DESC;
        RETURN;
    END
END
GO
