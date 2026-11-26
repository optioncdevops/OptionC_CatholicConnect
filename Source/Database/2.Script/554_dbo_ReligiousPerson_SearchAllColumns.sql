-- dbo.usp_ReligiousPerson_Manage version 3: the Religious Men, Religious Women and Seminarians grids are searched on every column they show, not only the start of the last name, first name and e-mail.
-- ActionId 5 (list): @Search now matches, anywhere in the text and in any case, the name (Last, First), designation, parish (the Diocese portal and Seminarians: parish / mission parish; otherwise the mission parish only),
-- congregation (the abbreviation, else the name, else Diocesan, as the grid shows it), e-mail, mobile number and Sign-In (Yes / No). The wildcards of the typed text are escaped, so a typed
-- % or _ or [ is an ordinary character. The page and the count use the same predicate (the count now joins the designation, the parish and the mission parish by key, which neither adds nor
-- removes rows). Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in script 475.
-- Cost: a contains-match cannot use an index seek. The list is always limited to one diocese, one person type and, for a parish user, one parish (IX_ReligiousPerson, a few hundred to a few
-- thousand rows); the congregation text is read by key (IX_CongregationMember_ReligiousPersonId). Check the plan on realistic volume (backend-api-standards 0.28).
-- Depends on: 475_dbo_ReligiousPerson_Manage_Congregation.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_ReligiousPerson_Manage
    @ActionId                int,
    @DioceseId               int,
    @ParishId                int                          = NULL,
    @PersonType              int                          = NULL,
    @Id                      int                          = NULL,
    @TargetParishId          int                          = NULL,
    @MissionParishId         int                          = NULL,
    @PrefixId                int                          = NULL,
    @FirstName               nvarchar(100)                = NULL,
    @MiddleName              nvarchar(100)                = NULL,
    @LastName                nvarchar(100)                = NULL,
    @DateOfBirth             date                         = NULL,
    @BloodGroupId            int                          = NULL,
    @DesignationId           int                          = NULL,
    @Consecrators            nvarchar(150)                = NULL,
    @Mobile                  nvarchar(20)                 = NULL,
    @Email                   nvarchar(255)                = NULL,
    @AddressLine1            nvarchar(255)                = NULL,
    @AddressLine2            nvarchar(255)                = NULL,
    @City                    nvarchar(100)                = NULL,
    @StateId                 int                          = NULL,
    @ZipCode                 nvarchar(20)                 = NULL,
    @CountryId               int                          = NULL,
    @Fax                     nvarchar(20)                 = NULL,
    @IsMailingSameAsPhysical bit                          = 1,
    @MailingAddressLine1     nvarchar(255)                = NULL,
    @MailingAddressLine2     nvarchar(255)                = NULL,
    @MailingCity             nvarchar(100)                = NULL,
    @MailingStateId          int                          = NULL,
    @MailingZipCode          nvarchar(20)                 = NULL,
    @MailingCountryId        int                          = NULL,
    @MailingFax              nvarchar(20)                 = NULL,
    @Notes                   nvarchar(max)                = NULL,
    @HasPortalAccess         bit                          = 0,
    @LoginEmail              nvarchar(255)                = NULL,
    @Password                nvarchar(40)                 = NULL,
    @IsActive                bit                          = 1,
    @IsLocked                bit                          = 0,
    @PhotoFileName           nvarchar(255)                = NULL,
    @RemovePhoto             bit                          = 0,
    @BaptismDate             date                         = NULL,
    @BaptismGodfather        nvarchar(50)                 = NULL,
    @BaptismGodmother        nvarchar(50)                 = NULL,
    @BaptismParish           nvarchar(150)                = NULL,
    @BaptismPastor           nvarchar(50)                 = NULL,
    @BaptismPlace            nvarchar(150)                = NULL,
    @EucharistDate           date                         = NULL,
    @ReconciliationDate      date                         = NULL,
    @EucharistParish         nvarchar(150)                = NULL,
    @EucharistPastor         nvarchar(50)                 = NULL,
    @EucharistPlace          nvarchar(150)                = NULL,
    @ConfirmationDate        date                         = NULL,
    @ConfirmationParish      nvarchar(150)                = NULL,
    @ConfirmationPastor      nvarchar(50)                 = NULL,
    @ConfirmationPlace       nvarchar(150)                = NULL,
    @OrdinationDate          date                         = NULL,
    @OrdinationParish        nvarchar(150)                = NULL,
    @OrdinationBishop        nvarchar(50)                 = NULL,
    @OrdinationPlace         nvarchar(150)                = NULL,
    @OrdinationWitness1      nvarchar(50)                 = NULL,
    @OrdinationWitness2      nvarchar(50)                 = NULL,
    @AnointingDate           date                         = NULL,
    @AnointingPlace          nvarchar(100)                = NULL,
    @AnointingParish         nvarchar(100)                = NULL,
    @AnointingPastor         nvarchar(50)                 = NULL,
    @BurialPlace             nvarchar(150)                = NULL,
    @BurialRites             nvarchar(150)                = NULL,
    @Educations              dbo.ReligiousEducationType   READONLY,
    @Formations              dbo.ReligiousFormationType   READONLY,
    @CreatedBy               int                          = NULL,
    @UpdatedBy               int                          = NULL,
    @PageNumber              int                          = 1,
    @PageSize                int                          = 10,
    @Search                  nvarchar(100)                = NULL,
    @SortBy                  nvarchar(50)                 = NULL,
    @SortDescending          bit                          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @CurrentUserId int, @CurrentPhoto nvarchar(255), @DioceseExists bit = 0;

    IF EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId AND IsDeleted = 0)
        SET @DioceseExists = 1;

    IF @ActionId IN (2, 3)
    BEGIN
        SELECT @Found = 1, @CurrentUserId = UserId, @CurrentPhoto = PhotoFileName
        FROM dbo.ReligiousPerson
        WHERE Id = @Id AND DioceseId = @DioceseId AND RoleId = @PersonType AND IsDeleted = 0 AND (@ParishId IS NULL OR ParishId = @ParishId);

        IF @Found = 0 OR @DioceseExists = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @DioceseExists = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @PersonType NOT IN (8, 9, 35)
        BEGIN
            SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        -- The person's parish: the signed-in user's parish for the Parish portal, the chosen one (or none for a seminarian) for the Diocese portal.
        IF @ParishId IS NOT NULL
            SET @TargetParishId = @ParishId;

        IF @TargetParishId IS NULL AND @PersonType IN (8, 9)
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @TargetParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @TargetParishId AND DioceseId = @DioceseId AND MainParishId IS NULL AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @MissionParishId IS NOT NULL AND (@TargetParishId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @MissionParishId AND MainParishId = @TargetParishId AND IsDeleted = 0))
        BEGIN
            SELECT -4 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @BloodGroupId IS NULL AND @PersonType IN (8, 9)
        BEGIN
            SELECT -13 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Designation WHERE Id = @DesignationId AND IsForReligious = 1 AND IsActive = 1)
        BEGIN
            SELECT -5 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @IsMailingSameAsPhysical = 1
            SELECT @MailingAddressLine1 = @AddressLine1, @MailingAddressLine2 = @AddressLine2, @MailingCity = @City, @MailingStateId = @StateId,
                   @MailingZipCode = @ZipCode, @MailingCountryId = @CountryId, @MailingFax = @Fax;

        IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1) OR NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @MailingCountryId AND IsActive = 1)
        BEGIN
            SELECT -10 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @MailingStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @MailingStateId AND CountryId = @MailingCountryId AND IsActive = 1)
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @MailingStateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @MailingCountryId AND IsActive = 1)
        BEGIN
            SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        -- The grids: known levels, a program of its level (required above level 3), and the formation stages of the type (the women's stages for type 9).
        IF EXISTS (SELECT 1 FROM @Educations AS e WHERE NOT EXISTS (SELECT 1 FROM dbo.EducationLevel AS l WHERE l.Id = e.EducationLevelId AND l.IsActive = 1))
           OR EXISTS (SELECT 1 FROM @Educations AS e WHERE e.EducationProgramId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.EducationProgram AS p WHERE p.Id = e.EducationProgramId AND p.EducationLevelId = e.EducationLevelId AND p.IsActive = 1))
           OR EXISTS (SELECT 1 FROM @Educations AS e WHERE e.EducationProgramId IS NULL AND e.EducationLevelId > 3)
           OR EXISTS (SELECT 1 FROM @Formations AS f WHERE f.DateTo < f.DateFrom OR NOT EXISTS (SELECT 1 FROM dbo.FormationStage AS s WHERE s.Id = f.FormationStageId AND s.IsActive = 1 AND s.IsForWomen = CASE WHEN @PersonType = 9 THEN 1 ELSE 0 END))
        BEGIN
            SELECT -11 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @HasPortalAccess = 1 AND (@LoginEmail IS NULL OR LTRIM(RTRIM(@LoginEmail)) = N'' OR ((@ActionId = 1 OR @CurrentUserId IS NULL) AND (@Password IS NULL OR LTRIM(RTRIM(@Password)) = N'')))
        BEGIN
            SELECT -12 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.ReligiousPerson WHERE Email = @Email AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        IF @HasPortalAccess = 1 AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = @LoginEmail AND IsDeleted = 0 AND (@CurrentUserId IS NULL OR Id <> @CurrentUserId))
        BEGIN
            SELECT -98 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        DECLARE @PersonId int = @Id, @AccountId int = @CurrentUserId, @PasswordEncrypted varbinary(512);
        DECLARE @ParishPortal bit = CASE WHEN @TargetParishId IS NOT NULL THEN 1 ELSE 0 END;

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @HasPortalAccess = 1 AND @Password IS NOT NULL AND LTRIM(RTRIM(@Password)) <> N''
                EXEC dbo.usp_Password_Encrypt @Password = @Password, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

            IF @HasPortalAccess = 1 AND @AccountId IS NULL
            BEGIN
                INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted,
                                             HasParishPortalAccess, HasDiocesePortalAccess, CreatedBy)
                VALUES (@DioceseId, @TargetParishId, @LoginEmail, @PasswordEncrypted, @FirstName, @LastName, @PersonType, @IsActive, @IsLocked, 0,
                        @ParishPortal, 1 - @ParishPortal, ISNULL(@CreatedBy, @UpdatedBy));
                SET @AccountId = CAST(SCOPE_IDENTITY() AS int);
                INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy) VALUES (@AccountId, @PersonType, ISNULL(@CreatedBy, @UpdatedBy));
            END
            ELSE IF @AccountId IS NOT NULL
            BEGIN
                UPDATE dbo.UserDetails
                SET Email = CASE WHEN @HasPortalAccess = 1 THEN @LoginEmail ELSE Email END, PasswordEncrypted = ISNULL(@PasswordEncrypted, PasswordEncrypted),
                    FirstName = @FirstName, LastName = @LastName, ParishId = @TargetParishId, IsActive = CASE WHEN @HasPortalAccess = 1 THEN @IsActive ELSE 0 END,
                    IsLocked = @IsLocked, HasParishPortalAccess = CASE WHEN @HasPortalAccess = 1 THEN @ParishPortal ELSE 0 END,
                    HasDiocesePortalAccess = CASE WHEN @HasPortalAccess = 1 THEN 1 - @ParishPortal ELSE 0 END, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @AccountId;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, ParishId, MissionParishId, UserId, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, BloodGroupId,
                                                 DesignationId, Consecrators, Mobile, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, Fax,
                                                 IsMailingSameAsPhysical, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId,
                                                 MailingFax, Notes, PhotoFileName, HasPortalAccess, CreatedBy)
                VALUES (@PersonType, @DioceseId, @TargetParishId, @MissionParishId, @AccountId, @PrefixId, @FirstName, NULLIF(@MiddleName, N''), @LastName, @DateOfBirth,
                        @BloodGroupId, @DesignationId, NULLIF(@Consecrators, N''), @Mobile, @Email, @AddressLine1, NULLIF(@AddressLine2, N''), @City, @StateId, @ZipCode,
                        @CountryId, NULLIF(@Fax, N''), @IsMailingSameAsPhysical, @MailingAddressLine1, NULLIF(@MailingAddressLine2, N''), @MailingCity, @MailingStateId,
                        @MailingZipCode, @MailingCountryId, NULLIF(@MailingFax, N''), NULLIF(@Notes, N''), @PhotoFileName, @HasPortalAccess, @CreatedBy);
                SET @PersonId = CAST(SCOPE_IDENTITY() AS int);
                INSERT INTO dbo.ReligiousPersonSacrament (PersonId, UpdatedBy) VALUES (@PersonId, @CreatedBy);
            END
            ELSE
            BEGIN
                UPDATE dbo.ReligiousPerson
                SET ParishId = @TargetParishId, MissionParishId = @MissionParishId, UserId = @AccountId, PrefixId = @PrefixId, FirstName = @FirstName,
                    MiddleName = NULLIF(@MiddleName, N''), LastName = @LastName, DateOfBirth = @DateOfBirth, BloodGroupId = @BloodGroupId, DesignationId = @DesignationId,
                    Consecrators = NULLIF(@Consecrators, N''), Mobile = @Mobile, Email = @Email, AddressLine1 = @AddressLine1, AddressLine2 = NULLIF(@AddressLine2, N''),
                    City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Fax = NULLIF(@Fax, N''), IsMailingSameAsPhysical = @IsMailingSameAsPhysical,
                    MailingAddressLine1 = @MailingAddressLine1, MailingAddressLine2 = NULLIF(@MailingAddressLine2, N''), MailingCity = @MailingCity,
                    MailingStateId = @MailingStateId, MailingZipCode = @MailingZipCode, MailingCountryId = @MailingCountryId, MailingFax = NULLIF(@MailingFax, N''),
                    Notes = NULLIF(@Notes, N''), PhotoFileName = CASE WHEN @RemovePhoto = 1 THEN NULL ELSE ISNULL(@PhotoFileName, PhotoFileName) END,
                    HasPortalAccess = @HasPortalAccess, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @PersonId;

                DELETE FROM dbo.ReligiousPersonEducation WHERE PersonId = @PersonId;
                DELETE FROM dbo.ReligiousPersonFormation WHERE PersonId = @PersonId;
            END

            UPDATE dbo.ReligiousPersonSacrament
            SET BaptismDate = @BaptismDate, BaptismGodfather = @BaptismGodfather, BaptismGodmother = @BaptismGodmother, BaptismParish = @BaptismParish,
                BaptismPastor = @BaptismPastor, BaptismPlace = @BaptismPlace, EucharistDate = @EucharistDate, ReconciliationDate = @ReconciliationDate,
                EucharistParish = @EucharistParish, EucharistPastor = @EucharistPastor, EucharistPlace = @EucharistPlace, ConfirmationDate = @ConfirmationDate,
                ConfirmationParish = @ConfirmationParish, ConfirmationPastor = @ConfirmationPastor, ConfirmationPlace = @ConfirmationPlace, OrdinationDate = @OrdinationDate,
                OrdinationParish = @OrdinationParish, OrdinationBishop = @OrdinationBishop, OrdinationPlace = @OrdinationPlace, OrdinationWitness1 = @OrdinationWitness1,
                OrdinationWitness2 = @OrdinationWitness2, AnointingDate = @AnointingDate, AnointingPlace = @AnointingPlace, AnointingParish = @AnointingParish,
                AnointingPastor = @AnointingPastor, BurialPlace = @BurialPlace, BurialRites = @BurialRites, UpdatedBy = ISNULL(@UpdatedBy, @CreatedBy), UpdatedAt = SYSUTCDATETIME()
            WHERE PersonId = @PersonId;

            IF @@ROWCOUNT = 0
                INSERT INTO dbo.ReligiousPersonSacrament (PersonId, UpdatedBy) VALUES (@PersonId, @UpdatedBy);

            INSERT INTO dbo.ReligiousPersonEducation (PersonId, EducationLevelId, EducationProgramId, Institution, YearOfPassing, Notes, SortOrder)
            SELECT @PersonId, e.EducationLevelId, e.EducationProgramId, e.Institution, e.YearOfPassing, NULLIF(e.Notes, N''), e.RowNo FROM @Educations AS e;

            INSERT INTO dbo.ReligiousPersonFormation (PersonId, FormationStageId, Institution, HeadOfInstitution, DateFrom, DateTo, Place, SortOrder)
            SELECT @PersonId, f.FormationStageId, f.Institution, f.HeadOfInstitution, f.DateFrom, f.DateTo, NULLIF(f.Place, N''), f.RowNo FROM @Formations AS f;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 1 THEN @PersonId ELSE 1 END AS Result,
                   CASE WHEN @ActionId = 2 AND (@RemovePhoto = 1 OR @PhotoFileName IS NOT NULL) THEN @CurrentPhoto END AS PreviousPhotoFileName;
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
        BEGIN TRY
            BEGIN TRANSACTION;
            UPDATE dbo.ReligiousPerson SET IsDeleted = 1, DeletedAt = SYSUTCDATETIME(), PhotoFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            UPDATE dbo.UserDetails SET IsDeleted = 1, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @CurrentUserId;
            COMMIT TRANSACTION;
            SELECT 1 AS Result, @CurrentPhoto AS PreviousPhotoFileName;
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
        SELECT r.Id, r.RoleId AS PersonType, r.ParishId, pa.Name AS ParishName, r.MissionParishId, mp.Name AS MissionParishName, r.PrefixId, px.Name AS PrefixName,
               r.FirstName, r.MiddleName, r.LastName, r.DateOfBirth, r.BloodGroupId, b.Code AS BloodGroupName, r.DesignationId, d.Name AS DesignationName, r.Consecrators,
               r.Mobile, r.Email, r.AddressLine1, r.AddressLine2, r.City, r.StateId, s.Name AS StateName, r.ZipCode, r.CountryId, c.Name AS CountryName, r.Fax,
               r.IsMailingSameAsPhysical, r.MailingAddressLine1, r.MailingAddressLine2, r.MailingCity, r.MailingStateId, ms.Name AS MailingStateName, r.MailingZipCode,
               r.MailingCountryId, mc.Name AS MailingCountryName, r.MailingFax, r.Notes, r.HasPortalAccess, u.Email AS LoginEmail, ISNULL(u.IsActive, CAST(1 AS bit)) AS IsActive,
               ISNULL(u.IsLocked, CAST(0 AS bit)) AS IsLocked, CAST(CASE WHEN r.PhotoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasPhoto, r.CreatedAt
        FROM dbo.ReligiousPerson AS r
             INNER JOIN dbo.Designation AS d ON d.Id = r.DesignationId
             INNER JOIN dbo.Country AS c ON c.Id = r.CountryId
             LEFT JOIN dbo.Parish AS pa ON pa.Id = r.ParishId
             LEFT JOIN dbo.Parish AS mp ON mp.Id = r.MissionParishId
             LEFT JOIN dbo.Prefix AS px ON px.Id = r.PrefixId
             LEFT JOIN dbo.BloodGroup AS b ON b.Id = r.BloodGroupId
             LEFT JOIN dbo.State AS s ON s.Id = r.StateId
             LEFT JOIN dbo.State AS ms ON ms.Id = r.MailingStateId
             LEFT JOIN dbo.Country AS mc ON mc.Id = r.MailingCountryId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = r.UserId AND u.IsDeleted = 0
        WHERE r.Id = @Id AND r.DioceseId = @DioceseId AND r.RoleId = @PersonType AND r.IsDeleted = 0 AND (@ParishId IS NULL OR r.ParishId = @ParishId);

        IF @@ROWCOUNT = 0
            RETURN;

        SELECT s.PersonId, s.BaptismDate, s.BaptismGodfather, s.BaptismGodmother, s.BaptismParish, s.BaptismPastor, s.BaptismPlace, s.EucharistDate, s.ReconciliationDate,
               s.EucharistParish, s.EucharistPastor, s.EucharistPlace, s.ConfirmationDate, s.ConfirmationParish, s.ConfirmationPastor, s.ConfirmationPlace, s.OrdinationDate,
               s.OrdinationParish, s.OrdinationBishop, s.OrdinationPlace, s.OrdinationWitness1, s.OrdinationWitness2, s.AnointingDate, s.AnointingPlace, s.AnointingParish,
               s.AnointingPastor, s.BurialPlace, s.BurialRites
        FROM dbo.ReligiousPersonSacrament AS s
        WHERE s.PersonId = @Id;

        SELECT e.Id, e.EducationLevelId, l.Name AS EducationLevelName, e.EducationProgramId, p.Name AS EducationProgramName, e.Institution, e.YearOfPassing, e.Notes
        FROM dbo.ReligiousPersonEducation AS e
             INNER JOIN dbo.EducationLevel AS l ON l.Id = e.EducationLevelId
             LEFT JOIN dbo.EducationProgram AS p ON p.Id = e.EducationProgramId
        WHERE e.PersonId = @Id
        ORDER BY e.SortOrder, e.Id;

        SELECT f.Id, f.FormationStageId, st.Name AS FormationStageName, f.Institution, f.HeadOfInstitution, f.DateFrom, f.DateTo, f.Place
        FROM dbo.ReligiousPersonFormation AS f
             INNER JOIN dbo.FormationStage AS st ON st.Id = f.FormationStageId
        WHERE f.PersonId = @Id
        ORDER BY f.SortOrder, f.Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @Pattern nvarchar(302) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM dbo.ReligiousPerson AS r
             INNER JOIN dbo.Designation AS d ON d.Id = r.DesignationId
             LEFT JOIN dbo.Parish AS pa ON pa.Id = r.ParishId
             LEFT JOIN dbo.Parish AS mp ON mp.Id = r.MissionParishId
        WHERE r.DioceseId = @DioceseId AND r.RoleId = @PersonType AND r.IsDeleted = 0 AND (@ParishId IS NULL OR r.ParishId = @ParishId)
          AND (@Pattern IS NULL
               OR LTRIM(RTRIM(r.LastName)) + N', ' + LTRIM(RTRIM(r.FirstName)) LIKE @Pattern
               OR d.Name LIKE @Pattern
               OR CASE WHEN @ParishId IS NULL OR @PersonType = 35 THEN CONCAT(pa.Name, CASE WHEN pa.Name IS NOT NULL AND mp.Name IS NOT NULL THEN N' / ' END, mp.Name) ELSE mp.Name END LIKE @Pattern
               OR ISNULL((SELECT TOP (1) ISNULL(cg.Abbreviation, cg.Name)
                          FROM dbo.CongregationMember AS cm
                               INNER JOIN dbo.CongregationPresence AS cp ON cp.Id = cm.PresenceId AND cp.IsDeleted = 0
                               INNER JOIN dbo.Congregation AS cg ON cg.Id = cp.CongregationId
                          WHERE cm.ReligiousPersonId = r.Id AND cm.IsDeleted = 0 AND cm.MemberStatus <> 6), N'Diocesan') LIKE @Pattern
               OR r.Email LIKE @Pattern
               OR r.Mobile LIKE @Pattern
               OR CASE WHEN r.HasPortalAccess = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = N'designation' AND @SortDescending = 0 THEN d.Name END ASC,
                 CASE WHEN @SortBy = N'designation' AND @SortDescending = 1 THEN d.Name END DESC,
                 CASE WHEN @SortBy = N'parishName' AND @SortDescending = 0 THEN pa.Name END ASC,
                 CASE WHEN @SortBy = N'parishName' AND @SortDescending = 1 THEN pa.Name END DESC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN r.Email END ASC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN r.Email END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.LastName END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.FirstName END DESC,
                 r.LastName ASC,
                 r.FirstName ASC,
                 r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.FirstName, r.LastName, r.Email, r.Mobile, d.Name AS DesignationName, r.ParishId, pa.Name AS ParishName, mp.Name AS MissionParishName, r.HasPortalAccess,
               cg.Name AS CongregationName, cg.Abbreviation AS CongregationAbbreviation
        FROM @Page AS pg
             INNER JOIN dbo.ReligiousPerson AS r ON r.Id = pg.Id
             INNER JOIN dbo.Designation AS d ON d.Id = r.DesignationId
             LEFT JOIN dbo.Parish AS pa ON pa.Id = r.ParishId
             LEFT JOIN dbo.Parish AS mp ON mp.Id = r.MissionParishId
             LEFT JOIN dbo.CongregationMember AS cm ON cm.ReligiousPersonId = r.Id AND cm.IsDeleted = 0 AND cm.MemberStatus <> 6
             LEFT JOIN dbo.CongregationPresence AS cp ON cp.Id = cm.PresenceId AND cp.IsDeleted = 0
             LEFT JOIN dbo.Congregation AS cg ON cg.Id = cp.CongregationId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.ReligiousPerson AS r
             INNER JOIN dbo.Designation AS d ON d.Id = r.DesignationId
             LEFT JOIN dbo.Parish AS pa ON pa.Id = r.ParishId
             LEFT JOIN dbo.Parish AS mp ON mp.Id = r.MissionParishId
        WHERE r.DioceseId = @DioceseId AND r.RoleId = @PersonType AND r.IsDeleted = 0 AND (@ParishId IS NULL OR r.ParishId = @ParishId)
          AND (@Pattern IS NULL
               OR LTRIM(RTRIM(r.LastName)) + N', ' + LTRIM(RTRIM(r.FirstName)) LIKE @Pattern
               OR d.Name LIKE @Pattern
               OR CASE WHEN @ParishId IS NULL OR @PersonType = 35 THEN CONCAT(pa.Name, CASE WHEN pa.Name IS NOT NULL AND mp.Name IS NOT NULL THEN N' / ' END, mp.Name) ELSE mp.Name END LIKE @Pattern
               OR ISNULL((SELECT TOP (1) ISNULL(cg.Abbreviation, cg.Name)
                          FROM dbo.CongregationMember AS cm
                               INNER JOIN dbo.CongregationPresence AS cp ON cp.Id = cm.PresenceId AND cp.IsDeleted = 0
                               INNER JOIN dbo.Congregation AS cg ON cg.Id = cp.CongregationId
                          WHERE cm.ReligiousPersonId = r.Id AND cm.IsDeleted = 0 AND cm.MemberStatus <> 6), N'Diocesan') LIKE @Pattern
               OR r.Email LIKE @Pattern
               OR r.Mobile LIKE @Pattern
               OR CASE WHEN r.HasPortalAccess = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT p.Id, p.Name FROM dbo.Prefix AS p
        WHERE p.IsActive = 1
          AND ((@PersonType = 8 AND p.Id IN (7, 8)) OR (@PersonType = 9 AND p.Id IN (5, 19, 22, 23)) OR (@PersonType = 35 AND p.Id IN (3, 7, 8)))
        ORDER BY p.Name, p.Id;
        SELECT Id, Code, Name FROM dbo.BloodGroup WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM dbo.Designation WHERE IsForReligious = 1 AND IsActive = 1 ORDER BY Name, Id;
        SELECT Id, Name FROM dbo.FormationStage WHERE IsActive = 1 AND IsForWomen = CASE WHEN @PersonType = 9 THEN 1 ELSE 0 END ORDER BY Id;
        SELECT Id, Name FROM dbo.EducationLevel WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name, EducationLevelId FROM dbo.EducationProgram WHERE IsActive = 1 ORDER BY Name, Id;
        SELECT p.Id, p.Name FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@ParishId IS NULL OR p.Id = @ParishId)
        ORDER BY p.Name, p.Id;
        SELECT p.Id, p.Name, p.MainParishId FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NOT NULL AND p.IsDeleted = 0 AND (@ParishId IS NULL OR p.MainParishId = @ParishId)
        ORDER BY p.Name, p.Id;
        SELECT c.Id AS CountryId, c.Name AS CountryName, CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Name, c.Id;
        SELECT st.Id AS StateId, st.CountryId, st.Name AS StateName FROM dbo.State AS st WHERE st.IsActive = 1 ORDER BY st.Name, st.Id;
        RETURN;
    END

    IF @ActionId = 8 OR @ActionId = 9
    BEGIN
        SELECT @Found = 1, @CurrentPhoto = PhotoFileName
        FROM dbo.ReligiousPerson
        WHERE Id = @Id AND DioceseId = @DioceseId AND RoleId = @PersonType AND IsDeleted = 0 AND (@ParishId IS NULL OR ParishId = @ParishId);

        IF @Found = 0 OR (@ActionId = 9 AND @CurrentPhoto IS NULL)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousPhotoFileName;
            RETURN;
        END

        UPDATE dbo.ReligiousPerson
        SET PhotoFileName = CASE WHEN @ActionId = 8 THEN @PhotoFileName END, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id;

        SELECT 1 AS Result, @CurrentPhoto AS PreviousPhotoFileName;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        SELECT r.PhotoFileName
        FROM dbo.ReligiousPerson AS r
        WHERE r.Id = @Id AND r.DioceseId = @DioceseId AND r.RoleId = @PersonType AND r.IsDeleted = 0 AND (@ParishId IS NULL OR r.ParishId = @ParishId) AND r.PhotoFileName IS NOT NULL;
        RETURN;
    END
END
GO
