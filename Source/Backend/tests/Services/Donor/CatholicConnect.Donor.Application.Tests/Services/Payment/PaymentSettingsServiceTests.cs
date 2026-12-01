namespace CatholicConnect.Donor.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests of PaymentSettingsService: the read (never the key), the save (a new key checked with MattMoney, an empty key kept, the token's
    /// organisation, the MattMoney id of another organisation, a missing passphrase) and failures.
    /// </summary>
    public class PaymentSettingsServiceTests
    {
        private readonly FakePaymentProviderRepository _providers = new();

        private readonly FakePaymentGateway _gateway = new();

        /// <summary>Builds the service for an Admin of organisation 1040.</summary>
        /// <param name="passphrase">The OrgKey passphrase.</param>
        /// <returns>The service.</returns>
        private PaymentSettingsService Service(string? passphrase = null)
        {
            return new PaymentSettingsService(_providers, _gateway, Options.Create(new MattMoneySetting { OrgKeyEncryptionKey = passphrase ?? new string('k', 40) }), new UserContextData { UserId = 1396, OrganizationId = 1040, RoleId = 2 }, NullLogger<PaymentSettingsService>.Instance);
        }

        /// <summary>The read answers the settings; an unknown organisation is 404.</summary>
        [Fact]
        public async Task GetSettingsAsync_FoundOrNotFound()
        {
            var found = await Service().GetSettingsAsync();
            _providers.Settings = null;
            var missing = await Service().GetSettingsAsync();

            Assert.True(Assert.IsType<PaymentSettingsResult>(found.ResultData).HasOrgKey);
            Assert.DoesNotContain(typeof(PaymentSettingsResult).GetProperties(), property => property.Name == "OrgKey");
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
        }

        /// <summary>A new key is checked with MattMoney and saved trimmed for the token's organisation.</summary>
        [Fact]
        public async Task SaveSettingsAsync_NewKey_CheckedAndSaved()
        {
            var result = await Service().SaveSettingsAsync(new PaymentSettingsDTO { ProviderOrganizationId = 10283, OrgKey = " KEY ", IsCardEnabled = true, IsAchEnabled = true });

            Assert.Equal((ErrorCodes.Created, ErrorMessages.SavedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Contains(nameof(IPaymentGateway.CheckOrganizationKeyAsync), _gateway.Methods);
            var saved = Assert.Single(_providers.Saves);
            Assert.Equal((1040, 10283, "KEY", 40), (saved.OrganizationId, saved.ProviderOrganizationId, saved.OrgKey, saved.EncryptionKey.Length));
        }

        /// <summary>An empty key keeps the stored one without asking MattMoney.</summary>
        [Fact]
        public async Task SaveSettingsAsync_EmptyKey_KeepsTheStoredOne()
        {
            var result = await Service().SaveSettingsAsync(new PaymentSettingsDTO { ProviderOrganizationId = 10283, OrgKey = " ", IsAchEnabled = true });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Null(Assert.Single(_providers.Saves).OrgKey);
            Assert.Empty(_gateway.Methods);
        }

        /// <summary>A key MattMoney refuses: 422, nothing saved.</summary>
        [Fact]
        public async Task SaveSettingsAsync_KeyRefused()
        {
            _gateway.KeyAccepted = false;

            var result = await Service().SaveSettingsAsync(new PaymentSettingsDTO { ProviderOrganizationId = 10283, OrgKey = "BAD" });

            Assert.Equal((ErrorCodes.UnprocessableEntity, DonorMessages.OrgKeyNotAccepted), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_providers.Saves);
        }

        /// <summary>The MattMoney id of another organisation is 409; an unknown organisation 404.</summary>
        [Theory]
        [InlineData((int)GivingOutcome.InvalidState, ErrorCodes.Conflict, DonorMessages.OrganizationPaymentIdTaken)]
        [InlineData((int)GivingOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task SaveSettingsAsync_Outcomes(int outcome, int statusCode, string message)
        {
            _providers.Outcome = outcome;

            var result = await Service().SaveSettingsAsync(new PaymentSettingsDTO { ProviderOrganizationId = 10283 });

            Assert.Equal((statusCode, message), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>A passphrase shorter than 32 characters is a configuration fault: 500, nothing saved.</summary>
        [Fact]
        public async Task SaveSettingsAsync_ShortPassphrase_IsAConfigurationFault()
        {
            var result = await Service("short").SaveSettingsAsync(new PaymentSettingsDTO { ProviderOrganizationId = 10283, OrgKey = "KEY" });

            Assert.Equal((ErrorCodes.InternalServerError, DonorMessages.MattMoneySettingsInvalid), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_providers.Saves);
        }

        /// <summary>A failure is 500.</summary>
        [Fact]
        public async Task Failures_AreInternalServerError()
        {
            _providers.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetSettingsAsync()).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().SaveSettingsAsync(new PaymentSettingsDTO { ProviderOrganizationId = 1 })).StatusCode);
        }
    }
}
