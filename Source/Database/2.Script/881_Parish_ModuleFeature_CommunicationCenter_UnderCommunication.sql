-- Parish Communication Center menu under the Communication group (owner request 2026-12-14): Parish.ModuleFeature 139 "Communication Center" (script 880, a top link)
-- becomes a child of 17 Communication (Kind 2, no icon like the other children, SortOrder 58: after 112 Notifications). Id, route and rights do not change.
-- No procedure, no list, no new index: no plan check. Depends on 880_Parish_ModuleFeature_CommunicationCenter.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 139 AND RoutePath = N'/communication-center')
    THROW 50006, N'Parish.ModuleFeature 139 is missing: run 880_Parish_ModuleFeature_CommunicationCenter.sql first.', 1;
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 17 AND Title = N'Communication')
    THROW 50006, N'Parish.ModuleFeature 17 Communication is missing.', 1;
GO

UPDATE Parish.ModuleFeature SET ParentId = 17, Kind = 2, Icon = NULL, SortOrder = 58
WHERE Id = 139 AND (ParentId IS NULL OR ParentId <> 17 OR Kind <> 2 OR Icon IS NOT NULL OR SortOrder <> 58);
GO
