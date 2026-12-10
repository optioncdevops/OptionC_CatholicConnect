namespace CatholicConnect.Event.API.Tests.Controllers.Order
{
    /// <summary>
    /// Tests for <see cref="OrderController"/>: the class needs a staff token and the Registration Form right (a participant token is not accepted), the action is a
    /// GET, calls the booking service once with the bound query and maps the status of the ResultArgs to the HTTP answer; the query carries no parish.
    /// </summary>
    public class OrderControllerTests
    {
        private readonly FakeBookingService _service = new();

        private OrderController Controller()
        {
            return new OrderController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresAStaffTokenAndTheRegistrationFormRight()
        {
            var authorize = typeof(OrderController).GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(authorize);
            Assert.Null(authorize.AuthenticationSchemes);
            Assert.Null(typeof(OrderController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.RegistrationForm, typeof(OrderController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void GetOrders_IsAGet()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(OrderController), nameof(OrderController.GetOrders)));
        }

        [Fact]
        public void CancelOrder_IsAPut()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(OrderController), nameof(OrderController.CancelOrder)));
        }

        [Fact]
        public async Task CancelOrder_ServiceSucceeds_ReturnsOkAndPassesTheBooking()
        {
            var result = await Controller().CancelOrder(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBookingService.CancelOrderAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task CancelOrder_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().CancelOrder(7);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public void Query_CarriesNoParish()
        {
            string[] names = [.. typeof(EventContentQueryDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
        }

        [Fact]
        public async Task GetOrders_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Controller().GetOrders(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBookingService.GetOrderListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetOrders_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetOrders(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
