namespace CatholicConnect.Institution.API.Tests.Controllers.StaffRecognition
{
    /// <summary>
    /// Tests for <see cref="StaffRecognitionController"/> (Role History and Recognition tabs, IN5): authorized, guarded by the Staff right (feature 3), the verbs and bodies,
    /// each action calls its service method once and maps the status.
    /// </summary>
    public class StaffRecognitionControllerTests
    {
        private readonly FakeStaffRecognitionService _service = new();

        [Fact]
        public void Class_IsAuthorizedAndGuardedByStaff()
        {
            var type = typeof(StaffRecognitionController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(InstitutionFeature.Staff, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(StaffRecognitionController.GetServiceRecord)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(StaffRecognitionController.GetStaffRecognitions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(StaffRecognitionController.GetStaffRecognitionById)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(StaffRecognitionController.SaveStaffRecognition)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(StaffRecognitionController.UpdateStaffRecognition)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(StaffRecognitionController.DeleteStaffRecognition)));
            Assert.NotNull(type.GetMethod(nameof(StaffRecognitionController.SaveStaffRecognition))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(StaffRecognitionController.UpdateStaffRecognition))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Fact]
        public async Task Reads_CallTheirServiceMethods()
        {
            var controller = ActionResults.WithContext(new StaffRecognitionController(_service));
            var query = new StaffRecognitionQueryDTO { StaffId = 12 };

            await controller.GetServiceRecord(12);
            await controller.GetStaffRecognitionById(3);
            var page = await controller.GetStaffRecognitions(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(page));
            Assert.Equal([nameof(IStaffRecognitionService.GetServiceRecordAsync), nameof(IStaffRecognitionService.GetByIdAsync), nameof(IStaffRecognitionService.GetListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task SaveStaffRecognition_MilestoneAwarded_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = StaffTrackingMessages.MilestoneAwarded };
            var input = new StaffRecognitionDTO { StaffId = 12, Title = "5 Years Of Service", MilestoneYears = 5 };

            var result = await ActionResults.WithContext(new StaffRecognitionController(_service)).SaveStaffRecognition(input);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateAndDelete_MapTheStatus()
        {
            var controller = ActionResults.WithContext(new StaffRecognitionController(_service));

            var updated = await controller.UpdateStaffRecognition(new StaffRecognitionUpdateDTO { Id = 3, Title = "Teacher Of The Year" });
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            var deleted = await controller.DeleteStaffRecognition(99);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(updated));
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(deleted));
        }
    }
}
