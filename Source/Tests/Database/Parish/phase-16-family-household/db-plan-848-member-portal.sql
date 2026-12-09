-- Plan check of scripts 848 and 849 (phase 16 step B) on ONE fictional parish holding 10,000 families, 100,000 members and 50,000 baptisms (linked to members),
-- inserted inside ONE transaction that is rolled back at the end: Parish.usp_SacramentalRecord_Manage 1 and 2 for a head of family, Parish.usp_FamilyProfile_Get,
-- and the Baptism list (ActionId 5) of a role 10 head, of a role 10 member who is not the head (the predicate 849 extended) and of a staff user. Every call is
-- run twice: the first compiles, the second is the steady state that is recorded (ms of one call, logical reads from STATISTICS IO).
-- Run on the development database after scripts 848 and 849 (connection values only from the Parish API configuration, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-848-member-portal.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @d int, @p int, @staff int, @headUser int, @kidUser int, @firstFamily int, @firstMember int, @headMember int, @kidMember int, @t0 datetime2, @ms int, @n int = 100000;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Portal Plan Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZPPLAN', N'ZZ Portal Plan Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.pplan.staff@plan.local', 0x01, N'Plan', N'Staff', 1); SET @staff = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.pplan.head@plan.local', 0x01, N'Plan', N'Head', 10); SET @headUser = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.pplan.kid@plan.local', 0x01, N'Plan', N'Kid', 10); SET @kidUser = SCOPE_IDENTITY();

;WITH k AS (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId)
SELECT @p, CONCAT(N'ZPP', i), CONCAT(N'PlanFamily', i), N'1', CONCAT(N'zz.pplan.f', i, N'@plan.local'), N'1', N'T', N'1', 1 FROM k;
SET @firstFamily = (SELECT MIN(Id) FROM Parish.Family WHERE ParishId = @p);

;WITH k AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
SELECT @p, @firstFamily + (i % 10000), CONCAT(N'ZPPM', i), CONCAT(N'First', i % 5000), CONCAT(N'Last', i % 9973), '1980-01-01', i % 2, 1, CASE WHEN i <= 10000 THEN 1 ELSE 8 END, N'5550000', 1 FROM k;
SET @firstMember = (SELECT MIN(Id) FROM Parish.Member WHERE ParishId = @p);
UPDATE f SET f.HeadMemberId = h.Id
FROM Parish.Family AS f CROSS APPLY (SELECT TOP (1) m.Id FROM Parish.Member AS m WHERE m.FamilyId = f.Id ORDER BY m.Id) AS h
WHERE f.ParishId = @p;

;WITH k AS (SELECT TOP (50000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName)
SELECT @p, CONCAT(N'ZPPB', i), @firstMember + i - 1, N'F', N'L', 0, N'X', N'Y', N'B', DATEADD(DAY, -i, '2020-01-01'), N'St', N'Fr', N'G' FROM k;

-- The head of the first family and one of its other members get the two sign-ins.
SET @headMember = (SELECT HeadMemberId FROM Parish.Family WHERE Id = @firstFamily);
SET @kidMember = (SELECT MIN(Id) FROM Parish.Member WHERE FamilyId = @firstFamily AND Id <> @headMember);
UPDATE Parish.Member SET UserId = @headUser WHERE Id = @headMember;
UPDATE Parish.Member SET UserId = @kidUser WHERE Id = @kidMember;

SET STATISTICS IO ON;

PRINT N'--- usp_SacramentalRecord_Manage 2, the head (compile, then steady state)';
EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 2, @ParishId = @p, @UserId = @headUser;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 2, @ParishId = @p, @UserId = @headUser;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'records (head): ', @ms, N' ms');

PRINT N'--- usp_SacramentalRecord_Manage 1, the head';
SET @t0 = SYSDATETIME();
EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'viewable members (head): ', @ms, N' ms');

PRINT N'--- usp_FamilyProfile_Get, the member who is not the head';
EXEC Parish.usp_FamilyProfile_Get @ParishId = @p, @UserId = @kidUser;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyProfile_Get @ParishId = @p, @UserId = @kidUser;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'family profile: ', @ms, N' ms');

PRINT N'--- usp_Baptism_Manage 5 (list), role 10 member who is not the head (849 predicate)';
EXEC Parish.usp_Baptism_Manage @ActionId = 5, @ParishId = @p, @UserId = @kidUser, @RoleId = 10, @PageNumber = 1, @PageSize = 20;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_Baptism_Manage @ActionId = 5, @ParishId = @p, @UserId = @kidUser, @RoleId = 10, @PageNumber = 1, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'baptism list (role 10, not head): ', @ms, N' ms');

PRINT N'--- usp_Baptism_Manage 5 (list), role 10 head';
SET @t0 = SYSDATETIME();
EXEC Parish.usp_Baptism_Manage @ActionId = 5, @ParishId = @p, @UserId = @headUser, @RoleId = 10, @PageNumber = 1, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'baptism list (role 10, head): ', @ms, N' ms');

PRINT N'--- usp_Baptism_Manage 5 (list), staff (unchanged path)';
EXEC Parish.usp_Baptism_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @PageNumber = 1, @PageSize = 20;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_Baptism_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @PageNumber = 1, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'baptism list (staff): ', @ms, N' ms');

SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
SELECT CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Code = N'ZPPLAN') THEN 'Rolled back' ELSE 'ROWS LEFT' END AS Cleanup;
