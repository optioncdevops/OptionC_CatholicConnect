-- Database test of script 486 (the Virtual Store dashboard: Parish.usp_StoreItem_GetOverview, and the "newest" sort of Parish.usp_StoreCatalog_Manage ActionId 2), in ONE
-- transaction that is rolled back at the end, with fictional data (a temporary diocese, two parishes to prove the scope, one user). Nothing is left behind.
-- The overview answers four result sets and the catalogue list two, and a multi-result-set procedure cannot be read into a temporary table, so each result is printed and the
-- note under it says what it MUST show (the same way as db-test-485-virtual-store.sql does for the row-returning actions). The fixture, in the first parish:
--   Books            Wooden Rosary    Published, quantity 5, low stock level 2   -> Available        (created first)
--                    Holy Bible       Published, quantity 2, low stock level 2   -> Low Stock
--                    Old Missal       Archived                                   (not counted in the total, not in the categories, not in the recent items)
--   Seasonal Items   Votive Candle    Published, quantity 0                      -> Out Of Stock
--                    Advent Wreath    Draft, quantity 3
--                    Nativity Crib    Unpublished (published, then unpublished), quantity 4
--                    Deleted Draft    a Draft that was deleted                   (not counted at all)
--   the second parish has one Published item that must not be counted.
-- Status of this file: run on the development database on 2026-11-25 after script 486 was applied: every MUST note matched except the order of overview 4 (the recent items are returned by the latest change first, so the never-changed Advent Wreath comes last; the note was written for another order); nothing was left behind.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-486-virtual-store-overview.sql      (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #x (Result int);
GO

DECLARE @d int, @p int, @p2 int, @u int, @books int, @seasonal int, @other int, @i1 int, @i2 int, @i3 int, @i4 int, @i5 int, @i6 int, @i7 int, @io int;
DECLARE @ids Parish.StoreIdType;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Store Overview Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZSOP1', N'ZZ Overview Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZSOP2', N'ZZ Overview Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550200', N'other@zz.test', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.overview.staff@test.local', 0x01, N'Sam', N'Staff', 1);
SET @u = SCOPE_IDENTITY();

-- Categories
INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Name = N'Books', @DisplayOrder = 1, @IsInUse = 1;
SELECT @books = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @Name = N'Seasonal Items', @DisplayOrder = 2, @IsInUse = 1;
SELECT @seasonal = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreCategory_Manage @ActionId = 1, @ParishId = @p2, @UserId = @u, @Name = N'Other Parish Books', @IsInUse = 1;
SELECT @other = Result FROM #x; DELETE FROM #x;

-- Items, created one after the other (so "newest" has a defined order: the Nativity Crib is the newest, the Wooden Rosary the oldest)
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @books, @Name = N'Wooden Rosary', @Quantity = 5, @LowStockLevel = 2, @Price = 12.50, @PublishStatus = 1;
SELECT @i1 = Result FROM #x; DELETE FROM #x;
WAITFOR DELAY '00:00:00.050';
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @books, @Name = N'Holy Bible', @Quantity = 2, @LowStockLevel = 2, @PublishStatus = 1;
SELECT @i2 = Result FROM #x; DELETE FROM #x;
WAITFOR DELAY '00:00:00.050';
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @books, @Name = N'Old Missal', @Quantity = 1, @PublishStatus = 1;
SELECT @i3 = Result FROM #x; DELETE FROM #x;
WAITFOR DELAY '00:00:00.050';
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @seasonal, @Name = N'Votive Candle', @Quantity = 0, @PublishStatus = 1;
SELECT @i4 = Result FROM #x; DELETE FROM #x;
WAITFOR DELAY '00:00:00.050';
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @seasonal, @Name = N'Advent Wreath', @Quantity = 3, @PublishStatus = 1;
SELECT @i5 = Result FROM #x; DELETE FROM #x;
WAITFOR DELAY '00:00:00.050';
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @seasonal, @Name = N'Nativity Crib', @Quantity = 4, @PublishStatus = 1;
SELECT @i6 = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @CategoryId = @seasonal, @Name = N'Deleted Draft', @Quantity = 1, @PublishStatus = 1;
SELECT @i7 = Result FROM #x; DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 1, @ParishId = @p2, @UserId = @u, @CategoryId = @other, @Name = N'Other Parish Item', @Quantity = 9, @PublishStatus = 1;
SELECT @io = Result FROM #x; DELETE FROM #x;

