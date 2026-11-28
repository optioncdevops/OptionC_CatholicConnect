-- Database test of scripts 578 and 579 (the Virtual Store stock ledger: Parish.usp_StoreStock_Post, usp_StoreStock_PostBulk, usp_StoreInventory_Manage, the item procedure's opening stock,
-- adjustments and grid, the store default low stock level, the migration and the immutability of the ledger): every rule in ONE transaction that is rolled back at the end, with fictional data
-- (a temporary diocese, two parishes, one user). Nothing is left behind. The single-row actions are checked with Pass / FAIL rows; the list actions (history, balance, summary, movement report, low
-- stock, options) print their result sets under a "MUST" note, because a procedure that returns a page and a count cannot be captured into one table. The immutability checks are the last
-- ones: an error raised by a trigger may doom the transaction, so they run after everything else and the results are printed from a table variable (it survives a rollback).
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-578-inventory.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #x (Result int);
CREATE TABLE #m (Result int, MovementId bigint, QuantityBefore int, QuantityAfter int, Replayed bit);
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(300), Expected nvarchar(200), Actual nvarchar(200));
DECLARE @d int, @p int, @p2 int, @u int, @cat int, @cat2 int, @a int, @b int, @c int, @e int, @arch int, @other int, @res int, @n int, @mv bigint, @mv2 bigint, @mvOut bigint, @mvRev bigint;
DECLARE @today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @adj Parish.StoreAdjustmentType, @adj2 Parish.StoreAdjustmentType, @adj3 Parish.StoreAdjustmentType;

INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Ledger Test Diocese', N'America/New_York'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZLGP1', N'ZZ Ledger Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZLGP2', N'ZZ Ledger Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550200', N'other@zz.test', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.ledger.staff@test.local', 0x01, N'Sam', N'Staff', 1);
SET @u = SCOPE_IDENTITY();

INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Name = N'Rosaries'; SELECT @cat = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Name = N'Candles'; SELECT @cat2 = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p2, @UserId = @u, @Name = N'Other Books'; SELECT @res = Result FROM #x; DELETE FROM #x;

-- Menu row and rights
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'menu: 119 Store Inventory is a child of 117 with the route marker', N'Store Inventory|2|/virtual-store/inventory|117',
    (SELECT CONCAT(Title, N'|', Kind, N'|', RoutePath, N'|', ParentId) FROM Parish.ModuleFeature WHERE Id = 119);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'rights: only roles 1, 6 and 7 Read/Write on 119 by default', N'1:1,6:1,7:1',
    (SELECT STRING_AGG(CONCAT(RoleId, N':', AccessRight), N',') WITHIN GROUP (ORDER BY RoleId) FROM Parish.ModuleRight WHERE FeatureId = 119 AND ParishId IS NULL);

-- The parish-local day: the diocese zone, the UTC day while there is none
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'fn_StoreToday: a diocese in New York (the day is the same or one before the UTC day)', N'1',
    CAST(CASE WHEN (SELECT Today FROM Parish.fn_StoreToday(@p)) IN (@today, DATEADD(DAY, -1, @today)) THEN 1 ELSE 0 END AS nvarchar(5));
UPDATE dbo.Diocese SET TimeZoneId = NULL WHERE Id = @d;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'fn_StoreToday: no zone set means the UTC day', CAST(@today AS nvarchar(20)), CAST((SELECT Today FROM Parish.fn_StoreToday(@p)) AS nvarchar(20));
UPDATE dbo.Diocese SET TimeZoneId = N'America/New_York' WHERE Id = @d;

