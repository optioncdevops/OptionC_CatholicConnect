namespace CatholicConnect.Diocese.Infrastructure.Models.Output.DioceseSetting
{
    /// <summary>
    /// Output model of the settings of one diocese, mapped by Dapper from the first result set of Diocese.usp_DioceseSetting_Manage ActionId One.
    /// </summary>
    public class DioceseSettingResult
    {
        /// <summary>
        /// Gets or sets the diocese identifier.
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the diocese code, or null when it has none.
        /// </summary>
        public string? DioceseCode { get; set; }

        /// <summary>
        /// Gets or sets the diocese name.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the ids are generated from the prefixes.
        /// </summary>
        public bool IsAutoCode { get; set; }

        /// <summary>
        /// Gets or sets the Vicariate id prefix.
        /// </summary>
        public string? VicariatePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Parish id prefix.
        /// </summary>
        public string? ParishPrefix { get; set; }

        /// <summary>
        /// Gets or sets the Mission Parish id prefix.
        /// </summary>
        public string? MissionParishPrefix { get; set; }

        /// <summary>
        /// Gets or sets the Staff id prefix.
        /// </summary>
        public string? StaffPrefix { get; set; }

        /// <summary>
        /// Gets or sets the Google Calendar id.
        /// </summary>
        public string? GoogleCalendarId { get; set; }

        /// <summary>
        /// Gets or sets the Google Calendar url.
        /// </summary>
        public string? GoogleCalendarUrl { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the diocese has a logo file.
        /// </summary>
        public bool HasLogo { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the diocese has a digital signature file.
        /// </summary>
        public bool HasSignature { get; set; }
    }

    /// <summary>
    /// Output model of one banner row of the list on the General Settings page; the stored file name never leaves the service.
    /// </summary>
    public class BannerImageResult
    {
        /// <summary>
        /// Gets or sets the banner identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name the file was uploaded under.
        /// </summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the position of the banner.
        /// </summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// The settings of a diocese with its banners (the two result sets of ActionId One).
    /// </summary>
    public class DioceseSettingDetailResult
    {
        /// <summary>
        /// Gets or sets the settings.
        /// </summary>
        public DioceseSettingResult Setting { get; set; } = new();

        /// <summary>
        /// Gets or sets the banners by position.
        /// </summary>
        public List<BannerImageResult> Banners { get; set; } = [];
    }

    /// <summary>
    /// The branding of the signed-in user's diocese, read by every page of the portal (the header, the report prints, the dashboard banners): the logo itself and
    /// the banner list. Neither stored file name leaves the service; each banner image is fetched by its id.
    /// </summary>
    public class DioceseBrandingResult
    {
        /// <summary>
        /// Gets or sets the logo image (sent as base64), or null when the diocese has no logo or its file is missing.
        /// </summary>
        public byte[]? Logo { get; set; }

        /// <summary>
        /// Gets or sets the media type of the logo (image/png or image/jpeg), or null when there is no logo.
        /// </summary>
        public string? LogoContentType { get; set; }

        /// <summary>
        /// Gets or sets the banners by position (the images are fetched one by one through DioceseBranding/GetBanner).
        /// </summary>
        public List<BannerImageResult> Banners { get; set; } = [];
    }

    /// <summary>
    /// The time zone of the diocese (Diocese.usp_DioceseTimeZone_Manage ActionId 1).
    /// </summary>
    public class DioceseTimeZoneResult
    {
        /// <summary>
        /// Gets or sets the IANA time zone id, or null when none is configured yet.
        /// </summary>
        public string? TimeZoneId { get; set; }
    }
    /// <summary>
    /// The one-row outcome of a save or a banner insert: the code of <see cref="DioceseSettingSaveStatus"/>, or the new banner identifier.
    /// </summary>
    public class DioceseSettingSaveResult
    {
        /// <summary>
        /// Gets or sets the outcome: 1 done, 0 diocese not found, -3 too many banners, or, on a banner insert, the new banner identifier (a positive number).
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome of a banner delete, a logo save or a signature save: the code and the file the service must now remove.
    /// </summary>
    public class DioceseFileOutcomeResult: DioceseSettingSaveResult
    {
        /// <summary>
        /// Gets or sets the stored file name that was removed from the row (the deleted banner, or the replaced logo or signature), or null when there is none.
        /// </summary>
        public string? StoredFileName { get; set; }
    }

    /// <summary>
    /// The file names of one banner, for the image answer.
    /// </summary>
    public class BannerFileResult
    {
        /// <summary>
        /// Gets or sets the name the file is stored under.
        /// </summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name the file was uploaded under.
        /// </summary>
        public string OriginalFileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The stored file names of the logo and the digital signature, for the image answers.
    /// </summary>
    public class DioceseImageFilesResult
    {
        /// <summary>
        /// Gets or sets the stored logo file name, or null when there is none.
        /// </summary>
        public string? LogoFileName { get; set; }

        /// <summary>
        /// Gets or sets the stored signature file name, or null when there is none.
        /// </summary>
        public string? SignatureFileName { get; set; }
    }

    /// <summary>
    /// The codes of <see cref="DioceseSettingSaveResult.Result"/> that are not an identifier.
    /// </summary>
    public enum DioceseSettingSaveStatus
    {
        /// <summary>The diocese already has the most banners allowed.</summary>
        TooManyBanners = -3,

        /// <summary>The diocese, or the banner of the diocese, does not exist.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
