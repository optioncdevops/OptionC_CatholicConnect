-- Donors of an organisation (Admin) and the signed-in user's own profile (Donor phase 1, PHASE.md 2.1, items D-A.18, D-A.19, D-A.35, D-A.39).
-- Legacy re-specified (read with OBJECT_DEFINITION): Donor.GetDonorDetails (view Donor.DonorDetails), Donor.GetIndividualDonorDetails,
-- Donor.DeleteDonorDetails, Donor.UpdateDMSPermission, Donor.SaveDonorDetails, Donor.GetDonorProfile, Donor.UpdateDonorProfile,
-- Donor.GetDonorsListforRights, Donor.DonorAccessRights, Donor.GetGroupViewList (ActionId 2).
-- Not carried over (PHASE.md 1.1): ids, organisation and role from the browser (the organisation is @OrgId of the token, the caller @UserId of
-- the token; every Admin action touches only members of @OrgId and answers "not found" otherwise); the generated password and its mail; the
-- hard-coded countries; the e-mail overwritten by the profile save; the delete of a non-donor; the OR logic that listed donors deleted in this
-- organisation; the revert list wiped by a manual add; the WHILE loop over CSV lists; the encrypted password returned to the browser.
--
-- Membership: Donor.fn_OrganizationMember (009), one row per (user, organisation), the home row winning. A member is "active in the list" when
-- the membership and the account are not deleted, IsDMSAccess = 1 and the role is 2 or 3 (legacy Donor.DonorDetails: IsDMSAccess = 1 and
-- role not 1). Admin actions on one member (get, update, set photo, change role, set password, delete) need a membership and an account that
-- are not deleted, with role 2 or 3.
-- Outcome codes (column Outcome, the Application enum DirectoryOutcome): 1 done (created for ActionId 1), 2 not found (not a member of the
-- organisation), 4 already a member, 5 an existing account joined, 6 reactivated, 7 not a donor (role 3 needed), 8 not promotable (role 3
-- needed), 9 not demotable (an Admin promoted from donor needed), 10 the caller cannot demote himself, 11 the account with the e-mail is
-- deleted, 12 a state or country id is not in the look-up lists.
--
-- Objects:
--   Donor.fn_DonorProfile(@UserId)  inline table function: the 27 profile fields (gender 0 -> NULL, state and country 0 -> NULL), the state and
--       country names, HasPhoto, FileName (the stored photo, read by the photo download only) and the legacy "My History": ReferredBy ("-" when
--       SharedBy and CreatedBy are -1, "EVD Super Admin" when CreatedBy is -1, else "Last, First" of SharedBy, or of CreatedBy when SharedBy is 0),
--       ReferredOn (CreatedDate when CreatedBy is -1, else SharedOn), ReferredThrough (1 Facebook, 2 Twitter, 3 Email, 4 "Group - {name}", else
--       "Organization - {name} ({id})"), JoinedOn (JoinedDate).
--   Donor.usp_Donor_Manage (Admin; @OrgId and @UserId from the token), @ActionId in ascending order with no gaps:
--       1 = create (DefaultNumber.One): 12 for an unknown state / country; e-mail unknown -> a new account (OrgId, the typed password through
--           dbo.usp_Password_Encrypt, DMSRoleId 3, IsDMSAccess 1, Sharedthrough 5, SharedBy 0, CreatedBy @UserId, IsCreated 2, JoinedDate NULL,
--           the posted countries), Outcome 1; account of this organisation deleted -> reactivated (IsDeleted 0, legacy) 6; account of this
--           organisation active -> 4; account deleted elsewhere -> 11; else its Ref row of the organisation: none -> inserted (role 3, access 1,
--           Isaccepted 1, JoinedOn now) 5, deleted -> restored 6, active -> 4. The existing account keeps its password and profile. The revert
--           list (Donor.LastImporteddonors) is not touched. One transaction, e-mail read with UPDLOCK, HOLDLOCK. Answer: Outcome, UserId.
--       2 = update (DefaultNumber.Two): the profile columns of a member's account (never the e-mail or the password); "same as physical" copies
--           the physical address to the mailing address (legacy). Answer: Outcome, UserId.
--       3 = delete (DefaultNumber.Three): role 3 only (7 otherwise); home member -> dbo.UserDetails.IsDeleted = 1 and the Ref rows of the
--           organisation; Ref member -> its Ref rows of the organisation IsDeleted = 1. Answer: Outcome, UserId.
--       4 = get (DefaultNumber.Four): Donor.fn_DonorProfile of a member (no row when not a member).
--       5 = list (DefaultNumber.Five): the active members (see Membership), filters @DateFrom / @DateTo on MemberSince (home: JoinedDate else
--           CreatedDate; Ref: JoinedOn else InvitedOn), search = prefix of first name, last name, e-mail or phone, sort name (default: last name,
--           first name) / email / joined, page and total count (second result set).
--       6 = change role (DefaultNumber.Six): @RoleId 2 promotes a role-3 member (8 otherwise); @RoleId 3 demotes a role-2 member with
--           IsDMSRoleChanged = 1 (9 otherwise) who is not the caller (10); sets DMSRoleId and IsDMSRoleChanged = 1 on the home row or the Ref rows.
--       7 = rights list (DefaultNumber.Seven): role-3 members not deleted who signed in once (SignedInOn set: home JoinedDate, Ref JoinedOn;
--           legacy Donor.GetDonorsListforRights), UserId, Name "Last, First", Email, IsDmsAccess; search name / e-mail prefix, sort name / email,
--           page and total count.
--       8 = save rights (DefaultNumber.Eight): IsDMSAccess of every listed role-3 member of the organisation (@AccessList, Donor.DonorAccessList),
--           set-based, home row or Ref rows. Answer: Outcome 1, RowsAffected.
--       9 = group list (DefaultNumber.Nine): Donor.GroupsDetails of the organisation, not deleted, not OptionC (GroupId, GroupName, IsFamilyGroup,
--           CreatedDate, Purpose, ActiveMemberCount = joined members not exited or deleted); search name prefix, sort name (default) / created,
--           page and total count.
--       10 = group members (DefaultNumber.Ten): result set 1 Found (the group belongs to the organisation and is not deleted); result set 2 the
--           members not deleted (StatusId <> 5): Name "Last, First" ('' for a pending e-mail), Email, StatusName (1 Invited, 2 Joined,
--           3 Rejected, 4 Exited), JoinedOn (AcceptedDate), IsGroupAdmin; bounded by the group (at most a few dozen rows), returned whole.
--       11 = set photo (DefaultNumber.Eleven): stores @Image (a server-generated name) for a member; answers PreviousFileName.
--       12 = set password (DefaultNumber.Twelve): a role-3 member's password (7 otherwise), encrypted with dbo.usp_Password_Encrypt; never returned.
--       Any other @ActionId is raised with THROW 50001.
--   Donor.usp_Profile_Manage (the signed-in user's own account, @UserId from the token), @ActionId ascending; 1, 3 and 5 are reserved (a profile
--       is never created or deleted here and has no list) and raise like an unknown ActionId:
--       2 = update (DefaultNumber.Two): as usp_Donor_Manage 2 on the caller's own account. Answer: Outcome, UserId.
--       4 = get (DefaultNumber.Four): Donor.fn_DonorProfile of the caller (no row when the account is deleted).
--       6 = set photo (DefaultNumber.Six): as usp_Donor_Manage 11 on the caller's own account.
-- Indexes relied on: the primary key of dbo.UserDetails, IX_UserDetails_Email (002), IX_UserDetails_OrgId_LastName (OrgId, LastName,
-- FirstName, UserId) INCLUDE (Email, IsDeleted), IX_Ref_DonorDetails_OrgId_DonorId, IX_GroupsDetails_OrgId_IsDeleted,
-- IX_DonorGroupMembers_GroupId_StatusId (008).
-- Plan check (2026-11-16, SET STATISTICS IO ON, real data, organisation 1040 with the most members (83 home rows); the 100,000-row seed of
-- rule 0.28 was not run for this script, PHASE.md 3 open): list (5, page of 10): UserDetails 98 logical reads, Ref_DonorDetails 7, count the
-- same (98 + 2); with a search the same; rights list (7): UserDetails 76, Ref_DonorDetails 2; group list (9): GroupsDetails 3,
-- DonorGroupMembers 2. Plan (SET STATISTICS PROFILE): the home rows are a clustered index scan of dbo.UserDetails (40 pages, 572 rows: at this
-- size the optimizer prefers it to IX_UserDetails_OrgId_LastName plus key lookups), the Ref rows an index seek on IX_Ref_DonorDetails_OrgId_DonorId,
-- the page rows clustered seeks. The 100,000-row check (open) decides whether dbo.UserDetails needs a covering index on OrgId.
-- Depends on: 001, 008, 009 (Donor.fn_OrganizationMember). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

