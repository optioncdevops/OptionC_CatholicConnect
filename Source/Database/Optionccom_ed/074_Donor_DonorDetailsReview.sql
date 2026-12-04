-- Donor Details review of 2026-12-01 (owner review "10. Donor Review Changes"): the Admin's donor list, Add Donor and Import Donors.
-- Objects:
--   Donor.usp_Donor_Manage, the text of 053 (its last version, the search of 047 / 053) with:
--       1 = create: the new optional @RoleId of Add Donor (2 Admin, 3 Donor; any other value is Donor, the API refuses it first): the new
--           account's dbo.UserDetails.DMSRoleId or the new Donor.Ref_DonorDetails.DMSRoleId; IsDMSRoleChanged = 1 for an Admin added here, so
--           he can be demoted later as a donor promoted to Admin. A restored or already present member keeps his role.
--       5 = list: inactive members (IsDMSAccess 0) are listed too, with the new column IsActive; the search also matches Active / Inactive.
--       13 = list date range: over the same rows as 5 (inactive members included).
--       14 = NEW activate / deactivate one donor (DefaultNumber.Fourteen; @DonorId, the new @IsActive bit): the IsDMSAccess of the member's
--           home row (dbo.UserDetails) or of his Donor.Ref_DonorDetails row of the organisation, as Donor Rights (8) did for a page; outcome 1
--           done, 2 not a member, 7 not a donor (an Admin is never deactivated here). Answer: Outcome, UserId.
--       Every other ActionId (2 to 4, 6 to 12) unchanged; any other @ActionId is raised with THROW 50001.
--   Donor.DonorImportRow: re-created with the new last column CountryId int NULL (a table type cannot be altered, so the procedure that
--       uses it, Donor.usp_DonorImport_Manage, is dropped first and re-created below; done only while the column is missing).
--   Donor.usp_DonorImport_Manage, the text of 011 / 053 with ActionId 2 (commit) storing the row's CountryId (an enabled dbo.Countries id,
--       else NULL) as PhysicalCountry and MailingCountry of a new account (legacy NULL; the template now has a Physical Country column).
--       ActionIds 1 to 4 otherwise unchanged.
-- Indexes relied on: those of 010, 011 and 053 (no new predicate on a large table; 14 reads one member by key).
-- Plan check: 5 is the plan of 053 without the IsDMSAccess predicate (it was a residual filter, not a seek column); 100,000-row check waived by
-- the owner for every Donor phase.
-- Depends on: 008, 009, 010, 011, 047, 053. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.table_types AS t INNER JOIN sys.columns AS c ON c.object_id = t.type_table_object_id
               WHERE t.schema_id = SCHEMA_ID(N'Donor') AND t.name = N'DonorImportRow' AND c.name = N'CountryId')
