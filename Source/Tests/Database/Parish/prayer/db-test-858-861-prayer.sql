-- Database test of scripts 858 to 861 (the parish prayer wall): Parish.usp_PrayerWall_Manage (actions 1 to 6, with "I prayed" as a toggle since 859), Parish.usp_PrayerRequest_Manage
-- (actions 1 to 5), Parish.usp_PrayerChain_Manage (actions 1 to 3) and the menu rows 130 and 131 (860), the optional intention and the "Posted as" name (861). Every action and every result code runs in ONE transaction that is rolled back at the
-- end, with fictional data (a temporary diocese, two parishes, three users of whom two have a member row, a member of the other parish). Nothing is left behind. The results are kept in a
-- table VARIABLE (a rollback does not undo it). The THROW cases (unknown action, category out of range, status out of range) run after the rollback because a THROW dooms an open
-- transaction. The list actions return two result sets of different shapes, so they are printed for inspection (wall, my requests, admin list, chain list) and their counts are
-- checked through the summary action and through the table.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-858-861-prayer.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
DECLARE @x TABLE (Result int);
DECLARE @s TABLE (IntentionCount int, PrayerCount bigint, ChainMemberCount int);
DECLARE @g TABLE (Id int, PrayFor nvarchar(150), Intention nvarchar(400), Category tinyint, CategoryName nvarchar(50), Audience tinyint, AudienceName nvarchar(50), RequesterName nvarchar(250),
                  RequesterEmail nvarchar(255), IsAnonymous bit, IncludeInPrayersOfFaithful bit, IncludedInMassIntentions bit, Status tinyint, StatusName nvarchar(20), PrayedCount int, CreatedAt datetime2(3));
DECLARE @id6 int, @id7 int, @d int, @p int, @p2 int, @uA int, @uB int, @uStaff int, @fA int, @fX int, @mA int, @mB int, @mX int, @id1 int, @id2 int, @id3 int, @id4 int, @id5 int, @chain int, @n int;

BEGIN TRANSACTION;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Prayer Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZPRP1', N'ZZ Prayer Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZPRP2', N'ZZ Prayer Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.pr.a@test.local', 0x01, N'Mia', N'Member', 10);
SET @uA = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.pr.b@test.local', 0x01, N'Bob', N'Brown', 10);
SET @uB = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.pr.staff@test.local', 0x01, N'Sam', N'Staff', 1);
SET @uStaff = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p, N'ZPRF1', N'ZZPrayFam', N'1', N'zz.pr.f1@test.local', N'1', N'T', N'1', 1);
SET @fA = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId) VALUES (@p2, N'ZPRFX', N'ZZPrayFamOther', N'1', N'zz.pr.fx@test.local', N'1', N'T', N'1', 1);
SET @fX = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
VALUES (@p, @fA, @uA, N'ZPRM1', N'Mia', N'Member', '1980-01-01', 1, 1, 1, N'5550001', 1); SET @mA = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
VALUES (@p, @fA, NULL, N'ZPRM2', N'Max', N'Member', '1982-01-01', 0, 1, 1, N'5550002', 1); SET @mB = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, UserId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
VALUES (@p2, @fX, NULL, N'ZPRMX', N'Xan', N'Other', '1990-01-01', 0, 1, 1, N'5550009', 1); SET @mX = SCOPE_IDENTITY();

-- Menu (script 860): 131 is the single menu item "Prayer", 130 stays a feature of its own under it.
INSERT INTO @r (CaseName, Expected, Actual)
SELECT N'860 menu: feature 131 is "Prayer" at /prayer; feature 130 is its child (Kind 2)', N'Prayer /prayer | 131 2',
       CONCAT((SELECT Title FROM Parish.ModuleFeature WHERE Id = 131), N' ', (SELECT RoutePath FROM Parish.ModuleFeature WHERE Id = 131), N' | ',
              (SELECT ParentId FROM Parish.ModuleFeature WHERE Id = 130), N' ', (SELECT Kind FROM Parish.ModuleFeature WHERE Id = 130));

