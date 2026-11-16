namespace CatholicConnect.Parish.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// One mailing label (Parish.usp_Report_MailingLabel): the addressee and, for a format with the address, the address lines.
    /// </summary>
    public class MailingLabelResult
    {
        /// <summary>Gets or sets the identifier of the family, member, user or religious person of the label.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the addressee ("To the Smith Family", "John Smith", "Smith").</summary>
        public string AddressTo { get; set; } = string.Empty;

        /// <summary>Gets or sets the first address line, or null.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets "City, State Zip", or null.</summary>
        public string? CityLine { get; set; }

        /// <summary>Gets or sets the country, only when it is not the parish's country, or null.</summary>
        public string? CountryName { get; set; }
    }
}
