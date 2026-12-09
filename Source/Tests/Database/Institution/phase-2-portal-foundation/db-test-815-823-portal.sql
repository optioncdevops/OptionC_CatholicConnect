-- Institutions, phase IN2: checks of scripts 815 to 823 (the Institution portal accounts, menu and rights, sign-in, password tokens, profile, the Admin invitation and the
-- logins switched off by close / delete, IN21; the security review of IN2: the live-link sign-in rule, the flag cleared, revoke and replace the Admin). Everything runs inside one transaction that is rolled back: no row is left behind. Fictional data only (e-mails under
-- example.org, which no real account uses); it uses an existing diocese and creates two institutions with an Admin each through dbo.usp_Institution_Manage v3 (823).
-- The token hashes are fixed fictional 64-character values (the API makes them from 32 random bytes; the procedures only compare them).
-- Run after applying 619 to 823:  sqlcmd -C -I -b -S <server> -d optionccom_parish -U <user> -i db-test-815-823-portal.sql   (password in SQLCMDPASSWORD)
-- Each check prints PASS or FAIL; the last line gives the totals. Status: written 2026-12-01, NOT run (no database in the session).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @R int, @First int, @Second int, @UserId int, @InstitutionUserId int, @StaffId int, @Count int;
DECLARE @Out TABLE (Result int);
DECLARE @Invite TABLE (UserId int, StaffId int, FirstName nvarchar(100), Email nvarchar(255), InstitutionName nvarchar(200), IsNewAccount bit);
DECLARE @Account TABLE (UserId int, FirstName nvarchar(100), LastName nvarchar(100), Email nvarchar(255), PasswordMatches bit, IsActive bit, IsLocked bit);
DECLARE @Institutions TABLE (InstitutionId int, InstitutionName nvarchar(200), InstitutionTypeName nvarchar(100), City nvarchar(100), DioceseName nvarchar(200), PortalRole tinyint, RoleName nvarchar(50));
DECLARE @Member TABLE (UserId int, FirstName nvarchar(100), LastName nvarchar(100), Email nvarchar(255), IsActive bit, IsLocked bit, PortalRole tinyint, InstitutionUserId int, StaffId int,
                       InstitutionId int, InstitutionName nvarchar(200), InstitutionTypeId int, InstitutionTypeName nvarchar(100), DioceseName nvarchar(200));
DECLARE @Menu TABLE (FeatureId int, ParentId int, Title nvarchar(100), Kind tinyint, RoutePath nvarchar(100), Icon nvarchar(50), SortOrder int, AccessRight tinyint);
DECLARE @Reset TABLE (UserId int, FirstName nvarchar(100), Email nvarchar(255));
DECLARE @Profile TABLE (UserId int, FirstName nvarchar(100), LastName nvarchar(100), Email nvarchar(255), PortalRole tinyint, RoleName nvarchar(50), InstitutionId int,
                        InstitutionName nvarchar(200), JobRoleName nvarchar(100), LastSignInAt datetime2(3));
DECLARE @Check TABLE (Name nvarchar(200), Ok bit);

DECLARE @AdminEmail nvarchar(255) = N'zz.in2.admin@example.org';
DECLARE @Token1 char(64) = REPLICATE('a', 64), @Token2 char(64) = REPLICATE('b', 64), @Token3 char(64) = REPLICATE('c', 64);
DECLARE @DioceseId int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);

IF @DioceseId IS NULL
    THROW 50000, 'No diocese: the test needs one.', 1;
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = @AdminEmail AND IsDeleted = 0)
    THROW 50000, 'The fictional e-mail of the test is used by an account.', 1;

BEGIN TRANSACTION;

-- 815 to 817: objects and seed
INSERT INTO @Check SELECT N'815 dbo.UserDetails.HasInstitutionPortalAccess exists', CASE WHEN COL_LENGTH(N'dbo.UserDetails', N'HasInstitutionPortalAccess') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'817 menu seeded with 10 features', CASE WHEN (SELECT COUNT(1) FROM Institution.ModuleFeature) = 10 THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'817 Admin defaults on every feature', CASE WHEN (SELECT COUNT(1) FROM Institution.ModuleRight WHERE InstitutionId IS NULL AND PortalRole = 1 AND AccessRight = 1) = 10 THEN 1 ELSE 0 END;

