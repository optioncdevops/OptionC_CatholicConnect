-- Family e-mail rule of the Head of Family's update (owner decision 2026-12-10, after the security review of script 860): the Family Profile update refuses an
-- e-mail that is the sign-in e-mail of another user, and answers the same result (-5) as an e-mail of another family; the API answers one neutral message for
-- both, so the head can neither learn whether an address is used elsewhere nor set a staff member's or an outsider's sign-in e-mail on the family (the Job
-- Portal sign-in sync of script 702 matches Family.Email). The caller's own sign-in e-mail stays allowed.
--
-- Parish.usp_FamilyProfile_Update  re-created from 860: -5 also when @Email is the dbo.UserDetails.Email of a live user other than @UserId. Everything else unchanged
--                        (1 done, 0 no member, -1 flag off, -2 not the head, -3 state not in its country, -4 state required, -5 e-mail not allowed).
-- Depends on: 860.
-- Order rule: do not run 860 after this script without running this script again (it re-creates the procedure).
-- Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: none new; the sign-in lookup uses UX_UserDetails_Email (filtered IsDeleted = 0), the family lookup the one of 860.

SET NOCOUNT ON;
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

    -- One neutral answer (-5) for an e-mail of another family (any parish) and for the sign-in e-mail of another user: the head cannot learn which rule refused
    -- it, and cannot plant a staff member's or an outsider's sign-in e-mail on the family (the Job Portal sign-in sync of script 702 matches Family.Email).
    -- The caller's own sign-in e-mail stays allowed.
    IF EXISTS (SELECT 1 FROM Parish.Family WHERE Email = @Email AND IsDeleted = 0 AND Id <> @FamilyId)
       OR EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = @Email AND IsDeleted = 0 AND Id <> @UserId)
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
