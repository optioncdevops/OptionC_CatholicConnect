namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The payment status of an online donation (Donor.Donations.PaymentStatusId and the lookup Donor.PaymentStatus, script 018; the legacy codes
    /// are kept, PHASE.md 1.1 Q3). Only Funded counts as paid. A status moves forward only: Pending to New, Processing, Rejected or Funded; New to
    /// Processing, Rejected or Funded; Processing to Rejected or Funded; Funded to Reversal or Disputed. Cancelled means stopped by the donor.
    /// </summary>
    public enum PaymentStatus
    {
        /// <summary>Accepted by the provider, not settled.</summary>
        New = 0,

        /// <summary>Being processed by the provider.</summary>
        Processing = 1,

        /// <summary>Refused by the provider; the reason is in Donor.Donations.FailedReason.</summary>
        Rejected = 2,

        /// <summary>Paid: the only status that counts as a paid online donation.</summary>
        Funded = 3,

        /// <summary>Stopped by the donor (Stop Recurring).</summary>
        Cancelled = 4,

        /// <summary>A funded payment that was reversed.</summary>
        Reversal = 5,

        /// <summary>A funded payment under dispute.</summary>
        Disputed = 6,

        /// <summary>Saved and waiting for the provider (legacy "On Reserve"); every new donation and instalment starts here.</summary>
        Pending = 7
    }
}
