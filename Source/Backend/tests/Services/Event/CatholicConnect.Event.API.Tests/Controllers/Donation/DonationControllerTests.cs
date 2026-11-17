namespace CatholicConnect.Event.API.Tests.Controllers.Donation
{
    /// <summary>
    /// Tests for <see cref="DonationController"/>: the class needs a token and the Donations right, each action has its verb, calls its service method once with the bound
    /// arguments and maps the status of the ResultArgs to the HTTP answer; no DTO carries the parish or an audit field.
    /// </summary>
    public class DonationControllerTests
    {
        private readonly FakeDonationService _service = new();

        private DonationController Controller()
        {
            return new DonationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheDonationsRight()
        {
            Assert.NotNull(typeof(DonationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(DonationController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Donations, typeof(DonationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DonationController), nameof(DonationController.GetDonations)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DonationController), nameof(DonationController.GetDonationById)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(DonationController), nameof(DonationController.SaveDonation)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(DonationController), nameof(DonationController.UpdateDonation)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(DonationController), nameof(DonationController.DeleteDonation)));
        }

        [Fact]
        public void Dto_CarriesNoParishNoAuditFieldAndNoTotal()
        {
            string[] names = [.. typeof(DonationDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("TotalAmount", names);
        }

        [Fact]
        public async Task GetDonations_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EventContentQueryDTO { EventId = 3, PageNumber = 2 };

            var result = await Controller().GetDonations(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonationService.GetDonationListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(3, _service.LastEventId);
        }

        [Fact]
        public async Task GetDonations_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetDonations(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetDonationById_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().GetDonationById(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonationService.GetDonationByIdAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task SaveDonation_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new DonationDTO { Name = "Mary Jones" };

            var result = await Controller().SaveDonation(3, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonationService.AddDonationAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveDonation_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.DonationDateInvalid };

            var result = await Controller().SaveDonation(3, new DonationDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateDonation_ServiceSucceeds_ReturnsOkAndPassesTheIdsAndBody()
        {
            var input = new DonationDTO { Name = "Mary Jones" };

            var result = await Controller().UpdateDonation(3, 4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonationService.UpdateDonationAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteDonation_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteDonation(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonationService.DeleteDonationAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeleteDonation_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.EventCompleted };

            var result = await Controller().DeleteDonation(3, 4);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
