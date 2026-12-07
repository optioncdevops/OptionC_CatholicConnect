namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICongregationParishViewRepository (phase RC5, decision RC12). The type of every call is recorded as Men (the view has no type parameter).
    /// </summary>
    public sealed class FakeCongregationParishViewRepository: CongregationRepositoryFake, ICongregationParishViewRepository
    {
        /// <summary>Gets or sets the page of GetCongregationsAsync.</summary>
        public PagedResult<CongregationParishViewListResult> Congregations { get; set; } = new();

        /// <summary>Gets or sets the page of GetReligiousServingAsync.</summary>
        public PagedResult<CongregationReligiousServingResult> Serving { get; set; } = new();

        /// <summary>Gets or sets the answer of GetCongregationAsync.</summary>
        public CongregationParishViewDetailResult? Detail { get; set; }

        /// <summary>Records GetCongregationsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationParishViewListResult>> GetCongregationsAsync(CongregationParishViewQueryDTO query)
        {
            Record(CongregationType.Men, query);
            return Task.FromResult(Congregations);
        }

        /// <summary>Records GetReligiousServingAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationReligiousServingResult>> GetReligiousServingAsync(CongregationParishViewQueryDTO query)
        {
            Record(CongregationType.Men, query);
            return Task.FromResult(Serving);
        }

        /// <summary>Records GetCongregationAsync.</summary>
        /// <param name="id">The presence.</param>
        /// <returns>The configured view.</returns>
        public Task<CongregationParishViewDetailResult?> GetCongregationAsync(int id)
        {
            Record(CongregationType.Men, id);
            return Task.FromResult(Detail);
        }
    }
}
