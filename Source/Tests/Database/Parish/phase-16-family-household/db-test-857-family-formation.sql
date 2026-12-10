-- Check of script 857 (phase 16 step F): the family formation tables, menu row 308 with its rights, and the ActionIds of Parish.usp_FamilyFormation_Manage that
-- return one result set: add and its refusals (a Member; members not of the parish, not matching, the same member, the same family, an invalid head, a
-- destination that is not one of the members' parishes, an active formation or transfer request), approve by the partner parish and by the destination with
-- the completion (F23 to F25: the leaving head refused, the member code clash, the manual family code, the new family and its head, the members and their
-- sign-ins moved, an old family left empty set Inactive, the household), reject, cancel, the partner lookup and a family's formations. The paged lists (3, 5,
-- 9, 10), the details (4) and the options (12) return several result sets and are checked by e2e-phase16-family-formation.ps1.
-- Every row is fictional and inserted inside ONE transaction that is rolled back at the end (the last query proves the rows are gone).
-- Run on the development database after script 857 (connection values only from the user-secrets of the Parish API, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-857-family-formation.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);  -- a table variable keeps its rows through the ROLLBACK
BEGIN TRANSACTION;

-- 1. The objects and the menu row.
INSERT INTO @Results (Name, Pass) SELECT N'T01 the three tables and the procedure exist; the code kind check allows 14', CASE WHEN OBJECT_ID(N'Parish.FamilyFormationRequest', N'U') IS NOT NULL
    AND OBJECT_ID(N'Parish.FamilyFormationMember', N'U') IS NOT NULL AND OBJECT_ID(N'Parish.FamilyFormationHistory', N'U') IS NOT NULL
    AND OBJECT_ID(N'Parish.usp_FamilyFormation_Manage', N'P') IS NOT NULL
    AND EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ParishCodeCounter_CodeKind' AND definition LIKE N'%<=(14)%') THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T02 menu 308 (main menu, roles 1, 6, 7, 11, 12 Read/Write, none for role 10)', CASE WHEN EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 308 AND ParentId IS NULL AND RoutePath = N'/family-formations' AND Icon = N'UserPlus')
    AND (SELECT COUNT(1) FROM Parish.ModuleRight WHERE ParishId IS NULL AND FeatureId = 308 AND AccessRight = 1 AND RoleId IN (1, 6, 7, 11, 12)) = 5
    AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE ParishId IS NULL AND FeatureId = 308 AND RoleId = 10) THEN 1 ELSE 0 END;

-- 2. Fictional data: parish P (diocese D1, automatic codes) and parish Q (diocese D2, manual codes).
DECLARE @d1 int, @d2 int, @p int, @q int, @adminP int, @staffP int, @adminQ int, @uA int, @uC int, @f1 int, @f2 int, @f3 int, @f4 int, @f5 int, @f6 int, @hh int;
DECLARE @a int, @k int, @b int, @c int, @h int, @d int, @e int, @c2 int, @g int, @clash int, @r int, @n int, @newFamily int;
DECLARE @Adult date = DATEADD(YEAR, -30, CAST(SYSUTCDATETIME() AS date)), @Minor date = DATEADD(YEAR, -10, CAST(SYSUTCDATETIME() AS date));
DECLARE @Out TABLE (Result int, Id int NULL);
DECLARE @Partner TABLE (Id int, FullName nvarchar(210), FamilyName nvarchar(100), ParishId int, ParishName nvarchar(200), DioceseName nvarchar(200));
DECLARE @Rows TABLE (Id int, Code nvarchar(20), FamilyName nvarchar(100), NewFamilyCode nvarchar(20) NULL, NewFamilyId int NULL, FirstMemberName nvarchar(210), FirstPreviousFamilyName nvarchar(100),
                     FirstPreviousParishName nvarchar(200), SecondMemberName nvarchar(210), SecondPreviousFamilyName nvarchar(100), SecondPreviousParishName nvarchar(200),
                     DestinationParishName nvarchar(200), DestinationDioceseName nvarchar(200), Status tinyint, StatusName nvarchar(40), RequestedAt datetime2(3), EffectiveOn date NULL,
                     RequestedByName nvarchar(210) NULL, PartnerDecidedByName nvarchar(210) NULL, DestinationDecidedByName nvarchar(210) NULL, IsMyTurn bit, CanCancel bit);

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Formation Test Diocese One'); SET @d1 = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Formation Test Diocese Two'); SET @d2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d1, N'ZFFP1', N'ZZ Formation Parish P', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d2, N'ZFFQ1', N'ZZ Formation Parish Q', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @q = SCOPE_IDENTITY();
INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode, FamilyCodePrefix) VALUES (@p, 1, N'ZFP-'), (@q, 0, NULL);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d1, @p, N'zz.ff.admin@test.local', 0x01, N'Ada', N'AdminP', 1); SET @adminP = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d1, @p, N'zz.ff.staff@test.local', 0x01, N'Sam', N'StaffP', 7); SET @staffP = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d2, @q, N'zz.ff.adminq@test.local', 0x01, N'Abe', N'AdminQ', 1); SET @adminQ = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d1, @p, N'zz.ff.a@test.local', 0x01, N'Amy', N'One', 10); SET @uA = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d2, @q, N'zz.ff.c@test.local', 0x01, N'Cal', N'Three', 10); SET @uC = SCOPE_IDENTITY();

