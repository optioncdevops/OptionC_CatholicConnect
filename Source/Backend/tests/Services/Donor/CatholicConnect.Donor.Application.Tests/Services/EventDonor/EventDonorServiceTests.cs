namespace CatholicConnect.Donor.Application.Tests.Services.EventDonor
{
    /// <summary>
    /// Tests of EventDonorService: the cards (CanPay from the gateway for each card's organisation and set-up), the details (an event the caller
    /// may not see 404; CanPay for a donor, never for the read-only Admin), the image (found, unknown, missing file, PNG and JPEG media types) and
    /// a 500 for every failure. Nothing of the payment set-up is decided by the browser.
    /// </summary>
    public class EventDonorServiceTests
    {
        private readonly FakeEventDonorRepository _repository = new();

        private readonly FakePaymentGateway _gateway = new();

        private readonly FakeFileHandler _files = new();

        /// <summary>Builds the service as a user of the given role (default Donor 1396 of organisation 1040).</summary>
        /// <param name="role">The role.</param>
        /// <returns>The service.</returns>
        private EventDonorService Service(DonorRole role = DonorRole.Donor)
        {
            return new EventDonorService(_repository, _gateway, _files, new UserContextData { UserId = 1396, OrganizationId = 1040, RoleId = (int)role }, NullLogger<EventDonorService>.Instance);
        }

        /// <summary>The cards answer 200 with CanPay from the gateway per organisation, the gateway asked with each card's set-up.</summary>
        [Fact]
        public async Task GetEventsAsync_SetsCanPayFromTheGateway()
        {
            _gateway.UnreadyOrganizations.Add(1041);
            _repository.Page = new PagedResult<DonorEventCardResult>
            {
                Items =
                [
                    new DonorEventCardResult { EventId = 27, OrganizationId = 1040, ProviderOrganizationId = 55, ProviderUserId = 66 },
                    new DonorEventCardResult { EventId = 28, OrganizationId = 1041, ProviderOrganizationId = 56, CanPay = true }
                ],
                TotalCount = 2
            };
            var query = new EventDonorQueryDTO { StatusId = 2 };

            var result = await Service().GetEventsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<DonorEventCardResult>>(result.ResultData);
            Assert.True(page.Items[0].CanPay);
            Assert.False(page.Items[1].CanPay);
            Assert.Equal(2, _gateway.Setups.Count);
            Assert.Equal(55, _gateway.Setups[0].ProviderOrganizationId);
            Assert.Equal(66, _gateway.Setups[0].ProviderUserId);
            Assert.Same(query, _repository.LastInput);
        }

        /// <summary>The cards carry IsInWishlist and WishlistId of the procedure unchanged (a listed event true and its row id, an unlisted one false and 0).</summary>
        [Fact]
        public async Task GetEventsAsync_PassesIsInWishlistAndWishlistIdOn()
        {
            _repository.Page = new PagedResult<DonorEventCardResult>
            {
                Items = [new DonorEventCardResult { EventId = 44, OrganizationId = 1040, IsInWishlist = true, WishlistId = 97 }, new DonorEventCardResult { EventId = 67, OrganizationId = 1040 }],
                TotalCount = 2
            };

            var result = await Service().GetEventsAsync(new EventDonorQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var page = Assert.IsType<PagedResult<DonorEventCardResult>>(result.ResultData);
            Assert.True(page.Items[0].IsInWishlist);
            Assert.Equal(97, page.Items[0].WishlistId);
            Assert.False(page.Items[1].IsInWishlist);
            Assert.Equal(0, page.Items[1].WishlistId);
        }

        /// <summary>A failed read of the cards is a 500 with no data.</summary>
        [Fact]
        public async Task GetEventsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEventsAsync(new EventDonorQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>An event the caller may not see (another organisation, deleted, not fund-raising) is a 404 with no data.</summary>
        [Fact]
        public async Task GetEventDetailsAsync_NotVisible_ReturnsNotFound()
        {
            _repository.Detail = null;

            var result = await Service().GetEventDetailsAsync(new EventDonorKeyDTO { EventId = 27 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_gateway.Setups);
        }

        /// <summary>The details answer 200; Donate is offered to a donor when the gateway says yes, never to the read-only Admin.</summary>
        /// <param name="role">The caller's role.</param>
        /// <param name="ready">The gateway's answer.</param>
        /// <param name="canPay">The expected CanPay.</param>
        [Theory]
        [InlineData(DonorRole.Donor, true, true)]
        [InlineData(DonorRole.Donor, false, false)]
        [InlineData(DonorRole.Admin, true, false)]
        public async Task GetEventDetailsAsync_Visible_SetsCanPayByRole(DonorRole role, bool ready, bool canPay)
        {
            _gateway.Ready = ready;
            _repository.Detail = new DonorEventDetailResult { EventId = 27, OrganizationId = 1040, DonorCount = 3, Images = [new DonorEventImageResult { EventImageId = 4, SortOrder = 1 }] };

            var result = await Service(role).GetEventDetailsAsync(new EventDonorKeyDTO { EventId = 27 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var detail = Assert.IsType<DonorEventDetailResult>(result.ResultData);
            Assert.Equal(canPay, detail.CanPay);
            Assert.Single(detail.Images);
        }

        /// <summary>The details carry IsInWishlist and WishlistId of the procedure unchanged (a listed event true and its row id, an unlisted one false and 0).</summary>
        /// <param name="isInWishlist">The value the procedure answers.</param>
        /// <param name="wishlistId">The wishlist row id the procedure answers.</param>
        [Theory]
        [InlineData(true, 97)]
        [InlineData(false, 0)]
        public async Task GetEventDetailsAsync_Visible_PassesIsInWishlistOn(bool isInWishlist, int wishlistId)
        {
            _repository.Detail = new DonorEventDetailResult { EventId = 44, OrganizationId = 1040, IsInWishlist = isInWishlist, WishlistId = wishlistId };

            var result = await Service().GetEventDetailsAsync(new EventDonorKeyDTO { EventId = 44 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var detail = Assert.IsType<DonorEventDetailResult>(result.ResultData);
            Assert.Equal(isInWishlist, detail.IsInWishlist);
            Assert.Equal(wishlistId, detail.WishlistId);
        }

        /// <summary>A failed details read is a 500.</summary>
        [Fact]
        public async Task GetEventDetailsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEventDetailsAsync(new EventDonorKeyDTO { EventId = 27 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>A stored image is answered as a file with the media type of its extension.</summary>
        /// <param name="fileName">The stored name.</param>
        /// <param name="contentType">The expected media type.</param>
        [Theory]
        [InlineData("27_a.png", "image/png")]
        [InlineData("27_b.jpg", "image/jpeg")]
        public async Task GetImageAsync_Stored_ReturnsTheFile(string fileName, string contentType)
        {
            _repository.FileName = fileName;
            _files.Files[$"{DonorFilePaths.EventImageFolder}/{fileName}"] = [1, 2, 3];

            var result = await Service().GetImageAsync(new EventDonorImageDTO { EventId = 27, ImageId = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal([1, 2, 3], file.Content);
        }

        /// <summary>An image the caller may not see, and an image whose file is missing, are 404.</summary>
        /// <param name="fileName">The stored name, or null.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("27_missing.png")]
        public async Task GetImageAsync_UnknownOrMissing_ReturnsNotFound(string? fileName)
        {
            _repository.FileName = fileName;

            var result = await Service().GetImageAsync(new EventDonorImageDTO { EventId = 27, ImageId = 4 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A failed image read is a 500.</summary>
        [Fact]
        public async Task GetImageAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetImageAsync(new EventDonorImageDTO { EventId = 27, ImageId = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
