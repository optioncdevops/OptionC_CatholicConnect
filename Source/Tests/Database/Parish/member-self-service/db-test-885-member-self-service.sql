-- Check of script 885 (member self-service, owner request 2026-12-10): the two General Settings flags, Create As Household and the household choice of an
-- Add Family save (Parish.usp_Family_Manage ActionId 1), the Head of Family's family update (Parish.usp_FamilyProfile_Update), the member's contact and photo
-- (Parish.usp_MemberProfile_Manage ActionIds 2 to 4) and the sacrament status (Parish.usp_SacramentalRecord_Manage ActionId 3).
-- The reads that answer two or more result sets (usp_Family_Manage 7, usp_FamilyProfile_Get, usp_MemberProfile_Manage 1, usp_MyParishProfile_Get) cannot be
-- captured with INSERT-EXEC: the API e2e script checks them (Source/Tests/E2E/Parish/member-self-service/e2e-member-self-service.ps1).
-- Every row is fictional and inserted inside ONE transaction that is rolled back at the end (the last check proves the rows are gone).
-- Run on the development database after script 885 (connection values only from the user-secrets, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-885-member-self-service.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);  -- a table variable keeps its rows through the ROLLBACK
DECLARE @UnknownMemberProfile int, @UnknownFamily int;
BEGIN TRANSACTION;

DECLARE @Country int = (SELECT TOP (1) c.Id FROM dbo.Country AS c WHERE c.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) ORDER BY c.Id);
DECLARE @StateCountry int = (SELECT TOP (1) s.CountryId FROM dbo.State AS s INNER JOIN dbo.Country AS c ON c.Id = s.CountryId AND c.IsActive = 1 WHERE s.IsActive = 1 ORDER BY s.CountryId);
DECLARE @ForeignState int = (SELECT TOP (1) s.Id FROM dbo.State AS s WHERE s.IsActive = 1 AND s.CountryId <> @StateCountry ORDER BY s.Id);
DECLARE @Adult date = DATEADD(YEAR, -40, CAST(SYSUTCDATETIME() AS date)), @Minor date = DATEADD(YEAR, -10, CAST(SYSUTCDATETIME() AS date));
DECLARE @d int, @p int, @staff int, @headUser int, @childUser int, @f int, @head int, @child int, @r int, @n int;
DECLARE @fHH int, @fJoin int, @fNone int, @fMinor int, @hh int, @hhInactive int, @p2 int, @hhOther int;
DECLARE @Out TABLE (Result int);
DECLARE @PhotoOut TABLE (Result int, PreviousPhotoFileName nvarchar(255));
DECLARE @Photo TABLE (PhotoFileName nvarchar(255));
DECLARE @Status TABLE (Id int, FullName nvarchar(210), RelationshipName nvarchar(50), IsSelf bit, HasBaptism bit, HasEucharist bit, HasConfirmation bit, HasMatrimony bit);
DECLARE @Members Parish.FamilyMemberType, @MinorMembers Parish.FamilyMemberType;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Self Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZSELF1', N'ZZ Self Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', @Country, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.self.staff@test.local', 0x01, N'Self', N'Staff', 1); SET @staff = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.self.head@test.local', 0x01, N'Self', N'Head', 10); SET @headUser = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.self.child@test.local', 0x01, N'Self', N'Child', 10); SET @childUser = SCOPE_IDENTITY();

-- 1. The flags: off without a settings row, saved by ActionId 2, kept when NULL is passed.
INSERT INTO @Results (Name, Pass) SELECT N'T01 the two columns exist with default 0',
    CASE WHEN COL_LENGTH(N'Parish.ParishSetting', N'AllowFamilyHeadUpdate') IS NOT NULL AND COL_LENGTH(N'Parish.ParishSetting', N'AllowMemberContactUpdate') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_ParishSetting_Manage @ActionId = 2, @ParishId = @p, @IsAutomaticCode = 1, @IsMemberRegistrationEnabled = 0, @UpdatedBy = @staff;
