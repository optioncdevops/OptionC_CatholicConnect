-- Hand test of Event.usp_Role_Manage (every ActionId), of the role of Event.usp_User_Manage (results -7, -8, -4) and of the effective access of a custom role (script 161) on
-- optionccom_ed, inside one transaction that is ROLLED BACK: nothing stays. Fictional rows only (e-mails @e2e.catholicconnect.local).
-- Run after script 161: sqlcmd -C -I -b -d optionccom_ed -i db-test-role-manage.sql (credentials from the environment, never in this file).
-- NOT RUN YET: written with script 161, which is not applied. Every check prints PASS or FAIL.
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @OrgA int, @OrgB int, @Caller int, @Staff int, @RoleA int, @RoleB int;
DECLARE @R TABLE (Result int);
SELECT TOP (1) @OrgA = o.OrganizationId FROM dbo.Organizations AS o WHERE NOT EXISTS (SELECT 1 FROM Event.fn_OrganizationStaff(o.OrganizationId)) ORDER BY o.OrganizationId;   -- an organisation with no staff
SELECT TOP (1) @OrgB = OrganizationId FROM dbo.Organizations WHERE OrganizationId <> @OrgA ORDER BY OrganizationId;

-- fixture: the caller, an Event Manager (role 2) of A
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, CreatedDate, CreatedBy, EMSRoleId, IsEMSAccess, IsDeleted, IsLastInsertedRow)
VALUES (@OrgA, 0, 'Fx', 'Caller', 'fx.rolecaller@e2e.catholicconnect.local', GETDATE(), 0, 2, 1, 0, 0);
SET @Caller = SCOPE_IDENTITY();

PRINT '--- 1 insert';
INSERT @R EXEC Event.usp_Role_Manage @ActionId = 1, @ParishId = @OrgA, @UserId = @Caller, @RoleName = N'  Fx Coordinator ';
SELECT TOP (1) @RoleA = Result FROM @R; DELETE @R;
SELECT 'insert returns a new id from 1000' AS Check_, CASE WHEN @RoleA >= 1000 THEN 'PASS' ELSE 'FAIL' END AS Outcome;
INSERT @R EXEC Event.usp_Role_Manage @ActionId = 1, @ParishId = @OrgA, @UserId = @Caller, @RoleName = N'fx coordinator';
SELECT 'duplicate name (any letter case) = -1' AS Check_, CASE WHEN (SELECT Result FROM @R) = -1 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
INSERT @R EXEC Event.usp_Role_Manage @ActionId = 1, @ParishId = @OrgA, @UserId = @Caller, @RoleName = N'Event Manager';
SELECT 'the built-in name is taken = -1' AS Check_, CASE WHEN (SELECT Result FROM @R) = -1 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
INSERT @R EXEC Event.usp_Role_Manage @ActionId = 1, @ParishId = @OrgA, @UserId = @Caller, @RoleName = N'   ';
SELECT 'empty name = -6' AS Check_, CASE WHEN (SELECT Result FROM @R) = -6 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
INSERT @R EXEC Event.usp_Role_Manage @ActionId = 1, @ParishId = -1, @UserId = @Caller, @RoleName = N'Fx Nobody';
SELECT 'unknown organisation = 0' AS Check_, CASE WHEN (SELECT Result FROM @R) = 0 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
INSERT @R EXEC Event.usp_Role_Manage @ActionId = 1, @ParishId = @OrgB, @UserId = @Caller, @RoleName = N'Fx Coordinator';
SELECT TOP (1) @RoleB = Result FROM @R; DELETE @R;
SELECT 'the same name in another organisation is allowed' AS Check_, CASE WHEN @RoleB >= 1000 AND @RoleB <> @RoleA THEN 'PASS' ELSE 'FAIL' END AS Outcome;

