-- Database test of script 084 (Diocese.usp_PastorTransfer_Manage): every action and every result code, in ONE transaction that is rolled back at the end, with fictional data (a temporary diocese, a
-- second diocese to prove the scope, parishes, a mission parish, a deleted parish). Nothing is left behind. The people are created with Diocese.usp_Person_Manage (script 083).
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-084-transfer.sql      (prints the list outputs with their expected values, one line per automated case: Seq, CaseName, Expected, Actual, Pass; then the summary)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(140), Expected nvarchar(80), Actual nvarchar(80), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
CREATE TABLE #x (Result int);
CREATE TABLE #t (Result int, ErrorUserId int);
CREATE TABLE #o (Id int, Name nvarchar(250), City nvarchar(100));
GO

DECLARE @d int, @d2 int, @p1 int, @p2 int, @p3 int, @p4 int, @px int, @m1 int, @pd int, @a int, @b int, @c int, @h int, @e int, @f int, @g int, @xx int, @inactive int, @r int, @u int, @mv nvarchar(max);

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Transfer Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Transfer Other Diocese'); SET @d2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'T1', N'ZZ Parish One', N'St One', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'11111', 1, N'(111) 111-1111', N'zzt1@test.local', 0); SET @p1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'T2', N'ZZ Parish Two', N'St Two', '2000-01-01', '2000-01-01', N'2 Road', N'Town', N'11111', 1, N'(111) 111-1112', N'zzt2@test.local', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'T3', N'ZZ Parish Three', N'St Three', '2000-01-01', '2000-01-01', N'3 Road', N'Town', N'11111', 1, N'(111) 111-1113', N'zzt3@test.local', 0); SET @p3 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'T4', N'ZZ Parish Four', N'St Four', '2000-01-01', '2000-01-01', N'4 Road', N'Town', N'11111', 1, N'(111) 111-1114', N'zzt4@test.local', 0); SET @p4 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled, IsDeleted)
VALUES (@d, N'TD', N'ZZ Parish Deleted', N'St D', '2000-01-01', '2000-01-01', N'5 Road', N'Town', N'11111', 1, N'(111) 111-1115', N'zztd@test.local', 0, 1); SET @pd = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, @p1, N'TM', N'ZZ Mission One', N'St M', '2000-01-01', '2000-01-01', N'6 Road', N'Hamlet', N'11111', 1, N'(111) 111-1116', N'zztm@test.local', 0); SET @m1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d2, N'TX', N'ZZ Parish Other', N'St X', '2000-01-01', '2000-01-01', N'7 Road', N'Town', N'11111', 1, N'(111) 111-1117', N'zztx@test.local', 0); SET @px = SCOPE_IDENTITY();

-- People (through the 083 insert): A pastor of P1, B pastor of P2, C and H pastors without a parish, E associate of P1, F assistant of P2, G bishop, X pastor of the other diocese, I an inactive pastor.
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'Alpha', @LastName = N'Zeta', @ContactEmail = N'a@zzt.local', @ParishId = @p1, @CreatedBy = NULL; SELECT @a = Result FROM #x;
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'Bravo', @LastName = N'Yankee', @ContactEmail = N'b@zzt.local', @ParishId = @p2, @CreatedBy = NULL; SELECT @b = Result FROM #x;
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'Charlie', @LastName = N'Xray', @ContactEmail = N'c@zzt.local', @CreatedBy = NULL; SELECT @c = Result FROM #x;
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'Hotel', @LastName = N'Whiskey', @ContactEmail = N'h@zzt.local', @CreatedBy = NULL; SELECT @h = Result FROM #x;
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 11, @FirstName = N'Echo', @LastName = N'Victor', @ContactEmail = N'e@zzt.local', @ParishId = @p1, @CreatedBy = NULL; SELECT @e = Result FROM #x;
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 12, @FirstName = N'Foxtrot', @LastName = N'Uniform', @ContactEmail = N'f@zzt.local', @ParishId = @p2, @CreatedBy = NULL; SELECT @f = Result FROM #x;
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 4, @FirstName = N'Golf', @LastName = N'Bishop', @ContactEmail = N'g@zzt.local', @CreatedBy = NULL; SELECT @g = Result FROM #x;
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d2, @RoleId = 6, @FirstName = N'Xavier', @LastName = N'Other', @ContactEmail = N'x@zzt.local', @ParishId = @px, @CreatedBy = NULL; SELECT @xx = Result FROM #x;
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'India', @LastName = N'Inactive', @ContactEmail = N'i@zzt.local', @IsActive = 0, @CreatedBy = NULL; SELECT @inactive = Result FROM #x;
INSERT #r (CaseName, Expected, Actual) VALUES ('fixture: nine people created', '9', CAST((SELECT COUNT(*) FROM dbo.UserDetails WHERE Id IN (@a, @b, @c, @h, @e, @f, @g, @xx, @inactive) AND Id > 0) AS varchar));

