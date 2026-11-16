namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the minutes of meeting (the columns of Parish.Meeting, Parish.MeetingActionItem and Parish.MeetingAttachment, script 086, and the legacy
    /// form: PDF files only, at most 5, each at most 3 MB). The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class MeetingLimits
    {
        /// <summary>The longest meeting name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest venue (nvarchar(100)).</summary>
        public const int VenueMaxLength = 100;

        /// <summary>The largest number of attendees (four digits, as the legacy form; CK_Meeting_Attendees).</summary>
        public const short AttendeesMax = 9999;

        /// <summary>The longest agenda, proceedings or remarks text accepted (the columns are nvarchar(max); the request is bounded).</summary>
        public const int TextMaxLength = 20000;

        /// <summary>The parameter size of an nvarchar(max) column (ADO.NET's -1).</summary>
        public const int UnboundedTextSize = -1;

        /// <summary>The longest action item (nvarchar(100)).</summary>
        public const int ActionItemMaxLength = 100;

        /// <summary>The most action items one meeting may have.</summary>
        public const int ActionItemsMax = 50;

        /// <summary>The most attachments one meeting keeps (the procedure refuses the next one with -3).</summary>
        public const int MaxAttachments = 5;

        /// <summary>The largest attachment accepted, in bytes (3 MB).</summary>
        public const int AttachmentMaxBytes = 3_145_728;

        /// <summary>The longest original file name stored with an attachment (nvarchar(255)).</summary>
        public const int OriginalFileNameMaxLength = 255;

        /// <summary>The longest stored file name of an attachment (nvarchar(100)); a GUID plus the extension.</summary>
        public const int StoredFileNameMaxLength = 100;

        /// <summary>The extension of a PDF file.</summary>
        public const string PdfExtension = ".pdf";

        /// <summary>The number of leading bytes read to recognise a PDF file.</summary>
        public const int PdfSignatureLength = 5;

        /// <summary>Gets the signature every PDF file starts with ("%PDF-").</summary>
        public static ReadOnlySpan<byte> PdfSignature => [0x25, 0x50, 0x44, 0x46, 0x2D];
    }
}
