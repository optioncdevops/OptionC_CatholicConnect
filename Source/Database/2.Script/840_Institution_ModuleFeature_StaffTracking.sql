-- =============================================================================================================
-- Script      : 840_Institution_ModuleFeature_StaffTracking.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN5 (Doc/Migration/Institution/README.md decision IN9: "the Admin gives a staff member access to chosen modules, for example the school
--               secretary keeps Safe Environment and Licences"; phase decision T5): two grantable features of the staff tracking that have no sidebar entry of their own.
--                 11 Safe Environment              the Safe Environment tab of Staff Details (Institution API SafeEnvironment controller).
--                 12 Licences And Certifications   the Licences And Certifications and Catechist Certification tabs (StaffCredential controller).
--               Kind 2 under Staff (3) with no RoutePath: the app's buildNav draws a Kind 2 entry only under a Kind 1 entry without a route, so neither appears in the
--               sidebar; the Access tab (828 reads every grantable, active feature) offers both with View / Manage. Role History, Recognition and Exit stay on Staff (3);
--               Compliance Renewals is feature 6 (817, route /compliance-renewals, already grantable).
--               Default rights: Institution Admin Read/Write on 11 and 12; Staff nothing (the Admin gives access per person, IN9). A default that already exists is left.
-- Indexes     : PK_ModuleFeature, UX_ModuleRight_InstitutionId_PortalRole_FeatureId (817).
-- Depends on  : 817_Institution_ModuleFeature.sql.
-- Re-runnable : yes (MERGE, INSERT ... WHERE NOT EXISTS). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

MERGE Institution.ModuleFeature AS target
USING (VALUES
    (11, 3, N'Safe Environment',            2, 4, 1, 1),
    (12, 3, N'Licences And Certifications', 2, 4, 1, 1)
) AS source (Id, ParentId, Title, Kind, SortOrder, IsGrantable, IsActive)
ON target.Id = source.Id
WHEN MATCHED AND (ISNULL(target.ParentId, 0) <> source.ParentId OR target.Title <> source.Title OR target.Kind <> source.Kind OR target.RoutePath IS NOT NULL
                  OR target.SortOrder <> source.SortOrder OR target.IsGrantable <> source.IsGrantable OR target.IsActive <> source.IsActive) THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = NULL, Icon = NULL, SortOrder = source.SortOrder,
               IsGrantable = source.IsGrantable, IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsGrantable, IsActive)
    VALUES (source.Id, source.ParentId, source.Title, source.Kind, NULL, NULL, source.SortOrder, source.IsGrantable, source.IsActive);
GO

INSERT INTO Institution.ModuleRight (InstitutionId, PortalRole, FeatureId, AccessRight)
SELECT NULL, r.PortalRole, r.FeatureId, r.AccessRight
FROM (VALUES (CAST(1 AS tinyint), 11, CAST(1 AS tinyint)), (CAST(1 AS tinyint), 12, CAST(1 AS tinyint))) AS r (PortalRole, FeatureId, AccessRight)
WHERE NOT EXISTS (SELECT 1 FROM Institution.ModuleRight AS m WHERE m.InstitutionId IS NULL AND m.PortalRole = r.PortalRole AND m.FeatureId = r.FeatureId);
GO
