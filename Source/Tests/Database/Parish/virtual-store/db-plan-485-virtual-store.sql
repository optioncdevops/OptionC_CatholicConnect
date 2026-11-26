-- Plan check of script 485 (rule 0.28): the list procedures of the Virtual Store on realistic volume. One parish with 100,000 items (a store holds a few hundred; this is the
-- stress case) is inserted in ONE transaction that is rolled back at the end, so nothing is left behind. Read the actual execution plans (Include Actual Execution Plan in SSMS, or
-- SET STATISTICS XML ON) and the logical reads printed by SET STATISTICS IO: no table scan of the whole table for the unfiltered pages, no implicit-conversion warning; a searched page
-- (the leading wildcard of the owner's v2) reads the parish's rows only (IX_StoreItem_List), and a page should answer in well under 200 ms on the server.
-- Status of this file: WRITTEN, NOT RUN (the change that created it had no database access). Record the reads and the plan notes in the header of script 485 and in the phase TEST.md.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-plan-485-virtual-store.sql      (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @d int, @p int, @cat int, @u int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Store Plan Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZSTPL', N'ZZ Store Plan Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'plan@zz.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.store.plan@test.local', 0x01, N'Plan', N'User', 1);
SET @u = SCOPE_IDENTITY();
INSERT INTO Parish.StoreCategory (ParishId, Name, CreatedBy) VALUES (@p, N'Plan Category', @u); SET @cat = SCOPE_IDENTITY();
INSERT INTO Parish.StoreSetting (ParishId, IsEnabled, StoreName) VALUES (@p, 1, N'Plan Store');

-- 100,000 items: statuses spread over Draft, Published, Unpublished and Archived; quantities 0 to 20; a low stock level on half
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO Parish.StoreItem (ParishId, CategoryId, Name, Code, ShortDescription, Quantity, UnitId, LowStockLevel, PublishStatus, WasPublished, IsFeatured, CreatedBy)
SELECT @p, @cat, CONCAT(N'Plan Item ', k), CONCAT(N'P', k), CONCAT(N'Short text of item ', k), k % 21, 1 + k % 5, CASE WHEN k % 2 = 0 THEN 3 END,
       CAST(1 + k % 4 AS tinyint), CASE WHEN k % 4 IN (1, 2, 3) THEN 1 ELSE 0 END, CASE WHEN k % 50 = 0 THEN 1 ELSE 0 END, @u
FROM n;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;

-- 1. staff list, page 1, default sort, no filter (Draft, Published, Unpublished)
EXEC Parish.usp_StoreItem_Manage @ActionId = 5, @ParishId = @p, @PageNumber = 1, @PageSize = 20;
-- 2. staff list, a deep page 2,500 (the last page of 20)
EXEC Parish.usp_StoreItem_Manage @ActionId = 5, @ParishId = @p, @PageNumber = 3750, @PageSize = 20;
-- 3. staff list, Published only, sorted by quantity descending
EXEC Parish.usp_StoreItem_Manage @ActionId = 5, @ParishId = @p, @PublishStatus = 2, @SortBy = N'quantity', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
-- 4. staff list, searched inside the name (the leading wildcard), then by the code prefix
EXEC Parish.usp_StoreItem_Manage @ActionId = 5, @ParishId = @p, @Search = N'Item 9999', @PageNumber = 1, @PageSize = 20;
EXEC Parish.usp_StoreItem_Manage @ActionId = 5, @ParishId = @p, @Search = N'P9999', @PageNumber = 1, @PageSize = 20;
-- 5. staff list, Out Of Stock and Low Stock filters, and the stale filter
EXEC Parish.usp_StoreItem_Manage @ActionId = 5, @ParishId = @p, @AvailabilityId = 3, @PageNumber = 1, @PageSize = 20;
EXEC Parish.usp_StoreItem_Manage @ActionId = 5, @ParishId = @p, @AvailabilityId = 2, @StaleOnly = 1, @PageNumber = 1, @PageSize = 20;
-- 6. member catalogue: page 1 (featured first), a searched page, the highlights
EXEC Parish.usp_StoreCatalog_Manage @ActionId = 2, @ParishId = @p, @PageNumber = 1, @PageSize = 24;
EXEC Parish.usp_StoreCatalog_Manage @ActionId = 2, @ParishId = @p, @Search = N'item 77', @SortBy = N'name', @PageNumber = 1, @PageSize = 24;
EXEC Parish.usp_StoreCatalog_Manage @ActionId = 4, @ParishId = @p;
-- 7. the categories with their counts, and the category list of the staff
EXEC Parish.usp_StoreCatalog_Manage @ActionId = 5, @ParishId = @p;
EXEC Parish.usp_StoreCategory_Manage @ActionId = 5, @ParishId = @p, @PageNumber = 1, @PageSize = 20;

SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
