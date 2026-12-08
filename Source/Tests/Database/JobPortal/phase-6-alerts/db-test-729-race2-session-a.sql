-- W2 session A (two-session test of script 729, D6-8 point 1): takes the lease as holder WA inside an open transaction and holds it 10 seconds, then commits.
-- Start it, then within 2 seconds db-test-729-race2-session-b.sql.

SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @R TABLE (Result int);
DECLARE @Msg nvarchar(200);
BEGIN TRANSACTION;
INSERT INTO @R EXEC JobPortal.usp_AlertRun_Manage @ActionId = 1, @Name = 'JobPortalWorker', @Holder = 'WA', @LeaseMinutes = 10;
SET @Msg = CONCAT(N'W2 A took the lease: ', (SELECT Result FROM @R), N'; holding 10 s');
PRINT @Msg;
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;
PRINT N'W2 A committed';
