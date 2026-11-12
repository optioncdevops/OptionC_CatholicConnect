-- Diocese Details screen (Doc/Migration/DiocesePortal/MAPPING.md row 2.1): read and update the signed-in user's own diocese and the
-- lists of the form. Replaces the legacy [Diocese].[GetDiocesesDetailsById], [Diocese].[GetDioceseSupportData] and [dbo].[UpdateDiocese].
-- A profile is one record (read and update only), so the feature has purpose procedures instead of a usp_Diocese_Manage with ActionId.
-- Fixed against the legacy: Category and IsClosed are no longer reset by a save, the code is not changed by the screen, the people chosen
-- must belong to the diocese with the expected role, the state must belong to the country, and the EDV organisation flags are not touched.
-- Role ids used (dbo.Role seed, 004_dbo_Role.sql): 4 Bishop (bishop, administrator), 6 Pastor (bishop's secretary, vicar general).
-- Depends on: 005_dbo_UserDetails.sql. Safe to run more than once. Run against the CatholicConnect database.
-- Indexes: PK_Diocese, IX_UserDetails_DioceseId_PrimaryRoleId, IX_UserRole_RoleId, IX_State_CountryId; lists are small and bounded.

-- Diocese.usp_Diocese_GetProfile: the diocese row (no row when it does not exist or is deleted).
CREATE OR ALTER PROCEDURE Diocese.usp_Diocese_GetProfile
    @DioceseId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT d.Id, d.Code, d.Name, d.Motto, d.BishopId, d.BishopSecretaryId, d.VicarGeneralId, d.AdministratorId, d.StartedOn, d.EstablishedOn,
           d.AddressLine1, d.AddressLine2, d.City, d.StateId, d.ZipCode, d.CountryId, d.Email, d.Mobile, d.Phone, d.Fax, d.Website,
           d.History, d.Notes
    FROM dbo.Diocese AS d
    WHERE d.Id = @DioceseId AND d.IsDeleted = 0;
END
GO

-- Diocese.usp_Diocese_GetOptions: the lists of the form, four result sets: bishops (role 4), priests (role 6) of the diocese who are
-- active, then countries and states. Whole lists (reference data and a few people per diocese), no paging.
CREATE OR ALTER PROCEDURE Diocese.usp_Diocese_GetOptions
    @DioceseId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @BishopRoleId int = 4, @PastorRoleId int = 6;

    SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name
    FROM dbo.UserDetails AS u
    WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
      AND (u.PrimaryRoleId = @BishopRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @BishopRoleId))
    ORDER BY Name, u.Id;

    SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name
    FROM dbo.UserDetails AS u
    WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
      AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId))
    ORDER BY Name, u.Id;

    SELECT c.Id, c.Name FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Name, c.Id;

    SELECT s.Id, s.CountryId, s.Name FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
END
GO

-- Diocese.usp_Diocese_UpdateProfile: updates the editable columns of the diocese. Result: 1 updated, 0 no such diocese,
-- -2 a chosen person is not an active member of the diocese with the expected role (a person already on the record stays allowed),
-- -3 the state does not belong to the country.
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

    UPDATE dbo.Diocese
    SET Name = @Name, Motto = @Motto, BishopId = @BishopId, BishopSecretaryId = @BishopSecretaryId, VicarGeneralId = @VicarGeneralId,
        AdministratorId = @AdministratorId, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1,
        AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Email = @Email,
        Mobile = @Mobile, Phone = @Phone, Fax = @Fax, Website = @Website, History = @History, Notes = @Notes,
        UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
    WHERE Id = @DioceseId AND IsDeleted = 0;

    SELECT 1 AS Result;
END
GO
