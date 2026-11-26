namespace CatholicConnect.Parish.API.Tests.Controllers.MyMinistry
{
    /// <summary>
    /// Tests for <see cref="MyMinistryController"/>: the class is protected by the token and the Groups feature (102); no read overrides it and none is anonymous;
    /// the reads are GETs reading the query string; the four writes of the office bearers (P64) carry the Groups feature with ReadIsEnough, their verbs and
    /// their body or query binding; no request carries a parish, a user or a kind; each action passes the request values to its service method and maps the
    /// status of the ResultArgs to the HTTP answer, and the attachment read answers the PDF file itself.
    /// </summary>
    public class MyMinistryControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(MyMinistryController.GetMyMinistries), nameof(MyMinistryController.GetMyMinistry), nameof(MyMinistryController.GetMyMinistryActivities),
            nameof(MyMinistryController.GetMyMinistryMeetings), nameof(MyMinistryController.GetMyMinistryMeeting), nameof(MyMinistryController.GetMyMinistryAttachment),
            nameof(MyMinistryController.GetMyMinistryForEdit), nameof(MyMinistryController.GetMyMinistryOptions), nameof(MyMinistryController.GetMyMinistryMembers),
            nameof(MyMinistryController.GetMyMinistryMember), nameof(MyMinistryController.SearchMyMinistryPeople)
        ];

        private static readonly string[] _writes =
        [
            nameof(MyMinistryController.UpdateMyMinistry), nameof(MyMinistryController.SaveMyMinistryMember), nameof(MyMinistryController.UpdateMyMinistryMember),
            nameof(MyMinistryController.DeleteMyMinistryMember)
        ];

        private readonly FakeMyMinistryService _service = new();

        /// <summary>Gets every read of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Gets every write of the controller.</summary>
        public static TheoryData<string> Writes { get; } = [.. _writes];

        /// <summary>Gets every action that reads its values from the query string (the reads and the member removal).</summary>
        public static TheoryData<string> QueryActions { get; } = [.. _actions, nameof(MyMinistryController.DeleteMyMinistryMember)];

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
            Assert.False(controller.GetCustomAttribute<FeatureAccessAttribute>()!.ReadIsEnough);
            Assert.Equal(102, (int)ParishFeature.MinistryGroups);
        }

        /// <summary>No read carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(MyMinistryController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(MyMinistryController), action));
        }

        /// <summary>Every read is a GET.</summary>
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

        /// <summary>Every write carries the Groups feature with ReadIsEnough (the office-bearer rule of the service is the authority) and is not anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Writes))]
        public void Writes_CarryTheGroupsFeatureWithReadIsEnough(string action)
        {
            var access = Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(MyMinistryController), action));

            Assert.Equal(ParishFeature.MinistryGroups, access.Feature);
            Assert.True(access.ReadIsEnough);
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(MyMinistryController), action));
            Assert.Empty(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MyMinistryController), action));
        }

        /// <summary>The writes carry their verbs.</summary>
        [Fact]
        public void Writes_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MyMinistryController), nameof(MyMinistryController.SaveMyMinistryMember)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MyMinistryController), nameof(MyMinistryController.UpdateMyMinistry)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MyMinistryController), nameof(MyMinistryController.UpdateMyMinistryMember)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MyMinistryController), nameof(MyMinistryController.DeleteMyMinistryMember)));
        }

        /// <summary>The controller declares exactly the eleven reads and the four writes.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheReadsAndTheWrites()
        {
            string[] actions = [.. typeof(MyMinistryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Concat(_writes).Order(), actions.Order());
            Assert.Equal(15, actions.Length);
        }

        /// <summary>The body writes read their single body as JSON.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(MyMinistryController.UpdateMyMinistry))]
        [InlineData(nameof(MyMinistryController.SaveMyMinistryMember))]
        [InlineData(nameof(MyMinistryController.UpdateMyMinistryMember))]
        public void BodyWrites_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(MyMinistryController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>Every read and the member removal read every value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(QueryActions))]
        public void Actions_ReadTheQueryString(string action)
        {
            Assert.All(typeof(MyMinistryController).GetMethod(action)!.GetParameters(), parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
        }

        /// <summary>No request carries a parish, a user, an audit value or a kind (the kind is the edit right's).</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAUser()
        {
            Type[] requests = [typeof(MyMinistryQueryDTO), typeof(MyMinistryPeopleQueryDTO), typeof(MinistryUpdateDTO), typeof(MinistryMemberDTO), typeof(MinistryMemberUpdateDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("Kind", names);
            Assert.All(
                typeof(MyMinistryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "kind"));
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

        /// <summary>Every edit action of the office bearers passes the request values to its service method, once each.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryEditAction_PassesTheValues()
        {
            var controller = Create();
            var people = new MyMinistryPeopleQueryDTO { MinistryId = 3, PersonType = 10, Search = "Jo" };
            var ministry = new MinistryUpdateDTO { Id = 3, Name = "Parish Council" };
            var add = new MinistryMemberDTO { MinistryId = 3, PersonType = 10, PersonId = 21, ManagementRoleId = 2 };
            var update = new MinistryMemberUpdateDTO { Id = 9, PersonType = 10, PersonId = 21, ManagementRoleId = 2 };

            await controller.GetMyMinistryForEdit(3);
            Assert.Equal(3, _service.LastArgument);
            await controller.GetMyMinistryOptions();
            Assert.Null(_service.LastArgument);
            var membersQuery = new MinistryMemberQueryDTO { MinistryId = 4 };
            await controller.GetMyMinistryMembers(membersQuery);
            Assert.Same(membersQuery, _service.LastArgument);
            await controller.GetMyMinistryMember(9);
            Assert.Equal(9, _service.LastArgument);
            await controller.SearchMyMinistryPeople(people);
            Assert.Same(people, _service.LastArgument);
            await controller.UpdateMyMinistry(ministry);
            Assert.Same(ministry, _service.LastArgument);
            await controller.SaveMyMinistryMember(add);
            Assert.Same(add, _service.LastArgument);
            await controller.UpdateMyMinistryMember(update);
            Assert.Same(update, _service.LastArgument);
            var result = await controller.DeleteMyMinistryMember(9);
            Assert.Equal(9, _service.LastArgument);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(
                [
                    nameof(IMyMinistryService.GetMinistryForEditAsync), nameof(IMyMinistryService.GetOptionsAsync), nameof(IMyMinistryService.GetMembersAsync),
                    nameof(IMyMinistryService.GetMemberAsync), nameof(IMyMinistryService.SearchPeopleAsync), nameof(IMyMinistryService.UpdateMinistryAsync),
                    nameof(IMyMinistryService.AddMemberAsync), nameof(IMyMinistryService.UpdateMemberAsync), nameof(IMyMinistryService.DeleteMemberAsync)
                ],
                _service.Calls);
        }

        /// <summary>The member add answers 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveMyMinistryMember_Created_Returns201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };

            var result = await Create().SaveMyMinistryMember(new MinistryMemberDTO { MinistryId = 3 });

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>Every edit action maps the service status to the HTTP answer (403 for a caller who is not an office bearer) and returns the envelope.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EditActions_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ParishMessages.MinistryNotOfficeBearer };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetMyMinistryForEdit(3), await controller.GetMyMinistryOptions(), await controller.GetMyMinistryMembers(new MinistryMemberQueryDTO { MinistryId = 3 }),
                await controller.GetMyMinistryMember(9), await controller.SearchMyMinistryPeople(new MyMinistryPeopleQueryDTO { MinistryId = 3, PersonType = 10 }),
                await controller.UpdateMyMinistry(new MinistryUpdateDTO { Id = 3 }), await controller.SaveMyMinistryMember(new MinistryMemberDTO { MinistryId = 3 }),
                await controller.UpdateMyMinistryMember(new MinistryMemberUpdateDTO { Id = 9 }), await controller.DeleteMyMinistryMember(9)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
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