BEGIN
    IF OBJECT_ID(N'Donor.usp_DonorImport_Manage', N'P') IS NOT NULL
        DROP PROCEDURE Donor.usp_DonorImport_Manage;

    IF TYPE_ID(N'Donor.DonorImportRow') IS NOT NULL
        DROP TYPE Donor.DonorImportRow;

    CREATE TYPE Donor.DonorImportRow AS TABLE
    (
        FirstName          varchar(50)  NOT NULL,
        LastName           varchar(50)  NOT NULL,
        Gender             int          NOT NULL,
        Email              varchar(50)  NOT NULL,
        DateOfBirth        date         NOT NULL,
        PhoneNumber        varchar(10)  NOT NULL,
        JoinDate           date         NULL,
        PhysicalAddress1   varchar(100) NULL,
        PhysicalAddress2   varchar(100) NULL,
        PhysicalCity       varchar(50)  NULL,
        StateAbbr          varchar(2)   NULL,
        PhysicalZipCode    varchar(10)  NULL,
        HomeNumber         varchar(10)  NULL,
        WorkNumber         varchar(10)  NULL,
        EducationLevel     varchar(250) NULL,
        CollegeAttended    varchar(250) NULL,
        HighSchoolAttended varchar(250) NULL,
        Occupation         varchar(250) NULL,
        Interests          varchar(250) NULL,
        CountryId          int          NULL
    );
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Donor_Manage
    @ActionId              int,
    @OrgId                 int,
    @UserId                int,
    @DonorId               int          = NULL,
    @RoleId                int          = NULL,
    @FirstName             varchar(50)  = NULL,
    @LastName              varchar(50)  = NULL,
    @Email                 varchar(50)  = NULL,
    @Gender                int          = NULL,
    @HomeNumber            varchar(10)  = NULL,
    @WorkNumber            varchar(10)  = NULL,
    @PhoneNumber           varchar(10)  = NULL,
    @DateOfBirth           date         = NULL,
    @PhysicalAddress1      varchar(100) = NULL,
    @PhysicalAddress2      varchar(100) = NULL,
    @PhysicalCity          varchar(50)  = NULL,
    @PhysicalState         int          = NULL,
    @PhysicalZipCode       varchar(10)  = NULL,
    @PhysicalCountry       int          = NULL,
    @SameAsPhysicalAddress bit          = 0,
    @MailingAddress1       varchar(100) = NULL,
    @MailingAddress2       varchar(100) = NULL,
    @MailingCity           varchar(50)  = NULL,
    @MailingState          int          = NULL,
    @MailingZipCode        varchar(10)  = NULL,
    @MailingCountry        int          = NULL,
    @EducationLevel        varchar(250) = NULL,
    @CollegeAttended       varchar(250) = NULL,
    @HighSchoolAttended    varchar(250) = NULL,
    @Occupation            varchar(250) = NULL,
    @Interests             varchar(250) = NULL,
    @Password              nvarchar(50) = NULL,
    @Image                 varchar(250) = NULL,
    @GroupId               int          = NULL,
    @DateFrom              date         = NULL,
    @DateTo                date         = NULL,
    @AccessList            Donor.DonorAccessList READONLY,
    @PageNumber            int          = 1,
    @PageSize              int          = 10,
    @Search                varchar(100) = NULL,
    @SortBy                varchar(50)  = NULL,
    @SortDescending        bit          = 0,
    @IsActive              bit          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @GivenPassword nvarchar(50);
    SET @GivenPassword = @Password;
    DECLARE @Outcome int, @AccountId int, @AccountOrgId int, @AccountDeleted bit, @RefId int, @RefDeleted bit, @PasswordEncrypted varbinary(512),
            @MemberRoleId int, @MemberIsHome bit, @MemberRoleChanged bit, @Previous varchar(250), @RowsAffected int;
    DECLARE @LookupInvalid bit =
        CASE WHEN (@PhysicalState IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.States_Full AS s WHERE s.ID = @PhysicalState AND s.IsState = 1))
                  OR (@PhysicalCountry IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Countries AS c WHERE c.ID = @PhysicalCountry AND c.IsEnabled = 1))
                  OR (ISNULL(@SameAsPhysicalAddress, 0) = 0 AND @MailingState IS NOT NULL
                      AND NOT EXISTS (SELECT 1 FROM dbo.States_Full AS s WHERE s.ID = @MailingState AND s.IsState = 1))
                  OR (ISNULL(@SameAsPhysicalAddress, 0) = 0 AND @MailingCountry IS NOT NULL
                      AND NOT EXISTS (SELECT 1 FROM dbo.Countries AS c WHERE c.ID = @MailingCountry AND c.IsEnabled = 1))
             THEN 1 ELSE 0 END;

    -- the member the action targets (role 2 or 3, membership and account not deleted)
    IF @DonorId IS NOT NULL
        SELECT @MemberRoleId = m.RoleId, @MemberIsHome = m.IsHome, @MemberRoleChanged = m.IsDMSRoleChanged
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        WHERE m.UserId = @DonorId AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId IN (2, 3);

    IF @ActionId = 1        -- create
    BEGIN
        DECLARE @NewRoleId int = CASE WHEN @RoleId = 2 THEN 2 ELSE 3 END;

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @LookupInvalid = 1
                SET @Outcome = 12;
            ELSE
            BEGIN
                SELECT TOP (1) @AccountId = u.UserId, @AccountOrgId = u.OrgId, @AccountDeleted = CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END
                FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                WHERE u.Email = @Email
                ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId;

                IF @AccountId IS NULL
                BEGIN
                    EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

                    INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Gender, Email, PasswordEncrypted, PhoneNumber, DOB, DMSRoleId, IsDMSAccess,
                                                 CreatedDate, CreatedBy, SharedBy, SharedOn, Sharedthrough, PhysicalAddress1, PhysicalAddress2, PhysicalCity,
                                                 PhysicalZipCode, PhysicalState, PhysicalCountry, SameasPhysicalAddress, MailingAddress1, MailingAddress2,
                                                 MailingCity, MailingZipCode, MailingState, MailingCountry, IsCreated, IsDeleted, Issubscribed,
                                                 IsLastInsertedRow, IsOptionCUser, IsPublicUserSignUp, IsDMSRoleChanged, HomeNumber, WorkNumber,
                                                 EducationLevel, CollegeAttended, HighSchoolAttended, Occupation, Interests)
                    VALUES (@OrgId, 1, @FirstName, @LastName, @Gender, @Email, @PasswordEncrypted, @PhoneNumber, @DateOfBirth, @NewRoleId, 1,
                            GETDATE(), @UserId, 0, GETDATE(), 5, @PhysicalAddress1, @PhysicalAddress2, @PhysicalCity,
                            @PhysicalZipCode, @PhysicalState, @PhysicalCountry, ISNULL(@SameAsPhysicalAddress, 0),
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress1 ELSE @MailingAddress1 END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress2 ELSE @MailingAddress2 END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCity ELSE @MailingCity END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalZipCode ELSE @MailingZipCode END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalState ELSE @MailingState END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCountry ELSE @MailingCountry END,
                            2, 0, 1, 0, 0, 0, CASE WHEN @NewRoleId = 2 THEN 1 ELSE 0 END, @HomeNumber, @WorkNumber, @EducationLevel, @CollegeAttended, @HighSchoolAttended, @Occupation, @Interests);

                    SET @AccountId = CAST(SCOPE_IDENTITY() AS int);
                    SET @Outcome = 1;
                END
                ELSE IF @AccountOrgId = @OrgId AND @AccountDeleted = 1
                BEGIN
                    UPDATE dbo.UserDetails SET IsDeleted = 0, ModifiedDate = GETDATE() WHERE UserId = @AccountId;
                    SET @Outcome = 6;
                END
                ELSE IF @AccountOrgId = @OrgId
                    SET @Outcome = 4;
                ELSE IF @AccountDeleted = 1
                    SET @Outcome = 11;
                ELSE
                BEGIN
                    SELECT TOP (1) @RefId = r.Ref_DonorId, @RefDeleted = CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END
                    FROM Donor.Ref_DonorDetails AS r WITH (UPDLOCK, HOLDLOCK)
                    WHERE r.DonorId = @AccountId AND r.OrgId = @OrgId
                    ORDER BY CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, r.Ref_DonorId;

                    IF @RefId IS NULL
                    BEGIN
                        INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                            Issubscribed, JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
                        VALUES (@AccountId, @OrgId, @UserId, GETDATE(), 0, @UserId, 0, 1, 1, GETDATE(), @NewRoleId, 1, 0, 0, CASE WHEN @NewRoleId = 2 THEN 1 ELSE 0 END);
                        SET @Outcome = 5;
                    END
                    ELSE IF @RefDeleted = 1
                    BEGIN
                        UPDATE Donor.Ref_DonorDetails SET IsDeleted = 0 WHERE Ref_DonorId = @RefId;
                        SET @Outcome = 6;
                    END
                    ELSE
                        SET @Outcome = 4;
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome IN (1, 5, 6) THEN @AccountId ELSE 0 END AS UserId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        IF @MemberRoleId IS NULL
            SET @Outcome = 2;
        ELSE IF @LookupInvalid = 1
            SET @Outcome = 12;
        ELSE
        BEGIN
            UPDATE dbo.UserDetails
            SET FirstName = @FirstName, LastName = @LastName, Gender = @Gender, PhoneNumber = @PhoneNumber, HomeNumber = @HomeNumber, WorkNumber = @WorkNumber,
                DOB = @DateOfBirth, PhysicalAddress1 = @PhysicalAddress1, PhysicalAddress2 = @PhysicalAddress2, PhysicalCity = @PhysicalCity,
                PhysicalState = @PhysicalState, PhysicalZipCode = @PhysicalZipCode, PhysicalCountry = @PhysicalCountry,
                SameasPhysicalAddress = ISNULL(@SameAsPhysicalAddress, 0),
                MailingAddress1 = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress1 ELSE @MailingAddress1 END,
                MailingAddress2 = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress2 ELSE @MailingAddress2 END,
                MailingCity = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCity ELSE @MailingCity END,
                MailingState = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalState ELSE @MailingState END,
                MailingZipCode = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalZipCode ELSE @MailingZipCode END,
                MailingCountry = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCountry ELSE @MailingCountry END,
                EducationLevel = @EducationLevel, CollegeAttended = @CollegeAttended, HighSchoolAttended = @HighSchoolAttended,
                Occupation = @Occupation, Interests = @Interests, ModifiedDate = GETDATE()
            WHERE UserId = @DonorId;

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId;
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @MemberRoleId IS NULL
                SET @Outcome = 2;
            ELSE IF @MemberRoleId <> 3
                SET @Outcome = 7;
            ELSE
            BEGIN
                IF @MemberIsHome = 1
                    UPDATE dbo.UserDetails SET IsDeleted = 1, ModifiedDate = GETDATE() WHERE UserId = @DonorId AND OrgId = @OrgId;

                UPDATE Donor.Ref_DonorDetails SET IsDeleted = 1 WHERE DonorId = @DonorId AND OrgId = @OrgId AND (IsDeleted = 0 OR IsDeleted IS NULL);
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get
    BEGIN
        SELECT p.UserId, p.FirstName, p.LastName, p.Email, p.Gender, p.HomeNumber, p.WorkNumber, p.PhoneNumber, p.DateOfBirth, p.HasPhoto, p.FileName,
               p.PhysicalAddress1, p.PhysicalAddress2, p.PhysicalCity, p.PhysicalState, p.PhysicalStateName, p.PhysicalZipCode, p.PhysicalCountry,
               p.PhysicalCountryName, p.SameAsPhysicalAddress, p.MailingAddress1, p.MailingAddress2, p.MailingCity, p.MailingState, p.MailingStateName,
               p.MailingZipCode, p.MailingCountry, p.MailingCountryName, p.EducationLevel, p.CollegeAttended, p.HighSchoolAttended, p.Occupation,
               p.Interests, p.ReferredBy, p.ReferredOn, p.ReferredThrough, p.JoinedOn
        FROM Donor.fn_DonorProfile(@DonorId) AS p
        WHERE @MemberRoleId IS NOT NULL;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        DECLARE @DateToExclusive date = DATEADD(DAY, 1, @DateTo);

        SELECT u.UserId, u.FirstName, ISNULL(u.LastName, '') AS LastName, NULLIF(u.Gender, 0) AS Gender, u.Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber,
               m.RoleId, m.IsDMSRoleChanged AS IsDmsRoleChanged, m.MemberSince AS JoinedDate, CAST(ISNULL(m.IsDMSAccess, 0) AS bit) AS IsActive,
               CAST(CASE WHEN ISNULL(u.Image, '') = '' THEN 0 ELSE 1 END AS bit) AS HasPhoto
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId IN (2, 3)
          AND (@DateFrom IS NULL OR m.MemberSince >= @DateFrom)
          AND (@DateTo IS NULL OR m.MemberSince < @DateToExclusive)
          AND (@Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern
               OR u.Email LIKE @Pattern OR (u.PhoneNumber LIKE @Pattern OR (LEN(u.PhoneNumber) = 10 AND u.PhoneNumber NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(u.PhoneNumber, 3) + N') ' + SUBSTRING(u.PhoneNumber, 4, 3) + N'-' + RIGHT(u.PhoneNumber, 4)) LIKE @Pattern)) OR CASE NULLIF(u.Gender, 0) WHEN 1 THEN N'Male' WHEN 2 THEN N'Female' WHEN 3 THEN N'Others' END LIKE @Pattern
               OR CASE WHEN m.RoleId = 2 THEN N'Admin' ELSE N'Donor' END LIKE @Pattern OR CONVERT(nvarchar(10), m.MemberSince, 101) LIKE @Pattern
               OR CASE WHEN m.IsDMSAccess = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'email' AND @SortDescending = 0 THEN u.Email END ASC,
                 CASE WHEN @SortBy = 'email' AND @SortDescending = 1 THEN u.Email END DESC,
                 CASE WHEN @SortBy = 'joined' AND @SortDescending = 0 THEN m.MemberSince END ASC,
                 CASE WHEN @SortBy = 'joined' AND @SortDescending = 1 THEN m.MemberSince END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('email', 'joined') AND @SortDescending = 0 THEN u.LastName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('email', 'joined') AND @SortDescending = 0 THEN u.FirstName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('email', 'joined') AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('email', 'joined') AND @SortDescending = 1 THEN u.FirstName END DESC,
                 u.UserId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId IN (2, 3)
          AND (@DateFrom IS NULL OR m.MemberSince >= @DateFrom)
          AND (@DateTo IS NULL OR m.MemberSince < @DateToExclusive)
          AND (@Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern
               OR u.Email LIKE @Pattern OR (u.PhoneNumber LIKE @Pattern OR (LEN(u.PhoneNumber) = 10 AND u.PhoneNumber NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(u.PhoneNumber, 3) + N') ' + SUBSTRING(u.PhoneNumber, 4, 3) + N'-' + RIGHT(u.PhoneNumber, 4)) LIKE @Pattern)) OR CASE NULLIF(u.Gender, 0) WHEN 1 THEN N'Male' WHEN 2 THEN N'Female' WHEN 3 THEN N'Others' END LIKE @Pattern
               OR CASE WHEN m.RoleId = 2 THEN N'Admin' ELSE N'Donor' END LIKE @Pattern OR CONVERT(nvarchar(10), m.MemberSince, 101) LIKE @Pattern
               OR CASE WHEN m.IsDMSAccess = 1 THEN N'Active' ELSE N'Inactive' END LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- change role
    BEGIN
        IF @MemberRoleId IS NULL
            SET @Outcome = 2;
        ELSE IF @RoleId = 2 AND @MemberRoleId <> 3
            SET @Outcome = 8;
        ELSE IF @RoleId = 3 AND @DonorId = @UserId
            SET @Outcome = 10;
        ELSE IF @RoleId = 3 AND (@MemberRoleId <> 2 OR @MemberRoleChanged = 0)
            SET @Outcome = 9;
        ELSE IF @RoleId NOT IN (2, 3)
            SET @Outcome = 8;
        ELSE
        BEGIN
            IF @MemberIsHome = 1
                UPDATE dbo.UserDetails SET DMSRoleId = @RoleId, IsDMSRoleChanged = 1, ModifiedDate = GETDATE() WHERE UserId = @DonorId AND OrgId = @OrgId;
            ELSE
                UPDATE Donor.Ref_DonorDetails SET DMSRoleId = @RoleId, IsDMSRoleChanged = 1
                WHERE DonorId = @DonorId AND OrgId = @OrgId AND (IsDeleted = 0 OR IsDeleted IS NULL);

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId;
    END
    ELSE IF @ActionId = 7   -- rights list: one page, then the total count
    BEGIN
        SELECT u.UserId, CONCAT(ISNULL(u.LastName, ''), ', ', u.FirstName) AS Name, u.Email, m.IsDMSAccess AS IsDmsAccess
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId = 3 AND m.SignedInOn IS NOT NULL
          AND (@Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern OR u.Email LIKE @Pattern
               OR CASE WHEN m.IsDMSAccess = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'email' AND @SortDescending = 0 THEN u.Email END ASC,
                 CASE WHEN @SortBy = 'email' AND @SortDescending = 1 THEN u.Email END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 0 THEN u.LastName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 0 THEN u.FirstName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 1 THEN u.FirstName END DESC,
                 u.UserId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId = 3 AND m.SignedInOn IS NOT NULL
          AND (@Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern OR u.Email LIKE @Pattern
               OR CASE WHEN m.IsDMSAccess = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- save rights
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Target TABLE (UserId int NOT NULL PRIMARY KEY, IsHome bit NOT NULL, IsDMSAccess bit NOT NULL);

            INSERT INTO @Target (UserId, IsHome, IsDMSAccess)
            SELECT m.UserId, m.IsHome, a.IsDMSAccess
            FROM @AccessList AS a
            INNER JOIN Donor.fn_OrganizationMember(@OrgId) AS m ON m.UserId = a.UserId
            WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId = 3;

            UPDATE u SET u.IsDMSAccess = t.IsDMSAccess, u.ModifiedDate = GETDATE()
            FROM dbo.UserDetails AS u
            INNER JOIN @Target AS t ON t.UserId = u.UserId AND t.IsHome = 1;
            SET @RowsAffected = @@ROWCOUNT;

            UPDATE r SET r.IsDMSAccess = t.IsDMSAccess
            FROM Donor.Ref_DonorDetails AS r
            INNER JOIN @Target AS t ON t.UserId = r.DonorId AND t.IsHome = 0
            WHERE r.OrgId = @OrgId AND (r.IsDeleted = 0 OR r.IsDeleted IS NULL);

            COMMIT TRANSACTION;
            SELECT 1 AS Outcome, (SELECT COUNT(*) FROM @Target) AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 9   -- group list: one page, then the total count
    BEGIN
        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, g.CreatedDate, ISNULL(g.Purpose, '') AS Purpose,
               (SELECT COUNT(*) FROM Donor.DonorGroupMembers AS gm
                WHERE gm.GroupId = g.GroupId AND gm.StatusId = 2 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)) AS ActiveMemberCount
        FROM Donor.GroupsDetails AS g
        WHERE g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND (@Pattern IS NULL OR g.GroupName LIKE @Pattern
               OR CASE WHEN ISNULL(g.IsFamilyGroup, 0) = 1 THEN N'Family' ELSE N'Group' END LIKE @Pattern OR g.Purpose LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.DonorGroupMembers AS gm WHERE gm.GroupId = g.GroupId AND gm.StatusId = 2 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)) AS nvarchar(10)) LIKE @Pattern
               OR CONVERT(nvarchar(10), g.CreatedDate, 101) LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'created' AND @SortDescending = 0 THEN g.CreatedDate END ASC,
                 CASE WHEN @SortBy = 'created' AND @SortDescending = 1 THEN g.CreatedDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'created' AND @SortDescending = 0 THEN g.GroupName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'created' AND @SortDescending = 1 THEN g.GroupName END DESC,
                 g.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.GroupsDetails AS g
        WHERE g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND (@Pattern IS NULL OR g.GroupName LIKE @Pattern
               OR CASE WHEN ISNULL(g.IsFamilyGroup, 0) = 1 THEN N'Family' ELSE N'Group' END LIKE @Pattern OR g.Purpose LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.DonorGroupMembers AS gm WHERE gm.GroupId = g.GroupId AND gm.StatusId = 2 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)) AS nvarchar(10)) LIKE @Pattern
               OR CONVERT(nvarchar(10), g.CreatedDate, 101) LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 10  -- group members
    BEGIN
        DECLARE @Found bit = CASE WHEN EXISTS (SELECT 1 FROM Donor.GroupsDetails AS g
                                               WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)) THEN 1 ELSE 0 END;

        SELECT @Found AS Found;

        SELECT CASE WHEN u.UserId IS NULL THEN '' ELSE CONCAT(ISNULL(u.LastName, ''), ', ', u.FirstName) END AS Name,
               ISNULL(u.Email, ISNULL(gm.Email, '')) AS Email,
               CASE gm.StatusId WHEN 1 THEN 'Invited' WHEN 2 THEN 'Joined' WHEN 3 THEN 'Rejected' WHEN 4 THEN 'Exited' ELSE '' END AS StatusName,
               gm.AcceptedDate AS JoinedOn, CAST(ISNULL(gm.IsGroupAdmin, 0) AS bit) AS IsGroupAdmin
        FROM Donor.DonorGroupMembers AS gm
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = gm.DonorId AND gm.DonorId > 0
        WHERE @Found = 1 AND gm.GroupId = @GroupId AND gm.StatusId <> 5 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
        ORDER BY CASE WHEN gm.IsGroupAdmin = 1 THEN 0 ELSE 1 END, u.LastName, u.FirstName, gm.GMemberId;
    END
    ELSE IF @ActionId = 11  -- set photo
    BEGIN
        IF @MemberRoleId IS NULL
            SET @Outcome = 2;
        ELSE
        BEGIN
            SELECT @Previous = NULLIF(u.Image, '') FROM dbo.UserDetails AS u WHERE u.UserId = @DonorId;
            UPDATE dbo.UserDetails SET Image = @Image, ModifiedDate = GETDATE() WHERE UserId = @DonorId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId, CASE WHEN @Outcome = 1 THEN @Previous END AS PreviousFileName;
    END
    ELSE IF @ActionId = 12  -- set password
    BEGIN
        IF @MemberRoleId IS NULL
            SET @Outcome = 2;
        ELSE IF @MemberRoleId <> 3
            SET @Outcome = 7;
        ELSE
        BEGIN
            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
            UPDATE dbo.UserDetails SET PasswordEncrypted = @PasswordEncrypted, ModifiedDate = GETDATE() WHERE UserId = @DonorId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId;
    END
    ELSE IF @ActionId = 13  -- list date range: the earliest and latest MemberSince of the rows ActionId 5 lists with no filter
    BEGIN
        SELECT CAST(MIN(m.MemberSince) AS date) AS DateFrom, CAST(MAX(m.MemberSince) AS date) AS DateTo
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId IN (2, 3);
    END
    ELSE IF @ActionId = 14  -- activate / deactivate one donor (the sign-in access of the membership, as Donor Rights did)
    BEGIN
        IF @MemberRoleId IS NULL
            SET @Outcome = 2;
        ELSE IF @MemberRoleId <> 3
            SET @Outcome = 7;
        ELSE
        BEGIN
            IF @MemberIsHome = 1
                UPDATE dbo.UserDetails SET IsDMSAccess = ISNULL(@IsActive, 0), ModifiedDate = GETDATE() WHERE UserId = @DonorId AND OrgId = @OrgId;
            ELSE
                UPDATE Donor.Ref_DonorDetails SET IsDMSAccess = ISNULL(@IsActive, 0)
                WHERE DonorId = @DonorId AND OrgId = @OrgId AND (IsDeleted = 0 OR IsDeleted IS NULL);

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_DonorImport_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @Emails         Donor.ImportEmailList READONLY,
    @Rows           Donor.DonorImportRow READONLY,
    @PageNumber     int          = 1,
    @PageSize       int          = 10,
    @Search         varchar(100) = NULL,
    @SortBy         varchar(50)  = NULL,
    @SortDescending bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @CreatedCount int = 0, @JoinedCount int = 0, @SkippedCount int = 0, @RowCount int = 0, @Today date = CAST(GETDATE() AS date);

    IF @ActionId = 1        -- check e-mails
    BEGIN
        SELECT e.Email,
               CASE WHEN a.UserId IS NULL THEN 1
                    WHEN a.OrgId = @OrgId AND a.IsDeleted = 1 THEN 4
                    WHEN a.OrgId = @OrgId THEN 2
                    WHEN a.IsDeleted = 1 THEN 5
                    WHEN r.Ref_DonorId IS NULL THEN 3
                    WHEN r.IsDeleted = 1 THEN 4
                    ELSE 2 END AS Status
        FROM (SELECT DISTINCT LTRIM(RTRIM(x.Email)) AS Email FROM @Emails AS x) AS e
        OUTER APPLY (SELECT TOP (1) u.UserId, u.OrgId, CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END AS IsDeleted
                     FROM dbo.UserDetails AS u
                     WHERE u.Email = e.Email
                     ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId) AS a
        OUTER APPLY (SELECT TOP (1) rd.Ref_DonorId, CASE WHEN rd.IsDeleted = 1 THEN 1 ELSE 0 END AS IsDeleted
                     FROM Donor.Ref_DonorDetails AS rd
                     WHERE rd.DonorId = a.UserId AND rd.OrgId = @OrgId
                     ORDER BY CASE WHEN rd.IsDeleted = 1 THEN 1 ELSE 0 END, rd.Ref_DonorId) AS r;
    END
    ELSE IF @ActionId = 2   -- commit
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Work TABLE
            (
                Email varchar(50) NOT NULL PRIMARY KEY, FirstName varchar(50) NOT NULL, LastName varchar(50) NOT NULL, Gender int NOT NULL,
                DateOfBirth date NOT NULL, PhoneNumber varchar(10) NOT NULL, JoinDate date NULL, PhysicalAddress1 varchar(100) NULL,
                PhysicalAddress2 varchar(100) NULL, PhysicalCity varchar(50) NULL, StateId int NULL, CountryId int NULL, PhysicalZipCode varchar(10) NULL,
                HomeNumber varchar(10) NULL, WorkNumber varchar(10) NULL, EducationLevel varchar(250) NULL, CollegeAttended varchar(250) NULL,
                HighSchoolAttended varchar(250) NULL, Occupation varchar(250) NULL, Interests varchar(250) NULL,
                Status int NULL, AccountId int NULL, RefId int NULL
            );
            DECLARE @Created TABLE (UserId int NOT NULL, Email varchar(50) NULL, FirstName varchar(50) NULL, LastName varchar(50) NULL);

            SELECT @RowCount = COUNT(*) FROM @Rows;

            INSERT INTO @Work (Email, FirstName, LastName, Gender, DateOfBirth, PhoneNumber, JoinDate, PhysicalAddress1, PhysicalAddress2, PhysicalCity,
                               StateId, CountryId, PhysicalZipCode, HomeNumber, WorkNumber, EducationLevel, CollegeAttended, HighSchoolAttended, Occupation, Interests)
            SELECT x.Email, x.FirstName, x.LastName, x.Gender, x.DateOfBirth, x.PhoneNumber, x.JoinDate, NULLIF(x.PhysicalAddress1, ''),
                   NULLIF(x.PhysicalAddress2, ''), NULLIF(x.PhysicalCity, ''),
                   (SELECT TOP (1) s.ID FROM dbo.States_Full AS s WHERE s.StateAbbr = x.StateAbbr AND s.IsState = 1 ORDER BY s.ID),
                   (SELECT c.ID FROM dbo.Countries AS c WHERE c.ID = x.CountryId AND c.IsEnabled = 1),
                   NULLIF(x.PhysicalZipCode, ''), NULLIF(x.HomeNumber, ''), NULLIF(x.WorkNumber, ''), NULLIF(x.EducationLevel, ''),
                   NULLIF(x.CollegeAttended, ''), NULLIF(x.HighSchoolAttended, ''), NULLIF(x.Occupation, ''), NULLIF(x.Interests, '')
            FROM (SELECT r.*, ROW_NUMBER() OVER (PARTITION BY LTRIM(RTRIM(r.Email)) ORDER BY (SELECT NULL)) AS RowNo FROM @Rows AS r) AS x
            WHERE x.RowNo = 1;

            -- classified again under lock (the API's check may be stale)
            UPDATE w
            SET w.AccountId = a.UserId, w.RefId = r.Ref_DonorId,
                w.Status = CASE WHEN a.UserId IS NULL THEN 1
                                WHEN a.OrgId = @OrgId AND a.IsDeleted = 1 THEN 4
                                WHEN a.OrgId = @OrgId THEN 2
                                WHEN a.IsDeleted = 1 THEN 5
                                WHEN r.Ref_DonorId IS NULL THEN 3
                                WHEN r.IsDeleted = 1 THEN 4
                                ELSE 2 END
            FROM @Work AS w
            OUTER APPLY (SELECT TOP (1) u.UserId, u.OrgId, CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END AS IsDeleted
                         FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                         WHERE u.Email = w.Email
                         ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId) AS a
            OUTER APPLY (SELECT TOP (1) rd.Ref_DonorId, CASE WHEN rd.IsDeleted = 1 THEN 1 ELSE 0 END AS IsDeleted
                         FROM Donor.Ref_DonorDetails AS rd WITH (UPDLOCK, HOLDLOCK)
                         WHERE rd.DonorId = a.UserId AND rd.OrgId = @OrgId
                         ORDER BY CASE WHEN rd.IsDeleted = 1 THEN 1 ELSE 0 END, rd.Ref_DonorId) AS r;

            -- New: the accounts, without a password
            INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Gender, Email, PasswordEncrypted, PhoneNumber, DOB, JoinedDate, DMSRoleId,
                                         IsDMSAccess, CreatedDate, CreatedBy, SharedBy, SharedOn, Sharedthrough, PhysicalAddress1, PhysicalAddress2,
                                         PhysicalCity, PhysicalZipCode, PhysicalState, PhysicalCountry, SameasPhysicalAddress, MailingAddress1,
                                         MailingAddress2, MailingCity, MailingZipCode, MailingState, MailingCountry, IsCreated, IsDeleted, Issubscribed,
                                         IsLastInsertedRow, IsOptionCUser, IsPublicUserSignUp, IsDMSRoleChanged, HomeNumber, WorkNumber, EducationLevel,
                                         CollegeAttended, HighSchoolAttended, Occupation, Interests)
            OUTPUT inserted.UserId, inserted.Email, inserted.FirstName, inserted.LastName INTO @Created (UserId, Email, FirstName, LastName)
            SELECT @OrgId, 1, w.FirstName, w.LastName, w.Gender, w.Email, NULL, w.PhoneNumber, w.DateOfBirth, ISNULL(w.JoinDate, @Today), 3,
                   1, GETDATE(), @UserId, 0, GETDATE(), 5, w.PhysicalAddress1, w.PhysicalAddress2,
                   w.PhysicalCity, w.PhysicalZipCode, w.StateId, w.CountryId, 1, w.PhysicalAddress1,
                   w.PhysicalAddress2, w.PhysicalCity, w.PhysicalZipCode, w.StateId, w.CountryId, 2, 0, 1,
                   0, 0, 0, 0, w.HomeNumber, w.WorkNumber, w.EducationLevel,
                   w.CollegeAttended, w.HighSchoolAttended, w.Occupation, w.Interests
            FROM @Work AS w
            WHERE w.Status = 1;
            SET @CreatedCount = @@ROWCOUNT;

            -- Existing: a membership of the organisation
            INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted, Issubscribed,
                                                JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
            SELECT w.AccountId, @OrgId, @UserId, GETDATE(), 0, @UserId, 0, 1, 1, ISNULL(w.JoinDate, @Today), 3, 1, 0, 0, 0
            FROM @Work AS w
            WHERE w.Status = 3;
            SET @JoinedCount = @@ROWCOUNT;

            INSERT INTO @Created (UserId, Email, FirstName, LastName)
            SELECT u.UserId, u.Email, u.FirstName, u.LastName
            FROM @Work AS w
            INNER JOIN dbo.UserDetails AS u ON u.UserId = w.AccountId
            WHERE w.Status = 3;

            -- Deleted: reactivated (legacy), not added to the revert list
            UPDATE u SET u.IsDeleted = 0, u.ModifiedDate = GETDATE()
            FROM dbo.UserDetails AS u
            INNER JOIN @Work AS w ON w.AccountId = u.UserId AND w.Status = 4 AND w.RefId IS NULL;
            SET @JoinedCount += @@ROWCOUNT;

            UPDATE rd SET rd.IsDeleted = 0
            FROM Donor.Ref_DonorDetails AS rd
            INNER JOIN @Work AS w ON w.RefId = rd.Ref_DonorId AND w.Status = 4;
            SET @JoinedCount += @@ROWCOUNT;

            SET @SkippedCount = @RowCount - @CreatedCount - @JoinedCount;

            IF EXISTS (SELECT 1 FROM @Created)
            BEGIN
                DELETE FROM Donor.LastImporteddonors WHERE OrgId = @OrgId;

                INSERT INTO Donor.LastImporteddonors (UserId, Email, Firstname, Lastname, OrgId)
                SELECT c.UserId, c.Email, c.FirstName, c.LastName, @OrgId FROM @Created AS c;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Outcome, @CreatedCount AS CreatedCount, @JoinedCount AS JoinedCount, @SkippedCount AS SkippedCount;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- revert list: one page, then the total count
    BEGIN
        SELECT l.UserId, CONCAT(ISNULL(l.Lastname, ''), ', ', ISNULL(l.Firstname, '')) AS Name, ISNULL(l.Email, '') AS Email
        FROM Donor.LastImporteddonors AS l
        WHERE l.OrgId = @OrgId AND l.UserId IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.DonorId = l.UserId)
          AND NOT EXISTS (SELECT 1 FROM Donor.InKindOrCashInHand AS i WHERE i.DonatedDonorId = l.UserId AND i.DonationType IN (1, 2, 3))
          AND (@Pattern IS NULL OR CONCAT(ISNULL(l.Lastname, N''), N', ', ISNULL(l.Firstname, N'')) LIKE @Pattern OR CONCAT(l.Firstname, N' ', l.Lastname) LIKE @Pattern OR l.Email LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'email' AND @SortDescending = 0 THEN l.Email END ASC,
                 CASE WHEN @SortBy = 'email' AND @SortDescending = 1 THEN l.Email END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 0 THEN l.Lastname END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 0 THEN l.Firstname END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 1 THEN l.Lastname END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 1 THEN l.Firstname END DESC,
                 l.UserId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.LastImporteddonors AS l
        WHERE l.OrgId = @OrgId AND l.UserId IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.DonorId = l.UserId)
          AND NOT EXISTS (SELECT 1 FROM Donor.InKindOrCashInHand AS i WHERE i.DonatedDonorId = l.UserId AND i.DonationType IN (1, 2, 3))
          AND (@Pattern IS NULL OR CONCAT(ISNULL(l.Lastname, N''), N', ', ISNULL(l.Firstname, N'')) LIKE @Pattern OR CONCAT(l.Firstname, N' ', l.Lastname) LIKE @Pattern OR l.Email LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 4   -- revert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Revert TABLE (UserId int NOT NULL PRIMARY KEY);

            INSERT INTO @Revert (UserId)
            SELECT DISTINCT l.UserId
            FROM Donor.LastImporteddonors AS l WITH (UPDLOCK, HOLDLOCK)
            WHERE l.OrgId = @OrgId AND l.UserId IS NOT NULL
              AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.DonorId = l.UserId)
              AND NOT EXISTS (SELECT 1 FROM Donor.InKindOrCashInHand AS i WHERE i.DonatedDonorId = l.UserId AND i.DonationType IN (1, 2, 3));
            SET @RowCount = @@ROWCOUNT;

            IF @RowCount > 0
            BEGIN
                UPDATE u SET u.IsDeleted = 1, u.ModifiedDate = GETDATE()
                FROM dbo.UserDetails AS u
                INNER JOIN @Revert AS v ON v.UserId = u.UserId
                WHERE u.OrgId = @OrgId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL);

                UPDATE rd SET rd.IsDeleted = 1
                FROM Donor.Ref_DonorDetails AS rd
                INNER JOIN @Revert AS v ON v.UserId = rd.DonorId
                WHERE rd.OrgId = @OrgId AND (rd.IsDeleted = 0 OR rd.IsDeleted IS NULL);

                DELETE FROM Donor.LastImporteddonors WHERE OrgId = @OrgId;
            END

            COMMIT TRANSACTION;
            SELECT CASE WHEN @RowCount > 0 THEN 1 ELSE 2 END AS Outcome, @RowCount AS RevertedCount;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
