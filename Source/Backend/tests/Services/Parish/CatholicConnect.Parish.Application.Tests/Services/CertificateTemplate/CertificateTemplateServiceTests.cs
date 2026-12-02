namespace CatholicConnect.Parish.Application.Tests.Services.CertificateTemplate
{
    /// <summary>
    /// Tests for <see cref="CertificateTemplateService"/>: the list and the template choices for a signed-in user, the unauthenticated refusal, every save,
    /// create, rename and delete outcome with its exact status code and message, the input passed to the repository and the exception path.
    /// </summary>
    public class CertificateTemplateServiceTests
    {
        private readonly FakeCertificateTemplateRepository _repository = new();

        private CertificateTemplateService Service(UserContextData? user = null)
        {
            return new CertificateTemplateService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CertificateTemplateService>.Instance);
        }

        [Fact]
        public async Task GetTemplatesAsync_SignedIn_ReturnsSuccessWithTheTemplates()
        {
            _repository.Templates = [new CertificateTemplateResult { Id = 1, SacramentType = 1, Code = "Standard", Name = "Standard", IsDefault = true, IsSelected = true }];

            var result = await Service().GetTemplatesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Templates, result.ResultData);
        }

        [Fact]
        public async Task GetTemplatesAsync_Anonymous_ReturnsUnauthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetTemplatesAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetTemplatesAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().GetTemplatesAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetTemplateOptionsAsync_SignedIn_ReturnsSuccessWithTheTemplates()
        {
            _repository.Templates = [new CertificateTemplateResult { Id = 100001, SacramentType = 1, Code = "Custom100001", Name = "Parish Baptism", IsCustom = true, IsSelected = true }];

            var result = await Service().GetTemplateOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Templates, result.ResultData);
        }

        [Fact]
        public async Task GetTemplateOptionsAsync_Anonymous_ReturnsUnauthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetTemplateOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetTemplateOptionsAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().GetTemplateOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.UnprocessableEntity, ParishMessages.CertificateTemplateSourceInvalid)]
        [InlineData(-2, ErrorCodes.Conflict, ParishMessages.CertificateTemplateNameExists)]
        [InlineData(9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CreateTemplateAsync_Outcome_AnswersItsStatusAndMessage(int outcome, int statusCode, string message)
        {
            _repository.SaveOutcome = outcome;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism" });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task CreateTemplateAsync_Created_ReturnsTheNewTemplate()
        {
            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism", SourceTemplateId = 5 });

            var created = Assert.IsType<CertificateTemplateCreateResult>(result.ResultData);
            Assert.Equal(100001, created.Id);
            Assert.Equal("Custom100001", created.Code);
        }

        [Fact]
        public async Task CreateTemplateAsync_Refused_ReturnsNoData()
        {
            _repository.SaveOutcome = (int)CertificateTemplateSaveStatus.NameExists;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism" });

            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CreateTemplateAsync_SignedIn_PassesTheInputUnchanged()
        {
            var input = new CertificateTemplateCreateDTO { SacramentType = 2, Name = "Parish Communion", SourceTemplateId = 7 };

            await Service().CreateTemplateAsync(input);

            Assert.Same(input, _repository.ReceivedCreate);
        }

        [Fact]
        public async Task CreateTemplateAsync_Anonymous_ReturnsUnauthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(_repository.ReceivedCreate);
        }

        [Fact]
        public async Task CreateTemplateAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task CreateTemplateAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().CreateTemplateAsync(null!));
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.UnprocessableEntity, ParishMessages.CertificateTemplateInvalid)]
        [InlineData(-2, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveTemplateAsync_Outcome_AnswersItsStatusAndMessage(int outcome, int statusCode, string message)
        {
            _repository.SaveOutcome = outcome;

            var result = await Service().SaveTemplateAsync(new CertificateTemplateDTO { SacramentType = 1, TemplateId = 1 });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task SaveTemplateAsync_SignedIn_PassesTheInputUnchanged()
        {
            var input = new CertificateTemplateDTO { SacramentType = 1, TemplateId = 1 };

            await Service().SaveTemplateAsync(input);

            Assert.Same(input, _repository.ReceivedInput);
        }

        [Fact]
        public async Task SaveTemplateAsync_Anonymous_ReturnsUnauthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).SaveTemplateAsync(new CertificateTemplateDTO { SacramentType = 1, TemplateId = 1 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(_repository.ReceivedInput);
        }

        [Fact]
        public async Task SaveTemplateAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().SaveTemplateAsync(new CertificateTemplateDTO { SacramentType = 1, TemplateId = 1 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SaveTemplateAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveTemplateAsync(null!));
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-2, ErrorCodes.Conflict, ParishMessages.CertificateTemplateNameExists)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateTemplateAsync_Outcome_AnswersItsStatusAndMessage(int outcome, int statusCode, string message)
        {
            _repository.SaveOutcome = outcome;

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism" });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateTemplateAsync_SignedIn_PassesTheInputUnchanged()
        {
            var input = new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism", Description = "Renamed." };

            await Service().UpdateTemplateAsync(input);

            Assert.Same(input, _repository.ReceivedUpdate);
        }

        [Fact]
        public async Task UpdateTemplateAsync_Anonymous_ReturnsUnauthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(_repository.ReceivedUpdate);
        }

        [Fact]
        public async Task UpdateTemplateAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateTemplateAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateTemplateAsync(null!));
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        [InlineData(-2, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        [InlineData(9, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteTemplateAsync_Outcome_AnswersItsStatusAndMessage(int outcome, int statusCode, string message)
        {
            _repository.SaveOutcome = outcome;

            var result = await Service().DeleteTemplateAsync(100001);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(100001, _repository.ReceivedDeleteId);
        }

        [Fact]
        public async Task DeleteTemplateAsync_Anonymous_ReturnsUnauthorizedWithoutDeleting()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteTemplateAsync(100001);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(_repository.ReceivedDeleteId);
        }

        [Fact]
        public async Task DeleteTemplateAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().DeleteTemplateAsync(100001);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }

    /// <summary>
    /// A certificate template repository that answers set values, counts the calls and records the inputs; Fail makes every call throw.
    /// </summary>
    internal sealed class FakeCertificateTemplateRepository: ICertificateTemplateRepository
    {
        /// <summary>Gets or sets the list GetTemplatesAsync answers.</summary>
        public List<CertificateTemplateResult> Templates { get; set; } = [];

        /// <summary>Gets or sets the Result every change answers (save, create, rename, delete).</summary>
        public int SaveOutcome { get; set; } = (int)CertificateTemplateSaveStatus.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Fail { get; set; }

        /// <summary>Gets the number of calls made.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the input of the last save.</summary>
        public CertificateTemplateDTO? ReceivedInput { get; private set; }

        /// <summary>Gets the input of the last create.</summary>
        public CertificateTemplateCreateDTO? ReceivedCreate { get; private set; }

        /// <summary>Gets the input of the last rename.</summary>
        public CertificateTemplateUpdateDTO? ReceivedUpdate { get; private set; }

        /// <summary>Gets the identifier of the last delete.</summary>
        public int? ReceivedDeleteId { get; private set; }

        /// <summary>Answers Templates, or throws when Fail is set.</summary>
        /// <returns>The templates.</returns>
        public Task<List<CertificateTemplateResult>> GetTemplatesAsync()
        {
            Calls++;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Templates);
        }

        /// <summary>Records the input and answers SaveOutcome with the identifier 100001 and the code "Custom100001" when it is Done, or throws when Fail is set.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<CertificateTemplateCreateResult> CreateTemplateAsync(CertificateTemplateCreateDTO input)
        {
            Calls++;
            ReceivedCreate = input;
            bool done = SaveOutcome == (int)CertificateTemplateSaveStatus.Done;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new CertificateTemplateCreateResult { Result = SaveOutcome, Id = done ? 100001 : null, Code = done ? "Custom100001" : null });
        }

        /// <summary>Records the input and answers SaveOutcome, or throws when Fail is set.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<CertificateTemplateSaveResult> SaveTemplateAsync(CertificateTemplateDTO input)
        {
            Calls++;
            ReceivedInput = input;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new CertificateTemplateSaveResult { Result = SaveOutcome });
        }

        /// <summary>Records the input and answers SaveOutcome, or throws when Fail is set.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<CertificateTemplateSaveResult> UpdateTemplateAsync(CertificateTemplateUpdateDTO input)
        {
            Calls++;
            ReceivedUpdate = input;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new CertificateTemplateSaveResult { Result = SaveOutcome });
        }

        /// <summary>Records the identifier and answers SaveOutcome, or throws when Fail is set.</summary>
        /// <param name="id">The template.</param>
        /// <returns>The outcome.</returns>
        public Task<CertificateTemplateSaveResult> DeleteTemplateAsync(int id)
        {
            Calls++;
            ReceivedDeleteId = id;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new CertificateTemplateSaveResult { Result = SaveOutcome });
        }
    }
}
