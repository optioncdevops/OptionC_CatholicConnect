namespace CatholicConnect.Parish.API.Tests.Controllers.Family
{
    /// <summary>
    /// Tests for <see cref="FamilyController"/>: the class is protected by the token and the Families feature, each action carries its verb, calls its
    /// service method once with the request values and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class FamilyControllerTests
    {
        private readonly FakeFamilyService _service = new();

        private FamilyController Controller()
        {
            return new FamilyController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFamiliesFeature()
        {
            Assert.NotNull(typeof(FamilyController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Families, typeof(FamilyController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyController), nameof(FamilyController.GetFamilies)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyController), nameof(FamilyController.GetFamily)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyController), nameof(FamilyController.GetFamilyOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyController), nameof(FamilyController.GetFamilyHouseholds)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(FamilyController), nameof(FamilyController.SaveFamily)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(FamilyController), nameof(FamilyController.UpdateFamily)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(FamilyController), nameof(FamilyController.BulkUpdateFamilies)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(FamilyController), nameof(FamilyController.DeleteFamily)));
        }

        [Fact]
        public async Task GetFamilies_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new FamilyQueryDTO();

            var result = await Controller().GetFamilies(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyService.GetFamilyListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetFamily_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetFamily(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(9, _service.LastArgument);
        }

        [Fact]
        public async Task GetFamilyOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetFamilyOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyService.GetOptionsAsync)], _service.Calls);
        }

        /// <summary>The household choices read their paging from the query string and pass it to the service once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetFamilyHouseholds_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new FamilyHouseholdQueryDTO { Search = "North" };

            var result = await Controller().GetFamilyHouseholds(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyService.GetHouseholdsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
            Assert.NotNull(typeof(FamilyController).GetMethod(nameof(FamilyController.GetFamilyHouseholds))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>A refused household read keeps the status of the service.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetFamilyHouseholds_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetFamilyHouseholds(new FamilyHouseholdQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveFamily_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 5 };
            var input = new FamilyDTO { Name = "Smith" };

            var result = await Controller().SaveFamily(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyService.AddFamilyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveFamily_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.FamilyCodeExists };

            var result = await Controller().SaveFamily(new FamilyDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateFamily_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new FamilyUpdateDTO { Id = 4 };

            var result = await Controller().UpdateFamily(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyService.UpdateFamilyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task BulkUpdateFamilies_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new FamilyBulkUpdateDTO { FamilyIds = [1, 2] };

            var result = await Controller().BulkUpdateFamilies(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyService.BulkUpdateAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteFamily_ServiceAnswersConflict_Returns409WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.FamilyHasMembers };

            var result = await Controller().DeleteFamily(4);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<ConflictObjectResult>(result).Value);
            Assert.Equal(4, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict, ParishMessages.FamilyEmailExists)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity, ParishMessages.HeadInvalid)]
        public async Task UpdateFamily_ServiceRefuses_ReturnsTheStatusWithTheBody(int code, int status, string message)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = message };

            var result = await Controller().UpdateFamily(new FamilyUpdateDTO { Id = 4 });

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        [Fact]
        public async Task BulkUpdateFamilies_ServiceAnswersUnprocessable_Returns422WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.FamilyMissionParishInvalid };

            var result = await Controller().BulkUpdateFamilies(new FamilyBulkUpdateDTO { FamilyIds = [1] });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<UnprocessableEntityObjectResult>(result).Value);
        }

        [Fact]
        public async Task DeleteFamily_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteFamily(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }
    }
}
