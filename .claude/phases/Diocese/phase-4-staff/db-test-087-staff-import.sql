-- Database test of script 087 (Diocese.usp_StaffImport_Manage, actions 1 and 2): every action and every error code, in ONE transaction that is rolled back at the end, with fictional data (a temporary
-- diocese, a second diocese to prove the scope, parishes, mission parishes, roles of both dioceses, a staff member and a pastor account that already exist). Nothing is left behind. The three THROW
-- cases (unknown action, invalid JSON, missing default password) run after the rollback because a THROW dooms an open transaction; they read no data.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-087-staff-import.sql      (prints the cases: Seq, CaseName, Expected, Actual, Pass; then a summary)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(160), Expected nvarchar(120), Actual nvarchar(120), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
CREATE TABLE #x (Result int);
CREATE TABLE #e (RowNumber int, ErrorCode int);
GO

DECLARE @d int, @d2 int, @p1 int, @p2 int, @px int, @m1 int, @m2 int, @roleA int, @roleOther int, @s1 int, @stateUs int, @stateCa int, @n0 int, @n1 int, @t nvarchar(max), @rows nvarchar(max),
        @u0 int, @r0 int, @pe0 int, @st0 int, @text nvarchar(120), @base nvarchar(max), @pw nvarchar(40) = N'Defaultp@ss1';

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Import Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Import Other Diocese'); SET @d2 = SCOPE_IDENTITY();
INSERT INTO Diocese.DioceseSetting (DioceseId, IsAutoCode, StaffPrefix) VALUES (@d, 0, N'ST');
INSERT INTO Diocese.DioceseSetting (DioceseId, IsAutoCode, StaffPrefix) VALUES (@d2, 0, N'OT');
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'P1', N'ZZ Parish One', N'St One', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'11111', 1, N'(111) 111-1111', N'zz1@test.local', 0); SET @p1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'P2', N'ZZ Parish Two', N'St Two', '2000-01-01', '2000-01-01', N'2 Road', N'Town', N'11111', 1, N'(111) 111-1112', N'zz2@test.local', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d2, N'PX', N'ZZ Parish Other', N'St X', '2000-01-01', '2000-01-01', N'3 Road', N'Town', N'11111', 1, N'(111) 111-1113', N'zzx@test.local', 0); SET @px = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, @p1, N'M1', N'ZZ Mission One', N'St M', '2000-01-01', '2000-01-01', N'4 Road', N'Hamlet', N'11111', 1, N'(111) 111-1114', N'zzm1@test.local', 0); SET @m1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, @p2, N'M2', N'ZZ Mission Two', N'St N', '2000-01-01', '2000-01-01', N'5 Road', N'Hamlet', N'11111', 1, N'(111) 111-1115', N'zzm2@test.local', 0); SET @m2 = SCOPE_IDENTITY();
INSERT INTO dbo.Role (Name, RoleType, DioceseId) VALUES (N'ZZ Import Role A', 1, @d); SET @roleA = SCOPE_IDENTITY();
INSERT INTO dbo.Role (Name, RoleType, DioceseId) VALUES (N'ZZ Import Other Role', 1, @d2); SET @roleOther = SCOPE_IDENTITY();
SELECT TOP 1 @stateUs = Id FROM dbo.State WHERE CountryId = 1 ORDER BY Id;
SELECT TOP 1 @stateCa = Id FROM dbo.State WHERE CountryId = 2 ORDER BY Id;

-- existing data: a staff member (code S001, contact e-mail) and a pastor account
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S001', @FirstName = N'Ann', @LastName = N'Alpha', @Gender = 1, @LoginEmail = N'ann@zz.local', @Password = N'Passw0rd!x',
    @PrimaryRoleId = 7, @RoleIds = N'[7]', @ContactEmail = N'ann.contact@zz.local', @Mobile = N'(222) 222-2222', @AddressLine1 = N'9 Street', @City = N'Town', @StateId = @stateUs, @ZipCode = N'12345', @CountryId = 1,
    @CreatedBy = NULL;
SELECT @s1 = Result FROM #x;
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'pastor@zz.local', 0x01, N'Pastor', N'Zed', 6, 1);

