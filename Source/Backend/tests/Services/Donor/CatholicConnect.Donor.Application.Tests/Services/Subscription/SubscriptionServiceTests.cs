namespace CatholicConnect.Donor.Application.Tests.Services.Subscription
{
    /// <summary>
    /// Tests for <see cref="SubscriptionService"/>: the lists, the histories (NotFound for another donor's organisation or group), the logo
    /// download from the organisation logo folder, Subscribe / Unsubscribe with the legacy texts (the value sent is the new value) and the
    /// exception paths.
    /// </summary>
    public class SubscriptionServiceTests
    {
        private readonly FakeSubscriptionRepository _repository = new();
        private readonly FakeFileHandler _files = new();
        private readonly FakePaymentGateway _gateway = new();
        private readonly FakeAcutisLogoClient _acutis = new();

        private SubscriptionService Service()
        {
            return new SubscriptionService(_repository, _files, _acutis, _gateway, new UserContextData { UserId = 21, OrganizationId = 1040, RoleId = (int)DonorRole.Donor }, NullLogger<SubscriptionService>.Instance);
        }

        [Fact]
        public async Task GetListAsync_Lists_ReturnsThem()
        {
            var result = await Service().GetListAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var lists = Assert.IsType<SubscriptionListResult>(result.ResultData);
            Assert.Single(lists.Organizations);
            Assert.Single(lists.Groups);
        }

        /// <summary>The card carries Paid; Donate needs the DMS access and the gateway's CanPay with the organisation's set-up.</summary>
        /// <param name="access">The organisation's DMS access.</param>
        /// <param name="ready">The gateway's answer.</param>
        /// <param name="canDonate">The expected CanDonate.</param>
        [Theory]
        [InlineData(true, true, true)]
        [InlineData(true, false, false)]
        [InlineData(false, true, false)]
        public async Task GetListAsync_Organization_CarriesPaidAndCanDonate(bool access, bool ready, bool canDonate)
        {
            _repository.HasDmsAccess = access;
            _gateway.Ready = ready;

            var result = await Service().GetListAsync();

            var organization = Assert.Single(Assert.IsType<SubscriptionListResult>(result.ResultData).Organizations);
            Assert.Equal(25m, organization.PaidAmount);
            Assert.Equal(canDonate, organization.CanDonate);
            Assert.Equal(access ? 55 : null, access ? _gateway.LastSetup!.ProviderOrganizationId : null);
        }

        [Fact]
        public async Task GetListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetListAsync()).StatusCode);
        }

        [Fact]
        public async Task GetOrganizationHistoryAsync_OwnOrganization_ReturnsIt()
        {
            _repository.History = new SubscriptionHistoryResult { ReferredBy = "EDV Super Admin" };

            var result = await Service().GetOrganizationHistoryAsync(1040);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("EDV Super Admin", Assert.IsType<SubscriptionHistoryResult>(result.ResultData).ReferredBy);
            Assert.Equal(1040, _repository.LastInput);
        }

        [Fact]
        public async Task GetHistories_NotTheCallersOwn_ReturnNotFound()
        {
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetOrganizationHistoryAsync(77)).StatusCode);
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetGroupHistoryAsync(77)).StatusCode);
        }

        [Fact]
        public async Task GetGroupHistoryAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetGroupHistoryAsync(9)).StatusCode);
        }

        [Fact]
        public async Task GetLogoAsync_StoredPng_ReturnsTheFile()
        {
            _repository.StoredFile = new SubscriptionLogoResult { FileName = "1040_a.png" };
            _files.Files[$"{DonorFilePaths.OrganizationLogoFolder}/1040_a.png"] = [1, 2];

            var result = await Service().GetLogoAsync(1040);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DonorFilePaths.PngContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetLogoAsync_GifAndJpeg_HaveTheirMediaType()
        {
            _files.Files[$"{DonorFilePaths.OrganizationLogoFolder}/1040_a.gif"] = [1];
            _files.Files[$"{DonorFilePaths.OrganizationLogoFolder}/1040_a.jpg"] = [1];

            _repository.StoredFile = new SubscriptionLogoResult { FileName = "1040_a.gif" };
            Assert.Equal(DonorFilePaths.GifContentType, Assert.IsType<FileDownloadResult>((await Service().GetLogoAsync(1040)).ResultData).ContentType);
            _repository.StoredFile = new SubscriptionLogoResult { FileName = "1040_a.jpg" };
            Assert.Equal(DonorFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>((await Service().GetLogoAsync(1040)).ResultData).ContentType);
        }

        [Fact]
        public async Task GetLogoAsync_AnotherOrganizationNoLogoOrMissingFile_ReturnsNotFound()
        {
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetLogoAsync(77)).StatusCode);
            _repository.StoredFile = new SubscriptionLogoResult();
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetLogoAsync(1040)).StatusCode);
            _repository.StoredFile = new SubscriptionLogoResult { FileName = "legacy.png" };
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetLogoAsync(1040)).StatusCode);
        }

        [Fact]
        public async Task GetLogoAsync_AcutisLogo_IsReturnedBeforeTheDonorFile()
        {
            _repository.StoredFile = new SubscriptionLogoResult { FileName = "1040_a.png", HasAcutisLogo = true };
            _files.Files[$"{DonorFilePaths.OrganizationLogoFolder}/1040_a.png"] = [1, 2];
            _acutis.Logo = new FileDownloadResult { Content = [9], ContentType = DonorFilePaths.JpegContentType };

            var result = await Service().GetLogoAsync(1040);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal([9], file.Content);
            Assert.Equal(DonorFilePaths.JpegContentType, file.ContentType);
        }

        [Fact]
        public async Task GetLogoAsync_NoAcutisLogo_DoesNotCallTheAcutisApi()
        {
            _repository.StoredFile = new SubscriptionLogoResult { FileName = "1040_a.png" };
            _files.Files[$"{DonorFilePaths.OrganizationLogoFolder}/1040_a.png"] = [1, 2];

            var result = await Service().GetLogoAsync(1040);

            Assert.Equal([1, 2], Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            Assert.Equal(0, _acutis.Calls);
        }

        [Fact]
        public async Task GetLogoAsync_AcutisLogoNotRead_FallsBackToTheDonorFile()
        {
            _repository.StoredFile = new SubscriptionLogoResult { FileName = "1040_a.png", HasAcutisLogo = true };
            _files.Files[$"{DonorFilePaths.OrganizationLogoFolder}/1040_a.png"] = [1, 2];

            var result = await Service().GetLogoAsync(1040);

            Assert.Equal([1, 2], Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            Assert.Equal(1, _acutis.Calls);
        }

        [Fact]
        public async Task GetLogoAsync_AcutisApiFails_FallsBackToTheDonorFile()
        {
            _repository.StoredFile = new SubscriptionLogoResult { FileName = "1040_a.png", HasAcutisLogo = true };
            _files.Files[$"{DonorFilePaths.OrganizationLogoFolder}/1040_a.png"] = [1, 2];
            _acutis.Failure = new HttpRequestException("down");

            var result = await Service().GetLogoAsync(1040);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([1, 2], Assert.IsType<FileDownloadResult>(result.ResultData).Content);
        }

        [Fact]
        public async Task GetLogoAsync_AcutisTimesOutAndNoDonorFile_ReturnsNotFound()
        {
            _repository.StoredFile = new SubscriptionLogoResult { HasAcutisLogo = true };
            _acutis.Failure = new TaskCanceledException("time-out");

            Assert.Equal(ErrorCodes.NotFound, (await Service().GetLogoAsync(1040)).StatusCode);
        }

        [Fact]
        public async Task GetLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetLogoAsync(1040)).StatusCode);
        }

        [Theory]
        [InlineData(true, DonorMessages.SubscribedSuccessfully)]
        [InlineData(false, DonorMessages.UnsubscribedSuccessfully)]
        public async Task SetOrganizationAsync_NewValue_ReturnsTheLegacyText(bool isSubscribed, string message)
        {
            var input = new OrganizationSubscriptionDTO { OrganizationId = 1040, IsSubscribed = isSubscribed };

            var result = await Service().SetOrganizationAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.LastInput);
        }

        [Fact]
        public async Task SetGroupAsync_NotAJoinedMember_ReturnsNotFound()
        {
            _repository.Outcome = (int)GroupOutcome.NotFound;

            var result = await Service().SetGroupAsync(new GroupSubscriptionDTO { GroupId = 77, IsSubscribed = false });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task SetGroupAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().SetGroupAsync(new GroupSubscriptionDTO { GroupId = 9 })).StatusCode);
        }
    }
}
