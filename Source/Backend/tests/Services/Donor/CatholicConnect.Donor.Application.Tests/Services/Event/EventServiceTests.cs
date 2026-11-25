namespace CatholicConnect.Donor.Application.Tests.Services.Event
{
    /// <summary>
    /// Tests for <see cref="EventService"/>: every outcome of the event procedure with its exact status and message (an event of another
    /// organisation answers NotFound, as an unknown one), the image store and download under the service file root (server-generated name, the
    /// new file deleted when the image is not recorded, the file deleted only after the row), and the exception paths.
    /// </summary>
    public class EventServiceTests
    {
        private readonly FakeEventRepository _repository = new();
        private readonly FakeFileHandler _files = new();

        private EventService Service()
        {
            return new EventService(_repository, _files, new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = 2 }, NullLogger<EventService>.Instance);
        }

        [Fact]
        public async Task GetListAsync_Page_ReturnsIt()
        {
            var query = new EventQueryDTO { StatusId = 3 };

            var result = await Service().GetListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(1, Assert.IsType<PagedResult<EventListResult>>(result.ResultData).TotalCount);
            Assert.Same(query, _repository.LastInput);
        }

        [Fact]
        public async Task GetListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetListAsync(new EventQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_Known_ReturnsIt()
        {
            _repository.Event = new EventDetailResult { EventId = 66, Items = [new EventItemResult { ItemId = 5 }] };

            var result = await Service().GetByIdAsync(66);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(66, Assert.IsType<EventDetailResult>(result.ResultData).EventId);
        }

        [Fact]
        public async Task GetByIdAsync_AnotherOrganizationsEvent_ReturnsNotFound()
        {
            var result = await Service().GetByIdAsync(66);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetPickerAsync_PassesTheSwitch()
        {
            var result = await Service().GetPickerAsync(true);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.True(Assert.Single(Assert.IsType<List<EventPickerResult>>(result.ResultData)).IsDeleted);
        }

        [Fact]
        public async Task GetDateRangeAsync_Events_ReturnsTheRange()
        {
            _repository.DateRange = new ListDateRangeResult { DateFrom = new DateTime(2024, 2, 21, 0, 0, 0, DateTimeKind.Unspecified), DateTo = new DateTime(2024, 5, 6, 0, 0, 0, DateTimeKind.Unspecified) };

            var result = await Service().GetDateRangeAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var range = Assert.IsType<ListDateRangeResult>(result.ResultData);
            Assert.Equal(new DateTime(2024, 2, 21, 0, 0, 0, DateTimeKind.Unspecified), range.DateFrom);
            Assert.Equal(new DateTime(2024, 5, 6, 0, 0, 0, DateTimeKind.Unspecified), range.DateTo);
        }

        [Fact]
        public async Task GetDateRangeAsync_NoEvent_ReturnsSuccessWithNullDates()
        {
            var result = await Service().GetDateRangeAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var range = Assert.IsType<ListDateRangeResult>(result.ResultData);
            Assert.Null(range.DateFrom);
            Assert.Null(range.DateTo);
        }

        [Fact]
        public async Task GetDateRangeAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDateRangeAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task CreateAsync_Done_ReturnsCreatedWithTheId()
        {
            var result = await Service().CreateAsync(new EventCreateDTO { EventName = "Feast" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(73, Assert.IsType<EventSaveResult>(result.ResultData).EventId);
        }

        [Theory]
        [InlineData(DonationOutcome.NameInUse, ErrorCodes.Conflict, DonorMessages.EventNameInUse)]
        [InlineData(DonationOutcome.InvalidReference, ErrorCodes.UnprocessableEntity, DonorMessages.EventItemsInvalid)]
        [InlineData(DonationOutcome.ImageLimit, ErrorCodes.UnprocessableEntity, DonorMessages.EventImageLimit)]
        public async Task CreateAsync_Refused_MapsTheOutcome(DonationOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().CreateAsync(new EventCreateDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CreateAsync_UnknownOutcome_ReturnsInternalServerError()
        {
            _repository.Outcome = 99;

            var result = await Service().CreateAsync(new EventCreateDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task CreateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CreateAsync(new EventCreateDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(DonationOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(DonationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DonationOutcome.NameInUse, ErrorCodes.Conflict, DonorMessages.EventNameInUse)]
        [InlineData(DonationOutcome.InvalidReference, ErrorCodes.UnprocessableEntity, DonorMessages.EventItemsInvalid)]
        public async Task UpdateAsync_Outcome_MapsToStatusAndMessage(DonationOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().UpdateAsync(new EventUpdateDTO { EventId = 66 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(DonationOutcome.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(DonationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task DeleteAsync_Outcome_MapsToStatusAndMessage(DonationOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().DeleteAsync(66);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(66, _repository.LastInput);
        }

        [Fact]
        public async Task UploadImageAsync_Saved_StoresAServerNameAndKeepsTheFile()
        {
            var result = await Service().UploadImageAsync(new EventImageDTO { EventId = 66, File = TestFiles.Png("../../evil name.PNG") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, Assert.IsType<EventImageSaveResult>(result.ResultData).EventImageId);
            Assert.Matches("^66_[0-9a-f]{32}\\.png$", _repository.SavedFileName);
            Assert.True(_files.Files.ContainsKey($"{DonorFilePaths.EventImageFolder}/{_repository.SavedFileName}"));
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(DonationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DonationOutcome.ImageLimit, ErrorCodes.UnprocessableEntity, DonorMessages.EventImageLimit)]
        public async Task UploadImageAsync_Refused_DeletesTheNewFile(DonationOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().UploadImageAsync(new EventImageDTO { EventId = 66, File = TestFiles.Png() });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([$"{DonorFilePaths.EventImageFolder}/{_repository.SavedFileName}"], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadImageAsync_NoFile_ReturnsBadRequest()
        {
            var result = await Service().UploadImageAsync(new EventImageDTO { EventId = 66 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DonorMessages.ImageRequired, result.StatusMessage);
        }

        [Fact]
        public async Task UploadImageAsync_RepositoryThrows_ReturnsInternalServerErrorAndDeletesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().UploadImageAsync(new EventImageDTO { EventId = 66, File = TestFiles.Png() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task GetImageAsync_StoredFile_ReturnsItWithItsMediaType()
        {
            _repository.StoredFile = new StoredFileResult { FileName = "66_a.jpg" };
            _files.Files[$"{DonorFilePaths.EventImageFolder}/66_a.jpg"] = [1, 2];

            var result = await Service().GetImageAsync(66, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(DonorFilePaths.JpegContentType, file.ContentType);
            Assert.Equal([1, 2], file.Content);
        }

        [Fact]
        public async Task GetImageAsync_PngFile_IsServedAsPng()
        {
            _repository.StoredFile = new StoredFileResult { FileName = "66_a.png" };
            _files.Files[$"{DonorFilePaths.EventImageFolder}/66_a.png"] = [1];

            var result = await Service().GetImageAsync(66, 9);

            Assert.Equal(DonorFilePaths.PngContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetImageAsync_UnknownImageOrMissingFile_ReturnsNotFound()
        {
            var unknown = await Service().GetImageAsync(66, 9);
            _repository.StoredFile = new StoredFileResult { FileName = "66_gone.png" };
            var missing = await Service().GetImageAsync(66, 9);

            Assert.Equal(ErrorCodes.NotFound, unknown.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
        }

        [Fact]
        public async Task DeleteImageAsync_Done_DeletesTheFileAfterTheRow()
        {
            _repository.DeletedFileName = "66_a.png";
            _files.Files[$"{DonorFilePaths.EventImageFolder}/66_a.png"] = [1];

            var result = await Service().DeleteImageAsync(66, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([$"{DonorFilePaths.EventImageFolder}/66_a.png"], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteImageAsync_NotFound_DeletesNoFile()
        {
            _repository.Outcome = (int)DonationOutcome.NotFound;

            var result = await Service().DeleteImageAsync(66, 9);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }
    }
}