-- a good row: $N row number, $C code, $E login, $X contact, $R role, $P parish, $M mission parish, $S state
SET @base = N'{"RowNumber":$N,"Code":"$C","FirstName":"Pat","LastName":"Doe","Gender":1,"Mobile":"(333) 333-3333","AddressLine1":"1 St","City":"Town","StateId":$S,"ZipCode":"12345","CountryId":1,"LoginEmail":"$E","RoleId":$R,"BirthDate":"1980-02-03","ContactEmail":"$X","BloodGroupId":2,"ParishId":$P,"MissionParishId":$M}';

-- ===== CHECK (action 1) =====
SET @t = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$N', '2'), '$C', 'S100'), '$E', 'i1@zz.local'), '$X', 'i1.c@zz.local'), '$R', '7'), '$P', CAST(@p1 AS varchar)), '$M', CAST(@m1 AS varchar)), '$S', CAST(@stateUs AS varchar));
SET @rows = N'[' + @t + N',' + REPLACE(REPLACE(REPLACE(REPLACE(@t, '"RowNumber":2', '"RowNumber":3'), 'S100', 'S101'), 'i1@zz.local', 'i2@zz.local'), 'i1.c@zz.local', 'i2.c@zz.local') + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: two good rows return no error', '0', (SELECT CAST(COUNT(*) AS varchar) FROM #e));
SELECT @u0 = COUNT(*) FROM dbo.UserDetails; SELECT @st0 = COUNT(*) FROM Diocese.Staff;
INSERT #r (CaseName, Expected, Actual) VALUES ('check changes nothing', CAST(@u0 AS varchar) + '|' + CAST(@st0 AS varchar), CAST((SELECT COUNT(*) FROM dbo.UserDetails) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM Diocese.Staff) AS varchar));

-- login e-mail: existing staff, a pastor account, and repeated in the file
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$N', '2'), '$C', 'S110'), '$E', 'ann@zz.local'), '$X', ''), '$R', '7'), '$P', 'null'), '$M', 'null'), '$S', CAST(@stateUs AS varchar)) + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: login e-mail of an existing staff member -99', '2:-99', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$N', '2'), '$C', 'S110'), '$E', 'pastor@zz.local'), '$X', ''), '$R', '7'), '$P', 'null'), '$M', 'null'), '$S', CAST(@stateUs AS varchar)) + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: login e-mail of a pastor account -99', '2:-99', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));
SET @t = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$C', 'S120'), '$E', 'rep@zz.local'), '$X', ''), '$R', '7'), '$P', 'null'), '$M', 'null'), '$S', CAST(@stateUs AS varchar));
SET @rows = N'[' + REPLACE(@t, '$N', '2') + N',' + REPLACE(REPLACE(@t, '$N', '3'), 'S120', 'S121') + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: the same login e-mail twice in the file: only the second row -99', '3:-99', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));

-- contact e-mail: existing person, repeated in the file, empty is fine, other diocese is fine
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$N', '2'), '$C', 'S130'), '$E', 'c1@zz.local'), '$X', 'ann.contact@zz.local'), '$R', '7'), '$P', 'null'), '$M', 'null'), '$S', CAST(@stateUs AS varchar)) + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: contact e-mail of an existing person -97', '2:-97', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d2, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: the same contact e-mail in another diocese is not a clash', '0', (SELECT CAST(COUNT(*) AS varchar) FROM #e));
SET @t = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$R', '7'), '$P', 'null'), '$M', 'null'), '$S', CAST(@stateUs AS varchar)), '$X', 'twice.c@zz.local');
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(@t, '$N', '2'), '$C', 'S140'), '$E', 'd1@zz.local') + N',' + REPLACE(REPLACE(REPLACE(@t, '$N', '3'), '$C', 'S141'), '$E', 'd2@zz.local') + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: the same contact e-mail twice in the file: only the second row -97', '3:-97', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$N', '2'), '$C', 'S150'), '$E', 'noc@zz.local'), '$X', ''), '$R', '7'), '$P', 'null'), '$M', 'null'), '$S', CAST(@stateUs AS varchar)) + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: an empty contact e-mail is allowed', '0', (SELECT CAST(COUNT(*) AS varchar) FROM #e));

