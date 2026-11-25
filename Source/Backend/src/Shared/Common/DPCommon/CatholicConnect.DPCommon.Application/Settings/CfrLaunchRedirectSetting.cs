namespace CatholicConnect.DPCommon.Application.Settings
{
    /// <summary>
    /// Where the Diocese app is served, for the Parish API: CFR opens the Parish app first, and a launch for a diocese is sent on to the Diocese app (the "CfrLaunch" section of
    /// appsettings). The address is not a secret.
    /// </summary>
    public class CfrLaunchRedirectSetting
    {
        /// <summary>
        /// Name of the configuration section.
        /// </summary>
        public const string SectionName = "CfrLaunch";

        /// <summary>
        /// Gets or sets the address where the Diocese app (the frontend) is served, for example https://chms-diocese.example.org. Trimmed, without a trailing slash.
        /// Empty = a launch for a diocese cannot be sent on.
        /// </summary>
        public string DioceseAppUrl
        {
            get;
            set => field = value?.Trim().TrimEnd('/') ?? string.Empty;
        } = string.Empty;
    }
}