INSERT INTO @Results (Name, Pass) SELECT N'T02 a first save without the flags stores both off',
    CASE WHEN EXISTS (SELECT 1 FROM Parish.ParishSetting WHERE ParishId = @p AND AllowFamilyHeadUpdate = 0 AND AllowMemberContactUpdate = 0) THEN 1 ELSE 0 END;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_ParishSetting_Manage @ActionId = 2, @ParishId = @p, @IsAutomaticCode = 1, @IsMemberRegistrationEnabled = 0, @AllowFamilyHeadUpdate = 1, @AllowMemberContactUpdate = 1, @UpdatedBy = @staff;
INSERT INTO @Out EXEC Parish.usp_ParishSetting_Manage @ActionId = 2, @ParishId = @p, @IsAutomaticCode = 1, @IsMemberRegistrationEnabled = 0, @UpdatedBy = @staff;
INSERT INTO @Results (Name, Pass) SELECT N'T03 the flags are saved and a later save without them keeps them',
    CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = 1) = 2 AND EXISTS (SELECT 1 FROM Parish.ParishSetting WHERE ParishId = @p AND AllowFamilyHeadUpdate = 1 AND AllowMemberContactUpdate = 1) THEN 1 ELSE 0 END;
UPDATE Parish.ParishSetting SET AllowFamilyHeadUpdate = 0, AllowMemberContactUpdate = 0 WHERE ParishId = @p;

-- 2. Add Family with Create As Household, with a household, with neither, with both.
INSERT INTO @Members (RowNo, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsHead, HasPortalAccess)
VALUES (1, N'Henry', N'Self', @Adult, 0, 1, 1, N'1', 1, 1, 0), (2, N'Cara', N'Self', @Minor, 1, 1, 10, N'1', 1, 0, 0);
INSERT INTO @MinorMembers (RowNo, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsHead, HasPortalAccess)
VALUES (1, N'Tim', N'Minor', @Minor, 0, 1, 1, N'1', 1, 1, 0);

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_Family_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ Household Family', @HomePhone = N'1', @Email = N'zz.self.f1@test.local', @AddressLine1 = N'7 Lane', @City = N'Town',
    @ZipCode = N'123', @CountryId = @Country, @Members = @Members, @CreatedBy = @staff, @CreateAsHousehold = 1;
SET @fHH = (SELECT Result FROM @Out);
SELECT @hh = hf.HouseholdId FROM Parish.HouseholdFamily AS hf WHERE hf.FamilyId = @fHH AND hf.EndedOn IS NULL;
INSERT INTO @Results (Name, Pass) SELECT N'T04 Create As Household makes a household of the family with its name, address and current association',
    CASE WHEN @fHH > 0 AND EXISTS (SELECT 1 FROM Parish.Household WHERE Id = @hh AND ParishId = @p AND Name = N'ZZ Household Family' AND AddressLine1 = N'7 Lane' AND ZipCode = N'123'
                                   AND CountryId = @Country AND Code LIKE N'HH[0-9][0-9][0-9][0-9]%' AND IsActive = 1 AND CreatedBy = @staff) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T05 the adult Head of Family is the Head of Household',
    CASE WHEN (SELECT HeadMemberId FROM Parish.Household WHERE Id = @hh) = (SELECT HeadMemberId FROM Parish.Family WHERE Id = @fHH) THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_Family_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ Joining Family', @HomePhone = N'1', @Email = N'zz.self.f2@test.local', @AddressLine1 = N'7 Lane', @City = N'Town',
    @ZipCode = N'123', @CountryId = @Country, @Members = @MinorMembers, @CreatedBy = @staff, @HouseholdId = @hh;
SET @fJoin = (SELECT Result FROM @Out);
INSERT INTO @Results (Name, Pass) SELECT N'T06 a chosen household gets one current association and no new household',
    CASE WHEN @fJoin > 0 AND EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE FamilyId = @fJoin AND HouseholdId = @hh AND EndedOn IS NULL)
              AND (SELECT COUNT(1) FROM Parish.Household WHERE ParishId = @p) = 1 THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_Family_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ Plain Family', @HomePhone = N'1', @Email = N'zz.self.f3@test.local', @AddressLine1 = N'7 Lane', @City = N'Town',
    @ZipCode = N'123', @CountryId = @Country, @Members = @MinorMembers, @CreatedBy = @staff;
