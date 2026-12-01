namespace CatholicConnect.Parish.Application.Tests.Services.CertificateTemplate
{
    /// <summary>
    /// Tests for <see cref="CertificateTemplateService"/>: the list and the selected codes for a signed-in user, the unauthenticated refusal, every save
    /// outcome with its exact status code and message, the input passed to the repository and the exception path.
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
        public async Task GetSelectedTemplatesAsync_SignedIn_ReturnsSuccessWithTheCodes()
        {
            _repository.Selected = [new SelectedCertificateTemplateResult { SacramentType = 1, Code = "Standard" }];

            var result = await Service().GetSelectedTemplatesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Selected, result.ResultData);
        }

        [Fact]
        public async Task GetSelectedTemplatesAsync_Anonymous_ReturnsUnauthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetSelectedTemplatesAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetSelectedTemplatesAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().GetSelectedTemplatesAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.UnprocessableEntity, ParishMessages.CertificateTemplateInvalid)]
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
    }

    /// <summary>
    /// A certificate template repository that answers set values, counts the calls and records the saved input; Fail makes every call throw.
    /// </summary>
    internal sealed class FakeCertificateTemplateRepository: ICertificateTemplateRepository
    {
        /// <summary>Gets or sets the list GetTemplatesAsync answers.</summary>
        public List<CertificateTemplateResult> Templates { get; set; } = [];

        /// <summary>Gets or sets the list GetSelectedTemplatesAsync answers.</summary>
        public List<SelectedCertificateTemplateResult> Selected { get; set; } = [];

        /// <summary>Gets or sets the Result SaveTemplateAsync answers.</summary>
        public int SaveOutcome { get; set; } = (int)CertificateTemplateSaveStatus.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Fail { get; set; }

        /// <summary>Gets the number of calls made.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the input of the last save.</summary>
        public CertificateTemplateDTO? ReceivedInput { get; private set; }

        /// <summary>Answers Templates, or throws when Fail is set.</summary>
        /// <returns>The templates.</returns>
        public Task<List<CertificateTemplateResult>> GetTemplatesAsync()
        {
            Calls++;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Templates);
        }

        /// <summary>Answers Selected, or throws when Fail is set.</summary>
        /// <returns>The selected codes.</returns>
        public Task<List<SelectedCertificateTemplateResult>> GetSelectedTemplatesAsync()
        {
            Calls++;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Selected);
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
    }
}
