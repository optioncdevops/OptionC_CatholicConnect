-- Database test of script 485 (the Virtual Store: Parish.usp_StoreCategory_Manage, usp_StoreItem_Manage, usp_StoreCatalog_Manage, usp_StoreSetting_Manage and the menu rows 117 and
-- 118): every action and every result code in ONE transaction that is rolled back at the end, with fictional data (a temporary diocese, a parish and a second parish to prove the
-- scope, one user). Nothing is left behind. The row-returning actions with several result sets (get, list, options, banner, catalogue) are checked through the tables and, for the
-- catalogue, through the visible counts; the THROW case (an unknown action) runs after the rollback because a THROW dooms an open transaction.
-- Status of this file: run on the development database on 2026-11-25 after script 485 was applied: 44 of 44 cases passed and the unknown ActionId case passed; nothing was left behind.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-485-virtual-store.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
CREATE TABLE #x (Result int);
CREATE TABLE #i (Result int, StoredFileName nvarchar(100));
GO

DECLARE @d int, @p int, @p2 int, @u int, @cat int, @cat2 int, @catOff int, @it int, @it2 int, @it3 int, @img int, @img2 int, @n int, @v bigint, @res int;
DECLARE @ids Parish.StoreIdType, @q Parish.StoreQuantityType, @h Parish.StoreHourType;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Store Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZSTP1', N'ZZ Store Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZSTP2', N'ZZ Store Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550200', N'other@zz.test', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.store.staff@test.local', 0x01, N'Sam', N'Staff', 1);
SET @u = SCOPE_IDENTITY();

-- Menu rows and default rights
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'menu: 117 is a top link of /virtual-store   118 its child /virtual-store/settings', N'Virtual Store|1|/virtual-store|NULL;Store Settings|2|/virtual-store/settings|117',
     (SELECT STRING_AGG(CONCAT(Title, N'|', Kind, N'|', RoutePath, N'|', ISNULL(CAST(ParentId AS nvarchar(10)), N'NULL')), N';') WITHIN GROUP (ORDER BY Id) FROM Parish.ModuleFeature WHERE Id IN (117, 118));
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'rights: roles 1, 6, 7 Read/Write and 10, 11, 12 Read Only on 117; only role 1 on 118', N'1:1,6:1,7:1,10:2,11:2,12:2|1:1',
     CONCAT((SELECT STRING_AGG(CONCAT(RoleId, N':', AccessRight), N',') WITHIN GROUP (ORDER BY RoleId) FROM Parish.ModuleRight WHERE ParishId IS NULL AND FeatureId = 117), N'|',
            (SELECT STRING_AGG(CONCAT(RoleId, N':', AccessRight), N',') WITHIN GROUP (ORDER BY RoleId) FROM Parish.ModuleRight WHERE ParishId IS NULL AND FeatureId = 118));

-- Settings: the defaults, the save, the currency rule
SELECT @n = COUNT(1) FROM Parish.StoreSetting WHERE ParishId = @p;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'setting: no row before the first save (the get answers the defaults)', N'0', CAST(@n AS nvarchar(12)));

INSERT INTO @h (DayOfWeek, IsOpen, OpenTime, CloseTime) VALUES (1, 1, '09:00', '13:00'), (7, 0, NULL, NULL);
INSERT INTO #x EXEC Parish.usp_StoreSetting_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @IsEnabled = 0, @StoreName = N'  ', @ShowPrices = 1, @Currency = NULL, @Hours = @h;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'setting save 2: prices without a currency are refused (-4)', N'-4', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreSetting_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @IsEnabled = 0, @StoreName = N'  ', @ShowPrices = 1, @Currency = N'usd', @ShowQuantity = 1, @StaleAfterDays = 30, @Hours = @h;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'setting save 2: done; a blank name becomes "Parish Store", the currency is upper case, two hours rows', N'1 Parish Store USD 2',
     CONCAT(@res, N' ', StoreName, N' ', Currency, N' ', (SELECT COUNT(1) FROM Parish.StoreHour WHERE ParishId = @p)) FROM Parish.StoreSetting WHERE ParishId = @p;