-- code (typed codes): existing, repeated; automatic mode ignores the code
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$N', '2'), '$C', 'S001'), '$E', 'k1@zz.local'), '$X', ''), '$R', '7'), '$P', 'null'), '$M', 'null'), '$S', CAST(@stateUs AS varchar)) + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: code already used in the diocese -98', '2:-98', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));
SET @t = REPLACE(REPLACE(REPLACE(REPLACE(@base, '$R', '7'), '$P', 'null'), '$M', 'null'), '$S', CAST(@stateUs AS varchar));
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(@t, '$N', '2'), '$C', 'S160'), '$E', 'k2@zz.local'), '$X', '') + N',' + REPLACE(REPLACE(REPLACE(REPLACE(@t, '$N', '3'), '$C', 'S160'), '$E', 'k3@zz.local'), '$X', '') + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: the same code twice in the file: only the second row -98', '3:-98', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$N', '2'), '$C', 'S001'), '$E', 'k4@zz.local'), '$X', ''), '$R', '7'), '$P', 'null'), '$M', 'null'), '$S', CAST(@stateUs AS varchar)) + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d2, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: the same code in another diocese is not a clash', '0', (SELECT CAST(COUNT(*) AS varchar) FROM #e));
UPDATE Diocese.DioceseSetting SET IsAutoCode = 1 WHERE DioceseId = @d;
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$N', '2'), '$C', 'S001'), '$E', 'k5@zz.local'), '$X', ''), '$R', '7'), '$P', 'null'), '$M', 'null'), '$S', CAST(@stateUs AS varchar)) + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: automatic codes ignore the code of the file (no error)', '0', (SELECT CAST(COUNT(*) AS varchar) FROM #e));
UPDATE Diocese.DioceseSetting SET IsAutoCode = 0 WHERE DioceseId = @d;

-- parish and mission parish
-- parish and mission parish
SET @t = REPLACE(REPLACE(REPLACE(@base, '$R', '7'), '$S', CAST(@stateUs AS varchar)), '$X', '');
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@t, '$N', '2'), '$C', 'S170'), '$E', 'q1@zz.local'), '$P', CAST(@px AS varchar)), '$M', 'null') + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: a parish of another diocese -5', '2:-5', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@t, '$N', '2'), '$C', 'S171'), '$E', 'q2@zz.local'), '$P', CAST(@m1 AS varchar)), '$M', 'null') + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: a mission parish given as the parish -5', '2:-5', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@t, '$N', '2'), '$C', 'S172'), '$E', 'q3@zz.local'), '$P', CAST(@p1 AS varchar)), '$M', CAST(@m2 AS varchar)) + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: a mission parish that belongs to another parish -5', '2:-5', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@t, '$N', '2'), '$C', 'S173'), '$E', 'q4@zz.local'), '$P', 'null'), '$M', CAST(@m1 AS varchar)) + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: a mission parish of the diocese without a parish is accepted', '0', (SELECT CAST(COUNT(*) AS varchar) FROM #e));

-- role
SET @t = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$P', 'null'), '$M', 'null'), '$S', CAST(@stateUs AS varchar)), '$X', ''), '$N', '2');
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(@t, '$C', 'S180'), '$E', 'r1@zz.local'), '$R', '1') + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: role 1 (Admin) is never given -6', '2:-6', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(@t, '$C', 'S181'), '$E', 'r2@zz.local'), '$R', '6') + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: a global role that is not Staff (Pastor 6) -6', '2:-6', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(@t, '$C', 'S182'), '$E', 'r3@zz.local'), '$R', CAST(@roleOther AS varchar)) + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: a role of another diocese -6', '2:-6', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(@t, '$C', 'S183'), '$E', 'r4@zz.local'), '$R', CAST(@roleA AS varchar)) + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: a role this diocese added is accepted', '0', (SELECT CAST(COUNT(*) AS varchar) FROM #e));

-- state and country
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$N', '2'), '$C', 'S190'), '$E', 's1@zz.local'), '$X', ''), '$R', '7'), '$P', 'null'), '$M', 'null'), '$S', CAST(@stateCa AS varchar)) + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('check: a state that does not belong to the country -7', '2:-7', (SELECT CAST(RowNumber AS varchar) + ':' + CAST(ErrorCode AS varchar) FROM #e));

-- several errors on one row, listed in code order
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$N', '4'), '$C', 'S001'), '$E', 'ann@zz.local'), '$X', 'ann.contact@zz.local'), '$R', '6'), '$P', CAST(@px AS varchar)), '$M', 'null'), '$S', CAST(@stateCa AS varchar)) + N']';
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
SET @text = STUFF((SELECT ',' + CAST(ErrorCode AS varchar) FROM #e ORDER BY RowNumber, ErrorCode FOR XML PATH('')), 1, 1, '');
INSERT #r (CaseName, Expected, Actual) VALUES ('check: one row with every kind of error lists them all, in order', '-99,-98,-97,-7,-6,-5', @text);

-- ===== COMMIT (action 2) =====
SELECT @u0 = COUNT(*) FROM dbo.UserDetails; SELECT @r0 = COUNT(*) FROM dbo.UserRole; SELECT @pe0 = COUNT(*) FROM Diocese.Person; SELECT @st0 = COUNT(*) FROM Diocese.Staff;
-- a commit with one bad row (a login that exists) saves nothing
SET @t = REPLACE(REPLACE(REPLACE(REPLACE(@base, '$R', '7'), '$S', CAST(@stateUs AS varchar)), '$X', ''), '$M', 'null');
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(@t, '$N', '2'), '$C', 'S200'), '$E', 'fresh1@zz.local'), '$P', 'null') + N',' + REPLACE(REPLACE(REPLACE(REPLACE(@t, '$N', '3'), '$C', 'S201'), '$E', 'ann@zz.local'), '$P', 'null') + N']';
EXEC Diocese.usp_StaffImport_Manage @ActionId = 2, @DioceseId = @d, @Rows = @rows, @DefaultPassword = @pw, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('commit with one bad row saves nothing (accounts, roles, people, staff)', CAST(@u0 AS varchar) + '|' + CAST(@r0 AS varchar) + '|' + CAST(@pe0 AS varchar) + '|' + CAST(@st0 AS varchar),
       CAST((SELECT COUNT(*) FROM dbo.UserDetails) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM dbo.UserRole) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM Diocese.Person) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM Diocese.Staff) AS varchar));

