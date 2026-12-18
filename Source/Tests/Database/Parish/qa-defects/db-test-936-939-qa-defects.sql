-- Test of scripts 936 to 939 (QA defects DEF-003, 006, 043, 051, 076). Everything runs in one transaction that is rolled back: the scripts are applied inside it,
-- so the database is left as it was, whether the scripts were applied before or not.
-- Run from Source/Database/2.Script (the :r paths are relative to it): sqlcmd -C -I -b -d optionccom_parish -i ..\..\Tests\Database\Parish\qa-defects\db-test-936-939-qa-defects.sql
-- It needs one member with an active sign-in in the home parish and one parish with a priest and no open posting; every value is made up and none is kept.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
:r 936_Parish_Authentication_UnderAge.sql
:r 937_Parish_FamilyImport_SignInUnderAge.sql
:r 938_Parish_ParishProfile_PastorHistory_CurrentPriest.sql
:r 939_Parish_ModuleFeature_HideClusterAndAlerts.sql
GO
SET NOCOUNT ON;
DECLARE @T TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);
DECLARE @R TABLE (v int);
DECLARE @Today date = CAST(SYSUTCDATETIME() AS date), @Member int, @User int, @Parish int, @Role int, @Feature int;
SELECT TOP (1) @Member = m.Id, @User = u.Id, @Parish = u.ParishId, @Role = u.PrimaryRoleId
FROM Parish.Member AS m
     INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasParishPortalAccess = 1
     INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
WHERE m.IsDeleted = 0 ORDER BY m.Id;
SELECT TOP (1) @Feature = r.FeatureId FROM Parish.ModuleRight AS r WHERE r.ParishId IS NULL AND r.RoleId = @Role AND r.AccessRight IN (1, 2) AND r.FeatureId NOT IN (129, 306, 313)
   AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS x WHERE x.ParishId = @Parish AND x.RoleId = @Role AND x.FeatureId = r.FeatureId) ORDER BY r.FeatureId;
IF @Member IS NULL OR @Feature IS NULL THROW 50000, 'db-test-936: no member with a sign-in to test with.', 1;

-- 936: the rule at its edges, and what both procedures answer
UPDATE Parish.Member SET DateOfBirth = DATEADD(YEAR, -18, @Today) WHERE Id = @Member;
INSERT INTO @T (Name, Pass) SELECT N'936 18 today is allowed', CASE WHEN Parish.fn_IsUnderAgeMember(@User) = 0 THEN 1 ELSE 0 END;
INSERT INTO @R EXEC Parish.usp_ModuleRight_GetAccess @ParishId = @Parish, @UserId = @User, @RoleId = @Role, @FeatureId = @Feature;
INSERT INTO @T (Name, Pass) SELECT N'936 an adult keeps the access right', CASE WHEN (SELECT v FROM @R) IN (1, 2) THEN 1 ELSE 0 END;
DELETE FROM @R;
UPDATE Parish.Member SET DateOfBirth = DATEADD(DAY, 1, DATEADD(YEAR, -18, @Today)) WHERE Id = @Member;
INSERT INTO @T (Name, Pass) SELECT N'936 18 tomorrow is refused', CASE WHEN Parish.fn_IsUnderAgeMember(@User) = 1 THEN 1 ELSE 0 END;
INSERT INTO @R EXEC Parish.usp_ModuleRight_GetAccess @ParishId = @Parish, @UserId = @User, @RoleId = @Role, @FeatureId = @Feature;
INSERT INTO @T (Name, Pass) SELECT N'936 under 18 has no access right', CASE WHEN (SELECT v FROM @R) = 0 THEN 1 ELSE 0 END;
DELETE FROM @R;
INSERT INTO @T (Name, Pass) SELECT N'936 the account itself is not changed', CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @User AND IsActive = 1 AND IsLocked = 0) THEN 1 ELSE 0 END;
PRINT '936: expected first result IsActive 0, IsUnderAge 1';
EXEC Parish.usp_Authentication_GetUser @UserId = @User;
INSERT INTO @T (Name, Pass) SELECT N'936 no account and an account without a member are not under age', CASE WHEN Parish.fn_IsUnderAgeMember(NULL) = 0 AND Parish.fn_IsUnderAgeMember(-1) = 0 THEN 1 ELSE 0 END;

