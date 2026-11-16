namespace CatholicConnect.Parish.Application.Contracts.Anointing
{
    /// <summary>
    /// Business operations of the anointing of the sick register of the signed-in user's parish (menu feature "Anointing").
    /// </summary>
    public interface IAnointingService
    {
        /// <summary>
        /// Returns one page of the anointing of the sick register.
        /// </summary>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAnointingListAsync(SacramentQueryDTO query);

        /// <summary>
        /// Returns one anointing of the sick entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing the entry.</returns>
        Task<ResultArgs> GetAnointingByIdAsync(int id);

        /// <summary>
        /// Returns the defaults of the anointing of the sick form.
        /// </summary>
        /// <returns>ResultArgs containing the defaults.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Adds an anointing of the sick entry.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAnointingAsync(AnointingDTO input);

        /// <summary>
        /// Updates an anointing of the sick entry.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAnointingAsync(AnointingUpdateDTO input);

        /// <summary>
        /// Deletes an anointing of the sick entry.
        /// </summary>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAnointingAsync(int id);
    }
}