-- a good commit with typed codes: three rows, one with a role of the diocese, a parish and a mission parish, full profile
SET @t = REPLACE(@base, '$S', CAST(@stateUs AS varchar));
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@t, '$N', '2'), '$C', 'S200'), '$E', 'ok1@zz.local'), '$X', 'ok1.c@zz.local'), '$R', '7'), '$P', CAST(@p1 AS varchar)), '$M', CAST(@m1 AS varchar)) + N','
          + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@t, '$N', '3'), '$C', 'S201'), '$E', 'ok2@zz.local'), '$X', ''), '$R', CAST(@roleA AS varchar)), '$P', 'null'), '$M', 'null') + N','
          + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@t, '$N', '5'), '$C', 'S202'), '$E', 'ok3@zz.local'), '$X', ''), '$R', '7'), '$P', CAST(@p2 AS varchar)), '$M', 'null') + N']';
EXEC Diocese.usp_StaffImport_Manage @ActionId = 2, @DioceseId = @d, @Rows = @rows, @DefaultPassword = @pw, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('commit: three accounts, three role rows, three people, three staff records', '3|3|3|3',
       CAST((SELECT COUNT(*) FROM dbo.UserDetails) - @u0 AS varchar) + '|' + CAST((SELECT COUNT(*) FROM dbo.UserRole) - @r0 AS varchar) + '|' + CAST((SELECT COUNT(*) FROM Diocese.Person) - @pe0 AS varchar) + '|' + CAST((SELECT COUNT(*) FROM Diocese.Staff) - @st0 AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('commit: account flags (diocese portal access, no parish user, active, unlocked, role, gender)', '1|NULL|1|0|7|1',
       (SELECT CAST(HasDiocesePortalAccess AS varchar) + '|' + ISNULL(CAST(ParishId AS varchar), 'NULL') + '|' + CAST(IsActive AS varchar) + '|' + CAST(IsLocked AS varchar) + '|' + CAST(PrimaryRoleId AS varchar) + '|' + CAST(Gender AS varchar) FROM dbo.UserDetails WHERE Email = N'ok1@zz.local'));
INSERT #r (CaseName, Expected, Actual) VALUES ('commit: the default password matches on every imported account', '3', (SELECT CAST(COUNT(*) AS varchar) FROM dbo.UserDetails WHERE Email IN (N'ok1@zz.local', N'ok2@zz.local', N'ok3@zz.local') AND dbo.fn_PasswordMatches(PasswordEncrypted, @pw) = 1));
INSERT #r (CaseName, Expected, Actual) VALUES ('commit: a wrong password does not match', '0', (SELECT CAST(COUNT(*) AS varchar) FROM dbo.UserDetails WHERE Email = N'ok1@zz.local' AND dbo.fn_PasswordMatches(PasswordEncrypted, N'Wrong!pass1') = 1));
INSERT #r (CaseName, Expected, Actual) VALUES ('commit: role of the diocese is the primary role and its role row', CAST(@roleA AS varchar) + '|1',
       (SELECT CAST(u.PrimaryRoleId AS varchar) + '|' + CAST((SELECT COUNT(*) FROM dbo.UserRole ur WHERE ur.UserId = u.Id AND ur.RoleId = @roleA) AS varchar) FROM dbo.UserDetails u WHERE u.Email = N'ok2@zz.local'));
INSERT #r (CaseName, Expected, Actual) VALUES ('commit: staff record code and parish', 'S200|' + CAST(@p1 AS varchar) + '/S201|NULL/S202|' + CAST(@p2 AS varchar),
       (SELECT STRING_AGG(s.Code + '|' + ISNULL(CAST(s.ParishId AS varchar), 'NULL'), '/') WITHIN GROUP (ORDER BY s.Code) FROM Diocese.Staff s INNER JOIN dbo.UserDetails u ON u.Id = s.UserId WHERE u.Email LIKE N'ok_@zz.local'));
