namespace CatholicConnect.Donor.Infrastructure.Models.Output.InHand
{
    /// <summary>
    /// One donor or group member of the in-hand pickers (Donor.usp_InHand_Manage ActionId 2 and 3).
    /// </summary>
    public class InHandPersonResult
    {
        /// <summary>Gets or sets the account.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets "Last, First" (the first name alone when there is no last name).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail.</summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// One group of the in-hand picker (a group of the organisation with at least one joined member).
    /// </summary>
    public class InHandGroupResult
    {
        /// <summary>Gets or sets the group.</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name.</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether it is a family group (else a friends group).</summary>
        public bool IsFamilyGroup { get; set; }
    }

    /// <summary>
    /// The lists of the In Hand form: donors and groups (ActionId 2), the fund-raising events (usp_Event_Manage 9) and the categories
    /// (usp_Category_Manage 6).
    /// </summary>
    public class InHandFormResult
    {
        /// <summary>Gets or sets the donors.</summary>
        public List<InHandPersonResult> Donors { get; set; } = [];

        /// <summary>Gets or sets the groups.</summary>
        public List<InHandGroupResult> Groups { get; set; } = [];

        /// <summary>Gets or sets the fund-raising, not-deleted events.</summary>
        public List<EventPickerResult> Events { get; set; } = [];

        /// <summary>Gets or sets the organisation's and the global categories.</summary>
        public List<CategoryPickerResult> Categories { get; set; } = [];
    }

    /// <summary>
    /// One offered item of an event (active, not deleted) for the In Kind Gifts table.
    /// </summary>
    public class InHandItemResult
    {
        /// <summary>Gets or sets the item.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>Gets or sets the required quantity.</summary>
        public int RequiredQuantity { get; set; }
    }

    /// <summary>
    /// The outcome of an in-hand save (ActionId 1; the Application enum DonationOutcome).
    /// </summary>
    public class InHandSaveResult: OutcomeResult
    {
        /// <summary>Gets or sets the header (0 when refused).</summary>
        public int InHandId { get; set; }

        /// <summary>Gets or sets the account the donation is recorded on (0 when refused).</summary>
        public int DonorId { get; set; }
    }
}
