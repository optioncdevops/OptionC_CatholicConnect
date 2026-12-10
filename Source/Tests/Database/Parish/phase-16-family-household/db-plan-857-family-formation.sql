-- Plan check of script 857 (phase 16 step F) on fictional data inserted inside ONE transaction that is rolled back at the end: parish P with 10,000 families and
-- 20,000 adult members, parish Q, 2,000 other main parishes and 50,000 formation requests (40,000 requested by P with a partner in P or Q, 10,000 requested by
-- Q with the destination P), each with its two member rows and two history rows; at most one active request per member. Recorded: Parish.usp_FamilyFormation_Manage
-- 5 (awaiting P, every request of P, a search and the family-name sort on page 50, the History tab), 3 (the candidates with a search), 9 (the parishes) and
-- 11 (one family's formations). Every call is run twice: the first compiles, the second is the steady state that is recorded (ms of one call, logical reads
-- from STATISTICS IO).
-- Run on the development database after script 857 (connection values only from the Parish API configuration, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-857-family-formation.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @d int, @p int, @q int, @staff int, @firstFamily int, @firstMember int, @t0 datetime2, @ms int;
DECLARE @Adult date = DATEADD(YEAR, -30, CAST(SYSUTCDATETIME() AS date));
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Formation Plan Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZFFPLAN', N'ZZ Formation Plan Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZFFPLANQ', N'ZZ Formation Plan Other', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @q = SCOPE_IDENTITY();
;WITH k AS (SELECT TOP (2000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
SELECT @d, CONCAT(N'ZFFPL', i), CONCAT(N'ZZ Plan Parish ', i), N'St', '2000-01-01', '2000-01-01', N'1 Road', CONCAT(N'City', i % 97), N'1', 1, N'1', 0 FROM k;
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.ffplan.staff@plan.local', 0x01, N'Plan', N'Staff', 1); SET @staff = SCOPE_IDENTITY();

;WITH k AS (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId)
SELECT @p, CONCAT(N'ZFFP', i), CONCAT(N'PlanFamily', i), N'1', CONCAT(N'zz.ffplan.f', i, N'@plan.local'), N'1', N'T', N'1', 1 FROM k;
SET @firstFamily = (SELECT MIN(Id) FROM Parish.Family WHERE ParishId = @p);
;WITH k AS (SELECT TOP (20000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
SELECT @p, @firstFamily + (i % 10000), CONCAT(N'ZFFM', i), CONCAT(N'First', i % 5000), CONCAT(N'Last', i % 9973), @Adult, i % 2, 1, 1, N'5550000', 1 FROM k;
SET @firstMember = (SELECT MIN(Id) FROM Parish.Member WHERE ParishId = @p);

-- 50,000 closed requests (3 Rejected, 4 Canceled, 5 Completed) and, for the awaiting list, 2,000 open ones with distinct members.
;WITH k AS (SELECT TOP (50000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.FamilyFormationRequest (Code, RequestingParishId, PartnerParishId, DestinationParishId, FamilyName, HomePhone, Email, AddressLine1, City, ZipCode, CountryId,
                                           HeadMemberId, Status, RequestedBy, RequestedAt)
SELECT CONCAT(N'FF', i), CASE WHEN i % 5 = 0 THEN @q ELSE @p END, CASE WHEN i % 5 = 0 THEN @p WHEN i % 2 = 0 THEN @q ELSE @p END, @p, CONCAT(N'Formed', i), N'1', N'zz@plan.local', N'1', N'T', N'1', 1,
       @firstMember + (i % 20000), CASE WHEN i > 48000 THEN 1 + (i % 2) ELSE 3 + (i % 3) END, @staff, DATEADD(MINUTE, i, '2020-01-01')
FROM k;
-- PartnerParishId must be the second member's parish and the destination one of the two; the rows above keep both checks.
INSERT INTO Parish.FamilyFormationMember (RequestId, Seq, MemberId, PreviousFamilyId, PreviousParishId, RelationshipTypeId)
SELECT r.Id, s.Seq, m.Id, m.FamilyId, @p, 12
FROM Parish.FamilyFormationRequest AS r
     CROSS JOIN (VALUES (1), (2)) AS s (Seq)
     CROSS APPLY (SELECT TOP (1) mm.Id, mm.FamilyId FROM Parish.Member AS mm
                  WHERE mm.Id = @firstMember + ((r.Id * 2 + s.Seq) % 20000)) AS m
WHERE r.RequestingParishId IN (@p, @q) AND r.Code LIKE N'FF%' AND r.DestinationParishId = @p;
INSERT INTO Parish.FamilyFormationHistory (RequestId, Action, ByUserId)
SELECT r.Id, a.Action, @staff FROM Parish.FamilyFormationRequest AS r CROSS JOIN (VALUES (1), (5)) AS a (Action) WHERE r.DestinationParishId = @p;

SET STATISTICS IO ON;
PRINT N'--- 5 awaiting P';
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 1, @PageNumber = 1, @PageSize = 20;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 1, @PageNumber = 1, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'awaiting: ', @ms, N' ms');

PRINT N'--- 5 every request of P';
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 2, @PageNumber = 1, @PageSize = 20;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 2, @PageNumber = 1, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'all: ', @ms, N' ms');

PRINT N'--- 5 search and the family-name sort, page 50';
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 2, @Search = N'Formed1', @SortBy = N'familyName', @PageNumber = 50, @PageSize = 20;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 2, @Search = N'Formed1', @SortBy = N'familyName', @PageNumber = 50, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'search: ', @ms, N' ms');

PRINT N'--- 5 History tab (Completed)';
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 2, @Status = 5, @SortBy = N'effectiveOn', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 5, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Box = 2, @Status = 5, @SortBy = N'effectiveOn', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'history tab: ', @ms, N' ms');

PRINT N'--- 3 candidates with a search';
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 3, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Search = N'First12', @PageNumber = 1, @PageSize = 20;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 3, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Search = N'First12', @PageNumber = 1, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'candidates: ', @ms, N' ms');

PRINT N'--- 9 parishes';
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 9, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Search = N'City42', @PageNumber = 1, @PageSize = 20;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 9, @ParishId = @p, @UserId = @staff, @RoleId = 1, @Search = N'City42', @PageNumber = 1, @PageSize = 20;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'parishes: ', @ms, N' ms');

PRINT N'--- 11 one family''s formations';
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 11, @ParishId = @p, @UserId = @staff, @RoleId = 1, @FamilyId = @firstFamily;
SET @t0 = SYSDATETIME();
EXEC Parish.usp_FamilyFormation_Manage @ActionId = 11, @ParishId = @p, @UserId = @staff, @RoleId = 1, @FamilyId = @firstFamily;
SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME()); PRINT CONCAT(N'family formations: ', @ms, N' ms');
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
SELECT CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Code LIKE N'ZFFPL%') THEN 'Rolled back' ELSE 'ROWS LEFT' END AS Cleanup;
