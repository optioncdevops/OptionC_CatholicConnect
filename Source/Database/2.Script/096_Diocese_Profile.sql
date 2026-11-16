-- Diocese.usp_Profile_Manage: the My Profile page of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md row 5.7, phase 7, decision D17): the contact details and the photo of
-- the signed-in user. Replaces the legacy [dbo].[GetUserProfile] and [dbo].[UpdateUserProfile] (any user id readable and writable with a token, the photo under the client's file name in
-- the public wwwroot, constant donation / event / award figures). No new table: the contact data of a diocese user already lives in Diocese.Person (script 082: one row per person, the
-- account stays in dbo.UserDetails), so a second contact table is not created. An account that has no Person row yet (for example the diocese administrator) gets a minimal row the first
-- time it saves its contact details or its photo (UserId, DioceseId, the saved columns); a user that has a row (a pastor, a staff member) gets an UPDATE of the contact columns only
-- (Mobile, the address, MailingSameAsAddress and the mailing address, PhotoFileName): every other column of the Person row (names, birth date, contact e-mail, sacraments ...) is untouched.
-- Diocese.Person: Mobile; the address (the primary one: AddressLine1 and 2, City, StateId, ZipCode, CountryId); MailingSameAsAddress (1 = the mailing address is the address, the mailing
-- columns are then NULL); the mailing address (MailingAddressLine1 and 2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId); PhotoFileName (a server-chosen name, never a path).
-- Diocese.usp_Profile_Manage: @ActionId, in ascending order with no gaps; @UserId is always the signed-in user and @DioceseId the user's diocese, both from the token:
--   1 = get (DefaultNumber.One)        one row (no row when the user does not exist, is deleted or is of another diocese): the account (dbo.UserDetails: names, e-mail), the role name, the
--                                      diocese name, the Person contact columns (NULL when there is no Person row) with the country and state names, HasPhoto
--   2 = save contact (Two)             one row: Result 1 done, 0 the user does not exist, -3 address country invalid, -4 address state not in the country, -5 address state required,
--                                      -6 mailing country invalid, -7 mailing state not in the country, -8 mailing state required (-6 to -8 only when MailingSameAsAddress = 0); upsert in one transaction
--   3 = set photo (Three)              one row: Result 1 done / 0 the user does not exist, PreviousPhotoFileName (the file the API removes); upsert in one transaction
--   4 = photo file name (Four)         one row (no row when the user does not exist): PhotoFileName (NULL when none) and RoleId (the primary role: the API stores the photo in the folder of the
--                                      pastor pages for the pastor roles 4, 6, 11 and 12 and in the folder of the staff page for every other account, so the same photo shows on the pastor or the staff form)
--   5 = options (Five)                 result 1: the active countries with HasStates; result 2: the active states with their country (bounded, returned whole)
--   6 = remove photo (Six)             one row: Result 1 done / 0 no photo or no such user, PreviousPhotoFileName
-- Depends on: 005_dbo_UserDetails.sql, 002_dbo_Reference.sql, 082_Diocese_Person.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: PK_UserDetails and PK_Person (every action is one row by primary key), PK_Role, PK_Diocese, PK_Country and PK_State (the names by key).
-- Plan check: not needed (no list, every action reads or updates one row by primary key); the options read two bounded lookup tables (see TEST.md, case DB-4).

