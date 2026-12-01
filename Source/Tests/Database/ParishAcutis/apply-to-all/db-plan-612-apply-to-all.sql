-- Volume check of script 612 (ParishAcutis.usp_UserRight_Manage version 5, @ApplyToAll): the all-parishes read (one EXISTS per feature on Parish.ModuleRight) and save
-- (DELETE of every parish's own rows of the role on the saved features), and the all-dioceses read and save, with about 110,000 parish rows of one role.
-- Seeds, inside ONE transaction that is rolled back at the end, an own row of role 7 on 6 Parish features for every live main parish (a parish that changed every one
-- of them: the worst case of the table), then times each call. Prints the timings and the row counts last (the result sets of the calls are printed before them).
-- The successful saves commit only their own nested transaction; a guard stops the script if the outer transaction was ended.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-plan-612-apply-to-all.sql -o <scratch file>     (add SET STATISTICS IO ON to see the reads)
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @t TABLE (Step nvarchar(100), Ms int, Detail nvarchar(200));
DECLARE @start datetime2, @user int, @rights ParishAcutis.UserRightType, @deny ParishAcutis.UserRightType, @dioceseRights ParishAcutis.UserRightType;
SELECT TOP (1) @user = Id FROM ParishAcutis.UserDetails WHERE IsDeleted = 0 ORDER BY Id;
INSERT @rights (FeatureId, AccessRight) VALUES (18, 1), (19, 1), (20, 1), (21, 1), (91, 1), (109, 1);
INSERT @dioceseRights (FeatureId, AccessRight) VALUES (5, 2), (6, 2), (59, 2), (60, 2), (61, 2), (62, 2);

BEGIN TRANSACTION;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT p.Id, 7, r.FeatureId, 2
FROM dbo.Parish AS p
CROSS JOIN @rights AS r
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId = p.Id AND mr.RoleId = 7 AND mr.FeatureId = r.FeatureId);
INSERT @t VALUES (N'seed: own rows of role 7', 0, CONCAT((SELECT COUNT(1) FROM Parish.ModuleRight WHERE RoleId = 7 AND ParishId IS NOT NULL), N' rows'));

SET @start = SYSDATETIME();
EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 2, @PortalId = 3, @RoleId = 7, @ApplyToAll = 1;
INSERT @t VALUES (N'ActionId 2 Parish all (read)', DATEDIFF(millisecond, @start, SYSDATETIME()), NULL);
IF @@TRANCOUNT <> 1 THROW 50001, 'The test transaction was ended.', 1;

SET @start = SYSDATETIME();
EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 3, @PortalId = 3, @RoleId = 7, @ApplyToAll = 1, @Rights = @rights, @UpdatedBy = @user, @CreatedBy = @user;
INSERT @t VALUES (N'ActionId 3 Parish all (save, removes the own rows)', DATEDIFF(millisecond, @start, SYSDATETIME()), CONCAT((SELECT COUNT(1) FROM Parish.ModuleRight WHERE RoleId = 7 AND ParishId IS NOT NULL), N' own rows left'));
IF @@TRANCOUNT <> 1 THROW 50001, 'The test transaction was ended.', 1;

SET @start = SYSDATETIME();
EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 2, @PortalId = 2, @RoleId = 7, @ApplyToAll = 1;
INSERT @t VALUES (N'ActionId 2 Diocese all (read)', DATEDIFF(millisecond, @start, SYSDATETIME()), CONCAT((SELECT COUNT(1) FROM dbo.Diocese WHERE IsDeleted = 0), N' live dioceses'));
IF @@TRANCOUNT <> 1 THROW 50001, 'The test transaction was ended.', 1;

SET @start = SYSDATETIME();
EXEC ParishAcutis.usp_UserRight_Manage @ActionId = 3, @PortalId = 2, @RoleId = 7, @ApplyToAll = 1, @Rights = @dioceseRights, @UpdatedBy = @user, @CreatedBy = @user;
INSERT @t VALUES (N'ActionId 3 Diocese all (save of 6 features)', DATEDIFF(millisecond, @start, SYSDATETIME()), NULL);
IF @@TRANCOUNT <> 1 THROW 50001, 'The test transaction was ended.', 1;

ROLLBACK TRANSACTION;

SELECT Step, Ms, Detail FROM @t;
