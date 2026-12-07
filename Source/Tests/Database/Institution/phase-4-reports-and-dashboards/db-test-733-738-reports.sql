-- Institutions, phase IN4: checks of scripts 733 to 738 (reports and dashboards): dbo.usp_InstitutionReport_Get (733, the owner report of the Diocese, Parish and
-- Congregation portals), the menu feature rows of 734 (Diocese 74), 735 (Parish 128) and 738 (ParishAcutis 17), and ParishAcutis.usp_Institution_Get (737, the Acutis
-- list across every diocese). 736 (indexes) is covered by the plan check (TEST.md D3), not here.
-- Part 1 runs inside one transaction that is rolled back: no row is left behind. It uses an existing diocese D, a live parish P of D (and a mission of P when there
-- is one), the first active institution type and, when there is one, a live dbo.CongregationPresence (SKIP for the congregation checks otherwise). It inserts six
-- fictional institutions straight into dbo.Institution (names "Zz IN4 ...", codes ZZIN4*): Alpha (kind 1, diocese owned, a head and staff rows), Bravo (kind 2 owned by P,
-- closed), Charlie (kind 4, located in P), Delta (kind 1, supported by P through dbo.InstitutionParish), Echo (kind 3, the presence's diocese) and Foxtrot (deleted).
-- Both procedures answer several result sets of different shapes (page + total count, summary + types, ...), which INSERT ... EXEC cannot capture, so those runs are a
-- plain EXEC after a printed EXPECT line: read the result sets against the EXPECT lines. Every run searches the prefix "Zz IN4" so existing rows do not matter; the
-- action 2 / action 4 totals of the whole scope are run before and after the fixture and compared by difference.
-- Checks with a PASS / FAIL / SKIP line: the fixture, the menu rows of 734 / 735 / 738 and the unknown ActionId THROW 50001 of 733 and 737 (part 2, outside any transaction).
-- Fictional data only; no e-mail, no account, no secret.
-- Run after applying 619 to 738 in order:  sqlcmd -C -I -b -S <server> -d optionccom_parish -U <user> -i db-test-733-738-reports.sql   (password in SQLCMDPASSWORD)
-- Each check prints PASS, FAIL or SKIP; the last line gives the totals. Status: written 2026-12-07, NOT run (no database in the session).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Alpha int, @Bravo int, @Charlie int, @Delta int, @Echo int, @Foxtrot int, @HeadRole int, @TeacherRole int, @Err int;
DECLARE @Check TABLE (Seq int IDENTITY (1, 1), Name nvarchar(250), Ok bit);   -- a table variable keeps its rows after a rollback; Ok NULL = SKIP

DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @DioceseId int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0
                          AND EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.DioceseId = d.Id AND p.IsDeleted = 0 AND p.MainParishId IS NULL) ORDER BY d.Id);
DECLARE @ParishId int = (SELECT TOP (1) Id FROM dbo.Parish WHERE DioceseId = @DioceseId AND IsDeleted = 0 AND MainParishId IS NULL ORDER BY Id);
DECLARE @MissionId int = (SELECT TOP (1) Id FROM dbo.Parish WHERE DioceseId = @DioceseId AND IsDeleted = 0 AND MainParishId = @ParishId ORDER BY Id);
DECLARE @TypeId int = (SELECT TOP (1) Id FROM dbo.InstitutionType WHERE IsActive = 1 ORDER BY SortOrder, Id);
DECLARE @PresenceId int, @PresenceDioceseId int, @CongregationId int;
SELECT TOP (1) @PresenceId = p.Id, @PresenceDioceseId = p.DioceseId, @CongregationId = p.CongregationId
FROM dbo.CongregationPresence AS p
INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0
ORDER BY p.Id;

IF @DioceseId IS NULL OR @ParishId IS NULL OR @TypeId IS NULL
    THROW 50000, 'No diocese with a parish, or no active institution type: the test needs them.', 1;
