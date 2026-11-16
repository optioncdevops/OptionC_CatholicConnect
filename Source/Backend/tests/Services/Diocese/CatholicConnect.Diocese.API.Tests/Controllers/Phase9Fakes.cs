namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IDashboardService: answers with the configured ResultArgs and records its call.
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

    /// <summary>
    /// Hand-written fake of IReportService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeReportService: RecordingFake, IReportService
    {
        /// <summary>Records GetDirectoryParishListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDirectoryParishListAsync(ReportQueryDTO query)
        {
            return Record(nameof(GetDirectoryParishListAsync), query);
        }

        /// <summary>Records GetDirectoryMissionParishListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDirectoryMissionParishListAsync(ReportQueryDTO query)
        {
            return Record(nameof(GetDirectoryMissionParishListAsync), query);
        }

        /// <summary>Records GetDirectoryAssociationListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDirectoryAssociationListAsync(ReportQueryDTO query)
        {
            return Record(nameof(GetDirectoryAssociationListAsync), query);
        }

        /// <summary>Records GetDirectoryCommunityListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDirectoryCommunityListAsync(ReportQueryDTO query)
        {
            return Record(nameof(GetDirectoryCommunityListAsync), query);
        }

        /// <summary>Records GetInstituteReportListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInstituteReportListAsync(ReportQueryDTO query)
        {
            return Record(nameof(GetInstituteReportListAsync), query);
        }

        /// <summary>Records GetInstituteMemberReportListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInstituteMemberReportListAsync(InstituteMemberReportQueryDTO query)
        {
            return Record(nameof(GetInstituteMemberReportListAsync), query);
        }

        /// <summary>Records GetInstitutionReportListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInstitutionReportListAsync(ReportQueryDTO query)
        {
            return Record(nameof(GetInstitutionReportListAsync), query);
        }

        /// <summary>Records GetPastorTransferReportListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPastorTransferReportListAsync(PastorTransferReportQueryDTO query)
        {
            return Record(nameof(GetPastorTransferReportListAsync), query);
        }

        /// <summary>Records GetPastorTransferReportOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPastorTransferReportOptionsAsync()
        {
            return Record(nameof(GetPastorTransferReportOptionsAsync));
        }
    }

    /// <summary>
    /// Hand-written fake of ICustomReportService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeCustomReportService: RecordingFake, ICustomReportService
    {
        /// <summary>Records GetCustomReportListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCustomReportListAsync(CustomReportQueryDTO query)
        {
            return Record(nameof(GetCustomReportListAsync), query);
        }

        /// <summary>Records GetCustomReportByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCustomReportByIdAsync(int id)
        {
            return Record(nameof(GetCustomReportByIdAsync), id);
        }

        /// <summary>Records GetCustomReportColumnsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCustomReportColumnsAsync(CustomReportColumnsQueryDTO query)
        {
            return Record(nameof(GetCustomReportColumnsAsync), query);
        }

        /// <summary>Records RunCustomReportAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RunCustomReportAsync(CustomReportRunQueryDTO query)
        {
            return Record(nameof(RunCustomReportAsync), query);
        }

        /// <summary>Records AddCustomReportAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddCustomReportAsync(CustomReportDTO input)
        {
            return Record(nameof(AddCustomReportAsync), input);
        }

        /// <summary>Records UpdateCustomReportAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateCustomReportAsync(CustomReportUpdateDTO input)
        {
            return Record(nameof(UpdateCustomReportAsync), input);
        }

        /// <summary>Records DeleteCustomReportAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteCustomReportAsync(int id)
        {
            return Record(nameof(DeleteCustomReportAsync), id);
        }
    }
}
