namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICongregationHouseService (DPCommon): every method answers with the same configured ResultArgs and records its name, the type and the argument.
    /// </summary>
    public sealed class FakeCongregationHouseService: RecordingFake, ICongregationHouseService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(CongregationType type, CongregationHouseQueryDTO query)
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
        /// <param name="presenceId">The presence.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(CongregationType type, int presenceId)
        {
            return Record(nameof(GetOptionsAsync), presenceId, type);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(CongregationType type, CongregationHouseDTO input)
        {
            return Record(nameof(AddAsync), input, type);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(CongregationType type, CongregationHouseUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input, type);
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
    /// Hand-written fake of ICongregationParishService (DPCommon): every method answers with the same configured ResultArgs and records its name, the type and the
    /// argument.
    /// </summary>
    public sealed class FakeCongregationParishService: RecordingFake, ICongregationParishService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(CongregationType type, CongregationParishQueryDTO query)
        {
            return Record(nameof(GetListAsync), query, type);
        }

        /// <summary>Records GetParishOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishOptionsAsync(CongregationType type, CongregationParishOptionQueryDTO query)
        {
            return Record(nameof(GetParishOptionsAsync), query, type);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(CongregationType type, CongregationParishDTO input)
        {
            return Record(nameof(AddAsync), input, type);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(CongregationType type, CongregationParishUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input, type);
        }

        /// <summary>Records EndAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> EndAsync(CongregationType type, CongregationParishEndDTO input)
        {
            return Record(nameof(EndAsync), input, type);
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
    /// Hand-written fake of ICongregationDocumentService (DPCommon): every method answers with the same configured ResultArgs and records its name, the type and the
    /// argument.
    /// </summary>
    public sealed class FakeCongregationDocumentService: RecordingFake, ICongregationDocumentService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(CongregationType type, CongregationDocumentQueryDTO query)
        {
            return Record(nameof(GetListAsync), query, type);
        }

        /// <summary>Records GetTypeOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTypeOptionsAsync(CongregationType type)
        {
            return Record(nameof(GetTypeOptionsAsync), null, type);
        }

        /// <summary>Records GetFileAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFileAsync(CongregationType type, int id)
        {
            return Record(nameof(GetFileAsync), id, type);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(CongregationType type, CongregationDocumentDTO input)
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
    /// Hand-written fake of ICongregationMemberService (DPCommon): every method answers with the same configured ResultArgs and records its name, the type and the argument.
    /// </summary>
    public sealed class FakeCongregationMemberService: RecordingFake, ICongregationMemberService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(CongregationType type, CongregationMemberQueryDTO query)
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

        /// <summary>Records GetPersonOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The search.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPersonOptionsAsync(CongregationType type, CongregationMemberPersonQueryDTO query)
        {
            return Record(nameof(GetPersonOptionsAsync), query, type);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(CongregationType type, CongregationMemberDTO input)
        {
            return Record(nameof(AddAsync), input, type);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(CongregationType type, CongregationMemberUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input, type);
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
    /// Hand-written fake of ICongregationFormationService (DPCommon): every method answers with the same configured ResultArgs and records its name, the type and the
    /// argument.
    /// </summary>
    public sealed class FakeCongregationFormationService: RecordingFake, ICongregationFormationService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(CongregationType type, CongregationFormationQueryDTO query)
        {
            return Record(nameof(GetListAsync), query, type);
        }

        /// <summary>Records GetMemberHistoryAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMemberHistoryAsync(CongregationType type, int id)
        {
            return Record(nameof(GetMemberHistoryAsync), id, type);
        }

        /// <summary>Records GetStageOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStageOptionsAsync(CongregationType type)
        {
            return Record(nameof(GetStageOptionsAsync), null, type);
        }
    }
}
