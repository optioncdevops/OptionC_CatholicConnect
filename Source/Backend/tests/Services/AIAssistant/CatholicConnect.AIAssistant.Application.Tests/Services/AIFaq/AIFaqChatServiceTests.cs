namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIFaq
{
    /// <summary>
    /// Tests for <see cref="AIFaqChatService"/>, the chat's side of the FAQ: the exact and the keyword-overlap lookup, the switches, the language and personal data refusals, the safety screen of the answer at
    /// answer time (organization names against the in-memory list, fail closed), the per-day limit of FAQ answers, what is recorded after a FAQ answer and after a model answer (a first message only; counts, samples,
    /// privacy: a question or reply with a person or organization name is not recorded at all), and that no method ever throws.
    /// </summary>
    public class AIFaqChatServiceTests
    {
        private readonly FakeAIFaqRepository _faq = new();
        private readonly FakeAIQuestionRepository _questions = new();
        private readonly FakeAIChatRepository _chat = new();
        private readonly FakeAIFaqTenantNameService _names = new();
        private readonly CapturingLogger<AIFaqChatService> _logger = new();

        private AIFaqChatService Service(AIChatSetting? setting = null, UserContextData? user = null, IAIFaqScreeningService? screening = null)
        {
            var options = Options.Create(setting ?? new AIChatSetting());
            return new AIFaqChatService(_faq, _questions, _chat, screening ?? new AIFaqScreeningService(_chat, _names, options), _names, user ?? ChatTestData.ParishUser(), options, _logger);
        }

        private static AIFaqChatRequest Request(string message = "How do I add a family?", string? route = "/families", string language = "en")
        {
            return new AIFaqChatRequest { PortalCode = "parish", RoutePath = route, Language = language, Message = message };
        }

        private static AIFaqAnswerResult Entry(int id = 7, string language = "en", string answer = "Open Families and choose Add.", int? estimate = 700)
        {
            return new AIFaqAnswerResult { Id = id, Language = language, AnswerText = answer, EstimatedTokensSaved = estimate };
        }

        // ---- FindAnswerAsync ----

        /// <summary>
        /// An exact match answers with the trimmed answer and the estimate of the entry; the lookup carries the portal, the page, the language and the key of the question and is one read.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_ExactMatch_ReturnsTheAnswerWithTheEstimate()
        {
            _faq.Exact = Entry(answer: "  Open Families and choose Add.  ");

            var answer = await Service().FindAnswerAsync(Request());

            Assert.NotNull(answer);
            Assert.Equal((7, "Open Families and choose Add.", 700L), (answer.FaqId, answer.AnswerText, answer.SavedTokens));
            Assert.Equal([nameof(IAIFaqRepository.FindAIFaqExactAsync)], _faq.Calls);
            var lookup = Assert.Single(_faq.Lookups);
            Assert.Equal(("parish", "/families", "en", AIFaqMatcher.Key("How do I add a family?")), (lookup.PortalCode, lookup.RoutePath, lookup.Language, lookup.PhraseKeyHex));
            Assert.Equal(200, lookup.MaxCandidates);
        }

        /// <summary>
        /// An entry with no estimate saves the platform default (the setting), 600 unless it is changed.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_NoEstimate_UsesThePlatformDefault()
        {
            _faq.Exact = Entry(estimate: null);

            Assert.Equal(600L, (await Service().FindAnswerAsync(Request()))!.SavedTokens);
            Assert.Equal(250L, (await Service(new AIChatSetting { FaqEstimatedTokensPerAnswer = 250 }).FindAnswerAsync(Request()))!.SavedTokens);
        }

        /// <summary>
        /// The FAQ switch off sends every question to the model: no lookup is made.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_FaqSwitchedOff_DoesNotLookUp()
        {
            _faq.Exact = Entry();

            Assert.Null(await Service(new AIChatSetting { FaqEnabled = false }).FindAnswerAsync(Request()));
            Assert.Empty(_faq.Calls);
        }

        /// <summary>
        /// A message with no word, or that looks like it carries personal data (an e-mail address, a phone number, a long number), is never looked up and never answered from the FAQ, even when an entry has that exact text.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("???")]
        [InlineData("   ")]
        [InlineData("Add john@example.com to my family")]
        [InlineData("Call 555-123-4567 about the family")]
        [InlineData("How do I add family 1234567")]
        public async Task FindAnswerAsync_NoWordOrPersonalData_IsNeverAnsweredFromTheFaq(string message)
        {
            _faq.Exact = Entry();

            Assert.Null(await Service().FindAnswerAsync(Request(message)));
            Assert.Empty(_faq.Calls);
        }

        /// <summary>
        /// With no exact match the Active phrases are compared by keyword overlap: a candidate at the threshold answers, and the entry is read by its id for the portal and the language.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_NoExactMatch_SimilarCandidateAnswers()
        {
            _faq.Candidates = [new AIFaqCandidateResult { FaqId = 5, TokenSet = "add family how" }];
            _faq.ById = Entry(id: 5);

            var answer = await Service().FindAnswerAsync(Request("How can I add a family?"));

            Assert.Equal(5, answer!.FaqId);
            Assert.Equal([nameof(IAIFaqRepository.FindAIFaqExactAsync), nameof(IAIFaqRepository.GetAIFaqCandidatesAsync), nameof(IAIFaqRepository.GetAIFaqAnswerByIdAsync)], _faq.Calls);
            Assert.Equal(5, _faq.Lookups[2].Id);
            Assert.Equal("en", _faq.Lookups[2].Language);
        }

        /// <summary>
        /// A candidate below the threshold does not answer and the entry is not read; the threshold is the setting.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_CandidateBelowTheThreshold_DoesNotAnswer()
        {
            _faq.Candidates = [new AIFaqCandidateResult { FaqId = 5, TokenSet = "add family how today tomorrow" }];
            _faq.ById = Entry(id: 5);

            Assert.Null(await Service().FindAnswerAsync(Request("How can I add a family?")));
            Assert.DoesNotContain(nameof(IAIFaqRepository.GetAIFaqAnswerByIdAsync), _faq.Calls);
            Assert.NotNull(await Service(new AIChatSetting { FaqSimilarityThreshold = 0.4 }).FindAnswerAsync(Request("How can I add a family?")));
        }

        /// <summary>
        /// A question with fewer keywords than the minimum can only match exactly: the candidates are not read.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_TooFewKeywords_ReadsNoCandidates()
        {
            _faq.Candidates = [new AIFaqCandidateResult { FaqId = 5, TokenSet = "family" }];

            Assert.Null(await Service().FindAnswerAsync(Request("Family?")));
            Assert.Equal([nameof(IAIFaqRepository.FindAIFaqExactAsync)], _faq.Calls);
        }

        /// <summary>
        /// The candidate cap and the minimum keywords come from the settings.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_UsesTheCandidateCapOfTheSetting()
        {
            await Service(new AIChatSetting { FaqMaxCandidates = 40 }).FindAnswerAsync(Request("How can I add a family?"));

            Assert.Equal(40, _faq.Lookups[0].MaxCandidates);
        }

        /// <summary>
        /// An entry of another language than the chat is refused (an English entry never answers a Spanish chat) and the refusal is logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_EntryOfAnotherLanguage_IsRefused()
        {
            _faq.Exact = Entry(language: "en");

            Assert.Null(await Service().FindAnswerAsync(Request(language: "es")));
            Assert.Contains(_logger.Entries, entry => entry.Contains("language differs", StringComparison.Ordinal));
        }

        /// <summary>
        /// An entry with no answer text gives none.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_BlankAnswer_GivesNone()
        {
            _faq.Exact = Entry(answer: "   ");

            Assert.Null(await Service().FindAnswerAsync(Request()));
        }

        /// <summary>
        /// The answer is screened again at answer time: a path that is not in the Published catalog breaks CATALOG_ONLY and the answer is not used (logged); a published path is fine.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_AnswerBreaksASafetyRule_IsNotUsed()
        {
            _faq.Exact = Entry(answer: "Open /unknown-page and choose Add.");
            Assert.Null(await Service().FindAnswerAsync(Request()));
            Assert.Contains(_logger.Entries, entry => entry.Contains("CATALOG_ONLY", StringComparison.Ordinal));

            _faq.Exact = Entry(answer: "Open /families and choose Add.");
            Assert.NotNull(await Service().FindAnswerAsync(Request()));
        }

        /// <summary>
        /// A FAQ answer is global text: the screen at answer time carries the portal and NO own organization (the asker's own diocese and parish are not excused), and the organization names are checked against the in-memory list.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_ScreenIsGlobalAndChecksTheOrganizationNames()
        {
            var screening = new FakeAIFaqScreeningService();
            _faq.Exact = Entry();

            await Service(screening: screening).FindAnswerAsync(Request());

            var screened = Assert.Single(screening.Requests);
            Assert.Equal(("parish", "Open Families and choose Add."), (screened.PortalCode, screened.AnswerText));
            Assert.Empty(_chat.ForeignRequests);
        }

        /// <summary>
        /// An entry whose answer names an organization (even one the asker belongs to) is not served: the in-memory list hits, the rule TENANT_ISOLATION is logged and the chat goes on with the model.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_AnswerNamesAnOrganization_IsNotServed()
        {
            _faq.Exact = Entry(answer: "Ask St Mary Parish how they do it.");
            _names.Contains = true;

            Assert.Null(await Service().FindAnswerAsync(Request()));
            Assert.Contains(_logger.Entries, entry => entry.Contains("TENANT_ISOLATION", StringComparison.Ordinal));
        }

        /// <summary>
        /// When the list of organization names cannot be loaded the FAQ answer is NOT served (fail closed): the chat continues with the model and a warning is logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_NamesCannotBeLoaded_FailsClosed()
        {
            _faq.Exact = Entry();
            _names.Throws = true;

            Assert.Null(await Service().FindAnswerAsync(Request()));
            Assert.Contains(_logger.Entries, entry => entry.Contains("FAQ lookup failed", StringComparison.Ordinal));
        }

        /// <summary>
        /// The per-day limit of FAQ answers: below it the answer is served; at or over it the question is not served from the FAQ (the model path takes it), nothing is screened and a warning is logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_DailyFaqLimit_StopsServingAtTheLimit()
        {
            _faq.Exact = Entry();
            var setting = new AIChatSetting { FaqAnswersPerUserPerDay = 3 };

            _chat.FaqCount = new AIChatDailyFaqCountResult { UserFaqAnswers = 2 };
            Assert.NotNull(await Service(setting).FindAnswerAsync(Request()));

            _chat.FaqCount = new AIChatDailyFaqCountResult { UserFaqAnswers = 3 };
            var screening = new FakeAIFaqScreeningService();
            Assert.Null(await Service(setting, screening: screening).FindAnswerAsync(Request()));
            Assert.Empty(screening.Requests);
            Assert.Contains(_logger.Entries, entry => entry.Contains("daily limit of AI FAQ answers", StringComparison.Ordinal));
        }

        /// <summary>
        /// The daily count is read only when the limit is above 0 and only when an entry was found: a limit of 0 and a question with no entry cost no read at all.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_DailyFaqLimit_IsReadOnlyWhenOnAndAnEntryWasFound()
        {
            _faq.Exact = Entry();
            _chat.FaqCount = new AIChatDailyFaqCountResult { UserFaqAnswers = 5000 };

            Assert.NotNull(await Service(new AIChatSetting { FaqAnswersPerUserPerDay = 0 }).FindAnswerAsync(Request()));
            Assert.Equal(0, _chat.FaqCountReads);

            _faq.Exact = null;
            Assert.Null(await Service().FindAnswerAsync(Request()));
            Assert.Equal(0, _chat.FaqCountReads);

            _faq.Exact = Entry();
            Assert.Null(await Service().FindAnswerAsync(Request()));
            Assert.Equal(1, _chat.FaqCountReads);
        }

        /// <summary>
        /// A failing daily count never throws: the answer is null and the chat goes on with the model.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_DailyFaqCountThrows_ReturnsNull()
        {
            _faq.Exact = Entry();
            _chat.FaqCountThrows = true;

            Assert.Null(await Service().FindAnswerAsync(Request()));
        }

        /// <summary>
        /// A failing lookup, or a failing screen, never throws: the answer is null (the chat goes on with the model) and a warning is logged without the question text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FindAnswerAsync_RepositoryOrScreenThrows_ReturnsNullAndLogs()
        {
            _faq.Throws = true;
            Assert.Null(await Service().FindAnswerAsync(Request("How do I add a family?")));

            _faq.Throws = false;
            _faq.Exact = Entry();
            Assert.Null(await Service(screening: new FakeAIFaqScreeningService { Throws = true }).FindAnswerAsync(Request()));

            Assert.Equal(2, _logger.Entries.Count(entry => entry.Contains("FAQ lookup failed", StringComparison.Ordinal)));
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains("add a family", StringComparison.OrdinalIgnoreCase));
        }

        // ---- RecordFaqAnswerAsync ----

        private static AIFaqAnsweredRequest Answered(bool firstTurn = true)
        {
            return new AIFaqAnsweredRequest { PortalCode = "parish", RoutePath = "/families", Language = "en", Message = "How do I add a family?", FaqId = 7, AccountId = 5, ConversationId = 500, LatencyMs = 12, SavedTokens = 700, IsFirstTurn = firstTurn };
        }

        /// <summary>
        /// An answer from the FAQ records the hit with the user of the token, the account, the conversation, the latency and the saved tokens, and counts the question as answered by the FAQ with no sample.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFaqAnswerAsync_RecordsTheHitAndTheStatistic()
        {
            await Service().RecordFaqAnswerAsync(Answered());

            var hit = Assert.Single(_faq.Hits);
            Assert.Equal((7, 5, 31, 500L, 12, 700L), (hit.FaqId, hit.AccountId, hit.UserId, hit.ConversationId, hit.LatencyMs, hit.SavedTokens));
            var stat = Assert.Single(_questions.Recorded);
            Assert.Equal(("parish", "/families", "en", AIFaqMatcher.Key("How do I add a family?"), AIQuestionAnswerSource.Faq), (stat.PortalCode, stat.RoutePath, stat.Language, stat.QuestionKeyHex, stat.AnswerSource));
            Assert.Null(stat.SampleQuestion);
            Assert.Null(stat.SampleAnswer);
        }

        /// <summary>
        /// A message that is NOT the first of its conversation still records the hit and the usage row (they are billing facts) but is not counted in the question statistics, so a steered history cannot inflate FaqHitCount.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFaqAnswerAsync_NotTheFirstMessage_RecordsTheHitButNoStatistic()
        {
            await Service().RecordFaqAnswerAsync(Answered(firstTurn: false));

            Assert.Single(_faq.Hits);
            Assert.Empty(_questions.Recorded);
            Assert.Empty(_names.Checked);
        }

        /// <summary>
        /// A first message whose question holds the name of an organization or the first or last name of the signed-in user is NOT counted at all (the unsalted key must never be stored for it); the hit is still recorded.
        /// </summary>
        /// <param name="case">Which case is tested.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("organization")]
        [InlineData("user")]
        [InlineData("personal")]
        public async Task RecordFaqAnswerAsync_QuestionWithANameOrPersonalData_IsNotCountedAtAll(string @case)
        {
            var user = new UserContextData { UserId = 31, DioceseId = 11, ParishId = 22, UserDetails = [new UserDetails { FirstName = "Maria", LastName = "Gonzalez" }] };
            var request = Answered();
            request.Message = @case switch
            {
                "user" => "How does Gonzalez add a family?",
                "personal" => "Add john@example.com to my family",
                _ => "How does St Mary Parish add a family?"
            };
            _names.Contains = @case == "organization";

            await Service(user: user).RecordFaqAnswerAsync(request);

            Assert.Single(_faq.Hits);
            Assert.Empty(_questions.Recorded);
        }

        /// <summary>
        /// When the list of organization names cannot be loaded the statistic is not recorded (fail closed), the hit is, and nothing throws.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFaqAnswerAsync_NamesCannotBeLoaded_RecordsNoStatistic()
        {
            _names.Throws = true;

            await Service().RecordFaqAnswerAsync(Answered());

            Assert.Single(_faq.Hits);
            Assert.Empty(_questions.Recorded);
            Assert.Contains(_logger.Entries, entry => entry.Contains("statistic was not recorded", StringComparison.Ordinal));
        }

        /// <summary>
        /// With the statistics switched off only the hit is recorded.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFaqAnswerAsync_StatisticsSwitchedOff_RecordsOnlyTheHit()
        {
            await Service(new AIChatSetting { QuestionStatEnabled = false }).RecordFaqAnswerAsync(Answered());

            Assert.Single(_faq.Hits);
            Assert.Empty(_questions.Recorded);
        }

        /// <summary>
        /// A failing hit record does not stop the statistic and never throws; a failing statistic never throws either; both are logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFaqAnswerAsync_FailuresAreSwallowedAndLogged()
        {
            _faq.HitThrows = true;
            await Service().RecordFaqAnswerAsync(Answered());
            Assert.Single(_questions.Recorded);

            _questions.Throws = true;
            await Service().RecordFaqAnswerAsync(Answered());

            Assert.Contains(_logger.Entries, entry => entry.Contains("was not recorded for user 31", StringComparison.Ordinal));
            Assert.Contains(_logger.Entries, entry => entry.Contains("statistic was not recorded", StringComparison.Ordinal));
        }

        // ---- RecordModelAnswerAsync ----

        private static AIModelAnsweredRequest ModelAnswered(string message = "How do I add a family?", string reply = "Open Families and choose Add.", bool refused = false, bool firstTurn = true)
        {
            return new AIModelAnsweredRequest { PortalCode = "parish", RoutePath = "/families", Language = "en", Message = message, Reply = reply, IsRefused = refused, IsFirstTurn = firstTurn };
        }

        /// <summary>
        /// A clean first question and answer are counted as answered by the model with the sample question, the sample answer and the keywords; the key is the key of the question and the row holds no user.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordModelAnswerAsync_CleanQuestion_RecordsTheCountAndTheSamples()
        {
            await Service().RecordModelAnswerAsync(ModelAnswered());

            var stat = Assert.Single(_questions.Recorded);
            Assert.Equal(("How do I add a family?", "Open Families and choose Add.", "add family how", AIQuestionAnswerSource.Model), (stat.SampleQuestion, stat.SampleAnswer, stat.SampleTokenSet, stat.AnswerSource));
            Assert.Equal(AIFaqMatcher.Key("How do I add a family?"), stat.QuestionKeyHex);
            string[] columns = ["AnswerSource", "Language", "PortalCode", "QuestionKeyHex", "RoutePath", "SampleAnswer", "SampleQuestion", "SampleTokenSet"];
            Assert.Equal(columns, typeof(AIQuestionRecordDTO).GetProperties().Select(property => property.Name).Order());
        }

        /// <summary>
        /// A message that is NOT the first of its conversation is neither counted nor sampled: a conversation history the user steered can never produce a sample or inflate a count, and nothing is even checked.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordModelAnswerAsync_NotTheFirstMessage_RecordsNothing()
        {
            await Service().RecordModelAnswerAsync(ModelAnswered(firstTurn: false));

            Assert.Empty(_questions.Calls);
            Assert.Empty(_names.Checked);
        }

        /// <summary>
        /// The organization names are searched ONCE, in the question and the answer together, against the in-memory list (every name counts, the asker's own included): no database read per message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordModelAnswerAsync_SearchesEveryOrganizationNameOnceInMemory()
        {
            await Service().RecordModelAnswerAsync(ModelAnswered());

            string? searched = Assert.Single(_names.Checked);
            Assert.Contains("How do I add a family?", searched, StringComparison.Ordinal);
            Assert.Contains("Open Families and choose Add.", searched, StringComparison.Ordinal);
            Assert.Empty(_chat.ForeignRequests);
            Assert.Equal(0, _chat.AllNamesReads);
        }

        /// <summary>
        /// When the reply screen of the model path already found the name of another organization, the result is reused: the statistic is skipped without scanning the text for names again.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordModelAnswerAsync_ReplyScreenAlreadyFoundAName_ReusesItAndRecordsNothing()
        {
            var request = ModelAnswered();
            request.ReplyHasForeignNames = true;

            await Service().RecordModelAnswerAsync(request);

            Assert.Empty(_questions.Calls);
            Assert.Empty(_names.Checked);
        }

        /// <summary>
        /// A refused answer (a safety rule replaced it) is counted but no sample is kept.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordModelAnswerAsync_RefusedAnswer_CountsWithNoSample()
        {
            await Service().RecordModelAnswerAsync(ModelAnswered(refused: true));

            var stat = Assert.Single(_questions.Recorded);
            Assert.Null(stat.SampleQuestion);
            Assert.Null(stat.SampleAnswer);
        }

        /// <summary>
        /// A question that looks like it carries personal data is skipped ENTIRELY: not even counted, because a key made of it could be tested against guessed values.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("Add john@example.com to my family")]
        [InlineData("Call 555-123-4567 about the family")]
        [InlineData("???")]
        public async Task RecordModelAnswerAsync_PersonalQuestion_IsNotRecordedAtAll(string message)
        {
            await Service().RecordModelAnswerAsync(ModelAnswered(message));

            Assert.Empty(_questions.Recorded);
        }

        /// <summary>
        /// A reply that holds personal data, a question or reply that holds the first or last name of the signed-in user, and a question or reply that holds the name of any organization are NOT recorded at all
        /// (no count, no sample: the unsalted key must never be stored for such a question).
        /// </summary>
        /// <param name="case">Which case is tested.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("reply with a phone number")]
        [InlineData("organization name")]
        [InlineData("user last name")]
        [InlineData("user first name")]
        public async Task RecordModelAnswerAsync_NameOrPersonalData_IsNotRecordedAtAll(string @case)
        {
            var user = new UserContextData { UserId = 31, DioceseId = 11, ParishId = 22, UserDetails = [new UserDetails { FirstName = "Maria", LastName = "Gonzalez" }] };
            var request = @case switch
            {
                "reply with a phone number" => ModelAnswered(reply: "Call the office at 555-123-4567."),
                "organization name" => ModelAnswered(),
                "user last name" => ModelAnswered(reply: "Open Families, Gonzalez, and choose Add."),
                _ => ModelAnswered(message: "How does maria add a family?")
            };
            _names.Contains = @case == "organization name";

            await Service(user: user).RecordModelAnswerAsync(request);

            Assert.Empty(_questions.Recorded);
        }

        /// <summary>
        /// A question longer than 300 characters is counted but keeps no sample.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordModelAnswerAsync_LongQuestion_CountsWithNoSample()
        {
            await Service().RecordModelAnswerAsync(ModelAnswered(message: "How do I add a family " + new string('x', 320)));

            var stat = Assert.Single(_questions.Recorded);
            Assert.Null(stat.SampleQuestion);
            Assert.Null(stat.SampleAnswer);
            Assert.Null(stat.SampleTokenSet);
            Assert.Equal(AIQuestionAnswerSource.Model, stat.AnswerSource);
        }

        /// <summary>
        /// When the list of organization names cannot be loaded NOTHING is recorded (fail closed) and a warning is logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordModelAnswerAsync_NamesCannotBeLoaded_RecordsNothing()
        {
            _names.Throws = true;

            await Service().RecordModelAnswerAsync(ModelAnswered());

            Assert.Empty(_questions.Recorded);
            Assert.Contains(_logger.Entries, entry => entry.Contains("name check failed", StringComparison.Ordinal));
        }

        /// <summary>
        /// With the statistics switched off nothing is recorded and nothing is searched; a failing record never throws.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordModelAnswerAsync_SwitchedOffOrFailing_NeverThrows()
        {
            await Service(new AIChatSetting { QuestionStatEnabled = false }).RecordModelAnswerAsync(ModelAnswered());
            Assert.Empty(_questions.Calls);
            Assert.Empty(_names.Checked);

            _questions.Throws = true;
            await Service().RecordModelAnswerAsync(ModelAnswered());

            Assert.Contains(_logger.Entries, entry => entry.Contains("statistic was not recorded", StringComparison.Ordinal));
        }
    }
}
