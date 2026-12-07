namespace CatholicConnect.Seminary.API.Tests.Controllers.Milestone
{
    /// <summary>
    /// Tests for <see cref="MilestoneController"/>: the class needs a token and the right on Milestones; every step but the vote also needs the Formation Decisions group, while the reads and
    /// the vote (checked in the database) need none; each action calls its service method once with the bound value and the status of the ResultArgs becomes the HTTP answer.
    /// </summary>
    public class MilestoneControllerTests
    {
        private readonly FakeMilestoneService _service = new();

        private MilestoneController Controller()
        {
            return new MilestoneController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private static int? StatusOf(IActionResult result)
        {
            return result is IStatusCodeActionResult status ? status.StatusCode : null;
        }

        [Fact]
        public void Class_NeedsATokenAndTheRightOnMilestones()
        {
            ControllerAccess.AssertClassAccess(typeof(MilestoneController), SeminaryFeature.Milestones);
        }

        [Theory]
        [InlineData(nameof(MilestoneController.AddPetition))]
        [InlineData(nameof(MilestoneController.SavePetitionDetails))]
        [InlineData(nameof(MilestoneController.OpenPetitionVoting))]
        [InlineData(nameof(MilestoneController.SendPetitionToSponsor))]
        [InlineData(nameof(MilestoneController.RecordPetitionDecision))]
        [InlineData(nameof(MilestoneController.RecordCeremony))]
        public void Decision_NeedsFormationDecisions(string action)
        {
            Assert.Equal(PermissionGroup.FormationDecisions, ControllerAccess.GroupOf(typeof(MilestoneController), action));
        }

        [Theory]
        [InlineData(nameof(MilestoneController.GetMilestoneLookups))]
        [InlineData(nameof(MilestoneController.GetPetitions))]
        [InlineData(nameof(MilestoneController.GetPetition))]
        [InlineData(nameof(MilestoneController.VoteOnPetition))]
        public void ReadOrVote_NeedsNoGroup(string action)
        {
            Assert.Equal(PermissionGroup.None, ControllerAccess.GroupOf(typeof(MilestoneController), action));
        }

        [Fact]
        public async Task Actions_CallTheirServiceMethods()
        {
            var controller = Controller();
            var query = new PetitionQueryDTO();
            var add = new AddPetitionDTO();
            var facts = new PetitionFactsDTO();
            var open = new PetitionRefDTO();
            var vote = new PetitionVoteDTO();
            var send = new SendToSponsorDTO();
            var decision = new PetitionDecisionDTO();
            var ceremony = new CeremonyDTO();

            await controller.GetMilestoneLookups();
            await controller.GetPetitions(query);
            await controller.GetPetition(3);
            await controller.AddPetition(add);
            await controller.SavePetitionDetails(facts);
            await controller.OpenPetitionVoting(open);
            await controller.VoteOnPetition(vote);
            await controller.SendPetitionToSponsor(send);
            await controller.RecordPetitionDecision(decision);
            await controller.RecordCeremony(ceremony);

            Assert.Equal(
            [
                (nameof(IMilestoneService.GetLookupsAsync), null),
                (nameof(IMilestoneService.GetListAsync), (object?)query),
                (nameof(IMilestoneService.GetByIdAsync), 3),
                (nameof(IMilestoneService.AddAsync), add),
                (nameof(IMilestoneService.SaveFactsAsync), facts),
                (nameof(IMilestoneService.OpenVotingAsync), open),
                (nameof(IMilestoneService.VoteAsync), vote),
                (nameof(IMilestoneService.SendToSponsorAsync), send),
                (nameof(IMilestoneService.RecordDecisionAsync), decision),
                (nameof(IMilestoneService.RecordCeremonyAsync), ceremony),
            ], _service.Calls);
        }

        [Fact]
        public async Task SendPetitionToSponsor_ChecksFail_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = SeminaryMessages.ChecksFailed };

            var result = await Controller().SendPetitionToSponsor(new SendToSponsorDTO { Id = 3 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, StatusOf(result));
        }

        [Fact]
        public async Task VoteOnPetition_SpiritualDirector_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = SeminaryMessages.VoteExcluded };

            var result = await Controller().VoteOnPetition(new PetitionVoteDTO { Id = 3, Vote = 1 });

            Assert.Equal(StatusCodes.Status403Forbidden, StatusOf(result));
        }
    }
}