CREATE OR ALTER FUNCTION Donor.fn_DonorProfile (@UserId int)
RETURNS TABLE
AS
RETURN
(
    SELECT d.UserId, d.FirstName, ISNULL(d.LastName, '') AS LastName, d.Email, NULLIF(d.Gender, 0) AS Gender,
           ISNULL(d.HomeNumber, '') AS HomeNumber, ISNULL(d.WorkNumber, '') AS WorkNumber, ISNULL(d.PhoneNumber, '') AS PhoneNumber,
           d.DOB AS DateOfBirth, CAST(CASE WHEN ISNULL(d.Image, '') = '' THEN 0 ELSE 1 END AS bit) AS HasPhoto, NULLIF(d.Image, '') AS FileName,
           ISNULL(d.PhysicalAddress1, '') AS PhysicalAddress1, ISNULL(d.PhysicalAddress2, '') AS PhysicalAddress2, ISNULL(d.PhysicalCity, '') AS PhysicalCity,
           NULLIF(d.PhysicalState, 0) AS PhysicalState, ISNULL(ps.StateName, '') AS PhysicalStateName, ISNULL(d.PhysicalZipCode, '') AS PhysicalZipCode,
           NULLIF(d.PhysicalCountry, 0) AS PhysicalCountry, ISNULL(pc.Country, '') AS PhysicalCountryName,
           CAST(ISNULL(d.SameasPhysicalAddress, 0) AS bit) AS SameAsPhysicalAddress,
           ISNULL(d.MailingAddress1, '') AS MailingAddress1, ISNULL(d.MailingAddress2, '') AS MailingAddress2, ISNULL(d.MailingCity, '') AS MailingCity,
           NULLIF(d.MailingState, 0) AS MailingState, ISNULL(ms.StateName, '') AS MailingStateName, ISNULL(d.MailingZipCode, '') AS MailingZipCode,
           NULLIF(d.MailingCountry, 0) AS MailingCountry, ISNULL(mc.Country, '') AS MailingCountryName,
           ISNULL(d.EducationLevel, '') AS EducationLevel, ISNULL(d.CollegeAttended, '') AS CollegeAttended, ISNULL(d.HighSchoolAttended, '') AS HighSchoolAttended,
           ISNULL(d.Occupation, '') AS Occupation, ISNULL(d.Interests, '') AS Interests,
           CASE WHEN d.SharedBy = -1 AND d.CreatedBy = -1 THEN '-'
                WHEN d.CreatedBy = -1 THEN 'EVD Super Admin'
                WHEN rf.UserId IS NULL THEN '-'
                ELSE CONCAT(rf.LastName, ', ', rf.FirstName) END AS ReferredBy,
           CASE WHEN d.CreatedBy = -1 THEN d.CreatedDate ELSE d.SharedOn END AS ReferredOn,
           CASE WHEN d.Sharedthrough = 1 THEN 'Facebook'
                WHEN d.Sharedthrough = 2 THEN 'Twitter'
                WHEN d.Sharedthrough = 3 THEN 'Email'
                WHEN d.Sharedthrough = 4 THEN CONCAT('Group - ', gd.GroupName)
                WHEN o.OrganizationId IS NULL THEN '-'
                ELSE CONCAT('Organization - ', o.OrganizationName, ' (', o.OrganizationId, ')') END AS ReferredThrough,
           d.JoinedDate AS JoinedOn
    FROM dbo.UserDetails AS d
    LEFT JOIN dbo.UserDetails AS rf ON rf.UserId = CASE WHEN d.SharedBy = 0 THEN d.CreatedBy ELSE d.SharedBy END
    LEFT JOIN Donor.GroupsDetails AS gd ON gd.GroupId = d.SharedGIdOrBId
    LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = d.OrgId
    LEFT JOIN dbo.States_Full AS ps ON ps.ID = d.PhysicalState
    LEFT JOIN dbo.States_Full AS ms ON ms.ID = d.MailingState
    LEFT JOIN dbo.Countries AS pc ON pc.ID = d.PhysicalCountry
    LEFT JOIN dbo.Countries AS mc ON mc.ID = d.MailingCountry
    WHERE d.UserId = @UserId AND (d.IsDeleted = 0 OR d.IsDeleted IS NULL)
);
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
    @SortDescending        bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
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
                    VALUES (@OrgId, 1, @FirstName, @LastName, @Gender, @Email, @PasswordEncrypted, @PhoneNumber, @DateOfBirth, 3, 1,
                            GETDATE(), @UserId, 0, GETDATE(), 5, @PhysicalAddress1, @PhysicalAddress2, @PhysicalCity,
                            @PhysicalZipCode, @PhysicalState, @PhysicalCountry, ISNULL(@SameAsPhysicalAddress, 0),
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress1 ELSE @MailingAddress1 END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress2 ELSE @MailingAddress2 END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCity ELSE @MailingCity END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalZipCode ELSE @MailingZipCode END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalState ELSE @MailingState END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCountry ELSE @MailingCountry END,
                            2, 0, 1, 0, 0, 0, 0, @HomeNumber, @WorkNumber, @EducationLevel, @CollegeAttended, @HighSchoolAttended, @Occupation, @Interests);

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
                        VALUES (@AccountId, @OrgId, @UserId, GETDATE(), 0, @UserId, 0, 1, 1, GETDATE(), 3, 1, 0, 0, 0);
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
               m.RoleId, m.IsDMSRoleChanged AS IsDmsRoleChanged, m.MemberSince AS JoinedDate,
               CAST(CASE WHEN ISNULL(u.Image, '') = '' THEN 0 ELSE 1 END AS bit) AS HasPhoto
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.IsDMSAccess = 1 AND m.RoleId IN (2, 3)
          AND (@DateFrom IS NULL OR m.MemberSince >= @DateFrom)
          AND (@DateTo IS NULL OR m.MemberSince < @DateToExclusive)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%' OR u.Email LIKE @Search + '%' OR u.PhoneNumber LIKE @Search + '%')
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
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.IsDMSAccess = 1 AND m.RoleId IN (2, 3)
          AND (@DateFrom IS NULL OR m.MemberSince >= @DateFrom)
          AND (@DateTo IS NULL OR m.MemberSince < @DateToExclusive)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%' OR u.Email LIKE @Search + '%' OR u.PhoneNumber LIKE @Search + '%')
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
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%' OR u.Email LIKE @Search + '%')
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
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%' OR u.Email LIKE @Search + '%')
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
          AND (@Search IS NULL OR g.GroupName LIKE @Search + '%')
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
          AND (@Search IS NULL OR g.GroupName LIKE @Search + '%')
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
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Profile_Manage
    @ActionId              int,
    @UserId                int,
    @FirstName             varchar(50)  = NULL,
    @LastName              varchar(50)  = NULL,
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
    @Image                 varchar(250) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int, @Previous varchar(250);
    DECLARE @Exists bit = CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.UserId = @UserId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)) THEN 1 ELSE 0 END;

    IF @ActionId = 2        -- update
    BEGIN
        IF @Exists = 0
            SET @Outcome = 2;
        ELSE IF (@PhysicalState IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.States_Full AS s WHERE s.ID = @PhysicalState AND s.IsState = 1))
                OR (@PhysicalCountry IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Countries AS c WHERE c.ID = @PhysicalCountry AND c.IsEnabled = 1))
                OR (ISNULL(@SameAsPhysicalAddress, 0) = 0 AND @MailingState IS NOT NULL
                    AND NOT EXISTS (SELECT 1 FROM dbo.States_Full AS s WHERE s.ID = @MailingState AND s.IsState = 1))
                OR (ISNULL(@SameAsPhysicalAddress, 0) = 0 AND @MailingCountry IS NOT NULL
                    AND NOT EXISTS (SELECT 1 FROM dbo.Countries AS c WHERE c.ID = @MailingCountry AND c.IsEnabled = 1))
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
            WHERE UserId = @UserId;

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, @UserId AS UserId;
    END
    ELSE IF @ActionId = 4   -- get
        SELECT p.UserId, p.FirstName, p.LastName, p.Email, p.Gender, p.HomeNumber, p.WorkNumber, p.PhoneNumber, p.DateOfBirth, p.HasPhoto, p.FileName,
               p.PhysicalAddress1, p.PhysicalAddress2, p.PhysicalCity, p.PhysicalState, p.PhysicalStateName, p.PhysicalZipCode, p.PhysicalCountry,
               p.PhysicalCountryName, p.SameAsPhysicalAddress, p.MailingAddress1, p.MailingAddress2, p.MailingCity, p.MailingState, p.MailingStateName,
               p.MailingZipCode, p.MailingCountry, p.MailingCountryName, p.EducationLevel, p.CollegeAttended, p.HighSchoolAttended, p.Occupation,
               p.Interests, p.ReferredBy, p.ReferredOn, p.ReferredThrough, p.JoinedOn
        FROM Donor.fn_DonorProfile(@UserId) AS p;
    ELSE IF @ActionId = 6   -- set photo
    BEGIN
        IF @Exists = 0
            SET @Outcome = 2;
        ELSE
        BEGIN
            SELECT @Previous = NULLIF(u.Image, '') FROM dbo.UserDetails AS u WHERE u.UserId = @UserId;
            UPDATE dbo.UserDetails SET Image = @Image, ModifiedDate = GETDATE() WHERE UserId = @UserId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, @UserId AS UserId, CASE WHEN @Outcome = 1 THEN @Previous END AS PreviousFileName;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
