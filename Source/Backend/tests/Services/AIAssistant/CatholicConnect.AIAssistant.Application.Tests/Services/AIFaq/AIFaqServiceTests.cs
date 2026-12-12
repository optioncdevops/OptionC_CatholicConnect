namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIFaq
{
    /// <summary>
    /// Tests for <see cref="AIFaqService"/>, the staff side of the FAQ: the reads, adding an entry (phrase set built here, answer screened, every outcome of the procedure mapped to an explicit status and
    /// message), changing an entry, changing the status (activating screens the stored answer), no user 401 and a failure 500. An entry is never deleted: the service has no delete method.
    /// </summary>
    public class AIFaqServiceTests
    {
        private readonly FakeAIFaqRepository _repository = new();
        private readonly FakeAIFaqScreeningService _screening = new();
        private readonly CapturingLogger<AIFaqService> _logger = new();

        private AIFaqService Service(UserContextData? user = null)
        {
            return new AIFaqService(_repository, _screening, user ?? TestUsers.SignedIn(), _logger);
        }

        private static AIFaqDTO Add()
        {
            return new AIFaqDTO { PortalCode = " diocese ", RoutePath = " /families ", Language = "en", QuestionText = "  How do I add a family?  ", AnswerText = "  Open Families and choose Add.  ", EstimatedTokensSaved = 700, Phrases = ["Add family", "how do i ADD a family", ""] };
        }

        /// <summary>
        /// The list and one entry come back with 200 and the data of the repository; blank filters are sent as none.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Reads_ReturnWhatTheRepositoryGave()
        {
            var list = await Service().GetAIFaqListAsync(new AIFaqQueryDTO { PortalCode = " ", RoutePath = "", Language = " en " });
            var one = await Service().GetAIFaqByIdAsync(new AIFaqIdDTO { Id = 1 });

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (list.StatusCode, list.StatusMessage));
            Assert.Same(_repository.Page, list.ResultData);
            Assert.Null(_repository.Query!.PortalCode);
            Assert.Null(_repository.Query.RoutePath);
            Assert.Equal("en", _repository.Query.Language);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (one.StatusCode, one.StatusMessage));
            Assert.Same(_repository.Entry, one.ResultData);
        }

        /// <summary>
        /// An unknown entry answers 404 with its message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIFaqByIdAsync_Unknown_Answers404()
        {
            _repository.Entry = null;

            var result = await Service().GetAIFaqByIdAsync(new AIFaqIdDTO { Id = 99 });

            Assert.Equal((ErrorCodes.NotFound, AIFaqMessages.FaqNotFound), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>
        /// A new entry is trimmed, its answer is screened as staff text (every organization name searched), the phrase set is the canonical question first then the other phrasings once each, and the
        /// answer is 201 "Saved successfully." with the new id.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIFaqAsync_ValidEntry_BuildsTheSaveInputAndAnswers201()
        {
            var result = await Service().AddAIFaqAsync(Add());

            Assert.Equal((ErrorCodes.Created, ErrorMessages.SavedSuccessfully, 5), (result.StatusCode, result.StatusMessage, result.ResultData));
            var save = _repository.AddInput!;
            Assert.Equal(("diocese", "/families", "en", "How do I add a family?", "Open Families and choose Add.", 700), (save.PortalCode, save.RoutePath, save.Language, save.QuestionText, save.AnswerText, save.EstimatedTokensSaved));
            Assert.Equal(AIFaqMatcher.Key("How do I add a family?"), save.QuestionKeyHex);
            Assert.Equal(["How do I add a family?", "Add family"], save.Phrases.Select(phrase => phrase.PhraseText));
            var screened = Assert.Single(_screening.Requests);
            Assert.Equal(("Open Families and choose Add.", "diocese"), (screened.AnswerText, screened.PortalCode));
        }

        /// <summary>
        /// An entry for every page of the portal (no route) is saved with a null route.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIFaqAsync_NoRoute_SavesNull()
        {
            var input = Add();
            input.RoutePath = "  ";

            await Service().AddAIFaqAsync(input);

            Assert.Null(_repository.AddInput!.RoutePath);
        }

        /// <summary>
        /// An answer the safety screen refuses is 422 with the rule in the message, and nothing is saved; the personal data code has its own text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIFaqAsync_AnswerRefused_Answers422AndSavesNothing()
        {
            _screening.Verdict = new AIFaqScreenResult { IsAllowed = false, RuleCode = AIChatRuleCode.CatalogOnly };
            var refused = await Service().AddAIFaqAsync(Add());
            _screening.Verdict = new AIFaqScreenResult { IsAllowed = false, RuleCode = AIFaqMatcher.PersonalDataCode };
            var personal = await Service().AddAIFaqAsync(Add());

            Assert.Equal((ErrorCodes.UnprocessableEntity, "The answer was refused by the safety rule CATALOG_ONLY. Please reword it."), (refused.StatusCode, refused.StatusMessage));
            Assert.Equal((ErrorCodes.UnprocessableEntity, AIFaqMessages.AnswerPersonalData), (personal.StatusCode, personal.StatusMessage));
            Assert.DoesNotContain(nameof(IAIFaqRepository.AddAIFaqAsync), _repository.Calls);
        }

        /// <summary>
        /// Every outcome of the add procedure has its own status and message.
        /// </summary>
        /// <param name="outcome">The id the procedure answered.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIFaqOutcome.NotFound, ErrorCodes.UnprocessableEntity, AIFaqMessages.PortalInvalid)]
        [InlineData(AIFaqOutcome.Duplicate, ErrorCodes.Conflict, AIFaqMessages.QuestionExists)]
        [InlineData(AIFaqOutcome.PhraseInUse, ErrorCodes.Conflict, AIFaqMessages.PhraseInUse)]
        [InlineData(AIFaqOutcome.PhrasesInvalid, ErrorCodes.UnprocessableEntity, AIFaqMessages.PhrasesInvalid)]
        public async Task AddAIFaqAsync_ProcedureOutcomes_MapToStatusAndMessage(int outcome, int code, string message)
        {
            _repository.Added = new AIIdResult { Id = outcome };

            var result = await Service().AddAIFaqAsync(Add());

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// A change reads the entry first (404 when it does not exist), keeps its portal, screens the answer and answers 200 "Updated successfully."
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIFaqAsync_ValidChange_UsesThePortalOfTheEntry()
        {
            var result = await Service().UpdateAIFaqAsync(new AIFaqUpdateDTO { Id = 1, Language = "es", QuestionText = "¿Cómo agrego una familia?", AnswerText = "Abra Familias.", Phrases = ["Agregar familia"] });

            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (result.StatusCode, result.StatusMessage));
            var save = _repository.UpdateInput!;
            Assert.Equal((1, "diocese", "es"), (save.Id, save.PortalCode, save.Language));
            Assert.Equal(AIFaqMatcher.Key("como agrego una familia"), save.QuestionKeyHex);
            Assert.Equal(2, save.Phrases.Count);
            Assert.Equal("diocese", _screening.Requests[0].PortalCode);
        }

        /// <summary>
        /// A change of an unknown entry is 404 and writes nothing; an answer the screen refuses is 422 and writes nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIFaqAsync_UnknownOrRefused_WritesNothing()
        {
            _repository.Entry = null;
            var missing = await Service().UpdateAIFaqAsync(new AIFaqUpdateDTO { Id = 9, Language = "en", QuestionText = "q", AnswerText = "a" });
            _repository.Entry = new AIFaqResult { Id = 1, PortalCode = "diocese" };
            _screening.Verdict = new AIFaqScreenResult { IsAllowed = false, RuleCode = AIChatRuleCode.NoSecrets };
            var refused = await Service().UpdateAIFaqAsync(new AIFaqUpdateDTO { Id = 1, Language = "en", QuestionText = "q", AnswerText = "a" });

            Assert.Equal((ErrorCodes.NotFound, AIFaqMessages.FaqNotFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.UnprocessableEntity, refused.StatusCode);
            Assert.DoesNotContain(nameof(IAIFaqRepository.UpdateAIFaqAsync), _repository.Calls);
        }

        /// <summary>
        /// Every outcome of the update procedure has its own status and message.
        /// </summary>
        /// <param name="outcome">The rows affected the procedure answered.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIFaqOutcome.NotFound, ErrorCodes.NotFound, AIFaqMessages.FaqNotFound)]
        [InlineData(AIFaqOutcome.Duplicate, ErrorCodes.Conflict, AIFaqMessages.QuestionExists)]
        [InlineData(AIFaqOutcome.PhraseInUse, ErrorCodes.Conflict, AIFaqMessages.PhraseInUse)]
        [InlineData(AIFaqOutcome.PhrasesInvalid, ErrorCodes.UnprocessableEntity, AIFaqMessages.PhrasesInvalid)]
        public async Task UpdateAIFaqAsync_ProcedureOutcomes_MapToStatusAndMessage(int outcome, int code, string message)
        {
            _repository.Updated = new AIRowsAffectedResult { RowsAffected = outcome };

            var result = await Service().UpdateAIFaqAsync(new AIFaqUpdateDTO { Id = 1, Language = "en", QuestionText = "q one", AnswerText = "a" });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>
        /// Activating reads the stored answer and screens it as staff text; a refused answer is 422 and the status is not changed. Other statuses do not read or screen anything.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIFaqStatusAsync_Activate_ScreensTheStoredAnswer()
        {
            var ok = await Service().UpdateAIFaqStatusAsync(new AIFaqStatusDTO { Id = 1, Status = AIFaqStatus.Active });
            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (ok.StatusCode, ok.StatusMessage));
            Assert.Equal(("Open Families and choose Add.", "diocese"), (_screening.Requests[0].AnswerText, _screening.Requests[0].PortalCode));
            Assert.Equal(AIFaqStatus.Active, _repository.StatusInput!.Status);

            _screening.Requests.Clear();
            _repository.Calls.Clear();
            await Service().UpdateAIFaqStatusAsync(new AIFaqStatusDTO { Id = 1, Status = AIFaqStatus.Retired });
            Assert.Empty(_screening.Requests);
            Assert.Equal([nameof(IAIFaqRepository.UpdateAIFaqStatusAsync)], _repository.Calls);

            _screening.Verdict = new AIFaqScreenResult { IsAllowed = false, RuleCode = AIChatRuleCode.TenantIsolation };
            _repository.Calls.Clear();
            var refused = await Service().UpdateAIFaqStatusAsync(new AIFaqStatusDTO { Id = 1, Status = AIFaqStatus.Active });
            Assert.Equal((ErrorCodes.UnprocessableEntity, "The answer was refused by the safety rule TENANT_ISOLATION. Please reword it."), (refused.StatusCode, refused.StatusMessage));
            Assert.DoesNotContain(nameof(IAIFaqRepository.UpdateAIFaqStatusAsync), _repository.Calls);
        }

        /// <summary>
        /// Activating an unknown entry is 404 before anything is written.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIFaqStatusAsync_ActivateUnknown_Answers404()
        {
            _repository.Entry = null;

            var result = await Service().UpdateAIFaqStatusAsync(new AIFaqStatusDTO { Id = 9, Status = AIFaqStatus.Active });

            Assert.Equal((ErrorCodes.NotFound, AIFaqMessages.FaqNotFound), (result.StatusCode, result.StatusMessage));
            Assert.DoesNotContain(nameof(IAIFaqRepository.UpdateAIFaqStatusAsync), _repository.Calls);
        }

        /// <summary>
        /// Every outcome of the status procedure has its own status and message, including "already in this status" (200).
        /// </summary>
        /// <param name="outcome">The rows affected the procedure answered.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(AIFaqOutcome.NoChange, ErrorCodes.Success, AIFaqMessages.NoChange)]
        [InlineData(AIFaqOutcome.NotFound, ErrorCodes.NotFound, AIFaqMessages.FaqNotFound)]
        [InlineData(AIFaqOutcome.AnswerRequired, ErrorCodes.UnprocessableEntity, AIFaqMessages.AnswerRequiredToActivate)]
        [InlineData(AIFaqOutcome.PhraseInUse, ErrorCodes.Conflict, AIFaqMessages.PhraseInUse)]
        public async Task UpdateAIFaqStatusAsync_ProcedureOutcomes_MapToStatusAndMessage(int outcome, int code, string message)
        {
            _repository.StatusChanged = new AIRowsAffectedResult { RowsAffected = outcome };

            var result = await Service().UpdateAIFaqStatusAsync(new AIFaqStatusDTO { Id = 1, Status = AIFaqStatus.Retired });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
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
                await service.GetAIFaqListAsync(new AIFaqQueryDTO()), await service.GetAIFaqByIdAsync(new AIFaqIdDTO { Id = 1 }), await service.AddAIFaqAsync(Add()),
                await service.UpdateAIFaqAsync(new AIFaqUpdateDTO { Id = 1 }), await service.UpdateAIFaqStatusAsync(new AIFaqStatusDTO { Id = 1, Status = 2 })
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (result.StatusCode, result.StatusMessage)));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>
        /// A repository failure, or a failing screen, is 500 with the standard text, is logged, and never leaks the exception text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_Answers500AndLogs()
        {
            _repository.Throws = true;
            var service = Service();
            ResultArgs[] results =
            [
                await service.GetAIFaqListAsync(new AIFaqQueryDTO()), await service.GetAIFaqByIdAsync(new AIFaqIdDTO { Id = 1 }), await service.AddAIFaqAsync(Add()),
                await service.UpdateAIFaqAsync(new AIFaqUpdateDTO { Id = 1 }), await service.UpdateAIFaqStatusAsync(new AIFaqStatusDTO { Id = 1, Status = 2 })
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(results.Length, _logger.Entries.Count);

            _repository.Throws = false;
            _screening.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await service.AddAIFaqAsync(Add())).StatusCode);
        }

        /// <summary>
        /// The staff save and list inputs are trimmed but never cut to a length: the validator (400) is the one that refuses a value that is too long, so a long value reaches the repository whole.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAndListInputs_AreTrimmedButNeverCut_TheValidatorRefusesALongValue()
        {
            string longQuestion = new('q', AIFaqLimits.QuestionMaxLength + 50);
            string longAnswer = new('a', AIFaqLimits.AnswerMaxLength + 50);
            var input = Add();
            input.QuestionText = $"  {longQuestion}  ";
            input.AnswerText = $"  {longAnswer}  ";

            await Service().AddAIFaqAsync(input);
            await Service().GetAIFaqListAsync(new AIFaqQueryDTO { RoutePath = $" {new string('r', AIFaqLimits.RoutePathMaxLength + 20)} " });

            Assert.Equal((longQuestion, longAnswer), (_repository.AddInput!.QuestionText, _repository.AddInput.AnswerText));
            Assert.Equal(AIFaqLimits.RoutePathMaxLength + 20, _repository.Query!.RoutePath!.Length);
        }

        /// <summary>
        /// The contract has no way to delete an entry: it is retired.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public void Contract_HasNoDeleteMethod()
        {
            Assert.DoesNotContain(typeof(IAIFaqService).GetMethods(), method => method.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Remove", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(typeof(IAIFaqRepository).GetMethods(), method => method.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Remove", StringComparison.OrdinalIgnoreCase));
        }
    }
}
