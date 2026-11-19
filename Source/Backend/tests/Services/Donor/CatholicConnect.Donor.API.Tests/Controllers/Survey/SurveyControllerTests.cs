namespace CatholicConnect.Donor.API.Tests.Controllers.Survey
{
    /// <summary>
    /// Tests of SurveyController: a token on the class, every action with its own role (the organisation's surveys are the Admin's, the default
    /// survey the SuperAdmin's, the image every role's; the legacy upload actions were anonymous, defect 3), the verbs (no state change by GET,
    /// defect 5), no organisation, creator or default flag in the inputs (defect 1), the service call and the status mapping.
    /// </summary>
    public class SurveyControllerTests
    {
        private readonly FakeSurveyService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private SurveyController Controller()
        {
            return new SurveyController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token, nothing is anonymous, and every action carries its own role.</summary>
        [Fact]
        public void Class_NeedsATokenAndEveryActionHasARole()
        {
            var actions = typeof(SurveyController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.NotNull(typeof(SurveyController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.All(actions, method => Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>()));
            Assert.All(actions, method => Assert.NotNull(method.GetCustomAttribute<DonorRoleAccessAttribute>()));
        }

        /// <summary>Each action has its roles.</summary>
        /// <param name="action">The action.</param>
        /// <param name="roles">The roles, comma-separated.</param>
        [Theory]
        [InlineData(nameof(SurveyController.GetList), "Admin")]
        [InlineData(nameof(SurveyController.GetEventPicker), "Admin")]
        [InlineData(nameof(SurveyController.GetDefaultSurveyEvents), "Admin")]
        [InlineData(nameof(SurveyController.GetDefault), "SuperAdmin")]
        [InlineData(nameof(SurveyController.GetById), "Admin,SuperAdmin")]
        [InlineData(nameof(SurveyController.Create), "Admin,SuperAdmin")]
        [InlineData(nameof(SurveyController.UploadImage), "Admin,SuperAdmin")]
        [InlineData(nameof(SurveyController.Update), "Admin,SuperAdmin")]
        [InlineData(nameof(SurveyController.Delete), "Admin")]
        [InlineData(nameof(SurveyController.GetImage), "SuperAdmin,Admin,Donor")]
        public void Actions_HaveTheirRoles(string action, string roles)
        {
            ArgumentNullException.ThrowIfNull(roles);
            var actual = Assert.Single(ActionResults.AttributesOf<DonorRoleAccessAttribute>(typeof(SurveyController), action)).Roles;

            Assert.Equal(roles.Split(',').Select(Enum.Parse<DonorRole>).Order(), actual.Order());
        }

        /// <summary>The reads are GETs, Create and UploadImage POSTs, Update a PUT and Delete a DELETE.</summary>
        /// <param name="action">The action.</param>
        /// <param name="verb">The verb attribute.</param>
        [Theory]
        [InlineData(nameof(SurveyController.GetList), typeof(HttpGetAttribute))]
        [InlineData(nameof(SurveyController.GetById), typeof(HttpGetAttribute))]
        [InlineData(nameof(SurveyController.GetImage), typeof(HttpGetAttribute))]
        [InlineData(nameof(SurveyController.Create), typeof(HttpPostAttribute))]
        [InlineData(nameof(SurveyController.UploadImage), typeof(HttpPostAttribute))]
        [InlineData(nameof(SurveyController.Update), typeof(HttpPutAttribute))]
        [InlineData(nameof(SurveyController.Delete), typeof(HttpDeleteAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(SurveyController), action), attribute => attribute.GetType() == verb);
        }

        /// <summary>No input names the organisation, the creator, the default flag or a role.</summary>
        [Fact]
        public void Inputs_CarryNoScope()
        {
            Type[] inputs = [typeof(SurveyCreateDTO), typeof(SurveyUpdateDTO), typeof(SurveyImageDTO), typeof(SurveyKeyDTO), typeof(SurveyQuestionInputDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "OrgId" or "OrganizationId" or "CreatedBy" or "IsDefault" or "Isdefaultsurvey" or "UserId" or "RoleId" or "ImageName");
        }

        /// <summary>Every action passes its input to its service method and answers the service status; GetImage answers the file.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Actions_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var query = new SurveyQueryDTO();
            var key = new SurveyKeyDTO { SurveyId = 4 };
            var create = new SurveyCreateDTO { EventId = 27, SurveyTitle = "Retreat" };
            var update = new SurveyUpdateDTO { SurveyId = 4, SurveyTitle = "Retreat" };

            IActionResult[] results =
            [
                await Controller().GetList(query),
                await Controller().GetEventPicker(),
                await Controller().GetDefaultSurveyEvents(query),
                await Controller().GetDefault(),
                await Controller().GetById(key),
                await Controller().Create(create),
                await Controller().UploadImage(new SurveyImageDTO { SurveyId = 4 }),
                await Controller().Update(update),
                await Controller().Delete(key)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(ISurveyService.GetListAsync), nameof(ISurveyService.GetEventPickerAsync), nameof(ISurveyService.GetDefaultSurveyEventsAsync), nameof(ISurveyService.GetDefaultAsync), nameof(ISurveyService.GetByIdAsync), nameof(ISurveyService.CreateAsync), nameof(ISurveyService.UploadImageAsync), nameof(ISurveyService.UpdateAsync), nameof(ISurveyService.DeleteAsync)], _service.Calls);
            Assert.Same(key, _service.LastArguments[0]);
        }

        /// <summary>GetImage answers the file of the service with its media type, and a refusal as its status.</summary>
        [Fact]
        public async Task GetImage_File_IsReturned()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = "image/png" } };
            var file = Assert.IsType<FileContentResult>(await Controller().GetImage(new SurveyKeyDTO { SurveyId = 4 }));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            var missing = await Controller().GetImage(new SurveyKeyDTO { SurveyId = 4 });

            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(missing));
        }
    }
}
