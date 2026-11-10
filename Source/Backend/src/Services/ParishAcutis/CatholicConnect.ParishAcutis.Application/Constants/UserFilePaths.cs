namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// Where and how the photos of Acutis users are stored and served. The folder is relative to ApplicationFilePath:Doc_BasePath of this
    /// service (backend-api-standards rule 0.18); the file names are chosen by the server, never by the client.
    /// </summary>
    public static class UserFilePaths
    {
        /// <summary>The folder of the user photos, relative to the service file root.</summary>
        public const string PhotoFolder = "Users/Photos";

        /// <summary>The media type a PNG photo is served with.</summary>
        public const string PngContentType = "image/png";

        /// <summary>The media type a JPEG photo is served with.</summary>
        public const string JpegContentType = "image/jpeg";
    }
}
