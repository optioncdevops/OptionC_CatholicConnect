-- Hand test of every ActionId of Event.usp_User_Manage (script 130) on optionccom_ed, inside one transaction that is ROLLED BACK: nothing stays.
-- Fictional rows only (e-mails @e2e.catholicconnect.local). Run: sqlcmd -C -I -b -d optionccom_ed -i db-test-user-manage.sql (credentials from the environment, never in this file).
-- The unsupported-character case uses NCHAR(256) (a letter outside the code page of the varchar columns).
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @OrgA int, @OrgB int, @Caller int, @New int, @Other int, @Odd nvarchar(5) = NCHAR(256);
DECLARE @R TABLE (Result int);
SELECT TOP (1) @OrgA = o.OrganizationId FROM dbo.Organizations AS o WHERE NOT EXISTS (SELECT 1 FROM Event.fn_OrganizationStaff(o.OrganizationId)) ORDER BY o.OrganizationId;   -- an organisation with no staff
SELECT TOP (1) @OrgB = OrganizationId FROM dbo.Organizations WHERE OrganizationId <> @OrgA ORDER BY OrganizationId;

-- fixtures: a caller (staff of A), and a staff member of B
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, CreatedDate, CreatedBy, EMSRoleId, IsEMSAccess, IsDeleted, IsLastInsertedRow)
VALUES (@OrgA, 0, 'Fx', 'Caller', 'fx.caller@e2e.catholicconnect.local', GETDATE(), 0, 2, 1, 0, 0);
SET @Caller = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, CreatedDate, CreatedBy, EMSRoleId, IsEMSAccess, IsDeleted, IsLastInsertedRow)
VALUES (@OrgB, 0, 'Fx', 'OtherOrg', 'fx.other@e2e.catholicconnect.local', GETDATE(), 0, 2, 1, 0, 0);
SET @Other = SCOPE_IDENTITY();

PRINT '--- 1 insert';
INSERT @R EXEC Event.usp_User_Manage @ActionId = 1, @RoleId = 2, @ParishId = @OrgA, @UserId = @Caller, @FirstName = N'Ann', @LastName = N'Lee', @Email = N'fx.ann@e2e.catholicconnect.local', @Phone = N'9876543210', @Password = N'Abcdef1!x';
SELECT @New = Result FROM @R; DELETE @R; SELECT 'new id > 0' AS Check_, CASE WHEN @New > 0 THEN 'PASS' ELSE 'FAIL' END AS Outcome;
SELECT 'row shape' AS Check_, CASE WHEN OrgId = @OrgA AND IsEMSAccess = 1 AND EMSRoleId = 2 AND IsDMSAccess = 0 AND DMSRoleId = 0 AND CreatedBy = @Caller AND dbo.fn_PasswordMatches(PasswordEncrypted, N'Abcdef1!x') = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM dbo.UserDetails WHERE UserId = @New;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 1, @RoleId = 2, @ParishId = @OrgA, @UserId = @Caller, @FirstName = N'Ann', @Email = N'FX.ANN@e2e.catholicconnect.local', @Password = N'Abcdef1!x';
SELECT 'duplicate active e-mail (any case) = -1' AS Check_, CASE WHEN Result = -1 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 1, @RoleId = 2, @ParishId = @OrgA, @UserId = @Caller, @FirstName = N'Bob', @Email = N'fx.other@e2e.catholicconnect.local', @Password = N'Abcdef1!x';
SELECT 'e-mail of an account of another organisation = -1 (not taken over)' AS Check_, CASE WHEN Result = -1 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;
SELECT 'other account untouched' AS Check_, CASE WHEN OrgId = @OrgB THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM dbo.UserDetails WHERE UserId = @Other;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 1, @RoleId = 2, @ParishId = @OrgA, @UserId = @Caller, @FirstName = N'Zoe', @LastName = @Odd, @Email = N'fx.zoe@e2e.catholicconnect.local', @Password = N'Abcdef1!x';
SELECT 'character the column cannot store = -6' AS Check_, CASE WHEN Result = -6 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 1, @RoleId = 2, @ParishId = @OrgA, @UserId = @Caller, @FirstName = N'Zoe', @Email = N'fx.zoe@e2e.catholicconnect.local', @Password = N'';
SELECT 'empty password = -6' AS Check_, CASE WHEN Result = -6 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 1, @RoleId = 2, @ParishId = -1, @UserId = @Caller, @FirstName = N'Zoe', @Email = N'fx.zoe@e2e.catholicconnect.local', @Password = N'Abcdef1!x';
SELECT 'unknown organisation = 0' AS Check_, CASE WHEN Result = 0 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;

PRINT '--- 4 by id (one row; none for another organisation)';
EXEC Event.usp_User_Manage @ActionId = 4, @ParishId = @OrgA, @UserId = @Caller, @Id = @New;
EXEC Event.usp_User_Manage @ActionId = 4, @ParishId = @OrgA, @UserId = @Caller, @Id = @Other;

PRINT '--- 5 list';
EXEC Event.usp_User_Manage @ActionId = 5, @ParishId = @OrgA, @UserId = @Caller, @PageNumber = 1, @PageSize = 5, @Search = N'fx.', @SortBy = N'email', @SortDescending = 1;
EXEC Event.usp_User_Manage @ActionId = 5, @ParishId = @OrgA, @UserId = @Caller, @PageNumber = 99, @PageSize = 5, @Search = N'zzz';

