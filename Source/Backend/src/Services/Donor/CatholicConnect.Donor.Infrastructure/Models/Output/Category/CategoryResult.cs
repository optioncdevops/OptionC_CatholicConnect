namespace CatholicConnect.Donor.Infrastructure.Models.Output.Category
{
    /// <summary>
    /// One category of the picker (Donor.usp_Category_Manage ActionId 6): the organisation's and the global rows, not deleted.
    /// </summary>
    public class CategoryPickerResult
    {
        /// <summary>Gets or sets the category.</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether this is the global category (OrgId -1, "General"), read-only.</summary>
        public bool IsGlobal { get; set; }
    }

    /// <summary>
    /// One category of the list or the edit load (Donor.usp_Category_Manage ActionId 4 and 5).
    /// </summary>
    public class CategoryResult: CategoryPickerResult
    {
        /// <summary>Gets or sets a value indicating whether the category is Active (Donor.OrgDonationPurposeCategory.IsActive, 076; Status column of the list). An Inactive category is left out of the pickers.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The outcome of a category create, update, delete or status change (Donor.usp_Category_Manage ActionId 1 to 3 and 7; the Application enum DonationOutcome).
    /// </summary>
    public class CategorySaveResult: OutcomeResult
    {
        /// <summary>Gets or sets the category (0 when the write was refused).</summary>
        public int CategoryId { get; set; }
    }
}
