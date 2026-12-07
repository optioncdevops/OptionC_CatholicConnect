namespace CatholicConnect.Seminary.Application.Tests.Services.Internship
{
    /// <summary>
    /// Hand-written fake of IInternshipRepository: answers the configured outcome and placement, or throws, and records the calls and the id passed to the saves.
    /// </summary>
    public sealed class FakeInternshipRepository: IInternshipRepository
    {
        /// <summary>Gets or sets the outcome of every change.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets the placement GetPlacementAsync answers.</summary>
        public PlacementDetailResult Placement { get; set; } = new() { Result = 1, Placement = new PlacementResult() };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Gets the names of the methods called.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the id passed to the last save.</summary>
        public int? SavedId { get; private set; }

        /// <summary>Records a call and answers the value, or throws.</summary>
        /// <typeparam name="T">The type of the answer.</typeparam>
        /// <param name="method">The method.</param>
        /// <param name="value">The answer.</param>
        /// <returns>The answer.</returns>
        public Task<T> Answer<T>(string method, T value)
        {
            Calls.Add(method);
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(value);
        }

        /// <summary>Answers empty lists.</summary>
        /// <returns>Empty lists.</returns>
        public Task<InternshipLookupsResult> GetLookupsAsync()
        {
            return Answer(nameof(GetLookupsAsync), new InternshipLookupsResult());
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<SiteResult>> GetSitesAsync(SiteQueryDTO query)
        {
            return Answer(nameof(GetSitesAsync), new PagedResult<SiteResult>());
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<PlacementListResult>> GetPlacementsAsync(PlacementQueryDTO query)
        {
            return Answer(nameof(GetPlacementsAsync), new PagedResult<PlacementListResult>());
        }

        /// <summary>Answers Placement.</summary>
        /// <param name="id">The placement (ignored).</param>
        /// <returns>The configured placement.</returns>
        public Task<PlacementDetailResult> GetPlacementAsync(int id)
        {
            return Answer(nameof(GetPlacementAsync), Placement);
        }

        /// <summary>Answers Outcome and keeps the id.</summary>
        /// <param name="input">The site (ignored).</param>
        /// <param name="id">The site to change, or 0 to add.</param>
        /// <returns>The outcome.</returns>
        public Task<int> SaveSiteAsync(SiteDTO input, int id)
        {
            SavedId = id;
            return Answer(nameof(SaveSiteAsync), Outcome);
        }

        /// <summary>Answers Outcome and keeps the id.</summary>
        /// <param name="input">The placement (ignored).</param>
        /// <param name="id">The placement to change, or 0 to add.</param>
        /// <returns>The outcome.</returns>
        public Task<int> SavePlacementAsync(PlacementDTO input, int id)
        {
            SavedId = id;
            return Answer(nameof(SavePlacementAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The approval (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> RecordSiteApprovalAsync(SiteApprovalDTO input)
        {
            return Answer(nameof(RecordSiteApprovalAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The placement (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> StartAsync(PlacementRefDTO input)
        {
            return Answer(nameof(StartAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The week (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> ConfirmWeekAsync(ConfirmWeekDTO input)
        {
            return Answer(nameof(ConfirmWeekAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The evaluation (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> RecordSupervisorEvaluationAsync(SupervisorEvaluationDTO input)
        {
            return Answer(nameof(RecordSupervisorEvaluationAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The review (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> ReviewAsync(PlacementReviewDTO input)
        {
            return Answer(nameof(ReviewAsync), Outcome);
        }
    }

    /// <summary>
    /// Tests for <see cref="InternshipService"/>: every method refuses a caller without an entered seminary before any data is touched and answers 500 when the repository fails; a found
    /// placement answers 200 and anything else 404; every outcome of every change becomes its status code and message; the adds pass id 0 and answer 201 with the new id, the edits pass the
    /// record's id.
    /// </summary>
    public class InternshipServiceTests
    {
        private readonly FakeInternshipRepository _repository = new();

        /// <summary>Gets every method of the service.</summary>
        public static TheoryData<string> AllMethods => new()
        {
            nameof(InternshipService.GetLookupsAsync), nameof(InternshipService.GetSitesAsync), nameof(InternshipService.GetPlacementsAsync), nameof(InternshipService.GetPlacementAsync),
            nameof(InternshipService.AddSiteAsync), nameof(InternshipService.AddPlacementAsync), nameof(InternshipService.UpdateSiteAsync), nameof(InternshipService.UpdatePlacementAsync),
            nameof(InternshipService.RecordSiteApprovalAsync), nameof(InternshipService.StartAsync), nameof(InternshipService.ConfirmWeekAsync),
            nameof(InternshipService.RecordSupervisorEvaluationAsync), nameof(InternshipService.ReviewAsync),
        };

        /// <summary>Gets every outcome each change's procedure returns, with the repository method, the status code and the message it must become.</summary>
        public static TheoryData<string, string, int, int, string> Outcomes => new()
        {
            { nameof(InternshipService.AddSiteAsync), nameof(IInternshipRepository.SaveSiteAsync), 3, ErrorCodes.Created, ErrorMessages.SavedSuccessfully },
            { nameof(InternshipService.AddSiteAsync), nameof(IInternshipRepository.SaveSiteAsync), -1, ErrorCodes.Conflict, SeminaryMessages.SiteNameExists },
            { nameof(InternshipService.AddSiteAsync), nameof(IInternshipRepository.SaveSiteAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(InternshipService.AddSiteAsync), nameof(IInternshipRepository.SaveSiteAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(InternshipService.UpdateSiteAsync), nameof(IInternshipRepository.SaveSiteAsync), 3, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully },
            { nameof(InternshipService.UpdateSiteAsync), nameof(IInternshipRepository.SaveSiteAsync), -1, ErrorCodes.Conflict, SeminaryMessages.SiteNameExists },
            { nameof(InternshipService.UpdateSiteAsync), nameof(IInternshipRepository.SaveSiteAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(InternshipService.UpdateSiteAsync), nameof(IInternshipRepository.SaveSiteAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(InternshipService.AddPlacementAsync), nameof(IInternshipRepository.SavePlacementAsync), 8, ErrorCodes.Created, SeminaryMessages.PlacementProposed },
            { nameof(InternshipService.AddPlacementAsync), nameof(IInternshipRepository.SavePlacementAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(InternshipService.AddPlacementAsync), nameof(IInternshipRepository.SavePlacementAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(InternshipService.AddPlacementAsync), nameof(IInternshipRepository.SavePlacementAsync), -41, ErrorCodes.UnprocessableEntity, SeminaryMessages.SupervisorRequired },
            { nameof(InternshipService.UpdatePlacementAsync), nameof(IInternshipRepository.SavePlacementAsync), 8, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully },
            { nameof(InternshipService.UpdatePlacementAsync), nameof(IInternshipRepository.SavePlacementAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(InternshipService.UpdatePlacementAsync), nameof(IInternshipRepository.SavePlacementAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.PlacementWrongState },
            { nameof(InternshipService.UpdatePlacementAsync), nameof(IInternshipRepository.SavePlacementAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(InternshipService.UpdatePlacementAsync), nameof(IInternshipRepository.SavePlacementAsync), -41, ErrorCodes.UnprocessableEntity, SeminaryMessages.SupervisorRequired },
            { nameof(InternshipService.RecordSiteApprovalAsync), nameof(IInternshipRepository.RecordSiteApprovalAsync), 1, ErrorCodes.Success, SeminaryMessages.SiteApprovalRecorded },
            { nameof(InternshipService.RecordSiteApprovalAsync), nameof(IInternshipRepository.RecordSiteApprovalAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(InternshipService.RecordSiteApprovalAsync), nameof(IInternshipRepository.RecordSiteApprovalAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.PlacementWrongState },
            { nameof(InternshipService.RecordSiteApprovalAsync), nameof(IInternshipRepository.RecordSiteApprovalAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(InternshipService.StartAsync), nameof(IInternshipRepository.StartAsync), 1, ErrorCodes.Success, SeminaryMessages.PlacementStarted },
            { nameof(InternshipService.StartAsync), nameof(IInternshipRepository.StartAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(InternshipService.StartAsync), nameof(IInternshipRepository.StartAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.PlacementWrongState },
            { nameof(InternshipService.StartAsync), nameof(IInternshipRepository.StartAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(InternshipService.ConfirmWeekAsync), nameof(IInternshipRepository.ConfirmWeekAsync), 1, ErrorCodes.Success, SeminaryMessages.WeekConfirmed },
            { nameof(InternshipService.ConfirmWeekAsync), nameof(IInternshipRepository.ConfirmWeekAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(InternshipService.ConfirmWeekAsync), nameof(IInternshipRepository.ConfirmWeekAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.PlacementWrongState },
            { nameof(InternshipService.ConfirmWeekAsync), nameof(IInternshipRepository.ConfirmWeekAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(InternshipService.RecordSupervisorEvaluationAsync), nameof(IInternshipRepository.RecordSupervisorEvaluationAsync), 1, ErrorCodes.Success, SeminaryMessages.SupervisorEvaluationRecorded },
            { nameof(InternshipService.RecordSupervisorEvaluationAsync), nameof(IInternshipRepository.RecordSupervisorEvaluationAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(InternshipService.RecordSupervisorEvaluationAsync), nameof(IInternshipRepository.RecordSupervisorEvaluationAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.PlacementWrongState },
            { nameof(InternshipService.RecordSupervisorEvaluationAsync), nameof(IInternshipRepository.RecordSupervisorEvaluationAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(InternshipService.ReviewAsync), nameof(IInternshipRepository.ReviewAsync), 1, ErrorCodes.Success, SeminaryMessages.PlacementReviewed },
            { nameof(InternshipService.ReviewAsync), nameof(IInternshipRepository.ReviewAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(InternshipService.ReviewAsync), nameof(IInternshipRepository.ReviewAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.PlacementWrongState },
            { nameof(InternshipService.ReviewAsync), nameof(IInternshipRepository.ReviewAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(InternshipService.ReviewAsync), nameof(IInternshipRepository.ReviewAsync), -40, ErrorCodes.UnprocessableEntity, SeminaryMessages.NoOpenEvaluation },
            { nameof(InternshipService.ReviewAsync), nameof(IInternshipRepository.ReviewAsync), -99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
        };

        private InternshipService Service(UserContextData? user = null)
        {
            return new InternshipService(_repository, user ?? new UserContextData { UserId = 41, SeminaryId = 3, StaffId = 70, PortalRole = 1 }, NullLogger<InternshipService>.Instance);
        }

        private static Task<ResultArgs> Run(InternshipService service, string method)
        {
            return method switch
            {
                nameof(InternshipService.GetLookupsAsync) => service.GetLookupsAsync(),
                nameof(InternshipService.GetSitesAsync) => service.GetSitesAsync(new SiteQueryDTO()),
                nameof(InternshipService.GetPlacementsAsync) => service.GetPlacementsAsync(new PlacementQueryDTO()),
                nameof(InternshipService.GetPlacementAsync) => service.GetPlacementAsync(5),
                nameof(InternshipService.AddSiteAsync) => service.AddSiteAsync(new SiteDTO { Name = "St. Mary Parish" }),
                nameof(InternshipService.AddPlacementAsync) => service.AddPlacementAsync(new PlacementDTO { SeminarianId = 4, SiteId = 2 }),
                nameof(InternshipService.UpdateSiteAsync) => service.UpdateSiteAsync(new UpdateSiteDTO { Id = 3, Name = "St. Mary Parish" }),
                nameof(InternshipService.UpdatePlacementAsync) => service.UpdatePlacementAsync(new UpdatePlacementDTO { Id = 8, SeminarianId = 4, SiteId = 2 }),
                nameof(InternshipService.RecordSiteApprovalAsync) => service.RecordSiteApprovalAsync(new SiteApprovalDTO { Id = 5, SponsorApprovedBy = "Bishop" }),
                nameof(InternshipService.StartAsync) => service.StartAsync(new PlacementRefDTO { Id = 5 }),
                nameof(InternshipService.ConfirmWeekAsync) => service.ConfirmWeekAsync(new ConfirmWeekDTO { Id = 5, LogId = 9 }),
                nameof(InternshipService.RecordSupervisorEvaluationAsync) => service.RecordSupervisorEvaluationAsync(new SupervisorEvaluationDTO { Id = 5, EvaluationType = 2, SubmittedByName = "Fr. Joseph" }),
                _ => service.ReviewAsync(new PlacementReviewDTO { Id = 5, Comment = "Done." }),
            };
        }

        [Theory]
        [MemberData(nameof(AllMethods))]
        public async Task Method_NoSeminaryEntered_Answers401AndTouchesNothing(string method)
        {
            var result = await Run(Service(new UserContextData { UserId = 41 }), method);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Theory]
        [MemberData(nameof(AllMethods))]
        public async Task Method_RepositoryThrows_Answers500(string method)
        {
            _repository.Throw = true;

            var result = await Run(Service(), method);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [MemberData(nameof(Outcomes))]
        public async Task Change_Outcome_AnswersItsStatusAndMessage(string method, string repositoryMethod, int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Run(Service(), method);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([repositoryMethod], _repository.Calls);
        }

        [Theory]
        [InlineData(nameof(InternshipService.AddSiteAsync), 3)]
        [InlineData(nameof(InternshipService.AddPlacementAsync), 8)]
        public async Task Add_PassesIdZero_AndReturnsTheNewId(string method, int outcome)
        {
            _repository.Outcome = outcome;

            var result = await Run(Service(), method);

            Assert.Equal(0, _repository.SavedId);
            Assert.Equal(outcome, result.ResultData);
        }

        [Theory]
        [InlineData(nameof(InternshipService.UpdateSiteAsync), 3)]
        [InlineData(nameof(InternshipService.UpdatePlacementAsync), 8)]
        public async Task Update_PassesTheRecordId(string method, int id)
        {
            await Run(Service(), method);

            Assert.Equal(id, _repository.SavedId);
        }

        [Fact]
        public async Task Add_Refused_ReturnsNoData()
        {
            _repository.Outcome = SetupLimits.ResultDuplicate;

            var result = await Service().AddSiteAsync(new SiteDTO());

            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(nameof(InternshipService.GetLookupsAsync))]
        [InlineData(nameof(InternshipService.GetSitesAsync))]
        [InlineData(nameof(InternshipService.GetPlacementsAsync))]
        [InlineData(nameof(InternshipService.GetPlacementAsync))]
        public async Task Read_Answers200WithItsMessage(string method)
        {
            var result = await Run(Service(), method);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.NotNull(result.ResultData);
        }

        [Theory]
        [InlineData(-6)]
        [InlineData(1)]
        public async Task GetPlacementAsync_NotFoundOrNoRow_Answers404(int outcome)
        {
            _repository.Placement = new PlacementDetailResult { Result = outcome };

            var result = await Service().GetPlacementAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }
    }
}
