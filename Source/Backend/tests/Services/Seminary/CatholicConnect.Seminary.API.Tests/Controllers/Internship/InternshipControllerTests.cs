namespace CatholicConnect.Seminary.API.Tests.Controllers.Internship
{
    /// <summary>
    /// Tests for <see cref="InternshipController"/>: the class needs a token and the right on Internships; every change also needs the Administration group and no read does; each action calls
    /// its service method once with the bound value and the status of the ResultArgs becomes the HTTP answer.
    /// </summary>
    public class InternshipControllerTests
    {
        private readonly FakeInternshipService _service = new();

        private InternshipController Controller()
        {
            return new InternshipController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private static int? StatusOf(IActionResult result)
        {
            return result is IStatusCodeActionResult status ? status.StatusCode : null;
        }

        [Fact]
        public void Class_NeedsATokenAndTheRightOnInternships()
        {
            ControllerAccess.AssertClassAccess(typeof(InternshipController), SeminaryFeature.Internships);
        }

        [Fact]
        public void EveryChange_NeedsAdministration_AndNoReadDoes()
        {
            ControllerAccess.AssertEveryChangeNeedsGroup(typeof(InternshipController), SeminaryFeature.Internships, PermissionGroup.Administration);
        }

        [Fact]
        public async Task Actions_CallTheirServiceMethods()
        {
            var controller = Controller();
            var sites = new SiteQueryDTO();
            var placements = new PlacementQueryDTO();
            var site = new SiteDTO();
            var placement = new PlacementDTO();
            var siteUpdate = new UpdateSiteDTO();
            var placementUpdate = new UpdatePlacementDTO();
            var approval = new SiteApprovalDTO();
            var start = new PlacementRefDTO();
            var week = new ConfirmWeekDTO();
            var evaluation = new SupervisorEvaluationDTO();
            var review = new PlacementReviewDTO();

            await controller.GetInternshipLookups();
            await controller.GetSites(sites);
            await controller.GetPlacements(placements);
            await controller.GetPlacement(5);
            await controller.AddSite(site);
            await controller.AddPlacement(placement);
            await controller.UpdateSite(siteUpdate);
            await controller.UpdatePlacement(placementUpdate);
            await controller.RecordSiteApproval(approval);
            await controller.StartPlacement(start);
            await controller.ConfirmWeek(week);
            await controller.RecordSupervisorEvaluation(evaluation);
            await controller.ReviewPlacement(review);

            Assert.Equal(
            [
                (nameof(IInternshipService.GetLookupsAsync), null),
                (nameof(IInternshipService.GetSitesAsync), (object?)sites),
                (nameof(IInternshipService.GetPlacementsAsync), placements),
                (nameof(IInternshipService.GetPlacementAsync), 5),
                (nameof(IInternshipService.AddSiteAsync), site),
                (nameof(IInternshipService.AddPlacementAsync), placement),
                (nameof(IInternshipService.UpdateSiteAsync), siteUpdate),
                (nameof(IInternshipService.UpdatePlacementAsync), placementUpdate),
                (nameof(IInternshipService.RecordSiteApprovalAsync), approval),
                (nameof(IInternshipService.StartAsync), start),
                (nameof(IInternshipService.ConfirmWeekAsync), week),
                (nameof(IInternshipService.RecordSupervisorEvaluationAsync), evaluation),
                (nameof(IInternshipService.ReviewAsync), review),
            ], _service.Calls);
        }

        [Fact]
        public async Task AddSite_Duplicate_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = SeminaryMessages.SiteNameExists };

            var result = await Controller().AddSite(new SiteDTO());

            Assert.Equal(StatusCodes.Status409Conflict, StatusOf(result));
        }

        [Fact]
        public async Task StartPlacement_WrongStatus_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = SeminaryMessages.PlacementWrongState };

            var result = await Controller().StartPlacement(new PlacementRefDTO { Id = 5 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, StatusOf(result));
        }
    }
}