-- An institution with an Admin (823 action 1, diocese caller)
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN2 Portal School', @InstitutionTypeId = 1, @SponsorKind = 1,
     @AdminFirstName = N'Zz Ada', @AdminLastName = N'Portal', @AdminEmail = @AdminEmail, @CreatedBy = 1;
SELECT @First = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'823 insert keeps the Admin staff row (IsPortalAdmin, no account)', CASE WHEN @First > 0 AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE InstitutionId = @First AND IsPortalAdmin = 1 AND AccountUserId IS NULL) THEN 1 ELSE 0 END;

-- 822: the invitation of a new account
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @First, @Password = N'Zz-Random-Unknown-1!', @TokenHash = @Token1, @ExpiryMinutes = 10080, @CreatedBy = 1;
SELECT @UserId = UserId, @StaffId = StaffId FROM @Invite;
INSERT INTO @Check SELECT N'822 invite creates a new account', CASE WHEN (SELECT IsNewAccount FROM @Invite) = 1 AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @UserId AND HasInstitutionPortalAccess = 1 AND DioceseId IS NULL AND ParishId IS NULL AND PrimaryRoleId = 7) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'822 invite adds the Admin row of the institution', CASE WHEN EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE UserId = @UserId AND InstitutionId = @First AND PortalRole = 1 AND IsActive = 1 AND StaffId = @StaffId) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'822 invite sets InstitutionStaff.AccountUserId', CASE WHEN EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @StaffId AND AccountUserId = @UserId) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'822 invite stores the token hash', CASE WHEN EXISTS (SELECT 1 FROM Institution.PasswordReset WHERE UserId = @UserId AND TokenHash = @Token1 AND UsedAt IS NULL) THEN 1 ELSE 0 END;
DELETE @Invite;

INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @First, @Password = N'Zz-Random-Unknown-2!', @TokenHash = @Token2, @CreatedBy = 1;
INSERT INTO @Check SELECT N'822 a second invite finds nothing to invite', CASE WHEN NOT EXISTS (SELECT 1 FROM @Invite) THEN 1 ELSE 0 END;
DELETE @Invite;

-- 820: set the password with the invitation token
INSERT INTO @Out EXEC Institution.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = @Token1, @NewPassword = N'Zz-Portal-Pass1!';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'820 set password with the invitation token', CASE WHEN @R = 1 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = @Token1, @NewPassword = N'Zz-Portal-Pass9!';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'820 the token works once', CASE WHEN @R = 0 THEN 1 ELSE 0 END;

-- 819: sign-in
INSERT INTO @Account EXEC Institution.usp_Authentication_Manage @ActionId = 1, @Email = @AdminEmail, @Password = N'Zz-Wrong-Pass1!';
INSERT INTO @Check SELECT N'819 wrong password does not match', CASE WHEN (SELECT PasswordMatches FROM @Account) = 0 THEN 1 ELSE 0 END;
DELETE @Account;
INSERT INTO @Account EXEC Institution.usp_Authentication_Manage @ActionId = 1, @Email = @AdminEmail, @Password = N'Zz-Portal-Pass1!';
INSERT INTO @Check SELECT N'819 the set password matches', CASE WHEN (SELECT PasswordMatches FROM @Account) = 1 AND (SELECT UserId FROM @Account) = @UserId THEN 1 ELSE 0 END;
DELETE @Account;

INSERT INTO @Institutions EXEC Institution.usp_Authentication_Manage @ActionId = 2, @UserId = @UserId;
INSERT INTO @Check SELECT N'819 one institution to open, as Institution Admin', CASE WHEN (SELECT COUNT(1) FROM @Institutions) = 1 AND (SELECT RoleName FROM @Institutions) = N'Institution Admin' THEN 1 ELSE 0 END;
DELETE @Institutions;

