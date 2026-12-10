-- Check of scripts 848 and 849 (phase 16 step B): the My Family menu rows and the role 10 rights, Parish.usp_FamilyProfile_Get (own family only, another
-- member's private columns blanked, F16), Parish.usp_SacramentalRecord_Manage (own records, the family's for the head, every parish, F4) and the narrowed
-- role 10 filter of the register procedures (849). Every row is fictional and inserted inside ONE transaction that is rolled back at the end.
-- Run on the development database after scripts 848 and 849 (connection values only from the Parish API configuration, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-848-member-portal.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);  -- a table variable keeps its rows through the ROLLBACK
BEGIN TRANSACTION;

-- 1. The menu and the rights.
INSERT INTO @Results (Name, Pass) SELECT N'T01 My Family folder 300 with children 301 Family Profile and 302 Sacramental Records (128 to 130 until script 854)',
    CASE WHEN EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 300 AND Kind = 1 AND ParentId IS NULL AND RoutePath IS NULL)
          AND EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 301 AND Kind = 2 AND ParentId = 300 AND RoutePath = N'/family-profile')
          AND EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 302 AND Kind = 2 AND ParentId = 300 AND RoutePath = N'/sacramental-records') THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T02 role 10 holds Read Only on 301 and 302 (129 and 130 until script 854) by default, no other role',
    CASE WHEN (SELECT COUNT(1) FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId = 10 AND FeatureId IN (301, 302) AND AccessRight = 2) = 2
          AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId <> 10 AND FeatureId IN (300, 301, 302)) THEN 1 ELSE 0 END;

-- 2. Fictional data: two parishes; family 1 of parish 1 with H (father, head), K (adult son) and W (wife); family 2 with O.
DECLARE @d int, @p int, @p2 int, @staff int, @headUser int, @kidUser int, @loneUser int, @f1 int, @f2 int, @h int, @k int, @w int, @o int, @n int;
DECLARE @Adult date = DATEADD(YEAR, -40, CAST(SYSUTCDATETIME() AS date));
DECLARE @Viewable TABLE (Id int, FullName nvarchar(210), RelationshipName nvarchar(50), IsSelf bit);
DECLARE @Records TABLE (Kind tinyint, EntryId int, MemberId int, MemberName nvarchar(210), SacramentDate date, Code nvarchar(20), Place nvarchar(150), MinisterName nvarchar(150),
    ParishName nvarchar(150), BookNumber nvarchar(20), BookPage nvarchar(20), EntryNumber nvarchar(20), SpouseName nvarchar(250));
DECLARE @Entry TABLE (c1 nvarchar(1000), c2 nvarchar(1000), c3 nvarchar(1000), c4 nvarchar(1000), c5 nvarchar(1000), c6 nvarchar(1000), c7 nvarchar(1000), c8 nvarchar(1000),
    c9 nvarchar(1000), c10 nvarchar(1000), c11 nvarchar(1000), c12 nvarchar(1000), c13 nvarchar(1000), c14 nvarchar(1000), c15 nvarchar(1000), c16 nvarchar(1000),
    c17 nvarchar(1000), c18 nvarchar(1000), c19 nvarchar(1000), c20 nvarchar(1000), c21 nvarchar(1000), c22 nvarchar(1000), c23 nvarchar(1000), c24 nvarchar(1000));
DECLARE @bk int, @bh int, @bo int, @bwDeleted int, @ew int, @mt int;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Portal Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZPORT1', N'ZZ Portal Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZPORT2', N'ZZ Portal Old Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.portal.staff@test.local', 0x01, N'Portal', N'Staff', 1); SET @staff = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.portal.head@test.local', 0x01, N'Portal', N'Head', 10); SET @headUser = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.portal.kid@test.local', 0x01, N'Portal', N'Kid', 10); SET @kidUser = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.portal.lone@test.local', 0x01, N'Portal', N'Lone', 10); SET @loneUser = SCOPE_IDENTITY();

INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZPF1', N'Portal One', N'5551112222', N'zz.pf1@test.local', N'1 Road', N'Town', N'12345', 1, @staff); SET @f1 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZPF2', N'Portal Two', N'1', N'zz.pf2@test.local', N'1', N'T', N'1', 1, @staff); SET @f2 = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, Email, UserId, CreatedBy)
VALUES (@p, @f1, N'ZPM-H', N'Hank', N'One', @Adult, 1, 1, 1, N'5550001', 1, N'hank@test.local', @headUser, @staff); SET @h = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, Email, UserId, CreatedBy)
VALUES (@p, @f1, N'ZPM-K', N'Kurt', N'One', @Adult, 1, 1, 8, N'5550002', 1, N'kurt@test.local', @kidUser, @staff); SET @k = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, Email, CreatedBy)
VALUES (@p, @f1, N'ZPM-W', N'Wendy', N'One', @Adult, 0, 1, 13, N'5550003', 1, N'wendy@test.local', @staff); SET @w = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f2, N'ZPM-O', N'Olga', N'Two', @Adult, 0, 1, 2, N'5550004', 1, @staff); SET @o = SCOPE_IDENTITY();
UPDATE Parish.Family SET HeadMemberId = @h, UpdatedBy = @staff WHERE Id = @f1;
UPDATE Parish.Family SET HeadMemberId = @o, UpdatedBy = @staff WHERE Id = @f2;

-- Registers: K baptised in parish 1; H baptised in parish 2 (the old parish); W's baptism deleted; W's first communion; H and W married in parish 1; O baptised.
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName, BookNumber, BookPage, EntryNumber)
VALUES (@p, N'ZPB-K', @k, N'Kurt', N'One', 1, N'Hank', N'Wendy', N'Kurt', '1990-02-01', N'St Here', N'Fr A', N'G', N'3', N'12', N'45'); SET @bk = SCOPE_IDENTITY();
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName)
VALUES (@p2, N'ZPB-H', @h, N'Hank', N'One', 1, N'X', N'Y', N'Hank', '1970-03-01', N'St There', N'Fr B', N'G'); SET @bh = SCOPE_IDENTITY();
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName, IsDeleted)
VALUES (@p, N'ZPB-W', @w, N'Wendy', N'One', 0, N'X', N'Y', N'Wendy', '1972-03-01', N'St Here', N'Fr A', N'G', 1); SET @bwDeleted = SCOPE_IDENTITY();
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName)
VALUES (@p, N'ZPB-O', @o, N'Olga', N'Two', 0, N'X', N'Y', N'Olga', '1975-03-01', N'St Here', N'Fr A', N'G'); SET @bo = SCOPE_IDENTITY();
INSERT INTO Parish.Eucharist (ParishId, Code, MemberId, FirstName, LastName, EucharistDate, Place, MinisterName)
VALUES (@p, N'ZPE-W', @w, N'Wendy', N'One', '1980-05-01', N'St Here', N'Fr A'); SET @ew = SCOPE_IDENTITY();
INSERT INTO Parish.Matrimony (ParishId, Code, GroomMemberId, GroomFirstName, GroomLastName, BrideMemberId, BrideFirstName, BrideLastName, MarriageDate, FirstWitnessName, SecondWitnessName, Place, MinisterName)
VALUES (@p, N'ZPMT-1', @h, N'Hank', N'One', @w, N'Wendy', N'One', '1995-06-01', N'A', N'B', N'St Here', N'Fr A'); SET @mt = SCOPE_IDENTITY();

