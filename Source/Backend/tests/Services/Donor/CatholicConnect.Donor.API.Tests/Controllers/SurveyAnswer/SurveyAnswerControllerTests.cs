namespace CatholicConnect.Donor.API.Tests.Controllers.SurveyAnswer
{
    /// <summary>
    /// Tests of SurveyAnswerController: a token and the Donor role on the class (the legacy answer APIs took the donor from the browser, defect
    /// 1), the reads GETs and the save a POST, no donor in the inputs, the service call and the status mapping.
    /// </summary>
    public class SurveyAnswerControllerTests
    {
        private readonly FakeSurveyAnswerService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private SurveyAnswerController Controller()
        {
            return new SurveyAnswerController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token and the Donor role; Save is a POST; no input names the donor.</summary>
        [Fact]
        public void Class_IsDonorOnly()
        {
            Type[] inputs = [typeof(SurveyEventDTO), typeof(SurveyAnswerKeyDTO), typeof(SurveyAnswerSaveDTO), typeof(SurveyAnswerItemDTO)];

            Assert.NotNull(typeof(SurveyAnswerController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Donor], typeof(SurveyAnswerController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.NotEmpty(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SurveyAnswerController), nameof(SurveyAnswerController.Save)));
            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "DonorId" or "UserId" or "ParticipantId");
        }

        /// <summary>Every action calls its service method and answers its status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Actions_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var save = new SurveyAnswerSaveDTO { SurveyId = 4, EventId = 27 };

            IActionResult[] results =
            [
                await Controller().GetForEvent(new SurveyEventDTO { EventId = 27 }),
                await Controller().GetMine(new SurveyQueryDTO()),
                await Controller().GetMyAnswers(new SurveyAnswerKeyDTO { SurveyId = 4, EventId = 27 }),
                await Controller().Save(save)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(ISurveyAnswerService.GetForEventAsync), nameof(ISurveyAnswerService.GetMineAsync), nameof(ISurveyAnswerService.GetMyAnswersAsync), nameof(ISurveyAnswerService.SaveAsync)], _service.Calls);
            Assert.Same(save, _service.LastArguments[0]);
        }
    }
}