INSERT INTO #x EXEC Parish.usp_StoreSetting_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @IsEnabled = 0, @StoreName = N'Our Store', @ShowPrices = 0, @Hours = @h;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'setting save 2 again: updates the same row (one row, new name)', N'1 1 Our Store',
     CONCAT(@res, N' ', (SELECT COUNT(1) FROM Parish.StoreSetting WHERE ParishId = @p), N' ', StoreName) FROM Parish.StoreSetting WHERE ParishId = @p;

INSERT INTO #x EXEC Parish.usp_StoreSetting_Manage @ActionId = 2, @ParishId = -1, @UserId = @u, @StoreName = N'X';
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'setting save 2: a parish that is gone answers 0', N'0', CAST(@res AS nvarchar(12)));

-- Categories
INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Name = N'  Books   And  Resources ', @Description = N'Prayer books', @DisplayOrder = 2, @IsInUse = 1;
SELECT @cat = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'category insert 1: new id; the name is trimmed and the inner spaces collapse', N'>0 Books And Resources',
     CONCAT(CASE WHEN @cat > 0 THEN N'>0' ELSE CAST(@cat AS nvarchar(12)) END, N' ', Name) FROM Parish.StoreCategory WHERE Id = @cat;

INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Name = N'books and resources';
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'category insert 1: the same name in another case and spacing is refused (-99)', N'-99', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p2, @UserId = @u, @Name = N'Books And Resources';
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'category insert 1: another parish may use the name', N'>0', CASE WHEN @res > 0 THEN N'>0' ELSE CAST(@res AS nvarchar(12)) END);

INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Name = N'Seasonal Items';
SELECT @cat2 = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Name = N'Hidden Items', @IsInUse = 0;
SELECT @catOff = Result FROM #x; DELETE FROM #x;

INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = @cat2, @Name = N'Books And Resources';
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'category update 2: a name another category uses is refused (-99)', N'-99', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = @cat2, @Name = N'Seasonal Items', @Description = N'Advent and Lent', @DisplayOrder = 3, @IsInUse = 1;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'category update 2: done, the description is stored, UpdatedBy is the user', N'1 Advent and Lent 1',
     CONCAT(@res, N' ', Description, N' ', CASE WHEN UpdatedBy = @u THEN 1 ELSE 0 END) FROM Parish.StoreCategory WHERE Id = @cat2;

INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 2, @ParishId = @p2, @UserId = @u, @Id = @cat2, @Name = N'Hijack';
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'category update 2: a category of another parish answers 0', N'0', CAST(@res AS nvarchar(12)));

-- Items
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Wooden  Rosary ', @Code = N' R-1 ', @ShortDescription = N'Olive wood.',
     @Quantity = 5, @UnitId = 1, @LowStockLevel = 2, @Price = 12.50, @PriceNote = N'Each', @NotesForOffice = N'Shelf 2', @PublishStatus = 1;
SELECT @it = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'item insert 1: a Draft; name and code trimmed; the first history row is Created', N'>0 Wooden Rosary R-1 1 0 Created',
     CONCAT(CASE WHEN @it > 0 THEN N'>0' ELSE CAST(@it AS nvarchar(12)) END, N' ', Name, N' ', Code, N' ', PublishStatus, N' ', WasPublished, N' ',
            (SELECT TOP (1) Field FROM Parish.StoreItemLog WHERE ItemId = @it ORDER BY Id)) FROM Parish.StoreItem WHERE Id = @it;

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'wooden rosary', @Quantity = 1;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item insert 1: the same name in the same category is refused (-99)', N'-99', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat2, @Name = N'Wooden Rosary', @Code = N'r-1', @Quantity = 1;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item insert 1: the same name in another category is allowed but the same code in the parish is refused (-98)', N'-98', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @catOff, @Name = N'In Hidden', @Quantity = 1;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item insert 1: a category that is not in use is refused (-4)', N'-4', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p2, @UserId = @u, @CategoryId = @cat, @Name = N'Cross Parish', @Quantity = 1;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item insert 1: a category of another parish is refused (-4)', N'-4', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Bad Quantity', @Quantity = -1;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item insert 1: a negative quantity is refused (-11)', N'-11', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Bad Unit', @Quantity = 1, @UnitId = 9;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item insert 1: an unknown unit is refused (-6)', N'-6', CAST(@res AS nvarchar(12)));

