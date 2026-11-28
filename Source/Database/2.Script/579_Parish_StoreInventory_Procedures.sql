-- Virtual Store v5, phase A, part 2 (Doc/Backend/VirtualStoreV5.md): the item, catalogue, dashboard and settings procedures follow the stock ledger of 578_Parish_StoreInventory.sql.
-- Depends on 578_Parish_StoreInventory.sql. Safe to run more than once (CREATE OR ALTER). Run with sqlcmd -I. The four procedures are the ones of 485, 486 and 488 with these changes only:
--   Parish.usp_StoreItem_Manage      1 insert: the quantity of the form is the OPENING STOCK, posted as an Opening movement in the same transaction (the row starts at 0); 2 update: the quantity is
--                                    no longer written by the item form (only the ledger changes it; a quantity sent by a client is ignored); 8 quantity: now an Adjustment movement (the counted
--                                    quantity, or the current quantity plus a change, with a REQUIRED reason: -13 without one); 9 quantity grid: now one Adjustment movement per changed item
--                                    (Parish.usp_StoreStock_PostBulk; the reason of the batch is required: -13 without one). New optional parameter @IdempotencyKey (actions 8 and 9).
--                                    Availability uses the item's Low Stock Level, else the store's default (Parish.StoreSetting.DefaultLowStock).
--   Parish.usp_StoreCatalog_Manage   the availability uses the store default low stock level when the item has none.
--   Parish.usp_StoreItem_GetOverview the counts and the availability use the store default low stock level when the item has none.
--   Parish.usp_StoreSetting_Manage   get and save also read and write DefaultLowStock (0 to 99,998 or none).

