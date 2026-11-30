namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreSetting
{
    /// <summary>
    /// The opening hours of one weekday of the store.
    /// </summary>
    public class StoreHourDTO
    {
        /// <summary>Gets or sets the weekday: 1 Monday to 7 Sunday.</summary>
        public byte DayOfWeek { get; set; }

        /// <summary>Gets or sets a value indicating whether the store is open that day.</summary>
        public bool IsOpen { get; set; }

        /// <summary>Gets or sets the opening time (required when open).</summary>
        public TimeSpan? OpenTime { get; set; }

        /// <summary>Gets or sets the closing time (required when open, after the opening time).</summary>
        public TimeSpan? CloseTime { get; set; }
    }

    /// <summary>
    /// Input DTO to save the store settings of the parish (Admin): the store, its contact, its notice, the display switches and the opening hours. The parish and
    /// the user are the token's. Bound from the JSON body of StoreSettingController.SaveStoreSetting.
    /// </summary>
    public class StoreSettingDTO
    {
        /// <summary>Gets or sets a value indicating whether the members see the store (default No).</summary>
        public bool IsEnabled { get; set; }

        /// <summary>Gets or sets the store name (required, at most 100 characters).</summary>
        public string StoreName { get; set; } = string.Empty;

        /// <summary>Gets or sets the about text, at most 1,000 characters (plain text), or null.</summary>
        public string? About { get; set; }

        /// <summary>Gets or sets the location, at most 250 characters, or null for the parish address.</summary>
        public string? Location { get; set; }

        /// <summary>Gets or sets the map link, an absolute https address of at most 250 characters, or null.</summary>
        public string? MapLink { get; set; }

        /// <summary>Gets or sets the contact phone, at most 30 characters, or null for the parish office phone.</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets the contact e-mail address, at most 150 characters, or null for the parish office e-mail.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the note under the hours ("Closed On Holy Days"), at most 250 characters, or null.</summary>
        public string? HoursNote { get; set; }

        /// <summary>Gets or sets the temporary notice shown as a banner, at most 250 characters, or null.</summary>
        public string? NoticeText { get; set; }

        /// <summary>Gets or sets the first day of the notice, or null.</summary>
        public DateTime? NoticeFrom { get; set; }

        /// <summary>Gets or sets the last day of the notice (not before NoticeFrom), or null.</summary>
        public DateTime? NoticeTo { get; set; }

        /// <summary>Gets or sets a value indicating whether the members see the prices.</summary>
        public bool ShowPrices { get; set; }

        /// <summary>Gets or sets the currency code of the prices (three letters, for example USD); required when ShowPrices is set.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets a value indicating whether the members see the exact quantity (No shows only the status).</summary>
        public bool ShowQuantity { get; set; } = true;

        /// <summary>Gets or sets the days after which an item not updated gets the "Please Confirm Availability With The Office" hint, 1 to 365.</summary>
        public short StaleAfterDays { get; set; } = 30;

        /// <summary>Gets or sets the store's default low stock level (0 to 99,998) used for an item that has none of its own, or null for none.</summary>
        public int? DefaultLowStock { get; set; }

        /// <summary>Gets or sets the opening hours: one entry for each weekday that is given, each day once.</summary>
        public List<StoreHourDTO> Hours { get; set; } = [];
    }
}
