-- Check of script 748 (phase 16 step A): Parish.RelationshipType.IsHeadEligible and the rows 11 to 13, the triggers TR_Family_HeadHistory and
-- TR_Member_FamilyMembership, and every ActionId of Parish.usp_FamilyHead_Manage (success, not found, not eligible, already head, the report filters).
-- Every row is fictional and inserted inside ONE transaction that is rolled back at the end (the last query proves the rows are gone).
-- Run on the development database after script 748 (connection values only from the user-secrets of the Parish API, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-748-family-head.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);  -- a table variable keeps its rows through the ROLLBACK
BEGIN TRANSACTION;

-- 1. The eligibility flag and the new relationship types.
INSERT INTO @Results (Name, Pass) SELECT N'T01 ids 1 to 7 head-eligible', CASE WHEN (SELECT COUNT(1) FROM Parish.RelationshipType WHERE Id BETWEEN 1 AND 7 AND IsHeadEligible = 1) = 7 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T02 Son, Unknown, Daughter not eligible', CASE WHEN (SELECT COUNT(1) FROM Parish.RelationshipType WHERE Id IN (8, 9, 10) AND IsHeadEligible = 0) = 3 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T03 Self, Husband, Wife exist and are eligible', CASE WHEN (SELECT COUNT(1) FROM Parish.RelationshipType WHERE Id IN (11, 12, 13) AND IsHeadEligible = 1 AND Name IN (N'Self', N'Husband', N'Wife')) = 3 THEN 1 ELSE 0 END;

-- 2. Fictional data: one diocese, two parishes, a staff user, a member user, four families.
DECLARE @d int, @p int, @p2 int, @staff int, @memberUser int, @f1 int, @f2 int, @f3 int, @f4 int, @fOther int;
DECLARE @a int, @b int, @c int, @e int, @g int, @h3 int, @h4 int, @o int, @r int, @n int;
DECLARE @Adult date = DATEADD(YEAR, -40, CAST(SYSUTCDATETIME() AS date)), @Minor date = DATEADD(YEAR, -10, CAST(SYSUTCDATETIME() AS date));
DECLARE @Turns18Tomorrow date = DATEADD(DAY, 1, DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date)));
DECLARE @Out TABLE (Result int);
DECLARE @Cand TABLE (Id int, Code nvarchar(20), FullName nvarchar(210), RelationshipName nvarchar(50), IsHead bit);
DECLARE @Hist TABLE (Id int, PreviousMemberId int, PreviousHeadName nvarchar(210), NewMemberId int, NewHeadName nvarchar(210), EffectiveOn date, Reason nvarchar(500), Source tinyint, ChangedByName nvarchar(210), ChangedAt datetime2(3));

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Head Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZHEAD1', N'ZZ Head Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZHEAD2', N'ZZ Head Parish 2', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.head.staff@test.local', 0x01, N'Head', N'Staff', 1); SET @staff = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.head.member@test.local', 0x01, N'Head', N'Member', 10); SET @memberUser = SCOPE_IDENTITY();

INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZHF1', N'Head One', N'1', N'zz.hf1@test.local', N'1', N'T', N'1', 1, @staff); SET @f1 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZHF2', N'Head Two', N'1', N'zz.hf2@test.local', N'1', N'T', N'1', 1, @staff); SET @f2 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZHF3', N'Head Three', N'1', N'zz.hf3@test.local', N'1', N'T', N'1', 1, @staff); SET @f3 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZHF4', N'Head Four', N'1', N'zz.hf4@test.local', N'1', N'T', N'1', 1, @staff); SET @f4 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p2, N'ZHFO', N'Head Other', N'1', N'zz.hfo@test.local', N'1', N'T', N'1', 1, @staff); SET @fOther = SCOPE_IDENTITY();

INSERT INTO @Results (Name, Pass) SELECT N'T04 a family inserted without a head writes no head history', CASE WHEN NOT EXISTS (SELECT 1 FROM Parish.FamilyHeadHistory WHERE FamilyId IN (@f1, @f2, @f3, @f4)) THEN 1 ELSE 0 END;

