namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionService"/>: every outcome of the read-only list, details, options and summary with its exact status code and message, the
    /// refusal without a user (the repository is not called) and the exception path.
    /// </summary>
    public class InstitutionServiceTests
    {
        private readonly FakeInstitutionRepository _repository = new();

        private InstitutionService Service(UserContextData? user = null)
        {
            return new InstitutionService(_repository, user ?? TestUsers.SignedIn(), NullLogger<InstitutionService>.Instance);
        }

        [Fact]
        public async Task GetInstitutionListAsync_Page_ReturnsSuccessWithThePage()
        {
            var query = new InstitutionQueryDTO { DioceseId = 4, SponsorKind = 3 };
            _repository.Page = new PagedResult<InstitutionListResult> { Items = [new InstitutionListResult { Id = 1, HeadName = "Mary Smith", HeadJobRoleName = "Principal", StaffCount = 12 }], TotalCount = 1 };

            var result = await Service().GetInstitutionListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.Received);
        }

        [Fact]
        public async Task GetInstitutionListAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetInstitutionListAsync(new InstitutionQueryDTO());
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, anonymous.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            var failed = await Service().GetInstitutionListAsync(new InstitutionQueryDTO());
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, failed.StatusMessage);
        }

        [Fact]
        public async Task GetInstitutionByIdAsync_FoundOrNot_ReturnsSuccessOrNotFound()
        {
            var missing = await Service().GetInstitutionByIdAsync(9);
            _repository.Detail = new InstitutionViewResult { Institution = new InstitutionDetailResult { Id = 9 }, SupportingParishes = [new InstitutionSupportingParishResult { ParishId = 3 }] };
            var found = await Service().GetInstitutionByIdAsync(9);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(_repository.Detail, found.ResultData);
            Assert.Equal(9, _repository.Received);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public async Task GetInstitutionByIdAsync_IdNotPositive_ReturnsBadRequestWithoutARead(int id)
        {
            var result = await Service().GetInstitutionByIdAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetInstitutionByIdAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetInstitutionByIdAsync(9)).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetInstitutionByIdAsync(9)).StatusCode);
        }

        [Fact]
        public async Task GetInstitutionOptionsAsync_ReturnsSuccessWithTheChoices()
        {
            _repository.Options = new InstitutionOptionsResult { Dioceses = [new InstitutionOptionResult { Id = 1, Name = "Diocese A" }], OwnerKinds = [new InstitutionOptionResult { Id = 4, Name = "Independent Catholic" }] };

            var result = await Service().GetInstitutionOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetInstitutionOptionsAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetInstitutionOptionsAsync()).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetInstitutionOptionsAsync()).StatusCode);
        }

        [Fact]
        public async Task GetInstitutionSummaryAsync_ReturnsSuccessWithTheFigures()
        {
            _repository.Summary = new InstitutionSummaryResult { TotalCount = 10, ActiveCount = 8, ClosedCount = 2, DioceseCount = 3, TopDioceses = [new InstitutionDioceseCountResult { DioceseId = 1, InstitutionCount = 6 }] };

            var result = await Service().GetInstitutionSummaryAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Summary, result.ResultData);
        }

        [Fact]
        public async Task GetInstitutionSummaryAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetInstitutionSummaryAsync()).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetInstitutionSummaryAsync()).StatusCode);
        }
    }
}
