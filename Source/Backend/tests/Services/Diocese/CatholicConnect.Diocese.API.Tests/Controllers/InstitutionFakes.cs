namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IInstitutionService (DPCommon): every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeInstitutionService: RecordingFake, IInstitutionService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(InstitutionQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int id)
        {
            return Record(nameof(GetByIdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetSimilarAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSimilarAsync(InstitutionSimilarQueryDTO query)
        {
            return Record(nameof(GetSimilarAsync), query);
        }

        /// <summary>Records GetAdministratorsAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAdministratorsAsync(int id)
        {
            return Record(nameof(GetAdministratorsAsync), id);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(InstitutionDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(InstitutionUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records CloseAsync.</summary>
        /// <param name="input">The dialog.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CloseAsync(InstitutionCloseDTO input)
        {
            return Record(nameof(CloseAsync), input);
        }

        /// <summary>Records ReopenAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReopenAsync(int id)
        {
            return Record(nameof(ReopenAsync), id);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IInstitutionParishService (DPCommon).
    /// </summary>
    public sealed class FakeInstitutionParishService: RecordingFake, IInstitutionParishService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(int institutionId)
        {
            return Record(nameof(GetListAsync), institutionId);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The dialog.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(InstitutionParishDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records EndAsync.</summary>
        /// <param name="input">The dialog.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> EndAsync(InstitutionParishEndDTO input)
        {
            return Record(nameof(EndAsync), input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IInstitutionImportService (DPCommon).
    /// </summary>
    public sealed class FakeInstitutionImportService: RecordingFake, IInstitutionImportService
    {
        /// <summary>Records GetImportTemplateAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetImportTemplateAsync()
        {
            return Record(nameof(GetImportTemplateAsync));
        }

        /// <summary>Not used by the controller.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>An empty analysis.</returns>
        public Task<InstitutionImportAnalysis> AnalyzeImportAsync(InstitutionImportDTO input)
        {
            return Task.FromResult(new InstitutionImportAnalysis());
        }

        /// <summary>Records ValidateImportAsync.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ValidateImportAsync(InstitutionImportDTO input)
        {
            return Record(nameof(ValidateImportAsync), input);
        }

        /// <summary>Records CommitImportAsync.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CommitImportAsync(InstitutionImportDTO input)
        {
            return Record(nameof(CommitImportAsync), input);
        }
    }
    /// <summary>
    /// Hand-written fake of IInstitutionInvitationService (DPCommon): revoke and replace answer the configured ResultArgs and record their name and argument; the invitation
    /// answers Invited.
    /// </summary>
    public sealed class FakeInstitutionInvitationService: RecordingFake, IInstitutionInvitationService
    {
        /// <summary>Records nothing and answers Invited (the controllers never call it).</summary>
        /// <param name="institutionId">The institution.</param>
        /// <returns>Invited.</returns>
        public Task<InstitutionInvitationOutcome> InviteAdminAsync(int institutionId)
        {
            return Task.FromResult(InstitutionInvitationOutcome.Invited);
        }

        /// <summary>Records nothing and answers Invited (the controllers never call it).</summary>
        /// <param name="institutionId">The institution.</param>
        /// <param name="staffId">The staff row, or null for the Admin.</param>
        /// <returns>Invited.</returns>
        public Task<InstitutionInvitationOutcome> InviteStaffAsync(int institutionId, int? staffId)
        {
            return Task.FromResult(InstitutionInvitationOutcome.Invited);
        }

        /// <summary>Records RevokeAdminAsync.</summary>
        /// <param name="input">The institution and the staff row.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RevokeAdminAsync(InstitutionAdministratorRevokeDTO input)
        {
            return Record(nameof(RevokeAdminAsync), input);
        }

        /// <summary>Records ReplaceAdminAsync.</summary>
        /// <param name="input">The institution and the new Admin.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReplaceAdminAsync(InstitutionAdministratorReplaceDTO input)
        {
            return Record(nameof(ReplaceAdminAsync), input);
        }
    }
}