SET @fNone = (SELECT Result FROM @Out);
INSERT INTO @Results (Name, Pass) SELECT N'T07 neither option keeps the old behaviour: no household',
    CASE WHEN @fNone > 0 AND NOT EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE FamilyId = @fNone) THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_Family_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ Minor Family', @HomePhone = N'1', @Email = N'zz.self.f4@test.local', @AddressLine1 = N'7 Lane', @City = N'Town',
    @ZipCode = N'123', @CountryId = @Country, @Members = @MinorMembers, @CreatedBy = @staff, @CreateAsHousehold = 1;
SET @fMinor = (SELECT Result FROM @Out);
INSERT INTO @Results (Name, Pass) SELECT N'T08 a Head of Family under 18 leaves the new household without a head (rule F17)',
    CASE WHEN @fMinor > 0 AND EXISTS (SELECT 1 FROM Parish.HouseholdFamily AS hf INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId
                                      WHERE hf.FamilyId = @fMinor AND hf.EndedOn IS NULL AND h.HeadMemberId IS NULL) THEN 1 ELSE 0 END;

SET @n = (SELECT COUNT(1) FROM Parish.Family WHERE ParishId = @p);
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_Family_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ Both Family', @HomePhone = N'1', @Email = N'zz.self.f5@test.local', @AddressLine1 = N'7 Lane', @City = N'Town',
    @ZipCode = N'123', @CountryId = @Country, @Members = @MinorMembers, @CreatedBy = @staff, @CreateAsHousehold = 1, @HouseholdId = @hh;
INSERT INTO @Results (Name, Pass) SELECT N'T09 both options at once is -14 and writes nothing',
    CASE WHEN (SELECT Result FROM @Out) = -14 AND (SELECT COUNT(1) FROM Parish.Family WHERE ParishId = @p) = @n THEN 1 ELSE 0 END;

INSERT INTO Parish.Household (ParishId, Code, Name, AddressLine1, City, ZipCode, CountryId, IsActive, InactiveOn, CreatedBy)
VALUES (@p, N'ZZHH9', N'ZZ Inactive Household', N'1', N'T', N'1', @Country, 0, CAST(SYSUTCDATETIME() AS date), @staff); SET @hhInactive = SCOPE_IDENTITY();
-- A live, active household of a second parish of the same diocese: a household id of another parish must be refused (security review 2026-12-10).
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZSELF2', N'ZZ Self Parish Two', N'St', '2000-01-01', '2000-01-01', N'2 Road', N'Town', N'2', @Country, N'2', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO Parish.Household (ParishId, Code, Name, AddressLine1, City, ZipCode, CountryId, IsActive, CreatedBy)
VALUES (@p2, N'ZZHH8', N'ZZ Other Parish Household', N'2', N'T', N'2', @Country, 1, @staff); SET @hhOther = SCOPE_IDENTITY();
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_Family_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ Late Family', @HomePhone = N'1', @Email = N'zz.self.f6@test.local', @AddressLine1 = N'7 Lane', @City = N'Town',
    @ZipCode = N'123', @CountryId = @Country, @Members = @MinorMembers, @CreatedBy = @staff, @HouseholdId = @hhInactive;
INSERT INTO @Out EXEC Parish.usp_Family_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ Late Family', @HomePhone = N'1', @Email = N'zz.self.f6@test.local', @AddressLine1 = N'7 Lane', @City = N'Town',
    @ZipCode = N'123', @CountryId = @Country, @Members = @MinorMembers, @CreatedBy = @staff, @HouseholdId = 2147483647;
INSERT INTO @Out EXEC Parish.usp_Family_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ Late Family', @HomePhone = N'1', @Email = N'zz.self.f6@test.local', @AddressLine1 = N'7 Lane', @City = N'Town',
    @ZipCode = N'123', @CountryId = @Country, @Members = @MinorMembers, @CreatedBy = @staff, @HouseholdId = @hhOther;
INSERT INTO @Results (Name, Pass) SELECT N'T10 an inactive, unknown or other-parish household is -14 and writes nothing',
    CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = -14) = 3 AND (SELECT COUNT(1) FROM Parish.Family WHERE ParishId = @p) = @n
              AND NOT EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE HouseholdId = @hhOther) THEN 1 ELSE 0 END;

