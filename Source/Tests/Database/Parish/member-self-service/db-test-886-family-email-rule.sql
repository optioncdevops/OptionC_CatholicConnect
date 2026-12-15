-- Check of script 886 (the family e-mail rule of the Head of Family's update, owner decision 2026-12-10 after the security review of script 885):
-- Parish.usp_FamilyProfile_Update answers -5 for an e-mail of another family and for the sign-in e-mail of another live user (one result for both), and
-- allows the caller's own sign-in e-mail and the e-mail of a deleted account.
-- Every row is fictional and inserted inside ONE transaction that is rolled back at the end (the last check proves the rows are gone).
-- Run on the development database after script 886 (connection values only from the user-secrets, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-886-family-email-rule.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);  -- a table variable keeps its rows through the ROLLBACK
BEGIN TRANSACTION;

DECLARE @Country int = (SELECT TOP (1) c.Id FROM dbo.Country AS c WHERE c.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) ORDER BY c.Id);
DECLARE @d int, @p int, @staff int, @headUser int, @f int, @head int;
DECLARE @Out TABLE (Result int);

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Mail Rule Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZMAIL1', N'ZZ Mail Rule Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', @Country, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.mail.staff@test.local', 0x01, N'Mail', N'Staff', 1); SET @staff = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.mail.head@test.local', 0x01, N'Mail', N'Head', 10); SET @headUser = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsDeleted) VALUES (@d, @p, N'zz.mail.gone@test.local', 0x01, N'Mail', N'Gone', 10, 1);
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES
 (@p, N'ZMAILF1', N'ZZ Mail Family', N'1', N'zz.mail.f1@test.local', N'1 Lane', N'Town', N'1', @Country),
 (@p, N'ZMAILF2', N'ZZ Other Family', N'1', N'zz.mail.f2@test.local', N'2 Lane', N'Town', N'1', @Country);
SET @f = (SELECT Id FROM Parish.Family WHERE Code = N'ZMAILF1');
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
VALUES (@p, @f, @headUser, N'ZMAILM1', N'Mail', N'Head', '1970-01-01', 0, 1, 1, N'1', 1); SET @head = SCOPE_IDENTITY();
UPDATE Parish.Family SET HeadMemberId = @head WHERE Id = @f;
INSERT INTO @Out EXEC Parish.usp_ParishSetting_Manage @ActionId = 2, @ParishId = @p, @IsAutomaticCode = 1, @IsMemberRegistrationEnabled = 0, @AllowFamilyHeadUpdate = 1, @UpdatedBy = @staff;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyProfile_Update @ParishId = @p, @UserId = @headUser, @HomePhone = N'5550100', @Email = N'zz.mail.staff@test.local', @AddressLine1 = N'9 New Road',
    @City = N'Newtown', @ZipCode = N'999', @CountryId = @Country;
INSERT INTO @Out EXEC Parish.usp_FamilyProfile_Update @ParishId = @p, @UserId = @headUser, @HomePhone = N'5550100', @Email = N'zz.mail.f2@test.local', @AddressLine1 = N'9 New Road',
    @City = N'Newtown', @ZipCode = N'999', @CountryId = @Country;
INSERT INTO @Results (Name, Pass) SELECT N'T01 another user''s sign-in e-mail and another family''s e-mail both answer -5 and change nothing',
    CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = -5) = 2
              AND EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @f AND Email = N'zz.mail.f1@test.local' AND HomePhone = N'1') THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyProfile_Update @ParishId = @p, @UserId = @headUser, @HomePhone = N'5550100', @Email = N'zz.mail.gone@test.local', @AddressLine1 = N'9 New Road',
    @City = N'Newtown', @ZipCode = N'999', @CountryId = @Country;
INSERT INTO @Results (Name, Pass) SELECT N'T02 the e-mail of a deleted account is allowed',
    CASE WHEN (SELECT Result FROM @Out) = 1 AND EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @f AND Email = N'zz.mail.gone@test.local') THEN 1 ELSE 0 END;

DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyProfile_Update @ParishId = @p, @UserId = @headUser, @HomePhone = N'5550100', @Email = N'zz.mail.head@test.local', @AddressLine1 = N'9 New Road',
    @City = N'Newtown', @ZipCode = N'999', @CountryId = @Country;
INSERT INTO @Results (Name, Pass) SELECT N'T03 the head''s own sign-in e-mail is allowed and stored',
    CASE WHEN (SELECT Result FROM @Out) = 1 AND EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @f AND Email = N'zz.mail.head@test.local' AND UpdatedBy = @headUser) THEN 1 ELSE 0 END;

ROLLBACK TRANSACTION;

INSERT INTO @Results (Name, Pass) SELECT N'T04 the rollback left no test row',
    CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Code = N'ZMAIL1') AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email LIKE N'zz.mail.%@test.local') THEN 1 ELSE 0 END;

SELECT No, Name, CASE WHEN Pass = 1 THEN 'Pass' ELSE 'FAIL' END AS Outcome FROM @Results ORDER BY No;
SELECT SUM(CAST(Pass AS int)) AS Passed, COUNT(1) AS Total FROM @Results;
