namespace CatholicConnect.ParishAcutis.Application.Tests.Services.CongregationRequest
{
    /// <summary>
    /// Tests of the bare identifier guard of <see cref="CongregationRequestService"/>: an identifier below 1 answers BadRequest with "Invalid request." before the repository is touched
    /// (the repository fake throws, so a call that reached it would answer InternalServerError).
    /// </summary>
    public class CongregationRequestServiceBareIdTests
    {
        private readonly FakeCongregationRequestRepository _repository = new();

        private CongregationRequestService Service()
        {
            return new CongregationRequestService(_repository, TestUsers.SignedIn(), NullLogger<CongregationRequestService>.Instance);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetRequestByIdAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().GetRequestByIdAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }
    }
}
