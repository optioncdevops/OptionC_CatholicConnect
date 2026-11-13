namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// Where the files of the Parish portal are stored and served. Every folder is relative to ApplicationFilePath:Doc_BasePath of this service
    /// (backend-api-standards rule 0.18); the file names are chosen by the server, never by the client, and the browser never receives a path.
    /// </summary>
    public static class ParishFilePaths
    {
        /// <summary>The folder of the parish banner images (General Settings), relative to the service file root.</summary>
        public const string BannerFolder = "Parishes/Banners";

        /// <summary>The folder of the user photos (My Profile), relative to the service file root.</summary>
        public const string PhotoFolder = "Users/Photos";

        /// <summary>The folder of the parish logos (the parish profile), relative to the service file root.</summary>
        public const string LogoFolder = "Parishes/Logos";

        /// <summary>The folder of the member photos under the service file root.</summary>
        public const string MemberPhotoFolder = "Members/Photos";

        /// <summary>The folder of the meeting attachments (PDF files) under the service file root.</summary>
        public const string MeetingAttachmentFolder = "Meetings/Attachments";

        /// <summary>The media type a PDF file is served with.</summary>
        public const string PdfContentType = "application/pdf";

        /// <summary>The media type a PNG image is served with.</summary>
        public const string PngContentType = "image/png";

        /// <summary>The media type a JPEG image is served with.</summary>
        public const string JpegContentType = "image/jpeg";
    }
}
