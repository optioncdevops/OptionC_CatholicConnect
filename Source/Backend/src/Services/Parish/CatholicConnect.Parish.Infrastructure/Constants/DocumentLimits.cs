namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits and fixed values of the Document Library and the Documents Center (Parish.DocumentCategory, Parish.Document, Parish.DocumentFile and
    /// Parish.DocumentActivity, script 909): the column sizes, the access modes, the statuses, the activity types, the sort keys, the file size, the accepted
    /// extensions with their media types and the content signatures. The validators are authoritative and the frontend mirrors these values.
    /// </summary>
    public static class DocumentLimits
    {
        /// <summary>The longest category name (nvarchar(100)).</summary>
        public const int CategoryNameMaxLength = 100;

        /// <summary>The longest category description (nvarchar(250)).</summary>
        public const int CategoryDescriptionMaxLength = 250;

        /// <summary>The highest display order of a category (the lowest is 0).</summary>
        public const int CategorySortOrderMax = 999;

        /// <summary>The longest document title (nvarchar(150)).</summary>
        public const int TitleMaxLength = 150;

        /// <summary>The longest document description (nvarchar(500)).</summary>
        public const int DescriptionMaxLength = 500;

        /// <summary>The longest link of a Link document (nvarchar(500)).</summary>
        public const int LinkUrlMaxLength = 500;

        /// <summary>The longest keywords text (nvarchar(300)); searched, never shown.</summary>
        public const int KeywordsMaxLength = 300;

        /// <summary>The longest tag text (nvarchar(50)).</summary>
        public const int TagTextMaxLength = 50;

        /// <summary>The longest original file name kept for a download (nvarchar(260)).</summary>
        public const int OriginalFileNameMaxLength = 260;

        /// <summary>The longest stored file name (nvarchar(100)): a GUID plus the extension, chosen by the server.</summary>
        public const int StoredFileNameMaxLength = 100;

        /// <summary>The longest stored extension (varchar(10)), with its dot.</summary>
        public const int FileExtensionMaxLength = 10;

        /// <summary>The longest stored media type (varchar(100)).</summary>
        public const int ContentTypeMaxLength = 100;

        /// <summary>The longest file type filter of the Documents Center (varchar(10)).</summary>
        public const int FileTypeMaxLength = 10;

        /// <summary>The largest file accepted, in bytes (10 MB; it fits the int column SizeBytes).</summary>
        public const int MaxFileBytes = 10_485_760;

        /// <summary>The most published documents of a parish that may be featured (the procedure refuses the next one with -5).</summary>
        public const int MaxFeatured = 4;

        /// <summary>The access mode View Only: previewed in the browser, never downloaded; PDF, JPG or PNG files only.</summary>
        public const byte AccessModeViewOnly = 1;

        /// <summary>The access mode View And Download: previewed and downloaded; PDF, DOCX, XLSX, DOC, XLS, JPG or PNG files.</summary>
        public const byte AccessModeViewAndDownload = 2;

        /// <summary>The access mode Link: a link to a portal page (starting with /) or an https address, no file.</summary>
        public const byte AccessModeLink = 3;

        /// <summary>The status Draft: not shown to parishioners.</summary>
        public const byte StatusDraft = 1;

        /// <summary>The status Published: shown to parishioners while it is live (publish and expiry days, active category).</summary>
        public const byte StatusPublished = 2;

        /// <summary>The activity type of a preview (Parish.DocumentActivity.ActivityType).</summary>
        public const byte ActivityPreview = 1;

        /// <summary>The activity type of a download (Parish.DocumentActivity.ActivityType).</summary>
        public const byte ActivityDownload = 2;

        /// <summary>The start of a link to a portal page.</summary>
        public const string PortalLinkPrefix = "/";

        /// <summary>The start a link may not have: a protocol-relative address (//host) that leaves the portal.</summary>
        public const string ProtocolRelativePrefix = "//";

        /// <summary>The start of a link to an outside page (https only).</summary>
        public const string HttpsLinkPrefix = "https://";

        /// <summary>The category sort key of the name.</summary>
        public const string CategorySortByName = "name";

        /// <summary>The category sort key of the display order (the default).</summary>
        public const string CategorySortBySortOrder = "sortOrder";

        /// <summary>The category sort key of the number of documents.</summary>
        public const string CategorySortByDocuments = "documents";

        /// <summary>The category sort key of the status (active first).</summary>
        public const string CategorySortByStatus = "status";

        /// <summary>The library sort key of the title.</summary>
        public const string SortByTitle = "title";

        /// <summary>The library sort key of the category name.</summary>
        public const string SortByCategory = "category";

        /// <summary>The library sort key of the access mode.</summary>
        public const string SortByAccessMode = "accessMode";

        /// <summary>The library sort key of the status.</summary>
        public const string SortByStatus = "status";

        /// <summary>The library sort key of the last change (the default, newest first unless SortDescending is false and the key is given).</summary>
        public const string SortByUpdatedAt = "updatedAt";

        /// <summary>The library sort key of the publish day.</summary>
        public const string SortByPublishFrom = "publishFrom";

        /// <summary>The Documents Center sort key Relevant (the default): a title that starts with the search first, then the featured, then the newest.</summary>
        public const string CenterSortByRelevant = "relevant";

        /// <summary>The Documents Center sort key Newest: the last change, newest first.</summary>
        public const string CenterSortByNewest = "newest";

        /// <summary>The Documents Center sort key Title.</summary>
        public const string CenterSortByTitle = "title";

        /// <summary>The activity sort key of the date and time (the default, newest first unless SortDescending is false and the key is given).</summary>
        public const string ActivitySortByCreatedAt = "createdAt";

        /// <summary>The activity sort key of the user's name.</summary>
        public const string ActivitySortByUserName = "userName";

        /// <summary>The activity sort key of the activity type (Preview, Download).</summary>
        public const string ActivitySortByActivityType = "activityType";

        /// <summary>The activity report sort key of the previews (the default, most first unless SortDescending is false and the key is given).</summary>
        public const string ReportSortByPreviews = "previews";

        /// <summary>The activity report sort key of the downloads.</summary>
        public const string ReportSortByDownloads = "downloads";

        /// <summary>The activity report sort key of the distinct users.</summary>
        public const string ReportSortByUsers = "users";

        /// <summary>The activity report sort key of the last activity.</summary>
        public const string ReportSortByLastActivity = "lastActivity";

        /// <summary>The expiring documents sort key of the expiry day (the default, soonest first).</summary>
        public const string ExpiringSortByExpireOn = "expireOn";

        /// <summary>The longest period of the activity report, in days (StartDate to EndDate, both included).</summary>
        public const int ReportMaxDays = 366;

        /// <summary>The longest notification title (Parish.Notification.Title).</summary>
        public const int NotificationTitleMaxLength = 200;

        /// <summary>The Documents Center file type filter of PDF files.</summary>
        public const string FileTypePdf = "pdf";

        /// <summary>The Documents Center file type filter of Word files (DOC, DOCX).</summary>
        public const string FileTypeWord = "word";

        /// <summary>The Documents Center file type filter of Excel files (XLS, XLSX).</summary>
        public const string FileTypeExcel = "excel";

        /// <summary>The Documents Center file type filter of images (JPG, PNG).</summary>
        public const string FileTypeImage = "image";

        /// <summary>The extension of a PDF file.</summary>
        public const string PdfExtension = ".pdf";

        /// <summary>The extension of a Word document (Office Open XML, a zip package).</summary>
        public const string DocxExtension = ".docx";

        /// <summary>The extension of an Excel workbook (Office Open XML, a zip package).</summary>
        public const string XlsxExtension = ".xlsx";

        /// <summary>The extension of a Word 97-2003 document (an OLE compound file).</summary>
        public const string DocExtension = ".doc";

        /// <summary>The extension of an Excel 97-2003 workbook (an OLE compound file).</summary>
        public const string XlsExtension = ".xls";

        /// <summary>The extension a JPEG image is stored with.</summary>
        public const string JpgExtension = ".jpg";

        /// <summary>The other extension a JPEG image may be uploaded with (stored as .jpg).</summary>
        public const string JpegExtension = ".jpeg";

        /// <summary>The extension of a PNG image.</summary>
        public const string PngExtension = ".png";

        /// <summary>The media type of a PDF file.</summary>
        public const string PdfContentType = "application/pdf";

        /// <summary>The media type of a DOCX file.</summary>
        public const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

        /// <summary>The media type of an XLSX file.</summary>
        public const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        /// <summary>The media type of a DOC file.</summary>
        public const string DocContentType = "application/msword";

        /// <summary>The media type of an XLS file.</summary>
        public const string XlsContentType = "application/vnd.ms-excel";

        /// <summary>The media type of a JPEG image.</summary>
        public const string JpegContentType = "image/jpeg";

        /// <summary>The media type of a PNG image.</summary>
        public const string PngContentType = "image/png";

        /// <summary>The number of first bytes read to recognise a file (the longest signature, the OLE one).</summary>
        public const int SignatureLength = 8;

        /// <summary>Gets the first bytes of a PDF file ("%PDF-").</summary>
        public static ReadOnlySpan<byte> PdfSignature => [0x25, 0x50, 0x44, 0x46, 0x2D];

        /// <summary>Gets the first bytes of a PNG image.</summary>
        public static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        /// <summary>Gets the first bytes of a JPEG image.</summary>
        public static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

        /// <summary>Gets the first bytes of a zip package ("PK", 3, 4): a DOCX or an XLSX file is one.</summary>
        public static ReadOnlySpan<byte> ZipSignature => [0x50, 0x4B, 0x03, 0x04];

        /// <summary>Gets the first bytes of an OLE compound file: a DOC or an XLS file is one.</summary>
        public static ReadOnlySpan<byte> OleSignature => [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

        /// <summary>Gets the extensions a View Only document accepts (a JPEG may also come as .jpeg).</summary>
        public static IReadOnlyList<string> ViewOnlyExtensions { get; } = [PdfExtension, JpgExtension, JpegExtension, PngExtension];

        /// <summary>Gets the extensions a View And Download document accepts (a JPEG may also come as .jpeg).</summary>
        public static IReadOnlyList<string> ViewAndDownloadExtensions { get; } = [PdfExtension, DocxExtension, XlsxExtension, DocExtension, XlsExtension, JpgExtension, JpegExtension, PngExtension];

        /// <summary>The access mode Online Form (phase DC3): no file and no link; the parishioners fill in the form's fields in the Documents Center.</summary>
        public const byte AccessModeOnlineForm = 4;

        /// <summary>The audience All Parishioners (phase DC3, the default): every parishioner of the parish sees the document.</summary>
        public const byte AudienceAllParishioners = 1;

        /// <summary>The audience Selected Families (phase DC3): only the users whose family (their member row in the parish) is one of the chosen families.</summary>
        public const byte AudienceSelectedFamilies = 2;

        /// <summary>The most families one Selected Families document may name.</summary>
        public const int MaxAudienceFamilies = 500;

        /// <summary>The longest AcroForm field name kept in a field map (Parish.DocumentFieldMap.FieldName, nvarchar(200)).</summary>
        public const int FieldNameMaxLength = 200;

        /// <summary>The longest personalisation data key (Parish.DocumentFieldMap.DataKey, varchar(40)).</summary>
        public const int DataKeyMaxLength = 40;

        /// <summary>The most fields one field map may fill.</summary>
        public const int MaxMappedFields = 200;

        /// <summary>The PDF field type of a text field (the only type a personalised PDF fills).</summary>
        public const string PdfFieldText = "Text";

        /// <summary>The PDF field type of a check box.</summary>
        public const string PdfFieldCheckBox = "CheckBox";

        /// <summary>The PDF field type of a group of radio buttons.</summary>
        public const string PdfFieldRadioButton = "RadioButton";

        /// <summary>The PDF field type of a combo box.</summary>
        public const string PdfFieldComboBox = "ComboBox";

        /// <summary>The PDF field type of a list box.</summary>
        public const string PdfFieldListBox = "ListBox";

        /// <summary>The PDF field type of a signature field.</summary>
        public const string PdfFieldSignature = "Signature";

        /// <summary>The PDF field type of a push button.</summary>
        public const string PdfFieldPushButton = "PushButton";

        /// <summary>The PDF field type of any other field.</summary>
        public const string PdfFieldOther = "Other";
    }
}
