namespace CatholicConnect.EDCommon.Application.Constants
{
    /// <summary>
    /// One CFR client of a product (an ApiClient registered in CFR.Sync under that product): the client id and the client secret. The secret never goes into a committed file:
    /// it comes from user secrets or an environment variable.
    /// </summary>
    public class EDCfrClientSetting
    {
        /// <summary>
        /// Gets or sets the client id registered for the product in CFR.Sync. Trimmed.
        /// </summary>
        public string ClientId
        {
            get;
            set => field = value?.Trim() ?? string.Empty;
        } = string.Empty;

        /// <summary>
        /// Gets or sets the client secret registered for the product in CFR.Sync.
        /// </summary>
        public string ClientSecret { get; set; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether the client id and the client secret are both present.
        /// </summary>
        public bool IsComplete => ClientId.Length > 0 && ClientSecret.Length > 0;
    }

    /// <summary>
    /// Settings of the CFR sync of Event and Donor (the "CfrSync" section of the Event and Donor services, the "EventDonorCfrSync" section of ParishAcutis): one base URL and one CFR
    /// client per product, CfrSync:Event and CfrSync:Donor (owner request 2026-12-03: Event and Donor are two products in CFR). They share one database and one sync, so every
    /// organisation and user push is sent through BOTH clients; the CFR launch of an app uses that app's client. The secrets come from user secrets or the environment variables
    /// CfrSync__Event__ClientSecret and CfrSync__Donor__ClientSecret only. Not the shared CfrSyncSetting of CatholicConnect.Unified, which Diocese and Parish use for their launch.
    /// </summary>
    public class EDCfrSyncSetting
    {
        /// <summary>
        /// Name of the configuration section in the Event and Donor services.
        /// </summary>
        public const string SectionName = "CfrSync";

        /// <summary>
        /// Gets or sets the CFR.Sync base URL shared by both products. Trimmed, without a trailing slash.
        /// </summary>
        public string BaseUrl
        {
            get;
            set => field = value?.Trim().TrimEnd('/') ?? string.Empty;
        } = string.Empty;

        /// <summary>
        /// Gets or sets the client of the Event product.
        /// </summary>
        public EDCfrClientSetting Event { get; set; } = new();

        /// <summary>
        /// Gets or sets the client of the Donor product.
        /// </summary>
        public EDCfrClientSetting Donor { get; set; } = new();

        /// <summary>
        /// Gets a value indicating whether the base URL and the clients of both products are present (a sync always goes to both products).
        /// </summary>
        public bool IsConfigured => BaseUrl.Length > 0 && Event.IsComplete && Donor.IsComplete;

        /// <summary>
        /// Gets the client of a product.
        /// </summary>
        /// <param name="product">The product.</param>
        /// <returns>The Event client for Event, the Donor client for Donor.</returns>
        public EDCfrClientSetting ClientOf(EDApp product)
        {
            return product == EDApp.Event ? Event : Donor;
        }

        /// <summary>
        /// Tells whether the base URL and the client of one product are present (the CFR launch of an app needs only its own product).
        /// </summary>
        /// <param name="product">The product.</param>
        /// <returns>True when the base URL, the client id and the client secret of the product are all set.</returns>
        public bool IsConfiguredFor(EDApp product)
        {
            return BaseUrl.Length > 0 && ClientOf(product).IsComplete;
        }
    }
}
