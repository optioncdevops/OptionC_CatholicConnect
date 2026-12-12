namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="CatholicResourceController"/>: protected by the token and the Prayer Content feature (132), its actions with their verbs and binding, no request carries a parish or a user,
    /// each action (the file upload and removal included) calls its service method once with the request value and maps the status to the HTTP answer.
    /// </summary>
    public class CatholicResourceControllerTests
    {
        private readonly FakeStaffContentServices _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private CatholicResourceController Create()
        {
            return new CatholicResourceController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Content feature, declares exactly its actions and no action is anonymous or has its own feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerContentFeature_AndDeclaresItsActions()
        {
            var controller = typeof(CatholicResourceController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerContent, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(5, actions.Length);
            Assert.Contains(nameof(CatholicResourceController.GetCatholicResources), actions);
            Assert.Contains(nameof(CatholicResourceController.SaveCatholicResource), actions);
            Assert.Contains(nameof(CatholicResourceController.DeleteCatholicResource), actions);
            Assert.Contains(nameof(CatholicResourceController.UploadCatholicResourceFile), actions);
            Assert.Contains(nameof(CatholicResourceController.DeleteCatholicResourceFile), actions);
            foreach (string action in actions)
            {
                Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(controller, action));
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
            }
        }

        /// <summary>Each action carries its verb and binds the body or the query string.</summary>
        [Fact]
        public void Actions_CarryTheirVerbsAndBindings()
        {
            var controller = typeof(CatholicResourceController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(CatholicResourceController.GetCatholicResources)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(CatholicResourceController.SaveCatholicResource)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(controller, nameof(CatholicResourceController.DeleteCatholicResource)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(CatholicResourceController.UploadCatholicResourceFile)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(controller, nameof(CatholicResourceController.DeleteCatholicResourceFile)));

            Assert.NotNull(controller.GetMethod(nameof(CatholicResourceController.GetCatholicResources))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(CatholicResourceController.SaveCatholicResource))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(CatholicResourceController.DeleteCatholicResource))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(CatholicResourceController.UploadCatholicResourceFile))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(CatholicResourceController.DeleteCatholicResourceFile))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAUserOrAnAuditValue()
        {
            string[] names = [.. new[] { typeof(CatholicResourceDTO), typeof(CatholicResourceQueryDTO), typeof(CatholicResourceFileDTO) }.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("StoredFileName", names);
            Assert.DoesNotContain("OriginalFileName", names);
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new CatholicResourceQueryDTO();
            var input = new CatholicResourceDTO { Id = 5 };

            await controller.GetCatholicResources(query);
            Assert.Same(query, _service.LastArgument);
            await controller.SaveCatholicResource(input);
            Assert.Same(input, _service.LastArgument);
            await controller.DeleteCatholicResource(5);
            Assert.Equal(5, _service.LastArgument);

            Assert.Equal([nameof(ICatholicResourceService.GetCatholicResourcesAsync), nameof(ICatholicResourceService.SaveCatholicResourceAsync), nameof(ICatholicResourceService.DeleteCatholicResourceAsync)], _service.Calls);
        }

        /// <summary>The save maps 201 and 409, and the delete maps 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task StatusOfTheEnvelope_MapsToTheHttpAnswer()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Create().SaveCatholicResource(new CatholicResourceDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Exist };
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(await Create().SaveCatholicResource(new CatholicResourceDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Create().DeleteCatholicResource(9)));
        }

        /// <summary>The file actions pass the form and the identifier to their service methods, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task FileActions_PassTheValues()
        {
            var controller = Create();
            var input = new CatholicResourceFileDTO { Id = 5, File = new FormFile(new MemoryStream([0x25, 0x50, 0x44, 0x46]), 0, 4, "File", "a.pdf") };

            await controller.UploadCatholicResourceFile(input);
            Assert.Same(input, _service.LastArgument);
            await controller.DeleteCatholicResourceFile(5);
            Assert.Equal(5, _service.LastArgument);

            Assert.Equal([nameof(ICatholicResourceService.UploadCatholicResourceFileAsync), nameof(ICatholicResourceService.DeleteCatholicResourceFileAsync)], _service.Calls);
        }

        /// <summary>The upload maps 200, 404, 422 and 401, and the file removal maps 200 and 404.</summary>
        /// <param name="code">The status code of the envelope.</param>
        /// <param name="expected">The HTTP status expected.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        public async Task FileActions_MapTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.UpdatedSuccessfully };

            Assert.Equal(expected, ActionResults.StatusOf(await Create().UploadCatholicResourceFile(new CatholicResourceFileDTO { Id = 5 })));
            Assert.Equal(expected, ActionResults.StatusOf(await Create().DeleteCatholicResourceFile(5)));
        }
    }
}
