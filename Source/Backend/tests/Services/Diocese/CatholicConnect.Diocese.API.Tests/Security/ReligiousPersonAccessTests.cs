namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the religious people controllers of phase 4 (step B): the real FeatureAccessFilter runs against the attributes of
    /// the real ReligiousMenController, ReligiousWomenController and SeminariansController actions and asks for the feature of the controller (15, 16 or 43) with
    /// read for a GET and write for every other verb; a refusal stops the action. No action is anonymous.
    /// </summary>
    public class ReligiousPersonAccessTests
    {
        private static readonly (Type Controller, string Action)[] _readActions =
        [
            (typeof(ReligiousMenController), nameof(ReligiousMenController.GetPeople)),
            (typeof(ReligiousMenController), nameof(ReligiousMenController.GetPerson)),
            (typeof(ReligiousMenController), nameof(ReligiousMenController.GetPersonOptions)),
            (typeof(ReligiousMenController), nameof(ReligiousMenController.GetPhoto)),
            (typeof(ReligiousWomenController), nameof(ReligiousWomenController.GetPeople)),
            (typeof(ReligiousWomenController), nameof(ReligiousWomenController.GetPerson)),
            (typeof(ReligiousWomenController), nameof(ReligiousWomenController.GetPersonOptions)),
            (typeof(ReligiousWomenController), nameof(ReligiousWomenController.GetPhoto)),
            (typeof(SeminariansController), nameof(SeminariansController.GetPeople)),
            (typeof(SeminariansController), nameof(SeminariansController.GetPerson)),
            (typeof(SeminariansController), nameof(SeminariansController.GetPersonOptions)),
            (typeof(SeminariansController), nameof(SeminariansController.GetPhoto))
        ];

        private static readonly (Type Controller, string Action)[] _writeActions =
        [
            (typeof(ReligiousMenController), nameof(ReligiousMenController.SavePerson)),
            (typeof(ReligiousMenController), nameof(ReligiousMenController.UploadPhoto)),
            (typeof(ReligiousMenController), nameof(ReligiousMenController.UpdatePerson)),
            (typeof(ReligiousMenController), nameof(ReligiousMenController.RemovePhoto)),
            (typeof(ReligiousMenController), nameof(ReligiousMenController.DeletePerson)),
            (typeof(ReligiousWomenController), nameof(ReligiousWomenController.SavePerson)),
            (typeof(ReligiousWomenController), nameof(ReligiousWomenController.UploadPhoto)),
            (typeof(ReligiousWomenController), nameof(ReligiousWomenController.UpdatePerson)),
            (typeof(ReligiousWomenController), nameof(ReligiousWomenController.RemovePhoto)),
            (typeof(ReligiousWomenController), nameof(ReligiousWomenController.DeletePerson)),
            (typeof(SeminariansController), nameof(SeminariansController.SavePerson)),
            (typeof(SeminariansController), nameof(SeminariansController.UploadPhoto)),
            (typeof(SeminariansController), nameof(SeminariansController.UpdatePerson)),
            (typeof(SeminariansController), nameof(SeminariansController.RemovePhoto)),
            (typeof(SeminariansController), nameof(SeminariansController.DeletePerson))
        ];

        private readonly FakeServices _service = new();

        /// <summary>Gets every read action as controller name and action name.</summary>
        public static TheoryData<string, string> ReadActions { get; } = Data(_readActions);

        /// <summary>Gets every write action as controller name and action name.</summary>
        public static TheoryData<string, string> WriteActions { get; } = Data(_writeActions);

        private static TheoryData<string, string> Data((Type Controller, string Action)[] actions)
        {
            var data = new TheoryData<string, string>();
            foreach (var (controller, action) in actions)
            {
                data.Add(controller.Name, action);
            }

            return data;
        }

        private static Type ControllerOf(string name)
        {
            return _readActions.Concat(_writeActions).First(item => item.Controller.Name == name).Controller;
        }

        private static DioceseFeature FeatureOf(Type controller)
        {
            return controller == typeof(ReligiousMenController) ? DioceseFeature.ReligiousMen : controller == typeof(ReligiousWomenController) ? DioceseFeature.ReligiousWomen : DioceseFeature.Seminarians;
        }

        private async Task<(bool Ran, ActionExecutingContext Context)> Run(string controllerName, string action)
        {
            var controller = ControllerOf(controllerName);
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

            return (ran, context);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_AsksForReadOnTheFeatureOfTheController(string controller, string action)
        {
            var (ran, _) = await Run(controller, action);

            Assert.True(ran);
            Assert.Equal((FeatureOf(ControllerOf(controller)), false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_AsksForWriteOnTheFeatureOfTheController(string controller, string action)
        {
            var (ran, _) = await Run(controller, action);

            Assert.True(ran);
            Assert.Equal((FeatureOf(ControllerOf(controller)), true), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_Refused_Gets403AndTheActionDoesNotRun(string controller, string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var (ran, context) = await Run(controller, action);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(context.Result).StatusCode);
        }

        [Theory]
        [InlineData(nameof(ReligiousMenController))]
        [InlineData(nameof(ReligiousWomenController))]
        [InlineData(nameof(SeminariansController))]
        public void Controller_EveryPublicActionIsCoveredAndNoneIsAnonymous(string controllerName)
        {
            var controller = ControllerOf(controllerName);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
            string[] covered = [.. _readActions.Concat(_writeActions).Where(item => item.Controller == controller).Select(item => item.Action)];

            Assert.Equal(covered.Order(), actions.Order());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            foreach (string action in actions)
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
            }
        }
    }
}
