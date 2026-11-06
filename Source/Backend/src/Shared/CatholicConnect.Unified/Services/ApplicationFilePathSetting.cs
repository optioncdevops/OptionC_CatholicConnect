namespace CatholicConnect.Unified.Services
{
    /// <summary>
    /// Typed binding of the "ApplicationFilePath" configuration section.
    /// </summary>
    public class ApplicationFilePathSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "ApplicationFilePath";

        /// <summary>
        /// Gets or sets the root folder on disk where this service stores its uploaded files (ApplicationFilePath:Doc_BasePath).
        /// Every service has its own folder, whose path is provided for that service (by its owner or the deployment); there is
        /// no default and it is not the gateway's wwwroot. When it is empty, the file service throws on first use.
        /// </summary>
        [ConfigurationKeyName("Doc_BasePath")]
        public string DocBasePath { get; set; } = string.Empty;
    }
}
