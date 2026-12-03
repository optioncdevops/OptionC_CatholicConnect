namespace CatholicConnect.ParishAcutis.Application.Tests.Services.LoginTransfer
{
    /// <summary>
    /// Tests of the bare identifier guard of <see cref="LoginTransferService"/>: an identifier below 1 answers BadRequest with "Invalid request." before the repository is touched
    /// (the repository fake throws, so a call that reached it would answer InternalServerError).
    /// </summary>
    public class LoginTransferServiceBareIdTests
    {
        private readonly FakeLoginTransferRepository _repository = new();

        private LoginTransferService Service()
        {
            return new LoginTransferService(_repository, Options.Create(new LoginTransferSetting { DioceseUrl = "https://diocese.example.org/auto-login", ParishUrl = "https://parish.example.org/auto-login" }), TestUsers.SignedIn(), NullLogger<LoginTransferService>.Instance);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task CreateTransferAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().CreateTransferAsync(LoginTransferPortal.Diocese, id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }
    }
}