-- 3. Parish.usp_FamilyProfile_Get.
-- The procedure answers two result sets of different shapes (the family, then the members), which INSERT ... EXEC cannot capture: R1 to R3 are read by eye.
PRINT N'R1 expect: family ZPF1 "Portal One", ZZ Portal Parish, ZZ Portal Test Diocese, HeadName "One, Hank", OwnMemberId = Kurt, IsOwnHead 0; members One, Hank (Father, IsHead 1, Email, Mobile and DateOfBirth NULL), One, Kurt (Son, IsSelf 1, kurt@test.local, 5550002, a date of birth), One, Wendy (Wife, Email, Mobile and DateOfBirth NULL); never Olga';
EXEC Parish.usp_FamilyProfile_Get @ParishId = @p, @UserId = @kidUser;
PRINT N'R2 expect: no family row and no member row (an account without a member)';
EXEC Parish.usp_FamilyProfile_Get @ParishId = @p, @UserId = @loneUser;
PRINT N'R3 expect: no family row and no member row (the account asked in another parish)';
EXEC Parish.usp_FamilyProfile_Get @ParishId = @p2, @UserId = @kidUser;

-- 4. Parish.usp_SacramentalRecord_Manage.
INSERT INTO @Viewable EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 1, @ParishId = @p, @UserId = @kidUser;
INSERT INTO @Results (Name, Pass) SELECT N'T06 a member who is not the head sees only himself', CASE WHEN (SELECT COUNT(1) FROM @Viewable) = 1 AND EXISTS (SELECT 1 FROM @Viewable WHERE Id = @k AND IsSelf = 1) THEN 1 ELSE 0 END;
DELETE FROM @Viewable;
INSERT INTO @Viewable EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser;
INSERT INTO @Results (Name, Pass) SELECT N'T07 the head sees the three members of the family, himself first', CASE WHEN (SELECT COUNT(1) FROM @Viewable) = 3 AND NOT EXISTS (SELECT 1 FROM @Viewable WHERE Id = @o) THEN 1 ELSE 0 END;
DELETE FROM @Viewable;
INSERT INTO @Viewable EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 1, @ParishId = @p, @UserId = @loneUser;
INSERT INTO @Results (Name, Pass) SELECT N'T08 an account without a member sees nobody', CASE WHEN NOT EXISTS (SELECT 1 FROM @Viewable) THEN 1 ELSE 0 END;

INSERT INTO @Records EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 2, @ParishId = @p, @UserId = @kidUser;
INSERT INTO @Results (Name, Pass) SELECT N'T09 the son sees only his own baptism with its register reference', CASE WHEN (SELECT COUNT(1) FROM @Records) = 1
    AND EXISTS (SELECT 1 FROM @Records WHERE Kind = 1 AND EntryId = @bk AND MemberId = @k AND BookNumber = N'3' AND BookPage = N'12' AND EntryNumber = N'45' AND ParishName = N'ZZ Portal Parish') THEN 1 ELSE 0 END;
DELETE FROM @Records;
INSERT INTO @Records EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 2, @ParishId = @p, @UserId = @kidUser, @MemberId = @h;
INSERT INTO @Results (Name, Pass) SELECT N'T10 the son cannot read his father''s records through the filter', CASE WHEN NOT EXISTS (SELECT 1 FROM @Records) THEN 1 ELSE 0 END;
DELETE FROM @Records;
INSERT INTO @Records EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 2, @ParishId = @p, @UserId = @headUser;
INSERT INTO @Results (Name, Pass) SELECT N'T11 the head sees 5 rows: his baptism of the old parish, the son''s baptism, the wife''s communion, the marriage for both spouses',
    CASE WHEN (SELECT COUNT(1) FROM @Records) = 5
          AND EXISTS (SELECT 1 FROM @Records WHERE Kind = 1 AND EntryId = @bh AND ParishName = N'ZZ Portal Old Parish')
          AND EXISTS (SELECT 1 FROM @Records WHERE Kind = 2 AND EntryId = @ew)
          AND EXISTS (SELECT 1 FROM @Records WHERE Kind = 4 AND EntryId = @mt AND MemberId = @h AND SpouseName = N'One, Wendy')
          AND EXISTS (SELECT 1 FROM @Records WHERE Kind = 4 AND EntryId = @mt AND MemberId = @w AND SpouseName = N'One, Hank') THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T12 a deleted entry and another family''s entry never show', CASE WHEN NOT EXISTS (SELECT 1 FROM @Records WHERE EntryId IN (@bwDeleted, @bo) AND Kind = 1) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T13 the rows are oldest first', CASE WHEN (SELECT TOP (1) EntryId FROM @Records ORDER BY SacramentDate) = @bh THEN 1 ELSE 0 END;