-- Families of P: F1 (Amy, head, and her adult son Ken), F2 (Bob alone), F4 (Dan alone), F5 (Eve alone); of Q: F3 (Hal, head, and Cal), F6 (Gus, head, and Cid).
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZFF1', N'One', N'1', N'zz.ff1@test.local', N'1', N'T', N'1', 1, @adminP); SET @f1 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZFF2', N'Two', N'1', N'zz.ff2@test.local', N'1', N'T', N'1', 1, @adminP); SET @f2 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@q, N'ZFF3', N'Three', N'1', N'zz.ff3@test.local', N'1', N'T', N'1', 1, @adminQ); SET @f3 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZFF4', N'Four', N'1', N'zz.ff4@test.local', N'1', N'T', N'1', 1, @adminP); SET @f4 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZFF5', N'Five', N'1', N'zz.ff5@test.local', N'1', N'T', N'1', 1, @adminP); SET @f5 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@q, N'ZFF6', N'Six', N'1', N'zz.ff6@test.local', N'1', N'T', N'1', 1, @adminQ); SET @f6 = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy, UserId)
VALUES (@p, @f1, N'ZFF-A', N'Amy', N'One', @Adult, 0, 1, 2, N'1', 1, @adminP, @uA); SET @a = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f1, N'ZFF-K', N'Ken', N'One', @Adult, 1, 1, 8, N'1', 1, @adminP); SET @k = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f2, N'ZFF-B', N'Bob', N'Two', @Adult, 1, 1, 1, N'1', 1, @adminP); SET @b = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@q, @f3, N'ZFF-H', N'Hal', N'Three', @Adult, 1, 1, 1, N'1', 1, @adminQ); SET @h = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy, UserId)
VALUES (@q, @f3, N'ZFF-C', N'Cal', N'Three', '1990-05-06', 1, 1, 8, N'1', 1, @adminQ, @uC); SET @c = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f4, N'ZFF-D', N'Dan', N'Four', @Adult, 1, 1, 1, N'1', 1, @adminP); SET @d = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f5, N'ZFF-E', N'Eve', N'Five', @Adult, 0, 1, 2, N'1', 1, @adminP); SET @e = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@q, @f6, N'ZFF-G', N'Gus', N'Six', @Adult, 1, 1, 1, N'1', 1, @adminQ); SET @g = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@q, @f6, N'ZFF-C2', N'Cid', N'Six', '1992-07-08', 1, 1, 8, N'1', 1, @adminQ); SET @c2 = SCOPE_IDENTITY();
UPDATE Parish.Family SET HeadMemberId = @a WHERE Id = @f1;
UPDATE Parish.Family SET HeadMemberId = @b WHERE Id = @f2;
UPDATE Parish.Family SET HeadMemberId = @h WHERE Id = @f3;
UPDATE Parish.Family SET HeadMemberId = @d WHERE Id = @f4;
UPDATE Parish.Family SET HeadMemberId = @e WHERE Id = @f5;
UPDATE Parish.Family SET HeadMemberId = @g WHERE Id = @f6;
INSERT INTO Parish.Household (ParishId, Code, Name, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZFFHH', N'ZZ Formation Household', N'1', N'T', N'1', 1, @adminP); SET @hh = SCOPE_IDENTITY();

-- 3. ActionId 1: the refusals.
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @RoleId = 10, @FirstMemberId = @a, @SecondMemberId = @b, @FirstRelationshipTypeId = 13, @SecondRelationshipTypeId = 12, @HeadMemberId = @b, @DestinationParishId = @p, @FamilyName = N'X', @HomePhone = N'1', @Email = N'x@test.local', @AddressLine1 = N'1', @City = N'T', @ZipCode = N'1', @CountryId = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T03 a Member cannot ask (-4)', CASE WHEN (SELECT Result FROM @Out) = -4 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @c, @SecondMemberId = @b, @FirstRelationshipTypeId = 12, @SecondRelationshipTypeId = 13, @HeadMemberId = @c, @DestinationParishId = @p, @FamilyName = N'X', @HomePhone = N'1', @Email = N'x@test.local', @AddressLine1 = N'1', @City = N'T', @ZipCode = N'1', @CountryId = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T04 the first member must be of the caller''s parish (-1)', CASE WHEN (SELECT Result FROM @Out) = -1 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @d, @SecondMemberId = @c, @MemberCode = N'ZFF-C', @DateOfBirth = '1990-05-07', @FirstRelationshipTypeId = 12, @SecondRelationshipTypeId = 13, @HeadMemberId = @d, @DestinationParishId = @p, @FamilyName = N'X', @HomePhone = N'1', @Email = N'x@test.local', @AddressLine1 = N'1', @City = N'T', @ZipCode = N'1', @CountryId = 1;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @d, @SecondMemberId = @c, @FirstRelationshipTypeId = 12, @SecondRelationshipTypeId = 13, @HeadMemberId = @d, @DestinationParishId = @p, @FamilyName = N'X', @HomePhone = N'1', @Email = N'x@test.local', @AddressLine1 = N'1', @City = N'T', @ZipCode = N'1', @CountryId = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T05 a member of another parish needs the matching reference and date of birth (-1, -1)', CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = -1) = 2 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @a, @SecondMemberId = @a, @FirstRelationshipTypeId = 13, @SecondRelationshipTypeId = 12, @HeadMemberId = @a, @DestinationParishId = @p, @FamilyName = N'X', @HomePhone = N'1', @Email = N'x@test.local', @AddressLine1 = N'1', @City = N'T', @ZipCode = N'1', @CountryId = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T06 the same member twice (-2)', CASE WHEN (SELECT Result FROM @Out) = -2 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @a, @SecondMemberId = @k, @FirstRelationshipTypeId = 13, @SecondRelationshipTypeId = 12, @HeadMemberId = @a, @DestinationParishId = @p, @FamilyName = N'X', @HomePhone = N'1', @Email = N'x@test.local', @AddressLine1 = N'1', @City = N'T', @ZipCode = N'1', @CountryId = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T07 two members of the same family (-3, F15)', CASE WHEN (SELECT Result FROM @Out) = -3 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @a, @SecondMemberId = @b, @FirstRelationshipTypeId = 13, @SecondRelationshipTypeId = 12, @HeadMemberId = @k, @DestinationParishId = @p, @FamilyName = N'X', @HomePhone = N'1', @Email = N'x@test.local', @AddressLine1 = N'1', @City = N'T', @ZipCode = N'1', @CountryId = 1;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @a, @SecondMemberId = @b, @FirstRelationshipTypeId = 8, @SecondRelationshipTypeId = 12, @HeadMemberId = @a, @DestinationParishId = @p, @FamilyName = N'X', @HomePhone = N'1', @Email = N'x@test.local', @AddressLine1 = N'1', @City = N'T', @ZipCode = N'1', @CountryId = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T08 a head who is not one of the two, or whose relationship cannot head a family (-7, -7)', CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = -7) = 2 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @a, @SecondMemberId = @b, @FirstRelationshipTypeId = 13, @SecondRelationshipTypeId = 12, @HeadMemberId = @a, @DestinationParishId = @q, @FamilyName = N'X', @HomePhone = N'1', @Email = N'x@test.local', @AddressLine1 = N'1', @City = N'T', @ZipCode = N'1', @CountryId = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T09 a destination that is not one of the members'' parishes (-8, F24)', CASE WHEN (SELECT Result FROM @Out) = -8 THEN 1 ELSE 0 END; DELETE FROM @Out;

