-- Check of script 877 (sacrament applications of the Member Portal, owner request 2026-12-11) and of the list change of script 876: Parish.usp_SacramentApplication_Manage
-- ActionId 1 (add: head only, a member of the family other than the head, not received, the order, one open application) and ActionId 2 (approve, reject,
-- already decided, already recorded), the menu row 312, the corrections-only list of Parish.usp_SacramentRequest_Manage ActionId 3 is not captured here
-- (two result sets); ActionIds 3 to 5 answer two result sets each and are read by the API (the service tests and a browser run cover them).
-- Every row is fictional and inserted inside ONE transaction that is rolled back at the end (the last check proves the rows are gone).
-- Run on the development database after script 877 (connection values only from the user-secrets, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-877-sacrament-application.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);  -- a table variable keeps its rows through the ROLLBACK
DECLARE @Unknown int;
BEGIN TRANSACTION;

DECLARE @Country int = (SELECT TOP (1) c.Id FROM dbo.Country AS c WHERE c.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) ORDER BY c.Id);
DECLARE @Adult date = DATEADD(YEAR, -40, CAST(SYSUTCDATETIME() AS date)), @Minor date = DATEADD(YEAR, -10, CAST(SYSUTCDATETIME() AS date));
DECLARE @d int, @p int, @staff int, @headUser int, @childUser int, @f int, @f2 int, @head int, @spouse int, @child int, @baptised int, @other int, @a1 int, @a2 int, @a3 int;
DECLARE @Out TABLE (Result int);
DECLARE @Members Parish.FamilyMemberType, @OtherMembers Parish.FamilyMemberType;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Apply Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZAPPL1', N'ZZ Apply Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', @Country, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.apply.staff@test.local', 0x01, N'Apply', N'Staff', 1); SET @staff = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.apply.head@test.local', 0x01, N'Apply', N'Head', 10); SET @headUser = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.apply.child@test.local', 0x01, N'Apply', N'Child', 10); SET @childUser = SCOPE_IDENTITY();

INSERT INTO @Members (RowNo, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsHead, HasPortalAccess)
VALUES (1, N'Henry', N'Apply', @Adult, 0, 1, 1, N'1', 1, 1, 0), (2, N'Sara', N'Apply', @Adult, 1, 1, 2, N'1', 1, 0, 0),
       (3, N'Cara', N'Apply', @Minor, 1, 1, 10, N'1', 1, 0, 0), (4, N'Ben', N'Apply', @Minor, 0, 1, 10, N'1', 1, 0, 0);
INSERT INTO @OtherMembers (RowNo, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsHead, HasPortalAccess)
VALUES (1, N'Olga', N'Other', @Adult, 1, 1, 1, N'1', 1, 1, 0);
INSERT INTO @Out EXEC Parish.usp_Family_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ Apply Family', @HomePhone = N'1', @Email = N'zz.apply.f1@test.local', @AddressLine1 = N'7 Lane',
    @City = N'Town', @ZipCode = N'123', @CountryId = @Country, @Members = @Members, @CreatedBy = @staff;
SET @f = (SELECT Result FROM @Out);
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_Family_Manage @ActionId = 1, @ParishId = @p, @Name = N'ZZ Other Family', @HomePhone = N'1', @Email = N'zz.apply.f2@test.local', @AddressLine1 = N'7 Lane',
    @City = N'Town', @ZipCode = N'123', @CountryId = @Country, @Members = @OtherMembers, @CreatedBy = @staff;
SET @f2 = (SELECT Result FROM @Out);
SELECT @head = HeadMemberId FROM Parish.Family WHERE Id = @f;
SELECT @spouse = Id FROM Parish.Member WHERE FamilyId = @f AND FirstName = N'Sara';
SELECT @child = Id FROM Parish.Member WHERE FamilyId = @f AND FirstName = N'Cara';
SELECT @baptised = Id FROM Parish.Member WHERE FamilyId = @f AND FirstName = N'Ben';
SELECT @other = HeadMemberId FROM Parish.Family WHERE Id = @f2;
UPDATE Parish.Member SET UserId = @headUser WHERE Id = @head;
UPDATE Parish.Member SET UserId = @childUser WHERE Id = @child;
UPDATE Parish.MemberSacrament SET BaptismDate = '2016-01-01' WHERE MemberId = @baptised;
INSERT INTO @Results (Name, Pass) SELECT N'T01 the test family has a head, a spouse and two children', CASE WHEN @f > 0 AND @f2 > 0 AND @head > 0 AND @spouse > 0 AND @child > 0 AND @baptised > 0 THEN 1 ELSE 0 END;