-- 3. The family of the head: link two accounts to the household family (head Henry, child Cara).
SELECT @head = HeadMemberId FROM Parish.Family WHERE Id = @fHH;
SELECT @child = Id FROM Parish.Member WHERE FamilyId = @fHH AND Id <> @head;
UPDATE Parish.Member SET UserId = @headUser WHERE Id = @head;
UPDATE Parish.Member SET UserId = @childUser WHERE Id = @child;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyProfile_Update @ParishId = @p, @UserId = @headUser, @HomePhone = N'5550100', @Email = N'zz.self.new@test.local', @AddressLine1 = N'9 New Road',
    @City = N'Newtown', @ZipCode = N'999', @CountryId = @Country;
INSERT INTO @Results (Name, Pass) SELECT N'T11 the family update with the flag off is -1 and changes nothing',
    CASE WHEN (SELECT Result FROM @Out) = -1 AND EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @fHH AND HomePhone = N'1' AND AddressLine1 = N'7 Lane') THEN 1 ELSE 0 END;

UPDATE Parish.ParishSetting SET AllowFamilyHeadUpdate = 1 WHERE ParishId = @p;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyProfile_Update @ParishId = @p, @UserId = @childUser, @HomePhone = N'5550100', @Email = N'zz.self.new@test.local', @AddressLine1 = N'9 New Road',
    @City = N'Newtown', @ZipCode = N'999', @CountryId = @Country;
INSERT INTO @Out EXEC Parish.usp_FamilyProfile_Update @ParishId = @p, @UserId = @staff, @HomePhone = N'5550100', @Email = N'zz.self.new@test.local', @AddressLine1 = N'9 New Road',
    @City = N'Newtown', @ZipCode = N'999', @CountryId = @Country;
INSERT INTO @Results (Name, Pass) SELECT N'T12 a member who is not the head is -2, an account without a member 0',
    CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = -2) = 1 AND (SELECT COUNT(1) FROM @Out WHERE Result = 0) = 1 THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyProfile_Update @ParishId = @p, @UserId = @headUser, @HomePhone = N'5550100', @Email = N'zz.self.f2@test.local', @AddressLine1 = N'9 New Road',
    @City = N'Newtown', @ZipCode = N'999', @CountryId = @Country;
INSERT INTO @Out EXEC Parish.usp_FamilyProfile_Update @ParishId = @p, @UserId = @headUser, @HomePhone = N'5550100', @Email = N'zz.self.new@test.local', @AddressLine1 = N'9 New Road',
    @City = N'Newtown', @ZipCode = N'999', @CountryId = @StateCountry, @StateId = @ForeignState;
INSERT INTO @Out EXEC Parish.usp_FamilyProfile_Update @ParishId = @p, @UserId = @headUser, @HomePhone = N'5550100', @Email = N'zz.self.new@test.local', @AddressLine1 = N'9 New Road',
    @City = N'Newtown', @ZipCode = N'999', @CountryId = @StateCountry;
INSERT INTO @Results (Name, Pass) SELECT N'T13 an e-mail of another family is -5, a state of another country -3, a missing state -4',
    CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = -5) = 1 AND (SELECT COUNT(1) FROM @Out WHERE Result = -3) = (CASE WHEN @ForeignState IS NULL THEN 0 ELSE 1 END)
              AND (SELECT COUNT(1) FROM @Out WHERE Result = -4) = (CASE WHEN @ForeignState IS NULL THEN 2 ELSE 1 END) THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyProfile_Update @ParishId = @p, @UserId = @headUser, @HomePhone = N'5550100', @Email = N'zz.self.new@test.local', @AddressLine1 = N'9 New Road',
    @City = N'Newtown', @ZipCode = N'999', @CountryId = @Country, @IsMailingSameAsPhysical = 0, @MailingAddressLine1 = N'PO Box 1', @MailingCity = N'Mailtown',
    @MailingZipCode = N'888', @MailingCountryId = @Country;
INSERT INTO @Results (Name, Pass) SELECT N'T14 the head saves the contact and both addresses; the name and code stay',
    CASE WHEN (SELECT Result FROM @Out) = 1
              AND EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @fHH AND HomePhone = N'5550100' AND Email = N'zz.self.new@test.local' AND AddressLine1 = N'9 New Road'
                          AND City = N'Newtown' AND ZipCode = N'999' AND IsMailingSameAsPhysical = 0 AND MailingAddressLine1 = N'PO Box 1' AND MailingCity = N'Mailtown'
                          AND Name = N'ZZ Household Family' AND UpdatedBy = @headUser) THEN 1 ELSE 0 END;

