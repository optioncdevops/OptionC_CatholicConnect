-- Check of script 852 (phase 16 step D): Parish.Household, Parish.HouseholdFamily, the trigger TR_Family_Household, ModuleFeature 131 and every write
-- ActionId of Parish.usp_Household_Manage (success and each refusal), the head candidates, the code counter (kind 11) and the frozen inactive household.
-- Every row is fictional and inserted inside ONE transaction that is rolled back at the end (the last query proves the rows are gone).
-- Run on the development database after script 852 (connection values only from the user-secrets of the Parish API, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-852-household.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);  -- a table variable keeps its rows through the ROLLBACK
BEGIN TRANSACTION;

-- 1. The objects and the menu row.
INSERT INTO @Results (Name, Pass) SELECT N'T01 Household, HouseholdFamily and the trigger exist', CASE WHEN OBJECT_ID(N'Parish.Household', N'U') IS NOT NULL AND OBJECT_ID(N'Parish.HouseholdFamily', N'U') IS NOT NULL
    AND OBJECT_ID(N'Parish.TR_Family_Household', N'TR') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T02 menu 303 Households (131 until script 854) under People with the five default rights', CASE WHEN EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 303 AND ParentId = 4 AND RoutePath = N'/households' AND IsActive = 1)
    AND (SELECT COUNT(1) FROM Parish.ModuleRight WHERE ParishId IS NULL AND FeatureId = 303 AND AccessRight = 1 AND RoleId IN (1, 6, 7, 11, 12)) = 5 THEN 1 ELSE 0 END;

-- 2. Fictional data: one diocese, two parishes, a staff user, six families.
DECLARE @d int, @p int, @p2 int, @staff int, @f1 int, @f2 int, @f3 int, @f4 int, @f5 int, @fOther int, @fDel int;
DECLARE @a int, @b int, @c int, @dm int, @e int, @h int, @h2 int, @r int, @rowId int, @cS int, @sS int, @sOther int, @err int;
DECLARE @Adult date = DATEADD(YEAR, -40, CAST(SYSUTCDATETIME() AS date)), @Minor date = DATEADD(YEAR, -10, CAST(SYSUTCDATETIME() AS date));
DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Out TABLE (Result int, Id int NULL);
DECLARE @Cand TABLE (Id int, FullName nvarchar(210), FamilyId int, FamilyName nvarchar(100), RelationshipName nvarchar(50));
DECLARE @None Parish.IdType, @Ids Parish.IdType;

-- A country with active states, one of its states and a state of another country (the address rules of the family form).
SELECT TOP (1) @cS = s.CountryId, @sS = s.Id FROM dbo.State AS s INNER JOIN dbo.Country AS c ON c.Id = s.CountryId WHERE s.IsActive = 1 AND c.IsActive = 1 ORDER BY s.CountryId, s.Id;
SELECT TOP (1) @sOther = s.Id FROM dbo.State AS s WHERE s.IsActive = 1 AND s.CountryId <> @cS ORDER BY s.Id;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Household Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZHHP1', N'ZZ Household Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZHHP2', N'ZZ Household Parish 2', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.household.staff@test.local', 0x01, N'House', N'Staff', 1); SET @staff = SCOPE_IDENTITY();

INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZHH1', N'House One', N'1', N'zz.hh1@test.local', N'1', N'T', N'1', 1, @staff); SET @f1 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZHH2', N'House Two', N'1', N'zz.hh2@test.local', N'1', N'T', N'1', 1, @staff); SET @f2 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZHH3', N'House Three', N'1', N'zz.hh3@test.local', N'1', N'T', N'1', 1, @staff); SET @f3 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZHH4', N'House Four', N'1', N'zz.hh4@test.local', N'1', N'T', N'1', 1, @staff); SET @f4 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZHH5', N'House Five', N'1', N'zz.hh5@test.local', N'1', N'T', N'1', 1, @staff); SET @f5 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p2, N'ZHHO', N'House Other', N'1', N'zz.hho@test.local', N'1', N'T', N'1', 1, @staff); SET @fOther = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy, IsDeleted) VALUES (@p, N'ZHHD', N'House Deleted', N'1', N'zz.hhd@test.local', N'1', N'T', N'1', 1, @staff, 1); SET @fDel = SCOPE_IDENTITY();