-- 937: only the young member with access gets the flag
DECLARE @Families Parish.FamilyImportFamilyType, @Members Parish.FamilyImportMemberType, @Main int = (SELECT ISNULL(MainParishId, Id) FROM dbo.Parish WHERE Id = @Parish);
INSERT INTO @Families (RowNo, FamilyRef, Name) VALUES (2, N'QA937', N'QA937 Family');
INSERT INTO @Members (RowNo, FamilyRef, FirstName, LastName, DateOfBirth, SignInAccess)
VALUES (2, N'QA937', N'Adult', N'With access', CONVERT(nvarchar(10), DATEADD(YEAR, -18, @Today), 23), N'Yes'),
       (3, N'QA937', N'Child', N'With access', CONVERT(nvarchar(10), DATEADD(YEAR, -10, @Today), 23), N'Yes'),
       (4, N'QA937', N'Child', N'No access', CONVERT(nvarchar(10), DATEADD(YEAR, -10, @Today), 23), N'No');
EXEC Parish.usp_FamilyImport_Manage @ActionId = 1, @ParishId = @Main, @UserId = @User, @FileName = N'qa937.xlsx', @Families = @Families, @Members = @Members;
INSERT INTO @T (Name, Pass)
SELECT N'937 only row 3 has the flag 536870912', CASE WHEN COUNT(*) = 3 AND SUM(CASE WHEN m.ErrorFlags & 536870912 <> 0 THEN m.RowNo ELSE 0 END) = 3 THEN 1 ELSE 0 END
FROM Parish.FamilyImportMember AS m INNER JOIN Parish.ImportBatch AS b ON b.Id = m.BatchId WHERE b.ParishId = @Main AND b.FileName = N'qa937.xlsx';

-- 938: the current priest without an open posting is listed first and found by name; an open posting replaces the extra row
DECLARE @Church int, @Priest int, @PriestRole int;
SELECT TOP (1) @Church = p.Id, @Priest = u.Id, @PriestRole = u.PrimaryRoleId FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS u ON u.Id = p.PastorId AND u.IsDeleted = 0
WHERE p.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM dbo.PriestHistory AS h WHERE h.ParishId = p.Id AND h.DateTo IS NULL) ORDER BY p.Id;
DELETE FROM dbo.PriestHistory WHERE ParishId = @Church;
INSERT INTO dbo.PriestHistory (ParishId, UserId, RoleId, DateFrom, DateTo) VALUES (@Church, @Priest, @PriestRole, '2001-01-01', '2005-01-01');
PRINT '938: expected two rows, first Id 0 with both dates NULL, then the posting of 2001; count 2';
EXEC Parish.usp_ParishProfile_PastorHistory @ParishId = @Church;
PRINT '938: expected the posting only (page 2 of size 1); count 2';
EXEC Parish.usp_ParishProfile_PastorHistory @ParishId = @Church, @PageNumber = 2, @PageSize = 1;
PRINT '938: expected no row; count 0';
EXEC Parish.usp_ParishProfile_PastorHistory @ParishId = @Church, @Search = N'zz%zz';
UPDATE dbo.PriestHistory SET DateTo = NULL WHERE ParishId = @Church;
PRINT '938: expected one row with a posting id; count 1';
EXEC Parish.usp_ParishProfile_PastorHistory @ParishId = @Church, @SortBy = N'pastor', @SortDescending = 0;

-- 939: the two items are off, the Cluster Dashboard is not touched
INSERT INTO @T (Name, Pass) SELECT N'939 Cluster (34) and Alerts (19) are off', CASE WHEN (SELECT COUNT(*) FROM Parish.ModuleFeature WHERE Id IN (19, 34) AND IsActive = 0) = 2 THEN 1 ELSE 0 END;
INSERT INTO @T (Name, Pass) SELECT N'939 Cluster Dashboard (129) stays', CASE WHEN (SELECT IsActive FROM Parish.ModuleFeature WHERE Id = 129) = 1 THEN 1 ELSE 0 END;

SELECT No, CASE WHEN Pass = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome, Name FROM @T ORDER BY No;
GO
ROLLBACK TRANSACTION;
SELECT 'rolled back' AS State, @@TRANCOUNT AS OpenTransactions;
GO
