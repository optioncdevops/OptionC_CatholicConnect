-- The Import Staff page of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md row 3.9, phase 4): checks and saves the staff of an Excel file that the API has already read
-- and validated for shape, managed by Diocese.usp_StaffImport_Manage. Replaces the legacy staging table Diocese.DataImport_User, the procedures [Diocese].[DataImport_User*] and the
-- ACE OLEDB + SqlBulkCopy path: no staging table, no file kept, the rows travel as one JSON array. Fixed against the legacy: the file carries no password (the legacy showed clear-text
-- passwords in two grids and kept them in a staging table and a public upload; here the administrator chooses ONE default password on the Save step, passed as @DefaultPassword and
-- encrypted in SQL Server with dbo.usp_Password_Encrypt, never part of the rows), error rows can never be imported (the legacy imported them when the client skipped the check), the
-- automatic mode no longer wipes the duplicate-e-mail errors, state and country are checked together, an unknown state or country is an error instead of a silently dropped row, the
-- staff get their dbo.UserRole row and their Diocese.Person profile, and the answer states the real outcome. Each row saves what one add of Diocese.usp_Staff_Manage (script 086,
-- ActionId 1) saves: the account (HasDiocesePortalAccess = 1, ParishId NULL), its role rows, the Diocese.Person profile and the Diocese.Staff record.
-- Diocese.usp_StaffImport_Manage: @ActionId, in ascending order with no gaps:
--   1 = check (DefaultNumber.One)    result set (RowNumber, ErrorCode) of every row that cannot be saved; nothing is changed
--   2 = commit (Two)                 re-checks every row (another user may have added an account or a staff member since the check); with any error the first result set lists them
--                                    and nothing is saved, otherwise all rows are inserted in one transaction (automatic codes reserve one block of numbers from Diocese.CodeCounter,
--                                    CodeKind 4, in row order); the second result set is the number of rows saved (ImportedRows). @DefaultPassword is required (error 50004 when empty).
-- ErrorCode: -5 the parish is not a live main parish of the diocese, or the mission parish is not a live mission parish of the chosen parish, -6 the role is not offered to staff (the staff
-- role 7 and the roles this diocese added itself), -7 the state does not belong to the country, -97 the contact e-mail is used by a live person of the diocese (or by two rows), -98 the code
-- is used by a live staff member of the diocese (typed codes only; or by two rows; also RowNumber 0 when two writers raced for the same code and the transaction was rolled back), -99 the login
-- e-mail is used by a live account (or by two rows). The login e-mail is compared with the live accounts (IsDeleted = 0) of all dioceses (the unique index is global), the contact e-mail
-- and the code with the live rows of the diocese.
-- @Rows is a JSON array of { RowNumber, Code, FirstName, LastName, Gender, Mobile, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, LoginEmail, RoleId, BirthDate,
-- ContactEmail, BloodGroupId, ParishId, MissionParishId }. The diocese is always @DioceseId (the signed-in user's, from the token); the code format (Diocese.DioceseSetting.IsAutoCode and
-- StaffPrefix) is read here, so a Code sent for an automatic diocese is ignored. Unknown ActionId throws 50001, an invalid @Rows throws 50003.
-- Depends on: 042_dbo_PasswordEncryption.sql, 082_Diocese_Person.sql, 086_Diocese_Staff.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_Staff_DioceseId_Code (the code check), UX_UserDetails_Email (the login check), UX_Person_ContactEmail (the contact check), IX_Role_DioceseId, PK_CodeCounter.
-- Plan check: not needed; at most 1,000 rows per call (enforced by the API) and every check is an index seek.