-- Family 1: A father, B mother, C adult son, E father under 18, G archived mother.
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy, UserId)
VALUES (@p, @f1, N'ZHM-A', N'Adam', N'One', @Adult, 1, 1, 1, N'1', 1, @staff, @memberUser); SET @a = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f1, N'ZHM-B', N'Beth', N'One', @Adult, 0, 1, 2, N'1', 1, @staff); SET @b = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f1, N'ZHM-C', N'Carl', N'One', @Adult, 1, 1, 8, N'1', 1, @staff); SET @c = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f1, N'ZHM-E', N'Eric', N'One', @Turns18Tomorrow, 1, 1, 1, N'1', 1, @staff); SET @e = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy, IsArchived)
VALUES (@p, @f1, N'ZHM-G', N'Gina', N'One', @Adult, 0, 1, 2, N'1', 1, @staff, 1); SET @g = SCOPE_IDENTITY();
-- Family 3: the head is a minor father; family 4: the head is an adult son; family of the other parish: one father.
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f3, N'ZHM-H3', N'Hal', N'Three', @Minor, 1, 1, 1, N'1', 1, @staff); SET @h3 = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f4, N'ZHM-H4', N'Hugo', N'Four', @Adult, 1, 1, 8, N'1', 1, @staff); SET @h4 = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p2, @fOther, N'ZHM-O', N'Otto', N'Other', @Adult, 1, 1, 1, N'1', 1, @staff); SET @o = SCOPE_IDENTITY();

INSERT INTO @Results (Name, Pass) SELECT N'T05 every inserted member has one open membership period', CASE WHEN (SELECT COUNT(1) FROM Parish.FamilyMembership WHERE MemberId IN (@a, @b, @c, @e, @g, @h3, @h4, @o) AND EndedAt IS NULL AND CreatedBy = @staff) = 8 THEN 1 ELSE 0 END;

-- A head set by a plain save (the family form, an import) is recorded as Source 2.
UPDATE Parish.Family SET HeadMemberId = @a, UpdatedBy = @staff WHERE Id = @f1;
UPDATE Parish.Family SET HeadMemberId = @h3, UpdatedBy = @staff WHERE Id = @f3;
UPDATE Parish.Family SET HeadMemberId = @h4, UpdatedBy = @staff WHERE Id = @f4;
UPDATE Parish.Family SET HeadMemberId = @o, UpdatedBy = @staff WHERE Id = @fOther;
INSERT INTO @Results (Name, Pass) SELECT N'T06 a plain head save writes Source 2 without a reason', CASE WHEN EXISTS (SELECT 1 FROM Parish.FamilyHeadHistory WHERE FamilyId = @f1 AND PreviousMemberId IS NULL AND NewMemberId = @a AND Source = 2 AND Reason IS NULL AND ChangedBy = @staff) THEN 1 ELSE 0 END;
UPDATE Parish.Family SET Name = N'Head One', UpdatedBy = @staff WHERE Id = @f1;
INSERT INTO @Results (Name, Pass) SELECT N'T07 a save that keeps the head writes nothing', CASE WHEN (SELECT COUNT(1) FROM Parish.FamilyHeadHistory WHERE FamilyId = @f1) = 1 THEN 1 ELSE 0 END;

-- 3. ActionId 1: eligible members.
INSERT INTO @Cand EXEC Parish.usp_FamilyHead_Manage @ActionId = 1, @ParishId = @p, @FamilyId = @f1;
INSERT INTO @Results (Name, Pass) SELECT N'T08 action 1 lists only A and B (adult, active, eligible relationship)', CASE WHEN (SELECT COUNT(1) FROM @Cand) = 2 AND EXISTS (SELECT 1 FROM @Cand WHERE Id = @a AND IsHead = 1) AND EXISTS (SELECT 1 FROM @Cand WHERE Id = @b AND IsHead = 0) THEN 1 ELSE 0 END;
DELETE FROM @Cand;
INSERT INTO @Cand EXEC Parish.usp_FamilyHead_Manage @ActionId = 1, @ParishId = @p, @FamilyId = @fOther;
INSERT INTO @Results (Name, Pass) SELECT N'T09 action 1 lists nothing for a family of another parish', CASE WHEN NOT EXISTS (SELECT 1 FROM @Cand) THEN 1 ELSE 0 END;

