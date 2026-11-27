namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Records the calls of DonorReportController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeDonorReportService: RecordingFake, IDonorReportService
    {
        /// <summary>Records GetFiltersAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFiltersAsync()
        {
            return Record(nameof(GetFiltersAsync));
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(DonorReportQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records ExportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportAsync(DonorReportQueryDTO query)
        {
            return Record(nameof(ExportAsync), query);
        }

        /// <summary>Records GetTopDonorsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTopDonorsAsync(TopDonorQueryDTO query)
        {
            return Record(nameof(GetTopDonorsAsync), query);
        }

        /// <summary>Records ExportTopDonorsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportTopDonorsAsync(TopDonorQueryDTO query)
        {
            return Record(nameof(ExportTopDonorsAsync), query);
        }
    }

    /// <summary>
    /// Records the calls of DonationReportController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeDonationReportService: RecordingFake, IDonationReportService
    {
        /// <summary>Records GetEventBasedAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventBasedAsync(EventBasedReportQueryDTO query)
        {
            return Record(nameof(GetEventBasedAsync), query);
        }

        /// <summary>Records ExportEventBasedAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportEventBasedAsync(EventBasedReportQueryDTO query)
        {
            return Record(nameof(ExportEventBasedAsync), query);
        }

        /// <summary>Records GetOrganizationBasedAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrganizationBasedAsync(OrganizationBasedReportQueryDTO query)
        {
            return Record(nameof(GetOrganizationBasedAsync), query);
        }

        /// <summary>Records ExportOrganizationBasedAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportOrganizationBasedAsync(OrganizationBasedReportQueryDTO query)
        {
            return Record(nameof(ExportOrganizationBasedAsync), query);
        }

        /// <summary>Records GetFamilyAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFamilyAsync(FamilyReportQueryDTO query)
        {
            return Record(nameof(GetFamilyAsync), query);
        }

        /// <summary>Records ExportFamilyAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportFamilyAsync(FamilyReportQueryDTO query)
        {
            return Record(nameof(ExportFamilyAsync), query);
        }

        /// <summary>Records GetIndividualAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetIndividualAsync(IndividualReportQueryDTO query)
        {
            return Record(nameof(GetIndividualAsync), query);
        }

        /// <summary>Records ExportIndividualAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportIndividualAsync(IndividualReportQueryDTO query)
        {
            return Record(nameof(ExportIndividualAsync), query);
        }
    }

    /// <summary>
    /// Records the calls of FailedDonationReportController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeFailedDonationReportService: RecordingFake, IFailedDonationReportService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(FailedDonationReportQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records ExportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportAsync(FailedDonationReportQueryDTO query)
        {
            return Record(nameof(ExportAsync), query);
        }
    }

    /// <summary>
    /// Records the calls of GroupReportController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeGroupReportService: RecordingFake, IGroupReportService
    {
        /// <summary>Records GetGroupsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetGroupsAsync()
        {
            return Record(nameof(GetGroupsAsync));
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(GroupReportQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records ExportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportAsync(GroupReportQueryDTO query)
        {
            return Record(nameof(ExportAsync), query);
        }
    }
}
