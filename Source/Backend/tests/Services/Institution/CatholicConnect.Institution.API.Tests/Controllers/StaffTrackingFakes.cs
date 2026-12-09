namespace CatholicConnect.Institution.API.Tests.Controllers
{
    /// <summary>
    /// A hand-written fake of ISafeEnvironmentService (Safe Environment tab, IN5).
    /// </summary>
    public sealed class FakeSafeEnvironmentService: RecordingFake, ISafeEnvironmentService
    {
        /// <summary>Records GetAsync.</summary>
        /// <param name="staffId">The staff row.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAsync(int staffId)
        {
            return Record(nameof(GetAsync), staffId);
        }

        /// <summary>Records GetFileAsync.</summary>
        /// <param name="id">The record.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFileAsync(int id)
        {
            return Record(nameof(GetFileAsync), id);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(SafeEnvironmentDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(SafeEnvironmentUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The record.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id);
        }
    }

    /// <summary>
    /// A hand-written fake of IStaffCredentialService (Licences And Certifications and Catechist Certification tabs, IN5).
    /// </summary>
    public sealed class FakeStaffCredentialService: RecordingFake, IStaffCredentialService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(StaffCredentialQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="id">The credential.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int id)
        {
            return Record(nameof(GetByIdAsync), id);
        }

        /// <summary>Records GetTypesAsync.</summary>
        /// <param name="credentialKind">The kind, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTypesAsync(byte? credentialKind)
        {
            return Record(nameof(GetTypesAsync), credentialKind);
        }

        /// <summary>Records GetFileAsync.</summary>
        /// <param name="id">The credential.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFileAsync(int id)
        {
            return Record(nameof(GetFileAsync), id);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(StaffCredentialDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(StaffCredentialUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The credential.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id);
        }
    }

    /// <summary>
    /// A hand-written fake of IStaffRecognitionService (Role History and Recognition tabs, IN5).
    /// </summary>
    public sealed class FakeStaffRecognitionService: RecordingFake, IStaffRecognitionService
    {
        /// <summary>Records GetServiceRecordAsync.</summary>
        /// <param name="staffId">The staff row.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetServiceRecordAsync(int staffId)
        {
            return Record(nameof(GetServiceRecordAsync), staffId);
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(StaffRecognitionQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="id">The award.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int id)
        {
            return Record(nameof(GetByIdAsync), id);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(StaffRecognitionDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(StaffRecognitionUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The award.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id);
        }
    }

    /// <summary>
    /// A hand-written fake of IStaffExitService (Exit tab, IN5).
    /// </summary>
    public sealed class FakeStaffExitService: RecordingFake, IStaffExitService
    {
        /// <summary>Records GetAsync.</summary>
        /// <param name="staffId">The staff row.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAsync(int staffId)
        {
            return Record(nameof(GetAsync), staffId);
        }

        /// <summary>Records GetReasonsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReasonsAsync()
        {
            return Record(nameof(GetReasonsAsync));
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(StaffExitDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(StaffExitUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }
    }

    /// <summary>
    /// A hand-written fake of IComplianceRenewalService (Compliance Renewals page and dashboard card, IN5).
    /// </summary>
    public sealed class FakeComplianceRenewalService: RecordingFake, IComplianceRenewalService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(ComplianceRenewalQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSummaryAsync()
        {
            return Record(nameof(GetSummaryAsync));
        }
    }
}
