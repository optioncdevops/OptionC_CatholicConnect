namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="PrayerRequestController"/>: the class is protected by the token and the Prayer Requests feature (130), no action overrides it or is
    /// anonymous, each action carries its verb and reads the JSON body or the query string, no request carries a parish, a user or an audit value, each action calls
    /// its service method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class PrayerRequestControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(PrayerRequestController.GetPrayerRequests), nameof(PrayerRequestController.GetPrayerRequest), nameof(PrayerRequestController.GetPrayerChainMembers),
            nameof(PrayerRequestController.SavePrayerChainMember), nameof(PrayerRequestController.UpdatePrayerRequestStatus), nameof(PrayerRequestController.SetPrayerRequestMassIntention),
            nameof(PrayerRequestController.DeletePrayerRequest), nameof(PrayerRequestController.DeletePrayerChainMember)
        ];

        private readonly FakePrayerRequestService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private PrayerRequestController Create()
        {
            return new PrayerRequestController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Requests feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerRequestsFeature()
        {
            var controller = typeof(PrayerRequestController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerRequests, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(130, (int)ParishFeature.PrayerRequests);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(PrayerRequestController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(PrayerRequestController), action));
        }

        /// <summary>The controller declares exactly the eight actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheEightActions()
        {
            string[] actions = [.. typeof(PrayerRequestController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PrayerRequestController), nameof(PrayerRequestController.GetPrayerRequests)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PrayerRequestController), nameof(PrayerRequestController.GetPrayerRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PrayerRequestController), nameof(PrayerRequestController.GetPrayerChainMembers)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(PrayerRequestController), nameof(PrayerRequestController.SavePrayerChainMember)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(PrayerRequestController), nameof(PrayerRequestController.UpdatePrayerRequestStatus)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(PrayerRequestController), nameof(PrayerRequestController.SetPrayerRequestMassIntention)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(PrayerRequestController), nameof(PrayerRequestController.DeletePrayerRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(PrayerRequestController), nameof(PrayerRequestController.DeletePrayerChainMember)));
        }

        /// <summary>The saves read their form from the JSON body.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(PrayerRequestController.SavePrayerChainMember))]
        [InlineData(nameof(PrayerRequestController.UpdatePrayerRequestStatus))]
        [InlineData(nameof(PrayerRequestController.SetPrayerRequestMassIntention))]
        public void Writes_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(PrayerRequestController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The reads and the deletes read their value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(PrayerRequestController.GetPrayerRequests))]
        [InlineData(nameof(PrayerRequestController.GetPrayerRequest))]
        [InlineData(nameof(PrayerRequestController.GetPrayerChainMembers))]
        [InlineData(nameof(PrayerRequestController.DeletePrayerRequest))]
        [InlineData(nameof(PrayerRequestController.DeletePrayerChainMember))]
        public void Others_ReadTheQueryString(string action)
        {
            Assert.NotNull(typeof(PrayerRequestController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAUserOrAnAuditValue()
        {
            Type[] requests = [typeof(PrayerRequestQueryDTO), typeof(PrayerRequestIdDTO), typeof(PrayerRequestStatusDTO), typeof(PrayerRequestMassIntentionDTO), typeof(PrayerChainQueryDTO), typeof(PrayerChainMemberDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new PrayerRequestQueryDTO { Audience = PrayerAudience.Clergy };
            var chain = new PrayerChainQueryDTO { Search = "Smi" };
            var member = new PrayerChainMemberDTO { MemberId = 5 };
            var status = new PrayerRequestStatusDTO { Id = 3, Status = PrayerStatus.Hidden };
            var mass = new PrayerRequestMassIntentionDTO { Id = 3, IncludedInMassIntentions = true };

            await controller.GetPrayerRequests(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetPrayerRequest(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.GetPrayerChainMembers(chain);
            Assert.Same(chain, _service.LastArgument);
            await controller.SavePrayerChainMember(member);
            Assert.Same(member, _service.LastArgument);
            await controller.UpdatePrayerRequestStatus(status);
            Assert.Same(status, _service.LastArgument);
            await controller.SetPrayerRequestMassIntention(mass);
            Assert.Same(mass, _service.LastArgument);
            await controller.DeletePrayerRequest(3);
            Assert.Equal(3, _service.LastArgument);
            await controller.DeletePrayerChainMember(4);
            Assert.Equal(4, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(IPrayerRequestService.GetListAsync), nameof(IPrayerRequestService.GetByIdAsync), nameof(IPrayerRequestService.GetChainAsync),
                    nameof(IPrayerRequestService.AddChainMemberAsync), nameof(IPrayerRequestService.SetStatusAsync), nameof(IPrayerRequestService.SetMassIntentionAsync),
                    nameof(IPrayerRequestService.DeleteAsync), nameof(IPrayerRequestService.RemoveChainMemberAsync)
                ],
                _service.Calls);
        }

        /// <summary>The chain add answers 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SavePrayerChainMember_Created_Returns201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };

            var result = await Create().SavePrayerChainMember(new PrayerChainMemberDTO { MemberId = 5 });

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>Every action maps the service status to the HTTP answer.</summary>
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
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetPrayerRequests(new PrayerRequestQueryDTO()), await controller.GetPrayerRequest(7), await controller.GetPrayerChainMembers(new PrayerChainQueryDTO()),
                await controller.SavePrayerChainMember(new PrayerChainMemberDTO { MemberId = 5 }), await controller.UpdatePrayerRequestStatus(new PrayerRequestStatusDTO { Id = 3 }),
                await controller.SetPrayerRequestMassIntention(new PrayerRequestMassIntentionDTO { Id = 3 }), await controller.DeletePrayerRequest(3), await controller.DeletePrayerChainMember(4)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
        }
    }
}
