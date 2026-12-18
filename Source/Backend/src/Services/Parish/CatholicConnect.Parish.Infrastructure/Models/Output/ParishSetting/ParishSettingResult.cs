namespace CatholicConnect.Parish.Infrastructure.Models.Output.ParishSetting
{
    /// <summary>
    /// The settings of the signed-in user's parish (Parish.usp_ParishSetting_Manage ActionId 1, first result set): the parish, the code format switch,
    /// the prefixes and the public registration switch. A parish without a settings row answers automatic codes and no prefix.
    /// </summary>
    public class ParishSettingResult
    {
        /// <summary>
        /// Gets or sets the parish identifier.
        /// </summary>
        public int ParishId { get; set; }

        /// <summary>
        /// Gets or sets the parish code; empty for a code the migration generated (ParishPlaceLimits.MigratedCodePrefix), which no user sees.
        /// </summary>
        public string ParishCode
        {
            get;
            set => field = string.IsNullOrEmpty(value) || value.StartsWith(ParishPlaceLimits.MigratedCodePrefix, StringComparison.Ordinal) ? string.Empty : value;
        } = string.Empty;

        /// <summary>
        /// Gets or sets the parish name.
        /// </summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the codes are generated from the prefixes.
        /// </summary>
        public bool IsAutomaticCode { get; set; }

        /// <summary>
        /// Gets or sets the Family Id prefix.
        /// </summary>
        public string? FamilyCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Member Id prefix.
        /// </summary>
        public string? MemberCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Staff Id prefix.
        /// </summary>
        public string? StaffCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Baptism register prefix.
        /// </summary>
        public string? BaptismCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Eucharist register prefix.
        /// </summary>
        public string? EucharistCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Confirmation register prefix.
        /// </summary>
        public string? ConfirmationCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Matrimony register prefix.
        /// </summary>
        public string? MatrimonyCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Anointing of the Sick register prefix.
        /// </summary>
        public string? AnointingCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets the Bereavement register prefix.
        /// </summary>
        public string? BereavementCodePrefix { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the public member registration link is enabled.
        /// </summary>
        public bool IsMemberRegistrationEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Head of Family may update the family's contact and address (off for a parish without a settings row).
        /// </summary>
        public bool AllowFamilyHeadUpdate { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a member may update their own contact and photo (off for a parish without a settings row).
        /// </summary>
        public bool AllowMemberContactUpdate { get; set; }
    }

    /// <summary>
    /// One banner image of the parish as the page lists it (Parish.usp_ParishSetting_Manage ActionId 1, second result set): the identifier the image is
    /// fetched and deleted by, the name it was uploaded under and its position. The stored file name never leaves the server.
    /// </summary>
    public class BannerImageResult
    {
        /// <summary>
        /// Gets or sets the banner identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the file name the banner was uploaded under.
        /// </summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the position of the banner (1, 2, 3, ...).
        /// </summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// The answer of ParishSettingController.GetSetting: the settings and the banners of the parish in one call.
    /// </summary>
    public class ParishSettingDetailResult
    {
        /// <summary>
        /// Gets or sets the settings.
        /// </summary>
        public ParishSettingResult Setting { get; set; } = new();

        /// <summary>
        /// Gets or sets the banners by position.
        /// </summary>
        public List<BannerImageResult> Banners { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the save and add actions of Parish.usp_ParishSetting_Manage.
    /// </summary>
    public class ParishSettingSaveResult
    {
        /// <summary>
        /// Gets or sets the result: the new banner identifier after an add (positive), 1 after a save, or a ParishSettingSaveStatus (0 NotFound, -3 TooManyBanners).
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome row of the banner delete (Parish.usp_ParishSetting_Manage ActionId 4): the result and the stored file name the service removes.
    /// </summary>
    public class BannerDeleteResult: ParishSettingSaveResult
    {
        /// <summary>
        /// Gets or sets the stored file name of the deleted banner, or null when nothing was deleted.
        /// </summary>
        public string? StoredFileName { get; set; }
    }

    /// <summary>
    /// The file names of one banner (Parish.usp_ParishSetting_Manage ActionId 5), for the image answer.
    /// </summary>
    public class BannerFileResult
    {
        /// <summary>
        /// Gets or sets the name the file is stored under in the banner folder.
        /// </summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the file name the banner was uploaded under.
        /// </summary>
        public string OriginalFileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The result codes of the save, add and delete actions of Parish.usp_ParishSetting_Manage (an add returns the new id when positive).
    /// </summary>
    public enum ParishSettingSaveStatus
    {
        /// <summary>The parish already has the most banners allowed.</summary>
        TooManyBanners = -3,

        /// <summary>The parish, or the banner in the parish, does not exist.</summary>
        NotFound = 0,

        /// <summary>The settings were saved or the banner was deleted.</summary>
        Done = 1
    }
}