-- 1. Who may apply, and for whom.
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @childUser, @MemberId = @baptised, @Kind = 2;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @staff, @MemberId = @baptised, @Kind = 2;
INSERT INTO @Results (Name, Pass) SELECT N'T02 a member who is not the head, and an account without a member, is -4', CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = -4) = 2 THEN 1 ELSE 0 END;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @head, @Kind = 1;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @other, @Kind = 1;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = 2147483647, @Kind = 1;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @child, @Kind = 4;
INSERT INTO @Results (Name, Pass) SELECT N'T03 the head itself, another family''s member, an unknown member and an unknown sacrament are 0', CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = 0) = 4 THEN 1 ELSE 0 END;
UPDATE Parish.Member SET IsArchived = 1 WHERE Id = @spouse;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @spouse, @Kind = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T04 an archived member is 0', CASE WHEN (SELECT Result FROM @Out) = 0 THEN 1 ELSE 0 END;
UPDATE Parish.Member SET IsArchived = 0 WHERE Id = @spouse;

-- 2. Received and the order.
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @baptised, @Kind = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T05 a sacrament already received is -1', CASE WHEN (SELECT Result FROM @Out) = -1 THEN 1 ELSE 0 END;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @child, @Kind = 2;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @child, @Kind = 3;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @baptised, @Kind = 3;
INSERT INTO @Results (Name, Pass) SELECT N'T06 First Holy Communion and Confirmation without Baptism are -5; Confirmation without First Holy Communion is -6',
    CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = -5) = 2 AND (SELECT COUNT(1) FROM @Out WHERE Result = -6) = 1 THEN 1 ELSE 0 END;

-- 3. A saved application, the open rule and the notification.
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @child, @Kind = 1, @PreferredDate = '2030-05-01', @Notes = N'Godparents chosen.';
SET @a1 = (SELECT Result FROM @Out);
INSERT INTO @Results (Name, Pass) SELECT N'T07 the head applies for Baptism of a child: a pending row of the family, the parish and the head',
    CASE WHEN @a1 > 0 AND EXISTS (SELECT 1 FROM Parish.SacramentApplication WHERE Id = @a1 AND ParishId = @p AND FamilyId = @f AND MemberId = @child AND Kind = 1 AND Status = 1
                                   AND PreferredDate = '2030-05-01' AND Notes = N'Godparents chosen.' AND RequestedBy = @headUser) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T08 the parish Admin is notified with a link to New Registrations',
    CASE WHEN EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @staff AND FromUserId = @headUser AND LinkPath = N'/registrations' AND Title = N'New Sacrament Application: Baptism For Apply, Cara') THEN 1 ELSE 0 END;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @child, @Kind = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T09 a second application while one is pending is -2', CASE WHEN (SELECT Result FROM @Out) = -2 THEN 1 ELSE 0 END;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @spouse, @Kind = 1;
SET @a2 = (SELECT Result FROM @Out);
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @baptised, @Kind = 2;
SET @a3 = (SELECT Result FROM @Out);
INSERT INTO @Results (Name, Pass) SELECT N'T10 the spouse may be applied for, and a baptised child for First Holy Communion', CASE WHEN @a2 > 0 AND @a3 > 0 THEN 1 ELSE 0 END;

-- 4. The decisions.
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 2, @ParishId = @p, @UserId = @staff, @Id = @a1, @Status = 2, @DecisionNote = N'Sunday 10 AM.';
INSERT INTO @Results (Name, Pass) SELECT N'T11 an approval is 1, stamps the decider and notifies the head with a link to Sacrament Applications',
    CASE WHEN (SELECT Result FROM @Out) = 1 AND EXISTS (SELECT 1 FROM Parish.SacramentApplication WHERE Id = @a1 AND Status = 2 AND DecidedBy = @staff AND DecidedAt IS NOT NULL AND DecisionNote = N'Sunday 10 AM.')
              AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @headUser AND LinkPath = N'/sacrament-applications' AND Title = N'Your Application For Baptism For Cara Apply Was Approved') THEN 1 ELSE 0 END;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 2, @ParishId = @p, @UserId = @staff, @Id = @a1, @Status = 3, @DecisionNote = N'No.';
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 2, @ParishId = @p, @UserId = @staff, @Id = 2147483647, @Status = 2;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 2, @ParishId = @p, @UserId = @staff, @Id = @a2, @Status = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T12 a decided application is -3; an unknown one, or a status other than approve or reject, is 0',
    CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = -3) = 1 AND (SELECT COUNT(1) FROM @Out WHERE Result = 0) = 2 THEN 1 ELSE 0 END;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 2, @ParishId = 2147483647, @UserId = @staff, @Id = @a2, @Status = 2;
INSERT INTO @Results (Name, Pass) SELECT N'T13 an application of another parish is 0', CASE WHEN (SELECT Result FROM @Out) = 0 THEN 1 ELSE 0 END;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @child, @Kind = 1;
INSERT INTO @Results (Name, Pass) SELECT N'T14 an approved application not yet recorded still blocks a new one (-2)', CASE WHEN (SELECT Result FROM @Out) = -2 THEN 1 ELSE 0 END;
UPDATE Parish.MemberSacrament SET EucharistDate = '2026-05-01' WHERE MemberId = @baptised;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 2, @ParishId = @p, @UserId = @staff, @Id = @a3, @Status = 2;
INSERT INTO @Results (Name, Pass) SELECT N'T15 an approval after the sacrament was recorded is -1 and changes nothing',
    CASE WHEN (SELECT Result FROM @Out) = -1 AND EXISTS (SELECT 1 FROM Parish.SacramentApplication WHERE Id = @a3 AND Status = 1 AND DecidedBy IS NULL) THEN 1 ELSE 0 END;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 2, @ParishId = @p, @UserId = @staff, @Id = @a3, @Status = 3, @DecisionNote = N'Already recorded.';
INSERT INTO @Results (Name, Pass) SELECT N'T16 a rejection is 1 even when the sacrament is recorded',
    CASE WHEN (SELECT Result FROM @Out) = 1 AND EXISTS (SELECT 1 FROM Parish.SacramentApplication WHERE Id = @a3 AND Status = 3 AND DecisionNote = N'Already recorded.') THEN 1 ELSE 0 END;
UPDATE Parish.MemberSacrament SET EucharistDate = NULL WHERE MemberId = @baptised;
DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_SacramentApplication_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @MemberId = @baptised, @Kind = 2;
INSERT INTO @Results (Name, Pass) SELECT N'T17 after a rejection a new application may be sent', CASE WHEN (SELECT Result FROM @Out) > 0 THEN 1 ELSE 0 END;

-- 5. The menu row, its default right, the removed My Parish Profile (878) and the corrections-only request list (876).
INSERT INTO @Results (Name, Pass) SELECT N'T18 menu 312 Sacrament Applications under My Family, Member Read/Write',
    CASE WHEN EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 312 AND ParentId = 300 AND RoutePath = N'/sacrament-applications' AND IsActive = 1)
              AND EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId = 10 AND FeatureId = 312 AND AccessRight = 1) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T19 My Parish Profile is gone: menu 310, its rights and its procedure (script 878)',
    CASE WHEN NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 310) AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE FeatureId = 310)
              AND OBJECT_ID(N'Parish.usp_MyParishProfile_Get') IS NULL AND OBJECT_ID(N'Parish.usp_ParishProfile_Manage') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T20 the register request list holds corrections only and links to Certificate Approvals (script 876)',
    CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_SacramentRequest_Manage')) LIKE N'%WHERE r.ParishId = @ParishId AND r.RequestFor = 2%'
              AND OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_SacramentRequest_Manage')) LIKE N'%N''/certificate-approvals''%' THEN 1 ELSE 0 END;

ROLLBACK TRANSACTION;

BEGIN TRY
    EXEC Parish.usp_SacramentApplication_Manage @ActionId = 6, @ParishId = 0, @UserId = 0;
END TRY
BEGIN CATCH
    SET @Unknown = ERROR_NUMBER();
END CATCH
INSERT INTO @Results (Name, Pass) VALUES (N'T21 an unknown ActionId throws', CASE WHEN @Unknown = 50001 THEN 1 ELSE 0 END);
INSERT INTO @Results (Name, Pass) SELECT N'T22 the rollback left no test row',
    CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Code = N'ZAPPL1') AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email LIKE N'zz.apply.%@test.local') THEN 1 ELSE 0 END;

SELECT No, Name, CASE WHEN Pass = 1 THEN 'Pass' ELSE 'FAIL' END AS Outcome FROM @Results ORDER BY No;
SELECT SUM(CAST(Pass AS int)) AS Passed, COUNT(1) AS Total FROM @Results;
