namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Diocese
{
    /// <summary>
    /// Tests of the bare identifier guard of <see cref="DioceseService"/>: an identifier below 1 answers BadRequest with "Invalid request." before the repository is touched
    /// (the repository fake throws, so a call that reached it would answer InternalServerError).
    /// </summary>
    public class DioceseServiceBareIdTests
    {
        private readonly FakeDioceseRepository _repository = new();

        private DioceseService Service()
        {
            return new DioceseService(_repository, new FakeFileHandlerService(), TestUsers.SignedIn(), new FakeLegacySyncService(), NullLogger<DioceseService>.Instance);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetDioceseByIdAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().GetDioceseByIdAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetDioceseLogoAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().GetDioceseLogoAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task DeleteDioceseAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().DeleteDioceseAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }
    }
}
