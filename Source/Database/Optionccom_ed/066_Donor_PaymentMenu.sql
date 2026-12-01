-- Menu entries of the MattMoney rework (Donor phase 9, contract v3, owner decisions 2026-11-30): the Admin's Payment Settings (MattMoney's
-- organisation id, the OrgKey and the accepted methods) under Settings, and the donor's saved cards and bank accounts under My Activities.
-- Objects: two seed rows of Donor.Menu_List (MERGE on RoleId, Menu_Id, as 003, 008 and 029):
--   Admin 225 'Payment Settings' /payment-settings (credit-card), child of 208 Settings;
--   Donor 316 'My Payment Methods' /payment-methods (wallet), child of 310 My Activities.
-- ActionIds: none. Indexes relied on: UX_Menu_List_RoleId_Menu_Id (003). Plan check: a seek on (RoleId, Menu_Id) per row.
-- Depends on: 003. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

MERGE Donor.Menu_List WITH (HOLDLOCK) AS target
USING (VALUES
    (2, 225, 208, 'Payment Settings', '/payment-settings', 'credit-card'),
    (3, 316, 310, 'My Payment Methods', '/payment-methods', 'wallet')
) AS source (RoleId, Menu_Id, M_P_Id, Menu_Name, Routing, Icons)
ON target.RoleId = source.RoleId AND target.Menu_Id = source.Menu_Id
WHEN MATCHED AND (target.M_P_Id <> source.M_P_Id OR target.Menu_Name <> source.Menu_Name OR target.Routing <> source.Routing
                  OR ISNULL(target.Icons, '') <> source.Icons OR target.IsDeleted <> 0 OR target.Live_Flag <> 1 OR target.Staging_Flag <> 1) THEN
    UPDATE SET target.M_P_Id = source.M_P_Id, target.Menu_Name = source.Menu_Name, target.Routing = source.Routing, target.Icons = source.Icons,
               target.IsDeleted = 0, target.Live_Flag = 1, target.Staging_Flag = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Menu_Id, M_P_Id, RoleId, Menu_Name, Routing, Live_Flag, Staging_Flag, IsDeleted, Icons)
    VALUES (source.Menu_Id, source.M_P_Id, source.RoleId, source.Menu_Name, source.Routing, 1, 1, 0, source.Icons);
GO
