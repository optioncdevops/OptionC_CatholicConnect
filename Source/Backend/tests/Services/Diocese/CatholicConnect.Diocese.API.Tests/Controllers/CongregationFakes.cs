namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICongregationPresenceService (DPCommon): every method answers with the same configured ResultArgs and records its name, the type and the
    /// argument.
    /// </summary>
    public sealed class FakeCongregationPresenceService: RecordingFake, ICongregationPresenceService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(CongregationType type, CongregationPresenceQueryDTO query)
        {
            return Record(nameof(GetListAsync), query, type);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(CongregationType type, int id)
        {
            return Record(nameof(GetByIdAsync), id, type);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(CongregationType type)
        {
            return Record(nameof(GetOptionsAsync), null, type);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(CongregationType type, CongregationPresenceUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input, type);
        }

        /// <summary>Records GetMasterOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The search.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMasterOptionsAsync(CongregationType type, CongregationMasterQueryDTO query)
        {
            return Record(nameof(GetMasterOptionsAsync), query, type);
        }

        /// <summary>Records GetProvinceOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="congregationId">The congregation.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProvinceOptionsAsync(CongregationType type, int congregationId)
        {
            return Record(nameof(GetProvinceOptionsAsync), congregationId, type);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(CongregationType type, CongregationPresenceDTO input)
        {
            return Record(nameof(AddAsync), input, type);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(CongregationType type, int id)
        {
            return Record(nameof(DeleteAsync), id, type);
        }
    }

    /// <summary>
    /// Hand-written fake of ICongregationRequestService (DPCommon): every method answers with the same configured ResultArgs and records its name, the type and the
    /// argument.
    /// </summary>
    public sealed class FakeCongregationRequestService: RecordingFake, ICongregationRequestService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(CongregationType type, CongregationRequestQueryDTO query)
        {
            return Record(nameof(GetListAsync), query, type);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The request.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(CongregationType type, CongregationRequestDTO input)
        {
            return Record(nameof(AddAsync), input, type);
        }

        /// <summary>Records WithdrawAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> WithdrawAsync(CongregationType type, CongregationRequestIdDTO input)
        {
            return Record(nameof(WithdrawAsync), input, type);
        }
    }
}
