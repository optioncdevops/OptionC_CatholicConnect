namespace CatholicConnect.Event.API.Tests.Controllers.Checklist
{
    /// <summary>
    /// Tests for <see cref="ChecklistController"/>: the class needs a token and the Checklist right, each action has its verb, calls its service method once with the
    /// bound arguments and maps the status of the ResultArgs to the HTTP answer; no DTO carries the parish, an audit field or a completion stamp.
    /// </summary>
    public class ChecklistControllerTests
    {
        private readonly FakeChecklistService _service = new();

        private ChecklistController Controller()
        {
            return new ChecklistController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheChecklistRight()
        {
            Assert.NotNull(typeof(ChecklistController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(ChecklistController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Checklist, typeof(ChecklistController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ChecklistController), nameof(ChecklistController.GetTasks)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ChecklistController), nameof(ChecklistController.GetTaskById)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ChecklistController), nameof(ChecklistController.SaveTask)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ChecklistController), nameof(ChecklistController.UpdateTask)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ChecklistController), nameof(ChecklistController.SetTaskCompleted)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ChecklistController), nameof(ChecklistController.SetTaskImportant)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ChecklistController), nameof(ChecklistController.SetTaskStatus)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ChecklistController), nameof(ChecklistController.SaveTaskOrder)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ChecklistController), nameof(ChecklistController.DeleteTask)));
        }

        [Fact]
        public void Dtos_CarryNoParishNoAuditFieldAndNoCompletionStamp()
        {
            foreach (var type in new[] { typeof(ChecklistTaskDTO), typeof(ChecklistOrderDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("CompletedBy", names);
                Assert.DoesNotContain("SortOrder", names);
            }
        }

        [Fact]
        public async Task GetTasks_ServiceSucceeds_ReturnsOkAndPassesTheEvent()
        {
            var result = await Controller().GetTasks(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChecklistService.GetTaskListAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
        }

        [Fact]
        public async Task GetTasks_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetTasks(3);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetTaskById_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().GetTaskById(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChecklistService.GetTaskByIdAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task SaveTask_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new ChecklistTaskDTO { Title = "Book the hall" };

            var result = await Controller().SaveTask(3, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChecklistService.AddTaskAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveTask_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.TaskLimit };

            var result = await Controller().SaveTask(3, new ChecklistTaskDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateTask_ServiceSucceeds_ReturnsOkAndPassesTheIdsAndBody()
        {
            var input = new ChecklistTaskDTO { Title = "Book the hall" };

            var result = await Controller().UpdateTask(3, 4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChecklistService.UpdateTaskAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SetTaskCompleted_ServiceSucceeds_ReturnsOkAndPassesTheFlag()
        {
            var result = await Controller().SetTaskCompleted(3, 4, true);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChecklistService.SetTaskCompletedAsync)], _service.Calls);
            Assert.Equal(true, _service.LastArgument);
        }

        [Fact]
        public async Task SetTaskImportant_ServiceSucceeds_ReturnsOkAndPassesTheFlag()
        {
            var result = await Controller().SetTaskImportant(3, 4, false);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChecklistService.SetTaskImportantAsync)], _service.Calls);
            Assert.Equal(false, _service.LastArgument);
        }

        [Fact]
        public async Task SetTaskStatus_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ChecklistStatusDTO { TaskStatus = 1 };

            var result = await Controller().SetTaskStatus(3, 4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChecklistService.SetTaskStatusAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveTaskOrder_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ChecklistOrderDTO { Ids = [5, 4] };

            var result = await Controller().SaveTaskOrder(3, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChecklistService.SaveTaskOrderAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveTaskOrder_ServiceAnswersMismatch_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = EventMessages.TaskOrderMismatch };

            var result = await Controller().SaveTaskOrder(3, new ChecklistOrderDTO { Ids = [4] });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteTask_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteTask(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChecklistService.DeleteTaskAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeleteTask_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.ChecklistDisabled };

            var result = await Controller().DeleteTask(3, 4);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
