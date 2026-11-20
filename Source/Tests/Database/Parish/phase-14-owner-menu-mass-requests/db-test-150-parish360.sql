-- Row check of script 150 (Parish.usp_Parish360_Get and Parish.fn_ParishCounts), Parish phase 14 step P14-C. Everything is created in ONE transaction and rolled
-- back: a fictional diocese and parish with a mission parish, two families (A with the member account, B), members, a council, a base community, a program,
-- register entries for members of both families and for non-members, activities (past, future, deleted, of a deleted council). Nothing is left behind.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-150-parish360.sql
-- Expected (read the printed result sets):
--   A staff (role 1, default rights): access row all 1; counts MissionParishes 1, Families 2, Members 3 (the archived one left out), Councils 1,
--     BaseCommunities 1, Programs 1; clergy the pastor; clusters the mission parish; sacraments: baptism 5 of 6 (latest first), matrimony 1, funeral 1;
--     activities: the 2 future ones (the past one, the deleted one and the one of the deleted council left out).
--   B role 10 with the default rights only (no register, script 148): the same counts; the access row CanReadClergy, CanReadClusters, CanReadActivities 1, every
--     register 0; no sacrament row.
--   C role 10 with a parish row Read Only on Baptism (9) and Matrimony (12): only the baptism of the family A member and the marriage whose bride is of
--     family A.
--   D a parish that does not exist: every result set empty.
--   E (script 151) role 10 with the rights of C, whose member row is in another parish (its family has a baptism recorded in this parish): no sacrament row
--     (before 151 the own-family lookup did not check the parish and the baptism "Eve Other" was listed).
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @Tag nvarchar(20) = N'dbt150';
DECLARE @pw varbinary(512) = CAST(N'not-a-password' AS varbinary(512));
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (@Tag, N'Test Diocese', '1900-01-01', '1900-01-01', N'1 Way', N'Town', @StateId, N'10000', 1, N'dbt150.d@test.local', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @Tag, N'Test Parish', N'Saint Test', '1960-01-01', '1965-01-01', N'1 Street', N'Town', @StateId, N'12345', 1, N'5551234567', N'dbt150.p@test.local');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @ParishId, @Tag + N'-M', N'Test Mission', N'Saint Mission', '2001-01-01', '2001-01-01', N'5 Road', N'Town', @StateId, N'12345', 1, N'5551234500', N'dbt150.m@test.local');
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId, N'dbt150.pastor@test.local', @pw, N'Peter', N'Pastor', 6, 1, 0, 0, 0),
 (@DioceseId, @ParishId, N'dbt150.member@test.local', @pw, N'Mia', N'Member', 10, 1, 0, 0, 1);
DECLARE @PastorId int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'dbt150.pastor@test.local');
DECLARE @MemberUserId int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'dbt150.member@test.local');
UPDATE dbo.Parish SET PastorId = @PastorId WHERE Id = @ParishId;
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, RegisteredOn) VALUES
 (@ParishId, @Tag + N'-FA', N'Alpha', N'1', N'dbt150.fa@test.local', N'1 St', N'T', N'1', 1, '2023-03-01'),
 (@ParishId, @Tag + N'-FB', N'Beta', N'1', N'dbt150.fb@test.local', N'1 St', N'T', N'1', 1, '2023-04-01');
DECLARE @FamilyA int = (SELECT Id FROM Parish.Family WHERE ParishId = @ParishId AND Code = @Tag + N'-FA');
DECLARE @FamilyB int = (SELECT Id FROM Parish.Family WHERE ParishId = @ParishId AND Code = @Tag + N'-FB');
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsArchived, UserId) VALUES
 (@ParishId, @FamilyA, @Tag + N'-M1', N'Mia', N'Alpha', '1990-01-01', 1, 1, 1, N'5550001111', 1, 0, @MemberUserId),
 (@ParishId, @FamilyA, @Tag + N'-M2', N'Ann', N'Alpha', '2020-01-01', 1, 1, 1, N'5550001112', 1, 0, NULL),
 (@ParishId, @FamilyB, @Tag + N'-M3', N'Bob', N'Beta', '2019-01-01', 0, 1, 1, N'5550001113', 1, 0, NULL),
 (@ParishId, @FamilyB, @Tag + N'-M4', N'Old', N'Beta', '1930-01-01', 0, 1, 1, N'5550001114', 1, 1, NULL);
DECLARE @AnnId int = (SELECT Id FROM Parish.Member WHERE ParishId = @ParishId AND Code = @Tag + N'-M2');
DECLARE @MiaId int = (SELECT Id FROM Parish.Member WHERE ParishId = @ParishId AND Code = @Tag + N'-M1');
DECLARE @BobId int = (SELECT Id FROM Parish.Member WHERE ParishId = @ParishId AND Code = @Tag + N'-M3');
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName) VALUES
 (@ParishId, @Tag + N'-B1', @AnnId, N'Ann', N'Alpha', 1, N'F', N'M', N'Ann', '2020-02-01', N'Church', N'Fr Zed', N'G'),
 (@ParishId, @Tag + N'-B2', @BobId, N'Bob', N'Beta', 0, N'F', N'M', N'Bob', '2019-02-01', N'Church', N'Fr Zed', N'G'),
 (@ParishId, @Tag + N'-B3', NULL, N'Cy', N'Gamma', 0, N'F', N'M', N'Cy', '2024-01-01', N'Church', N'Fr Zed', N'G'),
 (@ParishId, @Tag + N'-B4', NULL, N'Di', N'Gamma', 1, N'F', N'M', N'Di', '2024-02-01', N'Church', N'Fr Zed', N'G'),
 (@ParishId, @Tag + N'-B5', NULL, N'Ed', N'Gamma', 0, N'F', N'M', N'Ed', '2024-03-01', N'Church', N'Fr Zed', N'G'),
 (@ParishId, @Tag + N'-B6', NULL, N'Fy', N'Gamma', 1, N'F', N'M', N'Fy', '2024-04-01', N'Church', N'Fr Zed', N'G');