-- Family 1: A adult father, B adult son. Family 2: C adult mother. Family 3: D father under 18. Family 5: E adult mother.
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f1, N'ZHH-A', N'Abel', N'One', @Adult, 1, 1, 1, N'1', 1, @staff); SET @a = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f1, N'ZHH-B', N'Bert', N'One', @Adult, 1, 1, 8, N'1', 1, @staff); SET @b = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f2, N'ZHH-C', N'Cora', N'Two', @Adult, 0, 1, 2, N'1', 1, @staff); SET @c = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f3, N'ZHH-D', N'Dale', N'Three', @Minor, 1, 1, 1, N'1', 1, @staff); SET @dm = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f5, N'ZHH-E', N'Edna', N'Five', @Adult, 0, 1, 2, N'1', 1, @staff); SET @e = SCOPE_IDENTITY();
UPDATE Parish.Family SET HeadMemberId = @a, UpdatedBy = @staff WHERE Id = @f1;
UPDATE Parish.Family SET HeadMemberId = @c, UpdatedBy = @staff WHERE Id = @f2;

-- 3. ActionId 1: add, and its refusals.
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ House', @AddressLine1 = N'1 Lane', @City = N'Town', @CountryId = @cS, @StateId = @sS, @ZipCode = N'1', @FamilyIds = @None, @HeadMemberId = @a, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T03 an add without families is refused (-1)', CASE WHEN @r = -1 THEN 1 ELSE 0 END;
INSERT INTO @Ids (Id) VALUES (@f1), (@fOther);
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ House', @AddressLine1 = N'1 Lane', @City = N'Town', @CountryId = @cS, @StateId = @sS, @ZipCode = N'1', @FamilyIds = @Ids, @HeadMemberId = @a, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out; DELETE FROM @Ids;
INSERT INTO @Results (Name, Pass) SELECT N'T04 a family of another parish is refused (-1)', CASE WHEN @r = -1 THEN 1 ELSE 0 END;
INSERT INTO @Ids (Id) VALUES (@f1), (@fDel);
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ House', @AddressLine1 = N'1 Lane', @City = N'Town', @CountryId = @cS, @StateId = @sS, @ZipCode = N'1', @FamilyIds = @Ids, @HeadMemberId = @a, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out; DELETE FROM @Ids;
INSERT INTO @Results (Name, Pass) SELECT N'T05 a deleted family is refused (-1)', CASE WHEN @r = -1 THEN 1 ELSE 0 END;
INSERT INTO @Ids (Id) VALUES (@f1), (@f2);
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ House', @AddressLine1 = N'1 Lane', @City = N'Town', @CountryId = @cS, @StateId = @sS, @ZipCode = N'1', @FamilyIds = @Ids, @HeadMemberId = @b, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T06 an adult son as head is refused (-2)', CASE WHEN @r = -2 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ House', @AddressLine1 = N'1 Lane', @City = N'Town', @CountryId = @cS, @StateId = @sS, @ZipCode = N'1', @FamilyIds = @Ids, @HeadMemberId = @e, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T07 a head outside the chosen families is refused (-2)', CASE WHEN @r = -2 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ House', @AddressLine1 = N'1 Lane', @City = N'Town', @CountryId = @cS, @StateId = @sOther, @ZipCode = N'1', @FamilyIds = @Ids, @HeadMemberId = @a, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T08 a state of another country is refused (-3)', CASE WHEN @r = -3 OR @sOther IS NULL THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ House', @AddressLine1 = N'1 Lane', @City = N'Town', @CountryId = @cS, @StateId = NULL, @ZipCode = N'1', @FamilyIds = @Ids, @HeadMemberId = @a, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T09 no state for a country with states is refused (-4)', CASE WHEN @r = -4 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T10 the refused adds wrote nothing', CASE WHEN NOT EXISTS (SELECT 1 FROM Parish.Household WHERE ParishId = @p) AND NOT EXISTS (SELECT 1 FROM Parish.CodeCounter WHERE ParishId = @p AND CodeKind = 11) THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ House', @AddressLine1 = N'1 Lane', @City = N'Town', @CountryId = @cS, @StateId = @sS, @ZipCode = N'1', @FamilyIds = @Ids, @HeadMemberId = @a, @UserId = @staff;
SELECT TOP (1) @r = Result, @h = Id FROM @Out; DELETE FROM @Out; DELETE FROM @Ids;
INSERT INTO @Results (Name, Pass) SELECT N'T11 the add saves the household HH0001 with its head and the user (1)', CASE WHEN @r = 1 AND EXISTS (SELECT 1 FROM Parish.Household WHERE Id = @h AND ParishId = @p AND Code = N'HH0001' AND HeadMemberId = @a
    AND IsActive = 1 AND IsDeleted = 0 AND CreatedBy = @staff AND StateId = @sS) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T12 both families have one open association from today', CASE WHEN (SELECT COUNT(1) FROM Parish.HouseholdFamily WHERE HouseholdId = @h AND FamilyId IN (@f1, @f2) AND EndedOn IS NULL AND StartedOn = @Today AND CreatedBy = @staff) = 2 THEN 1 ELSE 0 END;
