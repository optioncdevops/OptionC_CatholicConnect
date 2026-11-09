namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Lookup
{
    /// <summary>
    /// One entry of a form list (a person, a country): its identifier and the text shown. Mapped by Dapper from the options procedures.
    /// </summary>
    public class LookupResult
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the text shown in the list.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// A state of the state list, with the country it belongs to so the form can filter it by the chosen country.
    /// </summary>
    public class StateLookupResult: LookupResult
    {
        /// <summary>
        /// Gets or sets the country of the state.
        /// </summary>
        public int CountryId { get; set; }
    }

    /// <summary>
    /// Whether the diocese generates the codes of a kind of record (Diocese.DioceseSetting.IsAutoCode) and the prefix it uses; the form hides
    /// the Id field when the server generates it.
    /// </summary>
    public class CodeSettingResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the server generates the codes.
        /// </summary>
        public bool IsAutoCode { get; set; }

        /// <summary>
        /// Gets or sets the prefix of generated codes, or null.
        /// </summary>
        public string? Prefix { get; set; }
    }
}
