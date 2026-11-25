namespace CatholicConnect.Congregation.Infrastructure.Models.Output.Lookup
{
    /// <summary>
    /// One row of a fixed lookup for a select (a house type).
    /// </summary>
    public class LookupOptionResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }
}
