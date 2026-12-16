-- Scratch-database check of script 930 (CFR Sync history ActionId 6 and @PendingOnly of ActionId 3). NOT for a real database: run stub first.
-- 1) create an empty scratch database  2) sqlcmd -C -I -b -d <scratch> -i db-test-930-scratch-stub.sql  3) sqlcmd -C -I -b -d <scratch> -i ..\..\..\..\Database\2.Script\930_ParishAcutis_CfrSync_HistoryAndPending.sql (twice)  4) sqlcmd -C -I -d <scratch> -i this file. Expected result is in each PRINT line.
CREATE TABLE dbo.UserDetails (Id int PRIMARY KEY, PasswordEncrypted varbinary(200) NULL);
GO
CREATE FUNCTION dbo.fn_PasswordDecrypt (@v varbinary(200)) RETURNS nvarchar(100) AS BEGIN RETURN N'x'; END
GO
INSERT dbo.UserDetails (Id) VALUES (101),(102),(103),(201);
DECLARE @run uniqueidentifier = NEWID();
INSERT ParishAcutis.CfrSyncAudit (RunId, EntityType, EntityId, Identifier, DisplayName, Success, Outcome, ErrorCode, ErrorMessage, ProcessedDate, DryRun) VALUES
 (@run,'Diocese',1,'1',N'Diocese One',1,'Created',NULL,NULL,'2026-12-01T10:00:00',0),
 (@run,'DioceseUser',101,'101',N'User 101',1,'Created',NULL,NULL,'2026-12-01T10:00:01',0),
 (@run,'DioceseUser',102,'102',N'User 102',0,NULL,'VALIDATION_FAILED',N'Email is not valid.','2026-12-01T10:00:02',0),
 (@run,'DioceseUser',103,'103',N'User 103',0,'Skipped',NULL,N'Skipped: Email Is Missing.','2026-12-01T10:00:03',0),
 (@run,'DioceseUser',101,'101',N'User 101',1,'NoChange',NULL,NULL,'2026-12-02T09:00:00',1),
 (@run,'ParishUser',900,'900',N'Parish user',1,'Created',NULL,NULL,'2026-12-03T09:00:00',0);
GO
PRINT '--- A3 pending only, scope One, diocese 1 (expect 102,103 only)';
EXEC ParishAcutis.usp_CfrSync_Manage @ActionId=3, @Kind=1, @Scope=2, @EntityId=1, @IncludeUsers=1, @PendingOnly=1, @BatchSize=25;
PRINT '--- A3 normal, scope One, diocese 1 (expect diocese 1 + 101,102,103)';
EXEC ParishAcutis.usp_CfrSync_Manage @ActionId=3, @Kind=1, @Scope=2, @EntityId=1, @IncludeUsers=1, @PendingOnly=0, @BatchSize=25;
PRINT '--- A6 kind 1 all (expect 4 rows newest first, total 4: no dry run, no ParishUser)';
EXEC ParishAcutis.usp_CfrSync_Manage @ActionId=6, @Kind=1, @PageNumber=1, @PageSize=10;
PRINT '--- A6 status failed (expect 102, total 1)';
EXEC ParishAcutis.usp_CfrSync_Manage @ActionId=6, @Kind=1, @StatusId=2, @PageNumber=1, @PageSize=10;
PRINT '--- A6 status skipped (expect 103)';
EXEC ParishAcutis.usp_CfrSync_Manage @ActionId=6, @Kind=1, @StatusId=3, @PageNumber=1, @PageSize=10;
PRINT '--- A6 status synced + type DioceseUser (expect 101 only: dry row excluded)';
EXEC ParishAcutis.usp_CfrSync_Manage @ActionId=6, @Kind=1, @StatusId=1, @EntityTypeId=4, @PageNumber=1, @PageSize=10;
PRINT '--- A6 search "valid" (expect 102 via message), sort DisplayName asc, page size 2 page 2 of all';
EXEC ParishAcutis.usp_CfrSync_Manage @ActionId=6, @Kind=1, @Search=N'valid', @PageNumber=1, @PageSize=10;
EXEC ParishAcutis.usp_CfrSync_Manage @ActionId=6, @Kind=1, @SortBy=N'DisplayName', @SortDescending=0, @PageNumber=2, @PageSize=2;
PRINT '--- A6 kind 2 (expect the parish user)';
EXEC ParishAcutis.usp_CfrSync_Manage @ActionId=6, @Kind=2, @PageNumber=1, @PageSize=10;
PRINT '--- A6 sort status desc';
EXEC ParishAcutis.usp_CfrSync_Manage @ActionId=6, @Kind=1, @SortBy=N'Status', @SortDescending=1, @PageNumber=1, @PageSize=10;
PRINT '--- unknown action';
EXEC ParishAcutis.usp_CfrSync_Manage @ActionId=7;

