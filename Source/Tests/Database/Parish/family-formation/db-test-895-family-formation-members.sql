-- Check of script 895 (Family Formation with any number of members, children included, the partner picked from a list; owner requests 2026-12-11): calls
-- Parish.usp_FamilyFormation_Manage ActionId 1 (add) and 6 (approve) on members of one live parish inside a transaction that is rolled back at the end, so
-- nothing stays changed; the lists (5, 11) and the partner picker (13) give several result sets, so their texts are checked.
-- Run on the development database after script 895 (connection values only from the user-secrets, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-895-family-formation-members.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);
DECLARE @Out TABLE (Result int NOT NULL, Id int NULL);
DECLARE @Adult DATE = DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date));
DECLARE @Text nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_FamilyFormation_Manage'));
DECLARE @HeadRel int = (SELECT TOP (1) Id FROM Parish.RelationshipType WHERE IsActive = 1 AND IsHeadEligible = 1 ORDER BY Id);
DECLARE @OtherRel int = (SELECT TOP (1) Id FROM Parish.RelationshipType WHERE IsActive = 1 ORDER BY IsHeadEligible, Id);
DECLARE @UserId int = (SELECT TOP (1) Id FROM dbo.UserDetails ORDER BY Id);

-- Free members: live, active, unarchived, not the head of a family, in no active formation request, their family in no active transfer request.
DECLARE @Free TABLE (Id int PRIMARY KEY, ParishId int NOT NULL, FamilyId int NOT NULL, IsAdult bit NOT NULL);
INSERT INTO @Free (Id, ParishId, FamilyId, IsAdult)
SELECT m.Id, m.ParishId, m.FamilyId, CASE WHEN m.DateOfBirth <= @Adult THEN 1 ELSE 0 END
FROM Parish.Member AS m
     INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
     INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId AND p.IsDeleted = 0 AND p.MainParishId IS NULL
WHERE m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND ISNULL(f.HeadMemberId, 0) <> m.Id AND m.UserId IS NULL
  AND NOT EXISTS (SELECT 1 FROM Parish.FamilyFormationMember AS x INNER JOIN Parish.FamilyFormationRequest AS r ON r.Id = x.RequestId WHERE x.MemberId = m.Id AND r.Status IN (1, 2))
  AND NOT EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest AS t WHERE t.FamilyId = m.FamilyId AND t.Status IN (1, 2, 3));
DECLARE @ParishId int = (SELECT TOP (1) ParishId FROM @Free GROUP BY ParishId HAVING SUM(CAST(IsAdult AS int)) >= 3 ORDER BY COUNT(1) DESC, ParishId);
IF @ParishId IS NULL OR @HeadRel IS NULL THROW 50000, 'db-test-895: no parish with three free adult members to test with.', 1;
DECLARE @A1 int = (SELECT TOP (1) Id FROM @Free WHERE ParishId = @ParishId AND IsAdult = 1 ORDER BY Id);
DECLARE @A2 int = (SELECT TOP (1) Id FROM @Free WHERE ParishId = @ParishId AND IsAdult = 1 AND Id > @A1 ORDER BY Id);
DECLARE @A3 int = (SELECT TOP (1) Id FROM @Free WHERE ParishId = @ParishId AND IsAdult = 1 AND Id > @A2 ORDER BY Id);
DECLARE @Child int = (SELECT TOP (1) Id FROM @Free WHERE ParishId = @ParishId AND IsAdult = 0 ORDER BY Id);
DECLARE @CountryId int = (SELECT CountryId FROM dbo.Parish WHERE Id = @ParishId);
DECLARE @StateId int = (SELECT StateId FROM dbo.Parish WHERE Id = @ParishId);
DECLARE @M Parish.FamilyFormationMemberType, @OneId int, @ThreeId int;

BEGIN TRANSACTION;

-- 1: one member forms a family.
INSERT INTO @M (Seq, MemberId, RelationshipTypeId) VALUES (1, @A1, @HeadRel);
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @RoleId = 1, @Members = @M, @HeadMemberId = @A1,
     @DestinationParishId = @ParishId, @FamilyName = N'db-test-895 one', @HomePhone = N'(555) 000-0001', @Email = N'dbtest895one@example.org',
     @AddressLine1 = N'1 Test Street', @City = N'Test', @StateId = @StateId, @ZipCode = N'00001', @CountryId = @CountryId;
