-- Plan check of script 855 (phase 16 step E) on fictional data inserted inside ONE transaction that is rolled back at the end: parish P with 10,000 families,
-- parish Q, 2,000 other main parishes (the destination picker) and 100,000 transfer requests (half sent by P, half received by P from Q once approved; at most
-- one active request per family), with 300,000 history rows. Recorded: Parish.usp_FamilyTransferRequest_Manage 5 (the staff list: Outgoing and Incoming,
-- default sort, a search and a sort on the family name), 11 (the destinations, first page and a search) and 12 (one family's history). Every call is run
-- twice: the first compiles, the second is the steady state that is recorded (ms of one call, logical reads from STATISTICS IO).
-- Run on the development database after script 855 (connection values only from the Parish API configuration, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-855-family-transfer.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @d int, @p int, @q int, @staff int, @firstFamily int, @t0 datetime2, @ms int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Transfer Plan Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZFTPLAN', N'ZZ Transfer Plan Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZFTPLANQ', N'ZZ Transfer Plan Other', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @q = SCOPE_IDENTITY();
;WITH k AS (SELECT TOP (2000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
SELECT @d, CONCAT(N'ZFTPL', i), CONCAT(N'ZZ Plan Parish ', i), N'St', '2000-01-01', '2000-01-01', N'1 Road', CONCAT(N'City', i % 97), N'1', 1, N'1', 0 FROM k;
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.ftplan.staff@plan.local', 0x01, N'Plan', N'Staff', 1); SET @staff = SCOPE_IDENTITY();

;WITH k AS (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId)
SELECT @p, CONCAT(N'ZFTP', i), CONCAT(N'PlanFamily', i), N'1', CONCAT(N'zz.ftplan.f', i, N'@plan.local'), N'1', N'T', N'1', 1 FROM k;
SET @firstFamily = (SELECT MIN(Id) FROM Parish.Family WHERE ParishId = @p);

-- 100,000 requests: i odd sent by P to Q, i even sent by Q to P; the last 10,000 are active (one per family: 1 Pending Source or 2 Pending Destination), the rest closed.
;WITH k AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.FamilyTransferRequest (Code, FamilyId, FromParishId, ToParishId, Reason, Status, RequestedBy, RequestedAt, SourceDecidedAt)
SELECT CONCAT(N'FT', i), @firstFamily + (i % 10000), CASE WHEN i % 2 = 1 THEN @p ELSE @q END, CASE WHEN i % 2 = 1 THEN @q ELSE @p END, N'Plan reason',
       CASE WHEN i > 90000 THEN 1 + (i % 2) ELSE 4 + (i % 3) END, @staff, DATEADD(MINUTE, i, '2020-01-01'), DATEADD(MINUTE, i + 5, '2020-01-01') FROM k;
INSERT INTO Parish.FamilyTransferRequestHistory (RequestId, Action, Note, ByUserId)
SELECT r.Id, a.Action, NULL, @staff FROM Parish.FamilyTransferRequest AS r CROSS JOIN (VALUES (1), (3), (5)) AS a (Action) WHERE r.Code LIKE N'FT%' AND r.FromParishId IN (@p, @q);

SET STATISTICS IO ON;
PRINT N'--- 5 Outgoing, default sort';
EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 1, @PageNumber = 1, @PageSize = 20;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 1, @PageNumber = 1, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'outgoing: ', @ms, N' ms');

PRINT N'--- 5 Incoming, status 2';
EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 2, @Status = 2, @PageNumber = 1, @PageSize = 20;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 2, @Status = 2, @PageNumber = 1, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'incoming: ', @ms, N' ms');

PRINT N'--- 5 Outgoing, search and sort on the family name, page 50';
EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 1, @Search = N'Family12', @SortBy = N'familyName', @PageNumber = 50, @PageSize = 20;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 1, @Search = N'Family12', @SortBy = N'familyName', @PageNumber = 50, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'outgoing search: ', @ms, N' ms');

PRINT N'--- 11 destinations, first page and a search';
EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 11, @ParishId = @p, @UserId = @staff, @RoleId = 1, @PageNumber = 1, @PageSize = 20;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 11, @ParishId = @p, @UserId = @staff, @RoleId = 1, @PageNumber = 1, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'destinations: ', @ms, N' ms');
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 11, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Search = N'City42', @PageNumber = 1, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'destinations search: ', @ms, N' ms');

PRINT N'--- 12 family history';
EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 12, @ParishId = @p, @UserId = @staff, @RoleId = 1, @FamilyId = @firstFamily;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyTransferRequest_Manage @ActionId = 12, @ParishId = @p, @UserId = @staff, @RoleId = 1, @FamilyId = @firstFamily;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'family history: ', @ms, N' ms');
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
SELECT CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Code LIKE N'ZFTPL%') THEN 'Rolled back' ELSE 'ROWS LEFT' END AS Cleanup;
