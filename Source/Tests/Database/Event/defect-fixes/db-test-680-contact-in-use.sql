-- D70 check of script 680 (optionccom_ed): deleting a contact assigned to a checklist task answers -4 and keeps the contact and its event links. Everything runs in a transaction that is rolled back.
-- Replace @Contact / @Org with a contact of an organisation and use any existing checklist task id.
﻿SET NOCOUNT ON;
DECLARE @Task int, @Contact int = 309, @Org int = 2150, @Before int;
SELECT TOP 1 @Task = Id, @Before = AssignedContactId FROM Event.ChecklistTask ORDER BY Id DESC;
PRINT CONCAT('task ', @Task);
BEGIN TRAN;
UPDATE Event.ChecklistTask SET AssignedContactId = @Contact WHERE Id = @Task;
PRINT '--- contact assigned to a task (expect Result -4, contact kept)';
EXEC Event.usp_Contact_Manage @ActionId=3, @ParishId=@Org, @Id=@Contact;
SELECT COUNT(1) AS ContactStillThere FROM Event.Contact WHERE Id=@Contact;
SELECT COUNT(1) AS EventLinksStillThere FROM Event.EventContact WHERE ContactId=@Contact;
IF @@TRANCOUNT > 0 ROLLBACK;
SELECT AssignedContactId AS TaskContactAfterRollback, @Before AS Original FROM Event.ChecklistTask WHERE Id=@Task;
