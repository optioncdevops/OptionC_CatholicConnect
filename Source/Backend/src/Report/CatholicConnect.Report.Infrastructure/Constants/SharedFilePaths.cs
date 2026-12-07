namespace CatholicConnect.Report.Infrastructure.Constants
{
    /// <summary>
    /// The folders of the Diocese/Parish portal folder ({ApplicationFilePath:Doc_BasePath}\DPCommon) that the certificates read; the same folders the Diocese and Parish
    /// APIs store the files in, relative to that root.
    /// </summary>
    public static class SharedFilePaths
    {
        /// <summary>The folder of the parish logos (the parish profile), relative to the shared root.</summary>
        public const string ParishLogoFolder = "Parishes/Logos";

        /// <summary>The folder of the user account signatures, relative to the shared root.</summary>
        public const string UserSignatureFolder = "Users/Signatures";
    }
}
