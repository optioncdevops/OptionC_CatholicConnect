namespace CatholicConnect.Institution.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Tests for <see cref="CfrLaunchService"/> (Institutions phase IN2, IN19): a refused code, an unknown e-mail, the institution of the launch (opened, or refused when it is not
    /// the account's), no institution named (one goes in, several answer the choice), the CFR App Switcher values, and CFR not configured.
    /// </summary>
    public class CfrLaunchServiceTests
    {
        private readonly FakeAuthenticationRepository _repository = new();
        private readonly FakeMenuRepository _menu = new();
        private readonly FakeTokenGenerator _tokens = new();
        private readonly FakeCfrLaunchClient _client = new();

        private CfrLaunchService Service()
        {
            var authentication = new AuthenticationService(_repository, _menu, _tokens, new FakeSmtpMailService(), new StaticOptionsMonitor<InstitutionPortalSetting>(new InstitutionPortalSetting()), new UserContextData(), NullLogger<AuthenticationService>.Instance);
            return new CfrLaunchService(_repository, authentication, _client, NullLogger<CfrLaunchService>.Instance);
        }

        private void Account(params int[] institutionIds)
        {
            _repository.LaunchUserId = 52;
            _repository.Account = TestData.Account();
            foreach (int id in institutionIds)
            {
                _repository.Institutions.Add(TestData.Option(id));
                _repository.Members[id] = TestData.Member(id, 1);
            }
        }

        [Fact]
        public async Task Launch_CodeRefused_AnswersUnAuthorized()
        {
            _client.Exchange = null;

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(InstitutionMessages.LaunchFailed, result.StatusMessage);
        }

        [Fact]
        public async Task Launch_NoAccountForTheEmail_AnswersNotFound()
        {
            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc", EntityId = 14 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(InstitutionMessages.LaunchAccountNotFound, result.StatusMessage);
        }

        [Fact]
        public async Task Launch_InstitutionOfTheAccount_SignsInWithTheCfrValues()
        {
            Account(14, 15);

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc", EntityId = 15 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(InstitutionMessages.SignedInSuccessfully, result.StatusMessage);
            var launch = Assert.IsType<LaunchSignInResult>(result.ResultData);
            Assert.Equal("token-52-15-1", launch.Token);
            Assert.False(launch.RequiresInstitutionChoice);
            Assert.Equal("admin@example.org", launch.CfrEmail);
            Assert.Equal("cfr-token", launch.CfrLaunchToken);
            Assert.Equal(_client.Exchange!.CfrUserId, launch.CfrUserId);
        }

        [Fact]
        public async Task Launch_AnotherInstitution_IsRefused()
        {
            Account(14);

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc", EntityId = 99 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(InstitutionMessages.InstitutionAccessDenied, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task Launch_NoInstitutionNamed_SeveralAnswerTheChoice()
        {
            Account(14, 15);

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            var launch = Assert.IsType<LaunchSignInResult>(result.ResultData);
            Assert.True(launch.RequiresInstitutionChoice);
            Assert.Equal(2, launch.Institutions.Count);
        }

        [Fact]
        public async Task Launch_CfrNotConfigured_AnswersInternalServerError()
        {
            _client.Throws = true;

            var result = await Service().AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