INSERT INTO @Member EXEC Institution.usp_Authentication_Manage @ActionId = 3, @UserId = @UserId, @InstitutionId = @First;
SELECT @InstitutionUserId = InstitutionUserId FROM @Member;
INSERT INTO @Check SELECT N'819 account in the institution is active, role 1', CASE WHEN (SELECT IsActive FROM @Member) = 1 AND (SELECT PortalRole FROM @Member) = 1 THEN 1 ELSE 0 END;
DELETE @Member;
INSERT INTO @Member EXEC Institution.usp_Authentication_Manage @ActionId = 3, @UserId = @UserId, @InstitutionId = -1;
INSERT INTO @Check SELECT N'819 another institution gives no row', CASE WHEN NOT EXISTS (SELECT 1 FROM @Member) THEN 1 ELSE 0 END;
DELETE @Member;

INSERT INTO @Out EXEC Institution.usp_Authentication_Manage @ActionId = 4, @UserId = @UserId, @InstitutionId = @First;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'819 records the sign-in', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE Id = @InstitutionUserId AND LastSignInAt IS NOT NULL) THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Institution.usp_Authentication_Manage @ActionId = 5, @UserId = @UserId, @CurrentPassword = N'Zz-Wrong-Pass1!', @NewPassword = N'Zz-Portal-Pass2!';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'819 change password refused with a wrong current password', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Authentication_Manage @ActionId = 5, @UserId = @UserId, @CurrentPassword = N'Zz-Portal-Pass1!', @NewPassword = N'Zz-Portal-Pass2!';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'819 change password with the right current password', CASE WHEN @R = 1 THEN 1 ELSE 0 END;

INSERT INTO @Out EXEC Institution.usp_Authentication_Manage @ActionId = 6, @Email = @AdminEmail;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'819 CFR launch finds the account by e-mail', CASE WHEN @R = @UserId THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Authentication_Manage @ActionId = 6, @Email = N'zz.in2.nobody@example.org';
INSERT INTO @Check SELECT N'819 CFR launch: unknown e-mail gives no row', CASE WHEN NOT EXISTS (SELECT 1 FROM @Out) THEN 1 ELSE 0 END;
DELETE @Out;

-- 818: menu and rights
INSERT INTO @Menu EXEC Institution.usp_ModuleRight_Manage @ActionId = 2, @InstitutionId = @First, @InstitutionUserId = @InstitutionUserId, @PortalRole = 1;
INSERT INTO @Check SELECT N'818 Admin menu has 10 entries', CASE WHEN (SELECT COUNT(1) FROM @Menu) = 10 THEN 1 ELSE 0 END;
DELETE @Menu;
INSERT INTO @Menu EXEC Institution.usp_ModuleRight_Manage @ActionId = 2, @InstitutionId = @First, @InstitutionUserId = @InstitutionUserId, @PortalRole = 2;
INSERT INTO @Check SELECT N'818 Staff menu: the two headers, My Profile, Change Password', CASE WHEN (SELECT COUNT(1) FROM @Menu) = 4 AND NOT EXISTS (SELECT 1 FROM @Menu WHERE FeatureId IN (1, 2, 3, 4, 5, 6)) THEN 1 ELSE 0 END;
DELETE @Menu;
INSERT INTO @Out EXEC Institution.usp_ModuleRight_Manage @ActionId = 1, @InstitutionId = @First, @InstitutionUserId = @InstitutionUserId, @PortalRole = 2, @FeatureId = 3;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'818 Staff has no right on Staff by default', CASE WHEN @R = 0 THEN 1 ELSE 0 END;
INSERT INTO Institution.UserModuleAccess (InstitutionUserId, ModuleFeatureId, CanView, CanManage, CreatedBy) VALUES (@InstitutionUserId, 3, 1, 0, 1);
INSERT INTO @Out EXEC Institution.usp_ModuleRight_Manage @ActionId = 1, @InstitutionId = @First, @InstitutionUserId = @InstitutionUserId, @PortalRole = 2, @FeatureId = 3;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'818 View access gives Read Only', CASE WHEN @R = 2 THEN 1 ELSE 0 END;
UPDATE Institution.UserModuleAccess SET CanManage = 1 WHERE InstitutionUserId = @InstitutionUserId AND ModuleFeatureId = 3;
INSERT INTO @Out EXEC Institution.usp_ModuleRight_Manage @ActionId = 1, @InstitutionId = @First, @InstitutionUserId = @InstitutionUserId, @PortalRole = 2, @FeatureId = 3;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'818 Manage access gives Read/Write', CASE WHEN @R = 1 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_ModuleRight_Manage @ActionId = 1, @InstitutionId = @First, @InstitutionUserId = @InstitutionUserId, @PortalRole = 2, @FeatureId = 7;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'818 Staff has Read/Write on My Profile', CASE WHEN @R = 1 THEN 1 ELSE 0 END;

