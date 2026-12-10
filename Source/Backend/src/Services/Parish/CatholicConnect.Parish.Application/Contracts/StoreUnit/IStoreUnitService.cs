namespace CatholicConnect.Parish.Application.Contracts.StoreUnit
{
    /// <summary>
    /// Business rules of the Virtual Store units (menu Master, Unit tab): the system units are shared and read only, a parish adds, renames, switches off and deletes its own.
    /// </summary>
    public interface IStoreUnitService
    {
        #region GET Methods

        /// <summary>Returns one page of the units visible to the parish.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A result holding a PagedResult of StoreUnitResult.</returns>
        Task<ResultArgs> GetStoreUnitsAsync(StoreUnitQueryDTO query);

        /// <summary>Returns one unit with the number of items that use it.</summary>
        /// <param name="id">The unit identifier.</param>
        /// <returns>A result holding the unit, or 404.</returns>
        Task<ResultArgs> GetStoreUnitAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>Adds a unit to the parish.</summary>
        /// <param name="input">The form.</param>
        /// <returns>A result holding the new id with 201, or a refusal.</returns>
        Task<ResultArgs> AddStoreUnitAsync(StoreUnitDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates a unit of the parish.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>A result with 200, or a refusal.</returns>
        Task<ResultArgs> UpdateStoreUnitAsync(StoreUnitUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes a unit of the parish that no item uses.</summary>
        /// <param name="id">The unit identifier.</param>
        /// <returns>A result with 200, or a refusal.</returns>
        Task<ResultArgs> DeleteStoreUnitAsync(int id);

        #endregion DELETE Methods
    }
}
