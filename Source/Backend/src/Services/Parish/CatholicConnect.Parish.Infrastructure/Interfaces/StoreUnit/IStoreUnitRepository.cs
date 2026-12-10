namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreUnit
{
    /// <summary>
    /// Data access of the Virtual Store units (Parish.usp_StoreUnit_Manage); every call is scoped to the parish of the signed-in user.
    /// </summary>
    public interface IStoreUnitRepository
    {
        #region GET Methods

        /// <summary>Reads one unit (a system unit or a unit of the parish) with the number of items that use it.</summary>
        /// <param name="id">The unit identifier.</param>
        /// <returns>The unit, or null when it is not visible to the parish.</returns>
        Task<StoreUnitResult?> GetByIdAsync(int id);

        /// <summary>Reads one page of the units visible to the parish, then the total count.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StoreUnitResult>> GetListAsync(StoreUnitQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>Adds a unit to the parish.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier, or a refusal code.</returns>
        Task<StoreOutcomeResult> AddAsync(StoreUnitDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates a unit of the parish.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>1 when done, or a refusal code.</returns>
        Task<StoreOutcomeResult> UpdateAsync(StoreUnitUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes a unit of the parish that no item uses.</summary>
        /// <param name="id">The unit identifier.</param>
        /// <returns>1 when done, or a refusal code.</returns>
        Task<StoreOutcomeResult> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