-- 4. Same parish: Amy (head of F1, which keeps Ken) and Bob; one approval by P.
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @a, @SecondMemberId = @b, @FirstRelationshipTypeId = 13, @SecondRelationshipTypeId = 12, @HeadMemberId = @b, @DestinationParishId = @p, @FamilyName = N'ZZ Formed One', @HomePhone = N'5551234567', @Email = N'zz.formed1@test.local', @AddressLine1 = N'9 New Road', @City = N'Town', @ZipCode = N'12345', @CountryId = 1, @Remarks = N'Married';
SELECT @r = Id FROM @Out WHERE Result = 1; DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T10 same parish: Pending Destination, an FF code, the two member rows, the history, the Admin told', CASE WHEN EXISTS (SELECT 1 FROM Parish.FamilyFormationRequest
    WHERE Id = @r AND Status = 2 AND RequestingParishId = @p AND PartnerParishId = @p AND DestinationParishId = @p AND Code LIKE N'FF[0-9][0-9][0-9][0-9]%' AND HeadMemberId = @b)
    AND (SELECT COUNT(1) FROM Parish.FamilyFormationMember WHERE RequestId = @r AND ((Seq = 1 AND MemberId = @a AND PreviousFamilyId = @f1) OR (Seq = 2 AND MemberId = @b AND PreviousFamilyId = @f2))) = 2
    AND EXISTS (SELECT 1 FROM Parish.FamilyFormationHistory WHERE RequestId = @r AND Action = 1)
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @adminP AND Title LIKE N'New Family Formation Request FF%') THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @a, @SecondMemberId = @d, @FirstRelationshipTypeId = 13, @SecondRelationshipTypeId = 12, @HeadMemberId = @d, @DestinationParishId = @p, @FamilyName = N'X', @HomePhone = N'1', @Email = N'x@test.local', @AddressLine1 = N'1', @City = N'T', @ZipCode = N'1', @CountryId = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T11 a member with an active formation request cannot be asked again (-9)', CASE WHEN (SELECT Result FROM @Out) = -9 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @q, @UserId = @adminQ, @RoleId = 1, @Id = @r;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T12 a parish not involved cannot approve (0); a Member never decides (-4)', CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = 0) = 1 AND (SELECT COUNT(1) FROM @Out WHERE Result = -4) = 1 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T13 Amy heads F1, which keeps Ken: the completion is refused until the head changes (-6, F25)', CASE WHEN (SELECT Result FROM @Out) = -6
    AND EXISTS (SELECT 1 FROM Parish.FamilyFormationRequest WHERE Id = @r AND Status = 2) THEN 1 ELSE 0 END; DELETE FROM @Out;