INSERT #r (CaseName, Expected, Actual) VALUES ('commit: person profile (mobile, birth date, blood group, contact e-mail, mission parish, address, mailing same)', '(333) 333-3333|1980-02-03|2|ok1.c@zz.local|' + CAST(@m1 AS varchar) + '|1 St|' + CAST(@stateUs AS varchar) + '|1|1',
       (SELECT p.Mobile + '|' + CONVERT(varchar(10), p.BirthDate, 23) + '|' + CAST(p.BloodGroupId AS varchar) + '|' + p.ContactEmail + '|' + CAST(p.MissionParishId AS varchar) + '|' + p.AddressLine1 + '|' + CAST(p.StateId AS varchar) + '|' + CAST(p.CountryId AS varchar) + '|' + CAST(p.MailingSameAsAddress AS varchar)
        FROM Diocese.Person p INNER JOIN dbo.UserDetails u ON u.Id = p.UserId WHERE u.Email = N'ok1@zz.local'));
INSERT #r (CaseName, Expected, Actual) VALUES ('commit: nothing was written for the other diocese', '0', (SELECT CAST(COUNT(*) AS varchar) FROM Diocese.Staff WHERE DioceseId = @d2));

-- the same file again is refused (logins now exist) and saves nothing
SELECT @u0 = COUNT(*) FROM dbo.UserDetails;
EXEC Diocese.usp_StaffImport_Manage @ActionId = 2, @DioceseId = @d, @Rows = @rows, @DefaultPassword = @pw, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('commit: the same file again saves nothing', CAST(@u0 AS varchar), CAST((SELECT COUNT(*) FROM dbo.UserDetails) AS varchar));
DELETE #e; INSERT #e EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = @d, @Rows = @rows, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('the same file again: three rows with login (-99) and code (-98) errors', '3|3', (SELECT CAST(COUNT(DISTINCT RowNumber) AS varchar) + '|' + CAST(COUNT(*) / 2 AS varchar) FROM #e WHERE ErrorCode IN (-99, -98)));