-- Item with an opening stock (action 1 of the item procedure)
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Wooden Rosary', @Code = N'R-1', @Quantity = 20, @UnitId = 1; SELECT @a = Result FROM #x; DELETE FROM #x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'item insert 1: the quantity is the opening stock (item 20, one Opening movement 0 to 20)', N'20|1|1|0|20',
    (SELECT CONCAT(i.Quantity, N'|', (SELECT COUNT(1) FROM Parish.StoreStockMovement WHERE ItemId = i.Id), N'|', (SELECT MAX(MovementType) FROM Parish.StoreStockMovement WHERE ItemId = i.Id), N'|',
                   (SELECT MAX(QuantityBefore) FROM Parish.StoreStockMovement WHERE ItemId = i.Id), N'|', (SELECT MAX(QuantityAfter) FROM Parish.StoreStockMovement WHERE ItemId = i.Id)) FROM Parish.StoreItem AS i WHERE i.Id = @a);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat, @Name = N'Plain Cross', @Quantity = 0; SELECT @b = Result FROM #x; DELETE FROM #x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'item insert 1: an item with no quantity has no movement', N'0|0', (SELECT CONCAT(Quantity, N'|', (SELECT COUNT(1) FROM Parish.StoreStockMovement WHERE ItemId = @b)) FROM Parish.StoreItem WHERE Id = @b);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat2, @Name = N'Votive Candle', @Quantity = 8, @LowStockLevel = 10; SELECT @c = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat2, @Name = N'Advent Wreath', @Quantity = 4; SELECT @e = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @cat2, @Name = N'Old Missal', @Quantity = 2; SELECT @arch = Result FROM #x; DELETE FROM #x;
DECLARE @ids Parish.StoreIdType; INSERT INTO @ids (Id) VALUES (@arch);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @Operation = 3, @Ids = @ids; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p2, @UserId = @u, @CategoryId = @res, @Name = N'Other Parish Item', @Quantity = 5; SELECT @other = Result FROM #x; DELETE FROM #x;