SELECT @OneId = Id FROM @Out WHERE Result = 1;
INSERT INTO @Results (Name, Pass)
SELECT N'1 a one-member request is saved with one member row', CASE WHEN @OneId IS NOT NULL AND (SELECT COUNT(1) FROM Parish.FamilyFormationMember WHERE RequestId = @OneId) = 1 THEN 1 ELSE 0 END;

-- 2: three members (a child among them when the parish has one) form a family.
DELETE FROM @M; DELETE FROM @Out;
INSERT INTO @M (Seq, MemberId, RelationshipTypeId) VALUES (1, @A2, @HeadRel), (2, @A3, @OtherRel);
IF @Child IS NOT NULL INSERT INTO @M (Seq, MemberId, RelationshipTypeId) VALUES (3, @Child, @OtherRel);
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @RoleId = 1, @Members = @M, @HeadMemberId = @A2,
     @DestinationParishId = @ParishId, @FamilyName = N'db-test-895 three', @HomePhone = N'(555) 000-0002', @Email = N'dbtest895three@example.org',
     @AddressLine1 = N'2 Test Street', @City = N'Test', @StateId = @StateId, @ZipCode = N'00002', @CountryId = @CountryId;
SELECT @ThreeId = Id FROM @Out WHERE Result = 1;
INSERT INTO @Results (Name, Pass)
SELECT N'2 a request of several members (a child included when there is one) keeps every member',
    CASE WHEN @ThreeId IS NOT NULL AND (SELECT COUNT(1) FROM Parish.FamilyFormationMember WHERE RequestId = @ThreeId) = (SELECT COUNT(1) FROM @M) THEN 1 ELSE 0 END;
ROLLBACK TRANSACTION;

BEGIN TRANSACTION;
-- 3: a child cannot head the new family (passes when the parish has no free child).
DELETE FROM @M; DELETE FROM @Out;
IF @Child IS NOT NULL
BEGIN
    INSERT INTO @M (Seq, MemberId, RelationshipTypeId) VALUES (1, @Child, @HeadRel);
    INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @RoleId = 1, @Members = @M, @HeadMemberId = @Child,
         @DestinationParishId = @ParishId, @FamilyName = N'db-test-895 child', @HomePhone = N'(555) 000-0003', @Email = N'dbtest895child@example.org',
         @AddressLine1 = N'3 Test Street', @City = N'Test', @StateId = @StateId, @ZipCode = N'00003', @CountryId = @CountryId;
END
INSERT INTO @Results (Name, Pass) SELECT N'3 a child as head answers -7', CASE WHEN @Child IS NULL OR (SELECT Result FROM @Out) = -7 THEN 1 ELSE 0 END;

-- 4: the same member twice.
DELETE FROM @M; DELETE FROM @Out;
INSERT INTO @M (Seq, MemberId, RelationshipTypeId) VALUES (1, @A1, @HeadRel), (2, @A1, @OtherRel);
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @RoleId = 1, @Members = @M, @HeadMemberId = @A1,
     @DestinationParishId = @ParishId, @FamilyName = N'db-test-895 twice', @HomePhone = N'(555) 000-0004', @Email = N'dbtest895twice@example.org',
     @AddressLine1 = N'4 Test Street', @City = N'Test', @StateId = @StateId, @ZipCode = N'00004', @CountryId = @CountryId;
INSERT INTO @Results (Name, Pass) SELECT N'4 the same member twice answers -2', CASE WHEN (SELECT Result FROM @Out) = -2 THEN 1 ELSE 0 END;

-- 5: no member.
DELETE FROM @M; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @RoleId = 1, @Members = @M, @HeadMemberId = @A1,
     @DestinationParishId = @ParishId, @FamilyName = N'db-test-895 none', @HomePhone = N'(555) 000-0005', @Email = N'dbtest895none@example.org',
     @AddressLine1 = N'5 Test Street', @City = N'Test', @StateId = @StateId, @ZipCode = N'00005', @CountryId = @CountryId;
INSERT INTO @Results (Name, Pass) SELECT N'5 a request without members answers -1', CASE WHEN (SELECT Result FROM @Out) = -1 THEN 1 ELSE 0 END;

