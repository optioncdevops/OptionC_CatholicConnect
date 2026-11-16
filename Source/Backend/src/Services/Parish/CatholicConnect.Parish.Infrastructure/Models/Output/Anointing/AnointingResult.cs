namespace CatholicConnect.Parish.Infrastructure.Models.Output.Anointing
{
    /// <summary>
    /// One row of the anointing of the sick list (Parish.usp_AnointingOfTheSick_Manage ActionId 5): the shared list columns, the date, the location, the place and
    /// the date of the Mass.
    /// </summary>
    public class AnointingListResult: SacramentListResult
    {
        /// <summary>Gets or sets the date of the anointing.</summary>
        public DateTime AnointingDate { get; set; }

        /// <summary>Gets or sets the parish or the hospital, or null.</summary>
        public string? Location { get; set; }

        /// <summary>Gets or sets the place of the anointing.</summary>
        public string Place { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the Mass, or null.</summary>
        public DateTime? MassDate { get; set; }
    }

    /// <summary>
    /// One anointing of the sick entry read whole (Parish.usp_AnointingOfTheSick_Manage ActionId 4).
    /// </summary>
    public class AnointingResult: SacramentEntryResult
    {
        /// <summary>Gets or sets the date of the anointing.</summary>
        public DateTime AnointingDate { get; set; }

        /// <summary>Gets or sets the parish or the hospital, or null.</summary>
        public string? Location { get; set; }

        /// <summary>Gets or sets the date of the Mass, or null.</summary>
        public DateTime? MassDate { get; set; }
    }
}
