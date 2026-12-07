namespace CatholicConnect.Event.Infrastructure.Models.Output.Operations
{
    /// <summary>
    /// The result codes of Event.usp_Contact_Manage ActionId 3 (delete a contact).
    /// </summary>
    public enum ContactDeleteStatus
    {
        /// <summary>A checklist task is assigned to the contact, so it is not deleted (test report D70).</summary>
        InUse = -4,

        /// <summary>The contact does not exist in the organisation.</summary>
        NotFound = 0,

        /// <summary>The contact was deleted.</summary>
        Done = 1
    }
}
