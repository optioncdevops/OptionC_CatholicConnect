-- Diocese Details, the motto grows from 50 to 255 characters (owner request 2026-12-22; the form shows it as a textarea again).
-- dbo.Diocese.Motto nvarchar(50) -> nvarchar(255), still NULL; no value is rewritten. Diocese.usp_Diocese_UpdateProfile version 5 (version 4: script 944) takes @Motto as nvarchar(255);
-- every other parameter and result is the text of version 4 (the leadership history of script 944 included).
-- NOT changed: ParishAcutis.usp_Diocese_Manage (the Acutis diocese form) still declares @Motto nvarchar(50) and its API validator still allows 50 characters, so that form refuses to save a
-- diocese whose motto is longer than 50 characters until the motto is shortened there; it never truncates a stored motto silently (the API validator answers 400 first).
-- Depends on: 003_dbo_Diocese.sql, 944_Diocese_DioceseLeadership.sql. Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
-- Indexes: none (a wider column, not indexed).

IF COL_LENGTH(N'dbo.Diocese', N'Motto') <> 510
    ALTER TABLE dbo.Diocese ALTER COLUMN Motto nvarchar(255) NULL;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Diocese_UpdateProfile
    @DioceseId         int,
    @Name              nvarchar(250),
    @Motto             nvarchar(255) = NULL,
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
    @BishopJoinedOn    date          = NULL,
    @BishopSecretaryJoinedOn date    = NULL,
    @VicarGeneralJoinedOn date       = NULL,
    @AdministratorJoinedOn date      = NULL,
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

        -- The leadership history follows the four offices: a changed holder ends the previous row and starts a new one (script 944).
        DECLARE @Changed bit, @Recorded int;

        SET @Changed = CASE WHEN ISNULL(@BishopId, 0) <> ISNULL(@CurrentBishopId, 0) THEN 1 ELSE 0 END;
        EXEC Diocese.usp_DioceseLeadership_Record @DioceseId = @DioceseId, @RoleKind = 1, @PersonId = @BishopId, @Changed = @Changed, @JoinedOn = @BishopJoinedOn, @ByUserId = @UpdatedBy, @Result = @Recorded OUTPUT;
        IF @Recorded <> 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -5 AS Result;
            RETURN;
        END

        SET @Changed = CASE WHEN ISNULL(@BishopSecretaryId, 0) <> ISNULL(@CurrentSecretaryId, 0) THEN 1 ELSE 0 END;
        EXEC Diocese.usp_DioceseLeadership_Record @DioceseId = @DioceseId, @RoleKind = 2, @PersonId = @BishopSecretaryId, @Changed = @Changed, @JoinedOn = @BishopSecretaryJoinedOn, @ByUserId = @UpdatedBy, @Result = @Recorded OUTPUT;
        IF @Recorded <> 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -5 AS Result;
            RETURN;
        END

        SET @Changed = CASE WHEN ISNULL(@VicarGeneralId, 0) <> ISNULL(@CurrentVicarGeneralId, 0) THEN 1 ELSE 0 END;
        EXEC Diocese.usp_DioceseLeadership_Record @DioceseId = @DioceseId, @RoleKind = 3, @PersonId = @VicarGeneralId, @Changed = @Changed, @JoinedOn = @VicarGeneralJoinedOn, @ByUserId = @UpdatedBy, @Result = @Recorded OUTPUT;
        IF @Recorded <> 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -5 AS Result;
            RETURN;
        END

        SET @Changed = CASE WHEN ISNULL(@AdministratorId, 0) <> ISNULL(@CurrentAdministratorId, 0) THEN 1 ELSE 0 END;
        EXEC Diocese.usp_DioceseLeadership_Record @DioceseId = @DioceseId, @RoleKind = 4, @PersonId = @AdministratorId, @Changed = @Changed, @JoinedOn = @AdministratorJoinedOn, @ByUserId = @UpdatedBy, @Result = @Recorded OUTPUT;
        IF @Recorded <> 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -5 AS Result;
            RETURN;
        END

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

