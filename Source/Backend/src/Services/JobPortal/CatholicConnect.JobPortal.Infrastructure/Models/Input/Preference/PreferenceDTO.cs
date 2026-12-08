namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Preference
{
    /// <summary>
    /// One Place I Would Work (phase JP3, D3-8): a diocese, deanery (vicariate) or parish by kind and id. Serialised into the @Places JSON with these property
    /// names (usp_Preference_Manage 2 reads $.Kind and $.Id).
    /// </summary>
    public class PreferencePlaceDTO
    {
        /// <summary>
        /// Gets or sets the kind of place (AudienceKind 1 diocese, 2 vicariate, 3 parish).
        /// </summary>
        public int Kind { get; set; }

        /// <summary>
        /// Gets or sets the place id (dbo.Diocese, dbo.Vicariate or dbo.Parish).
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of PreferenceController.SavePreferences: the whole preference set, which replaces the stored one.
    /// </summary>
    public class PreferencesDTO
    {
        /// <summary>
        /// Gets or sets the employment type ids (JobPortal.EmploymentType), each once.
        /// </summary>
        public List<int>? EmploymentTypeIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the workplace type ids (JobPortal.WorkplaceType), each once.
        /// </summary>
        public List<int>? WorkplaceTypeIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the Places I Would Work: at most PreferenceLimits.PlacesMax, each once.
        /// </summary>
        public List<PreferencePlaceDTO>? Places { get; set; } = [];

        /// <summary>
        /// Gets or sets a value indicating whether the seeker is Open to Work (adults only).
        /// </summary>
        public bool OpenToWork { get; set; }

        /// <summary>
        /// Writes the employment type ids as the @EmploymentTypeIds JSON array.
        /// </summary>
        /// <returns>The JSON array.</returns>
        public string EmploymentTypesJson()
        {
            return JsonSerializer.Serialize(EmploymentTypeIds ?? []);
        }

        /// <summary>
        /// Writes the workplace type ids as the @WorkplaceTypeIds JSON array.
        /// </summary>
        /// <returns>The JSON array.</returns>
        public string WorkplaceTypesJson()
        {
            return JsonSerializer.Serialize(WorkplaceTypeIds ?? []);
        }

        /// <summary>
        /// Writes the places as the @Places JSON array (the property names of PreferencePlaceDTO: Kind, Id).
        /// </summary>
        /// <returns>The JSON array.</returns>
        public string PlacesJson()
        {
            return JsonSerializer.Serialize(Places ?? []);
        }
    }

    /// <summary>
    /// Query of PreferenceController.GetPreferencePlaces, the place picker of Job Preferences (D3-8): the same query as the JP2 audience picker (paging and
    /// name-prefix search of PagedQueryDTO, the kind of place and an optional diocese; always sorted by name, then id), inherited from AudiencePlaceQueryDTO.
    /// </summary>
    public class PreferencePlaceQueryDTO: AudiencePlaceQueryDTO
    {
    }
}
