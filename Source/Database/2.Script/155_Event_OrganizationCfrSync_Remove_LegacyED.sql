-- Event: the CFR sync of script 154 moves to the Donor service (owner decision 2026-11-20: the screen is Administration > Organizations of the Donor app, which belongs to the
-- Donor API; the new objects are Donor.OrganizationCfr, Donor.CfrSyncAudit and Donor.usp_CfrSync_Manage of Optionccom_ed/039_Donor_OrganizationCfrSync.sql). Script 154 stays as
-- history: an applied script is never edited.
-- What this script does, in this order, and only on optionccom_ed:
--   1. stops with an error when Donor.OrganizationCfr or Donor.CfrSyncAudit does not exist yet (apply Optionccom_ed/039 first), so no row is ever lost
--   2. copies the rows that exist in Event.OrganizationCfr and Event.CfrSyncAudit into the Donor tables (a flag row only when the Donor table has none for that organisation, an audit
--      row only when the Donor table has no row with the same RunId, EntityType and Identifier); these are real pushes to CFR.Sync, so the Donor tab shows them as synced
--   3. drops Event.usp_CfrSync_Manage (no data)
--   4. drops Event.CfrSyncAudit and Event.OrganizationCfr only when they are empty; a table that still holds rows is kept and a message says so (never a silent loss)
-- Re-runnable: every step is guarded. No secrets, no personal data.
GO

IF OBJECT_ID(N'Donor.OrganizationCfr', N'U') IS NULL OR OBJECT_ID(N'Donor.CfrSyncAudit', N'U') IS NULL
    THROW 50002, 'Apply Optionccom_ed/039_Donor_OrganizationCfrSync.sql before this script: the Donor CFR tables do not exist.', 1;
GO

IF OBJECT_ID(N'Event.OrganizationCfr', N'U') IS NOT NULL
    INSERT INTO Donor.OrganizationCfr (OrgId, IsEnabled, UpdatedBy, UpdatedAt)
    SELECT e.OrgId, e.IsEnabled, e.UpdatedBy, e.UpdatedAt
    FROM Event.OrganizationCfr AS e
    WHERE NOT EXISTS (SELECT 1 FROM Donor.OrganizationCfr AS d WHERE d.OrgId = e.OrgId);
GO

IF OBJECT_ID(N'Event.CfrSyncAudit', N'U') IS NOT NULL
    INSERT INTO Donor.CfrSyncAudit (RunId, EntityType, OrgId, Identifier, DisplayName, Success, Outcome, ErrorMessage, ProcessedDate)
    SELECT e.RunId, e.EntityType, e.OrgId, e.Identifier, e.DisplayName, e.Success, e.Outcome, e.ErrorMessage, e.ProcessedDate
    FROM Event.CfrSyncAudit AS e
    WHERE NOT EXISTS (SELECT 1 FROM Donor.CfrSyncAudit AS d WHERE d.RunId = e.RunId AND d.EntityType = e.EntityType AND d.Identifier = e.Identifier AND d.OrgId = e.OrgId)
    ORDER BY e.Id;
GO

IF OBJECT_ID(N'Event.usp_CfrSync_Manage', N'P') IS NOT NULL
    DROP PROCEDURE Event.usp_CfrSync_Manage;
GO

IF OBJECT_ID(N'Event.CfrSyncAudit', N'U') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM Event.CfrSyncAudit)
        PRINT 'Event.CfrSyncAudit still holds rows (already copied to Donor.CfrSyncAudit): the table is kept; drop it by hand once the owner agrees.';
    ELSE
        DROP TABLE Event.CfrSyncAudit;
END
GO

IF OBJECT_ID(N'Event.OrganizationCfr', N'U') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM Event.OrganizationCfr)
        PRINT 'Event.OrganizationCfr still holds rows (already copied to Donor.OrganizationCfr): the table is kept; drop it by hand once the owner agrees.';
    ELSE
        DROP TABLE Event.OrganizationCfr;
END
GO
