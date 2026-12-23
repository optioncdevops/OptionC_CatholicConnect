namespace CatholicConnect.JobPortal.Infrastructure.Constants
{
    /// <summary>
    /// Field limits of the job post (script 691, README section 3.4), shared by the validators, the service and the parameter sizes of the repository (rule 0.20).
    /// </summary>
    public static class JobLimits
    {
        /// <summary>The longest job title (JobPortal.Job.Title).</summary>
        public const int TitleMaxLength = 150;

        /// <summary>The size of an nvarchar(max) parameter (rich text parts and the JSON lists).</summary>
        public const int SqlMaxSize = -1;

        /// <summary>The longest Curia office text (JobPortal.Job.CuriaOffice).</summary>
        public const int CuriaOfficeMaxLength = 150;

        /// <summary>The longest HTML of one rich text part of the description (about the role, responsibilities, qualifications, benefits), after sanitising.</summary>
        public const int RichTextMaxLength = 20000;

        /// <summary>The longest location (JobPortal.Job.Location).</summary>
        public const int LocationMaxLength = 200;

        /// <summary>The most openings of one job.</summary>
        public const int OpeningsMax = 999;

        /// <summary>The highest salary figure (decimal(18, 2) is wider; this keeps typing slips out).</summary>
        public const decimal SalaryMax = 99_999_999.99m;

        /// <summary>The precision of a salary figure (JobPortal.Job.SalaryFrom and SalaryTo are decimal(18, 2)).</summary>
        public const byte SalaryPrecision = 18;

        /// <summary>The scale of a salary figure (two decimals).</summary>
        public const byte SalaryScale = 2;

        /// <summary>The pattern of a currency code (ISO 4217: three capital letters).</summary>
        public const string CurrencyPattern = "^[A-Z]{3}$";

        /// <summary>The currency a job takes when none is chosen.</summary>
        public const string DefaultCurrency = "USD";

        /// <summary>The highest salary period (1 per hour, 2 per month, 3 per year).</summary>
        public const int SalaryPerMax = 3;

        /// <summary>The highest form mode of the résumé and the cover letter (1 Required, 2 Optional, 3 Hidden).</summary>
        public const int FieldModeMax = 3;

        /// <summary>The highest job state (1 Draft, 2 Scheduled, 3 Open, 4 Closed).</summary>
        public const int StateMax = 4;

        /// <summary>The longest contact name.</summary>
        public const int ContactNameMaxLength = 100;

        /// <summary>The longest contact e-mail.</summary>
        public const int ContactEmailMaxLength = 255;

        /// <summary>The longest contact phone.</summary>
        public const int ContactPhoneMaxLength = 20;

        /// <summary>The pattern of a contact phone: a US number of ten digits, with or without the country code 1 and the usual separators.</summary>
        public const string ContactPhonePattern = @"^(\+?1[-. ]?)?\(?[0-9]{3}\)?[-. ]?[0-9]{3}[-. ]?[0-9]{4}$";

        /// <summary>The longest link to the employer's application page (JobPortal.Job.ApplyUrl).</summary>
        public const int ApplyUrlMaxLength = 500;

        /// <summary>The most skills of one job (chosen from the fixed list by id, JP1c).</summary>
        public const int SkillsMax = 20;

        /// <summary>The most languages of one job.</summary>
        public const int LanguagesMax = 10;

        /// <summary>The longest language name (JobPortal.JobLanguage.Name).</summary>
        public const int LanguageMaxLength = 50;

        /// <summary>The most stated requirements of one job.</summary>
        public const int RequirementsMax = 20;

        /// <summary>The longest stated requirement (JobPortal.JobRequirement.Text).</summary>
        public const int RequirementMaxLength = 300;

        /// <summary>The longest stored file name (a server-chosen GUID name with its extension; JobPortal.Job.CoverFileName and DescriptionFileName).</summary>
        public const int StoredFileNameMaxLength = 100;

        /// <summary>The longest name of an uploaded file as the poster sent it (kept as JobPortal.Job.DescriptionFileTitle for the download).</summary>
        public const int UploadNameMaxLength = 150;

        /// <summary>How many hours "today" reaches back from UTC: the earliest calendar date anywhere is UTC minus 12 hours, the same rule as the procedure.</summary>
        public const int EarliestUtcOffsetHours = 12;

        /// <summary>The furthest a clock is from UTC, in minutes (UTC+14); the created-date search of My Jobs takes an offset within it.</summary>
        public const int UtcOffsetMinutesMax = 840;

        /// <summary>The sort column names the list accepts (the procedure's whitelist; anything else sorts by the creation date).</summary>
        public static readonly IReadOnlyCollection<string> SortColumns = ["Title", "ClosingDate", "State", "CreatedAt"];
    }

    /// <summary>
    /// Field limits of the employer profile (script 691), shared by the validators and the repository.
    /// </summary>
    public static class EmployerLimits
    {
        /// <summary>The longest HTML of the about text, after sanitising.</summary>
        public const int AboutMaxLength = 20000;

        /// <summary>The longest website (JobPortal.Employer.Website).</summary>
        public const int WebsiteMaxLength = 255;
    }

    /// <summary>
    /// The upload rules of decision JP-D21: images (cover photo, logo) JPEG, PNG or WebP up to 2 MB, the job-description file PDF up to 5 MB, each checked by its
    /// first bytes and its extension; the content types they are served with.
    /// </summary>
    public static class UploadLimits
    {
        /// <summary>The largest image, in bytes (2 MB).</summary>
        public const long ImageMaxBytes = 2 * 1024 * 1024;

        /// <summary>The largest PDF, in bytes (5 MB).</summary>
        public const long PdfMaxBytes = 5 * 1024 * 1024;

        /// <summary>How many first bytes are read to recognise a file (WebP needs 12).</summary>
        public const int SignatureLength = 12;

        /// <summary>Where WebpMarker starts in a WebP file (after RIFF and the four size bytes).</summary>
        public const int WebpMarkerOffset = 8;

        /// <summary>The extension of a PNG image.</summary>
        public const string PngExtension = ".png";

        /// <summary>The short extension of a JPEG image.</summary>
        public const string JpgExtension = ".jpg";

        /// <summary>The long extension of a JPEG image.</summary>
        public const string JpegExtension = ".jpeg";

        /// <summary>The extension of a WebP image.</summary>
        public const string WebpExtension = ".webp";

        /// <summary>The extension of a PDF document.</summary>
        public const string PdfExtension = ".pdf";

        /// <summary>The content type of a PNG image.</summary>
        public const string PngContentType = "image/png";

        /// <summary>The content type of a JPEG image.</summary>
        public const string JpegContentType = "image/jpeg";

        /// <summary>The content type of a WebP image.</summary>
        public const string WebpContentType = "image/webp";

        /// <summary>The content type of a PDF document.</summary>
        public const string PdfContentType = "application/pdf";

        /// <summary>Gets the bytes every PNG file starts with.</summary>
        public static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        /// <summary>Gets the bytes every JPEG file starts with.</summary>
        public static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

        /// <summary>Gets the bytes a WebP file starts with (RIFF; the bytes 8 to 11 are WebpMarker).</summary>
        public static ReadOnlySpan<byte> RiffSignature => "RIFF"u8;

        /// <summary>Gets the bytes 8 to 11 of a WebP file.</summary>
        public static ReadOnlySpan<byte> WebpMarker => "WEBP"u8;

        /// <summary>Gets the bytes every PDF file starts with.</summary>
        public static ReadOnlySpan<byte> PdfSignature => "%PDF-"u8;
    }
}