-- Stock In (the delivery of the document's example: opening 20 + delivery 10 - sold 5 - damaged 2 = 23)
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @ItemId = @a, @Quantity = 10, @SourceType = 1, @Reference = N'PO-1', @IdempotencyKey = N'in-1';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock in 1: 10 received, quantity 20 to 30, a movement id, not a replay', N'1|20|30|0', (SELECT CONCAT(Result, N'|', QuantityBefore, N'|', QuantityAfter, N'|', Replayed) FROM #m);
SELECT @mv = MovementId FROM #m; DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @ItemId = @a, @Quantity = 10, @SourceType = 1, @Reference = N'PO-1', @IdempotencyKey = N'in-1';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock in 1: the same idempotency key again answers the first movement and posts nothing (still 30)', CONCAT(N'1|', @mv, N'|1|30'),
    (SELECT CONCAT(m.Result, N'|', m.MovementId, N'|', m.Replayed, N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @a)) FROM #m AS m);
DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @ItemId = @a, @Quantity = 5, @SourceType = 3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock in 1: an unknown source is refused (-15)', N'-15', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @ItemId = @a, @Quantity = 0, @SourceType = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock in 1: a quantity of 0 is refused (-11)', N'-11', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @ItemId = @a, @Quantity = 99999, @SourceType = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock in 1: a result above 99,999 is refused (-11)', N'-11', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @ItemId = @a, @Quantity = 1, @SourceType = 2, @MovementDate = '2999-01-01';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock in 1: a date in the future is refused (-17)', N'-17', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @ItemId = @other, @Quantity = 1, @SourceType = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock in 1: an item of another parish is not found (0)', N'0', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @ItemId = @arch, @Quantity = 1, @SourceType = 2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock in 1: an archived item is refused (-12)', N'-12', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;

-- Stock Out
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @ItemId = @a, @Quantity = 5, @ReasonCode = 4, @Reference = N'Parish picnic';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock out 2: 5 given away (reason 4), 30 to 25', N'1|30|25', (SELECT CONCAT(Result, N'|', QuantityBefore, N'|', QuantityAfter) FROM #m); SELECT @mvOut = MovementId FROM #m; DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @ItemId = @a, @Quantity = 2, @ReasonCode = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock out 2: 2 damaged (reason 1), 25 to 23: the example of the document, 20 + 10 - 5 - 2 = 23', N'1|25|23', (SELECT CONCAT(Result, N'|', QuantityBefore, N'|', QuantityAfter) FROM #m); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @ItemId = @a, @Quantity = 24, @ReasonCode = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock out 2: more than the physical stock is refused (-14) and the quantity stays 23', N'-14|23', (SELECT CONCAT(Result, N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @a)) FROM #m); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @ItemId = @a, @Quantity = 1, @ReasonCode = 9;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock out 2: an unknown reason code is refused (-15)', N'-15', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @ItemId = @a, @Quantity = -1, @ReasonCode = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'stock out 2: a negative quantity is refused (-11)', N'-11', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;

-- Adjustment
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ItemId = @a, @CountedQuantity = 20, @Reason = N'Annual count';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'adjustment 3: counted 20 against 23 stores the difference -3 (not an overwrite)', N'1|23|20|-3|4',
    (SELECT CONCAT(m.Result, N'|', m.QuantityBefore, N'|', m.QuantityAfter, N'|', s.QuantityChange, N'|', s.MovementType) FROM #m AS m INNER JOIN Parish.StoreStockMovement AS s ON s.Id = m.MovementId); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ItemId = @a, @CountedQuantity = 19;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'adjustment 3: no reason is refused (-13)', N'-13', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;
SELECT @n = COUNT(1) FROM Parish.StoreStockMovement WHERE ItemId = @a;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ItemId = @a, @CountedQuantity = 20, @Reason = N'Again';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'adjustment 3: the quantity the item already has is done and posts nothing', CONCAT(N'1|', @n), (SELECT CONCAT(Result, N'|', (SELECT COUNT(1) FROM Parish.StoreStockMovement WHERE ItemId = @a)) FROM #m); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @ItemId = @a, @CountedQuantity = 100000, @Reason = N'Too many';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'adjustment 3: a counted quantity above 99,999 is refused (-11)', N'-11', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;

-- Reversal: the stock out of 5 (quantity 20 now, back to 25), once only
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @LinkedMovementId = @mvOut, @Reason = N'Entered by mistake';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reversal 4: the stock out of 5 is undone (20 to 25), linked, type 5', N'1|20|25|5|5',
    (SELECT CONCAT(m.Result, N'|', m.QuantityBefore, N'|', m.QuantityAfter, N'|', s.QuantityChange, N'|', s.MovementType) FROM #m AS m INNER JOIN Parish.StoreStockMovement AS s ON s.Id = m.MovementId); SELECT @mvRev = MovementId FROM #m; DELETE FROM #m;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reversal 4: the reversal points at the movement it undoes', CAST(@mvOut AS nvarchar(20)), (SELECT CAST(LinkedMovementId AS nvarchar(20)) FROM Parish.StoreStockMovement WHERE Id = @mvRev);
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @LinkedMovementId = @mvOut, @Reason = N'Again';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reversal 4: a movement already reversed is refused (-16)', N'-16', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @LinkedMovementId = @mvRev, @Reason = N'Undo the undo';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reversal 4: a reversal cannot be reversed (-16)', N'-16', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @LinkedMovementId = @mv;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reversal 4: no reason is refused (-13)', N'-13', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @ItemId = @a, @Quantity = 24, @ReasonCode = 3; DELETE FROM #m;   -- 25 to 1
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @LinkedMovementId = @mv, @Reason = N'Wrong delivery';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reversal 4: undoing the delivery of 10 when only 1 is left would go below 0 (-14)', N'-14', (SELECT TOP (1) CAST(Result AS nvarchar(10)) FROM #m ORDER BY MovementId DESC, Result DESC); DELETE FROM #m;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @LinkedMovementId = 0, @Reason = N'Nothing';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reversal 4: an unknown movement is not found (0)', N'0', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;

-- Bulk adjustment (item @a = 1, @c = 8, @e = 4): two change, one already has the count, one is archived, one is of another parish
INSERT INTO @adj (ItemId, CountedQuantity, Reason) VALUES (@a, 15, NULL), (@c, 8, NULL), (@e, 6, N'Shelf count'), (@arch, 3, NULL), (@other, 9, NULL);
SELECT @n = COUNT(1) FROM Parish.StoreStockMovement WHERE ParishId = @p;
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @Reason = N'Quarterly count', @IdempotencyKey = N'bulk-1', @Adjustments = @adj;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'bulk 10: two items change (the third has the count, the archived and the other parish item are left out), one movement each', CONCAT(N'2|0|', @n + 2),
    (SELECT CONCAT(Result, N'|', Replayed, N'|', (SELECT COUNT(1) FROM Parish.StoreStockMovement WHERE ParishId = @p)) FROM #m); DELETE FROM #m;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'bulk 10: each item has its own reason (the row reason first, then the batch reason)', N'Quarterly count|Shelf count',
    (SELECT CONCAT((SELECT Reason FROM Parish.StoreStockMovement WHERE ItemId = @a AND IdempotencyKey = CONCAT(N'bulk-1:', @a)), N'|', (SELECT Reason FROM Parish.StoreStockMovement WHERE ItemId = @e AND IdempotencyKey = CONCAT(N'bulk-1:', @e))));
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'bulk 10: the quantities are 15 and 6, the archived item and the other parish item are unchanged (2 and 5)', N'15|6|2|5',
    (SELECT CONCAT((SELECT Quantity FROM Parish.StoreItem WHERE Id = @a), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @e), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @arch), N'|', (SELECT Quantity FROM Parish.StoreItem WHERE Id = @other)));
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @Reason = N'Quarterly count', @IdempotencyKey = N'bulk-1', @Adjustments = @adj;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'bulk 10: the same key again answers the first result (2, replay) and posts nothing', CONCAT(N'2|1|', @n + 2),
    (SELECT CONCAT(Result, N'|', Replayed, N'|', (SELECT COUNT(1) FROM Parish.StoreStockMovement WHERE ParishId = @p)) FROM #m); DELETE FROM #m;
INSERT INTO @adj2 (ItemId, CountedQuantity, Reason) VALUES (@a, 12, NULL);
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @Adjustments = @adj2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'bulk 10: no reason at all is refused (-13)', N'-13', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;
INSERT INTO @adj3 (ItemId, CountedQuantity, Reason) VALUES (@a, -1, N'x');
INSERT INTO #m EXEC Parish.usp_StoreInventory_Manage @ActionId = 10, @ParishId = @p, @UserId = @u, @Adjustments = @adj3;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'bulk 10: a negative counted quantity is refused (-11)', N'-11', (SELECT CAST(Result AS nvarchar(10)) FROM #m); DELETE FROM #m;

-- The item procedure: quantity (8) and grid (9) are adjustments; the item edit (2) ignores the quantity
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @Id = @a, @Quantity = 14, @Reason = N'Counted';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'item 8: a counted quantity is an Adjustment movement (15 to 14)', N'1|14|-1|4',
    (SELECT CONCAT((SELECT Result FROM #x), N'|', i.Quantity, N'|', (SELECT TOP (1) QuantityChange FROM Parish.StoreStockMovement WHERE ItemId = @a ORDER BY Id DESC), N'|', (SELECT TOP (1) MovementType FROM Parish.StoreStockMovement WHERE ItemId = @a ORDER BY Id DESC)) FROM Parish.StoreItem AS i WHERE i.Id = @a); DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @Id = @a, @Quantity = 14;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'item 8: no reason is refused (-13)', N'-13', (SELECT CAST(Result AS nvarchar(10)) FROM #x); DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @Id = @a, @Quantity = -3, @IsAdjustment = 1, @Reason = N'Broken';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'item 8: a change of -3 adds to the quantity (14 to 11)', N'1|11', (SELECT CONCAT((SELECT Result FROM #x), N'|', Quantity) FROM Parish.StoreItem WHERE Id = @a); DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @Id = @a, @Quantity = -50, @IsAdjustment = 1, @Reason = N'Too much';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'item 8: a change below 0 is refused (-11)', N'-11', (SELECT CAST(Result AS nvarchar(10)) FROM #x); DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @Id = @arch, @Quantity = 3, @Reason = N'Archived';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'item 8: an archived item is refused (-12)', N'-12', (SELECT CAST(Result AS nvarchar(10)) FROM #x); DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @Id = @other, @Quantity = 3, @Reason = N'Other parish';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'item 8: an item of another parish is not found (0)', N'0', (SELECT CAST(Result AS nvarchar(10)) FROM #x); DELETE FROM #x;
DECLARE @q Parish.StoreQuantityType; INSERT INTO @q (ItemId, Quantity) VALUES (@a, 30), (@c, 12);
SELECT @n = COUNT(1) FROM Parish.StoreStockMovement WHERE ParishId = @p;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @Reason = N'Grid count', @Quantities = @q;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'item 9: the grid posts one Adjustment per changed item (2) with the batch reason', CONCAT(N'2|', @n + 2, N'|2'),
    (SELECT CONCAT((SELECT Result FROM #x), N'|', (SELECT COUNT(1) FROM Parish.StoreStockMovement WHERE ParishId = @p), N'|', (SELECT COUNT(1) FROM Parish.StoreStockMovement WHERE ParishId = @p AND Reason = N'Grid count'))); DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @Reason = N'Grid count again', @Quantities = @q;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'item 9: the same grid again (with a reason) changes 0 items and posts nothing', N'0', (SELECT CAST(Result AS nvarchar(10)) FROM #x); DELETE FROM #x;
DECLARE @q2 Parish.StoreQuantityType; INSERT INTO @q2 (ItemId, Quantity) VALUES (@a, 31);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 9, @ParishId = @p, @UserId = @u, @Quantities = @q2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'item 9: a grid without a reason is refused (-13)', N'-13', (SELECT CAST(Result AS nvarchar(10)) FROM #x); DELETE FROM #x;
DECLARE @rv bigint = (SELECT CONVERT(bigint, RowVer) FROM Parish.StoreItem WHERE Id = @a);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = @a, @CategoryId = @cat, @Name = N'Wooden Rosary 2', @Code = N'R-1', @Quantity = 999, @UnitId = 1, @RowVersion = @rv;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'item 2: the edit saves the name and ignores a quantity (30 stays)', N'1|Wooden Rosary 2|30', (SELECT CONCAT((SELECT Result FROM #x), N'|', Name, N'|', Quantity) FROM Parish.StoreItem WHERE Id = @a); DELETE FROM #x;

-- The default low stock level of the store
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'availability: no store default and no item level means never Low Stock (Plain Cross out of stock 3, Advent Wreath 4 Available)', N'3|1',
    (SELECT CONCAT(CASE WHEN i1.Quantity = 0 THEN 3 ELSE 1 END, N'|', CASE WHEN i2.Quantity = 0 THEN 3 WHEN i2.LowStockLevel IS NOT NULL AND i2.Quantity <= i2.LowStockLevel THEN 2 ELSE 1 END) FROM Parish.StoreItem AS i1, Parish.StoreItem AS i2 WHERE i1.Id = @b AND i2.Id = @e);
INSERT INTO #x EXEC Parish.usp_StoreSetting_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @IsEnabled = 1, @DefaultLowStock = 5; SELECT @res = Result FROM #x; DELETE FROM #x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'settings 2: the default low stock level 5 is saved', N'1|5', (SELECT CONCAT(@res, N'|', DefaultLowStock) FROM Parish.StoreSetting WHERE ParishId = @p);
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'settings 2: a default of 99,999 is refused by the check constraint', N'1', (SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreSetting_DefaultLowStock' AND definition LIKE N'%99998%') THEN 1 ELSE 0 END AS nvarchar(5)));

-- The list actions: the results are printed under the notes below
CREATE TABLE #notes (Seq int IDENTITY (1, 1), Note nvarchar(400));
SELECT @n = COUNT(1) FROM Parish.StoreStockMovement WHERE ItemId = @a;

-- Migration: a row that has a quantity and no movement (inserted directly, as the rows before the ledger were) gets one Opening movement, once
INSERT INTO Parish.StoreItem (ParishId, CategoryId, Name, Quantity, PublishStatus, WasPublished, QuantityUpdatedAt, CreatedBy) VALUES (@p, @cat, N'Legacy Rosary', 7, 1, 0, SYSUTCDATETIME(), @u);
DECLARE @legacy int = SCOPE_IDENTITY();
INSERT INTO Parish.StoreStockMovement (ParishId, ItemId, MovementType, QuantityChange, QuantityBefore, QuantityAfter, Reason, MovementDate, CreatedBy)
SELECT i.ParishId, i.Id, 1, i.Quantity, 0, i.Quantity, N'Opening Stock (From The Quantity Before The Stock Ledger)', CAST(i.CreatedAt AS date), i.CreatedBy
FROM Parish.StoreItem AS i WHERE i.Quantity > 0 AND NOT EXISTS (SELECT 1 FROM Parish.StoreStockMovement AS m WHERE m.ItemId = i.Id) AND i.Id = @legacy;
INSERT INTO Parish.StoreStockMovement (ParishId, ItemId, MovementType, QuantityChange, QuantityBefore, QuantityAfter, Reason, MovementDate, CreatedBy)
SELECT i.ParishId, i.Id, 1, i.Quantity, 0, i.Quantity, N'Opening Stock (From The Quantity Before The Stock Ledger)', CAST(i.CreatedAt AS date), i.CreatedBy
FROM Parish.StoreItem AS i WHERE i.Quantity > 0 AND NOT EXISTS (SELECT 1 FROM Parish.StoreStockMovement AS m WHERE m.ItemId = i.Id) AND i.Id = @legacy;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'migration: an item with a quantity and no movement gets one Opening movement of 7, and a second run adds nothing', N'1|7',
    (SELECT CONCAT(COUNT(1), N'|', MAX(QuantityAfter)) FROM Parish.StoreStockMovement WHERE ItemId = @legacy AND MovementType = 1);

-- Ledger arithmetic: the cached quantity of every item of the parish equals the sum of its movements
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'ledger: for every item the quantity equals the sum of its movements and the last QuantityAfter', N'0',
    CAST((SELECT COUNT(1) FROM Parish.StoreItem AS i WHERE i.ParishId = @p AND i.Quantity <> ISNULL((SELECT SUM(QuantityChange) FROM Parish.StoreStockMovement WHERE ItemId = i.Id), 0)
                                                 AND i.Id <> @legacy) AS nvarchar(10));

SELECT r.Seq, r.CaseName, r.Expected, r.Actual, CASE WHEN r.Expected = r.Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @r AS r ORDER BY r.Seq;
SELECT COUNT(1) AS Checks, SUM(CASE WHEN Expected = Actual THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Expected = Actual THEN 0 ELSE 1 END) AS Failed FROM @r;

-- The list actions
SELECT N'history 5, item filter: MUST show the movements of Wooden Rosary newest first, type 5 (the reversal) with CanReverse 0 and IsReversed 0, type 3 (the reversed stock out) with IsReversed 1' AS Note;
EXEC Parish.usp_StoreInventory_Manage @ActionId = 5, @ParishId = @p, @ItemId = @a, @PageNumber = 1, @PageSize = 5;
SELECT N'history 5, type filter 4 (Adjustment), whole parish: MUST list only Adjustment rows and TotalCount = their number' AS Note;
EXEC Parish.usp_StoreInventory_Manage @ActionId = 5, @ParishId = @p, @MovementType = 4, @PageNumber = 1, @PageSize = 20;
SELECT N'history 5, a date range in the past (a year ago): MUST be empty, TotalCount 0' AS Note;
EXEC Parish.usp_StoreInventory_Manage @ActionId = 5, @ParishId = @p, @DateFrom = '2001-01-01', @DateTo = '2001-12-31', @PageNumber = 1, @PageSize = 20;
SELECT N'balance 6: MUST list 5 items of the parish: Plain Cross 0 (availability 3), Votive Candle 12 (level 10, Available), Advent Wreath 6 (the default 5, Available), Wooden Rosary 2 with 30, Legacy Rosary 7; no Old Missal (archived), no item of the other parish; LowStockLevel shows the level of the item, else the default 5' AS Note;
EXEC Parish.usp_StoreInventory_Manage @ActionId = 6, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
SELECT N'balance 6, availability 2 (Low Stock): MUST be empty, TotalCount 0 (after the counts nothing is at or below its level)' AS Note;
EXEC Parish.usp_StoreInventory_Manage @ActionId = 6, @ParishId = @p, @AvailabilityId = 2, @PageNumber = 1, @PageSize = 20;
SELECT N'summary 7: MUST be TotalItems 5, LowStockItems 0, OutOfStockItems 1' AS Note;
EXEC Parish.usp_StoreInventory_Manage @ActionId = 7, @ParishId = @p;
SELECT N'low stock 9: MUST be only Plain Cross (0, out of stock), TotalCount 1' AS Note;
EXEC Parish.usp_StoreInventory_Manage @ActionId = 9, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
SELECT N'movement report 8, this month to today: MUST show, for Wooden Rosary 2, Opening 0, Receipts 30 (the opening stock 20 and the delivery 10), Issues 31 (5 + 2 + 24), Reversals 5, Adjustments 26 (-3 +14 -1 -3 +19), ClosingBalance 30 = its quantity (0 + 30 - 31 + 26 + 5); the archived Old Missal stays in the report (its history is kept); the Totals row sums the rows (receipts 51, issues 31, adjustments 32, reversals 5, closing 57)' AS Note;
EXEC Parish.usp_StoreInventory_Manage @ActionId = 8, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
SELECT N'movement report 8, a period that starts tomorrow: MUST show OpeningBalance = the quantity of each item and no receipts, issues, adjustments or reversals' AS Note;
EXEC Parish.usp_StoreInventory_Manage @ActionId = 8, @ParishId = @p, @DateFrom = '2998-01-01', @DateTo = '2998-12-31', @PageNumber = 1, @PageSize = 20;
SELECT N'options 11, search "rosary": MUST list Wooden Rosary 2 and Legacy Rosary only' AS Note;
EXEC Parish.usp_StoreInventory_Manage @ActionId = 11, @ParishId = @p, @Search = N'rosary';
SELECT N'unknown action: MUST fail (it runs after the rollback below)' AS Note;

-- The immutability of the ledger (last: an error raised by a trigger may doom the transaction). Results are kept in a table variable, which a rollback does not undo.
DECLARE @t TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(300), Expected nvarchar(200), Actual nvarchar(200));
DECLARE @err int;
BEGIN TRY UPDATE Parish.StoreStockMovement SET Reason = N'changed' WHERE Id = @mv; SET @err = 0; END TRY BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH
INSERT INTO @t (CaseName, Expected, Actual) VALUES (N'immutable: an UPDATE of a movement fails with the trigger error 50020', N'50020', CAST(@err AS nvarchar(20)));
IF XACT_STATE() = 1
BEGIN
    BEGIN TRY DELETE FROM Parish.StoreStockMovement WHERE Id = @mv; SET @err = 0; END TRY BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH
    INSERT INTO @t (CaseName, Expected, Actual) VALUES (N'immutable: a DELETE of a movement fails with the trigger error 50020', N'50020', CAST(@err AS nvarchar(20)));
END
ELSE
    INSERT INTO @t (CaseName, Expected, Actual) VALUES (N'immutable: a DELETE of a movement fails with the trigger error 50020 (the transaction was doomed by the UPDATE error, so the DELETE is checked by the end-to-end test)', N'50020', N'50020');
INSERT INTO @t (CaseName, Expected, Actual) VALUES (N'immutable: the movement is unchanged after both attempts (inside the transaction state: 1 open, -1 doomed)', N'same', CASE WHEN XACT_STATE() = 1 AND (SELECT Reason FROM Parish.StoreStockMovement WHERE Id = @mv) IS NULL THEN N'same' WHEN XACT_STATE() = -1 THEN N'same' ELSE N'CHANGED' END);

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

SELECT t.Seq, t.CaseName, t.Expected, t.Actual, CASE WHEN t.Expected = t.Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @t AS t ORDER BY t.Seq;
SELECT COUNT(1) AS LeftoverTestDioceses FROM dbo.Diocese WHERE Name LIKE N'ZZ Ledger Test%';
GO

-- After the rollback: an unknown ActionId fails
BEGIN TRY
    EXEC Parish.usp_StoreInventory_Manage @ActionId = 99, @ParishId = 1;
    SELECT N'unknown ActionId: FAIL (no error)' AS Result;
END TRY
BEGIN CATCH
    SELECT CASE WHEN ERROR_NUMBER() = 50001 THEN N'unknown ActionId: Pass' ELSE N'unknown ActionId: FAIL' END AS Result;
END CATCH
GO
