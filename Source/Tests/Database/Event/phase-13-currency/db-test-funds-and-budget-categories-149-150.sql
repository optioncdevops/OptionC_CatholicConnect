-- Check of scripts 149 and 150 on optionccom_ed (funds raised on the dashboard card, budget categories as cost types). Read only: it changes nothing.
-- Run with sqlcmd -C -I -b -d optionccom_ed -i db-test-funds-and-budget-categories-149-150.sql ; every Ok column must be 1.
SET NOCOUNT ON;
-- 149: the dashboard card counts the cash sponsorships.
SELECT CAST(CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Dashboard_Get')) LIKE N'%ISNULL(sp.Total, 0)%' THEN 1 ELSE 0 END AS int) AS DashboardCountsSponsorsOk;
-- 150: the node range, the menu entry and the two procedures.
SELECT CAST(CASE WHEN definition LIKE N'%[[]NodeId]<=(9)%' THEN 1 ELSE 0 END AS int) AS NodeRangeOk FROM sys.check_constraints WHERE name = N'CK_SupportData_NodeId';
SELECT CAST(CASE WHEN COUNT(*) = 1 THEN 1 ELSE 0 END AS int) AS MenuEntryOk FROM Event.ModuleFeature WHERE Id = 42 AND RoutePath = N'/budget-categories' AND IsActive = 1;
SELECT CAST(CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_SupportData_Manage')) LIKE N'%(9, N''Venue'')%' AND OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_SupportData_Manage')) LIKE N'%1, 2, 3, 4, 5, 6, 7, 8, 9)%' THEN 1 ELSE 0 END AS int) AS SupportDataKnowsNode9Ok;
SELECT CAST(CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Budget_Manage')) NOT LIKE N'%NodeId = 2%' AND OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Budget_Manage')) LIKE N'%NodeId = 9%' THEN 1 ELSE 0 END AS int) AS BudgetUsesNode9Ok;
-- No budget line points at an event category any more.
SELECT CAST(CASE WHEN NOT EXISTS (SELECT 1 FROM Event.Budget AS b INNER JOIN Event.SupportData AS c ON c.Id = b.CategoryId WHERE c.NodeId <> 9) THEN 1 ELSE 0 END AS int) AS BudgetCategoriesAllNode9Ok;
-- The funds of an event (QueryText.EventFunds), shown for the demo event: donations, cash sponsorships, target.
SELECT ISNULL((SELECT SUM(d.Amount) FROM Event.Donation AS d WHERE d.EventId = 203481), 0) AS DonationAmount,
       ISNULL((SELECT SUM(s.Amount) FROM Event.Sponsor AS s WHERE s.EventId = 203481 AND s.IsDeleted = 0 AND s.DonationType = 1), 0) AS SponsorshipAmount, e.TargetAmount
FROM dbo.Event AS e WHERE e.Id = 203481;