-- 4. ActionId 2: change head.
INSERT INTO @Out EXEC Parish.usp_FamilyHead_Manage @ActionId = 2, @ParishId = @p, @FamilyId = @f1, @MemberId = @c, @EffectiveOn = '2026-12-01', @Reason = N'Test', @UpdatedBy = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T10 an adult son is not eligible (-1)', CASE WHEN @r = -1 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_FamilyHead_Manage @ActionId = 2, @ParishId = @p, @FamilyId = @f1, @MemberId = @e, @EffectiveOn = '2026-12-01', @Reason = N'Test', @UpdatedBy = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T11 a father who turns 18 tomorrow is not eligible (-1)', CASE WHEN @r = -1 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_FamilyHead_Manage @ActionId = 2, @ParishId = @p, @FamilyId = @f1, @MemberId = @g, @EffectiveOn = '2026-12-01', @Reason = N'Test', @UpdatedBy = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T12 an archived mother is not eligible (-1)', CASE WHEN @r = -1 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_FamilyHead_Manage @ActionId = 2, @ParishId = @p, @FamilyId = @f1, @MemberId = @o, @EffectiveOn = '2026-12-01', @Reason = N'Test', @UpdatedBy = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T13 a member of another family is not eligible (-1)', CASE WHEN @r = -1 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_FamilyHead_Manage @ActionId = 2, @ParishId = @p, @FamilyId = @f1, @MemberId = @a, @EffectiveOn = '2026-12-01', @Reason = N'Test', @UpdatedBy = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T14 the current head is refused (-2)', CASE WHEN @r = -2 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_FamilyHead_Manage @ActionId = 2, @ParishId = @p, @FamilyId = @fOther, @MemberId = @o, @EffectiveOn = '2026-12-01', @Reason = N'Test', @UpdatedBy = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T15 a family of another parish is not found (0)', CASE WHEN @r = 0 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T16 the refused changes changed nothing', CASE WHEN (SELECT HeadMemberId FROM Parish.Family WHERE Id = @f1) = @a AND (SELECT COUNT(1) FROM Parish.FamilyHeadHistory WHERE FamilyId = @f1) = 1 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Parish.usp_FamilyHead_Manage @ActionId = 2, @ParishId = @p, @FamilyId = @f1, @MemberId = @b, @EffectiveOn = '2026-12-01', @Reason = N'The father moved away.', @UpdatedBy = @staff;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T17 an eligible mother becomes head (1)', CASE WHEN @r = 1 AND (SELECT HeadMemberId FROM Parish.Family WHERE Id = @f1) = @b THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T18 the history holds previous, new, date, reason, Source 1, the user', CASE WHEN EXISTS (SELECT 1 FROM Parish.FamilyHeadHistory WHERE FamilyId = @f1 AND PreviousMemberId = @a AND NewMemberId = @b AND EffectiveOn = '2026-12-01' AND Reason = N'The father moved away.' AND Source = 1 AND ChangedBy = @staff) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T19 the session context is cleared after the change', CASE WHEN SESSION_CONTEXT(N'FamilyHeadFamilyId') IS NULL AND SESSION_CONTEXT(N'FamilyHeadReason') IS NULL AND SESSION_CONTEXT(N'FamilyHeadEffectiveOn') IS NULL THEN 1 ELSE 0 END;
-- Keys left on the connection (an aborted call) never reach another family's save.
EXEC sys.sp_set_session_context @key = N'FamilyHeadFamilyId', @value = @f1;
EXEC sys.sp_set_session_context @key = N'FamilyHeadReason', @value = N'Left over';
UPDATE Parish.Family SET HeadMemberId = NULL, UpdatedBy = @staff WHERE Id = @f4;
EXEC sys.sp_set_session_context @key = N'FamilyHeadFamilyId', @value = NULL;
EXEC sys.sp_set_session_context @key = N'FamilyHeadReason', @value = NULL;
INSERT INTO @Results (Name, Pass) SELECT N'T19b a left-over reason of family 1 is not written on a save of family 4', CASE WHEN EXISTS (SELECT 1 FROM Parish.FamilyHeadHistory WHERE FamilyId = @f4 AND NewMemberId IS NULL AND Source = 2 AND Reason IS NULL) THEN 1 ELSE 0 END;
UPDATE Parish.Family SET HeadMemberId = @h4, UpdatedBy = @staff WHERE Id = @f4;
INSERT INTO @Results (Name, Pass) SELECT N'T20 the previous head with a sign-in is notified, once', CASE WHEN (SELECT COUNT(1) FROM Parish.Notification WHERE ToUserId = @memberUser AND FromUserId = @staff AND Title = N'Head Of Family Changed: Head One') = 1 THEN 1 ELSE 0 END;
UPDATE Parish.Family SET HeadMemberId = @a, UpdatedBy = @staff WHERE Id = @f1;
INSERT INTO @Results (Name, Pass) SELECT N'T21 a later plain save is Source 2 again (no reason left in the session)', CASE WHEN EXISTS (SELECT 1 FROM Parish.FamilyHeadHistory WHERE FamilyId = @f1 AND PreviousMemberId = @b AND NewMemberId = @a AND Source = 2 AND Reason IS NULL) THEN 1 ELSE 0 END;

