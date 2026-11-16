namespace CatholicConnect.Event.API.Tests.Controllers.Discount
{
    /// <summary>
    /// Tests for <see cref="DiscountController"/>: the class needs a token and the Discounts right, each action has its verb, calls its service method once with the
    /// bound arguments and maps the status of the ResultArgs to the HTTP answer; no DTO carries the parish or an audit field.
    /// </summary>
    public class DiscountControllerTests
    {
        private readonly FakeDiscountService _service = new();

        private DiscountController Controller()
        {
            return new DiscountController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheDiscountsRight()
        {
            Assert.NotNull(typeof(DiscountController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(DiscountController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Discounts, typeof(DiscountController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DiscountController), nameof(DiscountController.GetDiscounts)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DiscountController), nameof(DiscountController.GetDiscountById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DiscountController), nameof(DiscountController.GetDiscountTickets)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DiscountController), nameof(DiscountController.GetPricePreview)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(DiscountController), nameof(DiscountController.SaveDiscount)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(DiscountController), nameof(DiscountController.UpdateDiscount)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(DiscountController), nameof(DiscountController.DeleteDiscount)));
        }

        [Fact]
        public void Dtos_CarryNoParishAndNoAuditField()
        {
            foreach (var type in new[] { typeof(DiscountDTO), typeof(PricePreviewQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        [Fact]
        public async Task GetDiscounts_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Controller().GetDiscounts(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDiscountService.GetDiscountListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetDiscountById_ServiceAnswersNotFound_Returns404AndPassesTheIds()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetDiscountById(3, 4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDiscountService.GetDiscountByIdAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetDiscountTickets_ServiceSucceeds_ReturnsOkAndPassesTheEvent()
        {
            var result = await Controller().GetDiscountTickets(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDiscountService.GetTicketOptionsAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task GetPricePreview_MapsTheStatusAndPassesTheQuery(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.PreviewQuantityOutsideOrder };
            var query = new PricePreviewQueryDTO { EventId = 3, TicketId = 4, Quantity = 2 };

            var result = await Controller().GetPricePreview(query);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDiscountService.GetPricePreviewAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task SaveDiscount_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new DiscountDTO { Code = "EARLY" };

            var result = await Controller().SaveDiscount(3, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDiscountService.AddDiscountAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveDiscount_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.DiscountOverlap };

            var result = await Controller().SaveDiscount(3, new DiscountDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateDiscount_ServiceSucceeds_ReturnsOkAndPassesTheIdsAndBody()
        {
            var input = new DiscountDTO { Code = "EARLY" };

            var result = await Controller().UpdateDiscount(3, 4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDiscountService.UpdateDiscountAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteDiscount_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteDiscount(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDiscountService.DeleteDiscountAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }
    }
}