-- automatic codes: one block, row order, the counter moves, the next import continues
UPDATE Diocese.DioceseSetting SET IsAutoCode = 1 WHERE DioceseId = @d;
SET @t = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@base, '$S', CAST(@stateUs AS varchar)), '$R', '7'), '$P', 'null'), '$M', 'null'), '$X', '');
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(@t, '$N', '9'), '$C', 'IGNORED'), '$E', 'au1@zz.local') + N',' + REPLACE(REPLACE(REPLACE(@t, '$N', '3'), '$C', 'IGNORED'), '$E', 'au2@zz.local') + N',' + REPLACE(REPLACE(REPLACE(@t, '$N', '6'), '$C', ''), '$E', 'au3@zz.local') + N']';
EXEC Diocese.usp_StaffImport_Manage @ActionId = 2, @DioceseId = @d, @Rows = @rows, @DefaultPassword = @pw, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('automatic commit: codes follow the prefix in row-number order, the codes of the file are ignored', 'au2@zz.local:ST1/au3@zz.local:ST2/au1@zz.local:ST3',
       (SELECT STRING_AGG(u.Email + ':' + s.Code, '/') WITHIN GROUP (ORDER BY s.Code) FROM Diocese.Staff s INNER JOIN dbo.UserDetails u ON u.Id = s.UserId WHERE u.Email LIKE N'au_@zz.local'));
INSERT #r (CaseName, Expected, Actual) VALUES ('automatic commit: the counter is at 3', '3', (SELECT CAST(LastNumber AS varchar) FROM Diocese.CodeCounter WHERE DioceseId = @d AND CodeKind = 4));
SET @rows = N'[' + REPLACE(REPLACE(REPLACE(@t, '$N', '2'), '$C', ''), '$E', 'au4@zz.local') + N']';
EXEC Diocese.usp_StaffImport_Manage @ActionId = 2, @DioceseId = @d, @Rows = @rows, @DefaultPassword = @pw, @CreatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('automatic commit: the next import continues with ST4 (numbers are never reused)', 'ST4', (SELECT s.Code FROM Diocese.Staff s INNER JOIN dbo.UserDetails u ON u.Id = s.UserId WHERE u.Email = N'au4@zz.local'));
-- the list of Staff (script 086) sees the imported people with the right scope
INSERT #r (CaseName, Expected, Actual) VALUES ('imported staff appear in the diocese staff list; none in the other diocese', '1|0',
       (SELECT CASE WHEN EXISTS (SELECT 1 FROM Diocese.Staff s INNER JOIN dbo.UserDetails u ON u.Id = s.UserId WHERE s.DioceseId = @d AND u.Email = N'ok1@zz.local' AND s.IsDeleted = 0) THEN '1' ELSE '0' END)
       + '|' + CAST((SELECT COUNT(*) FROM Diocese.Staff WHERE DioceseId = @d2) AS varchar));
GO

SELECT Seq, CaseName, Expected, Actual, Pass FROM #r ORDER BY Seq;
SELECT COUNT(*) AS Total, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Pass = 'FAIL' THEN 1 ELSE 0 END) AS Failed FROM #r;
IF @@TRANCOUNT > 0
    ROLLBACK TRANSACTION;
GO

-- the THROW cases, after the rollback (they read no data)
SET NOCOUNT ON;
DECLARE @n int;
BEGIN TRY EXEC Diocese.usp_StaffImport_Manage @ActionId = 9, @DioceseId = 1, @Rows = N'[]'; END TRY BEGIN CATCH SELECT 'unknown action' AS CaseName, ERROR_NUMBER() AS ErrorNumber, 50001 AS Expected; END CATCH
BEGIN TRY EXEC Diocese.usp_StaffImport_Manage @ActionId = 1, @DioceseId = 1, @Rows = N'not json'; END TRY BEGIN CATCH SELECT 'invalid JSON' AS CaseName, ERROR_NUMBER() AS ErrorNumber, 50003 AS Expected; END CATCH
BEGIN TRY EXEC Diocese.usp_StaffImport_Manage @ActionId = 2, @DioceseId = 1, @Rows = N'[]'; END TRY BEGIN CATCH SELECT 'no default password on commit' AS CaseName, ERROR_NUMBER() AS ErrorNumber, 50004 AS Expected; END CATCH
SELECT COUNT(*) AS LeftOverStaff FROM Diocese.Staff WHERE Code LIKE N'S2__' OR Code LIKE N'ST_';
GO

