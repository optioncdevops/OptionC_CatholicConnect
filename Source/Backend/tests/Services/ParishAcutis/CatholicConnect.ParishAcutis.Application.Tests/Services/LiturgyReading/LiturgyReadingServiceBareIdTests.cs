namespace CatholicConnect.ParishAcutis.Application.Tests.Services.LiturgyReading
{
    /// <summary>
    /// Tests of the bare identifier guard of <see cref="LiturgyReadingService"/>: an identifier below 1 answers BadRequest with "Invalid request." before the repository is touched
    /// (the repository fake throws, so a call that reached it would answer InternalServerError).
    /// </summary>
    public class LiturgyReadingServiceBareIdTests
    {
        private readonly FakeLiturgyReadingRepository _repository = new();

        private LiturgyReadingService Service()
        {
            return new LiturgyReadingService(_repository, TestUsers.SignedIn(), NullLogger<LiturgyReadingService>.Instance);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetReadingByIdAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().GetReadingByIdAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task DeleteReadingAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().DeleteReadingAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }
    }
}
