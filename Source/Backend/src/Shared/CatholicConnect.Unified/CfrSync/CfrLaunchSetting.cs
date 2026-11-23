namespace CatholicConnect.Unified.CfrSync
{
    /// <summary>
    /// Settings of the CFR app hub launch shared by the Event and Donor services (the "CfrLaunch" section of appsettings): whether a person who opens one app
    /// from CFR is sent to the other app when that is the one they signed in to last, and where the two apps are served. None of these is a secret.
    /// </summary>
    public class CfrLaunchSetting
    {
        /// <summary>
        /// Name of the configuration section.
        /// </summary>
        public const string SectionName = "CfrLaunch";

        /// <summary>
        /// Gets or sets a value indicating whether a CFR launch is routed between the two apps: to the app the person signed in to last, and to the other app when the person has
        /// no access in the app they opened. Off means every launch stays in the app that was opened.
        /// </summary>
        public bool RedirectToLastApp { get; set; }

        /// <summary>
        /// Gets or sets the address where the Event app (the frontend) is served, for example https://event.example.org. Trimmed, without a trailing slash.
        /// Empty = the Event app cannot be a redirect target.
        /// </summary>
        public string EventAppUrl
        {
            get;
            set => field = value?.Trim().TrimEnd('/') ?? string.Empty;
        } = string.Empty;

        /// <summary>
        /// Gets or sets the address where the Donor app (the frontend) is served, for example https://donor.example.org. Trimmed, without a trailing slash.
        /// Empty = the Donor app cannot be a redirect target.
        /// </summary>
        public string DonorAppUrl
        {
            get;
            set => field = value?.Trim().TrimEnd('/') ?? string.Empty;
        } = string.Empty;
    }
}
