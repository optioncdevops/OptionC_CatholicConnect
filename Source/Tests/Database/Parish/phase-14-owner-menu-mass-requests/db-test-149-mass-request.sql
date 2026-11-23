-- Database test of script 149 (Parish.usp_MassRequest_Manage, actions 1 to 8): every action and every result code in ONE transaction that is rolled back at the end, with
-- fictional data (a temporary diocese, a parish with one mission parish, a second parish to prove the scope, two families, three members of whom one signs in with role 10, and
-- a member of the other parish). Nothing is left behind. The THROW cases (unknown action, a decision that is neither 2 nor 3) run after the rollback because a THROW dooms an
-- open transaction. The row-returning actions with two result sets of different shapes (5 list, 7 options, 8 member lookup) are printed for inspection; their single values are
-- checked here through the table.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-149-mass-request.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(160), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
CREATE TABLE #x (Result int);
CREATE TABLE #d (Result int, Email nvarchar(255), FirstName nvarchar(100), LastName nvarchar(100), Intention nvarchar(100), DedicatedTo nvarchar(100), FirstChoiceDate date,
                 SecondChoiceDate date, ChurchName nvarchar(250), PaymentAmount decimal(18,2), DecisionReason nvarchar(500));
CREATE TABLE #g (Id int, ChurchId int, ChurchName nvarchar(250), RequesterKind tinyint, FamilyId int, FamilyName nvarchar(100), MemberId int, FirstName nvarchar(100),
                 LastName nvarchar(100), Email nvarchar(255), Mobile nvarchar(20), DedicatedTo nvarchar(100), Intention nvarchar(100), FirstChoiceDate date, SecondChoiceDate date,
                 AdditionalInformation nvarchar(255), Status tinyint, PaymentAmount decimal(18,2), DecisionReason nvarchar(500), RequestedAt datetime2(3), DecidedAt datetime2(3),
                 DecidedByName nvarchar(250));
GO

DECLARE @d int, @p int, @pm int, @p2 int, @f1 int, @f2 int, @fX int, @uStaff int, @uMem int, @uNoMem int, @m1 int, @m2 int, @m3 int, @mX int, @id int, @id2 int, @idV int, @n int;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ MassRequest Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZMRP1', N'ZZ MR Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, @p, N'ZMRPM', N'ZZ MR Mission', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @pm = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZMRP2', N'ZZ MR Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.mr.staff@test.local', 0x01, N'Sam', N'Staff', 1);
SET @uStaff = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.mr.member@test.local', 0x01, N'Mia', N'Member', 10);
SET @uMem = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.mr.nomember@test.local', 0x01, N'No', N'Member', 10);
SET @uNoMem = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p, N'ZMRF1', N'ZZFamOne', N'1', N'zz.mr.f1@test.local', N'1', N'T', N'1', 1);
SET @f1 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p, N'ZMRF2', N'ZZFamTwo', N'1', N'zz.mr.f2@test.local', N'1', N'T', N'1', 1);
SET @f2 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p2, N'ZMRFX', N'ZZFamOther', N'1', N'zz.mr.fx@test.local', N'1', N'T', N'1', 1);
SET @fX = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
VALUES (@p, @f1, @uMem, N'ZMRM1', N'Mia', N'ZZOne', '1980-01-01', 1, 1, 1, N'5550001', 1); SET @m1 = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, Email, BloodGroupId)
VALUES (@p, @f1, NULL, N'ZMRM2', N'Max', N'ZZOne', '1982-01-01', 0, 1, 1, N'5550002', N'zz.mr.max@test.local', 1); SET @m2 = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
VALUES (@p, @f2, NULL, N'ZMRM3', N'Ted', N'ZZTwo', '1990-01-01', 0, 1, 1, N'5550003', 1); SET @m3 = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
VALUES (@p2, @fX, NULL, N'ZMRMX', N'Xan', N'ZZOther', '1990-01-01', 0, 1, 1, N'5550009', 1); SET @mX = SCOPE_IDENTITY();

