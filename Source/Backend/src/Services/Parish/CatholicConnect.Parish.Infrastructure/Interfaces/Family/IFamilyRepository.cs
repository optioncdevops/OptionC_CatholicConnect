namespace CatholicConnect.Parish.Infrastructure.Interfaces.Family
{
    /// <summary>
    /// Data access of the Families screens: the list, one family with its members, the lists of the form, the add with the first members, the update, the delete and
    /// the bulk update, all for the signed-in user's parish.
    /// </summary>
    public interface IFamilyRepository
    {
        /// <summary>
        /// Reads one page of the families of the parish (the own family only for a Member).
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<FamilyBaseResult>> GetFamilyListAsync(FamilyQueryDTO query);

        /// <summary>
        /// Reads one family of the parish with its members.
        /// </summary>
        /// <param name="id">The family identifier.</param>
        /// <returns>The family and its members, or null.</returns>
        Task<FamilyDetailResult?> GetFamilyByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the family form.
        /// </summary>
        /// <returns>The lists and the setting.</returns>
        Task<FamilyOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads one page of the active households of the signed-in user's parish (the Household select of the Add Family form).
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<FamilyHouseholdResult>> GetHouseholdsAsync(FamilyHouseholdQueryDTO query);

        /// <summary>
        /// Adds a family with its first members in one transaction.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<FamilySaveResult> AddFamilyAsync(FamilyDTO input);

        /// <summary>
        /// Updates a family of the parish.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        Task<FamilySaveResult> UpdateFamilyAsync(FamilyUpdateDTO input);

        /// <summary>
        /// Deletes (soft delete) a family of the parish that has no live member.
        /// </summary>
        /// <param name="id">The family identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<FamilySaveResult> DeleteFamilyAsync(int id);

        /// <summary>
        /// Changes the filled fields of several families of the parish.
        /// </summary>
        /// <param name="input">The families and the fields.</param>
        /// <returns>The outcome with the number of families changed.</returns>
        Task<FamilySaveResult> BulkUpdateAsync(FamilyBulkUpdateDTO input);
    }
}