-- the duplicate-key race (a generated code that equals a code typed earlier): the procedure rolls back by itself, which would also roll back an outer test transaction, so this case runs here with
-- real rows that are deleted again (guarded: only the rows of the temporary diocese ZZ Race Test Diocese).
SET NOCOUNT ON;
DECLARE @d int, @st int, @before int, @after int, @res nvarchar(120), @rows nvarchar(max), @stateUs int;
BEGIN TRY
    INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Race Test Diocese'); SET @d = SCOPE_IDENTITY();
    INSERT INTO Diocese.DioceseSetting (DioceseId, IsAutoCode, StaffPrefix) VALUES (@d, 0, N'RC');
    SELECT TOP 1 @stateUs = Id FROM dbo.State WHERE CountryId = 1 ORDER BY Id;
    -- a staff member with the typed code RC1, then the settings switch to automatic: the first generated code is RC1 too
    CREATE TABLE #y (Result int);
    INSERT #y EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'RC1', @FirstName = N'Race', @LastName = N'One', @Gender = 0, @LoginEmail = N'race1@zz.local', @Password = N'Passw0rd!x',
        @PrimaryRoleId = 7, @RoleIds = N'[7]', @Mobile = N'(222) 222-2222', @AddressLine1 = N'9 Street', @City = N'Town', @StateId = @stateUs, @ZipCode = N'12345', @CountryId = 1, @CreatedBy = NULL;
    UPDATE Diocese.DioceseSetting SET IsAutoCode = 1 WHERE DioceseId = @d;
    SELECT @before = COUNT(*) FROM dbo.UserDetails;
    SET @rows = CONCAT(N'[{"RowNumber":2,"Code":"","FirstName":"Pat","LastName":"Doe","Gender":1,"Mobile":"(333) 333-3333","AddressLine1":"1 St","City":"Town","StateId":', @stateUs, N',"ZipCode":"12345","CountryId":1,"LoginEmail":"race2@zz.local","RoleId":7}]');
    CREATE TABLE #z (RowNumber int, ErrorCode int);
    -- the commit answers two result sets; read the first (errors) with a separate check call that shows the same list for typed codes, and the outcome through the row counts
    EXEC Diocese.usp_StaffImport_Manage @ActionId = 2, @DioceseId = @d, @Rows = @rows, @DefaultPassword = N'Defaultp@ss1', @CreatedBy = NULL;
    SELECT @after = COUNT(*) FROM dbo.UserDetails;
    SELECT 'race: generated code RC1 equals a typed code -> nothing saved, no account created' AS CaseName, CAST(@before AS varchar) AS Expected, CAST(@after AS varchar) AS Actual,
           CASE WHEN @before = @after AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = N'race2@zz.local') THEN 'Pass' ELSE 'FAIL' END AS Pass;
END TRY
BEGIN CATCH
    SELECT 'race case failed to run' AS CaseName, ERROR_MESSAGE() AS Actual, 'FAIL' AS Pass;
END CATCH;
-- cleanup of the temporary diocese (guarded by its name)
IF @d IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @d AND Name = N'ZZ Race Test Diocese')
BEGIN
    UPDATE dbo.UserDetails SET CreatedBy = NULL, UpdatedBy = NULL WHERE DioceseId = @d;
    DELETE FROM Diocese.Staff WHERE DioceseId = @d;
    DELETE FROM Diocese.Person WHERE DioceseId = @d;
    DELETE FROM dbo.UserRole WHERE UserId IN (SELECT Id FROM dbo.UserDetails WHERE DioceseId = @d);
    DELETE FROM dbo.UserDetails WHERE DioceseId = @d;
    DELETE FROM Diocese.CodeCounter WHERE DioceseId = @d;
    DELETE FROM Diocese.DioceseSetting WHERE DioceseId = @d;
    DELETE FROM dbo.Diocese WHERE Id = @d AND Name = N'ZZ Race Test Diocese';
END
SELECT COUNT(*) AS RaceLeftOver FROM dbo.Diocese WHERE Name = N'ZZ Race Test Diocese';
GO