INSERT INTO Parish.Matrimony (ParishId, Code, GroomFirstName, GroomLastName, BrideMemberId, BrideFirstName, BrideLastName, MarriageDate, FirstWitnessName, SecondWitnessName, Place, MinisterName)
VALUES (@ParishId, @Tag + N'-X1', N'Gus', N'Groom', @MiaId, N'Mia', N'Alpha', '2015-06-01', N'W1', N'W2', N'Church', N'Fr Zed');
INSERT INTO Parish.Funeral (ParishId, Code, FirstName, LastName, DateOfDeath, PlaceOfDeath, Place, BurialDate, MinisterName)
VALUES (@ParishId, @Tag + N'-D1', N'Old', N'Beta', '2025-10-01', N'Home', N'Church', '2025-10-04', N'Fr Zed');
INSERT INTO Parish.MinistryKey (Kind) VALUES (2);
DECLARE @CouncilId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.MinistryKey (Kind) VALUES (2);
DECLARE @GoneCouncilId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Parish.Council (Id, ParishId, Name, EstablishedOn, IsActive, IsDeleted) VALUES (@CouncilId, @ParishId, N'Test Council', '2020-01-01', 1, 0), (@GoneCouncilId, @ParishId, N'Gone Council', '2020-01-01', 1, 1);
INSERT INTO Parish.BaseCommunity (ParishId, Name, AreaCovered, EstablishedOn) VALUES (@ParishId, N'Test Ward', N'North', '2005-01-01');
INSERT INTO Parish.ParishProgram (ParishId, Name, EstablishedOn) VALUES (@ParishId, N'Test Program', '2005-01-01');
DECLARE @Now datetime2(0) = CAST(SYSDATETIME() AS datetime2(0));
INSERT INTO Parish.Activity (ParishId, ParentKind, ParentId, Title, StartsAt, IsDeleted) VALUES
 (@ParishId, 0, NULL, N'Past Picnic', DATEADD(DAY, -3, @Now), 0),
 (@ParishId, 0, NULL, N'Feast Day', DATEADD(DAY, 10, @Now), 0),
 (@ParishId, 2, @CouncilId, N'Council Retreat', DATEADD(DAY, 5, @Now), 0),
 (@ParishId, 0, NULL, N'Deleted Fair', DATEADD(DAY, 2, @Now), 1),
 (@ParishId, 2, @GoneCouncilId, N'Gone Council Meeting', DATEADD(DAY, 1, @Now), 0);

PRINT N'A staff, role 1';
EXEC Parish.usp_Parish360_Get @ParishId = @ParishId, @UserId = @PastorId, @RoleId = 1;
PRINT N'B role 10, default rights';
EXEC Parish.usp_Parish360_Get @ParishId = @ParishId, @UserId = @MemberUserId, @RoleId = 10;
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, 10, 9, 2), (@ParishId, 10, 12, 2);
PRINT N'C role 10, Read Only on Baptism and Matrimony';
EXEC Parish.usp_Parish360_Get @ParishId = @ParishId, @UserId = @MemberUserId, @RoleId = 10;
PRINT N'D a parish that does not exist';
EXEC Parish.usp_Parish360_Get @ParishId = -1, @UserId = @PastorId, @RoleId = 1;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @Tag + N'-2', N'Other Parish', N'Saint Other', '1960-01-01', '1965-01-01', N'2 Street', N'Town', @StateId, N'12345', 1, N'5551234599', N'dbt150.p2@test.local');
DECLARE @OtherParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess)
VALUES (@DioceseId, @OtherParishId, N'dbt150.other@test.local', @pw, N'Eve', N'Other', 10, 1, 0, 0, 1);
DECLARE @OtherUserId int = (SELECT Id FROM dbo.UserDetails WHERE Email = N'dbt150.other@test.local');
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, RegisteredOn)
VALUES (@OtherParishId, @Tag + N'-FO', N'Other', N'1', N'dbt150.fo@test.local', N'1 St', N'T', N'1', 1, '2023-03-01');
DECLARE @FamilyO int = (SELECT Id FROM Parish.Family WHERE ParishId = @OtherParishId AND Code = @Tag + N'-FO');
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsArchived, UserId)
VALUES (@OtherParishId, @FamilyO, @Tag + N'-M5', N'Eve', N'Other', '1990-01-01', 1, 1, 1, N'5550001115', 1, 0, @OtherUserId);
DECLARE @EveId int = (SELECT Id FROM Parish.Member WHERE ParishId = @OtherParishId AND Code = @Tag + N'-M5');
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName)
VALUES (@ParishId, @Tag + N'-B7', @EveId, N'Eve', N'Other', 1, N'F', N'M', N'Eve', '1990-02-01', N'Church', N'Fr Zed', N'G');
PRINT N'E role 10 of another parish (member row in the other parish), Read Only on Baptism and Matrimony here';
EXEC Parish.usp_Parish360_Get @ParishId = @ParishId, @UserId = @OtherUserId, @RoleId = 10;

ROLLBACK TRANSACTION;
