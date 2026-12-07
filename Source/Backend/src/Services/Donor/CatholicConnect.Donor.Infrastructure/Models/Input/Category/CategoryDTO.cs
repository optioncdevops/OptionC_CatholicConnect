namespace CatholicConnect.Donor.Infrastructure.Models.Input.Category
{
    /// <summary>
    /// Input DTO of a charitable organisation donation category create (Admin). The organisation comes from the token.
    /// </summary>
    public class CategoryCreateDTO
    {
        /// <summary>
        /// Gets or sets the category name (required, trimmed, at most 100; spaces, digits and symbols allowed).
        /// </summary>
        public string CategoryName { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of a category rename: the organisation's own, not-deleted category (Active or Inactive) and its new name.
    /// </summary>
    public class CategoryUpdateDTO: CategoryCreateDTO
    {
        /// <summary>
        /// Gets or sets the category to rename.
        /// </summary>
        public int CategoryId { get; set; }
    }

    /// <summary>
    /// Query DTO of the category list: paging, search anywhere in the name, sorted by name (sortDescending turns it). Every not-deleted category is
    /// listed with its status (Active or Inactive, owner reviews 2026-12-01 and 2026-12-02: the "Include Deleted Category" switch is gone).
    /// </summary>
    public class CategoryQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Input DTO of a category status change (Activate or Deactivate in the action column of the Charitable Organization Donation page).
    /// </summary>
    public class CategoryStatusDTO
    {
        /// <summary>
        /// Gets or sets the organisation's own category to change.
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the category becomes Active (true) or Inactive (false).
        /// </summary>
        public bool IsActive { get; set; }
    }
}