-- ===== OPTIONS (3) =====
DELETE #o; INSERT #o EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 3, @DioceseId = @d;
INSERT #r (CaseName, Expected, Actual) VALUES ('options: four live main parishes of the diocese (no mission, no deleted, no other diocese)', '4', CAST((SELECT COUNT(*) FROM #o) AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('options: the shape Id, Name, City', 'ZZ Parish Four|Town', (SELECT TOP 1 Name + '|' + City FROM #o ORDER BY Name));

-- ===== LIST (2): printed, with the expected value of each call =====
SELECT 'list: default sort by first name, expect 6 rows (A,B,C,E,F,H = Alpha, Bravo, Charlie, Echo, Foxtrot, Hotel), TotalCount 6; no bishop, no inactive, no other diocese; ParishName like ZZ Parish One, Town' AS Info;
EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d;
SELECT 'list: ParishId filter = P1, expect Alpha (Pastor) and Echo (Associate Pastor), TotalCount 2' AS Info;
EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @ParishId = @p1;
SELECT 'list: ParishId 0 = every parish, search Br (prefix of the first name), expect Bravo only, TotalCount 1' AS Info;
EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @ParishId = 0, @Search = N'Br';
SELECT 'list: sort lastName, expect Uniform (Foxtrot) first; page 2 of size 2 = Whiskey?? no: Uniform, Victor, Whiskey, Xray, Yankee, Zeta -> page 2 = Whiskey, Xray' AS Info;
EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @SortBy = N'lastName', @PageNumber = 2, @PageSize = 2;
SELECT 'list: sort roleName ascending, expect Foxtrot (Assistant Pastor) first, then Echo (Associate Pastor), then the four Pastors' AS Info;
EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @SortBy = N'roleName';
SELECT 'list: sort parishName descending, expect the P2 people (Bravo, Foxtrot) first' AS Info;
EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @SortBy = N'parishName', @SortDescending = 1;
SELECT 'list: sort dateFrom ascending, expect the two without a posting (Charlie, Hotel) first, DateFrom NULL' AS Info;
EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @SortBy = N'dateFrom';
SELECT 'list: other diocese, expect Xavier only' AS Info;
EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d2;
SELECT 'list: unknown sort column falls back to the first name' AS Info;
EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d, @SortBy = N'password; DROP TABLE x';

