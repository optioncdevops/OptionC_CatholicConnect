namespace CatholicConnect.Institution.API.Tests.Controllers
{
    /// <summary>
    /// A hand-written fake of IStaffService.
    /// </summary>
    public sealed class FakeStaffService: RecordingFake, IStaffService
    {
        /// <summary>Records GetStaffListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStaffListAsync(StaffQueryDTO query)
        {
            return Record(nameof(GetStaffListAsync), query);
        }

        /// <summary>Records GetStaffAsync.</summary>
        /// <param name="id">The row.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStaffAsync(int id)
        {
            return Record(nameof(GetStaffAsync), id);
        }

        /// <summary>Records SearchPeopleAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SearchPeopleAsync(StaffPersonQueryDTO query)
        {
            return Record(nameof(SearchPeopleAsync), query);
        }

        /// <summary>Records AddStaffAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddStaffAsync(StaffDTO input)
        {
            return Record(nameof(AddStaffAsync), input);
        }

        /// <summary>Records UpdateStaffAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateStaffAsync(StaffUpdateDTO input)
        {
            return Record(nameof(UpdateStaffAsync), input);
        }

        /// <summary>Records EndStaffAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> EndStaffAsync(StaffEndDTO input)
        {
            return Record(nameof(EndStaffAsync), input);
        }

        /// <summary>Records SetStaffSignInAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetStaffSignInAsync(StaffSignInDTO input)
        {
            return Record(nameof(SetStaffSignInAsync), input);
        }

        /// <summary>Records SetStaffAdminAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetStaffAdminAsync(StaffAdminDTO input)
        {
            return Record(nameof(SetStaffAdminAsync), input);
        }

        /// <summary>Records DeleteStaffAsync.</summary>
        /// <param name="id">The row.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteStaffAsync(int id)
        {
            return Record(nameof(DeleteStaffAsync), id);
        }
    }

    /// <summary>
    /// A hand-written fake of IStaffImportService.
    /// </summary>
    public sealed class FakeStaffImportService: RecordingFake, IStaffImportService
    {
        /// <summary>Records GetImportTemplateAsync and answers a small file.</summary>
        /// <returns>A success with a file.</returns>
        public Task<ResultArgs> GetImportTemplateAsync()
        {
            Calls.Add(nameof(GetImportTemplateAsync));
            return Task.FromResult(new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = StaffImportLimits.ContentType, FileName = StaffImportLimits.TemplateFileName } });
        }

        /// <summary>Answers an empty analysis (not called by the controller).</summary>
        /// <param name="input">The upload.</param>
        /// <returns>An empty analysis.</returns>
        public Task<StaffImportAnalysis> AnalyzeImportAsync(StaffImportDTO input)
        {
            return Task.FromResult(new StaffImportAnalysis());
        }

        /// <summary>Records ValidateImportAsync.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ValidateImportAsync(StaffImportDTO input)
        {
            return Record(nameof(ValidateImportAsync), input);
        }

        /// <summary>Records CommitImportAsync.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CommitImportAsync(StaffImportDTO input)
        {
            return Record(nameof(CommitImportAsync), input);
        }
    }

    /// <summary>
    /// A hand-written fake of IStaffAccessService.
    /// </summary>
    public sealed class FakeStaffAccessService: RecordingFake, IStaffAccessService
    {
        /// <summary>Records GetStaffAccessAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStaffAccessAsync(StaffAccessQueryDTO query)
        {
            return Record(nameof(GetStaffAccessAsync), query);
        }

        /// <summary>Records SaveStaffAccessAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveStaffAccessAsync(StaffAccessDTO input)
        {
            return Record(nameof(SaveStaffAccessAsync), input);
        }
    }

    /// <summary>
    /// A hand-written fake of IDashboardService.
    /// </summary>
    public sealed class FakeDashboardService: RecordingFake, IDashboardService
    {
        /// <summary>Records GetDashboardAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDashboardAsync()
        {
            return Record(nameof(GetDashboardAsync));
        }
    }
}
