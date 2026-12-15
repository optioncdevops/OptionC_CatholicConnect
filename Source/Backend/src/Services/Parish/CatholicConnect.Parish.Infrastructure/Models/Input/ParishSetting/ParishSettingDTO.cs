namespace CatholicConnect.Parish.Infrastructure.Models.Input.ParishSetting
{
    /// <summary>
    /// Input DTO of the General Settings form: the code format switch, the nine prefixes (all optional, kept only for automatic codes) and the two
    /// Member Portal switches; the public registration switch is saved on New Registrations (RegistrationController.SetRegistrationLink, script 892).
    /// The parish and the audit columns are never part of the request. Bound from the JSON body of ParishSettingController.SaveSetting.
    /// </summary>
    public class ParishSettingDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether the family, member, staff and register codes are generated from the prefixes (true) or typed by hand (false).
        /// </summary>
        public bool IsAutomaticCode { get; set; }

        /// <summary>
        /// Gets or sets the Family Id prefix (optional: empty means the id is the number alone; used only for automatic codes, at most 15 characters).
        /// </summary>
        public string? FamilyCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Member Id prefix (optional: empty means the id is the number alone; used only for automatic codes, at most 15 characters).
        /// </summary>
        public string? MemberCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Staff Id prefix (optional: empty means the id is the number alone; used only for automatic codes, at most 15 characters).
        /// </summary>
        public string? StaffCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Baptism register prefix (optional: empty means the entry id is the number alone; used only for automatic codes, at most 5 characters).
        /// </summary>
        public string? BaptismCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Eucharist register prefix (optional: empty means the entry id is the number alone; used only for automatic codes, at most 5 characters).
        /// </summary>
        public string? EucharistCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Confirmation register prefix (optional: empty means the entry id is the number alone; used only for automatic codes, at most 5 characters).
        /// </summary>
        public string? ConfirmationCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Matrimony register prefix (optional: empty means the entry id is the number alone; used only for automatic codes, at most 5 characters).
        /// </summary>
        public string? MatrimonyCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Anointing of the Sick register prefix (optional: empty means the entry id is the number alone; used only for automatic codes, at most 5 characters).
        /// </summary>
        public string? AnointingCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Bereavement register prefix (optional: empty means the entry id is the number alone; used only for automatic codes, at most 5 characters).
        /// </summary>
        public string? BereavementCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Head of Family may update the family's home phone, e-mail and address from Family Profile
        /// (Parish.ParishSetting.AllowFamilyHeadUpdate, script 885).
        /// </summary>
        public bool AllowFamilyHeadUpdate { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a member may update their own mobile number, e-mail and photo from My Profile
        /// (Parish.ParishSetting.AllowMemberContactUpdate, script 885).
        /// </summary>
        public bool AllowMemberContactUpdate { get; set; }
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
