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

        /// <summary>The longest unit name (nvarchar(30) of Parish.StoreUnit); the system units are 1 Piece, 2 Pair, 3 Box, 4 Set, 5 Copy and a parish adds its own.</summary>
        public const int UnitNameMaxLength = 30;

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

        /// <summary>The sort key of the number of items that use a unit.</summary>
        public const string SortByItems = "items";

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

        /// <summary>The longest reason of a stock movement (Parish.StoreStockMovement.Reason is nvarchar(250)).</summary>
        public const int StockReasonMaxLength = 250;

        /// <summary>The longest reference of a stock movement (nvarchar(100)): a purchase order, a donor, an event.</summary>
        public const int StockReferenceMaxLength = 100;

        /// <summary>The longest note of a stock movement (nvarchar(500)).</summary>
        public const int StockNotesMaxLength = 500;

        /// <summary>The longest idempotency key of a stock submission (nvarchar(64)): the client sends one new key for each submission.</summary>
        public const int IdempotencyKeyMaxLength = 64;

        /// <summary>The longest submission key of a bulk adjustment: the procedure stores the key with a colon and the item id (up to 10 digits) in a column of 64 characters.</summary>
        public const int BulkIdempotencyKeyMaxLength = 53;

        /// <summary>The most rows of a bulk adjustment.</summary>
        public const int AdjustmentRowsMax = 200;

        /// <summary>The movement type of the opening stock of an item (the quantity of the Add Item form).</summary>
        public const byte MovementOpening = 1;

        /// <summary>The movement type of a Stock In.</summary>
        public const byte MovementStockIn = 2;

        /// <summary>The movement type of a Stock Out.</summary>
        public const byte MovementStockOut = 3;

        /// <summary>The movement type of an Adjustment (a counted quantity).</summary>
        public const byte MovementAdjustment = 4;

        /// <summary>The movement type of a Reversal (a linked correction).</summary>
        public const byte MovementReversal = 5;

        /// <summary>The movement type of a Sale (reserved for the next phase).</summary>
        public const byte MovementSale = 6;

        /// <summary>The movement type of a customer Return (reserved for the next phase).</summary>
        public const byte MovementReturn = 7;

        /// <summary>The source of a Stock In: a purchase.</summary>
        public const byte SourcePurchase = 1;

        /// <summary>The source of a Stock In: a donation.</summary>
        public const byte SourceDonation = 2;

        /// <summary>The reason of a Stock Out: damage.</summary>
        public const byte ReasonDamage = 1;

        /// <summary>The reason of a Stock Out: loss.</summary>
        public const byte ReasonLoss = 2;

        /// <summary>The reason of a Stock Out: internal use.</summary>
        public const byte ReasonInternalUse = 3;

        /// <summary>The reason of a Stock Out: free distribution.</summary>
        public const byte ReasonFreeDistribution = 4;

        /// <summary>The sort key of the movement date of the stock history.</summary>
        public const string SortByDate = "date";

        /// <summary>The sort key of the item of the stock history.</summary>
        public const string SortByItem = "item";

        /// <summary>The sort key of the movement type of the stock history.</summary>
        public const string SortByType = "type";

        /// <summary>The sort key of the closing balance of the movement report.</summary>
        public const string SortByClosing = "closing";

        /// <summary>The most lines one sale carries.</summary>
        public const int SaleLinesMax = 100;

        /// <summary>The most payments one sale carries (one for each payment method).</summary>
        public const int SalePaymentsMax = 4;

        /// <summary>The payment or refund method Cash.</summary>
        public const byte PaymentMethodCash = 1;

        /// <summary>The payment or refund method Card (a terminal approval code only, never a card number).</summary>
        public const byte PaymentMethodCard = 2;

        /// <summary>The payment or refund method Check.</summary>
        public const byte PaymentMethodCheck = 3;

        /// <summary>The payment or refund method Other.</summary>
        public const byte PaymentMethodOther = 4;

        /// <summary>The sale discount of a percent of the subtotal.</summary>
        public const byte DiscountPercent = 1;

        /// <summary>The sale discount of a fixed amount.</summary>
        public const byte DiscountAmount = 2;

        /// <summary>The status of a sale with nothing returned: Completed.</summary>
        public const byte SaleStatusCompleted = 1;

        /// <summary>The status of a sale with some units returned: Partially Returned.</summary>
        public const byte SaleStatusPartiallyReturned = 2;

        /// <summary>The status of a sale with every unit returned: Fully Returned.</summary>
        public const byte SaleStatusFullyReturned = 3;

        /// <summary>The highest amount of a payment or a discount (decimal(18, 2) is wider; the form limit keeps a typing mistake out).</summary>
        public const decimal SaleAmountMax = 99999999.99m;

        /// <summary>The longest customer name of a walk-in sale (nvarchar(150)).</summary>
        public const int CustomerNameMaxLength = 150;

        /// <summary>The longest notes of a sale (nvarchar(500)).</summary>
        public const int SaleNotesMaxLength = 500;

        /// <summary>The longest payment reference (nvarchar(50)): a check number or a terminal approval code.</summary>
        public const int PaymentReferenceMaxLength = 50;

        /// <summary>The longest receipt or return number (nvarchar(30)).</summary>
        public const int ReceiptNumberMaxLength = 30;

        /// <summary>The longest reason of a return (nvarchar(250)).</summary>
        public const int ReturnReasonMaxLength = 250;

        /// <summary>The longest receipt prefix (nvarchar(10)).</summary>
        public const int ReceiptPrefixMaxLength = 10;

        /// <summary>The longest receipt footer (nvarchar(250)).</summary>
        public const int ReceiptFooterMaxLength = 250;

        /// <summary>The highest tax rate or staff discount limit in percent.</summary>
        public const decimal PercentMax = 100m;

        /// <summary>The most days of a return period (ten years).</summary>
        public const int ReturnPeriodDaysMax = 3650;

        /// <summary>The most days a daily sales report covers.</summary>
        public const int ReportDaysMax = 366;

        /// <summary>The sort key of the receipt number of the sales history.</summary>
        public const string SortByReceipt = "receipt";

        /// <summary>The sort key of the total of the sales history.</summary>
        public const string SortByTotal = "total";

        /// <summary>The sort key of the customer of the sales history.</summary>
        public const string SortByCustomer = "customer";

        /// <summary>The sort key of the return number of the returns list.</summary>
        public const string SortByNumber = "number";

        /// <summary>The sort key of the refund amount of the returns list.</summary>
        public const string SortByAmount = "amount";

        /// <summary>The sort key of the number of sales of the daily sales report.</summary>
        public const string SortBySales = "sales";

        /// <summary>The sort key of the quantity sold of the item sales report.</summary>
        public const string SortBySold = "sold";

        /// <summary>The order status New (Phase C; Parish.StoreOrder.Status).</summary>
        public const byte OrderStatusNew = 1;

        /// <summary>The order status Confirmed.</summary>
        public const byte OrderStatusConfirmed = 2;

        /// <summary>The order status Packed.</summary>
        public const byte OrderStatusPacked = 3;

        /// <summary>The order status Ready For Pickup.</summary>
        public const byte OrderStatusReady = 4;

        /// <summary>The order status Completed.</summary>
        public const byte OrderStatusCompleted = 5;

        /// <summary>The order status Cancelled.</summary>
        public const byte OrderStatusCancelled = 6;

        /// <summary>The longest order number (nvarchar(30)).</summary>
        public const int OrderNumberMaxLength = 30;

        /// <summary>The longest note of an order (nvarchar(500)).</summary>
        public const int OrderNotesMaxLength = 500;

        /// <summary>The longest reason of a cancellation (nvarchar(250)).</summary>
        public const int OrderReasonMaxLength = 250;

        /// <summary>The longest pickup instructions text of the order settings (nvarchar(500)).</summary>
        public const int PickupInstructionsMaxLength = 500;

        /// <summary>The most hours a reservation is held, or added to a hold (30 days).</summary>
        public const int ReservationHoursMax = 720;

        /// <summary>The most open orders a member may have at once (the highest value of the setting).</summary>
        public const int OpenOrdersMax = 50;

        /// <summary>The most lines an order may have (the highest value of the setting).</summary>
        public const int OrderLinesMax = 100;

        /// <summary>The most hours ahead the expiring filter of the order queue looks.</summary>
        public const int ExpiringHoursMax = 720;

        /// <summary>The sort key of the expiry time of the order queue.</summary>
        public const string SortByExpires = "expires";

        /// <summary>The page a notification about an order opens (the Virtual Store, where the member finds My Orders).</summary>
        public const string OrderNotificationLink = "/virtual-store";

        /// <summary>The order status Shipped (Phase E; Parish.StoreOrder.Status).</summary>
        public const byte OrderStatusShipped = 7;

        /// <summary>The order status Out For Delivery.</summary>
        public const byte OrderStatusOutForDelivery = 8;

        /// <summary>The order status Delivered.</summary>
        public const byte OrderStatusDelivered = 9;

        /// <summary>The order status Delivery Failed.</summary>
        public const byte OrderStatusDeliveryFailed = 10;

        /// <summary>The order status Returned To Parish.</summary>
        public const byte OrderStatusReturnedToParish = 11;

        /// <summary>The order status Awaiting Payment (Parish.StoreOrder.Status 12): an order placed for online payment that is not paid yet.</summary>
        public const byte OrderStatusAwaitingPayment = 12;

        /// <summary>The fulfilment type Pickup (Parish.StoreOrder.FulfilmentType).</summary>
        public const byte FulfilmentPickup = 1;

        /// <summary>The fulfilment type Delivery.</summary>
        public const byte FulfilmentDelivery = 2;

        /// <summary>The longest recipient name of a delivery (nvarchar(100)).</summary>
        public const int RecipientNameMaxLength = 100;

        /// <summary>The longest name of the person a gift is for (nvarchar(100)).</summary>
        public const int GiftRecipientNameMaxLength = 100;

        /// <summary>The longest e-mail address of the person a gift is for (nvarchar(254)).</summary>
        public const int GiftRecipientEmailMaxLength = 254;

        /// <summary>The longest gift message (nvarchar(300)).</summary>
        public const int GiftMessageMaxLength = 300;

        /// <summary>The shortest phone number of a delivery.</summary>
        public const int PhoneMinLength = 5;

        /// <summary>The longest phone number of a delivery (nvarchar(30)).</summary>
        public const int PhoneMaxLength = 30;

        /// <summary>The characters, besides digits, a delivery phone number may hold.</summary>
        public const string PhoneExtraCharacters = "+()./- ";

        /// <summary>The longest address line of a delivery (nvarchar(120)).</summary>
        public const int AddressLineMaxLength = 120;

        /// <summary>The longest city of a delivery (nvarchar(80)).</summary>
        public const int DeliveryCityMaxLength = 80;

        /// <summary>The longest state of a delivery (nvarchar(50)).</summary>
        public const int DeliveryStateMaxLength = 50;

        /// <summary>The shortest ZIP code of a delivery.</summary>
        public const int ZipMinLength = 3;

        /// <summary>The longest ZIP code of a delivery (nvarchar(10)).</summary>
        public const int ZipMaxLength = 10;

        /// <summary>The longest delivery instructions text of the member (nvarchar(300)).</summary>
        public const int DeliveryInstructionsMaxLength = 300;

        /// <summary>The longest carrier name of a shipment (nvarchar(60)).</summary>
        public const int CarrierMaxLength = 60;

        /// <summary>The longest tracking number of a shipment (nvarchar(80)).</summary>
        public const int TrackingNumberMaxLength = 80;

        /// <summary>The longest note, failure reason or return note of a delivery step (nvarchar(300)).</summary>
        public const int DeliveryNoteMaxLength = 300;

        /// <summary>The longest delivery note of the delivery setting (nvarchar(500)).</summary>
        public const int DeliverySettingNoteMaxLength = 500;

        /// <summary>The longest delivery zone name (nvarchar(80)).</summary>
        public const int ZoneNameMaxLength = 80;

        /// <summary>The longest ZIP prefix list of a delivery zone (nvarchar(200)).</summary>
        public const int ZipPrefixesMaxLength = 200;

        /// <summary>The shortest ZIP prefix of a delivery zone.</summary>
        public const int ZipPrefixMinLength = 3;

        /// <summary>The longest ZIP prefix of a delivery zone.</summary>
        public const int ZipPrefixMaxLength = 10;

        /// <summary>The most ZIP prefixes of one delivery zone.</summary>
        public const int ZipPrefixesMax = 40;

        /// <summary>The highest fee or free-above amount of a delivery zone (decimal(10, 2)).</summary>
        public const decimal ZoneAmountMax = 99999999.99m;

        /// <summary>The most damaged items of a return to the parish.</summary>
        public const int DamagedItemsMax = 100;

        /// <summary>The sort key of the fee of the delivery zones list.</summary>
        public const string SortByFee = "fee";
    }
}
