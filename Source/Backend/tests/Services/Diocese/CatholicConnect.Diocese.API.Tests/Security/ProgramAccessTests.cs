namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the Programs page at the filter level: the real FeatureAccessFilter runs against the attributes of the real ProgramController actions and must ask the
    /// access check for the Programs feature, with write required exactly for the actions that change data, and must stop the action when the check refuses.
    /// </summary>
    public class ProgramAccessTests
    {
        private static readonly string[] _readActions = [nameof(ProgramController.GetPrograms), nameof(ProgramController.GetProgram)];
        private static readonly string[] _writeActions = [nameof(ProgramController.SaveProgram), nameof(ProgramController.UpdateProgram), nameof(ProgramController.DeleteProgram)];

        private readonly FakeServices _service = new();

        /// <summary>Gets every read action of the ProgramController.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        /// <summary>Gets every write action of the ProgramController.</summary>
        public static TheoryData<string> WriteActions { get; } = [.. _writeActions];

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_AsksForTheProgramsFeatureWithoutWrite(string action)
        {
            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(ProgramController), action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.Programs, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_AsksForTheProgramsFeatureWithWrite(string action)
        {
            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(ProgramController), action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.Programs, true), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_AccessCheckRefuses_TheActionDoesNotRun(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            bool ran = await FeatureAccessHarness.RunAsync(_service, typeof(ProgramController), action);

            Assert.False(ran);
        }

        [Fact]
        public void ProgramController_EveryPublicActionIsCoveredAndNoneIsAnonymous()
        {
            string[] actions = [.. typeof(ProgramController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
            Assert.Null(typeof(ProgramController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(ProgramController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
