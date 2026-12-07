namespace CatholicConnect.AIAssistant.Application.Tests.Services.StaffAccess
{
    /// <summary>
    /// Tests for <see cref="StaffAccessService"/>: the right of an Acutis staff user turned into a status code, for reading and for changing, with the refusal cases.
    /// </summary>
    public class StaffAccessServiceTests
    {
        private readonly FakeStaffAccessRepository _repository = new();

        private StaffAccessService Service(UserContextData? user = null)
        {
            return new StaffAccessService(_repository, user ?? TestUsers.SignedIn(), NullLogger<StaffAccessService>.Instance);
        }

        /// <summary>
        /// Read/Write allows both a read and a change, and the feature id is passed to the repository.
        /// </summary>
        /// <param name="requiresWrite">Whether the action changes data.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CheckStaffAccessAsync_ReadWrite_Allows(bool requiresWrite)
        {
            _repository.Right = (int)AccessRight.ReadWrite;

            var result = await Service().CheckStaffAccessAsync(AIAssistantFeature.Customers, requiresWrite);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal((int)AIAssistantFeature.Customers, _repository.LastFeatureId);
        }

        /// <summary>
        /// Read only allows a read and refuses a change.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CheckStaffAccessAsync_ReadOnly_AllowsReadAndRefusesWrite()
        {
            _repository.Right = (int)AccessRight.ReadOnly;

            var read = await Service().CheckStaffAccessAsync(AIAssistantFeature.Customers, false);
            var write = await Service().CheckStaffAccessAsync(AIAssistantFeature.Customers, true);

            Assert.Equal(ErrorCodes.Success, read.StatusCode);
            Assert.Equal(ErrorCodes.Forbidden, write.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, write.StatusMessage);
        }

        /// <summary>
        /// No right (also an unknown, inactive or locked account, which the procedure answers with 0) refuses a read and a change.
        /// </summary>
        /// <param name="requiresWrite">Whether the action changes data.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CheckStaffAccessAsync_NoRight_ReturnsForbidden(bool requiresWrite)
        {
            _repository.Right = (int)AccessRight.Deny;

            var result = await Service().CheckStaffAccessAsync(AIAssistantFeature.Keys, requiresWrite);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
        }

        /// <summary>
        /// A request without a user is refused before the right is read.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CheckStaffAccessAsync_NoUser_ReturnsUnAuthorizedWithoutReadingTheRight()
        {
            var result = await Service(TestUsers.Anonymous()).CheckStaffAccessAsync(AIAssistantFeature.Customers, false);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure answers 500, never an allowance.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CheckStaffAccessAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CheckStaffAccessAsync(AIAssistantFeature.Customers, false);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
