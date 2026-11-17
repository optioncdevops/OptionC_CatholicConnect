namespace CatholicConnect.Event.API.Tests.Controllers.InKindItem
{
    /// <summary>
    /// Tests for <see cref="InKindItemController"/>: the class needs a token and the In-Kind Gifts right, each action has its verb, calls its service method once with the
    /// bound arguments and maps the status of the ResultArgs to the HTTP answer; no DTO carries the parish, an audit field or a computed quantity.
    /// </summary>
    public class InKindItemControllerTests
    {
        private readonly FakeInKindItemService _service = new();

        private InKindItemController Controller()
        {
            return new InKindItemController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheInKindGiftsRight()
        {
            Assert.NotNull(typeof(InKindItemController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(InKindItemController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.InKindGifts, typeof(InKindItemController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            foreach (string action in new[] { nameof(InKindItemController.GetInKindItems), nameof(InKindItemController.GetInKindItemById), nameof(InKindItemController.GetInKindGifts), nameof(InKindItemController.GetInKindGiftById) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(InKindItemController), action));
            }

            foreach (string action in new[] { nameof(InKindItemController.SaveInKindItem), nameof(InKindItemController.SaveInKindGift) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(InKindItemController), action));
            }

            foreach (string action in new[] { nameof(InKindItemController.UpdateInKindItem), nameof(InKindItemController.SetInKindItemActive), nameof(InKindItemController.UpdateInKindGift) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(InKindItemController), action));
            }

            foreach (string action in new[] { nameof(InKindItemController.DeleteInKindItem), nameof(InKindItemController.DeleteInKindGift) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(InKindItemController), action));
            }
        }

        [Fact]
        public void Dtos_CarryNoParishNoAuditFieldAndNoComputedQuantity()
        {
            string[] names = [.. typeof(InKindItemDTO).GetProperties().Concat(typeof(InKindGiftDTO).GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("ReceivedQuantity", names);
            Assert.DoesNotContain("GiftCount", names);
            Assert.DoesNotContain("IsActive", names);
        }

        [Fact]
        public async Task GetInKindItems_ServiceSucceeds_ReturnsOkAndPassesTheEvent()
        {
            var result = await Controller().GetInKindItems(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInKindItemService.GetInKindItemListAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
        }

        [Fact]
        public async Task GetInKindItems_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetInKindItems(3);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetInKindItemById_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().GetInKindItemById(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInKindItemService.GetInKindItemByIdAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetInKindGifts_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new InKindGiftQueryDTO { EventId = 3, ItemId = 4, PageNumber = 2 };

            var result = await Controller().GetInKindGifts(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInKindItemService.GetInKindGiftListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastItemId));
        }

        [Fact]
        public async Task GetInKindGiftById_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().GetInKindGiftById(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInKindItemService.GetInKindGiftByIdAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task SaveInKindItem_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new InKindItemDTO { Name = "Chairs" };

            var result = await Controller().SaveInKindItem(3, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInKindItemService.AddInKindItemAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveInKindItem_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.InKindItemNameExists };

            var result = await Controller().SaveInKindItem(3, new InKindItemDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveInKindGift_ServiceCreates_Returns201AndPassesTheItemAndBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new InKindGiftDTO { DonorName = "Ann Lee" };

            var result = await Controller().SaveInKindGift(3, 4, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInKindItemService.AddInKindGiftAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastItemId));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task SaveInKindGift_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.InKindItemInactive };

            var result = await Controller().SaveInKindGift(3, 4, new InKindGiftDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateInKindItem_ServiceSucceeds_ReturnsOkAndPassesTheIdsAndBody()
        {
            var input = new InKindItemDTO { Name = "Chairs" };

            var result = await Controller().UpdateInKindItem(3, 4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInKindItemService.UpdateInKindItemAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task SetInKindItemActive_ServiceSucceeds_ReturnsOkAndPassesTheFlag(bool isActive)
        {
            var result = await Controller().SetInKindItemActive(3, 4, isActive);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInKindItemService.SetInKindItemActiveAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Equal(isActive, _service.LastIsActive);
        }

        [Fact]
        public async Task UpdateInKindGift_ServiceSucceeds_ReturnsOkAndPassesTheIdsAndBody()
        {
            var input = new InKindGiftDTO { DonorName = "Ann Lee" };

            var result = await Controller().UpdateInKindGift(3, 4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInKindItemService.UpdateInKindGiftAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteInKindItem_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteInKindItem(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInKindItemService.DeleteInKindItemAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeleteInKindItem_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.InKindItemInUse };

            var result = await Controller().DeleteInKindItem(3, 4);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteInKindGift_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteInKindGift(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInKindItemService.DeleteInKindGiftAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }
    }
}