PRINT '--- 2 update';
INSERT @R EXEC Event.usp_User_Manage @ActionId = 2, @RoleId = 2, @ParishId = @OrgA, @UserId = @Caller, @Id = @New, @FirstName = N'Anne', @LastName = N'Lee-Smith', @Phone = N'9876500000';
SELECT 'update = 1' AS Check_, CASE WHEN Result = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;
SELECT 'update stored, e-mail unchanged' AS Check_, CASE WHEN FirstName = 'Anne' AND LastName = 'Lee-Smith' AND PhoneNumber = '9876500000' AND Email = 'fx.ann@e2e.catholicconnect.local' THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM dbo.UserDetails WHERE UserId = @New;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 2, @RoleId = 2, @ParishId = @OrgA, @UserId = @Caller, @Id = @Other, @FirstName = N'Hack';
SELECT 'update of another organisation = 0' AS Check_, CASE WHEN Result = 0 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;

PRINT '--- 6 set password';
INSERT @R EXEC Event.usp_User_Manage @ActionId = 6, @ParishId = @OrgA, @UserId = @Caller, @Id = @New, @Password = N'Newpass2@y';
SELECT 'set password = 1' AS Check_, CASE WHEN Result = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;
SELECT 'new password matches, old does not' AS Check_, CASE WHEN dbo.fn_PasswordMatches(PasswordEncrypted, N'Newpass2@y') = 1 AND dbo.fn_PasswordMatches(PasswordEncrypted, N'Abcdef1!x') = 0 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM dbo.UserDetails WHERE UserId = @New;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 6, @ParishId = @OrgA, @UserId = @Caller, @Id = @Other, @Password = N'Newpass2@y';
SELECT 'password of another organisation = 0' AS Check_, CASE WHEN Result = 0 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;

PRINT '--- member through Ref_EventManagerDetails: listed, read only';
INSERT INTO dbo.Ref_EventManagerDetails (UserId, OrgId, IsEMSAccess, EMSRoleId) VALUES (@Other, @OrgA, 1, 2);
EXEC Event.usp_User_Manage @ActionId = 4, @ParishId = @OrgA, @UserId = @Caller, @Id = @Other;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 2, @RoleId = 2, @ParishId = @OrgA, @UserId = @Caller, @Id = @Other, @FirstName = N'Hack';
SELECT 'update of a member = -5' AS Check_, CASE WHEN Result = -5 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 6, @ParishId = @OrgA, @UserId = @Caller, @Id = @Other, @Password = N'Newpass2@y';
SELECT 'set password of a member = -5' AS Check_, CASE WHEN Result = -5 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 3, @ParishId = @OrgA, @UserId = @Caller, @Id = @Other;
SELECT 'delete of a member = -5' AS Check_, CASE WHEN Result = -5 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;

PRINT '--- 3 delete';
INSERT @R EXEC Event.usp_User_Manage @ActionId = 3, @ParishId = @OrgA, @UserId = @Caller, @Id = @Caller;
SELECT 'delete himself = -3' AS Check_, CASE WHEN Result = -3 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 3, @ParishId = @OrgA, @UserId = @Caller, @Id = @New;
SELECT 'delete = 1' AS Check_, CASE WHEN Result = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;
SELECT 'soft deleted' AS Check_, CASE WHEN IsDeleted = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM dbo.UserDetails WHERE UserId = @New;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 3, @ParishId = @OrgA, @UserId = @Caller, @Id = @New;
SELECT 'delete again = 0' AS Check_, CASE WHEN Result = 0 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 1, @RoleId = 2, @ParishId = @OrgA, @UserId = @Caller, @FirstName = N'Ann', @Email = N'fx.ann@e2e.catholicconnect.local', @Password = N'Abcdef1!x';
SELECT 'e-mail of a deleted account = -2' AS Check_, CASE WHEN Result = -2 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @R; DELETE @R;
SELECT 'deleted account no longer signs in (script 104)' AS Check_, CASE WHEN NOT EXISTS (SELECT 1 FROM Event.fn_UserMembership(@New, CAST(GETDATE() AS date))) THEN 'PASS' ELSE 'FAIL' END AS Outcome;

PRINT '--- last Event Manager: organisation A has the caller as its only staff once the member row and the deleted user are gone';
DELETE FROM dbo.Ref_EventManagerDetails WHERE UserId = @Other AND OrgId = @OrgA;
INSERT @R EXEC Event.usp_User_Manage @ActionId = 3, @ParishId = @OrgA, @UserId = @Other, @Id = @Caller;
SELECT 'last manager of the organisation = -4 (A has no other staff)' AS Check_, CASE WHEN Result = -4 THEN 'PASS' ELSE 'FAIL ' + CAST(Result AS varchar(11)) END AS Outcome FROM @R; DELETE @R;

PRINT '--- unknown ActionId';
BEGIN TRY
    EXEC Event.usp_User_Manage @ActionId = 99;
    SELECT 'unknown ActionId throws' AS Check_, 'FAIL' AS Outcome;
END TRY
BEGIN CATCH
    SELECT 'unknown ActionId throws' AS Check_, CASE WHEN ERROR_NUMBER() = 50001 THEN 'PASS' ELSE 'FAIL' END AS Outcome;
END CATCH

ROLLBACK TRANSACTION;
SELECT 'rolled back: fixtures left (expect 0)' AS Check_, COUNT(1) AS Outcome FROM dbo.UserDetails WHERE Email LIKE 'fx.%@e2e.catholicconnect.local';
