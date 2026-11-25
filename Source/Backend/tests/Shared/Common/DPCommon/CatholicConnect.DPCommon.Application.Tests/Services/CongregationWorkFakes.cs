namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICongregationWorkRepository (phase RC5).
    /// </summary>
    public sealed class FakeCongregationWorkRepository: CongregationRepositoryFake, ICongregationWorkRepository
    {
        /// <summary>Gets or sets the page of GetListAsync.</summary>
        public PagedResult<CongregationWorkListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the answer of GetByIdAsync.</summary>
        public CongregationWorkDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the answer of GetOptionsAsync.</summary>
        public CongregationWorkOptionsResult Options { get; set; } = new();

        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationWorkListResult>> GetListAsync(CongregationType type, CongregationWorkQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Page);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured work.</returns>
        public Task<CongregationWorkDetailResult?> GetByIdAsync(CongregationType type, int id)
        {
            Record(type, id);
            return Task.FromResult(Detail);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The search.</param>
        /// <returns>The configured options.</returns>
        public Task<CongregationWorkOptionsResult> GetOptionsAsync(CongregationType type, CongregationWorkOptionsQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Options);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddAsync(CongregationType type, CongregationWorkDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> UpdateAsync(CongregationType type, CongregationWorkUpdateDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> DeleteAsync(CongregationType type, int id)
        {
            Record(type, id);
            return Task.FromResult(Outcome);
        }
    }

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
