-- Plan check of script 150 (Parish.usp_Parish360_Get): one fictional parish with 100,000 families, 100,000 members, 100,000 baptisms, 100,000 marriages and
-- 100,000 activities (half past, half future), inserted in ONE transaction and rolled back. Prints the elapsed ms of each call (after one warm-up call, so the
-- compile is not counted) and, with STATISTICS IO, the logical reads per table. Nothing is left behind.
--   Call 1: a staff role (1, every register): the counts, 5 baptisms and 5 marriages by IX_Baptism_List / IX_Matrimony_List, 5 activities by
--           IX_Activity_Calendar.
--   Call 2: role 10 with Read Only on Baptism and Matrimony and a family that has no entry (the worst case: the own-family filter reads the parish range).
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-plan-150-parish360.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @Tag nvarchar(20) = N'dbp150', @t0 datetime2(7);
DECLARE @pw varbinary(512) = CAST(N'not-a-password' AS varbinary(512));
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (@Tag, N'Plan Diocese', '1900-01-01', '1900-01-01', N'1 Way', N'Town', @StateId, N'10000', 1, N'dbp150.d@test.local', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @Tag, N'Plan Parish', N'Saint Plan', '1960-01-01', '1965-01-01', N'1 Street', N'Town', @StateId, N'12345', 1, N'5551234567', N'dbp150.p@test.local');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess)
VALUES (@DioceseId, @ParishId, N'dbp150.member@test.local', @pw, N'Mia', N'Member', 10, 1, 0, 0, 1);
DECLARE @MemberUserId int = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, RegisteredOn)
SELECT TOP (100000) @ParishId, CONCAT(@Tag, N'-F', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), N'Family', N'1', CONCAT(@Tag, N'.f', ROW_NUMBER() OVER (ORDER BY (SELECT NULL)), N'@test.local'),
       N'1 St', N'T', N'1', 1, '2023-03-01'
FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b;
DECLARE @OwnFamily int = (SELECT MIN(Id) FROM Parish.Family WHERE ParishId = @ParishId);
DECLARE @OtherFamily int = (SELECT MAX(Id) FROM Parish.Family WHERE ParishId = @ParishId);
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsArchived, UserId)
VALUES (@ParishId, @OwnFamily, @Tag + N'-M0', N'Mia', N'Member', '1990-01-01', 1, 1, 1, N'5550001111', 1, 0, @MemberUserId);
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsArchived)
SELECT TOP (100000) @ParishId, @OtherFamily, CONCAT(@Tag, N'-M', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), N'First', N'Last', '1990-01-01', 1, 1, 1, N'5550001111', 1, 0
FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b;
DECLARE @OtherMember int = (SELECT MAX(Id) FROM Parish.Member WHERE ParishId = @ParishId);
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName)
SELECT TOP (100000) @ParishId, CONCAT(@Tag, N'-B', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), NULL, N'First', N'Last', 1, N'F', N'M', N'B',
       DATEADD(DAY, -(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) % 20000), '2026-01-01'), N'Church', N'Fr Zed', N'G'
FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b;
INSERT INTO Parish.Matrimony (ParishId, Code, GroomFirstName, GroomLastName, BrideMemberId, BrideFirstName, BrideLastName, MarriageDate, FirstWitnessName, SecondWitnessName, Place, MinisterName)
SELECT TOP (100000) @ParishId, CONCAT(@Tag, N'-X', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), N'Gus', N'Groom', CASE WHEN ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) % 2 = 0 THEN @OtherMember END,
       N'Bea', N'Bride', DATEADD(DAY, -(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) % 20000), '2026-01-01'), N'W1', N'W2', N'Church', N'Fr Zed'
FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b;
INSERT INTO Parish.Activity (ParishId, ParentKind, ParentId, Title, StartsAt)
SELECT TOP (100000) @ParishId, 0, NULL, CONCAT(N'Activity ', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))),
       DATEADD(HOUR, (ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 50000) * 3, CAST(SYSDATETIME() AS datetime2(0)))
FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b;
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, 10, 9, 2), (@ParishId, 10, 12, 2);

SELECT (SELECT COUNT(1) FROM Parish.Family WHERE ParishId = @ParishId) AS Families, (SELECT COUNT(1) FROM Parish.Member WHERE ParishId = @ParishId) AS Members,
       (SELECT COUNT(1) FROM Parish.Baptism WHERE ParishId = @ParishId) AS Baptisms, (SELECT COUNT(1) FROM Parish.Matrimony WHERE ParishId = @ParishId) AS Marriages,
       (SELECT COUNT(1) FROM Parish.Activity WHERE ParishId = @ParishId) AS Activities;

-- warm-up (compile)
EXEC Parish.usp_Parish360_Get @ParishId = @ParishId, @UserId = 1, @RoleId = 1;
EXEC Parish.usp_Parish360_Get @ParishId = @ParishId, @UserId = @MemberUserId, @RoleId = 10;

SET STATISTICS IO ON;
PRINT N'Call 1: staff role 1';
SET @t0 = SYSDATETIME();
EXEC Parish.usp_Parish360_Get @ParishId = @ParishId, @UserId = 1, @RoleId = 1;
PRINT CONCAT(N'Call 1 elapsed ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'Call 2: role 10 with Baptism and Matrimony, no own entry';
SET @t0 = SYSDATETIME();
EXEC Parish.usp_Parish360_Get @ParishId = @ParishId, @UserId = @MemberUserId, @RoleId = 10;
PRINT CONCAT(N'Call 2 elapsed ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
