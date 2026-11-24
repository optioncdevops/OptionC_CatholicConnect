-- Check of script 158 (Event.EventContact: the contacts picked for an event; Event.usp_Contact_Manage ActionIds 1, 3, 9, 10, 11) on optionccom_ed.
-- Run with sqlcmd -C -I -b -d optionccom_ed -i db-test-event-contact-link-158.sql -W ; every Ok column must be 1 and every "Result" row must show the expected value
-- printed before it. It adds two test contacts (e-mails zz.test158.*) and removes them and their link rows at the start and the end (the procedure rolls back any outer transaction on a refusal, so no outer transaction is used). (The procedure rolls back inside, so INSERT ... EXEC cannot capture its Result: the results are read from the output.)
SET NOCOUNT ON;

-- Schema checks (read only).
SELECT CAST(CASE WHEN OBJECT_ID(N'Event.EventContact', N'U') IS NOT NULL THEN 1 ELSE 0 END AS int) AS TableOk;
SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name = N'UX_Contact_OrgId_Email' AND is_unique = 1)
                  AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.Contact') AND name IN (N'UX_Contact_OrgId_EventId_Email', N'IX_Contact_EventId')) THEN 1 ELSE 0 END AS int) AS IndexesOk;
SELECT CAST(CASE WHEN NOT EXISTS (SELECT 1 FROM Event.Contact WHERE EventId IS NOT NULL) THEN 1 ELSE 0 END AS int) AS ObsoleteColumnUnusedOk;
SELECT CAST(CASE WHEN NOT EXISTS (SELECT 1 FROM Event.EventContact AS ec LEFT JOIN Event.Contact AS c ON c.Id = ec.ContactId AND c.OrgId = ec.OrgId WHERE c.Id IS NULL) THEN 1 ELSE 0 END AS int) AS LinkRowsHaveContactOfSameOrgOk;

DECLARE @Org int, @Event int, @OtherEvent int, @Cat int, @C1 int, @C2 int, @Ids nvarchar(max);

SELECT TOP (1) @Org = e.OrgId, @Event = e.Id FROM dbo.Event AS e WHERE e.IsDeleted = 0 AND EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = e.OrgId AND s.NodeId = 2) ORDER BY e.Id;
SELECT TOP (1) @OtherEvent = e.Id FROM dbo.Event AS e WHERE e.IsDeleted = 0 AND e.OrgId <> @Org ORDER BY e.Id;
SELECT TOP (1) @Cat = s.Id FROM Event.SupportData AS s WHERE s.OrgId = @Org AND s.NodeId = 2 ORDER BY s.Id;

DELETE FROM Event.EventContact WHERE ContactId IN (SELECT Id FROM Event.Contact WHERE Email LIKE N'zz.test158.%');
DELETE FROM Event.Contact WHERE Email LIKE N'zz.test158.%';

-- ActionId 1 has no event any more: two contacts are added (Result > 0 each), a third with the same e-mail as the second gives Result -1.
SELECT 'Add Contact 1: Result > 0' AS Step;
EXEC Event.usp_Contact_Manage @ActionId = 1, @ParishId = @Org, @UserId = 1, @FirstName = N'Zz Test', @LastName = N'One', @CategoryId = @Cat, @Company = N'Acme', @JobTitle = N'Chef', @Email = N'zz.test158.one@example.com', @Phone = N'9876543210';
SELECT 'Add Contact 2: Result > 0' AS Step;
EXEC Event.usp_Contact_Manage @ActionId = 1, @ParishId = @Org, @UserId = 1, @FirstName = N'Zz Test', @LastName = N'Two', @CategoryId = @Cat, @Company = N'Acme', @JobTitle = N'Cook', @Email = N'zz.test158.two@example.com', @Phone = N'9876543210';
SELECT 'Add duplicate e-mail: Result -1' AS Step;
EXEC Event.usp_Contact_Manage @ActionId = 1, @ParishId = @Org, @UserId = 1, @FirstName = N'Zz Test', @LastName = N'Dup', @CategoryId = @Cat, @Company = N'Acme', @JobTitle = N'Cook', @Email = N'zz.test158.two@example.com', @Phone = N'9876543210';
SELECT @C1 = Id FROM Event.Contact WHERE OrgId = @Org AND Email = N'zz.test158.one@example.com';
SELECT @C2 = Id FROM Event.Contact WHERE OrgId = @Org AND Email = N'zz.test158.two@example.com';
SELECT CAST(CASE WHEN @C1 > 0 AND @C2 > 0 AND EventId IS NULL THEN 1 ELSE 0 END AS int) AS AddWithoutEventOk FROM Event.Contact WHERE Id = @C1;

