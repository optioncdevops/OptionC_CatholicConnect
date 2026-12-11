namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// One liturgical day row of the staff list.
    /// </summary>
    public class LiturgicalDayListResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the date.</summary>
        public DateTime DayDate { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the short name.</summary>
        public string ShortName { get; set; } = string.Empty;

        /// <summary>Gets or sets the season.</summary>
        public string Season { get; set; } = string.Empty;

        /// <summary>Gets or sets the colour.</summary>
        public string Colour { get; set; } = string.Empty;

        /// <summary>Gets or sets the quote.</summary>
        public string Quote { get; set; } = string.Empty;

        /// <summary>Gets or sets the quote source.</summary>
        public string QuoteSource { get; set; } = string.Empty;

        /// <summary>Gets or sets the details line.</summary>
        public string Details { get; set; } = string.Empty;
    }
}