-- Delete: a Draft that was never published
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Throwaway', @Quantity = 1, @PublishStatus = 1;
SELECT @it3 = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @it3;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'item delete 3: a never-published Draft is soft deleted', N'1 1', CONCAT(@res, N' ', IsDeleted) FROM Parish.StoreItem WHERE Id = @it3;

-- Status: publish, wrong state, unpublish, archive, restore, feature
INSERT INTO @ids (Id) VALUES (@it);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @Operation = 1, @Ids = @ids;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'item status 7: Publish changes one item and sets WasPublished', N'1 2 1', CONCAT(@res, N' ', PublishStatus, N' ', WasPublished) FROM Parish.StoreItem WHERE Id = @it;

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @Operation = 1, @Ids = @ids;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item status 7: Publish of an item already published answers -12 for one item', N'-12', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @it;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item delete 3: a published item cannot be deleted (-9)', N'-9', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @Operation = 5, @Ids = @ids;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'item status 7: Feature sets the flag on one item', N'1 1', CONCAT(@res, N' ', IsFeatured) FROM Parish.StoreItem WHERE Id = @it;

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 7, @ParishId = @p2, @UserId = @u, @Operation = 3, @Ids = @ids;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item status 7: an item of another parish is not found (0)', N'0', CAST(@res AS nvarchar(12)));

-- Quantity
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @Id = @it, @Quantity = -2, @IsAdjustment = 1, @Reason = N'Gift';
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'item quantity 8: an adjustment of -2 leaves 3 and writes a history row with the reason', N'1 3 Quantity 5 3 Adjustment: Gift',
     CONCAT(@res, N' ', i.Quantity, N' ', l.Field, N' ', l.OldValue, N' ', l.NewValue, N' ', l.Reason)
     FROM Parish.StoreItem AS i CROSS APPLY (SELECT TOP (1) * FROM Parish.StoreItemLog WHERE ItemId = i.Id AND Field = N'Quantity' ORDER BY Id DESC) AS l WHERE i.Id = @it;

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @Id = @it, @Quantity = -10, @IsAdjustment = 1;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item quantity 8: an adjustment below zero is refused (-11)', N'-11', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @Id = @it, @Quantity = 3, @Reason = N'Recount';
SELECT @res = Result FROM #x; DELETE FROM #x;
SELECT @n = COUNT(1) FROM Parish.StoreItemLog WHERE ItemId = @it AND Field = N'Quantity';
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item quantity 8: the same quantity is done without a new history row (two rows so far: the opening stock and the adjustment)', N'1 2', CONCAT(@res, N' ', @n));

