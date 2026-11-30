-- Check of script 601 (ParishAcutis.CfrSyncQueue, usp_CfrSyncQueue_Manage ActionId 1 to 7, the "CFR Sync Queue" menu feature 16) on a database that has scripts up to 600 (a scratch copy of
-- optionccom_parish, for example optionccom_parish_local). It creates its own diocese, main parish and mission. Everything runs in one transaction that is
-- rolled back; nothing is kept. A failed expectation raises an error (exit code <> 0 with sqlcmd -b).
-- Run: sqlcmd -S ".\SQLEXPRESS" -E -C -I -b -d optionccom_parish_local -i db-test-601-cfr-sync-queue.sql
-- ActionId 6 returns two result sets (a page, then the total count), which T-SQL cannot capture, so it is run with EXEC and read by eye.
SET NOCOUNT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    -- Fictional fixtures (names start with "CfrQueueTest-"): one diocese, one main parish and one mission of it.
    DECLARE @Tag nvarchar(40) = N'CfrQueueTest-' + LEFT(CONVERT(nvarchar(36), NEWID()), 8);
    DECLARE @Key nvarchar(10) = N'Q' + LEFT(CONVERT(nvarchar(36), NEWID()), 8);
    DECLARE @Country int = (SELECT TOP (1) Id FROM dbo.Country ORDER BY Id);
    DECLARE @State int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = @Country ORDER BY Id);
    IF @Country IS NULL THROW 51000, 'No country to test with.', 1;
    INSERT INTO dbo.Diocese (Name, IsClosed, IsDeleted, CreatedAt) VALUES (@Tag + N' D', 0, 0, SYSUTCDATETIME());
    DECLARE @Diocese int = CAST(SCOPE_IDENTITY() AS int);
    INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, AddressLine1, City, ZipCode, CountryId, StateId, Mobile, Email, Website, StartedOn, EstablishedOn, IsDeleted, CreatedAt, IsMemberRegistrationEnabled)
    VALUES (@Diocese, NULL, @Key + N'P', @Tag + N' P', N'Patron', N'2 Church Road', N'Shelbyville', N'54321', @Country, @State, N'555-0202', @Tag + N'-p@example.org', N'https://p.example.org', '2000-01-01', '2000-01-01', 0, SYSUTCDATETIME(), 0);
    DECLARE @Parish int = CAST(SCOPE_IDENTITY() AS int);
    INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, AddressLine1, City, ZipCode, CountryId, StateId, Mobile, Email, Website, StartedOn, EstablishedOn, IsDeleted, CreatedAt, IsMemberRegistrationEnabled)
    VALUES (@Diocese, @Parish, @Key + N'M', @Tag + N' M', N'Patron', N'2 Church Road', N'Shelbyville', N'54321', @Country, @State, N'555-0203', @Tag + N'-m@example.org', N'https://m.example.org', '2000-01-01', '2000-01-01', 0, SYSUTCDATETIME(), 0);
    DECLARE @Mission int = CAST(SCOPE_IDENTITY() AS int);

    DECLARE @R TABLE (RowsAffected int);
    DECLARE @Rows int;

    -- 1 add: a new row; again: the same row gets Version 2 (one waiting row per parish); an unknown parish: 0; a mission is queued as its main parish.
    INSERT INTO @R EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 1, @ParishId = @Parish, @RequestedBy = 1;
    SELECT @Rows = RowsAffected FROM @R; DELETE FROM @R;
    IF @Rows <> 1 OR (SELECT COUNT(*) FROM ParishAcutis.CfrSyncQueue WHERE ParishId = @Parish AND Status = 0) <> 1 THROW 51001, 'Add: one waiting row expected.', 1;

    INSERT INTO @R EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 1, @ParishId = @Parish, @RequestedBy = 1;
    DELETE FROM @R;
    IF (SELECT COUNT(*) FROM ParishAcutis.CfrSyncQueue WHERE ParishId = @Parish AND Status = 0) <> 1 OR (SELECT Version FROM ParishAcutis.CfrSyncQueue WHERE ParishId = @Parish AND Status = 0) <> 2
        THROW 51002, 'Add again: still one waiting row, Version 2.', 1;

    INSERT INTO @R EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 1, @ParishId = -1, @RequestedBy = 1;
    SELECT @Rows = RowsAffected FROM @R; DELETE FROM @R;
    IF @Rows <> 0 THROW 51003, 'Add: an unknown parish answers 0.', 1;

    IF @Mission IS NOT NULL
    BEGIN
        INSERT INTO @R EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 1, @ParishId = @Mission, @RequestedBy = 1;
        DELETE FROM @R;
        IF EXISTS (SELECT 1 FROM ParishAcutis.CfrSyncQueue WHERE ParishId = @Mission) OR (SELECT Version FROM ParishAcutis.CfrSyncQueue WHERE ParishId = @Parish AND Status = 0) <> 3
            THROW 51004, 'Add: a mission is queued as its main parish.', 1;
    END

    -- 3 claim: the row is due now; claimed once, a second claim takes nothing while the lock lasts.
    DECLARE @Claim TABLE (Id bigint, ParishId int, Version int, Attempts int);
    INSERT INTO @Claim EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 3, @MaxRows = 1000, @LockSeconds = 600;
    IF NOT EXISTS (SELECT 1 FROM @Claim WHERE ParishId = @Parish) THROW 51005, 'Claim: the due row is claimed.', 1;
    DECLARE @QueueId bigint = (SELECT Id FROM @Claim WHERE ParishId = @Parish), @Version int = (SELECT Version FROM @Claim WHERE ParishId = @Parish);
    DELETE FROM @Claim;
    INSERT INTO @Claim EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 3, @MaxRows = 1000, @LockSeconds = 600;
    IF EXISTS (SELECT 1 FROM @Claim WHERE ParishId = @Parish) THROW 51006, 'Claim: a claimed row is not taken twice.', 1;

    -- 5 fail: Attempts 1, the next try later, still waiting; a stale version only frees the row.
    INSERT INTO @R EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 5, @Id = @QueueId, @Version = @Version, @Reason = N'Test', @DelayMinutes = 5, @GiveUp = 0;
    SELECT @Rows = RowsAffected FROM @R; DELETE FROM @R;
    IF @Rows <> 1 OR (SELECT Attempts FROM ParishAcutis.CfrSyncQueue WHERE Id = @QueueId) <> 1 OR (SELECT NextAttemptAt FROM ParishAcutis.CfrSyncQueue WHERE Id = @QueueId) <= SYSUTCDATETIME()
        THROW 51007, 'Fail: Attempts 1 and a later next attempt.', 1;
    INSERT INTO @R EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 5, @Id = @QueueId, @Version = 99, @Reason = N'Stale', @DelayMinutes = 5, @GiveUp = 0;
    SELECT @Rows = RowsAffected FROM @R; DELETE FROM @R;
    IF @Rows <> 0 OR (SELECT Attempts FROM ParishAcutis.CfrSyncQueue WHERE Id = @QueueId) <> 1 THROW 51008, 'Fail: a stale version changes nothing.', 1;

    -- 5 fail with give up, then 7 requeue: only a given-up row is requeued; a second request is refused while a waiting row exists.
    INSERT INTO @R EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 5, @Id = @QueueId, @Version = @Version, @Reason = N'Test', @DelayMinutes = 60, @GiveUp = 1;
    DELETE FROM @R;
    IF (SELECT Status FROM ParishAcutis.CfrSyncQueue WHERE Id = @QueueId) <> 1 THROW 51009, 'Fail: given up is Status 1.', 1;
    INSERT INTO @R EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 7, @Id = @QueueId, @RequestedBy = 1;
    SELECT @Rows = RowsAffected FROM @R; DELETE FROM @R;
    IF @Rows <> 1 OR (SELECT Status FROM ParishAcutis.CfrSyncQueue WHERE Id = @QueueId) <> 0 OR (SELECT Attempts FROM ParishAcutis.CfrSyncQueue WHERE Id = @QueueId) <> 0
        THROW 51010, 'Requeue: waiting again with Attempts 0.', 1;
    INSERT INTO @R EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 7, @Id = @QueueId, @RequestedBy = 1;
    SELECT @Rows = RowsAffected FROM @R; DELETE FROM @R;
    IF @Rows <> 0 THROW 51011, 'Requeue: a waiting row is not a given-up row.', 1;

    -- 6 list (read by eye) and 4 complete: removed when the version matches; kept and freed when somebody asked again meanwhile.
    EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 6, @StatusId = 0, @Search = NULL, @SortBy = N'ParishName', @SortDescending = 0, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @R EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 4, @Id = @QueueId, @Version = 99;
    SELECT @Rows = RowsAffected FROM @R; DELETE FROM @R;
    IF @Rows <> 0 OR NOT EXISTS (SELECT 1 FROM ParishAcutis.CfrSyncQueue WHERE Id = @QueueId) THROW 51012, 'Complete: a stale version keeps the row.', 1;
    DECLARE @Current int = (SELECT Version FROM ParishAcutis.CfrSyncQueue WHERE Id = @QueueId);
    INSERT INTO @R EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 4, @Id = @QueueId, @Version = @Current;
    SELECT @Rows = RowsAffected FROM @R; DELETE FROM @R;
    IF @Rows <> 1 OR EXISTS (SELECT 1 FROM ParishAcutis.CfrSyncQueue WHERE Id = @QueueId) THROW 51013, 'Complete: the matching version removes the row.', 1;

    -- 2 add pending: runs (the number depends on the data); an unknown ActionId ends in an error.
    INSERT INTO @R EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 2, @RequestedBy = 1;
    DELETE FROM @R;
    BEGIN TRY
        EXEC ParishAcutis.usp_CfrSyncQueue_Manage @ActionId = 99;
        THROW 51014, 'An unknown ActionId must fail.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 50001 THROW;
    END CATCH

    -- The menu feature and the right of role 1.
    IF NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature WHERE Id = 16 AND RoutePath = N'/cfr-sync-queue') THROW 51015, 'Feature 16 is missing.', 1;
    IF EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1) AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight WHERE RoleId = 1 AND FeatureId = 16 AND AccessRight = 1)
        THROW 51016, 'Role 1 has no Read/Write right on feature 16.', 1;

    PRINT 'db-test-601: all checks passed (rolled back).';
    ROLLBACK TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH
