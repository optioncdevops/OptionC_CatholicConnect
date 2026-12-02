-- Check of script 636 (ParishAcutis.usp_Role_Manage and the Role Details menu feature 17). Run with sqlcmd -C -I -b -i against optionccom_parish after 636 has been applied
-- (twice: the script is re-runnable). The procedure rolls back by itself on a refusal, so the test has no outer transaction and its Result cannot be captured with INSERT ... EXEC: read the expectation printed before
-- each call, and the PASS / FAIL lines at the end check the stored state. The test creates only roles named "Zz Auditor 608..." and moves one existing user to one of them for a moment; it removes the roles and puts the user back at the end.
-- Run on 2026-11-30 against a scratch LocalDB copy of the four tables the script touches (ParishAcutis.Role, UserDetails, ModuleFeature, ModuleRight), not against optionccom_parish
-- (no database secret available): every expectation held and every state check printed PASS.
SET NOCOUNT ON;

DECLARE @log TABLE (Seq int IDENTITY (1, 1), Line nvarchar(200));
DECLARE @id int, @id2 int, @testUser int, @testUserRole int;
SELECT TOP 1 @testUser = Id, @testUserRole = RoleId FROM ParishAcutis.UserDetails WHERE IsDeleted = 0 ORDER BY Id;

PRINT '-- R-1 insert (name trimmed): Result = the new id (> 5)';
EXEC ParishAcutis.usp_Role_Manage @ActionId = 1, @Name = N'  Zz Auditor 608  ', @CreatedBy = 1;
SELECT @id = Id FROM ParishAcutis.Role WHERE Name = N'Zz Auditor 608' AND IsDeleted = 0;
INSERT INTO @log (Line) SELECT CASE WHEN @id > 5 AND EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = @id AND IsSystem = 0 AND CreatedBy = 1) THEN 'PASS R-1 inserted, trimmed, custom role, creator stored' ELSE 'FAIL R-1' END;

PRINT '-- R-2 the same name again: Result -1';
EXEC ParishAcutis.usp_Role_Manage @ActionId = 1, @Name = N'zz auditor 608', @CreatedBy = 1;

PRINT '-- R-3 rename: Result 1';
EXEC ParishAcutis.usp_Role_Manage @ActionId = 2, @Id = @id, @Name = N'Zz Auditor 608b', @UpdatedBy = 1;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = @id AND Name = N'Zz Auditor 608b' AND UpdatedBy = 1 AND UpdatedAt IS NOT NULL) THEN 'PASS R-3 renamed with the updater stamped' ELSE 'FAIL R-3' END;

PRINT '-- R-4 rename to the name of another role: Result -1';
EXEC ParishAcutis.usp_Role_Manage @ActionId = 2, @Id = @id, @Name = N'Developer', @UpdatedBy = 1;

PRINT '-- R-5 rename a system role: Result -2';
EXEC ParishAcutis.usp_Role_Manage @ActionId = 2, @Id = 1, @Name = N'Renamed Admin', @UpdatedBy = 1;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1 AND Name = N'Acutis Admin') THEN 'PASS R-5 the system role keeps its name' ELSE 'FAIL R-5' END;

PRINT '-- R-6 rename an unknown id: Result 0';
EXEC ParishAcutis.usp_Role_Manage @ActionId = 2, @Id = 999999, @Name = N'x', @UpdatedBy = 1;

PRINT '-- R-7 get by id: one row (Name Zz Auditor 608b, IsSystem 0, UserCount 0)';
EXEC ParishAcutis.usp_Role_Manage @ActionId = 4, @Id = @id;

PRINT '-- R-8 list searched on "zz auditor": one row, then TotalCount 1';
EXEC ParishAcutis.usp_Role_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 50, @Search = N'zz auditor', @SortBy = N'name', @SortDescending = 0;

PRINT '-- R-9 list sorted by users descending, page size 2: Acutis Admin (2 users) first, then Member Service (1 user); TotalCount = number of roles';
EXEC ParishAcutis.usp_Role_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 2, @SortBy = N'users', @SortDescending = 1;

PRINT '-- R-10 list searched on "system" sorted by type: the five system roles, TotalCount 5';
EXEC ParishAcutis.usp_Role_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 10, @Search = N'system', @SortBy = N'type', @SortDescending = 0;

PRINT '-- R-11 delete a role that a user has: Result -3';
UPDATE ParishAcutis.UserDetails SET RoleId = @id WHERE Id = @testUser;
EXEC ParishAcutis.usp_Role_Manage @ActionId = 3, @Id = @id, @UpdatedBy = 1;

PRINT '-- R-12 delete a system role: Result -2';
EXEC ParishAcutis.usp_Role_Manage @ActionId = 3, @Id = 1, @UpdatedBy = 1;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1 AND IsDeleted = 0) THEN 'PASS R-12 the system role is still there' ELSE 'FAIL R-12' END;

PRINT '-- R-13 delete a free custom role that has a menu right: Result 1';
UPDATE ParishAcutis.UserDetails SET RoleId = @testUserRole WHERE Id = @testUser;
INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight) VALUES (@id, 5, 2);
EXEC ParishAcutis.usp_Role_Manage @ActionId = 3, @Id = @id, @UpdatedBy = 1;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = @id AND IsDeleted = 1) AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight WHERE RoleId = @id) THEN 'PASS R-13 soft deleted and its rights removed' ELSE 'FAIL R-13' END;

PRINT '-- R-14 delete it again: Result 0; the name can be used again: Result = a new id';
EXEC ParishAcutis.usp_Role_Manage @ActionId = 3, @Id = @id, @UpdatedBy = 1;
EXEC ParishAcutis.usp_Role_Manage @ActionId = 1, @Name = N'Zz Auditor 608b', @CreatedBy = 1;
SELECT @id2 = Id FROM ParishAcutis.Role WHERE Name = N'Zz Auditor 608b' AND IsDeleted = 0;
INSERT INTO @log (Line) SELECT CASE WHEN @id2 > @id THEN 'PASS R-14 the name of a deleted role is free again' ELSE 'FAIL R-14' END;

PRINT '-- R-15 get a deleted role: no row';
EXEC ParishAcutis.usp_Role_Manage @ActionId = 4, @Id = @id;

PRINT '-- R-16 an unknown ActionId ends in an error (50001) inside TRY below';
BEGIN TRY
    EXEC ParishAcutis.usp_Role_Manage @ActionId = 99;
    INSERT INTO @log (Line) VALUES ('FAIL R-16 no error');
END TRY
BEGIN CATCH
    INSERT INTO @log (Line) SELECT CASE WHEN ERROR_NUMBER() = 50001 THEN 'PASS R-16 unknown ActionId throws 50001' ELSE 'FAIL R-16' END;
END CATCH;

INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature WHERE Id = 17 AND RoutePath = N'/role-details' AND IsActive = 1 AND Kind = 1)
                                     AND EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight WHERE RoleId = 1 AND FeatureId = 17 AND AccessRight = 1) THEN 'PASS R-17 menu feature 17 and the administrator right' ELSE 'FAIL R-17' END;

SELECT Line FROM @log ORDER BY Seq;


-- Clean up: the test roles and their rights are removed, the moved user is already back.
UPDATE ParishAcutis.UserDetails SET RoleId = @testUserRole WHERE Id = @testUser;
DELETE FROM ParishAcutis.ModuleRight WHERE RoleId IN (SELECT Id FROM ParishAcutis.Role WHERE Name LIKE N'Zz Auditor 608%');
DELETE FROM ParishAcutis.Role WHERE Name LIKE N'Zz Auditor 608%';