-- 821: profile
INSERT INTO @Profile EXEC Institution.usp_Profile_Manage @ActionId = 1, @UserId = @UserId, @InstitutionId = @First;
INSERT INTO @Check SELECT N'821 profile of the account in the institution', CASE WHEN (SELECT Email FROM @Profile) = @AdminEmail AND (SELECT JobRoleName FROM @Profile) IS NOT NULL THEN 1 ELSE 0 END;
DELETE @Profile;
INSERT INTO @Out EXEC Institution.usp_Profile_Manage @ActionId = 2, @UserId = @UserId, @FirstName = N'  Zz Adaline ', @LastName = N'Portal';
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'821 profile update trims and saves the names', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @UserId AND FirstName = N'Zz Adaline') THEN 1 ELSE 0 END;

-- 820: forgot password and its request limit
INSERT INTO @Reset EXEC Institution.usp_PasswordReset_Manage @ActionId = 1, @Email = @AdminEmail, @TokenHash = @Token2, @ExpiryMinutes = 30, @MaxRequests = 3, @WindowMinutes = 15;
INSERT INTO @Check SELECT N'820 forgot password makes a token', CASE WHEN (SELECT UserId FROM @Reset) = @UserId THEN 1 ELSE 0 END;
DELETE @Reset;
INSERT INTO @Reset EXEC Institution.usp_PasswordReset_Manage @ActionId = 1, @Email = @AdminEmail, @TokenHash = @Token3, @ExpiryMinutes = 30, @MaxRequests = 1, @WindowMinutes = 15;
INSERT INTO @Check SELECT N'820 forgot password over the request limit makes nothing', CASE WHEN NOT EXISTS (SELECT 1 FROM @Reset) THEN 1 ELSE 0 END;
DELETE @Reset;
INSERT INTO @Reset EXEC Institution.usp_PasswordReset_Manage @ActionId = 1, @Email = N'zz.in2.nobody@example.org', @TokenHash = @Token3;
INSERT INTO @Check SELECT N'820 forgot password of an unknown e-mail makes nothing', CASE WHEN NOT EXISTS (SELECT 1 FROM @Reset) THEN 1 ELSE 0 END;
DELETE @Reset;

-- IN19: a second institution with the same Admin e-mail reuses the account
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN2 Portal Clinic', @InstitutionTypeId = 5, @SponsorKind = 1,
     @AdminFirstName = N'Zz Ada', @AdminLastName = N'Portal', @AdminEmail = @AdminEmail, @CreatedBy = 1;
SELECT @Second = Result FROM @Out; DELETE @Out;
SELECT @Count = COUNT(1) FROM dbo.UserDetails WHERE Email = @AdminEmail;
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @Second, @Password = N'Zz-Random-Unknown-3!', @TokenHash = @Token3, @CreatedBy = 1;
INSERT INTO @Check SELECT N'822 IN19: an existing account gets the access, no second account, no token', CASE WHEN (SELECT IsNewAccount FROM @Invite) = 0 AND (SELECT UserId FROM @Invite) = @UserId
     AND (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email = @AdminEmail) = @Count AND NOT EXISTS (SELECT 1 FROM Institution.PasswordReset WHERE TokenHash = @Token3) THEN 1 ELSE 0 END;
