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

        /// <summary>The folder of the connect card images (the backgrounds and the gallery images, JPEG or PNG) under the service file root.</summary>
        public const string ConnectCardFolder = "ConnectCards";

        /// <summary>The folder of the Virtual Store item photos (JPEG or PNG) under the service file root.</summary>
        public const string StoreFolder = "Store";

        /// <summary>The folder of the blog post images (JPEG or PNG) under the service file root.</summary>
        public const string PostFolder = "Posts";

        /// <summary>The folder of the certificate template banner images (Report Settings, JPEG or PNG) under the service file root.</summary>
        public const string CertificateBannerFolder = "CertificateTemplates/Banners";

        /// <summary>The folder of the Catholic resource files (Prayer Content: PDF, PNG or JPEG) under the service file root.</summary>
        public const string ResourceFolder = "Prayer/Resources";

        /// <summary>The folder of the Communication Center message attachments (PDF, PNG, JPEG or WebP) under the service file root; one subfolder per parish.</summary>
        public const string ConversationAttachmentFolder = "Conversations/Attachments";

        /// <summary>The folder of the Document Library files (PDF, DOCX, XLSX, DOC, XLS, JPG or PNG) under the service file root; one subfolder per parish.</summary>
        public const string DocumentFolder = "Parishes/Documents";

        /// <summary>The media type a PDF file is served with.</summary>
        public const string PdfContentType = "application/pdf";

        /// <summary>The media type a PNG image is served with.</summary>
        public const string PngContentType = "image/png";

        /// <summary>The media type a JPEG image is served with.</summary>
        public const string JpegContentType = "image/jpeg";
    }
}
