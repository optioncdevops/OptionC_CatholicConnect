-- The pastor signature of the Diocese Priests form is the account signature since script 691 (dbo.UserDetails.SignatureFileName, one signature per sign-in account,
-- owner decision 2026-12-02); Diocese.Person.SignatureFileName is retired (cleared by 691, no longer read; usp_Person_Manage still accepts @SignatureFileName, which the API
-- never passes, so the retired column stays NULL).
-- Diocese.usp_PersonFile_Manage version 2 (base: 085_Diocese_PersonFile.sql): ActionIds 2 (set signature), 4 (clear signature) and 5 (get names) read and write
--   dbo.UserDetails.SignatureFileName; the scope is unchanged (the signed-in user's diocese, a live person whose account role is 4, 6, 11 or 12). Actions 1 and 3 (photo) are unchanged.
-- Diocese.usp_Person_Manage version 5 (base: 614_Diocese_ParishPastors.sql): ActionId 4 (get by id) and 7 (file names) return SignatureFileName from dbo.UserDetails.
--   Every other ActionId, parameter and result set is unchanged.
-- The API keeps the signature files in Users/Signatures (was Priests/Signatures) under the Diocese/Parish shared file folder.
-- Depends on: 691_dbo_UserDetails_Signature.sql, 085, 614. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_PersonFile_Manage
    @ActionId  int,
    @DioceseId int,
    @Id        int           = NULL,
    @FileName  nvarchar(260) = NULL,
    @UpdatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Previous nvarchar(260), @Rows int;

    IF @ActionId = 1 OR @ActionId = 3
    BEGIN
        UPDATE pe
        SET @Previous = pe.PhotoFileName, pe.PhotoFileName = CASE WHEN @ActionId = 1 THEN @FileName ELSE NULL END, pe.UpdatedBy = @UpdatedBy, pe.UpdatedAt = SYSUTCDATETIME()
        FROM Diocese.Person AS pe
        INNER JOIN dbo.UserDetails AS u ON u.Id = pe.UserId
        WHERE pe.UserId = @Id AND pe.IsDeleted = 0 AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (4, 6, 11, 12);
        SET @Rows = @@ROWCOUNT;

        SELECT @Rows AS Result, CASE WHEN @Rows = 0 THEN NULL ELSE @Previous END AS PreviousFileName;
    END
    ELSE IF @ActionId = 2 OR @ActionId = 4
    BEGIN
        UPDATE u
        SET @Previous = u.SignatureFileName, u.SignatureFileName = CASE WHEN @ActionId = 2 THEN @FileName ELSE NULL END, u.UpdatedBy = @UpdatedBy, u.UpdatedAt = SYSUTCDATETIME()
        FROM dbo.UserDetails AS u
        INNER JOIN Diocese.Person AS pe ON pe.UserId = u.Id
        WHERE pe.UserId = @Id AND pe.IsDeleted = 0 AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (4, 6, 11, 12);
        SET @Rows = @@ROWCOUNT;

        SELECT @Rows AS Result, CASE WHEN @Rows = 0 THEN NULL ELSE @Previous END AS PreviousFileName;
    END
    ELSE IF @ActionId = 5
    BEGIN
        SELECT pe.PhotoFileName, u.SignatureFileName
        FROM Diocese.Person AS pe
        INNER JOIN dbo.UserDetails AS u ON u.Id = pe.UserId
        WHERE pe.UserId = @Id AND pe.IsDeleted = 0 AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (4, 6, 11, 12);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Person_Manage
    @ActionId             int,
    @DioceseId            int,
    @Id                   int           = NULL,
    @RoleId               int           = NULL,
    @FirstName            nvarchar(100) = NULL,
    @LastName             nvarchar(100) = NULL,
    @LoginEmail           nvarchar(255) = NULL,
    @Password             nvarchar(40)  = NULL,
    @HasPortalAccess      bit           = NULL,
    @IsLocked             bit           = NULL,
    @IsActive             bit           = NULL,
    @ParishId             int           = NULL,
    @IsParishPriest       bit           = 1,
    @PrefixId             int           = NULL,
    @MiddleName           nvarchar(50)  = NULL,
    @BirthDate            date          = NULL,
    @BloodGroupId         int           = NULL,
    @DesignationId        int           = NULL,
    @ContactEmail         nvarchar(255) = NULL,
    @Mobile               nvarchar(20)  = NULL,
    @Consecrators         nvarchar(150) = NULL,
    @MissionParishId      int           = NULL,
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
    @PhotoFileName        nvarchar(260) = NULL,
    @SignatureFileName    nvarchar(260) = NULL,
    @Sacrament            nvarchar(max) = NULL,
    @Education            nvarchar(max) = NULL,
    @Formation            nvarchar(max) = NULL,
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

    IF @ActionId NOT BETWEEN 1 AND 7
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @BishopRoleId int = 4, @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12;

    -- The roles of the module.
    DECLARE @TypeRoles TABLE (RoleId int NOT NULL PRIMARY KEY);
    INSERT INTO @TypeRoles (RoleId) VALUES (4), (6), (11), (12);

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        DECLARE @Email nvarchar(255), @CleanContactEmail nvarchar(255) = NULLIF(LTRIM(RTRIM(@ContactEmail)), N''), @CurrentUserId int, @CurrentEmail nvarchar(255),
                @CurrentAccess bit, @FinalAccess bit, @HasPersonRow bit = 0;

        IF @ActionId = 2
        BEGIN
            SELECT @CurrentUserId = u.Id, @CurrentEmail = u.Email, @CurrentAccess = u.HasDiocesePortalAccess
            FROM dbo.UserDetails AS u
            WHERE u.Id = @Id AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles);
            IF @@ROWCOUNT = 0
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END
        END
        ELSE IF @RoleId IS NULL OR @RoleId NOT IN (SELECT RoleId FROM @TypeRoles)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @ActionId = 1 AND @RoleId = @BishopRoleId
           AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE DioceseId = @DioceseId AND PrimaryRoleId = @BishopRoleId AND IsDeleted = 0)
        BEGIN
            SELECT -95 AS Result;
            RETURN;
        END

        SET @FinalAccess = ISNULL(@HasPortalAccess, ISNULL(@CurrentAccess, 0));
        SET @Email = COALESCE(NULLIF(LTRIM(RTRIM(@LoginEmail)), N''), @CleanContactEmail, @CurrentEmail);

        IF @Email IS NULL
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        IF @FinalAccess = 1 AND NULLIF(@Password, N'') IS NULL AND (@ActionId = 1 OR @CurrentAccess = 0)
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

        -- The parish of the posting (insert only; a role 4 never has one) and the mission parish.
        IF @ActionId = 1 AND @RoleId <> @BishopRoleId AND @ParishId IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND DioceseId = @DioceseId AND MainParishId IS NULL AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @MissionParishId IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @MissionParishId AND DioceseId = @DioceseId AND MainParishId IS NOT NULL AND IsDeleted = 0)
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

        IF (@Sacrament IS NOT NULL AND ISJSON(@Sacrament) = 0) OR (@Education IS NOT NULL AND ISJSON(@Education) = 0) OR (@Formation IS NOT NULL AND ISJSON(@Formation) = 0)
            THROW 50003, 'A JSON parameter is not valid JSON.', 1;

        DECLARE @Edu TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, EducationLevelId int NOT NULL, EducationProgramId int NULL, Institution nvarchar(200) NOT NULL, YearOfPassing smallint NOT NULL, Notes nvarchar(max) NULL);
        DECLARE @Form TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, FormationStageId int NOT NULL, Institution nvarchar(200) NOT NULL, DateFrom date NOT NULL, DateTo date NOT NULL, Place nvarchar(150) NULL, Head nvarchar(50) NOT NULL);

        IF @Education IS NOT NULL
            INSERT INTO @Edu (EducationLevelId, EducationProgramId, Institution, YearOfPassing, Notes)
            SELECT e.EducationLevelId, e.EducationProgramId, e.Institution, e.YearOfPassing, e.Notes
            FROM OPENJSON(@Education)
                 WITH (EducationLevelId int '$.EducationLevelId', EducationProgramId int '$.EducationProgramId', Institution nvarchar(200) '$.Institution',
                       YearOfPassing smallint '$.YearOfPassing', Notes nvarchar(max) '$.Notes') AS e
            ORDER BY (SELECT NULL);

        IF @Formation IS NOT NULL
            INSERT INTO @Form (FormationStageId, Institution, DateFrom, DateTo, Place, Head)
            SELECT f.FormationStageId, f.Institution, f.DateFrom, f.DateTo, f.Place, f.Head
            FROM OPENJSON(@Formation)
                 WITH (FormationStageId int '$.FormationStageId', Institution nvarchar(200) '$.Institution', DateFrom date '$.DateFrom', DateTo date '$.DateTo',
                       Place nvarchar(150) '$.Place', Head nvarchar(50) '$.Head') AS f
            ORDER BY (SELECT NULL);

        -- The program rule of the legacy form: a program is asked for (and allowed) only for an education level above 3.
        IF EXISTS (SELECT 1
                   FROM @Edu AS e
                   LEFT JOIN dbo.EducationLevel AS l ON l.Id = e.EducationLevelId
                   LEFT JOIN dbo.EducationProgram AS p ON p.Id = e.EducationProgramId
                   WHERE l.Id IS NULL
                      OR (e.EducationProgramId IS NULL AND l.Id > 3)
                      OR (e.EducationProgramId IS NOT NULL AND (l.Id <= 3 OR p.Id IS NULL OR p.EducationLevelId <> e.EducationLevelId)))
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END
        IF EXISTS (SELECT 1
                   FROM @Form AS f
                   LEFT JOIN dbo.FormationStage AS s ON s.Id = f.FormationStageId
                   WHERE s.Id IS NULL OR s.IsForWomen = 1 OR f.DateTo < f.DateFrom)
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END
        -- The password: the typed one, or (sign-in access off) a random one nobody knows.
        DECLARE @PasswordToStore nvarchar(40) = CASE WHEN @FinalAccess = 1 THEN NULLIF(@Password, N'') ELSE CONVERT(nvarchar(40), NEWID()) END;
        DECLARE @PasswordEncrypted varbinary(512);
        IF @PasswordToStore IS NOT NULL AND (@ActionId = 1 OR (@FinalAccess = 1 AND NULLIF(@Password, N'') IS NOT NULL))
            EXEC dbo.usp_Password_Encrypt @Password = @PasswordToStore, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        IF @ActionId = 2 AND EXISTS (SELECT 1 FROM Diocese.Person WHERE UserId = @Id)
            SET @HasPersonRow = 1;
    END

    IF @ActionId = 1        -- insert
    BEGIN
        DECLARE @Posted bit = CASE WHEN @RoleId <> @BishopRoleId AND @ParishId IS NOT NULL THEN 1 ELSE 0 END, @NewId int, @PreviousPastorId int;
        -- Script 614: a Pastor posted as the parish priest (the default) or as one of the pastors of the parish (a dbo.ParishClergy row 6).
        DECLARE @AsParishPriest bit = CASE WHEN @RoleId = @PastorRoleId AND ISNULL(@IsParishPriest, 1) = 1 THEN 1 ELSE 0 END;

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, CreatedBy)
            VALUES (@DioceseId, CASE WHEN @Posted = 1 THEN @ParishId END, @Email, @PasswordEncrypted, @FirstName, @LastName, @RoleId, ISNULL(@IsActive, 1), ISNULL(@IsLocked, 0), @FinalAccess, @CreatedBy);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy) VALUES (@NewId, @RoleId, @CreatedBy);

            INSERT INTO Diocese.Person (UserId, DioceseId, PrefixId, MiddleName, BirthDate, BloodGroupId, DesignationId, ContactEmail, Mobile, Consecrators, MissionParishId,
                                        AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, MailingSameAsAddress, MailingAddressLine1, MailingAddressLine2, MailingCity,
                                        MailingStateId, MailingZipCode, MailingCountryId, PhotoFileName, SignatureFileName, Notes, CreatedBy)
            VALUES (@NewId, @DioceseId, @PrefixId, @MiddleName, @BirthDate, @BloodGroupId, @DesignationId, @CleanContactEmail, @Mobile, @Consecrators, @MissionParishId,
                    @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, ISNULL(@MailingSameAsAddress, 1),
                    CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine1 END, CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine2 END,
                    CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCity END, CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingStateId END,
                    CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingZipCode END, CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCountryId END,
                    @PhotoFileName, @SignatureFileName, @Notes, @CreatedBy);

            INSERT INTO Diocese.PersonSacrament (UserId, BaptismDate, BaptismGodFather, BaptismGodMother, BaptismParish, BaptismPastor, BaptismPlace, EucharistDate, EucharistParish,
                                                 EucharistPastor, EucharistPlace, ConfirmationDate, ConfirmationParish, ConfirmationPastor, ConfirmationPlace, OrdinationDate,
                                                 OrdinationParish, OrdinationBishop, OrdinationPlace, AnointingDate, AnointingPlace, AnointingParish, AnointingPastor, BurialPlace,
                                                 BurialRites, UpdatedBy, UpdatedAt)
            SELECT @NewId, s.BaptismDate, s.BaptismGodFather, s.BaptismGodMother, s.BaptismParish, s.BaptismPastor, s.BaptismPlace, s.EucharistDate, s.EucharistParish, s.EucharistPastor,
                   s.EucharistPlace, s.ConfirmationDate, s.ConfirmationParish, s.ConfirmationPastor, s.ConfirmationPlace, s.OrdinationDate, s.OrdinationParish, s.OrdinationBishop,
                   s.OrdinationPlace, s.AnointingDate, s.AnointingPlace, s.AnointingParish, s.AnointingPastor, s.BurialPlace, s.BurialRites, @CreatedBy, @Now
            FROM OPENJSON(ISNULL(@Sacrament, N'{}'))
                 WITH (BaptismDate date '$.BaptismDate', BaptismGodFather nvarchar(50) '$.BaptismGodFather', BaptismGodMother nvarchar(50) '$.BaptismGodMother',
                       BaptismParish nvarchar(150) '$.BaptismParish', BaptismPastor nvarchar(50) '$.BaptismPastor', BaptismPlace nvarchar(150) '$.BaptismPlace',
                       EucharistDate date '$.EucharistDate', EucharistParish nvarchar(150) '$.EucharistParish', EucharistPastor nvarchar(50) '$.EucharistPastor',
                       EucharistPlace nvarchar(150) '$.EucharistPlace', ConfirmationDate date '$.ConfirmationDate', ConfirmationParish nvarchar(150) '$.ConfirmationParish',
                       ConfirmationPastor nvarchar(50) '$.ConfirmationPastor', ConfirmationPlace nvarchar(150) '$.ConfirmationPlace', OrdinationDate date '$.OrdinationDate',
                       OrdinationParish nvarchar(150) '$.OrdinationParish', OrdinationBishop nvarchar(50) '$.OrdinationBishop', OrdinationPlace nvarchar(150) '$.OrdinationPlace',
                       AnointingDate date '$.AnointingDate', AnointingPlace nvarchar(100) '$.AnointingPlace', AnointingParish nvarchar(150) '$.AnointingParish',
                       AnointingPastor nvarchar(50) '$.AnointingPastor', BurialPlace nvarchar(150) '$.BurialPlace', BurialRites nvarchar(150) '$.BurialRites') AS s;

            INSERT INTO Diocese.PersonEducation (UserId, EducationLevelId, EducationProgramId, Institution, YearOfPassing, Notes)
            SELECT @NewId, e.EducationLevelId, e.EducationProgramId, e.Institution, e.YearOfPassing, e.Notes FROM @Edu AS e ORDER BY e.RowNo;

            INSERT INTO Diocese.PersonFormation (UserId, FormationStageId, Institution, DateFrom, DateTo, Place, Head)
            SELECT @NewId, f.FormationStageId, f.Institution, f.DateFrom, f.DateTo, f.Place, f.Head FROM @Form AS f ORDER BY f.RowNo;

            IF @Posted = 1 AND @RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
            BEGIN
                IF @AsParishPriest = 1
                BEGIN
                    SELECT @PreviousPastorId = PastorId FROM dbo.Parish WHERE Id = @ParishId;
                    IF @PreviousPastorId IS NOT NULL
                    BEGIN
                        UPDATE dbo.PriestHistory SET DateTo = @Now WHERE UserId = @PreviousPastorId AND DateTo IS NULL;
                        UPDATE dbo.UserDetails SET ParishId = NULL, UpdatedBy = @CreatedBy, UpdatedAt = @Now WHERE Id = @PreviousPastorId;
                    END

                    UPDATE dbo.Parish SET PastorId = @NewId, UpdatedBy = @CreatedBy, UpdatedAt = @Now WHERE Id = @ParishId;
                END
                ELSE
                    INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy) VALUES (@ParishId, @NewId, @RoleId, @CreatedBy);

                INSERT INTO dbo.PriestHistory (UserId, ParishId, RoleId, IsParishPriest, DateFrom, TransferredBy) VALUES (@NewId, @ParishId, @RoleId, @AsParishPriest, @Now, @CreatedBy);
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
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Person_ContactEmail%' THEN -97 ELSE -99 END AS Result;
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
            SET FirstName = ISNULL(@FirstName, FirstName), LastName = @LastName, Email = @Email, IsActive = ISNULL(@IsActive, IsActive), IsLocked = ISNULL(@IsLocked, IsLocked),
                HasDiocesePortalAccess = @FinalAccess, PasswordEncrypted = ISNULL(@PasswordEncrypted, PasswordEncrypted), UpdatedBy = @UpdatedBy, UpdatedAt = @Now
            WHERE Id = @Id;

            IF @HasPersonRow = 0
                INSERT INTO Diocese.Person (UserId, DioceseId, CreatedBy) VALUES (@Id, @DioceseId, @UpdatedBy);

            UPDATE Diocese.Person
            SET PrefixId = @PrefixId, MiddleName = @MiddleName, BirthDate = @BirthDate, BloodGroupId = @BloodGroupId, DesignationId = @DesignationId, ContactEmail = @CleanContactEmail,
                Mobile = @Mobile, Consecrators = @Consecrators, MissionParishId = @MissionParishId, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2,
                City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, MailingSameAsAddress = ISNULL(@MailingSameAsAddress, 1),
                MailingAddressLine1 = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine1 END,
                MailingAddressLine2 = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine2 END,
                MailingCity = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCity END,
                MailingStateId = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingStateId END,
                MailingZipCode = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingZipCode END,
                MailingCountryId = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCountryId END,
                PhotoFileName = ISNULL(@PhotoFileName, PhotoFileName), SignatureFileName = ISNULL(@SignatureFileName, SignatureFileName), Notes = @Notes,
                UpdatedBy = @UpdatedBy, UpdatedAt = @Now
            WHERE UserId = @Id;

            IF @Sacrament IS NOT NULL
            BEGIN
                DELETE FROM Diocese.PersonSacrament WHERE UserId = @Id;
                INSERT INTO Diocese.PersonSacrament (UserId, BaptismDate, BaptismGodFather, BaptismGodMother, BaptismParish, BaptismPastor, BaptismPlace, EucharistDate, EucharistParish,
                                                     EucharistPastor, EucharistPlace, ConfirmationDate, ConfirmationParish, ConfirmationPastor, ConfirmationPlace, OrdinationDate,
                                                     OrdinationParish, OrdinationBishop, OrdinationPlace, AnointingDate, AnointingPlace, AnointingParish, AnointingPastor, BurialPlace,
                                                     BurialRites, UpdatedBy, UpdatedAt)
                SELECT @Id, s.BaptismDate, s.BaptismGodFather, s.BaptismGodMother, s.BaptismParish, s.BaptismPastor, s.BaptismPlace, s.EucharistDate, s.EucharistParish, s.EucharistPastor,
                       s.EucharistPlace, s.ConfirmationDate, s.ConfirmationParish, s.ConfirmationPastor, s.ConfirmationPlace, s.OrdinationDate, s.OrdinationParish, s.OrdinationBishop,
                       s.OrdinationPlace, s.AnointingDate, s.AnointingPlace, s.AnointingParish, s.AnointingPastor, s.BurialPlace, s.BurialRites, @UpdatedBy, @Now
                FROM OPENJSON(@Sacrament)
                     WITH (BaptismDate date '$.BaptismDate', BaptismGodFather nvarchar(50) '$.BaptismGodFather', BaptismGodMother nvarchar(50) '$.BaptismGodMother',
                           BaptismParish nvarchar(150) '$.BaptismParish', BaptismPastor nvarchar(50) '$.BaptismPastor', BaptismPlace nvarchar(150) '$.BaptismPlace',
                           EucharistDate date '$.EucharistDate', EucharistParish nvarchar(150) '$.EucharistParish', EucharistPastor nvarchar(50) '$.EucharistPastor',
                           EucharistPlace nvarchar(150) '$.EucharistPlace', ConfirmationDate date '$.ConfirmationDate', ConfirmationParish nvarchar(150) '$.ConfirmationParish',
                           ConfirmationPastor nvarchar(50) '$.ConfirmationPastor', ConfirmationPlace nvarchar(150) '$.ConfirmationPlace', OrdinationDate date '$.OrdinationDate',
                           OrdinationParish nvarchar(150) '$.OrdinationParish', OrdinationBishop nvarchar(50) '$.OrdinationBishop', OrdinationPlace nvarchar(150) '$.OrdinationPlace',
                           AnointingDate date '$.AnointingDate', AnointingPlace nvarchar(100) '$.AnointingPlace', AnointingParish nvarchar(150) '$.AnointingParish',
                           AnointingPastor nvarchar(50) '$.AnointingPastor', BurialPlace nvarchar(150) '$.BurialPlace', BurialRites nvarchar(150) '$.BurialRites') AS s;
            END

            IF @Education IS NOT NULL
            BEGIN
                DELETE FROM Diocese.PersonEducation WHERE UserId = @Id;
                INSERT INTO Diocese.PersonEducation (UserId, EducationLevelId, EducationProgramId, Institution, YearOfPassing, Notes)
                SELECT @Id, e.EducationLevelId, e.EducationProgramId, e.Institution, e.YearOfPassing, e.Notes FROM @Edu AS e ORDER BY e.RowNo;
            END

            IF @Formation IS NOT NULL
            BEGIN
                DELETE FROM Diocese.PersonFormation WHERE UserId = @Id;
                INSERT INTO Diocese.PersonFormation (UserId, FormationStageId, Institution, DateFrom, DateTo, Place, Head)
                SELECT @Id, f.FormationStageId, f.Institution, f.DateFrom, f.DateTo, f.Place, f.Head FROM @Form AS f ORDER BY f.RowNo;
            END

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
        IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0 AND PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Parish WHERE PastorId = @Id AND IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = @Id)
           OR EXISTS (SELECT 1 FROM dbo.Vicariate WHERE VicarId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            UPDATE dbo.UserDetails SET IsDeleted = 1, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = @Now WHERE Id = @Id;
            UPDATE Diocese.Person SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = @Now WHERE UserId = @Id;
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id: profile and account, sacraments, education, formation, history
    BEGIN
        SELECT u.Id, u.FirstName, u.LastName, u.Email, u.PrimaryRoleId AS RoleId, r.Name AS RoleName, u.IsActive, u.IsLocked, u.HasDiocesePortalAccess AS HasPortalAccess,
               u.ParishId, CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END AS ParishName, CAST(CASE WHEN pa.PastorId = u.Id THEN 1 ELSE 0 END AS bit) AS IsParishPriest,
               pe.PrefixId, pe.MiddleName, pe.BirthDate, pe.BloodGroupId, pe.DesignationId, d.Name AS DesignationName, pe.ContactEmail, pe.Mobile, pe.Consecrators,
               pe.MissionParishId, CASE WHEN mp.Id IS NULL THEN NULL ELSE mp.Name + N', ' + mp.City END AS MissionParishName,
               pe.AddressLine1, pe.AddressLine2, pe.City, pe.StateId, pe.ZipCode, pe.CountryId, ISNULL(pe.MailingSameAsAddress, CAST(1 AS bit)) AS MailingSameAsAddress,
               pe.MailingAddressLine1, pe.MailingAddressLine2, pe.MailingCity, pe.MailingStateId, pe.MailingZipCode, pe.MailingCountryId,
               pe.PhotoFileName, u.SignatureFileName, pe.Notes,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish AS x WHERE x.PastorId = u.Id AND x.IsDeleted = 0)
                           OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS x ON x.Id = pc.ParishId AND x.IsDeleted = 0 WHERE pc.UserId = u.Id)
                           OR EXISTS (SELECT 1 FROM dbo.Vicariate AS v WHERE v.VicarId = u.Id AND v.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS IsReferred
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
        LEFT JOIN dbo.Designation AS d ON d.Id = pe.DesignationId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
        LEFT JOIN dbo.Parish AS mp ON mp.Id = pe.MissionParishId AND mp.IsDeleted = 0
        WHERE u.Id = @Id AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles);

        SELECT s.BaptismDate, s.BaptismGodFather, s.BaptismGodMother, s.BaptismParish, s.BaptismPastor, s.BaptismPlace, s.EucharistDate, s.EucharistParish, s.EucharistPastor,
               s.EucharistPlace, s.ConfirmationDate, s.ConfirmationParish, s.ConfirmationPastor, s.ConfirmationPlace, s.OrdinationDate, s.OrdinationParish, s.OrdinationBishop,
               s.OrdinationPlace, s.AnointingDate, s.AnointingPlace, s.AnointingParish, s.AnointingPastor, s.BurialPlace, s.BurialRites
        FROM Diocese.PersonSacrament AS s
        INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
        WHERE s.UserId = @Id;

        SELECT e.Id, e.EducationLevelId, l.Name AS EducationLevelName, e.EducationProgramId, p.Name AS EducationProgramName, e.Institution, e.YearOfPassing, e.Notes
        FROM Diocese.PersonEducation AS e
        INNER JOIN dbo.UserDetails AS u ON u.Id = e.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
        INNER JOIN dbo.EducationLevel AS l ON l.Id = e.EducationLevelId
        LEFT JOIN dbo.EducationProgram AS p ON p.Id = e.EducationProgramId
        WHERE e.UserId = @Id
        ORDER BY e.Id;

        SELECT f.Id, f.FormationStageId, s.Name AS FormationStageName, f.Institution, f.DateFrom, f.DateTo, f.Place, f.Head
        FROM Diocese.PersonFormation AS f
        INNER JOIN dbo.UserDetails AS u ON u.Id = f.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
        INNER JOIN dbo.FormationStage AS s ON s.Id = f.FormationStageId
        WHERE f.UserId = @Id
        ORDER BY f.DateFrom, f.Id;

        SELECT h.Id, h.ParishId, p.Name + N', ' + p.City AS ParishName, h.RoleId, r.Name AS RoleName, h.IsParishPriest, h.DateFrom, h.DateTo
        FROM dbo.PriestHistory AS h
        INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
        INNER JOIN dbo.Parish AS p ON p.Id = h.ParishId
        INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
        WHERE h.UserId = @Id
        ORDER BY h.DateFrom DESC, h.Id DESC;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        -- The page is chosen on the narrow columns of the sort (one branch per kind of sort), then its rows are read by key.
        DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy IN (N'lastName', N'email')
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
            LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
            LEFT JOIN dbo.Designation AS d ON d.Id = pe.DesignationId
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
              AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END LIKE @Pattern OR r.Name LIKE @Pattern OR (pa.PastorId = u.Id AND N'Parish Priest' LIKE @Pattern) OR d.Name LIKE @Pattern OR (EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6 AND ISNULL(scg.Abbreviation, scg.Name) LIKE @Pattern) OR (N'Diocesan' LIKE @Pattern AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6))) OR ISNULL(pe.ContactEmail, u.Email) LIKE @Pattern OR pe.Mobile LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = N'lastName' AND @SortDescending = 0 THEN u.LastName END ASC,
                     CASE WHEN @SortBy = N'lastName' AND @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
                     CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
                     u.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy IN (N'parishName', N'roleName', N'designationName', N'mobile')
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
            LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
            LEFT JOIN dbo.Designation AS d ON d.Id = pe.DesignationId
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
              AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END LIKE @Pattern OR r.Name LIKE @Pattern OR (pa.PastorId = u.Id AND N'Parish Priest' LIKE @Pattern) OR d.Name LIKE @Pattern OR (EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6 AND ISNULL(scg.Abbreviation, scg.Name) LIKE @Pattern) OR (N'Diocesan' LIKE @Pattern AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6))) OR ISNULL(pe.ContactEmail, u.Email) LIKE @Pattern OR pe.Mobile LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = N'parishName' AND @SortDescending = 0 THEN pa.Name END ASC,
                     CASE WHEN @SortBy = N'parishName' AND @SortDescending = 1 THEN pa.Name END DESC,
                     CASE WHEN @SortBy = N'roleName' AND @SortDescending = 0 THEN CASE WHEN pa.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END END ASC,
                     CASE WHEN @SortBy = N'roleName' AND @SortDescending = 1 THEN CASE WHEN pa.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END END DESC,
                     CASE WHEN @SortBy = N'designationName' AND @SortDescending = 0 THEN d.Name END ASC,
                     CASE WHEN @SortBy = N'designationName' AND @SortDescending = 1 THEN d.Name END DESC,
                     CASE WHEN @SortBy = N'mobile' AND @SortDescending = 0 THEN pe.Mobile END ASC,
                     CASE WHEN @SortBy = N'mobile' AND @SortDescending = 1 THEN pe.Mobile END DESC,
                     u.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
            LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
            LEFT JOIN dbo.Designation AS d ON d.Id = pe.DesignationId
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
              AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END LIKE @Pattern OR r.Name LIKE @Pattern OR (pa.PastorId = u.Id AND N'Parish Priest' LIKE @Pattern) OR d.Name LIKE @Pattern OR (EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6 AND ISNULL(scg.Abbreviation, scg.Name) LIKE @Pattern) OR (N'Diocesan' LIKE @Pattern AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6))) OR ISNULL(pe.ContactEmail, u.Email) LIKE @Pattern OR pe.Mobile LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC, u.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT u.Id, u.FirstName, u.LastName, CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END AS ParishName, r.Name AS RoleName,
               CAST(CASE WHEN pa.PastorId = u.Id THEN 1 ELSE 0 END AS bit) AS IsParishPriest, d.Name AS DesignationName,
               pe.ContactEmail, u.Email, pe.Mobile,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish AS x WHERE x.PastorId = u.Id AND x.IsDeleted = 0)
                           OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS x ON x.Id = pc.ParishId AND x.IsDeleted = 0 WHERE pc.UserId = u.Id)
                           OR EXISTS (SELECT 1 FROM dbo.Vicariate AS v WHERE v.VicarId = u.Id AND v.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS IsReferred,
               cg.Name AS CongregationName, cg.Abbreviation AS CongregationAbbreviation
        FROM @Page AS pg
        INNER JOIN dbo.UserDetails AS u ON u.Id = pg.Id
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
        LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
        LEFT JOIN dbo.Designation AS d ON d.Id = pe.DesignationId
        LEFT JOIN dbo.CongregationMember AS cm ON cm.UserId = u.Id AND cm.IsDeleted = 0 AND cm.MemberStatus <> 6
        LEFT JOIN dbo.CongregationPresence AS cp ON cp.Id = cm.PresenceId AND cp.IsDeleted = 0
        LEFT JOIN dbo.Congregation AS cg ON cg.Id = cp.CongregationId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
        LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
        LEFT JOIN dbo.Designation AS d ON d.Id = pe.DesignationId
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
          AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END LIKE @Pattern OR r.Name LIKE @Pattern OR (pa.PastorId = u.Id AND N'Parish Priest' LIKE @Pattern) OR d.Name LIKE @Pattern OR (EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6 AND ISNULL(scg.Abbreviation, scg.Name) LIKE @Pattern) OR (N'Diocesan' LIKE @Pattern AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6))) OR ISNULL(pe.ContactEmail, u.Email) LIKE @Pattern OR pe.Mobile LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- form lists, eleven result sets in a fixed order
    BEGIN
        SELECT b.Id, b.Name FROM dbo.BloodGroup AS b WHERE b.IsActive = 1 ORDER BY b.Id;

        SELECT p.Id, p.Name FROM dbo.Prefix AS p WHERE p.IsActive = 1 AND p.Id IN (4, 7, 18, 19, 20, 21) ORDER BY p.Name, p.Id;

        SELECT d.Id, d.Name FROM dbo.Designation AS d WHERE d.IsActive = 1 AND d.Id <> 13 ORDER BY d.Name, d.Id;

        SELECT l.Id, l.Name, CAST(CASE WHEN l.Id > 3 THEN 1 ELSE 0 END AS bit) AS HasPrograms FROM dbo.EducationLevel AS l WHERE l.IsActive = 1 ORDER BY l.Id;

        SELECT p.Id, p.EducationLevelId, p.Name FROM dbo.EducationProgram AS p WHERE p.IsActive = 1 ORDER BY p.EducationLevelId, p.Name, p.Id;

        SELECT s.Id, s.Name FROM dbo.FormationStage AS s WHERE s.IsActive = 1 AND s.IsForWomen = 0 ORDER BY s.Id;

        SELECT p.Id, p.Name, p.City FROM dbo.Parish AS p WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0 ORDER BY p.Name, p.Id;

        SELECT m.Id, m.MainParishId AS ParishId, m.Name, m.City
        FROM dbo.Parish AS m
        WHERE m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0 AND (@ParishId IS NULL OR m.MainParishId = @ParishId)
        ORDER BY m.Name, m.Id;

        SELECT c.Id, c.Name FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Name, c.Id;

        SELECT s.Id, s.CountryId, s.Name FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;

        SELECT r.Id, r.Name FROM dbo.Role AS r WHERE r.Id IN (SELECT RoleId FROM @TypeRoles) ORDER BY r.Name, r.Id;
    END
    ELSE IF @ActionId = 7   -- file names
    BEGIN
        SELECT pe.PhotoFileName, u.SignatureFileName
        FROM Diocese.Person AS pe
        INNER JOIN dbo.UserDetails AS u ON u.Id = pe.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
        WHERE pe.UserId = @Id;
    END
END
GO
