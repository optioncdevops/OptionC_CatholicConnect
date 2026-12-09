namespace CatholicConnect.Parish.API.Tests.Controllers.Household
{
    /// <summary>
    /// Tests for <see cref="HouseholdController"/>: the class is protected by the token and the Households feature, each action carries its verb, calls its
    /// service method once with the request values and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class HouseholdControllerTests
    {
        private readonly FakeHouseholdService _service = new();

        private HouseholdController Controller()
        {
            return new HouseholdController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheHouseholdsFeature()
        {
            Assert.NotNull(typeof(HouseholdController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Households, typeof(HouseholdController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(HouseholdController), nameof(HouseholdController.GetHouseholds)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(HouseholdController), nameof(HouseholdController.GetHousehold)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(HouseholdController), nameof(HouseholdController.GetHouseholdOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(HouseholdController), nameof(HouseholdController.GetHouseholdFamilyChoices)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(HouseholdController), nameof(HouseholdController.GetHouseholdHeadCandidates)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(HouseholdController), nameof(HouseholdController.SaveHousehold)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(HouseholdController), nameof(HouseholdController.AssociateHouseholdFamily)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(HouseholdController), nameof(HouseholdController.RemoveHouseholdFamily)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(HouseholdController), nameof(HouseholdController.ChangeHouseholdHead)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(HouseholdController), nameof(HouseholdController.UpdateHousehold)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(HouseholdController), nameof(HouseholdController.SetHouseholdStatus)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(HouseholdController), nameof(HouseholdController.DeleteHousehold)));
        }

        [Fact]
        public async Task GetHouseholds_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new HouseholdQueryDTO { IsActive = true };

            var result = await Controller().GetHouseholds(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IHouseholdService.GetHouseholdsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetHousehold_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetHousehold(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IHouseholdService.GetHouseholdAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetHousehold_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetHousehold(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetHouseholdOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetHouseholdOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IHouseholdService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetHouseholdFamilyChoices_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new HouseholdFamilyChoiceQueryDTO { Search = "Smith" };

            var result = await Controller().GetHouseholdFamilyChoices(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IHouseholdService.GetFamilyChoicesAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetHouseholdHeadCandidates_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new HouseholdHeadCandidateQueryDTO { HouseholdId = 5, FamilyIds = [3, 4] };

            var result = await Controller().GetHouseholdHeadCandidates(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IHouseholdService.GetHeadCandidatesAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task SaveHousehold_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new HouseholdDTO { Name = "Smith Household", FamilyIds = [3], HeadMemberId = 8 };

            var result = await Controller().SaveHousehold(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IHouseholdService.AddHouseholdAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveHousehold_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.HouseholdFamilyUnavailable };

            var result = await Controller().SaveHousehold(new HouseholdDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateHousehold_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new HouseholdUpdateDTO { Id = 5, Name = "Smith Household" };

            var result = await Controller().UpdateHousehold(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IHouseholdService.UpdateHouseholdAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteHousehold_ServiceAnswersConflict_Returns409AndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.HouseholdHasFamilies };

            var result = await Controller().DeleteHousehold(5);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IHouseholdService.DeleteHouseholdAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task AssociateHouseholdFamily_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new HouseholdFamilyDTO { HouseholdId = 5, FamilyId = 3 };

            var result = await Controller().AssociateHouseholdFamily(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IHouseholdService.AssociateFamilyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task RemoveHouseholdFamily_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new HouseholdFamilyRemoveDTO { HouseholdId = 5, FamilyId = 3, Reason = "Moved out." };

            var result = await Controller().RemoveHouseholdFamily(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IHouseholdService.RemoveFamilyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ChangeHouseholdHead_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new HouseholdHeadChangeDTO { HouseholdId = 5, MemberId = 8 };

            var result = await Controller().ChangeHouseholdHead(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IHouseholdService.ChangeHeadAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SetHouseholdStatus_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new HouseholdStatusDTO { HouseholdId = 5, IsActive = false };

            var result = await Controller().SetHouseholdStatus(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IHouseholdService.SetStatusAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }
    }
}