DELETE FROM @Records;
INSERT INTO @Records EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 2, @ParishId = @p, @UserId = @headUser, @MemberId = @w;
INSERT INTO @Results (Name, Pass) SELECT N'T14 the head filters on the wife: her communion and her marriage row', CASE WHEN (SELECT COUNT(1) FROM @Records) = 2 AND NOT EXISTS (SELECT 1 FROM @Records WHERE MemberId <> @w) THEN 1 ELSE 0 END;
DELETE FROM @Records;
INSERT INTO @Records EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 2, @ParishId = @p, @UserId = @headUser, @MemberId = @o;
INSERT INTO @Results (Name, Pass) SELECT N'T15 the head cannot reach a member of another family', CASE WHEN NOT EXISTS (SELECT 1 FROM @Records) THEN 1 ELSE 0 END;

-- 5. Script 849: the register procedures for role 10 (ActionId 4, get by id, one result set).
INSERT INTO @Entry EXEC Parish.usp_Baptism_Manage @ActionId = 4, @ParishId = @p, @UserId = @kidUser, @RoleId = 10, @Id = @bk;
INSERT INTO @Results (Name, Pass) SELECT N'T16 849: the son reads his own baptism', CASE WHEN (SELECT COUNT(1) FROM @Entry) = 1 THEN 1 ELSE 0 END;
DELETE FROM @Entry;
UPDATE Parish.Baptism SET ParishId = @p WHERE Id = @bh;  -- the father's baptism in parish 1, so only the role rule decides
INSERT INTO @Entry EXEC Parish.usp_Baptism_Manage @ActionId = 4, @ParishId = @p, @UserId = @kidUser, @RoleId = 10, @Id = @bh;
INSERT INTO @Results (Name, Pass) SELECT N'T17 849: the son no longer reads his father''s baptism (before 849 he did)', CASE WHEN NOT EXISTS (SELECT 1 FROM @Entry) THEN 1 ELSE 0 END;
DELETE FROM @Entry;
INSERT INTO @Entry EXEC Parish.usp_Baptism_Manage @ActionId = 4, @ParishId = @p, @UserId = @headUser, @RoleId = 10, @Id = @bk;
INSERT INTO @Results (Name, Pass) SELECT N'T18 849: the head reads his son''s baptism', CASE WHEN (SELECT COUNT(1) FROM @Entry) = 1 THEN 1 ELSE 0 END;
DELETE FROM @Entry;
INSERT INTO @Entry EXEC Parish.usp_Baptism_Manage @ActionId = 4, @ParishId = @p, @UserId = @headUser, @RoleId = 10, @Id = @bo;
INSERT INTO @Results (Name, Pass) SELECT N'T19 849: the head does not read another family''s baptism', CASE WHEN NOT EXISTS (SELECT 1 FROM @Entry) THEN 1 ELSE 0 END;
DELETE FROM @Entry;
INSERT INTO @Entry EXEC Parish.usp_Baptism_Manage @ActionId = 4, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Id = @bo;
INSERT INTO @Results (Name, Pass) SELECT N'T20 849: staff read any baptism of the parish (unchanged)', CASE WHEN (SELECT COUNT(1) FROM @Entry) = 1 THEN 1 ELSE 0 END;
PRINT N'R4 expect for the son (role 10) on the Matrimony list: no row (neither spouse is the son); TotalCount 0';
EXEC Parish.usp_Matrimony_Manage @ActionId = 5, @ParishId = @p, @UserId = @kidUser, @RoleId = 10, @PageNumber = 1, @PageSize = 10;
PRINT N'R5 expect for the head (role 10) on the Matrimony list: the marriage ZPMT-1; TotalCount 1';
EXEC Parish.usp_Matrimony_Manage @ActionId = 5, @ParishId = @p, @UserId = @headUser, @RoleId = 10, @PageNumber = 1, @PageSize = 10;

