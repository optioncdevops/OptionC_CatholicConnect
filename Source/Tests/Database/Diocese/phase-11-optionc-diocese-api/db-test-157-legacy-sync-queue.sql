-- Database test of script 157 (owner decision O18, 2026-11-23): dbo.LegacySyncQueue with its indexes and the five dbo.usp_LegacySyncQueue_* procedures the
-- background worker and the saves use, plus dbo.usp_LegacySync_GetRemovedUsers version 3 (closed diocese). Fictional rows only ("ZZ Queue ..." dioceses and
-- parishes, legacy ids 930001 ..., queue rows of those ids), all inside one transaction rolled back at the end; the claim timing over 100,000 queue rows is
-- measured inside the same transaction.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-157-legacy-sync-queue.sql      (prints Seq, CaseName, Expected, Actual, Pass; then the summary)
SET NOCOUNT ON;
SET XACT_ABORT OFF;

CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(160), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
CREATE TABLE #rows (RowsAffected int);
CREATE TABLE #claim (Id bigint, Kind int, EntityId int, Version int, Attempts int);
CREATE TABLE #removed (UserId int, LegacyDioceseId int, LegacySiteLoginId int);

BEGIN TRANSACTION;

DECLARE @state int, @country int, @a int, @u int, @p1 int, @p2 int, @p3 int, @m1 int, @id bigint, @t nvarchar(200), @start datetime2(7), @ms int;
SELECT TOP (1) @state = s.Id, @country = s.CountryId FROM dbo.State AS s WHERE s.IsActive = 1 AND s.Code IS NOT NULL ORDER BY s.Id;

-- other waiting rows of the shared database must not disturb the claim cases: push them out of reach for this transaction
UPDATE dbo.LegacySyncQueue SET NextAttemptAt = DATEADD(YEAR, 1, SYSUTCDATETIME()) WHERE Status = 0;

-- ===== objects =====
SET @t = CONCAT((SELECT COUNT(1) FROM sys.tables WHERE object_id = OBJECT_ID(N'dbo.LegacySyncQueue')), N'/',
    (SELECT COUNT(1) FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.LegacySyncQueue') AND name = N'UX_LegacySyncQueue_Open' AND is_unique = 1 AND has_filter = 1), N'/',
    (SELECT COUNT(1) FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.LegacySyncQueue') AND name = N'IX_LegacySyncQueue_Due' AND has_filter = 1), N'/',
    (SELECT COUNT(1) FROM sys.procedures WHERE SCHEMA_NAME(schema_id) = N'dbo' AND name IN (N'usp_LegacySyncQueue_Add', N'usp_LegacySyncQueue_AddPendingParishes', N'usp_LegacySyncQueue_Claim', N'usp_LegacySyncQueue_Complete', N'usp_LegacySyncQueue_Fail')));
INSERT #r (CaseName, Expected, Actual) VALUES (N'table, unique open index, due index, five procedures exist', N'1/1/1/5', @t);
BEGIN TRY INSERT INTO dbo.LegacySyncQueue (Kind, EntityId) VALUES (9, 1); SET @t = N'no error'; END TRY BEGIN CATCH SET @t = CAST(ERROR_NUMBER() AS nvarchar(20)); END CATCH
INSERT #r (CaseName, Expected, Actual) VALUES (N'CK: an unknown kind is refused', N'547', @t);

-- ===== fixtures =====
INSERT INTO dbo.Diocese (Name, AddressLine1, City, StateId, ZipCode, CountryId, Mobile) VALUES (N'ZZ Queue Diocese A', N'1 Square', N'Town', @state, N'11111', @country, N'5550001');
SET @a = SCOPE_IDENTITY();
INSERT INTO dbo.LegacyDioceseXref (DioceseId, LegacyDioceseId) VALUES (@a, 930001);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@a, N'ZZQ1', N'ZZ Queue Parish 1', N'P', '2000-01-01', '2000-01-01', N'2 Road', N'Town', @state, N'22222', @country, N'5550002', N'q1@zzq.local');
SET @p1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@a, N'ZZQ2', N'ZZ Queue Parish 2', N'P', '2000-01-01', '2000-01-01', N'3 Road', N'Town', @state, N'22222', @country, N'5550003', N'q2@zzq.local');
SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@a, N'ZZQ3', N'ZZ Queue Parish 3', N'P', '2000-01-01', '2000-01-01', N'4 Road', N'Town', @state, N'22222', @country, N'5550004', N'q3@zzq.local');
SET @p3 = SCOPE_IDENTITY();
INSERT INTO dbo.LegacyParishXref (ParishId, LegacyParishId) VALUES (@p3, -930003);
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@a, @p1, N'ZZQM', N'ZZ Queue Mission', N'P', '2000-01-01', '2000-01-01', N'5 Road', N'Town', @state, N'22222', @country, N'5550005', N'm1@zzq.local');
SET @m1 = SCOPE_IDENTITY();