PRINT '--- 4 by id, 5 list, 6 options';
SELECT 'by id of the organisation role (1 row, 0 users)' AS Check_, CASE WHEN (SELECT COUNT(1) FROM Event.fn_OrganizationRole(@OrgA) WHERE RoleId = @RoleA) = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome;
EXEC Event.usp_Role_Manage @ActionId = 4, @ParishId = @OrgA, @Id = @RoleA;
EXEC Event.usp_Role_Manage @ActionId = 4, @ParishId = @OrgA, @Id = @RoleB;   -- expect no row: a role of another organisation
EXEC Event.usp_Role_Manage @ActionId = 5, @ParishId = @OrgA, @PageNumber = 1, @PageSize = 5, @Search = N'fx', @SortBy = N'userCount', @SortDescending = 1;
EXEC Event.usp_Role_Manage @ActionId = 5, @ParishId = @OrgA, @PageNumber = 1, @PageSize = 5;   -- the built-in Event Manager is on the list
EXEC Event.usp_Role_Manage @ActionId = 6, @ParishId = @OrgA;

PRINT '--- 2 update';
INSERT @R EXEC Event.usp_Role_Manage @ActionId = 2, @ParishId = @OrgA, @UserId = @Caller, @Id = @RoleA, @RoleName = N'Fx Desk';
SELECT 'rename = 1' AS Check_, CASE WHEN (SELECT Result FROM @R) = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
INSERT @R EXEC Event.usp_Role_Manage @ActionId = 2, @ParishId = @OrgA, @UserId = @Caller, @Id = 2, @RoleName = N'Fx Boss';
SELECT 'built-in role is read only = -2' AS Check_, CASE WHEN (SELECT Result FROM @R) = -2 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
INSERT @R EXEC Event.usp_Role_Manage @ActionId = 2, @ParishId = @OrgA, @UserId = @Caller, @Id = @RoleB, @RoleName = N'Fx Hack';
SELECT 'role of another organisation = 0' AS Check_, CASE WHEN (SELECT Result FROM @R) = 0 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;

PRINT '--- user with a role (usp_User_Manage)';
INSERT @R EXEC Event.usp_User_Manage @ActionId = 1, @ParishId = @OrgA, @UserId = @Caller, @FirstName = N'Ann', @Email = N'fx.rolestaff@e2e.catholicconnect.local', @RoleId = @RoleB, @Password = N'Abcdef1!x';
SELECT 'role of another organisation on insert = -7' AS Check_, CASE WHEN (SELECT Result FROM @R) = -7 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 1, @ParishId = @OrgA, @UserId = @Caller, @FirstName = N'Ann', @Email = N'fx.rolestaff@e2e.catholicconnect.local', @RoleId = @RoleA, @Password = N'Abcdef1!x';
SELECT TOP (1) @Staff = Result FROM @R; DELETE @R;
SELECT 'insert with the organisation role' AS Check_, CASE WHEN @Staff > 0 THEN 'PASS' ELSE 'FAIL' END AS Outcome;
EXEC Event.usp_User_Manage @ActionId = 4, @ParishId = @OrgA, @UserId = @Caller, @Id = @Staff;   -- RoleId = @RoleA, RoleName = Fx Desk
INSERT @R EXEC Event.usp_User_Manage @ActionId = 2, @ParishId = @OrgA, @UserId = @Caller, @Id = @Caller, @FirstName = N'Fx', @RoleId = @RoleA;
SELECT 'own role change = -8' AS Check_, CASE WHEN (SELECT Result FROM @R) = -8 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 2, @ParishId = @OrgA, @UserId = @Caller, @Id = @Staff, @FirstName = N'Ann', @RoleId = 2;
SELECT 'change of the role of another user = 1' AS Check_, CASE WHEN (SELECT Result FROM @R) = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 2, @ParishId = @OrgA, @UserId = @Staff, @Id = @Caller, @FirstName = N'Fx', @RoleId = @RoleA;
SELECT 'two Event Managers: one may move the other to a custom role = 1' AS Check_, CASE WHEN (SELECT Result FROM @R) = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
UPDATE dbo.UserDetails SET EMSRoleId = 2 WHERE UserId = @Caller;   -- restore the caller
INSERT @R EXEC Event.usp_User_Manage @ActionId = 2, @ParishId = @OrgA, @UserId = @Caller, @Id = @Staff, @FirstName = N'Ann', @RoleId = 999999;
SELECT 'unknown role on update = -7' AS Check_, CASE WHEN (SELECT Result FROM @R) = -7 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
-- give the staff member the custom role again for the next checks
INSERT @R EXEC Event.usp_User_Manage @ActionId = 2, @ParishId = @OrgA, @UserId = @Caller, @Id = @Staff, @FirstName = N'Ann', @RoleId = @RoleA; DELETE @R;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 2, @ParishId = @OrgA, @UserId = @Staff, @Id = @Caller, @FirstName = N'Fx', @RoleId = @RoleA;
SELECT 'the last Event Manager must keep role 2 = -4' AS Check_, CASE WHEN (SELECT Result FROM @R) = -4 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;

