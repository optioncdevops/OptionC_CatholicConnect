namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Organization
{
    /// <summary>
    /// Tests for <see cref="OrganizationController"/>: the class is protected by the token and the Organizations right, each action has its verb and catalog name,
    /// calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer; no result carries a logo file name.
    /// </summary>
    public class OrganizationControllerTests
    {
        private readonly FakeOrganizationService _service = new();

        private OrganizationController Controller()
        {
            return new OrganizationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheOrganizationsRight()
        {
            Assert.NotNull(typeof(OrganizationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.Organizations, typeof(OrganizationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbsAndCatalogNames()
        {
            var type = typeof(OrganizationController);
            foreach (string action in new[] { nameof(OrganizationController.GetOrganizations), nameof(OrganizationController.GetOrganization), nameof(OrganizationController.GetOrganizationOptions) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(OrganizationController.SaveOrganization)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(OrganizationController.UpdateOrganization)));
            foreach (string action in new[] { nameof(OrganizationController.GetOrganizations), nameof(OrganizationController.GetOrganization), nameof(OrganizationController.GetOrganizationOptions), nameof(OrganizationController.SaveOrganization), nameof(OrganizationController.UpdateOrganization) })
            {
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, action)).Name);
            }
        }

        [Fact]
        public void LogoActions_HaveTheirVerbsAndCatalogNames_AndTheUploadIsAForm()
        {
            var type = typeof(OrganizationController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(OrganizationController.GetOrganizationLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(OrganizationController.SaveOrganizationLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(OrganizationController.DeleteOrganizationLogo)));
            foreach (string action in new[] { nameof(OrganizationController.GetOrganizationLogo), nameof(OrganizationController.SaveOrganizationLogo), nameof(OrganizationController.DeleteOrganizationLogo) })
            {
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, action)).Name);
            }

            Assert.NotNull(type.GetMethod(nameof(OrganizationController.SaveOrganizationLogo))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public async Task GetOrganizationLogo_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetOrganizationLogo(1005);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal(1005, _service.LastArgument);
        }

        [Fact]
        public async Task SaveOrganizationLogo_ServiceSucceeds_Returns200AndPassesTheInput()
        {
            var input = new OrganizationLogoDTO { OrganizationId = 1005 };

            var result = await Controller().SaveOrganizationLogo(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteOrganizationLogo_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteOrganizationLogo(1005);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationService.DeleteOrganizationLogoAsync)], _service.Calls);
        }

        [Fact]
        public void Bodies_AreJson()
        {
            Assert.NotNull(typeof(OrganizationController).GetMethod(nameof(OrganizationController.SaveOrganization))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(OrganizationController).GetMethod(nameof(OrganizationController.UpdateOrganization))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public void Inputs_DoNotAcceptAnAuditValue()
        {
            foreach (var type in new[] { typeof(OrganizationCreateDTO), typeof(OrganizationUpdateDTO), typeof(OrganizationAccessItemDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("UserId", names);
            }
        }

        [Fact]
        public void Results_NeverCarryAPassword()
        {
            foreach (var type in new[] { typeof(OrganizationResult), typeof(OrganizationSaveResult), typeof(OrganizationAccessSaveResult), typeof(OrganizationAccessResult) })
            {
                Assert.DoesNotContain(type.GetProperties(), property => property.Name.Contains("Password", StringComparison.Ordinal));
            }
        }

        [Fact]
        public async Task GetOrganizationOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetOrganizationOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationService.GetOrganizationOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveOrganization_ServiceCreates_Returns201AndPassesTheInput()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new OrganizationCreateDTO { OrganizationName = "New" };

            var result = await Controller().SaveOrganization(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveOrganization_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = "This Email Is Already Used By Another Organization." };

            var result = await Controller().SaveOrganization(new OrganizationCreateDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateOrganization_ServiceSucceeds_Returns200AndPassesTheInput()
        {
            var input = new OrganizationUpdateDTO { OrganizationId = 1005 };

            var result = await Controller().UpdateOrganization(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationService.UpdateOrganizationAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateOrganization_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = "Select A Valid State And Country." };

            var result = await Controller().UpdateOrganization(new OrganizationUpdateDTO { OrganizationId = 1005 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public void Results_NeverCarryALogoFileName()
        {
            foreach (var type in new[] { typeof(OrganizationBaseResult), typeof(OrganizationListResult), typeof(OrganizationResult) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("Logo", names);
                Assert.DoesNotContain("FileName", names);
            }
        }

        [Fact]
        public async Task GetOrganizations_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new OrganizationQueryDTO { Search = "Dev", SortBy = "endDate", SortDescending = true };

            var result = await Controller().GetOrganizations(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationService.GetOrganizationListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetOrganization_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetOrganization(1005);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationService.GetOrganizationByIdAsync)], _service.Calls);
            Assert.Equal(1005, _service.LastArgument);
        }

        [Fact]
        public async Task GetOrganization_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetOrganization(99);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }

        [Fact]
        public async Task GetOrganization_ServiceAnswersBadRequest_Returns400()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.BadRequest, StatusMessage = ErrorMessages.BadRequest };

            var result = await Controller().GetOrganization(0);

            Assert.Equal(StatusCodes.Status400BadRequest, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetOrganizations_ServiceFails_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetOrganizations(new OrganizationQueryDTO());

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }
    }
}