-- Update with the row version
SELECT @v = CONVERT(bigint, RowVer) FROM Parish.StoreItem WHERE Id = @it;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = @it, @RowVersion = 1, @CategoryId = @cat, @Name = N'Wooden Rosary', @Quantity = 3;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item update 2: a stale row version is refused (-8)', N'-8', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = @it, @RowVersion = @v, @CategoryId = @cat, @Name = N'Wooden Rosary', @Code = N'R-1', @ShortDescription = N'Olive wood.',
     @Quantity = 3, @UnitId = 1, @LowStockLevel = 2, @Price = 12.50, @PriceNote = N'Each', @NotesForOffice = N'Shelf 2';
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'item update 2: nothing changed is done and does not move the row version or UpdatedAt', N'1 same',
     CONCAT(@res, N' ', CASE WHEN CONVERT(bigint, RowVer) = @v THEN N'same' ELSE N'moved' END) FROM Parish.StoreItem WHERE Id = @it;

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = @it, @RowVersion = @v, @CategoryId = @cat, @Name = N'Wooden Rosary', @Code = N'R-1', @ShortDescription = N'Olive wood, blessed.',
     @Quantity = 3, @UnitId = 1, @LowStockLevel = 2, @Price = 12.50, @PriceNote = N'Each', @NotesForOffice = N'Shelf 2';
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'item update 2: a real change is done, the row version moves and UpdatedBy is the user', N'1 moved 1',
     CONCAT(@res, N' ', CASE WHEN CONVERT(bigint, RowVer) = @v THEN N'same' ELSE N'moved' END, N' ', CASE WHEN UpdatedBy = @u THEN 1 ELSE 0 END) FROM Parish.StoreItem WHERE Id = @it;

-- Photos: five at most, the first is the main one, removing the main promotes the next
DECLARE @k int = 1;
WHILE @k <= 5
BEGIN
    INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @Id = @it, @OriginalFileName = N'p.png', @StoredFileName = @k, @SizeBytes = 100;
    IF @k = 1 SELECT @img = Result FROM #x;
    IF @k = 2 SELECT @img2 = Result FROM #x;
    DELETE FROM #x;
    SET @k += 1;
END;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'item image 10: five photos are added; only the first is main', N'5 1 1', CONCAT(COUNT(1), N' ', SUM(CAST(IsMain AS int)), N' ', MAX(CASE WHEN Id = @img AND IsMain = 1 THEN 1 ELSE 0 END)) FROM Parish.StoreItemImage WHERE ItemId = @it;

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @Id = @it, @OriginalFileName = N'p.png', @StoredFileName = N'six', @SizeBytes = 100;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item image 10: a sixth photo is refused (-3)', N'-3', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 12, @ParishId = @p, @UserId = @u, @Id = @it, @ImageId = @img2;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'item image 12: the main photo moves to the chosen one and stays unique', N'1 1 1', CONCAT(@res, N' ', COUNT(CASE WHEN IsMain = 1 THEN 1 END), N' ', MAX(CASE WHEN Id = @img2 AND IsMain = 1 THEN 1 ELSE 0 END)) FROM Parish.StoreItemImage WHERE ItemId = @it;

INSERT INTO #i EXEC Parish.usp_StoreItem_Manage @ActionId = 11, @ParishId = @p, @UserId = @u, @Id = @it, @ImageId = @img2;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'item image 11: the removed photo answers its stored name and the next photo becomes the main one', N'1 2 4 1',
     CONCAT((SELECT Result FROM #i), N' ', (SELECT StoredFileName FROM #i), N' ', COUNT(1), N' ', COUNT(CASE WHEN IsMain = 1 THEN 1 END)) FROM Parish.StoreItemImage WHERE ItemId = @it;
DELETE FROM #i;

INSERT INTO #i EXEC Parish.usp_StoreItem_Manage @ActionId = 11, @ParishId = @p2, @UserId = @u, @Id = @it, @ImageId = @img;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'item image 11: a photo of another parish is not removed (0, no file name)', N'0 NULL', CONCAT(Result, N' ', ISNULL(StoredFileName, N'NULL')) FROM #i;
DELETE FROM #i;

-- Bulk: the quantity grid and a status change of two items
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat2, @Name = N'Advent Wreath', @Quantity = 8, @PublishStatus = 2;
SELECT @it2 = Result FROM #x; DELETE FROM #x;
INSERT INTO @q (ItemId, Quantity) VALUES (@it, 0), (@it2, 8);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @Quantities = @q, @Reason = N'Count';
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'item quantity grid 9: only the changed item counts (1) and the quantity is 0', N'1 0', CONCAT(@res, N' ', Quantity) FROM Parish.StoreItem WHERE Id = @it;
DELETE FROM @q; INSERT INTO @q (ItemId, Quantity) VALUES (@it, 100000);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @Quantities = @q;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item quantity grid 9: a quantity above 99,999 is refused (-11)', N'-11', CAST(@res AS nvarchar(12)));

DELETE FROM @ids; INSERT INTO @ids (Id) VALUES (@it), (@it2);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @Operation = 3, @Ids = @ids;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) SELECT N'item status 7: Archive of two items changes both (2); archived items leave the default list', N'2 0',
     CONCAT(@res, N' ', (SELECT COUNT(1) FROM Parish.StoreItem WHERE ParishId = @p AND IsDeleted = 0 AND PublishStatus <> 4 AND Id IN (@it, @it2)));

INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @Id = @it, @Quantity = 5;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item quantity 8: an archived item is refused (-12)', N'-12', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @cat;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'category delete 3: a category that holds items (an archived one too) is refused (-4)', N'-4', CAST(@res AS nvarchar(12)));

INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @catOff;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'category delete 3: an empty category is soft deleted', N'1', CAST(@res AS nvarchar(12)));

