namespace CatholicConnect.Donor.Application.Tests.Services.Lookup
{
    /// <summary>
    /// Tests for <see cref="LookupService"/>: each list answers success with the rows, or InternalServerError when the repository throws.
    /// </summary>
    public class LookupServiceTests
    {
        private readonly FakeLookupRepository _repository = new();

        private LookupService Service()
        {
            return new LookupService(_repository, NullLogger<LookupService>.Instance);
        }

        [Fact]
        public async Task GetStatesAsync_Rows_ReturnsThem()
        {
            var result = await Service().GetStatesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Single(Assert.IsType<List<LookupResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetCountriesAsync_Rows_ReturnsThem()
        {
            var result = await Service().GetCountriesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(Assert.IsType<List<LookupResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetRelationTypesAsync_Rows_ReturnsThem()
        {
            var result = await Service().GetRelationTypesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(Assert.IsType<List<LookupResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetStatesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetStatesAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetCountriesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCountriesAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetRelationTypesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRelationTypesAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