IF EXISTS (SELECT 1 FROM dbo.Institution WHERE Name LIKE N'Zz IN4%' OR Code LIKE N'ZZIN4%')
    THROW 50000, 'An institution named "Zz IN4 ..." (or coded ZZIN4...) already exists: the prefix searches would not be isolated.', 1;
IF @@TRANCOUNT <> 0
    THROW 50000, 'Run the test outside a transaction.', 1;

-- =============================================================================================================
-- Part 1: one transaction, rolled back at the end
-- =============================================================================================================
BEGIN TRANSACTION;

-- ---------------------------------------------------------------------------------------------------------------
-- Menu rows: 734 (Diocese 74), 735 (Parish 128), 738 (ParishAcutis 17)
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO @Check SELECT N'734 Diocese.ModuleFeature 74 Institution Report: Kind 2 under 31, /reports/institutions, active, no icon', CASE WHEN EXISTS (SELECT 1
     FROM Diocese.ModuleFeature WHERE Id = 74 AND ParentId = 31 AND Kind = 2 AND Title = N'Institution Report' AND RoutePath = N'/reports/institutions' AND IsActive = 1
     AND Icon IS NULL) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'734 Read/Write (1) of role 1 on feature 74 in every live diocese, once, and in ParishAcutis.DioceseDefaultRight', CASE WHEN NOT EXISTS (SELECT 1
     FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND (SELECT COUNT(1) FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = d.Id AND mr.RoleId = 1 AND mr.FeatureId = 74 AND mr.AccessRight = 1) <> 1)
     AND (SELECT COUNT(1) FROM ParishAcutis.DioceseDefaultRight WHERE RoleId = 1 AND FeatureId = 74 AND AccessRight = 1) = 1 THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'735 Parish.ModuleFeature 128 Institution Report: Kind 2 under 69, /institution-report, SortOrder 97, active', CASE WHEN EXISTS (SELECT 1
     FROM Parish.ModuleFeature WHERE Id = 128 AND ParentId = 69 AND Kind = 2 AND Title = N'Institution Report' AND RoutePath = N'/institution-report' AND SortOrder = 97
     AND IsActive = 1) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'735 the default right (ParishId NULL) of role 1 on feature 128 is Read/Write, once', CASE WHEN (SELECT COUNT(1) FROM Parish.ModuleRight
     WHERE ParishId IS NULL AND RoleId = 1 AND FeatureId = 128 AND AccessRight = 1) = 1 THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'738 ParishAcutis.ModuleFeature 17 Institutions: top item (Kind 1, no parent), /institutions, icon School, SortOrder of 4', CASE WHEN EXISTS (SELECT 1
     FROM ParishAcutis.ModuleFeature AS mf WHERE mf.Id = 17 AND mf.ParentId IS NULL AND mf.Kind = 1 AND mf.Title = N'Institutions' AND mf.RoutePath = N'/institutions'
     AND mf.Icon = N'School' AND mf.SortOrder = ISNULL((SELECT SortOrder FROM ParishAcutis.ModuleFeature WHERE Id = 4), 4)) THEN 1 ELSE 0 END;
IF EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1)
    INSERT INTO @Check SELECT N'738 Read/Write (1) of Acutis role 1 on feature 17, once', CASE WHEN (SELECT COUNT(1) FROM ParishAcutis.ModuleRight
         WHERE RoleId = 1 AND FeatureId = 17 AND AccessRight = 1) = 1 THEN 1 ELSE 0 END;
ELSE
    INSERT INTO @Check VALUES (N'738 right of Acutis role 1 on feature 17 (no role 1 in ParishAcutis.Role)', NULL);

