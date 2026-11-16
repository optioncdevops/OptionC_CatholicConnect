namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The outcome codes of the Donor phase 2 procedures (column Outcome of Donor.usp_Event_Manage, script 013, and Donor.usp_Category_Manage,
    /// script 014; slice B adds 6 to 8 for Donor.usp_InHand_Manage, script 015, and Donor.usp_Donation_Manage, script 016; slice C adds 9 and 10 for Donor.usp_Commitment_Manage, script 017). The values are written by the procedures and never change; each
    /// service maps the codes its action can return to a status and a DonorMessages text. Kept apart from DirectoryOutcome and GroupOutcome so
    /// the phase 1 mappings stay as they are.
    /// </summary>
    public enum DonationOutcome
    {
        /// <summary>The write was done (a create: the row was created).</summary>
        Done = 1,

        /// <summary>The event, item, image or category is unknown, deleted, global (a category) or of another organisation.</summary>
        NotFound = 2,

        /// <summary>Another not-deleted event of the organisation, or another not-deleted category of the organisation or the global one, has the name.</summary>
        NameInUse = 3,

        /// <summary>The event already has the most images (EventLimits.ImagesMax).</summary>
        ImageLimit = 4,

        /// <summary>A referenced row is not valid: an item id that is not a not-deleted item of the event, an item id on a create, or two items with the same name.</summary>
        InvalidReference = 5,

        /// <summary>A new-donor e-mail of an in-hand donation already had an account: the donation was recorded on it (script 015).</summary>
        ExistingDonor = 6,

        /// <summary>The cheque is not Submitted, so it can no longer be approved or rejected (script 016).</summary>
        InvalidState = 7,

        /// <summary>The e-mail of a new donor belongs to an account deleted in its home organisation, which is another one (script 015).</summary>
        AccountUnavailable = 8,

        /// <summary>A Received By of a pledge confirmation is not an Admin of the organisation (script 017).</summary>
        InvalidReceiver = 9,

        /// <summary>A money pledge whose payment went through (PaymentStatusId 3) cannot be deleted (script 017).</summary>
        Paid = 10
    }
}