-- 5b. Script 850: a register request (Parish.usp_SacramentRequest_Manage ActionId 1) and the Parish 360 recent sacraments for role 10.
DECLARE @Req TABLE (Result int);
INSERT INTO @Req EXEC Parish.usp_SacramentRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @kidUser, @RoleId = 10, @Kind = 1, @EntryId = @bh, @RequestFor = 2, @Reason = N'Test';
INSERT INTO @Results (Name, Pass) SELECT N'T23 850: the son cannot ask about his father''s baptism (0, as if it did not exist)', CASE WHEN (SELECT Result FROM @Req) = 0 THEN 1 ELSE 0 END;
DELETE FROM @Req;
INSERT INTO @Req EXEC Parish.usp_SacramentRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @kidUser, @RoleId = 10, @Kind = 1, @EntryId = @bk, @RequestFor = 2, @Reason = N'Test';
INSERT INTO @Results (Name, Pass) SELECT N'T24 850: the son asks about his own baptism (a new request id)', CASE WHEN (SELECT Result FROM @Req) > 0 THEN 1 ELSE 0 END;
DELETE FROM @Req;
INSERT INTO @Req EXEC Parish.usp_SacramentRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @headUser, @RoleId = 10, @Kind = 4, @EntryId = @mt, @RequestFor = 2, @Reason = N'Test';
INSERT INTO @Results (Name, Pass) SELECT N'T25 850: the head asks about the marriage (a new request id)', CASE WHEN (SELECT Result FROM @Req) > 0 THEN 1 ELSE 0 END;
-- Parish 360 shows a register's recent entries only to a role that reads it: role 10 reads Baptism (9), Holy Eucharist (10) and Matrimony (12) in the test parish.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@p, 10, 9, 2), (@p, 10, 10, 2), (@p, 10, 12, 2);
PRINT N'R6 expect in the Parish 360 recent sacraments of the son (role 10): his own baptism ZPB-K only, never ZPB-H or the marriage';
EXEC Parish.usp_Parish360_Get @ParishId = @p, @UserId = @kidUser, @RoleId = 10;
PRINT N'R7 expect in the Parish 360 recent sacraments of the head (role 10): ZPB-H, ZPB-K, the communion ZPE-W and the marriage ZPMT-1';
EXEC Parish.usp_Parish360_Get @ParishId = @p, @UserId = @headUser, @RoleId = 10;

-- 6. An unknown ActionId ends in THROW (the outcome is written after the rollback: XACT_ABORT dooms the transaction).
DECLARE @UnknownActionError int = 0;
BEGIN TRY
    EXEC Parish.usp_SacramentalRecord_Manage @ActionId = 3, @ParishId = @p, @UserId = @headUser;
END TRY
BEGIN CATCH
    SET @UnknownActionError = ERROR_NUMBER();
END CATCH

ROLLBACK TRANSACTION;
INSERT INTO @Results (Name, Pass) VALUES (N'T21 an unknown ActionId throws', CASE WHEN @UnknownActionError = 50001 THEN 1 ELSE 0 END);
INSERT INTO @Results (Name, Pass) SELECT N'T22 the rollback left no test row', CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Code IN (N'ZPORT1', N'ZPORT2')) AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email LIKE N'zz.portal.%@test.local') THEN 1 ELSE 0 END;

SELECT No, Name, CASE WHEN Pass = 1 THEN 'Pass' ELSE 'FAIL' END AS Outcome FROM @Results ORDER BY No;
SELECT SUM(CAST(Pass AS int)) AS Passed, COUNT(1) AS Total FROM @Results;
