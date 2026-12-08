namespace CatholicConnect.Seminary.API.Tests.Controllers.Formation
{
    /// <summary>
    /// Tests for <see cref="FormationController"/>: the class needs a token and the right on Formation; approve, reject, assign Formator, out-of-order change and the leave decision also
    /// need the Formation Decisions group, while propose, spiritual director and year levels (checked in the database) and every read need none; each action calls its service method once
    /// with the bound value and the status of the ResultArgs becomes the HTTP answer.
    /// </summary>
    public class FormationControllerTests
    {
        private readonly FakeFormationService _service = new();

        private FormationController Controller()
        {
            return new FormationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private static int? StatusOf(IActionResult result)
        {
            return result is IStatusCodeActionResult status ? status.StatusCode : null;
        }

        [Fact]
        public void Class_NeedsATokenAndTheRightOnFormation()
        {
            ControllerAccess.AssertClassAccess(typeof(FormationController), SeminaryFeature.Formation);
        }

        [Theory]
        [InlineData(nameof(FormationController.ApproveProposal))]
        [InlineData(nameof(FormationController.RejectProposal))]
        [InlineData(nameof(FormationController.AssignFormator))]
        [InlineData(nameof(FormationController.SkipStage))]
        [InlineData(nameof(FormationController.DecideLeave))]
        public void Decision_NeedsFormationDecisions(string action)
        {
            Assert.Equal(PermissionGroup.FormationDecisions, ControllerAccess.GroupOf(typeof(FormationController), action));
        }

        [Theory]
        [InlineData(nameof(FormationController.GetFormation))]
        [InlineData(nameof(FormationController.GetFormationProposals))]
        [InlineData(nameof(FormationController.GetFormationLookups))]
        [InlineData(nameof(FormationController.GetProposalChecks))]
        [InlineData(nameof(FormationController.ProposeStage))]
        [InlineData(nameof(FormationController.SaveSpiritualDirector))]
        [InlineData(nameof(FormationController.SaveYearLevels))]
        public void ReadOrRoleCheckedInTheDatabase_NeedsNoGroup(string action)
        {
            Assert.Equal(PermissionGroup.None, ControllerAccess.GroupOf(typeof(FormationController), action));
        }

        [Fact]
        public async Task Actions_CallTheirServiceMethods()
        {
            var controller = Controller();
            var grid = new FormationQueryDTO();
            var proposals = new ProposalQueryDTO();
            var checks = new ProposalChecksQueryDTO();
            var propose = new ProposeStageDTO();
            var approve = new ProposalDecisionDTO();
            var reject = new RejectProposalDTO();
            var assign = new AssignFormatorDTO();
            var director = new SpiritualDirectorDTO();
            var levels = new YearLevelChangesDTO();
            var skip = new SkipStageDTO();
            var leave = new LeaveDecisionDTO();

            await controller.GetFormation(grid);
            await controller.GetFormationProposals(proposals);
            await controller.GetFormationLookups();
            await controller.GetProposalChecks(checks);
            await controller.ProposeStage(propose);
            await controller.ApproveProposal(approve);
            await controller.RejectProposal(reject);
            await controller.AssignFormator(assign);
            await controller.SaveSpiritualDirector(director);
            await controller.SaveYearLevels(levels);
            await controller.SkipStage(skip);
            await controller.DecideLeave(leave);

            Assert.Equal(
            [
                (nameof(IFormationService.GetGridAsync), (object?)grid),
                (nameof(IFormationService.GetProposalsAsync), proposals),
                (nameof(IFormationService.GetLookupsAsync), null),
                (nameof(IFormationService.GetChecksAsync), checks),
                (nameof(IFormationService.ProposeAsync), propose),
                (nameof(IFormationService.ApproveAsync), approve),
                (nameof(IFormationService.RejectAsync), reject),
                (nameof(IFormationService.AssignFormatorAsync), assign),
                (nameof(IFormationService.SaveSpiritualDirectorAsync), director),
                (nameof(IFormationService.SaveYearLevelsAsync), levels),
                (nameof(IFormationService.SkipStageAsync), skip),
                (nameof(IFormationService.DecideLeaveAsync), leave),
            ], _service.Calls);
        }

        [Fact]
        public async Task ProposeStage_NotHisFormator_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = SeminaryMessages.ProposeNotYours };

            var result = await Controller().ProposeStage(new ProposeStageDTO { SeminarianId = 4 });

            Assert.Equal(StatusCodes.Status403Forbidden, StatusOf(result));
        }

        [Fact]
        public async Task ApproveProposal_NotPossible_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = SeminaryMessages.StatusChangeNotPossible };

            var result = await Controller().ApproveProposal(new ProposalDecisionDTO { Id = 9 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, StatusOf(result));
        }
    }
}
