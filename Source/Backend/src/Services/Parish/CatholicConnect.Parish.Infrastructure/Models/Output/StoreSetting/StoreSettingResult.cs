namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreSetting
{
    /// <summary>
    /// The opening hours of one weekday (Parish.usp_StoreSetting_Manage ActionId 1 and Parish.usp_StoreCatalog_Manage ActionId 1, the second result set).
    /// </summary>
    public class StoreHourResult
    {
        /// <summary>Gets or sets the weekday: 1 Monday to 7 Sunday.</summary>
        public byte DayOfWeek { get; set; }

        /// <summary>Gets or sets a value indicating whether the store is open that day.</summary>
        public bool IsOpen { get; set; }

        /// <summary>Gets or sets the opening time, or null.</summary>
        public TimeSpan? OpenTime { get; set; }

        /// <summary>Gets or sets the closing time, or null.</summary>
        public TimeSpan? CloseTime { get; set; }
    }

    /// <summary>
    /// The columns of the store the staff settings and the member banner share: whether it is enabled, its name, contact and display switches (the location and
    /// contact default to the parish's own).
    /// </summary>
    public class StoreSettingBaseResult
    {
        /// <summary>Gets or sets a value indicating whether the members see the store.</summary>
        public bool IsEnabled { get; set; }

        /// <summary>Gets or sets the store name.</summary>
        public string StoreName { get; set; } = string.Empty;

        /// <summary>Gets or sets the about text, or null.</summary>
        public string? About { get; set; }

        /// <summary>Gets or sets the location (the parish address by default).</summary>
        public string? Location { get; set; }

        /// <summary>Gets or sets the map link, or null.</summary>
        public string? MapLink { get; set; }

        /// <summary>Gets or sets the contact phone (the parish office phone by default).</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets the contact e-mail address (the parish office e-mail by default).</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the note under the hours, or null.</summary>
        public string? HoursNote { get; set; }

        /// <summary>Gets or sets the temporary notice; the member banner holds it only inside its days.</summary>
        public string? NoticeText { get; set; }

        /// <summary>Gets or sets a value indicating whether the members see the prices.</summary>
        public bool ShowPrices { get; set; }

        /// <summary>Gets or sets the currency code of the prices, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets a value indicating whether the members see the exact quantity.</summary>
        public bool ShowQuantity { get; set; }

        /// <summary>Gets or sets the opening hours of the seven weekdays.</summary>
        public List<StoreHourResult> Hours { get; set; } = [];
    }

    /// <summary>
    /// The store settings of the parish for the Store Settings tab (Parish.usp_StoreSetting_Manage ActionId 1): the shared columns, the days of the notice and the
    /// Stale After days.
    /// </summary>
    public class StoreSettingResult: StoreSettingBaseResult
    {
        /// <summary>Gets or sets the parish.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the first day of the notice, or null.</summary>
        public DateTime? NoticeFrom { get; set; }

        /// <summary>Gets or sets the last day of the notice, or null.</summary>
        public DateTime? NoticeTo { get; set; }

        /// <summary>Gets or sets the days after which an item not updated gets the stale hint.</summary>
        public short StaleAfterDays { get; set; }

        /// <summary>Gets or sets the store's default low stock level used for an item that has none of its own, or null for none.</summary>
        public int? DefaultLowStock { get; set; }
    }
}
