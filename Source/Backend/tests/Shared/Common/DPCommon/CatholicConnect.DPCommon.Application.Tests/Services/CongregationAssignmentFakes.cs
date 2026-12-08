namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICongregationAssignmentRepository (phase RC4).
    /// </summary>
    public sealed class FakeCongregationAssignmentRepository: CongregationRepositoryFake, ICongregationAssignmentRepository
    {
        /// <summary>Gets or sets the page of GetListAsync.</summary>
        public PagedResult<CongregationAssignmentListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the answer of GetByIdAsync.</summary>
        public CongregationAssignmentDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the answer of GetTargetOptionsAsync.</summary>
        public CongregationAssignmentOptionsResult Options { get; set; } = new();

        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationAssignmentListResult>> GetListAsync(CongregationType type, CongregationAssignmentQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Page);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured assignment.</returns>
        public Task<CongregationAssignmentDetailResult?> GetByIdAsync(CongregationType type, int id)
        {
            Record(type, id);
            return Task.FromResult(Detail);
        }

        /// <summary>Records GetTargetOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured options.</returns>
        public Task<CongregationAssignmentOptionsResult> GetTargetOptionsAsync(CongregationType type, CongregationAssignmentTargetQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Options);
        }

        /// <summary>Gets or sets the answer of GetJobRoleOptionsAsync.</summary>
        public IReadOnlyList<CongregationLookupOptionResult> JobRoles { get; set; } = [];

        /// <summary>Records GetJobRoleOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured job roles.</returns>
        public Task<IReadOnlyList<CongregationLookupOptionResult>> GetJobRoleOptionsAsync(CongregationType type, CongregationAssignmentJobRoleQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(JobRoles);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddAsync(CongregationType type, CongregationAssignmentDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> UpdateAsync(CongregationType type, CongregationAssignmentUpdateDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records EndAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> EndAsync(CongregationType type, CongregationAssignmentEndDTO input)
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
    /// Hand-written fake of ICongregationAbsenceRepository (phase RC4).
    /// </summary>
    public sealed class FakeCongregationAbsenceRepository: CongregationRepositoryFake, ICongregationAbsenceRepository
    {
        /// <summary>Gets or sets the page of GetListAsync.</summary>
        public PagedResult<CongregationAbsenceListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the answer of GetByIdAsync.</summary>
        public CongregationAbsenceDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the answer of GetOptionsAsync.</summary>
        public CongregationAbsenceOptionsResult Options { get; set; } = new();

        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationAbsenceListResult>> GetListAsync(CongregationType type, CongregationAbsenceQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Page);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured absence.</returns>
        public Task<CongregationAbsenceDetailResult?> GetByIdAsync(CongregationType type, int id)
        {
            Record(type, id);
            return Task.FromResult(Detail);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <returns>The configured options.</returns>
        public Task<CongregationAbsenceOptionsResult> GetOptionsAsync(CongregationType type)
        {
            Record(type, null);
            return Task.FromResult(Options);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddAsync(CongregationType type, CongregationAbsenceDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> UpdateAsync(CongregationType type, CongregationAbsenceUpdateDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records RecordReturnAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> RecordReturnAsync(CongregationType type, CongregationAbsenceReturnDTO input)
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
}
