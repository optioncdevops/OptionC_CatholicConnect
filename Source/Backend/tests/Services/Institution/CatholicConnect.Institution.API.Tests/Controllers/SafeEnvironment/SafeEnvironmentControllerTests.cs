namespace CatholicConnect.Institution.API.Tests.Controllers.SafeEnvironment
{
    /// <summary>
    /// Tests for <see cref="SafeEnvironmentController"/> (Safe Environment tab, IN5): authorized, guarded by the Safe Environment right (feature 11), the verbs and bodies, each
    /// action calls its service method once and maps the status, and the copy download answers the file with its name.
    /// </summary>
    public class SafeEnvironmentControllerTests
    {
        private readonly FakeSafeEnvironmentService _service = new();

        [Fact]
        public void Class_IsAuthorizedAndGuardedBySafeEnvironment()
        {
            var type = typeof(SafeEnvironmentController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(InstitutionFeature.SafeEnvironment, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(SafeEnvironmentController.GetSafeEnvironment)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(SafeEnvironmentController.GetSafeEnvironmentFile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(SafeEnvironmentController.SaveSafeEnvironment)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(SafeEnvironmentController.UpdateSafeEnvironment)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(SafeEnvironmentController.DeleteSafeEnvironment)));
            Assert.NotNull(type.GetMethod(nameof(SafeEnvironmentController.SaveSafeEnvironment))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            Assert.NotNull(type.GetMethod(nameof(SafeEnvironmentController.UpdateSafeEnvironment))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Fact]
        public async Task GetSafeEnvironment_PassesTheStaffRow()
        {
            var result = await ActionResults.WithContext(new SafeEnvironmentController(_service)).GetSafeEnvironment(12);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISafeEnvironmentService.GetAsync)], _service.Calls);
            Assert.Equal(12, _service.LastArgument);
        }

        [Fact]
        public async Task GetSafeEnvironmentFile_File_AnswersTheFileWithItsName()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "application/pdf", FileName = "clearance.pdf" } };

            var result = await ActionResults.WithContext(new SafeEnvironmentController(_service)).GetSafeEnvironmentFile(7);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("clearance.pdf", file.FileDownloadName);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task SaveSafeEnvironment_Created_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };
            var input = new SafeEnvironmentDTO { StaffId = 12, BackgroundCheckResult = 1 };

            var result = await ActionResults.WithContext(new SafeEnvironmentController(_service)).SaveSafeEnvironment(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveSafeEnvironment_AlreadyRecorded_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = StaffTrackingMessages.AlreadyRecorded };

            var result = await ActionResults.WithContext(new SafeEnvironmentController(_service)).SaveSafeEnvironment(new SafeEnvironmentDTO { StaffId = 12 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateAndDelete_MapTheStatus()
        {
            var controller = ActionResults.WithContext(new SafeEnvironmentController(_service));

            var updated = await controller.UpdateSafeEnvironment(new SafeEnvironmentUpdateDTO { Id = 4 });
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            var deleted = await controller.DeleteSafeEnvironment(99);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(updated));
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(deleted));
            Assert.Equal([nameof(ISafeEnvironmentService.UpdateAsync), nameof(ISafeEnvironmentService.DeleteAsync)], _service.Calls);
        }
    }
}
