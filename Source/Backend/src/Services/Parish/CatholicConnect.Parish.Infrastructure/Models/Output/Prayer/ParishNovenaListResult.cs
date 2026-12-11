namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// One novena row of the staff list.
    /// </summary>
    public class ParishNovenaListResult
    {
        /// <summary>Gets or sets the novena identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the last day.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets the prayer.</summary>
        public string Prayer { get; set; } = string.Empty;

        /// <summary>Gets or sets the note.</summary>
        public string Note { get; set; } = string.Empty;

        /// <summary>Gets or sets the feast note.</summary>
        public string FeastNote { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether members see the novena.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets how many members joined.</summary>
        public int MemberCount { get; set; }
    }
}