INSERT INTO @Ids (Id) VALUES (@f2), (@f5);
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ House 2', @AddressLine1 = N'2 Lane', @City = N'Town', @CountryId = @cS, @StateId = @sS, @ZipCode = N'1', @FamilyIds = @Ids, @HeadMemberId = @e, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out; DELETE FROM @Ids;
INSERT INTO @Results (Name, Pass) SELECT N'T13 a family already in a household is refused (-1)', CASE WHEN @r = -1 THEN 1 ELSE 0 END;
INSERT INTO @Ids (Id) VALUES (@f5);
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ House 2', @AddressLine1 = N'2 Lane', @City = N'Town', @CountryId = @cS, @StateId = @sS, @ZipCode = N'1', @FamilyIds = @Ids, @HeadMemberId = @e, @UserId = @staff;
SELECT TOP (1) @r = Result, @h2 = Id FROM @Out; DELETE FROM @Out; DELETE FROM @Ids;
INSERT INTO @Results (Name, Pass) SELECT N'T14 the next household takes HH0002 from counter kind 11', CASE WHEN @r = 1 AND (SELECT Code FROM Parish.Household WHERE Id = @h2) = N'HH0002'
    AND (SELECT LastNumber FROM Parish.CodeCounter WHERE ParishId = @p AND CodeKind = 11) = 2 THEN 1 ELSE 0 END;

-- The filtered unique index: a family has at most one open association (statement error only, the transaction stays usable).
SET XACT_ABORT OFF;
SET @err = 0;
BEGIN TRY
    INSERT INTO Parish.HouseholdFamily (HouseholdId, FamilyId, StartedOn, CreatedBy) VALUES (@h2, @f1, @Today, @staff);
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH
SET XACT_ABORT ON;
INSERT INTO @Results (Name, Pass) SELECT N'T15 a second open association of a family breaks the unique index', CASE WHEN @err IN (2601, 2627) AND XACT_STATE() = 1 THEN 1 ELSE 0 END;

-- 4. ActionId 8: head candidates.
INSERT INTO @Cand EXEC Parish.usp_Household_Manage @ActionId = 8, @ParishId = @p, @Id = @h, @FamilyIds = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T16 action 8 of the household lists A and C only', CASE WHEN (SELECT COUNT(1) FROM @Cand) = 2 AND EXISTS (SELECT 1 FROM @Cand WHERE Id = @a) AND EXISTS (SELECT 1 FROM @Cand WHERE Id = @c) THEN 1 ELSE 0 END;
DELETE FROM @Cand;
INSERT INTO @Ids (Id) VALUES (@f3), (@fOther);
INSERT INTO @Cand EXEC Parish.usp_Household_Manage @ActionId = 8, @ParishId = @p, @FamilyIds = @Ids;
DELETE FROM @Ids;
INSERT INTO @Results (Name, Pass) SELECT N'T17 action 8 lists no minor and no member of another parish', CASE WHEN NOT EXISTS (SELECT 1 FROM @Cand) THEN 1 ELSE 0 END;
DELETE FROM @Cand;

