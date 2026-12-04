-- D75 check of script 683 (optionccom_ed): a Status that only a DELETED event still points at can be deleted; a LIVE event still blocks it. Each case runs in a transaction that is rolled back
-- (the procedure may roll back the outer transaction itself on a refusal, so the final ROLLBACK is guarded).
SET NOCOUNT ON;
DECLARE @DeletedEvent int, @LiveEvent int, @Org int, @Status int, @LiveOrg int;
SELECT TOP 1 @DeletedEvent = e.Id, @Org = e.OrgId FROM dbo.Event AS e WHERE e.IsDeleted = 1 ORDER BY e.Id DESC;
SELECT TOP 1 @LiveEvent = e.Id, @LiveOrg = e.OrgId FROM dbo.Event AS e WHERE e.IsDeleted = 0 ORDER BY e.Id DESC;
PRINT CONCAT('deleted event ', @DeletedEvent, ' (org ', @Org, '), live event ', @LiveEvent, ' (org ', @LiveOrg, ')');

PRINT '--- 1. status used only by a deleted event (expect Result 1 and the event moved to another status)';
BEGIN TRAN;
INSERT INTO Event.SupportData (OrgId, NodeId, Name) VALUES (@Org, 4, N'QA D75 Status');
SET @Status = SCOPE_IDENTITY();
UPDATE dbo.Event SET StatusId = @Status WHERE Id = @DeletedEvent;
EXEC Event.usp_SupportData_Manage @ActionId = 3, @ParishId = @Org, @NodeId = 4, @Id = @Status;
SELECT COUNT(1) AS StatusStillThere FROM Event.SupportData WHERE Id = @Status;
SELECT StatusId AS DeletedEventStatusNow, @Status AS TheDeletedStatus FROM dbo.Event WHERE Id = @DeletedEvent;
IF @@TRANCOUNT > 0 ROLLBACK;

PRINT '--- 2. status used by a live event (expect Result -4, nothing deleted)';
BEGIN TRAN;
INSERT INTO Event.SupportData (OrgId, NodeId, Name) VALUES (@LiveOrg, 4, N'QA D75 Status');
SET @Status = SCOPE_IDENTITY();
UPDATE dbo.Event SET StatusId = @Status WHERE Id = @LiveEvent;
EXEC Event.usp_SupportData_Manage @ActionId = 3, @ParishId = @LiveOrg, @NodeId = 4, @Id = @Status;
IF @@TRANCOUNT > 0 ROLLBACK;
SELECT COUNT(1) AS LeftOverRows FROM Event.SupportData WHERE Name = N'QA D75 Status';
