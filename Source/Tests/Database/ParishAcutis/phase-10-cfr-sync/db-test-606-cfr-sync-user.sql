-- Check of script 606 (ParishAcutis.usp_CfrSyncUser_Manage): run against optionccom_parish; everything is rolled back.
-- Expected: user 325 (a diocese user of an enabled diocese) is listed after its e-mail hash changes and when it has no state row, a failure hides it until NextAttemptAt, and the table keeps 1 row for it.
-- Pick any DioceseUser id that has a state row (this file uses 325 from the development database); change it if it does not exist.
SET NOCOUNT ON;
BEGIN TRAN;
-- 1) simulate an e-mail change of user 325 (the state keeps the old hash)
UPDATE ParishAcutis.CfrSyncUserState SET EmailHash = HASHBYTES('SHA2_256', N'old@example.org') WHERE EntityType = 'DioceseUser' AND EntityId = 325;
PRINT 'after e-mail change:';
EXEC ParishAcutis.usp_CfrSyncUser_Manage @ActionId = 1, @Kind = 1, @BatchSize = 5, @MaxAttempts = 6;
-- 2) simulate a brand new user: remove its state row
DELETE ParishAcutis.CfrSyncUserState WHERE EntityType = 'DioceseUser' AND EntityId = 325;
PRINT 'new user (no state):';
EXEC ParishAcutis.usp_CfrSyncUser_Manage @ActionId = 1, @Kind = 1, @BatchSize = 5, @MaxAttempts = 6;
-- 3) a failed push: backoff, not listed again at once
EXEC ParishAcutis.usp_CfrSyncUser_Manage @ActionId = 2, @EntityTypeId = 4, @EntityId = 325, @Success = 0, @Attempts = 0, @DelayMinutes = 5;
PRINT 'after a failure (waits 5 minutes):';
EXEC ParishAcutis.usp_CfrSyncUser_Manage @ActionId = 1, @Kind = 1, @BatchSize = 5, @MaxAttempts = 6;
SELECT EntityType, EntityId, Status, Attempts, NextAttemptAt FROM ParishAcutis.CfrSyncUserState WHERE EntityId = 325 AND EntityType = 'DioceseUser';
-- 4) success
EXEC ParishAcutis.usp_CfrSyncUser_Manage @ActionId = 2, @EntityTypeId = 4, @EntityId = 325, @Success = 1, @Attempts = 1, @DelayMinutes = 5;
PRINT 'after success:';
EXEC ParishAcutis.usp_CfrSyncUser_Manage @ActionId = 1, @Kind = 1, @BatchSize = 5, @MaxAttempts = 6;
ROLLBACK;
