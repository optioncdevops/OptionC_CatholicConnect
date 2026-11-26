namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Lookup
{
    /// <summary>
    /// Tests of the bare identifier guard of <see cref="LookupService"/>: an identifier below 1 answers BadRequest with "Invalid Request." before the repository is touched
    /// (the repository fake throws, so a call that reached it would answer InternalServerError).
    /// </summary>
    public class LookupServiceBareIdTests
    {
        private readonly FakeLookupRepository _repository = new();

        private LookupService Service()
        {
            return new LookupService(_repository, TestUsers.SignedIn(), NullLogger<LookupService>.Instance);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetStateListAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().GetStateListAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }
    }
}
