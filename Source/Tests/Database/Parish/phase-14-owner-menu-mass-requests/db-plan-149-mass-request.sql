-- Plan check of script 149 (Parish.usp_MassRequest_Manage): the list (action 5, also the rows of report 75), the role 10 list, get by id, the duplicate check of an insert and the
-- member lookup (action 8) on ONE fictional parish holding 10,000 families, 100,000 members and 100,000 mass requests (two thirds for members, one third for visitors, spread over
-- three years of request dates), all inserted inside ONE transaction that is rolled back at the end (the last query proves the rows are gone). Every call is run twice: the first
-- compiles, the second is the steady state that is recorded (ms of one call, and the logical reads of STATISTICS IO from the output).
-- Run on the shared development database (connection values only from the user-secrets of the Parish API, the password through SQLCMDPASSWORD, never in a file):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-149-mass-request.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @d int, @p int, @u int, @memberUser int, @firstFamily int, @firstMember int, @ownMember int, @someId int, @t0 datetime2, @n int = 100000;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ MassRequest Plan Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZMRPLAN', N'ZZ MR Plan Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.mrplan.staff@plan.local', 0x01, N'Plan', N'Staff', 1);
SET @u = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.mrplan.member@plan.local', 0x01, N'Plan', N'Member', 10);
SET @memberUser = SCOPE_IDENTITY();

;WITH k AS (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId)
SELECT @p, CONCAT(N'ZPF', i), CONCAT(N'PlanFamily', RIGHT(CONCAT(N'0000', (i * 7919) % 10007), 5)), N'1', CONCAT(N'zz.mrplan.f', i, N'@plan.local'), N'1', N'T', N'1', 1 FROM k;
SET @firstFamily = (SELECT MIN(Id) FROM Parish.Family WHERE ParishId = @p);

;WITH k AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
SELECT @p, @firstFamily + (i % 10000), CONCAT(N'ZPM', i), CONCAT(N'First', i % 5000), CONCAT(N'Last', RIGHT(CONCAT(N'0000', (i * 7) % 9973), 4)), '1980-01-01', i % 2, 1, 1, N'5550000', 1 FROM k;
SET @firstMember = (SELECT MIN(Id) FROM Parish.Member WHERE ParishId = @p);
SET @ownMember = @firstMember + 17;
UPDATE Parish.Member SET UserId = @memberUser WHERE Id = @ownMember;

;WITH k AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.MassRequest (ParishId, ChurchId, RequesterKind, FamilyId, MemberId, FirstName, LastName, Email, Mobile, DedicatedTo, Intention, FirstChoiceDate, Status, CreatedAt, CreatedBy)
SELECT @p, @p, CASE WHEN i % 3 = 0 THEN 2 ELSE 3 END,
       CASE WHEN i % 3 = 0 THEN NULL ELSE @firstFamily + ((CASE WHEN i % 50 = 1 THEN 17 ELSE i % @n END) % 10000) END,
       CASE WHEN i % 3 = 0 THEN NULL WHEN i % 50 = 1 THEN @ownMember ELSE @firstMember + (i % @n) END,
       CONCAT(N'First', i % 5000), CONCAT(N'Last', RIGHT(CONCAT(N'0000', (i * 7) % 9973), 4)), N'plan@plan.local', N'5550000', N'Dedicated', CONCAT(N'Intention ', i % 100),
       DATEADD(DAY, i % 1100, '2024-01-01'), 1 + (i % 3), DATEADD(MINUTE, -i * 15, SYSUTCDATETIME()), @u
FROM k;
SET @someId = (SELECT MAX(Id) FROM Parish.MassRequest WHERE ParishId = @p) - 500;
DECLARE @all int = (SELECT COUNT(1) FROM Parish.MassRequest WHERE ParishId = @p), @own int = (SELECT COUNT(1) FROM Parish.MassRequest WHERE MemberId = @ownMember);
PRINT CONCAT(N'rows: ', @all, N' requests, ', @own, N' of the role 10 member');

-- warm-up (compiles)
EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @RoleId = 1, @PageNumber = 1, @PageSize = 20;
EXEC Parish.usp_MassRequest_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @RoleId = 1, @PageNumber = 1, @PageSize = 20;

SET STATISTICS IO ON;
PRINT N'=== 5 list, page 1 of 20, default order (newest first)'; SET @t0 = SYSDATETIME();
EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @RoleId = 1, @PageNumber = 1, @PageSize = 20;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== 5 list, page 5,000 of 20'; SET @t0 = SYSDATETIME();
EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @RoleId = 1, @PageNumber = 5000, @PageSize = 20;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== 5 list, status 1 + request dates of one month (report 75 shape, page of 100)'; SET @t0 = SYSDATETIME();
DECLARE @from date = DATEADD(MONTH, -2, CAST(SYSUTCDATETIME() AS date)), @to date = DATEADD(MONTH, -1, CAST(SYSUTCDATETIME() AS date));
EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @RoleId = 1, @Status = 1, @FromDate = @from, @ToDate = @to, @PageNumber = 1, @PageSize = 100;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== 5 list, search "Last12" sorted by firstChoiceDate'; SET @t0 = SYSDATETIME();
EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @RoleId = 1, @Search = N'Last12', @SortBy = N'firstChoiceDate', @PageNumber = 1, @PageSize = 20;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== 5 list, role 10 member (own requests only)'; SET @t0 = SYSDATETIME();
EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @memberUser, @RoleId = 10, @PageNumber = 1, @PageSize = 20;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== 4 get by id'; SET @t0 = SYSDATETIME();
EXEC Parish.usp_MassRequest_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @RoleId = 1, @Id = @someId;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== 1 insert (the duplicate check by IX_MassRequest_MemberId; -99 expected: the member already has a request on that date)'; SET @t0 = SYSDATETIME();
DECLARE @dupDate date = (SELECT TOP (1) FirstChoiceDate FROM Parish.MassRequest WHERE MemberId = @ownMember AND Status <> 3 AND IsDeleted = 0);
EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @memberUser, @RoleId = 10, @Intention = N'Plan', @FirstChoiceDate = @dupDate;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== 8 member lookup, page 1, no search'; SET @t0 = SYSDATETIME();
EXEC Parish.usp_MassRequest_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @RoleId = 1, @PageNumber = 1, @PageSize = 20;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== 8 member lookup, search "Last123"'; SET @t0 = SYSDATETIME();
EXEC Parish.usp_MassRequest_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @RoleId = 1, @Search = N'Last123', @PageNumber = 1, @PageSize = 20;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
SELECT CONCAT(N'Rows left: ', (SELECT COUNT(1) FROM dbo.Diocese WHERE Name = N'ZZ MassRequest Plan Diocese') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'zz.mrplan.%@plan.local')) AS Cleanup;
