namespace CatholicConnect.Donor.Infrastructure.Models.Input.DonorReport
{
    /// <summary>
    /// The paging, search, sort and the date range every dated report list takes (Donor List, the donation reports, Failed Donations): inclusive
    /// days, an empty date is no bound (PHASE.md 1.1 "Filters"). An export takes the same query and ignores the page.
    /// </summary>
    public class ReportQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the first day (inclusive), or null for no lower bound.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day (inclusive), or null for no upper bound.</summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// Query DTO of the Donor List report and its export (legacy getdonor-report: the organisation from the query string, ranges as "a,b" text,
    /// defects 1 and 13): sortBy name (default) / joined / events / amount; search = first name, last name or e-mail prefix; the dates bound
    /// Invited On.
    /// </summary>
    public class DonorReportQueryDTO: ReportQueryDTO
    {
        /// <summary>Gets or sets the state (dbo.States_Full.ID), or null for All.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the donor status: 0 Active, 1 Inactive, or null for All.</summary>
        public int? DonorStatus { get; set; }

        /// <summary>Gets or sets the fewest donated events, or null.</summary>
        public int? EventsFrom { get; set; }

        /// <summary>Gets or sets the most donated events, or null.</summary>
        public int? EventsTo { get; set; }

        /// <summary>Gets or sets the smallest funds donated, or null.</summary>
        public decimal? AmountFrom { get; set; }

        /// <summary>Gets or sets the largest funds donated, or null.</summary>
        public decimal? AmountTo { get; set; }

        /// <summary>Gets or sets the whole years of membership (0 = Below 1 Year), or null for All.</summary>
        public int? AssociationYears { get; set; }
    }

    /// <summary>
    /// Query DTO of the Top Donor List and its export (legacy get-top-donor-details: the organisation from the query string, defect 1): sortBy
    /// name (default) / funds / gifts; search = first or last name prefix.
    /// </summary>
    public class TopDonorQueryDTO: PagedQueryDTO
    {
    }
}
