namespace CatholicConnect.Donor.Infrastructure.Models.Output.Lookup
{
    /// <summary>
    /// One option of a look-up list (Donor.usp_Lookup_Get): a state, a country or a relation type.
    /// </summary>
    public class LookupResult
    {
        /// <summary>
        /// Gets or sets the identifier the forms send back (dbo.States_Full.ID, dbo.Countries.ID or dbo.RelationTypes.RelationId).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name shown (state name, country name or relation type).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the code: the state abbreviation (the value the organisation form stores), the country code, or empty for a relation type.
        /// </summary>
        public string Code { get; set; } = string.Empty;
    }
}
