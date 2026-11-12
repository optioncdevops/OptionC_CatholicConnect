-- The two Excel imports of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 4.3 and 4.4, phase 4 step D; decision P26): staff, and families with
-- their members. The API reads the uploaded workbook (BSoft.XlsxForge) and passes every cell as text; these procedures stage the rows of the parish, check them
-- set-based (each failed rule sets a bit of ErrorFlags; the service turns the bits into catalog messages), and on confirm save the valid rows in one transaction.
-- Replaces the legacy Parish.DataImport_User (shared by every parish, plain-text passwords shown back), dbo.TempImportFamilyDetails / TempImportMembersDetails
-- (no parish filter in the cursors or the final delete: two parishes importing at once corrupted each other), dbo.ImportSettings (the wizard step),
-- [DataImport_UserInitialDelete_UnwantedData], [DataImport_UserFinalDataMigrate] (one row coded, no role rows), [Delete_UnwantedDataForFamilyAndMembers]
-- (dynamic SQL over every parish's rows), [DataImport_FamilyAndMemberCompleteGenericImport] (nested cursors, no transaction, members joined to families by name).
--
-- Tables
--   Parish.ImportBatch           the pending upload of a parish, one per kind (1 staff, 2 families and members): who uploaded which file and when. A new upload
--                                replaces the earlier one; confirm and discard delete it (the rows go with it, ON DELETE CASCADE). The file itself is not kept.
--   Parish.StaffImportRow        one row of the Staff sheet: the text as typed (cut to the column), the resolved ids, the password encrypted with PasswordKey
--                                (never readable through these procedures), ErrorFlags and the persisted HasError.
--   Parish.FamilyImportFamily    one row of the Families sheet (FamilyRef links the members), resolved ids, ErrorFlags.
--   Parish.FamilyImportMember    one row of the Members sheet, FamilyRowNo = the family row of its FamilyRef, resolved values, encrypted password, ErrorFlags.
-- Table types (the rows of one upload, every cell as text): Parish.StaffImportRowType, Parish.FamilyImportFamilyType, Parish.FamilyImportMemberType.
--
-- ErrorFlags of a staff row: 1 code required (typed codes), 2 code too long, 4 code used (in the file or by a live staff member of the parish), 8 first name
--   required, 16 last name required, 32 a name too long, 64 prefix not in the list, 128 gender not Male or Female, 256 date of birth required, 512 date of birth
--   not a yyyy-MM-dd date, 1024 date of birth in the future, 2048 blood group required, 4096 blood group not in the list, 8192 mission parish not of the parish,
--   16384 mobile required, 32768 mobile invalid (digits, spaces, + ( ) . - only, at least 10 digits, 20 characters), 65536 e-mail invalid, 131072 address line 1
--   required, 262144 an address line too long (150), 524288 city required, 1048576 city too long (50), 2097152 country required, 4194304 country not in the list,
--   8388608 state required for the country, 16777216 state not of the country, 33554432 zip required, 67108864 zip too long (20), 134217728 zip not in the United
--   States format (country 1), 268435456 sign-in e-mail required, 536870912 sign-in e-mail invalid, 1073741824 sign-in e-mail used (in the file or by a live
--   account), 2147483648 password required, 4294967296 password outside the policy (8 to 40 characters, upper, lower, digit, other).
-- ErrorFlags of a family row: 1 family ref required, 2 family ref too long (50), 4 family ref repeated in the file, 8 code required (typed codes), 16 code too
--   long, 32 code used (file or parish), 64 name required, 128 name too long (100), 256 home phone required, 512 home phone invalid, 1024 e-mail required, 2048
--   e-mail invalid, 4096 e-mail used (file or a live family), 8192 mission parish not of the parish, 16384 address line 1 required, 32768 an address line too long
--   (255), 65536 city required, 131072 city too long (100), 262144 country required, 524288 country not in the list, 1048576 state required, 2097152 state not of
--   the country, 4194304 zip required, 8388608 zip too long (10), 16777216 zip not in the United States format, 33554432 no member row, 67108864 more than 50
--   members, 134217728 more than one head, 268435456 a member of the family has an error.
-- ErrorFlags of a member row: 1 family ref required, 2 no family row has the ref, 4 code required (typed codes), 8 code too long, 16 code used (file or parish),
--   32 Is Head / Hispanic / Sign-In Access not Yes or No, 64 prefix not in the list, 128 first name required, 256 last name required, 512 a name too long (100),
--   1024 date of birth required, 2048 not a date, 4096 in the future, 8192 gender not Male or Female, 16384 ethnicity required, 32768 ethnicity not in the list,
--   65536 relationship required, 131072 relationship not in the list, 262144 e-mail invalid, 524288 mobile required, 1048576 mobile invalid, 2097152 blood group
--   required, 4194304 blood group not in the list, 8388608 marital status not Single or Married, 16777216 sign-in e-mail and password required with sign-in
--   access, 33554432 sign-in e-mail invalid, 67108864 sign-in e-mail used (file or a live account), 134217728 password outside the policy, 268435456 (on a row
--   without an error of its own) the family or another member of it has an error. A family is imported whole or not at all.
--
-- Parish.usp_StaffImport_Manage, @ActionId in ascending order with no gaps (@ParishId is always the signed-in user's parish):
--   1 = stage (DefaultNumber.One)     replaces the parish's pending staff upload with @Rows and checks every row; answers the summary row (BatchId 0: parish gone)
--   2 = confirm (Two)                 @BatchId must be the pending upload; the conflicts are checked again; the rows without an error become staff members (login
--                                     row with role 7 Staff and HasParishPortalAccess, the role row, the contact row, the staff row; codes from Parish.CodeCounter
--                                     kind 3 when generated) in one transaction and the upload is deleted; Result 1 with Imported / Skipped, 0 not the pending
--                                     upload, -1 no row without an error
--   3 = discard (Three)               deletes the pending upload; Result 1, 0 none
--   4 = summary (Four)                the pending upload (file, time, uploader, rows, rows with an error, IsAutoCode), or no row
--   5 = rows (Five)                   one page of the pending rows (@HasErrors NULL all, 1 with an error, 0 without; search: prefix of the last or first name or
--                                     the sign-in e-mail; sort rowNo only), then the count; never the password
--   6 = options (Six)                 the lists of the template: prefixes, blood groups, mission parishes of the parish, countries, states; then IsAutoCode
-- Parish.usp_FamilyImport_Manage, @ActionId in ascending order with no gaps:
--   1 = stage (One)                   replaces the pending family upload with @Families and @Members and checks them; answers the summary row
--   2 = confirm (Two)                 as for staff; each family without an error is saved with its members (login rows role 10 for Sign-In Access = Yes, the
--                                     sacrament row, the head: the member marked head, else the first); codes from Parish.CodeCounter kinds 1 and 2 when
--                                     generated; Result 1 with ImportedFamilies / ImportedMembers / SkippedFamilies / SkippedMembers, 0, -1
--   3 = discard (Three)               Result 1, 0
--   4 = summary (Four)                the pending upload with the family and member counts and their error counts, or no row
--   5 = family rows (Five)            one page of the pending families (filter and search as staff: prefix of the family name or the family ref), then the count
--   6 = options (Six)                 prefixes, blood groups, mission parishes, countries, states, ethnicities, relationship types; then IsAutoCode
--   7 = member rows (Seven)           one page of the pending members (search: prefix of the last or first name or the family ref), then the count
-- Depends on: 013_dbo_Parish.sql, 042_dbo_PasswordEncryption.sql, 059_Parish_ParishSetting.sql, 060_Parish_UserProfile.sql, 063_dbo_PersonLookups.sql,
-- 064_Parish_People.sql, 070_Parish_Staff.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_ImportBatch_ParishId_Kind (the pending upload), PK_StaffImportRow / PK_FamilyImportFamily / PK_FamilyImportMember (BatchId, RowNo: the pages in
-- row order), IX_StaffImportRow_Error / IX_FamilyImportFamily_Error / IX_FamilyImportMember_Error (BatchId, HasError, RowNo: the filtered pages),
-- IX_FamilyImportMember_Family (BatchId, FamilyRowNo: the members of a family); the checks use UX_UserDetails_Email, UX_Staff_ParishId_Code,
-- UX_Family_ParishId_Code, UX_Family_Email and UX_Member_ParishId_Code.
-- Plan check (2026-11-12, one staff upload of 100,000 staged rows, a third with an error, inserted and rolled back): page 1 of all rows 6 logical reads plus 189
-- for the count, page 1 of the rows with an error 14 plus 65, page 5,000 of the rows without an error 1,590 plus 128 (IX_StaffImportRow_Error), a prefix
-- search 2,115 (the batch range of the clustered key), the summary 254; staging 1,000 rows through @Rows about 450 ms, confirming 800 of them about 590 ms.
-- The API refuses an upload above 1,000 staff rows, 2,000 families or 10,000 members (ImportLimits), so a real batch is a hundredth of this volume.

IF OBJECT_ID(N'Parish.ImportBatch', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ImportBatch
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        ParishId  int           NOT NULL,
        Kind      tinyint       NOT NULL,
        FileName  nvarchar(255) NOT NULL,
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_ImportBatch_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ImportBatch PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ImportBatch_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_ImportBatch_Kind CHECK (Kind IN (1, 2))
    );
    CREATE UNIQUE INDEX UX_ImportBatch_ParishId_Kind ON Parish.ImportBatch (ParishId, Kind);
END
GO

IF OBJECT_ID(N'Parish.StaffImportRow', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StaffImportRow
    (
        BatchId           int            NOT NULL,
        RowNo             int            NOT NULL,
        Code              nvarchar(20)   NULL,
        Prefix            nvarchar(100)  NULL,
        FirstName         nvarchar(100)  NULL,
        MiddleName        nvarchar(100)  NULL,
        LastName          nvarchar(100)  NULL,
        Gender            nvarchar(20)   NULL,
        DateOfBirth       nvarchar(20)   NULL,
        BloodGroup        nvarchar(40)   NULL,
        MissionParish     nvarchar(250)  NULL,
        Mobile            nvarchar(20)   NULL,
        Email             nvarchar(255)  NULL,
        AddressLine1      nvarchar(150)  NULL,
        AddressLine2      nvarchar(150)  NULL,
        City              nvarchar(50)   NULL,
        State             nvarchar(120)  NULL,
        ZipCode           nvarchar(20)   NULL,
        Country           nvarchar(120)  NULL,
        LoginEmail        nvarchar(255)  NULL,
        PrefixId          int            NULL,
        GenderValue       tinyint        NULL,
        DateOfBirthValue  date           NULL,
        BloodGroupId      int            NULL,
        MissionParishId   int            NULL,
        StateId           int            NULL,
        CountryId         int            NULL,
        PasswordEncrypted varbinary(512) NULL,
        ErrorFlags        bigint         NOT NULL,
        HasError          AS CAST(CASE WHEN ErrorFlags <> 0 THEN 1 ELSE 0 END AS bit) PERSISTED,
        CONSTRAINT PK_StaffImportRow PRIMARY KEY CLUSTERED (BatchId, RowNo),
        CONSTRAINT FK_StaffImportRow_ImportBatch FOREIGN KEY (BatchId) REFERENCES Parish.ImportBatch (Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_StaffImportRow_Error ON Parish.StaffImportRow (BatchId, HasError, RowNo);
END
GO

IF OBJECT_ID(N'Parish.FamilyImportFamily', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.FamilyImportFamily
    (
        BatchId         int           NOT NULL,
        RowNo           int           NOT NULL,
        FamilyRef       nvarchar(50)  NULL,
        Code            nvarchar(20)  NULL,
        Name            nvarchar(100) NULL,
        HomePhone       nvarchar(20)  NULL,
        Email           nvarchar(255) NULL,
        MissionParish   nvarchar(250) NULL,
        AddressLine1    nvarchar(255) NULL,
        AddressLine2    nvarchar(255) NULL,
        City            nvarchar(100) NULL,
        State           nvarchar(120) NULL,
        ZipCode         nvarchar(10)  NULL,
        Country         nvarchar(120) NULL,
        MissionParishId int           NULL,
        StateId         int           NULL,
        CountryId       int           NULL,
        ErrorFlags      bigint        NOT NULL,
        HasError        AS CAST(CASE WHEN ErrorFlags <> 0 THEN 1 ELSE 0 END AS bit) PERSISTED,
        CONSTRAINT PK_FamilyImportFamily PRIMARY KEY CLUSTERED (BatchId, RowNo),
        CONSTRAINT FK_FamilyImportFamily_ImportBatch FOREIGN KEY (BatchId) REFERENCES Parish.ImportBatch (Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_FamilyImportFamily_Error ON Parish.FamilyImportFamily (BatchId, HasError, RowNo);
END
GO

IF OBJECT_ID(N'Parish.FamilyImportMember', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.FamilyImportMember
    (
        BatchId            int            NOT NULL,
        RowNo              int            NOT NULL,
        FamilyRef          nvarchar(50)   NULL,
        Code               nvarchar(20)   NULL,
        IsHead             nvarchar(10)   NULL,
        Prefix             nvarchar(100)  NULL,
        FirstName          nvarchar(100)  NULL,
        MiddleName         nvarchar(100)  NULL,
        LastName           nvarchar(100)  NULL,
        DateOfBirth        nvarchar(20)   NULL,
        Gender             nvarchar(20)   NULL,
        Hispanic           nvarchar(10)   NULL,
        Ethnicity          nvarchar(100)  NULL,
        Relationship       nvarchar(100)  NULL,
        Email              nvarchar(255)  NULL,
        Mobile             nvarchar(20)   NULL,
        BloodGroup         nvarchar(40)   NULL,
        MaritalStatus      nvarchar(20)   NULL,
        SignInAccess       nvarchar(10)   NULL,
        LoginEmail         nvarchar(255)  NULL,
        FamilyRowNo        int            NULL,
        IsHeadValue        bit            NOT NULL,
        PrefixId           int            NULL,
        DateOfBirthValue   date           NULL,
        GenderValue        tinyint        NULL,
        IsHispanicValue    bit            NULL,
        EthnicityId        int            NULL,
        RelationshipTypeId int            NULL,
        BloodGroupId       int            NULL,
        MaritalStatusValue tinyint        NULL,
        HasPortalAccess    bit            NOT NULL,
        PasswordEncrypted  varbinary(512) NULL,
        ErrorFlags         bigint         NOT NULL,
        HasError           AS CAST(CASE WHEN ErrorFlags <> 0 THEN 1 ELSE 0 END AS bit) PERSISTED,
        CONSTRAINT PK_FamilyImportMember PRIMARY KEY CLUSTERED (BatchId, RowNo),
        CONSTRAINT FK_FamilyImportMember_ImportBatch FOREIGN KEY (BatchId) REFERENCES Parish.ImportBatch (Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_FamilyImportMember_Error ON Parish.FamilyImportMember (BatchId, HasError, RowNo);
    CREATE INDEX IX_FamilyImportMember_Family ON Parish.FamilyImportMember (BatchId, FamilyRowNo) INCLUDE (IsHeadValue, ErrorFlags);
END
GO

IF TYPE_ID(N'Parish.StaffImportRowType') IS NULL
    CREATE TYPE Parish.StaffImportRowType AS TABLE
    (
        RowNo         int           NOT NULL PRIMARY KEY,
        Code          nvarchar(max) NULL,
        Prefix        nvarchar(max) NULL,
        FirstName     nvarchar(max) NULL,
        MiddleName    nvarchar(max) NULL,
        LastName      nvarchar(max) NULL,
        Gender        nvarchar(max) NULL,
        DateOfBirth   nvarchar(max) NULL,
        BloodGroup    nvarchar(max) NULL,
        MissionParish nvarchar(max) NULL,
        Mobile        nvarchar(max) NULL,
        Email         nvarchar(max) NULL,
        AddressLine1  nvarchar(max) NULL,
        AddressLine2  nvarchar(max) NULL,
        City          nvarchar(max) NULL,
        State         nvarchar(max) NULL,
        ZipCode       nvarchar(max) NULL,
        Country       nvarchar(max) NULL,
        LoginEmail    nvarchar(max) NULL,
        Password      nvarchar(max) NULL
    );
GO

IF TYPE_ID(N'Parish.FamilyImportFamilyType') IS NULL
    CREATE TYPE Parish.FamilyImportFamilyType AS TABLE
    (
        RowNo         int           NOT NULL PRIMARY KEY,
        FamilyRef     nvarchar(max) NULL,
        Code          nvarchar(max) NULL,
        Name          nvarchar(max) NULL,
        HomePhone     nvarchar(max) NULL,
        Email         nvarchar(max) NULL,
        MissionParish nvarchar(max) NULL,
        AddressLine1  nvarchar(max) NULL,
        AddressLine2  nvarchar(max) NULL,
        City          nvarchar(max) NULL,
        State         nvarchar(max) NULL,
        ZipCode       nvarchar(max) NULL,
        Country       nvarchar(max) NULL
    );
GO

IF TYPE_ID(N'Parish.FamilyImportMemberType') IS NULL
    CREATE TYPE Parish.FamilyImportMemberType AS TABLE
    (
        RowNo         int           NOT NULL PRIMARY KEY,
        FamilyRef     nvarchar(max) NULL,
        Code          nvarchar(max) NULL,
        IsHead        nvarchar(max) NULL,
        Prefix        nvarchar(max) NULL,
        FirstName     nvarchar(max) NULL,
        MiddleName    nvarchar(max) NULL,
        LastName      nvarchar(max) NULL,
        DateOfBirth   nvarchar(max) NULL,
        Gender        nvarchar(max) NULL,
        Hispanic      nvarchar(max) NULL,
        Ethnicity     nvarchar(max) NULL,
        Relationship  nvarchar(max) NULL,
        Email         nvarchar(max) NULL,
        Mobile        nvarchar(max) NULL,
        BloodGroup    nvarchar(max) NULL,
        MaritalStatus nvarchar(max) NULL,
        SignInAccess  nvarchar(max) NULL,
        LoginEmail    nvarchar(max) NULL,
        Password      nvarchar(max) NULL
    );
GO

CREATE OR ALTER PROCEDURE Parish.usp_StaffImport_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int                       = NULL,
    @BatchId        int                       = NULL,
    @FileName       nvarchar(255)             = NULL,
    @Rows           Parish.StaffImportRowType READONLY,
    @HasErrors      bit                       = NULL,
    @PageNumber     int                       = 1,
    @PageSize       int                       = 10,
    @Search         nvarchar(100)             = NULL,
    @SortBy         nvarchar(50)              = NULL,
    @SortDescending bit                       = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Kind tinyint = 1, @StaffRoleId int = 7, @StaffKind tinyint = 3, @UnitedStatesId int = 1;
    DECLARE @DioceseId int, @IsAutoCode bit, @StaffPrefix nvarchar(30), @Today date = CAST(DATEADD(HOUR, 14, SYSUTCDATETIME()) AS date);

    SELECT @DioceseId = p.DioceseId, @IsAutoCode = ISNULL(ps.IsAutomaticCode, 1), @StaffPrefix = ps.StaffCodePrefix
    FROM dbo.Parish AS p
         LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
    WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

    IF @ActionId = 1
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS BatchId;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            -- One pending upload per parish and kind: the key-range lock makes a second upload of the same parish wait.
            DELETE b
            FROM Parish.ImportBatch AS b WITH (UPDLOCK, HOLDLOCK)
            WHERE b.ParishId = @ParishId AND b.Kind = @Kind;

            INSERT INTO Parish.ImportBatch (ParishId, Kind, FileName, CreatedBy) VALUES (@ParishId, @Kind, @FileName, @UserId);
            SET @BatchId = CAST(SCOPE_IDENTITY() AS int);

            OPEN SYMMETRIC KEY PasswordKey DECRYPTION BY CERTIFICATE PasswordCertificate;

            INSERT INTO Parish.StaffImportRow (BatchId, RowNo, Code, Prefix, FirstName, MiddleName, LastName, Gender, DateOfBirth, BloodGroup, MissionParish, Mobile, Email,
                                               AddressLine1, AddressLine2, City, State, ZipCode, Country, LoginEmail, PrefixId, GenderValue, DateOfBirthValue,
                                               BloodGroupId, MissionParishId, StateId, CountryId, PasswordEncrypted, ErrorFlags)
            SELECT @BatchId, r.RowNo, LEFT(r.Code, 20), LEFT(r.Prefix, 100), LEFT(r.FirstName, 100), LEFT(r.MiddleName, 100), LEFT(r.LastName, 100), LEFT(r.Gender, 20),
                   LEFT(r.DateOfBirth, 20), LEFT(r.BloodGroup, 40), LEFT(r.MissionParish, 250), LEFT(r.Mobile, 20), LEFT(r.Email, 255), LEFT(r.AddressLine1, 150),
                   LEFT(r.AddressLine2, 150), LEFT(r.City, 50), LEFT(r.State, 120), LEFT(r.ZipCode, 20), LEFT(r.Country, 120), LEFT(r.LoginEmail, 255),
                   px.Id, g.Value, d.Value, bg.Id, mp.Id, st.Id, co.Id,
                   CASE WHEN pw.IsValid = 1 THEN ENCRYPTBYKEY(KEY_GUID(N'PasswordKey'), CAST(r.Password AS nvarchar(40))) END,
                   CAST(0 AS bigint)
                   + CASE WHEN @IsAutoCode = 0 AND r.Code IS NULL THEN 1 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND LEN(r.Code) > 20 THEN 2 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Staff AS s WHERE s.ParishId = @ParishId AND s.Code = r.Code AND s.IsDeleted = 0) THEN 4 ELSE 0 END
                   + CASE WHEN r.FirstName IS NULL THEN 8 ELSE 0 END
                   + CASE WHEN r.LastName IS NULL THEN 16 ELSE 0 END
                   + CASE WHEN LEN(r.FirstName) > 100 OR LEN(r.MiddleName) > 100 OR LEN(r.LastName) > 100 THEN 32 ELSE 0 END
                   + CASE WHEN r.Prefix IS NOT NULL AND px.Id IS NULL THEN 64 ELSE 0 END
                   + CASE WHEN g.Value IS NULL THEN 128 ELSE 0 END
                   + CASE WHEN r.DateOfBirth IS NULL THEN 256 WHEN d.Value IS NULL THEN 512 WHEN d.Value > @Today THEN 1024 ELSE 0 END
                   + CASE WHEN r.BloodGroup IS NULL THEN 2048 WHEN bg.Id IS NULL THEN 4096 ELSE 0 END
                   + CASE WHEN r.MissionParish IS NOT NULL AND mp.Id IS NULL THEN 8192 ELSE 0 END
                   + CASE WHEN r.Mobile IS NULL THEN 16384 WHEN ph.IsValid = 0 THEN 32768 ELSE 0 END
                   + CASE WHEN r.Email IS NOT NULL AND (LEN(r.Email) > 255 OR r.Email NOT LIKE N'_%@%_' OR r.Email LIKE N'%@%@%') THEN 65536 ELSE 0 END
                   + CASE WHEN r.AddressLine1 IS NULL THEN 131072 ELSE 0 END
                   + CASE WHEN LEN(r.AddressLine1) > 150 OR LEN(r.AddressLine2) > 150 THEN 262144 ELSE 0 END
                   + CASE WHEN r.City IS NULL THEN 524288 WHEN LEN(r.City) > 50 THEN 1048576 ELSE 0 END
                   + CASE WHEN r.Country IS NULL THEN 2097152 WHEN co.Id IS NULL THEN 4194304 ELSE 0 END
                   + CASE WHEN co.Id IS NULL THEN 0 WHEN r.State IS NULL AND co.HasStates = 1 THEN 8388608 WHEN r.State IS NOT NULL AND st.Id IS NULL THEN 16777216 ELSE 0 END
                   + CASE WHEN r.ZipCode IS NULL THEN 33554432 WHEN LEN(r.ZipCode) > 20 THEN 67108864
                          WHEN co.Id = @UnitedStatesId AND r.ZipCode NOT LIKE N'[0-9][0-9][0-9][0-9][0-9]' AND r.ZipCode NOT LIKE N'[0-9][0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9]' THEN 134217728 ELSE 0 END
                   + CASE WHEN r.LoginEmail IS NULL THEN 268435456
                          WHEN LEN(r.LoginEmail) > 255 OR r.LoginEmail NOT LIKE N'_%@%_' OR r.LoginEmail LIKE N'%@%@%' THEN 536870912
                          WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Email = r.LoginEmail AND u.IsDeleted = 0) THEN 1073741824 ELSE 0 END
                   + CASE WHEN r.Password IS NULL THEN CAST(2147483648 AS bigint) WHEN pw.IsValid = 0 THEN CAST(4294967296 AS bigint) ELSE 0 END
            FROM @Rows AS r
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.Prefix AS x WHERE x.Name = r.Prefix AND x.IsActive = 1 ORDER BY x.Id) AS px
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.BloodGroup AS x WHERE (x.Name = r.BloodGroup OR x.Code = r.BloodGroup) AND x.IsActive = 1 ORDER BY x.Id) AS bg
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.Parish AS x WHERE x.MainParishId = @ParishId AND x.IsDeleted = 0 AND x.Name = r.MissionParish ORDER BY x.Id) AS mp
                 OUTER APPLY (SELECT TOP (1) x.Id, CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS y WHERE y.CountryId = x.Id AND y.IsActive = 1) THEN 1 ELSE 0 END AS HasStates
                              FROM dbo.Country AS x WHERE x.Name = r.Country AND x.IsActive = 1 ORDER BY x.Id) AS co
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.State AS x WHERE x.CountryId = co.Id AND (x.Name = r.State OR x.Code = r.State) AND x.IsActive = 1 ORDER BY x.Id) AS st
                 CROSS APPLY (SELECT CAST(CASE r.Gender WHEN N'Male' THEN 0 WHEN N'Female' THEN 1 END AS tinyint) AS Value) AS g
                 CROSS APPLY (SELECT CASE WHEN r.DateOfBirth LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, r.DateOfBirth, 23) END AS Value) AS d
                 CROSS APPLY (SELECT CASE WHEN LEN(r.Mobile) <= 20 AND r.Mobile NOT LIKE N'%[^0-9+(). -]%'
                                           AND DATALENGTH(TRANSLATE(r.Mobile, N'0123456789', N'##########')) - DATALENGTH(REPLACE(TRANSLATE(r.Mobile, N'0123456789', N'##########'), N'#', N'')) >= 20
                                          THEN 1 ELSE 0 END AS IsValid) AS ph
                 CROSS APPLY (SELECT CASE WHEN DATALENGTH(r.Password) BETWEEN 16 AND 80
                                           AND r.Password COLLATE Latin1_General_BIN LIKE N'%[A-Z]%' AND r.Password COLLATE Latin1_General_BIN LIKE N'%[a-z]%'
                                           AND r.Password COLLATE Latin1_General_BIN LIKE N'%[0-9]%' AND r.Password COLLATE Latin1_General_BIN LIKE N'%[^A-Za-z0-9]%'
                                          THEN 1 ELSE 0 END AS IsValid) AS pw;

            CLOSE SYMMETRIC KEY PasswordKey;

            -- A code or a sign-in e-mail typed on two rows of the file.
            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY Code) AS Uses FROM Parish.StaffImportRow WHERE BatchId = @BatchId AND Code IS NOT NULL AND @IsAutoCode = 0)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 4 WHERE Uses > 1;

            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY LoginEmail) AS Uses FROM Parish.StaffImportRow WHERE BatchId = @BatchId AND LoginEmail IS NOT NULL)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 1073741824 WHERE Uses > 1;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SET @ActionId = 4;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @Total int, @Valid int, @LastNumber int;
        DECLARE @Logins TABLE (RowNo int NOT NULL PRIMARY KEY, UserId int NOT NULL);

        BEGIN TRY
            BEGIN TRANSACTION;

            -- The pending upload, locked: a new upload of the parish waits until this confirm ends.
            IF @DioceseId IS NULL OR NOT EXISTS (SELECT 1 FROM Parish.ImportBatch WITH (UPDLOCK, HOLDLOCK) WHERE Id = @BatchId AND ParishId = @ParishId AND Kind = @Kind)
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result, 0 AS Imported, 0 AS Skipped;
                RETURN;
            END

            -- Saves made since the upload: a code or a sign-in e-mail taken in the meantime skips the row.
            UPDATE r
            SET r.ErrorFlags = r.ErrorFlags
                               | CASE WHEN @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Staff AS s WHERE s.ParishId = @ParishId AND s.Code = r.Code AND s.IsDeleted = 0) THEN 4 ELSE 0 END
                               | CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Email = r.LoginEmail AND u.IsDeleted = 0) THEN 1073741824 ELSE 0 END
            FROM Parish.StaffImportRow AS r WITH (UPDLOCK)
            WHERE r.BatchId = @BatchId AND r.ErrorFlags = 0;

            SELECT @Total = COUNT(1), @Valid = ISNULL(SUM(CASE WHEN ErrorFlags = 0 THEN 1 ELSE 0 END), 0) FROM Parish.StaffImportRow WHERE BatchId = @BatchId;

            IF @Valid = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result, 0 AS Imported, @Total AS Skipped;
                RETURN;
            END

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @LastNumber = LastNumber = LastNumber + @Valid
                WHERE ParishId = @ParishId AND CodeKind = @StaffKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @LastNumber = @Valid;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @StaffKind, @LastNumber);
                END
            END

            MERGE dbo.UserDetails AS target
            USING (SELECT RowNo, LoginEmail, PasswordEncrypted, FirstName, LastName, GenderValue FROM Parish.StaffImportRow WHERE BatchId = @BatchId AND ErrorFlags = 0) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasParishPortalAccess, Gender, CreatedBy)
                VALUES (@DioceseId, @ParishId, source.LoginEmail, source.PasswordEncrypted, source.FirstName, source.LastName, @StaffRoleId, 1, 0, 0, 1, source.GenderValue, @UserId)
            OUTPUT source.RowNo, inserted.Id INTO @Logins (RowNo, UserId);

            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy)
            SELECT UserId, @StaffRoleId, @UserId FROM @Logins;

            INSERT INTO Parish.UserProfile (UserId, Mobile, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingCountryId, MailingZipCode, IsPhysicalSameAsMailing,
                                            PhysicalAddressLine1, PhysicalAddressLine2, PhysicalCity, PhysicalStateId, PhysicalCountryId, PhysicalZipCode, CreatedBy)
            SELECT l.UserId, r.Mobile, r.AddressLine1, r.AddressLine2, r.City, r.StateId, r.CountryId, r.ZipCode, 1,
                   r.AddressLine1, r.AddressLine2, r.City, r.StateId, r.CountryId, r.ZipCode, @UserId
            FROM @Logins AS l
                 INNER JOIN Parish.StaffImportRow AS r ON r.BatchId = @BatchId AND r.RowNo = l.RowNo;

            INSERT INTO Parish.Staff (UserId, ParishId, Code, PrefixId, MiddleName, DateOfBirth, BloodGroupId, MissionParishId, ContactEmail, CreatedBy)
            SELECT l.UserId, @ParishId,
                   CASE WHEN @IsAutoCode = 1 THEN ISNULL(@StaffPrefix, N'') + CAST(@LastNumber - @Valid + ROW_NUMBER() OVER (ORDER BY l.RowNo) AS nvarchar(10)) ELSE r.Code END,
                   r.PrefixId, r.MiddleName, r.DateOfBirthValue, r.BloodGroupId, r.MissionParishId, r.Email, @UserId
            FROM @Logins AS l
                 INNER JOIN Parish.StaffImportRow AS r ON r.BatchId = @BatchId AND r.RowNo = l.RowNo;

            DELETE FROM Parish.ImportBatch WHERE Id = @BatchId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Valid AS Imported, @Total - @Valid AS Skipped;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DELETE FROM Parish.ImportBatch WHERE ParishId = @ParishId AND Kind = @Kind;
        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT b.Id AS BatchId, b.FileName, b.CreatedAt AS UploadedAt, CONCAT_WS(N' ', u.FirstName, u.LastName) AS UploadedBy, ISNULL(@IsAutoCode, 1) AS IsAutoCode,
               (SELECT COUNT(1) FROM Parish.StaffImportRow AS r WHERE r.BatchId = b.Id) AS TotalRows,
               (SELECT COUNT(1) FROM Parish.StaffImportRow AS r WHERE r.BatchId = b.Id AND r.HasError = 1) AS ErrorRows
        FROM Parish.ImportBatch AS b
             LEFT JOIN dbo.UserDetails AS u ON u.Id = b.CreatedBy
        WHERE b.ParishId = @ParishId AND b.Kind = @Kind;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @PendingId int = (SELECT Id FROM Parish.ImportBatch WHERE ParishId = @ParishId AND Kind = @Kind);
        DECLARE @Prefix nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        SELECT r.RowNo, r.Code, r.Prefix, r.FirstName, r.MiddleName, r.LastName, r.Gender, r.DateOfBirth, r.BloodGroup, r.MissionParish, r.Mobile, r.Email,
               r.AddressLine1, r.AddressLine2, r.City, r.State, r.ZipCode, r.Country, r.LoginEmail, r.ErrorFlags
        FROM Parish.StaffImportRow AS r
        WHERE r.BatchId = @PendingId
          AND (@HasErrors IS NULL OR r.HasError = @HasErrors)
          AND (@Prefix IS NULL OR r.LastName LIKE @Prefix OR r.FirstName LIKE @Prefix OR r.LoginEmail LIKE @Prefix)
        ORDER BY CASE WHEN @SortDescending = 1 THEN r.RowNo END DESC, r.RowNo
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StaffImportRow AS r
        WHERE r.BatchId = @PendingId
          AND (@HasErrors IS NULL OR r.HasError = @HasErrors)
          AND (@Prefix IS NULL OR r.LastName LIKE @Prefix OR r.FirstName LIKE @Prefix OR r.LoginEmail LIKE @Prefix)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT Id, Name FROM dbo.Prefix WHERE IsActive = 1 ORDER BY Name;
        SELECT Id, Name FROM dbo.BloodGroup WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM dbo.Parish WHERE MainParishId = @ParishId AND IsDeleted = 0 ORDER BY Name;
        SELECT Id, Name FROM dbo.Country WHERE IsActive = 1 ORDER BY Name;
        SELECT s.Id, s.Name FROM dbo.State AS s INNER JOIN dbo.Country AS c ON c.Id = s.CountryId AND c.IsActive = 1 WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
        SELECT ISNULL(@IsAutoCode, 1) AS IsAutoCode;
        RETURN;
    END
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_FamilyImport_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int                            = NULL,
    @BatchId        int                            = NULL,
    @FileName       nvarchar(255)                  = NULL,
    @Families       Parish.FamilyImportFamilyType  READONLY,
    @Members        Parish.FamilyImportMemberType  READONLY,
    @HasErrors      bit                            = NULL,
    @PageNumber     int                            = 1,
    @PageSize       int                            = 10,
    @Search         nvarchar(100)                  = NULL,
    @SortBy         nvarchar(50)                   = NULL,
    @SortDescending bit                            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Kind tinyint = 2, @MemberRoleId int = 10, @FamilyKind tinyint = 1, @MemberKind tinyint = 2, @UnitedStatesId int = 1, @MaxMembers int = 50;
    DECLARE @MemberHasError bigint = 268435456, @FamilyHasError bigint = 268435456;
    DECLARE @DioceseId int, @IsAutoCode bit, @FamilyPrefix nvarchar(30), @MemberPrefix nvarchar(30), @Today date = CAST(DATEADD(HOUR, 14, SYSUTCDATETIME()) AS date);

    SELECT @DioceseId = p.DioceseId, @IsAutoCode = ISNULL(ps.IsAutomaticCode, 1), @FamilyPrefix = ps.FamilyCodePrefix, @MemberPrefix = ps.MemberCodePrefix
    FROM dbo.Parish AS p
         LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
    WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

    IF @ActionId = 1
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS BatchId;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE b
            FROM Parish.ImportBatch AS b WITH (UPDLOCK, HOLDLOCK)
            WHERE b.ParishId = @ParishId AND b.Kind = @Kind;

            INSERT INTO Parish.ImportBatch (ParishId, Kind, FileName, CreatedBy) VALUES (@ParishId, @Kind, @FileName, @UserId);
            SET @BatchId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Parish.FamilyImportFamily (BatchId, RowNo, FamilyRef, Code, Name, HomePhone, Email, MissionParish, AddressLine1, AddressLine2, City, State, ZipCode, Country,
                                                   MissionParishId, StateId, CountryId, ErrorFlags)
            SELECT @BatchId, f.RowNo, LEFT(f.FamilyRef, 50), LEFT(f.Code, 20), LEFT(f.Name, 100), LEFT(f.HomePhone, 20), LEFT(f.Email, 255), LEFT(f.MissionParish, 250),
                   LEFT(f.AddressLine1, 255), LEFT(f.AddressLine2, 255), LEFT(f.City, 100), LEFT(f.State, 120), LEFT(f.ZipCode, 10), LEFT(f.Country, 120),
                   mp.Id, st.Id, co.Id,
                   CAST(0 AS bigint)
                   + CASE WHEN f.FamilyRef IS NULL THEN 1 WHEN LEN(f.FamilyRef) > 50 THEN 2 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND f.Code IS NULL THEN 8 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND LEN(f.Code) > 20 THEN 16 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Family AS x WHERE x.ParishId = @ParishId AND x.Code = f.Code AND x.IsDeleted = 0) THEN 32 ELSE 0 END
                   + CASE WHEN f.Name IS NULL THEN 64 WHEN LEN(f.Name) > 100 THEN 128 ELSE 0 END
                   + CASE WHEN f.HomePhone IS NULL THEN 256 WHEN ph.IsValid = 0 THEN 512 ELSE 0 END
                   + CASE WHEN f.Email IS NULL THEN 1024
                          WHEN LEN(f.Email) > 255 OR f.Email NOT LIKE N'_%@%_' OR f.Email LIKE N'%@%@%' THEN 2048
                          WHEN EXISTS (SELECT 1 FROM Parish.Family AS x WHERE x.Email = f.Email AND x.IsDeleted = 0) THEN 4096 ELSE 0 END
                   + CASE WHEN f.MissionParish IS NOT NULL AND mp.Id IS NULL THEN 8192 ELSE 0 END
                   + CASE WHEN f.AddressLine1 IS NULL THEN 16384 ELSE 0 END
                   + CASE WHEN LEN(f.AddressLine1) > 255 OR LEN(f.AddressLine2) > 255 THEN 32768 ELSE 0 END
                   + CASE WHEN f.City IS NULL THEN 65536 WHEN LEN(f.City) > 100 THEN 131072 ELSE 0 END
                   + CASE WHEN f.Country IS NULL THEN 262144 WHEN co.Id IS NULL THEN 524288 ELSE 0 END
                   + CASE WHEN co.Id IS NULL THEN 0 WHEN f.State IS NULL AND co.HasStates = 1 THEN 1048576 WHEN f.State IS NOT NULL AND st.Id IS NULL THEN 2097152 ELSE 0 END
                   + CASE WHEN f.ZipCode IS NULL THEN 4194304 WHEN LEN(f.ZipCode) > 10 THEN 8388608
                          WHEN co.Id = @UnitedStatesId AND f.ZipCode NOT LIKE N'[0-9][0-9][0-9][0-9][0-9]' AND f.ZipCode NOT LIKE N'[0-9][0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9]' THEN 16777216 ELSE 0 END
            FROM @Families AS f
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.Parish AS x WHERE x.MainParishId = @ParishId AND x.IsDeleted = 0 AND x.Name = f.MissionParish ORDER BY x.Id) AS mp
                 OUTER APPLY (SELECT TOP (1) x.Id, CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS y WHERE y.CountryId = x.Id AND y.IsActive = 1) THEN 1 ELSE 0 END AS HasStates
                              FROM dbo.Country AS x WHERE x.Name = f.Country AND x.IsActive = 1 ORDER BY x.Id) AS co
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.State AS x WHERE x.CountryId = co.Id AND (x.Name = f.State OR x.Code = f.State) AND x.IsActive = 1 ORDER BY x.Id) AS st
                 CROSS APPLY (SELECT CASE WHEN LEN(f.HomePhone) <= 20 AND f.HomePhone NOT LIKE N'%[^0-9+(). -]%'
                                           AND DATALENGTH(TRANSLATE(f.HomePhone, N'0123456789', N'##########')) - DATALENGTH(REPLACE(TRANSLATE(f.HomePhone, N'0123456789', N'##########'), N'#', N'')) >= 20
                                          THEN 1 ELSE 0 END AS IsValid) AS ph;

            OPEN SYMMETRIC KEY PasswordKey DECRYPTION BY CERTIFICATE PasswordCertificate;

            INSERT INTO Parish.FamilyImportMember (BatchId, RowNo, FamilyRef, Code, IsHead, Prefix, FirstName, MiddleName, LastName, DateOfBirth, Gender, Hispanic, Ethnicity,
                                                   Relationship, Email, Mobile, BloodGroup, MaritalStatus, SignInAccess, LoginEmail, FamilyRowNo, IsHeadValue, PrefixId,
                                                   DateOfBirthValue, GenderValue, IsHispanicValue, EthnicityId, RelationshipTypeId, BloodGroupId, MaritalStatusValue,
                                                   HasPortalAccess, PasswordEncrypted, ErrorFlags)
            SELECT @BatchId, m.RowNo, LEFT(m.FamilyRef, 50), LEFT(m.Code, 20), LEFT(m.IsHead, 10), LEFT(m.Prefix, 100), LEFT(m.FirstName, 100), LEFT(m.MiddleName, 100),
                   LEFT(m.LastName, 100), LEFT(m.DateOfBirth, 20), LEFT(m.Gender, 20), LEFT(m.Hispanic, 10), LEFT(m.Ethnicity, 100), LEFT(m.Relationship, 100),
                   LEFT(m.Email, 255), LEFT(m.Mobile, 20), LEFT(m.BloodGroup, 40), LEFT(m.MaritalStatus, 20), LEFT(m.SignInAccess, 10), LEFT(m.LoginEmail, 255),
                   fam.RowNo, ISNULL(hd.Value, 0), px.Id, d.Value, g.Value, hs.Value, et.Id, rt.Id, bg.Id, ms.Value, ISNULL(sa.Value, 0),
                   CASE WHEN sa.Value = 1 AND pw.IsValid = 1 THEN ENCRYPTBYKEY(KEY_GUID(N'PasswordKey'), CAST(m.Password AS nvarchar(40))) END,
                   CAST(0 AS bigint)
                   + CASE WHEN m.FamilyRef IS NULL THEN 1 WHEN fam.RowNo IS NULL THEN 2 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND m.Code IS NULL THEN 4 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND LEN(m.Code) > 20 THEN 8 ELSE 0 END
                   + CASE WHEN @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Member AS x WHERE x.ParishId = @ParishId AND x.Code = m.Code AND x.IsDeleted = 0) THEN 16 ELSE 0 END
                   + CASE WHEN (m.IsHead IS NOT NULL AND hd.Value IS NULL) OR (m.Hispanic IS NOT NULL AND hs.Value IS NULL) OR (m.SignInAccess IS NOT NULL AND sa.Value IS NULL) THEN 32 ELSE 0 END
                   + CASE WHEN m.Prefix IS NOT NULL AND px.Id IS NULL THEN 64 ELSE 0 END
                   + CASE WHEN m.FirstName IS NULL THEN 128 ELSE 0 END
                   + CASE WHEN m.LastName IS NULL THEN 256 ELSE 0 END
                   + CASE WHEN LEN(m.FirstName) > 100 OR LEN(m.MiddleName) > 100 OR LEN(m.LastName) > 100 THEN 512 ELSE 0 END
                   + CASE WHEN m.DateOfBirth IS NULL THEN 1024 WHEN d.Value IS NULL THEN 2048 WHEN d.Value > @Today THEN 4096 ELSE 0 END
                   + CASE WHEN g.Value IS NULL THEN 8192 ELSE 0 END
                   + CASE WHEN m.Ethnicity IS NULL THEN 16384 WHEN et.Id IS NULL THEN 32768 ELSE 0 END
                   + CASE WHEN m.Relationship IS NULL THEN 65536 WHEN rt.Id IS NULL THEN 131072 ELSE 0 END
                   + CASE WHEN m.Email IS NOT NULL AND (LEN(m.Email) > 255 OR m.Email NOT LIKE N'_%@%_' OR m.Email LIKE N'%@%@%') THEN 262144 ELSE 0 END
                   + CASE WHEN m.Mobile IS NULL THEN 524288 WHEN ph.IsValid = 0 THEN 1048576 ELSE 0 END
                   + CASE WHEN m.BloodGroup IS NULL THEN 2097152 WHEN bg.Id IS NULL THEN 4194304 ELSE 0 END
                   + CASE WHEN m.MaritalStatus IS NOT NULL AND ms.Value IS NULL THEN 8388608 ELSE 0 END
                   + CASE WHEN sa.Value = 1 AND (m.LoginEmail IS NULL OR m.Password IS NULL) THEN 16777216 ELSE 0 END
                   + CASE WHEN sa.Value = 1 AND m.LoginEmail IS NOT NULL AND (LEN(m.LoginEmail) > 255 OR m.LoginEmail NOT LIKE N'_%@%_' OR m.LoginEmail LIKE N'%@%@%') THEN 33554432
                          WHEN sa.Value = 1 AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Email = m.LoginEmail AND u.IsDeleted = 0) THEN 67108864 ELSE 0 END
                   + CASE WHEN sa.Value = 1 AND m.Password IS NOT NULL AND pw.IsValid = 0 THEN 134217728 ELSE 0 END
            FROM @Members AS m
                 OUTER APPLY (SELECT MIN(x.RowNo) AS RowNo FROM Parish.FamilyImportFamily AS x WHERE x.BatchId = @BatchId AND x.FamilyRef = m.FamilyRef) AS fam
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.Prefix AS x WHERE x.Name = m.Prefix AND x.IsActive = 1 ORDER BY x.Id) AS px
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.Ethnicity AS x WHERE x.Name = m.Ethnicity AND x.IsActive = 1 ORDER BY x.Id) AS et
                 OUTER APPLY (SELECT TOP (1) x.Id FROM Parish.RelationshipType AS x WHERE x.Name = m.Relationship AND x.IsActive = 1 ORDER BY x.Id) AS rt
                 OUTER APPLY (SELECT TOP (1) x.Id FROM dbo.BloodGroup AS x WHERE (x.Name = m.BloodGroup OR x.Code = m.BloodGroup) AND x.IsActive = 1 ORDER BY x.Id) AS bg
                 CROSS APPLY (SELECT CAST(CASE m.IsHead WHEN N'Yes' THEN 1 WHEN N'No' THEN 0 END AS bit) AS Value) AS hd
                 CROSS APPLY (SELECT CAST(CASE m.Hispanic WHEN N'Yes' THEN 1 WHEN N'No' THEN 0 END AS bit) AS Value) AS hs
                 CROSS APPLY (SELECT CAST(CASE WHEN m.SignInAccess IS NULL THEN 0 WHEN m.SignInAccess = N'Yes' THEN 1 WHEN m.SignInAccess = N'No' THEN 0 END AS bit) AS Value) AS sa
                 CROSS APPLY (SELECT CAST(CASE m.Gender WHEN N'Male' THEN 0 WHEN N'Female' THEN 1 END AS tinyint) AS Value) AS g
                 CROSS APPLY (SELECT CAST(CASE m.MaritalStatus WHEN N'Single' THEN 1 WHEN N'Married' THEN 2 END AS tinyint) AS Value) AS ms
                 CROSS APPLY (SELECT CASE WHEN m.DateOfBirth LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, m.DateOfBirth, 23) END AS Value) AS d
                 CROSS APPLY (SELECT CASE WHEN LEN(m.Mobile) <= 20 AND m.Mobile NOT LIKE N'%[^0-9+(). -]%'
                                           AND DATALENGTH(TRANSLATE(m.Mobile, N'0123456789', N'##########')) - DATALENGTH(REPLACE(TRANSLATE(m.Mobile, N'0123456789', N'##########'), N'#', N'')) >= 20
                                          THEN 1 ELSE 0 END AS IsValid) AS ph
                 CROSS APPLY (SELECT CASE WHEN DATALENGTH(m.Password) BETWEEN 16 AND 80
                                           AND m.Password COLLATE Latin1_General_BIN LIKE N'%[A-Z]%' AND m.Password COLLATE Latin1_General_BIN LIKE N'%[a-z]%'
                                           AND m.Password COLLATE Latin1_General_BIN LIKE N'%[0-9]%' AND m.Password COLLATE Latin1_General_BIN LIKE N'%[^A-Za-z0-9]%'
                                          THEN 1 ELSE 0 END AS IsValid) AS pw;

            CLOSE SYMMETRIC KEY PasswordKey;

            -- Values that must be unique in the file.
            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY FamilyRef) AS Uses FROM Parish.FamilyImportFamily WHERE BatchId = @BatchId AND FamilyRef IS NOT NULL)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 4 WHERE Uses > 1;

            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY Code) AS Uses FROM Parish.FamilyImportFamily WHERE BatchId = @BatchId AND Code IS NOT NULL AND @IsAutoCode = 0)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 32 WHERE Uses > 1;

            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY Email) AS Uses FROM Parish.FamilyImportFamily WHERE BatchId = @BatchId AND Email IS NOT NULL)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 4096 WHERE Uses > 1;

            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY Code) AS Uses FROM Parish.FamilyImportMember WHERE BatchId = @BatchId AND Code IS NOT NULL AND @IsAutoCode = 0)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 16 WHERE Uses > 1;

            WITH Repeated AS (SELECT ErrorFlags, COUNT(1) OVER (PARTITION BY LoginEmail) AS Uses FROM Parish.FamilyImportMember WHERE BatchId = @BatchId AND HasPortalAccess = 1 AND LoginEmail IS NOT NULL)
            UPDATE Repeated SET ErrorFlags = ErrorFlags | 67108864 WHERE Uses > 1;

            -- The members of each family: at least one, at most fifty, at most one head.
            UPDATE f
            SET f.ErrorFlags = f.ErrorFlags
                               | CASE WHEN c.Members = 0 THEN 33554432 ELSE 0 END
                               | CASE WHEN c.Members > @MaxMembers THEN 67108864 ELSE 0 END
                               | CASE WHEN c.Heads > 1 THEN 134217728 ELSE 0 END
            FROM Parish.FamilyImportFamily AS f
                 CROSS APPLY (SELECT COUNT(1) AS Members, ISNULL(SUM(CAST(m.IsHeadValue AS int)), 0) AS Heads
                              FROM Parish.FamilyImportMember AS m WHERE m.BatchId = @BatchId AND m.FamilyRowNo = f.RowNo) AS c
            WHERE f.BatchId = @BatchId;

            -- A family is imported whole: a family row without an error of its own is marked when a member has one, then a member row without an error of its own
            -- is marked when its family is not imported (its own error or another member's).
            UPDATE f SET f.ErrorFlags = f.ErrorFlags | @MemberHasError
            FROM Parish.FamilyImportFamily AS f
            WHERE f.BatchId = @BatchId AND f.ErrorFlags = 0
              AND EXISTS (SELECT 1 FROM Parish.FamilyImportMember AS m WHERE m.BatchId = @BatchId AND m.FamilyRowNo = f.RowNo AND m.ErrorFlags <> 0);

            UPDATE m SET m.ErrorFlags = m.ErrorFlags | @FamilyHasError
            FROM Parish.FamilyImportMember AS m
                 INNER JOIN Parish.FamilyImportFamily AS f ON f.BatchId = m.BatchId AND f.RowNo = m.FamilyRowNo
            WHERE m.BatchId = @BatchId AND m.ErrorFlags = 0 AND f.ErrorFlags <> 0;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SET @ActionId = 4;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @TotalFamilies int, @TotalMembers int, @ValidFamilies int, @ValidMembers int, @LastFamily int, @LastMember int;
        DECLARE @FamilyMap TABLE (RowNo int NOT NULL PRIMARY KEY, FamilyId int NOT NULL);
        DECLARE @Logins TABLE (RowNo int NOT NULL PRIMARY KEY, UserId int NOT NULL);
        DECLARE @Saved TABLE (RowNo int NOT NULL PRIMARY KEY, MemberId int NOT NULL, FamilyId int NOT NULL, IsHead bit NOT NULL);

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @DioceseId IS NULL OR NOT EXISTS (SELECT 1 FROM Parish.ImportBatch WITH (UPDLOCK, HOLDLOCK) WHERE Id = @BatchId AND ParishId = @ParishId AND Kind = @Kind)
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result, 0 AS ImportedFamilies, 0 AS ImportedMembers, 0 AS SkippedFamilies, 0 AS SkippedMembers;
                RETURN;
            END

            -- Saves made since the upload: a code or an e-mail taken in the meantime skips the row and, with it, its whole family.
            UPDATE f
            SET f.ErrorFlags = f.ErrorFlags
                               | CASE WHEN @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Family AS x WHERE x.ParishId = @ParishId AND x.Code = f.Code AND x.IsDeleted = 0) THEN 32 ELSE 0 END
                               | CASE WHEN EXISTS (SELECT 1 FROM Parish.Family AS x WHERE x.Email = f.Email AND x.IsDeleted = 0) THEN 4096 ELSE 0 END
            FROM Parish.FamilyImportFamily AS f WITH (UPDLOCK)
            WHERE f.BatchId = @BatchId AND f.ErrorFlags = 0;

            UPDATE m
            SET m.ErrorFlags = m.ErrorFlags
                               | CASE WHEN @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Member AS x WHERE x.ParishId = @ParishId AND x.Code = m.Code AND x.IsDeleted = 0) THEN 16 ELSE 0 END
                               | CASE WHEN m.HasPortalAccess = 1 AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Email = m.LoginEmail AND u.IsDeleted = 0) THEN 67108864 ELSE 0 END
            FROM Parish.FamilyImportMember AS m WITH (UPDLOCK)
            WHERE m.BatchId = @BatchId AND m.ErrorFlags = 0;

            UPDATE f SET f.ErrorFlags = f.ErrorFlags | @MemberHasError
            FROM Parish.FamilyImportFamily AS f
            WHERE f.BatchId = @BatchId AND f.ErrorFlags = 0
              AND EXISTS (SELECT 1 FROM Parish.FamilyImportMember AS m WHERE m.BatchId = @BatchId AND m.FamilyRowNo = f.RowNo AND m.ErrorFlags <> 0);

            UPDATE m SET m.ErrorFlags = m.ErrorFlags | @FamilyHasError
            FROM Parish.FamilyImportMember AS m
                 INNER JOIN Parish.FamilyImportFamily AS f ON f.BatchId = m.BatchId AND f.RowNo = m.FamilyRowNo
            WHERE m.BatchId = @BatchId AND m.ErrorFlags = 0 AND f.ErrorFlags <> 0;

            SELECT @TotalFamilies = COUNT(1), @ValidFamilies = ISNULL(SUM(CASE WHEN ErrorFlags = 0 THEN 1 ELSE 0 END), 0) FROM Parish.FamilyImportFamily WHERE BatchId = @BatchId;
            SELECT @TotalMembers = COUNT(1), @ValidMembers = ISNULL(SUM(CASE WHEN ErrorFlags = 0 THEN 1 ELSE 0 END), 0) FROM Parish.FamilyImportMember WHERE BatchId = @BatchId;

            IF @ValidFamilies = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result, 0 AS ImportedFamilies, 0 AS ImportedMembers, @TotalFamilies AS SkippedFamilies, @TotalMembers AS SkippedMembers;
                RETURN;
            END

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @LastFamily = LastNumber = LastNumber + @ValidFamilies
                WHERE ParishId = @ParishId AND CodeKind = @FamilyKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @LastFamily = @ValidFamilies;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @FamilyKind, @LastFamily);
                END

                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @LastMember = LastNumber = LastNumber + @ValidMembers
                WHERE ParishId = @ParishId AND CodeKind = @MemberKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @LastMember = @ValidMembers;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @MemberKind, @LastMember);
                END
            END

            MERGE Parish.Family AS target
            USING (SELECT f.RowNo, f.Name, f.HomePhone, f.Email, f.MissionParishId, f.AddressLine1, f.AddressLine2, f.City, f.StateId, f.ZipCode, f.CountryId,
                          CASE WHEN @IsAutoCode = 1 THEN ISNULL(@FamilyPrefix, N'') + CAST(@LastFamily - @ValidFamilies + ROW_NUMBER() OVER (ORDER BY f.RowNo) AS nvarchar(10)) ELSE f.Code END AS Code
                   FROM Parish.FamilyImportFamily AS f
                   WHERE f.BatchId = @BatchId AND f.ErrorFlags = 0) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (ParishId, MissionParishId, Code, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical, IsActive, CreatedBy)
                VALUES (@ParishId, source.MissionParishId, source.Code, source.Name, source.HomePhone, source.Email, source.AddressLine1, source.AddressLine2, source.City,
                        source.StateId, source.ZipCode, source.CountryId, 1, 1, @UserId)
            OUTPUT source.RowNo, inserted.Id INTO @FamilyMap (RowNo, FamilyId);

            MERGE dbo.UserDetails AS target
            USING (SELECT m.RowNo, m.LoginEmail, m.PasswordEncrypted, m.FirstName, m.LastName, m.GenderValue
                   FROM Parish.FamilyImportMember AS m
                   WHERE m.BatchId = @BatchId AND m.ErrorFlags = 0 AND m.HasPortalAccess = 1) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasParishPortalAccess, Gender, CreatedBy)
                VALUES (@DioceseId, @ParishId, source.LoginEmail, source.PasswordEncrypted, source.FirstName, source.LastName, @MemberRoleId, 1, 0, 0, 1, source.GenderValue, @UserId)
            OUTPUT source.RowNo, inserted.Id INTO @Logins (RowNo, UserId);

            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy)
            SELECT UserId, @MemberRoleId, @UserId FROM @Logins;

            MERGE Parish.Member AS target
            USING (SELECT m.RowNo, fm.FamilyId, l.UserId, m.IsHeadValue, m.PrefixId, m.FirstName, m.MiddleName, m.LastName, m.DateOfBirthValue, m.GenderValue, m.IsHispanicValue,
                          m.EthnicityId, m.RelationshipTypeId, m.Email, m.Mobile, m.BloodGroupId, m.MaritalStatusValue, m.HasPortalAccess,
                          CASE WHEN @IsAutoCode = 1 THEN ISNULL(@MemberPrefix, N'') + CAST(@LastMember - @ValidMembers + ROW_NUMBER() OVER (ORDER BY m.FamilyRowNo, m.RowNo) AS nvarchar(10)) ELSE m.Code END AS Code
                   FROM Parish.FamilyImportMember AS m
                        INNER JOIN @FamilyMap AS fm ON fm.RowNo = m.FamilyRowNo
                        LEFT JOIN @Logins AS l ON l.RowNo = m.RowNo
                   WHERE m.BatchId = @BatchId AND m.ErrorFlags = 0) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (ParishId, FamilyId, UserId, Code, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, Gender, IsHispanic, EthnicityId, RelationshipTypeId, Email, Mobile,
                        BloodGroupId, MaritalStatus, HasPortalAccess, IsActive, CreatedBy)
                VALUES (@ParishId, source.FamilyId, source.UserId, source.Code, source.PrefixId, source.FirstName, source.MiddleName, source.LastName, source.DateOfBirthValue,
                        source.GenderValue, source.IsHispanicValue, source.EthnicityId, source.RelationshipTypeId, source.Email, source.Mobile, source.BloodGroupId,
                        source.MaritalStatusValue, source.HasPortalAccess, 1, @UserId)
            OUTPUT source.RowNo, inserted.Id, source.FamilyId, source.IsHeadValue INTO @Saved (RowNo, MemberId, FamilyId, IsHead);

            INSERT INTO Parish.MemberSacrament (MemberId, UpdatedBy)
            SELECT MemberId, @UserId FROM @Saved;

            UPDATE f
            SET f.HeadMemberId = h.MemberId
            FROM Parish.Family AS f
                 INNER JOIN (SELECT FamilyId, MemberId, ROW_NUMBER() OVER (PARTITION BY FamilyId ORDER BY IsHead DESC, RowNo) AS Position FROM @Saved) AS h
                         ON h.FamilyId = f.Id AND h.Position = 1;

            DELETE FROM Parish.ImportBatch WHERE Id = @BatchId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @ValidFamilies AS ImportedFamilies, @ValidMembers AS ImportedMembers, @TotalFamilies - @ValidFamilies AS SkippedFamilies,
                   @TotalMembers - @ValidMembers AS SkippedMembers;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DELETE FROM Parish.ImportBatch WHERE ParishId = @ParishId AND Kind = @Kind;
        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT b.Id AS BatchId, b.FileName, b.CreatedAt AS UploadedAt, CONCAT_WS(N' ', u.FirstName, u.LastName) AS UploadedBy, ISNULL(@IsAutoCode, 1) AS IsAutoCode,
               (SELECT COUNT(1) FROM Parish.FamilyImportFamily AS f WHERE f.BatchId = b.Id) AS TotalFamilies,
               (SELECT COUNT(1) FROM Parish.FamilyImportFamily AS f WHERE f.BatchId = b.Id AND f.HasError = 1) AS FamilyErrorRows,
               (SELECT COUNT(1) FROM Parish.FamilyImportMember AS m WHERE m.BatchId = b.Id) AS TotalMembers,
               (SELECT COUNT(1) FROM Parish.FamilyImportMember AS m WHERE m.BatchId = b.Id AND m.HasError = 1) AS MemberErrorRows
        FROM Parish.ImportBatch AS b
             LEFT JOIN dbo.UserDetails AS u ON u.Id = b.CreatedBy
        WHERE b.ParishId = @ParishId AND b.Kind = @Kind;
        RETURN;
    END

    IF @ActionId = 5 OR @ActionId = 7
    BEGIN
        DECLARE @PendingId int = (SELECT Id FROM Parish.ImportBatch WHERE ParishId = @ParishId AND Kind = @Kind);
        DECLARE @Prefix nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        IF @ActionId = 5
        BEGIN
            SELECT f.RowNo, f.FamilyRef, f.Code, f.Name, f.HomePhone, f.Email, f.MissionParish, f.AddressLine1, f.AddressLine2, f.City, f.State, f.ZipCode, f.Country, f.ErrorFlags
            FROM Parish.FamilyImportFamily AS f
            WHERE f.BatchId = @PendingId
              AND (@HasErrors IS NULL OR f.HasError = @HasErrors)
              AND (@Prefix IS NULL OR f.Name LIKE @Prefix OR f.FamilyRef LIKE @Prefix)
            ORDER BY CASE WHEN @SortDescending = 1 THEN f.RowNo END DESC, f.RowNo
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount
            FROM Parish.FamilyImportFamily AS f
            WHERE f.BatchId = @PendingId
              AND (@HasErrors IS NULL OR f.HasError = @HasErrors)
              AND (@Prefix IS NULL OR f.Name LIKE @Prefix OR f.FamilyRef LIKE @Prefix)
            OPTION (RECOMPILE);
            RETURN;
        END

        SELECT m.RowNo, m.FamilyRef, m.Code, m.IsHead, m.Prefix, m.FirstName, m.MiddleName, m.LastName, m.DateOfBirth, m.Gender, m.Hispanic, m.Ethnicity, m.Relationship,
               m.Email, m.Mobile, m.BloodGroup, m.MaritalStatus, m.SignInAccess, m.LoginEmail, m.ErrorFlags
        FROM Parish.FamilyImportMember AS m
        WHERE m.BatchId = @PendingId
          AND (@HasErrors IS NULL OR m.HasError = @HasErrors)
          AND (@Prefix IS NULL OR m.LastName LIKE @Prefix OR m.FirstName LIKE @Prefix OR m.FamilyRef LIKE @Prefix)
        ORDER BY CASE WHEN @SortDescending = 1 THEN m.RowNo END DESC, m.RowNo
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.FamilyImportMember AS m
        WHERE m.BatchId = @PendingId
          AND (@HasErrors IS NULL OR m.HasError = @HasErrors)
          AND (@Prefix IS NULL OR m.LastName LIKE @Prefix OR m.FirstName LIKE @Prefix OR m.FamilyRef LIKE @Prefix)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT Id, Name FROM dbo.Prefix WHERE IsActive = 1 ORDER BY Name;
        SELECT Id, Name FROM dbo.BloodGroup WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM dbo.Parish WHERE MainParishId = @ParishId AND IsDeleted = 0 ORDER BY Name;
        SELECT Id, Name FROM dbo.Country WHERE IsActive = 1 ORDER BY Name;
        SELECT s.Id, s.Name FROM dbo.State AS s INNER JOIN dbo.Country AS c ON c.Id = s.CountryId AND c.IsActive = 1 WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
        SELECT Id, Name FROM dbo.Ethnicity WHERE IsActive = 1 ORDER BY Name;
        SELECT Id, Name FROM Parish.RelationshipType WHERE IsActive = 1 ORDER BY Name;
        SELECT ISNULL(@IsAutoCode, 1) AS IsAutoCode;
        RETURN;
    END
END
GO