CREATE OR ALTER PROCEDURE Diocese.usp_StaffImport_Manage
    @ActionId        int,
    @DioceseId       int,
    @Rows            nvarchar(max) = NULL,
    @DefaultPassword nvarchar(40)  = NULL,
    @CreatedBy       int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @StaffRoleId int = 7, @DioceseRoleType tinyint = 1, @StaffCodeKind tinyint = 4;

    IF @ActionId NOT IN (1, 2)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @Rows IS NULL OR ISJSON(@Rows) = 0
        THROW 50003, 'A JSON parameter is not valid JSON.', 1;

    IF @ActionId = 2 AND NULLIF(@DefaultPassword, N'') IS NULL
        THROW 50004, 'A default password is required to import staff.', 1;

    DECLARE @IsAutoCode bit = 0, @Prefix nvarchar(15);
    SELECT @IsAutoCode = IsAutoCode, @Prefix = StaffPrefix FROM Diocese.DioceseSetting WHERE DioceseId = @DioceseId;

    DECLARE @Import TABLE
    (
        RowNumber      int           NOT NULL PRIMARY KEY,
        Code           nvarchar(15)  NULL,
        FinalCode      nvarchar(15)  NULL,
        FirstName      nvarchar(100) NOT NULL,
        LastName       nvarchar(100) NOT NULL,
        Gender         tinyint       NOT NULL,
        Mobile         nvarchar(20)  NOT NULL,
        AddressLine1   nvarchar(255) NOT NULL,
        AddressLine2   nvarchar(255) NULL,
        City           nvarchar(100) NOT NULL,
        StateId        int           NOT NULL,
        ZipCode        nvarchar(10)  NOT NULL,
        CountryId      int           NOT NULL,
        LoginEmail     nvarchar(255) NOT NULL,
        RoleId         int           NOT NULL,
        BirthDate      date          NULL,
        ContactEmail   nvarchar(255) NULL,
        BloodGroupId   int           NULL,
        ParishId       int           NULL,
        MissionParishId int          NULL
    );

    INSERT INTO @Import (RowNumber, Code, FirstName, LastName, Gender, Mobile, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, LoginEmail, RoleId, BirthDate,
                         ContactEmail, BloodGroupId, ParishId, MissionParishId)
    SELECT r.RowNumber,
           CASE WHEN @IsAutoCode = 1 THEN NULL ELSE NULLIF(LTRIM(RTRIM(r.Code)), N'') END,
           r.FirstName, r.LastName, r.Gender, r.Mobile, r.AddressLine1, r.AddressLine2, r.City, r.StateId, r.ZipCode, r.CountryId, r.LoginEmail, r.RoleId, r.BirthDate,
           NULLIF(LTRIM(RTRIM(r.ContactEmail)), N''), r.BloodGroupId, r.ParishId, r.MissionParishId
    FROM OPENJSON(@Rows)
         WITH (RowNumber int '$.RowNumber', Code nvarchar(15) '$.Code', FirstName nvarchar(100) '$.FirstName', LastName nvarchar(100) '$.LastName', Gender tinyint '$.Gender',
               Mobile nvarchar(20) '$.Mobile', AddressLine1 nvarchar(255) '$.AddressLine1', AddressLine2 nvarchar(255) '$.AddressLine2', City nvarchar(100) '$.City',
               StateId int '$.StateId', ZipCode nvarchar(10) '$.ZipCode', CountryId int '$.CountryId', LoginEmail nvarchar(255) '$.LoginEmail', RoleId int '$.RoleId',
               BirthDate date '$.BirthDate', ContactEmail nvarchar(255) '$.ContactEmail', BloodGroupId int '$.BloodGroupId', ParishId int '$.ParishId',
               MissionParishId int '$.MissionParishId') AS r;

    DECLARE @Errors TABLE (RowNumber int NOT NULL, ErrorCode int NOT NULL);

    -- The parish must be a live main parish of this diocese; the mission parish a live mission parish of the chosen parish (the same rule as Diocese.usp_Staff_Manage).
    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -5
    FROM @Import AS i
    WHERE (i.ParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = i.ParishId AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0))
       OR (i.MissionParishId IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS m WHERE m.Id = i.MissionParishId AND m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0
                                                              AND (i.ParishId IS NULL OR m.MainParishId = i.ParishId)));

    -- The role: the staff role or a role this diocese added.
    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -6
    FROM @Import AS i
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Role AS r WHERE r.Id = i.RoleId AND r.IsDeleted = 0 AND (r.Id = @StaffRoleId OR (r.DioceseId = @DioceseId AND r.RoleType = @DioceseRoleType)));

    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -7
    FROM @Import AS i
    WHERE NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.Id = i.StateId AND s.CountryId = i.CountryId);

    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -97
    FROM @Import AS i
    WHERE i.ContactEmail IS NOT NULL
      AND (EXISTS (SELECT 1 FROM Diocese.Person AS p WHERE p.DioceseId = @DioceseId AND p.ContactEmail = i.ContactEmail AND p.IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM @Import AS o WHERE o.ContactEmail = i.ContactEmail AND o.RowNumber < i.RowNumber));

    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -98
    FROM @Import AS i
    WHERE i.Code IS NOT NULL
      AND (EXISTS (SELECT 1 FROM Diocese.Staff AS s WHERE s.DioceseId = @DioceseId AND s.Code = i.Code AND s.IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM @Import AS o WHERE o.Code = i.Code AND o.RowNumber < i.RowNumber));

    INSERT INTO @Errors (RowNumber, ErrorCode)
    SELECT i.RowNumber, -99
    FROM @Import AS i
    WHERE EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Email = i.LoginEmail AND u.IsDeleted = 0)
       OR EXISTS (SELECT 1 FROM @Import AS o WHERE o.LoginEmail = i.LoginEmail AND o.RowNumber < i.RowNumber);

    IF @ActionId = 1 OR EXISTS (SELECT 1 FROM @Errors)
    BEGIN
        SELECT RowNumber, ErrorCode FROM @Errors ORDER BY RowNumber, ErrorCode;
        IF @ActionId = 2
            SELECT 0 AS ImportedRows;
        RETURN;
    END

    -- Commit: every row or none.
    DECLARE @Count int = (SELECT COUNT(*) FROM @Import), @FirstNumber int, @PasswordEncrypted varbinary(512);

    IF @Count = 0
    BEGIN
        SELECT RowNumber, ErrorCode FROM @Errors;
        SELECT 0 AS ImportedRows;
        RETURN;
    END

    -- The one default password, encrypted exactly as an add of Diocese.usp_Staff_Manage does it (the procedure refuses a key that cannot encrypt).
    EXEC dbo.usp_Password_Encrypt @Password = @DefaultPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @IsAutoCode = 1
        BEGIN
            UPDATE Diocese.CodeCounter WITH (UPDLOCK, HOLDLOCK)
            SET @FirstNumber = LastNumber + 1, LastNumber = LastNumber + @Count
            WHERE DioceseId = @DioceseId AND CodeKind = @StaffCodeKind;

            IF @@ROWCOUNT = 0
            BEGIN
                SET @FirstNumber = 1;
                INSERT INTO Diocese.CodeCounter (DioceseId, CodeKind, LastNumber) VALUES (@DioceseId, @StaffCodeKind, @Count);
            END

            UPDATE i
            SET FinalCode = ISNULL(@Prefix, N'') + CAST(@FirstNumber + n.Position - 1 AS nvarchar(10))
            FROM @Import AS i
            INNER JOIN (SELECT RowNumber, ROW_NUMBER() OVER (ORDER BY RowNumber) AS Position FROM @Import) AS n ON n.RowNumber = i.RowNumber;
        END
        ELSE
            UPDATE @Import SET FinalCode = Code;

        INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, Gender, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, CreatedBy)
        SELECT @DioceseId, NULL, i.LoginEmail, @PasswordEncrypted, i.FirstName, i.LastName, i.Gender, i.RoleId, 1, 0, 1, @CreatedBy
        FROM @Import AS i
        ORDER BY i.RowNumber;

        INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy)
        SELECT u.Id, i.RoleId, @CreatedBy
        FROM @Import AS i
        INNER JOIN dbo.UserDetails AS u ON u.Email = i.LoginEmail AND u.IsDeleted = 0;

        INSERT INTO Diocese.Person (UserId, DioceseId, BirthDate, BloodGroupId, ContactEmail, Mobile, MissionParishId, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                                    MailingSameAsAddress, CreatedBy)
        SELECT u.Id, @DioceseId, i.BirthDate, i.BloodGroupId, i.ContactEmail, i.Mobile, i.MissionParishId, i.AddressLine1, i.AddressLine2, i.City, i.StateId, i.ZipCode, i.CountryId,
               1, @CreatedBy
        FROM @Import AS i
        INNER JOIN dbo.UserDetails AS u ON u.Email = i.LoginEmail AND u.IsDeleted = 0;

        INSERT INTO Diocese.Staff (UserId, DioceseId, Code, ParishId, CreatedBy)
        SELECT u.Id, @DioceseId, i.FinalCode, i.ParishId, @CreatedBy
        FROM @Import AS i
        INNER JOIN dbo.UserDetails AS u ON u.Email = i.LoginEmail AND u.IsDeleted = 0;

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
            SELECT 0 AS RowNumber, CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Person_ContactEmail%' THEN -97 WHEN ERROR_MESSAGE() LIKE N'%UX_Staff_DioceseId_Code%' THEN -98 ELSE -99 END AS ErrorCode;
            SELECT 0 AS ImportedRows;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO
