namespace CatholicConnect.Event.API.Tests.Controllers.Sponsor
{
    /// <summary>
    /// Tests for <see cref="SponsorController"/>: the class needs a token and the Sponsors right, each action has its verb, calls its service method once with the
    /// bound arguments, maps the status of the ResultArgs to the HTTP answer and serves a file only when the service returns one; no DTO carries the parish or an
    /// audit field.
    /// </summary>
    public class SponsorControllerTests
    {
        private readonly FakeSponsorService _service = new();

        private SponsorController Controller()
        {
            return new SponsorController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheSponsorsRight()
        {
            Assert.NotNull(typeof(SponsorController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(SponsorController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Sponsors, typeof(SponsorController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SponsorController), nameof(SponsorController.GetSponsors)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SponsorController), nameof(SponsorController.GetSponsorById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SponsorController), nameof(SponsorController.GetSponsorLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SponsorController), nameof(SponsorController.SaveSponsor)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SponsorController), nameof(SponsorController.UploadSponsorLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(SponsorController), nameof(SponsorController.UpdateSponsor)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(SponsorController), nameof(SponsorController.DeleteSponsor)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(SponsorController), nameof(SponsorController.DeleteSponsorLogo)));
        }

        [Fact]
        public void Dtos_CarryNoParishAndNoAuditField()
        {
            foreach (var type in new[] { typeof(SponsorDTO), typeof(EventContentQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        [Fact]
        public async Task GetSponsors_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Controller().GetSponsors(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISponsorService.GetSponsorListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetSponsors_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetSponsors(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetSponsorshipTypes_ServiceSucceeds_ReturnsOkAndPassesTheEvent()
        {
            var result = await Controller().GetSponsorshipTypes(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISponsorService.GetSponsorshipTypesAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
        }

        [Fact]
        public async Task GetSponsorById_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().GetSponsorById(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISponsorService.GetSponsorByIdAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetSponsorLogo_ServiceReturnsAFile_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = "image/png" } };

            var result = await Controller().GetSponsorLogo(3, 4);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal([nameof(ISponsorService.GetSponsorLogoAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetSponsorLogo_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetSponsorLogo(3, 4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveSponsor_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new SponsorDTO { Name = "Acme" };

            var result = await Controller().SaveSponsor(3, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISponsorService.AddSponsorAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveSponsor_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.SponsorsDisabled };

            var result = await Controller().SaveSponsor(3, new SponsorDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UploadSponsorLogo_ServiceSucceeds_ReturnsOkAndPassesTheFile()
        {
            var input = new EventLogoDTO();

            var result = await Controller().UploadSponsorLogo(3, 4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISponsorService.UploadSponsorLogoAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateSponsor_ServiceSucceeds_ReturnsOkAndPassesTheIdsAndBody()
        {
            var input = new SponsorDTO { Name = "Acme", DonationType = 2 };

            var result = await Controller().UpdateSponsor(3, 4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISponsorService.UpdateSponsorAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateSponsor_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.EventCompleted };

            var result = await Controller().UpdateSponsor(3, 4, new SponsorDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteSponsor_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteSponsor(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISponsorService.DeleteSponsorAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeleteSponsorLogo_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteSponsorLogo(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISponsorService.DeleteSponsorLogoAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeleteSponsorLogo_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteSponsorLogo(3, 4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
