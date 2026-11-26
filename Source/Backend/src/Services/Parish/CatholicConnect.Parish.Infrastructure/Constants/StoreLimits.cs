namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits and the coded values of the Virtual Store (Parish.StoreCategory, StoreItem, StoreItemImage, StoreSetting, StoreHour and StoreItemLog, script 485):
    /// the field lengths (the column sizes), the quantity and price ranges, the publish statuses and operations, the availability values, the photo rules (JPEG or PNG
    /// of at most 2 MB, five per item, the signatures and extensions are those of the banner images, ParishSettingLimits) and the sort keys. The validator is
    /// authoritative and the frontend mirrors these values.
    /// </summary>
    public static class StoreLimits
    {
        /// <summary>The longest category name (nvarchar(100)).</summary>
        public const int CategoryNameMaxLength = 100;

        /// <summary>The longest category description (nvarchar(500)).</summary>
        public const int CategoryDescriptionMaxLength = 500;

        /// <summary>The highest display order of a category (the column check is 1 to 999).</summary>
        public const short DisplayOrderMax = 999;

        /// <summary>The longest item name (nvarchar(150)).</summary>
        public const int ItemNameMaxLength = 150;

        /// <summary>The longest item code (nvarchar(30)).</summary>
        public const int ItemCodeMaxLength = 30;

        /// <summary>The longest short description (nvarchar(250)).</summary>
        public const int ShortDescriptionMaxLength = 250;

        /// <summary>The longest full description (nvarchar(2000)).</summary>
        public const int FullDescriptionMaxLength = 2000;

        /// <summary>The highest quantity of an item (the column check is 0 to 99,999).</summary>
        public const int QuantityMax = 99999;

        /// <summary>The highest low stock level (one below the highest quantity).</summary>
        public const int LowStockLevelMax = 99998;

        /// <summary>The highest price (decimal(9, 2)).</summary>
        public const decimal PriceMax = 999999.99m;

        /// <summary>The longest price note (nvarchar(50)).</summary>
        public const int PriceNoteMaxLength = 50;

        /// <summary>The longest note for the office (nvarchar(1000)).</summary>
        public const int NotesForOfficeMaxLength = 1000;

        /// <summary>The longest reason of a quantity change (nvarchar(100)).</summary>
        public const int ReasonMaxLength = 100;

        /// <summary>The first unit (Piece); the units are 1 Piece, 2 Pair, 3 Box, 4 Set, 5 Copy.</summary>
        public const byte UnitMin = 1;

        /// <summary>The last unit (Copy).</summary>
        public const byte UnitMax = 5;

        /// <summary>The publish status of an item that is not ready: Draft.</summary>
        public const byte PublishStatusDraft = 1;

        /// <summary>The publish status of an item members see: Published.</summary>
        public const byte PublishStatusPublished = 2;

        /// <summary>The publish status of an item taken down: Unpublished.</summary>
        public const byte PublishStatusUnpublished = 3;

        /// <summary>The publish status of a retired item: Archived.</summary>
        public const byte PublishStatusArchived = 4;

        /// <summary>The availability of an item the store has: Available.</summary>
        public const byte AvailabilityAvailable = 1;

        /// <summary>The availability of an item at or below its low stock level: Low Stock.</summary>
        public const byte AvailabilityLowStock = 2;

        /// <summary>The availability of an item with no quantity: Out Of Stock.</summary>
        public const byte AvailabilityOutOfStock = 3;

        /// <summary>The status operation Publish.</summary>
        public const byte OperationPublish = 1;

        /// <summary>The status operation Unpublish.</summary>
        public const byte OperationUnpublish = 2;

        /// <summary>The status operation Archive.</summary>
        public const byte OperationArchive = 3;

        /// <summary>The status operation Restore.</summary>
        public const byte OperationRestore = 4;

        /// <summary>The status operation Feature.</summary>
        public const byte OperationFeature = 5;

        /// <summary>The status operation Unfeature.</summary>
        public const byte OperationUnfeature = 6;

        /// <summary>The most items one status change or quantity grid save carries.</summary>
        public const int BulkMax = 200;

        /// <summary>The most photos of one item (the procedure refuses the next one with -3).</summary>
        public const int MaxImages = 5;

        /// <summary>The largest photo accepted, in bytes (2 MB; it fits the int column SizeBytes).</summary>
        public const int MaxImageBytes = 2_097_152;

        /// <summary>The longest original file name stored with a photo (nvarchar(255)).</summary>
        public const int OriginalFileNameMaxLength = 255;

        /// <summary>The longest stored file name of a photo (nvarchar(100)); a GUID plus the extension.</summary>
        public const int StoredFileNameMaxLength = 100;

        /// <summary>The longest store name (nvarchar(100)).</summary>
        public const int StoreNameMaxLength = 100;

        /// <summary>The longest about text (nvarchar(1000)).</summary>
        public const int AboutMaxLength = 1000;

        /// <summary>The longest location (nvarchar(250)).</summary>
        public const int LocationMaxLength = 250;

        /// <summary>The longest map link (nvarchar(250)).</summary>
        public const int MapLinkMaxLength = 250;

        /// <summary>The longest contact phone (nvarchar(30)).</summary>
        public const int ContactPhoneMaxLength = 30;

        /// <summary>The longest contact e-mail address (nvarchar(150)).</summary>
        public const int ContactEmailMaxLength = 150;

        /// <summary>The longest hours note (nvarchar(250)).</summary>
        public const int HoursNoteMaxLength = 250;

        /// <summary>The longest temporary notice (nvarchar(250)).</summary>
        public const int NoticeTextMaxLength = 250;

        /// <summary>The length of a currency code (nchar(3), for example USD).</summary>
        public const int CurrencyLength = 3;

        /// <summary>The fewest days after which an item counts as not updated.</summary>
        public const short StaleAfterDaysMin = 1;

        /// <summary>The most days after which an item counts as not updated.</summary>
        public const short StaleAfterDaysMax = 365;

        /// <summary>The first weekday of the opening hours (Monday).</summary>
        public const byte DayOfWeekMin = 1;

        /// <summary>The last weekday of the opening hours (Sunday); the hours of a save hold each day once.</summary>
        public const byte DayOfWeekMax = 7;

        /// <summary>The sort key of the name (the default of the category and item lists).</summary>
        public const string SortByName = "name";

        /// <summary>The sort key of the display order of a category.</summary>
        public const string SortByOrder = "order";

        /// <summary>The sort key of the item code.</summary>
        public const string SortByCode = "code";

        /// <summary>The sort key of the category name of an item.</summary>
        public const string SortByCategory = "category";

        /// <summary>The sort key of the quantity.</summary>
        public const string SortByQuantity = "quantity";

        /// <summary>The sort key of the publish status.</summary>
        public const string SortByStatus = "status";

        /// <summary>The sort key of the last update of the quantity.</summary>
        public const string SortByUpdated = "updated";

        /// <summary>The sort key of the featured items first (the default of the member catalogue).</summary>
        public const string SortByFeatured = "featured";

        /// <summary>The sort key of the recently updated items.</summary>
        public const string SortByRecent = "recent";

        /// <summary>The sort key of the newest items (the latest created first) of the member catalogue.</summary>
        public const string SortByNewest = "newest";

        /// <summary>The sort key of the price.</summary>
        public const string SortByPrice = "price";
    }
}
