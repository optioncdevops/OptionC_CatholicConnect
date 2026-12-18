-- Diocese Details: the landline gets its own country calling code (US landline with country code support).
-- dbo.Diocese.Phone stays the landline number; the service now saves it as national digits only ("2025550123", no brackets, dashes or country code) and the
-- code goes into the new column LandlineCountryCode ("+1", "+91"). The column is NULL for every record saved before this script: such a record keeps working
-- (Phone is shown as it was saved, and the API validates a number without a code by the legacy rule: at least 10 digits). No existing value is rewritten.
-- Diocese.usp_Diocese_GetProfile version 2 returns the new column. Diocese.usp_Diocese_UpdateProfile version 3 (version 2: script 035) takes
-- @LandlineCountryCode (default NULL, so a caller that does not send it clears the code) and saves it; every other parameter and the result codes
-- 1 updated, 0 no such diocese, -2 person, -3 state outside the country, -4 name conflict are unchanged.
-- ParishAcutis.usp_Diocese_Manage (the Acutis diocese form) is not changed: it keeps writing Phone and leaves LandlineCountryCode as it is.
-- Depends on: 003_dbo_Diocese.sql, 010_Diocese_DioceseProfile.sql, 035_Diocese_DioceseProfile_NameConflict.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: none added (a column of the profile row, read and written by primary key).
IF COL_LENGTH(N'dbo.Diocese', N'LandlineCountryCode') IS NULL
    ALTER TABLE dbo.Diocese ADD LandlineCountryCode nvarchar(5) NULL;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Diocese_GetProfile
    @DioceseId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT d.Id, d.Code, d.Name, d.Motto, d.BishopId, d.BishopSecretaryId, d.VicarGeneralId, d.AdministratorId, d.StartedOn, d.EstablishedOn,
           d.AddressLine1, d.AddressLine2, d.City, d.StateId, d.ZipCode, d.CountryId, d.Email, d.Mobile, d.LandlineCountryCode, d.Phone, d.Fax, d.Website,
           d.History, d.Notes
    FROM dbo.Diocese AS d
    WHERE d.Id = @DioceseId AND d.IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Diocese_UpdateProfile
    @DioceseId         int,
    @Name              nvarchar(250),
    @Motto             nvarchar(50)  = NULL,
    @BishopId          int           = NULL,
    @BishopSecretaryId int           = NULL,
    @VicarGeneralId    int           = NULL,
    @AdministratorId   int           = NULL,
    @StartedOn         date,
    @EstablishedOn     date,
    @AddressLine1      nvarchar(255),
    @AddressLine2      nvarchar(255) = NULL,
    @City              nvarchar(50),
    @StateId           int,
    @ZipCode           nvarchar(10),
    @CountryId         int,
    @Email             nvarchar(255),
    @Mobile            nvarchar(20),
    @LandlineCountryCode nvarchar(5) = NULL,
    @Phone             nvarchar(20)  = NULL,
    @Fax               nvarchar(15)  = NULL,
    @Website           nvarchar(255) = NULL,
    @History           nvarchar(max) = NULL,
    @Notes             nvarchar(max) = NULL,
    @UpdatedBy         int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @BishopRoleId int = 4, @PastorRoleId int = 6;
    DECLARE @CurrentBishopId int, @CurrentSecretaryId int, @CurrentVicarGeneralId int, @CurrentAdministratorId int;

    SELECT @CurrentBishopId = BishopId, @CurrentSecretaryId = BishopSecretaryId, @CurrentVicarGeneralId = VicarGeneralId, @CurrentAdministratorId = AdministratorId
    FROM dbo.Diocese
    WHERE Id = @DioceseId AND IsDeleted = 0;

    IF @@ROWCOUNT = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    DECLARE @Person TABLE (PersonId int NOT NULL, RoleId int NOT NULL);
    INSERT INTO @Person (PersonId, RoleId)
    SELECT p.PersonId, p.RoleId
    FROM (VALUES (@BishopId, @CurrentBishopId, @BishopRoleId),
                 (@AdministratorId, @CurrentAdministratorId, @BishopRoleId),
                 (@BishopSecretaryId, @CurrentSecretaryId, @PastorRoleId),
                 (@VicarGeneralId, @CurrentVicarGeneralId, @PastorRoleId)) AS p (PersonId, CurrentId, RoleId)
    WHERE p.PersonId IS NOT NULL AND (p.CurrentId IS NULL OR p.PersonId <> p.CurrentId);

    IF EXISTS (SELECT 1
               FROM @Person AS p
               WHERE NOT EXISTS (SELECT 1
                                 FROM dbo.UserDetails AS u
                                 WHERE u.Id = p.PersonId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                   AND (u.PrimaryRoleId = p.RoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = p.RoleId))))
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.Id = @StateId AND s.CountryId = @CountryId)
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF EXISTS (SELECT 1 FROM dbo.Diocese WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND IsDeleted = 0 AND Id <> @DioceseId)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE dbo.Diocese
        SET Name = @Name, Motto = @Motto, BishopId = @BishopId, BishopSecretaryId = @BishopSecretaryId, VicarGeneralId = @VicarGeneralId,
            AdministratorId = @AdministratorId, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1,
            AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Email = @Email,
            Mobile = @Mobile, LandlineCountryCode = @LandlineCountryCode, Phone = @Phone, Fax = @Fax, Website = @Website, History = @History, Notes = @Notes,
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @DioceseId AND IsDeleted = 0;

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Diocese_Name%'
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO
