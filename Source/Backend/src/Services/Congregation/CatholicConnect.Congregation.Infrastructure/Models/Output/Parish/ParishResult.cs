namespace CatholicConnect.Congregation.Infrastructure.Models.Output.Parish
{
    /// <summary>
    /// A parish for a picker: the identifier, the name and the city.
    /// </summary>
    public class ParishOptionResult: LookupOptionResult
    {
        /// <summary>Gets or sets the city of the parish, or null.</summary>
        public string? City { get; set; }
    }

    /// <summary>
    /// A row of Parish/GetParishes (Congregation.usp_Parish_Manage ActionId 1): the Diocese parish link plus the diocese and the approval of decision RC19.
    /// </summary>
    public class ParishResult: CongregationParishListResult
    {
        /// <summary>Gets or sets the diocese of the presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }
}