-- ---------------------------------------------------------------------------------------------------------------
-- Totals before the fixture (read against the "after" runs below)
-- ---------------------------------------------------------------------------------------------------------------
PRINT N'EXPECT B1 733 action 2, diocese D, BEFORE the fixture: note Total, Active, Closed, DioceseOwned, ParishOwned, IndependentOwned (the AFTER run adds 4 / 3 / 1 / 2 / 1 / 1).';
EXEC dbo.usp_InstitutionReport_Get @ActionId = 2, @DioceseId = @DioceseId;
PRINT N'EXPECT B2 733 action 2, parish caller P, BEFORE: note Total, Owned, LocatedIn, Supported (the AFTER run adds 3 / 1 / 1 / 1).';
EXEC dbo.usp_InstitutionReport_Get @ActionId = 2, @DioceseId = @DioceseId, @ParishId = @ParishId;
PRINT N'EXPECT B3 737 action 4, BEFORE: note TotalCount, ActiveCount, ClosedCount and the per-owner-kind counts (the AFTER run adds 5 / 4 / 1, kinds 1 +2, 2 +1, 3 +1, 4 +1; 4 / 3 / 1 and kind 3 +0 without a presence).';
EXEC ParishAcutis.usp_Institution_Get @ActionId = 4;

-- ---------------------------------------------------------------------------------------------------------------
-- Fixture: six fictional institutions, a head and staff rows on Alpha, a supporting parish on Delta
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO dbo.Institution (InstitutionTypeId, Name, Code, SponsorKind, DioceseId, LocatedInParishId, EstablishedOn, Motto, CreatedBy)
VALUES (@TypeId, N'Zz IN4 Alpha School', N'ZZIN4A', 1, @DioceseId, NULL, '1990-09-01', N'Zz motto', 1);
SET @Alpha = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Institution (InstitutionTypeId, Name, Code, SponsorKind, DioceseId, SponsorParishId, EstablishedOn, ClosedOn, ClosedReason, IsActive, CreatedBy)
VALUES (@TypeId, N'Zz IN4 Bravo Clinic', N'ZZIN4B', 2, @DioceseId, @ParishId, '2000-01-01', '2020-06-30', N'Zz closed', 0, 1);
SET @Bravo = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Institution (InstitutionTypeId, Name, Code, SponsorKind, DioceseId, LocatedInParishId, CatholicRecognitionOn, EstablishedOn, CreatedBy)
VALUES (@TypeId, N'Zz IN4 Charlie Home', N'ZZIN4C', 4, @DioceseId, ISNULL(@MissionId, @ParishId), '2010-05-01', '2010-01-01', 1);
SET @Charlie = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Institution (InstitutionTypeId, Name, Code, SponsorKind, DioceseId, EstablishedOn, CreatedBy)
VALUES (@TypeId, N'Zz IN4 Delta College', N'ZZIN4D', 1, @DioceseId, '1980-01-01', 1);
SET @Delta = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.InstitutionParish (InstitutionId, ParishId, StartedOn, CreatedBy) VALUES (@Delta, @ParishId, '2015-01-01', 1);
IF @PresenceId IS NOT NULL
BEGIN
    INSERT INTO dbo.Institution (InstitutionTypeId, Name, Code, SponsorKind, DioceseId, SponsorPresenceId, EstablishedOn, CreatedBy)
    VALUES (@TypeId, N'Zz IN4 Echo Retreat', N'ZZIN4E', 3, @PresenceDioceseId, @PresenceId, '1970-01-01', 1);
    SET @Echo = CAST(SCOPE_IDENTITY() AS int);
END
INSERT INTO dbo.Institution (InstitutionTypeId, Name, Code, SponsorKind, DioceseId, IsDeleted, CreatedBy)
VALUES (@TypeId, N'Zz IN4 Foxtrot Gone', N'ZZIN4F', 1, @DioceseId, 1, 1);
SET @Foxtrot = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO Institution.JobRole (InstitutionId, Name, RoleCategoryId, DisplayOrder, CreatedBy) VALUES (@Alpha, N'Zz Principal', 1, 1, 1);
SET @HeadRole = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO Institution.JobRole (InstitutionId, Name, RoleCategoryId, DisplayOrder, CreatedBy)
SELECT @Alpha, N'Zz Teacher', (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE Id <> 1 ORDER BY Id), 2, 1;
SET @TeacherRole = CAST(SCOPE_IDENTITY() AS int);
-- Heads: Hana (since 2018, the earliest current head), Hugo (since 2021); an ended head row (Old, 2010 to 2017) never counts; Tom a current teacher.
INSERT INTO dbo.InstitutionStaff (InstitutionId, FirstName, LastName, JobRoleId, DateFrom, DateTo, CreatedBy) VALUES
    (@Alpha, N'Zz Hana', N'Head', @HeadRole, '2018-08-01', NULL, 1),
    (@Alpha, N'Zz Hugo', N'Head', @HeadRole, '2021-08-01', NULL, 1),
    (@Alpha, N'Zz Old', N'Head', @HeadRole, '2010-08-01', '2017-07-31', 1),
    (@Alpha, N'Zz Tom', N'Teacher', @TeacherRole, '2019-08-01', NULL, 1);

