namespace CatholicConnect.Event.API.Tests.Controllers.PublicEvent
{
    /// <summary>
    /// Tests for <see cref="PublicEventController"/>: the class is anonymous on purpose and needs no right, every action is a GET, calls its service method once with
    /// the bound arguments and maps the status of the ResultArgs to the HTTP answer; the image action returns the file bytes with their content type.
    /// </summary>
    public class PublicEventControllerTests
    {
        private readonly FakePublicEventService _service = new();

        private PublicEventController Controller()
        {
            return new PublicEventController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_IsAnonymousAndNeedsNoRight()
        {
            Assert.NotNull(typeof(PublicEventController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(typeof(PublicEventController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(PublicEventController).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_AreAllGets()
        {
            string[] actions =
            [
                nameof(PublicEventController.GetEvents),
                nameof(PublicEventController.GetEvent),
                nameof(PublicEventController.GetEventContacts),
                nameof(PublicEventController.GetTickets),
                nameof(PublicEventController.GetPricePreview),
                nameof(PublicEventController.GetRegistrationForm),
                nameof(PublicEventController.GetEventFile),
                nameof(PublicEventController.GetCountries),
                nameof(PublicEventController.GetStates)
            ];

            foreach (string action in actions)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PublicEventController), action));
                Assert.Empty(ActionResults.AttributesOf<HttpPostAttribute>(typeof(PublicEventController), action));
                Assert.Empty(ActionResults.AttributesOf<HttpPutAttribute>(typeof(PublicEventController), action));
                Assert.Empty(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(PublicEventController), action));
            }
        }

        [Fact]
        public void Queries_CarryNoParishAndNoParticipant()
        {
            foreach (var type in new[] { typeof(PublicEventQueryDTO), typeof(PricePreviewQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("ParticipantId", names);
            }
        }

        [Fact]
        public async Task GetEvents_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new PublicEventQueryDTO();

            var result = await Controller().GetEvents(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPublicEventService.GetEventListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetEvents_ServiceAnswersInternalServerError_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetEvents(new PublicEventQueryDTO());

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetEvent_ServiceSucceeds_ReturnsOkAndPassesTheEvent()
        {
            var result = await Controller().GetEvent(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPublicEventService.GetEventAsync)], _service.Calls);
            Assert.Equal(5, _service.LastEventId);
        }

        [Fact]
        public async Task ResolveLink_ServiceSucceeds_ReturnsOkAndPassesTheToken()
        {
            var result = await Controller().ResolveLink("abc");

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPublicEventService.ResolveLinkAsync)], _service.Calls);
            Assert.Equal("abc", _service.LastArgument);
        }

        [Fact]
        public async Task GetEventContacts_ServiceSucceeds_ReturnsOkAndPassesTheEventId()
        {
            var result = await Controller().GetEventContacts(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPublicEventService.GetEventContactsAsync)], _service.Calls);
            Assert.Equal(5, _service.LastEventId);
        }

        [Fact]
        public async Task GetEventContacts_EventNotPublic_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetEventContacts(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetEvent_EventNotPublic_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetEvent(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetTickets_ServiceSucceeds_ReturnsOkAndPassesTheEvent()
        {
            var result = await Controller().GetTickets(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPublicEventService.GetTicketsAsync)], _service.Calls);
            Assert.Equal(5, _service.LastEventId);
        }

        [Fact]
        public async Task GetTickets_EventNotPublic_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetTickets(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetPricePreview_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new PricePreviewQueryDTO { EventId = 5, TicketId = 2, Quantity = 3 };

            var result = await Controller().GetPricePreview(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPublicEventService.GetPricePreviewAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task GetPricePreview_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetPricePreview(new PricePreviewQueryDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetRegistrationForm_ServiceSucceeds_ReturnsOkAndPassesTheEvent()
        {
            var result = await Controller().GetRegistrationForm(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPublicEventService.GetRegistrationFormAsync)], _service.Calls);
            Assert.Equal(5, _service.LastEventId);
        }

        [Fact]
        public async Task GetRegistrationForm_EventNotPublic_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetRegistrationForm(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetEventFile_ServiceReturnsAFile_ReturnsTheFileAndPassesTheArguments()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = "image/png" } };

            var result = await Controller().GetEventFile(5, PublicFileKind.Sponsor, 8);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal([nameof(IPublicEventService.GetEventFileAsync)], _service.Calls);
            Assert.Equal((5, 8), (_service.LastEventId, _service.LastId));
            Assert.Equal(PublicFileKind.Sponsor, _service.LastKind);
        }

        [Fact]
        public async Task GetEventFile_NoSuchPublicImage_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetEventFile(5, PublicFileKind.Image, 8);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetCountries_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CountryQueryDTO();

            var result = await Controller().GetCountries(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPublicEventService.GetCountryListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCountries_ServiceAnswersInternalServerError_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetCountries(new CountryQueryDTO());

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetStates_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new StateQueryDTO { CountryId = 1 };

            var result = await Controller().GetStates(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPublicEventService.GetStateListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetStates_ServiceAnswersInternalServerError_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetStates(new StateQueryDTO());

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }
    }
}
