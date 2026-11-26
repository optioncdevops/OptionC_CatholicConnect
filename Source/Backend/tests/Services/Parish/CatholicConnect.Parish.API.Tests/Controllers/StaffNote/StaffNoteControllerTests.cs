namespace CatholicConnect.Parish.API.Tests.Controllers.StaffNote
{
    /// <summary>
    /// Tests for <see cref="StaffNoteController"/>: the class is protected by the token and the Members feature, each action carries its verb, calls its
    /// service method once with the request values and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class StaffNoteControllerTests
    {
        private readonly FakeStaffNoteService _service = new();

        private StaffNoteController Controller()
        {
            return new StaffNoteController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheMembersFeature()
        {
            Assert.NotNull(typeof(StaffNoteController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Staff, typeof(StaffNoteController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StaffNoteController), nameof(StaffNoteController.GetNotes)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StaffNoteController), nameof(StaffNoteController.GetNote)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StaffNoteController), nameof(StaffNoteController.SaveNote)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(StaffNoteController), nameof(StaffNoteController.UpdateNote)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(StaffNoteController), nameof(StaffNoteController.DeleteNote)));
        }

        [Fact]
        public async Task GetNotes_ServiceSucceeds_ReturnsOkAndPassesTheMember()
        {
            var result = await Controller().GetNotes(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffNoteService.GetNotesAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetNote_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetNote(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(9, _service.LastArgument);
        }

        [Fact]
        public async Task SaveNote_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 2 };
            var input = new StaffNoteDTO { StaffId = 5, Notes = "Visited." };

            var result = await Controller().SaveNote(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffNoteService.AddNoteAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateNote_ServiceAnswersConflict_Returns409WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.NoteDuplicate };
            var input = new StaffNoteUpdateDTO { Id = 2, StaffId = 5, Notes = "Visited." };

            var result = await Controller().UpdateNote(input);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<ConflictObjectResult>(result).Value);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteNote_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().DeleteNote(2);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffNoteService.DeleteNoteAsync)], _service.Calls);
            Assert.Equal(2, _service.LastArgument);
        }

        [Fact]
        public async Task SaveNote_ServiceAnswersConflict_Returns409WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.NoteDuplicate };

            var result = await Controller().SaveNote(new StaffNoteDTO { StaffId = 5, Notes = "Visited." });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<ConflictObjectResult>(result).Value);
        }

        [Fact]
        public async Task DeleteNote_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteNote(2);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
            Assert.Equal(2, _service.LastArgument);
        }
    }
}
