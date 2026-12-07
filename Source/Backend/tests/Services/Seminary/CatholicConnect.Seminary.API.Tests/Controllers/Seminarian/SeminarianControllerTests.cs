namespace CatholicConnect.Seminary.API.Tests.Controllers.Seminarian
{
    /// <summary>
    /// Tests for <see cref="SeminarianController"/>: the class needs a token and the right on Seminarians; Change Status also needs the Formation Decisions group and no reading action does; each
    /// action calls its service method once with the bound value and the status of the ResultArgs becomes the HTTP answer.
    /// </summary>
    public class SeminarianControllerTests
    {
        private readonly FakeSeminarianService _service = new();

        private SeminarianController Controller()
        {
            return new SeminarianController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private static int? StatusOf(IActionResult result)
        {
            return result is IStatusCodeActionResult status ? status.StatusCode : null;
        }

        [Fact]
        public void Class_NeedsATokenAndTheRightOnSeminarians()
        {
            ControllerAccess.AssertClassAccess(typeof(SeminarianController), SeminaryFeature.Seminarians);
        }

        [Fact]
        public void ChangeStatus_NeedsFormationDecisions_AndNoReadDoes()
        {
            ControllerAccess.AssertEveryChangeNeedsGroup(typeof(SeminarianController), SeminaryFeature.Seminarians, PermissionGroup.FormationDecisions);
        }

        [Fact]
        public async Task Actions_CallTheirServiceMethods()
        {
            var controller = Controller();
            var query = new SeminarianQueryDTO();
            var change = new ChangeStatusDTO();

            await controller.GetSeminarians(query);
            await controller.GetSeminarian(4);
            await controller.GetSeminarianLookups();
            await controller.GetSeminarianDocument(4, 9);
            await controller.ChangeSeminarianStatus(change);

            Assert.Equal(
            [
                (nameof(ISeminarianService.GetListAsync), (object?)query),
                (nameof(ISeminarianService.GetByIdAsync), 4),
                (nameof(ISeminarianService.GetLookupsAsync), null),
                (nameof(ISeminarianService.GetDocumentAsync), (4, 9)),
                (nameof(ISeminarianService.ChangeStatusAsync), change),
            ], _service.Calls);
        }

        [Fact]
        public async Task GetSeminarian_NotOneOfYours_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = SeminaryMessages.SeminarianNotYours };

            var result = await Controller().GetSeminarian(4);

            Assert.Equal(StatusCodes.Status403Forbidden, StatusOf(result));
        }

        [Fact]
        public async Task ChangeSeminarianStatus_NotPossible_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = SeminaryMessages.StatusChangeNotPossible };

            var result = await Controller().ChangeSeminarianStatus(new ChangeStatusDTO { Id = 4 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, StatusOf(result));
        }
    }
}
