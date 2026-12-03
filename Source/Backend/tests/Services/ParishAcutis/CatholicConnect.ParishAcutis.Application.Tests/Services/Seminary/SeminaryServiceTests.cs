namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Seminary
{
    /// <summary>
    /// Tests for <see cref="SeminaryService"/>: every outcome of the list, read, options, add, update, status and transfer operations with its exact status code and message,
    /// the refusal of a request without a user and the exception path.
    /// </summary>
    public class SeminaryServiceTests
    {
        /// <summary>The fake repository the service calls.</summary>
        private readonly FakeSeminaryRepository _repository = new();

        /// <summary>Builds the service over the fake repository.</summary>
        /// <param name="user">The signed-in user, or null for the default signed-in test user.</param>
        /// <returns>The service.</returns>
        private SeminaryService Service(UserContextData? user = null)
        {
            return new SeminaryService(_repository, user ?? TestUsers.SignedIn(), NullLogger<SeminaryService>.Instance);
        }

        /// <summary>The list answers Success with the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSeminaryListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<AcutisSeminaryListResult> { Items = [new AcutisSeminaryListResult { Id = 3 }], TotalCount = 1 };
            var query = new AcutisSeminaryQueryDTO { OwnerType = 1 };

            var result = await Service().GetSeminaryListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.Received);
        }

        /// <summary>The list without a user answers UnAuthorized and reads nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSeminaryListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetSeminaryListAsync(new AcutisSeminaryQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>The list answers InternalServerError when the repository throws.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSeminaryListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSeminaryListAsync(new AcutisSeminaryQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>A found seminary answers Success.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSeminaryByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Seminary = new AcutisSeminaryResult { Id = 3, CreatedOn = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), StageIds = [1, 2], Transfers = [new AcutisSeminaryTransferResult { Id = 1 }] };

            var result = await Service().GetSeminaryByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Seminary, result.ResultData);
            Assert.Equal(3, _repository.Received);
            Assert.Equal(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), Assert.IsType<AcutisSeminaryResult>(result.ResultData).CreatedOn);
        }

        /// <summary>An unknown seminary answers NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSeminaryByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetSeminaryByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>An identifier that is not positive answers BadRequest and reads nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSeminaryByIdAsync_IdNotPositive_ReturnsBadRequest()
        {
            var result = await Service().GetSeminaryByIdAsync(0);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>The read answers UnAuthorized without a user and InternalServerError when the repository throws.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSeminaryByIdAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetSeminaryByIdAsync(3)).StatusCode);
            _repository.Throws = true;
            var result = await Service().GetSeminaryByIdAsync(3);
            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>The options answer Success with the lists.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSeminaryOptionsAsync_Lists_ReturnsSuccessWithTheLists()
        {
            _repository.Options = new AcutisSeminaryOptionsResult { Dioceses = [new AcutisSeminaryOptionResult { Id = 1 }], Provinces = [new AcutisSeminaryProvinceOptionResult { Id = 2, CongregationId = 3 }], Countries = [new AcutisSeminaryCountryOptionResult { Id = 4, Name = "United States", Code = "US" }] };

            var result = await Service().GetSeminaryOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal("US", Assert.Single(_repository.Options.Countries).Code);
        }

        /// <summary>The options answer UnAuthorized without a user and InternalServerError when the repository throws.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSeminaryOptionsAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetSeminaryOptionsAsync()).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetSeminaryOptionsAsync()).StatusCode);
        }

        /// <summary>A new id answers Created with "Saved Successfully." and the id.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddSeminaryAsync_NewId_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = 42;
            var input = new AcutisSeminaryDTO { Name = "St Joseph" };

            var result = await Service().AddSeminaryAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(42, result.ResultData);
            Assert.Same(input, _repository.Received);
        }

        /// <summary>Each refusal of the add procedure gives its status and message, without data.</summary>
        /// <param name="outcome">The procedure result.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(AcutisSeminaryLimits.ResultNameExists, ErrorCodes.Conflict, ParishAcutisMessages.SeminaryNameExists)]
        [InlineData(AcutisSeminaryLimits.ResultAdminEmailExists, ErrorCodes.Conflict, ParishAcutisMessages.SeminaryAdminEmailExists)]
        [InlineData(AcutisSeminaryLimits.ResultStagesInvalid, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.SeminaryStagesInvalid)]
        [InlineData(AcutisSeminaryLimits.ResultOwnerInvalid, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.SeminaryOwnerInvalid)]
        [InlineData(0, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(AcutisSeminaryLimits.ResultNotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddSeminaryAsync_Refused_ReturnsTheMappedOutcome(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddSeminaryAsync(new AcutisSeminaryDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>The add answers UnAuthorized without a user (nothing written) and InternalServerError when the repository throws.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddSeminaryAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            var refused = await Service(TestUsers.Anonymous()).AddSeminaryAsync(new AcutisSeminaryDTO());
            Assert.Equal(ErrorCodes.UnAuthorized, refused.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, refused.StatusMessage);
            Assert.Equal(0, _repository.Calls);

            _repository.Throws = true;
            var failed = await Service().AddSeminaryAsync(new AcutisSeminaryDTO());
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, failed.StatusMessage);
        }

        /// <summary>Each outcome of the update procedure gives its status and message.</summary>
        /// <param name="outcome">The procedure result.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(AcutisSeminaryLimits.ResultDone, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(AcutisSeminaryLimits.ResultNameExists, ErrorCodes.Conflict, ParishAcutisMessages.SeminaryNameExists)]
        [InlineData(AcutisSeminaryLimits.ResultStagesInvalid, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.SeminaryStagesInvalid)]
        [InlineData(AcutisSeminaryLimits.ResultNotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(AcutisSeminaryLimits.ResultReligiousOwner, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.SeminaryReligiousOwner)]
        [InlineData(0, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateSeminaryAsync_Outcome_ReturnsTheMappedAnswer(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;
            var input = new AcutisSeminaryUpdateDTO { Id = 4 };

            var result = await Service().UpdateSeminaryAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.Received);
        }

        /// <summary>The update answers UnAuthorized without a user and InternalServerError when the repository throws.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateSeminaryAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UpdateSeminaryAsync(new AcutisSeminaryUpdateDTO())).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            var failed = await Service().UpdateSeminaryAsync(new AcutisSeminaryUpdateDTO { Id = 4 });
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, failed.StatusMessage);
        }

        /// <summary>Each outcome of the status procedure gives its status and message.</summary>
        /// <param name="outcome">The procedure result.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(AcutisSeminaryLimits.ResultDone, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(AcutisSeminaryLimits.ResultNotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(0, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SetSeminaryStatusAsync_Outcome_ReturnsTheMappedAnswer(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;
            var input = new AcutisSeminaryStatusDTO { Id = 4, IsActive = true };

            var result = await Service().SetSeminaryStatusAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.Received);
        }

        /// <summary>The status change answers UnAuthorized without a user and InternalServerError when the repository throws.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SetSeminaryStatusAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).SetSeminaryStatusAsync(new AcutisSeminaryStatusDTO())).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            var failed = await Service().SetSeminaryStatusAsync(new AcutisSeminaryStatusDTO { Id = 4 });
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, failed.StatusMessage);
        }

        /// <summary>Each outcome of the transfer procedure gives its status and message.</summary>
        /// <param name="outcome">The procedure result.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(AcutisSeminaryLimits.ResultDone, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(AcutisSeminaryLimits.ResultNotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(AcutisSeminaryLimits.ResultSameOwner, ErrorCodes.Conflict, ParishAcutisMessages.SeminarySameOwner)]
        [InlineData(AcutisSeminaryLimits.ResultOwnerInvalid, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.SeminaryOwnerInvalid)]
        [InlineData(AcutisSeminaryLimits.ResultReligiousOwner, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.SeminaryReligiousOwner)]
        [InlineData(0, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task TransferSeminaryOwnershipAsync_Outcome_ReturnsTheMappedAnswer(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;
            var input = new AcutisSeminaryTransferDTO { Id = 4, OwnerType = 1, OwnerDioceseId = 9, Reason = "Handover" };

            var result = await Service().TransferSeminaryOwnershipAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.Received);
        }

        /// <summary>The transfer answers UnAuthorized without a user and InternalServerError when the repository throws.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task TransferSeminaryOwnershipAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).TransferSeminaryOwnershipAsync(new AcutisSeminaryTransferDTO())).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            var failed = await Service().TransferSeminaryOwnershipAsync(new AcutisSeminaryTransferDTO { Id = 4 });
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, failed.StatusMessage);
        }
    }
}