INSERT INTO @Check SELECT N'setup: Alpha, Bravo, Charlie, Delta, Foxtrot (and Echo when a presence exists), the head role and four staff rows', CASE WHEN @Alpha > 0 AND @Bravo > 0
     AND @Charlie > 0 AND @Delta > 0 AND @Foxtrot > 0 AND @HeadRole > 0 AND @TeacherRole > 0 AND (@PresenceId IS NULL OR @Echo > 0)
     AND (SELECT COUNT(1) FROM dbo.InstitutionStaff WHERE InstitutionId = @Alpha) = 4 THEN 1 ELSE 0 END;
IF @PresenceId IS NULL
    INSERT INTO @Check VALUES (N'congregation scope checks (no live dbo.CongregationPresence: Echo not created, C1 / C2 / L4 show no Echo row)', NULL);

-- ---------------------------------------------------------------------------------------------------------------
-- 733 action 1: the report per caller scope
-- ---------------------------------------------------------------------------------------------------------------
PRINT N'EXPECT R1 733 action 1, diocese D, search "Zz IN4": Alpha, Bravo, Charlie, Delta (+ Echo only if the presence is in D), by name; never Foxtrot; TotalCount 4 (5).'
    + N' Alpha: HeadName "Zz Hana Head", HeadJobRole "Zz Principal", StaffCount 3, SignInCount 0. Bravo IsActive 0 with ClosedOn. IsOwned / IsLocatedIn / IsSupported 0 on every row.'
    + N' OwnerName: Alpha and Delta the diocese name, Bravo the parish name, Charlie "Independent Catholic".';
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @Search = N'Zz IN4', @PageSize = 50;

PRINT N'EXPECT R2 733 action 1, parish caller P (with its missions), search "Zz IN4": Bravo (IsOwned 1), Charlie (IsLocatedIn 1), Delta (IsSupported 1); not Alpha; TotalCount 3.';
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @ParishId = @ParishId, @Search = N'Zz IN4', @PageSize = 50;

PRINT N'EXPECT R3 733 action 1, parish caller P, @ParishRelation 1 / 2 / 3: Bravo only, Charlie only, Delta only (TotalCount 1 each).';
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @ParishId = @ParishId, @Search = N'Zz IN4', @ParishRelation = 1;
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @ParishId = @ParishId, @Search = N'Zz IN4', @ParishRelation = 2;
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @ParishId = @ParishId, @Search = N'Zz IN4', @ParishRelation = 3;

PRINT N'EXPECT R4 733 action 1, diocese D, @ParishRelation 1 (ignored for a diocese caller): the same rows as R1.';
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @Search = N'Zz IN4', @ParishRelation = 1, @PageSize = 50;

PRINT N'EXPECT R5 733 action 1, diocese D, filters: @SponsorKind 1 -> Alpha, Delta; @IsActive 0 -> Bravo; @Search "ZZIN4C" (code prefix) -> Charlie; @LocatedInParishId of Charlie -> Charlie.';
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @Search = N'Zz IN4', @SponsorKind = 1;
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @Search = N'Zz IN4', @IsActive = 0;
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @Search = N'ZZIN4C';
DECLARE @CharlieParish int = ISNULL(@MissionId, @ParishId);
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @Search = N'Zz IN4', @LocatedInParishId = @CharlieParish;

