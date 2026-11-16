namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Access tests of the five ministry controllers (Council, Commission, Association, Community, AssociationProcess): the feature access filter is asked for the controller's own
    /// feature, without the write right for the reads and with it for the writes, a refusal stops the action, and no action is anonymous.
    /// </summary>
    public class MinistryAccessTests
    {
        private readonly FakeServices _service = new();

        /// <summary>Gets one row per read action: controller, feature, action name.</summary>
        public static TheoryData<Type, DioceseFeature, string> ReadActions { get; } = Rows(read: true);

        /// <summary>Gets one row per write action: controller, feature, action name.</summary>
        public static TheoryData<Type, DioceseFeature, string> WriteActions { get; } = Rows(read: false);

        private static TheoryData<Type, DioceseFeature, string> Rows(bool read)
        {
            var data = new TheoryData<Type, DioceseFeature, string>();
            (Type Controller, DioceseFeature Feature)[] controllers =
            [
                (typeof(CouncilController), DioceseFeature.Council),
                (typeof(CommissionController), DioceseFeature.Commissions),
                (typeof(AssociationController), DioceseFeature.Associations),
                (typeof(CommunityController), DioceseFeature.Communities),
                (typeof(AssociationProcessController), DioceseFeature.Associations)
            ];
            foreach (var (controller, feature) in controllers)
            {
                foreach (var method in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    bool isRead = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute);
                    if (isRead == read)
                    {
                        data.Add(controller, feature, method.Name);
                    }
                }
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
        public async Task ReadAction_AsksForItsFeatureWithoutWrite(Type controller, DioceseFeature feature, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            bool ran = await Run(controller, action);

            Assert.True(ran);
            Assert.Equal((feature, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_AsksForItsFeatureWithWrite(Type controller, DioceseFeature feature, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            bool ran = await Run(controller, action);

            Assert.True(ran);
            Assert.Equal((feature, true), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_AccessCheckRefuses_TheActionDoesNotRun(Type controller, DioceseFeature feature, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            bool ran = await Run(controller, action);

            Assert.False(ran);
            Assert.True(Enum.IsDefined(feature));
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public void Action_IsNotAnonymous(Type controller, DioceseFeature feature, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
            Assert.True(Enum.IsDefined(feature));
        }

        [Fact]
        public void TheReadAndWriteListsCoverEveryPublicAction()
        {
            int actions = new[] { typeof(CouncilController), typeof(CommissionController), typeof(AssociationController), typeof(CommunityController), typeof(AssociationProcessController) }
                .Sum(controller => controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);

            Assert.Equal(actions, ReadActions.Count + WriteActions.Count);
            Assert.Equal((4 * 6) + 6, actions);
        }
    }
}
