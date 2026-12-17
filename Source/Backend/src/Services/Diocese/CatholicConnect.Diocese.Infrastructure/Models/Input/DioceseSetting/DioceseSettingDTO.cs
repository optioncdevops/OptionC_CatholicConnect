namespace CatholicConnect.Diocese.Infrastructure.Models.Input.DioceseSetting
{
    /// <summary>
    /// Input DTO of the General Settings form: the id format switch, the four prefixes (kept only for automatic ids) and the Google Calendar fields. The diocese
    /// and the audit columns are never part of the request. Bound from the JSON body of DioceseSettingController.SaveSetting.
    /// </summary>
    public class DioceseSettingDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether the vicariate, parish, mission parish and staff ids are generated from the prefixes (true) or typed by hand (false).
        /// </summary>
        public bool IsAutoCode { get; set; }

        /// <summary>
        /// Gets or sets the Vicariate id prefix (required for automatic ids, letters, digits and hyphens, at most 15 characters).
        /// </summary>
        public string? VicariatePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Parish id prefix (required for automatic ids, letters, digits and hyphens, at most 15 characters).
        /// </summary>
        public string? ParishPrefix { get; set; }

        /// <summary>
        /// Gets or sets the Mission Parish id prefix (required for automatic ids, letters, digits and hyphens, at most 15 characters).
        /// </summary>
        public string? MissionParishPrefix { get; set; }

        /// <summary>
        /// Gets or sets the Staff id prefix (required for automatic ids, letters, digits and hyphens, at most 15 characters).
        /// </summary>
        public string? StaffPrefix { get; set; }

        /// <summary>
        /// Gets or sets the Google Calendar id (optional, no spaces, at most 255 characters); stored and shown only, the integration is deferred.
        /// </summary>
        public string? GoogleCalendarId { get; set; }

        /// <summary>
        /// Gets or sets the Google Calendar url (optional, an absolute https address, at most 500 characters); stored and shown only, the integration is deferred.
        /// </summary>
        public string? GoogleCalendarUrl { get; set; }
    }

    /// <summary>
    /// The time zone of the diocese (DioceseSettingController.SaveTimeZone): one of the seven supported USA IANA ids.
    /// </summary>
    public class DioceseTimeZoneDTO
    {
        /// <summary>
        /// Gets or sets the IANA time zone id, for example America/Chicago.
        /// </summary>
        public string TimeZoneId { get; set; } = string.Empty;
    }

    /// <summary>
    /// Base of the image uploads of the General Settings page: one image file, PNG or JPEG. Bound from a multipart form; each upload has its own derived type so
    /// that its own size rule applies.
    /// </summary>
    public class DioceseImageDTO
    {
        /// <summary>
        /// Gets or sets the uploaded image.
        /// </summary>
        public IFormFile? Image { get; set; }
    }

    /// <summary>
    /// Input DTO of a banner upload (PNG or JPEG, at most 2 MB). Bound from the multipart form of DioceseSettingController.SaveBanner.
    /// </summary>
    public class DioceseBannerDTO: DioceseImageDTO
    {
    }

    /// <summary>
    /// Input DTO of the diocese logo upload (PNG or JPEG, at most 1 MB). Bound from the multipart form of DioceseSettingController.SaveLogo.
    /// </summary>
    public class DioceseLogoDTO: DioceseImageDTO
    {
    }

    /// <summary>
    /// Input DTO of the digital signature upload (PNG or JPEG, at most 1 MB). Bound from the multipart form of DioceseSettingController.SaveSignature.
    /// </summary>
    public class DioceseSignatureDTO: DioceseImageDTO
    {
    }
}
