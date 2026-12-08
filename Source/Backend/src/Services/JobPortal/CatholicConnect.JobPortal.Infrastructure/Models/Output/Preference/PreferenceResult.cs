namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Preference
{
    /// <summary>
    /// One Place I Would Work, or one row of the place picker (usp_Preference_Manage 1 and 3): kind, id, name and where it belongs.
    /// </summary>
    public class PreferencePlaceResult
    {
        /// <summary>Gets or sets the kind of place (AudienceKind 1 diocese, 2 vicariate, 3 parish).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the place id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name of the place.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets where the place belongs: the diocese of a vicariate, "vicariate, diocese" of a parish, or null.</summary>
        public string? ParentName { get; set; }
    }

    /// <summary>
    /// The flags of the preference set (the first result set of usp_Preference_Manage 1).
    /// </summary>
    public class PreferenceFlagsResult
    {
        /// <summary>Gets or sets a value indicating whether the seeker is Open to Work (always false for an account that is not adult).</summary>
        public bool OpenToWork { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is adult.</summary>
        public bool IsAdult { get; set; }
    }

    /// <summary>
    /// The options of the Job Preferences form.
    /// </summary>
    public class PreferenceOptionsResult
    {
        /// <summary>Gets or sets the employment types.</summary>
        public List<OptionResult> EmploymentTypes { get; set; } = [];

        /// <summary>Gets or sets the workplace types.</summary>
        public List<OptionResult> WorkplaceTypes { get; set; } = [];
    }

    /// <summary>
    /// Job Preferences (PreferenceController.GetPreferences, PHASE.md JP3 section 3): the flags (Open to Work, adult) of PreferenceFlagsResult, the lists and the
    /// options.
    /// </summary>
    public class PreferencesResult: PreferenceFlagsResult
    {
        /// <summary>Gets or sets the chosen employment type ids.</summary>
        public List<int> EmploymentTypeIds { get; set; } = [];

        /// <summary>Gets or sets the chosen workplace type ids.</summary>
        public List<int> WorkplaceTypeIds { get; set; } = [];

        /// <summary>Gets or sets the Places I Would Work.</summary>
        public List<PreferencePlaceResult> Places { get; set; } = [];

        /// <summary>Gets or sets the options of the form.</summary>
        public PreferenceOptionsResult Options { get; set; } = new();
    }
}
