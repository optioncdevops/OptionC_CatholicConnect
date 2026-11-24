namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// Where the logos of the congregation master are stored and served. The folder is relative to ApplicationFilePath:Doc_BasePath of this service
    /// (backend-api-standards rule 0.18); the file names are chosen by the server, never by the client. The media types are those of UserFilePaths.
    /// </summary>
    public static class CongregationFilePaths
    {
        /// <summary>The folder of the congregation logos, relative to the service file root.</summary>
        public const string LogoFolder = "Congregations/Logos";
    }
}
