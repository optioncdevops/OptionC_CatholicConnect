-- The Virtual Store of the Parish portal (Doc/Backend/VirtualStore.md): an information-only catalogue of the religious items a parish has and the quantity
-- available. No cart, order or payment. Menu: Parish.ModuleFeature 117 "Virtual Store" (/virtual-store, Administration section) and 118 "Store Settings" (a tab of the
-- same page, granted on User Rights, not drawn in the sidebar because its parent has a route).
--
-- Tables (schema Parish, database optionccom_parish)
--   Parish.StoreUnit          Piece, Pair, Box, Set, Copy (1 to 5).
--   Parish.StoreCategory      a category of the parish: Name (unique among the live rows of the parish), Description, DisplayOrder, IsInUse (No hides the category AND its
--                             items from the members); soft delete, audit.
--   Parish.StoreItem          an item: Category, Name (unique in category and parish), Code (unique in the parish when given), short and full description, Quantity (0 to
--                             99,999), Unit, LowStockLevel, optional Price and PriceNote, IsFeatured, NewUntil, NotesForOffice (staff only), PublishStatus (1 Draft,
--                             2 Published, 3 Unpublished, 4 Archived), WasPublished (a Draft that was never published may be deleted), QuantityUpdatedAt ("Last Updated"),
--                             RowVer (optimistic concurrency); soft delete, audit. Availability is never stored: 3 Out Of Stock at 0, 2 Low Stock at or below the low
--                             stock level, otherwise 1 Available.
--   Parish.StoreItemImage     up to 5 JPEG or PNG photos of an item (client file name, server file name, size), one Main.
--   Parish.StoreSetting       one row per parish: IsEnabled (default No), name, about, location, map link, contact, hours note, temporary notice and its days, Show Prices,
--                             Currency, Show Quantity, Stale After (Days).
--   Parish.StoreHour          the opening hours of each weekday (1 Monday to 7 Sunday).
--   Parish.StoreItemLog       the history of an item: created, quantity and publish status changes with who, when and why.
--   Table types: Parish.StoreIdType (ids of a bulk change), Parish.StoreQuantityType (the quantity grid), Parish.StoreHourType (the hours of a save).
--
-- Procedures, @ActionId in ascending order with no gaps; @ParishId and @UserId are the token's. Every Result is: a positive id after an add, 1 done, 0 not found, or
-- -3 five photos already, -4 the category is not a live category in use of the parish (or the unit is unknown for a setting), -6 unknown unit, -8 the item was changed by
-- someone else, -9 only a Draft that was never published can be deleted, -11 quantity out of range, -12 the item is in the wrong state for the action, -98 the code
-- exists in the parish, -99 the name exists.
--   Parish.usp_StoreCategory_Manage   1 insert (DefaultNumber.One), 2 update (Two), 3 delete (Three; -9 never used here, -4 the category still has items, archived ones
--                                     included), 4 get by id (Four), 5 list (Five: page then count; sort name (default) / order; search: name prefix), 6 options (Six: the
--                                     categories in use)
--   Parish.usp_StoreItem_Manage       1 insert, 2 update (checks RowVer), 3 delete, 4 get by id (item, images), 5 list (staff: page then count; filters category,
--                                     availability, publish status (default: all but Archived), featured, stale; sort name / code / category / quantity / status /
--                                     updated), 6 options (categories in use, units, publish statuses, availabilities), 7 status (Operation 1 Publish, 2 Unpublish,
--                                     3 Archive, 4 Restore, 5 Feature, 6 Unfeature over a list of ids: Result = the items changed), 8 quantity (set or adjust, with
--                                     a reason), 9 quantity grid (many items, Result = the items changed), 10 add image, 11 remove image (Result and StoredFileName),
--                                     12 set the main image, 13 image file of an item (any status), 14 history (the last 20 changes)
--   Parish.usp_StoreCatalog_Manage    the member side: 1 banner (the store, the notice when in its days, the hours), 2 list of the published items (page then count;
--                                     search, category, availability; sort featured (default) / name / recent / price), 3 item with its images, 4 highlights (featured
--                                     and new items), 5 options (categories in use with the published count), 6 image file of a published item. Nothing is returned
--                                     while the store is not enabled; the quantity and the price are returned only as the store setting allows.
--   Parish.usp_StoreSetting_Manage    1 get (the store with the defaults of the parish, and the seven hours), 2 save (one row and the hours in one transaction)
-- Depends on: 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 054_Parish_ModuleFeature.sql, 057_Parish_UserRight.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_StoreCategory_Name, IX_StoreItem_Category, UX_StoreItem_Name, UX_StoreItem_Code, IX_StoreItem_List, IX_StoreItemImage_ItemId, UX_StoreItemImage_StoredFileName,
--          UX_StoreItemImage_Main, IX_StoreItemLog_Item.
-- Search: the staff and member lists match the text inside the name and the short description (the owner's v2 asks for the description; a parish store holds a few
-- hundred items, so the leading wildcard is read from the parish's own rows only, IX_StoreItem_List); the code is a prefix match.
-- Plan check: NOT RUN in this change (no database access); run Source/Tests/Database/Parish/virtual-store/db-plan-485.sql on 100,000 rows before the phase closes.

IF OBJECT_ID(N'Parish.StoreUnit', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreUnit
    (
        Id   tinyint      NOT NULL,
        Name nvarchar(20) NOT NULL,
        CONSTRAINT PK_StoreUnit PRIMARY KEY CLUSTERED (Id)
    );
END
GO

INSERT INTO Parish.StoreUnit (Id, Name)
SELECT v.Id, v.Name
FROM (VALUES (1, N'Piece'), (2, N'Pair'), (3, N'Box'), (4, N'Set'), (5, N'Copy')) AS v (Id, Name)
WHERE NOT EXISTS (SELECT 1 FROM Parish.StoreUnit AS u WHERE u.Id = v.Id);
GO

IF OBJECT_ID(N'Parish.StoreCategory', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreCategory
    (
        Id           int            IDENTITY (1, 1) NOT NULL,
        ParishId     int            NOT NULL,
        Name         nvarchar(100)  NOT NULL,
        Description  nvarchar(500)  NULL,
        DisplayOrder smallint       NULL,
        IsInUse      bit            NOT NULL CONSTRAINT DF_StoreCategory_IsInUse DEFAULT (1),
        IsDeleted    bit            NOT NULL CONSTRAINT DF_StoreCategory_IsDeleted DEFAULT (0),
        CreatedBy    int            NULL,
        CreatedAt    datetime2(3)   NOT NULL CONSTRAINT DF_StoreCategory_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int            NULL,
        UpdatedAt    datetime2(3)   NULL,
        CONSTRAINT PK_StoreCategory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreCategory_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_StoreCategory_DisplayOrder CHECK (DisplayOrder IS NULL OR DisplayOrder BETWEEN 1 AND 999)
    );
    CREATE UNIQUE INDEX UX_StoreCategory_Name ON Parish.StoreCategory (ParishId, Name) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.StoreItem', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreItem
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        ParishId          int            NOT NULL,
        CategoryId        int            NOT NULL,
        Name              nvarchar(150)  NOT NULL,
        Code              nvarchar(30)   NULL,
        ShortDescription  nvarchar(250)  NULL,
        FullDescription   nvarchar(2000) NULL,
        Quantity          int            NOT NULL,
        UnitId            tinyint        NULL,
        LowStockLevel     int            NULL,
        Price             decimal(9, 2)  NULL,
        PriceNote         nvarchar(50)   NULL,
        IsFeatured        bit            NOT NULL CONSTRAINT DF_StoreItem_IsFeatured DEFAULT (0),
        NewUntil          date           NULL,
        NotesForOffice    nvarchar(1000) NULL,
        PublishStatus     tinyint        NOT NULL CONSTRAINT DF_StoreItem_PublishStatus DEFAULT (1),
        WasPublished      bit            NOT NULL CONSTRAINT DF_StoreItem_WasPublished DEFAULT (0),
        QuantityUpdatedAt datetime2(3)   NOT NULL CONSTRAINT DF_StoreItem_QuantityUpdatedAt DEFAULT (SYSUTCDATETIME()),
        RowVer            rowversion     NOT NULL,
        IsDeleted         bit            NOT NULL CONSTRAINT DF_StoreItem_IsDeleted DEFAULT (0),
        CreatedBy         int            NULL,
        CreatedAt         datetime2(3)   NOT NULL CONSTRAINT DF_StoreItem_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int            NULL,
        UpdatedAt         datetime2(3)   NULL,
        CONSTRAINT PK_StoreItem PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreItem_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_StoreItem_StoreCategory FOREIGN KEY (CategoryId) REFERENCES Parish.StoreCategory (Id),
        CONSTRAINT FK_StoreItem_StoreUnit FOREIGN KEY (UnitId) REFERENCES Parish.StoreUnit (Id),
        CONSTRAINT CK_StoreItem_Quantity CHECK (Quantity BETWEEN 0 AND 99999),
        CONSTRAINT CK_StoreItem_LowStockLevel CHECK (LowStockLevel IS NULL OR LowStockLevel BETWEEN 0 AND 99998),
        CONSTRAINT CK_StoreItem_Price CHECK (Price IS NULL OR Price BETWEEN 0 AND 999999.99),
        CONSTRAINT CK_StoreItem_PublishStatus CHECK (PublishStatus BETWEEN 1 AND 4)
    );
    CREATE INDEX IX_StoreItem_Category ON Parish.StoreItem (CategoryId);
    CREATE UNIQUE INDEX UX_StoreItem_Name ON Parish.StoreItem (ParishId, CategoryId, Name) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_StoreItem_Code ON Parish.StoreItem (ParishId, Code) WHERE Code IS NOT NULL AND IsDeleted = 0;
    CREATE INDEX IX_StoreItem_List ON Parish.StoreItem (ParishId, PublishStatus, Name, Id)
        INCLUDE (CategoryId, Code, ShortDescription, Quantity, UnitId, LowStockLevel, Price, IsFeatured, NewUntil, QuantityUpdatedAt)
        WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.StoreItemImage', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreItemImage
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        ItemId           int           NOT NULL,
        OriginalFileName nvarchar(255) NOT NULL,
        StoredFileName   nvarchar(100) NOT NULL,
        SizeBytes        int           NOT NULL,
        IsMain           bit           NOT NULL CONSTRAINT DF_StoreItemImage_IsMain DEFAULT (0),
        SortOrder        smallint      NOT NULL CONSTRAINT DF_StoreItemImage_SortOrder DEFAULT (1),
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_StoreItemImage_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_StoreItemImage PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreItemImage_StoreItem FOREIGN KEY (ItemId) REFERENCES Parish.StoreItem (Id)
    );
    CREATE UNIQUE INDEX UX_StoreItemImage_StoredFileName ON Parish.StoreItemImage (StoredFileName);
    CREATE UNIQUE INDEX UX_StoreItemImage_Main ON Parish.StoreItemImage (ItemId) WHERE IsMain = 1;
    CREATE INDEX IX_StoreItemImage_ItemId ON Parish.StoreItemImage (ItemId, SortOrder, Id) INCLUDE (OriginalFileName, SizeBytes, IsMain);
END
GO

IF OBJECT_ID(N'Parish.StoreSetting', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreSetting
    (
        ParishId       int            NOT NULL,
        IsEnabled      bit            NOT NULL CONSTRAINT DF_StoreSetting_IsEnabled DEFAULT (0),
        StoreName      nvarchar(100)  NOT NULL CONSTRAINT DF_StoreSetting_StoreName DEFAULT (N'Parish Store'),
        About          nvarchar(1000) NULL,
        Location       nvarchar(250)  NULL,
        MapLink        nvarchar(250)  NULL,
        ContactPhone   nvarchar(30)   NULL,
        ContactEmail   nvarchar(150)  NULL,
        HoursNote      nvarchar(250)  NULL,
        NoticeText     nvarchar(250)  NULL,
        NoticeFrom     date           NULL,
        NoticeTo       date           NULL,
        ShowPrices     bit            NOT NULL CONSTRAINT DF_StoreSetting_ShowPrices DEFAULT (0),
        Currency       nchar(3)       NULL,
        ShowQuantity   bit            NOT NULL CONSTRAINT DF_StoreSetting_ShowQuantity DEFAULT (1),
        StaleAfterDays smallint       NOT NULL CONSTRAINT DF_StoreSetting_StaleAfterDays DEFAULT (30),
        UpdatedBy      int            NULL,
        UpdatedAt      datetime2(3)   NULL,
        CONSTRAINT PK_StoreSetting PRIMARY KEY CLUSTERED (ParishId),
        CONSTRAINT FK_StoreSetting_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_StoreSetting_StaleAfterDays CHECK (StaleAfterDays BETWEEN 1 AND 365),
        CONSTRAINT CK_StoreSetting_Notice CHECK (NoticeFrom IS NULL OR NoticeTo IS NULL OR NoticeTo >= NoticeFrom)
    );
END
GO

IF OBJECT_ID(N'Parish.StoreHour', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreHour
    (
        ParishId  int     NOT NULL,
        DayOfWeek tinyint NOT NULL,
        IsOpen    bit     NOT NULL,
        OpenTime  time(0) NULL,
        CloseTime time(0) NULL,
        CONSTRAINT PK_StoreHour PRIMARY KEY CLUSTERED (ParishId, DayOfWeek),
        CONSTRAINT FK_StoreHour_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_StoreHour_DayOfWeek CHECK (DayOfWeek BETWEEN 1 AND 7),
        CONSTRAINT CK_StoreHour_Times CHECK (IsOpen = 0 OR (OpenTime IS NOT NULL AND CloseTime IS NOT NULL AND CloseTime > OpenTime))
    );
END
GO

IF OBJECT_ID(N'Parish.StoreItemLog', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StoreItemLog
    (
        Id        bigint        IDENTITY (1, 1) NOT NULL,
        ParishId  int           NOT NULL,
        ItemId    int           NOT NULL,
        Field     nvarchar(30)  NOT NULL,
        OldValue  nvarchar(100) NULL,
        NewValue  nvarchar(100) NULL,
        Reason    nvarchar(100) NULL,
        ChangedBy int           NULL,
        ChangedAt datetime2(3)  NOT NULL CONSTRAINT DF_StoreItemLog_ChangedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_StoreItemLog PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StoreItemLog_StoreItem FOREIGN KEY (ItemId) REFERENCES Parish.StoreItem (Id)
    );
    CREATE INDEX IX_StoreItemLog_Item ON Parish.StoreItemLog (ItemId, Id DESC) INCLUDE (ParishId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt);
END
GO

IF TYPE_ID(N'Parish.StoreIdType') IS NULL
BEGIN
    CREATE TYPE Parish.StoreIdType AS TABLE (Id int NOT NULL PRIMARY KEY);
END
GO

IF TYPE_ID(N'Parish.StoreQuantityType') IS NULL
BEGIN
    CREATE TYPE Parish.StoreQuantityType AS TABLE (ItemId int NOT NULL PRIMARY KEY, Quantity int NOT NULL);
END
GO

IF TYPE_ID(N'Parish.StoreHourType') IS NULL
BEGIN
    CREATE TYPE Parish.StoreHourType AS TABLE (DayOfWeek tinyint NOT NULL PRIMARY KEY, IsOpen bit NOT NULL, OpenTime time(0) NULL, CloseTime time(0) NULL);
END
GO

-- Parish.usp_StoreCategory_Manage: the categories of the store of the signed-in parish.
-- @ActionId, in ascending order with no gaps: 1 = insert (DefaultNumber.One), 2 = update (Two), 3 = delete (Three), 4 = get by id (Four), 5 = list (Five),
--                                             6 = options (Six)
CREATE OR ALTER PROCEDURE Parish.usp_StoreCategory_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @Description    nvarchar(500) = NULL,
    @DisplayOrder   smallint      = NULL,
    @IsInUse        bit           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The name without the spaces around it and with one space between words.
    SET @Name = REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Name)), N' ', NCHAR(1) + NCHAR(2)), NCHAR(2) + NCHAR(1), N''), NCHAR(1) + NCHAR(2), N' ');
    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        IF EXISTS (SELECT 1 FROM Parish.StoreCategory WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        BEGIN TRY
            INSERT INTO Parish.StoreCategory (ParishId, Name, Description, DisplayOrder, IsInUse, CreatedBy)
            VALUES (@ParishId, @Name, @Description, @DisplayOrder, ISNULL(@IsInUse, 1), @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreCategory_Name%'
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.StoreCategory WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        IF EXISTS (SELECT 1 FROM Parish.StoreCategory WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        BEGIN TRY
            -- UpdatedBy and UpdatedAt change only when a value really changes.
            UPDATE Parish.StoreCategory
            SET Name = @Name, Description = @Description, DisplayOrder = @DisplayOrder, IsInUse = ISNULL(@IsInUse, IsInUse), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0
              AND EXISTS (SELECT @Name, @Description, @DisplayOrder, ISNULL(@IsInUse, IsInUse)
                          EXCEPT
                          SELECT Name, Description, DisplayOrder, IsInUse);
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreCategory_Name%'
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.StoreCategory WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        -- A category with any item, an archived one too, is kept: set In Use to No instead.
        IF EXISTS (SELECT 1 FROM Parish.StoreItem WHERE CategoryId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END;

        UPDATE Parish.StoreCategory SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT c.Id, c.Name, c.Description, c.DisplayOrder, c.IsInUse, ISNULL(n.PublishedItems, 0) AS PublishedItems, ISNULL(n.TotalItems, 0) AS TotalItems
        FROM Parish.StoreCategory AS c
        OUTER APPLY (SELECT COUNT(1) AS TotalItems, SUM(CASE WHEN i.PublishStatus = 2 THEN 1 ELSE 0 END) AS PublishedItems
                     FROM Parish.StoreItem AS i WHERE i.CategoryId = c.Id AND i.IsDeleted = 0) AS n
        WHERE c.Id = @Id AND c.ParishId = @ParishId AND c.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count (the categories of a parish are a few dozen rows)
    BEGIN
        SELECT c.Id, c.Name, c.Description, c.DisplayOrder, c.IsInUse, ISNULL(n.PublishedItems, 0) AS PublishedItems, ISNULL(n.TotalItems, 0) AS TotalItems
        FROM Parish.StoreCategory AS c
        OUTER APPLY (SELECT COUNT(1) AS TotalItems, SUM(CASE WHEN i.PublishStatus = 2 THEN 1 ELSE 0 END) AS PublishedItems
                     FROM Parish.StoreItem AS i WHERE i.CategoryId = c.Id AND i.IsDeleted = 0) AS n
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'order' AND @SortDescending = 1 THEN c.DisplayOrder END DESC,
                 CASE WHEN @SortBy = N'order' AND @SortDescending = 0 THEN c.DisplayOrder END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN c.Name END DESC,
                 CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 0 THEN c.Name END ASC,
                 c.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreCategory AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options: the categories in use (a short list, unpaged)
    BEGIN
        SELECT c.Id, c.Name
        FROM Parish.StoreCategory AS c
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0 AND c.IsInUse = 1
        ORDER BY CASE WHEN c.DisplayOrder IS NULL THEN 1 ELSE 0 END, c.DisplayOrder, c.Name, c.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- Parish.usp_StoreItem_Manage: the items of the store of the signed-in parish (the staff side).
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
            VALUES (@ParishId, @CategoryId, @Name, @Code, @ShortDescription, @FullDescription, @Quantity, @UnitId, @LowStockLevel, @Price, @PriceNote, ISNULL(@IsFeatured, 0), @NewUntil,
                    @NotesForOffice, @PublishStatus, CASE WHEN @PublishStatus = 2 THEN 1 ELSE 0 END, @Now, @UserId);

            DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
            VALUES (@ParishId, @NewId, N'Created', NULL, CASE WHEN @PublishStatus = 2 THEN N'Published' ELSE N'Draft' END, NULL, @UserId, @Now);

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
        DECLARE @OldQuantity int, @OldStatus tinyint, @OldVersion bigint;
        SELECT @OldQuantity = Quantity, @OldStatus = PublishStatus, @OldVersion = CONVERT(bigint, RowVer)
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

        IF @Quantity IS NULL OR @Quantity < 0 OR @Quantity > 99999
        BEGIN
            SELECT -11 AS Result;
            RETURN;
        END;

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
            SET CategoryId = @CategoryId, Name = @Name, Code = @Code, ShortDescription = @ShortDescription, FullDescription = @FullDescription, Quantity = @Quantity, UnitId = @UnitId,
                LowStockLevel = @LowStockLevel, Price = @Price, PriceNote = @PriceNote, IsFeatured = ISNULL(@IsFeatured, IsFeatured), NewUntil = @NewUntil, NotesForOffice = @NotesForOffice,
                QuantityUpdatedAt = CASE WHEN @Quantity <> Quantity THEN @Now ELSE QuantityUpdatedAt END, UpdatedBy = @UserId, UpdatedAt = @Now
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0 AND CONVERT(bigint, RowVer) = @OldVersion
              AND EXISTS (SELECT @CategoryId, @Name, @Code, @ShortDescription, @FullDescription, @Quantity, @UnitId, @LowStockLevel, @Price, @PriceNote, ISNULL(@IsFeatured, IsFeatured), @NewUntil, @NotesForOffice
                          EXCEPT
                          SELECT CategoryId, Name, Code, ShortDescription, FullDescription, Quantity, UnitId, LowStockLevel, Price, PriceNote, IsFeatured, NewUntil, NotesForOffice);

            IF @@ROWCOUNT > 0 AND @OldQuantity <> @Quantity
                INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
                VALUES (@ParishId, @Id, N'Quantity', CAST(@OldQuantity AS nvarchar(20)), CAST(@Quantity AS nvarchar(20)), N'Item Form', @UserId, @Now);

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
               CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN i.LowStockLevel IS NOT NULL AND i.Quantity <= i.LowStockLevel THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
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
               CAST(CASE WHEN i.Quantity = 0 THEN 3 WHEN i.LowStockLevel IS NOT NULL AND i.Quantity <= i.LowStockLevel THEN 2 ELSE 1 END AS tinyint) AS AvailabilityId,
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
               OR (@AvailabilityId = 2 AND i.Quantity > 0 AND i.LowStockLevel IS NOT NULL AND i.Quantity <= i.LowStockLevel)
               OR (@AvailabilityId = 1 AND i.Quantity > 0 AND (i.LowStockLevel IS NULL OR i.Quantity > i.LowStockLevel)))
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
               OR (@AvailabilityId = 2 AND i.Quantity > 0 AND i.LowStockLevel IS NOT NULL AND i.Quantity <= i.LowStockLevel)
               OR (@AvailabilityId = 1 AND i.Quantity > 0 AND (i.LowStockLevel IS NULL OR i.Quantity > i.LowStockLevel)))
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
        DECLARE @CurrentQuantity int, @CurrentStatus tinyint;
        SELECT @CurrentQuantity = Quantity, @CurrentStatus = PublishStatus FROM Parish.StoreItem WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        IF @CurrentStatus IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        IF @CurrentStatus = 4
        BEGIN
            SELECT -12 AS Result;
            RETURN;
        END;

        DECLARE @NewQuantity bigint = CASE WHEN @IsAdjustment = 1 THEN CAST(@CurrentQuantity AS bigint) + ISNULL(@Quantity, 0) ELSE @Quantity END;
        IF @Quantity IS NULL OR @NewQuantity < 0 OR @NewQuantity > 99999
        BEGIN
            SELECT -11 AS Result;
            RETURN;
        END;

        IF @NewQuantity <> @CurrentQuantity
        BEGIN
            BEGIN TRANSACTION;

            UPDATE Parish.StoreItem SET Quantity = CAST(@NewQuantity AS int), QuantityUpdatedAt = @Now, UpdatedBy = @UserId, UpdatedAt = @Now WHERE Id = @Id AND ParishId = @ParishId;

            INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
            VALUES (@ParishId, @Id, N'Quantity', CAST(@CurrentQuantity AS nvarchar(20)), CAST(@NewQuantity AS nvarchar(20)), @Reason, @UserId, @Now);

            COMMIT TRANSACTION;
        END;

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9   -- quantity grid: many items, one transaction; Result = the items changed
    BEGIN
        IF EXISTS (SELECT 1 FROM @Quantities WHERE Quantity < 0 OR Quantity > 99999)
        BEGIN
            SELECT -11 AS Result;
            RETURN;
        END;

        DECLARE @GridChanged TABLE (ItemId int NOT NULL PRIMARY KEY, OldQuantity int NOT NULL, NewQuantity int NOT NULL);

        BEGIN TRANSACTION;

        UPDATE i
        SET Quantity = q.Quantity, QuantityUpdatedAt = @Now, UpdatedBy = @UserId, UpdatedAt = @Now
        OUTPUT inserted.Id, deleted.Quantity, inserted.Quantity INTO @GridChanged (ItemId, OldQuantity, NewQuantity)
        FROM Parish.StoreItem AS i
        INNER JOIN @Quantities AS q ON q.ItemId = i.Id
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.PublishStatus <> 4 AND i.Quantity <> q.Quantity;

        INSERT INTO Parish.StoreItemLog (ParishId, ItemId, Field, OldValue, NewValue, Reason, ChangedBy, ChangedAt)
        SELECT @ParishId, g.ItemId, N'Quantity', CAST(g.OldQuantity AS nvarchar(20)), CAST(g.NewQuantity AS nvarchar(20)), ISNULL(@Reason, N'Quantity Grid'), @UserId, @Now
        FROM @GridChanged AS g;

        COMMIT TRANSACTION;

        SELECT COUNT(1) AS Result FROM @GridChanged;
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

-- Parish.usp_StoreCatalog_Manage: the store as the members see it (every role with a right on the feature). Nothing is returned while the store is not enabled.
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
        SELECT i.Id, i.Name, i.ShortDescription, c.Name AS CategoryName, CASE WHEN @ShowQuantity = 1 THEN i.Quantity END AS Quantity, u.Name AS UnitName,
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
        ORDER BY CASE WHEN ISNULL(@SortBy, N'featured') = N'featured' THEN i.IsFeatured END DESC,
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
        SELECT i.Id, i.Name, i.ShortDescription, i.FullDescription, c.Name AS CategoryName, CASE WHEN @ShowQuantity = 1 THEN i.Quantity END AS Quantity, u.Name AS UnitName,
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
        SELECT TOP (12) i.Id, i.Name, i.ShortDescription, c.Name AS CategoryName, CASE WHEN @ShowQuantity = 1 THEN i.Quantity END AS Quantity, u.Name AS UnitName,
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

        SELECT TOP (12) i.Id, i.Name, i.ShortDescription, c.Name AS CategoryName, CASE WHEN @ShowQuantity = 1 THEN i.Quantity END AS Quantity, u.Name AS UnitName,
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

-- Parish.usp_StoreSetting_Manage: the store settings of the signed-in parish (Admin).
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
               ISNULL(s.StaleAfterDays, 30) AS StaleAfterDays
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
            ShowQuantity = ISNULL(@ShowQuantity, 1), StaleAfterDays = ISNULL(@StaleAfterDays, 30), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE ParishId = @ParishId;

        IF @@ROWCOUNT = 0
            INSERT INTO Parish.StoreSetting (ParishId, IsEnabled, StoreName, About, Location, MapLink, ContactPhone, ContactEmail, HoursNote, NoticeText, NoticeFrom, NoticeTo, ShowPrices, Currency,
                                             ShowQuantity, StaleAfterDays, UpdatedBy, UpdatedAt)
            VALUES (@ParishId, ISNULL(@IsEnabled, 0), @StoreName, @About, @Location, @MapLink, @ContactPhone, @ContactEmail, @HoursNote, @NoticeText, @NoticeFrom, @NoticeTo, ISNULL(@ShowPrices, 0),
                    @Currency, ISNULL(@ShowQuantity, 1), ISNULL(@StaleAfterDays, 30), @UserId, SYSUTCDATETIME());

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

-- The menu rows and the default rights. 117 Virtual Store is a top item of the Administration section (header 2), right after 65 General Settings (the menu orders by
-- SortOrder, then Id, so the same SortOrder 48 puts it after 65 and before 17 Communication). 118 Store Settings is a child row with a route marker: its parent has a route, so
-- the sidebar does not draw it, and the User Rights page lists it under Virtual Store so the Admin can grant it. Ids 117 and 118 were free on 2026-11-25 (116 is the last one used).
BEGIN TRANSACTION;

MERGE Parish.ModuleFeature AS target
USING (VALUES (117, NULL, N'Virtual Store',  1, N'/virtual-store',          N'Store', 48, 1),
              (118, 117,  N'Store Settings', 2, N'/virtual-store/settings', NULL,    49, 1)) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 117 AND Title = N'Virtual Store' AND RoutePath = N'/virtual-store')
    THROW 50004, 'Parish.ModuleFeature 117 is used by another row: choose the next free id for Virtual Store.', 1;

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 118 AND Title = N'Store Settings' AND RoutePath = N'/virtual-store/settings')
    THROW 50005, 'Parish.ModuleFeature 118 is used by another row: choose the next free id for Store Settings.', 1;

-- Default rights (ParishId NULL, every parish): 1 Read/Write, 2 Read Only. Admin 1, Pastor 6 and Staff 7 manage the store; the Associate Pastor 11, the Assistant Pastor 12 and the
-- Member 10 read it; only the Admin has Store Settings. A parish changes any of them on its User Rights page.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, d.FeatureId, d.AccessRight
FROM (VALUES (1, 117, 1), (6, 117, 1), (7, 117, 1), (11, 117, 2), (12, 117, 2), (10, 117, 2), (1, 118, 1)) AS d (RoleId, FeatureId, AccessRight)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = d.FeatureId);

COMMIT TRANSACTION;
GO
