namespace CatholicConnect.Parish.API.Tests.Controllers.MyMinistry
{
    /// <summary>
    /// Tests for <see cref="MyMinistryController"/>: the class is protected by the token and the Groups feature (102), no action overrides it or is anonymous,
    /// every action is a GET reading the query string, no request carries a parish or a user, each action passes the request values to its service method and
    /// maps the status of the ResultArgs to the HTTP answer, and the attachment read answers the PDF file itself.
    /// </summary>
    public class MyMinistryControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(MyMinistryController.GetMyMinistries), nameof(MyMinistryController.GetMyMinistry), nameof(MyMinistryController.GetMyMinistryActivities),
            nameof(MyMinistryController.GetMyMinistryMeetings), nameof(MyMinistryController.GetMyMinistryMeeting), nameof(MyMinistryController.GetMyMinistryAttachment)
        ];

        private readonly FakeMyMinistryService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private MyMinistryController Create()
        {
            return new MyMinistryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Groups feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheGroupsFeature()
        {
            var controller = typeof(MyMinistryController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.MinistryGroups, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(102, (int)ParishFeature.MinistryGroups);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(MyMinistryController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(MyMinistryController), action));
        }

        /// <summary>Every action is a GET and the controller declares no other public action.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_AreGets(string action)
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MyMinistryController), action));
            Assert.Empty(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MyMinistryController), action));
            Assert.Empty(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MyMinistryController), action));
            Assert.Empty(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MyMinistryController), action));
        }

        /// <summary>The controller declares exactly the six reads.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheSixReads()
        {
            string[] actions = [.. typeof(MyMinistryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Every action reads every value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_ReadTheQueryString(string action)
        {
            Assert.All(typeof(MyMinistryController).GetMethod(action)!.GetParameters(), parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAUser()
        {
            string[] names = [.. typeof(MyMinistryQueryDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.All(
                typeof(MyMinistryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId"));
        }

        /// <summary>Every action passes the request values to its service method.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var activities = new MyMinistryQueryDTO { Id = 3, Search = "Fe" };
            var meetings = new MyMinistryQueryDTO { Id = 3, Search = "Mo" };

            await controller.GetMyMinistries();
            Assert.Null(_service.LastArgument);
            await controller.GetMyMinistry(3);
            Assert.Equal(3, _service.LastArgument);
            await controller.GetMyMinistryActivities(activities);
            Assert.Same(activities, _service.LastArgument);
            await controller.GetMyMinistryMeetings(meetings);
            Assert.Same(meetings, _service.LastArgument);
            await controller.GetMyMinistryMeeting(3, 5);
            Assert.Equal(5, _service.LastArgument);
            Assert.Equal(3, _service.LastMinistryId);
            var result = await controller.GetMyMinistryAttachment(3, 5, 8);
            Assert.Equal(8, _service.LastArgument);
            Assert.Equal(3, _service.LastMinistryId);
            Assert.Equal(5, _service.LastMeetingId);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(
                [
                    nameof(IMyMinistryService.GetMyMinistriesAsync), nameof(IMyMinistryService.GetMyMinistryAsync), nameof(IMyMinistryService.GetActivitiesAsync),
                    nameof(IMyMinistryService.GetMeetingsAsync), nameof(IMyMinistryService.GetMeetingAsync), nameof(IMyMinistryService.GetAttachmentAsync)
                ],
                _service.Calls);
        }

        /// <summary>The reads map the service status to the HTTP answer and return the envelope.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Reads_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetMyMinistries(), await controller.GetMyMinistry(3), await controller.GetMyMinistryActivities(new MyMinistryQueryDTO { Id = 3 }),
                await controller.GetMyMinistryMeetings(new MyMinistryQueryDTO { Id = 3 }), await controller.GetMyMinistryMeeting(3, 5)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }

        /// <summary>The attachment read answers the PDF file itself, with nosniff.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMinistryAttachment_ServiceReturnsAFile_ReturnsThePdfFile()
        {
            byte[] content = [0x25, 0x50, 0x44, 0x46, 0x2D, 1, 2];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = ParishFilePaths.PdfContentType } };
            var controller = Create();

            var result = await controller.GetMyMinistryAttachment(3, 5, 8);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("application/pdf", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
            Assert.Equal(3, _service.LastMinistryId);
            Assert.Equal(5, _service.LastMeetingId);
            Assert.Equal(8, _service.LastArgument);
        }

        /// <summary>The attachment read answers the envelope with 404 when the service finds nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMinistryAttachment_ServiceAnswersNotFound_Returns404WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Create().GetMyMinistryAttachment(3, 5, 8);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }

        /// <summary>The attachment read answers the envelope with the mapped status when the service refuses or fails.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetMyMinistryAttachment_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().GetMyMinistryAttachment(3, 5, 8);

            Assert.IsNotType<FileContentResult>(result);
            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
