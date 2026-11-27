namespace CatholicConnect.Report.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// One row of the Diocese List report (result set 2 of Report.usp_DioceseList_GetReport). The DevExpress report binds these properties by name.
    /// </summary>
    public class DioceseListReportResult
    {
        /// <summary>Gets or sets the diocese code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the diocese name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the start date, or null when none was entered.</summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>Gets or sets the establishment date, or null when none was entered.</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets the mobile number.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the e-mail address.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets a value indicating whether the diocese is closed.</summary>
        public bool IsClosed { get; set; }
    }
}