-- ---- Parish.usp_StoreItem_Manage
-- @ActionId, in ascending order with no gaps: 1 = insert (One), 2 = update (Two), 3 = delete (Three), 4 = get by id (Four), 5 = list (Five), 6 = options (Six),
--   7 = status (Seven), 8 = quantity (Eight), 9 = quantity grid (Nine), 10 = add image (Ten), 11 = remove image (Eleven), 12 = main image (Twelve),
--   13 = image file (Thirteen), 14 = history (Fourteen)
CREATE OR ALTER PROCEDURE Parish.usp_StoreItem_Manage
    @ActionId         int,
    @ParishId         int,
    @UserId           int                         = NULL,
    @Id               int                         = NULL,
    @CategoryId       int                         = NULL,
    @Name             nvarchar(150)               = NULL,
    @Code             nvarchar(30)                = NULL,
    @ShortDescription nvarchar(250)               = NULL,
    @FullDescription  nvarchar(2000)              = NULL,
    @Quantity         int                         = NULL,
    @UnitId           tinyint                     = NULL,
    @LowStockLevel    int                         = NULL,
    @Price            decimal(9, 2)               = NULL,
    @PriceNote        nvarchar(50)                = NULL,
    @IsFeatured       bit                         = NULL,
    @NewUntil         date                        = NULL,
    @NotesForOffice   nvarchar(1000)              = NULL,
    @PublishStatus    tinyint                     = NULL,
    @RowVersion       bigint                      = NULL,
    @Reason           nvarchar(100)               = NULL,
    @IsAdjustment     bit                         = 0,
    @IdempotencyKey   nvarchar(64)                = NULL,
    @Operation        tinyint                     = NULL,
    @Ids              Parish.StoreIdType READONLY,
    @Quantities       Parish.StoreQuantityType READONLY,
    @ImageId          int                         = NULL,
    @OriginalFileName nvarchar(255)               = NULL,
    @StoredFileName   nvarchar(100)               = NULL,
    @SizeBytes        int                         = NULL,
    @AvailabilityId   tinyint                     = NULL,
    @FeaturedOnly     bit                         = 0,
    @StaleOnly        bit                         = 0,
    @PageNumber       int                         = 1,
    @PageSize         int                         = 10,
    @Search           nvarchar(100)               = NULL,
    @SortBy           nvarchar(50)                = NULL,
    @SortDescending   bit                         = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @DefaultLow int = (SELECT DefaultLowStock FROM Parish.StoreSetting WHERE ParishId = @ParishId);
    SET XACT_ABORT ON;

    SET @Name = REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Name)), N' ', NCHAR(1) + NCHAR(2)), NCHAR(2) + NCHAR(1), N''), NCHAR(1) + NCHAR(2), N' ');
    SET @Code = NULLIF(LTRIM(RTRIM(@Code)), N'');
    SET @ShortDescription = NULLIF(LTRIM(RTRIM(@ShortDescription)), N'');
    SET @FullDescription = NULLIF(LTRIM(RTRIM(@FullDescription)), N'');
    SET @PriceNote = NULLIF(LTRIM(RTRIM(@PriceNote)), N'');
    SET @NotesForOffice = NULLIF(LTRIM(RTRIM(@NotesForOffice)), N'');
    SET @Reason = NULLIF(LTRIM(RTRIM(@Reason)), N'');

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        SET @PublishStatus = ISNULL(@PublishStatus, 1);
        IF @Quantity IS NULL OR @Quantity < 0 OR @Quantity > 99999 OR @PublishStatus NOT IN (1, 2)
        BEGIN
            SELECT -11 AS Result;
            RETURN;
        END;

        IF NOT EXISTS (SELECT 1 FROM Parish.StoreCategory WHERE Id = @CategoryId AND ParishId = @ParishId AND IsDeleted = 0 AND IsInUse = 1)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END;

        IF @UnitId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.StoreUnit WHERE Id = @UnitId)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END;

        IF EXISTS (SELECT 1 FROM Parish.StoreItem WHERE ParishId = @ParishId AND CategoryId = @CategoryId AND Name = @Name AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        IF @Code IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.StoreItem WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Parish.StoreItem (ParishId, CategoryId, Name, Code, ShortDescription, FullDescription, Quantity, UnitId, LowStockLevel, Price, PriceNote, IsFeatured, NewUntil,
                                          NotesForOffice, PublishStatus, WasPublished, QuantityUpdatedAt, CreatedBy)
            VALUES (@ParishId, @CategoryId, @Name, @Code, @ShortDescription, @FullDescription, 0, @UnitId, @LowStockLevel, @Price, @PriceNote, ISNULL(@IsFeatured, 0), @NewUntil,
                    @NotesForOffice, @PublishStatus, CASE WHEN @PublishStatus = 2 THEN 1 ELSE 0 END, @Now, @UserId);

            DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
            VALUES (@ParishId, @NewId, N'Created', NULL, CASE WHEN @PublishStatus = 2 THEN N'Published' ELSE N'Draft' END, NULL, @UserId, @Now);

            -- The quantity of the form is the opening stock: one Opening movement of the stock ledger, in this transaction (the row was inserted with 0).
            IF @Quantity > 0
            BEGIN
                DECLARE @OpenResult int, @OpenMovementId bigint, @OpenBefore int, @OpenAfter int, @OpenReplayed bit;

                EXEC Parish.usp_StoreStock_Post @ParishId = @ParishId, @ItemId = @NewId, @MovementType = 1, @Quantity = @Quantity, @Reason = N'Opening Stock', @UserId = @UserId,
                     @Result = @OpenResult OUTPUT, @MovementId = @OpenMovementId OUTPUT, @QuantityBefore = @OpenBefore OUTPUT, @QuantityAfter = @OpenAfter OUTPUT, @Replayed = @OpenReplayed OUTPUT;

                IF @OpenResult <> 1
                    THROW 50021, 'The opening stock could not be posted.', 1;
            END;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreItem_Name%'
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreItem_Code%'
            BEGIN
                SELECT -98 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update (the publish status changes through action 7, the quantity here and through actions 8 and 9)
    BEGIN
        DECLARE @OldStatus tinyint, @OldVersion bigint;
        SELECT @OldStatus = PublishStatus, @OldVersion = CONVERT(bigint, RowVer)
        FROM Parish.StoreItem
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        IF @OldStatus IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        IF @OldStatus = 4
        BEGIN
            SELECT -12 AS Result;      -- an archived item is restored before it is changed
            RETURN;
        END;

        IF @RowVersion IS NULL OR @RowVersion <> @OldVersion
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END;

        -- The quantity is not part of an item edit: only the stock ledger (actions 8 and 9 here, usp_StoreInventory_Manage) changes it.
        IF NOT EXISTS (SELECT 1 FROM Parish.StoreCategory WHERE Id = @CategoryId AND ParishId = @ParishId AND IsDeleted = 0 AND (IsInUse = 1 OR @CategoryId = (SELECT CategoryId FROM Parish.StoreItem WHERE Id = @Id)))
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END;

        IF @UnitId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.StoreUnit WHERE Id = @UnitId)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END;

        IF EXISTS (SELECT 1 FROM Parish.StoreItem WHERE ParishId = @ParishId AND CategoryId = @CategoryId AND Name = @Name AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        IF @Code IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.StoreItem WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            -- Nothing is written, and UpdatedAt and RowVer do not move, when no value changed.
            UPDATE Parish.StoreItem
            SET CategoryId = @CategoryId, Name = @Name, Code = @Code, ShortDescription = @ShortDescription, FullDescription = @FullDescription, UnitId = @UnitId,
                LowStockLevel = @LowStockLevel, Price = @Price, PriceNote = @PriceNote, IsFeatured = ISNULL(@IsFeatured, IsFeatured), NewUntil = @NewUntil, NotesForOffice = @NotesForOffice,
                UpdatedBy = @UserId, UpdatedAt = @Now
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0 AND CONVERT(bigint, RowVer) = @OldVersion
              AND EXISTS (SELECT @CategoryId, @Name, @Code, @ShortDescription, @FullDescription, @UnitId, @LowStockLevel, @Price, @PriceNote, ISNULL(@IsFeatured, IsFeatured), @NewUntil, @NotesForOffice
                          EXCEPT
                          SELECT CategoryId, Name, Code, ShortDescription, FullDescription, UnitId, LowStockLevel, Price, PriceNote, IsFeatured, NewUntil, NotesForOffice);

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreItem_Name%'
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreItem_Code%'
            BEGIN
                SELECT -98 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete: only a Draft that was never published (soft delete; the photos stay with the row)
    BEGIN
        DECLARE @DeleteStatus tinyint, @DeleteWasPublished bit;
        SELECT @DeleteStatus = PublishStatus, @DeleteWasPublished = WasPublished FROM Parish.StoreItem WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        IF @DeleteStatus IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        IF @DeleteStatus <> 1 OR @DeleteWasPublished = 1
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END;

        UPDATE Parish.StoreItem SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = @Now WHERE Id = @Id AND ParishId = @ParishId;
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id: the item, then its photos (no row when the item is not a live item of the parish)
    BEGIN
        SELECT i.Id, i.CategoryId, c.Name AS CategoryName, i.Name, i.Code, i.ShortDescription, i.FullDescription, i.Quantity, i.UnitId, u.Name AS UnitName, i.LowStockLevel, i.Price, i.PriceNote,
               i.IsFeatured, i.NewUntil, i.NotesForOffice, i.PublishStatus,
               CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
               i.QuantityUpdatedAt AS LastUpdated, CONVERT(bigint, i.RowVer) AS RowVersion, i.CreatedAt, i.UpdatedAt,
               ISNULL(s.StoreName, N'Parish Store') AS StoreName
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        LEFT JOIN Parish.StoreSetting AS s ON s.ParishId = i.ParishId
        WHERE i.Id = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0;

        SELECT m.Id, m.OriginalFileName, m.SizeBytes, m.IsMain
        FROM Parish.StoreItemImage AS m
        INNER JOIN Parish.StoreItem AS i ON i.Id = m.ItemId
        WHERE m.ItemId = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0
        ORDER BY m.SortOrder, m.Id;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        DECLARE @StaleDays int = ISNULL((SELECT StaleAfterDays FROM Parish.StoreSetting WHERE ParishId = @ParishId), 30);
        DECLARE @StaleBefore datetime2(3) = DATEADD(DAY, -@StaleDays, @Now);

        SELECT i.Id, i.Name, i.Code, c.Name AS CategoryName, i.Quantity, u.Name AS UnitName,
               CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
               i.PublishStatus, i.IsFeatured, i.Price, img.Id AS MainImageId, i.QuantityUpdatedAt AS LastUpdated,
               CAST(CASE WHEN i.QuantityUpdatedAt < @StaleBefore THEN 1 ELSE 0 END AS bit) AS IsStale
        FROM Parish.StoreItem AS i
        INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
        LEFT JOIN Parish.StoreUnit AS u ON u.Id = i.UnitId
        OUTER APPLY (SELECT TOP (1) m.Id FROM Parish.StoreItemImage AS m WHERE m.ItemId = i.Id ORDER BY m.IsMain DESC, m.SortOrder, m.Id) AS img
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0
          AND ((@PublishStatus IS NULL AND i.PublishStatus <> 4) OR i.PublishStatus = @PublishStatus)
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@FeaturedOnly = 0 OR i.IsFeatured = 1)
          AND (@StaleOnly = 0 OR i.QuantityUpdatedAt < @StaleBefore)
          AND (@AvailabilityId IS NULL
               OR (@AvailabilityId = 3 AND i.Quantity = 0)
               OR (@AvailabilityId = 2 AND i.Quantity > 0 AND ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow))
               OR (@AvailabilityId = 1 AND i.Quantity > 0 AND (ISNULL(i.LowStockLevel, @DefaultLow) IS NULL OR i.Quantity > ISNULL(i.LowStockLevel, @DefaultLow))))
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%' OR i.ShortDescription LIKE N'%' + @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN i.Code END DESC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN i.Code END ASC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 1 THEN c.Name END DESC,
                 CASE WHEN @SortBy = N'category' AND @SortDescending = 0 THEN c.Name END ASC,
                 CASE WHEN @SortBy = N'quantity' AND @SortDescending = 1 THEN i.Quantity END DESC,
                 CASE WHEN @SortBy = N'quantity' AND @SortDescending = 0 THEN i.Quantity END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN i.PublishStatus END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN i.PublishStatus END ASC,
                 CASE WHEN @SortBy = N'updated' AND @SortDescending = 1 THEN i.QuantityUpdatedAt END DESC,
                 CASE WHEN @SortBy = N'updated' AND @SortDescending = 0 THEN i.QuantityUpdatedAt END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN i.Name END DESC,
                 i.Name ASC,
                 i.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreItem AS i
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0
          AND ((@PublishStatus IS NULL AND i.PublishStatus <> 4) OR i.PublishStatus = @PublishStatus)
          AND (@CategoryId IS NULL OR i.CategoryId = @CategoryId)
          AND (@FeaturedOnly = 0 OR i.IsFeatured = 1)
          AND (@StaleOnly = 0 OR i.QuantityUpdatedAt < @StaleBefore)
          AND (@AvailabilityId IS NULL
               OR (@AvailabilityId = 3 AND i.Quantity = 0)
               OR (@AvailabilityId = 2 AND i.Quantity > 0 AND ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow))
               OR (@AvailabilityId = 1 AND i.Quantity > 0 AND (ISNULL(i.LowStockLevel, @DefaultLow) IS NULL OR i.Quantity > ISNULL(i.LowStockLevel, @DefaultLow))))
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%' OR i.ShortDescription LIKE N'%' + @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options: four short lists (the categories in use, the units, the publish statuses, the availabilities)
    BEGIN
        SELECT c.Id, c.Name
        FROM Parish.StoreCategory AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 AND c.IsInUse = 1
        ORDER BY CASE WHEN c.DisplayOrder IS NULL THEN 1 ELSE 0 END, c.DisplayOrder, c.Name, c.Id;

        SELECT CAST(u.Id AS int) AS Id, u.Name FROM Parish.StoreUnit AS u ORDER BY u.Id;
        SELECT v.Id, v.Name FROM (VALUES (1, N'Draft'), (2, N'Published'), (3, N'Unpublished'), (4, N'Archived')) AS v (Id, Name) ORDER BY v.Id;
        SELECT v.Id, v.Name FROM (VALUES (1, N'Available'), (2, N'Low Stock'), (3, N'Out Of Stock')) AS v (Id, Name) ORDER BY v.Id;
    END
    ELSE IF @ActionId = 7   -- status: 1 Publish, 2 Unpublish, 3 Archive, 4 Restore, 5 Feature, 6 Unfeature, over one or many items
    BEGIN
        DECLARE @IdCount int = (SELECT COUNT(1) FROM @Ids);
        DECLARE @Changed TABLE (ItemId int NOT NULL PRIMARY KEY, OldStatus tinyint NOT NULL, NewStatus tinyint NOT NULL);
        DECLARE @ChangedCount int = 0;

        IF @Operation IS NULL OR @Operation NOT BETWEEN 1 AND 6
        BEGIN
            SELECT -12 AS Result;
            RETURN;
        END;

        BEGIN TRANSACTION;

        IF @Operation IN (1, 2, 3, 4)
        BEGIN
            UPDATE i
            SET PublishStatus = n.NewStatus, WasPublished = CASE WHEN n.NewStatus = 2 THEN 1 ELSE i.WasPublished END, UpdatedBy = @UserId, UpdatedAt = @Now
            OUTPUT inserted.Id, deleted.PublishStatus, inserted.PublishStatus INTO @Changed (ItemId, OldStatus, NewStatus)
            FROM Parish.StoreItem AS i
            INNER JOIN @Ids AS x ON x.Id = i.Id
            INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
            CROSS APPLY (SELECT CASE WHEN @Operation = 1 AND i.PublishStatus IN (1, 3) AND c.IsInUse = 1 THEN 2
                                     WHEN @Operation = 2 AND i.PublishStatus = 2 THEN 3
                                     WHEN @Operation = 3 AND i.PublishStatus IN (1, 2, 3) THEN 4
                                     WHEN @Operation = 4 AND i.PublishStatus = 4 THEN 3 END AS NewStatus) AS n
            WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND n.NewStatus IS NOT NULL;

            INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
            SELECT @ParishId, ch.ItemId, N'PublishStatus',
                   CASE ch.OldStatus WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Unpublished' ELSE N'Archived' END,
                   CASE ch.NewStatus WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Unpublished' ELSE N'Archived' END,
                   NULL, @UserId, @Now
            FROM @Changed AS ch;

            SELECT @ChangedCount = COUNT(1) FROM @Changed;
        END
        ELSE
        BEGIN
            UPDATE i
            SET IsFeatured = CASE WHEN @Operation = 5 THEN 1 ELSE 0 END, UpdatedBy = @UserId, UpdatedAt = @Now
            FROM Parish.StoreItem AS i
            INNER JOIN @Ids AS x ON x.Id = i.Id
            WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.IsFeatured <> CASE WHEN @Operation = 5 THEN 1 ELSE 0 END;

            SET @ChangedCount = @@ROWCOUNT;
        END;

        COMMIT TRANSACTION;

        IF @ChangedCount = 0 AND @IdCount = 1
        BEGIN
            -- One item that did not change: it is not found, its category is not in use (Publish), or it is in the wrong state.
            IF NOT EXISTS (SELECT 1 FROM Parish.StoreItem AS i INNER JOIN @Ids AS x ON x.Id = i.Id WHERE i.ParishId = @ParishId AND i.IsDeleted = 0)
                SELECT 0 AS Result;
            ELSE IF @Operation = 1 AND EXISTS (SELECT 1 FROM Parish.StoreItem AS i INNER JOIN @Ids AS x ON x.Id = i.Id
                                               INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId WHERE i.ParishId = @ParishId AND i.PublishStatus IN (1, 3) AND c.IsInUse = 0)
                SELECT -4 AS Result;
            ELSE
                SELECT -12 AS Result;
        END
        ELSE
            SELECT @ChangedCount AS Result;
    END
    ELSE IF @ActionId = 8   -- quantity of one item: set it, or add a (negative) adjustment, with a reason
    BEGIN
        -- Phase A of the stock ledger: this is an Adjustment movement (the counted quantity, or the current quantity plus a change) with a required reason.
        DECLARE @AdjResult int, @AdjMovementId bigint, @AdjBefore int, @AdjAfter int, @AdjReplayed bit, @CountedQuantity int;

        IF @Quantity IS NULL
        BEGIN
            SELECT -11 AS Result;
            RETURN;
        END;

        BEGIN TRANSACTION;

        -- The row is locked first, so the change is added to the quantity the item really has.
        DECLARE @CurrentQuantity int, @CurrentStatus tinyint;
        SELECT @CurrentQuantity = Quantity, @CurrentStatus = PublishStatus FROM Parish.StoreItem WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        DECLARE @NewQuantity bigint = CASE WHEN @IsAdjustment = 1 THEN CAST(@CurrentQuantity AS bigint) + @Quantity ELSE @Quantity END;

        IF @CurrentStatus IS NOT NULL AND @CurrentStatus <> 4 AND (@NewQuantity < 0 OR @NewQuantity > 99999)
        BEGIN
            COMMIT TRANSACTION;
            SELECT -11 AS Result;
            RETURN;
        END;

        SET @CountedQuantity = CAST(@NewQuantity AS int);

        EXEC Parish.usp_StoreStock_Post @ParishId = @ParishId, @ItemId = @Id, @MovementType = 4, @CountedQuantity = @CountedQuantity, @Reason = @Reason, @IdempotencyKey = @IdempotencyKey, @UserId = @UserId,
             @Result = @AdjResult OUTPUT, @MovementId = @AdjMovementId OUTPUT, @QuantityBefore = @AdjBefore OUTPUT, @QuantityAfter = @AdjAfter OUTPUT, @Replayed = @AdjReplayed OUTPUT;

        COMMIT TRANSACTION;
        SELECT @AdjResult AS Result;
    END
    ELSE IF @ActionId = 9   -- quantity grid: many items, one transaction; Result = the items changed
    BEGIN
        -- Phase A of the stock ledger: each changed item gets its own Adjustment movement (usp_StoreStock_PostBulk); the reason of the batch is required.
        DECLARE @Adjustments Parish.StoreAdjustmentType, @GridResult int, @GridReplayed bit;

        INSERT INTO @Adjustments (ItemId, CountedQuantity, Reason)
        SELECT q.ItemId, MAX(q.Quantity), NULL
        FROM @Quantities AS q
        GROUP BY q.ItemId;

        BEGIN TRANSACTION;

        EXEC Parish.usp_StoreStock_PostBulk @ParishId = @ParishId, @UserId = @UserId, @Reason = @Reason, @IdempotencyKey = @IdempotencyKey, @Adjustments = @Adjustments,
             @Result = @GridResult OUTPUT, @Replayed = @GridReplayed OUTPUT;

        COMMIT TRANSACTION;
        SELECT @GridResult AS Result;
    END
    ELSE IF @ActionId = 10  -- add image: at most 5 per item, the first one is the main photo
    BEGIN
        BEGIN TRANSACTION;

        DECLARE @ImageItemId int;
        SELECT @ImageItemId = Id FROM Parish.StoreItem WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        IF @ImageItemId IS NULL
        BEGIN
            COMMIT TRANSACTION;
            SELECT 0 AS Result;
            RETURN;
        END;

        IF (SELECT COUNT(1) FROM Parish.StoreItemImage WHERE ItemId = @Id) >= 5
        BEGIN
            COMMIT TRANSACTION;
            SELECT -3 AS Result;
            RETURN;
        END;

        INSERT INTO Parish.StoreItemImage (ItemId, OriginalFileName, StoredFileName, SizeBytes, IsMain, SortOrder, CreatedBy)
        SELECT @Id, @OriginalFileName, @StoredFileName, @SizeBytes,
               CASE WHEN NOT EXISTS (SELECT 1 FROM Parish.StoreItemImage WHERE ItemId = @Id) THEN 1 ELSE 0 END,
               CAST(ISNULL((SELECT MAX(SortOrder) FROM Parish.StoreItemImage WHERE ItemId = @Id), 0) + 1 AS smallint), @UserId;

        DECLARE @NewImageId int = CAST(SCOPE_IDENTITY() AS int);
        UPDATE Parish.StoreItem SET UpdatedBy = @UserId, UpdatedAt = @Now WHERE Id = @Id;

        COMMIT TRANSACTION;
        SELECT @NewImageId AS Result;
    END
    ELSE IF @ActionId = 11  -- remove image: Result 1 with the file the service deletes; the next photo becomes the main one
    BEGIN
        DECLARE @Removed TABLE (StoredFileName nvarchar(100) NOT NULL, WasMain bit NOT NULL);

        BEGIN TRANSACTION;

        DELETE m
        OUTPUT deleted.StoredFileName, deleted.IsMain INTO @Removed (StoredFileName, WasMain)
        FROM Parish.StoreItemImage AS m
        INNER JOIN Parish.StoreItem AS i ON i.Id = m.ItemId
        WHERE m.Id = @ImageId AND m.ItemId = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0;

        IF EXISTS (SELECT 1 FROM @Removed WHERE WasMain = 1)
            UPDATE Parish.StoreItemImage SET IsMain = 1
            WHERE Id = (SELECT TOP (1) Id FROM Parish.StoreItemImage WHERE ItemId = @Id ORDER BY SortOrder, Id);

        IF EXISTS (SELECT 1 FROM @Removed)
            UPDATE Parish.StoreItem SET UpdatedBy = @UserId, UpdatedAt = @Now WHERE Id = @Id AND ParishId = @ParishId;

        COMMIT TRANSACTION;

        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredFileName FROM @Removed) AS StoredFileName;
    END
    ELSE IF @ActionId = 12  -- main image
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.StoreItemImage AS m INNER JOIN Parish.StoreItem AS i ON i.Id = m.ItemId
                       WHERE m.Id = @ImageId AND m.ItemId = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        BEGIN TRANSACTION;

        UPDATE Parish.StoreItemImage SET IsMain = 0 WHERE ItemId = @Id AND IsMain = 1 AND Id <> @ImageId;
        UPDATE Parish.StoreItemImage SET IsMain = 1 WHERE Id = @ImageId AND ItemId = @Id AND IsMain = 0;
        UPDATE Parish.StoreItem SET UpdatedBy = @UserId, UpdatedAt = @Now WHERE Id = @Id AND ParishId = @ParishId;

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 13  -- image file of an item of the parish, whatever its status
    BEGIN
        SELECT m.StoredFileName, m.OriginalFileName
        FROM Parish.StoreItemImage AS m
        INNER JOIN Parish.StoreItem AS i ON i.Id = m.ItemId
        WHERE m.Id = @ImageId AND m.ItemId = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0;
    END
    ELSE IF @ActionId = 14  -- history: the last 20 changes
    BEGIN
        SELECT TOP (20) l.Field, l.OldValue, l.NewValue, l.Reason, LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) AS ChangedByName, l.ChangedAt
        FROM Parish.StoreItemLog AS l
        LEFT JOIN dbo.UserDetails AS u ON u.Id = l.ChangedBy
        WHERE l.ItemId = @Id AND l.ParishId = @ParishId
        ORDER BY l.Id DESC;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

