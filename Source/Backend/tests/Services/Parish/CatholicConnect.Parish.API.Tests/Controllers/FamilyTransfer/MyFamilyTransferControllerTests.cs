namespace CatholicConnect.Parish.API.Tests.Controllers.FamilyTransfer
{
    /// <summary>
    /// Tests for <see cref="MyFamilyTransferController"/>: the class is protected by the token and feature 306, each action carries its verb, calls its service
    /// method once with the request values and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class MyFamilyTransferControllerTests
    {
        private readonly FakeFamilyTransferRequestService _service = new();

        private MyFamilyTransferController CreateController()
        {
            return new(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFamilyTransferFeature()
        {
            Assert.NotNull(typeof(MyFamilyTransferController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.FamilyTransfer, typeof(MyFamilyTransferController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MyFamilyTransferController), nameof(MyFamilyTransferController.GetMyFamilyTransfers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MyFamilyTransferController), nameof(MyFamilyTransferController.GetMyFamilyTransfer)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MyFamilyTransferController), nameof(MyFamilyTransferController.GetMyFamilyTransferDestinations)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MyFamilyTransferController), nameof(MyFamilyTransferController.SaveMyFamilyTransfer)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MyFamilyTransferController), nameof(MyFamilyTransferController.UpdateMyFamilyTransfer)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MyFamilyTransferController), nameof(MyFamilyTransferController.CancelMyFamilyTransfer)));
        }

        [Fact]
        public async Task GetMyFamilyTransfers_ServiceSucceeds_ReturnsOk()
        {
            var result = await CreateController().GetMyFamilyTransfers();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferRequestService.GetMyRequestsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetMyFamilyTransfer_ServiceAnswersNotFound_Returns404AndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await CreateController().GetMyFamilyTransfer(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferRequestService.GetRequestAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetMyFamilyTransferDestinations_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new FamilyTransferDestinationQueryDTO { PageNumber = 1, PageSize = 20, Search = "Saint" };

            var result = await CreateController().GetMyFamilyTransferDestinations(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferRequestService.GetDestinationsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task SaveMyFamilyTransfer_ServiceCreates_Returns201AndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };
            var input = new MyFamilyTransferRequestDTO { ToParishId = 9, Reason = "Moving for work." };

            var result = await CreateController().SaveMyFamilyTransfer(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferRequestService.AddMyRequestAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveMyFamilyTransfer_NotTheHead_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ParishMessages.FamilyTransferNotHead };

            var result = await CreateController().SaveMyFamilyTransfer(new MyFamilyTransferRequestDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateMyFamilyTransfer_ServiceUpdates_ReturnsOkAndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var input = new FamilyTransferUpdateDTO { Id = 7, ToParishId = 9, Reason = "Corrected." };

            var result = await CreateController().UpdateMyFamilyTransfer(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferRequestService.UpdateRequestAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task CancelMyFamilyTransfer_Conflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.FamilyTransferNotInState };
            var input = new FamilyTransferItemDTO { Id = 7 };

            var result = await CreateController().CancelMyFamilyTransfer(input);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferRequestService.CancelRequestAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }
    }
}
