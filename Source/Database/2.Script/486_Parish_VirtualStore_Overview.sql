-- The Virtual Store of the Parish portal, the dashboard of the staff view and the "Newest" sort of the member view (Doc/Backend/VirtualStore.md). Follows 485_Parish_VirtualStore.sql,
-- which is applied and is never edited.
--
-- Parish.usp_StoreItem_GetOverview (new): the figures of the "Virtual Store" dashboard tab, for the signed-in staff of the parish (@ParishId is the token's). One job, so it takes
--   no @ActionId (rule 0.25 item 3). Four result sets, one round trip:
--     1  the counts of the live items of the parish: TotalItems (every status but Archived), PublishedItems, DraftItems, UnpublishedItems, ArchivedItems (not in the total), and,
--        over the published items only, AvailableItems, LowStockItems, OutOfStockItems (3 Out Of Stock at 0, 2 Low Stock at or below the low stock level, otherwise 1 Available);
--        so AvailableItems + LowStockItems + OutOfStockItems = PublishedItems, and PublishedItems + DraftItems + UnpublishedItems = TotalItems
--     2  the store flags the table needs: ShowPrices and Currency (the defaults of a parish without a setting row: 0 and NULL)
--     3  Items by Category: the categories of the parish with the number of their items that are not Archived, the most items first (at most 10 rows)
--     4  Recently Updated Items: the 10 items last changed (Archived ones excluded), the newest change first: Id, Name, CategoryName, Price, AvailabilityId, PublishStatus,
--        MainImageId (the main photo or the first one, null without a photo), LastUpdated (UpdatedAt, or CreatedAt for an item never changed)
--   Indexes used: IX_StoreItem_List (ParishId first). A parish store holds a few hundred items, so the aggregates read the parish's own rows only.
--
-- Parish.usp_StoreCatalog_Manage (re-created, same ActionIds 1 to 6): the member list gains the sort value "newest" (the latest created item first, then the latest Id), the
--   "Newest" sort of the member page; and the item code (Code, a new column after Name) is returned by the list (ActionId 2), the item (3) and the highlights (4), because the
--   owner's member mockup shows the code on every card (the note for the office and the publish status still never leave the server). Every other branch is the one of script
--   485, unchanged, and the other result sets are unchanged.
--
-- Depends on: 485_Parish_VirtualStore.sql. Safe to run more than once (CREATE OR ALTER). Run with sqlcmd -I.
-- Checks: Source/Tests/Database/Parish/virtual-store/db-test-486-virtual-store-overview.sql (written, NOT run in the change that created it).
-- Plan check: NOT RUN (see the check script).

-- Parish.usp_StoreItem_GetOverview: the dashboard of the Virtual Store for the staff of one parish.
CREATE OR ALTER PROCEDURE Parish.usp_StoreItem_GetOverview
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT ISNULL(SUM(CASE WHEN i.PublishStatus <> 4 THEN 1 ELSE 0 END), 0) AS TotalItems,
           ISNULL(SUM(CASE WHEN i.PublishStatus = 2 THEN 1 ELSE 0 END), 0) AS PublishedItems,
           ISNULL(SUM(CASE WHEN i.PublishStatus = 1 THEN 1 ELSE 0 END), 0) AS DraftItems,
           ISNULL(SUM(CASE WHEN i.PublishStatus = 3 THEN 1 ELSE 0 END), 0) AS UnpublishedItems,
           ISNULL(SUM(CASE WHEN i.PublishStatus = 4 THEN 1 ELSE 0 END), 0) AS ArchivedItems,
           ISNULL(SUM(CASE WHEN i.PublishStatus = 2 AND i.Quantity > 0 AND (i.LowStockLevel IS NULL OR i.Quantity > i.LowStockLevel) THEN 1 ELSE 0 END), 0) AS AvailableItems,
           ISNULL(SUM(CASE WHEN i.PublishStatus = 2 AND i.Quantity > 0 AND i.LowStockLevel IS NOT NULL AND i.Quantity <= i.LowStockLevel THEN 1 ELSE 0 END), 0) AS LowStockItems,
           ISNULL(SUM(CASE WHEN i.PublishStatus = 2 AND i.Quantity = 0 THEN 1 ELSE 0 END), 0) AS OutOfStockItems
    FROM Parish.StoreItem AS i
    WHERE i.ParishId = @ParishId AND i.IsDeleted = 0;

    SELECT CAST(ISNULL(s.ShowPrices, 0) AS bit) AS ShowPrices, s.Currency
    FROM dbo.Parish AS p
    LEFT JOIN Parish.StoreSetting AS s ON s.ParishId = p.Id
    WHERE p.Id = @ParishId AND p.IsDeleted = 0;

    SELECT TOP (10) c.Id, c.Name, COUNT(1) AS Items
    FROM Parish.StoreCategory AS c
    INNER JOIN Parish.StoreItem AS i ON i.CategoryId = c.Id AND i.IsDeleted = 0 AND i.PublishStatus <> 4
    WHERE c.ParishId = @ParishId AND c.IsDeleted = 0
    GROUP BY c.Id, c.Name
    ORDER BY COUNT(1) DESC, c.Name, c.Id;

    SELECT TOP (10) i.Id, i.Name, c.Name AS CategoryName, i.Price,
           CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN i.LowStockLevel IS NOT NULL AND i.Quantity <= i.LowStockLevel THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
           i.PublishStatus, img.Id AS MainImageId, ISNULL(i.UpdatedAt, i.CreatedAt) AS LastUpdated
    FROM Parish.StoreItem AS i
    INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
    OUTER APPLY (SELECT TOP (1) m.Id FROM Parish.StoreItemImage AS m WHERE m.ItemId = i.Id ORDER BY m.IsMain DESC, m.SortOrder, m.Id) AS img
    WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus <> 4
    ORDER BY ISNULL(i.UpdatedAt, i.CreatedAt) DESC, i.Id DESC;
END
GO

-- Parish.usp_StoreCatalog_Manage: the store as the members see it (every role with a right on the feature). Nothing is returned while the store is not enabled. Script 486 adds the sort value newest (action 2).
-- @ActionId, in ascending order with no gaps: 1 = banner (One), 2 = list (Two), 3 = item (Three), 4 = highlights (Four), 5 = options (Five), 6 = image file (Six)
CREATE OR ALTER PROCEDURE Parish.usp_StoreCatalog_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int           = NULL,
    @CategoryId     int           = NULL,
    @AvailabilityId tinyint       = NULL,
    @ImageId        int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Today date = CAST(@Now AS date);
    DECLARE @Enabled bit = 0, @ShowPrices bit = 0, @ShowQuantity bit = 1, @StaleDays int = 30;
    SELECT @Enabled = IsEnabled, @ShowPrices = ShowPrices, @ShowQuantity = ShowQuantity, @StaleDays = StaleAfterDays FROM Parish.StoreSetting WHERE ParishId = @ParishId;
    DECLARE @StaleBefore datetime2(3) = DATEADD(DAY, -@StaleDays, @Now);

    IF @ActionId = 1        -- banner: the store (always answered, so the page can say the store is not available), then the seven hours
    BEGIN
        SELECT ISNULL(s.IsEnabled, 0) AS IsEnabled, ISNULL(s.StoreName, N'Parish Store') AS StoreName, s.About,
               ISNULL(s.Location, CONCAT(p.AddressLine1, N', ', p.City)) AS Location, s.MapLink,
               ISNULL(s.ContactPhone, p.Mobile) AS ContactPhone, ISNULL(s.ContactEmail, p.Email) AS ContactEmail, s.HoursNote,
               CASE WHEN s.NoticeText IS NOT NULL AND (s.NoticeFrom IS NULL OR s.NoticeFrom <= @Today) AND (s.NoticeTo IS NULL OR s.NoticeTo >= @Today) THEN s.NoticeText END AS NoticeText,
               ISNULL(s.ShowPrices, 0) AS ShowPrices, s.Currency, ISNULL(s.ShowQuantity, 1) AS ShowQuantity
        FROM dbo.Parish AS p
        LEFT JOIN Parish.StoreSetting AS s ON s.ParishId = p.Id
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;

        SELECT CAST(d.DayOfWeek AS tinyint) AS DayOfWeek, ISNULL(h.IsOpen, 0) AS IsOpen, h.OpenTime, h.CloseTime
        FROM (VALUES (1), (2), (3), (4), (5), (6), (7)) AS d (DayOfWeek)
        LEFT JOIN Parish.StoreHour AS h ON h.ParishId = @ParishId AND h.DayOfWeek = d.DayOfWeek
        ORDER BY d.DayOfWeek;
    END
    ELSE IF @ActionId = 2   -- list: one page of the published items of the categories in use, then the count
    BEGIN
        SELECT i.Id, i.Name, i.Code, i.ShortDescription, c.Name AS CategoryName, CASE WHEN @ShowQuantity = 1 THEN i.Quantity END AS Quantity, u.Name AS UnitName,
               CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN i.LowStockLevel IS NOT NULL AND i.Quantity <= i.LowStockLevel THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
               CASE WHEN @ShowPrices = 1 THEN i.Price END AS Price, CASE WHEN @ShowPrices = 1 THEN i.PriceNote END AS PriceNote,
               i.IsFeatured, CAST(CASE WHEN i.NewUntil IS NOT NULL AND i.NewUntil >= @Today THEN 1 ELSE 0 END AS bit) AS IsNew,
               img.Id AS MainImageId, i.QuantityUpdatedAt AS LastUpdated, CAST(CASE WHEN i.QuantityUpdatedAt < @StaleBefore THEN 1 ELSE 0 END AS bit) AS IsStale
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        OUTER APPLY (SELECT TOP (1) m.Id FROM Parish.StoreItemImage AS m WHERE m.ItemId = i.Id ORDER BY m.IsMain DESC, m.SortOrder, m.Id) AS img
        WHERE @Enabled = 1 AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@AvailabilityId IS NULL
               OR (@AvailabilityId = 3 AND i.Quantity = 0)
               OR (@AvailabilityId = 2 AND i.Quantity > 0 AND i.LowStockLevel IS NOT NULL AND i.Quantity <= i.LowStockLevel)
               OR (@AvailabilityId = 1 AND i.Quantity > 0 AND (i.LowStockLevel IS NULL OR i.Quantity > i.LowStockLevel)))
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%' OR i.ShortDescription LIKE N'%' + @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'newest' THEN i.CreatedAt END DESC,
                 CASE WHEN @SortBy = N'newest' THEN i.Id END DESC,
                 CASE WHEN ISNULL(@SortBy, N'featured') = N'featured' THEN i.IsFeatured END DESC,
                 CASE WHEN @SortBy = N'recent' THEN i.QuantityUpdatedAt END DESC,
                 CASE WHEN @SortBy = N'price' AND @ShowPrices = 1 AND @SortDescending = 1 THEN i.Price END DESC,
                 CASE WHEN @SortBy = N'price' AND @ShowPrices = 1 AND @SortDescending = 0 THEN i.Price END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN i.Name END DESC,
                 i.Name ASC,
                 i.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        WHERE @Enabled = 1 AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@AvailabilityId IS NULL
               OR (@AvailabilityId = 3 AND i.Quantity = 0)
               OR (@AvailabilityId = 2 AND i.Quantity > 0 AND i.LowStockLevel IS NOT NULL AND i.Quantity <= i.LowStockLevel)
               OR (@AvailabilityId = 1 AND i.Quantity > 0 AND (i.LowStockLevel IS NULL OR i.Quantity > i.LowStockLevel)))
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%' OR i.ShortDescription LIKE N'%' + @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- item: the item, then its photos; no row when it is not published
    BEGIN
        SELECT i.Id, i.Name, i.Code, i.ShortDescription, i.FullDescription, c.Name AS CategoryName, CASE WHEN @ShowQuantity = 1 THEN i.Quantity END AS Quantity, u.Name AS UnitName,
               CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN i.LowStockLevel IS NOT NULL AND i.Quantity <= i.LowStockLevel THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
               CASE WHEN @ShowPrices = 1 THEN i.Price END AS Price, CASE WHEN @ShowPrices = 1 THEN i.PriceNote END AS PriceNote,
               i.IsFeatured, CAST(CASE WHEN i.NewUntil IS NOT NULL AND i.NewUntil >= @Today THEN 1 ELSE 0 END AS bit) AS IsNew,
               i.QuantityUpdatedAt AS LastUpdated, CAST(CASE WHEN i.QuantityUpdatedAt < @StaleBefore THEN 1 ELSE 0 END AS bit) AS IsStale
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        WHERE @Enabled = 1 AND i.Id = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1;

        SELECT m.Id, m.IsMain
        FROM Parish.StoreItemImage AS m
        INNER JOIN Parish.StoreItem AS i ON i.Id = m.ItemId
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        WHERE @Enabled = 1 AND m.ItemId = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1
        ORDER BY m.SortOrder, m.Id;
    END
    ELSE IF @ActionId = 4   -- highlights: the featured items, then the new arrivals (at most 12 each, hidden by the page when empty)
    BEGIN
        SELECT TOP (12) i.Id, i.Name, i.Code, i.ShortDescription, c.Name AS CategoryName, CASE WHEN @ShowQuantity = 1 THEN i.Quantity END AS Quantity, u.Name AS UnitName,
               CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN i.LowStockLevel IS NOT NULL AND i.Quantity <= i.LowStockLevel THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
               CASE WHEN @ShowPrices = 1 THEN i.Price END AS Price, CASE WHEN @ShowPrices = 1 THEN i.PriceNote END AS PriceNote,
               i.IsFeatured, CAST(CASE WHEN i.NewUntil IS NOT NULL AND i.NewUntil >= @Today THEN 1 ELSE 0 END AS bit) AS IsNew,
               img.Id AS MainImageId, i.QuantityUpdatedAt AS LastUpdated, CAST(CASE WHEN i.QuantityUpdatedAt < @StaleBefore THEN 1 ELSE 0 END AS bit) AS IsStale
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        OUTER APPLY (SELECT TOP (1) m.Id FROM Parish.StoreItemImage AS m WHERE m.ItemId = i.Id ORDER BY m.IsMain DESC, m.SortOrder, m.Id) AS img
        WHERE @Enabled = 1 AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1 AND i.IsFeatured = 1
        ORDER BY i.Name, i.Id;

        SELECT TOP (12) i.Id, i.Name, i.Code, i.ShortDescription, c.Name AS CategoryName, CASE WHEN @ShowQuantity = 1 THEN i.Quantity END AS Quantity, u.Name AS UnitName,
               CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN i.LowStockLevel IS NOT NULL AND i.Quantity <= i.LowStockLevel THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
               CASE WHEN @ShowPrices = 1 THEN i.Price END AS Price, CASE WHEN @ShowPrices = 1 THEN i.PriceNote END AS PriceNote,
               i.IsFeatured, CAST(1 AS bit) AS IsNew,
               img.Id AS MainImageId, i.QuantityUpdatedAt AS LastUpdated, CAST(CASE WHEN i.QuantityUpdatedAt < @StaleBefore THEN 1 ELSE 0 END AS bit) AS IsStale
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        OUTER APPLY (SELECT TOP (1) m.Id FROM Parish.StoreItemImage AS m WHERE m.ItemId = i.Id ORDER BY m.IsMain DESC, m.SortOrder, m.Id) AS img
        WHERE @Enabled = 1 AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1 AND i.NewUntil IS NOT NULL AND i.NewUntil >= @Today
        ORDER BY i.NewUntil DESC, i.Id;
    END
    ELSE IF @ActionId = 5   -- options: the categories in use that hold a published item, with the count (a short list)
    BEGIN
        SELECT c.Id, c.Name, COUNT(1) AS PublishedItems
        FROM Parish.StoreCategory AS c
        INNER JOIN Parish.StoreItem AS i ON i.CategoryId = c.Id AND i.IsDeleted = 0 AND i.PublishStatus = 2
        WHERE @Enabled = 1 AND c.ParishId = @ParishId AND c.IsDeleted = 0 AND c.IsInUse = 1
        GROUP BY c.Id, c.Name, c.DisplayOrder
        ORDER BY CASE WHEN c.DisplayOrder IS NULL THEN 1 ELSE 0 END, c.DisplayOrder, c.Name, c.Id;
    END
    ELSE IF @ActionId = 6   -- image file of a published item
    BEGIN
        SELECT m.StoredFileName, m.OriginalFileName
        FROM Parish.StoreItemImage AS m
        INNER JOIN Parish.StoreItem AS i ON i.Id = m.ItemId
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        WHERE @Enabled = 1 AND m.Id = @ImageId AND m.ItemId = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus = 2 AND c.IsDeleted = 0 AND c.IsInUse = 1;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