-- 5. ActionId 3: history.
INSERT INTO @Hist EXEC Parish.usp_FamilyHead_Manage @ActionId = 3, @ParishId = @p, @FamilyId = @f1;
INSERT INTO @Results (Name, Pass) SELECT N'T22 action 3 lists the three changes with the names', CASE WHEN (SELECT COUNT(1) FROM @Hist) = 3 AND EXISTS (SELECT 1 FROM @Hist WHERE NewHeadName = N'One, Beth' AND PreviousHeadName = N'One, Adam' AND ChangedByName = N'Staff, Head') THEN 1 ELSE 0 END;
DELETE FROM @Hist;
INSERT INTO @Hist EXEC Parish.usp_FamilyHead_Manage @ActionId = 3, @ParishId = @p2, @FamilyId = @f1;
INSERT INTO @Results (Name, Pass) SELECT N'T23 action 3 lists nothing to another parish', CASE WHEN NOT EXISTS (SELECT 1 FROM @Hist) THEN 1 ELSE 0 END;

-- 6. ActionId 4: the correction report.
-- ActionId 4 answers two result sets of different shapes (the page, then the count), which INSERT ... EXEC cannot capture: these four cases print the
-- result sets under the expected values and are read by eye (record them as R1 to R4 in TEST.md).
PRINT N'R1 expect 3 rows: ZHF2 issue 1, ZHF3 issue 5, ZHF4 issue 4 (HeadName "Four, Hugo", EligibleMemberCount 0); no ZHF1; TotalCount 3';
EXEC Parish.usp_FamilyHead_Manage @ActionId = 4, @ParishId = @p, @PageNumber = 1, @PageSize = 50;
PRINT N'R2 expect 1 row: ZHF4; TotalCount 1';
EXEC Parish.usp_FamilyHead_Manage @ActionId = 4, @ParishId = @p, @IssueType = 4, @PageNumber = 1, @PageSize = 50;
PRINT N'R3 expect 1 row: ZHF2 (Head Two, search "Head T", name descending, page size 1); TotalCount 2';
EXEC Parish.usp_FamilyHead_Manage @ActionId = 4, @ParishId = @p, @Search = N'Head T', @SortBy = N'name', @SortDescending = 1, @PageNumber = 1, @PageSize = 1;
UPDATE Parish.Member SET IsArchived = 1, UpdatedBy = @staff WHERE Id = @a;
PRINT N'R4 expect 1 row: ZHF1 issue 3 (archived head), EligibleMemberCount 1; TotalCount 1';
EXEC Parish.usp_FamilyHead_Manage @ActionId = 4, @ParishId = @p, @IssueType = 3, @PageNumber = 1, @PageSize = 50;
UPDATE Parish.Member SET IsArchived = 0, UpdatedBy = @staff WHERE Id = @a;

-- 7. The membership history.
UPDATE Parish.Member SET FamilyId = @f2, UpdatedBy = @staff WHERE Id = @c;
INSERT INTO @Results (Name, Pass) SELECT N'T28 another family closes the period (reason 1) and opens one', CASE WHEN EXISTS (SELECT 1 FROM Parish.FamilyMembership WHERE MemberId = @c AND FamilyId = @f1 AND EndReason = 1 AND EndedAt IS NOT NULL)
    AND EXISTS (SELECT 1 FROM Parish.FamilyMembership WHERE MemberId = @c AND FamilyId = @f2 AND EndedAt IS NULL) THEN 1 ELSE 0 END;
UPDATE Parish.Member SET RelationshipTypeId = 12, UpdatedBy = @staff WHERE Id = @c;
INSERT INTO @Results (Name, Pass) SELECT N'T29 another relationship closes with reason 3', CASE WHEN EXISTS (SELECT 1 FROM Parish.FamilyMembership WHERE MemberId = @c AND FamilyId = @f2 AND RelationshipTypeId = 8 AND EndReason = 3)
    AND EXISTS (SELECT 1 FROM Parish.FamilyMembership WHERE MemberId = @c AND RelationshipTypeId = 12 AND EndedAt IS NULL) THEN 1 ELSE 0 END;
