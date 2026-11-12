-- ParishAcutis.UserRightType and ParishAcutis.usp_UserRight_Manage: the User Rights screen of the Acutis portal, for the Acutis portal and the Diocese portal
-- (Doc/Migration/ParishAcutis/MAPPING.md row 5.1, decision D-A4; phase 5). Replaces the legacy [Acutis].[ManageUserRights ] (ActionId 1, 2, 3), which looped over a comma
-- string with System_PopString, inserted rights WITHOUT the diocese (302 orphan rows), had no transaction, treated a missing right as Read/Write and re-read
-- "SELECT *" of dbo.Diocese and dbo.Roles on every change. The Parish portal rights (MAPPING 5.2) stay Blocked: the Parish service has no rights table.
-- ParishAcutis.UserRightType: the table type of the @Rights parameter (the rights to save): FeatureId (primary key: a feature appears once) and AccessRight
-- (0 Deny, 1 Read/Write, 2 Read Only; the procedure refuses anything else).
-- @PortalId: 1 = the Acutis portal (ParishAcutis.ModuleFeature / ModuleRight, key (RoleId, FeatureId), roles of dbo.Role.RoleType 4),
--            2 = the Diocese portal (Diocese.ModuleFeature / ModuleRight, key (DioceseId, RoleId, FeatureId), roles of RoleType 0 or 1 that are global or added by that diocese).
-- @ActionId, in ascending order with no gaps:
--   1 = roles of a portal (DefaultNumber.One)     one result set: Id, Name of the roles the portal can give rights to (for the Diocese portal: global roles plus those of @DioceseId),
--                                                  by name. A bounded list (tens of rows) returned whole.
--   2 = get the rights (DefaultNumber.Two)        result 1 (one row): Result (1 ok, -1 the role does not belong to the portal, -2 the diocese does not exist, is deleted or was not
--                                                  given), RoleName, DioceseName; result 2: the feature tree of the portal with the EFFECTIVE access of the role (a feature with no
--                                                  right row is 0 Deny): FeatureId, ParentId, Title, Kind (0 section header, 1 top item, 2 child), CanGrant (the feature is a page: it has
--                                                  a route; headers and groups cannot take a right), AccessRight; in menu order. Empty when Result is not 1.
--   3 = save the rights (DefaultNumber.Three)     all of @Rights in ONE transaction (SET XACT_ABORT ON): checks first (role and diocese belong together, every feature exists in the
--                                                  portal, is active and is a page, every AccessRight is 0..2, the signed-in user (@UpdatedBy) does not take away the User Rights
--                                                  access (feature 7) of his own role and nobody lowers role 36 Acutis Admin below Read/Write on feature 7), then one set-based UPDATE
--                                                  of the rows that exist and one INSERT of the missing rows that grant something; the scope columns are ALWAYS written and the audit
--                                                  columns are stamped from @UpdatedBy / @CreatedBy. A Deny with no row writes no row (a missing row is Deny). Re-running the same
--                                                  save changes nothing. Result row: Result (1 done, -1 role, -2 diocese, -3 feature not valid, -4 access right not valid, -5 own User
--                                                  Rights access, -6 the Acutis Admin floor) and Changed (rows inserted or updated).
--   4 = dioceses (DefaultNumber.Four)             result 1: one page of the dioceses that are not deleted (Id, Code, Name; search: prefix of the name; by name, then Id), result 2:
--                                                  the total count. The page selector of the Diocese portal; never the whole table.
-- Not reproduced on purpose: the parishes of the Parish portal (no rights table), the "main menu" filter that only listed menus that already had a row, the inner join that showed an
-- empty grid for a role with no rows, the Read/Write default of a missing row, the SELECT * of dbo.Diocese and dbo.Roles on every change.
-- Depends on: 004_dbo_Role.sql, 008_Diocese_ModuleFeature.sql, 019_dbo_Role_Acutis.sql, 020_ParishAcutis_ModuleFeature.sql, 026_dbo_SupportData_Schema.sql, 031_dbo_Diocese_ListIndexes.sql.
-- Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_AcutisModuleRight_RoleId_FeatureId and UX_ModuleRight_DioceseId_RoleId_FeatureId (the tree read and the save: one seek per feature, both INCLUDE AccessRight),
-- IX_Role_Name and IX_Role_DioceseId (roles), IX_Diocese_ListName (the diocese page). Plan check: see the phase 5 TEST.md (case DB-2).

IF TYPE_ID(N'ParishAcutis.UserRightType') IS NULL
    CREATE TYPE ParishAcutis.UserRightType AS TABLE
    (
        FeatureId   int     NOT NULL PRIMARY KEY,
        AccessRight tinyint NOT NULL
    );
GO

-- The text of this version of ParishAcutis.usp_UserRight_Manage was removed on 2026-11-11: it read the Acutis users from dbo.UserDetails (HasAcutisPortalAccess) and their roles from dbo.Role, which script 051 moves to ParishAcutis.UserDetails and ParishAcutis.Role. The current version is script 051; the removed text is in the git history.
