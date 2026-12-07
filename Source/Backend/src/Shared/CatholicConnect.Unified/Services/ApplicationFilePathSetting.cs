namespace CatholicConnect.Unified.Services
{
    /// <summary>
    /// Typed binding of the "ApplicationFilePath" configuration section plus the portal folder the host sets in code.
    /// </summary>
    public class ApplicationFilePathSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "ApplicationFilePath";

        /// <summary>
        /// Gets or sets the common document folder on disk shared by every app (ApplicationFilePath:Doc_BasePath, the same value in every service of an environment,
        /// for example C:\Inetpub\vhosts\...\dev_chms_docs). The path is provided by the deployment; there is no default and it is not the gateway's wwwroot. When it is
        /// empty, the file service throws on first use.
        /// </summary>
        [ConfigurationKeyName("Doc_BasePath")]
        public string DocBasePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the folder of the service's portal under <see cref="DocBasePath"/> (a <see cref="FilePortalFolder"/> name). It is set in code by
        /// ServicesExtension.AddFileHandlerSetup, never read from configuration, so every service's files live in {Doc_BasePath}\{PortalFolder}; empty means the
        /// common folder itself (tests only).
        /// </summary>
        public string PortalFolder { get; set; } = string.Empty;
    }
}
