namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the Religious Men and Women Congregations controllers (decision RC11: the actions live on an abstract base, each sealed
    /// derived controller carries its own feature). Three levels: (1) MVC itself discovers the twenty-two derived controllers (presence, request, house, parish link, document, member, formation, assignment, absence, work, approval), gives every inherited action the route
    /// api/v1/{Controller}/{Action} and puts the derived controller's FeatureAccessAttribute (71 or 72) into the endpoint metadata; (2) the real FeatureAccessFilter,
    /// run on that real MVC action descriptor, asks for the feature of the derived controller, read for a GET and write for every other verb; (3) with the real
    /// AuthenticationService, Deny answers 403, Read Only reads but answers 403 on a write, Read/Write runs, and a request without a user answers 401 (RC0 T16 at unit
    /// level). No action is anonymous.
    /// </summary>
    public class CongregationAccessTests
    {
        private static readonly (Type Controller, DioceseFeature Feature)[] _controllers =
        [
            (typeof(MenCongregationController), DioceseFeature.ReligiousMenCongregations),
            (typeof(WomenCongregationController), DioceseFeature.ReligiousWomenCongregations),
            (typeof(MenCongregationRequestController), DioceseFeature.ReligiousMenCongregations),
            (typeof(WomenCongregationRequestController), DioceseFeature.ReligiousWomenCongregations),
            (typeof(MenCongregationHouseController), DioceseFeature.ReligiousMenCongregations),
            (typeof(WomenCongregationHouseController), DioceseFeature.ReligiousWomenCongregations),
            (typeof(MenCongregationParishController), DioceseFeature.ReligiousMenCongregations),
            (typeof(WomenCongregationParishController), DioceseFeature.ReligiousWomenCongregations),
            (typeof(MenCongregationDocumentController), DioceseFeature.ReligiousMenCongregations),
            (typeof(WomenCongregationDocumentController), DioceseFeature.ReligiousWomenCongregations),
            (typeof(MenCongregationMemberController), DioceseFeature.ReligiousMenCongregations),
            (typeof(WomenCongregationMemberController), DioceseFeature.ReligiousWomenCongregations),
            (typeof(MenCongregationFormationController), DioceseFeature.ReligiousMenCongregations),
            (typeof(WomenCongregationFormationController), DioceseFeature.ReligiousWomenCongregations),
            (typeof(MenCongregationAssignmentController), DioceseFeature.ReligiousMenCongregations),
            (typeof(WomenCongregationAssignmentController), DioceseFeature.ReligiousWomenCongregations),
            (typeof(MenCongregationAbsenceController), DioceseFeature.ReligiousMenCongregations),
            (typeof(WomenCongregationAbsenceController), DioceseFeature.ReligiousWomenCongregations),
            (typeof(MenCongregationWorkController), DioceseFeature.ReligiousMenCongregations),
            (typeof(WomenCongregationWorkController), DioceseFeature.ReligiousWomenCongregations),
            (typeof(MenCongregationApprovalController), DioceseFeature.ReligiousMenCongregations),
            (typeof(WomenCongregationApprovalController), DioceseFeature.ReligiousWomenCongregations)
        ];

        private static readonly (Type Base, string[] Reads, string[] Writes)[] _bases =
        [
            (typeof(CongregationControllerBase),
                [nameof(CongregationControllerBase.GetCongregations), nameof(CongregationControllerBase.GetCongregation), nameof(CongregationControllerBase.GetCongregationOptions), nameof(CongregationControllerBase.GetMasterOptions), nameof(CongregationControllerBase.GetProvinceOptions)],
                [nameof(CongregationControllerBase.SaveCongregation), nameof(CongregationControllerBase.UpdateCongregation), nameof(CongregationControllerBase.DeleteCongregation)]),
            (typeof(CongregationRequestControllerBase),
                [nameof(CongregationRequestControllerBase.GetRequests)],
                [nameof(CongregationRequestControllerBase.SaveRequest), nameof(CongregationRequestControllerBase.WithdrawRequest)]),
            (typeof(CongregationHouseControllerBase),
                [nameof(CongregationHouseControllerBase.GetHouses), nameof(CongregationHouseControllerBase.GetHouse), nameof(CongregationHouseControllerBase.GetHouseOptions)],
                [nameof(CongregationHouseControllerBase.SaveHouse), nameof(CongregationHouseControllerBase.UpdateHouse), nameof(CongregationHouseControllerBase.DeleteHouse)]),
            (typeof(CongregationParishControllerBase),
                [nameof(CongregationParishControllerBase.GetParishes), nameof(CongregationParishControllerBase.GetParishOptions)],
                [nameof(CongregationParishControllerBase.SaveParish), nameof(CongregationParishControllerBase.UpdateParish), nameof(CongregationParishControllerBase.EndParish), nameof(CongregationParishControllerBase.DeleteParish)]),
            (typeof(CongregationDocumentControllerBase),
                [nameof(CongregationDocumentControllerBase.GetDocuments), nameof(CongregationDocumentControllerBase.GetDocumentTypeOptions), nameof(CongregationDocumentControllerBase.GetDocumentFile)],
                [nameof(CongregationDocumentControllerBase.SaveDocument), nameof(CongregationDocumentControllerBase.DeleteDocument)]),
            (typeof(CongregationMemberControllerBase),
                [nameof(CongregationMemberControllerBase.GetMembers), nameof(CongregationMemberControllerBase.GetMember), nameof(CongregationMemberControllerBase.GetPersonOptions)],
                [nameof(CongregationMemberControllerBase.SaveMember), nameof(CongregationMemberControllerBase.UpdateMember), nameof(CongregationMemberControllerBase.DeleteMember)]),
            (typeof(CongregationFormationControllerBase),
                [nameof(CongregationFormationControllerBase.GetFormation), nameof(CongregationFormationControllerBase.GetMemberFormation), nameof(CongregationFormationControllerBase.GetFormationStageOptions)],
                []),
            (typeof(CongregationAssignmentControllerBase),
                [nameof(CongregationAssignmentControllerBase.GetAssignments), nameof(CongregationAssignmentControllerBase.GetAssignment), nameof(CongregationAssignmentControllerBase.GetTargetOptions)],
                [nameof(CongregationAssignmentControllerBase.SaveAssignment), nameof(CongregationAssignmentControllerBase.UpdateAssignment), nameof(CongregationAssignmentControllerBase.EndAssignment), nameof(CongregationAssignmentControllerBase.DeleteAssignment)]),
            (typeof(CongregationAbsenceControllerBase),
                [nameof(CongregationAbsenceControllerBase.GetAbsences), nameof(CongregationAbsenceControllerBase.GetAbsence), nameof(CongregationAbsenceControllerBase.GetAbsenceOptions)],
                [nameof(CongregationAbsenceControllerBase.SaveAbsence), nameof(CongregationAbsenceControllerBase.UpdateAbsence), nameof(CongregationAbsenceControllerBase.RecordReturn), nameof(CongregationAbsenceControllerBase.DeleteAbsence)]),
            (typeof(CongregationWorkControllerBase),
                [nameof(CongregationWorkControllerBase.GetWorks), nameof(CongregationWorkControllerBase.GetWork), nameof(CongregationWorkControllerBase.GetWorkOptions)],
                [nameof(CongregationWorkControllerBase.SaveWork), nameof(CongregationWorkControllerBase.UpdateWork), nameof(CongregationWorkControllerBase.DeleteWork)]),
            (typeof(CongregationApprovalControllerBase),
                [nameof(CongregationApprovalControllerBase.GetApprovals), nameof(CongregationApprovalControllerBase.GetApproval), nameof(CongregationApprovalControllerBase.GetPendingCounts), nameof(CongregationApprovalControllerBase.GetPortalManaged)],
                [nameof(CongregationApprovalControllerBase.ApproveItem), nameof(CongregationApprovalControllerBase.DeclineItem)])
        ];

        private static readonly string[] _deleteActions = [nameof(CongregationControllerBase.DeleteCongregation), nameof(CongregationHouseControllerBase.DeleteHouse), nameof(CongregationParishControllerBase.DeleteParish), nameof(CongregationDocumentControllerBase.DeleteDocument), nameof(CongregationMemberControllerBase.DeleteMember), nameof(CongregationAssignmentControllerBase.DeleteAssignment), nameof(CongregationAbsenceControllerBase.DeleteAbsence), nameof(CongregationWorkControllerBase.DeleteWork)];

        private static readonly string[] _putActions = [nameof(CongregationRequestControllerBase.WithdrawRequest), nameof(CongregationControllerBase.UpdateCongregation), nameof(CongregationHouseControllerBase.UpdateHouse), nameof(CongregationParishControllerBase.UpdateParish), nameof(CongregationParishControllerBase.EndParish), nameof(CongregationMemberControllerBase.UpdateMember), nameof(CongregationAssignmentControllerBase.UpdateAssignment), nameof(CongregationAssignmentControllerBase.EndAssignment), nameof(CongregationAbsenceControllerBase.UpdateAbsence), nameof(CongregationAbsenceControllerBase.RecordReturn), nameof(CongregationWorkControllerBase.UpdateWork), nameof(CongregationApprovalControllerBase.ApproveItem), nameof(CongregationApprovalControllerBase.DeclineItem)];

        private static readonly Lazy<IReadOnlyList<ControllerActionDescriptor>> _descriptors = new(Discover);

        private readonly FakeServices _service = new();

        /// <summary>Gets every (controller, action, is write) case of the eighteen controllers.</summary>
        public static TheoryData<string, string, bool> Cases { get; } = BuildCases();

        /// <summary>Builds the theory rows from the action lists of the seven bases.</summary>
        /// <returns>The rows.</returns>
        public static TheoryData<string, string, bool> BuildCases()
        {
            var data = new TheoryData<string, string, bool>();
            foreach (var (controller, _) in _controllers)
            {
                var (_, reads, writes) = _bases.Single(item => item.Base.IsAssignableFrom(controller));
                foreach (string action in reads)
                {
                    data.Add(controller.Name, action, false);
                }

                foreach (string action in writes)
                {
                    data.Add(controller.Name, action, true);
                }
            }

            return data;
        }

        /// <summary>Runs MVC's own controller and action discovery over the Diocese API assembly, as the host does at start-up.</summary>
        /// <returns>The controller action descriptors MVC builds.</returns>
        public static IReadOnlyList<ControllerActionDescriptor> Discover()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(new System.Diagnostics.DiagnosticListener(nameof(CongregationAccessTests)));
            services.AddMvcCore().AddApplicationPart(typeof(MenCongregationController).Assembly);
            using var provider = services.BuildServiceProvider();
            return [.. provider.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items.OfType<ControllerActionDescriptor>()];
        }

        private static ControllerActionDescriptor Descriptor(string controller, string action)
        {
            return _descriptors.Value.Single(descriptor => descriptor.ControllerTypeInfo.Name == controller && descriptor.ActionName == action);
        }

        private static async Task<(bool Ran, ActionExecutingContext Context)> RunAsync(IAuthenticationService service, string controller, string action, bool isWrite)
        {
            var descriptor = Descriptor(controller, action);
            var http = new DefaultHttpContext();
            http.Request.Method = !isWrite ? HttpMethods.Get : _putActions.Contains(action) ? HttpMethods.Put : _deleteActions.Contains(action) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), descriptor), [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context);
        }

        private static AuthenticationService RealService(int accessRight, int userId = 7)
        {
            return new AuthenticationService(new FakeAccessRepository(accessRight), new FakeTokenGenerator(), new UserContextData { UserId = userId, DioceseId = 12, RoleId = 7 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void Mvc_DiscoversTheInheritedActionWithItsRouteVerbAndTheDerivedFeature(string controller, string action, bool isWrite)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var descriptor = Descriptor(controller, action);
            var feature = _controllers.Single(item => item.Controller.Name == controller).Feature;
            string[] verbs = [.. descriptor.ActionConstraints!.OfType<Microsoft.AspNetCore.Mvc.ActionConstraints.HttpMethodActionConstraint>().SelectMany(constraint => constraint.HttpMethods)];

            Assert.Equal($"api/v1/{controller.Replace("Controller", string.Empty, StringComparison.Ordinal)}/{action}", descriptor.AttributeRouteInfo!.Template);
            Assert.Equal(feature, Assert.Single(descriptor.EndpointMetadata.OfType<FeatureAccessAttribute>()).Feature);
            Assert.NotEmpty(descriptor.EndpointMetadata.OfType<AuthorizeAttribute>());
            Assert.Empty(descriptor.EndpointMetadata.OfType<AllowAnonymousAttribute>());
            Assert.Equal(isWrite, !verbs.SequenceEqual([HttpMethods.Get]));
        }

        [Fact]
        public void Mvc_DiscoversNoActionOnTheAbstractBases()
        {
            Assert.DoesNotContain(_descriptors.Value, descriptor => descriptor.ControllerTypeInfo.IsAbstract);
            foreach (var (controller, _) in _controllers)
            {
                var (baseType, reads, writes) = _bases.Single(item => item.Base.IsAssignableFrom(controller));
                Assert.Equal(reads.Length + writes.Length, _descriptors.Value.Count(descriptor => descriptor.ControllerTypeInfo.AsType() == controller && descriptor.MethodInfo.DeclaringType == baseType));
            }
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public async Task Filter_OnTheRealDescriptor_AsksForTheDerivedFeatureWithWriteOnlyForWrites(string controller, string action, bool isWrite)
        {
            var (ran, _) = await RunAsync(_service, controller, action, isWrite);

            Assert.True(ran);
            Assert.Equal((_controllers.Single(item => item.Controller.Name == controller).Feature, isWrite), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public async Task RealAccessCheck_Deny_Gets403AndTheActionDoesNotRun(string controller, string action, bool isWrite)
        {
            var (ran, context) = await RunAsync(RealService((int)AccessRight.Deny), controller, action, isWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(context.Result).StatusCode);
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public async Task RealAccessCheck_ReadOnly_ReadsButGets403OnAWrite(string controller, string action, bool isWrite)
        {
            var (ran, context) = await RunAsync(RealService((int)AccessRight.ReadOnly), controller, action, isWrite);

            Assert.Equal(!isWrite, ran);
            if (isWrite)
            {
                Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(context.Result).StatusCode);
            }
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public async Task RealAccessCheck_ReadWrite_Runs(string controller, string action, bool isWrite)
        {
            var (ran, _) = await RunAsync(RealService((int)AccessRight.ReadWrite), controller, action, isWrite);

            Assert.True(ran);
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public async Task RealAccessCheck_NoUser_Gets401(string controller, string action, bool isWrite)
        {
            var (ran, context) = await RunAsync(RealService((int)AccessRight.ReadWrite, 0), controller, action, isWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(context.Result).StatusCode);
        }

        [Fact]
        public void EveryActionOfTheBasesIsCovered()
        {
            foreach (var (baseType, reads, writes) in _bases)
            {
                string[] declared = [.. baseType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
                Assert.Equal(reads.Concat(writes).Order(), declared.Order());
            }
        }
    }
}