-- Wall action 1: insert
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @PrayFor = N'My sister Lisa', @Category = 1, @Intention = N'Strength and peace for her.',
     @Audience = 1, @IsAnonymous = 0, @IncludeInPrayersOfFaithful = 1;
SELECT @id1 = Result FROM @x; DELETE FROM @x;
INSERT INTO @r (CaseName, Expected, Actual)
SELECT N'W1 wall request of a user with a member row: new id, member stored, Active, 0 prayers, expires in 29 to 31 days, Prayers of the Faithful kept',
       N'>0 member Active 0 expires30 1',
       CONCAT(CASE WHEN @id1 > 0 THEN N'>0' ELSE CAST(@id1 AS nvarchar(12)) END, N' ', CASE WHEN MemberId = @mA THEN N'member' ELSE N'nomember' END, N' ',
              CASE Status WHEN 1 THEN N'Active' ELSE CAST(Status AS nvarchar(3)) END, N' ', PrayedCount, N' ',
              CASE WHEN ExpiresAt BETWEEN DATEADD(DAY, 29, SYSUTCDATETIME()) AND DATEADD(DAY, 31, SYSUTCDATETIME()) THEN N'expires30' ELSE N'bad-expiry' END, N' ', IncludeInPrayersOfFaithful)
FROM Parish.PrayerRequest WHERE Id = @id1;

INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @PrayFor = N'Prayer chain intention', @Category = 3, @Intention = N'For the chain only.', @Audience = 2;
SELECT @id2 = Result FROM @x; DELETE FROM @x;
INSERT INTO @r (CaseName, Expected, Actual)
SELECT N'W1 prayer chain request: no expiry (the wall does not show it)', N'>0 NULL', CONCAT(CASE WHEN @id2 > 0 THEN N'>0' ELSE CAST(@id2 AS nvarchar(12)) END, N' ', ISNULL(CAST(ExpiresAt AS nvarchar(30)), N'NULL'))
FROM Parish.PrayerRequest WHERE Id = @id2;

INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @PrayFor = N'Clergy intention', @Category = 6, @Intention = N'For the priests only.', @Audience = 3;
SELECT @id3 = Result FROM @x; DELETE FROM @x;
INSERT INTO @r (CaseName, Expected, Actual)
SELECT N'W1 clergy-only request: no expiry', N'>0 NULL', CONCAT(CASE WHEN @id3 > 0 THEN N'>0' ELSE CAST(@id3 AS nvarchar(12)) END, N' ', ISNULL(CAST(ExpiresAt AS nvarchar(30)), N'NULL'))
FROM Parish.PrayerRequest WHERE Id = @id3;

INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 1, @ParishId = @p, @UserId = @uB, @PrayFor = N'Our daughter Rose', @Category = 4, @Intention = N'In thanksgiving.', @Audience = 1, @IsAnonymous = 1;
SELECT @id4 = Result FROM @x; DELETE FROM @x;
INSERT INTO @r (CaseName, Expected, Actual)
SELECT N'W1 anonymous wall request of a user with no member row: member NULL, anonymous', N'>0 NULL 1',
       CONCAT(CASE WHEN @id4 > 0 THEN N'>0' ELSE CAST(@id4 AS nvarchar(12)) END, N' ', ISNULL(CAST(MemberId AS nvarchar(12)), N'NULL'), N' ', IsAnonymous)
FROM Parish.PrayerRequest WHERE Id = @id4;

-- A fifth wall request that is expired (ExpiresAt in the past).
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 1, @ParishId = @p, @UserId = @uB, @PrayFor = N'Old intention', @Category = 2, @Intention = N'Long ago.', @Audience = 1;
SELECT @id5 = Result FROM @x; DELETE FROM @x;
UPDATE Parish.PrayerRequest SET ExpiresAt = DATEADD(DAY, -1, SYSUTCDATETIME()) WHERE Id = @id5;

