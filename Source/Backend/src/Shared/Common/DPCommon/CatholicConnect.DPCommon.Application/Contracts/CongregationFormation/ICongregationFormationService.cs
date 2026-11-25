namespace CatholicConnect.DPCommon.Application.Contracts.CongregationFormation
{
    /// <summary>
    /// Business operations of the formation of the members of a congregation present in a diocese (Formation tabs of the Congregation Details and Member Details pages of
    /// both menus; read only). Every method takes the type of the calling menu; the scope is the signed-in user's diocese.
    /// </summary>
    public interface ICongregationFormationService
    {
        /// <summary>
        /// Returns one page of the members of a presence who are in formation.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and stage filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(CongregationType type, CongregationFormationQueryDTO query);

        /// <summary>
        /// Returns the formation history of one member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs containing the member and the formation rows.</returns>
        Task<ResultArgs> GetMemberHistoryAsync(CongregationType type, int id);

        /// <summary>
        /// Returns the active formation stages of the type.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <returns>ResultArgs containing the stages.</returns>
        Task<ResultArgs> GetStageOptionsAsync(CongregationType type);
    }
}
