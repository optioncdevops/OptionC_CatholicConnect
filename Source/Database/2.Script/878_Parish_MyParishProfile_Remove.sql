-- Owner request 2026-12-11: My Parish Profile leaves the Member Portal (menu, page and endpoint); the admin portal is not touched.
--   Parish.ModuleRight   the rights on feature 310 (role 10 Member Read Only by default, script 860, and any parish's own row) are deleted;
--   Parish.ModuleFeature 310 My Parish Profile (/my-parish-profile, under 300 My Family) is deleted (only Parish.ModuleRight refers to it);
--   Parish.usp_MyParishProfile_Get (scripts 860 and 862) is dropped: only the removed MyParishProfileController called it.
-- Not changed: the admin portal's Parish Profile page (/parish) and its procedure Parish.usp_ParishProfile_Manage (scripts 865 and 868), which read the same
-- mass schedule, ministries and staff on their own. Depends on 860 and 862. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

DELETE FROM Parish.ModuleRight WHERE FeatureId = 310;

DELETE FROM Parish.ModuleFeature WHERE Id = 310 AND RoutePath = N'/my-parish-profile';
GO

DROP PROCEDURE IF EXISTS Parish.usp_MyParishProfile_Get;
GO
