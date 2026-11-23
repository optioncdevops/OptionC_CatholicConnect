-- Database test of script 146 (Diocese.usp_ParishNotification_Manage, actions 1 to 5): every action and every result code in ONE transaction that is rolled back at the end, with
-- fictional data (a temporary diocese and a second one to prove the scope, two vicariates, parishes, parish users of every kind). Nothing is left behind. The THROW cases
-- (unknown action, unknown scope, @ParishIds not a JSON array) run after the rollback because a THROW dooms an open transaction.
-- The row-returning actions (3 list, 4 get, 5 options) have two result sets of different shapes, so they are printed for inspection; their counts are checked here.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-146-parish-notification.sql      (prints Seq, CaseName, Expected, Actual, Pass; then the summary)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(160), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
CREATE TABLE #x (Result int);
GO

DECLARE @d int, @d2 int, @v1 int, @vX int, @p1 int, @p2 int, @p3 int, @pDel int, @pX int, @uD int, @uA int, @uP int, @uS int, @uS2 int, @uM int, @uIn int, @uNo int, @uDel int, @uX int,
        @id int, @r int, @t nvarchar(200), @json nvarchar(max), @before int;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Notify Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Notify Other Diocese'); SET @d2 = SCOPE_IDENTITY();
INSERT INTO dbo.Vicariate (DioceseId, Code, Name, StartedOn, EstablishedOn, Mobile) VALUES (@d, N'ZV1', N'ZZ Vicariate One', '2000-01-01', '2000-01-01', N'1'); SET @v1 = SCOPE_IDENTITY();
INSERT INTO dbo.Vicariate (DioceseId, Code, Name, StartedOn, EstablishedOn, Mobile) VALUES (@d2, N'ZVX', N'ZZ Vicariate Other', '2000-01-01', '2000-01-01', N'1'); SET @vX = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, VicariateId, IsMemberRegistrationEnabled)
VALUES (@d, N'ZP1', N'ZZ Parish A', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', @v1, 0); SET @p1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, VicariateId, IsMemberRegistrationEnabled)
VALUES (@d, N'ZP2', N'ZZ Parish B', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', @v1, 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZP3', N'ZZ Parish C', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p3 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsDeleted, IsMemberRegistrationEnabled)
VALUES (@d, N'ZPD', N'ZZ Parish Deleted', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 1, 0); SET @pDel = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, VicariateId, IsMemberRegistrationEnabled)
VALUES (@d2, N'ZPX', N'ZZ Parish Other', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', @vX, 0); SET @pX = SCOPE_IDENTITY();

INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, N'sender@zzn.local', 0x01, N'Diocese', N'Sender', 1); SET @uD = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasParishPortalAccess) VALUES (@d, @p1, N'admin@zzn.local', 0x01, N'Admin', N'A', 1, 1); SET @uA = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasParishPortalAccess) VALUES (@d, @p2, N'pastor@zzn.local', 0x01, N'Pastor', N'B', 6, 1); SET @uP = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasParishPortalAccess) VALUES (@d, @p1, N'staff@zzn.local', 0x01, N'Staff', N'A', 7, 1); SET @uS = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasParishPortalAccess) VALUES (@d, @p3, N'staffrole@zzn.local', 0x01, N'Member', N'Staffrole', 10, 1); SET @uS2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserRole (UserId, RoleId) VALUES (@uS2, 7);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasParishPortalAccess) VALUES (@d, @p3, N'both@zzn.local', 0x01, N'Staff', N'Pastorrole', 7, 1); SET @uM = SCOPE_IDENTITY();
INSERT INTO dbo.UserRole (UserId, RoleId) VALUES (@uM, 6);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasParishPortalAccess, IsActive) VALUES (@d, @p1, N'inactive@zzn.local', 0x01, N'Inactive', N'Pastor', 6, 1, 0); SET @uIn = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasParishPortalAccess) VALUES (@d, @p2, N'noaccess@zzn.local', 0x01, N'NoAccess', N'Pastor', 6, 0); SET @uNo = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasParishPortalAccess, IsDeleted) VALUES (@d, @p1, N'deleted@zzn.local', 0x01, N'Deleted', N'Pastor', 6, 1, 1); SET @uDel = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasParishPortalAccess) VALUES (@d2, @pX, N'other@zzn.local', 0x01, N'Other', N'Pastor', 6, 1); SET @uX = SCOPE_IDENTITY();

