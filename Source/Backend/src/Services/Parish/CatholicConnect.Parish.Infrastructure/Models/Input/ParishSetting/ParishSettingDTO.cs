namespace CatholicConnect.Parish.Infrastructure.Models.Input.ParishSetting
{
    /// <summary>
    /// Input DTO of the General Settings form: the code format switch, the nine prefixes (kept only for automatic codes) and the public registration
    /// switch. The parish and the audit columns are never part of the request. Bound from the JSON body of ParishSettingController.SaveSetting.
    /// </summary>
    public class ParishSettingDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether the family, member, staff and register codes are generated from the prefixes (true) or typed by hand (false).
        /// </summary>
        public bool IsAutomaticCode { get; set; }

        /// <summary>
        /// Gets or sets the Family Id prefix (required for automatic codes, at most 15 characters).
        /// </summary>
        public string? FamilyCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Member Id prefix (required for automatic codes, at most 15 characters).
        /// </summary>
        public string? MemberCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Staff Id prefix (required for automatic codes, at most 15 characters).
        /// </summary>
        public string? StaffCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Baptism register prefix (required for automatic codes, at most 5 characters).
        /// </summary>
        public string? BaptismCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Eucharist register prefix (required for automatic codes, at most 5 characters).
        /// </summary>
        public string? EucharistCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Confirmation register prefix (required for automatic codes, at most 5 characters).
        /// </summary>
        public string? ConfirmationCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Matrimony register prefix (required for automatic codes, at most 5 characters).
        /// </summary>
        public string? MatrimonyCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Anointing of the Sick register prefix (required for automatic codes, at most 5 characters).
        /// </summary>
        public string? AnointingCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Bereavement register prefix (required for automatic codes, at most 5 characters).
        /// </summary>
        public string? BereavementCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the public member registration link of the parish is enabled (dbo.Parish.IsMemberRegistrationEnabled).
        /// </summary>
        public bool IsMemberRegistrationEnabled { get; set; }
    }

    /// <summary>
    /// Input DTO of a banner upload: one image file (PNG or JPEG, at most 2 MB). Bound from the multipart form of ParishSettingController.SaveBanner.
    /// </summary>
    public class BannerDTO
    {
        /// <summary>
        /// Gets or sets the banner image.
        /// </summary>
        public IFormFile? Image { get; set; }
    }
}
