namespace CatholicConnect.Seminary.API.Tests.Fakes
{
    /// <summary>
    /// Hand-written fake of IInternshipService for the controller tests: every call is recorded with its argument and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeInternshipService: IInternshipService
    {
        /// <summary>Gets or sets the answer of every call (200 by default).</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the calls in order: the method name and its argument.</summary>
        public List<(string Method, object? Argument)> Calls { get; } = [];

        /// <summary>Records a call.</summary>
        /// <param name="method">The method.</param>
        /// <param name="argument">The argument, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string method, object? argument)
        {
            Calls.Add((method, argument));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetLookupsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLookupsAsync()
        {
            return Record(nameof(GetLookupsAsync), null);
        }

        /// <summary>Records GetSitesAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSitesAsync(SiteQueryDTO query)
        {
            return Record(nameof(GetSitesAsync), query);
        }

        /// <summary>Records GetPlacementsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPlacementsAsync(PlacementQueryDTO query)
        {
            return Record(nameof(GetPlacementsAsync), query);
        }

        /// <summary>Records GetPlacementAsync.</summary>
        /// <param name="id">The placement.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPlacementAsync(int id)
        {
            return Record(nameof(GetPlacementAsync), id);
        }

        /// <summary>Records AddSiteAsync.</summary>
        /// <param name="input">The site.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddSiteAsync(SiteDTO input)
        {
            return Record(nameof(AddSiteAsync), input);
        }

        /// <summary>Records AddPlacementAsync.</summary>
        /// <param name="input">The placement.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddPlacementAsync(PlacementDTO input)
        {
            return Record(nameof(AddPlacementAsync), input);
        }

        /// <summary>Records UpdateSiteAsync.</summary>
        /// <param name="input">The site.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateSiteAsync(UpdateSiteDTO input)
        {
            return Record(nameof(UpdateSiteAsync), input);
        }

        /// <summary>Records UpdatePlacementAsync.</summary>
        /// <param name="input">The placement.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdatePlacementAsync(UpdatePlacementDTO input)
        {
            return Record(nameof(UpdatePlacementAsync), input);
        }

        /// <summary>Records RecordSiteApprovalAsync.</summary>
        /// <param name="input">The approval.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RecordSiteApprovalAsync(SiteApprovalDTO input)
        {
            return Record(nameof(RecordSiteApprovalAsync), input);
        }

        /// <summary>Records StartAsync.</summary>
        /// <param name="input">The placement.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> StartAsync(PlacementRefDTO input)
        {
            return Record(nameof(StartAsync), input);
        }

        /// <summary>Records ConfirmWeekAsync.</summary>
        /// <param name="input">The week.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ConfirmWeekAsync(ConfirmWeekDTO input)
        {
            return Record(nameof(ConfirmWeekAsync), input);
        }

        /// <summary>Records RecordSupervisorEvaluationAsync.</summary>
        /// <param name="input">The evaluation.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RecordSupervisorEvaluationAsync(SupervisorEvaluationDTO input)
        {
            return Record(nameof(RecordSupervisorEvaluationAsync), input);
        }

        /// <summary>Records ReviewAsync.</summary>
        /// <param name="input">The review.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReviewAsync(PlacementReviewDTO input)
        {
            return Record(nameof(ReviewAsync), input);
        }
    }
}
