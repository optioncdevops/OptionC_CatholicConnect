namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The editable columns of a liturgical day the parish enters (staff, Prayer Content); it replaces the church-wide row of the same date.
    /// </summary>
    public class LiturgicalDayBaseDTO
    {
        /// <summary>Gets or sets the date; only the date part is used.</summary>
        public DateTime? DayDate { get; set; }

        /// <summary>Gets or sets the title (the feast).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the short name shown in the page header.</summary>
        public string? ShortName { get; set; }

        /// <summary>Gets or sets the season, for example "Advent, Week 2".</summary>
        public string? Season { get; set; }

        /// <summary>Gets or sets the liturgical colour.</summary>
        public string? Colour { get; set; }

        /// <summary>Gets or sets the quote of the day.</summary>
        public string? Quote { get; set; }

        /// <summary>Gets or sets the source of the quote.</summary>
        public string? QuoteSource { get; set; }

        /// <summary>Gets or sets the details line, for example the Mass times.</summary>
        public string? Details { get; set; }
    }

    /// <summary>
    /// Input of a liturgical day save: 0 adds, above 0 changes.
    /// </summary>
    public class LiturgicalDayDTO: LiturgicalDayBaseDTO
    {
        /// <summary>Gets or sets the liturgical day identifier; 0 when a day is being added.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the liturgical days list: paging, search on title, season and short name, sort by date or title.
    /// </summary>
    public class LiturgicalDayQueryDTO: PagedQueryDTO
    {
    }
}
