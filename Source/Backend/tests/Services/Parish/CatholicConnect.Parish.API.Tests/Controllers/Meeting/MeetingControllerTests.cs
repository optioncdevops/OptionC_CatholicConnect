namespace CatholicConnect.Parish.API.Tests.Controllers.Meeting
{
    /// <summary>
    /// Tests for <see cref="CouncilMeetingController"/>, <see cref="AssociationMeetingController"/> and <see cref="CommunityMeetingController"/> over
    /// <see cref="MeetingControllerBase"/>: each class is protected by the token and the menu feature of its ministry page, no action overrides it or is
    /// anonymous, the verbs and bindings are those of the base, each action passes the controller's ministry kind and the request values to its service method
    /// and maps the status of the ResultArgs to the HTTP answer, and the attachment read answers the PDF file itself.
    /// </summary>
    public class MeetingControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(MeetingControllerBase.GetMeetings), nameof(MeetingControllerBase.GetMeeting), nameof(MeetingControllerBase.GetMeetingOptions),
            nameof(MeetingControllerBase.GetMeetingAttachment), nameof(MeetingControllerBase.SaveMeeting), nameof(MeetingControllerBase.SaveMeetingAttachment),
            nameof(MeetingControllerBase.UpdateMeeting), nameof(MeetingControllerBase.DeleteMeeting), nameof(MeetingControllerBase.DeleteMeetingAttachment)
        ];

        private static readonly Dictionary<string, (Type Type, ParishFeature Feature, MinistryKind Kind, Func<IMeetingService, MeetingControllerBase> Create)> _controllers = new()
        {
            [nameof(CouncilMeetingController)] = (typeof(CouncilMeetingController), ParishFeature.Councils, MinistryKind.Council, service => new CouncilMeetingController(service)),
            [nameof(AssociationMeetingController)] = (typeof(AssociationMeetingController), ParishFeature.Associations, MinistryKind.Association, service => new AssociationMeetingController(service)),
            [nameof(CommunityMeetingController)] = (typeof(CommunityMeetingController), ParishFeature.Communities, MinistryKind.Community, service => new CommunityMeetingController(service))
        };

        private readonly FakeMeetingService _service = new();

        /// <summary>Gets every action of the base.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Gets each controller name with its menu feature.</summary>
        public static TheoryData<string, ParishFeature> Controllers { get; } = Features();

        /// <summary>Gets each controller name with its ministry kind.</summary>
        public static TheoryData<string, MinistryKind> Kinds { get; } = MinistryKinds();

        /// <summary>Builds the controller names with their menu features.</summary>
        /// <returns>The theory data.</returns>
        private static TheoryData<string, ParishFeature> Features()
        {
            var data = new TheoryData<string, ParishFeature>();
            foreach (var entry in _controllers)
            {
                data.Add(entry.Key, entry.Value.Feature);
            }

            return data;
        }

        /// <summary>Builds the controller names with their ministry kinds.</summary>
        /// <returns>The theory data.</returns>
        private static TheoryData<string, MinistryKind> MinistryKinds()
        {
            var data = new TheoryData<string, MinistryKind>();
            foreach (var entry in _controllers)
            {
                data.Add(entry.Key, entry.Value.Kind);
            }

            return data;
        }

        /// <summary>Gives a controller an HTTP context.</summary>
        /// <typeparam name="T">The controller type.</typeparam>
        /// <param name="controller">The controller.</param>
        /// <returns>The same controller.</returns>
        private static T WithContext<T>(T controller) where T : ControllerBase
        {
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        /// <summary>Creates a controller by name over the fake service.</summary>
        /// <param name="name">The controller name.</param>
        /// <returns>The controller with an HTTP context.</returns>
        private MeetingControllerBase Create(string name)
        {
            return WithContext(_controllers[name].Create(_service));
        }

        /// <summary>Each controller requires a token and the feature of its ministry page and derives from the base.</summary>
        /// <param name="name">The controller name.</param>
        /// <param name="feature">The expected feature.</param>
        [Theory]
        [MemberData(nameof(Controllers))]
        public void Class_RequiresATokenAndItsOwnFeature(string name, ParishFeature feature)
        {
            var controller = _controllers[name].Type;
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(feature, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.True(typeof(MeetingControllerBase).IsAssignableFrom(controller));
        }

        /// <summary>No action of the base carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(MeetingControllerBase), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(MeetingControllerBase), action));
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _actions.Where(name => name.StartsWith("Get", StringComparison.Ordinal)))
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MeetingControllerBase), action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MeetingControllerBase), nameof(MeetingControllerBase.SaveMeeting)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MeetingControllerBase), nameof(MeetingControllerBase.SaveMeetingAttachment)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MeetingControllerBase), nameof(MeetingControllerBase.UpdateMeeting)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MeetingControllerBase), nameof(MeetingControllerBase.DeleteMeeting)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MeetingControllerBase), nameof(MeetingControllerBase.DeleteMeetingAttachment)));
        }

        /// <summary>The add and the update read their bodies as JSON.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(MeetingControllerBase.SaveMeeting))]
        [InlineData(nameof(MeetingControllerBase.UpdateMeeting))]
        public void Writes_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(MeetingControllerBase).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The attachment upload reads its body as a form.</summary>
        [Fact]
        public void SaveMeetingAttachment_ReadsItsBodyAsAForm()
        {
            Assert.NotNull(typeof(MeetingControllerBase).GetMethod(nameof(MeetingControllerBase.SaveMeetingAttachment))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
        }

        /// <summary>The reads and the deletes read every value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(MeetingControllerBase.GetMeetings))]
        [InlineData(nameof(MeetingControllerBase.GetMeeting))]
        [InlineData(nameof(MeetingControllerBase.GetMeetingOptions))]
        [InlineData(nameof(MeetingControllerBase.GetMeetingAttachment))]
        [InlineData(nameof(MeetingControllerBase.DeleteMeeting))]
        [InlineData(nameof(MeetingControllerBase.DeleteMeetingAttachment))]
        public void ReadsAndDeletes_ReadTheQueryString(string action)
        {
            Assert.All(typeof(MeetingControllerBase).GetMethod(action)!.GetParameters(), parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
        }

        /// <summary>No request carries a parish, an audit value, a kind or a stored file name.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAKindOrAnAuditValue()
        {
            foreach (var type in new[] { typeof(MeetingDTO), typeof(MeetingUpdateDTO), typeof(MeetingQueryDTO), typeof(MeetingAttachmentDTO), typeof(MeetingActionItemDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("Kind", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("StoredFileName", names);
            }
        }

        /// <summary>Every action passes the controller's kind and the request values to its service method.</summary>
        /// <param name="name">The controller name.</param>
        /// <param name="kind">The expected ministry kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task EveryAction_PassesTheControllerKindAndTheValues(string name, MinistryKind kind)
        {
            var controller = Create(name);
            var query = new MeetingQueryDTO { MinistryId = 3, Search = "Mo" };
            var add = new MeetingDTO { Name = "Monthly Meeting", MinistryId = 3 };
            var upload = new MeetingAttachmentDTO { MeetingId = 5 };
            var update = new MeetingUpdateDTO { Id = 5, Name = "Monthly Meeting" };

            await controller.GetMeetings(query);
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(kind, _service.LastKind);
            await controller.GetMeeting(5);
            Assert.Equal(5, _service.LastArgument);
            Assert.Equal(kind, _service.LastKind);
            await controller.GetMeetingOptions(3);
            Assert.Equal(3, _service.LastArgument);
            Assert.Equal(kind, _service.LastKind);
            await controller.GetMeetingAttachment(5, 8);
            Assert.Equal(8, _service.LastArgument);
            Assert.Equal(5, _service.LastMeetingId);
            Assert.Equal(kind, _service.LastKind);
            await controller.SaveMeeting(add);
            Assert.Same(add, _service.LastArgument);
            Assert.Equal(kind, _service.LastKind);
            await controller.SaveMeetingAttachment(upload);
            Assert.Same(upload, _service.LastArgument);
            Assert.Equal(kind, _service.LastKind);
            await controller.UpdateMeeting(update);
            Assert.Same(update, _service.LastArgument);
            Assert.Equal(kind, _service.LastKind);
            await controller.DeleteMeeting(5);
            Assert.Equal(5, _service.LastArgument);
            Assert.Equal(kind, _service.LastKind);
            var result = await controller.DeleteMeetingAttachment(5, 9);
            Assert.Equal(9, _service.LastArgument);
            Assert.Equal(5, _service.LastMeetingId);
            Assert.Equal(kind, _service.LastKind);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(
                [
                    nameof(IMeetingService.GetMeetingsAsync), nameof(IMeetingService.GetMeetingAsync), nameof(IMeetingService.GetOptionsAsync),
                    nameof(IMeetingService.GetAttachmentAsync), nameof(IMeetingService.AddMeetingAsync), nameof(IMeetingService.AddAttachmentAsync),
                    nameof(IMeetingService.UpdateMeetingAsync), nameof(IMeetingService.DeleteMeetingAsync), nameof(IMeetingService.RemoveAttachmentAsync)
                ],
                _service.Calls);
        }

        /// <summary>The reads map the service status to the HTTP answer.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Reads_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = WithContext(new AssociationMeetingController(_service));

            Assert.Equal(http, ActionResults.StatusOf(await controller.GetMeetings(new MeetingQueryDTO { MinistryId = 3 })));
            Assert.Equal(http, ActionResults.StatusOf(await controller.GetMeeting(5)));
            Assert.Equal(http, ActionResults.StatusOf(await controller.GetMeetingOptions(3)));
            Assert.Equal(MinistryKind.Association, _service.LastKind);
        }

        /// <summary>The add maps the service status to the HTTP answer.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveMeeting_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var input = new MeetingDTO { Name = "Monthly Meeting", MinistryId = 3 };

            var result = await WithContext(new CouncilMeetingController(_service)).SaveMeeting(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal(MinistryKind.Council, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>The update maps the service status to the HTTP answer.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task UpdateMeeting_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await WithContext(new CommunityMeetingController(_service)).UpdateMeeting(new MeetingUpdateDTO { Id = 5 });

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal(MinistryKind.Community, _service.LastKind);
        }

        /// <summary>The attachment upload maps the service status to the HTTP answer.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveMeetingAttachment_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var input = new MeetingAttachmentDTO { MeetingId = 5 };

            var result = await WithContext(new AssociationMeetingController(_service)).SaveMeetingAttachment(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal(MinistryKind.Association, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>The deletes map the service status to the HTTP answer.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Deletes_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = WithContext(new CouncilMeetingController(_service));

            Assert.Equal(http, ActionResults.StatusOf(await controller.DeleteMeeting(5)));
            Assert.Equal(http, ActionResults.StatusOf(await controller.DeleteMeetingAttachment(5, 9)));
            Assert.Equal(MinistryKind.Council, _service.LastKind);
        }

        /// <summary>The attachment read answers the PDF file itself, with nosniff.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMeetingAttachment_ServiceReturnsAFile_ReturnsThePdfFile()
        {
            byte[] content = [0x25, 0x50, 0x44, 0x46, 0x2D, 1, 2];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = ParishFilePaths.PdfContentType } };
            var controller = WithContext(new CommunityMeetingController(_service));

            var result = await controller.GetMeetingAttachment(5, 8);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("application/pdf", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
            Assert.Equal(MinistryKind.Community, _service.LastKind);
            Assert.Equal(5, _service.LastMeetingId);
            Assert.Equal(8, _service.LastArgument);
        }

        /// <summary>The attachment read answers the envelope with 404 when the service finds nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMeetingAttachment_ServiceAnswersNotFound_Returns404WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await WithContext(new CouncilMeetingController(_service)).GetMeetingAttachment(5, 8);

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
        public async Task GetMeetingAttachment_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await WithContext(new AssociationMeetingController(_service)).GetMeetingAttachment(5, 8);

            Assert.IsNotType<FileContentResult>(result);
            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