PRINT N'EXPECT R6 733 action 1, diocese D, sort whitelist: code descending -> Delta, Charlie, Bravo, Alpha; establishedOn ascending -> Delta (1980), Alpha (1990), Bravo (2000), Charlie (2010);'
    + N' status ascending -> Bravo first; an unknown @SortBy "Id; DROP TABLE x" -> by name (Alpha, Bravo, Charlie, Delta), no error.';
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @Search = N'Zz IN4', @SponsorKind = NULL, @SortBy = N'code', @SortDescending = 1, @PageSize = 50;
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @Search = N'Zz IN4', @SortBy = N'establishedOn', @PageSize = 50;
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @Search = N'Zz IN4', @SortBy = N'status', @PageSize = 50;
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @Search = N'Zz IN4', @SortBy = N'Id; DROP TABLE x', @PageSize = 50;

PRINT N'EXPECT R7 733 action 1, diocese D, page 2 of size 2 by name: Charlie, Delta; TotalCount still 4 (5 with Echo in D).';
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @Search = N'Zz IN4', @PageNumber = 2, @PageSize = 2;

PRINT N'EXPECT C1 733 action 1, congregation caller (the presence''s congregation), search "Zz IN4": Echo only (kind 3), TotalCount 1; none of A to D even when @DioceseId D is passed.';
IF @PresenceId IS NOT NULL
    EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @DioceseId = @DioceseId, @CongregationId = @CongregationId, @Search = N'Zz IN4';
PRINT N'EXPECT C2 733 action 1, congregation -1 (no presence): no row, TotalCount 0.';
EXEC dbo.usp_InstitutionReport_Get @ActionId = 1, @CongregationId = -1, @Search = N'Zz IN4';

-- ---------------------------------------------------------------------------------------------------------------
-- 733 action 2: the summary after the fixture
-- ---------------------------------------------------------------------------------------------------------------
PRINT N'EXPECT S1 733 action 2, diocese D, AFTER: B1 + Total 4, Active 3, Closed 1, DioceseOwned 2, ParishOwned 1, IndependentOwned 1 (Echo adds 1 Total / Active / CongregationOwned if in D);'
    + N' Owned / LocatedIn / Supported 0; the types: at most 5 rows plus one "Other" row (InstitutionTypeId NULL) only when there are more than 5 types.';
EXEC dbo.usp_InstitutionReport_Get @ActionId = 2, @DioceseId = @DioceseId;
PRINT N'EXPECT S2 733 action 2, parish caller P, AFTER: B2 + Total 3, Owned 1, LocatedIn 1, Supported 1.';
EXEC dbo.usp_InstitutionReport_Get @ActionId = 2, @DioceseId = @DioceseId, @ParishId = @ParishId;
PRINT N'EXPECT S3 733 action 2, congregation -1: Total 0 and every count 0; no type row.';
EXEC dbo.usp_InstitutionReport_Get @ActionId = 2, @CongregationId = -1;

-- ---------------------------------------------------------------------------------------------------------------
-- 737 ParishAcutis.usp_Institution_Get (every diocese, no portal scope)
-- ---------------------------------------------------------------------------------------------------------------
PRINT N'EXPECT L1 737 action 1, search "Zz IN4": Alpha, Bravo, Charlie, Delta, Echo (if created), by name; never Foxtrot; TotalCount 5 (4). Alpha HeadName "Zz Hana Head",'
    + N' HeadJobRoleName "Zz Principal", StaffCount 3. No e-mail or phone column.';