-- 5. ActionId 11: change head.
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 11, @ParishId = @p, @Id = @h, @HeadMemberId = @b, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T18 an adult son is not eligible (-2)', CASE WHEN @r = -2 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 11, @ParishId = @p, @Id = @h, @HeadMemberId = @e, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T19 a member of a family outside the household is not eligible (-2)', CASE WHEN @r = -2 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 11, @ParishId = @p, @Id = @h, @HeadMemberId = @a, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T20 the current head is refused (-8)', CASE WHEN @r = -8 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 11, @ParishId = @p, @Id = @h, @HeadMemberId = @c, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T21 an eligible mother of another current family becomes head (1)', CASE WHEN @r = 1 AND (SELECT HeadMemberId FROM Parish.Household WHERE Id = @h) = @c THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T22 the family relationships did not change', CASE WHEN (SELECT HeadMemberId FROM Parish.Family WHERE Id = @f1) = @a AND (SELECT HeadMemberId FROM Parish.Family WHERE Id = @f2) = @c THEN 1 ELSE 0 END;

-- 6. ActionIds 9 and 10: associate and remove a family.
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 9, @ParishId = @p, @Id = @h, @FamilyId = @fOther, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T23 associating a family of another parish is refused (-1)', CASE WHEN @r = -1 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 9, @ParishId = @p, @Id = @h, @FamilyId = @f5, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T24 associating a family of another household is refused (-1)', CASE WHEN @r = -1 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 9, @ParishId = @p, @Id = @h, @FamilyId = @f4, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T25 associating a free family succeeds (1)', CASE WHEN @r = 1 AND EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE HouseholdId = @h AND FamilyId = @f4 AND EndedOn IS NULL) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 10, @ParishId = @p, @Id = @h, @FamilyId = @f2, @Reason = N'Test', @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T26 removing the family of the head is refused (-7)', CASE WHEN @r = -7 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 10, @ParishId = @p, @Id = @h, @FamilyId = @f3, @Reason = N'Test', @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T27 removing a family that is not in the household is not found (0)', CASE WHEN @r = 0 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 10, @ParishId = @p, @Id = @h, @FamilyId = @f4, @Reason = N'Moved in with relatives.', @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T28 removing a family ends its association with reason 1, the text and the user', CASE WHEN @r = 1 AND EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE HouseholdId = @h AND FamilyId = @f4 AND EndedOn = @Today
    AND EndReason = 1 AND Reason = N'Moved in with relatives.' AND EndedBy = @staff) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 9, @ParishId = @p, @Id = @h, @FamilyId = @f4, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T29 a removed family can join again: a new row, the history kept', CASE WHEN @r = 1 AND (SELECT COUNT(1) FROM Parish.HouseholdFamily WHERE HouseholdId = @h AND FamilyId = @f4) = 2 THEN 1 ELSE 0 END;

