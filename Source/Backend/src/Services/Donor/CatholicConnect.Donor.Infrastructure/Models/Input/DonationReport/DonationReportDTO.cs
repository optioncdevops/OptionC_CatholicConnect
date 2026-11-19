namespace CatholicConnect.Donor.Infrastructure.Models.Input.DonationReport
{
    /// <summary>
    /// The paging, search, sort, the date range (inclusive days, an empty date is no bound) and the tab every donation report takes (legacy
    /// FilterId 1 / 2): 1 Cash / Online Transfers, 2 Gifts. It inherits PagedQueryDTO directly, not ReportQueryDTO, so a donation report query
    /// stays within three levels (rule 0.26); DateFrom and DateTo are therefore declared here and in ReportQueryDTO.
    /// </summary>
    public class DonationReportQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the first day (inclusive), or null for no lower bound.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day (inclusive), or null for no upper bound.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the tab: 1 Cash / Online Transfers (default), 2 Gifts.</summary>
        public int Kind { get; set; } = ReportLimits.KindCash;
    }

    /// <summary>
    /// Query DTO of the Event Based Donation report and its export (legacy getdonation-summary-report): the fixed order event, group, donor,
    /// newest first (sortBy must be empty); search = donor or group name prefix.
    /// </summary>
    public class EventBasedReportQueryDTO: DonationReportQueryDTO
    {
        /// <summary>Gets or sets the donor type: 1 Individual (default), 2 Group.</summary>
        public int DonorTypeId { get; set; } = DonationLimits.DonorTypeIndividual;

        /// <summary>Gets or sets the event (one of the organisation's), or null for every event.</summary>
        public int? EventId { get; set; }

        /// <summary>Gets or sets the shown status of the event (1 to 4), or null for All.</summary>
        public int? EventStatusId { get; set; }
    }

    /// <summary>
    /// Query DTO of the Organization Based Donation report and its export (legacy get-orgdonation-summary-report): the fixed order category,
    /// group, donor, newest first (sortBy must be empty); search = donor or group name prefix.
    /// </summary>
    public class OrganizationBasedReportQueryDTO: DonationReportQueryDTO
    {
        /// <summary>Gets or sets the donor type: 1 Individual (default), 2 Group.</summary>
        public int DonorTypeId { get; set; } = DonationLimits.DonorTypeIndividual;

        /// <summary>Gets or sets the category (the organisation's or the global one), or null for every category.</summary>
        public int? CategoryId { get; set; }
    }

    /// <summary>
    /// Query DTO of Donation By Family and its export (legacy get-familydonation-report): sortBy member (default) / date / amount; search =
    /// member name prefix.
    /// </summary>
    public class FamilyReportQueryDTO: DonationReportQueryDTO
    {
        /// <summary>Gets or sets the family group (a not-deleted family group of the organisation).</summary>
        public int GroupId { get; set; }
    }

    /// <summary>
    /// Query DTO of Donation By Individuals and its export (legacy get-individualdonation-report): sortBy event (default) / date / amount;
    /// search = event or category name prefix.
    /// </summary>
    public class IndividualReportQueryDTO: DonationReportQueryDTO
    {
        /// <summary>Gets or sets the donor (a member of the organisation).</summary>
        public int DonorId { get; set; }
    }
}
