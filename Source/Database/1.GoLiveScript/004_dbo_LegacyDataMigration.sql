-- One-time: copies dioceses, vicariates / deaneries, parishes, diocese users and clergy from the legacy database into the new one.
-- Run 003_dbo_ClearChurchData.sql first when the database must start clean. Owner decisions of 2026-11-18 and 2026-11-19
-- (Doc/Migration/DataMigration/README.md): every diocese and every live parish is migrated (IsCustomer is ignored); a legacy value is kept
-- exactly as it is; NO e-mail is ever generated (an empty legacy e-mail, or one an earlier row already holds, stays empty: scripts 121 and
-- 122 make the e-mail columns optional); only a parish code gets a placeholder (MIG-{id}) when it is empty or already used in the diocese, as
-- the column is required; only Diocese.Clergy become parish-portal users; every diocese user gets the Staff role; every migrated
-- user gets the default password typed in the SETTINGS block below; Parish.PastorId is filled where the legacy pastor belongs to the
-- parish's diocese. Every migrated diocese and parish also gets a default administrator account (owner decision 2026-11-19, section 6),
-- so the Acutis portal's "Sign In As" works for it: the only generated e-mails, {account id}@{diocese or parish name}.com.
--
-- Source: the legacy database optionccom (read only: nothing is changed or deleted there). Target: optionccom_parish. Same server.
--
-- HOW TO RUN (SQL Server Management Studio, after 2.Script has been applied (121 and 122 included) and AFTER A BACKUP):
--   0. Run 003_dbo_ClearChurchData.sql with @DryRun = 0 first: this script refuses to run over an earlier load.
--   1. Open this file and press Execute (DryRun 1): it does everything, shows the summary in the Results tab, then undoes everything.
--   2. Change Migration.DryRun to 0 and run it again: the data is saved.
-- Nothing to type on a command line. The SETTINGS block below holds the test switch and the default password (owner decision 2026-11-18).
-- Every migrated account shares the default password: each user must change it before real use.
-- Safe to run more than once: the Migration.*Map tables remember what was copied (old id -> new id), so only rows not yet copied are inserted.
-- Everything runs in ONE transaction: a failure leaves no partial data. Row-level outcomes (placeholders, skipped rows, unresolved links) are
-- written to Migration.Log (one RunId per run); the summary is printed and the legacy and new counts are compared before the commit.
--
-- Mapping rules (the column-level table is in the document above):
--   dbo.Diocese     <- dbo.Diocese (all rows). A diocese with the same name already in the target is reused (Outcome 'Matched'), never changed.
--                      Each inserted diocese also gets what the Acutis "add diocese" screen creates: a Diocese.DioceseSetting row and the
--                      default rights of ParishAcutis.DioceseDefaultRight in Diocese.ModuleRight (its administrator: see the administrators below).
--   dbo.Vicariate   <- Diocese.Vicariates (code VIC-{id}) and Diocese.Deaneries (code DEA-{id}); Parish.VicariateId comes from the deanery.
--                      Email is left empty (the legacy tables have none; script 121 makes the column optional).
--   dbo.Parish      <- Diocese.ParishList where IsDeleted = 0. Code = legacy ParishID and Email = legacy ParishEMail, as they are (trimmed).
--                      Email stays EMPTY when the legacy value is empty or already kept by an earlier parish (that case is logged with the
--                      legacy value). Code gets the placeholder MIG-{id} only when it is empty, longer than the column, or already kept by an
--                      earlier parish of the same diocese (the column is required). Required values the legacy table does not
--                      have: Patron 'To Be Updated', StartedOn / EstablishedOn 1900-01-01, Mobile '0000000000', address / city 'Not Available',
--                      zip '00000'. CombinedParishID is NOT mapped to MainParishId (it would hide the parish from the parish list): the legacy
--                      value goes to Notes and the row is logged 'Unresolved'.
--   dbo.UserDetails <- Diocese.Users (role 7 Staff, diocese portal access) and Diocese.Clergy (parish portal access when the clergy belongs to
--                      a parish of its own diocese; Bishop type gets diocese portal access). Clergy role: type 5 Bishop(4), type 4 Seminarian(35),
--                      pastor of a parish(6), a priest linked to a parish(12 Assistant Pastor), any other(8 Religious Men). The e-mail is the
--                      legacy value exactly as it is (diocese user: work e-mail, else home e-mail, else the user name when it is an e-mail
--                      address; clergy: Email) and stays EMPTY when the legacy record has none (owner decision 2026-11-19: no generated
--                      e-mail; script 121 makes the column optional). An e-mail used by several accounts stays on the first live account; the
--                      later accounts are left empty and logged 'Unresolved' with the legacy value. Every account also gets its dbo.UserRole row.
--   dbo.ParishClergy <- every Assistant Pastor account and its parish (the place the parish screens show the assistant pastors).
--   Parish.PastorId <- Parish.PastorClergyID when the clergy is not deleted and belongs to the parish's diocese; others are logged 'Unresolved'.
--   Diocese.BishopId <- the one active Bishop-type clergy of a newly inserted diocese, when there is exactly one.
--   Administrators  -> one new dbo.UserDetails account per inserted live diocese ("Diocese Administrator": role 1 Admin, active, Diocese portal
--                      access, Diocese.AdminUserId) and per migrated main parish ("Parish Administrator": role 1 Admin, active, its ParishId,
--                      Parish.AdminUserId), exactly the account the Acutis "add diocese" / "add parish" screens create, with the default
--                      password. E-mail = the account's own Id + '@' + the diocese / parish name in lower case, letters and digits only, accents
--                      removed (at most 60 characters; 'diocese' / 'parish' when nothing is left) + '.com', for example
--                      20684@dioceseoflascruces.com and 20873@stpetercatholicchurch.com. The Id makes every e-mail unique.
-- Not migrated (documented): deleted parishes, files and photos, the person-profile tables (Diocese.Person, Diocese.Staff,
--   dbo.ReligiousPerson), clergy addresses and phone numbers, legacy password hashes (one-way, cannot be converted).

USE optionccom_parish;
GO

-- ==================================================== SETTINGS ====================================================
EXEC sys.sp_set_session_context @key = N'Migration.DryRun', @value = 1;              -- 1 = test run (undone at the end); 0 = save for real
EXEC sys.sp_set_session_context @key = N'Migration.DefaultPassword', @value = N'Pass@123';   -- default password of every migrated user (owner decision 2026-11-18)
-- ===================================================================================================================
GO

SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Bookkeeping tables (kept after the run; they make the script re-runnable and hold the old id -> new id links).
IF SCHEMA_ID(N'Migration') IS NULL EXEC (N'CREATE SCHEMA Migration');
GO

IF OBJECT_ID(N'Migration.DioceseMap', N'U') IS NULL
    CREATE TABLE Migration.DioceseMap (
        OldId int NOT NULL CONSTRAINT PK_DioceseMap PRIMARY KEY,
        NewId int NOT NULL,
        Outcome varchar(12) NOT NULL,
        MigratedAt datetime2 NOT NULL CONSTRAINT DF_DioceseMap_MigratedAt DEFAULT SYSUTCDATETIME());
IF OBJECT_ID(N'Migration.VicariateMap', N'U') IS NULL
    CREATE TABLE Migration.VicariateMap (
        Kind char(1) NOT NULL,
        OldId int NOT NULL,
        NewId int NOT NULL,
        MigratedAt datetime2 NOT NULL CONSTRAINT DF_VicariateMap_MigratedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_VicariateMap PRIMARY KEY (Kind, OldId));
