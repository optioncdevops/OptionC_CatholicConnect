namespace CatholicConnect.Parish.Infrastructure.Models.Output.ParishProfile
{
    /// <summary>
    /// An identifier and a name: one entry of a select of the parish profile form (a vicariate, a pastor, a clergy candidate).
    /// </summary>
    public class LookupResult
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The parish of the signed-in user (Parish.usp_ParishProfile_Manage ActionId 1, first result set): the details with the names of the diocese,
    /// vicariate, pastor, state and country, whether a logo is stored and the number of mission parishes. The stored logo file name never leaves the server.
    /// </summary>
    public class ParishProfileResult
    {
        /// <summary>
        /// Gets or sets the parish identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the code (read only on the portal); empty for a code the migration generated (ParishPlaceLimits.MigratedCodePrefix), which no user sees.
        /// </summary>
        public string Code
        {
            get;
            set => field = string.IsNullOrEmpty(value) || value.StartsWith(ParishPlaceLimits.MigratedCodePrefix, StringComparison.Ordinal) ? string.Empty : value;
        } = string.Empty;

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the patron.
        /// </summary>
        public string Patron { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the diocese identifier.
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the diocese name.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the vicariate identifier.
        /// </summary>
        public int? VicariateId { get; set; }

        /// <summary>
        /// Gets or sets the vicariate name.
        /// </summary>
        public string? VicariateName { get; set; }

        /// <summary>
        /// Gets or sets the pastor identifier.
        /// </summary>
        public int? PastorId { get; set; }

        /// <summary>
        /// Gets or sets the pastor's name.
        /// </summary>
        public string? PastorName { get; set; }

        /// <summary>
        /// Gets or sets the start date.
        /// </summary>
        public DateTime StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the first address line.
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the second address line.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state identifier.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the state name.
        /// </summary>
        public string? StateName { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country identifier.
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the country name.
        /// </summary>
        public string CountryName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the landline.
        /// </summary>
        public string? Landline { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the website.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the landmark.
        /// </summary>
        public string? Landmark { get; set; }

        /// <summary>
        /// Gets or sets the history.
        /// </summary>
        public string? History { get; set; }

        /// <summary>
        /// Gets or sets the notes.
        /// </summary>
        public string? Notes { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a logo is stored (the page fetches it through GetLogo).
        /// </summary>
        public bool HasLogo { get; set; }

        /// <summary>
        /// Gets or sets the number of mission parishes.
        /// </summary>
        public int MissionParishCount { get; set; }
    }

    /// <summary>
    /// One member of the parish clergy (the parish priest, a pastor, an associate pastor, an assistant pastor): the profile's clergy block, the Our Pastors page
    /// and the clergy of the 360 View.
    /// </summary>
    public class ParishClergyResult
    {
        /// <summary>
        /// Gets or sets the user identifier.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role (6 Pastor, 11 Associate Pastor, 12 Assistant Pastor); the parish priest is role 6 with IsParishPriest set.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the role name as the pages show it: "Parish Priest" for the parish priest, otherwise the role name ("Pastor", "Associate Pastor", "Assistant Pastor").
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the person is the parish priest (dbo.Parish.PastorId) rather than a clergy row.
        /// </summary>
        public bool IsParishPriest { get; set; }
    }

    /// <summary>
    /// One mission parish of the parish as the profile lists it (Parish.usp_ParishProfile_Manage ActionId 1, third result set).
    /// </summary>
    public class MissionParishLinkResult
    {
        /// <summary>
        /// Gets or sets the mission parish identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the code; empty for a code the migration generated (ParishPlaceLimits.MigratedCodePrefix), which no user sees.
        /// </summary>
        public string Code
        {
            get;
            set => field = string.IsNullOrEmpty(value) || value.StartsWith(ParishPlaceLimits.MigratedCodePrefix, StringComparison.Ordinal) ? string.Empty : value;
        } = string.Empty;

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the patron.
        /// </summary>
        public string Patron { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of ParishProfileController.GetProfile: the parish, its clergy, its mission parishes, its office timings (script 888) and, for the redesigned
    /// Parish page (script 890), its mass schedule, active ministries and active staff in one call. The last three reuse the rows of My Parish Profile.
    /// </summary>
    public class ParishProfileDetailResult
    {
        /// <summary>
        /// Gets or sets the parish.
        /// </summary>
        public ParishProfileResult Parish { get; set; } = new();

        /// <summary>
        /// Gets or sets the clergy (the parish priest first, then the pastors, associate and assistant pastors).
        /// </summary>
        public List<ParishClergyResult> Clergy { get; set; } = [];

        /// <summary>
        /// Gets or sets the mission parishes by name.
        /// </summary>
        public List<MissionParishLinkResult> MissionParishes { get; set; } = [];

        /// <summary>
        /// Gets or sets the office periods of the parish by day and time (result set 4, script 888; kept on Worship Settings, script 887).
        /// </summary>
        public List<OfficeTimingResult> OfficeTimings { get; set; } = [];

        /// <summary>
        /// Gets or sets the mass schedule of the parish church, one row per time (result set 5, script 890).
        /// </summary>
        public List<ParishProfileMassResult> MassSchedule { get; set; } = [];

        /// <summary>
        /// Gets or sets the active ministries (result set 6, script 890).
        /// </summary>
        public List<ParishProfileMinistryResult> Ministries { get; set; } = [];

        /// <summary>
        /// Gets or sets the active staff with the contact e-mail only (result set 7, script 890).
        /// </summary>
        public List<ParishProfileStaffResult> Staff { get; set; } = [];

        /// <summary>
        /// Gets or sets the pastor message of the parish (result set 8, script 893; kept on the Pastor Message page), or null when none is saved or it is blank.
        /// </summary>
        public PastorMessageResult? PastorMessage { get; set; }
    }

    /// <summary>
    /// The lists of the parish profile edit form (Parish.usp_ParishProfile_Manage ActionId 3).
    /// </summary>
    public class ParishProfileOptionsResult
    {
        /// <summary>
        /// Gets or sets the vicariates of the diocese.
        /// </summary>
        public List<LookupResult> Vicariates { get; set; } = [];

        /// <summary>
        /// Gets or sets the pastor candidates of the Parish Priest and the Pastors selects (Pastor-role users of the diocese who serve no other parish).
        /// </summary>
        public List<LookupResult> Pastors { get; set; } = [];

        /// <summary>
        /// Gets or sets the clergy candidates (Pastor, Associate Pastor and Assistant Pastor users of the diocese).
        /// </summary>
        public List<LookupResult> Clergy { get; set; } = [];

        /// <summary>
        /// Gets or sets the active countries with whether they have states.
        /// </summary>
        public List<ProfileCountryOptionResult> Countries { get; set; } = [];

        /// <summary>
        /// Gets or sets the active states with their country.
        /// </summary>
        public List<ProfileStateOptionResult> States { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the parish profile update (Parish.usp_ParishProfile_Manage ActionId 2): the result and the logo file the service removes.
    /// </summary>
    public class ParishProfileSaveResult
    {
        /// <summary>
        /// Gets or sets the result: a ParishSaveStatus.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the stored file name of the logo that was replaced or removed, or null.
        /// </summary>
        public string? PreviousLogoFileName { get; set; }
    }

    /// <summary>
    /// The result codes of the parish profile update.
    /// </summary>
    public enum ParishSaveStatus
    {
        /// <summary>The e-mail address is used by another parish or mission parish.</summary>
        EmailExists = -97,

        /// <summary>The country has states and none was chosen.</summary>
        StateRequired = -8,

        /// <summary>The state does not belong to the country.</summary>
        StateNotInCountry = -6,

        /// <summary>The vicariate is not one of the diocese.</summary>
        VicariateInvalid = -5,

        /// <summary>The parish priest is also chosen as a pastor, associate pastor or assistant pastor.</summary>
        ParishPriestInClergy = -4,

        /// <summary>A person is chosen in two of the Pastors, Associate Pastors and Assistant Pastors lists.</summary>
        ClergyInTwoLists = -3,

        /// <summary>The parish priest, a pastor or a clergy member is not a valid priest of the diocese, or the parish priest or a pastor serves another parish.</summary>
        ClergyInvalid = -2,

        /// <summary>The parish does not exist.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }

    /// <summary>
    /// The identifier and name the ministry and staff lists of the Parish Profile share.
    /// </summary>
    public class ParishProfileItemResult
    {
        /// <summary>Gets or sets the identifier (the user for a person, the ministry for a ministry).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One active ministry of the parish (Parish.usp_ParishProfile_Manage).
    /// </summary>
    public class ParishProfileMinistryResult: ParishProfileItemResult
    {
        /// <summary>Gets or sets the kind (1 association, 2 council, 4 community).</summary>
        public byte Kind { get; set; }
    }

    /// <summary>
    /// One active staff member of the parish (Parish.usp_ParishProfile_Manage): the name, the role as the designation and the contact e-mail (never the sign-in e-mail).
    /// </summary>
    public class ParishProfileStaffResult: ParishProfileItemResult
    {
        /// <summary>Gets or sets the designation (the primary role), or null.</summary>
        public string? Designation { get; set; }

        /// <summary>Gets or sets the contact e-mail, or null.</summary>
        public string? Email { get; set; }
    }

    /// <summary>
    /// One time of the mass schedule of the parish church (Parish.usp_ParishProfile_Manage): the recurring schedules and the dated ones from today.
    /// </summary>
    public class ParishProfileMassResult
    {
        /// <summary>Gets or sets the identifier of the time row.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the mass type.</summary>
        public byte TypeId { get; set; }

        /// <summary>Gets or sets the mass type name.</summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the days of a recurring schedule ("Sunday, Monday"), or null.</summary>
        public string? Days { get; set; }

        /// <summary>Gets or sets the date of a dated schedule, or null.</summary>
        public DateTime? ScheduleDate { get; set; }

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the start time.</summary>
        public TimeSpan StartsAt { get; set; }

        /// <summary>Gets or sets the place.</summary>
        public string PlaceName { get; set; } = string.Empty;

        /// <summary>Gets or sets the language.</summary>
        public string LanguageName { get; set; } = string.Empty;

        /// <summary>Gets or sets the note, or null.</summary>
        public string? Note { get; set; }
    }
}
