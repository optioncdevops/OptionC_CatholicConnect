namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.CongregationProvince
{
    /// <summary>
    /// Tests for <see cref="CongregationProvinceController"/>: the class is protected by the token and the Congregations right, each action has its verb and catalog
    /// name, calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class CongregationProvinceControllerTests
    {
        private readonly FakeCongregationProvinceService _service = new();

        private CongregationProvinceController Controller()
        {
            return new CongregationProvinceController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheCongregationsRight()
        {
            Assert.NotNull(typeof(CongregationProvinceController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.Congregations, typeof(CongregationProvinceController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbsAndCatalogNames()
        {
            var type = typeof(CongregationProvinceController);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationProvinceController.GetProvinces)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationProvinceController.GetProvince)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationProvinceController.SaveProvince)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationProvinceController.UpdateProvince)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(CongregationProvinceController.DeleteProvince)));
            foreach (string action in new[] { nameof(CongregationProvinceController.GetProvinces), nameof(CongregationProvinceController.GetProvince), nameof(CongregationProvinceController.SaveProvince), nameof(CongregationProvinceController.UpdateProvince), nameof(CongregationProvinceController.DeleteProvince) })
            {
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, action)).Name);
            }
        }

        [Fact]
        public void Inputs_DoNotAcceptAnAuditValue()
        {
            foreach (var type in new[] { typeof(CongregationProvinceDTO), typeof(CongregationProvinceUpdateDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }

            Assert.DoesNotContain("CongregationId", typeof(CongregationProvinceUpdateDTO).GetProperties().Select(property => property.Name));
        }

        [Fact]
        public async Task GetProvinces_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CongregationProvinceQueryDTO { CongregationId = 3 };

            var result = await Controller().GetProvinces(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationProvinceService.GetProvinceListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetProvince_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetProvince(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(4, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task SaveProvince_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new CongregationProvinceDTO { CongregationId = 3, Name = "East" };

            var result = await Controller().SaveProvince(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateProvince_ServiceSucceeds_ReturnsOk()
        {
            var input = new CongregationProvinceUpdateDTO { Id = 4, Name = "East" };

            var result = await Controller().UpdateProvince(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationProvinceService.UpdateProvinceAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task DeleteProvince_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.DeleteSuccess };

            var result = await Controller().DeleteProvince(6);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal(6, _service.LastArgument);
        }

        [Theory]
        [InlineData(404)]
        [InlineData(409)]
        [InlineData(422)]
        public async Task GetProvinces_ServiceRefuses_ReturnsTheMappedStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetProvinces(new CongregationProvinceQueryDTO { CongregationId = 3 });

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        [Theory]
        [InlineData(404)]
        [InlineData(409)]
        [InlineData(422)]
        public async Task UpdateProvince_ServiceRefuses_ReturnsTheMappedStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().UpdateProvince(new CongregationProvinceUpdateDTO { Id = 4, Name = "East" });

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