PRINT '--- access of a custom role (none until Role Rights sets it)';
EXEC Event.usp_ModuleRight_GetAccess @ParishId = @OrgA, @UserId = @Staff, @RoleId = @RoleA, @FeatureId = 41;   -- expect 0 (None: no row yet for a custom role)
EXEC Event.usp_ModuleRight_GetAccess @ParishId = @OrgA, @UserId = @Caller, @RoleId = 2, @FeatureId = 41;   -- expect 1 (Read/Write for role 2)
EXEC Event.usp_ModuleRight_GetAccess @ParishId = @OrgA, @UserId = @Staff, @RoleId = 2, @FeatureId = 41;   -- expect 0 (the user does not hold role 2)
EXEC Event.usp_RoleRight_Manage @ActionId = 3, @ParishId = @OrgA, @RoleId = @RoleA, @Rights = N'[{"FeatureId": 41, "AccessRight": 2}]';
EXEC Event.usp_ModuleRight_GetAccess @ParishId = @OrgA, @UserId = @Staff, @RoleId = @RoleA, @FeatureId = 41;   -- expect 2 (Read Only)
EXEC Event.usp_RoleRight_Manage @ActionId = 1, @ParishId = @OrgA;   -- the roles of the organisation, the custom role included

PRINT '--- 3 delete';
INSERT @R EXEC Event.usp_Role_Manage @ActionId = 3, @ParishId = @OrgA, @UserId = @Caller, @Id = @RoleA;
SELECT 'delete while a user holds the role = -3' AS Check_, CASE WHEN (SELECT Result FROM @R) = -3 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
INSERT @R EXEC Event.usp_Role_Manage @ActionId = 3, @ParishId = @OrgA, @UserId = @Caller, @Id = 2;
SELECT 'delete of the built-in role = -2' AS Check_, CASE WHEN (SELECT Result FROM @R) = -2 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
UPDATE dbo.UserDetails SET IsDeleted = 1 WHERE UserId = @Staff;
INSERT @R EXEC Event.usp_Role_Manage @ActionId = 3, @ParishId = @OrgA, @UserId = @Caller, @Id = @RoleA;
SELECT 'delete of an unused role = 1' AS Check_, CASE WHEN (SELECT Result FROM @R) = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;
SELECT 'the rights of the deleted role are gone (expect 0)' AS Check_, CASE WHEN NOT EXISTS (SELECT 1 FROM Event.ModuleRight WHERE ParishId = @OrgA AND RoleId = @RoleA) THEN 'PASS' ELSE 'FAIL' END AS Outcome;
INSERT @R EXEC Event.usp_Role_Manage @ActionId = 3, @ParishId = @OrgA, @UserId = @Caller, @Id = @RoleA;
SELECT 'delete of a deleted role = 0' AS Check_, CASE WHEN (SELECT Result FROM @R) = 0 THEN 'PASS' ELSE 'FAIL' END AS Outcome; DELETE @R;

PRINT '--- sign-in of the staff member and of the caller (role in the session)';
EXEC Event.usp_Authentication_GetUser @UserId = @Caller;   -- RoleId = 2, RoleName = Event Manager

PRINT '--- unknown ActionId';
BEGIN TRY
    EXEC Event.usp_Role_Manage @ActionId = 99, @ParishId = @OrgA;
    SELECT 'unknown ActionId throws' AS Check_, 'FAIL' AS Outcome;
END TRY
BEGIN CATCH
    SELECT 'unknown ActionId throws' AS Check_, CASE WHEN ERROR_NUMBER() = 50001 THEN 'PASS' ELSE 'FAIL' END AS Outcome;
END CATCH

ROLLBACK TRANSACTION;
SELECT 'rolled back: fixtures left (expect 0)' AS Check_, COUNT(1) AS Outcome FROM dbo.UserDetails WHERE Email LIKE 'fx.role%@e2e.catholicconnect.local';