-- Script 861: an optional intention and the "Posted as" name (kept off the wall, so the wall counts below are unchanged).
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @PrayFor = N'No intention', @Category = 6, @Intention = NULL, @PostedAs = N'  Tom & Jenny  ', @Audience = 2;
SELECT @id6 = Result FROM @x; DELETE FROM @x;
INSERT INTO @r (CaseName, Expected, Actual)
SELECT N'861 optional intention and Posted as: a NULL intention is stored as an empty string, the Posted as name is trimmed', N'>0 [] [Tom & Jenny]',
       CONCAT(CASE WHEN @id6 > 0 THEN N'>0' ELSE CAST(@id6 AS nvarchar(12)) END, N' [', Intention, N'] [', ISNULL(PostedAs, N'NULL'), N']') FROM Parish.PrayerRequest WHERE Id = @id6;
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @PrayFor = N'Blank name', @Category = 6, @Intention = N'', @PostedAs = N'   ', @Audience = 2;
SELECT @id7 = Result FROM @x; DELETE FROM @x;
INSERT INTO @r (CaseName, Expected, Actual)
SELECT N'861 a blank Posted as is stored as NULL (the wall then shows "First L.")', N'>0 [] NULL',
       CONCAT(CASE WHEN @id7 > 0 THEN N'>0' ELSE CAST(@id7 AS nvarchar(12)) END, N' [', Intention, N'] ', ISNULL(PostedAs, N'NULL')) FROM Parish.PrayerRequest WHERE Id = @id7;
UPDATE Parish.PrayerRequest SET Audience = 1, ExpiresAt = DATEADD(DAY, 30, SYSUTCDATETIME()) WHERE Id = @id6;
PRINT N'-- 861 wall list for user A with the Posted as request on the wall (expect "Tom & Jenny" with an empty Intention, then Rose "Anonymous", then Lisa "Mia M."; TotalCount 3):';
EXEC Parish.usp_PrayerWall_Manage @ActionId = 4, @ParishId = @p, @UserId = @uA, @PageNumber = 1, @PageSize = 10;
UPDATE Parish.PrayerRequest SET Audience = 2, ExpiresAt = NULL WHERE Id = @id6;

