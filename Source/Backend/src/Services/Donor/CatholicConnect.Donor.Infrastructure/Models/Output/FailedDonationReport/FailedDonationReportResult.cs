namespace CatholicConnect.Donor.Infrastructure.Models.Output.FailedDonationReport
{
    /// <summary>
    /// One row of the Admin Failed Donations report (Donor.usp_FailedDonationReport_Manage ActionId 1 online, 2 cheques).
    /// </summary>
    public class FailedDonationReportRowResult: DonationReportBaseResult
    {
        /// <summary>Gets or sets the payment method ("-" when empty; "" for a cheque).</summary>
        public string PaymentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the payment status (Donor.PaymentStatus; 0 for a cheque).</summary>
        public int PaymentStatusId { get; set; }

        /// <summary>Gets or sets the payment status name ("" for a cheque).</summary>
        public string PaymentStatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets the failed reason of an online donation, or the reject reason of a cheque ("" when none).</summary>
        public string FailedReason { get; set; } = string.Empty;

        /// <summary>Gets or sets the cheque number ("" for an online donation).</summary>
        public string ChequeNumber { get; set; } = string.Empty;
    }
}
