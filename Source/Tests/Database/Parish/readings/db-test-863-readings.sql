-- Database test of script 863 (the Bible readings tab of the member Prayer page): the seeded readings and Advent plan, Parish.usp_Reading_Get and Parish.usp_ReadingPlan_Manage (actions 1 and 2 with
-- every result code: 1 read, 2 unread, 0 not found) and the unknown-action THROW. Fictional data (a temporary diocese, two parishes, two users); the dates are relative to today so the test does not
-- age, and the procedures read the server's UTC date. Nothing is left behind: one transaction that is rolled back (the real rows of today are removed inside it and come back with the rollback). The
-- results are kept in a table VARIABLE (a rollback does not undo it). The THROW case runs after the rollback because a THROW dooms an open transaction.
-- usp_Reading_Get returns two result sets of different shapes and usp_ReadingPlan_Manage action 1 returns two as well, so they are printed for inspection (read: church-wide Gospel for the other parish,
-- the parish's own Gospel for the parish, the deleted Alleluia absent; plan: the parish's plan wins over the church-wide Advent plan and shows the caller's marks); every other check goes through the
-- tables and through the action-2 result codes.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-863-readings.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
DECLARE @x TABLE (Result int);
DECLARE @d int, @p int, @p2 int, @uA int, @uB int, @today date = CAST(SYSUTCDATETIME() AS date), @planP int, @planP2 int, @planOff int, @planDel int, @advent int;

BEGIN TRANSACTION;

-- Seed: the readings of the two prototype days and the Advent plan.
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'863 seed: five church-wide readings on 2026-12-08, three on 2026-12-09', N'5 | 3', CONCAT((SELECT COUNT(1) FROM Parish.MassReading WHERE ParishId IS NULL AND ReadingDate = '2026-12-08' AND IsDeleted = 0),
       N' | ', (SELECT COUNT(1) FROM Parish.MassReading WHERE ParishId IS NULL AND ReadingDate = '2026-12-09' AND IsDeleted = 0));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'863 seed: the Gospel of 2026-12-08 is Luke 1:26-38 with its text and credit', N'Luke 1:26-38 | 1 | 1', CONCAT(Reference, N' | ', CASE WHEN LEN([Text]) > 100 THEN 1 ELSE 0 END, N' | ', CASE WHEN LEN(TextNote) > 0 THEN 1 ELSE 0 END)
FROM Parish.MassReading WHERE ParishId IS NULL AND ReadingDate = '2026-12-08' AND Kind = 5 AND IsDeleted = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'863 seed: the Advent plan has 14 passages from 2026-11-29 to 2026-12-24', N'14 | 2026-11-29 | 2026-12-24', CONCAT((SELECT COUNT(1) FROM Parish.ReadingPlanItem WHERE PlanId = p.Id), N' | ', p.StartDate, N' | ', p.EndDate)
FROM Parish.ReadingPlan AS p WHERE p.ParishId IS NULL AND p.Title = N'Advent with the Infancy Narratives';

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Reading Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZRDP1', N'ZZ Reading Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZRDP2', N'ZZ Reading Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.rd.a@test.local', 0x01, N'Mia', N'Member', 10);
SET @uA = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.rd.b@test.local', 0x01, N'Bob', N'Brown', 10);
SET @uB = SCOPE_IDENTITY();

-- Readings of today: a church-wide Gospel and psalm, a deleted church Alleluia and a Gospel the parish entered (it replaces the church one for that parish only).
DELETE FROM Parish.MassReading WHERE ReadingDate = @today;
INSERT INTO Parish.MassReading (ParishId, ReadingDate, Kind, Reference, Summary, [Text], TextNote) VALUES (NULL, @today, 5, N'ZZ Church Gospel', N'church', N'church text', N'ZZ credit');
INSERT INTO Parish.MassReading (ParishId, ReadingDate, Kind, Reference, Summary) VALUES (NULL, @today, 2, N'ZZ Church Psalm', N'psalm');
INSERT INTO Parish.MassReading (ParishId, ReadingDate, Kind, Reference, Summary, IsDeleted) VALUES (NULL, @today, 4, N'ZZ Deleted Alleluia', N'gone', 1);
INSERT INTO Parish.MassReading (ParishId, ReadingDate, Kind, Reference, Summary, [Text]) VALUES (@p, @today, 5, N'ZZ Parish Gospel', N'parish', N'parish text');
BEGIN TRY
    INSERT INTO Parish.MassReading (ParishId, ReadingDate, Kind, Reference) VALUES (NULL, @today, 5, N'ZZ Duplicate');
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'readings: a second church-wide Gospel for the same day is refused (unique index)', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'readings: a second church-wide Gospel for the same day is refused (unique index)', N'refused', N'refused');
END CATCH
BEGIN TRY
    INSERT INTO Parish.MassReading (ParishId, ReadingDate, Kind, Reference) VALUES (@p, @today, 9, N'ZZ Bad Kind');
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'readings: a kind outside 1 to 5 is refused', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'readings: a kind outside 1 to 5 is refused', N'refused', N'refused');
END CATCH

-- Printed for inspection: the other parish sees ZZ Church Gospel and ZZ Church Psalm; the parish sees ZZ Parish Gospel and ZZ Church Psalm; no Alleluia; the header holds today's date and the USCCB link.
EXEC Parish.usp_Reading_Get @ParishId = @p2;
EXEC Parish.usp_Reading_Get @ParishId = @p;

