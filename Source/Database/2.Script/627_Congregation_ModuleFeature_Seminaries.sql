-- Seminary Portal, owner side (URD 7.1, 7.13; owner decision 2026-11-30, the owner approved these menu rows): the Congregation portal menu entry of the congregation's seminaries.
--   15 Seminaries    /seminaries    (Kind 1, top level; CongregationFeature.Seminaries), SortOrder 11 (after Parishes 10, before Users 13).
-- Default right (the default rows of Congregation.ModuleRight have CongregationId NULL, script 441): Read/Write for the Provincial (PortalRole 1) only; a Local Superior (2) has no right:
-- URD 3.7, the Congregation Admin (Provincial) adds and edits the congregation's seminaries.
-- Only new rows are inserted (MERGE / INSERT WHERE NOT EXISTS); no existing row, table or column is changed. No procedure, no list: no plan check.
-- Depends on: 441_Congregation_ModuleFeature.sql. Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

MERGE Congregation.ModuleFeature AS target
USING (VALUES (15, N'Seminaries', 1, N'/seminaries', N'GraduationCap', 11)) AS source (Id, Title, Kind, RoutePath, Icon, SortOrder)
ON target.Id = source.Id
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, NULL, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder);

INSERT INTO Congregation.ModuleRight (CongregationId, PortalRole, FeatureId, AccessRight)
SELECT NULL, 1, 15, 1
WHERE NOT EXISTS (SELECT 1 FROM Congregation.ModuleRight WHERE CongregationId IS NULL AND PortalRole = 1 AND FeatureId = 15);

COMMIT TRANSACTION;
GO
