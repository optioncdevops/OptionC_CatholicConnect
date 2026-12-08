-- Two-session check of script 762 (Job Portal JP7), W7 session A; rows of db-test-762-race-setup.sql. Start together with db-test-762-race-session-b.sql.
--   W7 poster UA1 of unit 990871 opens the profile of US1 at a unit cap of 1 (the account cap left at 200) and holds the unit's lock for 10 seconds.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @UA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-u-ua1@example.invalid'), @US1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-u-us1@example.invalid');

-- the profile answers several result sets: printed, not captured
BEGIN TRANSACTION;
EXEC JobPortal.usp_TalentSearch_Manage @ActionId = 3, @AccountId = @UA1, @Id = @US1, @UnitViewsMax = 1;
PRINT N'W7 session A: profile opened at a unit cap of 1; holding for 10 seconds';
WAITFOR DELAY '00:00:10';
COMMIT TRANSACTION;
PRINT N'Session A: done.';