-- ===== Add =====
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySyncQueue_Add @Kind = 2, @EntityId = @p1;
SET @t = CONCAT((SELECT RowsAffected FROM #rows), N' ', (SELECT CONCAT(COUNT(1), N'/', MIN(Version), N'/', MIN(Status)) FROM dbo.LegacySyncQueue WHERE Kind = 2 AND EntityId = @p1));
INSERT #r (CaseName, Expected, Actual) VALUES (N'Add stores one waiting row, version 1', N'1 1/1/0', @t);
UPDATE dbo.LegacySyncQueue SET Attempts = 3, NextAttemptAt = DATEADD(HOUR, 1, SYSUTCDATETIME()) WHERE Kind = 2 AND EntityId = @p1;
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySyncQueue_Add @Kind = 2, @EntityId = @p1;
SET @t = (SELECT CONCAT(COUNT(1), N'/', MIN(Version), N'/', MIN(Attempts), N'/', CASE WHEN MIN(NextAttemptAt) <= SYSUTCDATETIME() THEN N'due' ELSE N'later' END) FROM dbo.LegacySyncQueue WHERE Kind = 2 AND EntityId = @p1);
INSERT #r (CaseName, Expected, Actual) VALUES (N'Add again: the same row, version 2, attempts 0, due now', N'1/2/0/due', @t);

-- ===== Claim and Complete =====
INSERT #claim EXEC dbo.usp_LegacySyncQueue_Claim @MaxRows = 10, @LockSeconds = 600;
SET @t = (SELECT CONCAT(COUNT(1), N' ', MIN(Kind), N' ', CASE WHEN MIN(EntityId) = @p1 THEN N'p1' ELSE N'other' END, N' ', MIN(Version)) FROM #claim);
INSERT #r (CaseName, Expected, Actual) VALUES (N'Claim returns the due row (Kind as int)', N'1 2 p1 2', @t);
SELECT @id = Id FROM #claim;
DELETE #claim; INSERT #claim EXEC dbo.usp_LegacySyncQueue_Claim @MaxRows = 10, @LockSeconds = 600;
SET @t = CAST((SELECT COUNT(1) FROM #claim) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'a claimed row is not claimed again while locked', N'0', @t);
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySyncQueue_Complete @Id = @id, @Version = 1;
SET @t = CONCAT((SELECT RowsAffected FROM #rows), N' ', (SELECT CONCAT(COUNT(1), N'/', CASE WHEN MIN(LockedUntil) IS NULL THEN N'free' ELSE N'locked' END) FROM dbo.LegacySyncQueue WHERE Id = @id));
INSERT #r (CaseName, Expected, Actual) VALUES (N'Complete with an older version keeps the row and frees it (asked for again meanwhile)', N'0 1/free', @t);
DELETE #claim; INSERT #claim EXEC dbo.usp_LegacySyncQueue_Claim @MaxRows = 10, @LockSeconds = 600;
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySyncQueue_Complete @Id = @id, @Version = 2;
SET @t = CONCAT((SELECT RowsAffected FROM #rows), N' ', (SELECT COUNT(1) FROM dbo.LegacySyncQueue WHERE Id = @id));
INSERT #r (CaseName, Expected, Actual) VALUES (N'Complete with the claimed version removes the row', N'1 0', @t);

-- ===== Fail =====
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySyncQueue_Add @Kind = 1, @EntityId = @a;
DELETE #claim; INSERT #claim EXEC dbo.usp_LegacySyncQueue_Claim @MaxRows = 10, @LockSeconds = 600;
SELECT @id = Id FROM #claim;
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySyncQueue_Fail @Id = @id, @Version = 1, @Reason = N'e2e reason', @DelayMinutes = 5, @GiveUp = 0;
SET @t = (SELECT CONCAT(Attempts, N'/', Status, N'/', LastError, N'/', CASE WHEN NextAttemptAt > DATEADD(MINUTE, 4, SYSUTCDATETIME()) THEN N'later' ELSE N'soon' END, N'/', CASE WHEN LockedUntil IS NULL THEN N'free' ELSE N'locked' END) FROM dbo.LegacySyncQueue WHERE Id = @id);
INSERT #r (CaseName, Expected, Actual) VALUES (N'Fail: attempts 1, still waiting, the reason, the next try after the delay, freed', N'1/0/e2e reason/later/free', @t);
DELETE #claim; INSERT #claim EXEC dbo.usp_LegacySyncQueue_Claim @MaxRows = 10, @LockSeconds = 600;
SET @t = CAST((SELECT COUNT(1) FROM #claim) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'a failed row is not claimed before its next try', N'0', @t);
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySyncQueue_Add @Kind = 1, @EntityId = @a;
UPDATE dbo.LegacySyncQueue SET LockedUntil = DATEADD(MINUTE, 10, SYSUTCDATETIME()) WHERE Id = @id;
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySyncQueue_Fail @Id = @id, @Version = 1, @Reason = N'stale', @DelayMinutes = 60, @GiveUp = 1;
SET @t = (SELECT CONCAT(Attempts, N'/', Status, N'/', CASE WHEN LockedUntil IS NULL THEN N'free' ELSE N'locked' END) FROM dbo.LegacySyncQueue WHERE Id = @id);
INSERT #r (CaseName, Expected, Actual) VALUES (N'Fail of a row asked for again meanwhile only frees it (attempts 0 from the new Add)', N'0/0/free', @t);
DELETE #claim; INSERT #claim EXEC dbo.usp_LegacySyncQueue_Claim @MaxRows = 10, @LockSeconds = 600;
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySyncQueue_Fail @Id = @id, @Version = 2, @Reason = N'given up', @DelayMinutes = 60, @GiveUp = 1;
SET @t = (SELECT CONCAT(Attempts, N'/', Status) FROM dbo.LegacySyncQueue WHERE Id = @id);
INSERT #r (CaseName, Expected, Actual) VALUES (N'Fail with GiveUp: Status 1, kept for the administrator', N'1/1', @t);
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySyncQueue_Add @Kind = 1, @EntityId = @a;
SET @t = (SELECT CONCAT(SUM(CASE WHEN Status = 0 THEN 1 ELSE 0 END), N'/', SUM(CASE WHEN Status = 1 THEN 1 ELSE 0 END)) FROM dbo.LegacySyncQueue WHERE Kind = 1 AND EntityId = @a);
INSERT #r (CaseName, Expected, Actual) VALUES (N'Add after a give-up: the given-up row is replaced by a new waiting row', N'1/0', @t);
DELETE FROM dbo.LegacySyncQueue WHERE Kind = 1 AND EntityId = @a;

-- ===== AddPendingParishes =====
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySyncQueue_AddPendingParishes @DioceseId = @a;
SET @t = CONCAT((SELECT RowsAffected FROM #rows), N' ', (SELECT COUNT(1) FROM dbo.LegacySyncQueue WHERE Kind = 2 AND EntityId IN (@p1, @p2) AND Status = 0), N' ',
    (SELECT COUNT(1) FROM dbo.LegacySyncQueue WHERE Kind = 2 AND EntityId IN (@p3, @m1)));
INSERT #r (CaseName, Expected, Actual) VALUES (N'AddPendingParishes queues the unlinked main parishes only (not the linked one, not the mission parish)', N'2 2 0', @t);
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySyncQueue_AddPendingParishes @DioceseId = @a;
SET @t = CAST((SELECT RowsAffected FROM #rows) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'AddPendingParishes again adds nothing (already waiting)', N'0', @t);
DELETE FROM dbo.LegacySyncQueue WHERE Kind = 2 AND EntityId IN (@p1, @p2);

-- ===== GetRemovedUsers version 3: an account of a closed diocese =====
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess) VALUES (@a, N'acc@zzq.local', 0x01, N'Q', N'Queue', 1, 1, 0, 1);
SET @u = SCOPE_IDENTITY();
INSERT INTO dbo.LegacyUserXref (UserId, LegacyDioceseId, LegacySiteLoginId) VALUES (@u, 930001, 9301);
INSERT #removed EXEC dbo.usp_LegacySync_GetRemovedUsers @MaxRows = 100000;
SET @t = CAST((SELECT COUNT(1) FROM #removed WHERE LegacySiteLoginId = 9301) AS nvarchar(20));
UPDATE dbo.Diocese SET IsClosed = 1 WHERE Id = @a;
DELETE #removed; INSERT #removed EXEC dbo.usp_LegacySync_GetRemovedUsers @MaxRows = 100000;
SET @t = CONCAT(@t, N' ', (SELECT COUNT(1) FROM #removed WHERE LegacySiteLoginId = 9301));
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetRemovedUsers: an active account of an open diocese is not removed; of a closed diocese it is', N'0 1', @t);

-- ===== the claim over 100,000 waiting rows (90,000 due later, 10,000 due now) =====
INSERT INTO dbo.LegacySyncQueue (Kind, EntityId, NextAttemptAt)
SELECT 2, 2000000000 - n.n, CASE WHEN n.n % 10 = 0 THEN DATEADD(SECOND, -1, SYSUTCDATETIME()) ELSE DATEADD(HOUR, 1, SYSUTCDATETIME()) END
FROM (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_columns AS c1 CROSS JOIN sys.all_columns AS c2) AS n;
SET @start = SYSDATETIME();
DELETE #claim; INSERT #claim EXEC dbo.usp_LegacySyncQueue_Claim @MaxRows = 20, @LockSeconds = 600;
SET @ms = DATEDIFF(MILLISECOND, @start, SYSDATETIME());
SET @t = CONCAT((SELECT COUNT(1) FROM #claim), N' ', CASE WHEN @ms < 1000 THEN N'under 1 s' ELSE CONCAT(@ms, N' ms') END);
INSERT #r (CaseName, Expected, Actual) VALUES (N'Claim of 20 due rows among 100,000 waiting rows (IX_LegacySyncQueue_Due)', N'20 under 1 s', @t);
PRINT CONCAT(N'Claim over 100,000 rows took ', @ms, N' ms');

SELECT Seq, CaseName, Expected, Actual, Pass FROM #r ORDER BY Seq;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed FROM #r;

ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ Queue%') AS LeftDioceses, (SELECT COUNT(1) FROM dbo.Parish WHERE Code LIKE N'ZZQ%') AS LeftParishes,
    (SELECT COUNT(1) FROM dbo.LegacySyncQueue WHERE EntityId > 1999000000) AS LeftQueueRows;
