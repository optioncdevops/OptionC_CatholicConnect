-- The religious women (role 9), religious men (8) and seminarians (35) of a diocese, shared by the Diocese and Parish portals through the DPCommon library
-- (Doc/Migration/ParishPortal/MAPPING.md rows 4.5 to 4.7, Doc/Migration/DiocesePortal/MAPPING.md rows 3.3 to 3.5, phase 4 step B; decisions P21, P22 and P28 of the
-- Parish Portal README; owner decision 2026-11-12: the objects of the DPCommon library are in dbo). Replaces the legacy use of dbo.UserDetails for these
-- people with [Diocese].[GetPriestProfile] (returned the decrypted password, joined dbo.Roles so seminarians never appeared), [Diocese].[SavePriestDetails]
-- (570 lines, no transaction, comma-joined grids popped with dbo.system_PopString, the password overwritten by an empty one), [Diocese].[DeletePriestProfile]
-- and [Diocese].[GetPriestSupportData] (17 result sets by position). As for members (P12), the profile is not a login: a dbo.UserDetails row exists only
-- when sign-in access is given.
--   dbo.ReligiousPerson           the person: type (RoleId 8 / 9 / 35), diocese, parish and mission parish, the optional sign-in row, profile, contact e-mail
--                                 (unique among the live people), physical and mailing address with fax, notes, photo, soft delete
--   dbo.ReligiousPersonSacrament  one row per person: baptism, holy eucharist (with the reconciliation date), confirmation, holy orders, anointing and burial
--   dbo.ReligiousPersonEducation  the education grid (level, program above level 3, institution, year of passing, notes)
--   dbo.ReligiousPersonFormation  the formation grid (stage, institution, head of the institution, dates, place)
--   dbo.ReligiousEducationType, dbo.ReligiousFormationType  the two grids of a save, one row each
-- dbo.usp_ReligiousPerson_Manage: @ActionId, in ascending order with no gaps. @DioceseId is the signed-in user's diocese; @ParishId is the signed-in user's
-- parish for the Parish portal (the person's parish is then always that parish) and NULL for the Diocese portal (the whole diocese; the person's parish is
-- @TargetParishId). @PersonType is the page (8, 9 or 35); a person of another type is not found.
--   1 = insert (DefaultNumber.One)   one row Result / PreviousPhotoFileName: Result = the new id, or 0 diocese gone, -1 type not 8, 9 or 35, -2 parish not a main
--                                    parish of the diocese, -3 parish required (religious men and women), -4 mission parish not of the parish, -5 designation not
--                                    offered to religious people, -6 / -7 the physical / mailing state not of its country, -8 / -9 the physical / mailing state
--                                    required, -10 a country unknown, -11 an education level, program or formation stage not valid for the type, -12 sign-in access
--                                    without a sign-in e-mail or (new account) password, -13 blood group required (religious men and women), -97 contact e-mail used
--                                    by another live person, -98 sign-in e-mail used by a
--                                    live account; person, sacrament and grid rows and the sign-in row (role = type, the password key, the portal flag of the place)
--                                    in one transaction
--   2 = update (Two)                 the same codes, 0 not found in the scope; the sign-in row created, changed (the password only when given) or switched off;
--                                    the grids replaced; PreviousPhotoFileName = the file the service removes after a replacement or @RemovePhoto
--   3 = delete (Three)               soft delete with the sign-in row; Result 1 or 0; PreviousPhotoFileName = the photo to remove
--   4 = get by id (Four)             four result sets: the person with the names of the lookups, LoginEmail and HasPhoto; the sacraments; the education rows;
--                                    the formation rows
--   5 = get list (Five)              one page of the live people of the type in the scope (search: prefix of the last name, first name or e-mail; sort name,
--                                    designation, parishName, email; default name), then the total count
--   6 = options (Six)                prefixes of the type; blood groups; designations for religious people; formation stages of the type; education levels;
--                                    programs; the main parishes (the own one for the Parish portal); the mission parishes with their parish; countries with
--                                    HasStates; states
--   7 = photo file name (Seven)      the photo of a person in the scope, for the image answer
--   8 = set photo (Eight)            one row Result / PreviousPhotoFileName: 1 with the replaced file the service removes, or 0 not found in the scope
--   9 = remove photo (Nine)          one row Result / PreviousPhotoFileName: 1 with the removed file, or 0 not found or no photo
-- The JSON save (1, 2) never changes the photo: the photo travels by actions 8 and 9 (the grids of a save are lists, which a multipart form does not carry).
-- Depends on: 004_dbo_Role.sql, 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 042_dbo_PasswordEncryption.sql, 053_dbo_UserDetails_ParishPortalAccess.sql,
-- 063_dbo_PersonLookups.sql, 071_dbo_ReligiousLookups.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: IX_ReligiousPerson_Diocese and IX_ReligiousPerson_Parish (the lists and counts per scope), UX_ReligiousPerson_Email, UX_ReligiousPerson_UserId,
-- IX_ReligiousPersonEducation_PersonId, IX_ReligiousPersonFormation_PersonId, UX_UserDetails_Email. Plan check: see .claude/phases/Parish/phase-4-people-institutes/TEST.md.

IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE Id = 35)
    THROW 50000, 'Role 35 (Seminarian) is missing; run 004_dbo_Role.sql first.', 1;
GO

IF OBJECT_ID(N'dbo.ReligiousPerson', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReligiousPerson
    (
        Id                      int           IDENTITY (1, 1) NOT NULL,
        RoleId                  int           NOT NULL,
        DioceseId               int           NOT NULL,
        ParishId                int           NULL,
        MissionParishId         int           NULL,
        UserId                  int           NULL,
        PrefixId                int           NULL,
        FirstName               nvarchar(100) NOT NULL,
        MiddleName              nvarchar(100) NULL,
        LastName                nvarchar(100) NOT NULL,
        DateOfBirth             date          NOT NULL,
        BloodGroupId            int           NULL,
        DesignationId           int           NOT NULL,
        Consecrators            nvarchar(150) NULL,
        Mobile                  nvarchar(20)  NOT NULL,
        Email                   nvarchar(255) NOT NULL,
        AddressLine1            nvarchar(255) NOT NULL,
        AddressLine2            nvarchar(255) NULL,
        City                    nvarchar(100) NOT NULL,
        StateId                 int           NULL,
        ZipCode                 nvarchar(20)  NOT NULL,
        CountryId               int           NOT NULL,
        Fax                     nvarchar(20)  NULL,
        IsMailingSameAsPhysical bit           NOT NULL CONSTRAINT DF_ReligiousPerson_IsMailingSameAsPhysical DEFAULT (1),
        MailingAddressLine1     nvarchar(255) NULL,
        MailingAddressLine2     nvarchar(255) NULL,
        MailingCity             nvarchar(100) NULL,
        MailingStateId          int           NULL,
        MailingZipCode          nvarchar(20)  NULL,
        MailingCountryId        int           NULL,
        MailingFax              nvarchar(20)  NULL,
        Notes                   nvarchar(max) NULL,
        PhotoFileName           nvarchar(255) NULL,
        HasPortalAccess         bit           NOT NULL CONSTRAINT DF_ReligiousPerson_HasPortalAccess DEFAULT (0),
        IsDeleted               bit           NOT NULL CONSTRAINT DF_ReligiousPerson_IsDeleted DEFAULT (0),
        DeletedAt               datetime2(3)  NULL,
        CreatedBy               int           NULL,
        CreatedAt               datetime2(3)  NOT NULL CONSTRAINT DF_ReligiousPerson_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy               int           NULL,
        UpdatedAt               datetime2(3)  NULL,
        CONSTRAINT PK_ReligiousPerson PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_ReligiousPerson_RoleId CHECK (RoleId IN (8, 9, 35)),
        CONSTRAINT FK_ReligiousPerson_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id),
        CONSTRAINT FK_ReligiousPerson_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_ReligiousPerson_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_ReligiousPerson_MissionParish FOREIGN KEY (MissionParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_ReligiousPerson_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_ReligiousPerson_Prefix FOREIGN KEY (PrefixId) REFERENCES dbo.Prefix (Id),
        CONSTRAINT FK_ReligiousPerson_BloodGroup FOREIGN KEY (BloodGroupId) REFERENCES dbo.BloodGroup (Id),
        CONSTRAINT FK_ReligiousPerson_Designation FOREIGN KEY (DesignationId) REFERENCES dbo.Designation (Id),
        CONSTRAINT FK_ReligiousPerson_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_ReligiousPerson_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT FK_ReligiousPerson_MailingState FOREIGN KEY (MailingStateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_ReligiousPerson_MailingCountry FOREIGN KEY (MailingCountryId) REFERENCES dbo.Country (Id)
    );
    CREATE INDEX IX_ReligiousPerson_Diocese ON dbo.ReligiousPerson (DioceseId, RoleId, LastName, FirstName) INCLUDE (ParishId, MissionParishId, DesignationId, Mobile, Email, HasPortalAccess) WHERE IsDeleted = 0;
    CREATE INDEX IX_ReligiousPerson_Parish ON dbo.ReligiousPerson (ParishId, RoleId, LastName, FirstName) INCLUDE (MissionParishId, DesignationId, Mobile, Email, HasPortalAccess) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_ReligiousPerson_Email ON dbo.ReligiousPerson (Email) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_ReligiousPerson_UserId ON dbo.ReligiousPerson (UserId) WHERE UserId IS NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.ReligiousPersonSacrament', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReligiousPersonSacrament
    (
        PersonId            int           NOT NULL,
        BaptismDate         date          NULL,
        BaptismGodfather    nvarchar(50)  NULL,
        BaptismGodmother    nvarchar(50)  NULL,
        BaptismParish       nvarchar(150) NULL,
        BaptismPastor       nvarchar(50)  NULL,
        BaptismPlace        nvarchar(150) NULL,
        EucharistDate       date          NULL,
        ReconciliationDate  date          NULL,
        EucharistParish     nvarchar(150) NULL,
        EucharistPastor     nvarchar(50)  NULL,
        EucharistPlace      nvarchar(150) NULL,
        ConfirmationDate    date          NULL,
        ConfirmationParish  nvarchar(150) NULL,
        ConfirmationPastor  nvarchar(50)  NULL,
        ConfirmationPlace   nvarchar(150) NULL,
        OrdinationDate      date          NULL,
        OrdinationParish    nvarchar(150) NULL,
        OrdinationBishop    nvarchar(50)  NULL,
        OrdinationPlace     nvarchar(150) NULL,
        OrdinationWitness1  nvarchar(50)  NULL,
        OrdinationWitness2  nvarchar(50)  NULL,
        AnointingDate       date          NULL,
        AnointingPlace      nvarchar(100) NULL,
        AnointingParish     nvarchar(100) NULL,
        AnointingPastor     nvarchar(50)  NULL,
        BurialPlace         nvarchar(150) NULL,
        BurialRites         nvarchar(150) NULL,
        UpdatedBy           int           NULL,
        UpdatedAt           datetime2(3)  NOT NULL CONSTRAINT DF_ReligiousPersonSacrament_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ReligiousPersonSacrament PRIMARY KEY CLUSTERED (PersonId),
        CONSTRAINT FK_ReligiousPersonSacrament_Person FOREIGN KEY (PersonId) REFERENCES dbo.ReligiousPerson (Id)
    );
END
GO

IF OBJECT_ID(N'dbo.ReligiousPersonEducation', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReligiousPersonEducation
    (
        Id                 int            IDENTITY (1, 1) NOT NULL,
        PersonId           int            NOT NULL,
        EducationLevelId   int            NOT NULL,
        EducationProgramId int            NULL,
        Institution        nvarchar(200)  NOT NULL,
        YearOfPassing      smallint       NOT NULL,
        Notes              nvarchar(1000) NULL,
        SortOrder          int            NOT NULL,
        CONSTRAINT PK_ReligiousPersonEducation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ReligiousPersonEducation_Person FOREIGN KEY (PersonId) REFERENCES dbo.ReligiousPerson (Id),
        CONSTRAINT FK_ReligiousPersonEducation_Level FOREIGN KEY (EducationLevelId) REFERENCES dbo.EducationLevel (Id),
        CONSTRAINT FK_ReligiousPersonEducation_Program FOREIGN KEY (EducationProgramId) REFERENCES dbo.EducationProgram (Id)
    );
    CREATE INDEX IX_ReligiousPersonEducation_PersonId ON dbo.ReligiousPersonEducation (PersonId, SortOrder);
END
GO

IF OBJECT_ID(N'dbo.ReligiousPersonFormation', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReligiousPersonFormation
    (
        Id                int           IDENTITY (1, 1) NOT NULL,
        PersonId          int           NOT NULL,
        FormationStageId  int           NOT NULL,
        Institution       nvarchar(200) NOT NULL,
        HeadOfInstitution nvarchar(50)  NOT NULL,
        DateFrom          date          NOT NULL,
        DateTo            date          NOT NULL,
        Place             nvarchar(150) NULL,
        SortOrder         int           NOT NULL,
        CONSTRAINT PK_ReligiousPersonFormation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ReligiousPersonFormation_Person FOREIGN KEY (PersonId) REFERENCES dbo.ReligiousPerson (Id),
        CONSTRAINT FK_ReligiousPersonFormation_Stage FOREIGN KEY (FormationStageId) REFERENCES dbo.FormationStage (Id),
        CONSTRAINT CK_ReligiousPersonFormation_Dates CHECK (DateTo >= DateFrom)
    );
    CREATE INDEX IX_ReligiousPersonFormation_PersonId ON dbo.ReligiousPersonFormation (PersonId, SortOrder);
END
GO

IF TYPE_ID(N'dbo.ReligiousEducationType') IS NULL
    CREATE TYPE dbo.ReligiousEducationType AS TABLE
    (
        RowNo              int            NOT NULL PRIMARY KEY,
        EducationLevelId   int            NOT NULL,
        EducationProgramId int            NULL,
        Institution        nvarchar(200)  NOT NULL,
        YearOfPassing      smallint       NOT NULL,
        Notes              nvarchar(1000) NULL
    );
GO

IF TYPE_ID(N'dbo.ReligiousFormationType') IS NULL
    CREATE TYPE dbo.ReligiousFormationType AS TABLE
    (
        RowNo             int           NOT NULL PRIMARY KEY,
        FormationStageId  int           NOT NULL,
        Institution       nvarchar(200) NOT NULL,
        HeadOfInstitution nvarchar(50)  NOT NULL,
        DateFrom          date          NOT NULL,
        DateTo            date          NOT NULL,
        Place             nvarchar(150) NULL
    );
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

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM dbo.ReligiousPerson AS r
             INNER JOIN dbo.Designation AS d ON d.Id = r.DesignationId
             LEFT JOIN dbo.Parish AS pa ON pa.Id = r.ParishId
        WHERE r.DioceseId = @DioceseId AND r.RoleId = @PersonType AND r.IsDeleted = 0 AND (@ParishId IS NULL OR r.ParishId = @ParishId)
          AND (@Search IS NULL OR r.LastName LIKE @Search + N'%' OR r.FirstName LIKE @Search + N'%' OR r.Email LIKE @Search + N'%')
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

        SELECT r.Id, r.FirstName, r.LastName, r.Email, r.Mobile, d.Name AS DesignationName, r.ParishId, pa.Name AS ParishName, mp.Name AS MissionParishName, r.HasPortalAccess
        FROM @Page AS pg
             INNER JOIN dbo.ReligiousPerson AS r ON r.Id = pg.Id
             INNER JOIN dbo.Designation AS d ON d.Id = r.DesignationId
             LEFT JOIN dbo.Parish AS pa ON pa.Id = r.ParishId
             LEFT JOIN dbo.Parish AS mp ON mp.Id = r.MissionParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.ReligiousPerson AS r
        WHERE r.DioceseId = @DioceseId AND r.RoleId = @PersonType AND r.IsDeleted = 0 AND (@ParishId IS NULL OR r.ParishId = @ParishId)
          AND (@Search IS NULL OR r.LastName LIKE @Search + N'%' OR r.FirstName LIKE @Search + N'%' OR r.Email LIKE @Search + N'%')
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
