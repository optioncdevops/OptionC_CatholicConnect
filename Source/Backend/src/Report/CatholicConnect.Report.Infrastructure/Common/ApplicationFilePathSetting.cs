namespace CatholicConnect.Report.Infrastructure.Common
{
    /// <summary>
    /// Typed binding of the "ApplicationFilePath" configuration section (trimmed copy of the shared setting): the common document folder of every app. The Report
    /// service stores no file; it reads the parish logos and the user signatures read-only from the Diocese/Parish portal folder under it
    /// ({Doc_BasePath}\<see cref="DPCommonPortalFolder"/>, owner decision 2026-12-02; no separate shared-folder setting).
    /// </summary>
    public class ApplicationFilePathSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "ApplicationFilePath";

        /// <summary>The portal folder of the Diocese and Parish APIs under the common document folder (the same name as FilePortalFolder.DPCommon of the shared code).</summary>
        public const string DPCommonPortalFolder = "DPCommon";

        /// <summary>
        /// Gets or sets the common document folder on disk shared by every app (ApplicationFilePath:Doc_BasePath, the same value in every service of an environment).
        /// There is no default; when it is empty, ISharedFileReader throws on the first read of a named file.
        /// </summary>
        [ConfigurationKeyName("Doc_BasePath")]
        public string DocBasePath { get; set; } = string.Empty;
    }
}
