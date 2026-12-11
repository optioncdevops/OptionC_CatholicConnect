namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The editable columns of an adoration hour (staff, Prayer Content).
    /// </summary>
    public class AdorationHourBaseDTO
    {
        /// <summary>Gets or sets the day; only the date part is used.</summary>
        public DateTime? Date { get; set; }

        /// <summary>Gets or sets the hour the adoration starts, 0 to 23.</summary>
        public int StartHour { get; set; }

        /// <summary>Gets or sets the place of the adoration.</summary>
        public string? Location { get; set; }
    }

    /// <summary>
    /// Input of an adoration hour save: 0 adds every missing hour from StartHour to EndHour, above 0 moves or renames that hour.
    /// </summary>
    public class AdorationHourDTO: AdorationHourBaseDTO
    {
        /// <summary>Gets or sets the hour identifier; 0 when hours are being added.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the last hour of the range to add (0 to 23); null adds only StartHour. Ignored when an hour is changed.</summary>
        public int? EndHour { get; set; }
    }

    /// <summary>
    /// Query of the adoration hours list: paging, search on location, sort by date or hour.
    /// </summary>
    public class AdorationHourQueryDTO: PagedQueryDTO
    {
    }
}
