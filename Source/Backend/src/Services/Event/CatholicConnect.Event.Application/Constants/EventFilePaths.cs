namespace CatholicConnect.Event.Application.Constants
{
    /// <summary>
    /// Where the files of the Event portal are stored and served. Every folder is relative to ApplicationFilePath:Doc_BasePath of this service
    /// (backend-api-standards rule 0.18); the file names are chosen by the server, never by the client, and the browser never receives a path.
    /// </summary>
    public static class EventFilePaths
    {
        /// <summary>The folder of the event cover images, relative to the service file root.</summary>
        public const string ImageFolder = "Events/Images";

        /// <summary>The folder of the organizer logos, relative to the service file root.</summary>
        public const string LogoFolder = "Events/Logos";

        /// <summary>The folder of the speaker logos, relative to the service file root.</summary>
        public const string SpeakerLogoFolder = "Events/Speakers";

        /// <summary>The folder of the sponsor logos, relative to the service file root.</summary>
        public const string SponsorLogoFolder = "Events/Sponsors";

        /// <summary>The folder of the photo gallery files, relative to the service file root.</summary>
        public const string GalleryFolder = "Events/Gallery";

        /// <summary>The folder of the badge template background images, relative to the service file root.</summary>
        public const string BadgeFolder = "Events/Badges";

        /// <summary>The folder of the expense attachments of the budgets, relative to the service file root (confidential: served only by the authenticated download).</summary>
        public const string ExpenseFolder = "Events/Expenses";

        /// <summary>The folder of the survey cover images, relative to the service file root.</summary>
        public const string SurveyFolder = "Events/Surveys";

        /// <summary>The media type a PNG image is served with.</summary>
        public const string PngContentType = "image/png";

        /// <summary>The media type a JPEG image is served with.</summary>
        public const string JpegContentType = "image/jpeg";

        /// <summary>The media type a GIF image is served with.</summary>
        public const string GifContentType = "image/gif";
    }
}