UPDATE Parish.Family SET HeadMemberId = @k, UpdatedBy = @adminP WHERE Id = @f1;
INSERT INTO dbo.UserRole (UserId, RoleId) VALUES (@uA, 7);
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T13b Amy''s sign-in also holds a staff role: the completion is refused (-10, security review)', CASE WHEN (SELECT Result FROM @Out) = -10
    AND EXISTS (SELECT 1 FROM Parish.FamilyFormationRequest WHERE Id = @r AND Status = 2) THEN 1 ELSE 0 END; DELETE FROM @Out;
DELETE FROM dbo.UserRole WHERE UserId = @uA AND RoleId = 7;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Id = @r, @Note = N'Blessings', @HouseholdId = @hh;
SELECT @newFamily = NewFamilyId FROM Parish.FamilyFormationRequest WHERE Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T14 the completion: Completed today, the new family in P with the counter code, Bob its head, the history', CASE WHEN (SELECT Result FROM @Out) = 1
    AND EXISTS (SELECT 1 FROM Parish.FamilyFormationRequest WHERE Id = @r AND Status = 5 AND EffectiveOn = CAST(SYSUTCDATETIME() AS date) AND DestinationDecidedBy = @adminP)
    AND EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @newFamily AND ParishId = @p AND Code LIKE N'ZFP-%' AND Name = N'ZZ Formed One' AND HeadMemberId = @b AND IsActive = 1)
    AND EXISTS (SELECT 1 FROM Parish.FamilyFormationHistory WHERE RequestId = @r AND Action = 5) THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T15 the two members moved with their new relationships; Ken stays in F1; Bob''s empty F2 set Inactive and its head cleared', CASE WHEN EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @a AND FamilyId = @newFamily AND RelationshipTypeId = 13)
    AND EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @b AND FamilyId = @newFamily AND RelationshipTypeId = 12)
    AND EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @k AND FamilyId = @f1)
    AND EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @f2 AND IsActive = 0 AND HeadMemberId IS NULL AND IsDeleted = 0)
    AND EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @f1 AND IsActive = 1) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T16 the household association, the membership rows and the notice to Amy''s sign-in on /family-profile (the family name, never the staff note)', CASE WHEN EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE HouseholdId = @hh AND FamilyId = @newFamily AND EndedOn IS NULL)
    AND EXISTS (SELECT 1 FROM Parish.FamilyMembership WHERE MemberId = @a AND FamilyId = @newFamily AND EndedAt IS NULL)
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @uA AND Title LIKE N'% Completed' AND LinkPath = N'/family-profile' AND Content = N'ZZ Formed One') THEN 1 ELSE 0 END;

