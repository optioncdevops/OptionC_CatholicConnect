namespace CatholicConnect.Donor.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests of PaymentAccountService: the account set-up page (the payer from UserContextData, the page, the stub without a page, a refusal,
    /// MattMoney unreachable), the hosted-page return (signature refused, the stored values, a decline, every outcome) and the SuperAdmin
    /// registration (not found, OptionC school, already registered, refused, stored with the key, id taken, unreachable).
    /// </summary>
    public class PaymentAccountServiceTests
    {
        private readonly FakePaymentRepository _payments = new();

        private readonly FakePaymentProviderRepository _providers = new();

        private readonly FakePaymentGateway _gateway = new();

        /// <summary>Builds the service for a signed-in donor.</summary>
        /// <returns>The service.</returns>
        private PaymentAccountService Service()
        {
            var user = new UserContextData { UserId = 1396, OrganizationId = 1040, RoleId = 3, UserDetails = [new UserDetails { UserId = 1396, Email = "d@example.org", FirstName = "Dee", LastName = "Donor", IsActive = true }] };
            return new PaymentAccountService(_payments, _providers, _gateway, Options.Create(new MattMoneySetting { OrgKeyEncryptionKey = "passphrase-passphrase-passphrase" }), user, NullLogger<PaymentAccountService>.Instance);
        }

        /// <summary>A page answers 200 "Opening The Payment Page." with the payer from the token; no page (the stub) answers "No Payment Account Set-Up Is Needed.".</summary>
        /// <param name="page">The page answered by the gateway, or null.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData("https://pay.mm.example/profile#t", DonorMessages.PaymentPageOpening)]
        [InlineData(null, DonorMessages.PaymentAccountNotNeeded)]
        public async Task StartSetupAsync_AnswersThePage(string? page, string message)
        {
            _gateway.SetupAnswer = new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Pending, RedirectUrl = page };

            var result = await Service().StartSetupAsync(new PaymentAccountSetupDTO { OrganizationId = 1040 });

            Assert.Equal((ErrorCodes.Success, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal(page, Assert.IsType<PaymentAccountSetupResult>(result.ResultData).RedirectUrl);
            var request = Assert.Single(_gateway.Requests);
            Assert.Equal((1040, 1396, "d@example.org", "Dee", "Donor"), (request.OrganizationId, request.PartnerUserId, request.Email, request.FirstName, request.LastName));
        }

        /// <summary>A refusal answers 422 with the gateway's reason; MattMoney unreachable answers 500 "The Payment Provider Is Not Available. Please Try Again Later.".</summary>
        [Fact]
        public async Task StartSetupAsync_RefusedOrUnreachable()
        {
            _gateway.SetupAnswer = new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Rejected, FailedReason = DonorMessages.PaymentNotAvailable };
            var refused = await Service().StartSetupAsync(new PaymentAccountSetupDTO { OrganizationId = 1040 });
            _gateway.Throws = true;
            var down = await Service().StartSetupAsync(new PaymentAccountSetupDTO { OrganizationId = 1040 });

            Assert.Equal((ErrorCodes.UnprocessableEntity, DonorMessages.PaymentNotAvailable), (refused.StatusCode, refused.StatusMessage));
            Assert.Equal((ErrorCodes.InternalServerError, DonorMessages.PaymentProviderUnavailable), (down.StatusCode, down.StatusMessage));
        }

        /// <summary>An invalid or expired signature is 422 "The Payment Page Answer Could Not Be Verified." and nothing is stored.</summary>
        [Fact]
        public async Task ReturnAsync_InvalidSignature_StoresNothing()
        {
            _gateway.ReturnValid = false;

            var result = await Service().ReturnAsync(new PaymentReturnDTO { PartnerUserId = 1396, PaymentId = 501, MMUserId = 9, RefId = "TR-1" });

            Assert.Equal((ErrorCodes.UnprocessableEntity, DonorMessages.PaymentReturnInvalid), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_payments.Returns);
        }

        /// <summary>A signed return of another payer (a replayed set-up) is refused before anything is stored.</summary>
        [Fact]
        public async Task ReturnAsync_OtherPayer_StoresNothing()
        {
            var result = await Service().ReturnAsync(new PaymentReturnDTO { PartnerUserId = 1397, PaymentId = 0, MMUserId = 9, ResultCode = 0 });

            Assert.Equal((ErrorCodes.UnprocessableEntity, DonorMessages.PaymentReturnInvalid), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_payments.Returns);
        }

        /// <summary>A completed payment stores the MattMoney id and the reference, never a status; the message follows the donation's status.</summary>
        /// <param name="status">The donation's status after the return.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData((int)PaymentStatus.Pending, DonorMessages.PaymentProcessing)]
        [InlineData((int)PaymentStatus.Funded, DonorMessages.PaymentSucceeded)]
        public async Task ReturnAsync_Completed_StoresTheReference(int status, string message)
        {
            _payments.ReturnStatus = status;

            var result = await Service().ReturnAsync(new PaymentReturnDTO { PartnerUserId = 1396, PaymentId = 501, MMUserId = 9, ResultCode = 0, RefId = " TR-1 ", TotalAmount = "10.00" });

            Assert.Equal((ErrorCodes.Success, message), (result.StatusCode, result.StatusMessage));
            var applied = Assert.Single(_payments.Returns);
            Assert.Equal((501, 9, "TR-1"), (applied.DonationId, applied.ProviderUserId, applied.ProviderReference));
            Assert.Null(applied.PaymentStatusId);
            Assert.True(Assert.IsType<PaymentReturnResult>(result.ResultData).HasPaymentAccount);
        }

        /// <summary>An account set-up return answers "Your Payment Account Has Been Saved."; a decline without reference marks the donation Rejected and answers 422 "Your Payment Was Not Completed.".</summary>
        [Fact]
        public async Task ReturnAsync_SetUpAndDecline()
        {
            var setUp = await Service().ReturnAsync(new PaymentReturnDTO { PartnerUserId = 1396, PaymentId = 0, MMUserId = 9, ResultCode = 0 });
            var declined = await Service().ReturnAsync(new PaymentReturnDTO { PartnerUserId = 1396, PaymentId = 501, MMUserId = 9, ResultCode = 1 });

            Assert.Equal((ErrorCodes.Success, DonorMessages.PaymentAccountSaved), (setUp.StatusCode, setUp.StatusMessage));
            Assert.Equal((ErrorCodes.UnprocessableEntity, DonorMessages.PaymentNotCompleted), (declined.StatusCode, declined.StatusMessage));
            Assert.Null(_payments.Returns[0].PaymentStatusId);
            Assert.Equal(((int?)PaymentStatus.Rejected, DonorMessages.PaymentNotCompleted), (_payments.Returns[1].PaymentStatusId, _payments.Returns[1].FailedReason));
        }

        /// <summary>The procedure outcomes of a return map to their status and message; an exception is 500.</summary>
        /// <param name="outcome">The outcome.</param>
        /// <param name="status">The expected status.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData(GivingOutcome.Duplicate, ErrorCodes.Success, DonorMessages.PaymentProcessing)]
        [InlineData(GivingOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(GivingOutcome.InvalidState, ErrorCodes.UnprocessableEntity, DonorMessages.PaymentStatusInvalidState)]
        [InlineData(GivingOutcome.InvalidReference, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ReturnAsync_Outcomes(GivingOutcome outcome, int status, string message)
        {
            _payments.Outcome = (int)outcome;

            var result = await Service().ReturnAsync(new PaymentReturnDTO { PartnerUserId = 1396, PaymentId = 501, MMUserId = 9, ResultCode = 0, RefId = "TR-1" });

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>A failing repository on a return is a 500.</summary>
        [Fact]
        public async Task ReturnAsync_Throws_ReturnsInternalServerError()
        {
            _payments.Throws = true;

            var result = await Service().ReturnAsync(new PaymentReturnDTO { PartnerUserId = 1396, PaymentId = 501, MMUserId = 9, RefId = "TR-1" });

            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>A registration is stored with the key and the passphrase and answers 201 without the key.</summary>
        [Fact]
        public async Task RegisterOrganizationAsync_Registered_StoresTheKey()
        {
            var result = await Service().RegisterOrganizationAsync(new PaymentOrganizationRegisterDTO { OrganizationId = 1040 });

            Assert.Equal((ErrorCodes.Created, DonorMessages.OrganizationPaymentRegistered), (result.StatusCode, result.StatusMessage));
            var saved = Assert.Single(_providers.Saves);
            Assert.Equal((1040, 900, "ORG-KEY", "passphrase-passphrase-passphrase"), (saved.OrganizationId, saved.ProviderOrganizationId, saved.OrgKey, saved.EncryptionKey));
            var answer = Assert.IsType<PaymentRegistrationSavedResult>(result.ResultData);
            Assert.Equal((1040, 900), (answer.OrganizationId, answer.ProviderOrganizationId));
            Assert.Single(_gateway.Registered);
        }

        /// <summary>Unknown, an OptionC school, or already registered: refused before MattMoney is called.</summary>
        /// <param name="found">The lookup code.</param>
        /// <param name="registered">Whether it already has a MattMoney id.</param>
        /// <param name="status">The expected status.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData(0, false, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(2, false, ErrorCodes.UnprocessableEntity, DonorMessages.OrganizationPaymentNotAllowed)]
        [InlineData(1, true, ErrorCodes.Conflict, DonorMessages.OrganizationPaymentAlreadyRegistered)]
        public async Task RegisterOrganizationAsync_RefusedBeforeTheCall(int found, bool registered, int status, string message)
        {
            _providers.Lookup = new PaymentRegistrationLookupResult { Found = found, Organization = found == 1 ? new PaymentRegistrationResult { OrganizationId = 1040, OrganizationName = "Org", ProviderOrganizationId = registered ? 77 : null } : null };

            var result = await Service().RegisterOrganizationAsync(new PaymentOrganizationRegisterDTO { OrganizationId = 1040 });

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_gateway.Registered);
            Assert.Empty(_providers.Saves);
        }

        /// <summary>MattMoney refuses (422), the id belongs to another organisation (409), the organisation vanished (404), MattMoney unreachable (500).</summary>
        [Fact]
        public async Task RegisterOrganizationAsync_AfterTheCall()
        {
            _gateway.Registration = new PaymentRegistrationGatewayResult();
            var refused = await Service().RegisterOrganizationAsync(new PaymentOrganizationRegisterDTO { OrganizationId = 1040 });
            _gateway.Registration = new PaymentRegistrationGatewayResult { IsRegistered = true, ProviderOrganizationId = 900, OrgKey = "K" };
            _providers.Outcome = (int)GivingOutcome.InvalidState;
            var taken = await Service().RegisterOrganizationAsync(new PaymentOrganizationRegisterDTO { OrganizationId = 1040 });
            _providers.Outcome = (int)GivingOutcome.NotFound;
            var gone = await Service().RegisterOrganizationAsync(new PaymentOrganizationRegisterDTO { OrganizationId = 1040 });
            _gateway.Throws = true;
            var down = await Service().RegisterOrganizationAsync(new PaymentOrganizationRegisterDTO { OrganizationId = 1040 });

            Assert.Equal((ErrorCodes.UnprocessableEntity, DonorMessages.OrganizationPaymentRefused), (refused.StatusCode, refused.StatusMessage));
            Assert.Equal((ErrorCodes.Conflict, DonorMessages.OrganizationPaymentIdTaken), (taken.StatusCode, taken.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (gone.StatusCode, gone.StatusMessage));
            Assert.Equal((ErrorCodes.InternalServerError, DonorMessages.PaymentProviderUnavailable), (down.StatusCode, down.StatusMessage));
        }
    }
}