-- Action 1: insert
INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @RequesterKind = 1, @FamilyId = @f1, @MemberId = @m2,
     @Intention = N'Thanksgiving', @FirstChoiceDate = '2027-01-10', @SecondChoiceDate = '2027-01-17', @DedicatedTo = N'Our parents';
SELECT @id = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'1 staff, family request: new id; names, e-mail and mobile copied from the member', N'>0 Max ZZOne zz.mr.max@test.local 5550002 1 @p',
     CONCAT(CASE WHEN @id > 0 THEN N'>0' ELSE CAST(@id AS nvarchar(12)) END, N' ', FirstName, N' ', LastName, N' ', Email, N' ', Mobile, N' ', Status, N' ', CASE WHEN ChurchId = @p THEN N'@p' END)
     FROM Parish.MassRequest WHERE Id = @id;

INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @RequesterKind = 3, @MemberId = @m2, @Intention = N'Again',
     @FirstChoiceDate = '2027-01-10';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'1 the same member and first choice date again', N'-99', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;

INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @RequesterKind = 1, @FamilyId = @f2, @MemberId = @m2, @Intention = N'X',
     @FirstChoiceDate = '2027-02-10';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'1 family request whose member is not of the family', N'-6', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;

INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @RequesterKind = 2, @FirstName = N'Vic', @LastName = N'  ', @Intention = N'X',
     @FirstChoiceDate = '2027-02-10', @Email = N'v@test.local', @Mobile = N'5550100';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'1 visitor without a last name', N'-6', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;

INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @RequesterKind = 2, @FirstName = N'Vic', @LastName = N'Visitor',
     @Intention = N'X', @FirstChoiceDate = '2027-02-10';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'1 visitor without e-mail and mobile', N'-8', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;

INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @RequesterKind = 2, @FirstName = N'Vic', @LastName = N'Visitor',
     @Intention = N'Repose', @FirstChoiceDate = '2027-02-10', @Email = N'v@test.local', @Mobile = N'5550100', @ChurchId = @pm;
SELECT @idV = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @RequesterKind = 2, @FirstName = N'Val', @LastName = N'Visitor',
     @Intention = N'Repose', @FirstChoiceDate = '2027-02-10', @Email = N'w@test.local', @Mobile = N'5550101';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'1 two visitors on the same date at the mission parish and the parish (MR-2 fixed)', N'>0 >0 @pm',
     CONCAT(CASE WHEN @idV > 0 THEN N'>0' END, N' ', CASE WHEN Result > 0 THEN N'>0' END, N' ', (SELECT CASE WHEN ChurchId = @pm THEN N'@pm' END FROM Parish.MassRequest WHERE Id = @idV)) FROM #x;
DELETE FROM #x;

INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @RequesterKind = 3, @MemberId = @m3, @Intention = N'X',
     @FirstChoiceDate = '2027-02-10', @ChurchId = @p2;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'1 a church of another parish', N'0', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;

INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @RequesterKind = 3, @MemberId = @mX, @Intention = N'X',
     @FirstChoiceDate = '2027-02-10';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'1 a member of another parish', N'0', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;

INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @RequesterKind = 3, @MemberId = @m3, @Intention = N'X',
     @FirstChoiceDate = '2027-02-10', @SecondChoiceDate = '2027-02-10';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'1 second choice date not after the first', N'-3', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;

INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @RequesterKind = 4, @MemberId = @m3, @Intention = N'X',
     @FirstChoiceDate = '2027-02-10';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'1 an unknown requester kind', N'-6', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;

-- Role 10: the body's requester, e-mail and mobile are ignored
INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uMem, @RoleId = 10, @RequesterKind = 2, @MemberId = @m3, @FirstName = N'Fake', @LastName = N'Name',
     @Email = N'fake@test.local', @Mobile = N'9999999', @Intention = N'Birthday', @FirstChoiceDate = '2027-03-01';
