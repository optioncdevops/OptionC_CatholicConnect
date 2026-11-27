namespace CatholicConnect.Donor.Infrastructure.Models.Input.FailedDonationReport
{
    /// <summary>
    /// Query DTO of the Admin Failed Donations report and its export (legacy get-faileddonation-report and get-failed-cheque): the tab, the dates
    /// (TransactionOn, or SubmittedOn of a cheque), sortBy date (default, newest first) / donor / amount; search = donor name prefix.
    /// </summary>
    public class FailedDonationReportQueryDTO: ReportQueryDTO
    {
        /// <summary>Gets or sets the tab: 1 Online Donations (default), 2 Check Donations.</summary>
        public int ListKind { get; set; } = ReportLimits.ListOnline;
    }
}
