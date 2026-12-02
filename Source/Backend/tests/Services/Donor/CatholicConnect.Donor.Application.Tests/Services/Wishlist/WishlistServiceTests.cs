namespace CatholicConnect.Donor.Application.Tests.Services.Wishlist
{
    /// <summary>
    /// Tests of WishlistService: the list (CanPay = available and the gateway answers true for the row's set-up), the count, every outcome of the
    /// add and the remove, and every path of the payment (an event or group that is not the caller's 404 and an organisation that cannot take
    /// the payment 422, both before anything is created or charged; each row saved as a one-time donation and charged with the stored method;
    /// every row Funded 201, every row Rejected 422 with the provider's reason, some not successful 201 partial, a refused create or apply kept
    /// Pending with "Failed to save record."; an exception 500). A failure is never reported as paid.
    /// </summary>
    public class WishlistServiceTests
    {
        private readonly FakeWishlistRepository _repository = new();

        private readonly FakeGivingRepository _giving = new();

        private readonly FakePaymentRepository _payments = new();

        private readonly FakePaymentGateway _gateway = new();

        private readonly FakePaymentMethodRepository _methods = new();

        /// <summary>Sets the forms of event 27 (organisation 1040) and event 28 (organisation 1041), each with joined group 17.</summary>
        public WishlistServiceTests()
        {
            _giving.Forms[27] = Form(27, "Annual Retreat", 1040);
            _giving.Forms[28] = Form(28, "Food Drive", 1041);
        }

        /// <summary>Builds the service as donor 1396.</summary>
        /// <returns>The service.</returns>
        private WishlistService Service()
        {
            return new WishlistService(_repository, _giving, _payments, _methods, _gateway, new UserContextData { UserId = 1396, OrganizationId = 1040, RoleId = 3 }, NullLogger<WishlistService>.Instance);
        }

        /// <summary>The donation form of an event of an organisation, with joined group 17 and provider ids 55 / 66 (1040) or 56 / 67 (others).</summary>
        /// <param name="eventId">The event.</param>
        /// <param name="eventName">The event name.</param>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The form.</returns>
        private static DonationFormResult Form(int eventId, string eventName, int organizationId)
        {
            bool first = organizationId == 1040;
            return new DonationFormResult
            {
                Header = new DonationFormHeaderResult { EventId = eventId, EventName = eventName, OrganizationId = organizationId, OrganizationName = first ? "St Mary" : "St Joseph" },
                Groups = [new PledgeFormGroupResult { GroupId = 17, GroupName = "Choir" }],
                Setup = new PaymentSetupResult { OrganizationId = organizationId, ProviderOrganizationId = first ? 55 : 56, ProviderUserId = first ? 66 : 67 }
            };
        }

        /// <summary>A payment of event 27 for 100.00 and event 28 for 50.25, both individual.</summary>
        /// <returns>The input.</returns>
        private static WishlistPayDTO TwoRows()
        {
            return new WishlistPayDTO { Lines = [new WishlistPayLineDTO { EventId = 27, Amount = 100m }, new WishlistPayLineDTO { EventId = 28, Amount = 50.25m }] };
        }

        /// <summary>Asserts that nothing was created, charged or applied.</summary>
        private void AssertNothingCreated()
        {
            Assert.DoesNotContain(nameof(IGivingRepository.CreateAsync), _giving.Calls);
            Assert.Empty(_gateway.Charges);
            Assert.Empty(_payments.Applies);
        }

        /// <summary>The list answers 200 with CanPay true only for an available row whose organisation can take the payment; the gateway is asked with the row's set-up and never for an unavailable row.</summary>
        /// <param name="ready">The gateway's answer.</param>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task GetListAsync_SetsCanPayFromAvailabilityAndTheGateway(bool ready)
        {
            _gateway.Ready = ready;
            _repository.Page = new WishlistPagedResult
            {
                Items =
                [
                    new WishlistItemResult { WishlistId = 88, EventId = 27, OrganizationId = 1040, IsAvailable = true, ProviderOrganizationId = 55, ProviderUserId = 66 },
                    new WishlistItemResult { WishlistId = 89, EventId = 28, OrganizationId = 1041, IsAvailable = false, ProviderOrganizationId = 56, ProviderUserId = 67, CanPay = true }
                ],
                TotalCount = 2
            };
            var query = new WishlistQueryDTO { PageNumber = 1 };

            var result = await Service().GetListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<WishlistPagedResult>(result.ResultData);
            Assert.Same(_repository.Page, page);
            Assert.Equal(ready, page.Items[0].CanPay);
            Assert.False(page.Items[1].CanPay);
            var setup = Assert.Single(_gateway.Setups);
            Assert.Equal(1040, setup.OrganizationId);
            Assert.Equal(55, setup.ProviderOrganizationId);
            Assert.Equal(66, setup.ProviderUserId);
            Assert.Same(query, _repository.LastInput);
        }

        /// <summary>A failed read of the list is a 500.</summary>
        [Fact]
        public async Task GetListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetListAsync(new WishlistQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>The count answers 200 with the repository's count.</summary>
        [Fact]
        public async Task GetCountAsync_ReturnsTheCount()
        {
            _repository.Count = 6;

            var result = await Service().GetCountAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(6, Assert.IsType<WishlistCountResult>(result.ResultData).WishlistCount);
            Assert.Equal([nameof(IWishlistRepository.GetCountAsync)], _repository.Calls);
        }

        /// <summary>A failed count is a 500.</summary>
        [Fact]
        public async Task GetCountAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCountAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>Every outcome of the add maps to its status and message; Done and AlreadyAdded return the row, the others no data.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        /// <param name="hasData">Whether the row is returned.</param>
        [Theory]
        [InlineData(1, ErrorCodes.Created, DonorMessages.WishlistAdded, true)]
        [InlineData(3, ErrorCodes.Success, DonorMessages.WishlistAlreadyAdded, true)]
        [InlineData(2, ErrorCodes.NotFound, ErrorMessages.NoRecordFound, false)]
        [InlineData(9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed, false)]
        public async Task AddAsync_Outcome_MapsToStatusAndMessage(int outcome, int status, string message, bool hasData)
        {
            _repository.Outcome = outcome;
            var input = new WishlistAddDTO { EventId = 27 };

            var result = await Service().AddAsync(input);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(hasData, result.ResultData is not null);
            if (hasData)
            {
                var saved = Assert.IsType<WishlistSaveResult>(result.ResultData);
                Assert.Equal(88, saved.WishlistId);
                Assert.Equal(27, saved.EventId);
            }

            Assert.Same(input, _repository.LastInput);
        }

        /// <summary>The texts of the add are the Title Case catalog texts.</summary>
        [Fact]
        public void AddAsync_Messages_AreTheCatalogTexts()
        {
            Assert.Equal("Added To Wishlist Successfully.", DonorMessages.WishlistAdded);
            Assert.Equal("Already Added To Wishlist.", DonorMessages.WishlistAlreadyAdded);
            Assert.Equal("Removed Successfully.", DonorMessages.WishlistRemoved);
        }

        /// <summary>A failed add is a 500.</summary>
        [Fact]
        public async Task AddAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddAsync(new WishlistAddDTO { EventId = 27 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>Every outcome of the remove maps to its status and message; only Done returns the row.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData(1, ErrorCodes.Success, DonorMessages.WishlistRemoved)]
        [InlineData(2, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(3, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task RemoveAsync_Outcome_MapsToStatusAndMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;
            var key = new WishlistKeyDTO { WishlistId = 88 };

            var result = await Service().RemoveAsync(key);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(outcome == (int)WishlistOutcome.Done, result.ResultData is WishlistSaveResult);
            Assert.Same(key, _repository.LastInput);
        }

        /// <summary>A failed remove is a 500.</summary>
        [Fact]
        public async Task RemoveAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().RemoveAsync(new WishlistKeyDTO { WishlistId = 88 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>An event that is not the caller's, even on a later row, answers 404 and nothing is created or charged.</summary>
        /// <param name="missingEvent">The event whose form is missing.</param>
        [Theory]
        [InlineData(27)]
        [InlineData(28)]
        public async Task PayAsync_EventNotTheCallers_ReturnsNotFoundAndCreatesNothing(int missingEvent)
        {
            _giving.Forms[missingEvent] = null;

            var result = await Service().PayAsync(TwoRows());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
            AssertNothingCreated();
        }

        /// <summary>A group the caller has not joined, on a later row, answers 404 and nothing is created or charged.</summary>
        [Fact]
        public async Task PayAsync_GroupNotJoined_ReturnsNotFoundAndCreatesNothing()
        {
            var input = TwoRows();
            input.Lines[1].DonorTypeId = DonationLimits.DonorTypeGroup;
            input.Lines[1].GroupId = 99;

            var result = await Service().PayAsync(input);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            AssertNothingCreated();
        }

        /// <summary>An organisation that cannot take the payment answers 422; a later row's refusal stops the earlier row from being charged.</summary>
        [Fact]
        public async Task PayAsync_LaterRowCannotPay_ReturnsUnprocessableAndChargesNothing()
        {
            _gateway.UnreadyOrganizations.Add(1041);

            var result = await Service().PayAsync(TwoRows());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DonorMessages.PaymentNotAvailable, result.StatusMessage);
            Assert.Equal("Online Payment Is Not Available For This Organization.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal([1040, 1041], _gateway.Setups.Select(setup => setup.OrganizationId));
            AssertNothingCreated();
        }

        /// <summary>A donor without a Primary payment method is refused before anything is created: 422 "Add A Payment Method Before Paying.".</summary>
        [Fact]
        public async Task PayAsync_NoPrimaryMethod_ReturnsUnprocessableAndCreatesNothing()
        {
            _methods.Primary = null;

            var result = await Service().PayAsync(TwoRows());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DonorMessages.PaymentMethodRequired, result.StatusMessage);
            Assert.DoesNotContain(nameof(IGivingRepository.CreateAsync), _giving.Calls);
            Assert.Empty(_gateway.Charges);
        }

        /// <summary>Every row Funded answers 201 "Your Payment Has Been Processed Successfully." with each row's event, amount, donation, status 3, reference and details, and the total.</summary>
        [Fact]
        public async Task PayAsync_AllFunded_ReturnsCreatedWithTheSummary()
        {
            var result = await Service().PayAsync(TwoRows());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DonorMessages.PaymentSucceeded, result.StatusMessage);
            Assert.Equal("Your Payment Has Been Processed Successfully.", result.StatusMessage);
            var summary = Assert.IsType<WishlistPayResult>(result.ResultData);
            Assert.Equal(150.25m, summary.TotalAmount);
            Assert.Collection(
                summary.Rows,
                row =>
                {
                    Assert.Equal(27, row.EventId);
                    Assert.Equal("Annual Retreat", row.EventName);
                    Assert.Equal("St Mary", row.OrganizationName);
                    Assert.Equal(100m, row.Amount);
                    Assert.Equal(501, row.DonationId);
                    Assert.Equal((int)PaymentStatus.Funded, row.PaymentStatusId);
                    Assert.Equal("STUB-1", row.ProviderReference);
                    Assert.Equal(DonorMessages.PaymentSucceeded, row.PaymentDetails);
                },
                row =>
                {
                    Assert.Equal(28, row.EventId);
                    Assert.Equal("Food Drive", row.EventName);
                    Assert.Equal("St Joseph", row.OrganizationName);
                    Assert.Equal(50.25m, row.Amount);
                    Assert.Equal(502, row.DonationId);
                    Assert.Equal((int)PaymentStatus.Funded, row.PaymentStatusId);
                    Assert.Equal("STUB-1", row.ProviderReference);
                    Assert.Equal(DonorMessages.PaymentSucceeded, row.PaymentDetails);
                });
        }

        /// <summary>Each row is created as a one-time donation of its event, amount and donor type, with the group only for a group donation.</summary>
        [Fact]
        public async Task PayAsync_CreatesOneTimeDonationsWithTheGroupOnlyForTypeTwo()
        {
            var input = TwoRows();
            input.Lines[0].GroupId = 17;
            input.Lines[1].DonorTypeId = DonationLimits.DonorTypeGroup;
            input.Lines[1].GroupId = 17;

            await Service().PayAsync(input);

            Assert.Collection(
                _giving.Creates,
                create =>
                {
                    Assert.Equal(27, create.EventId);
                    Assert.Null(create.OrganizationId);
                    Assert.Equal(100m, create.Amount);
                    Assert.Equal(GivingLimits.FrequencyOneTime, create.DonationFrequency);
                    Assert.Equal(DonationLimits.DonorTypeIndividual, create.DonorTypeId);
                    Assert.Null(create.GroupId);
                },
                create =>
                {
                    Assert.Equal(28, create.EventId);
                    Assert.Equal(50.25m, create.Amount);
                    Assert.Equal(GivingLimits.FrequencyOneTime, create.DonationFrequency);
                    Assert.Equal(DonationLimits.DonorTypeGroup, create.DonorTypeId);
                    Assert.Equal(17, create.GroupId);
                });
        }

        /// <summary>Each row is charged through ChargeAsync to the donor's Primary method of the organisation, with its saved donation and amount, and the answer is applied to that donation.</summary>
        [Fact]
        public async Task PayAsync_ChargesTheStoredMethodWithTheSavedDonation()
        {
            await Service().PayAsync(TwoRows());

            Assert.Equal([nameof(IPaymentGateway.ChargeAsync), nameof(IPaymentGateway.ChargeAsync)], _gateway.Methods);
            Assert.All(_methods.PrimaryQueries, query => Assert.Equal(1396, query.DonorId));
            Assert.Collection(
                _gateway.Charges,
                request =>
                {
                    Assert.Equal(501, request.DonationId);
                    Assert.Equal(100m, request.Amount);
                    Assert.Equal(1040, request.OrganizationId);
                    Assert.Equal("TOKEN-P", request.Method.Token);
                },
                request =>
                {
                    Assert.Equal(502, request.DonationId);
                    Assert.Equal(50.25m, request.Amount);
                    Assert.Equal(32, request.Method.PaymentMethodId);
                });
            Assert.Equal([501, 502], _payments.Applies.Select(apply => apply.DonationId));
            Assert.All(_payments.Applies, apply => Assert.Equal((int)PaymentStatus.Funded, apply.PaymentStatusId));
            Assert.All(_payments.Applies, apply => Assert.Equal("STUB-1", apply.ProviderReference));
        }

        /// <summary>Every row Rejected answers 422 "Your Payment Was Rejected." with the summary and the provider's reason as the row's details.</summary>
        [Fact]
        public async Task PayAsync_AllRejected_ReturnsUnprocessableWithTheReason()
        {
            _gateway.Answer = new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Rejected, ProviderReference = "STUB-2", FailedReason = "Insufficient Funds." };

            var result = await Service().PayAsync(TwoRows());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DonorMessages.PaymentRejected, result.StatusMessage);
            Assert.Equal("Your Payment Was Rejected.", result.StatusMessage);
            var summary = Assert.IsType<WishlistPayResult>(result.ResultData);
            Assert.All(summary.Rows, row =>
            {
                Assert.Equal((int)PaymentStatus.Rejected, row.PaymentStatusId);
                Assert.Equal("Insufficient Funds.", row.PaymentDetails);
                Assert.Equal("STUB-2", row.ProviderReference);
            });
            Assert.Equal(["Insufficient Funds.", "Insufficient Funds."], _payments.Applies.Select(apply => apply.FailedReason));
        }

        /// <summary>A rejection without a reason shows "Your Payment Was Rejected." as the row's details.</summary>
        [Fact]
        public async Task PayAsync_RejectedWithoutReason_ShowsTheRejectedText()
        {
            _gateway.Answer = new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Rejected, ProviderReference = "STUB-2", FailedReason = " " };

            var result = await Service().PayAsync(new WishlistPayDTO { Lines = [new WishlistPayLineDTO { EventId = 27, Amount = 10m }] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DonorMessages.PaymentRejected, Assert.Single(Assert.IsType<WishlistPayResult>(result.ResultData).Rows).PaymentDetails);
        }

        /// <summary>One row Funded and one Rejected answers 201 "Some Of Your Payments Were Not Successful." with each row's own status.</summary>
        [Fact]
        public async Task PayAsync_FundedAndRejected_ReturnsCreatedPartial()
        {
            _gateway.Answers.Enqueue(new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Funded, ProviderReference = "STUB-1" });
            _gateway.Answers.Enqueue(new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Rejected, ProviderReference = "STUB-2", FailedReason = "Card Expired." });

            var result = await Service().PayAsync(TwoRows());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DonorMessages.WishlistPaymentPartial, result.StatusMessage);
            Assert.Equal("Some Of Your Payments Were Not Successful.", result.StatusMessage);
            var rows = Assert.IsType<WishlistPayResult>(result.ResultData).Rows;
            Assert.Equal([(int)PaymentStatus.Funded, (int)PaymentStatus.Rejected], rows.Select(row => row.PaymentStatusId));
            Assert.Equal([DonorMessages.PaymentSucceeded, "Card Expired."], rows.Select(row => row.PaymentDetails));
        }

        /// <summary>Every row still Processing answers 201 "Your Payment Is Being Processed.".</summary>
        [Fact]
        public async Task PayAsync_AllProcessing_ReturnsCreatedProcessing()
        {
            _gateway.Answer = new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Processing, ProviderReference = "STUB-3" };

            var result = await Service().PayAsync(TwoRows());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DonorMessages.PaymentProcessing, result.StatusMessage);
            Assert.All(Assert.IsType<WishlistPayResult>(result.ResultData).Rows, row => Assert.Equal(DonorMessages.PaymentProcessing, row.PaymentDetails));
        }

        /// <summary>A row whose create is refused keeps donation 0, status Pending and "Failed to save record.", is not charged, and the answer is partial.</summary>
        [Fact]
        public async Task PayAsync_CreateRefusedForOneRow_KeepsItPendingAndAnswersPartial()
        {
            _giving.Outcomes.Enqueue((int)GivingOutcome.Done);
            _giving.Outcomes.Enqueue((int)GivingOutcome.Duplicate);

            var result = await Service().PayAsync(TwoRows());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DonorMessages.WishlistPaymentPartial, result.StatusMessage);
            var summary = Assert.IsType<WishlistPayResult>(result.ResultData);
            Assert.Equal(2, summary.Rows.Count);
            Assert.Equal((int)PaymentStatus.Funded, summary.Rows[0].PaymentStatusId);
            var refused = summary.Rows[1];
            Assert.Equal(0, refused.DonationId);
            Assert.Equal((int)PaymentStatus.Pending, refused.PaymentStatusId);
            Assert.Equal(7, refused.PaymentStatusId);
            Assert.Null(refused.ProviderReference);
            Assert.Equal(ErrorMessages.SaveFailed, refused.PaymentDetails);
            Assert.Equal("Failed to save record.", refused.PaymentDetails);
            Assert.Equal(501, Assert.Single(_gateway.Charges).DonationId);
            Assert.Single(_payments.Applies);
        }

        /// <summary>A row whose apply is refused keeps its donation, status Pending, no reference and "Failed to save record.", and the answer is partial.</summary>
        [Fact]
        public async Task PayAsync_ApplyRefusedForOneRow_KeepsItPendingAndAnswersPartial()
        {
            _payments.Outcomes.Enqueue((int)GivingOutcome.Done);
            _payments.Outcomes.Enqueue((int)GivingOutcome.InvalidState);

            var result = await Service().PayAsync(TwoRows());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DonorMessages.WishlistPaymentPartial, result.StatusMessage);
            var refused = Assert.IsType<WishlistPayResult>(result.ResultData).Rows[1];
            Assert.Equal(502, refused.DonationId);
            Assert.Equal((int)PaymentStatus.Pending, refused.PaymentStatusId);
            Assert.Null(refused.ProviderReference);
            Assert.Equal(ErrorMessages.SaveFailed, refused.PaymentDetails);
            Assert.Equal(2, _gateway.Charges.Count);
        }

        /// <summary>When no row could be saved, the answer is 500 "Failed to save record." with the summary, and nothing is charged.</summary>
        [Fact]
        public async Task PayAsync_CreateRefusedForEveryRow_ReturnsSaveFailed()
        {
            _giving.Outcomes.Enqueue((int)GivingOutcome.Duplicate);
            _giving.Outcomes.Enqueue((int)GivingOutcome.Duplicate);

            var result = await Service().PayAsync(TwoRows());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
            Assert.All(Assert.IsType<WishlistPayResult>(result.ResultData).Rows, row => Assert.Equal(0, row.DonationId));
            Assert.Empty(_gateway.Charges);
        }

        /// <summary>A failing gateway is a 500 without a summary.</summary>
        [Fact]
        public async Task PayAsync_GatewayThrows_ReturnsServiceUnavailable()
        {
            _gateway.Throws = true;

            var result = await Service().PayAsync(TwoRows());

            Assert.Equal(DonorErrorCodes.ServiceUnavailable, result.StatusCode);
            Assert.Equal(DonorMessages.PaymentProviderUnavailable, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_payments.Applies);
        }

        /// <summary>A failing read of the form is a 500 and nothing is created.</summary>
        [Fact]
        public async Task PayAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _giving.Throws = true;

            var result = await Service().PayAsync(TwoRows());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            AssertNothingCreated();
        }
    }
}
