namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICongregationPresenceRepository: answers with the configured values, can throw, and records the type and the argument of the last call.
    /// </summary>
    public sealed class FakeCongregationPresenceRepository: ICongregationPresenceRepository
    {
        /// <summary>Gets or sets the page of GetListAsync.</summary>
        public PagedResult<CongregationPresenceListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the answer of GetMasterOptionsAsync.</summary>
        public IReadOnlyList<CongregationMasterOptionResult> Masters { get; set; } = [];

        /// <summary>Gets or sets the answer of GetProvinceOptionsAsync.</summary>
        public IReadOnlyList<CongregationProvinceOptionResult> Provinces { get; set; } = [];

        /// <summary>Gets or sets the result of the writes.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the type of the last call.</summary>
        public CongregationType? ReceivedType { get; private set; }

        /// <summary>Gets the argument of the last call.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationPresenceListResult>> GetListAsync(CongregationType type, CongregationPresenceQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Page);
        }

        /// <summary>Gets or sets the answer of GetByIdAsync.</summary>
        public CongregationPresenceDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the answer of GetOptionsAsync.</summary>
        public IReadOnlyList<CongregationPresenceOptionResult> Options { get; set; } = [];

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured presence.</returns>
        public Task<CongregationPresenceDetailResult?> GetByIdAsync(CongregationType type, int id)
        {
            Record(type, id);
            return Task.FromResult(Detail);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <returns>The configured presences.</returns>
        public Task<IReadOnlyList<CongregationPresenceOptionResult>> GetOptionsAsync(CongregationType type)
        {
            Record(type, null);
            return Task.FromResult(Options);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> UpdateAsync(CongregationType type, CongregationPresenceUpdateDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records GetMasterOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The search.</param>
        /// <returns>The configured congregations.</returns>
        public Task<IReadOnlyList<CongregationMasterOptionResult>> GetMasterOptionsAsync(CongregationType type, CongregationMasterQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Masters);
        }

        /// <summary>Records GetProvinceOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="congregationId">The congregation.</param>
        /// <returns>The configured provinces.</returns>
        public Task<IReadOnlyList<CongregationProvinceOptionResult>> GetProvinceOptionsAsync(CongregationType type, int congregationId)
        {
            Record(type, congregationId);
            return Task.FromResult(Provinces);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddAsync(CongregationType type, CongregationPresenceDTO input)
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

        /// <summary>Counts and records a call, then throws when configured to.</summary>
        /// <param name="type">The type.</param>
        /// <param name="argument">The argument.</param>
        public void Record(CongregationType type, object? argument)
        {
            Calls++;
            ReceivedType = type;
            ReceivedArgument = argument;
            if (Throws)
            {
                throw new InvalidOperationException("Database unavailable.");
            }
        }
    }

    /// <summary>
    /// Hand-written fake of ICongregationRequestRepository: answers with the configured values, can throw, and records the type and the argument of the last call.
    /// </summary>
    public sealed class FakeCongregationRequestRepository: ICongregationRequestRepository
    {
        /// <summary>Gets or sets the page of GetListAsync.</summary>
        public PagedResult<CongregationRequestListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the result of the writes.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the type of the last call.</summary>
        public CongregationType? ReceivedType { get; private set; }

        /// <summary>Gets the argument of the last call.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationRequestListResult>> GetListAsync(CongregationType type, CongregationRequestQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Page);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The request.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddAsync(CongregationType type, CongregationRequestDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records WithdrawAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> WithdrawAsync(CongregationType type, CongregationRequestIdDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Counts and records a call, then throws when configured to.</summary>
        /// <param name="type">The type.</param>
        /// <param name="argument">The argument.</param>
        public void Record(CongregationType type, object? argument)
        {
            Calls++;
            ReceivedType = type;
            ReceivedArgument = argument;
            if (Throws)
            {
                throw new InvalidOperationException("Database unavailable.");
            }
        }
    }
}
