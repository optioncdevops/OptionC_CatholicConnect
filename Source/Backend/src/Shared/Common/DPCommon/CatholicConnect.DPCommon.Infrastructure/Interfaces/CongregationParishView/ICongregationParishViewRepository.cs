namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.CongregationParishView
{
    /// <summary>
    /// Data access of the read-only congregation view of the Parish portal (dbo.usp_CongregationParishView_Get, decision RC12). Every call is limited to the signed-in
    /// user's parish and diocese; a parish outside the diocese gets empty answers.
    /// </summary>
    public interface ICongregationParishViewRepository
    {
        /// <summary>
        /// Reads one page of the congregations related to the parish.
        /// </summary>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationParishViewListResult>> GetCongregationsAsync(CongregationParishViewQueryDTO query);

        /// <summary>
        /// Reads one page of the religious currently serving in the parish, its institutions or the works located in it.
        /// </summary>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationReligiousServingResult>> GetReligiousServingAsync(CongregationParishViewQueryDTO query);

        /// <summary>
        /// Reads one congregation related to the parish with its houses and works there.
        /// </summary>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The view, or null when the presence is not related to the parish.</returns>
        Task<CongregationParishViewDetailResult?> GetCongregationAsync(int id);
    }
}
