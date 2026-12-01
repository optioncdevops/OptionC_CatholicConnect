namespace CatholicConnect.Donor.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests of PaymentMethodService (contract v3 section 1): the list, the add (type not accepted, MattMoney refusal, not a member, the last 4
    /// digits kept and never the full number), Make Primary, Delete (the Primary one refused) and the choice of Make Donation.
    /// </summary>
    public class PaymentMethodServiceTests
    {
        private readonly FakePaymentMethodRepository _repository = new();

        private readonly FakePaymentProviderRepository _providers = new();

        private readonly FakePaymentGateway _gateway = new();

        /// <summary>Builds the service for donor 1638.</summary>
        /// <returns>The service.</returns>
        private PaymentMethodService Service()
        {
            var user = new UserContextData { UserId = 1638, OrganizationId = 1040, RoleId = 3, UserDetails = [new UserDetails { UserId = 1638, Email = "donor@example.com", FirstName = "Test", LastName = "Donor", IsActive = true }] };
            return new PaymentMethodService(_repository, _providers, _gateway, Options.Create(new MattMoneySetting { OrgKeyEncryptionKey = new string('k', 40) }), user, NullLogger<PaymentMethodService>.Instance);
        }

        /// <summary>A card as typed.</summary>
        /// <returns>The card.</returns>
        private static PaymentMethodAddDTO Card()
        {
            return new PaymentMethodAddDTO { OrganizationId = 1040, MethodType = PaymentLimits.MethodCard, HolderFirstName = " Jane ", HolderLastName = "Doe", CardType = 4, CardNumber = "4111111111111111", ExpirationMonth = 12, ExpirationYear = 2030, Cvv = "123" };
        }

        /// <summary>The list answers the methods.</summary>
        [Fact]
        public async Task GetListAsync_ReturnsTheMethods()
        {
            var result = await Service().GetListAsync(new PaymentMethodQueryDTO { OrganizationId = 1040 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(Assert.IsType<List<PaymentMethodResult>>(result.ResultData));
        }

        /// <summary>An add sends the card to MattMoney with the donor's e-mail and keeps the token and the last 4 digits only.</summary>
        [Fact]
        public async Task AddAsync_StoresTheTokenAndLast4()
        {
            var result = await Service().AddAsync(Card());

            Assert.Equal((ErrorCodes.Created, DonorMessages.PaymentMethodSaved), (result.StatusCode, result.StatusMessage));
            Assert.Equal("donor@example.com", Assert.Single(_gateway.Accounts).Email);
            var stored = Assert.Single(_repository.Adds);
            Assert.Equal(("TOKEN-NEW", "1111", "Jane", 1040), (stored.Token, stored.Last4, stored.HolderFirstName, stored.OrganizationId));
            Assert.DoesNotContain(typeof(PaymentMethodSaveDTO).GetProperties(), property => property.Name is "CardNumber" or "Cvv" or "AccountNumber" or "RoutingNumber");
        }

        /// <summary>A type the organisation does not take: 422, nothing sent to MattMoney.</summary>
        [Fact]
        public async Task AddAsync_TypeNotAccepted()
        {
            _providers.Key!.IsCardEnabled = false;

            var result = await Service().AddAsync(Card());

            Assert.Equal((ErrorCodes.UnprocessableEntity, DonorMessages.PaymentMethodTypeNotAccepted), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_gateway.Accounts);
        }

        /// <summary>A refusal of MattMoney: 422 with its reason, nothing stored.</summary>
        [Fact]
        public async Task AddAsync_RefusedByMattMoney()
        {
            _gateway.Account = new PaymentAccountGatewayResult { FailedReason = "Invalid account details!" };

            var result = await Service().AddAsync(Card());

            Assert.Equal((ErrorCodes.UnprocessableEntity, DonorMessages.PaymentMethodNotAccepted), (result.StatusCode, result.StatusMessage));
            Assert.Equal("Invalid account details!", Assert.IsType<PaymentMethodSavedResult>(result.ResultData).FailedReason);
            Assert.Empty(_repository.Adds);
        }

        /// <summary>A donor who is not a member of the organisation is refused before anything is sent to MattMoney.</summary>
        [Fact]
        public async Task AddAsync_NotAMember_NothingSentToMattMoney()
        {
            _repository.IsMember = false;

            var result = await Service().AddAsync(Card());

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_gateway.Accounts);
            Assert.Empty(_repository.Adds);
        }

        /// <summary>A donor who is not a member of the organisation: 404.</summary>
        [Fact]
        public async Task AddAsync_NotAMember_IsNotFound()
        {
            _repository.Outcome = (int)GivingOutcome.NotFound;

            var result = await Service().AddAsync(Card());

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>Make Primary: done, or 404 when the method is not the donor's.</summary>
        [Fact]
        public async Task SetPrimaryAsync_DoneOrNotFound()
        {
            var done = await Service().SetPrimaryAsync(new PaymentMethodKeyDTO { PaymentMethodId = 31 });
            _repository.Outcome = (int)GivingOutcome.NotFound;
            var missing = await Service().SetPrimaryAsync(new PaymentMethodKeyDTO { PaymentMethodId = 99 });

            Assert.Equal((ErrorCodes.Success, DonorMessages.PaymentMethodPrimaryUpdated), (done.StatusCode, done.StatusMessage));
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
        }

        /// <summary>Delete: done, the Primary one refused with 422, another donor's 404.</summary>
        [Theory]
        [InlineData((int)GivingOutcome.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData((int)GivingOutcome.InvalidState, ErrorCodes.UnprocessableEntity, DonorMessages.PaymentMethodPrimaryNotDeletable)]
        [InlineData((int)GivingOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task DeleteAsync_Outcomes(int outcome, int statusCode, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().DeleteAsync(new PaymentMethodKeyDTO { PaymentMethodId = 31 });

            Assert.Equal((statusCode, message), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>A saved method is read for the organisation given to; one that is not the donor's is 404.</summary>
        [Fact]
        public async Task ResolveAsync_SavedMethod()
        {
            var found = await Service().ResolveAsync(new PaymentChoiceDTO { PaymentMethodId = 31 }, 1040);
            _repository.Method = null;
            var missing = await Service().ResolveAsync(new PaymentChoiceDTO { PaymentMethodId = 99 }, 1040);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal("TOKEN-1", Assert.IsType<PaymentMethodChargeResult>(found.ResultData).Token);
            Assert.Equal((31, 1040), (_repository.Lookups[0].PaymentMethodId, _repository.Lookups[0].OrganizationId));
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
        }

        /// <summary>A new method is added for the organisation given to (its own OrganizationId overwritten) and then read; a refusal is answered as it is.</summary>
        [Fact]
        public async Task ResolveAsync_NewMethod()
        {
            var card = Card();
            card.OrganizationId = 5;
            var added = await Service().ResolveAsync(new PaymentChoiceDTO { NewPaymentMethod = card }, 1040);
            _gateway.Account = new PaymentAccountGatewayResult { FailedReason = "Invalid account details!" };
            var refused = await Service().ResolveAsync(new PaymentChoiceDTO { NewPaymentMethod = Card() }, 1040);

            Assert.Equal(ErrorCodes.Success, added.StatusCode);
            Assert.Equal(1040, _repository.Adds[0].OrganizationId);
            Assert.Equal((31, 1040), (_repository.Lookups[0].PaymentMethodId, _repository.Lookups[0].OrganizationId));
            Assert.Equal((ErrorCodes.UnprocessableEntity, DonorMessages.PaymentMethodNotAccepted), (refused.StatusCode, refused.StatusMessage));
        }

        /// <summary>MattMoney unreachable or rate-limiting while a card is stored: 503 "The Payment Provider Is Not Available. Please Try Again Later.", nothing stored.</summary>
        [Fact]
        public async Task AddAsync_ProviderUnavailable_Is503()
        {
            _gateway.Throws = true;

            var result = await Service().AddAsync(Card());

            Assert.Equal((DonorErrorCodes.ServiceUnavailable, DonorMessages.PaymentProviderUnavailable), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_repository.Adds);
        }

        /// <summary>A failure is 500.</summary>
        [Fact]
        public async Task Failures_AreInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetListAsync(new PaymentMethodQueryDTO { OrganizationId = 1040 })).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().SetPrimaryAsync(new PaymentMethodKeyDTO { PaymentMethodId = 1 })).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteAsync(new PaymentMethodKeyDTO { PaymentMethodId = 1 })).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().ResolveAsync(new PaymentChoiceDTO { PaymentMethodId = 1 }, 1040)).StatusCode);
        }
    }
}