DELETE @Invite;
INSERT INTO @Institutions EXEC Institution.usp_Authentication_Manage @ActionId = 2, @UserId = @UserId;
INSERT INTO @Check SELECT N'819 IN19: the account opens two institutions', CASE WHEN (SELECT COUNT(1) FROM @Institutions) = 2 THEN 1 ELSE 0 END;
DELETE @Institutions;

-- IN21: close switches the logins of that institution off, reopen does not switch them on, delete switches them off
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 8, @DioceseId = @DioceseId, @Id = @First, @ClosedOn = '2026-11-30', @ClosedReason = N'Zz test', @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'823 close switches the logins of the institution off', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE UserId = @UserId AND InstitutionId = @First AND IsActive = 0) THEN 1 ELSE 0 END;
INSERT INTO @Check SELECT N'823 close keeps the login of the other institution', CASE WHEN EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE UserId = @UserId AND InstitutionId = @Second AND IsActive = 1) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 9, @DioceseId = @DioceseId, @Id = @First, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'823 reopen does not switch the logins back on', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE UserId = @UserId AND InstitutionId = @First AND IsActive = 0) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 3, @DioceseId = @DioceseId, @Id = @Second, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'823 delete switches the logins of the institution off', CASE WHEN @R = 1 AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE UserId = @UserId AND InstitutionId = @Second AND IsActive = 0) THEN 1 ELSE 0 END;
INSERT INTO @Institutions EXEC Institution.usp_Authentication_Manage @ActionId = 2, @UserId = @UserId;
INSERT INTO @Check SELECT N'819 no institution left to open', CASE WHEN NOT EXISTS (SELECT 1 FROM @Institutions) THEN 1 ELSE 0 END;
DELETE @Institutions;
INSERT INTO @Reset EXEC Institution.usp_PasswordReset_Manage @ActionId = 1, @Email = @AdminEmail, @TokenHash = @Token3, @MaxRequests = 10;
INSERT INTO @Check SELECT N'820 no reset link without an open institution', CASE WHEN NOT EXISTS (SELECT 1 FROM @Reset) THEN 1 ELSE 0 END;
DELETE @Reset;

-- Security review (IN2): no live link, no sign-in; the flag goes with the last login
INSERT INTO @Check SELECT N'823 close / delete clear HasInstitutionPortalAccess of an account with no login left', CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @UserId AND HasInstitutionPortalAccess = 0) THEN 1 ELSE 0 END;
UPDATE dbo.UserDetails SET HasInstitutionPortalAccess = 1 WHERE Id = @UserId;
INSERT INTO @Account EXEC Institution.usp_Authentication_Manage @ActionId = 1, @Email = @AdminEmail, @Password = N'Zz-Portal-Pass2!';
INSERT INTO @Check SELECT N'819 sign-in without a live institution link answers as an unknown e-mail (flag alone is not enough)', CASE WHEN NOT EXISTS (SELECT 1 FROM @Account) THEN 1 ELSE 0 END;
DELETE @Account;
INSERT INTO @Out EXEC Institution.usp_Authentication_Manage @ActionId = 6, @Email = @AdminEmail;
INSERT INTO @Check SELECT N'819 CFR launch without a live institution link finds no account', CASE WHEN NOT EXISTS (SELECT 1 FROM @Out WHERE Result IS NOT NULL) THEN 1 ELSE 0 END;
DELETE @Out;

