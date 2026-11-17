namespace CatholicConnect.Donor.Application.Tests.Services.Donation
{
    /// <summary>
    /// Tests of DonationService: the lists, the history total, the 404 of another organisation's donor or group, and the cheque outcomes (only a
    /// Submitted cheque changes: 422).
    /// </summary>
    public class DonationServiceTests
    {
        private readonly FakeDonationRepository _repository = new();

        private DonationService Service()
        {
            return new DonationService(_repository, new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = 2 }, NullLogger<DonationService>.Instance);
        }

        /// <summary>The three lists pass the query and answer the page with its total.</summary>
        [Fact]
        public async Task Lists_ReturnThePageWithTheTotal()
        {
            var query = new DonationQueryDTO { DonorTypeId = 1 };

            var online = await Service().GetOnlineAsync(query);
            Assert.Same(query, _repository.LastInput);
            var inHand = await Service().GetInHandAsync(query);
            var cheques = await Service().GetChequesAsync(query);

            Assert.Equal(8.20m, Assert.IsType<DonationPagedResult<OnlineDonationResult>>(online.ResultData).TotalAmount);
            Assert.Equal(50m, Assert.IsType<DonationPagedResult<InHandDonationResult>>(inHand.ResultData).TotalAmount);
            Assert.Equal(ErrorCodes.Success, cheques.StatusCode);
        }

        /// <summary>A list failure is a 500.</summary>
        [Fact]
        public async Task Lists_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetOnlineAsync(new DonationQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetChequesAsync(new DonationQueryDTO())).StatusCode);
        }

        /// <summary>The history Grand Total is the decimal sum of the rows (no float drift).</summary>
        [Fact]
        public async Task GetOnlineHistoryAsync_SumsTheAmounts()
        {
            _repository.History = [new OnlineHistoryItemResult { Amount = 0.10m }, new OnlineHistoryItemResult { Amount = 0.20m }, new OnlineHistoryItemResult { Amount = 1.50m }];

            var result = await Service().GetOnlineHistoryAsync(new DonationHistoryQueryDTO { DonorId = 1273, EventId = 0 });

            var history = Assert.IsType<OnlineHistoryResult>(result.ResultData);
            Assert.Equal(1.80m, history.TotalAmount);
            Assert.Equal(3, history.Items.Count);
        }

        /// <summary>The single donor view of a member.</summary>
        [Fact]
        public async Task GetDonorDonationsAsync_Member_ReturnsTheView()
        {
            _repository.DonorView = new DonorDonationsResult { Donor = new DonationDonorResult { UserId = 1396, PhysicalStateName = string.Empty } };

            var result = await Service().GetDonorDonationsAsync(new DonorDonationQueryDTO { DonorId = 1396 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1396, Assert.IsType<DonorDonationsResult>(result.ResultData).Donor.UserId);
        }

        /// <summary>Another organisation's donor and group answer 404.</summary>
        [Fact]
        public async Task Views_AnotherOrganization_ReturnNotFound()
        {
            var donor = await Service().GetDonorDonationsAsync(new DonorDonationQueryDTO { DonorId = 9999 });
            var group = await Service().GetGroupDonationsAsync(new GroupDonationQueryDTO { GroupId = 9999 });

            Assert.Equal(ErrorCodes.NotFound, donor.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, donor.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, group.StatusCode);
        }

        /// <summary>The group donations of a group of the organisation.</summary>
        [Fact]
        public async Task GetGroupDonationsAsync_Known_ReturnsThePage()
        {
            _repository.GroupPage = new DonationPagedResult<DonationRowResult> { Items = [new DonationRowResult { GroupId = 17 }], TotalCount = 1, TotalAmount = 2m };

            var result = await Service().GetGroupDonationsAsync(new GroupDonationQueryDTO { GroupId = 17 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(2m, Assert.IsType<DonationPagedResult<DonationRowResult>>(result.ResultData).TotalAmount);
        }

        /// <summary>An approve and a reject answer the legacy texts.</summary>
        /// <param name="approve">The decision.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData(true, DonorMessages.ChequeApproved)]
        [InlineData(false, DonorMessages.ChequeRejected)]
        public async Task SetChequeStatusAsync_Done_ReturnsTheLegacyText(bool approve, string message)
        {
            var input = new ChequeStatusDTO { ChequeId = 5, Approve = approve, Reason = approve ? null : "Signature missing" };

            var result = await Service().SetChequeStatusAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.LastInput);
        }

        /// <summary>A cheque that is not Submitted answers 422; another organisation's cheque 404.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData(DonationOutcome.InvalidState, ErrorCodes.UnprocessableEntity, DonorMessages.ChequeNotSubmitted)]
        [InlineData(DonationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DonationOutcome.InvalidReference, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SetChequeStatusAsync_Refused_MapsTheOutcome(DonationOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().SetChequeStatusAsync(new ChequeStatusDTO { ChequeId = 5, Approve = true });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A failure of the change is a 500.</summary>
        [Fact]
        public async Task SetChequeStatusAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().SetChequeStatusAsync(new ChequeStatusDTO { ChequeId = 5, Approve = true })).StatusCode);
        }
    }
}
