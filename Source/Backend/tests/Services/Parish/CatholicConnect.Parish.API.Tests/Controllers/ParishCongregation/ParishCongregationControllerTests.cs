namespace CatholicConnect.Parish.API.Tests.Controllers.ParishCongregation
{
    /// <summary>
    /// Tests for <see cref="ParishCongregationController"/> (the read-only Religious Congregations page, RC12): the class is protected by the token and the feature 113,
    /// every action is a GET without an action-level feature, and each action calls its shared service method once with the request values and maps the status.
    /// </summary>
    public class ParishCongregationControllerTests
    {
        private readonly FakeCongregationParishViewService _service = new();

        private ParishCongregationController Controller()
        {
            return new ParishCongregationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFeature()
        {
            Assert.NotNull(typeof(ParishCongregationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.ReligiousCongregations, typeof(ParishCongregationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(113, (int)ParishFeature.ReligiousCongregations);
        }

        [Fact]
        public void Actions_AreReadsWithoutAnActionLevelFeature()
        {
            var methods = typeof(ParishCongregationController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.Equal(3, methods.Length);
            foreach (var method in methods)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishCongregationController), method.Name));
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Fact]
        public async Task GetCongregations_PassesTheQuery()
        {
            var query = new CongregationParishViewQueryDTO { CongregationType = 2 };

            var result = await Controller().GetCongregations(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationParishViewService.GetCongregationsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetReligiousServing_PassesTheQuery()
        {
            var query = new CongregationParishViewQueryDTO { SortBy = "role" };

            var result = await Controller().GetReligiousServing(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationParishViewService.GetReligiousServingAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCongregation_NotRelated_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetCongregation(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationParishViewService.GetCongregationAsync)], _service.Calls);
            Assert.Equal(4, _service.LastArgument);
        }

        [Fact]
        public async Task GetCongregation_NoUser_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetCongregation(4);

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }
    }
}
