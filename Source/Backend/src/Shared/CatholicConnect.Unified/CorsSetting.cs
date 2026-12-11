namespace CatholicConnect.Unified
{
    /// <summary>
    /// The "Cors" settings section as a service reads it: the comma-separated list of sites (origins) the APIs trust (the same Cors:AllowOrigin value CorsExtension uses for the CORS policy).
    /// </summary>
    public class CorsSetting
    {
        /// <summary>Gets or sets the comma-separated origins, for example "https://event.newoptionc.com,https://other.example.org"; empty when none is configured.</summary>
        public string AllowOrigin { get; set; } = string.Empty;

        /// <summary>
        /// Gets the origins of AllowOrigin: split on commas, trimmed, without a trailing slash and without empty entries. A "*" entry is kept as it is and never equals a real origin.
        /// </summary>
        public IReadOnlyList<string> Origins => [.. AllowOrigin.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(origin => origin.TrimEnd('/'))];
    }
}
