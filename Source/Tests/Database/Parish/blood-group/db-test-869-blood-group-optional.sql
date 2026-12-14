-- Check of script 869 (Blood Group optional for parish members, owner request 2026-12-11): the two columns and the two table types take NULL, a member can be
-- stored without a blood group (inside a transaction that is rolled back), and the procedure texts carry the three changes (the member get, the registration
-- check and the import flag; a T-SQL batch cannot capture their several result sets).
-- Run on the development database after script 869 (connection values only from the user-secrets, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-869-blood-group-optional.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);
DECLARE @MemberId int = (SELECT TOP (1) Id FROM Parish.Member WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @MemberText nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_Member_Manage'));
DECLARE @RegistrationText nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_Registration_Manage'));
DECLARE @ImportText nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_FamilyImport_Manage'));
DECLARE @Family Parish.FamilyMemberType;
DECLARE @Registration Parish.RegistrationMemberType;

INSERT INTO @Results (Name, Pass)
SELECT N'1 Parish.Member.BloodGroupId takes NULL', CASE WHEN EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Parish.Member') AND name = N'BloodGroupId' AND is_nullable = 1) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'2 Parish.RegistrationMember.BloodGroupId takes NULL', CASE WHEN EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Parish.RegistrationMember') AND name = N'BloodGroupId' AND is_nullable = 1) THEN 1 ELSE 0 END;

INSERT INTO @Family (RowNo, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsHead, HasPortalAccess)
VALUES (1, N'Test', N'Member', '2000-01-01', 1, 1, 1, N'5550000000', NULL, 1, 0);
INSERT INTO @Registration (RowNo, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsHead)
VALUES (1, N'Test', N'Member', '2000-01-01', 1, 1, 1, N'5550000000', NULL, 1);
INSERT INTO @Results (Name, Pass) SELECT N'3 Parish.FamilyMemberType takes a row without a blood group', CASE WHEN (SELECT COUNT(1) FROM @Family) = 1 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'4 Parish.RegistrationMemberType takes a row without a blood group', CASE WHEN (SELECT COUNT(1) FROM @Registration) = 1 THEN 1 ELSE 0 END;

BEGIN TRANSACTION;
IF @MemberId IS NOT NULL UPDATE Parish.Member SET BloodGroupId = NULL WHERE Id = @MemberId;
INSERT INTO @Results (Name, Pass)
SELECT N'5 a member is stored without a blood group (passes when the database has no member)',
    CASE WHEN @MemberId IS NULL OR EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @MemberId AND BloodGroupId IS NULL) THEN 1 ELSE 0 END;
ROLLBACK TRANSACTION;

INSERT INTO @Results (Name, Pass)
SELECT N'6 the member get joins the blood group with a LEFT JOIN', CASE WHEN @MemberText LIKE N'%LEFT JOIN dbo.BloodGroup AS b ON b.Id = m.BloodGroupId%' AND @MemberText NOT LIKE N'%INNER JOIN dbo.BloodGroup AS b ON b.Id = m.BloodGroupId%' THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'7 the registration submit checks the blood group only when one is given', CASE WHEN @RegistrationText LIKE N'%m.BloodGroupId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.BloodGroup%' THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'8 the family import no longer flags an empty blood group (2097152)', CASE WHEN @ImportText LIKE N'%m.BloodGroup IS NOT NULL AND bg.Id IS NULL THEN 4194304%' AND @ImportText NOT LIKE N'%m.BloodGroup IS NULL THEN 2097152%' THEN 1 ELSE 0 END;

SELECT No, CASE WHEN Pass = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome, Name FROM @Results ORDER BY No;
SELECT CONCAT((SELECT COUNT(1) FROM @Results WHERE Pass = 1), '/', (SELECT COUNT(1) FROM @Results), ' passed') AS Summary;
IF EXISTS (SELECT 1 FROM @Results WHERE Pass = 0) THROW 50000, 'db-test-869: a check failed.', 1;