IF OBJECT_ID(N'Migration.ParishMap', N'U') IS NULL
    CREATE TABLE Migration.ParishMap (
        OldId int NOT NULL CONSTRAINT PK_ParishMap PRIMARY KEY,
        NewId int NOT NULL,
        MigratedAt datetime2 NOT NULL CONSTRAINT DF_ParishMap_MigratedAt DEFAULT SYSUTCDATETIME());
IF OBJECT_ID(N'Migration.UserMap', N'U') IS NULL
    CREATE TABLE Migration.UserMap (
        Kind char(1) NOT NULL,
        OldId int NOT NULL,
        NewId int NOT NULL,
        MigratedAt datetime2 NOT NULL CONSTRAINT DF_UserMap_MigratedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_UserMap PRIMARY KEY (Kind, OldId));
IF OBJECT_ID(N'Migration.Log', N'U') IS NULL
    CREATE TABLE Migration.Log (
        Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_MigrationLog PRIMARY KEY,
        RunId uniqueidentifier NOT NULL,
        LoggedAt datetime2 NOT NULL CONSTRAINT DF_MigrationLog_LoggedAt DEFAULT SYSUTCDATETIME(),
        Entity varchar(20) NOT NULL,
        OldId int NULL,
        Outcome varchar(12) NOT NULL,
        Detail nvarchar(400) NULL);
GO

DECLARE @DefaultPassword nvarchar(80) = CAST(SESSION_CONTEXT(N'Migration.DefaultPassword') AS nvarchar(80));
DECLARE @DryRun bit = CAST(SESSION_CONTEXT(N'Migration.DryRun') AS bit);
DECLARE @RunId uniqueidentifier = NEWID();
DECLARE @StaffRoleId int = 7, @PastorRoleId int = 6, @AssistantPastorRoleId int = 12, @ReligiousMenRoleId int = 8, @SeminarianRoleId int = 35, @BishopRoleId int = 4,
        @AdminRoleId int = 1;

IF DB_ID(N'optionccom') IS NULL THROW 50900, 'The legacy database optionccom does not exist on this server.', 1;
IF DB_NAME() <> N'optionccom_parish' THROW 50901, 'This script only runs in optionccom_parish.', 1;
IF @DryRun IS NULL THROW 50905, 'Migration.DryRun is not set: run the whole file, including the SETTINGS block at the top.', 1;
IF COLUMNPROPERTY(OBJECT_ID(N'dbo.UserDetails'), N'Email', 'AllowsNull') = 0 OR COLUMNPROPERTY(OBJECT_ID(N'dbo.Vicariate'), N'Email', 'AllowsNull') = 0
   OR COLUMNPROPERTY(OBJECT_ID(N'dbo.Parish'), N'Email', 'AllowsNull') = 0
    THROW 50907, 'Apply Source/Database/2.Script/121_dbo_UserDetails_EmailOptional.sql and 122_dbo_Parish_EmailOptional.sql first: the e-mail columns must accept an empty value.', 1;
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email LIKE N'%@migrated.catholicconnect.local')
   OR EXISTS (SELECT 1 FROM dbo.Parish WHERE Email LIKE N'%@migrated.catholicconnect.local')
   OR EXISTS (SELECT 1 FROM dbo.Vicariate WHERE Email LIKE N'%@migrated.catholicconnect.local')
    THROW 50908, 'The database still holds an earlier load (generated e-mails @migrated.catholicconnect.local): run 003_dbo_ClearChurchData.sql with @DryRun = 0 first, then this script.', 1;
