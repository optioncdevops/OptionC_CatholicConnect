namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// One CFR identity (an ApiClient registered in CFR): the client id and the client secret. The secret never goes into a committed file: it comes from user secrets or an environment variable.
    /// </summary>
    public class CfrDataSyncIdentity
    {
        /// <summary>
        /// Gets or sets the client id of the identity. Trimmed.
        /// </summary>
        public string ClientId
        {
            get;
            set => field = value?.Trim() ?? string.Empty;
        } = string.Empty;

        /// <summary>
        /// Gets or sets the client secret of the identity.
        /// </summary>
        public string ClientSecret { get; set; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether the client id and the client secret are both present.
        /// </summary>
        public bool IsComplete => ClientId.Length > 0 && ClientSecret.Length > 0;
    }

    /// <summary>
    /// Settings of the CFR data sync of the ParishAcutis service (the "CfrSync" section of appsettings): one base URL and one CFR identity per kind of page:
    /// CfrSync:Diocese (the Diocese page: dioceses and their users) and CfrSync:Parish (the Parish page: parishes, missions and their users). The secrets are set with user secrets or the
    /// environment variables CfrSync__Diocese__ClientSecret and CfrSync__Parish__ClientSecret only. Not the shared CfrSyncSetting of CatholicConnect.Unified, which the Event and Donor services use.
    /// IMPORTANT: every CFR DataSync call is scoped to the product of its ApiClient, and a parish can only be linked to a diocese that the SAME PRODUCT already synced (CFR answers
    /// DIOCESE_NOT_ONBOARDED otherwise). The two identities may have different client ids and secrets but MUST belong to the same CFR product, or the parish sync cannot work.
    /// </summary>
    public class CfrDataSyncSetting
    {
        /// <summary>
        /// Name of the configuration section.
        /// </summary>
        public const string SectionName = "CfrSync";

        /// <summary>
        /// Gets or sets the CFR DataSync base URL, shared by both identities, for example https://cfr-data-sync.allnewoptionc.com. Trimmed, without a trailing slash.
        /// </summary>
        public string BaseUrl
        {
            get;
            set => field = value?.Trim().TrimEnd('/') ?? string.Empty;
        } = string.Empty;

        /// <summary>
        /// Gets or sets the identity of the Diocese page.
        /// </summary>
        public CfrDataSyncIdentity Diocese { get; set; } = new();

        /// <summary>
        /// Gets or sets the identity of the Parish page.
        /// </summary>
        public CfrDataSyncIdentity Parish { get; set; } = new();

        /// <summary>
        /// Gets the identity of a kind of page.
        /// </summary>
        /// <param name="kind">The kind.</param>
        /// <returns>The Diocese identity for the Diocese kind, the Parish identity for the Parish kind.</returns>
        public CfrDataSyncIdentity IdentityOf(CfrSyncKind kind)
        {
            return kind == CfrSyncKind.Diocese ? Diocese : Parish;
        }

        /// <summary>
        /// Tells whether the base URL and the identity of a kind are all present.
        /// </summary>
        /// <param name="kind">The kind.</param>
        /// <returns>True when the base URL, the client id and the client secret of the kind are all set.</returns>
        public bool IsConfigured(CfrSyncKind kind)
        {
            return BaseUrl.Length > 0 && IdentityOf(kind).IsComplete;
        }
    }
}
