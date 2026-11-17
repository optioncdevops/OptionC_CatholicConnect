namespace CatholicConnect.Donor.Application.Tests.Services.Membership
{
    /// <summary>
    /// Tests for <see cref="MembershipService"/>: the organisation view page, the answer to an invitation with the legacy texts, an invitation
    /// that is not the caller's own (NotFound) and the exception paths.
    /// </summary>
    public class MembershipServiceTests
    {
        private readonly FakeMembershipRepository _repository = new();

        private MembershipService Service()
        {
            return new MembershipService(_repository, new UserContextData { UserId = 21, OrganizationId = 1040, RoleId = (int)DonorRole.Donor }, NullLogger<MembershipService>.Instance);
        }

        [Fact]
        public async Task GetListAsync_Page_ReturnsIt()
        {
            var query = new MembershipQueryDTO { Status = MembershipLimits.Invited };

            var result = await Service().GetListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(4, Assert.Single(Assert.IsType<PagedResult<MembershipResult>>(result.ResultData).Items).MembershipId);
            Assert.Same(query, _repository.LastInput);
        }

        [Fact]
        public async Task GetListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetListAsync(new MembershipQueryDTO())).StatusCode);
        }

        [Theory]
        [InlineData(true, DonorMessages.InvitationJoined)]
        [InlineData(false, DonorMessages.InvitationRejected)]
        public async Task RespondAsync_OwnInvitation_ReturnsTheLegacyText(bool accept, string message)
        {
            var result = await Service().RespondAsync(new MembershipRespondDTO { MembershipId = 4, Accept = accept });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task RespondAsync_AnotherDonorsInvitation_ReturnsNotFound()
        {
            _repository.Outcome = (int)GroupOutcome.NotFound;

            var result = await Service().RespondAsync(new MembershipRespondDTO { MembershipId = 99, Accept = true });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task RespondAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().RespondAsync(new MembershipRespondDTO { MembershipId = 4 })).StatusCode);
        }
    }
}
