namespace CatholicConnect.ParishAcutis.Application.Tests.Services.CongregationProvince
{
    /// <summary>
    /// Tests of the bare identifier guard of <see cref="CongregationProvinceService"/>: an identifier below 1 answers BadRequest with "Invalid request." before the repository is touched
    /// (the repository fake throws, so a call that reached it would answer InternalServerError).
    /// </summary>
    public class CongregationProvinceServiceBareIdTests
    {
        private readonly FakeCongregationProvinceRepository _repository = new();

        private CongregationProvinceService Service()
        {
            return new CongregationProvinceService(_repository, TestUsers.SignedIn(), NullLogger<CongregationProvinceService>.Instance);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetProvinceByIdAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().GetProvinceByIdAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task DeleteProvinceAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().DeleteProvinceAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }
    }
}
