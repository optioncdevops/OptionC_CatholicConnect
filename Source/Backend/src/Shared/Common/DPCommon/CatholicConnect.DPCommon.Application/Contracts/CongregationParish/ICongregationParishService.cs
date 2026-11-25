namespace CatholicConnect.DPCommon.Application.Contracts.CongregationParish
{
    /// <summary>
    /// Business operations of the parish links of a congregation present in a diocese (Parishes tab of the Congregation Details page of both menus, decision RC13). Every
    /// method takes the type of the calling menu; the scope is the signed-in user's diocese.
    /// </summary>
    public interface ICongregationParishService
    {
        /// <summary>
        /// Returns one page of the parish links of a presence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(CongregationType type, CongregationParishQueryDTO query);

        /// <summary>
        /// Returns the parishes of the diocese that match the search text.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence and the search text.</param>
        /// <returns>ResultArgs containing the parishes.</returns>
        Task<ResultArgs> GetParishOptionsAsync(CongregationType type, CongregationParishOptionQueryDTO query);

        /// <summary>
        /// Links a presence to a parish.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence, the parish and the link fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(CongregationType type, CongregationParishDTO input);

        /// <summary>
        /// Updates a parish link.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The link and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(CongregationType type, CongregationParishUpdateDTO input);

        /// <summary>
        /// Ends a parish link.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The link and its end date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> EndAsync(CongregationType type, CongregationParishEndDTO input);

        /// <summary>
        /// Deletes a parish link.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The link identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(CongregationType type, int id);
    }
}
