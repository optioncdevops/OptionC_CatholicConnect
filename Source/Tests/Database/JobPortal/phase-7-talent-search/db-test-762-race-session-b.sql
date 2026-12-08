-- Two-session check of script 762 (Job Portal JP7), W7 session B; start together with db-test-762-race-session-a.sql. The call is made 3 seconds after the
-- start, while session A holds the unit's lock; PASS needs -14, a wait of at least 2 seconds and one opening of the unit.
--   W7 poster UA2 (the other poster of unit 990871, its own account cap untouched) opens US2 at a unit cap of 1 while A's opening is open: waits on the unit's
--      lock, then -14, so two posters of one unit cannot pass the unit cap together.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @T0 datetime2 = SYSDATETIME(), @Msg nvarchar(max), @Start datetime2(7), @Ms int, @Got int;
DECLARE @R TABLE (Seq int IDENTITY (1, 1), Result int);
DECLARE @UA2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-u-ua2@example.invalid'), @US2 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-u-us2@example.invalid');

WHILE SYSDATETIME() < DATEADD(SECOND, 3, @T0) WAITFOR DELAY '00:00:00.100';
SET @Start = SYSDATETIME();
INSERT INTO @R (Result) EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @UA2, @Id = @US2, @UnitViewsMax = 1;
SET @Ms = DATEDIFF(MILLISECOND, @Start, SYSDATETIME()); SET @Got = (SELECT Result FROM @R WHERE Seq = 1);
DECLARE @Views int = (SELECT COUNT(1) FROM JobPortal.TalentView WHERE UnitKind = 3 AND UnitId = 990871);
SET @Msg = CONCAT(CASE WHEN @Got = -14 AND @Ms >= 2000 AND @Views = 1 THEN N'PASS' ELSE N'FAIL' END,
                  N' W7 two posters of one unit at a unit cap of 1: the second waited ', @Ms, N' ms and answered ', @Got, N'; openings of the unit ', @Views);
PRINT @Msg;
