namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The outcome codes of the Donor phase 2 procedures (column Outcome of Donor.usp_Event_Manage, script 013, and Donor.usp_Category_Manage,
    /// script 014; later slices of the phase add their codes after these). The values are written by the procedures and never change; each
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
        InvalidReference = 5
    }
}
