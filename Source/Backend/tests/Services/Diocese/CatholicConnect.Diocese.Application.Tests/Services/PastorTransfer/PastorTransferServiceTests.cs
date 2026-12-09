namespace CatholicConnect.Diocese.Application.Tests.Services.PastorTransfer
{
    /// <summary>
    /// Tests for <see cref="PastorTransferService"/> and <see cref="PastorTransferStatusMap"/>: every outcome of the Pastor Transfer page with its status code and message.
    /// </summary>
    public class PastorTransferServiceTests
    {
        private readonly FakePastorTransferRepository _repository = new();

        private PastorTransferService Service(UserContextData? user = null)
        {
            return new PastorTransferService(_repository, user ?? TestUsers.SignedIn(), NullLogger<PastorTransferService>.Instance);
        }

        private static PastorTransferDTO OneMove()
        {
            return new PastorTransferDTO { Moves = [new PastorTransferMoveDTO { UserId = 4, TargetParishId = 9, TargetRoleId = PriestLimits.PastorRoleId }] };
        }

        [Fact]
        public async Task GetPastorListAsync_SignedIn_ReturnsThePageAsGiven()
        {
            var result = await Service().GetPastorListAsync(new PastorTransferQueryDTO { PageNumber = 3, PageSize = 25 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<PastorTransferSummaryResult>>(result.ResultData);
            Assert.Equal(3, page.PageNumber);
            Assert.Equal(25, page.PageSize);
        }

        [Fact]
        public async Task GetPastorListAsync_RowWithAPosting_GetsTheTimeInPostText()
        {
            _repository.Rows = [new PastorTransferSummaryResult { Id = 1, DateFrom = DateTime.UtcNow.AddYears(-2).AddDays(-3) }];

            var result = await Service().GetPastorListAsync(new PastorTransferQueryDTO());

            var page = Assert.IsType<PagedResult<PastorTransferSummaryResult>>(result.ResultData);
            Assert.False(string.IsNullOrWhiteSpace(page.Items[0].YearsInPost));
            Assert.Contains("2", page.Items[0].YearsInPost, StringComparison.Ordinal);
        }

        [Fact]
        public async Task GetPastorListAsync_ParishPriestFlag_IsKeptAsRead()
        {
            _repository.Rows = [new PastorTransferSummaryResult { Id = 1, RoleId = PriestLimits.PastorRoleId, IsParishPriest = true }, new PastorTransferSummaryResult { Id = 2, RoleId = PriestLimits.PastorRoleId }];

            var result = await Service().GetPastorListAsync(new PastorTransferQueryDTO());

            var page = Assert.IsType<PagedResult<PastorTransferSummaryResult>>(result.ResultData);
            Assert.True(page.Items[0].IsParishPriest);
            Assert.False(page.Items[1].IsParishPriest);
        }

        [Fact]
        public async Task GetPastorListAsync_RowWithoutAPosting_HasAnEmptyTimeInPostText()
        {
            _repository.Rows = [new PastorTransferSummaryResult { Id = 1, DateFrom = null }];

            var result = await Service().GetPastorListAsync(new PastorTransferQueryDTO());

            var page = Assert.IsType<PagedResult<PastorTransferSummaryResult>>(result.ResultData);
            Assert.Equal(string.Empty, page.Items[0].YearsInPost);
        }

        [Fact]
        public async Task GetPastorListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetPastorListAsync(new PastorTransferQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetPastorListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPastorListAsync(new PastorTransferQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetParishListAsync_SignedIn_ReturnsTheParishes()
        {
            _repository.Parishes = [new PastorTransferParishResult { Id = 1, Name = "St Mary", City = "Pune" }];

            var result = await Service().GetParishListAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Parishes, result.ResultData);
        }

        [Fact]
        public async Task GetParishListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetParishListAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetParishListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetParishListAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetClusterListAsync_SignedIn_ReturnsTheClusters()
        {
            _repository.Clusters = [new PastorTransferClusterResult { Id = 2, Name = "North Cluster", MainParishId = 1, MainParishName = "St Mary" }];

            var result = await Service().GetClusterListAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Clusters, result.ResultData);
        }

        [Fact]
        public async Task GetClusterListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetClusterListAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetClusterListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetClusterListAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task TransferPastorsAsync_PeopleMoved_ReturnsSuccessWithTheCountAndPassesTheMoves()
        {
            _repository.Outcome = new PastorTransferOutcomeResult { Result = 3 };
            var input = OneMove();

            var result = await Service().TransferPastorsAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DioceseMessages.TransferSucceeded, result.StatusMessage);
            Assert.Equal(3, result.ResultData);
            Assert.Same(input.Moves, _repository.LastMoves);
        }

        [Fact]
        public async Task TransferPastorsAsync_AsOneOfThePastors_PassesTheFlagAsGiven()
        {
            _repository.Outcome = new PastorTransferOutcomeResult { Result = 1 };
            var input = new PastorTransferDTO { Moves = [new PastorTransferMoveDTO { UserId = 4, TargetParishId = 9, TargetRoleId = PriestLimits.PastorRoleId, AsParishPriest = false }] };

            var result = await Service().TransferPastorsAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.False(Assert.Single(_repository.LastMoves!).AsParishPriest);
        }

        [Fact]
        public void PastorTransferMoveDTO_AsParishPriest_DefaultsToTrue()
        {
            Assert.True(new PastorTransferMoveDTO().AsParishPriest);
        }

        [Fact]
        public async Task TransferPastorsAsync_EveryoneAlreadyInPlace_ReturnsSuccessWithTheNoChangesMessage()
        {
            _repository.Outcome = new PastorTransferOutcomeResult { Result = 0 };

            var result = await Service().TransferPastorsAsync(OneMove());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DioceseMessages.TransferNoChanges, result.StatusMessage);
            Assert.Equal(0, result.ResultData);
        }

        [Fact]
        public async Task TransferPastorsAsync_NoUser_ReturnsUnAuthorizedWithoutTransferring()
        {
            var result = await Service(TestUsers.Anonymous()).TransferPastorsAsync(OneMove());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task TransferPastorsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().TransferPastorsAsync(OneMove());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(PastorTransferStatus.RoleInvalid, ErrorCodes.UnprocessableEntity)]
        [InlineData(PastorTransferStatus.ParishInvalid, ErrorCodes.UnprocessableEntity)]
        [InlineData(PastorTransferStatus.PastorConflict, ErrorCodes.UnprocessableEntity)]
        [InlineData(PastorTransferStatus.NoMoves, ErrorCodes.UnprocessableEntity)]
        [InlineData(PastorTransferStatus.ClusterInvalid, ErrorCodes.UnprocessableEntity)]
        [InlineData(PastorTransferStatus.Collided, ErrorCodes.Conflict)]
        public async Task TransferPastorsAsync_RefusedCode_MapsToItsStatusAndNoData(PastorTransferStatus code, int expectedStatus)
        {
            _repository.Outcome = new PastorTransferOutcomeResult { Result = (int)code };

            var result = await Service().TransferPastorsAsync(OneMove());

            Assert.Equal(expectedStatus, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task TransferPastorsAsync_PersonInvalid_NamesThePersonInTheMessage()
        {
            _repository.Outcome = new PastorTransferOutcomeResult { Result = (int)PastorTransferStatus.PersonInvalid, ErrorUserId = 42 };

            var result = await Service().TransferPastorsAsync(OneMove());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(string.Format(CultureInfo.InvariantCulture, DioceseMessages.TransferPersonInvalid, 42), result.StatusMessage);
            Assert.Contains("42", result.StatusMessage, StringComparison.Ordinal);
        }

        [Fact]
        public async Task TransferPastorsAsync_PersonRepeated_NamesThePersonInTheMessage()
        {
            _repository.Outcome = new PastorTransferOutcomeResult { Result = (int)PastorTransferStatus.PersonRepeated, ErrorUserId = 7 };

            var result = await Service().TransferPastorsAsync(OneMove());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(string.Format(CultureInfo.InvariantCulture, DioceseMessages.TransferPersonRepeated, 7), result.StatusMessage);
        }

        [Fact]
        public async Task TransferPastorsAsync_UnknownNegativeCode_ReturnsInternalServerError()
        {
            _repository.Outcome = new PastorTransferOutcomeResult { Result = -123 };

            var result = await Service().TransferPastorsAsync(OneMove());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public void StatusMap_NullOutcome_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => PastorTransferStatusMap.Describe(null!));
        }

        [Fact]
        public void StatusMessages_AreTitleCaseSentencesEndingWithAPeriod()
        {
            string[] messages = [DioceseMessages.TransferSucceeded, DioceseMessages.TransferNoChanges, DioceseMessages.TransferRoleInvalid, DioceseMessages.TransferParishInvalid, DioceseMessages.TransferPastorConflict, DioceseMessages.TransferNoMoves, DioceseMessages.TransferCollided];

            Assert.All(messages, message => Assert.EndsWith(".", message, StringComparison.Ordinal));
        }
    }
}