-- ===== TRANSFER: refusals (nothing may change) =====
DECLARE @histBefore int = (SELECT COUNT(*) FROM dbo.PriestHistory WHERE UserId IN (@a, @b, @c, @h, @e, @f));
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = N'[]', @TransferredBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('empty array: -7', '-7|NULL', (SELECT CAST(Result AS varchar) + '|' + ISNULL(CAST(ErrorUserId AS varchar), 'NULL') FROM #t));
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('NULL moves: -7', '-7', (SELECT CAST(Result AS varchar) FROM #t));

SET @mv = CONCAT(N'[{"UserId":', @xx, N',"TargetParishId":', @p1, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('person of another diocese: -2 with his id', '-2|' + CAST(@xx AS varchar), (SELECT CAST(Result AS varchar) + '|' + ISNULL(CAST(ErrorUserId AS varchar), 'NULL') FROM #t));
SET @mv = CONCAT(N'[{"UserId":', @g, N',"TargetParishId":', @p1, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('a bishop cannot be transferred: -2', '-2|' + CAST(@g AS varchar), (SELECT CAST(Result AS varchar) + '|' + ISNULL(CAST(ErrorUserId AS varchar), 'NULL') FROM #t));
SET @mv = CONCAT(N'[{"UserId":', @inactive, N',"TargetParishId":', @p1, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('an inactive pastor: -2', '-2|' + CAST(@inactive AS varchar), (SELECT CAST(Result AS varchar) + '|' + ISNULL(CAST(ErrorUserId AS varchar), 'NULL') FROM #t));
SET @mv = CONCAT(N'[{"TargetParishId":', @p1, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('a move with no UserId: -2 with no person', '-2|NULL', (SELECT CAST(Result AS varchar) + '|' + ISNULL(CAST(ErrorUserId AS varchar), 'NULL') FROM #t));
SET @mv = CONCAT(N'[{"UserId":', @c, N',"TargetParishId":', @p1, N',"TargetRoleId":4}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('target role 4 (bishop): -3', '-3|' + CAST(@c AS varchar), (SELECT CAST(Result AS varchar) + '|' + ISNULL(CAST(ErrorUserId AS varchar), 'NULL') FROM #t));
SET @mv = CONCAT(N'[{"UserId":', @c, N',"TargetParishId":', @p1, N'}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('no target role: -3', '-3', (SELECT CAST(Result AS varchar) FROM #t));
SET @mv = CONCAT(N'[{"UserId":', @c, N',"TargetParishId":', @m1, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('a mission parish as target: -5', '-5|' + CAST(@c AS varchar), (SELECT CAST(Result AS varchar) + '|' + ISNULL(CAST(ErrorUserId AS varchar), 'NULL') FROM #t));
SET @mv = CONCAT(N'[{"UserId":', @c, N',"TargetParishId":', @px, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('a parish of another diocese as target: -5', '-5', (SELECT CAST(Result AS varchar) FROM #t));
SET @mv = CONCAT(N'[{"UserId":', @c, N',"TargetParishId":', @pd, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('a deleted parish as target: -5', '-5', (SELECT CAST(Result AS varchar) FROM #t));
SET @mv = CONCAT(N'[{"UserId":', @c, N',"TargetParishId":', @p1, N'}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = N'[{"UserId":1,"TargetRoleId":6}]';
INSERT #r (CaseName, Expected, Actual) VALUES ('no target parish (and a person who is not ours): the person is checked first, -2', '-2', (SELECT CAST(Result AS varchar) FROM #t));
SET @mv = CONCAT(N'[{"UserId":', @c, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('no target parish: -5', '-5', (SELECT CAST(Result AS varchar) FROM #t));
SET @mv = CONCAT(N'[{"UserId":', @c, N',"TargetParishId":', @p3, N',"TargetRoleId":6},{"UserId":', @c, N',"TargetParishId":', @p4, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('the same person twice: -4', '-4|' + CAST(@c AS varchar), (SELECT CAST(Result AS varchar) + '|' + ISNULL(CAST(ErrorUserId AS varchar), 'NULL') FROM #t));
SET @mv = CONCAT(N'[{"UserId":', @c, N',"TargetParishId":', @p3, N',"TargetRoleId":6},{"UserId":', @h, N',"TargetParishId":', @p3, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('two pastors to the same parish: -6', '-6', (SELECT CAST(Result AS varchar) FROM #t));
SET @mv = CONCAT(N'[{"UserId":', @c, N',"TargetParishId":', @p3, N',"TargetRoleId":6},{"UserId":', @xx, N',"TargetParishId":', @p4, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('a valid move plus an invalid one: -2 and nothing saved', '-2|0|0', (SELECT CAST(Result AS varchar) FROM #t) + '|' + CAST((SELECT COUNT(*) FROM dbo.Parish WHERE Id = @p3 AND PastorId IS NOT NULL) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM dbo.UserDetails WHERE Id = @c AND ParishId IS NOT NULL) AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('after all refusals the history rows are unchanged', CAST(@histBefore AS varchar), CAST((SELECT COUNT(*) FROM dbo.PriestHistory WHERE UserId IN (@a, @b, @c, @h, @e, @f)) AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('after all refusals P1 still has Alpha as pastor and Echo as associate', CAST(@a AS varchar) + '|1', CAST((SELECT PastorId FROM dbo.Parish WHERE Id = @p1) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM dbo.ParishClergy WHERE ParishId = @p1 AND UserId = @e AND RoleId = 11) AS varchar));

-- ===== TRANSFER: success paths =====
-- 1. Charlie (no parish) becomes the pastor of P3, transferred by Alpha.
SET @mv = CONCAT(N'[{"UserId":', @c, N',"TargetParishId":', @p3, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv, @TransferredBy = @a;
INSERT #r (CaseName, Expected, Actual) VALUES ('simple move: Result 1, no error person', '1|NULL', (SELECT CAST(Result AS varchar) + '|' + ISNULL(CAST(ErrorUserId AS varchar), 'NULL') FROM #t));
INSERT #r (CaseName, Expected, Actual) VALUES ('simple move: P3 pastor, account parish and role', CAST(@c AS varchar) + '|' + CAST(@p3 AS varchar) + '|6', CAST((SELECT PastorId FROM dbo.Parish WHERE Id = @p3) AS varchar) + '|' + (SELECT CAST(ParishId AS varchar) + '|' + CAST(PrimaryRoleId AS varchar) FROM dbo.UserDetails WHERE Id = @c));
INSERT #r (CaseName, Expected, Actual) VALUES ('simple move: one open history row for P3, role 6, transferred by Alpha', '1|' + CAST(@p3 AS varchar) + '|6|' + CAST(@a AS varchar), (SELECT CAST(COUNT(*) AS varchar) + '|' + CAST(MAX(ParishId) AS varchar) + '|' + CAST(MAX(RoleId) AS varchar) + '|' + CAST(MAX(TransferredBy) AS varchar) FROM dbo.PriestHistory WHERE UserId = @c AND DateTo IS NULL));
INSERT #r (CaseName, Expected, Actual) VALUES ('simple move: UserRole holds exactly role 6', '1|6', (SELECT CAST(COUNT(*) AS varchar) + '|' + CAST(MAX(RoleId) AS varchar) FROM dbo.UserRole WHERE UserId = @c));
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv, @TransferredBy = @a;
INSERT #r (CaseName, Expected, Actual) VALUES ('the same move again is a no-op row: Result 0, still one open history row', '0|1', (SELECT CAST(Result AS varchar) FROM #t) + '|' + CAST((SELECT COUNT(*) FROM dbo.PriestHistory WHERE UserId = @c AND DateTo IS NULL) AS varchar));

-- 2. Hotel (no parish) takes P1 while Alpha, its pastor, is not moved: Alpha is displaced.
SET @mv = CONCAT(N'[{"UserId":', @h, N',"TargetParishId":', @p1, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv, @TransferredBy = @a;
INSERT #r (CaseName, Expected, Actual) VALUES ('displaced pastor: Result 1', '1', (SELECT CAST(Result AS varchar) FROM #t));
INSERT #r (CaseName, Expected, Actual) VALUES ('displaced pastor: P1 now has Hotel', CAST(@h AS varchar), CAST((SELECT PastorId FROM dbo.Parish WHERE Id = @p1) AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('displaced pastor: Alpha has no parish, keeps role 6, history closed, UserRole kept', 'NULL|6|0|1', (SELECT ISNULL(CAST(ParishId AS varchar), 'NULL') + '|' + CAST(PrimaryRoleId AS varchar) FROM dbo.UserDetails WHERE Id = @a) + '|' + CAST((SELECT COUNT(*) FROM dbo.PriestHistory WHERE UserId = @a AND DateTo IS NULL) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM dbo.UserRole WHERE UserId = @a AND RoleId = 6) AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('displaced pastor: Alpha has a closed history row', '1', (SELECT CAST(COUNT(*) AS varchar) FROM dbo.PriestHistory WHERE UserId = @a AND DateTo IS NOT NULL));

-- 3. Swap: Hotel (P1) and Bravo (P2) exchange parishes in one call.
SET @mv = CONCAT(N'[{"UserId":', @h, N',"TargetParishId":', @p2, N',"TargetRoleId":6},{"UserId":', @b, N',"TargetParishId":', @p1, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv, @TransferredBy = @a;
INSERT #r (CaseName, Expected, Actual) VALUES ('swap of two pastors: Result 2', '2', (SELECT CAST(Result AS varchar) FROM #t));
INSERT #r (CaseName, Expected, Actual) VALUES ('swap: P1 has Bravo, P2 has Hotel', CAST(@b AS varchar) + '|' + CAST(@h AS varchar), CAST((SELECT PastorId FROM dbo.Parish WHERE Id = @p1) AS varchar) + '|' + CAST((SELECT PastorId FROM dbo.Parish WHERE Id = @p2) AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('swap: accounts follow (Bravo P1, Hotel P2)', CAST(@p1 AS varchar) + '|' + CAST(@p2 AS varchar), (SELECT CAST(ParishId AS varchar) FROM dbo.UserDetails WHERE Id = @b) + '|' + (SELECT CAST(ParishId AS varchar) FROM dbo.UserDetails WHERE Id = @h));
INSERT #r (CaseName, Expected, Actual) VALUES ('swap: exactly one open history row each, for the new parish', '1|' + CAST(@p1 AS varchar) + '|1|' + CAST(@p2 AS varchar), (SELECT CAST(COUNT(*) AS varchar) + '|' + CAST(MAX(ParishId) AS varchar) FROM dbo.PriestHistory WHERE UserId = @b AND DateTo IS NULL) + '|' + (SELECT CAST(COUNT(*) AS varchar) + '|' + CAST(MAX(ParishId) AS varchar) FROM dbo.PriestHistory WHERE UserId = @h AND DateTo IS NULL));
INSERT #r (CaseName, Expected, Actual) VALUES ('swap: nobody was displaced (Alpha is still without a parish)', 'NULL', (SELECT ISNULL(CAST(ParishId AS varchar), 'NULL') FROM dbo.UserDetails WHERE Id = @a));

-- 4. A pastor moved out while another is moved in: Bravo (P1) goes to P4 (vacant) and Alpha (no parish) takes P1.
SET @mv = CONCAT(N'[{"UserId":', @b, N',"TargetParishId":', @p4, N',"TargetRoleId":6},{"UserId":', @a, N',"TargetParishId":', @p1, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv, @TransferredBy = @a;
INSERT #r (CaseName, Expected, Actual) VALUES ('pastor out and another in: Result 2, P1 Alpha, P4 Bravo', '2|' + CAST(@a AS varchar) + '|' + CAST(@b AS varchar), (SELECT CAST(Result AS varchar) FROM #t) + '|' + CAST((SELECT PastorId FROM dbo.Parish WHERE Id = @p1) AS varchar) + '|' + CAST((SELECT PastorId FROM dbo.Parish WHERE Id = @p4) AS varchar));

-- 5. Associate Echo (P1) becomes assistant of P2 (a clergy role change): the old clergy row and role are replaced, other roles are kept.
INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy) VALUES (@e, 10, NULL);
SET @mv = CONCAT(N'[{"UserId":', @e, N',"TargetParishId":', @p2, N',"TargetRoleId":12}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv, @TransferredBy = @a;
INSERT #r (CaseName, Expected, Actual) VALUES ('associate to assistant of another parish: Result 1', '1', (SELECT CAST(Result AS varchar) FROM #t));
INSERT #r (CaseName, Expected, Actual) VALUES ('associate to assistant: one clergy row (P2, role 12), the P1 row gone', '1|0', CAST((SELECT COUNT(*) FROM dbo.ParishClergy WHERE UserId = @e AND ParishId = @p2 AND RoleId = 12) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM dbo.ParishClergy WHERE UserId = @e AND ParishId = @p1) AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('associate to assistant: account role 12 and parish P2', '12|' + CAST(@p2 AS varchar), (SELECT CAST(PrimaryRoleId AS varchar) + '|' + CAST(ParishId AS varchar) FROM dbo.UserDetails WHERE Id = @e));
INSERT #r (CaseName, Expected, Actual) VALUES ('associate to assistant: UserRole has 12, not 11, and keeps the other role 10', '1|0|1', CAST((SELECT COUNT(*) FROM dbo.UserRole WHERE UserId = @e AND RoleId = 12) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM dbo.UserRole WHERE UserId = @e AND RoleId = 11) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM dbo.UserRole WHERE UserId = @e AND RoleId = 10) AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('associate to assistant: old history closed, one open row role 12', '1|12', CAST((SELECT COUNT(*) FROM dbo.PriestHistory WHERE UserId = @e AND DateTo IS NOT NULL) AS varchar) + '|' + CAST((SELECT RoleId FROM dbo.PriestHistory WHERE UserId = @e AND DateTo IS NULL) AS varchar));

-- 6. A pastor becomes an associate elsewhere: the pastor slot of his parish is cleared. Bravo (pastor of P4) becomes associate of P3 (whose pastor Charlie stays).
SET @mv = CONCAT(N'[{"UserId":', @b, N',"TargetParishId":', @p3, N',"TargetRoleId":11}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv, @TransferredBy = @a;
INSERT #r (CaseName, Expected, Actual) VALUES ('pastor to associate elsewhere: Result 1, P4 vacated, P3 keeps Charlie, Bravo in P3 clergy', '1|NULL|' + CAST(@c AS varchar) + '|1', (SELECT CAST(Result AS varchar) FROM #t) + '|' + (SELECT ISNULL(CAST(PastorId AS varchar), 'NULL') FROM dbo.Parish WHERE Id = @p4) + '|' + CAST((SELECT PastorId FROM dbo.Parish WHERE Id = @p3) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM dbo.ParishClergy WHERE ParishId = @p3 AND UserId = @b AND RoleId = 11) AS varchar));

-- 7. An associate becomes the pastor of a vacant parish (P4): his clergy rows go.
SET @mv = CONCAT(N'[{"UserId":', @f, N',"TargetParishId":', @p4, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv, @TransferredBy = @a;
INSERT #r (CaseName, Expected, Actual) VALUES ('assistant to pastor of a vacant parish: P4 pastor Foxtrot, his clergy rows gone, role 6', CAST(@f AS varchar) + '|0|6', CAST((SELECT PastorId FROM dbo.Parish WHERE Id = @p4) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM dbo.ParishClergy WHERE UserId = @f) AS varchar) + '|' + CAST((SELECT PrimaryRoleId FROM dbo.UserDetails WHERE Id = @f) AS varchar));

-- 8. A batch with one no-op row counts only the moved people.
SET @mv = CONCAT(N'[{"UserId":', @f, N',"TargetParishId":', @p4, N',"TargetRoleId":6},{"UserId":', @a, N',"TargetParishId":', @p2, N',"TargetRoleId":11}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d, @Moves = @mv, @TransferredBy = @a;
INSERT #r (CaseName, Expected, Actual) VALUES ('a batch with one no-op row: Result 1 (only Alpha moved)', '1', (SELECT CAST(Result AS varchar) FROM #t));
INSERT #r (CaseName, Expected, Actual) VALUES ('Alpha left P1: P1 vacant, Alpha associate of P2', 'NULL|1', (SELECT ISNULL(CAST(PastorId AS varchar), 'NULL') FROM dbo.Parish WHERE Id = @p1) + '|' + CAST((SELECT COUNT(*) FROM dbo.ParishClergy WHERE ParishId = @p2 AND UserId = @a AND RoleId = 11) AS varchar));

-- 9. Scope: the same call through the other diocese finds none of these people.
SET @mv = CONCAT(N'[{"UserId":', @a, N',"TargetParishId":', @px, N',"TargetRoleId":6}]');
DELETE #t; INSERT #t EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = @d2, @Moves = @mv;
INSERT #r (CaseName, Expected, Actual) VALUES ('another diocese cannot move my person: -2', '-2', (SELECT CAST(Result AS varchar) FROM #t));

-- 10. Every pastor now holds at most one open posting and the open-posting rule held throughout.
INSERT #r (CaseName, Expected, Actual) VALUES ('no person has two open postings', '0', CAST((SELECT COUNT(*) FROM (SELECT UserId FROM dbo.PriestHistory WHERE UserId IN (@a, @b, @c, @h, @e, @f) AND DateTo IS NULL GROUP BY UserId HAVING COUNT(*) > 1) AS d) AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('no closed row ends before it starts', '0', CAST((SELECT COUNT(*) FROM dbo.PriestHistory WHERE UserId IN (@a, @b, @c, @h, @e, @f) AND DateTo < DateFrom) AS varchar));

SELECT 'list after the moves: expect Alpha associate of P2, Bravo associate of P3, Charlie pastor of P3, Echo assistant of P2, Foxtrot pastor of P4, Hotel pastor of P2' AS Info;
EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 2, @DioceseId = @d;

SELECT Seq, CaseName, Expected, Actual, Pass FROM #r ORDER BY Seq;
SELECT COUNT(*) AS Cases, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Pass = 'FAIL' THEN 1 ELSE 0 END) AS Failed FROM #r;
ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Name LIKE N'ZZ Transfer%') AS LeftOverDioceses, (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'%@zzt.local') AS LeftOverUsers;

-- ===== UNKNOWN ACTION / INVALID JSON (a THROW dooms an open transaction, so these run after the rollback, on rows that do not exist) =====
BEGIN TRY EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 9, @DioceseId = 0; END TRY BEGIN CATCH SELECT 'unknown ActionId throws 50001' AS CaseName, '50001' AS Expected, CAST(ERROR_NUMBER() AS varchar) AS Actual, CASE WHEN ERROR_NUMBER() = 50001 THEN 'Pass' ELSE 'FAIL' END AS Pass; END CATCH
BEGIN TRY EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = 0, @Moves = N'not json'; END TRY BEGIN CATCH SELECT 'invalid JSON throws 50003' AS CaseName, '50003' AS Expected, CAST(ERROR_NUMBER() AS varchar) AS Actual, CASE WHEN ERROR_NUMBER() = 50003 THEN 'Pass' ELSE 'FAIL' END AS Pass; END CATCH
BEGIN TRY EXEC Diocese.usp_PastorTransfer_Manage @ActionId = 1, @DioceseId = 0, @Moves = N'{"UserId":1}'; END TRY BEGIN CATCH SELECT 'a JSON object instead of an array throws 50003' AS CaseName, '50003' AS Expected, CAST(ERROR_NUMBER() AS varchar) AS Actual, CASE WHEN ERROR_NUMBER() = 50003 THEN 'Pass' ELSE 'FAIL' END AS Pass; END CATCH
