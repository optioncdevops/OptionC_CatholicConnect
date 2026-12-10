namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Organization
{
    /// <summary>
    /// Tests for <see cref="OrganizationPaymentService"/>: every outcome of the read and the save with its exact status code and message, the configuration guard, the
    /// MattMoney check of a new key only, the trimmed keys and the passphrase passed on, nothing touched without a user, and the exception paths.
    /// </summary>
    public class OrganizationPaymentServiceTests
    {
        private const string Passphrase = "passphrase-of-at-least-32-characters-0001";
        private readonly FakeOrganizationPaymentRepository _repository = new();
        private readonly FakeMattMoneyKeyClient _mattMoney = new();

        private OrganizationPaymentService Service(UserContextData? user = null, MattMoneySetting? setting = null)
        {
            return new OrganizationPaymentService(_repository, _mattMoney, Options.Create(setting ?? new MattMoneySetting { BaseUrl = "https://mm.test", OrgKeyEncryptionKey = Passphrase }), user ?? TestUsers.SignedIn(), NullLogger<OrganizationPaymentService>.Instance);
        }

        private static OrganizationPaymentDTO Input(string? orgKey = " ORG-KEY ", string? appKey = " APP-KEY ")
        {
            return new OrganizationPaymentDTO { OrganizationId = 1040, ProviderOrganizationId = 10284, OrgKey = orgKey, AppKey = appKey, IsCardEnabled = true, IsAchEnabled = false };
        }

        [Fact]
        public async Task GetOrganizationPaymentAsync_Found_ReturnsSuccessWithTheSettings()
        {
            var result = await Service().GetOrganizationPaymentAsync(1040);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Settings, result.ResultData);
            Assert.Equal([1040], _repository.Reads);
        }

        [Fact]
        public async Task GetOrganizationPaymentAsync_UnknownOrganization_ReturnsNotFound()
        {
            _repository.Settings = null;

            var result = await Service().GetOrganizationPaymentAsync(9);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetOrganizationPaymentAsync_IdNotPositive_ReturnsBadRequestWithoutReading()
        {
            var result = await Service().GetOrganizationPaymentAsync(0);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOrganizationPaymentAsync_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetOrganizationPaymentAsync(1040);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOrganizationPaymentAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOrganizationPaymentAsync(1040);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SaveOrganizationPaymentAsync_NewKeyAccepted_ChecksTheTrimmedKeyAndSavesWithThePassphrase()
        {
            var result = await Service().SaveOrganizationPaymentAsync(Input());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.True(Assert.IsType<OrganizationPaymentSaveResult>(result.ResultData).CanPay);
            Assert.Equal(["ORG-KEY"], _mattMoney.Checked);
            var saved = Assert.Single(_repository.Saves);
            Assert.Equal(("ORG-KEY", "APP-KEY", Passphrase, 1040, 10284, true, false), (saved.OrgKey, saved.AppKey, saved.EncryptionKey, saved.OrganizationId, saved.ProviderOrganizationId, saved.IsCardEnabled, saved.IsAchEnabled));
        }

        [Fact]
        public async Task SaveOrganizationPaymentAsync_LoopbackHttpHost_IsAccepted()
        {
            var result = await Service(setting: new MattMoneySetting { BaseUrl = "http://localhost:5037/", OrgKeyEncryptionKey = Passphrase }).SaveOrganizationPaymentAsync(Input());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
        }

        [Fact]
        public async Task SaveOrganizationPaymentAsync_EmptyKeys_KeepsTheStoredOnesWithoutAMattMoneyCall()
        {
            var result = await Service().SaveOrganizationPaymentAsync(Input(orgKey: " ", appKey: null));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Empty(_mattMoney.Checked);
            var saved = Assert.Single(_repository.Saves);
            Assert.Null(saved.OrgKey);
            Assert.Null(saved.AppKey);
        }

        [Fact]
        public async Task SaveOrganizationPaymentAsync_KeyRefused_ReturnsUnprocessableEntityWithoutSaving()
        {
            _mattMoney.Accepts = false;

            var result = await Service().SaveOrganizationPaymentAsync(Input());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(OrganizationMessages.OrgKeyNotAccepted, result.StatusMessage);
            Assert.Empty(_repository.Saves);
        }

        [Fact]
        public async Task SaveOrganizationPaymentAsync_MattMoneyUnreachable_Returns503WithoutSaving()
        {
            _mattMoney.Unreachable = true;

            var result = await Service().SaveOrganizationPaymentAsync(Input());

            Assert.Equal(ParishAcutisErrorCodes.ServiceUnavailable, result.StatusCode);
            Assert.Equal(OrganizationMessages.PaymentProviderUnavailable, result.StatusMessage);
            Assert.Empty(_repository.Saves);
        }

        [Theory]
        [InlineData("", Passphrase)]
        [InlineData("https://mm.test", "too-short")]
        [InlineData("http://mm.test", Passphrase)]
        [InlineData("not a url", Passphrase)]
        public async Task SaveOrganizationPaymentAsync_SettingsIncomplete_ReturnsInternalServerErrorWithoutAnyCall(string baseUrl, string passphrase)
        {
            var result = await Service(setting: new MattMoneySetting { BaseUrl = baseUrl, OrgKeyEncryptionKey = passphrase }).SaveOrganizationPaymentAsync(Input());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(OrganizationMessages.PaymentSettingsIncomplete, result.StatusMessage);
            Assert.Empty(_mattMoney.Checked);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>An empty MattMoney:OrgKeyEncryptionKey falls back to the built-in passphrase, so the settings count as configured and Event opens the keys with the same value.</summary>
        [Fact]
        public void MattMoneySetting_EmptyPassphrase_UsesTheBuiltInPassphrase()
        {
            var setting = new MattMoneySetting { BaseUrl = "https://mm.test", OrgKeyEncryptionKey = "" };

            Assert.Equal(CatholicConnect.Unified.EventPortal.MattMoneyKeyDefaults.OrgKeyPassphrase, setting.OrgKeyEncryptionKey);
            Assert.True(setting.IsConfigured);
        }

        /// <summary>A passphrase in the settings overrides the built-in one.</summary>
        [Fact]
        public void MattMoneySetting_PassphraseSet_OverridesTheBuiltInPassphrase()
        {
            var setting = new MattMoneySetting { BaseUrl = "https://mm.test", OrgKeyEncryptionKey = Passphrase };

            Assert.Equal(Passphrase, setting.OrgKeyEncryptionKey);
        }

        [Theory]
        [InlineData(OrganizationPaymentOutcome.ProviderIdTaken, ErrorCodes.Conflict, OrganizationMessages.PaymentIdTaken)]
        [InlineData(OrganizationPaymentOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((OrganizationPaymentOutcome)99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveOrganizationPaymentAsync_RefusedOutcome_MapsToItsStatusAndMessage(OrganizationPaymentOutcome outcome, int code, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().SaveOrganizationPaymentAsync(Input());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveOrganizationPaymentAsync_NoUser_ReturnsUnAuthorizedWithoutAnyCall()
        {
            var result = await Service(TestUsers.Anonymous()).SaveOrganizationPaymentAsync(Input());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_mattMoney.Checked);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveOrganizationPaymentAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveOrganizationPaymentAsync(Input());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SaveOrganizationPaymentAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveOrganizationPaymentAsync(null!));
        }
    }
}
