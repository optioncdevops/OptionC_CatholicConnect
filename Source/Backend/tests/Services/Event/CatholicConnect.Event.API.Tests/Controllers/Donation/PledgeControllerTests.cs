using Microsoft.AspNetCore.RateLimiting;

namespace CatholicConnect.Event.API.Tests.Controllers.Donation
{
    /// <summary>
    /// Tests for the pledge actions of <see cref="DonationController"/> (script 141) and of the anonymous Donate action of <see cref="PublicEventController"/>: the verbs, the access
    /// (the organiser actions need the Donations right, Donate is anonymous), the call of the service with the bound arguments and the status of the answer.
    /// </summary>
    public class PledgeControllerTests
    {
        private readonly FakeDonationService _donations = new();
        private readonly FakePublicEventService _public = new();

        private DonationController Organiser()
        {
            return new DonationController(_donations) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private PublicEventController Visitor()
        {
            return new PublicEventController(_public) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DonationController), nameof(DonationController.GetPledges)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(DonationController), nameof(DonationController.DeletePledge)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(PublicEventController), nameof(PublicEventController.Donate)));
        }

        [Fact]
        public void Donate_IsOnTheAnonymousRateLimitedClass()
        {
            Assert.NotNull(typeof(PublicEventController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(PublicEventController).GetCustomAttribute<EnableRateLimitingAttribute>());
            Assert.Null(typeof(PublicEventController).GetMethod(nameof(PublicEventController.Donate))!.GetCustomAttribute<AuthorizeAttribute>());
        }

        [Fact]
        public void OrganiserActions_AreOnTheClassThatNeedsTheDonationsRight()
        {
            Assert.NotNull(typeof(DonationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(EventFeature.Donations, typeof(DonationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Dto_CarriesNoIdentityNoPaymentAndNoAuditField()
        {
            string[] names = [.. typeof(PledgeDTO).GetProperties().Select(property => property.Name)];

            Assert.Equal(["Amount", "Email", "EventId", "FirstName", "LastName", "Message"], names.Order(StringComparer.Ordinal).ToArray());
        }

        [Fact]
        public async Task GetPledges_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EventContentQueryDTO { EventId = 3, PageNumber = 2 };

            var result = await Organiser().GetPledges(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonationService.GetPledgeListAsync)], _donations.Calls);
            Assert.Same(query, _donations.LastArgument);
            Assert.Equal(3, _donations.LastEventId);
        }

        [Fact]
        public async Task GetPledges_ServiceAnswersNotFound_Returns404()
        {
            _donations.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Organiser().GetPledges(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeletePledge_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Organiser().DeletePledge(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonationService.DeletePledgeAsync)], _donations.Calls);
            Assert.Equal((3, 4), (_donations.LastEventId, _donations.LastId));
        }

        [Fact]
        public async Task Donate_ServiceCreates_Returns201AndPassesTheBody()
        {
            _public.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = EventMessages.PledgeRecorded, ResultData = 9 };
            var input = new PledgeDTO { EventId = 5, FirstName = "Ann" };

            var result = await Visitor().Donate(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPublicEventService.DonateAsync)], _public.Calls);
            Assert.Same(input, _public.LastArgument);
            Assert.Equal(5, _public.LastEventId);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Donate_ServiceRefuses_ReturnsTheMappedStatus(long serviceStatus, int httpStatus)
        {
            _public.Answer = new ResultArgs { StatusCode = serviceStatus, StatusMessage = "refused" };

            var result = await Visitor().Donate(new PledgeDTO { EventId = 5 });

            Assert.Equal(httpStatus, ActionResults.StatusOf(result));
        }
    }
}
