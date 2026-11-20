namespace CatholicConnect.Donor.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests of PaymentService: the signature check (through the gateway, 401 "Invalid Signature.") and the mapping of every outcome of a signed
    /// callback (applied, already received, unknown reference, not forward, an unexpected code and an exception).
    /// </summary>
    public class PaymentServiceTests
    {
        private readonly FakePaymentRepository _repository = new();

        private readonly FakePaymentProviderRepository _providers = new();

        /// <summary>Builds the service over the stub gateway with the given secret.</summary>
        /// <param name="secret">The callback secret.</param>
        /// <returns>The service.</returns>
        private PaymentService Service(string secret = "")
        {
            return new PaymentService(_repository, _providers, new StubPaymentGateway(Options.Create(new PaymentGatewaySetting { CallbackSecret = secret })), NullLogger<PaymentService>.Instance);
        }

        /// <summary>A valid signature passes; a wrong one is UnAuthorized "Invalid Signature.".</summary>
        [Fact]
        public void CheckSignature_DecidesThroughTheGateway()
        {
            string secret = new('k', PaymentGatewaySetting.CallbackSecretMinLength);
            string body = /*lang=json,strict*/ "{\"providerReference\":\"STUB-1\",\"paymentStatusId\":5}";
            string signature = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body)));

            var valid = Service(secret).CheckSignature(signature, body);
            var wrong = Service(secret).CheckSignature(signature, body + " ");

            Assert.Equal(ErrorCodes.Success, valid.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, wrong.StatusCode);
            Assert.Equal(DonorMessages.PaymentSignatureInvalid, wrong.StatusMessage);
        }

        /// <summary>Every outcome of the callback maps to its status and message.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData(GivingOutcome.Done, ErrorCodes.Success, DonorMessages.PaymentStatusUpdated)]
        [InlineData(GivingOutcome.Duplicate, ErrorCodes.Success, DonorMessages.PaymentStatusAlreadyReceived)]
        [InlineData(GivingOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(GivingOutcome.InvalidState, ErrorCodes.UnprocessableEntity, DonorMessages.PaymentStatusInvalidState)]
        [InlineData(GivingOutcome.InvalidReference, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task RecordCallbackAsync_Outcome_MapsToStatusAndMessage(GivingOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;
            var input = new PaymentCallbackDTO { ProviderReference = "STUB-1", PaymentStatusId = 6 };

            var result = await Service().RecordCallbackAsync(input);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.LastCallback);
        }

        /// <summary>A failing repository is a 500.</summary>
        [Fact]
        public async Task RecordCallbackAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().RecordCallbackAsync(new PaymentCallbackDTO { ProviderReference = "STUB-1", PaymentStatusId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>Every outcome of a settings push maps to its status and message; the body reaches the repository.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="status">The expected status.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData(GivingOutcome.Done, ErrorCodes.Success, DonorMessages.OrganizationPaymentSettingsUpdated)]
        [InlineData(GivingOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(GivingOutcome.InvalidState, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ApplyOrganizationSettingsAsync_Outcome_MapsToStatusAndMessage(GivingOutcome outcome, int status, string message)
        {
            _providers.Outcome = (int)outcome;
            var input = new PaymentOrganizationSettingsDTO { PartnerOrganizationId = 1040, MMOrganizationId = 77, IsActive = true, IsCardEnabled = true };

            var result = await Service().ApplyOrganizationSettingsAsync(input);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, Assert.Single(_providers.Settings));
        }

        /// <summary>A failing repository on a settings push is a 500.</summary>
        [Fact]
        public async Task ApplyOrganizationSettingsAsync_Throws_ReturnsInternalServerError()
        {
            _providers.Throws = true;

            var result = await Service().ApplyOrganizationSettingsAsync(new PaymentOrganizationSettingsDTO { PartnerOrganizationId = 1040, MMOrganizationId = 77 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
