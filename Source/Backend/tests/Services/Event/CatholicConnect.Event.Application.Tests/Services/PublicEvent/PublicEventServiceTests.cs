namespace CatholicConnect.Event.Application.Tests.Services.PublicEvent
{
    /// <summary>
    /// Tests for <see cref="PublicEventService"/>: the anonymous reads of the public portal (find events, the event page, the tickets, the price preview with its
    /// codes, the registration form, the public images by kind and folder, the countries and states), the not-public answers and the exception paths.
    /// </summary>
    public class PublicEventServiceTests
    {
        private readonly FakePublicEventRepository _repository = new();
        private readonly FakeSupportDataRepository _supportData = new();
        private readonly FakeFileHandler _files = new();

        private PublicEventService Service()
        {
            return new PublicEventService(_repository, _supportData, _files, new FakePublicLinkProtector(), NullLogger<PublicEventService>.Instance);
        }

        [Fact]
        public async Task ResolveLinkAsync_ValidToken_ReturnsTheEventId()
        {
            var result = await Service().ResolveLinkAsync("token42");

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(42, Assert.IsType<PublicLinkResult>(result.ResultData).EventId);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-a-token")]
        public async Task ResolveLinkAsync_InvalidToken_ReturnsNotFound(string token)
        {
            var result = await Service().ResolveLinkAsync(token);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetEventListAsync_EventsOnThePage_EachGetsTheEncryptedLinkToken()
        {
            _repository.Page = new PagedResult<PublicEventListResult> { Items = [new PublicEventListResult { Id = 7 }, new PublicEventListResult { Id = 12 }] };

            var result = await Service().GetEventListAsync(new PublicEventQueryDTO());

            var page = Assert.IsType<PagedResult<PublicEventListResult>>(result.ResultData);
            Assert.Equal(["token7", "token12"], page.Items.Select(item => item.LinkToken));
        }

        [Fact]
        public async Task GetEventListAsync_AnyQuery_ReturnsThePage()
        {
            var query = new PublicEventQueryDTO { Search = "Fe" };

            var result = await Service().GetEventListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetEventListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEventListAsync(new PublicEventQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetEventAsync_PublicEvent_ReturnsTheEvent()
        {
            var result = await Service().GetEventAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Event, result.ResultData);
        }

        [Fact]
        public async Task GetEventAsync_NotPublicOrException_ReturnsNotFoundOrInternalServerError()
        {
            _repository.Event = null;
            var missing = await Service().GetEventAsync(5);
            _repository.Throws = true;
            var failed = await Service().GetEventAsync(5);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task GetTicketsAsync_PublicEvent_ReturnsTheTickets()
        {
            var result = await Service().GetTicketsAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Tickets, result.ResultData);
        }

        [Fact]
        public async Task GetTicketsAsync_NotPublicOrException_ReturnsNotFoundOrInternalServerError()
        {
            _repository.Tickets = null;
            var missing = await Service().GetTicketsAsync(5);
            _repository.Throws = true;
            var failed = await Service().GetTicketsAsync(5);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task GetPricePreviewAsync_Priced_ReturnsThePreview()
        {
            var query = new PricePreviewQueryDTO { EventId = 5, TicketId = 7, Quantity = 3 };

            var result = await Service().GetPricePreviewAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Preview, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-14, ErrorCodes.UnprocessableEntity, EventMessages.PreviewQuantityOutsideOrder)]
        public async Task GetPricePreviewAsync_ProcedureRefuses_MapsTheCode(int code, int status, string message)
        {
            _repository.Preview = new PricePreviewResult { Result = code };

            var result = await Service().GetPricePreviewAsync(new PricePreviewQueryDTO { EventId = 5, TicketId = 7, Quantity = 3 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetPricePreviewAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPricePreviewAsync(new PricePreviewQueryDTO { EventId = 5, TicketId = 7, Quantity = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetRegistrationFormAsync_PublicEvent_ReturnsTheForm()
        {
            var result = await Service().GetRegistrationFormAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Form, result.ResultData);
        }

        [Fact]
        public async Task GetRegistrationFormAsync_NotPublicOrException_ReturnsNotFoundOrInternalServerError()
        {
            _repository.Form = null;
            var missing = await Service().GetRegistrationFormAsync(5);
            _repository.Throws = true;
            var failed = await Service().GetRegistrationFormAsync(5);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Theory]
        [InlineData(PublicFileKind.Image, EventFilePaths.ImageFolder)]
        [InlineData(PublicFileKind.OrganizerLogo, EventFilePaths.LogoFolder)]
        [InlineData(PublicFileKind.Speaker, EventFilePaths.SpeakerLogoFolder)]
        [InlineData(PublicFileKind.Sponsor, EventFilePaths.SponsorLogoFolder)]
        [InlineData(PublicFileKind.Photo, EventFilePaths.GalleryFolder)]
        public async Task GetEventFileAsync_EachKind_ReadsTheFolderOfTheKind(PublicFileKind kind, string folder)
        {
            _files.Files[$"{folder}/a.png"] = [1, 2, 3];

            var result = await Service().GetEventFileAsync(5, kind, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal([1, 2, 3], file.Content);
            Assert.Equal(EventFilePaths.PngContentType, file.ContentType);
            Assert.Equal(kind, _repository.ReceivedKind);
        }

        [Fact]
        public async Task GetEventFileAsync_GifName_AnswersTheGifContentType()
        {
            _repository.FileName = "a.gif";
            _files.Files[$"{EventFilePaths.GalleryFolder}/a.gif"] = [9];

            var result = await Service().GetEventFileAsync(5, PublicFileKind.Photo, 9);

            Assert.Equal(EventFilePaths.GifContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetEventFileAsync_JpegName_AnswersTheJpegContentType()
        {
            _repository.FileName = "a.jpg";
            _files.Files[$"{EventFilePaths.GalleryFolder}/a.jpg"] = [9];

            var result = await Service().GetEventFileAsync(5, PublicFileKind.Photo, 9);

            Assert.Equal(EventFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetEventFileAsync_UnknownKind_ReturnsNotFoundWithoutReading()
        {
            var result = await Service().GetEventFileAsync(5, (PublicFileKind)9, 9);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetEventFileAsync_NoRowOrFileMissing_ReturnsNotFound()
        {
            _repository.FileName = null;
            var noRow = await Service().GetEventFileAsync(5, PublicFileKind.Image, 9);
            _repository.FileName = "gone.png";
            var noFile = await Service().GetEventFileAsync(5, PublicFileKind.Image, 9);

            Assert.Equal(ErrorCodes.NotFound, noRow.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, noFile.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, noFile.StatusMessage);
        }

        [Fact]
        public async Task GetEventFileAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEventFileAsync(5, PublicFileKind.Image, 9);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetCountryListAsync_AnyQuery_ReturnsTheCountries()
        {
            var result = await Service().GetCountryListAsync(new CountryQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_supportData.Countries, result.ResultData);
        }

        [Fact]
        public async Task GetStateListAsync_AnyQuery_ReturnsTheStates()
        {
            var result = await Service().GetStateListAsync(new StateQueryDTO { CountryId = 1 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_supportData.States, result.ResultData);
        }

        [Fact]
        public async Task GetCountryAndStateListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _supportData.Throws = true;

            var countries = await Service().GetCountryListAsync(new CountryQueryDTO());
            var states = await Service().GetStateListAsync(new StateQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, countries.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, states.StatusCode);
        }

        [Fact]
        public async Task GetEventContactsAsync_PublicEvent_ReturnsTheContacts()
        {
            var result = await Service().GetEventContactsAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.EventContacts, result.ResultData);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetEventContactsAsync_PublicEventWithoutContacts_ReturnsAnEmptyList()
        {
            _repository.EventContacts = [];

            var result = await Service().GetEventContactsAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(Assert.IsType<List<PublicContactResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetEventContactsAsync_NotPublic_ReturnsNotFound()
        {
            _repository.EventContacts = null;

            var result = await Service().GetEventContactsAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetEventContactsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEventContactsAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
