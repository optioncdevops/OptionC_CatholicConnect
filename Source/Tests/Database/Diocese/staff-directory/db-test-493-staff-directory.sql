-- Check of 493_Diocese_Staff_Directory.sql: Diocese.usp_Staff_Manage ActionId 5 (the staff directory) lists the administrator and every diocese-portal account with the role, and the update,
-- get and delete actions still refuse an administrator or an account without a staff record. Everything runs inside ONE transaction that is rolled back, so the database is left as it was.
-- Run with sqlcmd -C -I -b -i against optionccom_parish. The expected result of each call is in the PRINT line before it (ActionId 5 answers two result sets, so INSERT ... EXEC cannot
-- capture it; read the rows).
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @d int = (SELECT TOP 1 d.Id FROM dbo.Diocese AS d
                  WHERE d.IsDeleted = 0 AND d.AdminUserId IS NOT NULL
                    AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.DioceseId = d.Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0 AND u.Id <> d.AdminUserId)
                  ORDER BY d.Id);
DECLARE @admin int = (SELECT AdminUserId FROM dbo.Diocese WHERE Id = @d);
DECLARE @plain int = (SELECT TOP 1 u.Id FROM dbo.UserDetails AS u
                      WHERE u.DioceseId = @d AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0 AND u.Id <> @admin
                        AND NOT EXISTS (SELECT 1 FROM Diocese.Staff AS s WHERE s.UserId = u.Id AND s.IsDeleted = 0)
                      ORDER BY u.Id);
DECLARE @staff int = (SELECT TOP 1 u.Id FROM dbo.UserDetails AS u
                      WHERE u.DioceseId = @d AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0 AND u.Id NOT IN (@admin, @plain)
                      ORDER BY u.Id DESC);
-- A staff record for one account, and one account without diocese-portal access, both inside the transaction.
IF NOT EXISTS (SELECT 1 FROM Diocese.Staff WHERE UserId = @staff)
    INSERT INTO Diocese.Staff (UserId, DioceseId, Code) VALUES (@staff, @d, N'ZZTEST493');
ELSE
    UPDATE Diocese.Staff SET IsDeleted = 0, Code = N'ZZTEST493', DioceseId = @d WHERE UserId = @staff;
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess)
VALUES (@d, N'zz.test.493.noportal@test.local', 0x01, N'Qqnoportal', N'NoPortal', 7, 0);
DECLARE @noPortal int = CAST(SCOPE_IDENTITY() AS int);
DECLARE @expected int = (SELECT COUNT(*) FROM dbo.UserDetails WHERE DioceseId = @d AND ParishId IS NULL AND HasDiocesePortalAccess = 1 AND IsDeleted = 0);
PRINT CONCAT('diocese ', @d, ', administrator ', @admin, ', account without staff record ', @plain, ', staff ', @staff, ', no portal ', @noPortal, ', diocese-portal accounts ', @expected);

PRINT CONCAT('1. search the administrator''s login e-mail: expect one row Id ', @admin, ', IsAdministrator 1, HasStaffRecord 0, a RoleName; TotalCount 1');
DECLARE @adminEmail nvarchar(100) = (SELECT LEFT(Email, 100) FROM dbo.UserDetails WHERE Id = @admin);
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 10, @Search = @adminEmail;

PRINT CONCAT('2. search code ZZTEST4: expect one row Id ', @staff, ', Code ZZTEST493, HasStaffRecord 1; TotalCount 1');
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 10, @Search = N'ZZTEST4';

PRINT '3. search Qqnoportal (the account without diocese-portal access): expect no row; TotalCount 0';
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 10, @Search = N'Qqnoportal';

PRINT CONCAT('4. first page of 3 sorted by role: expect 3 rows, every RoleName filled, Code NULL where HasStaffRecord 0; TotalCount ', @expected);
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 3, @SortBy = N'role';

PRINT '5. search by the administrator''s role name: expect the administrator among the rows';
DECLARE @adminRole nvarchar(100) = (SELECT r.Name FROM dbo.UserDetails AS u INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId WHERE u.Id = @admin);
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 5, @Search = @adminRole;

PRINT CONCAT('6. every sort key, descending, page 1 of 2 (code, lastName, mobile, email, isActive, role, unknown): expect 2 rows each and TotalCount ', @expected);
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 2, @SortBy = N'code', @SortDescending = 1;
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 2, @SortBy = N'lastName', @SortDescending = 1;
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 2, @SortBy = N'mobile', @SortDescending = 1;
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 2, @SortBy = N'email', @SortDescending = 1;
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 2, @SortBy = N'isActive', @SortDescending = 1;
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 2, @SortBy = N'role', @SortDescending = 1;
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @PageSize = 2, @SortBy = N'unknown', @SortDescending = 1;

PRINT '7. get by id of the administrator: expect two empty result sets (not found)';
EXEC Diocese.usp_Staff_Manage @ActionId = 4, @DioceseId = @d, @Id = @admin;

PRINT '8. delete of the administrator, then of the account without a staff record: expect Result 0 twice';
EXEC Diocese.usp_Staff_Manage @ActionId = 3, @DioceseId = @d, @Id = @admin, @CallerId = -1, @UpdatedBy = -1;
EXEC Diocese.usp_Staff_Manage @ActionId = 3, @DioceseId = @d, @Id = @plain, @CallerId = -1, @UpdatedBy = -1;

PRINT '9. update of the administrator: expect Result 0';
EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = @admin, @CallerId = -1, @UpdatedBy = -1, @LoginEmail = N'zz.test.493@test.local', @FirstName = N'Zz',
                              @PrimaryRoleId = 7, @RoleIds = N'[7]';

ROLLBACK TRANSACTION;
PRINT 'rolled back';