-- 5. Two parishes, destination the requesting parish P: Dan (P) and Cal (Q, found by reference and date of birth); Q approves first.
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @d, @SecondMemberId = @c, @MemberCode = N'ZFF-C', @DateOfBirth = '1990-05-06', @FirstRelationshipTypeId = 12, @SecondRelationshipTypeId = 13, @HeadMemberId = @d, @DestinationParishId = @p, @FamilyName = N'ZZ Formed Two', @HomePhone = N'5551234567', @Email = N'zz.formed2@test.local', @AddressLine1 = N'2 New Road', @City = N'Town', @ZipCode = N'12345', @CountryId = 1;
SELECT @r = Id FROM @Out WHERE Result = 1; DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T17 two parishes, destination P: Pending Partner, Q''s Admin told', CASE WHEN EXISTS (SELECT 1 FROM Parish.FamilyFormationRequest WHERE Id = @r AND Status = 1 AND PartnerParishId = @q AND DestinationParishId = @p)
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @adminQ AND ParishId = @q AND Title LIKE N'New Family Formation Request FF%') THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T18 the destination cannot approve before the partner parish (-5)', CASE WHEN (SELECT Result FROM @Out) = -5 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @q, @UserId = @adminQ, @RoleId = 1, @Id = @r, @Note = N'Fine';
INSERT INTO @Results (Name, Pass) SELECT N'T19 Q approves: Pending Destination, the partner decision, history 2, P''s Admin told', CASE WHEN (SELECT Result FROM @Out) = 1
    AND EXISTS (SELECT 1 FROM Parish.FamilyFormationRequest WHERE Id = @r AND Status = 2 AND PartnerDecidedBy = @adminQ AND PartnerNote = N'Fine')
    AND EXISTS (SELECT 1 FROM Parish.FamilyFormationHistory WHERE RequestId = @r AND Action = 2)
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @adminP AND Title LIKE N'% Approved By The Partner Parish') THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f5, N'ZFF-C', N'Clash', N'Person', @Minor, 1, 1, 8, N'1', 1, @adminP); SET @clash = SCOPE_IDENTITY();
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T20 Cal''s reference is taken in P: the completion is refused (-13, F6)', CASE WHEN (SELECT Result FROM @Out) = -13 THEN 1 ELSE 0 END; DELETE FROM @Out;
UPDATE Parish.Member SET IsDeleted = 1 WHERE Id = @clash;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Id = @r;
SELECT @newFamily = NewFamilyId FROM Parish.FamilyFormationRequest WHERE Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T21 completed: Cal moves to P with his sign-in (parish and diocese); Hal still heads F3 in Q; Dan''s F4 is left empty and Inactive', CASE WHEN (SELECT Result FROM @Out) = 1
    AND EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @c AND FamilyId = @newFamily AND ParishId = @p)
    AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @uC AND ParishId = @p AND DioceseId = @d1)
    AND EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @f3 AND ParishId = @q AND HeadMemberId = @h AND IsActive = 1)
    AND EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @f4 AND IsActive = 0) THEN 1 ELSE 0 END; DELETE FROM @Out;

