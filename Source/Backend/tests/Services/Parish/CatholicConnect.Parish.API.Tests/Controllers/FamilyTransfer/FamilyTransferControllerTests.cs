namespace CatholicConnect.Parish.API.Tests.Controllers.FamilyTransfer
{
    /// <summary>
    /// Tests for <see cref="FamilyTransferController"/>: the class is protected by the token and feature 307, each action carries its verb, calls its service
    /// method once with the request values and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class FamilyTransferControllerTests
    {
        private readonly FakeFamilyTransferRequestService _service = new();

        private FamilyTransferController CreateController()
        {
            return new(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFamilyTransfersFeature()
        {
            Assert.NotNull(typeof(FamilyTransferController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.FamilyTransfers, typeof(FamilyTransferController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyTransferController), nameof(FamilyTransferController.GetFamilyTransfers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyTransferController), nameof(FamilyTransferController.GetFamilyTransfer)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyTransferController), nameof(FamilyTransferController.GetFamilyTransferDestinations)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(FamilyTransferController), nameof(FamilyTransferController.SaveFamilyTransfer)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(FamilyTransferController), nameof(FamilyTransferController.UpdateFamilyTransfer)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(FamilyTransferController), nameof(FamilyTransferController.CancelFamilyTransfer)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(FamilyTransferController), nameof(FamilyTransferController.ApproveFamilyTransfer)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(FamilyTransferController), nameof(FamilyTransferController.ReturnFamilyTransfer)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(FamilyTransferController), nameof(FamilyTransferController.RejectFamilyTransfer)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(FamilyTransferController), nameof(FamilyTransferController.AcceptFamilyTransfer)));
        }

        [Fact]
        public async Task GetFamilyTransfers_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new FamilyTransferQueryDTO { Box = FamilyTransferBox.Incoming, Status = FamilyTransferState.PendingDestination };

            var result = await CreateController().GetFamilyTransfers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferRequestService.GetRequestsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetFamilyTransfer_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await CreateController().GetFamilyTransfer(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferRequestService.GetRequestAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetFamilyTransferDestinations_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new FamilyTransferDestinationQueryDTO { PageNumber = 2, PageSize = 20, Search = "Saint" };

            var result = await CreateController().GetFamilyTransferDestinations(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferRequestService.GetDestinationsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task SaveFamilyTransfer_ServiceCreates_Returns201AndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };
            var input = new FamilyTransferRequestDTO { FamilyId = 3, ToParishId = 9, Reason = "Moving for work." };

            var result = await CreateController().SaveFamilyTransfer(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferRequestService.AddRequestAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateFamilyTransfer_ServiceUpdates_ReturnsOkAndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var input = new FamilyTransferUpdateDTO { Id = 1, ToParishId = 9, Reason = "Again." };

            var result = await CreateController().UpdateFamilyTransfer(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferRequestService.UpdateRequestAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task CancelFamilyTransfer_ServiceUpdates_ReturnsOkAndPassesTheRequest()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var input = new FamilyTransferItemDTO { Id = 1 };

            var result = await CreateController().CancelFamilyTransfer(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferRequestService.CancelRequestAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task Decisions_CallTheirServiceMethodsWithTheirBodies()
        {
            var controller = CreateController();
            var approve = new FamilyTransferDecisionDTO { Id = 1 };
            var giveBack = new FamilyTransferReasonDTO { Id = 1, Note = "Fix the date." };
            var reject = new FamilyTransferReasonDTO { Id = 1, Note = "No." };
            var accept = new FamilyTransferDecisionDTO { Id = 1, Note = "Welcome." };

            await controller.ApproveFamilyTransfer(approve);
            Assert.Same(approve, _service.LastArgument);
            await controller.ReturnFamilyTransfer(giveBack);
            Assert.Same(giveBack, _service.LastArgument);
            await controller.RejectFamilyTransfer(reject);
            Assert.Same(reject, _service.LastArgument);
            await controller.AcceptFamilyTransfer(accept);
            Assert.Same(accept, _service.LastArgument);

            Assert.Equal(
                [nameof(IFamilyTransferRequestService.ApproveRequestAsync), nameof(IFamilyTransferRequestService.ReturnRequestAsync), nameof(IFamilyTransferRequestService.RejectRequestAsync),
                 nameof(IFamilyTransferRequestService.AcceptRequestAsync)],
                _service.Calls);
        }

        [Fact]
        public async Task AcceptFamilyTransfer_CodeClash_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.TransferCodeExists };

            var result = await CreateController().AcceptFamilyTransfer(new FamilyTransferDecisionDTO { Id = 1 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
