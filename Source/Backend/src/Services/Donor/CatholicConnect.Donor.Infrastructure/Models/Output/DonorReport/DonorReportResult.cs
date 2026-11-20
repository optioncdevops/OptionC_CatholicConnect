namespace CatholicConnect.Donor.Infrastructure.Models.Output.DonorReport
{
    /// <summary>
    /// The bounds of the Donor List range filters (Donor.usp_DonorReport_Manage ActionId 1).
    /// </summary>
    public class DonorReportFilterResult
    {
        /// <summary>Gets or sets the organisation's not-deleted events (the Donated Events Count blocks of 5).</summary>
        public int EventsCount { get; set; }

        /// <summary>Gets or sets the largest money total of a listed member (the Funds Donated steps).</summary>
        public decimal MaxAmountDonated { get; set; }

        /// <summary>Gets or sets the largest whole years of membership of a listed member (the Donor's Association options).</summary>
        public int YearCount { get; set; }
    }

    /// <summary>
    /// One row of the Donor List report (ActionId 2).
    /// </summary>
    public class DonorReportRowResult: DonorContactResult
    {
        /// <summary>Gets or sets a value indicating whether the donor is an OptionC user (the legacy " * " mark).</summary>
        public bool IsOptionCUser { get; set; }

        /// <summary>Gets or sets Male, Female or Others.</summary>
        public string GenderName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first physical address line.</summary>
        public string Address { get; set; } = string.Empty;

        /// <summary>Gets or sets the physical city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the physical state name.</summary>
        public string StateName { get; set; } = string.Empty;

        /// <summary>Gets or sets the physical zip code.</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the date the donor joined the organisation (MemberSince), or null.</summary>
        public DateTime? InvitedOn { get; set; }

        /// <summary>Gets or sets the groups the donor has joined (Group Associated).</summary>
        public int GroupCount { get; set; }

        /// <summary>Gets or sets the distinct events with a counted donation (Donated Events).</summary>
        public int DonatedEventCount { get; set; }

        /// <summary>Gets or sets the whole years of membership (0 = Below 1 Year).</summary>
        public int AssociationYears { get; set; }

        /// <summary>Gets or sets the money given to the organisation (online, cash, approved cheques).</summary>
        public decimal FundsDonated { get; set; }
    }

    /// <summary>
    /// One row of the Top Donor List (ActionId 3).
    /// </summary>
    public class TopDonorResult: DonorContactResult
    {
        /// <summary>Gets or sets the gift estimates (Estimated Gifts Value).</summary>
        public decimal EstimatedGiftsValue { get; set; }

        /// <summary>Gets or sets the money given (Funds Raised).</summary>
        public decimal FundsRaised { get; set; }
    }

    /// <summary>
    /// The totals of the Top Donor List over every row of the search (ActionId 3, result set 2).
    /// </summary>
    public class TopDonorTotalResult
    {
        /// <summary>Gets or sets the rows of the search.</summary>
        public int TotalCount { get; set; }

        /// <summary>Gets or sets the sum of Funds Raised.</summary>
        public decimal TotalFunds { get; set; }

        /// <summary>Gets or sets the sum of Estimated Gifts Value.</summary>
        public decimal TotalGifts { get; set; }
    }

    /// <summary>
    /// A page of the Top Donor List with the two totals over every row of the search.
    /// </summary>
    public class TopDonorPagedResult: PagedResult<TopDonorResult>
    {
        /// <summary>Gets or sets the sum of Funds Raised.</summary>
        public decimal TotalFunds { get; set; }

        /// <summary>Gets or sets the sum of Estimated Gifts Value.</summary>
        public decimal TotalGifts { get; set; }
    }
}
