namespace CatholicConnect.Donor.Application.Tests.Services.Registration
{
    /// <summary>
    /// Tests for <see cref="RegistrationService"/>: the organisation list, the e-mail check and every outcome of the sign-up with its exact
    /// status code and message.
    /// </summary>
    public class RegistrationServiceTests
    {
        private readonly FakeRegistrationRepository _repository = new();

        private RegistrationService Service()
        {
            return new RegistrationService(_repository, NullLogger<RegistrationService>.Instance);
        }

        private static SignUpDTO Form()
        {
            return new SignUpDTO { OrganizationId = 1047, FirstName = "First", LastName = "Last", Email = "user@example.org", Password = "N3w!Password", PhoneNumber = "5551234567" };
        }

        [Fact]
        public async Task GetOrganizationsAsync_Organizations_ReturnsThem()
        {
            _repository.Organizations = [new OrganizationResult { OrganizationId = 1047, OrganizationName = "One" }];

            var result = await Service().GetOrganizationsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Single(Assert.IsType<List<OrganizationResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetOrganizationsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOrganizationsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task CheckEmailAsync_Status_ReturnsIt()
        {
            _repository.Status = new EmailCheckResult { Status = "Existing" };

            var result = await Service().CheckEmailAsync(new CheckEmailDTO { OrganizationId = 1047, Email = "user@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal("Existing", Assert.IsType<EmailCheckResult>(result.ResultData).Status);
        }

        [Fact]
        public async Task CheckEmailAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CheckEmailAsync(new CheckEmailDTO { OrganizationId = 1047, Email = "user@example.org" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(SignUpOutcome.Created, ErrorCodes.Created, DonorMessages.SignedUpSuccessfully)]
        [InlineData(SignUpOutcome.Joined, ErrorCodes.Success, DonorMessages.JoinedSuccessfully)]
        [InlineData(SignUpOutcome.AlreadyMember, ErrorCodes.Conflict, DonorMessages.AlreadyMember)]
        [InlineData(SignUpOutcome.WrongPassword, ErrorCodes.UnprocessableEntity, DonorMessages.ExistingAccountPasswordIncorrect)]
        [InlineData(SignUpOutcome.OrganizationClosed, ErrorCodes.UnprocessableEntity, DonorMessages.OrganizationNotOpen)]
        [InlineData(SignUpOutcome.AccountUnavailable, ErrorCodes.Forbidden, DonorMessages.AccountUnavailable)]
        [InlineData(SignUpOutcome.MembershipRemoved, ErrorCodes.Forbidden, DonorMessages.MembershipRemoved)]
        public async Task SignUpAsync_Outcome_ReturnsItsStatusAndMessage(SignUpOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;
            var form = Form();

            var result = await Service().SignUpAsync(form);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(form, _repository.SignUp);
        }

        [Fact]
        public async Task SignUpAsync_PhoneNumber_ReachesTheRepositoryUnchanged()
        {
            _repository.Outcome = (int)SignUpOutcome.Created;

            var result = await Service().SignUpAsync(Form());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DonorMessages.SignedUpSuccessfully, result.StatusMessage);
            Assert.Equal("5551234567", _repository.SignUp!.PhoneNumber);
        }

        [Fact]
        public async Task SignUpAsync_UnknownOutcome_ReturnsInternalServerError()
        {
            _repository.Outcome = 0;

            var result = await Service().SignUpAsync(Form());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SignUpAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SignUpAsync(Form());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