-- ActionId 11: replace the picks with two contacts, then read them back with ActionId 10 (ordered by first name, last name, id: One, Two).
SET @Ids = CONCAT(@C2, N',', @C1);
SELECT 'Replace with two contacts: Result 1' AS Step;
EXEC Event.usp_Contact_Manage @ActionId = 11, @ParishId = @Org, @UserId = 1, @EventId = @Event, @ContactIds = @Ids;
SELECT CAST(CASE WHEN (SELECT COUNT(1) FROM Event.EventContact WHERE EventId = @Event AND ContactId IN (@C1, @C2)) = 2 THEN 1 ELSE 0 END AS int) AS ReplaceOk;
SELECT 'ActionId 10: One then Two' AS Step;
EXEC Event.usp_Contact_Manage @ActionId = 10, @ParishId = @Org, @EventId = @Event;

-- Replace with one contact: the other link row goes.
SET @Ids = CAST(@C1 AS nvarchar(20));
SELECT 'Replace with one contact: Result 1' AS Step;
EXEC Event.usp_Contact_Manage @ActionId = 11, @ParishId = @Org, @UserId = 1, @EventId = @Event, @ContactIds = @Ids;
SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM Event.EventContact WHERE EventId = @Event AND ContactId = @C1) AND NOT EXISTS (SELECT 1 FROM Event.EventContact WHERE EventId = @Event AND ContactId = @C2) THEN 1 ELSE 0 END AS int) AS ReplaceRemovesOthersOk;

-- Refusals change nothing: an event of another organisation (-3), a contact that is not of the organisation (-4), more than 50 contacts (-5).
SELECT 'Event of another organisation: Result -3 (skipped when there is only one organisation)' AS Step;
EXEC Event.usp_Contact_Manage @ActionId = 11, @ParishId = @Org, @UserId = 1, @EventId = @OtherEvent, @ContactIds = @Ids;
SELECT 'Unknown contact: Result -4' AS Step;
EXEC Event.usp_Contact_Manage @ActionId = 11, @ParishId = @Org, @UserId = 1, @EventId = @Event, @ContactIds = N'2147483000';
SET @Ids = (SELECT STRING_AGG(CAST(v.n AS nvarchar(20)), N',') FROM (SELECT TOP (51) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) AS v);
SELECT 'Fifty-one contacts: Result -5' AS Step;
EXEC Event.usp_Contact_Manage @ActionId = 11, @ParishId = @Org, @UserId = 1, @EventId = @Event, @ContactIds = @Ids;
SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM Event.EventContact WHERE EventId = @Event AND ContactId = @C1) THEN 1 ELSE 0 END AS int) AS RefusalsChangeNothingOk;

-- ActionId 10 for an event of another organisation: no row.
SELECT 'ActionId 10 for an event of another organisation: no row' AS Step;
EXEC Event.usp_Contact_Manage @ActionId = 10, @ParishId = @Org, @EventId = @OtherEvent;

-- ActionId 9 (public list) reads through the link table: the public event row (if the event is public), then its contacts, never the id.
SELECT 'ActionId 9: public event row (if public), then the picked contacts' AS Step;
EXEC Event.usp_Contact_Manage @ActionId = 9, @EventId = @Event;

-- ActionId 3 removes the link rows with the contact; an empty list clears the picks.
SELECT 'Delete Contact 1: Result 1' AS Step;
EXEC Event.usp_Contact_Manage @ActionId = 3, @ParishId = @Org, @UserId = 1, @Id = @C1;
SELECT CAST(CASE WHEN NOT EXISTS (SELECT 1 FROM Event.EventContact WHERE ContactId = @C1) AND NOT EXISTS (SELECT 1 FROM Event.Contact WHERE Id = @C1) THEN 1 ELSE 0 END AS int) AS DeleteRemovesLinksOk;
SELECT 'Empty list: Result 1' AS Step;
EXEC Event.usp_Contact_Manage @ActionId = 11, @ParishId = @Org, @UserId = 1, @EventId = @Event, @ContactIds = N'';

DELETE FROM Event.EventContact WHERE ContactId IN (SELECT Id FROM Event.Contact WHERE Email LIKE N'zz.test158.%');
DELETE FROM Event.Contact WHERE Email LIKE N'zz.test158.%';
SELECT CAST(CASE WHEN NOT EXISTS (SELECT 1 FROM Event.Contact WHERE Email LIKE N'zz.test158.%') THEN 1 ELSE 0 END AS int) AS CleanedUpOk;
