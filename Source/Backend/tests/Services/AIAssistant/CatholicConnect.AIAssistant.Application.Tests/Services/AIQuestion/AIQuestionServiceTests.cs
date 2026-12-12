namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIQuestion
{
    /// <summary>
    /// Tests for <see cref="AIQuestionService"/>, the top questions of the AI FAQ page: the reads, making a Draft FAQ entry from a question (every outcome mapped to a status and a message), dismissing and
    /// restoring a question (never a delete), no user 401 and a failure 500.
    /// </summary>
    public class AIQuestionServiceTests
    {
        private readonly FakeAIQuestionRepository _repository = new();
        private readonly FakeAIFaqScreeningService _screening = new();
        private readonly CapturingLogger<AIQuestionService> _logger = new();

        private AIQuestionService Service(UserContextData? user = null)
        {
            return new AIQuestionService(_repository, _screening, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>
        /// The list and one question come back with 200; blank filters are sent as none.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Reads_ReturnWhatTheRepositoryGave()
        {
            var list = await Service().GetAIQuestionListAsync(new AIQuestionQueryDTO { PortalCode = " ", RoutePath = "", Language = "es" });
            var one = await Service().GetAIQuestionByIdAsync(new AIQuestionIdDTO { Id = 1 });

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (list.StatusCode, list.StatusMessage));
            Assert.Same(_repository.Page, list.ResultData);
            Assert.Null(_repository.Query!.PortalCode);
            Assert.Null(_repository.Query.RoutePath);
            Assert.Equal("es", _repository.Query.Language);
            Assert.Same(_repository.Question, one.ResultData);
        }

        /// <summary>
        /// An unknown question answers 404 with its message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIQuestionByIdAsync_Unknown_Answers404()
        {
            _repository.Question = null;

            var result = await Service().GetAIQuestionByIdAsync(new AIQuestionIdDTO { Id = 9 });

            Assert.Equal((ErrorCodes.NotFound, AIQuestionMessages.QuestionNotFound), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>
        /// Making a FAQ entry answers 201 "Saved successfully." with the new entry id.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task PromoteAIQuestionAsync_Success_Answers201WithTheNewEntryId()
        {
            var result = await Service().PromoteAIQuestionAsync(new AIQuestionIdDTO { Id = 1 });

            Assert.Equal((ErrorCodes.Created, ErrorMessages.SavedSuccessfully, 9), (result.StatusCode, result.StatusMessage, result.ResultData));
        }

        /// <summary>
        /// Every refusal of the promote procedure has its own status and message and no data.
        /// </summary>
        /// <param name="outcome">The id the procedure answered.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIQuestionOutcome.NotFound, ErrorCodes.NotFound, AIQuestionMessages.QuestionNotFound)]
        [InlineData(AIQuestionOutcome.AlreadyPromoted, ErrorCodes.Conflict, AIQuestionMessages.AlreadyPromoted)]
        [InlineData(AIQuestionOutcome.NoSample, ErrorCodes.UnprocessableEntity, AIQuestionMessages.NoSample)]
        [InlineData(AIQuestionOutcome.Duplicate, ErrorCodes.Conflict, AIQuestionMessages.FaqExists)]
        [InlineData(AIQuestionOutcome.PhraseInUse, ErrorCodes.Conflict, AIQuestionMessages.PhraseInUse)]
        public async Task PromoteAIQuestionAsync_Refusals_MapToStatusAndMessage(int outcome, int code, string message)
        {
            _repository.Promoted = new AIIdResult { Id = outcome };

            var result = await Service().PromoteAIQuestionAsync(new AIQuestionIdDTO { Id = 1 });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// Before a Draft is made the sample question and the sample answer are read and screened with the same checks as a staff-written answer (the portal of the question, the names of every organization included).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task PromoteAIQuestionAsync_ScreensTheSampleQuestionAndAnswerBeforeMakingTheEntry()
        {
            await Service().PromoteAIQuestionAsync(new AIQuestionIdDTO { Id = 1 });

            Assert.Equal([nameof(IAIQuestionRepository.GetAIQuestionByIdAsync), nameof(IAIQuestionRepository.PromoteAIQuestionAsync)], _repository.Calls);
            Assert.Equal([("How do I add a family?", "diocese"), ("Open Families.", "diocese")], _screening.Requests.Select(request => (request.AnswerText, request.PortalCode)));
        }

        /// <summary>
        /// A sample question or sample answer that the screen refuses (an organization name, personal data, any rule) answers 422 with the standard safety-rule text and NOTHING is made.
        /// </summary>
        /// <param name="refusedRequest">Which of the two screens refuses: 1 the question, 2 the answer.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public async Task PromoteAIQuestionAsync_ScreenRefuses_Answers422AndMakesNothing(int refusedRequest)
        {
            _screening.RefuseFromRequest = refusedRequest;
            _screening.Verdict = new AIFaqScreenResult { IsAllowed = false, RuleCode = AIChatRuleCode.TenantIsolation };

            var result = await Service().PromoteAIQuestionAsync(new AIQuestionIdDTO { Id = 1 });

            Assert.Equal((ErrorCodes.UnprocessableEntity, AIFaqMessages.ForScreen(AIChatRuleCode.TenantIsolation)), (result.StatusCode, result.StatusMessage));
            Assert.Contains("TENANT_ISOLATION", result.StatusMessage, StringComparison.Ordinal);
            Assert.DoesNotContain(nameof(IAIQuestionRepository.PromoteAIQuestionAsync), _repository.Calls);
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// A sample with no answer (a question only) screens only the question; a question with no sample left is not screened and the procedure decides (422 no sample).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task PromoteAIQuestionAsync_NoAnswerOrNoSample_ScreensOnlyWhatIsThere()
        {
            _repository.Question = new AIQuestionResult { Id = 1, PortalCode = "diocese", SampleQuestion = "Only a question", SampleAnswer = null };
            await Service().PromoteAIQuestionAsync(new AIQuestionIdDTO { Id = 1 });
            Assert.Equal(["Only a question"], _screening.Requests.Select(request => request.AnswerText));

            _screening.Requests.Clear();
            _repository.Question = new AIQuestionResult { Id = 1, PortalCode = "diocese", SampleQuestion = null };
            _repository.Promoted = new AIIdResult { Id = AIQuestionOutcome.NoSample };
            var result = await Service().PromoteAIQuestionAsync(new AIQuestionIdDTO { Id = 1 });

            Assert.Empty(_screening.Requests);
            Assert.Equal((ErrorCodes.UnprocessableEntity, AIQuestionMessages.NoSample), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>
        /// When the screen cannot run (the list of organization names cannot be loaded) the promote answers 500 and makes nothing: it fails closed.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task PromoteAIQuestionAsync_ScreenThrows_Answers500AndMakesNothing()
        {
            _screening.Throws = true;

            var result = await Service().PromoteAIQuestionAsync(new AIQuestionIdDTO { Id = 1 });

            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
            Assert.DoesNotContain(nameof(IAIQuestionRepository.PromoteAIQuestionAsync), _repository.Calls);
        }

        /// <summary>
        /// Dismissing and restoring answer 200 "Updated successfully."; a question already in that state answers 200 with the "already" text; an unknown question is 404.
        /// </summary>
        /// <param name="rows">The rows affected the procedure answered.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(AIQuestionOutcome.NoChange, ErrorCodes.Success, AIQuestionMessages.NoChange)]
        [InlineData(AIQuestionOutcome.NotFound, ErrorCodes.NotFound, AIQuestionMessages.QuestionNotFound)]
        public async Task DismissAIQuestionAsync_Outcomes_MapToStatusAndMessage(int rows, int code, string message)
        {
            _repository.Dismissed = new AIRowsAffectedResult { RowsAffected = rows };

            var result = await Service().DismissAIQuestionAsync(new AIQuestionDismissDTO { Id = 1, IsDismissed = false });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.False(_repository.DismissInput!.IsDismissed);
        }

        /// <summary>
        /// No user is 401 on every method and touches no data.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_Answers401AndTouchesNoData()
        {
            var service = Service(TestUsers.Anonymous());
            ResultArgs[] results =
            [
                await service.GetAIQuestionListAsync(new AIQuestionQueryDTO()), await service.GetAIQuestionByIdAsync(new AIQuestionIdDTO { Id = 1 }),
                await service.PromoteAIQuestionAsync(new AIQuestionIdDTO { Id = 1 }), await service.DismissAIQuestionAsync(new AIQuestionDismissDTO { Id = 1 })
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (result.StatusCode, result.StatusMessage)));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>
        /// A repository failure is 500 with the standard text and is logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_Answers500AndLogs()
        {
            _repository.Throws = true;
            var service = Service();
            ResultArgs[] results =
            [
                await service.GetAIQuestionListAsync(new AIQuestionQueryDTO()), await service.GetAIQuestionByIdAsync(new AIQuestionIdDTO { Id = 1 }),
                await service.PromoteAIQuestionAsync(new AIQuestionIdDTO { Id = 1 }), await service.DismissAIQuestionAsync(new AIQuestionDismissDTO { Id = 1 })
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(results.Length, _logger.Entries.Count);
        }

        /// <summary>
        /// A question statistic is never deleted: the contract and the repository have no delete method.
        /// </summary>
        [Fact]
        public void Contract_HasNoDeleteMethod()
        {
            Assert.DoesNotContain(typeof(IAIQuestionService).GetMethods(), method => method.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Remove", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(typeof(IAIQuestionRepository).GetMethods(), method => method.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Remove", StringComparison.OrdinalIgnoreCase));
        }
    }
}