-- 4. The member's own contact and photo.
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_MemberProfile_Manage @ActionId = 2, @ParishId = @p, @UserId = @childUser, @Mobile = N'5550111', @Email = N'cara@test.local';
INSERT INTO @Results (Name, Pass) SELECT N'T15 the contact update with the flag off is -1 and changes nothing',
    CASE WHEN (SELECT Result FROM @Out) = -1 AND EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @child AND Mobile = N'1' AND Email IS NULL) THEN 1 ELSE 0 END;

UPDATE Parish.ParishSetting SET AllowMemberContactUpdate = 1 WHERE ParishId = @p;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_MemberProfile_Manage @ActionId = 2, @ParishId = @p, @UserId = @childUser, @Mobile = N'5550111', @Email = N'cara@test.local';
INSERT INTO @Out EXEC Parish.usp_MemberProfile_Manage @ActionId = 2, @ParishId = @p, @UserId = @staff, @Mobile = N'5550111', @Email = N'cara@test.local';
INSERT INTO @Results (Name, Pass) SELECT N'T16 the member saves their own mobile and e-mail; the sign-in e-mail stays; no member is 0',
    CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = 1) = 1 AND (SELECT COUNT(1) FROM @Out WHERE Result = 0) = 1
              AND EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @child AND Mobile = N'5550111' AND Email = N'cara@test.local' AND UpdatedBy = @childUser)
              AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @childUser AND Email = N'zz.self.child@test.local') THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_MemberProfile_Manage @ActionId = 2, @ParishId = @p, @UserId = @childUser, @Mobile = N'5550111', @Email = N'  ';
INSERT INTO @Results (Name, Pass) SELECT N'T17 an empty e-mail clears it',
    CASE WHEN (SELECT Result FROM @Out) = 1 AND EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @child AND Email IS NULL) THEN 1 ELSE 0 END;

INSERT INTO @PhotoOut EXEC Parish.usp_MemberProfile_Manage @ActionId = 4, @ParishId = @p, @UserId = @childUser, @PhotoFileName = N'first.png';
INSERT INTO @PhotoOut EXEC Parish.usp_MemberProfile_Manage @ActionId = 4, @ParishId = @p, @UserId = @childUser, @PhotoFileName = N'second.png';
INSERT INTO @Results (Name, Pass) SELECT N'T18 a photo is set and a second one answers the previous file name',
    CASE WHEN (SELECT COUNT(1) FROM @PhotoOut WHERE Result = 1) = 2 AND EXISTS (SELECT 1 FROM @PhotoOut WHERE PreviousPhotoFileName = N'first.png')
              AND EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @child AND PhotoFileName = N'second.png') THEN 1 ELSE 0 END;

INSERT INTO @Photo EXEC Parish.usp_MemberProfile_Manage @ActionId = 3, @ParishId = @p, @UserId = @headUser, @MemberId = @child;
INSERT INTO @Photo EXEC Parish.usp_MemberProfile_Manage @ActionId = 3, @ParishId = @p, @UserId = @childUser;
INSERT INTO @Results (Name, Pass) SELECT N'T19 a family member and the caller read the photo of the family',
    CASE WHEN (SELECT COUNT(1) FROM @Photo WHERE PhotoFileName = N'second.png') = 2 THEN 1 ELSE 0 END;

DELETE FROM @Photo;
SET @r = (SELECT TOP (1) Id FROM Parish.Member WHERE FamilyId = @fJoin);
UPDATE Parish.Member SET PhotoFileName = N'other.png' WHERE Id = @r;
INSERT INTO @Photo EXEC Parish.usp_MemberProfile_Manage @ActionId = 3, @ParishId = @p, @UserId = @childUser, @MemberId = @r;
INSERT INTO @Photo EXEC Parish.usp_MemberProfile_Manage @ActionId = 3, @ParishId = @p, @UserId = @staff, @MemberId = @r;
INSERT INTO @Results (Name, Pass) SELECT N'T20 a member of another family, or an account without a member, reads no photo', CASE WHEN NOT EXISTS (SELECT 1 FROM @Photo) THEN 1 ELSE 0 END;