IF ISNULL(LEN(@DefaultPassword), 0) = 0 THROW 50906, 'Type the default password in the SETTINGS block at the top (Migration.DefaultPassword), then run the whole file again.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF (SELECT COUNT(*) FROM dbo.Role WHERE IsDeleted = 0 AND Id IN (@StaffRoleId, @PastorRoleId, @AssistantPastorRoleId, @ReligiousMenRoleId, @SeminarianRoleId, @BishopRoleId, @AdminRoleId)) <> 7
        THROW 50902, 'One of the roles 1, 4, 6, 7, 8, 12, 35 is missing in dbo.Role.', 1;
    IF NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight)
        THROW 50904, 'ParishAcutis.DioceseDefaultRight has no rows: the migrated dioceses would have no rights.', 1;

    DECLARE @Pwd varbinary(512) = dbo.fn_PasswordEncrypt(@DefaultPassword);
    IF @Pwd IS NULL THROW 50903, 'The default password could not be encrypted: check dbo.fn_PasswordEncrypt (042_dbo_PasswordEncryption.sql).', 1;

    ------------------------------------------------------------------ 1. Dioceses
    SELECT d.DioceseID AS OldId,
           ISNULL(NULLIF(LEFT(LTRIM(RTRIM(d.DioName)), 250), N''), CONCAT(N'Diocese ', d.DioceseID)) AS Name0,
           NULLIF(LTRIM(RTRIM(d.DioShortName)), N'') AS ShortName,
           NULLIF(LTRIM(RTRIM(d.DioAddress)), N'') AS AddressLine1,
           NULLIF(LTRIM(RTRIM(d.DioCity)), N'') AS City,
           st.Id AS StateId,
           COALESCE(ca.Id, st.CountryId) AS CountryId,
           NULLIF(LEFT(LTRIM(RTRIM(d.DioZip)), 10), N'') AS ZipCode,
           NULLIF(LEFT(LTRIM(RTRIM(d.DioPhone)), 20), N'') AS Phone,
           NULLIF(LEFT(LTRIM(RTRIM(d.DioFax)), 15), N'') AS Fax,
           NULLIF(LTRIM(RTRIM(d.DioURL)), N'') AS Website,
           CASE WHEN d.DioceseCategory BETWEEN 0 AND 255 THEN CAST(d.DioceseCategory AS tinyint) END AS Category,
           CAST(ISNULL(d.IsDioceseClosed, 0) AS bit) AS IsClosed,
           CAST(ISNULL(d.IsDeleted, 0) AS bit) AS IsDeleted,
           ex.Id AS ExistingId,
           CAST(NULL AS int) AS Rn,
           CAST(NULL AS int) AS RnCode
    INTO #Dio
    FROM [optionccom].dbo.Diocese AS d
    OUTER APPLY (SELECT TOP (1) c.Id FROM dbo.Country AS c WHERE REPLACE(c.Name, N'.', N'') = REPLACE(LTRIM(RTRIM(d.DioCountry)), N'.', N'') ORDER BY c.Id) AS ca
    OUTER APPLY (SELECT TOP (1) s.Id, s.CountryId FROM dbo.State AS s
                 WHERE (s.Code = LTRIM(RTRIM(d.DioState)) OR s.Name = LTRIM(RTRIM(d.DioState))) AND (ca.Id IS NULL OR s.CountryId = ca.Id)
                 ORDER BY s.Id) AS st
    OUTER APPLY (SELECT TOP (1) t.Id FROM dbo.Diocese AS t
                 WHERE t.IsDeleted = 0 AND ISNULL(d.IsDeleted, 0) = 0 AND t.Name = LEFT(LTRIM(RTRIM(d.DioName)), 250) ORDER BY t.Id) AS ex
    WHERE NOT EXISTS (SELECT 1 FROM Migration.DioceseMap AS m WHERE m.OldId = d.DioceseID);

    -- a name or short name used twice among the rows to insert: the first keeps it (name: the others get the legacy id appended; code: NULL)
    UPDATE x SET Rn = r.Rn
    FROM #Dio AS x
    JOIN (SELECT OldId, ROW_NUMBER() OVER (PARTITION BY Name0 ORDER BY OldId) AS Rn FROM #Dio WHERE ExistingId IS NULL AND IsDeleted = 0) AS r ON r.OldId = x.OldId;
    UPDATE #Dio SET Name0 = LEFT(Name0, 230) + CONCAT(N' (Legacy ', OldId, N')') WHERE Rn > 1;

    UPDATE x SET RnCode = r.Rn
    FROM #Dio AS x
    JOIN (SELECT OldId, ROW_NUMBER() OVER (PARTITION BY ShortName ORDER BY OldId) AS Rn FROM #Dio
          WHERE ExistingId IS NULL AND IsDeleted = 0 AND ShortName IS NOT NULL AND LEN(ShortName) <= 20) AS r ON r.OldId = x.OldId;

    MERGE dbo.Diocese AS t
    USING (SELECT OldId, Name0, CASE WHEN RnCode = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Diocese AS e WHERE e.IsDeleted = 0 AND e.Code = ShortName) THEN ShortName END AS Code,
                  AddressLine1, City, StateId, CountryId, ZipCode, Phone, Fax, Website, Category, IsClosed, IsDeleted
           FROM #Dio WHERE ExistingId IS NULL) AS s
    ON 1 = 0
    WHEN NOT MATCHED THEN
        INSERT (Code, Name, AddressLine1, City, StateId, ZipCode, CountryId, Phone, Fax, Website, Category, IsClosed, IsDeleted, Notes)
        VALUES (s.Code, s.Name0, s.AddressLine1, s.City, s.StateId, s.ZipCode, s.CountryId, s.Phone, s.Fax, s.Website, s.Category, s.IsClosed, s.IsDeleted,
                CONCAT(N'Migrated from legacy diocese ', s.OldId, N'.'))
    OUTPUT s.OldId, inserted.Id, 'Inserted' INTO Migration.DioceseMap (OldId, NewId, Outcome);

    INSERT INTO Migration.DioceseMap (OldId, NewId, Outcome) SELECT OldId, ExistingId, 'Matched' FROM #Dio WHERE ExistingId IS NOT NULL;

    -- what the "add diocese" screen creates with a diocese: its settings row and the default rights of every role
    INSERT INTO Diocese.DioceseSetting (DioceseId)
    SELECT dm.NewId FROM Migration.DioceseMap AS dm
    WHERE dm.Outcome = 'Inserted' AND NOT EXISTS (SELECT 1 FROM Diocese.DioceseSetting AS s WHERE s.DioceseId = dm.NewId);

    INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
    SELECT dm.NewId, r.RoleId, r.FeatureId, r.AccessRight
    FROM Migration.DioceseMap AS dm
    CROSS JOIN ParishAcutis.DioceseDefaultRight AS r
    WHERE dm.Outcome = 'Inserted'
      AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS m WHERE m.DioceseId = dm.NewId AND m.RoleId = r.RoleId AND m.FeatureId = r.FeatureId);

    INSERT INTO Migration.Log (RunId, Entity, OldId, Outcome, Detail)
    SELECT @RunId, 'Diocese', OldId, 'Matched', CONCAT(N'Reused existing diocese ', ExistingId, N' with the same name; not changed.') FROM #Dio WHERE ExistingId IS NOT NULL;
    INSERT INTO Migration.Log (RunId, Entity, OldId, Outcome, Detail)
    SELECT @RunId, 'Diocese', OldId, 'Placeholder', N'Name made unique with the legacy id (an earlier diocese has the same name).' FROM #Dio WHERE Rn > 1;
    INSERT INTO Migration.Log (RunId, Entity, OldId, Outcome, Detail)
    SELECT @RunId, 'Diocese', OldId, 'Unresolved', N'Short name not used as Code (longer than 20 characters or already used by an earlier diocese); Code is empty.'
    FROM #Dio WHERE ExistingId IS NULL AND IsDeleted = 0 AND ShortName IS NOT NULL AND (LEN(ShortName) > 20 OR RnCode > 1);

    ------------------------------------------------------------------ 2. Vicariates (legacy vicariates and deaneries)
    SELECT x.Kind, x.OldId, x.DioceseId, x.Name0, x.Notes, CAST(NULL AS int) AS Rn
    INTO #Vic
    FROM (SELECT 'V' AS Kind, v.VicariateID AS OldId, m.NewId AS DioceseId, LEFT(LTRIM(RTRIM(v.Name)), 100) AS Name0,
                 CONCAT(N'Migrated from legacy vicariate ', v.VicariateID, N'. Abbreviation: ', v.Abbreviation, N'. Code: ', v.Code) AS Notes
          FROM [optionccom].Diocese.Vicariates AS v JOIN Migration.DioceseMap AS m ON m.OldId = v.DioID
          UNION ALL
          SELECT 'D', d.ID, m.NewId, LEFT(LTRIM(RTRIM(d.DeaneryName)), 100),
                 CONCAT(N'Migrated from legacy deanery ', d.ID, N'. Dean: ', d.Dean)
          FROM [optionccom].Diocese.Deaneries AS d JOIN Migration.DioceseMap AS m ON m.OldId = d.DioID) AS x
    WHERE NOT EXISTS (SELECT 1 FROM Migration.VicariateMap AS vm WHERE vm.Kind = x.Kind AND vm.OldId = x.OldId);

    UPDATE x SET Rn = r.Rn
    FROM #Vic AS x
    JOIN (SELECT Kind, OldId, ROW_NUMBER() OVER (PARTITION BY DioceseId, Name0 ORDER BY Kind DESC, OldId) AS Rn FROM #Vic) AS r ON r.Kind = x.Kind AND r.OldId = x.OldId;
    UPDATE #Vic SET Name0 = LEFT(Name0, 80) + CONCAT(N' (', IIF(Kind = 'V', N'Vicariate ', N'Deanery '), OldId, N')') WHERE Rn > 1;

    MERGE dbo.Vicariate AS t
    USING (SELECT Kind, OldId, DioceseId, Name0, Notes FROM #Vic) AS s
    ON 1 = 0
    WHEN NOT MATCHED THEN
        INSERT (DioceseId, Code, Name, StartedOn, EstablishedOn, Mobile, Email, Notes)
        VALUES (s.DioceseId, CONCAT(IIF(s.Kind = 'V', N'VIC-', N'DEA-'), s.OldId), s.Name0, '19000101', '19000101', N'0000000000', NULL, s.Notes)
    OUTPUT s.Kind, s.OldId, inserted.Id INTO Migration.VicariateMap (Kind, OldId, NewId);

    ------------------------------------------------------------------ 3. Parishes (live rows only)
    SELECT s.ID AS OldStateId, n.Id AS NewStateId, n.CountryId
    INTO #StateMap
    FROM [optionccom].dbo.States_Full AS s
    JOIN dbo.State AS n ON n.Code = s.StateAbbr AND n.CountryId = s.CountryID;

    SELECT p.ID AS OldId, dm.NewId AS DioceseId, p.ParishName, p.Pastor, p.ParishFax, p.CombinedName, p.CombinedParishID,
           NULLIF(LTRIM(RTRIM(p.ParishID)), N'') AS CodeCand,
           NULLIF(LTRIM(RTRIM(p.ParishEMail)), N'') AS EmailCand,
           NULLIF(LTRIM(RTRIM(p.ParishAddress)), N'') AS Address1,
           NULLIF(LTRIM(RTRIM(p.ParishCity)), N'') AS City,
           sm.NewStateId AS StateId,
           COALESCE(sm.CountryId, dio.CountryId, 1) AS CountryId,
           NULLIF(LEFT(LTRIM(RTRIM(p.ParishZip)), 10), N'') AS Zip,
           NULLIF(LEFT(LTRIM(RTRIM(p.ParishPhone)), 20), N'') AS Phone,
           vm.NewId AS VicariateId,
           CAST(NULL AS int) AS RnCode, CAST(NULL AS int) AS RnEmail, CAST(NULL AS nvarchar(20)) AS Code, CAST(NULL AS nvarchar(255)) AS Email
    INTO #Par
    FROM [optionccom].Diocese.ParishList AS p
    JOIN Migration.DioceseMap AS dm ON dm.OldId = p.DioID
    JOIN dbo.Diocese AS dio ON dio.Id = dm.NewId
    LEFT JOIN #StateMap AS sm ON sm.OldStateId = p.ParishState
    LEFT JOIN Migration.VicariateMap AS vm ON vm.Kind = 'D' AND vm.OldId = p.DeaneryID
    WHERE p.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM Migration.ParishMap AS pm WHERE pm.OldId = p.ID);

    -- the legacy value is kept as it is; the first parish holding a value keeps it. A later one (or a value already in the target): the code
    -- gets the placeholder MIG-{id} (required column), the e-mail stays empty (no e-mail is generated)
    UPDATE x SET RnCode = r.Rn
    FROM #Par AS x
    JOIN (SELECT OldId, ROW_NUMBER() OVER (PARTITION BY DioceseId, CodeCand ORDER BY OldId) AS Rn FROM #Par WHERE CodeCand IS NOT NULL AND LEN(CodeCand) <= 20) AS r ON r.OldId = x.OldId;
    UPDATE x SET Code = IIF(x.RnCode = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS e WHERE e.IsDeleted = 0 AND e.DioceseId = x.DioceseId AND e.Code = x.CodeCand), x.CodeCand, CONCAT(N'MIG-', x.OldId))
    FROM #Par AS x;

    UPDATE x SET RnEmail = r.Rn
    FROM #Par AS x
    JOIN (SELECT OldId, ROW_NUMBER() OVER (PARTITION BY EmailCand ORDER BY OldId) AS Rn FROM #Par WHERE EmailCand IS NOT NULL AND LEN(EmailCand) <= 255) AS r ON r.OldId = x.OldId;
    UPDATE x SET Email = IIF(x.RnEmail = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS e WHERE e.IsDeleted = 0 AND e.Email = x.EmailCand), x.EmailCand, NULL)
    FROM #Par AS x;

    MERGE dbo.Parish AS t
    USING (SELECT OldId, DioceseId, Code, Email, VicariateId, StateId, CountryId,
                  ISNULL(NULLIF(LEFT(LTRIM(RTRIM(ParishName)), 250), N''), CONCAT(N'Parish ', OldId)) AS Name,
                  ISNULL(Address1, N'Not Available') AS AddressLine1, ISNULL(City, N'Not Available') AS City, ISNULL(Zip, N'00000') AS ZipCode,
                  ISNULL(Phone, N'0000000000') AS Mobile, Phone AS Landline,
                  CONCAT(N'Migrated from legacy parish ', OldId, N'.',
                         IIF(NULLIF(LTRIM(RTRIM(Pastor)), N'') IS NOT NULL, CONCAT(N' Legacy pastor: ', LTRIM(RTRIM(Pastor)), N'.'), N''),
                         IIF(NULLIF(LTRIM(RTRIM(ParishFax)), N'') IS NOT NULL, CONCAT(N' Legacy fax: ', LTRIM(RTRIM(ParishFax)), N'.'), N''),
                         IIF(NULLIF(LTRIM(RTRIM(CombinedName)), N'') IS NOT NULL OR CombinedParishID IS NOT NULL,
                             CONCAT(N' Combined with legacy parish ', CombinedParishID, N' (', LTRIM(RTRIM(CombinedName)), N').'), N'')) AS Notes
           FROM #Par) AS s
    ON 1 = 0
    WHEN NOT MATCHED THEN
        INSERT (DioceseId, Code, Name, Patron, VicariateId, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Landline, Email, Notes)
        VALUES (s.DioceseId, s.Code, s.Name, N'To Be Updated', s.VicariateId, '19000101', '19000101', s.AddressLine1, s.City, s.StateId, s.ZipCode, s.CountryId,
                s.Mobile, s.Landline, s.Email, s.Notes)
    OUTPUT s.OldId, inserted.Id INTO Migration.ParishMap (OldId, NewId);

    INSERT INTO Migration.Log (RunId, Entity, OldId, Outcome, Detail)
    SELECT @RunId, 'Parish', OldId, 'Placeholder',
           IIF(CodeCand IS NULL, N'Code is a generated placeholder: the legacy ParishID is empty.',
               N'Code is a generated placeholder: the legacy ParishID is longer than 20 characters or already kept by an earlier parish of the diocese.')
    FROM #Par WHERE Code = CONCAT(N'MIG-', OldId) AND ISNULL(CodeCand, N'') <> Code;
    INSERT INTO Migration.Log (RunId, Entity, OldId, Outcome, Detail)
    SELECT @RunId, 'Parish', OldId, 'Unresolved',
           LEFT(CONCAT(N'E-mail left empty: the legacy e-mail is already kept by an earlier parish. Legacy e-mail: ', EmailCand), 400)
    FROM #Par WHERE EmailCand IS NOT NULL AND Email IS NULL;
    INSERT INTO Migration.Log (RunId, Entity, OldId, Outcome, Detail)
    SELECT @RunId, 'Parish', OldId, 'Unresolved', N'CombinedParishID not mapped to MainParishId; the legacy value is in Notes.' FROM #Par WHERE CombinedParishID IS NOT NULL;
    INSERT INTO Migration.Log (RunId, Entity, OldId, Outcome, Detail)
    SELECT @RunId, 'Parish', p.ID, 'Skipped', N'Deleted in the legacy database.'
    FROM [optionccom].Diocese.ParishList AS p WHERE p.IsDeleted = 1 AND NOT EXISTS (SELECT 1 FROM Migration.Log AS l WHERE l.Entity = 'Parish' AND l.OldId = p.ID AND l.Outcome = 'Skipped');

    ------------------------------------------------------------------ 4. Users: diocese users (Staff) and clergy (parish portal)
    CREATE TABLE #U (
        Kind char(1) NOT NULL, OldId int NOT NULL, DioceseId int NOT NULL, RoleId int NOT NULL,
        FirstName nvarchar(100) NOT NULL, LastName nvarchar(100) NULL, Gender tinyint NULL,
        IsActive bit NOT NULL, IsDeleted bit NOT NULL, OldParishId int NULL, EmailCand nvarchar(255) NULL,
        HasDiocese bit NOT NULL, HasParish bit NOT NULL, Email nvarchar(255) NULL, PRIMARY KEY (Kind, OldId));

    -- the e-mail exactly as the legacy record has it: work e-mail, else home e-mail, else the user name when it is an e-mail address; else empty
    INSERT INTO #U (Kind, OldId, DioceseId, RoleId, FirstName, LastName, Gender, IsActive, IsDeleted, OldParishId, EmailCand, HasDiocese, HasParish)
    SELECT 'U', u.ID, dm.NewId, @StaffRoleId,
           ISNULL(NULLIF(LEFT(LTRIM(RTRIM(u.FirstName)), 100), N''), N'Unknown'), NULLIF(LEFT(LTRIM(RTRIM(u.LastName)), 100), N''),
           CASE u.Gender WHEN 'M' THEN 0 WHEN 'F' THEN 1 END,
           IIF(ISNULL(u.IsLoginDisabled, 0) = 1, 0, 1), CAST(ISNULL(u.IsDeleted, 0) AS bit), NULL,
           COALESCE(NULLIF(LTRIM(RTRIM(u.WorkEmailAddress)), N''), NULLIF(LTRIM(RTRIM(u.HomeEmailAddress)), N''),
                    IIF(LTRIM(RTRIM(u.UserName)) LIKE N'%_@_%._%', LTRIM(RTRIM(u.UserName)), NULL)),
           1, 0
    FROM [optionccom].Diocese.Users AS u
    JOIN Migration.DioceseMap AS dm ON dm.OldId = u.DioID
    WHERE NOT EXISTS (SELECT 1 FROM Migration.UserMap AS um WHERE um.Kind = 'U' AND um.OldId = u.ID);

    INSERT INTO Migration.Log (RunId, Entity, OldId, Outcome, Detail)
    SELECT @RunId, 'DioceseUser', u.ID, 'Skipped', N'The legacy DioID does not exist in dbo.Diocese; the user was not migrated.'
    FROM [optionccom].Diocese.Users AS u
    WHERE NOT EXISTS (SELECT 1 FROM Migration.DioceseMap AS dm WHERE dm.OldId = u.DioID)
      AND NOT EXISTS (SELECT 1 FROM Migration.Log AS l WHERE l.Entity = 'DioceseUser' AND l.OldId = u.ID AND l.Outcome = 'Skipped');

    INSERT INTO #U (Kind, OldId, DioceseId, RoleId, FirstName, LastName, Gender, IsActive, IsDeleted, OldParishId, EmailCand, HasDiocese, HasParish)
    SELECT 'C', c.ClergyID, dm.NewId,
           CASE WHEN c.ClergyTypeID = 5 THEN @BishopRoleId
                WHEN c.ClergyTypeID = 4 THEN @SeminarianRoleId
                WHEN pp.ID IS NOT NULL AND ISNULL(c.IsDeleted, 0) = 0 THEN @PastorRoleId
                WHEN c.ClergyTypeID = 1 AND cl.ParishID IS NOT NULL THEN @AssistantPastorRoleId
                ELSE @ReligiousMenRoleId END,
           ISNULL(NULLIF(LEFT(LTRIM(RTRIM(c.FirstName)), 100), N''), N'Unknown'), NULLIF(LEFT(LTRIM(RTRIM(c.LastName)), 100), N''), NULL,
           IIF(c.ClergyStatusID = 1, 1, 0), CAST(ISNULL(c.IsDeleted, 0) AS bit),
           IIF(c.ClergyTypeID = 5, NULL, COALESCE(pp.ID, cl.ParishID)),
           NULLIF(LTRIM(RTRIM(c.Email)), N''),
           IIF(c.ClergyTypeID = 5, 1, 0),
           IIF(c.ClergyTypeID <> 5 AND COALESCE(pp.ID, cl.ParishID) IS NOT NULL, 1, 0)
    FROM [optionccom].Diocese.Clergy AS c
    JOIN Migration.DioceseMap AS dm ON dm.OldId = c.DioceseID
    OUTER APPLY (SELECT TOP (1) p.ID FROM [optionccom].Diocese.ParishList AS p JOIN Migration.ParishMap AS pm ON pm.OldId = p.ID
                 WHERE p.PastorClergyID = c.ClergyID AND p.DioID = c.DioceseID ORDER BY p.ID) AS pp
    OUTER APPLY (SELECT TOP (1) cp.ParishID FROM [optionccom].Diocese.ClergyParishes AS cp
                 JOIN [optionccom].Diocese.ParishList AS p ON p.ID = cp.ParishID AND p.DioID = c.DioceseID
                 JOIN Migration.ParishMap AS pm ON pm.OldId = p.ID
                 WHERE cp.ClergyID = c.ClergyID AND cp.IsDeleted = 0 ORDER BY cp.InsertedDateTime DESC, cp.ParishID) AS cl
    WHERE NOT EXISTS (SELECT 1 FROM Migration.UserMap AS um WHERE um.Kind = 'C' AND um.OldId = c.ClergyID);

    -- one e-mail per live account: the first owner (live before deleted, diocese user before clergy, lowest id) keeps it; a later live
    -- account with the same e-mail (or an e-mail already in the target) is left empty. A deleted account keeps its e-mail (the unique
    -- index only covers live accounts). No e-mail is ever generated.
    UPDATE u SET Email = IIF(u.IsDeleted = 1 OR (r.Rn = 1 AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS x WHERE x.IsDeleted = 0 AND x.Email = u.EmailCand)), u.EmailCand, NULL)
    FROM #U AS u
    JOIN (SELECT Kind, OldId, ROW_NUMBER() OVER (PARTITION BY EmailCand, IsDeleted ORDER BY IIF(Kind = 'U', 0, 1), OldId) AS Rn FROM #U WHERE EmailCand IS NOT NULL) AS r
      ON r.Kind = u.Kind AND r.OldId = u.OldId;

    MERGE dbo.UserDetails AS t
    USING (SELECT u.Kind, u.OldId, u.DioceseId, pm.NewId AS ParishId, u.Email, u.FirstName, u.LastName, u.Gender, u.RoleId, u.IsActive, u.IsDeleted, u.HasDiocese, u.HasParish
           FROM #U AS u LEFT JOIN Migration.ParishMap AS pm ON pm.OldId = u.OldParishId) AS s
    ON 1 = 0
    WHEN NOT MATCHED THEN
        INSERT (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, Gender, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasDiocesePortalAccess, HasParishPortalAccess)
        VALUES (s.DioceseId, s.ParishId, s.Email, @Pwd, s.FirstName, s.LastName, s.Gender, s.RoleId, s.IsActive, 0, s.IsDeleted, s.HasDiocese, s.HasParish)
    OUTPUT s.Kind, s.OldId, inserted.Id INTO Migration.UserMap (Kind, OldId, NewId);

    INSERT INTO dbo.UserRole (UserId, RoleId)
    SELECT um.NewId, u.RoleId
    FROM #U AS u JOIN Migration.UserMap AS um ON um.Kind = u.Kind AND um.OldId = u.OldId
    WHERE NOT EXISTS (SELECT 1 FROM dbo.UserRole AS r WHERE r.UserId = um.NewId AND r.RoleId = u.RoleId);

    -- assistant pastors are listed on their parish through dbo.ParishClergy (as the parish screens save them)
    INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId)
    SELECT x.ParishId, x.Id, @AssistantPastorRoleId
    FROM dbo.UserDetails AS x
    JOIN Migration.UserMap AS um ON um.Kind = 'C' AND um.NewId = x.Id
    WHERE x.PrimaryRoleId = @AssistantPastorRoleId AND x.ParishId IS NOT NULL AND x.IsDeleted = 0
      AND NOT EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc WHERE pc.ParishId = x.ParishId AND pc.UserId = x.Id);

    INSERT INTO Migration.Log (RunId, Entity, OldId, Outcome, Detail)
    SELECT @RunId, IIF(Kind = 'U', 'DioceseUser', 'Clergy'), OldId, 'Unresolved',
           LEFT(CONCAT(N'E-mail left empty: the legacy e-mail is already used by an earlier account. Legacy e-mail: ', EmailCand), 400)
    FROM #U WHERE EmailCand IS NOT NULL AND Email IS NULL;
    INSERT INTO Migration.Log (RunId, Entity, OldId, Outcome, Detail)
    SELECT @RunId, 'Clergy', OldId, 'Unresolved', N'No parish of the same diocese could be found for this clergy: migrated without a parish and without portal access.'
    FROM #U WHERE Kind = 'C' AND HasDiocese = 0 AND HasParish = 0;

    ------------------------------------------------------------------ 5. Relationships (pastor of a parish, bishop of a diocese)
    UPDATE p SET PastorId = um.NewId
    FROM dbo.Parish AS p
    JOIN Migration.ParishMap AS pm ON pm.NewId = p.Id
    JOIN [optionccom].Diocese.ParishList AS l ON l.ID = pm.OldId
    JOIN [optionccom].Diocese.Clergy AS c ON c.ClergyID = l.PastorClergyID AND c.DioceseID = l.DioID AND ISNULL(c.IsDeleted, 0) = 0
    JOIN Migration.UserMap AS um ON um.Kind = 'C' AND um.OldId = c.ClergyID
    WHERE p.PastorId IS NULL;

    INSERT INTO Migration.Log (RunId, Entity, OldId, Outcome, Detail)
    SELECT @RunId, 'Parish', l.ID, 'Unresolved',
           CASE WHEN c.ClergyID IS NULL THEN N'The legacy PastorClergyID does not exist; PastorId left empty.'
                WHEN ISNULL(c.IsDeleted, 0) = 1 THEN N'The legacy pastor is deleted; PastorId left empty.'
                ELSE N'The legacy pastor belongs to another diocese; PastorId left empty.' END
    FROM Migration.ParishMap AS pm
    JOIN [optionccom].Diocese.ParishList AS l ON l.ID = pm.OldId AND l.PastorClergyID IS NOT NULL
    LEFT JOIN [optionccom].Diocese.Clergy AS c ON c.ClergyID = l.PastorClergyID
    JOIN dbo.Parish AS p ON p.Id = pm.NewId
    WHERE p.PastorId IS NULL
      AND NOT EXISTS (SELECT 1 FROM Migration.Log AS g WHERE g.Entity = 'Parish' AND g.OldId = l.ID AND g.Detail LIKE N'%PastorId left empty%');

    UPDATE d SET BishopId = b.UserId
    FROM dbo.Diocese AS d
    JOIN Migration.DioceseMap AS dm ON dm.NewId = d.Id AND dm.Outcome = 'Inserted'
    JOIN (SELECT x.DioceseId, MIN(x.Id) AS UserId FROM dbo.UserDetails AS x
          WHERE x.PrimaryRoleId = @BishopRoleId AND x.IsDeleted = 0 AND x.IsActive = 1
            AND EXISTS (SELECT 1 FROM Migration.UserMap AS um WHERE um.Kind = 'C' AND um.NewId = x.Id)
          GROUP BY x.DioceseId HAVING COUNT(*) = 1) AS b ON b.DioceseId = d.Id
    WHERE d.BishopId IS NULL;

    ------------------------------------------------------------------ 6. Default administrators (one per diocese, one per parish)
    -- the account the Acutis add screens create (ParishAcutis.usp_Diocese_Manage / usp_Parish_Manage: role Admin, active, no UserRole row),
    -- for every inserted live diocese and every migrated main parish that has no administrator yet ("Sign In As" needs one)
    CREATE TABLE #Adm (Kind char(1) NOT NULL, TargetId int NOT NULL, DioceseId int NOT NULL, ParishId int NULL, Name nvarchar(250) NOT NULL,
                       Domain varchar(60) NULL, UserId int NULL, PRIMARY KEY (Kind, TargetId));
    INSERT INTO #Adm (Kind, TargetId, DioceseId, ParishId, Name)
    SELECT 'D', d.Id, d.Id, NULL, d.Name
    FROM dbo.Diocese AS d JOIN Migration.DioceseMap AS dm ON dm.NewId = d.Id AND dm.Outcome = 'Inserted'
    WHERE d.IsDeleted = 0 AND d.AdminUserId IS NULL;
    INSERT INTO #Adm (Kind, TargetId, DioceseId, ParishId, Name)
    SELECT 'P', p.Id, p.DioceseId, p.Id, p.Name
    FROM dbo.Parish AS p JOIN Migration.ParishMap AS pm ON pm.NewId = p.Id
    WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.AdminUserId IS NULL;

    -- the e-mail domain: the name in lower case, accents removed (the Greek code page maps é -> e, ñ -> n), letters and digits only
    CREATE TABLE #Num (n int NOT NULL PRIMARY KEY);
    INSERT INTO #Num (n) SELECT TOP (250) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) FROM sys.all_columns;
    UPDATE a SET Domain = LEFT(ISNULL(NULLIF(s.Slug, ''), IIF(a.Kind = 'D', 'diocese', 'parish')), 60)
    FROM #Adm AS a
    CROSS APPLY (SELECT LOWER(CAST(a.Name COLLATE SQL_Latin1_General_CP1253_CI_AI AS varchar(250))) AS Folded) AS f
    CROSS APPLY (SELECT STRING_AGG(c.ch, '') WITHIN GROUP (ORDER BY x.n) AS Slug
                 FROM #Num AS x CROSS APPLY (SELECT SUBSTRING(f.Folded, x.n, 1) AS ch) AS c
                 WHERE x.n <= LEN(f.Folded) AND c.ch COLLATE Latin1_General_BIN LIKE '[a-z0-9]') AS s;

    -- the account first (the e-mail needs its Id), then the e-mail {Id}@{domain}.com, then the link on the diocese / parish
    CREATE TABLE #AdmOut (Kind char(1) NOT NULL, TargetId int NOT NULL, UserId int NOT NULL, PRIMARY KEY (Kind, TargetId));
    MERGE dbo.UserDetails AS t
    USING (SELECT Kind, TargetId, DioceseId FROM #Adm WHERE Kind = 'D') AS s      -- the dioceses first: their accounts get the lower ids
    ON 1 = 0
    WHEN NOT MATCHED THEN
        INSERT (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, HasDiocesePortalAccess)
        VALUES (s.DioceseId, NULL, NULL, @Pwd, N'Diocese', N'Administrator', @AdminRoleId, 1, 1)
    OUTPUT s.Kind, s.TargetId, inserted.Id INTO #AdmOut (Kind, TargetId, UserId);
    MERGE dbo.UserDetails AS t
    USING (SELECT Kind, TargetId, DioceseId, ParishId FROM #Adm WHERE Kind = 'P') AS s
    ON 1 = 0
    WHEN NOT MATCHED THEN
        INSERT (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, HasDiocesePortalAccess)
        VALUES (s.DioceseId, s.ParishId, NULL, @Pwd, N'Parish', N'Administrator', @AdminRoleId, 1, 0)
    OUTPUT s.Kind, s.TargetId, inserted.Id INTO #AdmOut (Kind, TargetId, UserId);
    UPDATE a SET UserId = o.UserId FROM #Adm AS a JOIN #AdmOut AS o ON o.Kind = a.Kind AND o.TargetId = a.TargetId;

    UPDATE u SET Email = CONCAT(u.Id, N'@', a.Domain, N'.com')
    FROM dbo.UserDetails AS u JOIN #Adm AS a ON a.UserId = u.Id;
    UPDATE d SET AdminUserId = a.UserId FROM dbo.Diocese AS d JOIN #Adm AS a ON a.Kind = 'D' AND a.TargetId = d.Id;
    UPDATE p SET AdminUserId = a.UserId FROM dbo.Parish AS p JOIN #Adm AS a ON a.Kind = 'P' AND a.TargetId = p.Id;

    ------------------------------------------------------------------ 7. Validation against the source and summary
    DECLARE @Report TABLE (Item nvarchar(60), Legacy int, Migrated int, Note nvarchar(120));
    INSERT INTO @Report VALUES
        (N'Dioceses', (SELECT COUNT(*) FROM [optionccom].dbo.Diocese), (SELECT COUNT(*) FROM Migration.DioceseMap), N'Migrated includes the reused ones (Matched)'),
        (N'Dioceses with settings and rights', (SELECT COUNT(*) FROM Migration.DioceseMap WHERE Outcome = 'Inserted'),
            (SELECT COUNT(*) FROM Migration.DioceseMap AS dm WHERE dm.Outcome = 'Inserted'
                AND EXISTS (SELECT 1 FROM Diocese.DioceseSetting AS s WHERE s.DioceseId = dm.NewId)
                AND (SELECT COUNT(*) FROM Diocese.ModuleRight AS m WHERE m.DioceseId = dm.NewId) >= (SELECT COUNT(*) FROM ParishAcutis.DioceseDefaultRight)), N''),
        (N'Vicariates', (SELECT COUNT(*) FROM [optionccom].Diocese.Vicariates), (SELECT COUNT(*) FROM Migration.VicariateMap WHERE Kind = 'V'), N''),
        (N'Deaneries', (SELECT COUNT(*) FROM [optionccom].Diocese.Deaneries), (SELECT COUNT(*) FROM Migration.VicariateMap WHERE Kind = 'D'), N'Stored as vicariates (DEA-)'),
        (N'Parishes (not deleted)', (SELECT COUNT(*) FROM [optionccom].Diocese.ParishList WHERE IsDeleted = 0), (SELECT COUNT(*) FROM Migration.ParishMap), N''),
        (N'Parishes with their legacy e-mail', (SELECT COUNT(*) FROM [optionccom].Diocese.ParishList WHERE IsDeleted = 0 AND NULLIF(LTRIM(RTRIM(ParishEMail)), N'') IS NOT NULL),
            (SELECT COUNT(*) FROM dbo.Parish AS p JOIN Migration.ParishMap AS pm ON pm.NewId = p.Id WHERE p.Email IS NOT NULL), N'Difference = e-mail already kept by an earlier parish (left empty, logged Unresolved)'),
        (N'Parishes with an empty e-mail', NULL, (SELECT COUNT(*) FROM dbo.Parish AS p JOIN Migration.ParishMap AS pm ON pm.NewId = p.Id WHERE p.Email IS NULL),
            N'No e-mail in the legacy record, or a duplicate left empty'),
        (N'Parishes with their legacy code', (SELECT COUNT(*) FROM [optionccom].Diocese.ParishList WHERE IsDeleted = 0 AND NULLIF(LTRIM(RTRIM(ParishID)), N'') IS NOT NULL),
            (SELECT COUNT(*) FROM dbo.Parish AS p JOIN Migration.ParishMap AS pm ON pm.NewId = p.Id WHERE p.Code <> CONCAT(N'MIG-', pm.OldId)), N'Difference = code already kept by an earlier parish of the diocese'),
        (N'Diocese users', (SELECT COUNT(*) FROM [optionccom].Diocese.Users), (SELECT COUNT(*) FROM Migration.UserMap WHERE Kind = 'U'), N'Difference = users with an unknown DioID (logged Skipped)'),
        (N'Clergy', (SELECT COUNT(*) FROM [optionccom].Diocese.Clergy), (SELECT COUNT(*) FROM Migration.UserMap WHERE Kind = 'C'), N''),
        (N'Users with their legacy e-mail',
            (SELECT COUNT(*) FROM Migration.UserMap AS um JOIN [optionccom].Diocese.Users AS s ON um.Kind = 'U' AND s.ID = um.OldId
             WHERE COALESCE(NULLIF(LTRIM(RTRIM(s.WorkEmailAddress)), N''), NULLIF(LTRIM(RTRIM(s.HomeEmailAddress)), N''), IIF(LTRIM(RTRIM(s.UserName)) LIKE N'%_@_%._%', s.UserName, NULL)) IS NOT NULL)
          + (SELECT COUNT(*) FROM Migration.UserMap AS um JOIN [optionccom].Diocese.Clergy AS s ON um.Kind = 'C' AND s.ClergyID = um.OldId WHERE NULLIF(LTRIM(RTRIM(s.Email)), N'') IS NOT NULL),
            (SELECT COUNT(*) FROM Migration.UserMap AS um JOIN dbo.UserDetails AS u ON u.Id = um.NewId WHERE u.Email IS NOT NULL),
            N'Difference = e-mail already used by an earlier live account (left empty, logged Unresolved)'),
        (N'Users with an empty e-mail', NULL, (SELECT COUNT(*) FROM Migration.UserMap AS um JOIN dbo.UserDetails AS u ON u.Id = um.NewId WHERE u.Email IS NULL),
            N'No e-mail in the legacy record, or a duplicate left empty'),
        (N'Parishes with a pastor', (SELECT COUNT(*) FROM [optionccom].Diocese.ParishList WHERE IsDeleted = 0 AND PastorClergyID IS NOT NULL),
            (SELECT COUNT(*) FROM dbo.Parish AS p JOIN Migration.ParishMap AS pm ON pm.NewId = p.Id WHERE p.PastorId IS NOT NULL), N'Difference = pastor deleted or of another diocese (logged Unresolved)'),
        (N'Assistant pastors on a parish', (SELECT COUNT(*) FROM dbo.UserDetails AS x JOIN Migration.UserMap AS um ON um.Kind = 'C' AND um.NewId = x.Id
                                            WHERE x.PrimaryRoleId = @AssistantPastorRoleId AND x.ParishId IS NOT NULL AND x.IsDeleted = 0),
            (SELECT COUNT(*) FROM dbo.ParishClergy AS pc JOIN Migration.UserMap AS um ON um.Kind = 'C' AND um.NewId = pc.UserId), N''),
        (N'Diocese administrators', (SELECT COUNT(*) FROM Migration.DioceseMap AS dm JOIN dbo.Diocese AS d ON d.Id = dm.NewId WHERE dm.Outcome = 'Inserted' AND d.IsDeleted = 0),
            (SELECT COUNT(*) FROM Migration.DioceseMap AS dm JOIN dbo.Diocese AS d ON d.Id = dm.NewId JOIN dbo.UserDetails AS u ON u.Id = d.AdminUserId
             WHERE dm.Outcome = 'Inserted' AND d.IsDeleted = 0 AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.HasDiocesePortalAccess = 1 AND u.PrimaryRoleId = @AdminRoleId),
            N'Legacy = live dioceses; e-mail {Id}@{diocese name}.com'),
        (N'Parish administrators', (SELECT COUNT(*) FROM Migration.ParishMap AS pm JOIN dbo.Parish AS p ON p.Id = pm.NewId WHERE p.MainParishId IS NULL),
            (SELECT COUNT(*) FROM Migration.ParishMap AS pm JOIN dbo.Parish AS p ON p.Id = pm.NewId JOIN dbo.UserDetails AS u ON u.Id = p.AdminUserId
             WHERE p.MainParishId IS NULL AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.ParishId = p.Id AND u.PrimaryRoleId = @AdminRoleId),
            N'Legacy = migrated parishes; e-mail {Id}@{parish name}.com');
    SELECT Item, Legacy, Migrated, Note FROM @Report;

    IF EXISTS (SELECT 1 FROM @Report WHERE Item IN (N'Dioceses', N'Dioceses with settings and rights', N'Vicariates', N'Deaneries', N'Parishes (not deleted)', N'Clergy',
                                                     N'Assistant pastors on a parish', N'Diocese administrators', N'Parish administrators') AND Legacy <> Migrated)
        THROW 50910, 'A legacy count differs from the migrated count: nothing was committed. See the report above.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Parish AS p JOIN Migration.ParishMap AS pm ON pm.NewId = p.Id JOIN [optionccom].Diocese.ParishList AS l ON l.ID = pm.OldId
               WHERE (p.Email IS NOT NULL AND p.Email <> LTRIM(RTRIM(l.ParishEMail)) COLLATE Latin1_General_CS_AS)
                  OR (p.Code <> CONCAT(N'MIG-', pm.OldId) AND p.Code <> LTRIM(RTRIM(l.ParishID)) COLLATE Latin1_General_CS_AS))
        THROW 50913, 'A parish e-mail or code differs from its legacy value: nothing was committed.', 1;
    IF EXISTS (SELECT 1 FROM Migration.UserMap AS um JOIN dbo.UserDetails AS u ON u.Id = um.NewId
               LEFT JOIN [optionccom].Diocese.Users AS s ON um.Kind = 'U' AND s.ID = um.OldId
               LEFT JOIN [optionccom].Diocese.Clergy AS c ON um.Kind = 'C' AND c.ClergyID = um.OldId
               WHERE u.Email IS NOT NULL
                 AND u.Email <> CASE um.Kind WHEN 'C' THEN LTRIM(RTRIM(c.Email))
                                 ELSE COALESCE(NULLIF(LTRIM(RTRIM(s.WorkEmailAddress)), N''), NULLIF(LTRIM(RTRIM(s.HomeEmailAddress)), N''), LTRIM(RTRIM(s.UserName))) END COLLATE Latin1_General_CS_AS)
        THROW 50914, 'A user e-mail differs from its legacy value: nothing was committed.', 1;
    IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email LIKE N'%@migrated.catholicconnect.local')
       OR EXISTS (SELECT 1 FROM dbo.Parish WHERE Email LIKE N'%@migrated.catholicconnect.local')
       OR EXISTS (SELECT 1 FROM dbo.Vicariate WHERE Email LIKE N'%@migrated.catholicconnect.local')
        THROW 50915, 'A generated e-mail was found: nothing was committed.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Parish AS p JOIN Migration.ParishMap AS pm ON pm.NewId = p.Id LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId WHERE p.PastorId IS NOT NULL AND u.DioceseId <> p.DioceseId)
        THROW 50911, 'A parish has a pastor of another diocese: nothing was committed.', 1;
    IF EXISTS (SELECT 1 FROM dbo.UserDetails AS u JOIN Migration.UserMap AS um ON um.NewId = u.Id JOIN dbo.Parish AS p ON p.Id = u.ParishId WHERE p.DioceseId <> u.DioceseId)
        THROW 50912, 'A migrated user belongs to a parish of another diocese: nothing was committed.', 1;
    IF EXISTS (SELECT 1 FROM #Adm AS a JOIN dbo.UserDetails AS u ON u.Id = a.UserId
               WHERE a.UserId IS NULL OR u.DioceseId <> a.DioceseId OR ISNULL(u.ParishId, 0) <> ISNULL(a.ParishId, 0)
                  OR u.Email IS NULL OR u.Email <> CONCAT(u.Id, N'@', a.Domain, N'.com') OR u.Email NOT LIKE N'%_@_%._%')
       OR EXISTS (SELECT 1 FROM #Adm WHERE UserId IS NULL)
        THROW 50916, 'A default administrator was not created or linked as expected: nothing was committed.', 1;

    -- one line per reason (the legacy e-mail of each duplicate stays in Migration.Log, not on the screen)
    SELECT l.Entity, l.Outcome, r.Reason, COUNT(*) AS Rows
    FROM Migration.Log AS l
    CROSS APPLY (SELECT LEFT(l.Detail, CHARINDEX(N' Legacy e-mail:', l.Detail + N' Legacy e-mail:') - 1) AS Reason) AS r
    WHERE l.RunId = @RunId
    GROUP BY l.Entity, l.Outcome, r.Reason
    ORDER BY l.Entity, l.Outcome, r.Reason;

    IF @DryRun = 1
    BEGIN
        ROLLBACK TRANSACTION;
        -- a rollback does not give identity values back: put each counter back on the highest Id left, so a dry run leaves no gap
        DECLARE @Reseed nvarchar(max);
        DECLARE @Tables TABLE (N int NOT NULL, Name nvarchar(260) NOT NULL);
        INSERT INTO @Tables (N, Name) VALUES (1, N'dbo.Diocese'), (2, N'dbo.Vicariate'), (3, N'dbo.Parish'), (4, N'dbo.UserDetails'), (5, N'Migration.Log');
        SELECT @Reseed = STRING_AGG(CAST(CONCAT(N'DECLARE @m', t.N, N' int = ISNULL((SELECT MAX(Id) FROM ', t.Name, N'), 0); ',
                                                N'DBCC CHECKIDENT (N''', t.Name, N''', RESEED, @m', t.N, N') WITH NO_INFOMSGS;') AS nvarchar(max)), NCHAR(10))
        FROM @Tables AS t
        JOIN sys.identity_columns AS ic ON ic.object_id = OBJECT_ID(t.Name) AND ic.last_value IS NOT NULL;
        IF @Reseed IS NOT NULL EXEC sys.sp_executesql @Reseed;
        PRINT 'DRY RUN: everything above was rolled back, nothing was saved.';
    END
    ELSE
    BEGIN
        COMMIT TRANSACTION;
        PRINT CONCAT('Migration committed. RunId ', CONVERT(nvarchar(36), @RunId), ' (rows in Migration.Log).');
    END
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT CONCAT('FAILED, rolled back: error ', ERROR_NUMBER(), ' line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    THROW;
END CATCH
GO

-- the password does not stay in the session or in the plan cache
EXEC sys.sp_set_session_context @key = N'Migration.DefaultPassword', @value = NULL;
EXEC sys.sp_set_session_context @key = N'Migration.DryRun', @value = NULL;
DBCC FREESYSTEMCACHE (N'SQL Plans') WITH NO_INFOMSGS;
GO