-- Plans: a parish plan running today (3 passages), a plan of the other parish, a plan switched off and a deleted plan (all four of this parish or the other one).
INSERT INTO Parish.ReadingPlan (ParishId, Title, StartDate, EndDate) VALUES (@p, N'ZZ Parish Plan', DATEADD(DAY, -3, @today), DATEADD(DAY, 3, @today)); SET @planP = SCOPE_IDENTITY();
INSERT INTO Parish.ReadingPlanItem (PlanId, Position, Reference, Title) VALUES (@planP, 1, N'ZZ 1', N'one'), (@planP, 2, N'ZZ 2', N'two'), (@planP, 3, N'ZZ 3', N'three');
INSERT INTO Parish.ReadingPlan (ParishId, Title, StartDate, EndDate) VALUES (@p2, N'ZZ Other Parish Plan', DATEADD(DAY, -3, @today), DATEADD(DAY, 3, @today)); SET @planP2 = SCOPE_IDENTITY();
INSERT INTO Parish.ReadingPlanItem (PlanId, Position, Reference, Title) VALUES (@planP2, 1, N'ZZ 1', N'one');
INSERT INTO Parish.ReadingPlan (ParishId, Title, StartDate, EndDate, IsActive) VALUES (@p, N'ZZ Off Plan', DATEADD(DAY, -3, @today), DATEADD(DAY, 3, @today), 0); SET @planOff = SCOPE_IDENTITY();
INSERT INTO Parish.ReadingPlanItem (PlanId, Position, Reference, Title) VALUES (@planOff, 1, N'ZZ 1', N'one');
INSERT INTO Parish.ReadingPlan (ParishId, Title, StartDate, EndDate, IsDeleted) VALUES (@p, N'ZZ Deleted Plan', DATEADD(DAY, -3, @today), DATEADD(DAY, 3, @today), 1); SET @planDel = SCOPE_IDENTITY();
INSERT INTO Parish.ReadingPlanItem (PlanId, Position, Reference, Title) VALUES (@planDel, 1, N'ZZ 1', N'one');

-- Toggle (action 2).
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ReadingPlan_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @planP, @Position = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'toggle: a passage of the parish plan -> 1 read', N'1', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ReadingPlan_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @planP, @Position = 3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'toggle: another passage -> 1 read', N'1', CAST(Result AS nvarchar(10)) FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'toggle: the marks of the caller are passages 1 and 3', N'1,3', STRING_AGG(CAST(Position AS nvarchar(5)), N',') WITHIN GROUP (ORDER BY Position)
FROM Parish.ReadingPlanProgress WHERE PlanId = @planP AND UserId = @uA;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ReadingPlan_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @planP, @Position = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'toggle: the same passage again -> 2 unread', N'2', CAST(Result AS nvarchar(10)) FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'toggle: only passage 3 is left', N'3', STRING_AGG(CAST(Position AS nvarchar(5)), N',') FROM Parish.ReadingPlanProgress WHERE PlanId = @planP AND UserId = @uA;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'toggle: another user has no marks', N'0', CAST(COUNT(1) AS nvarchar(10)) FROM Parish.ReadingPlanProgress WHERE PlanId = @planP AND UserId = @uB;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ReadingPlan_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @planP, @Position = 4;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'toggle: a position that is not in the plan -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ReadingPlan_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @planP, @Position = NULL;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'toggle: no position -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ReadingPlan_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = -1, @Position = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'toggle: an unknown plan -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ReadingPlan_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @planP2, @Position = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'toggle: a plan of another parish -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ReadingPlan_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @planOff, @Position = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'toggle: a plan that is switched off -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ReadingPlan_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @planDel, @Position = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'toggle: a deleted plan -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
SELECT @advent = Id FROM Parish.ReadingPlan WHERE ParishId IS NULL AND Title = N'Advent with the Infancy Narratives';
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ReadingPlan_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @Id = @advent, @Position = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'toggle: a passage of the church-wide Advent plan -> 1 read', N'1', CAST(Result AS nvarchar(10)) FROM @x;

-- Printed for inspection: the parish's own plan wins (ZZ Parish Plan, passage 3 read); the other parish sees its own plan; a parish without a plan of its own sees the church-wide one when it runs.
EXEC Parish.usp_ReadingPlan_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA;
EXEC Parish.usp_ReadingPlan_Manage @ActionId = 1, @ParishId = @p, @UserId = @uB;

-- Constraints: a plan that ends before it starts and a mark on a passage that does not exist are refused.
BEGIN TRY
    INSERT INTO Parish.ReadingPlan (ParishId, Title, StartDate, EndDate) VALUES (@p, N'ZZ Backwards', @today, DATEADD(DAY, -1, @today));
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'constraint: a plan that ends before it starts is refused', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'constraint: a plan that ends before it starts is refused', N'refused', N'refused');
END CATCH
BEGIN TRY
    INSERT INTO Parish.ReadingPlanProgress (PlanId, UserId, Position) VALUES (@planP, @uB, 9);
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'constraint: a mark on a passage that does not exist is refused', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'constraint: a mark on a passage that does not exist is refused', N'refused', N'refused');
END CATCH

ROLLBACK TRANSACTION;

-- The THROW case runs after the rollback (a THROW dooms an open transaction).
BEGIN TRY
    EXEC Parish.usp_ReadingPlan_Manage @ActionId = 99, @ParishId = 1, @UserId = 1;
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'unknown ActionId throws 50001', N'50001', N'no error');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'unknown ActionId throws 50001', N'50001', CAST(ERROR_NUMBER() AS nvarchar(10)));
END CATCH

INSERT INTO @r (CaseName, Expected, Actual) SELECT N'nothing is left behind', N'0', CAST(COUNT(1) AS nvarchar(10)) FROM dbo.Diocese WHERE Name = N'ZZ Reading Test Diocese';

SELECT Seq, CaseName, Expected, Actual, Pass FROM @r ORDER BY Seq;
GO
