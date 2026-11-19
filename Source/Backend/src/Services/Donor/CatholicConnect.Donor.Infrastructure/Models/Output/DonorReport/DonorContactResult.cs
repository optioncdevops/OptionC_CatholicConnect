namespace CatholicConnect.Donor.Infrastructure.Models.Output.DonorReport
{
    /// <summary>
    /// The donor contact columns of the Donor List and the Top Donor List rows. The donation report and Failed Donations rows declare the same
    /// four columns in DonationReportBaseResult, the root of their own three-level chain (rule 0.26).
    /// </summary>
    public class DonorContactResult
    {
        /// <summary>Gets or sets the donor (dbo.UserDetails.UserId; the member for a group row).</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets "Last, First" (first name only when there is no last name; "" for an unknown account).</summary>
        public string DonorName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the phone number ("" when none).</summary>
        public string PhoneNumber { get; set; } = string.Empty;
    }
}
