-- Plan check of dbo.usp_CongregationApproval_Manage (scripts 370, 373), dbo.usp_CongregationPresence_PortalManaged (371) and the portal dashboard v2 (372) at 100,000 approval items:
-- one fictional diocese with 5 men's presences, 2,000 members, 100,000 assignments of kind 5 with an approval status (10,000 Pending, 80,000 Approved, 10,000 Declined) and 200 parish
-- links (100 Pending), plus 100,000 assignments of other kinds without a status (the residences, not in the inbox). Everything is rolled back; no row stays.
-- Read the "logical reads" lines (STATISTICS IO) and the elapsed times (STATISTICS TIME) of each EXEC.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-370-congregation-approval.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @approver int = (SELECT TOP (1) Id FROM dbo.UserDetails WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @d int, @c int;
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC8 Plan Diocese', @country); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC8 Plan Men', 1, 1); SET @c = SCOPE_IDENTITY();

DECLARE @n TABLE (n int PRIMARY KEY);
INSERT INTO @n (n) SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b;

DECLARE @cong TABLE (k int IDENTITY (1, 1), Id int);
INSERT INTO @cong (Id) VALUES (@c);
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) OUTPUT inserted.Id INTO @cong (Id)
SELECT 1, CONCAT(N'ZZ RC8 Plan Men ', n), 1, 1 FROM @n WHERE n <= 4;
DECLARE @pres TABLE (k int IDENTITY (1, 1), Id int);
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) OUTPUT inserted.Id INTO @pres (Id) SELECT @d, Id FROM @cong ORDER BY k;
DECLARE @p1 int = (SELECT Id FROM @pres WHERE k = 1);

DECLARE @par TABLE (k int IDENTITY (1, 1), Id int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
OUTPUT inserted.Id INTO @par (Id)
SELECT @d, CONCAT(N'ZZ8P', n), CONCAT(N'ZZ RC8 Plan Parish ', n), N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Town', N'00001', @country, N'0000000000' FROM @n WHERE n <= 40;

DECLARE @rp TABLE (k int IDENTITY (1, 1), Id int);
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
OUTPUT inserted.Id INTO @rp (Id)
SELECT 8, @d, CONCAT(N'Plan', n), CONCAT(N'Zzplan ', n), '1970-01-01', @desig, N'0000000000', CONCAT(N'zz.rc8.plan', n, N'@example.org'), N'Line', N'Town', N'00001', @country
FROM @n WHERE n <= 2000;

DECLARE @mem TABLE (k int IDENTITY (1, 1), Id int);
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) OUTPUT inserted.Id INTO @mem (Id)
SELECT (SELECT Id FROM @pres WHERE k = 1 + r.k % 5), r.Id FROM @rp AS r ORDER BY r.k;

INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, PlaceName, RoleId, StartDate, ApprovalStatus)
SELECT m.Id, 5, CONCAT(N'Office ', x.n % 500), 13, DATEADD(DAY, -(x.n % 3000), '2026-11-01'), CASE WHEN x.n % 10 = 0 THEN 1 WHEN x.n % 10 = 1 THEN 3 ELSE 2 END
FROM @n AS x INNER JOIN @mem AS m ON m.k = 1 + x.n % 2000;

INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, PlaceName, PlaceCity, RoleId, StartDate)
SELECT m.Id, 6, CONCAT(N'External ', x.n % 500), N'City', 13, DATEADD(DAY, -(x.n % 3000), '2026-11-01')
FROM @n AS x INNER JOIN @mem AS m ON m.k = 1 + x.n % 2000;

INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn, EndedOn, ApprovalStatus)
SELECT pr.Id, pa.Id, 1, '2020-01-01', CASE WHEN pa.k % 2 = 0 THEN '2021-01-01' END, CASE WHEN pa.k % 2 = 1 THEN 1 ELSE 2 END
FROM @pres AS pr CROSS JOIN @par AS pa;

DECLARE @pendingA int = (SELECT TOP (1) a.Id FROM dbo.CongregationAssignment AS a INNER JOIN @mem AS m ON m.Id = a.MemberId WHERE a.ApprovalStatus = 1 ORDER BY a.Id DESC);
UPDATE STATISTICS dbo.CongregationAssignment;
UPDATE STATISTICS dbo.CongregationParish;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
PRINT '=== 1 list, default (pending first), page 1 of 10';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1;
PRINT '=== 1 list, status Pending, page 1 of 10';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @ApprovalStatus = 1;
PRINT '=== 1 list, one presence (Approvals tab), status Pending';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p1, @ApprovalStatus = 1;
PRINT '=== 1 list, search Zzplan 1, sort place';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @Search = N'Zzplan 1', @SortBy = N'place';
PRINT '=== 2 get';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @ItemKind = 1, @Id = @pendingA;
PRINT '=== 3 approve';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @ItemKind = 1, @Id = @pendingA, @UpdatedBy = @approver;
PRINT '=== 5 pending counts';
EXEC dbo.usp_CongregationApproval_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1;
PRINT '=== read-only switch, by assignment';
EXEC dbo.usp_CongregationPresence_PortalManaged @DioceseId = @d, @CongregationType = 1, @ItemKind = 4, @Id = @pendingA;
PRINT '=== portal dashboard (PendingApprovalCount)';
EXEC dbo.usp_CongregationPortal_Manage @ActionId = 1, @CongregationId = @c;
SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC8%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC8%') AS LeftoverDioceses;
GO
