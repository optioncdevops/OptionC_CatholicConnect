-- Diocese.usp_Diocese_UpdateProfile version 2: the name of the diocese is checked (Doc/Migration/ParishAcutis, phase 4, regression found by phase 3).
-- Script 028 made dbo.Diocese.Name unique among the dioceses that are not deleted (UX_Diocese_Name) for the Acutis diocese form. Version 1 of this procedure
-- (script 010) did not look at the name, so a name that another diocese already holds, typed on the Diocese portal's Diocese Details screen, failed at the index
-- and the service answered HTTP 500. Version 2 answers -4 (a typed conflict, HTTP 409 with a catalog message in the service) in two ways: the check runs inside the
-- transaction under a range lock (UPDLOCK, HOLDLOCK), and error 2601 or 2627 raised by UX_Diocese_Name (a concurrent save that got in first) is mapped to the same code.
-- Same parameters and the same result codes as version 1: 1 updated, 0 no such diocese, -2 a chosen person is not an active member of the diocese with the expected
-- role, -3 the state does not belong to the country; new: -4 another diocese that is not deleted has this name (compared with the collation of the column, so the
-- letter case does not matter).
-- Depends on: 010_Diocese_DioceseProfile.sql, 028_dbo_Diocese_AdminUser.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_Diocese_Name (the check and the guard), PK_Diocese.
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
            Mobile = @Mobile, Phone = @Phone, Fax = @Fax, Website = @Website, History = @History, Notes = @Notes,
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
