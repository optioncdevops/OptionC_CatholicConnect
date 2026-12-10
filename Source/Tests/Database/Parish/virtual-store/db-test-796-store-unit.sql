-- Check of script 796 (Parish.usp_StoreUnit_Manage, usp_StoreUnit_EnsureDefaults): every ActionId, in one transaction that is rolled back.
-- Run: sqlcmd -C -I -b -i db-test-796-store-unit.sql   (the password through SQLCMDPASSWORD)
SET NOCOUNT ON;
BEGIN TRANSACTION;
DECLARE @ParishId int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @UserId int = (SELECT TOP (1) Id FROM dbo.UserDetails ORDER BY Id);
DECLARE @r TABLE (Result int);
DECLARE @new int, @fail int = 0;

-- 1 insert -> new id (100 or more)
INSERT @r EXEC Parish.usp_StoreUnit_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @Name = N'Zz Test Unit', @IsActive = 1;
SELECT TOP (1) @new = Result FROM @r; DELETE @r;
IF @new < 100 BEGIN PRINT 'FAIL insert'; SET @fail += 1; END
-- 1 insert again -> -99 name exists
INSERT @r EXEC Parish.usp_StoreUnit_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @Name = N'zz test unit';
IF (SELECT TOP (1) Result FROM @r) <> -99 BEGIN PRINT 'FAIL duplicate'; SET @fail += 1; END DELETE @r;
-- the parish has its own copy of the five system units, and a copy's name is taken
IF (SELECT COUNT(1) FROM Parish.StoreUnit WHERE ParishId = @ParishId AND Name IN (N'Box', N'Copy', N'Pair', N'Piece', N'Set')) <> 5 BEGIN PRINT 'FAIL copies'; SET @fail += 1; END
INSERT @r EXEC Parish.usp_StoreUnit_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @Name = N'Piece';
IF (SELECT TOP (1) Result FROM @r) <> -99 BEGIN PRINT 'FAIL copy name'; SET @fail += 1; END DELETE @r;
-- the list shows the parish's units only, and no item of the parish uses a system unit
EXEC Parish.usp_StoreUnit_Manage @ActionId = 5, @ParishId = @ParishId, @PageNumber = 1, @PageSize = 50;
IF EXISTS (SELECT 1 FROM Parish.StoreItem AS i JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId WHERE u.ParishId IS NULL) BEGIN PRINT 'FAIL item on system unit'; SET @fail += 1; END
-- 2 update -> 1, unknown id -> 0
INSERT @r EXEC Parish.usp_StoreUnit_Manage @ActionId = 2, @ParishId = @ParishId, @UserId = @UserId, @Id = @new, @Name = N'Zz Test Unit 2', @IsActive = 0;
IF (SELECT TOP (1) Result FROM @r) <> 1 BEGIN PRINT 'FAIL update'; SET @fail += 1; END DELETE @r;
INSERT @r EXEC Parish.usp_StoreUnit_Manage @ActionId = 2, @ParishId = @ParishId, @UserId = @UserId, @Id = 999999, @Name = N'Nope';
IF (SELECT TOP (1) Result FROM @r) <> 0 BEGIN PRINT 'FAIL update not found'; SET @fail += 1; END DELETE @r;
-- a system unit cannot be changed or deleted (-5 or 0, never 1)
DECLARE @sys int = (SELECT TOP (1) Id FROM Parish.StoreUnit WHERE ParishId IS NULL ORDER BY Id);
INSERT @r EXEC Parish.usp_StoreUnit_Manage @ActionId = 3, @ParishId = @ParishId, @UserId = @UserId, @Id = @sys;
IF (SELECT TOP (1) Result FROM @r) = 1 BEGIN PRINT 'FAIL system delete'; SET @fail += 1; END DELETE @r;
-- 4 get, 5 list
EXEC Parish.usp_StoreUnit_Manage @ActionId = 4, @ParishId = @ParishId, @UserId = @UserId, @Id = @new;
EXEC Parish.usp_StoreUnit_Manage @ActionId = 5, @ParishId = @ParishId, @UserId = @UserId, @PageNumber = 1, @PageSize = 50, @SortBy = N'items', @SortDescending = 1;
-- 3 delete -> 1, then 0
INSERT @r EXEC Parish.usp_StoreUnit_Manage @ActionId = 3, @ParishId = @ParishId, @UserId = @UserId, @Id = @new;
IF (SELECT TOP (1) Result FROM @r) <> 1 BEGIN PRINT 'FAIL delete'; SET @fail += 1; END DELETE @r;
INSERT @r EXEC Parish.usp_StoreUnit_Manage @ActionId = 3, @ParishId = @ParishId, @UserId = @UserId, @Id = @new;
IF (SELECT TOP (1) Result FROM @r) <> 0 BEGIN PRINT 'FAIL delete again'; SET @fail += 1; END DELETE @r;
PRINT CONCAT('Failures: ', @fail);
ROLLBACK TRANSACTION;
