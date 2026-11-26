namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreCategory
{
    /// <summary>
    /// The fields every Virtual Store category save sends (add and update): the name (unique in the parish), the description, the display order and whether the
    /// category is in use (No hides the category and its items from the members). The parish and the user are the token's.
    /// </summary>
    public class StoreCategoryBaseDTO
    {
        /// <summary>Gets or sets the category name (required, at most 100 characters).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, at most 500 characters, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the position on the page, 1 to 999, or null to show the category last, by name.</summary>
        public short? DisplayOrder { get; set; }

        /// <summary>Gets or sets a value indicating whether the category and its items are shown to the members.</summary>
        public bool IsInUse { get; set; } = true;
    }

    /// <summary>
    /// Input DTO to add a category of the Virtual Store: the shared fields. Bound from the JSON body of StoreCategoryController.SaveStoreCategory.
    /// </summary>
    public class StoreCategoryDTO: StoreCategoryBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update a category of the Virtual Store: the shared fields and the identifier. Bound from the JSON body of
    /// StoreCategoryController.UpdateStoreCategory.
    /// </summary>
    public class StoreCategoryUpdateDTO: StoreCategoryBaseDTO
    {
        /// <summary>Gets or sets the identifier of the category to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the categories: the shared paging, search (the name starts with the text) and sort (name, the default, or order). Bound from the query string of
    /// StoreCategoryController.GetStoreCategories.
    /// </summary>
    public class StoreCategoryQueryDTO: PagedQueryDTO
    {
    }
}
