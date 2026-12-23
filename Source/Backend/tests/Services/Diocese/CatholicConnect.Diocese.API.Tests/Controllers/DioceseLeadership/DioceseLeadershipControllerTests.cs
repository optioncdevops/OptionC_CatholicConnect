namespace CatholicConnect.Diocese.API.Tests.Controllers.DioceseLeadership
{
    /// <summary>
    /// Tests for <see cref="DioceseLeadershipController"/>: token and the Diocese feature right required, each action has its verb, calls its service method
    /// once with the bound value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class DioceseLeadershipControllerTests
    {
        private readonly FakeDioceseLeadershipService _service = new();

        /// <summary>The controller needs a token and the same feature right as the Diocese Details page.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheDioceseFeature()
        {
            Assert.NotNull(typeof(DioceseLeadershipController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Diocese, typeof(DioceseLeadershipController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        /// <summary>Each action carries its HTTP verb.</summary>
        /// <param name="action">The action name.</param>
        /// <param name="verb">The verb attribute type.</param>
        [Theory]
        [InlineData(nameof(DioceseLeadershipController.GetDioceseLeadership), typeof(HttpGetAttribute))]
        [InlineData(nameof(DioceseLeadershipController.SaveDioceseLeadership), typeof(HttpPostAttribute))]
        [InlineData(nameof(DioceseLeadershipController.UpdateDioceseLeadership), typeof(HttpPutAttribute))]
        [InlineData(nameof(DioceseLeadershipController.DeleteDioceseLeadership), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(DioceseLeadershipController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        /// <summary>The controller exposes exactly the four leadership actions.</summary>
        [Fact]
        public void Controller_PublicActionsAreExactlyTheFourLeadershipActions()
        {
            string[] actions = [.. typeof(DioceseLeadershipController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(DioceseLeadershipController.DeleteDioceseLeadership), nameof(DioceseLeadershipController.GetDioceseLeadership), nameof(DioceseLeadershipController.SaveDioceseLeadership), nameof(DioceseLeadershipController.UpdateDioceseLeadership)], actions.Order());
        }

        /// <summary>The list answers 200 and calls the service once.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task GetDioceseLeadership_ServiceSucceeds_ReturnsOk()
        {
            var result = await new DioceseLeadershipController(_service).GetDioceseLeadership();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseLeadershipService.GetDioceseLeadershipAsync)], _service.Calls);
        }

        /// <summary>The add answers 201 and passes the body on.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task SaveDioceseLeadership_ServiceAnswersCreated_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new DioceseLeadershipDTO();

            var result = await new DioceseLeadershipController(_service).SaveDioceseLeadership(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseLeadershipService.AddDioceseLeadershipAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>An overlap answered by the service is a 409.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task SaveDioceseLeadership_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.LeadershipPeriodOverlaps };

            var result = await new DioceseLeadershipController(_service).SaveDioceseLeadership(new DioceseLeadershipDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        /// <summary>Dates that do not fit answered by the service are a 422.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task SaveDioceseLeadership_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.LeadershipDatesInvalid };

            var result = await new DioceseLeadershipController(_service).SaveDioceseLeadership(new DioceseLeadershipDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        /// <summary>The update answers 200 and passes the body on.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task UpdateDioceseLeadership_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new DioceseLeadershipUpdateDTO { Id = 5 };

            var result = await new DioceseLeadershipController(_service).UpdateDioceseLeadership(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseLeadershipService.UpdateDioceseLeadershipAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>A missing row answered by the service is a 404.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task UpdateDioceseLeadership_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new DioceseLeadershipController(_service).UpdateDioceseLeadership(new DioceseLeadershipUpdateDTO { Id = 5 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        /// <summary>The delete answers 200 and passes the id of the key on.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task DeleteDioceseLeadership_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await new DioceseLeadershipController(_service).DeleteDioceseLeadership(new DioceseLeadershipKeyDTO { Id = 5 });

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseLeadershipService.DeleteDioceseLeadershipAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        /// <summary>The current holder refused by the service is a 422.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task DeleteDioceseLeadership_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.LeadershipCurrentHolderDelete };

            var result = await new DioceseLeadershipController(_service).DeleteDioceseLeadership(new DioceseLeadershipKeyDTO { Id = 5 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        /// <summary>A null key is refused before the service is called.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task DeleteDioceseLeadership_NullKey_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => new DioceseLeadershipController(_service).DeleteDioceseLeadership(null!));
        }
    }
}
