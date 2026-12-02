-- Check of script 638 (ParishAcutis.usp_User_Manage ActionId 8 set status and ActionId 9 reset password). Run with sqlcmd -C -I -b -i against optionccom_parish after 638 has been applied.
-- The procedure rolls back by itself on a refusal, so the test has no outer transaction: each call's expectation is printed before it, and the PASS / FAIL lines at the end check the stored state.
-- The test adds two accounts "zz611.*@example.org" (one a plain role, one the Acutis Admin role 1) and removes them at the end; it needs an active, not deleted Acutis Admin (role 1) account as the caller.
SET NOCOUNT ON;

DECLARE @log TABLE (Seq int IDENTITY (1, 1), Line nvarchar(200));
DECLARE @caller int, @plain int, @admin int, @country int, @plainRole int, @before varbinary(512), @after varbinary(512);
SELECT TOP 1 @caller = Id FROM ParishAcutis.UserDetails WHERE RoleId = 1 AND IsActive = 1 AND IsDeleted = 0 ORDER BY Id;
SELECT TOP 1 @country = c.Id FROM dbo.Country AS c WHERE c.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) ORDER BY c.Id;
SELECT TOP 1 @plainRole = Id FROM ParishAcutis.Role WHERE IsDeleted = 0 AND Id <> 1 ORDER BY Id;

DECLARE @made TABLE (Result int, PreviousPhotoFileName nvarchar(255));
INSERT INTO @made EXEC ParishAcutis.usp_User_Manage @ActionId = 1, @Email = N'zz611.plain@example.org', @Password = N'Test!Passw0rd1', @FirstName = N'Zz', @LastName = N'Plain', @Gender = 0, @CellPhone = N'(555) 123-4567', @OfficePhone = N'(555) 123-4567', @Address1 = N'1 Test', @City = N'Test', @CountryId = @country, @ZipCode = N'1', @RoleId = @plainRole, @IsActive = 1, @CreatedBy = @caller;
SELECT @plain = Result FROM @made; DELETE FROM @made;
INSERT INTO @made EXEC ParishAcutis.usp_User_Manage @ActionId = 1, @Email = N'zz611.admin@example.org', @Password = N'Test!Passw0rd1', @FirstName = N'Zz', @LastName = N'Admin', @Gender = 0, @CellPhone = N'(555) 123-4567', @OfficePhone = N'(555) 123-4567', @Address1 = N'1 Test', @City = N'Test', @CountryId = @country, @ZipCode = N'1', @RoleId = 1, @IsActive = 1, @CreatedBy = @caller;
SELECT @admin = Result FROM @made;

PRINT '-- S-1 deactivate a plain account: Result 1';
EXEC ParishAcutis.usp_User_Manage @ActionId = 8, @Id = @plain, @IsActive = 0, @UpdatedBy = @caller;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Id = @plain AND IsActive = 0 AND UpdatedBy = @caller AND UpdatedAt IS NOT NULL) THEN 'PASS S-1 deactivated, updater stamped' ELSE 'FAIL S-1' END;

PRINT '-- S-2 activate it again: Result 1';
EXEC ParishAcutis.usp_User_Manage @ActionId = 8, @Id = @plain, @IsActive = 1, @UpdatedBy = @caller;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Id = @plain AND IsActive = 1) THEN 'PASS S-2 activated' ELSE 'FAIL S-2' END;

PRINT '-- S-3 the own account: Result -10';
EXEC ParishAcutis.usp_User_Manage @ActionId = 8, @Id = @caller, @IsActive = 0, @UpdatedBy = @caller;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Id = @caller AND IsActive = 1) THEN 'PASS S-3 the own account stays active' ELSE 'FAIL S-3' END;

PRINT '-- S-4 an unknown id: Result 0';
EXEC ParishAcutis.usp_User_Manage @ActionId = 8, @Id = 999999999, @IsActive = 0, @UpdatedBy = @caller;

PRINT '-- S-5 an Acutis Admin account changed by a caller who is not an admin (the plain account): Result -8';
EXEC ParishAcutis.usp_User_Manage @ActionId = 8, @Id = @admin, @IsActive = 0, @UpdatedBy = @plain;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Id = @admin AND IsActive = 1) THEN 'PASS S-5 the admin account is untouched' ELSE 'FAIL S-5' END;

PRINT '-- S-6 an Acutis Admin account changed by an admin: Result 1';
EXEC ParishAcutis.usp_User_Manage @ActionId = 8, @Id = @admin, @IsActive = 0, @UpdatedBy = @caller;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Id = @admin AND IsActive = 0) THEN 'PASS S-6 deactivated by an admin' ELSE 'FAIL S-6' END;

PRINT '-- P-1 reset the password of the plain account: Result 1 (the stored value changes, and is not the typed text)';
SELECT @before = PasswordEncrypted FROM ParishAcutis.UserDetails WHERE Id = @plain;
EXEC ParishAcutis.usp_User_Manage @ActionId = 9, @Id = @plain, @Password = N'Other!Passw0rd2', @UpdatedBy = @caller;
SELECT @after = PasswordEncrypted FROM ParishAcutis.UserDetails WHERE Id = @plain;
INSERT INTO @log (Line) SELECT CASE WHEN @before <> @after AND @after <> CAST(N'Other!Passw0rd2' AS varbinary(512)) THEN 'PASS P-1 password replaced and encrypted' ELSE 'FAIL P-1' END;

PRINT '-- P-2 the own account: Result -11';
SELECT @before = PasswordEncrypted FROM ParishAcutis.UserDetails WHERE Id = @caller;
EXEC ParishAcutis.usp_User_Manage @ActionId = 9, @Id = @caller, @Password = N'Other!Passw0rd2', @UpdatedBy = @caller;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Id = @caller AND PasswordEncrypted = @before) THEN 'PASS P-2 the own password is unchanged' ELSE 'FAIL P-2' END;

PRINT '-- P-3 an unknown id: Result 0';
EXEC ParishAcutis.usp_User_Manage @ActionId = 9, @Id = 999999999, @Password = N'Other!Passw0rd2', @UpdatedBy = @caller;

PRINT '-- P-4 an Acutis Admin account reset by a caller who is not an admin: Result -8';
SELECT @before = PasswordEncrypted FROM ParishAcutis.UserDetails WHERE Id = @admin;
EXEC ParishAcutis.usp_User_Manage @ActionId = 9, @Id = @admin, @Password = N'Other!Passw0rd2', @UpdatedBy = @plain;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Id = @admin AND PasswordEncrypted = @before) THEN 'PASS P-4 the admin password is unchanged' ELSE 'FAIL P-4' END;

-- cleanup: the two test accounts are removed
DELETE FROM ParishAcutis.UserDetails WHERE Id IN (@plain, @admin) AND Email LIKE N'zz611.%@example.org';
INSERT INTO @log (Line) SELECT CASE WHEN NOT EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Email LIKE N'zz611.%@example.org') THEN 'PASS cleanup, no test account left' ELSE 'FAIL cleanup' END;

SELECT Line FROM @log ORDER BY Seq;