-- 7. ActionIds 2, 3 and 12: update, delete with families, deactivate (F18 freeze), activate.
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 2, @ParishId = @p, @Id = @h, @Name = N'ZZ House Renamed', @AddressLine1 = N'9 Lane', @City = N'City', @CountryId = @cS, @StateId = @sS, @ZipCode = N'9', @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T30 the update saves the name and address only (1)', CASE WHEN @r = 1 AND EXISTS (SELECT 1 FROM Parish.Household WHERE Id = @h AND Name = N'ZZ House Renamed' AND AddressLine1 = N'9 Lane'
    AND Code = N'HH0001' AND HeadMemberId = @c AND UpdatedBy = @staff) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 2, @ParishId = @p2, @Id = @h, @Name = N'X', @AddressLine1 = N'9 Lane', @City = N'City', @CountryId = @cS, @StateId = @sS, @ZipCode = N'9', @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T31 another parish cannot reach the household (0)', CASE WHEN @r = 0 AND (SELECT Name FROM Parish.Household WHERE Id = @h) = N'ZZ House Renamed' THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 3, @ParishId = @p, @Id = @h, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T32 a household with families cannot be deleted (-6)', CASE WHEN @r = -6 AND (SELECT IsDeleted FROM Parish.Household WHERE Id = @h) = 0 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 12, @ParishId = @p, @Id = @h, @IsActive = 0, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T33 deactivate keeps the families and dates the status (1)', CASE WHEN @r = 1 AND EXISTS (SELECT 1 FROM Parish.Household WHERE Id = @h AND IsActive = 0 AND InactiveOn = @Today)
    AND (SELECT COUNT(1) FROM Parish.HouseholdFamily WHERE HouseholdId = @h AND EndedOn IS NULL) = 3 THEN 1 ELSE 0 END;
UPDATE Parish.Household SET InactiveOn = '2026-01-01' WHERE Id = @h;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 12, @ParishId = @p, @Id = @h, @IsActive = 0, @FamilyIds = @None, @UserId = @staff;
DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T34 deactivating again keeps the first inactive date', CASE WHEN (SELECT InactiveOn FROM Parish.Household WHERE Id = @h) = '2026-01-01' THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 2, @ParishId = @p, @Id = @h, @Name = N'Frozen', @AddressLine1 = N'9 Lane', @City = N'City', @CountryId = @cS, @StateId = @sS, @ZipCode = N'9', @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T35 an inactive household cannot be edited (-5)', CASE WHEN @r = -5 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 2, @ParishId = @p, @Id = @h, @Name = N'Frozen', @AddressLine1 = N'9 Lane', @City = N'City', @CountryId = @cS, @StateId = NULL, @ZipCode = N'9', @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T35b the inactive check comes before the address check (-5, not -4)', CASE WHEN @r = -5 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 9, @ParishId = @p, @Id = @h, @FamilyId = @f3, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T36 an inactive household cannot take a family (-5)', CASE WHEN @r = -5 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 11, @ParishId = @p, @Id = @h, @HeadMemberId = @a, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T37 an inactive household cannot change its head (-5)', CASE WHEN @r = -5 AND (SELECT HeadMemberId FROM Parish.Household WHERE Id = @h) = @c THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 10, @ParishId = @p, @Id = @h, @FamilyId = @f4, @Reason = N'Left while inactive.', @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T38 removing a family stays allowed while inactive (1)', CASE WHEN @r = 1 AND NOT EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE HouseholdId = @h AND FamilyId = @f4 AND EndedOn IS NULL) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 12, @ParishId = @p, @Id = @h, @IsActive = 1, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T39 activate clears the inactive date (1)', CASE WHEN @r = 1 AND EXISTS (SELECT 1 FROM Parish.Household WHERE Id = @h AND IsActive = 1 AND InactiveOn IS NULL) THEN 1 ELSE 0 END;

-- 8. The reads that answer several result sets (INSERT ... EXEC cannot capture them): printed under the expected values, read by eye (R1 to R4 in TEST.md).
PRINT N'R1 action 4: household HH0001 "ZZ House Renamed", head "Two, Cora" (House Two), FamilyCount 2, MemberCount 3; families House One and House Two; 3 members (Cora first, IsHouseholdHead 1); 4 history rows (House Four twice ended)';
EXEC Parish.usp_Household_Manage @ActionId = 4, @ParishId = @p, @Id = @h, @FamilyIds = @None;
PRINT N'R2 action 5: 2 rows HH0001 and HH0002 (code ascending), TotalCount 2; with @IsActive = 0 nothing, TotalCount 0';
EXEC Parish.usp_Household_Manage @ActionId = 5, @ParishId = @p, @PageNumber = 1, @PageSize = 10, @FamilyIds = @None;
EXEC Parish.usp_Household_Manage @ActionId = 5, @ParishId = @p, @IsActive = 0, @PageNumber = 1, @PageSize = 10, @FamilyIds = @None;
PRINT N'R3 action 7: the free active families House Four and House Three (not One, Two, Five, Other, Deleted), TotalCount 2; search "Four" gives 1 row';
EXEC Parish.usp_Household_Manage @ActionId = 7, @ParishId = @p, @PageNumber = 1, @PageSize = 20, @FamilyIds = @None;
EXEC Parish.usp_Household_Manage @ActionId = 7, @ParishId = @p, @Search = N'Four', @PageNumber = 1, @PageSize = 20, @FamilyIds = @None;

