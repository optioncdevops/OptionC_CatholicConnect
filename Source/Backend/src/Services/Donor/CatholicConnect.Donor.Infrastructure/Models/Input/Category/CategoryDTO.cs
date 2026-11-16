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
    /// Input DTO of a category rename: the organisation's own, not-deleted category and its new name.
    /// </summary>
    public class CategoryUpdateDTO: CategoryCreateDTO
    {
        /// <summary>
        /// Gets or sets the category to rename.
        /// </summary>
        public int CategoryId { get; set; }
    }

    /// <summary>
    /// Query DTO of the category list: paging, search on the name prefix, sorted by name (sortDescending turns it), and the "Include Deleted
    /// Category" switch.
    /// </summary>
    public class CategoryQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether deleted categories are listed too.
        /// </summary>
        public bool IncludeDeleted { get; set; }
    }
}