-- 6: the head must be one of the members.
DELETE FROM @M; DELETE FROM @Out;
INSERT INTO @M (Seq, MemberId, RelationshipTypeId) VALUES (1, @A1, @HeadRel);
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @RoleId = 1, @Members = @M, @HeadMemberId = @A2,
     @DestinationParishId = @ParishId, @FamilyName = N'db-test-895 head', @HomePhone = N'(555) 000-0006', @Email = N'dbtest895head@example.org',
     @AddressLine1 = N'6 Test Street', @City = N'Test', @StateId = @StateId, @ZipCode = N'00006', @CountryId = @CountryId;
INSERT INTO @Results (Name, Pass) SELECT N'6 a head who is not a member of the request answers -7', CASE WHEN (SELECT Result FROM @Out) = -7 THEN 1 ELSE 0 END;

-- 7: approving a one-member request of this parish completes it: a new family with that member as its head.
DELETE FROM @M; DELETE FROM @Out;
INSERT INTO @M (Seq, MemberId, RelationshipTypeId) VALUES (1, @A1, @HeadRel);
INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @RoleId = 1, @Members = @M, @HeadMemberId = @A1,
     @DestinationParishId = @ParishId, @FamilyName = N'db-test-895 done', @HomePhone = N'(555) 000-0007', @Email = N'dbtest895done@example.org',
     @AddressLine1 = N'7 Test Street', @City = N'Test', @StateId = @StateId, @ZipCode = N'00007', @CountryId = @CountryId;
SELECT @OneId = Id FROM @Out WHERE Result = 1;
DELETE FROM @Out;
IF (SELECT ISNULL(IsAutomaticCode, 1) FROM dbo.Parish AS p LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id WHERE p.Id = @ParishId) = 1
    INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @ParishId, @UserId = @UserId, @RoleId = 1, @Id = @OneId;
ELSE
    INSERT INTO @Out EXEC Parish.usp_FamilyFormation_Manage @ActionId = 6, @ParishId = @ParishId, @UserId = @UserId, @RoleId = 1, @Id = @OneId, @NewFamilyCode = N'DBT895';
INSERT INTO @Results (Name, Pass)
SELECT N'7 approving a one-member request creates the family with the member as head',
    CASE WHEN (SELECT Result FROM @Out) = 1
          AND EXISTS (SELECT 1 FROM Parish.FamilyFormationRequest AS r INNER JOIN Parish.Family AS f ON f.Id = r.NewFamilyId AND f.HeadMemberId = @A1
                      INNER JOIN Parish.Member AS m ON m.Id = @A1 AND m.FamilyId = f.Id WHERE r.Id = @OneId AND r.Status = 5) THEN 1 ELSE 0 END;
ROLLBACK TRANSACTION;

-- 8 to 10: the texts of the lists, the partner picker and the member table type.
INSERT INTO @Results (Name, Pass)
SELECT N'8 the lists give MemberNames and MemberCount, no second member join', CASE WHEN @Text LIKE N'%AS MemberNames%' AND @Text LIKE N'%AS MemberCount%' AND @Text NOT LIKE N'%x2.Seq = 2%' THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'9 ActionId 13 lists another parish''s members without the date of birth, audited',
    CASE WHEN @Text LIKE N'%IF @ActionId = 13%' AND @Text LIKE N'%@PartnerParishId <> @ParishId%' AND SUBSTRING(@Text, CHARINDEX(N'IF @ActionId = 13', @Text), 2500) NOT LIKE N'%m.DateOfBirth,%' THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'10 Parish.FamilyFormationMemberType exists and the Seq check allows 20', CASE WHEN TYPE_ID(N'Parish.FamilyFormationMemberType') IS NOT NULL
    AND EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FamilyFormationMember_Seq' AND definition LIKE N'%<=(20)%') THEN 1 ELSE 0 END;

SELECT No, CASE WHEN Pass = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome, Name FROM @Results ORDER BY No;
SELECT CONCAT((SELECT COUNT(1) FROM @Results WHERE Pass = 1), '/', (SELECT COUNT(1) FROM @Results), ' passed') AS Summary;
IF EXISTS (SELECT 1 FROM @Results WHERE Pass = 0) THROW 50000, 'db-test-895: a check failed.', 1;
