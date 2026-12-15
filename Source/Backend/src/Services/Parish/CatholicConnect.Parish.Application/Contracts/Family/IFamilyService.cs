namespace CatholicConnect.Parish.Application.Contracts.Family
{
    /// <summary>
    /// Business operations of the Families screens: the list, one family with its members, the lists of the form, the add with the first members, the update, the
    /// delete and the bulk edit, all for the signed-in user's parish.
    /// </summary>
    public interface IFamilyService
    {
        /// <summary>
        /// Returns one page of the families of the parish.
        /// </summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetFamilyListAsync(FamilyQueryDTO query);

        /// <summary>
        /// Returns one family of the parish with its members.
        /// </summary>
        /// <param name="id">The family identifier.</param>
        /// <returns>ResultArgs containing the family and its members.</returns>
        Task<ResultArgs> GetFamilyByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the family form.
        /// </summary>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns one page of the active households of the parish (the Household select of the Add Family form).
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetHouseholdsAsync(FamilyHouseholdQueryDTO query);

        /// <summary>
        /// Adds a family with its first members.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddFamilyAsync(FamilyDTO input);

        /// <summary>
        /// Updates a family of the parish.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateFamilyAsync(FamilyUpdateDTO input);

        /// <summary>
        /// Deletes a family of the parish that has no live member.
        /// </summary>
        /// <param name="id">The family identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteFamilyAsync(int id);

        /// <summary>
        /// Changes the filled fields of several families of the parish.
        /// </summary>
        /// <param name="input">The families and the fields.</param>
        /// <returns>ResultArgs with the number of families changed.</returns>
        Task<ResultArgs> BulkUpdateAsync(FamilyBulkUpdateDTO input);
    }
}
