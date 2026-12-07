namespace CatholicConnect.Seminary.API.Tests.Controllers.Evaluation
{
    /// <summary>
    /// Tests for <see cref="EvaluationController"/>: the class needs a token and the right on Evaluations; opening a cycle, a correction, waiving, closing the review, sending back, signing and
    /// releasing also need the Formation Decisions group, while the reads, the draft and the vote (checked in the database) need none; each action calls its service method once with the bound
    /// value and the status of the ResultArgs becomes the HTTP answer.
    /// </summary>
    public class EvaluationControllerTests
    {
        private readonly FakeEvaluationService _service = new();

        private EvaluationController Controller()
        {
            return new EvaluationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private static int? StatusOf(IActionResult result)
        {
            return result is IStatusCodeActionResult status ? status.StatusCode : null;
        }

        [Fact]
        public void Class_NeedsATokenAndTheRightOnEvaluations()
        {
            ControllerAccess.AssertClassAccess(typeof(EvaluationController), SeminaryFeature.Evaluations);
        }

        [Theory]
        [InlineData(nameof(EvaluationController.OpenEvaluationCycle))]
        [InlineData(nameof(EvaluationController.CreateEvaluationCorrection))]
        [InlineData(nameof(EvaluationController.WaiveSelfEvaluation))]
        [InlineData(nameof(EvaluationController.CloseEvaluationReview))]
        [InlineData(nameof(EvaluationController.SendEvaluationBack))]
        [InlineData(nameof(EvaluationController.SignEvaluation))]
        [InlineData(nameof(EvaluationController.ReleaseEvaluation))]
        public void Decision_NeedsFormationDecisions(string action)
        {
            Assert.Equal(PermissionGroup.FormationDecisions, ControllerAccess.GroupOf(typeof(EvaluationController), action));
        }

        [Theory]
        [InlineData(nameof(EvaluationController.GetEvaluations))]
        [InlineData(nameof(EvaluationController.GetEvaluation))]
        [InlineData(nameof(EvaluationController.GetEvaluationLookups))]
        [InlineData(nameof(EvaluationController.SaveEvaluationDraft))]
        [InlineData(nameof(EvaluationController.SubmitEvaluation))]
        [InlineData(nameof(EvaluationController.VoteOnEvaluation))]
        public void ReadOrRoleCheckedInTheDatabase_NeedsNoGroup(string action)
        {
            Assert.Equal(PermissionGroup.None, ControllerAccess.GroupOf(typeof(EvaluationController), action));
        }

        [Fact]
        public async Task Actions_CallTheirServiceMethods()
        {
            var controller = Controller();
            var query = new EvaluationQueryDTO();
            var cycle = new OpenCycleDTO();
            var correction = new EvaluationRefDTO();
            var draft = new EvaluationDraftDTO();
            var submit = new EvaluationDraftDTO();
            var waive = new WaiveSelfEvaluationDTO();
            var vote = new VoteDTO();
            var close = new EvaluationRefDTO();
            var sendBack = new SendBackDTO();
            var sign = new SignEvaluationDTO();
            var release = new EvaluationRefDTO();

            await controller.GetEvaluations(query);
            await controller.GetEvaluation(6);
            await controller.GetEvaluationLookups();
            await controller.OpenEvaluationCycle(cycle);
            await controller.CreateEvaluationCorrection(correction);
            await controller.SaveEvaluationDraft(draft);
            await controller.SubmitEvaluation(submit);
            await controller.WaiveSelfEvaluation(waive);
            await controller.VoteOnEvaluation(vote);
            await controller.CloseEvaluationReview(close);
            await controller.SendEvaluationBack(sendBack);
            await controller.SignEvaluation(sign);
            await controller.ReleaseEvaluation(release);

            Assert.Equal(
            [
                (nameof(IEvaluationService.GetListAsync), (object?)query),
                (nameof(IEvaluationService.GetByIdAsync), 6),
                (nameof(IEvaluationService.GetLookupsAsync), null),
                (nameof(IEvaluationService.OpenCycleAsync), cycle),
                (nameof(IEvaluationService.CreateCorrectionAsync), correction),
                (nameof(IEvaluationService.SaveDraftAsync), draft),
                (nameof(IEvaluationService.SubmitAsync), submit),
                (nameof(IEvaluationService.WaiveSelfEvaluationAsync), waive),
                (nameof(IEvaluationService.VoteAsync), vote),
                (nameof(IEvaluationService.CloseReviewAsync), close),
                (nameof(IEvaluationService.SendBackAsync), sendBack),
                (nameof(IEvaluationService.SignAsync), sign),
                (nameof(IEvaluationService.ReleaseAsync), release),
            ], _service.Calls);
        }

        [Fact]
        public async Task OpenEvaluationCycle_Created_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = SeminaryMessages.CycleOpened, ResultData = 12 };

            var result = await Controller().OpenEvaluationCycle(new OpenCycleDTO());

            Assert.Equal(StatusCodes.Status201Created, StatusOf(result));
        }

        [Fact]
        public async Task GetEvaluation_SpiritualDirector_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = SeminaryMessages.EvaluationExcluded };

            var result = await Controller().GetEvaluation(6);

            Assert.Equal(StatusCodes.Status403Forbidden, StatusOf(result));
        }

        [Fact]
        public async Task ReleaseEvaluation_Blocked_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = SeminaryMessages.ReleaseBlocked };

            var result = await Controller().ReleaseEvaluation(new EvaluationRefDTO { Id = 6 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, StatusOf(result));
        }
    }
}
