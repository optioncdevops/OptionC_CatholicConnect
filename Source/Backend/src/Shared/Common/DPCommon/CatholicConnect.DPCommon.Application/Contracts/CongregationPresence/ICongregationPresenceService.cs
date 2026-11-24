namespace CatholicConnect.DPCommon.Application.Contracts.CongregationPresence
{
    /// <summary>
    /// Business operations of the congregations present in a diocese (Religious Men and Women Congregations menus of the Diocese portal). Every method takes the
    /// type of the calling menu; the scope is the signed-in user's diocese.
    /// </summary>
    public interface ICongregationPresenceService
    {
        /// <summary>
        /// Returns one page of the congregations of the type present in the diocese.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(CongregationType type, CongregationPresenceQueryDTO query);

        /// <summary>
        /// Returns one congregation of the type present in the diocese with the master card and the tab counts.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The presence identifier.</param>
        /// <returns>ResultArgs containing the presence.</returns>
        Task<ResultArgs> GetByIdAsync(CongregationType type, int id);

        /// <summary>
        /// Returns the active congregations of the type present in the diocese for a select.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <returns>ResultArgs containing the presences.</returns>
        Task<ResultArgs> GetOptionsAsync(CongregationType type);

        /// <summary>
        /// Updates a congregation of the type present in the diocese.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(CongregationType type, CongregationPresenceUpdateDTO input);

        /// <summary>
        /// Returns the active congregations of the type not yet present in the diocese that match the search text.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The search text.</param>
        /// <returns>ResultArgs containing the congregations.</returns>
        Task<ResultArgs> GetMasterOptionsAsync(CongregationType type, CongregationMasterQueryDTO query);

        /// <summary>
        /// Returns the active provinces of a congregation of the type.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="congregationId">The congregation of the master.</param>
        /// <returns>ResultArgs containing the provinces.</returns>
        Task<ResultArgs> GetProvinceOptionsAsync(CongregationType type, int congregationId);

        /// <summary>
        /// Adds a congregation of the type to the diocese.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The congregation, province and arrival date.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(CongregationType type, CongregationPresenceDTO input);

        /// <summary>
        /// Deletes a congregation of the type from the diocese.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The presence identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(CongregationType type, int id);
    }
}
