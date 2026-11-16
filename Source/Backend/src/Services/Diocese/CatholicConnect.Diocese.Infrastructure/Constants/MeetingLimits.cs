namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the minutes-of-meeting form and of its attachments: the column sizes of Diocese.MinutesOfMeeting and the rules of the legacy form (PDF only, at most five files of
    /// under 3,000,000 bytes). The validators and the service use them; the frontend mirrors them.
    /// </summary>
    public static class MeetingLimits
    {
        /// <summary>The longest meeting name.</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest venue.</summary>
        public const int VenueMaxLength = 100;

        /// <summary>The largest number of attendees (the legacy field held four digits).</summary>
        public const int AttendeesMax = 9999;

        /// <summary>The longest agenda, proceedings or remarks text (plain text).</summary>
        public const int TextMaxLength = 4000;

        /// <summary>The longest action item.</summary>
        public const int ItemMaxLength = 100;

        /// <summary>The most action items of one meeting.</summary>
        public const int MaxActionItems = 50;

        /// <summary>The most attachments of one meeting.</summary>
        public const int MaxAttachments = 5;

        /// <summary>The largest attachment, in bytes (the legacy limit).</summary>
        public const int AttachmentMaxBytes = 3000000;

        /// <summary>The longest stored file name (Diocese.MeetingAttachment.StoredFileName).</summary>
        public const int StoredFileNameMaxLength = 100;

        /// <summary>The longest original file name kept for display.</summary>
        public const int FileNameMaxLength = 255;

        /// <summary>The extension of an attachment.</summary>
        public const string PdfExtension = ".pdf";

        /// <summary>The media type an attachment is served with.</summary>
        public const string PdfContentType = "application/pdf";

        /// <summary>The number of header bytes read to recognise a PDF.</summary>
        public const int SignatureLength = 5;

        /// <summary>The most rows the responsible-person choices return.</summary>
        public const int MaxPersonRows = 50;

        /// <summary>The number of responsible-person choices returned when the request gives none.</summary>
        public const int DefaultPersonRows = 10;

        /// <summary>Gets the first bytes of every PDF file: %PDF-.</summary>
        public static ReadOnlySpan<byte> PdfSignature => "%PDF-"u8;
    }
}