-- ===== 1 insert and deliver =====
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'  Scope One Admins  ', @Content = N'Plain text.', @ToAdministrators = 1, @ToStaff = 0, @Scope = 1, @CreatedBy = @uD;
SELECT @id = Result FROM #x; SET @t = CASE WHEN @id > 0 THEN N'>0' ELSE CAST(@id AS nvarchar(20)) END; INSERT #r (CaseName, Expected, Actual) VALUES (N'1 scope 1 administrators: new id', N'>0', @t);
SET @t = (SELECT STRING_AGG(CAST(ToUserId AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY ToUserId) FROM Parish.Notification WHERE DioceseNotificationId = @id);
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 scope 1 administrators: Admin, Pastor, UserRole Pastor (not inactive, no access, deleted, other diocese, staff)', CONCAT(@uA, N',', @uP, N',', @uM), @t);
SET @t = (SELECT CONCAT(Title, N'|', Scope, N'|', ISNULL(CAST(VicariateId AS nvarchar(20)), N'null'), N'|', RecipientCount, N'|', CreatedBy, N'|', ISNULL(CONVERT(nvarchar(30), CancelledAt), N'null')) FROM Diocese.ParishNotification WHERE Id = @id);
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 header: title trimmed, scope, no vicariate, count, CreatedBy, live', CONCAT(N'Scope One Admins|1|null|3|', @uD, N'|null'), @t);
SET @t = CAST((SELECT COUNT(1) FROM Diocese.ParishNotificationParish WHERE ParishNotificationId = @id) AS nvarchar(20));
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 scope 1 targets: the 3 live parishes of the diocese', N'3', @t);
SET @t = (SELECT CONCAT(ParishId, N'|', FromUserId, N'|', Title, N'|', Content, N'|', ISNULL(LinkPath, N'null'), N'|', IsDeleted, N'|', ISNULL(CONVERT(nvarchar(30), ReadAt), N'null')) FROM Parish.Notification WHERE DioceseNotificationId = @id AND ToUserId = @uP);
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 bell row: the user''s parish, sender, title, content, no link, live, unread', CONCAT(@p2, N'|', @uD, N'|Scope One Admins|Plain text.|null|0|null'), @t);

DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'Scope One Staff', @Content = N'S', @ToAdministrators = 0, @ToStaff = 1, @Scope = 1, @CreatedBy = @uD;
SELECT @id = Result FROM #x;
SET @t = (SELECT STRING_AGG(CAST(ToUserId AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY ToUserId) FROM Parish.Notification WHERE DioceseNotificationId = @id);
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 scope 1 staff: primary Staff and UserRole Staff', CONCAT(@uS, N',', @uS2, N',', @uM), @t);

DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'Scope One Both', @Content = N'B', @ToAdministrators = 1, @ToStaff = 1, @Scope = 1, @CreatedBy = @uD;
SELECT @id = Result FROM #x;
SET @t = CONCAT((SELECT COUNT(1) FROM Parish.Notification WHERE DioceseNotificationId = @id), N'|', (SELECT COUNT(1) FROM Parish.Notification WHERE DioceseNotificationId = @id AND ToUserId = @uM), N'|', (SELECT RecipientCount FROM Diocese.ParishNotification WHERE Id = @id));
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 both groups: 5 users, the user in both groups once, RecipientCount 5', N'5|1|5', @t);

DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'Vicariate', @Content = N'V', @ToAdministrators = 1, @ToStaff = 1, @Scope = 2, @VicariateId = @v1, @ParishIds = N'[999999]', @CreatedBy = @uD;
SELECT @id = Result FROM #x;
SET @t = CONCAT((SELECT STRING_AGG(CAST(ToUserId AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY ToUserId) FROM Parish.Notification WHERE DioceseNotificationId = @id), N'|',
                (SELECT COUNT(1) FROM Diocese.ParishNotificationParish WHERE ParishNotificationId = @id), N'|', (SELECT VicariateId FROM Diocese.ParishNotification WHERE Id = @id));
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 scope 2: the users of the 2 parishes of the vicariate, VicariateId kept, ParishIds ignored', CONCAT(@uA, N',', @uP, N',', @uS, N'|2|', @v1), @t);

DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'X', @Content = N'X', @ToAdministrators = 1, @ToStaff = 1, @Scope = 2, @VicariateId = @vX, @CreatedBy = @uD;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'1 scope 2: vicariate of another diocese -> -2', N'-2', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'X', @Content = N'X', @ToAdministrators = 1, @ToStaff = 1, @Scope = 2, @VicariateId = NULL, @CreatedBy = @uD;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'1 scope 2: no vicariate -> -2', N'-2', @r);

SET @json = CONCAT(N'[', @p3, N',', @p3, N']');
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'Chosen', @Content = N'C', @ToAdministrators = 0, @ToStaff = 1, @Scope = 3, @VicariateId = @v1, @ParishIds = @json, @CreatedBy = @uD;
SELECT @id = Result FROM #x;
SET @t = CONCAT((SELECT STRING_AGG(CAST(ToUserId AS nvarchar(20)), N',') WITHIN GROUP (ORDER BY ToUserId) FROM Parish.Notification WHERE DioceseNotificationId = @id), N'|',
                (SELECT COUNT(1) FROM Diocese.ParishNotificationParish WHERE ParishNotificationId = @id), N'|', ISNULL(CAST((SELECT VicariateId FROM Diocese.ParishNotification WHERE Id = @id) AS nvarchar(20)), N'null'));
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 scope 3: staff of the chosen parish, duplicate id once, VicariateId not kept', CONCAT(@uS2, N',', @uM, N'|1|null'), @t);

SET @before = (SELECT COUNT(1) FROM Diocese.ParishNotification WHERE DioceseId = @d) + (SELECT COUNT(1) FROM Parish.Notification WHERE ParishId IN (@p1, @p2, @p3));
SET @json = CONCAT(N'[', @p1, N',', @pX, N']');
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'X', @Content = N'X', @ToAdministrators = 1, @ToStaff = 1, @Scope = 3, @ParishIds = @json, @CreatedBy = @uD;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'1 scope 3: a parish of another diocese -> -3', N'-3', @r);
SET @json = CONCAT(N'[', @pDel, N']');
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'X', @Content = N'X', @ToAdministrators = 1, @ToStaff = 1, @Scope = 3, @ParishIds = @json, @CreatedBy = @uD;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'1 scope 3: a deleted parish -> -3', N'-3', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'X', @Content = N'X', @ToAdministrators = 1, @ToStaff = 1, @Scope = 3, @ParishIds = N'["abc"]', @CreatedBy = @uD;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'1 scope 3: an element that is not a number -> -3', N'-3', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'X', @Content = N'X', @ToAdministrators = 1, @ToStaff = 1, @Scope = 3, @ParishIds = N'[]', @CreatedBy = @uD;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'1 scope 3: an empty array -> -3', N'-3', @r);
SET @json = CONCAT(N'[', @p2, N']');
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'X', @Content = N'X', @ToAdministrators = 0, @ToStaff = 1, @Scope = 3, @ParishIds = @json, @CreatedBy = @uD;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'1 scope 3: no staff user in the parish -> -4', N'-4', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d, @Title = N'X', @Content = N'X', @ToAdministrators = 0, @ToStaff = 0, @Scope = 1, @CreatedBy = @uD;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'1 neither group -> -4', N'-4', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = @d2, @Title = N'X', @Content = N'X', @ToAdministrators = 0, @ToStaff = 1, @Scope = 1, @CreatedBy = @uD;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'1 other diocese, no staff there -> -4', N'-4', @r);
SET @t = CAST((SELECT COUNT(1) FROM Diocese.ParishNotification WHERE DioceseId = @d) + (SELECT COUNT(1) FROM Parish.Notification WHERE ParishId IN (@p1, @p2, @p3)) - @before AS nvarchar(20));
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 nothing written for -2, -3, -4', N'0', @t);

