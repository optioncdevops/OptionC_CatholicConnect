namespace CatholicConnect.Institution.API.Tests.Controllers.JobRole
{
    /// <summary>
    /// Tests for <see cref="JobRoleController"/> (Job Roles, IN32): authorized, guarded by the Job Roles right except the staff form's option list (Staff right), the verbs and
    /// bodies, and each action calls its service method once and maps the status.
    /// </summary>
    public class JobRoleControllerTests
    {
        private readonly FakeJobRoleService _service = new();

        [Fact]
        public void Class_IsAuthorizedAndGuardedByJobRoles_OptionsByStaff()
        {
            var type = typeof(JobRoleController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(InstitutionFeature.JobRoles, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(InstitutionFeature.Staff, type.GetMethod(nameof(JobRoleController.GetJobRoleOptions))!.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(JobRoleController.GetJobRoles)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(JobRoleController.GetJobRoleById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(JobRoleController.GetJobRoleOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(JobRoleController.GetJobRoleCategories)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(JobRoleController.SaveJobRole)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(JobRoleController.UpdateJobRole)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(JobRoleController.DeleteJobRole)));
            Assert.NotNull(type.GetMethod(nameof(JobRoleController.SaveJobRole))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(JobRoleController.UpdateJobRole))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
            }
        }

        [Fact]
        public async Task GetJobRoles_PassesTheQuery()
        {
            var query = new JobRoleQueryDTO { Search = "Te" };

            var result = await ActionResults.WithContext(new JobRoleController(_service)).GetJobRoles(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetJobRoleById_OtherInstitution_ReturnsNotFound()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await ActionResults.WithContext(new JobRoleController(_service)).GetJobRoleById(99);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(99, _service.LastArgument);
        }

        [Fact]
        public async Task GetJobRoleOptionsAndCategories_CallTheirServiceMethods()
        {
            var controller = ActionResults.WithContext(new JobRoleController(_service));

            await controller.GetJobRoleOptions();
            await controller.GetJobRoleCategories();

            Assert.Equal([nameof(IJobRoleService.GetOptionsAsync), nameof(IJobRoleService.GetCategoriesAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveJobRole_Created_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 5 };
            var input = new JobRoleBaseDTO { Name = "Librarian", RoleCategoryId = 9 };

            var result = await ActionResults.WithContext(new JobRoleController(_service)).SaveJobRole(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateJobRole_NameTaken_ReturnsConflict()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = JobRoleMessages.NameExists };

            var result = await ActionResults.WithContext(new JobRoleController(_service)).UpdateJobRole(new JobRoleDTO { Id = 3, Name = "Teacher", RoleCategoryId = 3 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteJobRole_InUse_ReturnsConflict()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = JobRoleMessages.InUse };

            var result = await ActionResults.WithContext(new JobRoleController(_service)).DeleteJobRole(3);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IJobRoleService.DeleteAsync)], _service.Calls);
        }
    }
}
