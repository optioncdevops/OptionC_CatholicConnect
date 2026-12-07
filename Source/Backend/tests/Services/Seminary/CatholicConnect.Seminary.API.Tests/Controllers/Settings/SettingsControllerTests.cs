namespace CatholicConnect.Seminary.API.Tests.Controllers.Settings
{
    /// <summary>
    /// Tests for <see cref="SettingsController"/>: the class needs a token and the right on its feature; every change also needs the Administration group and no read does; each action calls its
    /// service method once with the bound value, and the status of the ResultArgs becomes the HTTP answer.
    /// </summary>
    public class SettingsControllerTests
    {
        private readonly FakeSetupServices _services = new();

        private static T WithContext<T>(T controller)
            where T : ControllerBase
        {
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        private static int? StatusOf(IActionResult result)
        {
            return result is IStatusCodeActionResult status ? status.StatusCode : null;
        }

        [Fact]
        public void Class_NeedsATokenAndTheRightOnItsFeature()
        {
            ControllerAccess.AssertClassAccess(typeof(SettingsController), SeminaryFeature.Settings);
        }

        [Fact]
        public void EveryChange_NeedsTheAdministrationGroup_AndNoReadDoes()
        {
            ControllerAccess.AssertEveryChangeNeedsGroup(typeof(SettingsController), SeminaryFeature.Settings, PermissionGroup.Administration);
        }

        [Fact]
        public async Task SettingsActions_CallTheirServiceMethods()
        {
            var controller = WithContext(new SettingsController(_services));
            var yearLevel = new YearLevelDTO();
            var grade = new GradeScaleDTO();
            var value = new MasterValueDTO();
            var move = new YearLevelMoveDTO { Id = 1, Step = 1 };
            var values = new SettingValuesDTO();

            await controller.GetSettings();
            await controller.SaveYearLevel(yearLevel);
            await controller.SaveGrade(grade);
            await controller.SaveMasterValue(value);
            await controller.MoveYearLevel(move);
            await controller.SaveSettingValues(values);
            await controller.DeleteYearLevel(5);
            await controller.DeleteGrade(6);
            await controller.DeleteMasterValue(7);

            Assert.Equal(
            [
                (nameof(ISettingsService.GetAsync), null),
                (nameof(ISettingsService.SaveYearLevelAsync), yearLevel),
                (nameof(ISettingsService.SaveGradeAsync), grade),
                (nameof(ISettingsService.SaveMasterValueAsync), value),
                (nameof(ISettingsService.MoveYearLevelAsync), move),
                (nameof(ISettingsService.SaveValuesAsync), values),
                (nameof(ISettingsService.DeleteYearLevelAsync), 5),
                (nameof(ISettingsService.DeleteGradeAsync), 6),
                (nameof(ISettingsService.DeleteMasterValueAsync), 7),
            ], _services.Calls);
        }

        [Fact]
        public async Task DeleteMasterValue_InUse_Returns409()
        {
            _services.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = SeminaryMessages.ValueInUse };

            var result = await WithContext(new SettingsController(_services)).DeleteMasterValue(7);

            Assert.Equal(StatusCodes.Status409Conflict, StatusOf(result));
        }
    }
}
