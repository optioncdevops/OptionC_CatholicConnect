namespace CatholicConnect.ParishAcutis.Application.Tests.Services.User
{
    /// <summary>
    /// Tests of the bare identifier guard of <see cref="UserService"/>: an identifier below 1 answers BadRequest with "Invalid Request." before the repository is touched
    /// (the repository fake throws, so a call that reached it would answer InternalServerError).
    /// </summary>
    public class UserServiceBareIdTests
    {
        private readonly FakeUserRepository _repository = new();

        private UserService Service()
        {
            return new UserService(_repository, new FakeFileHandlerService(), TestUsers.SignedIn(), NullLogger<UserService>.Instance);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetUserByIdAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().GetUserByIdAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetUserPhotoAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().GetUserPhotoAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task DeleteUserAsync_IdBelowOne_ReturnsBadRequestWithoutReadingTheDatabase(int id)
        {
            _repository.Throws = true;

            var result = await Service().DeleteUserAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
        }
    }
}