DELETE FROM @PhotoOut;
INSERT INTO @PhotoOut EXEC Parish.usp_MemberProfile_Manage @ActionId = 4, @ParishId = @p, @UserId = @childUser;
UPDATE Parish.ParishSetting SET AllowMemberContactUpdate = 0 WHERE ParishId = @p;
INSERT INTO @PhotoOut EXEC Parish.usp_MemberProfile_Manage @ActionId = 4, @ParishId = @p, @UserId = @childUser, @PhotoFileName = N'third.png';
INSERT INTO @Results (Name, Pass) SELECT N'T21 removing answers the old file; with the flag off a photo change is -1',
    CASE WHEN EXISTS (SELECT 1 FROM @PhotoOut WHERE Result = 1 AND PreviousPhotoFileName = N'second.png') AND EXISTS (SELECT 1 FROM @PhotoOut WHERE Result = -1)
              AND EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @child AND PhotoFileName IS NULL) THEN 1 ELSE 0 END;

-- 5. The sacrament status: from the sacrament summary (no register entry needed here) for the head's family, the caller only for another member.
UPDATE Parish.MemberSacrament SET BaptismDate = '2000-01-01', ConfirmationDate = '2010-01-01' WHERE MemberId = @child;
UPDATE Parish.MemberSacrament SET MatrimonyDate = '2005-01-01' WHERE MemberId = @head;
INSERT INTO @Status EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 3, @ParishId = @p, @UserId = @headUser;
INSERT INTO @Results (Name, Pass) SELECT N'T22 the head sees the status of every member of the family',
    CASE WHEN (SELECT COUNT(1) FROM @Status) = 2
              AND EXISTS (SELECT 1 FROM @Status WHERE Id = @head AND IsSelf = 1 AND HasMatrimony = 1 AND HasBaptism = 0)
              AND EXISTS (SELECT 1 FROM @Status WHERE Id = @child AND IsSelf = 0 AND HasBaptism = 1 AND HasConfirmation = 1 AND HasEucharist = 0 AND HasMatrimony = 0) THEN 1 ELSE 0 END;
DELETE FROM @Status;
INSERT INTO @Status EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 3, @ParishId = @p, @UserId = @childUser;
INSERT INTO @Results (Name, Pass) SELECT N'T23 a member who is not the head sees only their own status (F4)',
    CASE WHEN (SELECT COUNT(1) FROM @Status) = 1 AND EXISTS (SELECT 1 FROM @Status WHERE Id = @child AND IsSelf = 1) THEN 1 ELSE 0 END;

-- 6. The menu row and its default right.
INSERT INTO @Results (Name, Pass) SELECT N'T24 menu 310 My Parish Profile under My Family, Member Read Only',
    CASE WHEN EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 310 AND ParentId = 300 AND RoutePath = N'/my-parish-profile' AND IsActive = 1)
              AND EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId = 10 AND FeatureId = 310 AND AccessRight = 2) THEN 1 ELSE 0 END;

ROLLBACK TRANSACTION;

BEGIN TRY
    EXEC Parish.usp_MemberProfile_Manage @ActionId = 5, @ParishId = 0, @UserId = 0;
END TRY
BEGIN CATCH
    SET @UnknownMemberProfile = ERROR_NUMBER();
END CATCH
BEGIN TRY
    EXEC Parish.usp_Family_Manage @ActionId = 8, @ParishId = 0;
END TRY
BEGIN CATCH
    SET @UnknownFamily = ERROR_NUMBER();
END CATCH
INSERT INTO @Results (Name, Pass) VALUES (N'T25 an unknown ActionId throws (member profile, family)', CASE WHEN @UnknownMemberProfile = 50001 AND @UnknownFamily = 50001 THEN 1 ELSE 0 END);
INSERT INTO @Results (Name, Pass) SELECT N'T26 the rollback left no test row',
    CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Code IN (N'ZSELF1', N'ZSELF2')) AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email LIKE N'zz.self.%@test.local') THEN 1 ELSE 0 END;

SELECT No, Name, CASE WHEN Pass = 1 THEN 'Pass' ELSE 'FAIL' END AS Outcome FROM @Results ORDER BY No;
SELECT SUM(CAST(Pass AS int)) AS Passed, COUNT(1) AS Total FROM @Results;
