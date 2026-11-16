namespace CatholicConnect.Diocese.API.Tests.Controllers.Meeting
{
    /// <summary>
    /// Tests for the four meeting (minutes of meeting) controllers (one per ministry kind, sharing the actions of <see cref="MeetingControllerBase"/>): each is guarded by the feature of its own
    /// ministry, each action has its verb, passes the controller's ministry kind and the bound value to the service and maps the status of the ResultArgs to the HTTP answer. A program has
    /// no minutes, so there is no program meeting controller.
    /// </summary>
    public class MeetingControllerTests
    {
        private readonly FakeMeetingService _service = new();

        /// <summary>Gets the name of every meeting controller.</summary>
        public static TheoryData<string> Names { get; } = ["Association", "Council", "Commission", "Community"];

        private static MeetingControllerBase Create(string name, IMeetingService service)
        {
            return name switch
            {
                "Association" => new AssociationMeetingController(service),
                "Council" => new CouncilMeetingController(service),
                "Commission" => new CommissionMeetingController(service),
                _ => new CommunityMeetingController(service)
            };
        }

        private static (DioceseFeature Feature, MinistryKind Kind) Expected(string name)
        {
            return name switch
            {
                "Association" => (DioceseFeature.Associations, MinistryKind.Association),
                "Council" => (DioceseFeature.Council, MinistryKind.Council),
                "Commission" => (DioceseFeature.Commissions, MinistryKind.Commission),
                _ => (DioceseFeature.Communities, MinistryKind.Community)
            };
        }

        [Theory]
        [MemberData(nameof(Names))]
        public void Controller_RequiresATokenAndTheFeatureOfItsMinistry(string name)
        {
            var type = Create(name, _service).GetType();

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(Expected(name).Feature, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.True(typeof(MeetingControllerBase).IsAssignableFrom(type));
        }

        [Theory]
        [InlineData(nameof(MeetingControllerBase.GetMeetings), typeof(HttpGetAttribute))]
        [InlineData(nameof(MeetingControllerBase.GetMeeting), typeof(HttpGetAttribute))]
        [InlineData(nameof(MeetingControllerBase.GetMeetingOptions), typeof(HttpGetAttribute))]
        [InlineData(nameof(MeetingControllerBase.GetMeetingAttachment), typeof(HttpGetAttribute))]
        [InlineData(nameof(MeetingControllerBase.SaveMeeting), typeof(HttpPostAttribute))]
        [InlineData(nameof(MeetingControllerBase.SaveMeetingAttachment), typeof(HttpPostAttribute))]
        [InlineData(nameof(MeetingControllerBase.UpdateMeeting), typeof(HttpPutAttribute))]
        [InlineData(nameof(MeetingControllerBase.DeleteMeeting), typeof(HttpDeleteAttribute))]
        [InlineData(nameof(MeetingControllerBase.DeleteMeetingAttachment), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(MeetingControllerBase).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Base_PublicActionsAreExactlyTheNineMeetingActions()
        {
            string[] actions = [.. typeof(MeetingControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(9, actions.Length);
            Assert.Equal(actions.Order(), new[] { nameof(MeetingControllerBase.DeleteMeeting), nameof(MeetingControllerBase.DeleteMeetingAttachment), nameof(MeetingControllerBase.GetMeeting), nameof(MeetingControllerBase.GetMeetingAttachment), nameof(MeetingControllerBase.GetMeetingOptions), nameof(MeetingControllerBase.GetMeetings), nameof(MeetingControllerBase.SaveMeeting), nameof(MeetingControllerBase.SaveMeetingAttachment), nameof(MeetingControllerBase.UpdateMeeting) }.Order());
        }

        [Fact]
        public void Base_IsAbstractAndCarriesNoFeatureOfItsOwn()
        {
            Assert.True(typeof(MeetingControllerBase).IsAbstract);
            Assert.Null(typeof(MeetingControllerBase).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void NoProgramMeetingController_ExistsBecauseAProgramHasNoMinutes()
        {
            Assert.DoesNotContain(typeof(MeetingControllerBase).Assembly.GetTypes(), type => type.Name == "ProgramMeetingController");
        }

        [Theory]
        [MemberData(nameof(Names))]
        public async Task GetMeetings_PassesTheMinistryKindAndTheQuery(string name)
        {
            var query = new MeetingQueryDTO { OwnerId = 7 };

            var result = await Create(name, _service).GetMeetings(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMeetingService.GetMeetingListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(Expected(name).Kind, _service.LastKind);
        }

        [Theory]
        [MemberData(nameof(Names))]
        public async Task GetMeeting_PassesTheMinistryKindAndTheId(string name)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Create(name, _service).GetMeeting(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(5, _service.LastArgument);
            Assert.Equal(Expected(name).Kind, _service.LastKind);
        }

        [Fact]
        public async Task GetMeetingOptions_PassesTheQuery()
        {
            var query = new MeetingPersonQueryDTO { OwnerId = 3 };

            var result = await new CouncilMeetingController(_service).GetMeetingOptions(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(MinistryKind.Council, _service.LastKind);
        }

        [Fact]
        public async Task GetMeetingAttachment_ServiceReturnsTheFile_ReturnsAPdfFileResult()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = MeetingLimits.PdfContentType, FileName = "minutes.pdf" } };
            var key = new MeetingAttachmentKeyDTO { MeetingId = 5, AttachmentId = 6 };

            var controller = new CouncilMeetingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var result = await controller.GetMeetingAttachment(key);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(MeetingLimits.PdfContentType, file.ContentType);
            Assert.Equal("minutes.pdf", file.FileDownloadName);
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
            Assert.Same(key, _service.LastArgument);
            Assert.Equal(MinistryKind.Council, _service.LastKind);
        }

        [Fact]
        public async Task GetMeetingAttachment_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new CouncilMeetingController(_service).GetMeetingAttachment(new MeetingAttachmentKeyDTO());

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Names))]
        public async Task SaveMeeting_ServiceAnswersCreated_Returns201WithTheMinistryKind(string name)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new MeetingDTO { OwnerId = 4 };

            var result = await Create(name, _service).SaveMeeting(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMeetingService.AddMeetingAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
            Assert.Equal(Expected(name).Kind, _service.LastKind);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task SaveMeeting_ServiceRefuses_ReturnsTheMatchingStatus(int serviceStatus, int httpStatus)
        {
            _service.Answer = new ResultArgs { StatusCode = serviceStatus, StatusMessage = ErrorMessages.SaveFailed };

            var result = await new CouncilMeetingController(_service).SaveMeeting(new MeetingDTO());

            Assert.Equal(httpStatus, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveMeetingAttachment_ServiceAnswersCreated_Returns201AndPassesTheUpload()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new MeetingAttachmentDTO { MeetingId = 5 };

            var result = await new CommunityMeetingController(_service).SaveMeetingAttachment(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMeetingService.SaveAttachmentAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
            Assert.Equal(MinistryKind.Community, _service.LastKind);
        }

        [Theory]
        [MemberData(nameof(Names))]
        public async Task UpdateMeeting_ServiceSucceeds_ReturnsOkWithTheMinistryKind(string name)
        {
            var input = new MeetingUpdateDTO { Id = 5 };

            var result = await Create(name, _service).UpdateMeeting(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMeetingService.UpdateMeetingAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
            Assert.Equal(Expected(name).Kind, _service.LastKind);
        }

        [Theory]
        [MemberData(nameof(Names))]
        public async Task DeleteMeeting_ServiceSucceeds_ReturnsOkWithTheMinistryKind(string name)
        {
            var result = await Create(name, _service).DeleteMeeting(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMeetingService.DeleteMeetingAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
            Assert.Equal(Expected(name).Kind, _service.LastKind);
        }

        [Fact]
        public async Task DeleteMeetingAttachment_ServiceSucceeds_ReturnsOkAndPassesTheKey()
        {
            var key = new MeetingAttachmentKeyDTO { MeetingId = 5, AttachmentId = 6 };

            var result = await new AssociationMeetingController(_service).DeleteMeetingAttachment(key);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMeetingService.DeleteAttachmentAsync)], _service.Calls);
            Assert.Same(key, _service.LastArgument);
            Assert.Equal(MinistryKind.Association, _service.LastKind);
        }
    }
}