-- 6. Two parishes, destination the partner's parish Q (manual codes): Eve (P) and Cid (Q); only Q approves.
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @e, @SecondMemberId = @c2, @MemberCode = N'ZFF-C2', @DateOfBirth = '1992-07-08', @FirstRelationshipTypeId = 13, @SecondRelationshipTypeId = 12, @HeadMemberId = @e, @DestinationParishId = @q, @FamilyName = N'ZZ Formed Three', @HomePhone = N'5551234567', @Email = N'zz.formed3@test.local', @AddressLine1 = N'3 New Road', @City = N'Town', @ZipCode = N'12345', @CountryId = 1;
SELECT @r = Id FROM @Out WHERE Result = 1; DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T22 destination Q: straight to Pending Destination', CASE WHEN EXISTS (SELECT 1 FROM Parish.FamilyFormationRequest WHERE Id = @r AND Status = 2 AND DestinationParishId = @q) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @q, @UserId = @adminQ, @RoleId = 1, @Id = @r;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @q, @UserId = @adminQ, @RoleId = 1, @Id = @r, @NewFamilyCode = N'ZFF3';
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @q, @UserId = @adminQ, @RoleId = 1, @Id = @r, @HouseholdId = @hh, @NewFamilyCode = N'ZFF9';
INSERT INTO @Results (Name, Pass) SELECT N'T23 manual codes: no code (-98), a taken code (-99), a household of another parish (-8)', CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = -98) = 1
    AND (SELECT COUNT(1) FROM @Out WHERE Result = -99) = 1 AND (SELECT COUNT(1) FROM @Out WHERE Result = -8) = 1 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @q, @UserId = @adminQ, @RoleId = 1, @Id = @r, @NewFamilyCode = N'ZFF9';
SELECT @newFamily = NewFamilyId FROM Parish.FamilyFormationRequest WHERE Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T24 completed in Q with the typed code; Eve moves to Q; Gus keeps F6', CASE WHEN (SELECT Result FROM @Out) = 1
    AND EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @newFamily AND ParishId = @q AND Code = N'ZFF9' AND HeadMemberId = @e)
    AND EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @e AND ParishId = @q AND FamilyId = @newFamily)
    AND EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @f6 AND HeadMemberId = @g AND IsActive = 1) THEN 1 ELSE 0 END; DELETE FROM @Out;

