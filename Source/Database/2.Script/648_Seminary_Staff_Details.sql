-- Seminary Portal, module 2 (Administration): Add Staff and Edit Staff collect the person's details like the Diocese staff form (owner request 2026-12-04: basic details, address,
-- notes and status, photo). Depends on 614 (Seminary.UserAccount, Seminary.Staff), 647 (the procedure restated here) and on dbo.Prefix, dbo.Country, dbo.State (read only).
-- Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b. Every object is in the Seminary schema.
--
-- Seminary.UserAccount (the person, who may work in several seminaries), nullable columns, guarded: PrefixId (FK dbo.Prefix), MiddleName, Gender (0 Male, 1 Female), DateOfBirth,
--   ContactEmail, AddressLine1, AddressLine2, City, StateId (FK dbo.State), ZipCode, CountryId (FK dbo.Country), MailingSameAsAddress (bit, default 1), MailingAddressLine1,
--   MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId, PhotoFileName (the file under the service's Doc_BasePath, never returned as a path).
-- Seminary.Staff (this seminary's view of the person): Notes nvarchar(1000).
--
-- Seminary.usp_Staff_Manage is restated from 647 with these changes only (ActionIds 3, 5 to 8 and every other line are as in 647):
--   parameters  the fields above, @IsActive and @IsLocked (the sign-in account), @Notes and @PhotoFileName added.
--   1 = add     a NEW account gets the details, active and locked values; an existing account found by e-mail keeps its own details (it may work in another seminary). Staff.Notes is always saved.
--               Returns -8 when a state is not an active state of its country (the mailing address too when it is separate).
--   2 = update  changes the details, the account's active and locked values, and Staff.Notes. -8 as above; -7 when the staff member is the Administrator or the caller and the change makes
--               the account inactive or locked. The mailing address is cleared while MailingSameAsAddress is 1.
--   4 = get     also returns the details, Notes, AccountIsActive, IsLocked and HasPhoto (the file name is never returned).
--   9 = options result 1 the roles (Id, Name), result 2 the active prefixes (Id, Name), result 3 the active countries (Id, Name), result 4 the active states (Id, CountryId, Name); was roles only in 647.
--   10 = get photo (Ten)    the stored file name of the staff member's photo (FileName), no row without one.
--   11 = set photo (Eleven) @PhotoFileName (NULL removes); Result 1 with PreviousFileName (the file to delete), -6 not found. Written to the Audit Log.
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: as 647, plus IX_UserAccount_PrefixId, IX_UserAccount_StateId, IX_UserAccount_CountryId, IX_UserAccount_MailingStateId, IX_UserAccount_MailingCountryId created here.
IF COL_LENGTH(N'Seminary.UserAccount', N'PrefixId') IS NULL ALTER TABLE Seminary.UserAccount ADD PrefixId int NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'MiddleName') IS NULL ALTER TABLE Seminary.UserAccount ADD MiddleName nvarchar(100) NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'Gender') IS NULL ALTER TABLE Seminary.UserAccount ADD Gender tinyint NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'DateOfBirth') IS NULL ALTER TABLE Seminary.UserAccount ADD DateOfBirth date NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'ContactEmail') IS NULL ALTER TABLE Seminary.UserAccount ADD ContactEmail nvarchar(255) NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'AddressLine1') IS NULL ALTER TABLE Seminary.UserAccount ADD AddressLine1 nvarchar(200) NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'AddressLine2') IS NULL ALTER TABLE Seminary.UserAccount ADD AddressLine2 nvarchar(200) NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'City') IS NULL ALTER TABLE Seminary.UserAccount ADD City nvarchar(100) NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'StateId') IS NULL ALTER TABLE Seminary.UserAccount ADD StateId int NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'ZipCode') IS NULL ALTER TABLE Seminary.UserAccount ADD ZipCode nvarchar(20) NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'CountryId') IS NULL ALTER TABLE Seminary.UserAccount ADD CountryId int NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'MailingSameAsAddress') IS NULL ALTER TABLE Seminary.UserAccount ADD MailingSameAsAddress bit NOT NULL CONSTRAINT DF_UserAccount_MailingSame DEFAULT (1);
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'MailingAddressLine1') IS NULL ALTER TABLE Seminary.UserAccount ADD MailingAddressLine1 nvarchar(200) NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'MailingAddressLine2') IS NULL ALTER TABLE Seminary.UserAccount ADD MailingAddressLine2 nvarchar(200) NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'MailingCity') IS NULL ALTER TABLE Seminary.UserAccount ADD MailingCity nvarchar(100) NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'MailingStateId') IS NULL ALTER TABLE Seminary.UserAccount ADD MailingStateId int NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'MailingZipCode') IS NULL ALTER TABLE Seminary.UserAccount ADD MailingZipCode nvarchar(20) NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'MailingCountryId') IS NULL ALTER TABLE Seminary.UserAccount ADD MailingCountryId int NULL;
GO
IF COL_LENGTH(N'Seminary.UserAccount', N'PhotoFileName') IS NULL ALTER TABLE Seminary.UserAccount ADD PhotoFileName nvarchar(255) NULL;
GO
IF COL_LENGTH(N'Seminary.Staff', N'Notes') IS NULL ALTER TABLE Seminary.Staff ADD Notes nvarchar(1000) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_UserAccount_Gender' AND parent_object_id = OBJECT_ID(N'Seminary.UserAccount'))
    ALTER TABLE Seminary.UserAccount ADD CONSTRAINT CK_UserAccount_Gender CHECK (Gender IS NULL OR Gender IN (0, 1));
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UserAccount_Prefix' AND parent_object_id = OBJECT_ID(N'Seminary.UserAccount'))
    ALTER TABLE Seminary.UserAccount ADD CONSTRAINT FK_UserAccount_Prefix FOREIGN KEY (PrefixId) REFERENCES dbo.Prefix (Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UserAccount_State' AND parent_object_id = OBJECT_ID(N'Seminary.UserAccount'))
    ALTER TABLE Seminary.UserAccount ADD CONSTRAINT FK_UserAccount_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UserAccount_Country' AND parent_object_id = OBJECT_ID(N'Seminary.UserAccount'))
    ALTER TABLE Seminary.UserAccount ADD CONSTRAINT FK_UserAccount_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UserAccount_MailingState' AND parent_object_id = OBJECT_ID(N'Seminary.UserAccount'))
    ALTER TABLE Seminary.UserAccount ADD CONSTRAINT FK_UserAccount_MailingState FOREIGN KEY (MailingStateId) REFERENCES dbo.State (Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UserAccount_MailingCountry' AND parent_object_id = OBJECT_ID(N'Seminary.UserAccount'))
    ALTER TABLE Seminary.UserAccount ADD CONSTRAINT FK_UserAccount_MailingCountry FOREIGN KEY (MailingCountryId) REFERENCES dbo.Country (Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserAccount_PrefixId' AND object_id = OBJECT_ID(N'Seminary.UserAccount')) CREATE INDEX IX_UserAccount_PrefixId ON Seminary.UserAccount (PrefixId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserAccount_StateId' AND object_id = OBJECT_ID(N'Seminary.UserAccount')) CREATE INDEX IX_UserAccount_StateId ON Seminary.UserAccount (StateId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserAccount_CountryId' AND object_id = OBJECT_ID(N'Seminary.UserAccount')) CREATE INDEX IX_UserAccount_CountryId ON Seminary.UserAccount (CountryId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserAccount_MailingStateId' AND object_id = OBJECT_ID(N'Seminary.UserAccount')) CREATE INDEX IX_UserAccount_MailingStateId ON Seminary.UserAccount (MailingStateId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserAccount_MailingCountryId' AND object_id = OBJECT_ID(N'Seminary.UserAccount')) CREATE INDEX IX_UserAccount_MailingCountryId ON Seminary.UserAccount (MailingCountryId);
GO
CREATE OR ALTER PROCEDURE Seminary.usp_Staff_Manage
    @ActionId                 int,
    @UserId                   int            = NULL,
    @SeminaryId               int            = NULL,
    @Id                       int            = NULL,
    @FirstName                nvarchar(100)  = NULL,
    @LastName                 nvarchar(100)  = NULL,
    @Email                    nvarchar(255)  = NULL,
    @Mobile                   nvarchar(30)   = NULL,
    @Password                 nvarchar(40)   = NULL,
    @RoleIds                  nvarchar(100)  = NULL,
    @PrefixId                 int            = NULL,
    @MiddleName               nvarchar(100)  = NULL,
    @Gender                   tinyint        = NULL,
    @DateOfBirth              date           = NULL,
    @ContactEmail             nvarchar(255)  = NULL,
    @AddressLine1             nvarchar(200)  = NULL,
    @AddressLine2             nvarchar(200)  = NULL,
    @City                     nvarchar(100)  = NULL,
    @StateId                  int            = NULL,
    @ZipCode                  nvarchar(20)   = NULL,
    @CountryId                int            = NULL,
    @MailingSameAsAddress     bit            = NULL,
    @MailingAddressLine1      nvarchar(200)  = NULL,
    @MailingAddressLine2      nvarchar(200)  = NULL,
    @MailingCity              nvarchar(100)  = NULL,
    @MailingStateId           int            = NULL,
    @MailingZipCode           nvarchar(20)   = NULL,
    @MailingCountryId         int            = NULL,
    @Notes                    nvarchar(1000) = NULL,
    @IsActive                 bit            = NULL,
    @IsLocked                 bit            = NULL,
    @PhotoFileName            nvarchar(255)  = NULL,    @HasAdministration        bit            = NULL,
    @HasFormationDecisions    bit            = NULL,
    @HasConfidentialDocuments bit            = NULL,
    @StartDate                date           = NULL,
    @EndDate                  date           = NULL,
    @RightsJson               nvarchar(max)  = NULL,
    @PageNumber               int            = 1,
    @PageSize                 int            = 20,
    @Search                   nvarchar(100)  = NULL,
    @SortBy                   nvarchar(50)   = NULL,
    @SortDescending           bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @GivenPassword nvarchar(40) = @Password;
    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @PasswordEncrypted varbinary(512);
    -- The roles of the staff (the one place they are defined): Id is the role number the API and the form use; the Staff row keeps one flag per role.
    DECLARE @Roles TABLE (Id tinyint PRIMARY KEY, Name nvarchar(50) NOT NULL);
    INSERT INTO @Roles (Id, Name) VALUES (1, N'Admin'), (2, N'Formator'), (3, N'Faculty');
    -- @RoleIds is a JSON array of role numbers, e.g. [1,3] (a person may hold several); the flags below are derived from it.
    DECLARE @IsAdmin bit = CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(@RoleIds) AS j WHERE TRY_CAST(j.value AS int) = 1) THEN 1 ELSE 0 END;
    DECLARE @IsFormator bit = CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(@RoleIds) AS j WHERE TRY_CAST(j.value AS int) = 2) THEN 1 ELSE 0 END;
    DECLARE @IsFaculty bit = CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(@RoleIds) AS j WHERE TRY_CAST(j.value AS int) = 3) THEN 1 ELSE 0 END;
    -- The address the form sends is checked here: a state belongs to its country (the same for the mailing address when it is separate). 1 = refused.
    DECLARE @Same bit = ISNULL(@MailingSameAsAddress, 1);
    DECLARE @AddressInvalid bit = CASE
        WHEN (@CountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1))
          OR (@StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1))
          OR (@Same = 0 AND @MailingCountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @MailingCountryId AND IsActive = 1))
          OR (@Same = 0 AND @MailingStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @MailingStateId AND CountryId = @MailingCountryId AND IsActive = 1))
        THEN 1 ELSE 0 END;
    DECLARE @Defaults TABLE (Role tinyint, FeatureId int, AccessRight tinyint);
    INSERT INTO @Defaults (Role, FeatureId, AccessRight)
    VALUES (1, 1, 1), (1, 2, 1), (1, 3, 1), (1, 4, 1), (1, 5, 1), (1, 6, 1), (1, 7, 1), (1, 8, 1), (1, 9, 1),
           (2, 1, 1), (2, 3, 1), (2, 4, 1), (2, 5, 1), (2, 7, 2), (2, 8, 1), (2, 9, 1),
           (3, 1, 1), (3, 3, 2), (3, 5, 1), (3, 6, 1), (3, 8, 1);

    IF @ActionId = 1        -- add
    BEGIN
        DECLARE @AccountId int = (SELECT Id FROM Seminary.UserAccount WHERE Email = @Email AND IsDeleted = 0);

        IF @AccountId IS NOT NULL AND EXISTS (SELECT 1 FROM Seminary.Staff WHERE SeminaryId = @SeminaryId AND UserId = @AccountId AND IsDeleted = 0)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF @AccountId IS NULL AND NULLIF(@GivenPassword, N'') IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @AddressInvalid = 1
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF @AccountId IS NULL
            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        DECLARE @NewStaffId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @AccountId IS NULL
            BEGIN
                INSERT INTO Seminary.UserAccount (Email, PasswordEncrypted, FirstName, LastName, Mobile, PrefixId, MiddleName, Gender, DateOfBirth, ContactEmail, AddressLine1, AddressLine2, City, StateId,
                                                  ZipCode, CountryId, MailingSameAsAddress, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId,
                                                  IsActive, IsLocked, CreatedBy)
                VALUES (@Email, @PasswordEncrypted, @FirstName, @LastName, @Mobile, @PrefixId, @MiddleName, @Gender, @DateOfBirth, @ContactEmail, @AddressLine1, @AddressLine2, @City, @StateId,
                        @ZipCode, @CountryId, @Same, CASE WHEN @Same = 0 THEN @MailingAddressLine1 END, CASE WHEN @Same = 0 THEN @MailingAddressLine2 END, CASE WHEN @Same = 0 THEN @MailingCity END,
                        CASE WHEN @Same = 0 THEN @MailingStateId END, CASE WHEN @Same = 0 THEN @MailingZipCode END, CASE WHEN @Same = 0 THEN @MailingCountryId END,
                        ISNULL(@IsActive, 1), ISNULL(@IsLocked, 0), @UserId);
                SET @AccountId = SCOPE_IDENTITY();
            END

            INSERT INTO Seminary.Staff (SeminaryId, UserId, IsAdmin, IsFormator, IsFaculty, HasAdministration, HasFormationDecisions, HasConfidentialDocuments, StartDate, EndDate, Notes, CreatedBy)
            VALUES (@SeminaryId, @AccountId, @IsAdmin, @IsFormator, @IsFaculty, CASE WHEN @IsAdmin = 1 THEN @HasAdministration ELSE 0 END,
                    CASE WHEN @IsAdmin = 1 THEN @HasFormationDecisions ELSE 0 END, @HasConfidentialDocuments, @StartDate, @EndDate, @Notes, @UserId);
            SET @NewStaffId = SCOPE_IDENTITY();

            INSERT INTO Seminary.ModuleRight (StaffId, FeatureId, AccessRight, CreatedBy)
            SELECT @NewStaffId, d.FeatureId, MIN(d.AccessRight), @UserId
            FROM @Defaults AS d
            WHERE (d.Role = 1 AND @IsAdmin = 1) OR (d.Role = 2 AND @IsFormator = 1) OR (d.Role = 3 AND @IsFaculty = 1)
            GROUP BY d.FeatureId;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @NewStaffId, 1, N'Staff member added.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewStaffId AS Result;
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        DECLARE @Old TABLE (UserId int, IsAdmin bit, IsFormator bit, IsFaculty bit, IsAdministrator bit);
        INSERT INTO @Old SELECT UserId, IsAdmin, IsFormator, IsFaculty, IsAdministrator FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @Old)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Old WHERE IsAdministrator = 1) AND (@IsAdmin = 0 OR @HasAdministration = 0 OR @HasFormationDecisions = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Old WHERE UserId = @UserId) AND (@IsAdmin = 0 OR @HasAdministration = 0)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @AddressInvalid = 1
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF (@IsActive = 0 OR @IsLocked = 1) AND EXISTS (SELECT 1 FROM @Old WHERE IsAdministrator = 1 OR UserId = @UserId)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        DECLARE @RolesChanged bit = CASE WHEN EXISTS (SELECT 1 FROM @Old WHERE IsAdmin = @IsAdmin AND IsFormator = @IsFormator AND IsFaculty = @IsFaculty) THEN 0 ELSE 1 END;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Staff
            SET IsAdmin = @IsAdmin, IsFormator = @IsFormator, IsFaculty = @IsFaculty, HasAdministration = CASE WHEN @IsAdmin = 1 THEN @HasAdministration ELSE 0 END,
                HasFormationDecisions = CASE WHEN @IsAdmin = 1 THEN @HasFormationDecisions ELSE 0 END, HasConfidentialDocuments = @HasConfidentialDocuments,
                StartDate = @StartDate, EndDate = @EndDate, Notes = @Notes, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            UPDATE ua
            SET FirstName = @FirstName, LastName = @LastName, Mobile = @Mobile, PrefixId = @PrefixId, MiddleName = @MiddleName, Gender = @Gender, DateOfBirth = @DateOfBirth,
                ContactEmail = @ContactEmail, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId,
                MailingSameAsAddress = @Same, MailingAddressLine1 = CASE WHEN @Same = 0 THEN @MailingAddressLine1 END, MailingAddressLine2 = CASE WHEN @Same = 0 THEN @MailingAddressLine2 END,
                MailingCity = CASE WHEN @Same = 0 THEN @MailingCity END, MailingStateId = CASE WHEN @Same = 0 THEN @MailingStateId END,
                MailingZipCode = CASE WHEN @Same = 0 THEN @MailingZipCode END, MailingCountryId = CASE WHEN @Same = 0 THEN @MailingCountryId END,
                IsActive = ISNULL(@IsActive, ua.IsActive), IsLocked = ISNULL(@IsLocked, ua.IsLocked), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Seminary.UserAccount AS ua
            JOIN @Old AS o ON o.UserId = ua.Id;

            IF @RolesChanged = 1
            BEGIN
                DELETE FROM Seminary.ModuleRight WHERE StaffId = @Id;
                INSERT INTO Seminary.ModuleRight (StaffId, FeatureId, AccessRight, CreatedBy)
                SELECT @Id, d.FeatureId, MIN(d.AccessRight), @UserId
                FROM @Defaults AS d
                WHERE (d.Role = 1 AND @IsAdmin = 1) OR (d.Role = 2 AND @IsFormator = 1) OR (d.Role = 3 AND @IsFaculty = 1)
                GROUP BY d.FeatureId;
            END

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, CASE WHEN @RolesChanged = 1 THEN N'Roles changed; User Rights reset to the defaults of the roles.' ELSE N'Staff details changed.' END);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3   -- end access
    BEGIN
        DECLARE @Target TABLE (UserId int, IsAdministrator bit);
        INSERT INTO @Target SELECT UserId, IsAdministrator FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @Target)
            SELECT -6 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM @Target WHERE IsAdministrator = 1)
            SELECT -4 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM @Target WHERE UserId = @UserId)
            SELECT -5 AS Result;
        ELSE
        BEGIN
            UPDATE Seminary.Staff SET EndDate = @Today, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, N'Access ended today.');
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 4   -- get
    BEGIN
        SELECT s.Id, ua.FirstName, ISNULL(ua.LastName, N'') AS LastName, ua.Email, ua.Mobile, s.IsAdmin, s.IsFormator, s.IsFaculty, s.HasAdministration, s.HasFormationDecisions,
               s.HasConfidentialDocuments, s.IsAdministrator, s.StartDate, s.EndDate, s.IsActive, rl.RoleIds, rl.RoleNames,
               ua.PrefixId, ua.MiddleName, ua.Gender, ua.DateOfBirth, ua.ContactEmail, ua.AddressLine1, ua.AddressLine2, ua.City, ua.StateId, ua.ZipCode, ua.CountryId, ua.MailingSameAsAddress,
               ua.MailingAddressLine1, ua.MailingAddressLine2, ua.MailingCity, ua.MailingStateId, ua.MailingZipCode, ua.MailingCountryId, s.Notes, ua.IsActive AS AccountIsActive, ua.IsLocked,
               CAST(CASE WHEN ua.PhotoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasPhoto
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        OUTER APPLY (SELECT STRING_AGG(CAST(r.Id AS nvarchar(3)), N',') WITHIN GROUP (ORDER BY r.Id) AS RoleIds, STRING_AGG(r.Name, N', ') WITHIN GROUP (ORDER BY r.Id) AS RoleNames
                     FROM @Roles AS r WHERE (r.Id = 1 AND s.IsAdmin = 1) OR (r.Id = 2 AND s.IsFormator = 1) OR (r.Id = 3 AND s.IsFaculty = 1)) AS rl
        WHERE s.Id = @Id AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- list
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Rows TABLE (Id int PRIMARY KEY, Name nvarchar(201), Email nvarchar(255), IsAdmin bit, IsFormator bit, IsFaculty bit, HasAdministration bit, HasFormationDecisions bit,
                             IsAdministrator bit, StartDate date, EndDate date, Status tinyint, RoleIds nvarchar(10), RoleNames nvarchar(100));

        INSERT INTO @Rows
        SELECT s.Id, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')), ua.Email, s.IsAdmin, s.IsFormator, s.IsFaculty, s.HasAdministration, s.HasFormationDecisions,
               s.IsAdministrator, s.StartDate, s.EndDate,
               CAST(CASE WHEN s.StartDate > @Today THEN 3 WHEN s.EndDate IS NOT NULL AND s.EndDate < @Today THEN 2 ELSE 1 END AS tinyint), rl.RoleIds, rl.RoleNames
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        OUTER APPLY (SELECT STRING_AGG(CAST(r.Id AS nvarchar(3)), N',') WITHIN GROUP (ORDER BY r.Id) AS RoleIds, STRING_AGG(r.Name, N', ') WITHIN GROUP (ORDER BY r.Id) AS RoleNames
                     FROM @Roles AS r WHERE (r.Id = 1 AND s.IsAdmin = 1) OR (r.Id = 2 AND s.IsFormator = 1) OR (r.Id = 3 AND s.IsFaculty = 1)) AS rl
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0
          AND (@Like IS NULL OR ua.FirstName LIKE @Like OR ua.LastName LIKE @Like OR ua.Email LIKE @Like);

        SELECT r.Id, r.Name, r.Email, r.IsAdmin, r.IsFormator, r.IsFaculty, r.HasAdministration, r.HasFormationDecisions, r.IsAdministrator, r.StartDate, r.EndDate, r.Status, r.RoleIds, r.RoleNames
        FROM @Rows AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'StartDate' THEN r.StartDate END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'StartDate' THEN r.StartDate END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Status' THEN r.Status END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Status' THEN r.Status END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Name') NOT IN (N'StartDate', N'Status') THEN r.Name END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Name') NOT IN (N'StartDate', N'Status') THEN r.Name END DESC,
            r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 6   -- rights
    BEGIN
        SELECT s.Id AS StaffId, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')) AS Name, s.IsAdmin, s.IsFormator, s.IsFaculty, s.IsAdministrator, s.HasConfidentialDocuments,
               CASE WHEN s.IsAdministrator = 1 THEN N'1,2,3,4,5,6,7,8,9'
                    ELSE ISNULL((SELECT STRING_AGG(CAST(r.FeatureId AS nvarchar(10)), N',') WITHIN GROUP (ORDER BY r.FeatureId) FROM Seminary.ModuleRight AS r WHERE r.StaffId = s.Id), N'') END AS FeatureIds,
               CASE WHEN s.IsAdministrator = 1 THEN N''
                    ELSE ISNULL((SELECT STRING_AGG(CAST(r.FeatureId AS nvarchar(10)), N',') WITHIN GROUP (ORDER BY r.FeatureId) FROM Seminary.ModuleRight AS r WHERE r.StaffId = s.Id AND r.AccessRight = 2), N'') END AS ReadOnlyFeatureIds
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND (s.EndDate IS NULL OR s.EndDate >= @Today)
        ORDER BY ua.LastName, ua.FirstName, s.Id;
    END
    ELSE IF @ActionId = 7   -- save rights
    BEGIN
        DECLARE @Input TABLE (StaffId int PRIMARY KEY, Confidential bit, FeatureIds nvarchar(max), ReadOnlyFeatureIds nvarchar(max));
        INSERT INTO @Input (StaffId, Confidential, FeatureIds, ReadOnlyFeatureIds)
        SELECT j.StaffId, ISNULL(j.Confidential, 0), j.FeatureIds, j.ReadOnlyFeatureIds
        FROM OPENJSON(@RightsJson) WITH (StaffId int '$.StaffId', Confidential bit '$.Confidential', FeatureIds nvarchar(max) '$.FeatureIds' AS JSON, ReadOnlyFeatureIds nvarchar(max) '$.ReadOnlyFeatureIds' AS JSON) AS j
        JOIN Seminary.Staff AS s ON s.Id = j.StaffId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsAdministrator = 0;

        DECLARE @NewRights TABLE (StaffId int, FeatureId int, AccessRight tinyint, PRIMARY KEY (StaffId, FeatureId));
        INSERT INTO @NewRights (StaffId, FeatureId, AccessRight)
        SELECT DISTINCT i.StaffId, CAST(f.value AS int), CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(i.ReadOnlyFeatureIds) AS ro WHERE CAST(ro.value AS int) = CAST(f.value AS int)) THEN 2 ELSE 1 END
        FROM @Input AS i
        CROSS APPLY OPENJSON(i.FeatureIds) AS f
        WHERE CAST(f.value AS int) BETWEEN 1 AND 9;

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE r FROM Seminary.ModuleRight AS r JOIN @Input AS i ON i.StaffId = r.StaffId;
            INSERT INTO Seminary.ModuleRight (StaffId, FeatureId, AccessRight, CreatedBy) SELECT StaffId, FeatureId, AccessRight, @UserId FROM @NewRights;
            UPDATE s SET HasConfidentialDocuments = i.Confidential, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() FROM Seminary.Staff AS s JOIN @Input AS i ON i.StaffId = s.Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, NULL, 2, N'User Rights saved; they apply at the next sign-in.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT COUNT(*) AS Result FROM @Input;
    END
    ELSE IF @ActionId = 8   -- set password
    BEGIN
        DECLARE @Account int = (SELECT UserId FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0);
        IF @Account IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
        UPDATE Seminary.UserAccount SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Account;
        INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
        VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, N'Password set by the Admin.');
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9   -- options
    BEGIN
        SELECT r.Id, r.Name FROM @Roles AS r ORDER BY r.Id;
        SELECT p.Id, p.Name FROM dbo.Prefix AS p WHERE p.IsActive = 1 ORDER BY p.Name, p.Id;
        SELECT co.Id, co.Name FROM dbo.Country AS co WHERE co.IsActive = 1 ORDER BY co.Name, co.Id;
        SELECT st.Id, st.CountryId, st.Name FROM dbo.State AS st WHERE st.IsActive = 1 ORDER BY st.Name, st.Id;
    END
    ELSE IF @ActionId = 10  -- get photo
    BEGIN
        SELECT ua.PhotoFileName AS FileName
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.Id = @Id AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND ua.PhotoFileName IS NOT NULL;
    END
    ELSE IF @ActionId = 11  -- set photo
    BEGIN
        DECLARE @PhotoAccount int = (SELECT UserId FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0);
        IF @PhotoAccount IS NULL
        BEGIN
            SELECT CAST(-6 AS int) AS Result, CAST(NULL AS nvarchar(255)) AS PreviousFileName;
            RETURN;
        END

        DECLARE @PreviousPhoto nvarchar(255) = (SELECT PhotoFileName FROM Seminary.UserAccount WHERE Id = @PhotoAccount);
        UPDATE Seminary.UserAccount SET PhotoFileName = @PhotoFileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @PhotoAccount;
        INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
        VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, CASE WHEN @PhotoFileName IS NULL THEN N'Photo removed.' ELSE N'Photo saved.' END);
        SELECT CAST(1 AS int) AS Result, @PreviousPhoto AS PreviousFileName;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
