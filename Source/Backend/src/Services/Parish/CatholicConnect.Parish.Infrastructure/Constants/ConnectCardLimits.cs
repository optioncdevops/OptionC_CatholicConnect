namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the connect cards (Parish.ConnectCard, Parish.ConnectCardAudience and Parish.ConnectCardImage, script 094, decision P58): the card types,
    /// the name, link, content and footer, the roles a card is shown to, and the JPEG or PNG images of at most 2 MB (the background and the gallery images; the
    /// signatures and extensions are those of the banner images, ParishSettingLimits). The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class ConnectCardLimits
    {
        /// <summary>The type of a Page Card (Parish.ConnectCardType): content and a background.</summary>
        public const byte PageCardTypeId = 1;

        /// <summary>The type of a Link Card: a link and a background.</summary>
        public const byte LinkCardTypeId = 2;

        /// <summary>The type of a Quote Card: content, an optional footer and an optional background.</summary>
        public const byte QuoteCardTypeId = 6;

        /// <summary>The type of a Gallery Card: a background and at most MaxImages images.</summary>
        public const byte GalleryCardTypeId = 8;

        /// <summary>The longest card name (nvarchar(150)).</summary>
        public const int NameMaxLength = 150;

        /// <summary>The longest link (nvarchar(250)).</summary>
        public const int LinkMaxLength = 250;

        /// <summary>The longest content accepted (the column is nvarchar(max); the request is bounded).</summary>
        public const int ContentMaxLength = 20000;

        /// <summary>The longest footer (nvarchar(50)).</summary>
        public const int FooterMaxLength = 50;

        /// <summary>The most roles one card may be shown to.</summary>
        public const int RolesMax = 20;

        /// <summary>The most images of a Gallery Card (the procedure refuses the next one with -3).</summary>
        public const int MaxImages = 10;

        /// <summary>The largest image accepted (a background or a gallery image), in bytes (2 MB; it fits the int column SizeBytes).</summary>
        public const int MaxImageBytes = 2_097_152;

        /// <summary>The longest original file name stored with an image (nvarchar(255)).</summary>
        public const int OriginalFileNameMaxLength = 255;

        /// <summary>The longest stored file name of an image (nvarchar(100)); a GUID plus the extension.</summary>
        public const int StoredFileNameMaxLength = 100;

        /// <summary>The sort key of the name (the default).</summary>
        public const string SortByName = "name";

        /// <summary>The sort key of the first day.</summary>
        public const string SortByDateFrom = "dateFrom";

        /// <summary>The sort key of the card type.</summary>
        public const string SortByType = "type";

        /// <summary>The parameter size of an nvarchar(max) column (ADO.NET's -1).</summary>
        public const int UnboundedTextSize = -1;
    }
}
