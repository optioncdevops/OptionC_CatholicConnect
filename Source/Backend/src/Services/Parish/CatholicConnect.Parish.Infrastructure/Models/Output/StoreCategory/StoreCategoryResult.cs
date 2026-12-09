namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreCategory
{
    /// <summary>
    /// One category of the Virtual Store (Parish.usp_StoreCategory_Manage ActionId 4, and a row of the grid, ActionId 5): the columns and the number of its items.
    /// </summary>
    public class StoreCategoryResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the category name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the position on the page, or null.</summary>
        public short? DisplayOrder { get; set; }

        /// <summary>Gets or sets a value indicating whether the category and its items are shown to the members.</summary>
        public bool IsInUse { get; set; }

        /// <summary>Gets or sets the number of published items of the category.</summary>
        public int PublishedItems { get; set; }

        /// <summary>Gets or sets the number of items of the category, archived ones included.</summary>
        public int TotalItems { get; set; }
    }

    /// <summary>
    /// The outcome row every write action of the Virtual Store procedures answers: the new identifier after an add (positive), 1 when done, or a
    /// <see cref="StoreSaveStatus"/>.
    /// </summary>
    public class StoreOutcomeResult
    {
        /// <summary>Gets or sets the result: the new identifier, the number of items changed, 1 when done, or a StoreSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the Virtual Store procedures (Parish.usp_StoreCategory_Manage, usp_StoreItem_Manage and usp_StoreSetting_Manage).
    /// </summary>
    public enum StoreSaveStatus
    {
        /// <summary>The name exists in the parish (a category) or in the category (an item).</summary>
        NameExists = -99,

        /// <summary>The item code exists in the parish.</summary>
        CodeExists = -98,

        /// <summary>The movement date is in the future, or more than five years old (the stock ledger).</summary>
        DateInvalid = -17,

        /// <summary>The movement cannot be reversed: it is a reversal, or it was already reversed (the stock ledger).</summary>
        NotReversible = -16,

        /// <summary>The source of a Stock In or the reason code of a Stock Out is not one of the allowed values (the stock ledger).</summary>
        ReasonCodeInvalid = -15,

        /// <summary>The movement would take more than the physical stock: a Stock Out above the stock, or a reversal that would leave less than 0 (the stock ledger).</summary>
        InsufficientStock = -14,

        /// <summary>An adjustment, a reversal or a quantity change needs a reason and none was given (the stock ledger).</summary>
        ReasonRequired = -13,

        /// <summary>The item is in the wrong state for the action (archived, or the status operation does not fit its status).</summary>
        StatusInvalid = -12,

        /// <summary>The quantity is out of range, or an adjustment would leave it out of range.</summary>
        QuantityInvalid = -11,

        /// <summary>Only a Draft that was never published can be deleted.</summary>
        NotDeletable = -9,

        /// <summary>The item was changed by someone else since the form was read.</summary>
        Changed = -8,

        /// <summary>The unit is not known.</summary>
        UnitInvalid = -6,

        /// <summary>A system unit (shared by every parish) cannot be changed or deleted (Parish.usp_StoreUnit_Manage).</summary>
        SystemUnit = -5,

        /// <summary>Items use the unit, so it cannot be deleted or switched off (the same code as <see cref="CategoryInvalid"/>, which says a category holds items).</summary>
        UnitInUse = CategoryInvalid,

        /// <summary>The category is not a live category in use of the parish, a category still holds items (delete), or the prices have no currency (settings).</summary>
        CategoryInvalid = -4,

        /// <summary>The item has the most photos already.</summary>
        ImagesTooMany = -3,

        /// <summary>Not found (the parish is gone, or the row is not a live row of the parish).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
