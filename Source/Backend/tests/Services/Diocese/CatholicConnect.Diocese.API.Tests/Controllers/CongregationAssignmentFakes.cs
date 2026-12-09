namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICongregationAssignmentService (DPCommon, phase RC4): every method answers with the same configured ResultArgs and records its name, the type
    /// and the argument.
    /// </summary>
    public sealed class FakeCongregationAssignmentService: RecordingFake, ICongregationAssignmentService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(CongregationType type, CongregationAssignmentQueryDTO query)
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

        /// <summary>Records GetTargetOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTargetOptionsAsync(CongregationType type, CongregationAssignmentTargetQueryDTO query)
        {
            return Record(nameof(GetTargetOptionsAsync), query, type);
        }

        /// <summary>Records GetJobRoleOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobRoleOptionsAsync(CongregationType type, CongregationAssignmentJobRoleQueryDTO query)
        {
            return Record(nameof(GetJobRoleOptionsAsync), query, type);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(CongregationType type, CongregationAssignmentDTO input)
        {
            return Record(nameof(AddAsync), input, type);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(CongregationType type, CongregationAssignmentUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input, type);
        }

        /// <summary>Records EndAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> EndAsync(CongregationType type, CongregationAssignmentEndDTO input)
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
    /// Hand-written fake of ICongregationAbsenceService (DPCommon, phase RC4): every method answers with the same configured ResultArgs and records its name, the type and
    /// the argument.
    /// </summary>
    public sealed class FakeCongregationAbsenceService: RecordingFake, ICongregationAbsenceService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(CongregationType type, CongregationAbsenceQueryDTO query)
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

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(CongregationType type, CongregationAbsenceDTO input)
        {
            return Record(nameof(AddAsync), input, type);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(CongregationType type, CongregationAbsenceUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input, type);
        }

        /// <summary>Records RecordReturnAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RecordReturnAsync(CongregationType type, CongregationAbsenceReturnDTO input)
        {
            return Record(nameof(RecordReturnAsync), input, type);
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
}
