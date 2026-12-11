namespace CatholicConnect.Congregation.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the Institutions pages of the Congregation portal at the filter level (Institutions phase IN1): the real FeatureAccessFilter runs
    /// against the attributes of the real Institution and InstitutionParish controller actions and must ask the access check for the Institutions feature (8, formerly
    /// Works) with the Provincial rule, with write required exactly for the actions that change data, and must stop the action when the check refuses.
    /// </summary>
    public class InstitutionAccessTests
    {
        private static readonly (Type Controller, string Action)[] _readActions =
        [
            (typeof(InstitutionController), nameof(InstitutionController.GetInstitutions)),
            (typeof(InstitutionController), nameof(InstitutionController.GetInstitution)),
            (typeof(InstitutionController), nameof(InstitutionController.GetInstitutionOptions)),
            (typeof(InstitutionController), nameof(InstitutionController.GetSimilarInstitutions)),
            (typeof(InstitutionController), nameof(InstitutionController.GetInstitutionAdministrators)),
            (typeof(InstitutionParishController), nameof(InstitutionParishController.GetSupportingParishes))
        ];

        private static readonly (Type Controller, string Action)[] _writeActions =
        [
            (typeof(InstitutionController), nameof(InstitutionController.SaveInstitution)),
            (typeof(InstitutionController), nameof(InstitutionController.UpdateInstitution)),
            (typeof(InstitutionController), nameof(InstitutionController.CloseInstitution)),
            (typeof(InstitutionController), nameof(InstitutionController.ReopenInstitution)),
            (typeof(InstitutionController), nameof(InstitutionController.RevokeInstitutionAdministrator)),
            (typeof(InstitutionController), nameof(InstitutionController.ReplaceInstitutionAdministrator)),
            (typeof(InstitutionController), nameof(InstitutionController.DeleteInstitution)),
            (typeof(InstitutionParishController), nameof(InstitutionParishController.SaveSupportingParish)),
            (typeof(InstitutionParishController), nameof(InstitutionParishController.EndSupportingParish)),
            (typeof(InstitutionParishController), nameof(InstitutionParishController.DeleteSupportingParish))
        ];

        private readonly FakeCongregationAuthenticationService _service = new();

        /// <summary>Gets every read action.</summary>
        public static TheoryData<Type, string> ReadActions { get; } = Data(_readActions);

        /// <summary>Gets every write action.</summary>
        public static TheoryData<Type, string> WriteActions { get; } = Data(_writeActions);

        private static TheoryData<Type, string> Data((Type Controller, string Action)[] actions)
        {
            var data = new TheoryData<Type, string>();
            foreach (var (controller, action) in actions)
            {
                data.Add(controller, action);
            }

            return data;
        }

        private async Task<bool> Run(Type controller, string action)
        {
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return ran;
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_AsksForTheInstitutionsFeatureWithoutWrite(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            bool ran = await Run(controller, action);

            Assert.True(ran);
            var request = Assert.Single(_service.CheckedRequests);
            Assert.Equal(CongregationFeature.Institutions, request.Feature);
            Assert.False(request.RequiresWrite);
            Assert.True(request.ProvincialOnly);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_AsksForTheInstitutionsFeatureWithWrite(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            bool ran = await Run(controller, action);

            Assert.True(ran);
            var request = Assert.Single(_service.CheckedRequests);
            Assert.Equal(CongregationFeature.Institutions, request.Feature);
            Assert.True(request.RequiresWrite);
            Assert.True(request.ProvincialOnly);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_AccessCheckRefuses_TheActionDoesNotRun(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = CongregationMessages.ProvincialOnly };

            bool ran = await Run(controller, action);

            Assert.False(ran);
        }

        [Fact]
        public void Controllers_EveryPublicActionIsCoveredByTheTests()
        {
            Type[] controllers = [typeof(InstitutionController), typeof(InstitutionParishController)];
            string[] actions = [.. controllers.SelectMany(controller => controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name))];

            Assert.Equal(_readActions.Concat(_writeActions).Select(item => item.Action).Order(), actions.Order());
        }

        [Fact]
        public void Requests_DoNotCarryAPortalScopeOrAnAuditColumn()
        {
            Type[] requests = [typeof(InstitutionQueryDTO), typeof(InstitutionSimilarQueryDTO), typeof(InstitutionDTO), typeof(InstitutionUpdateDTO), typeof(InstitutionCloseDTO), typeof(InstitutionParishDTO), typeof(InstitutionParishEndDTO)];
            foreach (var type in requests)
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CongregationId", names);
                Assert.DoesNotContain("DioceseId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                if (type != typeof(InstitutionParishDTO))
                {
                    Assert.DoesNotContain("ParishId", names);
                }
            }
        }
    }
}
