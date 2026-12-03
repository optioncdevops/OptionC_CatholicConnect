namespace CatholicConnect.Seminary.Application.Tests.Services.Evaluation
{
    /// <summary>
    /// Hand-written fake of IEvaluationRepository: answers the configured outcome and detail, or throws, and records the calls (SaveDraftAsync is recorded as Submit when it submits).
    /// </summary>
    public sealed class FakeEvaluationRepository: IEvaluationRepository
    {
        /// <summary>Gets or sets the outcome of every change.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets the evaluation GetByIdAsync answers.</summary>
        public EvaluationDetailResult Detail { get; set; } = new() { Result = 1, Evaluation = new EvaluationResult() };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Gets the names of the methods called.</summary>
        public List<string> Calls { get; } = [];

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

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<EvaluationListResult>> GetListAsync(EvaluationQueryDTO query)
        {
            return Answer(nameof(GetListAsync), new PagedResult<EvaluationListResult>());
        }

        /// <summary>Answers Detail.</summary>
        /// <param name="id">The evaluation (ignored).</param>
        /// <returns>The configured evaluation.</returns>
        public Task<EvaluationDetailResult> GetByIdAsync(int id)
        {
            return Answer(nameof(GetByIdAsync), Detail);
        }

        /// <summary>Answers empty lists.</summary>
        /// <returns>Empty lists.</returns>
        public Task<EvaluationLookupsResult> GetLookupsAsync()
        {
            return Answer(nameof(GetLookupsAsync), new EvaluationLookupsResult());
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The cycle (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> OpenCycleAsync(OpenCycleDTO input)
        {
            return Answer(nameof(OpenCycleAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The evaluation (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> CreateCorrectionAsync(EvaluationRefDTO input)
        {
            return Answer(nameof(CreateCorrectionAsync), Outcome);
        }

        /// <summary>Answers Outcome, recorded as SaveDraftAsync or SubmitAsync.</summary>
        /// <param name="input">The draft (ignored).</param>
        /// <param name="submit">Whether it submits.</param>
        /// <returns>The outcome.</returns>
        public Task<int> SaveDraftAsync(EvaluationDraftDTO input, bool submit)
        {
            return Answer(submit ? nameof(EvaluationService.SubmitAsync) : nameof(SaveDraftAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The waiver (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> WaiveSelfEvaluationAsync(WaiveSelfEvaluationDTO input)
        {
            return Answer(nameof(WaiveSelfEvaluationAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The vote (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> VoteAsync(VoteDTO input)
        {
            return Answer(nameof(VoteAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The evaluation (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> CloseReviewAsync(EvaluationRefDTO input)
        {
            return Answer(nameof(CloseReviewAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The send back (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SendBackAsync(SendBackDTO input)
        {
            return Answer(nameof(SendBackAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The signature (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SignAsync(SignEvaluationDTO input)
        {
            return Answer(nameof(SignAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The evaluation (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> ReleaseAsync(EvaluationRefDTO input)
        {
            return Answer(nameof(ReleaseAsync), Outcome);
        }
    }

    /// <summary>
    /// Tests for <see cref="EvaluationService"/>: every method refuses a caller without an entered seminary before any data is touched and answers 500 when the repository fails; a found
    /// evaluation answers 200, a missing one 404 and the spiritual director 403; every outcome of every change becomes its status code and message, and the two POSTs answer 201 with their data.
    /// </summary>
    public class EvaluationServiceTests
    {
        private readonly FakeEvaluationRepository _repository = new();

        /// <summary>Gets every method of the service.</summary>
        public static TheoryData<string> AllMethods => new()
        {
            nameof(EvaluationService.GetListAsync), nameof(EvaluationService.GetByIdAsync), nameof(EvaluationService.GetLookupsAsync), nameof(EvaluationService.OpenCycleAsync),
            nameof(EvaluationService.CreateCorrectionAsync), nameof(EvaluationService.SaveDraftAsync), nameof(EvaluationService.SubmitAsync), nameof(EvaluationService.WaiveSelfEvaluationAsync),
            nameof(EvaluationService.VoteAsync), nameof(EvaluationService.CloseReviewAsync), nameof(EvaluationService.SendBackAsync), nameof(EvaluationService.SignAsync),
            nameof(EvaluationService.ReleaseAsync),
        };

        /// <summary>Gets every outcome each change's procedure returns, with the status code and message it must become.</summary>
        public static TheoryData<string, int, int, string> Outcomes => new()
        {
            { nameof(EvaluationService.OpenCycleAsync), 12, ErrorCodes.Created, SeminaryMessages.CycleOpened },
            { nameof(EvaluationService.OpenCycleAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(EvaluationService.OpenCycleAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(EvaluationService.OpenCycleAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.EvaluationWrongState },
            { nameof(EvaluationService.OpenCycleAsync), -29, ErrorCodes.UnprocessableEntity, SeminaryMessages.NoSeminariansMatch },
            { nameof(EvaluationService.OpenCycleAsync), -31, ErrorCodes.UnprocessableEntity, SeminaryMessages.TemplateInvalid },
            { nameof(EvaluationService.CreateCorrectionAsync), 40, ErrorCodes.Created, SeminaryMessages.CorrectionCreated },
            { nameof(EvaluationService.CreateCorrectionAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(EvaluationService.CreateCorrectionAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(EvaluationService.CreateCorrectionAsync), -23, ErrorCodes.Forbidden, SeminaryMessages.EvaluationExcluded },
            { nameof(EvaluationService.CreateCorrectionAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.EvaluationWrongState },
            { nameof(EvaluationService.SaveDraftAsync), 1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully },
            { nameof(EvaluationService.SaveDraftAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(EvaluationService.SaveDraftAsync), -23, ErrorCodes.Forbidden, SeminaryMessages.EvaluationExcluded },
            { nameof(EvaluationService.SaveDraftAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.EvaluationWrongState },
            { nameof(EvaluationService.SaveDraftAsync), -28, ErrorCodes.Forbidden, SeminaryMessages.NotDraftWriter },
            { nameof(EvaluationService.SubmitAsync), 1, ErrorCodes.Success, SeminaryMessages.EvaluationSubmitted },
            { nameof(EvaluationService.SubmitAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(EvaluationService.SubmitAsync), -23, ErrorCodes.Forbidden, SeminaryMessages.EvaluationExcluded },
            { nameof(EvaluationService.SubmitAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.EvaluationWrongState },
            { nameof(EvaluationService.SubmitAsync), -25, ErrorCodes.UnprocessableEntity, SeminaryMessages.SelfEvaluationPending },
            { nameof(EvaluationService.SubmitAsync), -28, ErrorCodes.Forbidden, SeminaryMessages.NotDraftWriter },
            { nameof(EvaluationService.WaiveSelfEvaluationAsync), 1, ErrorCodes.Success, SeminaryMessages.SelfEvaluationWaived },
            { nameof(EvaluationService.WaiveSelfEvaluationAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(EvaluationService.WaiveSelfEvaluationAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(EvaluationService.WaiveSelfEvaluationAsync), -23, ErrorCodes.Forbidden, SeminaryMessages.EvaluationExcluded },
            { nameof(EvaluationService.WaiveSelfEvaluationAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.EvaluationWrongState },
            { nameof(EvaluationService.VoteAsync), 1, ErrorCodes.Success, SeminaryMessages.VoteRecorded },
            { nameof(EvaluationService.VoteAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(EvaluationService.VoteAsync), -23, ErrorCodes.Forbidden, SeminaryMessages.EvaluationExcluded },
            { nameof(EvaluationService.VoteAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.EvaluationWrongState },
            { nameof(EvaluationService.VoteAsync), -30, ErrorCodes.Forbidden, SeminaryMessages.NotAVoter },
            { nameof(EvaluationService.CloseReviewAsync), 1, ErrorCodes.Success, SeminaryMessages.ReviewClosed },
            { nameof(EvaluationService.CloseReviewAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(EvaluationService.CloseReviewAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(EvaluationService.CloseReviewAsync), -23, ErrorCodes.Forbidden, SeminaryMessages.EvaluationExcluded },
            { nameof(EvaluationService.CloseReviewAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.EvaluationWrongState },
            { nameof(EvaluationService.SendBackAsync), 1, ErrorCodes.Success, SeminaryMessages.EvaluationSentBack },
            { nameof(EvaluationService.SendBackAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(EvaluationService.SendBackAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(EvaluationService.SendBackAsync), -23, ErrorCodes.Forbidden, SeminaryMessages.EvaluationExcluded },
            { nameof(EvaluationService.SendBackAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.EvaluationWrongState },
            { nameof(EvaluationService.SignAsync), 1, ErrorCodes.Success, SeminaryMessages.EvaluationSigned },
            { nameof(EvaluationService.SignAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(EvaluationService.SignAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(EvaluationService.SignAsync), -23, ErrorCodes.Forbidden, SeminaryMessages.EvaluationExcluded },
            { nameof(EvaluationService.SignAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.EvaluationWrongState },
            { nameof(EvaluationService.SignAsync), -26, ErrorCodes.Forbidden, SeminaryMessages.AuthorCannotSign },
            { nameof(EvaluationService.ReleaseAsync), 1, ErrorCodes.Success, SeminaryMessages.EvaluationReleased },
            { nameof(EvaluationService.ReleaseAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(EvaluationService.ReleaseAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(EvaluationService.ReleaseAsync), -23, ErrorCodes.Forbidden, SeminaryMessages.EvaluationExcluded },
            { nameof(EvaluationService.ReleaseAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.EvaluationWrongState },
            { nameof(EvaluationService.ReleaseAsync), -27, ErrorCodes.UnprocessableEntity, SeminaryMessages.ReleaseBlocked },
            { nameof(EvaluationService.ReleaseAsync), -99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
        };

        private EvaluationService Service(UserContextData? user = null)
        {
            return new EvaluationService(_repository, user ?? new UserContextData { UserId = 41, SeminaryId = 3, StaffId = 70, PortalRole = 1 }, NullLogger<EvaluationService>.Instance);
        }

        private static Task<ResultArgs> Run(EvaluationService service, string method)
        {
            return method switch
            {
                nameof(EvaluationService.GetListAsync) => service.GetListAsync(new EvaluationQueryDTO()),
                nameof(EvaluationService.GetByIdAsync) => service.GetByIdAsync(6),
                nameof(EvaluationService.GetLookupsAsync) => service.GetLookupsAsync(),
                nameof(EvaluationService.OpenCycleAsync) => service.OpenCycleAsync(new OpenCycleDTO()),
                nameof(EvaluationService.CreateCorrectionAsync) => service.CreateCorrectionAsync(new EvaluationRefDTO { Id = 6 }),
                nameof(EvaluationService.SaveDraftAsync) => service.SaveDraftAsync(new EvaluationDraftDTO { Id = 6 }),
                nameof(EvaluationService.SubmitAsync) => service.SubmitAsync(new EvaluationDraftDTO { Id = 6 }),
                nameof(EvaluationService.WaiveSelfEvaluationAsync) => service.WaiveSelfEvaluationAsync(new WaiveSelfEvaluationDTO { Id = 6, Reason = "Illness." }),
                nameof(EvaluationService.VoteAsync) => service.VoteAsync(new VoteDTO { Id = 6, Vote = 1 }),
                nameof(EvaluationService.CloseReviewAsync) => service.CloseReviewAsync(new EvaluationRefDTO { Id = 6 }),
                nameof(EvaluationService.SendBackAsync) => service.SendBackAsync(new SendBackDTO { Id = 6, Note = "Add detail." }),
                nameof(EvaluationService.SignAsync) => service.SignAsync(new SignEvaluationDTO { Id = 6, Recommendation = 1 }),
                _ => service.ReleaseAsync(new EvaluationRefDTO { Id = 6 }),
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
        public async Task Change_Outcome_AnswersItsStatusAndMessage(string method, int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Run(Service(), method);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([method], _repository.Calls);
        }

        [Theory]
        [InlineData(nameof(EvaluationService.OpenCycleAsync), 12)]
        [InlineData(nameof(EvaluationService.CreateCorrectionAsync), 40)]
        public async Task Post_Created_ReturnsItsNumberAsData(string method, int outcome)
        {
            _repository.Outcome = outcome;

            var result = await Run(Service(), method);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(outcome, result.ResultData);
        }

        [Fact]
        public async Task Post_Refused_ReturnsNoData()
        {
            _repository.Outcome = EvaluationLimits.ResultNoSeminarians;

            var result = await Service().OpenCycleAsync(new OpenCycleDTO());

            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(nameof(EvaluationService.GetListAsync))]
        [InlineData(nameof(EvaluationService.GetLookupsAsync))]
        public async Task Read_Answers200WithItsMessage(string method)
        {
            var result = await Run(Service(), method);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.NotNull(result.ResultData);
        }

        [Fact]
        public async Task GetByIdAsync_Found_Answers200WithTheEvaluation()
        {
            var result = await Service().GetByIdAsync(6);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Detail, result.ResultData);
        }

        [Theory]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-23, ErrorCodes.Forbidden, SeminaryMessages.EvaluationExcluded)]
        public async Task GetByIdAsync_Refused_AnswersWithoutData(int outcome, int status, string message)
        {
            _repository.Detail = new EvaluationDetailResult { Result = outcome };

            var result = await Service().GetByIdAsync(6);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetByIdAsync_FoundButNoRow_Answers404()
        {
            _repository.Detail = new EvaluationDetailResult { Result = 1 };

            var result = await Service().GetByIdAsync(6);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }
    }
}