-- 7. Reject and cancel: Ken (P) with Gus (Q) asked by P, destination P.
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @k, @SecondMemberId = @g, @MemberCode = N'ZFF-G', @DateOfBirth = @Adult, @FirstRelationshipTypeId = 12, @SecondRelationshipTypeId = 1, @HeadMemberId = @g, @DestinationParishId = @p, @FamilyName = N'ZZ Formed Four', @HomePhone = N'5551234567', @Email = N'zz.formed4@test.local', @AddressLine1 = N'4 New Road', @City = N'Town', @ZipCode = N'12345', @CountryId = 1;
SELECT @r = Id FROM @Out WHERE Result = 1; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 2, @ParishId = @q, @UserId = @adminQ, @RoleId = 1, @Id = @r;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 7, @ParishId = @q, @UserId = @adminQ, @RoleId = 1, @Id = @r, @Note = N'Not now';
INSERT INTO @Results (Name, Pass) SELECT N'T25 only the requesting parish cancels (0); the partner parish rejects: Rejected, history 3, P told', CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = 0) = 1 AND (SELECT COUNT(1) FROM @Out WHERE Result = 1) = 1
    AND EXISTS (SELECT 1 FROM Parish.FamilyFormationRequest WHERE Id = @r AND Status = 3 AND PartnerNote = N'Not now')
    AND EXISTS (SELECT 1 FROM Parish.FamilyFormationHistory WHERE RequestId = @r AND Action = 3)
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @adminP AND Title LIKE N'% Rejected') THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @k, @SecondMemberId = @g, @MemberCode = N'ZFF-G', @DateOfBirth = @Adult, @FirstRelationshipTypeId = 12, @SecondRelationshipTypeId = 1, @HeadMemberId = @g, @DestinationParishId = @p, @FamilyName = N'ZZ Formed Five', @HomePhone = N'5551234567', @Email = N'zz.formed5@test.local', @AddressLine1 = N'5 New Road', @City = N'Town', @ZipCode = N'12345', @CountryId = 1;
SELECT @r = Id FROM @Out WHERE Result = 1; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 2, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @Id = @r;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 2, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @Id = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T26 a rejected request does not block a new one; the requesting parish cancels (1), a second time is refused (-5)', CASE WHEN @r IS NOT NULL AND (SELECT COUNT(1) FROM @Out WHERE Result = 1) = 1 AND (SELECT COUNT(1) FROM @Out WHERE Result = -5) = 1
    AND EXISTS (SELECT 1 FROM Parish.FamilyFormationRequest WHERE Id = @r AND Status = 4)
    AND EXISTS (SELECT 1 FROM Parish.FamilyFormationHistory WHERE RequestId = @r AND Action = 4) THEN 1 ELSE 0 END; DELETE FROM @Out;

-- 8. An active transfer request of a member's family blocks a formation (step E).
INSERT INTO Parish.FamilyTransferRequest (Code, FamilyId, FromParishId, ToParishId, Reason, Status, RequestedBy) VALUES (N'FTZZ1', @f1, @p, @q, N'Move', 1, @staffP);
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @k, @SecondMemberId = @g, @MemberCode = N'ZFF-G', @DateOfBirth = @Adult, @FirstRelationshipTypeId = 12, @SecondRelationshipTypeId = 1, @HeadMemberId = @g, @DestinationParishId = @p, @FamilyName = N'X', @HomePhone = N'1', @Email = N'x@test.local', @AddressLine1 = N'1', @City = N'T', @ZipCode = N'1', @CountryId = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T27 an active transfer request of a member''s family blocks a formation (-9)', CASE WHEN (SELECT Result FROM @Out) = -9 THEN 1 ELSE 0 END; DELETE FROM @Out;

