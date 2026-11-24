namespace CatholicConnect.DPCommon.Application.Contracts.CongregationParishView
{
    /// <summary>
    /// Business operations of the read-only Religious Congregations page of the Parish portal (decision RC12): the congregations related to the parish, the religious
    /// serving in it, and one congregation's view. The scope is the signed-in user's parish and diocese; nothing is written.
    /// </summary>
    public interface ICongregationParishViewService
    {
        /// <summary>
        /// Returns one page of the congregations related to the parish.
        /// </summary>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCongregationsAsync(CongregationParishViewQueryDTO query);

        /// <summary>
        /// Returns one page of the religious currently serving in the parish, its institutions or the works located in it.
        /// </summary>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetReligiousServingAsync(CongregationParishViewQueryDTO query);

        /// <summary>
        /// Returns one congregation related to the parish with its houses and works there.
        /// </summary>
        /// <param name="id">The presence identifier.</param>
        /// <returns>ResultArgs containing the view.</returns>
        Task<ResultArgs> GetCongregationAsync(int id);
    }
}
