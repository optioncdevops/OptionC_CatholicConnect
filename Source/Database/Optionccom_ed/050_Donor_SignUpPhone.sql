-- Sign-up phone number (field audit 2026-11-25, owner decision: the legacy sign-up form required it). The public sign-up now takes a required
-- phone number of exactly 10 digits (the profile rule, ProfileLimits.PhonePattern; the form strips the (###) ###-#### mask) and stores it on
-- the new account in dbo.UserDetails.PhoneNumber, the column My Profile writes.
-- This script re-creates Donor.usp_Registration_Manage with CREATE OR ALTER (005 and 012 are applied and never edited), text of 012 unchanged
-- except:
--   New parameter @PhoneNumber varchar(10) = NULL (digits only; the column is varchar(128)), last in the list.
--   ActionId 3 (sign up, DefaultNumber.Three): the INSERT of a new account writes PhoneNumber = @PhoneNumber. An existing account that joins
--       another organisation keeps its own phone number (its names are not changed either), as before.
-- ActionIds (unchanged): 1 = organisations open for sign-up (DefaultNumber.One); 2 = check an e-mail (DefaultNumber.Two, @OrgId, @Email):
--   Status New / Existing / AlreadyMember; 3 = sign up (DefaultNumber.Three, @OrgId, @Email, @FirstName, @LastName, @Password, @PhoneNumber):
--   Outcome 1 created, 2 joined, 3 already a member, 4 wrong password, 5 organisation not open, 6 account unavailable (deleted), 7 membership removed. Any
--   other @ActionId is raised with THROW 50001. No table, type or index is created; the indexes and the plan are those of 012.
-- Depends on: 001 (dbo.usp_Password_Encrypt), 005 (Donor.fn_UserMembership), 012. Safe to run more than once. Run with
-- sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Registration_Manage
    @ActionId  int,
    @OrgId     int          = NULL,
    @Email     varchar(50)  = NULL,
    @FirstName varchar(50)  = NULL,
    @LastName  varchar(50)  = NULL,
    @Password  nvarchar(50) = NULL,
    @PhoneNumber varchar(10) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @GivenPassword nvarchar(50);
    SET @GivenPassword = @Password;

    IF @ActionId = 1        -- organisations open for sign-up
    BEGIN
        SELECT o.OrganizationId, o.OrganizationName
        FROM dbo.Organizations AS o
        WHERE o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today
        ORDER BY o.OrganizationName, o.OrganizationId;
    END
    ELSE IF @ActionId = 2   -- check an e-mail
    BEGIN
        DECLARE @CheckUserId int;

        SELECT TOP (1) @CheckUserId = u.UserId
        FROM dbo.UserDetails AS u
        WHERE u.Email = @Email
        ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId;

        SELECT CASE WHEN @CheckUserId IS NULL THEN 'New'
                    WHEN EXISTS (SELECT 1 FROM Donor.fn_UserMembership(@CheckUserId, @Today) AS m WHERE m.OrgId = @OrgId AND m.IsDMSAccess = 1) THEN 'AlreadyMember'
                    ELSE 'Existing' END AS Status;
    END
    ELSE IF @ActionId = 3   -- sign up
    BEGIN
        DECLARE @Outcome int, @ExistingUserId int, @ExistingDeleted bit, @ExistingPassword varbinary(512), @PasswordEncrypted varbinary(512), @NewUserId int;

        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM dbo.Organizations AS o
                           WHERE o.OrganizationId = @OrgId AND o.IsDMSAccess = 1
                             AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today)
                SET @Outcome = 5;
            ELSE
            BEGIN
                SELECT TOP (1) @ExistingUserId = u.UserId, @ExistingDeleted = CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, @ExistingPassword = u.PasswordEncrypted
                FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                WHERE u.Email = @Email
                ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId;

                IF @ExistingUserId IS NULL
                BEGIN
                    EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

                    INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PhoneNumber, PasswordEncrypted, CreatedDate, CreatedBy,
                                                 DMSRoleId, IsDMSAccess, IsPublicUserSignUp, IsDeleted, IsLastInsertedRow)
                    VALUES (@OrgId, 0, @FirstName, @LastName, @Email, @PhoneNumber, @PasswordEncrypted, GETDATE(), 0, 3, 1, 1, 0, 0);

                    SET @NewUserId = CAST(SCOPE_IDENTITY() AS int);
                    UPDATE dbo.UserDetails SET CreatedBy = @NewUserId WHERE UserId = @NewUserId;

                    -- pending group invitations of this e-mail (placeholders of Donor.usp_Group_Manage 7) now belong to the new account
                    UPDATE Donor.DonorGroupMembers SET DonorId = @NewUserId, IsNewToSystem = 0
                    WHERE DonorId = 0 AND Email = @Email AND IsNewToSystem = 1 AND StatusId = 1 AND (IsDeleted = 0 OR IsDeleted IS NULL);

                    SET @Outcome = 1;
                END
                ELSE IF @ExistingDeleted = 1
                    SET @Outcome = 6;
                ELSE IF dbo.fn_PasswordMatches(@ExistingPassword, @GivenPassword) = 0
                    SET @Outcome = 4;
                ELSE IF EXISTS (SELECT 1 FROM Donor.fn_UserMembership(@ExistingUserId, @Today) AS m WHERE m.OrgId = @OrgId AND m.IsDMSAccess = 1)
                    SET @Outcome = 3;
                ELSE IF EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.UserId = @ExistingUserId AND u.OrgId = @OrgId)
                     OR EXISTS (SELECT 1 FROM Donor.Ref_DonorDetails AS r WHERE r.DonorId = @ExistingUserId AND r.OrgId = @OrgId)
                    SET @Outcome = 7;
                ELSE
                BEGIN
                    INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                        Issubscribed, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId)
                    VALUES (@ExistingUserId, @OrgId, 0, GETDATE(), 0, @ExistingUserId, 0, 1, 1, 3, 1, 0, 0);

                    SET @Outcome = 2;
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome;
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