SELECT @id2 = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'1 role 10: always kind 3 for the own member, own e-mail (login) and mobile', N'>0 3 @m1 @f1 Mia ZZOne zz.mr.member@test.local 5550001',
     CONCAT(CASE WHEN @id2 > 0 THEN N'>0' END, N' ', RequesterKind, N' ', CASE WHEN MemberId = @m1 THEN N'@m1' END, N' ', CASE WHEN FamilyId = @f1 THEN N'@f1' END, N' ', FirstName, N' ', LastName, N' ',
            Email, N' ', Mobile)
     FROM Parish.MassRequest WHERE Id = @id2;

INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uNoMem, @RoleId = 10, @Intention = N'X', @FirstChoiceDate = '2027-03-01';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'1 role 10 caller who is not a member', N'-7', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;

-- Action 2: update
INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @Id = @id, @RequesterKind = 3, @MemberId = @m2, @Intention = N'Thanksgiving Mass',
     @FirstChoiceDate = '2027-01-10', @Email = N'other@test.local', @Mobile = N'5551111';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'2 update by staff (own row excluded from the duplicate check); typed e-mail kept', N'1 3 Thanksgiving Mass other@test.local',
     CONCAT((SELECT Result FROM #x), N' ', RequesterKind, N' ', Intention, N' ', Email) FROM Parish.MassRequest WHERE Id = @id; DELETE FROM #x;

INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uMem, @RoleId = 10, @Id = @id, @Intention = N'Mine now', @FirstChoiceDate = '2027-01-11';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'2 role 10 updates a request that is not the own', N'0', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;

INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 2, @ParishId = @p2, @UserId = @uStaff, @RoleId = 1, @Id = @id, @RequesterKind = 2, @FirstName = N'A', @LastName = N'B',
     @Email = N'a@test.local', @Mobile = N'1', @Intention = N'X', @FirstChoiceDate = '2027-01-11';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'2 another parish', N'0', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;

INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uMem, @RoleId = 10, @Id = @id2, @Intention = N'Birthday Mass', @FirstChoiceDate = '2027-03-02',
     @DedicatedTo = N'Grandma';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'2 role 10 updates the own request', N'1 Birthday Mass 2027-03-02 Grandma',
     CONCAT((SELECT Result FROM #x), N' ', Intention, N' ', CONVERT(nchar(10), FirstChoiceDate, 23), N' ', DedicatedTo) FROM Parish.MassRequest WHERE Id = @id2; DELETE FROM #x;

-- Action 4: get by id
INSERT INTO #g EXEC Parish.usp_MassRequest_Manage @ActionId = 4, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @Id = @id;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'4 get by id (staff)', N'1 ZZFamOne ZZ MR Parish', CONCAT(COUNT(1), N' ', MAX(FamilyName), N' ', MAX(ChurchName)) FROM #g; DELETE FROM #g;
INSERT INTO #g EXEC Parish.usp_MassRequest_Manage @ActionId = 4, @ParishId = @p, @UserId = @uMem, @RoleId = 10, @Id = @id;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'4 get by id of another member''s request (role 10)', N'0', CAST(COUNT(1) AS nvarchar(12)) FROM #g; DELETE FROM #g;
INSERT INTO #g EXEC Parish.usp_MassRequest_Manage @ActionId = 4, @ParishId = @p2, @UserId = @uStaff, @RoleId = 1, @Id = @id;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'4 get by id from another parish', N'0', CAST(COUNT(1) AS nvarchar(12)) FROM #g; DELETE FROM #g;

-- Action 6: decide
INSERT INTO #d (Result) EXEC Parish.usp_MassRequest_Manage @ActionId = 6, @ParishId = @p, @UserId = @uMem, @RoleId = 10, @Id = @id2, @Status = 2, @PaymentAmount = 10;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'6 role 10 decides', N'-5', CAST(Result AS nvarchar(12)) FROM #d; DELETE FROM #d;
INSERT INTO #d (Result) EXEC Parish.usp_MassRequest_Manage @ActionId = 6, @ParishId = @p2, @UserId = @uStaff, @RoleId = 1, @Id = @id, @Status = 2, @PaymentAmount = 10;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'6 another parish', N'0', CAST(Result AS nvarchar(12)) FROM #d; DELETE FROM #d;
INSERT INTO #d EXEC Parish.usp_MassRequest_Manage @ActionId = 6, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @Id = @id, @Status = 2, @PaymentAmount = 25.50, @DecisionReason = N'ignored';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'6 approve: the mail values; the amount kept, the reason not', N'1 other@test.local Thanksgiving Mass 25.50 ZZ MR Parish',
     CONCAT(Result, N' ', Email, N' ', Intention, N' ', PaymentAmount, N' ', ChurchName, DecisionReason) FROM #d; DELETE FROM #d;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'6 approve: the row (status, amount, decider, no reason)', N'2 25.50 1 1',
     CONCAT(Status, N' ', PaymentAmount, N' ', CASE WHEN DecidedBy = @uStaff THEN 1 END, N' ', CASE WHEN DecidedAt IS NOT NULL AND DecisionReason IS NULL THEN 1 END) FROM Parish.MassRequest WHERE Id = @id;
INSERT INTO #d (Result) EXEC Parish.usp_MassRequest_Manage @ActionId = 6, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @Id = @id, @Status = 3, @DecisionReason = N'Late';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'6 reject after the approval', N'-98', CAST(Result AS nvarchar(12)) FROM #d; DELETE FROM #d;
INSERT INTO #d EXEC Parish.usp_MassRequest_Manage @ActionId = 6, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @Id = @idV, @Status = 3, @PaymentAmount = 5, @DecisionReason = N'No slot free.';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'6 reject: the reason kept, no amount (MR-3 fixed)', N'1 No slot free. |',
     CONCAT(Result, N' ', DecisionReason, N' |', PaymentAmount) FROM #d; DELETE FROM #d;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'6 reject: the row', N'3 No slot free. |', CONCAT(Status, N' ', DecisionReason, N' |', PaymentAmount) FROM Parish.MassRequest WHERE Id = @idV;

-- Rejected requests do not block a new one; approved ones block updates and deletes
INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @Id = @id, @RequesterKind = 3, @MemberId = @m2, @Intention = N'X',
     @FirstChoiceDate = '2027-01-10';
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'2 update an approved request', N'-98', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @Id = @id;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'3 delete an approved request (server-checked)', N'-98', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;

-- Action 3: delete
INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @uMem, @RoleId = 10, @Id = @idV;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'3 role 10 deletes another''s request', N'0', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @uMem, @RoleId = 10, @Id = @id2;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'3 role 10 deletes the own Requested request', N'1 1', CONCAT((SELECT Result FROM #x), N' ', IsDeleted) FROM Parish.MassRequest WHERE Id = @id2;
DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_MassRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @uMem, @RoleId = 10, @Id = @id2;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'3 delete again', N'0', CAST(Result AS nvarchar(12)) FROM #x; DELETE FROM #x;

-- Action 5 counts through the table (the result sets are printed below)
SELECT @n = COUNT(1) FROM Parish.MassRequest WHERE ParishId = @p AND IsDeleted = 0;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'live requests of the parish after the deletes', N'3', CAST(@n AS nvarchar(12)));

PRINT N'--- 5 list, staff, all (expect 3 rows, newest first, total 3)';
EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @PageNumber = 1, @PageSize = 10;
PRINT N'--- 5 list, staff, status 1, search "Val" (expect 1 row Val Visitor, total 1)';
EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @Status = 1, @Search = N'Val', @PageNumber = 1, @PageSize = 10;
PRINT N'--- 5 list, staff, church = mission parish (expect 1 row Vic Visitor rejected, total 1), sorted by requesterName';
EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @ChurchId = @pm, @SortBy = N'requesterName', @PageNumber = 1, @PageSize = 10;
PRINT N'--- 5 list, request date range in the future (expect 0 rows, total 0)';
EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @FromDate = '2099-01-01', @ToDate = '2099-12-31', @PageNumber = 1, @PageSize = 10;
PRINT N'--- 5 list, role 10 (the own request was deleted: expect 0 rows, total 0)';
EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @uMem, @RoleId = 10, @PageNumber = 1, @PageSize = 10;
PRINT N'--- 5 list, another parish (expect 0 rows, total 0)';
EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p2, @UserId = @uStaff, @RoleId = 1, @PageNumber = 1, @PageSize = 10;
PRINT N'--- 7 options, staff (expect 2 churches, parish first; no own member)';
EXEC Parish.usp_MassRequest_Manage @ActionId = 7, @ParishId = @p, @UserId = @uStaff, @RoleId = 1;
PRINT N'--- 7 options, role 10 (expect 2 churches; own member Mia ZZOne ZZFamOne zz.mr.member@test.local)';
EXEC Parish.usp_MassRequest_Manage @ActionId = 7, @ParishId = @p, @UserId = @uMem, @RoleId = 10;
PRINT N'--- 8 member lookup, staff, search "ZZOne" (expect Max and Mia, total 2)';
EXEC Parish.usp_MassRequest_Manage @ActionId = 8, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @Search = N'ZZOne', @PageNumber = 1, @PageSize = 10;
PRINT N'--- 8 member lookup, staff, search by family name "ZZFamTwo" (expect Ted, total 1)';
EXEC Parish.usp_MassRequest_Manage @ActionId = 8, @ParishId = @p, @UserId = @uStaff, @RoleId = 1, @Search = N'ZZFamTwo', @PageNumber = 1, @PageSize = 10;
PRINT N'--- 8 member lookup, role 10 (expect 0 rows, total 0)';
EXEC Parish.usp_MassRequest_Manage @ActionId = 8, @ParishId = @p, @UserId = @uMem, @RoleId = 10, @PageNumber = 1, @PageSize = 10;

SELECT Seq, CaseName, Expected, Actual, Pass FROM #r ORDER BY Seq;
SELECT CONCAT(N'Cases: ', COUNT(1), N'  Pass: ', SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END), N'  FAIL: ', SUM(CASE WHEN Pass = 'FAIL' THEN 1 ELSE 0 END)) AS Summary FROM #r;
GO

ROLLBACK TRANSACTION;
GO

BEGIN TRY EXEC Parish.usp_MassRequest_Manage @ActionId = 9, @ParishId = 1; PRINT N'FAIL unknown ActionId did not throw'; END TRY
BEGIN CATCH PRINT CONCAT(N'unknown ActionId -> ', ERROR_NUMBER(), CASE WHEN ERROR_NUMBER() = 50001 THEN N' Pass' ELSE N' FAIL' END); END CATCH
BEGIN TRY EXEC Parish.usp_MassRequest_Manage @ActionId = 6, @ParishId = 1, @Id = -1, @Status = 1; PRINT N'FAIL a decision 1 did not throw'; END TRY
BEGIN CATCH PRINT CONCAT(N'decision neither 2 nor 3 -> ', ERROR_NUMBER(), CASE WHEN ERROR_NUMBER() = 50002 THEN N' Pass' ELSE N' FAIL' END); END CATCH
SELECT CONCAT(N'Rows left: ', (SELECT COUNT(1) FROM dbo.Diocese WHERE Name = N'ZZ MassRequest Test Diocese') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'zz.mr.%@test.local')) AS Cleanup;
GO