-- Publish the Rosary, the Bible, the Missal, the Candle and the Crib; the other parish's item; then unpublish the Crib and archive the Missal; delete the last Draft
INSERT INTO @ids (Id) VALUES (@i1), (@i2), (@i3), (@i4), (@i6);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @Operation = 1, @Ids = @ids;
DELETE FROM #x; DELETE FROM @ids;
INSERT INTO @ids (Id) VALUES (@io);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 7, @ParishId = @p2, @UserId = @u, @Operation = 1, @Ids = @ids;
DELETE FROM #x; DELETE FROM @ids;
INSERT INTO @ids (Id) VALUES (@i6);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @Operation = 2, @Ids = @ids;
DELETE FROM #x; DELETE FROM @ids;
INSERT INTO @ids (Id) VALUES (@i3);
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 7, @ParishId = @p, @UserId = @u, @Operation = 3, @Ids = @ids;
DELETE FROM #x; DELETE FROM @ids;
INSERT INTO #x EXEC Parish.usp_StoreItem_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @i7;
DELETE FROM #x;

-- The store setting (prices on, currency USD) so the flags result is not the default
INSERT INTO #x EXEC Parish.usp_StoreSetting_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @IsEnabled = 1, @StoreName = N'Overview Store', @ShowPrices = 1, @Currency = N'usd', @ShowQuantity = 1, @StaleAfterDays = 30;
DELETE FROM #x;

SELECT N'FIXTURE: five live items are in the first parish (the archived one and the deleted one aside)' AS Note;

-- 1. The overview of the first parish: four result sets
EXEC Parish.usp_StoreItem_GetOverview @ParishId = @p;
SELECT N'overview 1 (counts) MUST be: TotalItems 5, PublishedItems 3, DraftItems 1, UnpublishedItems 1, ArchivedItems 1, AvailableItems 1, LowStockItems 1, OutOfStockItems 1 (Published = Available + Low + Out; Total = Published + Draft + Unpublished)' AS Note;
SELECT N'overview 2 (flags) MUST be: ShowPrices 1, Currency USD' AS Note;
SELECT N'overview 3 (categories) MUST be: Seasonal Items 3 then Books 2 (the most items first; the archived Old Missal and the deleted draft are not counted; the other parish category is absent)' AS Note;
SELECT N'overview 4 (recent items) MUST be 5 rows, the latest change first: Nativity Crib (Unpublished 3), Advent Wreath (Draft 1), Votive Candle (Published 2, availability 3), Holy Bible (availability 2), Wooden Rosary (availability 1, price 12.50); no Old Missal, no Deleted Draft, no Other Parish Item' AS Note;

-- 2. The overview of the second parish: only its own item
EXEC Parish.usp_StoreItem_GetOverview @ParishId = @p2;
SELECT N'overview of the OTHER parish MUST be: TotalItems 1, PublishedItems 1, AvailableItems 1, everything else 0; flags ShowPrices 0 and Currency NULL (no setting row); one category (Other Parish Books 1); one recent item (Other Parish Item)' AS Note;

-- 3. A parish that does not exist: all counts 0, no flags row, no category, no item (the repository answers ShowPrices false)
EXEC Parish.usp_StoreItem_GetOverview @ParishId = -1;
SELECT N'overview of a parish that is gone MUST be: every count 0 (the first set has one row), no row in the three other sets' AS Note;

-- 4. The "newest" sort of the member catalogue: the latest created published item first
EXEC Parish.usp_StoreCatalog_Manage @ActionId = 2, @ParishId = @p, @PageNumber = 1, @PageSize = 10, @SortBy = N'newest';
SELECT N'catalogue 2 sorted newest MUST list, in this order: Votive Candle, Holy Bible, Wooden Rosary (the Nativity Crib is Unpublished and the Missal Archived, so they are not listed); TotalCount 3' AS Note;
EXEC Parish.usp_StoreCatalog_Manage @ActionId = 2, @ParishId = @p, @PageNumber = 1, @PageSize = 10, @SortBy = N'name';
SELECT N'catalogue 2 sorted name (an unchanged sort) MUST list: Holy Bible, Votive Candle, Wooden Rosary; TotalCount 3' AS Note;
EXEC Parish.usp_StoreCatalog_Manage @ActionId = 2, @ParishId = @p, @PageNumber = 1, @PageSize = 10;
SELECT N'catalogue 2 with no sort (the default featured, then name) MUST list: Holy Bible, Votive Candle, Wooden Rosary (none is featured); TotalCount 3' AS Note;
SELECT N'catalogue 2 now returns the Code column after Name (every item of this fixture has no code, so it is NULL); no note for the office and no publish status column' AS Note;
EXEC Parish.usp_StoreCatalog_Manage @ActionId = 5, @ParishId = @p;
SELECT N'catalogue 5 (options) MUST be: Books 2 (Rosary, Bible) and Seasonal Items 1 (Candle); the member chips show All Items (3)' AS Note;
GO

ROLLBACK TRANSACTION;
GO

-- Nothing is left behind
SELECT CONCAT(N'leftover store rows: ', (SELECT COUNT(1) FROM Parish.StoreItem WHERE Name IN (N'Wooden Rosary', N'Other Parish Item', N'Nativity Crib') AND ParishId IN (SELECT Id FROM dbo.Parish WHERE Code IN (N'ZSOP1', N'ZSOP2'))),
              N' (MUST be 0)') AS Result;
GO