-- Wall action 3: "I prayed" toggle
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 3, @ParishId = @p, @UserId = @uB, @Id = @id1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W3 first press of "I prayed": recorded, count 1', N'1 1', CONCAT((SELECT Result FROM @x), N' ', (SELECT PrayedCount FROM Parish.PrayerRequest WHERE Id = @id1)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 3, @ParishId = @p, @UserId = @uB, @Id = @id1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W3 second press by the same user: withdrawn (2), count back to 0, the row is gone', N'2 0 0',
       CONCAT((SELECT Result FROM @x), N' ', (SELECT PrayedCount FROM Parish.PrayerRequest WHERE Id = @id1), N' ', (SELECT COUNT(1) FROM Parish.PrayerRequestPrayed WHERE RequestId = @id1)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 3, @ParishId = @p, @UserId = @uB, @Id = @id1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W3 third press: recorded again', N'1 1', CONCAT((SELECT Result FROM @x), N' ', (SELECT PrayedCount FROM Parish.PrayerRequest WHERE Id = @id1)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 3, @ParishId = @p, @UserId = @uA, @Id = @id1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W3 a second user prays: count 2 (one row per user and request)', N'1 2', CONCAT((SELECT Result FROM @x), N' ', (SELECT PrayedCount FROM Parish.PrayerRequest WHERE Id = @id1)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 3, @ParishId = @p, @UserId = @uB, @Id = @id2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W3 pray for a prayer chain request: not on the wall', N'0', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 3, @ParishId = @p2, @UserId = @uB, @Id = @id1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W3 pray for a request of another parish: not on the wall', N'0', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 3, @ParishId = @p, @UserId = @uA, @Id = @id5;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W3 pray for an expired request: not on the wall', N'0', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 3, @ParishId = @p, @UserId = @uA, @Id = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W3 pray for an unknown id: not on the wall', N'0', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;

-- Wall action 6: summary (wall = id1 and id4; the expired id5, the chain id2 and the clergy id3 are not on it; id1 has 2 prayers)
INSERT INTO @s EXEC Parish.usp_PrayerWall_Manage @ActionId = 6, @ParishId = @p, @UserId = @uA;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W6 summary: 2 intentions on the wall, 2 prayers, no chain member yet', N'2 2 0', CONCAT(IntentionCount, N' ', PrayerCount, N' ', ChainMemberCount) FROM @s; DELETE FROM @s;
INSERT INTO @s EXEC Parish.usp_PrayerWall_Manage @ActionId = 6, @ParishId = @p2, @UserId = @uA;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W6 summary of the other parish: empty', N'0 0 0', CONCAT(IntentionCount, N' ', PrayerCount, N' ', ChainMemberCount) FROM @s; DELETE FROM @s;

-- Wall action 4 and 5: lists, printed for inspection (HasPrayed, IsMine, PostedBy "Mia M." / "Anonymous"; my requests newest first with every audience and status)
PRINT N'-- W4 wall list for user B (expect Rose "Anonymous" IsMine 1, then Lisa "Mia M." HasPrayed 1; 2 rows, TotalCount 2):';
EXEC Parish.usp_PrayerWall_Manage @ActionId = 4, @ParishId = @p, @UserId = @uB, @PageNumber = 1, @PageSize = 10;
PRINT N'-- W4 wall list filtered to category 4 (expect only Rose, TotalCount 1):';
EXEC Parish.usp_PrayerWall_Manage @ActionId = 4, @ParishId = @p, @UserId = @uB, @Category = 4, @PageNumber = 1, @PageSize = 10;
PRINT N'-- W5 my requests for user A (expect Clergy intention, Prayer chain intention, Lisa: 3 rows, TotalCount 3):';
EXEC Parish.usp_PrayerWall_Manage @ActionId = 5, @ParishId = @p, @UserId = @uA, @PageNumber = 1, @PageSize = 10;

-- Wall action 2: close the caller's own request
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 2, @ParishId = @p, @UserId = @uB, @Id = @id2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W2 close a request of another user: refused', N'0 Active', CONCAT((SELECT Result FROM @x), N' ', (SELECT CASE Status WHEN 1 THEN N'Active' ELSE N'changed' END FROM Parish.PrayerRequest WHERE Id = @id2)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @id2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W2 close the caller''s own request: closed (status 2)', N'1 2', CONCAT((SELECT Result FROM @x), N' ', (SELECT Status FROM Parish.PrayerRequest WHERE Id = @id2)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @id2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W2 close it again: no active request', N'0', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 2, @ParishId = @p2, @UserId = @uA, @Id = @id1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'W2 close with the other parish in the token: refused', N'0', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;

-- Admin action 1: get by id
INSERT INTO @g EXEC Parish.usp_PrayerRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @Id = @id1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A1 get by id: requester, category, audience, e-mail and prayers', N'1 Mia Member zz.pr.a@test.local Healing Prayer wall 2',
       CONCAT(COUNT(1), N' ', MAX(RequesterName), N' ', MAX(RequesterEmail), N' ', MAX(CategoryName), N' ', MAX(AudienceName), N' ', MAX(PrayedCount)) FROM @g; DELETE FROM @g;
INSERT INTO @g EXEC Parish.usp_PrayerRequest_Manage @ActionId = 1, @ParishId = @p2, @UserId = @uStaff, @Id = @id1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A1 get a request of another parish: no row', N'0', CAST(COUNT(1) AS nvarchar(12)) FROM @g; DELETE FROM @g;
INSERT INTO @g EXEC Parish.usp_PrayerRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @Id = @id4;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A1 an anonymous request still shows its requester to staff', N'Bob Brown 1', CONCAT(MAX(RequesterName), N' ', MAX(CAST(IsAnonymous AS int))) FROM @g; DELETE FROM @g;

PRINT N'-- A2 staff list, default order (expect 7 rows, newest first, TotalCount 7):';
EXEC Parish.usp_PrayerRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uStaff, @PageNumber = 1, @PageSize = 10;
PRINT N'-- A2 staff list, Audience 3 (expect Clergy intention only), then search "Bro" (expect Rose and Old intention, requester Bob Brown), then sortBy prayedCount descending (Lisa first):';
EXEC Parish.usp_PrayerRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uStaff, @Audience = 3, @PageNumber = 1, @PageSize = 10;
EXEC Parish.usp_PrayerRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uStaff, @Search = N'Bro', @PageNumber = 1, @PageSize = 10;
EXEC Parish.usp_PrayerRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uStaff, @SortBy = N'prayedCount', @SortDescending = 1, @PageNumber = 1, @PageSize = 10;

-- Admin action 3: status
INSERT INTO @x EXEC Parish.usp_PrayerRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @uStaff, @Id = @id4, @Status = 3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A3 hide a request (status 3)', N'1 3', CONCAT((SELECT Result FROM @x), N' ', (SELECT Status FROM Parish.PrayerRequest WHERE Id = @id4)); DELETE FROM @x;
INSERT INTO @s EXEC Parish.usp_PrayerWall_Manage @ActionId = 6, @ParishId = @p, @UserId = @uA;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A3 a hidden request leaves the wall: 1 intention left', N'1', CAST(IntentionCount AS nvarchar(12)) FROM @s; DELETE FROM @s;
INSERT INTO @x EXEC Parish.usp_PrayerWall_Manage @ActionId = 3, @ParishId = @p, @UserId = @uA, @Id = @id4;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A3 pray for the hidden request: not on the wall', N'0', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @uStaff, @Id = @id4, @Status = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A3 make it active again', N'1 1', CONCAT((SELECT Result FROM @x), N' ', (SELECT Status FROM Parish.PrayerRequest WHERE Id = @id4)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerRequest_Manage @ActionId = 3, @ParishId = @p2, @UserId = @uStaff, @Id = @id4, @Status = 3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A3 set the status of a request of another parish: refused', N'0 1', CONCAT((SELECT Result FROM @x), N' ', (SELECT Status FROM Parish.PrayerRequest WHERE Id = @id4)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @uStaff, @Id = 0, @Status = 3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A3 set the status of an unknown id: refused', N'0', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;

-- Admin action 4: Mass intention flag
INSERT INTO @x EXEC Parish.usp_PrayerRequest_Manage @ActionId = 4, @ParishId = @p, @UserId = @uStaff, @Id = @id3, @IncludedInMassIntentions = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A4 include a request in the Mass intentions', N'1 1', CONCAT((SELECT Result FROM @x), N' ', (SELECT CAST(IncludedInMassIntentions AS int) FROM Parish.PrayerRequest WHERE Id = @id3)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerRequest_Manage @ActionId = 4, @ParishId = @p, @UserId = @uStaff, @Id = @id3, @IncludedInMassIntentions = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A4 take it out again', N'1 0', CONCAT((SELECT Result FROM @x), N' ', (SELECT CAST(IncludedInMassIntentions AS int) FROM Parish.PrayerRequest WHERE Id = @id3)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerRequest_Manage @ActionId = 4, @ParishId = @p2, @UserId = @uStaff, @Id = @id3, @IncludedInMassIntentions = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A4 flag a request of another parish: refused', N'0', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;

-- Admin action 5: soft delete
INSERT INTO @x EXEC Parish.usp_PrayerRequest_Manage @ActionId = 5, @ParishId = @p2, @UserId = @uStaff, @Id = @id5;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A5 delete a request of another parish: refused', N'0 0', CONCAT((SELECT Result FROM @x), N' ', (SELECT CAST(IsDeleted AS int) FROM Parish.PrayerRequest WHERE Id = @id5)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @uStaff, @Id = @id5;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A5 delete: soft delete (the row stays, IsDeleted 1)', N'1 1', CONCAT((SELECT Result FROM @x), N' ', (SELECT CAST(IsDeleted AS int) FROM Parish.PrayerRequest WHERE Id = @id5)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @uStaff, @Id = @id5;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A5 delete again: no live request', N'0', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;
INSERT INTO @g EXEC Parish.usp_PrayerRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @Id = @id5;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A5 a deleted request is not returned by get by id', N'0', CAST(COUNT(1) AS nvarchar(12)) FROM @g; DELETE FROM @g;
SELECT @n = COUNT(1) FROM Parish.PrayerRequest WHERE UserId = @uB AND ParishId = @p AND IsDeleted = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'A5 a deleted request leaves "my requests" (user B keeps only Rose)', N'1', CAST(@n AS nvarchar(12));

-- Chain actions
INSERT INTO @x EXEC Parish.usp_PrayerChain_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @MemberId = @mA;
SELECT @chain = Result FROM @x; DELETE FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'C1 add a member to the prayer chain: new id, active', N'>0 1', CONCAT(CASE WHEN @chain > 0 THEN N'>0' ELSE CAST(@chain AS nvarchar(12)) END, N' ', IsActive)
FROM Parish.PrayerChainMember WHERE Id = @chain;
INSERT INTO @x EXEC Parish.usp_PrayerChain_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @MemberId = @mA;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'C1 add the same member again: already in the chain', N'-1', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerChain_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @MemberId = @mX;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'C1 add a member of another parish: not a member of this parish', N'-2', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerChain_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @MemberId = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'C1 add an unknown member: not a member of this parish', N'-2', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerChain_Manage @ActionId = 1, @ParishId = @p, @UserId = @uStaff, @MemberId = @mB;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'C1 add a second member', N'>0', CASE WHEN (SELECT Result FROM @x) > 0 THEN N'>0' ELSE CAST((SELECT Result FROM @x) AS nvarchar(12)) END; DELETE FROM @x;
INSERT INTO @s EXEC Parish.usp_PrayerWall_Manage @ActionId = 6, @ParishId = @p, @UserId = @uA;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'C summary counts the two active chain members (the form line "Shared with N prayer-chain members")', N'2', CAST(ChainMemberCount AS nvarchar(12)) FROM @s; DELETE FROM @s;
PRINT N'-- C3 chain list (expect Member Max, Member Mia; TotalCount 2), then search "Mi" (expect Mia only):';
EXEC Parish.usp_PrayerChain_Manage @ActionId = 3, @ParishId = @p, @UserId = @uStaff, @PageNumber = 1, @PageSize = 10;
EXEC Parish.usp_PrayerChain_Manage @ActionId = 3, @ParishId = @p, @UserId = @uStaff, @Search = N'Mi', @PageNumber = 1, @PageSize = 10;
INSERT INTO @x EXEC Parish.usp_PrayerChain_Manage @ActionId = 2, @ParishId = @p2, @UserId = @uStaff, @Id = @chain;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'C2 remove a chain row with the other parish in the token: refused', N'0', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerChain_Manage @ActionId = 2, @ParishId = @p, @UserId = @uStaff, @Id = @chain;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'C2 remove a member from the chain', N'1 0', CONCAT((SELECT Result FROM @x), N' ', (SELECT COUNT(1) FROM Parish.PrayerChainMember WHERE Id = @chain)); DELETE FROM @x;
INSERT INTO @x EXEC Parish.usp_PrayerChain_Manage @ActionId = 2, @ParishId = @p, @UserId = @uStaff, @Id = @chain;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'C2 remove it again: nothing to remove', N'0', CAST((SELECT Result FROM @x) AS nvarchar(12)); DELETE FROM @x;

ROLLBACK TRANSACTION;

-- THROW cases (after the rollback: a THROW dooms an open transaction). No data is needed: each procedure refuses before it touches a table.
DECLARE @t TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
DECLARE @e int;

SET @e = 0; BEGIN TRY EXEC Parish.usp_PrayerWall_Manage @ActionId = 99, @ParishId = 1, @UserId = 1; END TRY BEGIN CATCH SET @e = ERROR_NUMBER(); END CATCH
INSERT INTO @t (CaseName, Expected, Actual) VALUES (N'W unknown ActionId throws 50001', N'50001', CAST(@e AS nvarchar(12)));
SET @e = 0; BEGIN TRY EXEC Parish.usp_PrayerWall_Manage @ActionId = 1, @ParishId = 1, @UserId = 1, @PrayFor = N'x', @Category = 7, @Intention = N'x', @Audience = 1; END TRY BEGIN CATCH SET @e = ERROR_NUMBER(); END CATCH
INSERT INTO @t (CaseName, Expected, Actual) VALUES (N'W1 category 7 throws 50002', N'50002', CAST(@e AS nvarchar(12)));
SET @e = 0; BEGIN TRY EXEC Parish.usp_PrayerWall_Manage @ActionId = 1, @ParishId = 1, @UserId = 1, @PrayFor = N'x', @Category = 1, @Intention = N'x', @Audience = 4; END TRY BEGIN CATCH SET @e = ERROR_NUMBER(); END CATCH
INSERT INTO @t (CaseName, Expected, Actual) VALUES (N'W1 audience 4 throws 50002', N'50002', CAST(@e AS nvarchar(12)));
SET @e = 0; BEGIN TRY EXEC Parish.usp_PrayerRequest_Manage @ActionId = 99, @ParishId = 1; END TRY BEGIN CATCH SET @e = ERROR_NUMBER(); END CATCH
INSERT INTO @t (CaseName, Expected, Actual) VALUES (N'A unknown ActionId throws 50001', N'50001', CAST(@e AS nvarchar(12)));
SET @e = 0; BEGIN TRY EXEC Parish.usp_PrayerRequest_Manage @ActionId = 3, @ParishId = 1, @Id = 1, @Status = 4; END TRY BEGIN CATCH SET @e = ERROR_NUMBER(); END CATCH
INSERT INTO @t (CaseName, Expected, Actual) VALUES (N'A3 status 4 throws 50002', N'50002', CAST(@e AS nvarchar(12)));
SET @e = 0; BEGIN TRY EXEC Parish.usp_PrayerChain_Manage @ActionId = 99, @ParishId = 1; END TRY BEGIN CATCH SET @e = ERROR_NUMBER(); END CATCH
INSERT INTO @t (CaseName, Expected, Actual) VALUES (N'C unknown ActionId throws 50001', N'50001', CAST(@e AS nvarchar(12)));

-- Nothing is left behind.
INSERT INTO @t (CaseName, Expected, Actual)
SELECT N'Rollback: no test diocese, parish or prayer row is left', N'0', CAST((SELECT COUNT(1) FROM dbo.Diocese WHERE Name = N'ZZ Prayer Test Diocese') + (SELECT COUNT(1) FROM dbo.Parish WHERE Code IN (N'ZPRP1', N'ZPRP2'))
     + (SELECT COUNT(1) FROM Parish.PrayerRequest WHERE PrayFor IN (N'My sister Lisa', N'Our daughter Rose', N'Old intention')) AS nvarchar(12));

SELECT Seq, CaseName, Expected, Actual, Pass FROM @r
UNION ALL
SELECT 1000 + Seq, CaseName, Expected, Actual, Pass FROM @t
ORDER BY 1;
SELECT SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Pass = 'FAIL' THEN 1 ELSE 0 END) AS Failed
FROM (SELECT Pass FROM @r UNION ALL SELECT Pass FROM @t) AS a;
GO
