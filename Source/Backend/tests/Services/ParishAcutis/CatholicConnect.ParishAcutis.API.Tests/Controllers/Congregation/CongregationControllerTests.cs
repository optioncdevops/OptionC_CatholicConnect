namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Congregation
{
    /// <summary>
    /// Tests for <see cref="CongregationController"/>: the class is protected by the token and the Congregations right, each action has its verb and catalog name,
    /// calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer; the logo is served as a file.
    /// </summary>
    public class CongregationControllerTests
    {
        private readonly FakeCongregationService _service = new();

        private CongregationController Controller()
        {
            return new CongregationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheCongregationsRight()
        {
            Assert.NotNull(typeof(CongregationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.Congregations, typeof(CongregationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbsAndCatalogNames()
        {
            var type = typeof(CongregationController);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationController.GetCongregations)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationController.GetCongregation)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationController.GetCongregationOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationController.GetCongregationLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationController.SaveCongregation)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationController.UpdateCongregation)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationController.SaveCongregationLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(CongregationController.DeleteCongregation)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(CongregationController.DeleteCongregationLogo)));
            foreach (string action in new[] { nameof(CongregationController.GetCongregations), nameof(CongregationController.GetCongregation), nameof(CongregationController.GetCongregationOptions), nameof(CongregationController.GetCongregationLogo), nameof(CongregationController.SaveCongregation), nameof(CongregationController.UpdateCongregation), nameof(CongregationController.SaveCongregationLogo), nameof(CongregationController.DeleteCongregation), nameof(CongregationController.DeleteCongregationLogo) })
            {
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, action)).Name);
            }
        }

        [Fact]
        public void Bodies_AreJsonForTheFormAndAFormForTheLogo()
        {
            Assert.NotNull(typeof(CongregationController).GetMethod(nameof(CongregationController.SaveCongregation))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(CongregationController).GetMethod(nameof(CongregationController.UpdateCongregation))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(CongregationController).GetMethod(nameof(CongregationController.SaveCongregationLogo))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public void Inputs_DoNotAcceptAnAuditValueOrAFileName()
        {
            foreach (var type in new[] { typeof(CongregationDTO), typeof(CongregationUpdateDTO), typeof(CongregationLogoDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("LogoFileName", names);
                Assert.DoesNotContain("IsDeleted", names);
            }
        }

        [Fact]
        public void Results_NeverCarryTheStoredLogoFileName()
        {
            foreach (var type in new[] { typeof(CongregationListResult), typeof(CongregationResult), typeof(CongregationBaseResult), typeof(CongregationOptionsResult) })
            {
                Assert.DoesNotContain("LogoFileName", type.GetProperties().Select(property => property.Name));
            }
        }

        [Fact]
        public async Task GetCongregations_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CongregationQueryDTO { CongregationType = 1, Search = "Soc" };

            var result = await Controller().GetCongregations(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationService.GetCongregationListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCongregation_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetCongregation(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
            Assert.Equal(4, _service.LastArgument);
        }

        [Fact]
        public async Task GetCongregationOptions_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CongregationOptionQueryDTO { CongregationType = 2, Search = "Sis" };

            var result = await Controller().GetCongregationOptions(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCongregationLogo_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetCongregationLogo(4);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal(4, _service.LastArgument);
        }

        [Fact]
        public async Task GetCongregationLogo_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetCongregationLogo(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveCongregation_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new CongregationDTO { Name = "Society" };

            var result = await Controller().SaveCongregation(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationService.AddCongregationAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task UpdateCongregation_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var input = new CongregationUpdateDTO { Id = 3 };

            var result = await Controller().UpdateCongregation(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveCongregationLogo_ServiceSucceeds_ReturnsOkAndPassesTheUpload()
        {
            var input = new CongregationLogoDTO { Id = 3 };

            var result = await Controller().SaveCongregationLogo(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationService.SaveCongregationLogoAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task DeleteCongregation_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.DeleteSuccess };

            var result = await Controller().DeleteCongregation(5);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationService.DeleteCongregationAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteCongregationLogo_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteCongregationLogo(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationService.DeleteCongregationLogoAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Theory]
        [InlineData(401)]
        [InlineData(500)]
        public async Task GetCongregations_ServiceRefuses_ReturnsTheMappedStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetCongregations(new CongregationQueryDTO());

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        [Theory]
        [InlineData(401)]
        [InlineData(500)]
        public async Task GetCongregationOptions_ServiceRefuses_ReturnsTheMappedStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetCongregationOptions(new CongregationOptionQueryDTO());

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