-- ===== 2 cancel =====
SET @id = (SELECT Id FROM Diocese.ParishNotification WHERE DioceseId = @d AND Title = N'Scope One Both');
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 2, @DioceseId = @d2, @Id = @id, @UpdatedBy = @uD;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'2 cancel from another diocese -> 0', N'0', @r);
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 2, @DioceseId = @d, @Id = -1, @UpdatedBy = @uD;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'2 cancel an unknown id -> 0', N'0', @r);
UPDATE Parish.Notification SET IsDeleted = 1 WHERE DioceseNotificationId = @id AND ToUserId = @uA;   -- the user had already deleted it from the bell
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 2, @DioceseId = @d, @Id = @id, @UpdatedBy = @uP;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'2 cancel -> 1', N'1', @r);
SET @t = CONCAT((SELECT COUNT(1) FROM Parish.Notification WHERE DioceseNotificationId = @id AND IsDeleted = 0), N'|', (SELECT COUNT(1) FROM Parish.Notification WHERE DioceseNotificationId = @id AND IsDeleted = 1), N'|',
                (SELECT CONCAT(CASE WHEN CancelledAt IS NULL THEN N'live' ELSE N'cancelled' END, N'|', UpdatedBy, N'|', CASE WHEN UpdatedAt IS NULL THEN N'null' ELSE N'set' END, N'|', IsDeleted, N'|', CreatedBy) FROM Diocese.ParishNotification WHERE Id = @id));