EXEC ParishAcutis.usp_Institution_Get @ActionId = 1, @Search = N'Zz IN4', @PageSize = 50;
PRINT N'EXPECT L2 737 action 1 filters: @SponsorKind 2 -> Bravo; @IsActive 0 -> Bravo; @DioceseId D -> Alpha to Delta (+ Echo if in D); @Search "  ZZIN4D  " (trimmed) -> Delta.';
EXEC ParishAcutis.usp_Institution_Get @ActionId = 1, @Search = N'Zz IN4', @SponsorKind = 2;
EXEC ParishAcutis.usp_Institution_Get @ActionId = 1, @Search = N'Zz IN4', @IsActive = 0;
EXEC ParishAcutis.usp_Institution_Get @ActionId = 1, @Search = N'Zz IN4', @DioceseId = @DioceseId, @PageSize = 50;
EXEC ParishAcutis.usp_Institution_Get @ActionId = 1, @Search = N'  ZZIN4D  ';
PRINT N'EXPECT L3 737 action 1 sort: code descending -> (Echo,) Delta, Charlie, Bravo, Alpha; unknown @SortBy "1; --" -> by name, no error.';
EXEC ParishAcutis.usp_Institution_Get @ActionId = 1, @Search = N'Zz IN4', @SortBy = N'code', @SortDescending = 1, @PageSize = 50;
EXEC ParishAcutis.usp_Institution_Get @ActionId = 1, @Search = N'Zz IN4', @SortBy = N'1; --', @PageSize = 50;
PRINT N'EXPECT L4 737 action 2 @Id Delta: one row (SupportingParishCount 1, DocumentCount 0, StaffCount 0), second set: parish P (StartedOn 2015-01-01).'
    + N' @Id Alpha: Motto "Zz motto", head Hana, second set empty. @Id Foxtrot (deleted): both sets empty.';
EXEC ParishAcutis.usp_Institution_Get @ActionId = 2, @Id = @Delta;
EXEC ParishAcutis.usp_Institution_Get @ActionId = 2, @Id = @Alpha;
EXEC ParishAcutis.usp_Institution_Get @ActionId = 2, @Id = @Foxtrot;
PRINT N'EXPECT L5 737 action 3: live dioceses, active types, the four owner kinds 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic.';
EXEC ParishAcutis.usp_Institution_Get @ActionId = 3;
PRINT N'EXPECT L6 737 action 4, AFTER: B3 + the differences named in B3; @TopCount 0 -> 5 dioceses at most (default), @TopCount 500 -> 50 at most.';
EXEC ParishAcutis.usp_Institution_Get @ActionId = 4, @TopCount = 0;
EXEC ParishAcutis.usp_Institution_Get @ActionId = 4, @TopCount = 500;

ROLLBACK TRANSACTION;

INSERT INTO @Check SELECT N'rollback: no "Zz IN4" institution is left', CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Institution WHERE Name LIKE N'Zz IN4%') THEN 1 ELSE 0 END;

-- =============================================================================================================
-- Part 2: THROWs (outside any transaction; no row is touched)
-- =============================================================================================================
SET @Err = NULL;
BEGIN TRY EXEC dbo.usp_InstitutionReport_Get @ActionId = 3, @DioceseId = -1; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'733 an unknown ActionId (3) throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC dbo.usp_InstitutionReport_Get @ActionId = 0, @DioceseId = -1; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'735 ActionId 0 throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC ParishAcutis.usp_Institution_Get @ActionId = 5; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'737 an unknown ActionId (5) throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;
SET @Err = NULL;
BEGIN TRY EXEC ParishAcutis.usp_Institution_Get @ActionId = 0; END TRY BEGIN CATCH SET @Err = ERROR_NUMBER(); END CATCH
INSERT INTO @Check SELECT N'737 ActionId 0 throws 50001', CASE WHEN @Err = 50001 THEN 1 ELSE 0 END;

IF @@TRANCOUNT > 0
    ROLLBACK TRANSACTION;

SELECT CASE WHEN Ok = 1 THEN N'PASS  ' WHEN Ok = 0 THEN N'FAIL  ' ELSE N'SKIP  ' END + Name AS Result FROM @Check ORDER BY Seq;
SELECT SUM(CASE WHEN Ok = 1 THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Ok = 0 THEN 1 ELSE 0 END) AS Failed, SUM(CASE WHEN Ok IS NULL THEN 1 ELSE 0 END) AS Skipped,
       COUNT(1) AS Total FROM @Check;
