namespace CatholicConnect.ParishAcutis.Application.Tests.Services.CongregationProvince
{
    /// <summary>
    /// Tests for <see cref="CongregationProvinceService"/>: every outcome of the list, read, add, update and delete operations with its exact status code and message,
    /// and the exception path (phase RC0 case T6).
    /// </summary>
    public class CongregationProvinceServiceTests
    {
        private readonly FakeCongregationProvinceRepository _repository = new();

        private CongregationProvinceService Service(UserContextData? user = null)
        {
            return new CongregationProvinceService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationProvinceService>.Instance);
        }

        [Fact]
        public async Task GetProvinceListAsync_Page_ReturnsSuccessWithThePage()
        {
            var query = new CongregationProvinceQueryDTO { CongregationId = 3 };

            var result = await Service().GetProvinceListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.Received);
        }

        [Fact]
        public async Task GetProvinceListAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetProvinceListAsync(new CongregationProvinceQueryDTO())).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetProvinceListAsync(new CongregationProvinceQueryDTO())).StatusCode);
        }

        [Fact]
        public async Task GetProvinceByIdAsync_FoundOrNot_ReturnsSuccessOrNotFound()
        {
            var missing = await Service().GetProvinceByIdAsync(4);
            _repository.Province = new CongregationProvinceResult { Id = 4 };
            var found = await Service().GetProvinceByIdAsync(4);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Province, found.ResultData);
        }

        [Fact]
        public async Task GetProvinceByIdAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetProvinceByIdAsync(4)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetProvinceByIdAsync(4)).StatusCode);
        }

        [Fact]
        public async Task AddProvinceAsync_NewId_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = 21;

            var result = await Service().AddProvinceAsync(new CongregationProvinceDTO { CongregationId = 3, Name = "East" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(21, result.ResultData);
        }

        [Theory]
        [InlineData((int)CongregationProvinceSaveStatus.CongregationNotFound, ErrorCodes.NotFound, ParishAcutisMessages.CongregationNotFound)]
        [InlineData((int)CongregationProvinceSaveStatus.NameExists, ErrorCodes.Conflict, ParishAcutisMessages.ProvinceNameExists)]
        [InlineData((int)CongregationProvinceSaveStatus.InvalidCountry, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid)]
        [InlineData((int)CongregationProvinceSaveStatus.InvalidState, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry)]
        [InlineData((int)CongregationProvinceSaveStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddProvinceAsync_Refused_ReturnsTheMatchingCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddProvinceAsync(new CongregationProvinceDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddProvinceAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).AddProvinceAsync(new CongregationProvinceDTO())).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().AddProvinceAsync(new CongregationProvinceDTO())).StatusCode);
        }

        [Theory]
        [InlineData((int)CongregationProvinceSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData((int)CongregationProvinceSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)CongregationProvinceSaveStatus.NameExists, ErrorCodes.Conflict, ParishAcutisMessages.ProvinceNameExists)]
        [InlineData((int)CongregationProvinceSaveStatus.InvalidCountry, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid)]
        [InlineData((int)CongregationProvinceSaveStatus.InvalidState, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry)]
        [InlineData((int)CongregationProvinceSaveStatus.InUse, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateProvinceAsync_Outcome_ReturnsTheMatchingCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateProvinceAsync(new CongregationProvinceUpdateDTO { Id = 4 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateProvinceAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UpdateProvinceAsync(new CongregationProvinceUpdateDTO())).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateProvinceAsync(new CongregationProvinceUpdateDTO())).StatusCode);
        }

        [Theory]
        [InlineData((int)CongregationProvinceSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData((int)CongregationProvinceSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)CongregationProvinceSaveStatus.InUse, ErrorCodes.Conflict, ParishAcutisMessages.ProvinceInUse)]
        [InlineData((int)CongregationProvinceSaveStatus.NameExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteProvinceAsync_Outcome_ReturnsTheMatchingCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().DeleteProvinceAsync(4);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(4, _repository.Received);
        }

        [Fact]
        public async Task DeleteProvinceAsync_InUse_MessageNamesDiocesesAndPortalUsers()
        {
            _repository.Outcome = (int)CongregationProvinceSaveStatus.InUse;

            var result = await Service().DeleteProvinceAsync(4);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("This Province Cannot Be Deleted Because It Still Has Dioceses Or Active Portal Users.", result.StatusMessage);
        }

        [Fact]
        public async Task DeleteProvinceAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteProvinceAsync(4)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteProvinceAsync(4)).StatusCode);
        }

        [Fact]
        public async Task Methods_NullInput_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetProvinceListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddProvinceAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateProvinceAsync(null!));
        }
    }
}