-- 9. The trigger (F12): a family that moves parish or is deleted leaves its household.
UPDATE Parish.Family SET ParishId = @p2, UpdatedBy = @staff WHERE Id = @f1;
INSERT INTO @Results (Name, Pass) SELECT N'T40 a family moved to another parish leaves with reason 2; the head of another family stays', CASE WHEN EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE HouseholdId = @h AND FamilyId = @f1 AND EndedOn = @Today AND EndReason = 2 AND EndedBy = @staff)
    AND (SELECT HeadMemberId FROM Parish.Household WHERE Id = @h) = @c THEN 1 ELSE 0 END;
UPDATE Parish.Family SET Name = N'House Two', UpdatedBy = @staff WHERE Id = @f2;
INSERT INTO @Results (Name, Pass) SELECT N'T41 a save that keeps parish and deleted flag ends nothing', CASE WHEN EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE HouseholdId = @h AND FamilyId = @f2 AND EndedOn IS NULL) THEN 1 ELSE 0 END;
UPDATE Parish.Family SET IsDeleted = 1, UpdatedBy = @staff WHERE Id = @f2;
INSERT INTO @Results (Name, Pass) SELECT N'T42 a deleted family leaves with reason 3 and its member stops being head', CASE WHEN EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE HouseholdId = @h AND FamilyId = @f2 AND EndReason = 3 AND EndedOn = @Today)
    AND (SELECT HeadMemberId FROM Parish.Household WHERE Id = @h) IS NULL THEN 1 ELSE 0 END;

-- 10. ActionId 3: delete without families (F19); the history stays.
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 3, @ParishId = @p, @Id = @h, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T43 a household without current families is soft deleted (1); its history stays', CASE WHEN @r = 1 AND EXISTS (SELECT 1 FROM Parish.Household WHERE Id = @h AND IsDeleted = 1 AND DeletedAt IS NOT NULL)
    AND (SELECT COUNT(1) FROM Parish.HouseholdFamily WHERE HouseholdId = @h) = 4 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_Household_Manage @ActionId = 12, @ParishId = @p, @Id = @h, @IsActive = 0, @FamilyIds = @None, @UserId = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T44 a deleted household is not found (0)', CASE WHEN @r = 0 THEN 1 ELSE 0 END;

-- 11. An unknown ActionId ends in THROW 50001.
SET XACT_ABORT OFF;
SET @err = 0;
BEGIN TRY
    EXEC Parish.usp_Household_Manage @ActionId = 13, @ParishId = @p, @FamilyIds = @None;
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH
SET XACT_ABORT ON;
INSERT INTO @Results (Name, Pass) SELECT N'T45 an unknown ActionId throws 50001', CASE WHEN @err = 50001 THEN 1 ELSE 0 END;

ROLLBACK TRANSACTION;

SELECT No, Name, CASE WHEN Pass = 1 THEN N'PASS' ELSE N'FAIL' END AS Outcome FROM @Results ORDER BY No;
SELECT COUNT(1) AS Total, SUM(CAST(Pass AS int)) AS Passed, COUNT(1) - SUM(CAST(Pass AS int)) AS Failed FROM @Results;
SELECT CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Name = N'ZZ Household Test Diocese') THEN N'PASS rolled back' ELSE N'FAIL rows left' END AS Cleanup;