-- The catalogue: nothing while the store is off; the notes never; the quantity only as the setting allows
DELETE FROM @ids; INSERT INTO @ids (Id) VALUES (@it), (@it2);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @Operation = 4, @Ids = @ids;
DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @Operation = 1, @Ids = @ids;
SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r (CaseName, Expected, Actual) VALUES (N'item status 7: Restore then Publish of two items changes both (2)', N'2', CAST(@res AS nvarchar(12)));

CREATE TABLE #c (Id int, Name nvarchar(150), Code nvarchar(50), ShortDescription nvarchar(250), CategoryName nvarchar(100), Quantity int, UnitName nvarchar(20), AvailabilityId tinyint, Price decimal(9,2),
                 PriceNote nvarchar(50), IsFeatured bit, IsNew bit, MainImageId int, LastUpdated datetime2(3), IsStale bit);
INSERT INTO #c EXEC Parish.usp_StoreCatalog_Manage @ActionId = 4, @ParishId = @p;
GO

DECLARE @p int = (SELECT Id FROM dbo.Parish WHERE Code = N'ZSTP1');
EXEC Parish.usp_StoreCatalog_Manage @ActionId = 2, @ParishId = @p, @PageNumber = 1, @PageSize = 10;
SELECT N'catalogue 2 with the store OFF: the two result sets above must be empty (no rows, a count of 0)' AS Note;

UPDATE Parish.StoreSetting SET IsEnabled = 1, ShowQuantity = 0, ShowPrices = 0 WHERE ParishId = @p;
EXEC Parish.usp_StoreCatalog_Manage @ActionId = 2, @ParishId = @p, @PageNumber = 1, @PageSize = 10;
SELECT N'catalogue 2 with the store ON, Show Quantity No, Show Prices No: two published items, Quantity and Price NULL, the availability still given, no code and no note columns' AS Note;
EXEC Parish.usp_StoreCatalog_Manage @ActionId = 1, @ParishId = @p;
SELECT N'catalogue 1: the banner (IsEnabled 1, store name Our Store, the location and contact default to the parish) and seven hours rows' AS Note;
GO

-- Summary of the checks above (and the rollback)
SELECT Seq, CaseName, Expected, Actual, Pass FROM #r ORDER BY Seq;
SELECT COUNT(1) AS Checks, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Pass = 'FAIL' THEN 1 ELSE 0 END) AS Failed FROM #r;
ROLLBACK TRANSACTION;
GO

-- The THROW case runs outside the transaction.
BEGIN TRY
    EXEC Parish.usp_StoreItem_Manage @ActionId = 99, @ParishId = 1;
    SELECT N'unknown ActionId: FAIL (no error)' AS Result;
END TRY
BEGIN CATCH
    SELECT CONCAT(N'unknown ActionId: ', CASE WHEN ERROR_NUMBER() = 50001 THEN N'Pass' ELSE N'FAIL' END) AS Result;
END CATCH
GO
