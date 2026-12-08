namespace CatholicConnect.JobPortal.Application.Tests.Services.FormTemplate
{
    /// <summary>
    /// Hand-written fake of IFormTemplateRepository: answers what a test sets and records what it was given.
    /// </summary>
    public sealed class FakeFormTemplateRepository: IFormTemplateRepository
    {
        /// <summary>Gets or sets the page of templates.</summary>
        public PagedResult<FormTemplateListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the template read by id.</summary>
        public FormTemplateResult? Template { get; set; }

        /// <summary>Gets or sets the answer of save, update and delete.</summary>
        public JobManageResult Manage { get; set; } = new() { Result = (int)JobManageStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the template the save received.</summary>
        public FormTemplateDTO? Saved { get; private set; }

        /// <summary>Gets the template the update received.</summary>
        public FormTemplateUpdateDTO? Updated { get; private set; }

        /// <summary>Answers the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<FormTemplateListResult>> GetFormTemplatesAsync(FormTemplateQueryDTO query)
        {
            return Answer(nameof(GetFormTemplatesAsync), Page);
        }

        /// <summary>Answers the configured template.</summary>
        /// <param name="id">The template id.</param>
        /// <returns>The template, or null.</returns>
        public Task<FormTemplateResult?> GetFormTemplateAsync(int id)
        {
            return Answer(nameof(GetFormTemplateAsync), Template);
        }

        /// <summary>Records the save and answers the configured result.</summary>
        /// <param name="input">The template.</param>
        /// <returns>The configured result.</returns>
        public Task<JobManageResult> SaveFormTemplateAsync(FormTemplateDTO input)
        {
            Saved = input;
            return Answer(nameof(SaveFormTemplateAsync), Manage);
        }

        /// <summary>Records the update and answers the configured result.</summary>
        /// <param name="input">The template.</param>
        /// <returns>The configured result.</returns>
        public Task<JobManageResult> UpdateFormTemplateAsync(FormTemplateUpdateDTO input)
        {
            Updated = input;
            return Answer(nameof(UpdateFormTemplateAsync), Manage);
        }

        /// <summary>Answers the configured result.</summary>
        /// <param name="id">The template id.</param>
        /// <returns>The configured result.</returns>
        public Task<JobManageResult> DeleteFormTemplateAsync(int id)
        {
            return Answer(nameof(DeleteFormTemplateAsync), Manage);
        }

        /// <summary>Records a call and answers the value, or throws when the test asks.</summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="value">The answer.</param>
        /// <returns>The answer.</returns>
        private Task<T> Answer<T>(string name, T value)
        {
            Calls.Add(name);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(value);
        }
    }

    /// <summary>
    /// Tests for <see cref="FormTemplateService"/>: the page and the template are passed through, a missing template answers NotFound, and every procedure outcome
    /// of save, update and delete maps to its status and catalog message.
    /// </summary>
    public class FormTemplateServiceTests
    {
        /// <summary>The fake repository of the test.</summary>
        private readonly FakeFormTemplateRepository _repository = new();

        /// <summary>Creates the service under test with the fake repository, signed in as account 7.</summary>
        /// <returns>The service.</returns>
        private FormTemplateService Service()
        {
            return new FormTemplateService(_repository, new UserContextData { UserId = 7 }, NullLogger<FormTemplateService>.Instance);
        }

        [Fact]
        public async Task GetFormTemplatesAsync_ReturnsThePage()
        {
            var result = await Service().GetFormTemplatesAsync(new FormTemplateQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
        }

        [Fact]
        public async Task GetFormTemplatesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetFormTemplatesAsync(new FormTemplateQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetFormTemplateAsync_TemplateFound_ReturnsTheTemplate()
        {
            _repository.Template = new FormTemplateResult { Id = 4, Name = "Choir roles", ResumeMode = 1, CoverLetterMode = 2 };

            var result = await Service().GetFormTemplateAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Template, result.ResultData);
        }

        [Fact]
        public async Task GetFormTemplateAsync_NoTemplate_ReturnsNotFound()
        {
            var result = await Service().GetFormTemplateAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(JobPortalMessages.FormTemplateNotFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetFormTemplateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetFormTemplateAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SaveFormTemplateAsync_NewTemplate_ReturnsCreatedAndTheNewId()
        {
            _repository.Manage = new JobManageResult { Result = 31 };
            var template = new FormTemplateDTO { Name = "Choir roles" };

            var result = await Service().SaveFormTemplateAsync(template);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(31, result.ResultData);
            Assert.Same(template, _repository.Saved);
        }

        [Theory]
        [InlineData(JobManageStatus.NotPoster, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(JobManageStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.FormInvalid)]
        [InlineData(JobManageStatus.NameTaken, ErrorCodes.Conflict, JobPortalMessages.FormTemplateNameTaken)]
        [InlineData(JobManageStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(JobManageStatus.FormLocked, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(JobManageStatus.AudienceMissing, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(JobManageStatus.AudienceNotAllowed, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveFormTemplateAsync_Refused_ReturnsTheMatchingStatusAndMessage(JobManageStatus status, int expected, string message)
        {
            _repository.Manage = new JobManageResult { Result = (int)status };

            var result = await Service().SaveFormTemplateAsync(new FormTemplateDTO { Name = "Choir roles" });

            Assert.Equal(expected, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task UpdateFormTemplateAsync_Done_ReturnsSuccessAndTheTemplateId()
        {
            var template = new FormTemplateUpdateDTO { Id = 4, Name = "Choir roles" };

            var result = await Service().UpdateFormTemplateAsync(template);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(4, result.ResultData);
            Assert.Same(template, _repository.Updated);
            Assert.Equal([nameof(IFormTemplateRepository.UpdateFormTemplateAsync)], _repository.Calls);
        }

        [Theory]
        [InlineData(JobManageStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.FormTemplateNotFound)]
        [InlineData(JobManageStatus.NotPoster, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(JobManageStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.FormInvalid)]
        [InlineData(JobManageStatus.NameTaken, ErrorCodes.Conflict, JobPortalMessages.FormTemplateNameTaken)]
        [InlineData(JobManageStatus.FormLocked, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(JobManageStatus.WrongState, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(JobManageStatus.AudienceMissing, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(JobManageStatus.AudienceNotAllowed, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateFormTemplateAsync_Refused_ReturnsTheMatchingStatusAndMessage(JobManageStatus status, int expected, string message)
        {
            _repository.Manage = new JobManageResult { Result = (int)status };

            var result = await Service().UpdateFormTemplateAsync(new FormTemplateUpdateDTO { Id = 4, Name = "Choir roles" });

            Assert.Equal(expected, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task UpdateFormTemplateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateFormTemplateAsync(new FormTemplateUpdateDTO { Id = 4, Name = "Choir roles" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SaveFormTemplateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveFormTemplateAsync(new FormTemplateDTO { Name = "Choir roles" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteFormTemplateAsync_Done_ReturnsDeleted()
        {
            var result = await Service().DeleteFormTemplateAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(4, result.ResultData);
        }

        [Theory]
        [InlineData(JobManageStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.FormTemplateNotFound)]
        [InlineData(JobManageStatus.NotPoster, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(JobManageStatus.NameTaken, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        [InlineData(JobManageStatus.AudienceMissing, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        [InlineData(JobManageStatus.AudienceNotAllowed, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteFormTemplateAsync_Refused_ReturnsTheMatchingStatusAndMessage(JobManageStatus status, int expected, string message)
        {
            _repository.Manage = new JobManageResult { Result = (int)status };

            var result = await Service().DeleteFormTemplateAsync(4);

            Assert.Equal(expected, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task DeleteFormTemplateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteFormTemplateAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