-- ---- Parish.usp_StoreCatalog_Manage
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
    DECLARE @DefaultLow int = (SELECT DefaultLowStock FROM Parish.StoreSetting WHERE ParishId = @ParishId);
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
               CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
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
               OR (@AvailabilityId = 2 AND i.Quantity > 0 AND ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow))
               OR (@AvailabilityId = 1 AND i.Quantity > 0 AND (ISNULL(i.LowStockLevel, @DefaultLow) IS NULL OR i.Quantity > ISNULL(i.LowStockLevel, @DefaultLow))))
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
               OR (@AvailabilityId = 2 AND i.Quantity > 0 AND ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow))
               OR (@AvailabilityId = 1 AND i.Quantity > 0 AND (ISNULL(i.LowStockLevel, @DefaultLow) IS NULL OR i.Quantity > ISNULL(i.LowStockLevel, @DefaultLow))))
          AND (@Search IS NULL OR i.Name LIKE N'%' + @Search + N'%' OR i.Code LIKE @Search + N'%' OR i.ShortDescription LIKE N'%' + @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- item: the item, then its photos; no row when it is not published
    BEGIN
        SELECT i.Id, i.Name, i.Code, i.ShortDescription, i.FullDescription, c.Name AS CategoryName, CASE WHEN @ShowQuantity = 1 THEN i.Quantity END AS Quantity, u.Name AS UnitName,
               CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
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
               CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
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
               CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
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

-- ---- Parish.usp_StoreItem_GetOverview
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
    DECLARE @DefaultLow int = (SELECT DefaultLowStock FROM Parish.StoreSetting WHERE ParishId = @ParishId);
    SET XACT_ABORT ON;

    SELECT ISNULL(SUM(CASE WHEN i.PublishStatus <> 4 THEN 1 ELSE 0 END), 0) AS TotalItems,
           ISNULL(SUM(CASE WHEN i.PublishStatus = 2 THEN 1 ELSE 0 END), 0) AS PublishedItems,
           ISNULL(SUM(CASE WHEN i.PublishStatus = 1 THEN 1 ELSE 0 END), 0) AS DraftItems,
           ISNULL(SUM(CASE WHEN i.PublishStatus = 3 THEN 1 ELSE 0 END), 0) AS UnpublishedItems,
           ISNULL(SUM(CASE WHEN i.PublishStatus = 4 THEN 1 ELSE 0 END), 0) AS ArchivedItems,
           ISNULL(SUM(CASE WHEN i.PublishStatus = 2 AND i.Quantity > 0 AND (ISNULL(i.LowStockLevel, @DefaultLow) IS NULL OR i.Quantity > ISNULL(i.LowStockLevel, @DefaultLow)) THEN 1 ELSE 0 END), 0) AS AvailableItems,
           ISNULL(SUM(CASE WHEN i.PublishStatus = 2 AND i.Quantity > 0 AND ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 1 ELSE 0 END), 0) AS LowStockItems,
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
           CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN ISNULL(i.LowStockLevel, @DefaultLow) IS NOT NULL AND i.Quantity <= ISNULL(i.LowStockLevel, @DefaultLow) THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
           i.PublishStatus, img.Id AS MainImageId, ISNULL(i.UpdatedAt, i.CreatedAt) AS LastUpdated
    FROM Parish.StoreItem AS i
    INNER JOIN Parish.StoreCategory AS c ON c.Id = i.CategoryId
    OUTER APPLY (SELECT TOP (1) m.Id FROM Parish.StoreItemImage AS m WHERE m.ItemId = i.Id ORDER BY m.IsMain DESC, m.SortOrder, m.Id) AS img
    WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus <> 4
    ORDER BY ISNULL(i.UpdatedAt, i.CreatedAt) DESC, i.Id DESC;
END

GO

-- ---- Parish.usp_StoreSetting_Manage
-- @ActionId, in ascending order with no gaps: 1 = get (One), 2 = save (Two)
CREATE OR ALTER PROCEDURE Parish.usp_StoreSetting_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int                     = NULL,
    @IsEnabled      bit                     = NULL,
    @StoreName      nvarchar(100)           = NULL,
    @About          nvarchar(1000)          = NULL,
    @Location       nvarchar(250)           = NULL,
    @MapLink        nvarchar(250)           = NULL,
    @ContactPhone   nvarchar(30)            = NULL,
    @ContactEmail   nvarchar(150)           = NULL,
    @HoursNote      nvarchar(250)           = NULL,
    @NoticeText     nvarchar(250)           = NULL,
    @NoticeFrom     date                    = NULL,
    @NoticeTo       date                    = NULL,
    @ShowPrices     bit                     = NULL,
    @Currency       nchar(3)                = NULL,
    @ShowQuantity   bit                     = NULL,
    @StaleAfterDays smallint                = NULL,
    @DefaultLowStock int                    = NULL,
    @Hours          Parish.StoreHourType READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- get: the settings with the parish's own defaults, then the seven hours
    BEGIN
        SELECT p.Id AS ParishId, ISNULL(s.IsEnabled, 0) AS IsEnabled, ISNULL(s.StoreName, N'Parish Store') AS StoreName, s.About,
               ISNULL(s.Location, CONCAT(p.AddressLine1, N', ', p.City)) AS Location, s.MapLink,
               ISNULL(s.ContactPhone, p.Mobile) AS ContactPhone, ISNULL(s.ContactEmail, p.Email) AS ContactEmail, s.HoursNote,
               s.NoticeText, s.NoticeFrom, s.NoticeTo, ISNULL(s.ShowPrices, 0) AS ShowPrices, s.Currency, ISNULL(s.ShowQuantity, 1) AS ShowQuantity,
               ISNULL(s.StaleAfterDays, 30) AS StaleAfterDays, s.DefaultLowStock
        FROM dbo.Parish AS p
        LEFT JOIN Parish.StoreSetting AS s ON s.ParishId = p.Id
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;

        SELECT CAST(d.DayOfWeek AS tinyint) AS DayOfWeek, ISNULL(h.IsOpen, 0) AS IsOpen, h.OpenTime, h.CloseTime
        FROM (VALUES (1), (2), (3), (4), (5), (6), (7)) AS d (DayOfWeek)
        LEFT JOIN Parish.StoreHour AS h ON h.ParishId = @ParishId AND h.DayOfWeek = d.DayOfWeek
        ORDER BY d.DayOfWeek;
    END
    ELSE IF @ActionId = 2   -- save: one row and the hours in one transaction
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        SET @StoreName = ISNULL(NULLIF(LTRIM(RTRIM(@StoreName)), N''), N'Parish Store');
        SET @About = NULLIF(LTRIM(RTRIM(@About)), N'');
        SET @Location = NULLIF(LTRIM(RTRIM(@Location)), N'');
        SET @MapLink = NULLIF(LTRIM(RTRIM(@MapLink)), N'');
        SET @ContactPhone = NULLIF(LTRIM(RTRIM(@ContactPhone)), N'');
        SET @ContactEmail = NULLIF(LTRIM(RTRIM(@ContactEmail)), N'');
        SET @HoursNote = NULLIF(LTRIM(RTRIM(@HoursNote)), N'');
        SET @NoticeText = NULLIF(LTRIM(RTRIM(@NoticeText)), N'');
        SET @Currency = NULLIF(UPPER(LTRIM(RTRIM(@Currency))), N'');

        -- Prices are shown only with a currency.
        IF ISNULL(@ShowPrices, 0) = 1 AND @Currency IS NULL
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END;

        BEGIN TRANSACTION;

        UPDATE Parish.StoreSetting
        SET IsEnabled = ISNULL(@IsEnabled, 0), StoreName = @StoreName, About = @About, Location = @Location, MapLink = @MapLink, ContactPhone = @ContactPhone, ContactEmail = @ContactEmail,
            HoursNote = @HoursNote, NoticeText = @NoticeText, NoticeFrom = @NoticeFrom, NoticeTo = @NoticeTo, ShowPrices = ISNULL(@ShowPrices, 0), Currency = @Currency,
            ShowQuantity = ISNULL(@ShowQuantity, 1), StaleAfterDays = ISNULL(@StaleAfterDays, 30), DefaultLowStock = @DefaultLowStock, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE ParishId = @ParishId;

        IF @@ROWCOUNT = 0
            INSERT INTO Parish.StoreSetting (ParishId, IsEnabled, StoreName, About, Location, MapLink, ContactPhone, ContactEmail, HoursNote, NoticeText, NoticeFrom, NoticeTo, ShowPrices, Currency,
                                             ShowQuantity, StaleAfterDays, DefaultLowStock, UpdatedBy, UpdatedAt)
            VALUES (@ParishId, ISNULL(@IsEnabled, 0), @StoreName, @About, @Location, @MapLink, @ContactPhone, @ContactEmail, @HoursNote, @NoticeText, @NoticeFrom, @NoticeTo, ISNULL(@ShowPrices, 0),
                    @Currency, ISNULL(@ShowQuantity, 1), ISNULL(@StaleAfterDays, 30), @DefaultLowStock, @UserId, SYSUTCDATETIME());

        DELETE FROM Parish.StoreHour WHERE ParishId = @ParishId AND DayOfWeek NOT IN (SELECT DayOfWeek FROM @Hours);

        UPDATE h SET IsOpen = x.IsOpen, OpenTime = CASE WHEN x.IsOpen = 1 THEN x.OpenTime END, CloseTime = CASE WHEN x.IsOpen = 1 THEN x.CloseTime END
        FROM Parish.StoreHour AS h
        INNER JOIN @Hours AS x ON x.DayOfWeek = h.DayOfWeek
        WHERE h.ParishId = @ParishId;

        INSERT INTO Parish.StoreHour (ParishId, DayOfWeek, IsOpen, OpenTime, CloseTime)
        SELECT @ParishId, x.DayOfWeek, x.IsOpen, CASE WHEN x.IsOpen = 1 THEN x.OpenTime END, CASE WHEN x.IsOpen = 1 THEN x.CloseTime END
        FROM @Hours AS x
        WHERE NOT EXISTS (SELECT 1 FROM Parish.StoreHour AS h WHERE h.ParishId = @ParishId AND h.DayOfWeek = x.DayOfWeek);

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO
