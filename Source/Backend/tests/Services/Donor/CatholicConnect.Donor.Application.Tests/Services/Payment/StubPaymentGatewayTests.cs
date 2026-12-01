namespace CatholicConnect.Donor.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests of StubPaymentGateway: CanPay follows Stub:Ready, any non-empty key is accepted, accounts get a STUB token of at most 25 characters,
    /// a charge answers the configured outcome with STUB references, and a void or refund succeeds.
    /// </summary>
    public class StubPaymentGatewayTests
    {
        /// <summary>Builds the stub.</summary>
        /// <param name="ready">Stub:Ready.</param>
        /// <param name="outcome">Stub:Outcome.</param>
        /// <returns>The stub.</returns>
        private static StubPaymentGateway Stub(bool ready = true, string outcome = "Funded")
        {
            return new StubPaymentGateway(Options.Create(new PaymentGatewaySetting { Stub = new PaymentGatewayStubSetting { Ready = ready, Outcome = outcome } }));
        }

        /// <summary>CanPay follows Stub:Ready.</summary>
        [Fact]
        public void CanPay_FollowsReady()
        {
            Assert.True(Stub().CanPay(new PaymentSetupResult()));
            Assert.False(Stub(ready: false).CanPay(new PaymentSetupResult()));
        }

        /// <summary>Any non-empty key is accepted.</summary>
        [Fact]
        public async Task CheckOrganizationKeyAsync_AcceptsANonEmptyKey()
        {
            Assert.True(await Stub().CheckOrganizationKeyAsync("KEY"));
            Assert.False(await Stub().CheckOrganizationKeyAsync(" "));
        }

        /// <summary>An account gets a STUB token that fits MattMoney's 25 characters.</summary>
        [Fact]
        public async Task CreateAccountAsync_GeneratesAStubToken()
        {
            var account = await Stub().CreateAccountAsync(new PaymentAccountRequestDTO { MethodType = PaymentLimits.MethodCard });

            Assert.True(account.IsCreated);
            Assert.StartsWith(StubPaymentGateway.ReferencePrefix, account.Token, StringComparison.Ordinal);
            Assert.Equal(PaymentLimits.TokenMaxLength, account.Token.Length);
        }

        /// <summary>A charge is Funded by default and Rejected with the fixed reason when configured.</summary>
        [Fact]
        public async Task ChargeAsync_FollowsTheOutcome()
        {
            var funded = await Stub().ChargeAsync(new PaymentChargeDTO { DonationId = 501 });
            var rejected = await Stub(outcome: "Rejected").ChargeAsync(new PaymentChargeDTO { DonationId = 502 });

            Assert.Equal((int)PaymentStatus.Funded, funded.PaymentStatusId);
            Assert.StartsWith(StubPaymentGateway.ReferencePrefix, funded.ProviderReference, StringComparison.Ordinal);
            Assert.Equal(((int)PaymentStatus.Rejected, DonorMessages.StubPaymentRejected), (rejected.PaymentStatusId, rejected.FailedReason));
        }

        /// <summary>A void or refund succeeds with a STUB reference.</summary>
        [Fact]
        public async Task ReverseAsync_Succeeds()
        {
            var answer = await Stub().ReverseAsync(new PaymentReversalRequestDTO { Kind = PaymentLimits.ReversalVoid, Source = new PaymentReversalSourceResult { DonationId = 501 } });

            Assert.Equal((0, 501L), (answer.StatusCode, answer.ProviderFuzeId!.Value));
            Assert.StartsWith(StubPaymentGateway.ReferencePrefix, answer.ProviderReference!, StringComparison.Ordinal);
        }
    }
}
