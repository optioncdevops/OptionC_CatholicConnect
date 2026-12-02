namespace CatholicConnect.Parish.Application.Tests.Services.StorePayment
{
    /// <summary>
    /// Tests of StorePaymentWebhookService (the MattMoney webhook of the store): a wrong or missing path key is 404 and touches nothing, a body without a reference is 422, an unknown reference is 503
    /// so MattMoney tries again, a webhook that does not carry the parish's Organization Key is 403, and a known one is mapped (a bank debit Funded, Processing, Rejected; a void, a refund, a return,
    /// a dispute; a declined card ignored) and applied once with the stored amount only for Funded.
    /// </summary>
    public class StorePaymentWebhookServiceTests
    {
        private const string PathKey = "unit-test-webhook-path-key-0123456789-abcdef";
        private const string Passphrase = "unit-test-key-passphrase-0123456789-abcdef";

        private readonly FakeStorePaymentRepository _repository = new();
        private readonly FakeCallbackService _callbacks = new();

        private StorePaymentWebhookService Service(string pathKey = PathKey)
        {
            return new StorePaymentWebhookService(_repository, _callbacks, Options.Create(new StorePaymentWebhookSetting { WebhookPathKey = pathKey }), Options.Create(new MattMoneyGatewaySetting { OrgKeyEncryptionKey = Passphrase }), new MessageLogger<StorePaymentWebhookService>());
        }

        private static JsonElement Body(string json)
        {
            return JsonDocument.Parse(json).RootElement.Clone();
        }

        /// <summary>A callback service that records what it was asked to apply.</summary>
        private sealed class FakeCallbackService: IStorePaymentCallbackService
        {
            /// <summary>Gets the callbacks applied.</summary>
            public List<StorePaymentCallbackDTO> Applied { get; } = [];

            /// <summary>Checks nothing.</summary>
            /// <param name="signature">The signature.</param>
            /// <param name="body">The body.</param>
            /// <returns>Success.</returns>
            public ResultArgs CheckSignature(string? signature, string body)
            {
                return new ResultArgs { StatusCode = ErrorCodes.Success };
            }

            /// <summary>Records the callback.</summary>
            /// <param name="input">The callback.</param>
            /// <returns>Success.</returns>
            public Task<ResultArgs> ApplyCallbackAsync(StorePaymentCallbackDTO input)
            {
                Applied.Add(input);
                return Task.FromResult(new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = StorePaymentMessages.CallbackApplied });
            }
        }

        /// <summary>A wrong, missing or too short path key is a 404 and no repository call is made.</summary>
        /// <param name="serverKey">The key of the settings.</param>
        /// <param name="requestKey">The key of the URL.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(PathKey, "wrong")]
        [InlineData(PathKey, null)]
        [InlineData("short", "short")]
        [InlineData("", "")]
        public async Task Webhook_BadPathKey_Is404(string serverKey, string? requestKey)
        {
            var result = await Service(serverKey).ApplyWebhookAsync(requestKey, Body("{\"TransRefID\":\"9001\"}"));

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A body without a reference, or a body that is not an object, is a 422.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Webhook_NoReference_Is422()
        {
            var none = await Service().ApplyWebhookAsync(PathKey, Body("{}"));
            var array = await Service().ApplyWebhookAsync(PathKey, Body("[1]"));

            Assert.Equal(ErrorCodes.UnprocessableEntity, none.StatusCode);
            Assert.Equal(ErrorCodes.UnprocessableEntity, array.StatusCode);
        }

        /// <summary>An unknown reference is a 503 so that MattMoney tries again.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Webhook_UnknownReference_Is503()
        {
            _repository.ByReference = [];

            var result = await Service().ApplyWebhookAsync(PathKey, Body("{\"TransRefID\":\"9001\"}"));

            Assert.Equal(StatusCodes.Status503ServiceUnavailable, result.StatusCode);
            Assert.Equal(StorePaymentMessages.WebhookNotKnownYet, result.StatusMessage);
        }

        /// <summary>A webhook without the parish's Organization Key is a 403 and applies nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Webhook_OtherOrganizationKey_Is403()
        {
            var result = await Service().ApplyWebhookAsync(PathKey, Body("{\"TransRefID\":\"9001\",\"Custom1\":\"another-key\",\"Transaction_Type\":1,\"ACH_Transaction_Status\":3}"));

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Empty(_callbacks.Applied);
        }

        /// <summary>The transaction type and the ACH status are mapped to the gateway status and applied once.</summary>
        /// <param name="json">The fields of the webhook besides the reference and the key.</param>
        /// <param name="expected">The gateway status expected.</param>
        /// <param name="withAmount">Whether the stored amount is sent.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("\"Transaction_Type\":1,\"Transaction_Data_Type\":1,\"ACH_Transaction_Status\":3", PaymentGatewayStatus.Funded, true)]
        [InlineData("\"Transaction_Type\":1,\"Transaction_Data_Type\":1,\"ACH_Transaction_Status\":1", PaymentGatewayStatus.Processing, false)]
        [InlineData("\"Transaction_Type\":1,\"Transaction_Data_Type\":1,\"ACH_Transaction_Status\":7", PaymentGatewayStatus.Processing, false)]
        [InlineData("\"Transaction_Type\":1,\"Transaction_Data_Type\":1,\"ACH_Transaction_Status\":2", PaymentGatewayStatus.Rejected, false)]
        [InlineData("\"Transaction_Type\":1,\"Transaction_Data_Type\":1,\"ACH_Dispute_Code\":\"R10\"", PaymentGatewayStatus.Disputed, false)]
        [InlineData("\"Transaction_Type\":1,\"Transaction_Data_Type\":1,\"ACH_Reversal_Date\":\"2026-12-01\"", PaymentGatewayStatus.Reversal, false)]
        [InlineData("\"Transaction_Type\":1,\"Transaction_Data_Type\":0", PaymentGatewayStatus.Funded, true)]
        [InlineData("\"Transaction_Type\":1,\"Transaction_Data_Type\":0,\"Decline_Reason\":\"Do Not Honor\"", PaymentGatewayStatus.Rejected, false)]
        [InlineData("\"Transaction_Type\":2", PaymentGatewayStatus.Reversal, false)]
        [InlineData("\"Transaction_Type\":3", PaymentGatewayStatus.Cancelled, false)]
        [InlineData("\"Transaction_Type\":5", PaymentGatewayStatus.Rejected, false)]
        public async Task Webhook_MapsAndAppliesOnce(string json, PaymentGatewayStatus expected, bool withAmount)
        {
            var result = await Service().ApplyWebhookAsync(PathKey, Body($"{{\"TransRefID\":9001,\"Custom1\":\"org-key\",{json}}}"));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var applied = Assert.Single(_callbacks.Applied);
            Assert.Equal("9001", applied.ProviderReference);
            Assert.Equal(41, applied.PaymentId);
            Assert.Equal((int)expected, applied.PaymentStatusId);
            Assert.Equal(withAmount ? 25.50m : null, applied.Amount);
        }

        /// <summary>A type the store does not know is answered 200 and ignored.</summary>
        /// <param name="json">The fields of the webhook.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("\"Transaction_Type\":4")]
        public async Task Webhook_StatusTheStoreDoesNotActOn_IsIgnored(string json)
        {
            var result = await Service().ApplyWebhookAsync(PathKey, Body($"{{\"TransRefID\":\"9001\",\"Custom1\":\"org-key\",{json}}}"));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(StorePaymentMessages.WebhookIgnored, result.StatusMessage);
            Assert.Empty(_callbacks.Applied);
        }

        /// <summary>A failure while applying is a 503 with the fixed text, so that MattMoney tries again.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Webhook_RepositoryFailure_Is503()
        {
            _repository.Throws = true;

            var result = await Service().ApplyWebhookAsync(PathKey, Body("{\"TransRefID\":\"9001\"}"));

            Assert.Equal(StatusCodes.Status503ServiceUnavailable, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