-- Security review (IN2): 822 action 2 revoke and action 3 replace the Admin (owner side)
DECLARE @Third int, @ThirdUser int, @NewStaff int;
DECLARE @RevokeEmail nvarchar(255) = N'zz.in2.revoke@example.org', @Token4 char(64) = REPLICATE('d', 64), @Token5 char(64) = REPLICATE('e', 64);
INSERT INTO @Out EXEC dbo.usp_Institution_Manage @ActionId = 1, @DioceseId = @DioceseId, @Name = N'Zz IN2 Revoke College', @InstitutionTypeId = 1, @SponsorKind = 1,
     @AdminFirstName = N'Zz Ben', @AdminLastName = N'Revoke', @AdminEmail = @RevokeEmail, @CreatedBy = 1;
SELECT @Third = Result FROM @Out; DELETE @Out;
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @Third, @Password = N'Zz-Random-Unknown-4!', @TokenHash = @Token4, @CreatedBy = 1;
SELECT @ThirdUser = UserId FROM @Invite; DELETE @Invite;
INSERT INTO @Out EXEC Institution.usp_Invitation_Manage @ActionId = 2, @InstitutionId = @Third, @DioceseId = -1, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'822 revoke outside the caller scope answers 0 and changes nothing', CASE WHEN @R = 0 AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE UserId = @ThirdUser AND InstitutionId = @Third AND IsActive = 1) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Invitation_Manage @ActionId = 2, @InstitutionId = @Third, @DioceseId = @DioceseId, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'822 revoke switches the login off, uses the token, clears the staff link and the flag', CASE WHEN @R = 1
     AND EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE UserId = @ThirdUser AND InstitutionId = @Third AND IsActive = 0)
     AND NOT EXISTS (SELECT 1 FROM Institution.PasswordReset WHERE UserId = @ThirdUser AND UsedAt IS NULL)
     AND NOT EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE InstitutionId = @Third AND AccountUserId IS NOT NULL)
     AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @ThirdUser AND HasInstitutionPortalAccess = 0) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Invitation_Manage @ActionId = 2, @InstitutionId = @Third, @DioceseId = @DioceseId, @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'822 revoke again: nothing to revoke (-12)', CASE WHEN @R = -12 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Invitation_Manage @ActionId = 3, @InstitutionId = @Third, @DioceseId = @DioceseId, @AdminFirstName = N'Zz Cy', @AdminLastName = NULL,
     @AdminEmail = N'zz.in2.newadmin@example.org', @UpdatedBy = 1;
SELECT @R = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'822 replace without a last name (-10)', CASE WHEN @R = -10 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Institution.usp_Invitation_Manage @ActionId = 3, @InstitutionId = @Third, @DioceseId = @DioceseId, @AdminFirstName = N'Zz Cy', @AdminLastName = N'New',
     @AdminEmail = N'zz.in2.newadmin@example.org', @UpdatedBy = 1;
SELECT @NewStaff = Result FROM @Out; DELETE @Out;
INSERT INTO @Check SELECT N'822 replace ends the old Admin row and adds the new one', CASE WHEN @NewStaff > 0
     AND (SELECT COUNT(1) FROM dbo.InstitutionStaff WHERE InstitutionId = @Third AND IsDeleted = 0 AND DateTo IS NULL AND IsPortalAdmin = 1) = 1
     AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @NewStaff AND IsPortalAdmin = 1 AND AccountUserId IS NULL AND DateTo IS NULL) THEN 1 ELSE 0 END;
INSERT INTO @Invite EXEC Institution.usp_Invitation_Manage @ActionId = 1, @InstitutionId = @Third, @Password = N'Zz-Random-Unknown-5!', @TokenHash = @Token5, @CreatedBy = 1;
INSERT INTO @Check SELECT N'822 the new Admin is invited after a replace', CASE WHEN (SELECT StaffId FROM @Invite) = @NewStaff AND (SELECT IsNewAccount FROM @Invite) = 1 THEN 1 ELSE 0 END;
DELETE @Invite;

ROLLBACK TRANSACTION;

SELECT CASE WHEN Ok = 1 THEN N'PASS  ' ELSE N'FAIL  ' END + Name AS Result FROM @Check;
SELECT SUM(CASE WHEN Ok = 1 THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Ok = 0 THEN 1 ELSE 0 END) AS Failed, COUNT(1) AS Total FROM @Check;
