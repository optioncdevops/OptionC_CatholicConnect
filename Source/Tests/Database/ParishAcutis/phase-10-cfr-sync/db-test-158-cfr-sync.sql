-- Check of script 158 (ParishAcutis.CfrSyncAudit, vw_CfrSyncSource, vw_CfrSyncLatest, usp_CfrSync_Manage, the two "CFR Sync" menu features 10 and 11) on a database that has scripts up to 158
-- (a scratch copy of optionccom_parish, for example optionccom_parish_local). Everything runs in one transaction that is rolled back; nothing is kept. A failed expectation raises an
-- error (exit code <> 0 with sqlcmd -b). Test data is fictional (names start with "CfrTest-").
-- Run: sqlcmd -S ".\SQLEXPRESS" -E -C -I -b -d optionccom_parish_local -i db-test-158-cfr-sync.sql
-- ActionId 2 returns two result sets (a page, then the total count), which T-SQL cannot capture, so it is run with EXEC and its output is read by eye (its status, filter and paging logic
-- are also covered through ActionId 1 / 3 and the view); the plan and timing run on rolled-back volume is in db-plan-158-cfr-sync.sql.
SET NOCOUNT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Tag nvarchar(40) = N'CfrTest-' + LEFT(CONVERT(nvarchar(36), NEWID()), 8);
    DECLARE @Pw varbinary(512);
    EXEC dbo.usp_Password_Encrypt @Password = N'Abc#1234', @PasswordEncrypted = @Pw OUTPUT;
    DECLARE @Country int = (SELECT TOP (1) Id FROM dbo.Country ORDER BY Id);
    DECLARE @State int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = @Country ORDER BY Id);
    IF @Country IS NULL THROW 51000, 'No country to test with.', 1;

    -- Users (the organisation of each is set after the organisations exist):
    --  U1 both flags (diocese D1 and parish P2), U2 parish flag (P1), U3 parish flag (mission M1), U4 diocese flag (D2) without a last name, U5 deleted, U6 parish flag without an e-mail (M2),
    --  U7 locked, U8 inactive, U9 both flags off, U10 parish flag without a parish, U11 diocese flag in the deleted diocese D3.
    DECLARE @U TABLE (K int PRIMARY KEY, Id int);
    DECLARE @k int = 1, @id int;
    WHILE @k <= 11
    BEGIN
        INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, CreatedAt, HasDiocesePortalAccess, HasParishPortalAccess)
        VALUES (CASE WHEN @k = 6 THEN N'' ELSE @Tag + N'-u' + CAST(@k AS nvarchar(5)) + N'@example.org' END, @Pw, N'First' + CAST(@k AS nvarchar(5)),
                CASE WHEN @k = 4 THEN NULL ELSE N'Last' + CAST(@k AS nvarchar(5)) END, 1,
                CASE WHEN @k = 8 THEN 0 ELSE 1 END, CASE WHEN @k = 7 THEN 1 ELSE 0 END, CASE WHEN @k = 5 THEN 1 ELSE 0 END, SYSUTCDATETIME(),
                CASE WHEN @k IN (1, 4, 8, 11) THEN 1 ELSE 0 END,
                CASE WHEN @k IN (1, 2, 3, 5, 6, 7, 10) THEN 1 ELSE 0 END);
        SET @id = CAST(SCOPE_IDENTITY() AS int);
        INSERT INTO @U (K, Id) VALUES (@k, @id);
        SET @k += 1;
    END
    DECLARE @U1 int = (SELECT Id FROM @U WHERE K = 1), @U2 int = (SELECT Id FROM @U WHERE K = 2), @U3 int = (SELECT Id FROM @U WHERE K = 3), @U4 int = (SELECT Id FROM @U WHERE K = 4),
            @U5 int = (SELECT Id FROM @U WHERE K = 5), @U6 int = (SELECT Id FROM @U WHERE K = 6), @U7 int = (SELECT Id FROM @U WHERE K = 7), @U8 int = (SELECT Id FROM @U WHERE K = 8),
            @U9 int = (SELECT Id FROM @U WHERE K = 9), @U10 int = (SELECT Id FROM @U WHERE K = 10), @U11 int = (SELECT Id FROM @U WHERE K = 11);

    -- Dioceses: D1 closed with an administrator (contact person), D2 open, D3 deleted.
    INSERT INTO dbo.Diocese (Name, Code, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, Email, Mobile, Phone, Website, IsClosed, IsDeleted, CreatedAt, AdminUserId)
    VALUES (@Tag + N' D1', N'D1', N'1 Main Street', N'Suite 2', N'Springfield', @State, N'12345', @Country, N'd1@example.org', N'', N'555-0101', N'https://d1.example.org', 1, 0, SYSUTCDATETIME(), @U1);
    DECLARE @D1 int = CAST(SCOPE_IDENTITY() AS int);
    INSERT INTO dbo.Diocese (Name, IsClosed, IsDeleted, CreatedAt) VALUES (@Tag + N' D2', 0, 0, SYSUTCDATETIME());
    DECLARE @D2 int = CAST(SCOPE_IDENTITY() AS int);
    INSERT INTO dbo.Diocese (Name, IsClosed, IsDeleted, CreatedAt) VALUES (@Tag + N' D3 deleted', 0, 1, SYSUTCDATETIME());
    DECLARE @D3 int = CAST(SCOPE_IDENTITY() AS int);

    -- Parishes: P1 main (D1), P2 main (D1), P3 main deleted (D1), P4 main in the deleted diocese D3, P5 main of D2, M1 mission of P1, M2 mission of P2, M3 mission of the deleted P3.
    DECLARE @P TABLE (K varchar(5) PRIMARY KEY, Id int);
    DECLARE @spec TABLE (K varchar(5), DioceseId int, MainK varchar(5), Admin int, Deleted bit, Ord int);
    INSERT INTO @spec VALUES ('P1', @D1, NULL, @U2, 0, 1), ('P2', @D1, NULL, @U1, 0, 2), ('P3', @D1, NULL, NULL, 1, 3), ('P4', @D3, NULL, NULL, 0, 4), ('P5', @D2, NULL, NULL, 0, 5),
                            ('M1', @D1, 'P1', NULL, 0, 6), ('M2', @D1, 'P2', NULL, 0, 7), ('M3', @D1, 'P3', NULL, 0, 8);
    DECLARE @sk varchar(5), @sd int, @sm varchar(5), @sa int, @sdel bit;
    DECLARE spec_cursor CURSOR LOCAL FAST_FORWARD FOR SELECT K, DioceseId, MainK, Admin, Deleted FROM @spec ORDER BY Ord;
    OPEN spec_cursor;
    FETCH NEXT FROM spec_cursor INTO @sk, @sd, @sm, @sa, @sdel;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, AddressLine1, AddressLine2, City, ZipCode, CountryId, StateId, Mobile, Landline, Email, Website, StartedOn, EstablishedOn, AdminUserId, IsDeleted, CreatedAt, IsMemberRegistrationEnabled)
        VALUES (@sd, (SELECT Id FROM @P WHERE K = @sm), @Tag + N'-' + @sk, @Tag + N' ' + @sk, N'Patron', N'2 Church Road', CASE WHEN @sk = 'P1' THEN N'Hall 3' END, N'Shelbyville', N'54321', @Country, @State,
                CASE WHEN @sk = 'P2' THEN N'' ELSE N'555-0202' END, CASE WHEN @sk = 'P2' THEN N'555-0303' END, @sk + N'@example.org', N'https://p.example.org', '2000-01-01', '2000-01-01', @sa, @sdel, SYSUTCDATETIME(), 0);
        INSERT INTO @P (K, Id) VALUES (@sk, CAST(SCOPE_IDENTITY() AS int));
        FETCH NEXT FROM spec_cursor INTO @sk, @sd, @sm, @sa, @sdel;
    END
    CLOSE spec_cursor; DEALLOCATE spec_cursor;
    DECLARE @P1 int = (SELECT Id FROM @P WHERE K = 'P1'), @P2 int = (SELECT Id FROM @P WHERE K = 'P2'), @M1 int = (SELECT Id FROM @P WHERE K = 'M1'), @M2 int = (SELECT Id FROM @P WHERE K = 'M2');

    -- The organisations of the users.
    UPDATE dbo.UserDetails SET DioceseId = @D1, ParishId = @P2 WHERE Id = @U1;
    UPDATE dbo.UserDetails SET ParishId = @P1 WHERE Id IN (@U2, @U5, @U7, @U9);
    UPDATE dbo.UserDetails SET ParishId = @M1 WHERE Id = @U3;
    UPDATE dbo.UserDetails SET DioceseId = @D2 WHERE Id = @U4;
    UPDATE dbo.UserDetails SET ParishId = @M2 WHERE Id = @U6;
    UPDATE dbo.UserDetails SET DioceseId = @D1 WHERE Id = @U8;
    UPDATE dbo.UserDetails SET DioceseId = @D3 WHERE Id = @U11;
    DECLARE @n int;

    PRINT 'view: a deleted diocese, parish, mission of a deleted parish, parish of a deleted diocese and deleted account are not rows; a closed diocese is';
    SELECT @n = COUNT(1) FROM ParishAcutis.vw_CfrSyncSource WHERE Stage = 1 AND DisplayName LIKE @Tag + N'%';
    IF @n <> 2 THROW 51001, 'Dioceses: expected D1 (closed) and D2 only.', 1;
    SELECT @n = COUNT(1) FROM ParishAcutis.vw_CfrSyncSource WHERE Stage = 2 AND DisplayName LIKE @Tag + N'%';
    IF @n <> 3 THROW 51002, 'Main parishes: expected P1, P2 and P5 only.', 1;
    SELECT @n = COUNT(1) FROM ParishAcutis.vw_CfrSyncSource WHERE Stage = 3 AND DisplayName LIKE @Tag + N'%';
    IF @n <> 2 THROW 51003, 'Missions: expected M1 and M2 only.', 1;
    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'ParishAcutis.vw_CfrSyncSource') AND name LIKE N'%assword%') THROW 51007, 'The view must not expose a password.', 1;

    PRINT 'view: users by access flags (live, active, not locked, flag on and an organisation that is not deleted); one user with both flags is one row per kind';
    SELECT @n = COUNT(1) FROM ParishAcutis.vw_CfrSyncSource WHERE Stage = 4 AND EntityId IN (@U1, @U2, @U3, @U4, @U5, @U6, @U7, @U8, @U9, @U10, @U11);
    IF @n <> 2 THROW 51004, 'Diocese users: expected U1 (D1) and U4 (D2); not U8 (inactive), U11 (deleted diocese) or a user without the flag.', 1;
    SELECT @n = COUNT(1) FROM ParishAcutis.vw_CfrSyncSource WHERE Stage = 5 AND EntityId IN (@U1, @U2, @U3, @U4, @U5, @U6, @U7, @U8, @U9, @U10, @U11);
    IF @n <> 4 THROW 51005, 'Parish users: expected U1 (P2), U2 (P1), U3 (M1), U6 (M2); not U5 deleted, U7 locked, U9 flag off, U10 without a parish.', 1;
    IF NOT EXISTS (SELECT 1 FROM ParishAcutis.vw_CfrSyncSource WHERE Stage = 4 AND EntityId = @U1 AND EntityType = 'DioceseUser' AND OrgId = @D1 AND Identifier = CAST(@U1 AS varchar(20)))
       OR NOT EXISTS (SELECT 1 FROM ParishAcutis.vw_CfrSyncSource WHERE Stage = 5 AND EntityId = @U1 AND EntityType = 'ParishUser' AND OrgId = @P2) THROW 51006, 'U1 must be a DioceseUser row and a ParishUser row.', 1;

    PRINT 'view: payload values (the phone is the mobile else the landline / phone, the contact person is the administrator, the state and country are names)';
    IF NOT EXISTS (SELECT 1 FROM ParishAcutis.vw_CfrSyncSource WHERE Stage = 1 AND EntityId = @D1 AND Phone = N'555-0101' AND ContactPerson = N'First1 Last1' AND StateName IS NOT NULL AND CountryName IS NOT NULL AND AddressLine2 = N'Suite 2') THROW 51008, 'Diocese payload values are wrong.', 1;
    IF NOT EXISTS (SELECT 1 FROM ParishAcutis.vw_CfrSyncSource WHERE Stage = 2 AND EntityId = @P2 AND Phone = N'555-0303' AND ContactPerson = N'First1 Last1') THROW 51009, 'Parish phone / contact are wrong.', 1;
    IF NOT EXISTS (SELECT 1 FROM ParishAcutis.vw_CfrSyncSource WHERE Stage = 3 AND EntityId = @M1 AND MainParishId = @P1) THROW 51010, 'Mission must carry its main parish.', 1;

    CREATE TABLE #R (Seq int IDENTITY(1, 1) NOT NULL, Stage tinyint, EntityType varchar(20), EntityId int, OrgId int, DioceseId int, MainParishId int, Identifier varchar(50), DisplayName nvarchar(255),
                     Name nvarchar(250), Code nvarchar(20), AddressLine1 nvarchar(255), AddressLine2 nvarchar(255), City nvarchar(100), StateName nvarchar(60), ZipCode nvarchar(10), CountryName nvarchar(60),
                     Email nvarchar(255), Phone nvarchar(20), Website nvarchar(255), VicariateName nvarchar(100), ContactPerson nvarchar(201), FirstName nvarchar(100), LastName nvarchar(100),
                     IsActive bit, IsLocked bit, Password nvarchar(40), ParentState tinyint, Remaining int);
    CREATE TABLE #C (EntityType varchar(20), Total int, Synced int, Failed int, Skipped int, NotSynced int, LastProcessedDate datetime2(3));
    CREATE TABLE #C0 (EntityType varchar(20), Total int, Synced int, Failed int, Skipped int, NotSynced int, LastProcessedDate datetime2(3));
    CREATE TABLE #A (Id bigint);
    CREATE TABLE #H (Id bigint, RunId uniqueidentifier, EntityType varchar(20), EntityId int, ParentDioceseId int, Identifier varchar(50), DisplayName nvarchar(255), Success bit, Outcome varchar(20), ErrorCode varchar(50),
                     ErrorMessage nvarchar(1000), ProcessedDate datetime2(3), TriggeredBy int, DryRun bit);

    PRINT '3 source Diocese kind, scope One D1 with users: D1 then its DioceseUser U1; the password only on the user row; nothing of the Parish kind';
    INSERT #R (Stage, EntityType, EntityId, OrgId, DioceseId, MainParishId, Identifier, DisplayName, Name, Code, AddressLine1, AddressLine2, City, StateName, ZipCode, CountryName, Email, Phone, Website, VicariateName, ContactPerson, FirstName, LastName, IsActive, IsLocked, Password, ParentState, Remaining)
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 1, @Scope = 2, @EntityId = @D1, @IncludeUsers = 1, @BatchSize = 100;
    IF (SELECT COUNT(1) FROM #R) <> 2 OR NOT EXISTS (SELECT 1 FROM #R WHERE EntityType = 'Diocese' AND EntityId = @D1) OR NOT EXISTS (SELECT 1 FROM #R WHERE EntityType = 'DioceseUser' AND EntityId = @U1) THROW 51011, 'Diocese kind scope One D1 must be D1 and U1.', 1;
    IF EXISTS (SELECT 1 FROM #R WHERE Stage = 1 AND Password IS NOT NULL) OR EXISTS (SELECT 1 FROM #R WHERE Stage = 4 AND ISNULL(Password, N'') <> N'Abc#1234') THROW 51016, 'Password only on the user row, decrypted.', 1;
    IF EXISTS (SELECT 1 FROM #R WHERE Remaining <> 0) THROW 51012, 'Nothing remains.', 1;
    DELETE #R;

    PRINT '3 source Parish kind, scope One P1: the parish, its mission and the users of both (U2 of P1, U3 of M1); not the deleted, locked or flag-less users';
    INSERT #R (Stage, EntityType, EntityId, OrgId, DioceseId, MainParishId, Identifier, DisplayName, Name, Code, AddressLine1, AddressLine2, City, StateName, ZipCode, CountryName, Email, Phone, Website, VicariateName, ContactPerson, FirstName, LastName, IsActive, IsLocked, Password, ParentState, Remaining)
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 2, @EntityId = @P1, @IncludeUsers = 1, @BatchSize = 100;
    IF (SELECT COUNT(1) FROM #R) <> 4 OR EXISTS (SELECT 1 FROM #R WHERE EntityId NOT IN (@P1, @M1, @U2, @U3)) THROW 51024, 'Parish kind scope One P1 must be P1, M1, U2 and U3.', 1;
    IF EXISTS (SELECT 1 FROM #R AS a JOIN #R AS b ON b.Seq = a.Seq + 1 WHERE b.Stage < a.Stage) OR (SELECT TOP (1) Stage FROM #R ORDER BY Seq DESC) <> 5 THROW 51013, 'Order: parish, mission, then the users.', 1;
    IF EXISTS (SELECT 1 FROM #R WHERE Stage = 2 AND ParentState IS NOT NULL) THROW 51041, 'A parish has no parent in the Parish kind.', 1;
    DELETE #R;

    PRINT '3 source Parish kind, scope One P2: U1 as a ParishUser with the same user id as his DioceseUser row; M2 and its user U6 (no e-mail, still a row)';
    INSERT #R (Stage, EntityType, EntityId, OrgId, DioceseId, MainParishId, Identifier, DisplayName, Name, Code, AddressLine1, AddressLine2, City, StateName, ZipCode, CountryName, Email, Phone, Website, VicariateName, ContactPerson, FirstName, LastName, IsActive, IsLocked, Password, ParentState, Remaining)
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 2, @EntityId = @P2, @IncludeUsers = 1, @BatchSize = 100;
    IF (SELECT COUNT(1) FROM #R) <> 4 OR NOT EXISTS (SELECT 1 FROM #R WHERE EntityType = 'ParishUser' AND EntityId = @U1 AND OrgId = @P2) OR NOT EXISTS (SELECT 1 FROM #R WHERE EntityType = 'ParishUser' AND EntityId = @U6 AND Email = N'') THROW 51025, 'Scope One P2 must be P2, M2, U1 and U6.', 1;
    DELETE #R;

    PRINT '3 source: no users (@IncludeUsers = 0), the cursor with its three parts and Remaining work in batches of 1';
    INSERT #R (Stage, EntityType, EntityId, OrgId, DioceseId, MainParishId, Identifier, DisplayName, Name, Code, AddressLine1, AddressLine2, City, StateName, ZipCode, CountryName, Email, Phone, Website, VicariateName, ContactPerson, FirstName, LastName, IsActive, IsLocked, Password, ParentState, Remaining)
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 2, @EntityId = @P1, @IncludeUsers = 0, @BatchSize = 100;
    IF EXISTS (SELECT 1 FROM #R WHERE Stage = 5) OR (SELECT COUNT(1) FROM #R) <> 2 THROW 51021, 'Without users the scope has P1 and M1 only.', 1;
    DELETE #R;
    DECLARE @AfterStage tinyint = NULL, @AfterOrg int = NULL, @AfterEntity int = NULL, @step int = 0, @seen int = 0, @rem int = -1;
    WHILE @step < 8
    BEGIN
        INSERT #R (Stage, EntityType, EntityId, OrgId, DioceseId, MainParishId, Identifier, DisplayName, Name, Code, AddressLine1, AddressLine2, City, StateName, ZipCode, CountryName, Email, Phone, Website, VicariateName, ContactPerson, FirstName, LastName, IsActive, IsLocked, Password, ParentState, Remaining)
        EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 2, @EntityId = @P1, @IncludeUsers = 1, @BatchSize = 1, @AfterStage = @AfterStage, @AfterOrgId = @AfterOrg, @AfterEntityId = @AfterEntity;
        IF NOT EXISTS (SELECT 1 FROM #R) BREAK;
        SELECT @AfterStage = Stage, @AfterOrg = OrgId, @AfterEntity = EntityId, @rem = Remaining FROM #R;
        SET @seen += 1;
        DELETE #R;
        SET @step += 1;
    END
    IF @seen <> 4 OR @rem <> 0 THROW 51022, 'A loop of batches of 1 must see the 4 rows of P1 and end with nothing remaining.', 1;

    PRINT '3 source scope Row: a user without a last name (diocese kind), a user of both kinds by type, a deleted diocese is not a row, the wrong kind finds nothing';
    INSERT #R (Stage, EntityType, EntityId, OrgId, DioceseId, MainParishId, Identifier, DisplayName, Name, Code, AddressLine1, AddressLine2, City, StateName, ZipCode, CountryName, Email, Phone, Website, VicariateName, ContactPerson, FirstName, LastName, IsActive, IsLocked, Password, ParentState, Remaining)
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 1, @Scope = 4, @EntityTypeId = 4, @EntityId = @U4, @BatchSize = 100;
    IF (SELECT COUNT(1) FROM #R) <> 1 OR NOT EXISTS (SELECT 1 FROM #R WHERE LastName IS NULL AND Stage = 4) THROW 51026, 'U4 must be one DioceseUser row without a last name.', 1;
    DELETE #R;
    INSERT #R (Stage, EntityType, EntityId, OrgId, DioceseId, MainParishId, Identifier, DisplayName, Name, Code, AddressLine1, AddressLine2, City, StateName, ZipCode, CountryName, Email, Phone, Website, VicariateName, ContactPerson, FirstName, LastName, IsActive, IsLocked, Password, ParentState, Remaining)
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 4, @EntityTypeId = 5, @EntityId = @U1, @BatchSize = 100;
    IF (SELECT COUNT(1) FROM #R) <> 1 OR NOT EXISTS (SELECT 1 FROM #R WHERE Stage = 5 AND OrgId = @P2) THROW 51027, 'U1 as a ParishUser is one row.', 1;
    DELETE #R;
    INSERT #R (Stage, EntityType, EntityId, OrgId, DioceseId, MainParishId, Identifier, DisplayName, Name, Code, AddressLine1, AddressLine2, City, StateName, ZipCode, CountryName, Email, Phone, Website, VicariateName, ContactPerson, FirstName, LastName, IsActive, IsLocked, Password, ParentState, Remaining)
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 4, @EntityTypeId = 5, @EntityId = @U4, @BatchSize = 100;
    IF EXISTS (SELECT 1 FROM #R) THROW 51028, 'U4 is not a ParishUser.', 1;
    INSERT #R (Stage, EntityType, EntityId, OrgId, DioceseId, MainParishId, Identifier, DisplayName, Name, Code, AddressLine1, AddressLine2, City, StateName, ZipCode, CountryName, Email, Phone, Website, VicariateName, ContactPerson, FirstName, LastName, IsActive, IsLocked, Password, ParentState, Remaining)
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 4, @EntityTypeId = 1, @EntityId = @D1, @BatchSize = 100;
    IF EXISTS (SELECT 1 FROM #R) THROW 51029, 'A diocese is not a row of the Parish kind.', 1;
    DELETE #R;

    PRINT '1 status per kind: the Diocese kind has two types, the Parish kind three; before the audit rows';
    INSERT #C0 EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 1, @Kind = 1;
    IF (SELECT COUNT(1) FROM #C0) <> 2 OR EXISTS (SELECT 1 FROM #C0 WHERE EntityType NOT IN ('Diocese', 'DioceseUser')) THROW 51030, 'Diocese kind status: Diocese and DioceseUser only.', 1;
    DELETE #C0;
    INSERT #C0 EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 1, @Kind = 2;
    IF (SELECT COUNT(1) FROM #C0) <> 3 OR EXISTS (SELECT 1 FROM #C0 WHERE EntityType NOT IN ('Parish', 'Mission', 'ParishUser')) THROW 51031, 'Parish kind status: Parish, Mission and ParishUser only.', 1;

    PRINT '4 audit: D1 synced, P1 failed, M1 skipped (parent failed), U2 (ParishUser) synced, D2 dry run only';
    DECLARE @Run uniqueidentifier = NEWID();
    DECLARE @IdD1 varchar(50) = CAST(@D1 AS varchar(50)), @IdD2 varchar(50) = CAST(@D2 AS varchar(50)), @IdP1 varchar(50) = CAST(@P1 AS varchar(50)), @IdM1 varchar(50) = CAST(@M1 AS varchar(50)), @IdU2 varchar(50) = CAST(@U2 AS varchar(50));
    INSERT #A EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 4, @RunId = @Run, @EntityTypeId = 1, @EntityId = @D1, @ParentDioceseId = @D1, @Identifier = @IdD1, @DisplayName = N'D1', @Success = 1, @Outcome = 'Created', @DryRun = 0, @TriggeredBy = 7;
    INSERT #A EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 4, @RunId = @Run, @EntityTypeId = 2, @EntityId = @P1, @ParentDioceseId = @D1, @Identifier = @IdP1, @DisplayName = N'P1', @Success = 0, @ErrorCode = 'VALIDATION_FAILED', @ErrorMessage = N'CFR answered 400.', @DryRun = 0, @TriggeredBy = 7;
    INSERT #A EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 4, @RunId = @Run, @EntityTypeId = 3, @EntityId = @M1, @ParentDioceseId = @D1, @Identifier = @IdM1, @DisplayName = N'M1', @Success = 0, @Outcome = 'Skipped', @ErrorMessage = N'Skipped: Main Parish Not Synced.', @DryRun = 0, @TriggeredBy = 7;
    INSERT #A EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 4, @RunId = @Run, @EntityTypeId = 5, @EntityId = @U2, @ParentDioceseId = @D1, @Identifier = @IdU2, @DisplayName = N'U2', @Success = 1, @Outcome = 'Updated', @DryRun = 0, @TriggeredBy = 7;
    INSERT #A EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 4, @RunId = @Run, @EntityTypeId = 1, @EntityId = @D2, @ParentDioceseId = @D2, @Identifier = @IdD2, @DisplayName = N'D2', @Success = 1, @Outcome = 'Created', @DryRun = 1, @TriggeredBy = 7;
    IF (SELECT COUNT(1) FROM #A WHERE Id > 0) <> 5 THROW 51032, 'Five audit rows were not written.', 1;
    IF NOT EXISTS (SELECT 1 FROM ParishAcutis.CfrSyncAudit WHERE RunId = @Run AND EntityType = 'Mission' AND EntityId = @M1 AND Outcome = 'Skipped' AND Success = 0 AND TriggeredBy = 7 AND DryRun = 0) THROW 51033, 'The skipped row was not stored as written.', 1;

    PRINT '1 status after: Parish kind: Parish failed +1, Mission skipped +1, ParishUser synced +1; the Diocese kind sees D1 synced and the dry-run row of D2 changes nothing';
    INSERT #C EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 1, @Kind = 2;
    IF NOT EXISTS (SELECT 1 FROM #C AS a JOIN #C0 AS b ON b.EntityType = a.EntityType WHERE a.EntityType = 'Parish' AND a.Failed = b.Failed + 1 AND a.NotSynced = b.NotSynced - 1 AND a.LastProcessedDate IS NOT NULL) THROW 51034, 'Parish counts are wrong.', 1;
    IF NOT EXISTS (SELECT 1 FROM #C AS a JOIN #C0 AS b ON b.EntityType = a.EntityType WHERE a.EntityType = 'Mission' AND a.Skipped = b.Skipped + 1 AND a.NotSynced = b.NotSynced - 1) THROW 51035, 'Mission counts are wrong.', 1;
    IF NOT EXISTS (SELECT 1 FROM #C AS a JOIN #C0 AS b ON b.EntityType = a.EntityType WHERE a.EntityType = 'ParishUser' AND a.Synced = b.Synced + 1 AND a.NotSynced = b.NotSynced - 1) THROW 51036, 'ParishUser counts are wrong.', 1;
    DELETE #C; DELETE #C0;
    INSERT #C0 EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 1, @Kind = 1;
    IF NOT EXISTS (SELECT 1 FROM #C0 WHERE EntityType = 'Diocese' AND Synced >= 1) OR EXISTS (SELECT 1 FROM #C0 WHERE EntityType = 'DioceseUser' AND Synced > 0) THROW 51037, 'Diocese kind counts are wrong.', 1;

    PRINT '3 source FailedOnly (Parish kind): P1 (failed) and M1 (skipped) only, with ParentState: M1 sees the failed P1';
    INSERT #R (Stage, EntityType, EntityId, OrgId, DioceseId, MainParishId, Identifier, DisplayName, Name, Code, AddressLine1, AddressLine2, City, StateName, ZipCode, CountryName, Email, Phone, Website, VicariateName, ContactPerson, FirstName, LastName, IsActive, IsLocked, Password, ParentState, Remaining)
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 3, @BatchSize = 100;
    IF (SELECT COUNT(1) FROM #R WHERE DioceseId = @D1) <> 2 OR NOT EXISTS (SELECT 1 FROM #R WHERE EntityId = @P1) OR NOT EXISTS (SELECT 1 FROM #R WHERE EntityId = @M1 AND ParentState = 0) THROW 51038, 'FailedOnly must hold P1 and M1 of D1; M1 has a failed parent.', 1;
    DELETE #R;

    PRINT '3 source scope One P1 with users: the user of the skipped mission sees ParentState 0; scope Row never uses the history of a parent';
    INSERT #R (Stage, EntityType, EntityId, OrgId, DioceseId, MainParishId, Identifier, DisplayName, Name, Code, AddressLine1, AddressLine2, City, StateName, ZipCode, CountryName, Email, Phone, Website, VicariateName, ContactPerson, FirstName, LastName, IsActive, IsLocked, Password, ParentState, Remaining)
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 2, @EntityId = @P1, @IncludeUsers = 1, @BatchSize = 100;
    IF NOT EXISTS (SELECT 1 FROM #R WHERE Stage = 3 AND ParentState = 0) OR NOT EXISTS (SELECT 1 FROM #R WHERE Stage = 5 AND EntityId = @U3 AND ParentState = 0) THROW 51040, 'ParentState inside scope One: the mission sees the failed parish, the user of the mission sees the skipped mission.', 1;
    DELETE #R;
    INSERT #R (Stage, EntityType, EntityId, OrgId, DioceseId, MainParishId, Identifier, DisplayName, Name, Code, AddressLine1, AddressLine2, City, StateName, ZipCode, CountryName, Email, Phone, Website, VicariateName, ContactPerson, FirstName, LastName, IsActive, IsLocked, Password, ParentState, Remaining)
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 4, @EntityTypeId = 3, @EntityId = @M1, @BatchSize = 100;
    IF (SELECT COUNT(1) FROM #R) <> 1 OR EXISTS (SELECT 1 FROM #R WHERE ParentState IS NOT NULL) THROW 51042, 'A row retry must not use the parent history.', 1;
    DELETE #R;

    PRINT '4 audit: P1 now succeeds (the latest row wins), so it leaves FailedOnly and M1 stays with a synced parent';
    INSERT #A EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 4, @RunId = @Run, @EntityTypeId = 2, @EntityId = @P1, @ParentDioceseId = @D1, @Identifier = @IdP1, @DisplayName = N'P1', @Success = 1, @Outcome = 'Updated', @DryRun = 0, @TriggeredBy = 7;
    INSERT #R (Stage, EntityType, EntityId, OrgId, DioceseId, MainParishId, Identifier, DisplayName, Name, Code, AddressLine1, AddressLine2, City, StateName, ZipCode, CountryName, Email, Phone, Website, VicariateName, ContactPerson, FirstName, LastName, IsActive, IsLocked, Password, ParentState, Remaining)
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 2, @Scope = 3, @BatchSize = 100;
    IF EXISTS (SELECT 1 FROM #R WHERE EntityId = @P1 AND Stage = 2) OR NOT EXISTS (SELECT 1 FROM #R WHERE EntityId = @M1 AND ParentState = 1) THROW 51044, 'After P1 succeeded it must leave FailedOnly and M1 sees a synced parent.', 1;
    DELETE #R;

    PRINT '5 history of P1: two rows, newest first, a cap of 1 returns one row; the dry-run row of D2 is flagged';
    INSERT #H EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 5, @EntityTypeId = 2, @EntityId = @P1, @PageSize = 50;
    IF (SELECT COUNT(1) FROM #H) <> 2 OR (SELECT TOP (1) Success FROM #H ORDER BY Id DESC) <> 1 OR (SELECT TOP (1) ErrorCode FROM #H WHERE Success = 0) <> 'VALIDATION_FAILED' THROW 51045, 'History of P1 is wrong.', 1;
    DELETE #H;
    INSERT #H EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 5, @EntityTypeId = 2, @EntityId = @P1, @PageSize = 1;
    IF (SELECT COUNT(1) FROM #H) <> 1 OR (SELECT Success FROM #H) <> 1 THROW 51046, 'A cap of 1 must return the newest row only.', 1;
    DELETE #H;
    INSERT #H EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 5, @EntityTypeId = 1, @EntityId = @D2, @PageSize = 50;
    IF (SELECT COUNT(1) FROM #H) <> 1 OR (SELECT DryRun FROM #H) <> 1 THROW 51047, 'The dry-run row is in the history but flagged.', 1;

    PRINT '2 list (output is read by eye: two result sets): the Parish kind with its latest status, a filter on the status, and the Diocese kind with a type filter';
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 2, @Kind = 2, @Search = @Tag, @PageNumber = 1, @PageSize = 5, @SortBy = N'EntityType', @SortDescending = 0;
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 2, @Kind = 2, @StatusId = 3, @Search = @Tag, @PageNumber = 1, @PageSize = 10;
    EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 2, @Kind = 1, @EntityTypeId = 4, @StatusId = 4, @PageNumber = 1, @PageSize = 10;

    PRINT 'the error paths: an unknown ActionId, an invalid scope and a missing kind end in THROW (these run last: a THROW inside the procedure dooms the test transaction)';
    BEGIN TRY
        EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 99;
        THROW 51098, 'An unknown ActionId must throw.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 50001 THROW;
    END CATCH
    BEGIN TRY
        EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 3, @Kind = 1, @Scope = 9, @BatchSize = 5;
        THROW 51099, 'An invalid scope must throw.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 50158 THROW;
    END CATCH
    BEGIN TRY
        EXEC ParishAcutis.usp_CfrSync_Manage @ActionId = 1;
        THROW 51097, 'A missing kind must throw.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 50158 THROW;
    END CATCH

    PRINT 'ALL CHECKS PASSED (rolled back)';
    ROLLBACK TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH
