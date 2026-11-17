namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The outcome codes of the Donor phase 3 procedures (column Outcome of Donor.usp_Payment_Manage, script 018, and Donor.usp_Giving_Manage,
    /// script 019). The values are written by the procedures and never change; GivingService and PaymentService map them to a status and a
    /// DonorMessages text. Kept apart from DonationOutcome so the phase 2 mappings stay as they are.
    /// </summary>
    public enum GivingOutcome
    {
        /// <summary>The write was done: the donation or schedule was created, or the payment status was applied.</summary>
        Done = 1,

        /// <summary>The event, organisation, group, donation or provider reference is unknown or not the caller's.</summary>
        NotFound = 2,

        /// <summary>The payment status is not a forward transition of the donation's status (script 018).</summary>
        InvalidState = 3,

        /// <summary>The callback of this reference and status was already applied, or the donation already has the status: nothing changed.</summary>
        Duplicate = 4,

        /// <summary>A referenced value is not valid: a category that is not the organisation's or the global one, an organisation donation that is not one-time, or a schedule without any instalment (script 019).</summary>
        InvalidReference = 5
    }
}
