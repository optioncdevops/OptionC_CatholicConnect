namespace CatholicConnect.Unified.CfrSync
{
    /// <summary>
    /// Settings of the CFR sync of the Donor service (the "CfrSync" section of appsettings): the base URL of CFR.Sync and the client id and secret registered for
    /// this product. The client secret never goes into a committed file: it comes from user secrets or an environment variable (CfrSync__ClientSecret).
    /// </summary>
    public class CfrSyncSetting
    {
        /// <summary>
        /// Name of the configuration section.
        /// </summary>
        public const string SectionName = "CfrSync";

        /// <summary>
        /// Gets or sets the CFR.Sync base URL, for example https://cfr-data-sync.allnewoptionc.com. Trimmed, without a trailing slash.
        /// </summary>
        public string BaseUrl
        {
            get;
            set => field = value?.Trim().TrimEnd('/') ?? string.Empty;
        } = string.Empty;

        /// <summary>
        /// Gets or sets the client id registered for this product in CFR.Sync. Trimmed.
        /// </summary>
        public string ClientId
        {
            get;
            set => field = value?.Trim() ?? string.Empty;
        } = string.Empty;

        /// <summary>
        /// Gets or sets the client secret registered for this product in CFR.Sync.
        /// </summary>
        public string ClientSecret { get; set; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether the base URL, the client id and the client secret are all present.
        /// </summary>
        public bool IsConfigured => BaseUrl.Length > 0 && ClientId.Length > 0 && ClientSecret.Length > 0;
    }
}
