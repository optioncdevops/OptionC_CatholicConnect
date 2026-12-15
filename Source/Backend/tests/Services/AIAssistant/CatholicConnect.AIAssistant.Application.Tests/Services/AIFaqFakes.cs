namespace CatholicConnect.AIAssistant.Application.Tests.Services
{
    /// <summary>
    /// A fake IAIFaqRepository: it records the calls and the inputs and answers with configured values; it throws when told to.
    /// </summary>
    public sealed class FakeAIFaqRepository: IAIFaqRepository
    {
        /// <summary>Gets or sets the list page the read returns.</summary>
        public PagedResult<AIFaqListResult> Page { get; set; } = new() { Items = [new AIFaqListResult { Id = 1, PortalCode = "diocese", Language = "en", QuestionText = "How do I add a family?" }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the entry the read by id returns; null means it does not exist.</summary>
        public AIFaqResult? Entry { get; set; } = new() { Id = 1, PortalCode = "diocese", Language = "en", QuestionText = "How do I add a family?", AnswerText = "Open Families and choose Add.", Status = AIFaqStatus.Draft };

        /// <summary>Gets or sets the answer the exact lookup returns; null means no entry.</summary>
        public AIFaqAnswerResult? Exact { get; set; }

        /// <summary>Gets or sets the candidate phrases the keyword-overlap read returns.</summary>
        public List<AIFaqCandidateResult> Candidates { get; set; } = [];

        /// <summary>Gets or sets the answer the read of one Active entry returns; null means none.</summary>
        public AIFaqAnswerResult? ById { get; set; }

        /// <summary>Gets or sets the outcome of an add.</summary>
        public AIIdResult Added { get; set; } = new() { Id = 5 };

        /// <summary>Gets or sets the outcome of an update.</summary>
        public AIRowsAffectedResult Updated { get; set; } = new() { RowsAffected = 1 };

        /// <summary>Gets or sets the outcome of a status change.</summary>
        public AIRowsAffectedResult StatusChanged { get; set; } = new() { RowsAffected = 1 };

        /// <summary>Gets or sets the usage row of a recorded hit.</summary>
        public AIFaqHitResult Hit { get; set; } = new() { RequestId = 77 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets a value indicating whether only the record of a hit throws.</summary>
        public bool HitThrows { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last list query.</summary>
        public AIFaqQueryDTO? Query { get; private set; }

        /// <summary>Gets the input of the last add.</summary>
        public AIFaqSaveDTO? AddInput { get; private set; }

        /// <summary>Gets the input of the last update.</summary>
        public AIFaqSaveDTO? UpdateInput { get; private set; }

        /// <summary>Gets the input of the last status change.</summary>
        public AIFaqStatusDTO? StatusInput { get; private set; }

        /// <summary>Gets every status change, in order.</summary>
        public List<AIFaqStatusDTO> StatusInputs { get; } = [];

        /// <summary>Gets every lookup input, in order.</summary>
        public List<AIFaqLookupDTO> Lookups { get; } = [];

        /// <summary>Gets every recorded hit.</summary>
        public List<AIFaqHitDTO> Hits { get; } = [];

        /// <summary>
        /// Records the call and throws when told to.
        /// </summary>
        /// <param name="method">The method name.</param>
        public void Record(string method)
        {
            Calls.Add(method);
            if (Throws)
            {
                throw new InvalidOperationException("fake failure");
            }
        }

        /// <summary>Returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<AIFaqListResult>> GetAIFaqListAsync(AIFaqQueryDTO query)
        {
            Record(nameof(GetAIFaqListAsync));
            Query = query;
            return Task.FromResult(Page);
        }

        /// <summary>Returns the configured entry.</summary>
        /// <param name="input">The identifier.</param>
        /// <returns>The entry.</returns>
        public Task<AIFaqResult?> GetAIFaqByIdAsync(AIFaqIdDTO input)
        {
            Record(nameof(GetAIFaqByIdAsync));
            return Task.FromResult(Entry);
        }

        /// <summary>Returns the configured exact answer.</summary>
        /// <param name="input">The lookup.</param>
        /// <returns>The answer.</returns>
        public Task<AIFaqAnswerResult?> FindAIFaqExactAsync(AIFaqLookupDTO input)
        {
            Record(nameof(FindAIFaqExactAsync));
            Lookups.Add(input);
            return Task.FromResult(Exact);
        }

        /// <summary>Returns the configured candidates.</summary>
        /// <param name="input">The lookup.</param>
        /// <returns>The candidates.</returns>
        public Task<List<AIFaqCandidateResult>> GetAIFaqCandidatesAsync(AIFaqLookupDTO input)
        {
            Record(nameof(GetAIFaqCandidatesAsync));
            Lookups.Add(input);
            return Task.FromResult(Candidates);
        }

        /// <summary>Returns the configured entry by id.</summary>
        /// <param name="input">The lookup.</param>
        /// <returns>The answer.</returns>
        public Task<AIFaqAnswerResult?> GetAIFaqAnswerByIdAsync(AIFaqLookupDTO input)
        {
            Record(nameof(GetAIFaqAnswerByIdAsync));
            Lookups.Add(input);
            return Task.FromResult(ById);
        }

        /// <summary>Returns the configured add outcome.</summary>
        /// <param name="input">The entry.</param>
        /// <returns>The outcome.</returns>
        public Task<AIIdResult> AddAIFaqAsync(AIFaqSaveDTO input)
        {
            Record(nameof(AddAIFaqAsync));
            AddInput = input;
            return Task.FromResult(Added);
        }

        /// <summary>Records a hit and returns the configured usage row.</summary>
        /// <param name="input">The hit.</param>
        /// <returns>The usage row.</returns>
        public Task<AIFaqHitResult> RecordAIFaqHitAsync(AIFaqHitDTO input)
        {
            Record(nameof(RecordAIFaqHitAsync));
            Hits.Add(input);
            return HitThrows ? throw new InvalidOperationException("fake failure") : Task.FromResult(Hit);
        }

        /// <summary>Returns the configured update outcome.</summary>
        /// <param name="input">The entry.</param>
        /// <returns>The outcome.</returns>
        public Task<AIRowsAffectedResult> UpdateAIFaqAsync(AIFaqSaveDTO input)
        {
            Record(nameof(UpdateAIFaqAsync));
            UpdateInput = input;
            return Task.FromResult(Updated);
        }

        /// <summary>Returns the configured status outcome.</summary>
        /// <param name="input">The entry and the status.</param>
        /// <returns>The outcome.</returns>
        public Task<AIRowsAffectedResult> UpdateAIFaqStatusAsync(AIFaqStatusDTO input)
        {
            Record(nameof(UpdateAIFaqStatusAsync));
            StatusInput = input;
            StatusInputs.Add(input);
            return Task.FromResult(StatusChanged);
        }
    }

    /// <summary>
    /// A fake IAIQuestionRepository: it records the calls and the inputs and answers with configured values; it throws when told to.
    /// </summary>
    public sealed class FakeAIQuestionRepository: IAIQuestionRepository
    {
        /// <summary>Gets or sets the list page the read returns.</summary>
        public PagedResult<AIQuestionListResult> Page { get; set; } = new() { Items = [new AIQuestionListResult { Id = 1, PortalCode = "diocese", AskCount = 3 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the question the read by id returns; null means it does not exist.</summary>
        public AIQuestionResult? Question { get; set; } = new() { Id = 1, PortalCode = "diocese", SampleQuestion = "How do I add a family?", SampleAnswer = "Open Families." };

        /// <summary>Gets or sets the outcome of a promote.</summary>
        public AIIdResult Promoted { get; set; } = new() { Id = 9 };

        /// <summary>Gets or sets the outcome of a dismiss.</summary>
        public AIRowsAffectedResult Dismissed { get; set; } = new() { RowsAffected = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last list query.</summary>
        public AIQuestionQueryDTO? Query { get; private set; }

        /// <summary>Gets every recorded question.</summary>
        public List<AIQuestionRecordDTO> Recorded { get; } = [];

        /// <summary>Gets the input of the last dismiss.</summary>
        public AIQuestionDismissDTO? DismissInput { get; private set; }

        /// <summary>Gets or sets the candidates the automatic FAQ read returns.</summary>
        public List<AIQuestionResult> Candidates { get; set; } = [];

        /// <summary>Gets the last automatic FAQ read.</summary>
        public AIQuestionAutoLearnQueryDTO? CandidateQuery { get; private set; }

        /// <summary>Gets or sets the promote outcome per question identifier; a question not listed gets <see cref="Promoted"/>.</summary>
        public Dictionary<long, AIIdResult> PromotedById { get; } = [];

        /// <summary>Gets or sets the question identifiers whose promote throws.</summary>
        public HashSet<long> PromoteThrowsFor { get; } = [];

        /// <summary>Gets every question identifier that was promoted (the call was made), in order.</summary>
        public List<long> PromoteCalls { get; } = [];

        /// <summary>Gets every dismiss, in order.</summary>
        public List<AIQuestionDismissDTO> Dismisses { get; } = [];

        /// <summary>
        /// Records the call and throws when told to.
        /// </summary>
        /// <param name="method">The method name.</param>
        public void Record(string method)
        {
            Calls.Add(method);
            if (Throws)
            {
                throw new InvalidOperationException("fake failure");
            }
        }

        /// <summary>Returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<AIQuestionListResult>> GetAIQuestionListAsync(AIQuestionQueryDTO query)
        {
            Record(nameof(GetAIQuestionListAsync));
            Query = query;
            return Task.FromResult(Page);
        }

        /// <summary>Returns the configured candidates the way the SQL read does: asked at least MinAskCount times, in the order given, at most BatchSize rows.</summary>
        /// <param name="query">The fewest asks and the most rows.</param>
        /// <returns>The candidates.</returns>
        public Task<List<AIQuestionResult>> GetAIQuestionAutoLearnCandidatesAsync(AIQuestionAutoLearnQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetAIQuestionAutoLearnCandidatesAsync));
            CandidateQuery = query;
            return Task.FromResult(Candidates.Where(candidate => candidate.ThumbsDownCount <= candidate.ThumbsUpCount && (candidate.AskCount >= query.MinAskCount || (candidate.ThumbsUpCount >= query.MinThumbsUp && candidate.ThumbsUpCount > candidate.ThumbsDownCount))).Take(query.BatchSize).ToList());
        }

        /// <summary>Gets every rating that was recorded in the statistics, in order.</summary>
        public List<AIQuestionFeedbackDTO> Feedbacks { get; } = [];

        /// <summary>Records the rating.</summary>
        /// <param name="input">The question key, the FAQ entry and the rating before and after.</param>
        /// <returns>A result that says one statistic row changed.</returns>
        public Task<AIQuestionFeedbackResult> RecordAIQuestionFeedbackAsync(AIQuestionFeedbackDTO input)
        {
            Record(nameof(RecordAIQuestionFeedbackAsync));
            Feedbacks.Add(input);
            return Task.FromResult(new AIQuestionFeedbackResult { StatRowsUpdated = 1 });
        }

        /// <summary>Returns the configured question.</summary>
        /// <param name="input">The identifier.</param>
        /// <returns>The question.</returns>
        public Task<AIQuestionResult?> GetAIQuestionByIdAsync(AIQuestionIdDTO input)
        {
            Record(nameof(GetAIQuestionByIdAsync));
            return Task.FromResult(Question);
        }

        /// <summary>Records the question.</summary>
        /// <param name="input">The question.</param>
        /// <returns>A statistic row.</returns>
        public Task<AIQuestionRecordResult> RecordAIQuestionAsync(AIQuestionRecordDTO input)
        {
            Record(nameof(RecordAIQuestionAsync));
            Recorded.Add(input);
            return Task.FromResult(new AIQuestionRecordResult { Id = 1 });
        }

        /// <summary>Returns the configured promote outcome.</summary>
        /// <param name="input">The identifier.</param>
        /// <returns>The outcome.</returns>
        public Task<AIIdResult> PromoteAIQuestionAsync(AIQuestionIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Record(nameof(PromoteAIQuestionAsync));
            PromoteCalls.Add(input.Id);
            return PromoteThrowsFor.Contains(input.Id) ? throw new InvalidOperationException("fake failure") : Task.FromResult(PromotedById.TryGetValue(input.Id, out var outcome) ? outcome : Promoted);
        }

        /// <summary>Returns the configured dismiss outcome.</summary>
        /// <param name="input">The identifier and the state.</param>
        /// <returns>The outcome.</returns>
        public Task<AIRowsAffectedResult> DismissAIQuestionAsync(AIQuestionDismissDTO input)
        {
            Record(nameof(DismissAIQuestionAsync));
            DismissInput = input;
            Dismisses.Add(input);
            return Task.FromResult(Dismissed);
        }
    }

    /// <summary>
    /// A fake IAIFaqScreeningService: it records the requests and answers with a configured verdict; it throws when told to.
    /// </summary>
    public sealed class FakeAIFaqScreeningService: IAIFaqScreeningService
    {
        /// <summary>Gets or sets the verdict every screen returns.</summary>
        public AIFaqScreenResult Verdict { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether the screen throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets the request number (1 based) from which the verdict applies; earlier requests are allowed. 0 means every request gets the verdict.</summary>
        public int RefuseFromRequest { get; set; }

        /// <summary>Gets every request screened.</summary>
        public List<AIFaqScreenRequest> Requests { get; } = [];

        /// <summary>Records the request and returns the verdict.</summary>
        /// <param name="request">The answer to screen.</param>
        /// <returns>The verdict.</returns>
        public Task<AIFaqScreenResult> ScreenAnswerAsync(AIFaqScreenRequest request)
        {
            Requests.Add(request);
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(RefuseFromRequest > 0 && Requests.Count < RefuseFromRequest ? new AIFaqScreenResult() : Verdict);
        }
    }

    /// <summary>
    /// A fake IAIFaqTenantNameService: it records the texts checked and answers with a configured value; it throws when told to (the list of names cannot be loaded).
    /// </summary>
    public sealed class FakeAIFaqTenantNameService: IAIFaqTenantNameService
    {
        /// <summary>Gets or sets a value indicating whether every text is said to hold an organization name.</summary>
        public bool Contains { get; set; }

        /// <summary>Gets or sets a value indicating whether the check throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets every text checked.</summary>
        public List<string?> Checked { get; } = [];

        /// <summary>Records the text and returns the configured answer.</summary>
        /// <param name="text">The text to search.</param>
        /// <returns>The configured answer.</returns>
        public Task<bool> ContainsTenantNameAsync(string? text)
        {
            Checked.Add(text);
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Contains);
        }
    }

    /// <summary>
    /// A fake IAIFaqChatService for the chat tests: it answers with a configured FAQ answer and records what the chat reports.
    /// </summary>
    public sealed class FakeAIFaqChatService: IAIFaqChatService
    {
        /// <summary>Gets or sets the answer the lookup returns; null means the FAQ has none.</summary>
        public AIFaqChatAnswer? Answer { get; set; }

        /// <summary>Gets every lookup request.</summary>
        public List<AIFaqChatRequest> Lookups { get; } = [];

        /// <summary>Gets every answer from the FAQ the chat reported.</summary>
        public List<AIFaqAnsweredRequest> FaqAnswers { get; } = [];

        /// <summary>Gets every model answer the chat reported.</summary>
        public List<AIModelAnsweredRequest> ModelAnswers { get; } = [];

        /// <summary>Records the request and returns the configured answer.</summary>
        /// <param name="request">The question.</param>
        /// <returns>The answer, or null.</returns>
        public Task<AIFaqChatAnswer?> FindAnswerAsync(AIFaqChatRequest request)
        {
            Lookups.Add(request);
            return Task.FromResult(Answer);
        }

        /// <summary>Records an answer from the FAQ.</summary>
        /// <param name="request">What was answered.</param>
        /// <returns>A completed task.</returns>
        public Task RecordFaqAnswerAsync(AIFaqAnsweredRequest request)
        {
            FaqAnswers.Add(request);
            return Task.CompletedTask;
        }

        /// <summary>Records a model answer.</summary>
        /// <param name="request">What was answered.</param>
        /// <returns>A completed task.</returns>
        public Task RecordModelAnswerAsync(AIModelAnsweredRequest request)
        {
            ModelAnswers.Add(request);
            return Task.CompletedTask;
        }

        /// <summary>Gets every rating the chat reported.</summary>
        public List<AIFaqFeedbackRequest> Feedbacks { get; } = [];

        /// <summary>Records a rating.</summary>
        /// <param name="request">The rated answer, the account and the rating before and after.</param>
        /// <returns>A completed task.</returns>
        public Task RecordFeedbackAsync(AIFaqFeedbackRequest request)
        {
            Feedbacks.Add(request);
            return Task.CompletedTask;
        }
    }
}
