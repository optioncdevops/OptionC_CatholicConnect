namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIKnowledge
{
    /// <summary>
    /// Tests for <see cref="AIKnowledgeService"/>: every outcome of the catalog procedure maps to an explicit status code and message (create a Draft, publish with its four refusals, discard, edit a page, change a
    /// sensitivity, save a term), the reads return what the repository gave, an unknown version or page answers 404, a request without a user reads or changes nothing, and a failure answers 500 without exception text.
    /// </summary>
    public class AIKnowledgeServiceTests
    {
        private readonly FakeAIKnowledgeRepository _repository = new();
        private readonly CapturingLogger<AIKnowledgeService> _logger = new();

        private AIKnowledgeService Service(UserContextData? user = null)
        {
            return new AIKnowledgeService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>
        /// The four list reads return the page the repository gave and answer 200 with the standard text; blank portal filters are sent as none.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Reads_ReturnWhatTheRepositoryGave()
        {
            var versions = await Service().GetAIKnowledgeVersionListAsync(new AIKnowledgeVersionQueryDTO { PortalCode = "  " });
            var pages = await Service().GetAIKnowledgePageListAsync(new AIKnowledgePageQueryDTO { VersionId = 7 });
            var lines = await Service().GetAIKnowledgePageChangedLinesAsync(new AIKnowledgePageKeyDTO { VersionId = 7, PageCode = "p" });
            var terms = await Service().GetAIKnowledgeGlossaryListAsync(new AIKnowledgeGlossaryQueryDTO { VersionId = 7, PortalCode = "" });

            ResultArgs[] reads = [versions, pages, lines, terms];
            Assert.All(reads, result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            Assert.Same(_repository.Versions, versions.ResultData);
            Assert.Same(_repository.Pages, pages.ResultData);
            Assert.Same(_repository.Lines, lines.ResultData);
            Assert.Same(_repository.Terms, terms.ResultData);
            Assert.Null(_repository.VersionQuery!.PortalCode);
            Assert.Null(_repository.GlossaryQuery!.PortalCode);
        }

        /// <summary>
        /// The freshness summary returns the rows the repository gave with the standard text; the list returns the page and sends a blank portal as none.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Freshness_ReturnWhatTheRepositoryGave()
        {
            var summary = await Service().GetAIKnowledgeFreshnessAsync();
            var list = await Service().GetAIKnowledgeFreshnessListAsync(new AIKnowledgeFreshnessQueryDTO { PortalCode = "   ", Kind = AIKnowledgeFreshnessKind.Orphaned });

            ResultArgs[] reads = [summary, list];
            Assert.All(reads, result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            Assert.Same(_repository.Freshness, summary.ResultData);
            Assert.Same(_repository.FreshnessItems, list.ResultData);
            Assert.Null(_repository.FreshnessQuery!.PortalCode);
            Assert.Equal(AIKnowledgeFreshnessKind.Orphaned, _repository.FreshnessQuery.Kind);
            Assert.Equal([nameof(IAIKnowledgeRepository.GetAIKnowledgeFreshnessAsync), nameof(IAIKnowledgeRepository.GetAIKnowledgeFreshnessListAsync)], _repository.Calls);
        }

        /// <summary>
        /// The page detail returns the page, and an unknown page answers 404 with its message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIKnowledgePageByIdAsync_FoundAndUnknown_Answer200And404()
        {
            var key = new AIKnowledgePageKeyDTO { VersionId = 7, PageCode = "p" };

            var found = await Service().GetAIKnowledgePageByIdAsync(key);
            _repository.Page = null;
            var missing = await Service().GetAIKnowledgePageByIdAsync(key);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.NotNull(found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(AIKnowledgeMessages.PageNotFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
        }

        /// <summary>
        /// The diff reads the version first: a known version gives the diff, an unknown one answers 404 and the diff is not read.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIKnowledgeDiffAsync_KnownAndUnknownVersion_Answer200And404()
        {
            var query = new AIKnowledgeDiffQueryDTO { VersionId = 7 };

            var known = await Service().GetAIKnowledgeDiffAsync(query);
            _repository.Calls.Clear();
            _repository.Versions = new PagedResult<AIKnowledgeVersionResult>();
            var unknown = await Service().GetAIKnowledgeDiffAsync(query);

            Assert.Equal(ErrorCodes.Success, known.StatusCode);
            Assert.Same(_repository.Diff, known.ResultData);
            Assert.Equal(ErrorCodes.NotFound, unknown.StatusCode);
            Assert.Equal(AIKnowledgeMessages.VersionNotFound, unknown.StatusMessage);
            Assert.Equal([nameof(IAIKnowledgeRepository.GetAIKnowledgeVersionListAsync)], _repository.Calls);
            Assert.Equal(7, _repository.VersionQuery!.VersionId);
        }

        /// <summary>
        /// A new Draft answers 201 with the version and trims the build label; the copy flag reaches the repository.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CreateAIKnowledgeDraftAsync_Created_Answers201WithTheVersion()
        {
            var result = await Service().CreateAIKnowledgeDraftAsync(new AIKnowledgeDraftDTO { PortalCode = "diocese", BuildLabel = "  build 5  ", CopyPublished = true });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Draft, result.ResultData);
            Assert.Equal("build 5", _repository.DraftInput!.BuildLabel);
            Assert.True(_repository.DraftInput.CopyPublished);
        }

        /// <summary>
        /// The refusals of a Draft creation: no such portal 404, an open Draft 409 with its id in the answer, nothing to copy 409.
        /// </summary>
        /// <param name="outcome">The negative identifier the procedure answers.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <param name="hasData">Whether the answer still carries the outcome (the open Draft).</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIKnowledgeOutcome.PortalNotFound, ErrorCodes.NotFound, AIKnowledgeMessages.PortalNotFound, false)]
        [InlineData(AIKnowledgeOutcome.DraftExists, ErrorCodes.Conflict, AIKnowledgeMessages.DraftExists, true)]
        [InlineData(AIKnowledgeOutcome.NothingPublished, ErrorCodes.Conflict, AIKnowledgeMessages.NothingToCopy, false)]
        public async Task CreateAIKnowledgeDraftAsync_Refused_MapsTheOutcome(int outcome, int code, string message, bool hasData)
        {
            _repository.Draft = new AIKnowledgeDraftResult { Id = outcome, ExistingDraftId = 4 };

            var result = await Service().CreateAIKnowledgeDraftAsync(new AIKnowledgeDraftDTO { PortalCode = "diocese" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(hasData, result.ResultData is not null);
        }

        /// <summary>
        /// A publish answers 200 with "Published successfully." and the version, and logs who published it.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task PublishAIKnowledgeVersionAsync_Published_Answers200AndLogsTheUser()
        {
            var result = await Service().PublishAIKnowledgeVersionAsync(new AIKnowledgeVersionIdDTO { VersionId = 9 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(AIKnowledgeMessages.Published, result.StatusMessage);
            Assert.Same(_repository.Published, result.ResultData);
            Assert.Contains(_logger.Entries, entry => entry.Contains("was published by user 7", StringComparison.Ordinal));
        }

        /// <summary>
        /// The four refusals of a publish map to their status and message: not a Draft 409, no pages 400, problems 400 (the list is returned), identical 409.
        /// </summary>
        /// <param name="outcome">The negative identifier the procedure answers.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <param name="hasData">Whether the answer carries the problems.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(-1, ErrorCodes.Conflict, AIKnowledgeMessages.PublishNotADraft, false)]
        [InlineData(-2, ErrorCodes.BadRequest, AIKnowledgeMessages.NothingToPublish, false)]
        [InlineData(-3, ErrorCodes.BadRequest, AIKnowledgeMessages.PublishProblems, true)]
        [InlineData(-4, ErrorCodes.Conflict, AIKnowledgeMessages.PublishIdentical, false)]
        public async Task PublishAIKnowledgeVersionAsync_Refused_MapsTheOutcome(int outcome, int code, string message, bool hasData)
        {
            _repository.Published = new AIKnowledgePublishResult { Id = outcome, Problems = [new AIKnowledgeProblemResult { PageCode = "p", Problem = "ParentMissing: x" }] };

            var result = await Service().PublishAIKnowledgeVersionAsync(new AIKnowledgeVersionIdDTO { VersionId = 9 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(hasData, result.ResultData is not null);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains("was published", StringComparison.Ordinal));
        }

        /// <summary>
        /// A discard answers 200 for a Draft and 409 for any other version.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task DiscardAIKnowledgeDraftAsync_DraftAndNotADraft_Answer200And409()
        {
            var discarded = await Service().DiscardAIKnowledgeDraftAsync(new AIKnowledgeVersionIdDTO { VersionId = 9 });
            _repository.Changed = new AIRowsAffectedResult { RowsAffected = -1 };
            var refused = await Service().DiscardAIKnowledgeDraftAsync(new AIKnowledgeVersionIdDTO { VersionId = 2 });

            Assert.Equal((ErrorCodes.Success, AIKnowledgeMessages.Discarded), (discarded.StatusCode, discarded.StatusMessage));
            Assert.Equal((ErrorCodes.Conflict, AIKnowledgeMessages.NotADraft), (refused.StatusCode, refused.StatusMessage));
        }

        /// <summary>
        /// A glossary term is saved with 201, trimmed, and an empty optional text is sent as none; a version that is not a Draft answers 409.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAIKnowledgeTermAsync_SavedAndNotADraft_Answer201And409()
        {
            var saved = await Service().SaveAIKnowledgeTermAsync(new AIKnowledgeTermDTO { VersionId = 9, TermEn = " Baptism ", TermEs = " Bautismo ", MeaningEn = "  ", Synonyms = " christening " });
            _repository.Changed = new AIRowsAffectedResult { RowsAffected = -1 };
            var refused = await Service().SaveAIKnowledgeTermAsync(new AIKnowledgeTermDTO { VersionId = 2, TermEn = "x", TermEs = "y" });

            Assert.Equal((ErrorCodes.Created, ErrorMessages.SavedSuccessfully), (saved.StatusCode, saved.StatusMessage));
            Assert.Equal(("x", "y"), (_repository.TermInput!.TermEn, _repository.TermInput.TermEs));
            Assert.Equal((ErrorCodes.Conflict, AIKnowledgeMessages.NotADraft), (refused.StatusCode, refused.StatusMessage));
        }

        /// <summary>
        /// A page edit trims its texts, answers 200 when saved, 404 for an unknown page and 409 for a version that is not a Draft.
        /// </summary>
        /// <param name="outcome">The row count the procedure answers.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(-2, ErrorCodes.NotFound, AIKnowledgeMessages.PageNotFound)]
        [InlineData(-1, ErrorCodes.Conflict, AIKnowledgeMessages.NotADraft)]
        public async Task UpdateAIKnowledgePageAsync_MapsTheOutcome(int outcome, int code, string message)
        {
            _repository.Changed = new AIRowsAffectedResult { RowsAffected = outcome };

            var result = await Service().UpdateAIKnowledgePageAsync(new AIKnowledgePageUpdateDTO { VersionId = 9, PageCode = "p", TitleEs = "  Titulo  ", PurposeEn = "  Purpose  ", PurposeEs = " " });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal(("Titulo", "Purpose", null), (_repository.PageInput!.TitleEs, _repository.PageInput.PurposeEn, _repository.PageInput.PurposeEs));
        }

        /// <summary>
        /// A sensitivity change maps every procedure answer: saved 200, unchanged 200 with its own text, unknown field 404, a value outside 0 to 3 400, not a Draft 409.
        /// </summary>
        /// <param name="outcome">The row count the procedure answers.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.Success, AIKnowledgeMessages.NoChange)]
        [InlineData(-2, ErrorCodes.NotFound, AIKnowledgeMessages.FieldNotFound)]
        [InlineData(-3, ErrorCodes.BadRequest, AIKnowledgeMessages.SensitivityInvalid)]
        [InlineData(-1, ErrorCodes.Conflict, AIKnowledgeMessages.NotADraft)]
        public async Task UpdateAIKnowledgeFieldSensitivityAsync_MapsTheOutcome(int outcome, int code, string message)
        {
            _repository.Changed = new AIRowsAffectedResult { RowsAffected = outcome };

            var result = await Service().UpdateAIKnowledgeFieldSensitivityAsync(new AIKnowledgeFieldSensitivityDTO { VersionId = 9, PageCode = "p", FieldCode = "f", Sensitivity = 2 });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>
        /// A request without a user answers 401 from every method and reads or changes nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var service = Service(TestUsers.Anonymous());
            var key = new AIKnowledgePageKeyDTO { VersionId = 1, PageCode = "p" };
            var id = new AIKnowledgeVersionIdDTO { VersionId = 1 };

            var results = new[]
            {
                await service.GetAIKnowledgeVersionListAsync(new AIKnowledgeVersionQueryDTO()),
                await service.GetAIKnowledgePageListAsync(new AIKnowledgePageQueryDTO()),
                await service.GetAIKnowledgePageByIdAsync(key),
                await service.GetAIKnowledgeDiffAsync(new AIKnowledgeDiffQueryDTO()),
                await service.GetAIKnowledgePageChangedLinesAsync(key),
                await service.GetAIKnowledgeGlossaryListAsync(new AIKnowledgeGlossaryQueryDTO()),
                await service.GetAIKnowledgeFreshnessAsync(),
                await service.GetAIKnowledgeFreshnessListAsync(new AIKnowledgeFreshnessQueryDTO()),
                await service.CreateAIKnowledgeDraftAsync(new AIKnowledgeDraftDTO()),
                await service.SaveAIKnowledgeTermAsync(new AIKnowledgeTermDTO()),
                await service.PublishAIKnowledgeVersionAsync(id),
                await service.DiscardAIKnowledgeDraftAsync(id),
                await service.UpdateAIKnowledgePageAsync(new AIKnowledgePageUpdateDTO()),
                await service.UpdateAIKnowledgeFieldSensitivityAsync(new AIKnowledgeFieldSensitivityDTO())
            };

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message and no exception text, from every method, and is logged each time.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();
            var key = new AIKnowledgePageKeyDTO { VersionId = 1, PageCode = "p" };
            var id = new AIKnowledgeVersionIdDTO { VersionId = 1 };

            var results = new[]
            {
                await service.GetAIKnowledgeVersionListAsync(new AIKnowledgeVersionQueryDTO()),
                await service.GetAIKnowledgePageListAsync(new AIKnowledgePageQueryDTO()),
                await service.GetAIKnowledgePageByIdAsync(key),
                await service.GetAIKnowledgeDiffAsync(new AIKnowledgeDiffQueryDTO()),
                await service.GetAIKnowledgePageChangedLinesAsync(key),
                await service.GetAIKnowledgeGlossaryListAsync(new AIKnowledgeGlossaryQueryDTO()),
                await service.GetAIKnowledgeFreshnessAsync(),
                await service.GetAIKnowledgeFreshnessListAsync(new AIKnowledgeFreshnessQueryDTO()),
                await service.CreateAIKnowledgeDraftAsync(new AIKnowledgeDraftDTO()),
                await service.SaveAIKnowledgeTermAsync(new AIKnowledgeTermDTO()),
                await service.PublishAIKnowledgeVersionAsync(id),
                await service.DiscardAIKnowledgeDraftAsync(id),
                await service.UpdateAIKnowledgePageAsync(new AIKnowledgePageUpdateDTO()),
                await service.UpdateAIKnowledgeFieldSensitivityAsync(new AIKnowledgeFieldSensitivityDTO())
            };

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
            Assert.Equal(results.Length, _logger.Entries.Count);
        }
    }
}
