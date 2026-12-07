namespace CatholicConnect.Seminary.Application.Tests.Services.Seminarian
{
    /// <summary>
    /// Hand-written fake of ISeminarianRepository: answers the configured outcome, detail and document, or throws, and records the calls.
    /// </summary>
    public sealed class FakeSeminarianRepository: ISeminarianRepository
    {
        /// <summary>Gets or sets the outcome of Change Status.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets the profile GetByIdAsync answers.</summary>
        public SeminarianDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the document GetDocumentAsync answers.</summary>
        public DocumentFileResult Document { get; set; } = new() { Result = -6 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Gets the names of the methods called.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Answers an empty page, or throws.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<SeminarianListResult>> GetListAsync(SeminarianQueryDTO query)
        {
            Calls.Add(nameof(GetListAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new PagedResult<SeminarianListResult>());
        }

        /// <summary>Answers Detail.</summary>
        /// <param name="id">The seminarian (ignored).</param>
        /// <returns>The configured profile.</returns>
        public Task<SeminarianDetailResult?> GetByIdAsync(int id)
        {
            Calls.Add(nameof(GetByIdAsync));
            return Task.FromResult(Detail);
        }

        /// <summary>Answers empty lists.</summary>
        /// <returns>Empty lists.</returns>
        public Task<SeminarianLookupsResult> GetLookupsAsync()
        {
            Calls.Add(nameof(GetLookupsAsync));
            return Task.FromResult(new SeminarianLookupsResult());
        }

        /// <summary>Answers Document.</summary>
        /// <param name="seminarianId">The seminarian (ignored).</param>
        /// <param name="documentId">The document (ignored).</param>
        /// <returns>The configured document.</returns>
        public Task<DocumentFileResult> GetDocumentAsync(int seminarianId, int documentId)
        {
            Calls.Add(nameof(GetDocumentAsync));
            return Task.FromResult(Document);
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The change (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> ChangeStatusAsync(ChangeStatusDTO input)
        {
            Calls.Add(nameof(ChangeStatusAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Tests for <see cref="SeminarianService"/>: no entered seminary is refused before any data is touched; a profile outside the caller's seminarians answers 403 and a missing one 404; the
    /// outcomes of Change Status become their messages and status codes; a paper download answers the stored file or its refusal.
    /// </summary>
    public class SeminarianServiceTests
    {
        private readonly FakeSeminarianRepository _repository = new();

        private readonly FakeSeminaryFileHandler _files = new();

        private SeminarianService Service(UserContextData? user = null)
        {
            return new SeminarianService(_repository, _files, user ?? new UserContextData { UserId = 41, SeminaryId = 3, StaffId = 70, PortalRole = 1 }, NullLogger<SeminarianService>.Instance);
        }

        [Fact]
        public async Task GetListAsync_NoSeminaryEntered_Answers401AndTouchesNothing()
        {
            var result = await Service(new UserContextData { UserId = 41 }).GetListAsync(new SeminarianQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task GetListAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().GetListAsync(new SeminarianQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetByIdAsync_NotInTheSeminary_Answers404()
        {
            var result = await Service().GetByIdAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetByIdAsync_NotOneOfYours_Answers403WithoutData()
        {
            _repository.Detail = new SeminarianDetailResult { Profile = new SeminarianProfileResult { Access = 0 } };

            var result = await Service().GetByIdAsync(5);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(SeminaryMessages.SeminarianNotYours, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public async Task GetByIdAsync_FullOrSummary_Answers200(byte access)
        {
            _repository.Detail = new SeminarianDetailResult { Profile = new SeminarianProfileResult { Access = access } };

            var result = await Service().GetByIdAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Detail, result.ResultData);
        }

        [Fact]
        public async Task GetLookupsAsync_Answers200()
        {
            var result = await Service().GetLookupsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, SeminaryMessages.StatusChanged)]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-12, ErrorCodes.UnprocessableEntity, SeminaryMessages.StatusChangeNotPossible)]
        [InlineData(-13, ErrorCodes.UnprocessableEntity, SeminaryMessages.StatusDateInvalid)]
        [InlineData(-14, ErrorCodes.UnprocessableEntity, SeminaryMessages.StatusReasonInvalid)]
        [InlineData(-15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired)]
        public async Task ChangeStatusAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().ChangeStatusAsync(new ChangeStatusDTO { Id = 5, ChangeType = 1 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task ChangeStatusAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().ChangeStatusAsync(new ChangeStatusDTO { Id = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetDocumentAsync_Refused_Answers403()
        {
            _repository.Document = new DocumentFileResult { Result = -9 };

            var result = await Service().GetDocumentAsync(5, 7);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
        }

        [Fact]
        public async Task GetDocumentAsync_Allowed_AnswersTheFile()
        {
            _files.Files[FakeSeminaryFileHandler.Key(AdmissionStatusMap.DocumentDirectory(3), "b2.pdf")] = [1, 2, 3];
            _repository.Document = new DocumentFileResult { Result = 1, StoredFileName = "b2.pdf", OriginalFileName = "transcript.pdf", ContentType = FileSignature.PdfContentType };

            var result = await Service().GetDocumentAsync(5, 7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("transcript.pdf", Assert.IsType<FileDownloadResult>(result.ResultData).FileName);
        }
    }
}
