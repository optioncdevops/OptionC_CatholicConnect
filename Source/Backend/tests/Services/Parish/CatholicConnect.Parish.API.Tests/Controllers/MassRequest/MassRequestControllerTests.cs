namespace CatholicConnect.Parish.API.Tests.Controllers.MassRequest
{
    /// <summary>
    /// Tests for <see cref="MassRequestController"/>: the class is protected by the token and the Mass Requests feature (62), no action overrides it or is
    /// anonymous, each action carries its verb, the saves and decisions read a JSON body and the other actions the query string (or nothing), no request carries a
    /// parish, a user, a role or an audit value, each action calls its service method once with the request value and maps the status of the ResultArgs to the
    /// HTTP answer.
    /// </summary>
    public class MassRequestControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(MassRequestController.GetMassRequests), nameof(MassRequestController.GetMassRequest), nameof(MassRequestController.GetMassRequestOptions),
            nameof(MassRequestController.SearchMassRequestMembers), nameof(MassRequestController.SaveMassRequest), nameof(MassRequestController.UpdateMassRequest),
            nameof(MassRequestController.ApproveMassRequest), nameof(MassRequestController.RejectMassRequest), nameof(MassRequestController.DeleteMassRequest)
        ];

        private readonly FakeMassRequestService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private MassRequestController Create()
        {
            return new MassRequestController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>A valid add form of a family request.</summary>
        /// <returns>The form.</returns>
        private static MassRequestDTO Form()
        {
            return new MassRequestDTO { RequesterKind = MassRequestKind.Family, MemberId = 5, Intention = "Thanksgiving", FirstChoiceDate = new DateTime(2027, 1, 10) };
        }

        /// <summary>The controller requires a token and the Mass Requests feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheMassRequestsFeature()
        {
            var controller = typeof(MassRequestController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.MassRequests, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(62, (int)ParishFeature.MassRequests);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(MassRequestController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(MassRequestController), action));
        }

        /// <summary>The controller declares exactly the nine actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheNineActions()
        {
            string[] actions = [.. typeof(MassRequestController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MassRequestController), nameof(MassRequestController.GetMassRequests)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MassRequestController), nameof(MassRequestController.GetMassRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MassRequestController), nameof(MassRequestController.GetMassRequestOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MassRequestController), nameof(MassRequestController.SearchMassRequestMembers)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MassRequestController), nameof(MassRequestController.SaveMassRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MassRequestController), nameof(MassRequestController.UpdateMassRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MassRequestController), nameof(MassRequestController.ApproveMassRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MassRequestController), nameof(MassRequestController.RejectMassRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MassRequestController), nameof(MassRequestController.DeleteMassRequest)));
        }

        /// <summary>The saves and decisions read their form from the JSON body.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(MassRequestController.SaveMassRequest))]
        [InlineData(nameof(MassRequestController.UpdateMassRequest))]
        [InlineData(nameof(MassRequestController.ApproveMassRequest))]
        [InlineData(nameof(MassRequestController.RejectMassRequest))]
        public void Writes_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(MassRequestController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The reads and the delete that take a value read it from the query string; the options take none.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(MassRequestController.GetMassRequests))]
        [InlineData(nameof(MassRequestController.GetMassRequest))]
        [InlineData(nameof(MassRequestController.SearchMassRequestMembers))]
        [InlineData(nameof(MassRequestController.DeleteMassRequest))]
        public void Others_ReadTheQueryString(string action)
        {
            Assert.NotNull(typeof(MassRequestController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.Empty(typeof(MassRequestController).GetMethod(nameof(MassRequestController.GetMassRequestOptions))!.GetParameters());
        }

        /// <summary>No request carries a parish, a user, a role or an audit value: the requester of role 10 comes from the token.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAUserARoleOrAnAuditValue()
        {
            Type[] requests = [typeof(MassRequestDTO), typeof(MassRequestUpdateDTO), typeof(MassRequestBaseDTO), typeof(MassRequestApproveDTO), typeof(MassRequestRejectDTO), typeof(MassRequestQueryDTO), typeof(MassRequestMemberQueryDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("RoleId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("DecidedBy", names);
            Assert.DoesNotContain("Status", typeof(MassRequestBaseDTO).GetProperties().Select(property => property.Name));
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new MassRequestQueryDTO { Status = MassRequestStatus.Requested };
            var members = new MassRequestMemberQueryDTO { Search = "Smi" };
            var form = Form();
            var update = new MassRequestUpdateDTO { Id = 3, Intention = "X" };
            var approve = new MassRequestApproveDTO { Id = 3, PaymentAmount = 10m };
            var reject = new MassRequestRejectDTO { Id = 3, Reason = "No slot." };

            await controller.GetMassRequests(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetMassRequest(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.GetMassRequestOptions();
            Assert.Null(_service.LastArgument);
            await controller.SearchMassRequestMembers(members);
            Assert.Same(members, _service.LastArgument);
            await controller.SaveMassRequest(form);
            Assert.Same(form, _service.LastArgument);
            await controller.UpdateMassRequest(update);
            Assert.Same(update, _service.LastArgument);
            await controller.ApproveMassRequest(approve);
            Assert.Same(approve, _service.LastArgument);
            await controller.RejectMassRequest(reject);
            Assert.Same(reject, _service.LastArgument);
            await controller.DeleteMassRequest(3);
            Assert.Equal(3, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(IMassRequestService.GetMassRequestsAsync), nameof(IMassRequestService.GetMassRequestAsync), nameof(IMassRequestService.GetOptionsAsync),
                    nameof(IMassRequestService.SearchMembersAsync), nameof(IMassRequestService.AddMassRequestAsync), nameof(IMassRequestService.UpdateMassRequestAsync),
                    nameof(IMassRequestService.ApproveMassRequestAsync), nameof(IMassRequestService.RejectMassRequestAsync), nameof(IMassRequestService.DeleteMassRequestAsync)
                ],
                _service.Calls);
        }

        /// <summary>The add answers 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveMassRequest_Created_Returns201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };

            var result = await Create().SaveMassRequest(Form());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>Every action maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetMassRequests(new MassRequestQueryDTO()), await controller.GetMassRequest(7), await controller.GetMassRequestOptions(),
                await controller.SearchMassRequestMembers(new MassRequestMemberQueryDTO()), await controller.SaveMassRequest(Form()),
                await controller.UpdateMassRequest(new MassRequestUpdateDTO { Id = 3 }), await controller.ApproveMassRequest(new MassRequestApproveDTO { Id = 3, PaymentAmount = 1m }),
                await controller.RejectMassRequest(new MassRequestRejectDTO { Id = 3, Reason = "x" }), await controller.DeleteMassRequest(3)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }
    }
}
