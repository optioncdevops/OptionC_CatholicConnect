-- Plan check of scripts 090 to 093 (backend rule 0.28: every list is fast by design). One diocese; ONE council with 100,000 activities and 100,000 meetings; ONE program with
-- 100,000 activities; 100,000 programs; a person who belongs to 50 ministries of that diocese (plus 20,000 other ministries). Everything is inserted inside a transaction that is rolled
-- back at the end, so nothing is left behind. STATISTICS IO / TIME are on: read the "logical reads" and "elapsed time" lines under each PRINT.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-plan-090-activity.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @d int, @u int, @m int, @p int, @i int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Plan Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'plan@zzp.local', 0x01, N'Plan', N'Person', 6, 1); SET @u = SCOPE_IDENTITY();
INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive) VALUES (@d, 2, N'ZZ Plan Council', '2000-01-01', 1); SET @m = SCOPE_IDENTITY();
INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status) VALUES (@m, @u, 1, '2000-01-01', 1);
INSERT INTO Diocese.Program (DioceseId, Name, EstablishedOn, Status) VALUES (@d, N'ZZ Plan Program', '2000-01-01', 1); SET @p = SCOPE_IDENTITY();

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Diocese.Activity (DioceseId, MinistryId, Title, StartsAt, Status)
SELECT @d, @m, CONCAT(N'Activity ', n.i), DATEADD(MINUTE, n.i * 7, '2005-01-01'), (n.i % 6) + 1 FROM n;

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Diocese.Activity (DioceseId, ProgramId, Title, StartsAt, Status)
SELECT @d, @p, CONCAT(N'Program Activity ', n.i), DATEADD(MINUTE, n.i * 7, '2005-01-01'), (n.i % 6) + 1 FROM n;

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Diocese.MinutesOfMeeting (DioceseId, MinistryId, Name, Attendees, StartsAt, EndsAt)
SELECT @d, @m, CONCAT(N'Meeting ', n.i), 5, DATEADD(MINUTE, n.i * 7, '2005-01-01'), DATEADD(MINUTE, n.i * 7 + 60, '2005-01-01') FROM n;

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Diocese.Program (DioceseId, Name, EstablishedOn, Status)
SELECT @d, CONCAT(N'Bulk Program ', n.i), '2001-01-01', (n.i % 3) + 1 FROM n;

;WITH n AS (SELECT TOP (20000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive)
SELECT @d, (n.i % 4) + 1, CONCAT(N'Bulk Ministry ', n.i), '2000-01-01', 1 FROM n;

INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status)
SELECT TOP (50) g.Id, @u, 8, '2000-01-01', 1 FROM Diocese.Ministry AS g WHERE g.DioceseId = @d AND g.Name LIKE N'Bulk Ministry %' ORDER BY g.Id;

UPDATE STATISTICS Diocese.Activity; UPDATE STATISTICS Diocese.MinutesOfMeeting; UPDATE STATISTICS Diocese.Program; UPDATE STATISTICS Diocese.Ministry; UPDATE STATISTICS Diocese.MinistryMember;

SET STATISTICS IO ON; SET STATISTICS TIME ON;
PRINT '--- activities of the council: page 1, latest first (default)';
EXEC Diocese.usp_Activity_Manage @ActionId = 5, @DioceseId = @d, @OwnerKind = 2, @OwnerId = @m, @PageNumber = 1, @PageSize = 10;
PRINT '--- activities of the council: page 5,000, latest first';
EXEC Diocese.usp_Activity_Manage @ActionId = 5, @DioceseId = @d, @OwnerKind = 2, @OwnerId = @m, @PageNumber = 5000, @PageSize = 10;
PRINT '--- activities of the council: sort by title descending, page 1';
EXEC Diocese.usp_Activity_Manage @ActionId = 5, @DioceseId = @d, @OwnerKind = 2, @OwnerId = @m, @SortBy = N'title', @SortDescending = 1;
PRINT '--- activities of the council: sort by status, page 1';
EXEC Diocese.usp_Activity_Manage @ActionId = 5, @DioceseId = @d, @OwnerKind = 2, @OwnerId = @m, @SortBy = N'status';
PRINT '--- activities of the council: prefix search';
EXEC Diocese.usp_Activity_Manage @ActionId = 5, @DioceseId = @d, @OwnerKind = 2, @OwnerId = @m, @Search = N'Activity 9999';
PRINT '--- activities of the program: page 1';
EXEC Diocese.usp_Activity_Manage @ActionId = 5, @DioceseId = @d, @OwnerKind = 6, @OwnerId = @p;
PRINT '--- activity options (the council members)';
EXEC Diocese.usp_Activity_Manage @ActionId = 6, @DioceseId = @d, @OwnerKind = 2, @OwnerId = @m, @PageSize = 20;
PRINT '--- meetings of the council: page 1, latest first';
EXEC Diocese.usp_Meeting_Manage @ActionId = 5, @DioceseId = @d, @OwnerKind = 2, @OwnerId = @m;
PRINT '--- meetings of the council: page 5,000 by name';
EXEC Diocese.usp_Meeting_Manage @ActionId = 5, @DioceseId = @d, @OwnerKind = 2, @OwnerId = @m, @PageNumber = 5000, @SortBy = N'name';
PRINT '--- meetings of the council: prefix search';
EXEC Diocese.usp_Meeting_Manage @ActionId = 5, @DioceseId = @d, @OwnerKind = 2, @OwnerId = @m, @Search = N'Meeting 9999';
PRINT '--- programs: page 1 by name';
EXEC Diocese.usp_Program_Manage @ActionId = 5, @DioceseId = @d;
PRINT '--- programs: page 5,000 by status descending';
EXEC Diocese.usp_Program_Manage @ActionId = 5, @DioceseId = @d, @PageNumber = 5000, @SortBy = N'status', @SortDescending = 1;
PRINT '--- programs: prefix search';
EXEC Diocese.usp_Program_Manage @ActionId = 5, @DioceseId = @d, @Search = N'Bulk Program 9999';
PRINT '--- groups of a person in 51 of 20,000 ministries: page 1 (counts and CanEdit)';
EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 1, @DioceseId = @d, @CallerId = @u, @PageSize = 10;
PRINT '--- group header';
EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 2, @DioceseId = @d, @CallerId = @u, @MinistryId = @m;
PRINT '--- group activities page 1';
EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 4, @DioceseId = @d, @CallerId = @u, @MinistryId = @m;
PRINT '--- group minutes page 1';
EXEC Diocese.usp_MinistryGroup_Manage @ActionId = 5, @DioceseId = @d, @CallerId = @u, @MinistryId = @m;
PRINT '--- ministry delete guard (refused with -11)';
EXEC Diocese.usp_Ministry_Manage @ActionId = 3, @DioceseId = @d, @Kind = 2, @Id = @m;
PRINT '--- program delete guard (refused with -4)';
EXEC Diocese.usp_Program_Manage @ActionId = 3, @DioceseId = @d, @Id = @p;
SET STATISTICS IO OFF; SET STATISTICS TIME OFF;

ROLLBACK TRANSACTION;
SELECT COUNT(1) AS LeftOverDioceses FROM dbo.Diocese WHERE Name = N'ZZ Plan Diocese';
SELECT COUNT(1) AS LeftOverActivities FROM Diocese.Activity WHERE Title LIKE N'%Activity %' AND CreatedBy IS NULL AND DioceseId NOT IN (SELECT Id FROM dbo.Diocese);
