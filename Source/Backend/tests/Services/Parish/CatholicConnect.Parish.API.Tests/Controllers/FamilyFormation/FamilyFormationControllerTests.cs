namespace CatholicConnect.Parish.API.Tests.Controllers.FamilyFormation
{
    /// <summary>
    /// Tests for <see cref="FamilyFormationController"/>: the class is protected by the token and feature 308, each action carries its verb, calls its service
    /// method once with the request values and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class FamilyFormationControllerTests
    {
        private readonly FakeFamilyFormationService _service = new();

        private FamilyFormationController CreateController()
        {
            return new(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFamilyFormationsFeature()
        {
            Assert.NotNull(typeof(FamilyFormationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.FamilyFormations, typeof(FamilyFormationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyFormationController), nameof(FamilyFormationController.GetFamilyFormations)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyFormationController), nameof(FamilyFormationController.GetFamilyFormation)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyFormationController), nameof(FamilyFormationController.GetFamilyFormationCandidates)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(FamilyFormationController), nameof(FamilyFormationController.FindFamilyFormationPartner)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyFormationController), nameof(FamilyFormationController.GetFamilyFormationParishes)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyFormationController), nameof(FamilyFormationController.GetFamilyFormationHouseholds)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyFormationController), nameof(FamilyFormationController.GetFamilyFormationOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(FamilyFormationController), nameof(FamilyFormationController.SaveFamilyFormation)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(FamilyFormationController), nameof(FamilyFormationController.CancelFamilyFormation)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(FamilyFormationController), nameof(FamilyFormationController.ApproveFamilyFormation)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(FamilyFormationController), nameof(FamilyFormationController.RejectFamilyFormation)));
        }

        [Fact]
        public async Task GetFamilyFormations_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new FamilyFormationQueryDTO { Box = FamilyFormationBox.All, Status = FamilyFormationState.Completed };

            var result = await CreateController().GetFamilyFormations(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyFormationService.GetRequestsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetFamilyFormation_NotFound_Returns404AndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await CreateController().GetFamilyFormation(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyFormationService.GetRequestAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task Pickers_CallTheirServiceMethodsWithTheQuery()
        {
            var controller = CreateController();
            var candidates = new FamilyFormationPickerQueryDTO { PageNumber = 1, PageSize = 20, Search = "Ann" };
            var parishes = new FamilyFormationPickerQueryDTO { PageNumber = 1, PageSize = 20, Search = "Saint" };
            var households = new FamilyFormationPickerQueryDTO { PageNumber = 2, PageSize = 20 };

            var a = await controller.GetFamilyFormationCandidates(candidates);
            Assert.Same(candidates, _service.LastArgument);
            var b = await controller.GetFamilyFormationParishes(parishes);
            Assert.Same(parishes, _service.LastArgument);
            var c = await controller.GetFamilyFormationHouseholds(households);
            Assert.Same(households, _service.LastArgument);

            Assert.All([a, b, c], result => Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(IFamilyFormationService.GetCandidatesAsync), nameof(IFamilyFormationService.GetParishesAsync), nameof(IFamilyFormationService.GetHouseholdsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetFamilyFormationOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await CreateController().GetFamilyFormationOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyFormationService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task FindFamilyFormationPartner_NotFound_Returns404AndPassesTheQuery()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ParishMessages.FamilyFormationPartnerNotFound };
            var query = new FamilyFormationPartnerQueryDTO { ParishId = 4, MemberCode = "M-9", DateOfBirth = new DateTime(1990, 1, 1) };

            var result = await CreateController().FindFamilyFormationPartner(query);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyFormationService.GetPartnerAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task SaveFamilyFormation_ServiceCreates_Returns201AndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };
            var input = new FamilyFormationDTO { FirstMemberId = 1, SecondMemberId = 2, HeadMemberId = 1, DestinationParishId = 12, FamilyName = "Doe" };

            var result = await CreateController().SaveFamilyFormation(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyFormationService.AddRequestAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveFamilyFormation_AlreadyActive_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.FamilyFormationAlreadyActive };

            var result = await CreateController().SaveFamilyFormation(new FamilyFormationDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task Decisions_CallTheirServiceMethodsWithTheirBodies()
        {
            var controller = CreateController();
            var cancel = new FamilyFormationItemDTO { Id = 1 };
            var approve = new FamilyFormationApprovalDTO { Id = 1, Note = "Fine.", HouseholdId = 3 };
            var reject = new FamilyFormationRejectDTO { Id = 1, Note = "No." };

            await controller.CancelFamilyFormation(cancel);
            Assert.Same(cancel, _service.LastArgument);
            await controller.ApproveFamilyFormation(approve);
            Assert.Same(approve, _service.LastArgument);
            await controller.RejectFamilyFormation(reject);
            Assert.Same(reject, _service.LastArgument);

            Assert.Equal([nameof(IFamilyFormationService.CancelRequestAsync), nameof(IFamilyFormationService.ApproveRequestAsync), nameof(IFamilyFormationService.RejectRequestAsync)], _service.Calls);
        }

        [Fact]
        public async Task ApproveFamilyFormation_HeadMustChange_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.FamilyFormationHeadMustChange };

            var result = await CreateController().ApproveFamilyFormation(new FamilyFormationApprovalDTO { Id = 1 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