UPDATE Parish.Member SET Mobile = N'2', UpdatedBy = @staff WHERE Id = @c;
INSERT INTO @Results (Name, Pass) SELECT N'T30 a save that keeps family, parish and relationship writes nothing', CASE WHEN (SELECT COUNT(1) FROM Parish.FamilyMembership WHERE MemberId = @c) = 3 THEN 1 ELSE 0 END;
UPDATE Parish.Member SET FamilyId = @f2, RelationshipTypeId = 12, UpdatedBy = @staff WHERE Id = @c;
INSERT INTO @Results (Name, Pass) SELECT N'T31 a save that sets the same family and relationship again writes nothing', CASE WHEN (SELECT COUNT(1) FROM Parish.FamilyMembership WHERE MemberId = @c) = 3 THEN 1 ELSE 0 END;
UPDATE Parish.Member SET ParishId = @p, UpdatedBy = @staff WHERE Id = @o;
INSERT INTO @Results (Name, Pass) SELECT N'T33 a move of parish closes with reason 2 and opens in the new parish', CASE WHEN EXISTS (SELECT 1 FROM Parish.FamilyMembership WHERE MemberId = @o AND ParishId = @p2 AND EndReason = 2)
    AND EXISTS (SELECT 1 FROM Parish.FamilyMembership WHERE MemberId = @o AND ParishId = @p AND EndedAt IS NULL) THEN 1 ELSE 0 END;
UPDATE Parish.Member SET IsDeleted = 1, DeletedAt = SYSUTCDATETIME(), UpdatedBy = @staff WHERE Id = @e;
INSERT INTO @Results (Name, Pass) SELECT N'T34 a deleted member has no open period (reason 4)', CASE WHEN EXISTS (SELECT 1 FROM Parish.FamilyMembership WHERE MemberId = @e AND EndReason = 4)
    AND NOT EXISTS (SELECT 1 FROM Parish.FamilyMembership WHERE MemberId = @e AND EndedAt IS NULL) THEN 1 ELSE 0 END;
UPDATE Parish.Member SET IsDeleted = 0, DeletedAt = NULL, UpdatedBy = @staff WHERE Id = @e;
INSERT INTO @Results (Name, Pass) SELECT N'T35 a restored member gets an open period again', CASE WHEN (SELECT COUNT(1) FROM Parish.FamilyMembership WHERE MemberId = @e AND EndedAt IS NULL) = 1 THEN 1 ELSE 0 END;
UPDATE Parish.Member SET FamilyId = @f2, UpdatedBy = @staff WHERE FamilyId = @f1 AND Id IN (@a, @b);
INSERT INTO @Results (Name, Pass) SELECT N'T36 a set-based move of two members keeps one open period each', CASE WHEN (SELECT COUNT(1) FROM Parish.FamilyMembership WHERE MemberId IN (@a, @b) AND EndedAt IS NULL AND FamilyId = @f2) = 2 THEN 1 ELSE 0 END;

-- 8. An unknown ActionId ends in THROW.
-- (XACT_ABORT dooms the transaction on the THROW, so the outcome is kept in a variable and written after the rollback.)
DECLARE @UnknownActionError int = 0;
BEGIN TRY
    EXEC Parish.usp_FamilyHead_Manage @ActionId = 5, @ParishId = @p;
END TRY
BEGIN CATCH
    SET @UnknownActionError = ERROR_NUMBER();
END CATCH

ROLLBACK TRANSACTION;
INSERT INTO @Results (Name, Pass) VALUES (N'T37 an unknown ActionId throws', CASE WHEN @UnknownActionError = 50001 THEN 1 ELSE 0 END);
INSERT INTO @Results (Name, Pass) SELECT N'T38 the rollback left no test row', CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Code IN (N'ZHEAD1', N'ZHEAD2')) AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email LIKE N'zz.head.%@test.local') THEN 1 ELSE 0 END;

SELECT No, Name, CASE WHEN Pass = 1 THEN 'Pass' ELSE 'FAIL' END AS Outcome FROM @Results ORDER BY No;
SELECT SUM(CAST(Pass AS int)) AS Passed, COUNT(1) AS Total FROM @Results;
