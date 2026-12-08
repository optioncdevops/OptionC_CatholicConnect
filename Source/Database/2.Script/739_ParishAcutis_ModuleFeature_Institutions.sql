-- =============================================================================================================
-- Script      : 739_ParishAcutis_ModuleFeature_Institutions.sql
-- Database    : optionccom_parish
-- Schema      : ParishAcutis
-- Purpose     : Institutions, phase IN4 (item IN4-4): the Acutis menu feature of the platform admin's read-only institution list across every diocese.
--                 23 Institutions  /institutions  icon School  (ParishAcutisFeature.Institutions; API InstitutionController, procedure ParishAcutis.usp_Institution_Get, 738)
--               Id 23 is used because dev took 17 for Role Details (636), 18 for Seminaries (637) and 18 to 22 for AI Integration (Source/Database/AIAssistant/013; 16 is CFR Sync Queue, 601; 11 is retired; checked 2026-12-07). Placement as in 482 and 578: a top item (Kind 1) of the
--               Administration section with Parish's SortOrder, so it sorts after the other Administration items by id (frontend folder, rule F-30:
--               src/modules/administration/institutions). Right (IN27): Read/Write for role 1 Acutis Admin (the page only reads; the API has no write action), other
--               roles through User Rights. If id 23 already holds a different menu (another route) the script stops and changes nothing.
-- Depends on  : 020_ParishAcutis_ModuleFeature.sql (ParishAcutis.ModuleFeature, ModuleRight, Role).
-- Re-runnable : yes (MERGE, NOT EXISTS). Run with sqlcmd -C -I -b -d optionccom_parish.
-- Status      : written 2026-12-02, NOT applied (no database in the session). No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, RoutePath nvarchar(100) NOT NULL, Icon nvarchar(50) NOT NULL);
INSERT INTO @Feature (Id, Title, RoutePath, Icon) VALUES
    (23, N'Institutions', N'/institutions', N'School');

IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id
           WHERE ISNULL(mf.RoutePath, N'') <> f.RoutePath)
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR (N'ParishAcutis.ModuleFeature id 23 already holds another menu; nothing was changed. Choose a free id and update ParishAcutisFeature.', 16, 1);
    RETURN;
END;

DECLARE @SortOrder int = ISNULL((SELECT SortOrder FROM ParishAcutis.ModuleFeature WHERE Id = 4), 4);

MERGE ParishAcutis.ModuleFeature AS target
USING @Feature AS source
ON target.Id = source.Id
WHEN MATCHED AND (target.ParentId IS NOT NULL OR target.Title <> source.Title OR target.Kind <> 1 OR ISNULL(target.Icon, N'') <> source.Icon
                  OR target.SortOrder <> @SortOrder) THEN
    UPDATE SET ParentId = NULL, Title = source.Title, Kind = 1, Icon = source.Icon, SortOrder = @SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, NULL, source.Title, 1, source.RoutePath, source.Icon, @SortOrder);

INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight)
SELECT 1, f.Id, 1
FROM @Feature AS f
WHERE EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1)
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WHERE mr.RoleId = 1 AND mr.FeatureId = f.Id);

COMMIT TRANSACTION;
GO