-- 9. ActionId 8 (partner lookup) and 11 (a family's formations).
INSERT INTO @Partner EXEC Parish.usp_FamilyFormation_Manage @ActionId = 8, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @PartnerParishId = @q, @MemberCode = N'ZFF-G', @DateOfBirth = @Adult;
INSERT INTO @Partner EXEC Parish.usp_FamilyFormation_Manage @ActionId = 8, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @PartnerParishId = @q, @MemberCode = N'ZFF-G', @DateOfBirth = '1900-01-01';
INSERT INTO @Partner EXEC Parish.usp_FamilyFormation_Manage @ActionId = 8, @ParishId = @p, @UserId = @uA, @RoleId = 10, @PartnerParishId = @q, @MemberCode = N'ZFF-G', @DateOfBirth = @Adult;
INSERT INTO @Results (Name, Pass) SELECT N'T28 the partner lookup finds Gus only with his date of birth, and never for a Member', CASE WHEN (SELECT COUNT(1) FROM @Partner) = 1
    AND EXISTS (SELECT 1 FROM @Partner WHERE Id = @g AND ParishName = N'ZZ Formation Parish Q' AND FamilyName = N'Six') THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T28b every staff lookup is audited (hit or miss); the Member''s is not', CASE WHEN (SELECT COUNT(1) FROM Parish.FamilyFormationLookup WHERE UserId = @staffP AND PartnerParishId = @q AND IsHit = 1) = 1
    AND (SELECT COUNT(1) FROM Parish.FamilyFormationLookup WHERE UserId = @staffP AND PartnerParishId = @q AND IsHit = 0) = 1
    AND NOT EXISTS (SELECT 1 FROM Parish.FamilyFormationLookup WHERE UserId = @uA) THEN 1 ELSE 0 END;
INSERT INTO Parish.FamilyFormationLookup (UserId, ParishId, PartnerParishId, IsHit) SELECT TOP (20) @staffP, @p, @q, 0 FROM sys.all_objects;
DELETE FROM @Partner;
INSERT INTO @Partner EXEC Parish.usp_FamilyFormation_Manage @ActionId = 8, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @PartnerParishId = @q, @MemberCode = N'ZFF-G', @DateOfBirth = @Adult;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FirstMemberId = @k, @SecondMemberId = @g, @MemberCode = N'ZFF-G', @DateOfBirth = @Adult, @FirstRelationshipTypeId = 12, @SecondRelationshipTypeId = 1, @HeadMemberId = @g, @DestinationParishId = @p, @FamilyName = N'X', @HomePhone = N'1', @Email = N'x@test.local', @AddressLine1 = N'1', @City = N'T', @ZipCode = N'1', @CountryId = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T28c after 20 misses in a day the user gets no match, in the lookup nor in a request naming another parish''s member (-1)', CASE WHEN NOT EXISTS (SELECT 1 FROM @Partner)
    AND (SELECT Result FROM @Out) = -1 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Rows EXEC Parish.usp_FamilyFormation_Manage @ActionId = 11, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @FamilyId = @f1;
INSERT INTO @Results (Name, Pass) SELECT N'T29 F1''s formations: the completed one Amy left by, and the two Ken took part in', CASE WHEN (SELECT COUNT(1) FROM @Rows) = 3
    AND EXISTS (SELECT 1 FROM @Rows WHERE Status = 5 AND FamilyName = N'ZZ Formed One' AND FirstMemberName = N'One, Amy' AND FirstPreviousFamilyName = N'One') THEN 1 ELSE 0 END;
DELETE FROM @Rows;
INSERT INTO @Rows EXEC Parish.usp_FamilyFormation_Manage @ActionId = 11, @ParishId = @q, @UserId = @adminQ, @RoleId = 1, @FamilyId = @f1;
INSERT INTO @Results (Name, Pass) SELECT N'T30 another parish reads no formation of F1', CASE WHEN NOT EXISTS (SELECT 1 FROM @Rows) THEN 1 ELSE 0 END;

SELECT @n = COUNT(1) FROM Parish.FamilyFormationRequest WHERE RequestingParishId = @p;
INSERT INTO @Results (Name, Pass) SELECT N'T31 the codes are per requesting parish and never reused', CASE WHEN @n = 5 AND (SELECT COUNT(DISTINCT Code) FROM Parish.FamilyFormationRequest WHERE RequestingParishId = @p) = 5 THEN 1 ELSE 0 END;

ROLLBACK TRANSACTION;

INSERT INTO @Results (Name, Pass) SELECT N'T32 the rollback left no test row', CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Name LIKE N'ZZ Formation Test Diocese%')
    AND NOT EXISTS (SELECT 1 FROM Parish.Family WHERE Name LIKE N'ZZ Formed%') THEN 1 ELSE 0 END;

SELECT No, Name, CASE WHEN Pass = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @Results ORDER BY No;
SELECT SUM(CAST(Pass AS int)) AS Passed, COUNT(1) AS Total FROM @Results;