INSERT #r (CaseName, Expected, Actual) VALUES (N'2 cancel: bell rows soft-deleted, header cancelled, UpdatedBy/At set, header kept, CreatedBy kept', CONCAT(N'0|5|cancelled|', @uP, N'|set|0|', @uD), @t);
SET @t = CAST((SELECT COUNT(1) FROM Parish.Notification WHERE DioceseNotificationId <> @id AND DioceseNotificationId IN (SELECT Id FROM Diocese.ParishNotification WHERE DioceseId = @d) AND IsDeleted = 0) AS nvarchar(20));
INSERT #r (CaseName, Expected, Actual) VALUES (N'2 cancel leaves the other notifications alone (3 + 3 + 3 + 2)', N'11', @t);
DELETE #x; INSERT #x EXEC Diocese.usp_ParishNotification_Manage @ActionId = 2, @DioceseId = @d, @Id = @id, @UpdatedBy = @uD;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES (N'2 cancel again -> -5', N'-5', @r);

-- ===== 3 list, 4 get, 5 options: printed for inspection =====
PRINT N'--- 3 list, default sort (newest first): 5 rows, TotalCount 5';
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 3, @DioceseId = @d, @PageNumber = 1, @PageSize = 10;
PRINT N'--- 3 list, search "Scope" sorted by title ascending, page size 2: Scope One Admins, Scope One Both; TotalCount 3';
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 3, @DioceseId = @d, @PageNumber = 1, @PageSize = 2, @Search = N'Scope', @SortBy = N'title', @SortDescending = 0;
PRINT N'--- 3 list, other diocese: no rows, TotalCount 0';
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 3, @DioceseId = @d2;
SET @id = (SELECT Id FROM Diocese.ParishNotification WHERE DioceseId = @d AND Title = N'Vicariate');
PRINT N'--- 4 get the vicariate one: the row with VicariateName and Content, then ZZ Parish A, ZZ Parish B';
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 4, @DioceseId = @d, @Id = @id;
PRINT N'--- 4 get from another diocese: two empty result sets';
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 4, @DioceseId = @d2, @Id = @id;
PRINT N'--- 5 options: ZZ Vicariate One; ZZ Parish A, B (vicariate), C (none); the deleted parish is not listed';
EXEC Diocese.usp_ParishNotification_Manage @ActionId = 5, @DioceseId = @d;

SELECT Seq, CaseName, Expected, Actual, Pass FROM #r ORDER BY Seq;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed FROM #r;
GO

ROLLBACK TRANSACTION;
GO

-- THROW cases (after the rollback).
BEGIN TRY EXEC Diocese.usp_ParishNotification_Manage @ActionId = 6, @DioceseId = 1; PRINT N'FAIL unknown ActionId did not throw'; END TRY
BEGIN CATCH PRINT CONCAT(N'unknown ActionId -> ', ERROR_NUMBER(), CASE WHEN ERROR_NUMBER() = 50001 THEN N' Pass' ELSE N' FAIL' END); END CATCH
BEGIN TRY EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = 1, @Title = N'X', @Content = N'X', @ToAdministrators = 1, @Scope = 4; PRINT N'FAIL unknown scope did not throw'; END TRY
BEGIN CATCH PRINT CONCAT(N'unknown Scope -> ', ERROR_NUMBER(), CASE WHEN ERROR_NUMBER() = 50002 THEN N' Pass' ELSE N' FAIL' END); END CATCH
BEGIN TRY EXEC Diocese.usp_ParishNotification_Manage @ActionId = 1, @DioceseId = 1, @Title = N'X', @Content = N'X', @ToAdministrators = 1, @Scope = 3, @ParishIds = N'{"a":1}'; PRINT N'FAIL bad JSON did not throw'; END TRY
BEGIN CATCH PRINT CONCAT(N'ParishIds not an array -> ', ERROR_NUMBER(), CASE WHEN ERROR_NUMBER() = 50003 THEN N' Pass' ELSE N' FAIL' END); END CATCH
SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ Notify%') AS LeftDioceses, (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%@zzn.local') AS LeftUsers;
GO