CREATE OR ALTER PROCEDURE Diocese.usp_Profile_Manage
    @ActionId             int,
    @DioceseId            int,
    @UserId               int,
    @Mobile               nvarchar(20)  = NULL,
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
    @FileName             nvarchar(260) = NULL,
    @UpdatedBy            int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Previous nvarchar(260);

    IF @ActionId = 1        -- get
    BEGIN
        SELECT u.Id AS UserId, u.FirstName, u.LastName, u.Email, r.Name AS RoleName, d.Name AS DioceseName,
               pe.Mobile,
               pe.AddressLine1, pe.AddressLine2, pe.City, pe.StateId, s.Name AS StateName, pe.ZipCode, pe.CountryId, c.Name AS CountryName,
               ISNULL(pe.MailingSameAsAddress, CAST(1 AS bit)) AS MailingSameAsAddress,
               pe.MailingAddressLine1, pe.MailingAddressLine2, pe.MailingCity, pe.MailingStateId, ms.Name AS MailingStateName, pe.MailingZipCode, pe.MailingCountryId, mc.Name AS MailingCountryName,
               CAST(CASE WHEN pe.PhotoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasPhoto
        FROM dbo.UserDetails AS u
             INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
             INNER JOIN dbo.Diocese AS d ON d.Id = u.DioceseId
             LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
             LEFT JOIN dbo.State AS s ON s.Id = pe.StateId
             LEFT JOIN dbo.Country AS c ON c.Id = pe.CountryId
             LEFT JOIN dbo.State AS ms ON ms.Id = pe.MailingStateId
             LEFT JOIN dbo.Country AS mc ON mc.Id = pe.MailingCountryId
        WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.DioceseId = @DioceseId;
    END
    ELSE IF @ActionId = 2   -- save the contact details
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @UserId AND IsDeleted = 0 AND DioceseId = @DioceseId)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        -- The address: a known country; a state of that country; a state when the country has states.
        IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF ISNULL(@MailingSameAsAddress, 1) = 0
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @MailingCountryId AND IsActive = 1)
            BEGIN
                SELECT -6 AS Result;
                RETURN;
            END

            IF @MailingStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @MailingStateId AND CountryId = @MailingCountryId AND IsActive = 1)
            BEGIN
                SELECT -7 AS Result;
                RETURN;
            END

            IF @MailingStateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @MailingCountryId AND IsActive = 1)
            BEGIN
                SELECT -8 AS Result;
                RETURN;
            END
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE pe
            SET Mobile = @Mobile, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId,
                MailingSameAsAddress = ISNULL(@MailingSameAsAddress, 1),
                MailingAddressLine1 = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine1 END,
                MailingAddressLine2 = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine2 END,
                MailingCity = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCity END,
                MailingStateId = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingStateId END,
                MailingZipCode = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingZipCode END,
                MailingCountryId = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCountryId END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            FROM Diocese.Person AS pe WITH (UPDLOCK, HOLDLOCK)
            WHERE pe.UserId = @UserId;

            IF @@ROWCOUNT = 0
                INSERT INTO Diocese.Person (UserId, DioceseId, Mobile, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, MailingSameAsAddress,
                                            MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId, CreatedBy)
                VALUES (@UserId, @DioceseId, @Mobile, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, ISNULL(@MailingSameAsAddress, 1),
                        CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine1 END, CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine2 END,
                        CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCity END, CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingStateId END,
                        CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingZipCode END, CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCountryId END, @UpdatedBy);

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- set the photo
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @UserId AND IsDeleted = 0 AND DioceseId = @DioceseId)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS PreviousPhotoFileName;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE pe
            SET @Previous = pe.PhotoFileName, pe.PhotoFileName = @FileName, pe.UpdatedBy = @UpdatedBy, pe.UpdatedAt = SYSUTCDATETIME()
            FROM Diocese.Person AS pe WITH (UPDLOCK, HOLDLOCK)
            WHERE pe.UserId = @UserId;

            IF @@ROWCOUNT = 0
                INSERT INTO Diocese.Person (UserId, DioceseId, PhotoFileName, CreatedBy) VALUES (@UserId, @DioceseId, @FileName, @UpdatedBy);

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS PreviousPhotoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- the photo file name and the primary role
    BEGIN
        SELECT pe.PhotoFileName, u.PrimaryRoleId AS RoleId
        FROM dbo.UserDetails AS u
             LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
        WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.DioceseId = @DioceseId;
    END
    ELSE IF @ActionId = 5   -- the country and state options
    BEGIN
        SELECT c.Id AS CountryId, c.Name AS CountryName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName
        FROM dbo.State AS s
        WHERE s.IsActive = 1
        ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 6   -- remove the photo
    BEGIN
        UPDATE pe
        SET @Previous = pe.PhotoFileName, pe.PhotoFileName = NULL, pe.UpdatedBy = @UpdatedBy, pe.UpdatedAt = SYSUTCDATETIME()
        FROM Diocese.Person AS pe
             INNER JOIN dbo.UserDetails AS u ON u.Id = pe.UserId AND u.IsDeleted = 0 AND u.DioceseId = @DioceseId
        WHERE pe.UserId = @UserId AND pe.PhotoFileName IS NOT NULL;

        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result, @Previous AS PreviousPhotoFileName;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
