-- Plan check of script 748 (phase 16 step A): the cost of TR_Member_FamilyMembership on a set-based insert of 100,000 members (the family import path),
-- the Head Of Family Report (Parish.usp_FamilyHead_Manage ActionId 4: page 1, the last page, an issue filter, a search, a sort) and the eligible members
-- (ActionId 1) on ONE fictional parish holding 10,000 families and 100,000 members, a fifth of the families without a valid head; all inserted inside ONE
-- transaction that is rolled back at the end. Every call is run twice: the first compiles, the second is the steady state that is recorded (ms of one call,
-- and the logical reads of STATISTICS IO from the output).
-- Run on the development database after script 748 (connection values only from the user-secrets of the Parish API, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-748-family-head.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @d int, @p int, @u int, @firstFamily int, @firstMember int, @t0 datetime2, @n int = 100000;
DECLARE @Cand TABLE (Id int, Code nvarchar(20), FullName nvarchar(210), RelationshipName nvarchar(50), IsHead bit);

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Head Plan Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZHPLAN', N'ZZ Head Plan Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.headplan.staff@plan.local', 0x01, N'Plan', N'Staff', 1);
SET @u = SCOPE_IDENTITY();

;WITH k AS (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId)
SELECT @p, CONCAT(N'ZHP', i), CONCAT(N'PlanFamily', RIGHT(CONCAT(N'0000', (i * 7919) % 10007), 5)), N'1', CONCAT(N'zz.headplan.f', i, N'@plan.local'), N'1', N'T', N'1', 1 FROM k;
SET @firstFamily = (SELECT MIN(Id) FROM Parish.Family WHERE ParishId = @p);

-- The member insert with the trigger: one statement, as the import does it.
SET @t0 = SYSDATETIME();
;WITH k AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
SELECT @p, @firstFamily + (i % 10000), CONCAT(N'ZHPM', i), CONCAT(N'First', i % 5000), CONCAT(N'Last', i % 9973),
       CASE WHEN i % 10 < 4 THEN '1980-01-01' ELSE '2015-01-01' END, i % 2, 1, CASE WHEN i % 10 < 2 THEN 1 WHEN i % 10 < 4 THEN 2 ELSE 8 END, N'5550000', 1 FROM k;
DECLARE @insertMs int = DATEDIFF(MILLISECOND, @t0, SYSDATETIME());
DECLARE @openPeriods int = (SELECT COUNT(1) FROM Parish.FamilyMembership AS fm INNER JOIN Parish.Member AS m ON m.Id = fm.MemberId WHERE m.ParishId = @p AND fm.EndedAt IS NULL);
PRINT CONCAT(N'Insert of 100,000 members with the membership trigger: ', @insertMs, N' ms; open periods written: ', @openPeriods);
SET @firstMember = (SELECT MIN(Id) FROM Parish.Member WHERE ParishId = @p);

-- Four fifths of the families get an adult father as head; the rest keep none (issue 1).
UPDATE f SET f.HeadMemberId = h.Id
FROM Parish.Family AS f
     CROSS APPLY (SELECT TOP (1) m.Id FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.RelationshipTypeId = 1 ORDER BY m.Id) AS h
WHERE f.ParishId = @p AND f.Id % 5 <> 0;

SET STATISTICS IO ON;

PRINT N'--- ActionId 4, page 1, every issue (compile, then steady state)';
EXEC Parish.usp_FamilyHead_Manage @ActionId = 4, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyHead_Manage @ActionId = 4, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
PRINT CONCAT(N'page 1: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), N' ms');

PRINT N'--- ActionId 4, page 100 sorted by name descending';
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyHead_Manage @ActionId = 4, @ParishId = @p, @PageNumber = 100, @PageSize = 20, @SortBy = N'name', @SortDescending = 1;
PRINT CONCAT(N'page 100: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), N' ms');

PRINT N'--- ActionId 4, issue 1 only';
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyHead_Manage @ActionId = 4, @ParishId = @p, @IssueType = 1, @PageNumber = 1, @PageSize = 20;
PRINT CONCAT(N'issue 1: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), N' ms');

PRINT N'--- ActionId 4, search prefix';
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyHead_Manage @ActionId = 4, @ParishId = @p, @Search = N'PlanFamily01', @PageNumber = 1, @PageSize = 20;
PRINT CONCAT(N'search: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), N' ms');

PRINT N'--- ActionId 1, eligible members of one family';
INSERT INTO @Cand EXEC Parish.usp_FamilyHead_Manage @ActionId = 1, @ParishId = @p, @FamilyId = @firstFamily; DELETE FROM @Cand;
SET @t0 = SYSDATETIME();
INSERT INTO @Cand EXEC Parish.usp_FamilyHead_Manage @ActionId = 1, @ParishId = @p, @FamilyId = @firstFamily;
DECLARE @candidateMs int = DATEDIFF(MILLISECOND, @t0, SYSDATETIME());
DECLARE @candidateRows int = (SELECT COUNT(1) FROM @Cand);
PRINT CONCAT(N'candidates: ', @candidateMs, N' ms, rows ', @candidateRows);

SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
SELECT CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Code = N'ZHPLAN') THEN 'Rolled back' ELSE 'ROWS LEFT' END AS Cleanup;
