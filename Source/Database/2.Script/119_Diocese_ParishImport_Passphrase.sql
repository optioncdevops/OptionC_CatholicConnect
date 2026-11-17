-- Re-creates Diocese.usp_ParishImport_Manage, which opened PasswordKey itself, so it encrypts the administrators' passwords with
-- dbo.fn_PasswordEncrypt (the key kept inside the function, script 042 rewritten and script 117, owner request 2026-11-17). The only
-- change in the body: the OPEN / CLOSE SYMMETRIC KEY lines (also the one in CATCH) are gone, ENCRYPTBYKEY(KEY_GUID(N'PasswordKey'), x) is
-- now dbo.fn_PasswordEncrypt(x), and the THROW 50042 text names the function. Everything else is the text of
-- 079_Diocese_ParishImport.sql. ActionIds, indexes and plan check: unchanged, as in that script.
-- Depends on: 042 / 117 (dbo.fn_PasswordEncrypt), 079. Safe to run more than once. Run with sqlcmd -C -I -b, right after 117.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_ParishImport_Manage
    @ActionId  int,
    @DioceseId int,
    @Rows      nvarchar(max) = NULL,
    @CreatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AdminRoleId int = 1, @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12, @ParishCodeKind tinyint = 2;

    IF @ActionId NOT IN (1, 2)
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @IsAutoCode bit = 0, @Prefix nvarchar(15);
    SELECT @IsAutoCode = IsAutoCode, @Prefix = ParishPrefix FROM Diocese.DioceseSetting WHERE DioceseId = @DioceseId;

    DECLARE @Import TABLE
    (
        RowNumber      int           NOT NULL PRIMARY KEY,
        Code           nvarchar(20)  NULL,
        FinalCode      nvarchar(20)  NULL,
        Name           nvarchar(250) NOT NULL,
        Patron         nvarchar(250) NOT NULL,
        VicariateId    int           NULL,
        PastorId       int           NULL,
        EstablishedOn  date          NOT NULL,
        AddressLine1   nvarchar(255) NOT NULL,
        AddressLine2   nvarchar(255) NULL,
        City           nvarchar(100) NOT NULL,
        StateId        int           NOT NULL,
        CountryId      int           NOT NULL,
        ZipCode        nvarchar(10)  NOT NULL,
        Mobile         nvarchar(20)  NOT NULL,
        Email          nvarchar(255) NOT NULL,
        AdminFirstName nvarchar(100) NOT NULL,
        AdminLastName  nvarchar(100) NOT NULL,
        AdminEmail     nvarchar(255) NOT NULL,
        AdminPassword  nvarchar(40)  NOT NULL
    );

    INSERT INTO @Import (RowNumber, Code, Name, Patron, VicariateId, PastorId, EstablishedOn, AddressLine1, AddressLine2, City, StateId, CountryId, ZipCode, Mobile, Email,
                         AdminFirstName, AdminLastName, AdminEmail, AdminPassword)
    SELECT r.RowNumber,
           CASE WHEN @IsAutoCode = 1 THEN NULL ELSE NULLIF(LTRIM(RTRIM(r.Code)), N'') END,
           r.Name, r.Patron, r.VicariateId, r.PastorId, r.EstablishedOn, r.AddressLine1, r.AddressLine2, r.City, r.StateId, r.CountryId, r.ZipCode, r.Mobile, r.Email,
           r.AdminFirstName, r.AdminLastName, r.AdminEmail, r.AdminPassword
    FROM OPENJSON(@Rows)
         WITH (RowNumber int '$.RowNumber', Code nvarchar(20) '$.Code', Name nvarchar(250) '$.Name', Patron nvarchar(250) '$.Patron', VicariateId int '$.VicariateId',
               PastorId int '$.PastorId', EstablishedOn date '$.EstablishedOn', AddressLine1 nvarchar(255) '$.AddressLine1', AddressLine2 nvarchar(255) '$.AddressLine2',
               City nvarchar(100) '$.City', StateId int '$.StateId', CountryId int '$.CountryId', ZipCode nvarchar(10) '$.ZipCode', Mobile nvarchar(20) '$.Mobile',
               Email nvarchar(255) '$.Email', AdminFirstName nvarchar(100) '$.AdminFirstName', AdminLastName nvarchar(100) '$.AdminLastName',
               AdminEmail nvarchar(255) '$.AdminEmail', AdminPassword nvarchar(40) '$.AdminPassword') AS r;

    DECLARE @Errors TABLE (RowNumber int NOT NULL, ErrorCode int NOT NULL);

    -- The pastor must be an active pastor of this diocese who has no parish and is not chosen by an earlier row (the same rule as Diocese.usp_Parish_Manage, ActionId 1).
    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -2
    FROM @Import AS i
    WHERE i.PastorId IS NOT NULL
      AND (NOT EXISTS (SELECT 1
                       FROM dbo.UserDetails AS u
                       WHERE u.Id = i.PastorId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                         AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId)))
           OR EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.PastorId = i.PastorId AND p.IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = i.PastorId)
           OR EXISTS (SELECT 1 FROM @Import AS o WHERE o.PastorId = i.PastorId AND o.RowNumber < i.RowNumber));

    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -5
    FROM @Import AS i
    WHERE i.VicariateId IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM dbo.Vicariate AS v WHERE v.Id = i.VicariateId AND v.DioceseId = @DioceseId AND v.IsDeleted = 0);

    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -6
    FROM @Import AS i
    WHERE NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.Id = i.StateId AND s.CountryId = i.CountryId);

    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -96
    FROM @Import AS i
    WHERE EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Email = i.AdminEmail AND u.IsDeleted = 0)
       OR EXISTS (SELECT 1 FROM @Import AS o WHERE o.AdminEmail = i.AdminEmail AND o.RowNumber < i.RowNumber);

    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -97
    FROM @Import AS i
    WHERE EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Email = i.Email AND p.IsDeleted = 0)
       OR EXISTS (SELECT 1 FROM @Import AS o WHERE o.Email = i.Email AND o.RowNumber < i.RowNumber);

    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -99
    FROM @Import AS i
    WHERE i.Code IS NOT NULL
      AND (EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.DioceseId = @DioceseId AND p.Code = i.Code AND p.IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM @Import AS o WHERE o.Code = i.Code AND o.RowNumber < i.RowNumber));

    IF @ActionId = 1 OR EXISTS (SELECT 1 FROM @Errors)
    BEGIN
        SELECT RowNumber, ErrorCode FROM @Errors ORDER BY RowNumber, ErrorCode;
        IF @ActionId = 2
            SELECT 0 AS ImportedRows;
        RETURN;
    END

    -- Commit: every row or none.
    DECLARE @Count int = (SELECT COUNT(*) FROM @Import), @FirstNumber int;

    IF @Count = 0
    BEGIN
        SELECT RowNumber, ErrorCode FROM @Errors;
        SELECT 0 AS ImportedRows;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @IsAutoCode = 1
        BEGIN
            UPDATE Diocese.CodeCounter WITH (UPDLOCK, HOLDLOCK)
            SET @FirstNumber = LastNumber + 1, LastNumber = LastNumber + @Count
            WHERE DioceseId = @DioceseId AND CodeKind = @ParishCodeKind;

            IF @@ROWCOUNT = 0
            BEGIN
                SET @FirstNumber = 1;
                INSERT INTO Diocese.CodeCounter (DioceseId, CodeKind, LastNumber) VALUES (@DioceseId, @ParishCodeKind, @Count);
            END

            UPDATE i
            SET FinalCode = ISNULL(@Prefix, N'') + CAST(@FirstNumber + n.Position - 1 AS nvarchar(10))
            FROM @Import AS i
            INNER JOIN (SELECT RowNumber, ROW_NUMBER() OVER (ORDER BY RowNumber) AS Position FROM @Import) AS n ON n.RowNumber = i.RowNumber;
        END
        ELSE
            UPDATE @Import SET FinalCode = Code;

        INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, VicariateId, PastorId, StartedOn, EstablishedOn, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                                Mobile, Email, CreatedBy)
        SELECT @DioceseId, i.FinalCode, i.Name, i.Patron, i.VicariateId, i.PastorId, i.EstablishedOn, i.EstablishedOn, i.AddressLine1, i.AddressLine2, i.City, i.StateId, i.ZipCode,
               i.CountryId, i.Mobile, i.Email, @CreatedBy
        FROM @Import AS i
        ORDER BY i.RowNumber;

        -- The administrator accounts: the password is encrypted with dbo.fn_PasswordEncrypt (script 042), the function dbo.usp_Password_Encrypt uses.

        INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, Gender, PrimaryRoleId, HasDiocesePortalAccess, CreatedBy)
        SELECT @DioceseId, p.Id, i.AdminEmail, dbo.fn_PasswordEncrypt(i.AdminPassword), i.AdminFirstName, i.AdminLastName, NULL, @AdminRoleId, 0, @CreatedBy
        FROM @Import AS i
        INNER JOIN dbo.Parish AS p ON p.DioceseId = @DioceseId AND p.Code = i.FinalCode AND p.IsDeleted = 0
        ORDER BY i.RowNumber;

        UPDATE p
        SET AdminUserId = u.Id
        FROM @Import AS i
        INNER JOIN dbo.Parish AS p ON p.DioceseId = @DioceseId AND p.Code = i.FinalCode AND p.IsDeleted = 0
        INNER JOIN dbo.UserDetails AS u ON u.Email = i.AdminEmail AND u.IsDeleted = 0;

        UPDATE u
        SET ParishId = p.Id, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME()
        FROM @Import AS i
        INNER JOIN dbo.Parish AS p ON p.DioceseId = @DioceseId AND p.Code = i.FinalCode AND p.IsDeleted = 0
        INNER JOIN dbo.UserDetails AS u ON u.Id = i.PastorId
        WHERE i.PastorId IS NOT NULL;

        -- A key that could not encrypt would have saved a NULL password: refuse the whole file (the same guard as dbo.usp_Password_Encrypt).
        IF EXISTS (SELECT 1 FROM dbo.UserDetails AS u INNER JOIN @Import AS i ON i.AdminEmail = u.Email WHERE u.IsDeleted = 0 AND u.PasswordEncrypted IS NULL)
            THROW 50042, 'The password could not be encrypted: check dbo.fn_PasswordEncrypt (042_dbo_PasswordEncryption.sql).', 1;

        COMMIT TRANSACTION;
        SELECT CAST(NULL AS int) AS RowNumber, CAST(NULL AS int) AS ErrorCode WHERE 1 = 0;
        SELECT @Count AS ImportedRows;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        -- A unique index refused a row that appeared after the check (a parallel writer): report it and save nothing.
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT 0 AS RowNumber, -99 AS ErrorCode;
            SELECT 0 AS ImportedRows;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO
