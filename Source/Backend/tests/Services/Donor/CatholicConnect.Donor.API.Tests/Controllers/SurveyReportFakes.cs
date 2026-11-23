namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Records the calls of SurveyReportController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeSurveyReportService: RecordingFake, ISurveyReportService
    {
        /// <summary>Records GetSurveysAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSurveysAsync()
        {
            return Record(nameof(GetSurveysAsync));
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <param name="filter">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSummaryAsync(SurveyReportFilterDTO filter)
        {
            return Record(nameof(GetSummaryAsync), filter);
        }

        /// <summary>Records GetRespondentsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRespondentsAsync(SurveyRespondentQueryDTO query)
        {
            return Record(nameof(GetRespondentsAsync), query);
        }

        /// <summary>Records ExportAsync.</summary>
        /// <param name="filter">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportAsync(SurveyReportFilterDTO filter)
        {
            return Record(nameof(ExportAsync), filter);
        }
    }

    /// <summary>
    /// Records the calls of SurveyShareController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeSurveyShareService: RecordingFake, ISurveyShareService
    {
        /// <summary>Records GetDonorsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDonorsAsync(SurveySharePickerQueryDTO query)
        {
            return Record(nameof(GetDonorsAsync), query);
        }

        /// <summary>Records GetGroupsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetGroupsAsync(SurveySharePickerQueryDTO query)
        {
            return Record(nameof(GetGroupsAsync), query);
        }

        /// <summary>Records ShareAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ShareAsync(SurveyShareDTO input)
        {
            return Record(nameof(ShareAsync), input);
        }

        /// <summary>Records ResolveAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResolveAsync(ShareTokenDTO input)
        {
            return Record(nameof(ResolveAsync), input);
        }

        /// <summary>Records OpenAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> OpenAsync(ShareTokenDTO input)
        {
            return Record(nameof(OpenAsync), input);
        }
    }
}
