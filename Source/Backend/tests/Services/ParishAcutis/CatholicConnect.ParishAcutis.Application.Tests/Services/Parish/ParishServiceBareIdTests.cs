namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Parish
{
    /// <summary>
    /// Tests of the bare identifier guard of <see cref="ParishService"/>: an identifier below 1 answers BadRequest with "Invalid request." before the repository is touched
    /// (the repository fake throws, so a call that reached it would answer InternalServerError).
    /// </summary>
    public class ParishServiceBareIdTests
    {
        private readonly FakeParishRepository _repository = new();

        private ParishService Service()
        {
            return new ParishService(_repository, new FakeFileHandlerService(), TestUsers.SignedIn(), new FakeLegacySyncService(), new FakeCfrSyncQueueService(), NullLogger<ParishService>.Instance);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetParishByIdAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().GetParishByIdAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetParishLogoAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().GetParishLogoAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task DeleteParishAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().DeleteParishAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetParishOptionsAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().GetParishOptionsAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }
    }
}
