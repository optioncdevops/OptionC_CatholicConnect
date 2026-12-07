namespace CatholicConnect.Seminary.API.Tests.Controllers.Staff
{
    /// <summary>
    /// Tests for <see cref="StaffController"/>: the class needs a token and the right on its feature; every change also needs the Administration group and no read does; each action calls its
    /// service method once with the bound value, and the status of the ResultArgs becomes the HTTP answer.
    /// </summary>
    public class StaffControllerTests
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
            ControllerAccess.AssertClassAccess(typeof(StaffController), SeminaryFeature.StaffAndRights);
        }

        [Fact]
        public void EveryChange_NeedsTheAdministrationGroup_AndNoReadDoes()
        {
            ControllerAccess.AssertEveryChangeNeedsGroup(typeof(StaffController), SeminaryFeature.StaffAndRights, PermissionGroup.Administration);
        }

        [Fact]
        public async Task SaveStaff_Created_Returns201AndPassesTheBody()
        {
            _services.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 7 };
            var input = new StaffDTO { FirstName = "Ann" };

            var result = await WithContext(new StaffController(_services)).SaveStaff(input);

            Assert.Equal(StatusCodes.Status201Created, StatusOf(result));
            Assert.Equal((nameof(IStaffService.AddAsync), (object?)input), Assert.Single(_services.Calls));
        }

        [Fact]
        public async Task StaffActions_CallTheirServiceMethods()
        {
            var controller = WithContext(new StaffController(_services));
            var query = new StaffQueryDTO();
            var update = new StaffUpdateDTO { Id = 1 };
            var end = new StaffIdDTO { Id = 2 };
            var rights = new UserRightsDTO();
            var password = new StaffPasswordDTO { Id = 3, Password = "Secret!12" };
            var photo = new StaffPhotoDTO { Id = 7 };
            var active = new StaffActiveDTO { Id = 8, IsActive = false };

            await controller.GetStaffList(query);
            await controller.GetStaff(4);
            await controller.GetUserRights();
            await controller.GetStaffOptions();
            await controller.GetStaffPhoto(6);
            await controller.UpdateStaff(update);
            await controller.EndStaffAccess(end);
            await controller.SaveUserRights(rights);
            await controller.SetStaffPassword(password);
            await controller.SaveStaffPhoto(photo);
            await controller.SetStaffActive(active);
            await controller.DeleteStaffPhoto(end);

            Assert.Equal(
            [
                (nameof(IStaffService.GetListAsync), (object?)query),
                (nameof(IStaffService.GetByIdAsync), 4),
                (nameof(IStaffService.GetRightsAsync), null),
                (nameof(IStaffService.GetOptionsAsync), null),
                (nameof(IStaffService.GetPhotoAsync), 6),
                (nameof(IStaffService.UpdateAsync), update),
                (nameof(IStaffService.EndAccessAsync), end),
                (nameof(IStaffService.SaveRightsAsync), rights),
                (nameof(IStaffService.SetPasswordAsync), password),
                (nameof(IStaffService.SavePhotoAsync), photo),
                (nameof(IStaffService.SetActiveAsync), active),
                (nameof(IStaffService.DeletePhotoAsync), end),
            ], _services.Calls);
        }

    }
}
